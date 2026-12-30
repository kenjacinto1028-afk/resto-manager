using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Cafe.Core;

namespace BalanceSim
{
    internal static partial class Program
    {
        // step 11.3: a mid-game restaurant sends one of its cooks for a recipe, against the same seeds with everybody at home.
        private static int TripsMain(int seeds, int days)
        {
            double[][] home = new double[seeds][];
            Parallel.For(0, seeds, i => home[i] = TripGame((uint)i * 7919 + 3, null, null, days));
            Console.WriteLine(seeds + " games per arm, " + days + " days. Extra = takings less wages and food, against staying at home; payback = price / extra a day once home.");
            var arms = TripCatalog.Trips.SelectMany(t => t.Dishes.Select(d => new { t, d })).ToList();
            string[] lines = new string[arms.Count];
            double[] pay = new double[arms.Count], gain = new double[arms.Count];
            Parallel.For(0, arms.Count, a =>
            {
                TripDef t = arms[a].t;
                double[] extra = new double[days];
                for (int i = 0; i < seeds; i++)
                {
                    double[] gone = TripGame((uint)i * 7919 + 3, t, arms[a].d, days);
                    for (int d = 0; d < days; d++) extra[d] += (gone[d] - home[i][d]) / seeds;
                }
                double aDay = (extra[days - 1] - extra[t.Days]) / (days - 1 - t.Days);   // from the morning home to the end
                int even = -1;
                for (int d = days - 1; d >= 0 && extra[d] >= 0; d--) even = d + 1;
                gain[a] = aDay;
                pay[a] = aDay > 0 ? t.Price / aDay : double.PositiveInfinity;
                lines[a] = arms[a].d.PadRight(15) + " $" + t.Price + ", " + t.Days + " days: " + "extra a day once home $" + F(aDay) + ", payback " + F(pay[a])
                    + " days, ahead for good after " + (even < 0 ? "more than " + days : "" + even) + " days";
            });
            foreach (string l in lines) Console.WriteLine(l);
            double price = arms.Average(x => (double)x.t.Price), mean = gain.Average();
            Console.WriteLine("all ten together: extra a day $" + F(mean) + ", average price $" + F(price) + ", payback " + F(mean > 0 ? price / mean : double.PositiveInfinity) + " days");
            List<double> sorted = pay.OrderBy(x => x).ToList();
            Console.WriteLine("payback days: lowest " + F(sorted[0]) + ", middle " + F((sorted[4] + sorted[5]) / 2) + ", highest " + F(sorted[9]) + " (aim 10 to 25)");
            return 0;
        }

        /// <summary>One seed: every rare dish against staying at home, the extra a day once home. Prints TRIP lines to average.</summary>
        private static int TripsWorker(int i, int days)
        {
            double[] home = TripGame((uint)i * 7919 + 3, null, null, days);
            foreach (TripDef t in TripCatalog.Trips)
                foreach (string d in t.Dishes)
                {
                    double[] gone = TripGame((uint)i * 7919 + 3, t, d, days);
                    double aDay = ((gone[days - 1] - home[days - 1]) - (gone[t.Days] - home[t.Days])) / (days - 1 - t.Days);
                    Console.WriteLine("TRIP " + t.City + " " + d + " " + t.Price + " " + aDay.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));
                }
            return 0;
        }

        /// <summary>Money made so far, at the end of every day. trip null = nobody travels.</summary>
        private static double[] TripGame(uint seed, TripDef trip, string dish, int days)
        {
            Simulation sim = Market(Simulation.NewGame(seed));
            sim.EndTutorial();
            sim.State.ChaptersCompleted = 4;
            sim.Mode.Rules.CoolerFactor = 4;   // room is not what is measured here
            sim.State.Wallet.Cash = 30000;
            TripDay(sim);
            if (!sim.RentRestaurant("park", false)) throw new Exception("rent refused: " + sim.CityRentReason("park", false));
            // a team of three next to your relative; the first one is the one who can travel
            int n = 0;
            foreach (string station in new[] { Stations.Fryer, Stations.Counter, Stations.Waiter1 })
            {
                Employee e = new Employee { Id = "t" + n, Name = "Sam " + n++, Role = "Cook", Personality = "Calm", Cook = 4, Service = 3, Charm = 3, Quirk = "", Wage = 7 };
                sim.State.Staff.People.Add(e);
                e.RestSetting = Balance.Growth.RestManual;
            }
            sim.AutoFillSchedule();
            sim.State.Staff.MarkTodayDirty();

            double[] cash = new double[days];
            double start = 0;
            for (int d = -3; d < days; d++)   // three days to settle in
            {
                if (d == 0)
                {
                    if (trip != null) start = -trip.Price;
                    if (trip != null && !sim.BookTrip(trip.City, "t0", TripCatalog.Recipe, dish)) throw new Exception(sim.BookTripReason(trip.City, "t0", TripCatalog.Recipe, dish));
                }
                TripStock(sim);
                if (!sim.StartNextDay()) { sim.ClearOrder(); if (!sim.StartNextDay()) throw new Exception("no next day"); }
                if (dish != null && sim.Trips.Found.Contains(dish) && sim.State.MenuMix.Off.Contains(dish))
                {
                    if (!sim.SetOnMenu(dish, true)) throw new Exception(sim.OnMenuBlockReason(dish, true));
                    TripExtra(sim, dish);   // bring its ingredients in this morning, as a rush order would
                }
                if (d == -3) TripShop(sim);   // the shop is open during the day
                foreach (Employee e in sim.State.Staff.People) if (!e.IsRelative) { e.Morale = 80; e.Stress = 0; }   // the arms differ by the trip only
                TripDay(sim);
                // money in, less wages and less the food in what was sold: thrown-away food and unsold shelves are left out, they are mostly luck
                DayReport r = sim.LastReport;
                if (d >= 0) cash[d] = start += r.Sales + r.ExtraIncome - r.Wages - r.SoldByItem.Sum(k => k.Value * FoodCost(k.Key));
            }
            return cash;
        }

        /// <summary>What the ingredients of one portion cost, from the cheapest pack.</summary>
        private static double FoodCost(string dish)
        {
            MenuItemDef m = Catalog.Item(dish);
            return (m.Uses ?? new[] { dish }).Sum(part => Catalog.Products.Where(p => p.ItemId == part).Select(p => p.PackPrice / p.Portions).DefaultIfEmpty(0).Min());
        }

        private static void TripShop(Simulation sim)
        {
            foreach (string id in new[] { Catalog.UpBurger, Catalog.UpFryer, Catalog.UpLemonade, Catalog.UpCalzone, Catalog.UpQuesadilla, Catalog.UpFridge2 })
                if (!sim.Owns(id)) sim.BuyUpgrade(id);
            foreach (string role in new[] { FurnitureDef.MachineGrill, FurnitureDef.MachineFryer, FurnitureDef.MachineOven, FurnitureDef.MachinePlancha, FurnitureDef.MachinePasta})
                { if (sim.State.Furniture.MachineCount(role) == 0) sim.BuyMachineCopy(role); if (sim.State.Furniture.MachineCount(role) == 0) throw new Exception("no " + role); }
        }

        private static void TripDay(Simulation sim)
        {
            for (int ticks = 0; sim.Phase == DayPhase.Open && ticks < 300000; ticks++)
            {
                if (sim.PendingMoment != null) sim.ChooseMoment(0);
                if (sim.StoryCardNow != null) sim.SkipStory();
                if (sim.PostcardNow != null) sim.AnswerPostcard(false);
                if (sim.TripHomeNow != null) sim.CloseTripHome();
                sim.Tick(0.1);
            }
        }

        /// <summary>Order 1.5 days of everything the menu used yesterday.</summary>
        private static void TripStock(Simulation sim)
        {
            sim.ClearOrder();
            Dictionary<string, int> use = new Dictionary<string, int>();
            foreach (MenuItemDef m in Catalog.Items)
            {
                if (!sim.OwnsItem(m.Id) || sim.State.MenuMix.Off.Contains(m.Id)) continue;
                int n = 0;
                if (sim.LastReport != null) sim.LastReport.SoldByItem.TryGetValue(m.Id, out n);
                foreach (string part in m.Uses ?? new[] { m.Id }) { int u; use.TryGetValue(part, out u); use[part] = u + n + 3; }
            }
            foreach (KeyValuePair<string, int> kv in use)
            {
                int need = (int)Math.Ceiling(kv.Value * 1.5) - sim.State.Stock.Qty(kv.Key);
                foreach (ProductDef p in Catalog.Products)   // the first supplier that takes the order
                {
                    if (need <= 0 || p.ItemId != kv.Key) continue;
                    sim.SetPacks(p.Id, (int)Math.Ceiling(need / (double)p.Portions));
                    if (sim.PacksOrdered(p.Id) > 0) break;
                }
            }
        }

        /// <summary>A starter lot of the new dish's ingredients, paid at the list price.</summary>
        private static void TripExtra(Simulation sim, string dish)
        {
            MenuItemDef m = Catalog.Item(dish);
            foreach (string part in m.Uses ?? new[] { dish })
            {
                ProductDef p = Array.Find(Catalog.Products, x => x.ItemId == part);
                if (p == null || sim.State.Stock.Qty(part) >= 12) continue;
                sim.State.Stock.Receive(part, p.Portions, p.Quality, p.PackPrice);
                sim.State.Wallet.Cash -= p.PackPrice;
            }
        }
    }
}
