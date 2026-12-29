using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Cafe.Core;

namespace BalanceSim
{
    /// <summary>
    /// Step 4.9 truck player: takes the truck to every event with a few setups (used or new truck, 2 or 3 crew, price level) and prints the profit
    /// per trip (fee, fuel, crew and food paid) on dry and rainy days. Hot dog, fries, soda and lemonade (the new truck also burgers), full load.
    /// Run: dotnet run -c Release --project tools/BalanceSim -- truck [seeds]
    /// </summary>
    internal static partial class Program
    {
        private static int TruckMain(int seeds)
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            Console.WriteLine("Truck profit per trip, dry / rain, " + seeds + " seeds (served dry, guests who left or found a full line dry, sold out dry)");
            foreach (TruckEventDef ev in TruckEvents.All)
                foreach (var c in new[] { new { M = "used", Crew = 2, L = 1.2 }, new { M = "used", Crew = 2, L = 1.4 }, new { M = "used", Crew = 3, L = 1.4 }, new { M = "new", Crew = 2, L = 1.4 }, new { M = "new", Crew = 3, L = 1.4 } })
                {
                    double[] profit = new double[2];
                    double served = 0, lost = 0, soldOut = 0;
                    for (int w = 0; w < 2; w++)
                        for (uint seed = 1; seed <= seeds; seed++)
                        {
                            TruckReport r = TruckTrip(seed * 7919 + 11, ev, c.M, c.Crew, c.L, w == 1);
                            profit[w] += r.Profit / seeds;
                            if (w == 0) { served += r.Served / (double)seeds; lost += (r.LeftInLine + r.LineTooLong) / (double)seeds; soldOut += r.SoldOut / (double)seeds; }
                        }
                    Console.WriteLine(ev.Id.PadRight(9) + c.M.PadRight(5) + c.Crew + " crew " + (c.L * 100).ToString("0") + "%  " + profit[0].ToString("0").PadLeft(5) + " / " + profit[1].ToString("0").PadLeft(5)
                        + "   (" + served.ToString("0") + ", " + lost.ToString("0") + ", " + soldOut.ToString("0") + ")");
                }
            return 0;
        }

        private static TruckReport TruckTrip(uint seed, TruckEventDef ev, string model, int crew, double level, bool rain)
        {
            Simulation s = Market(Simulation.NewGame(seed));
            s.EndTutorial();
            s.State.ChaptersCompleted = Balance.Truck.ChaptersNeeded;
            s.State.Owned.Add(Catalog.UpFryer); s.State.Owned.Add(Catalog.UpLemonade); s.State.Owned.Add(Catalog.UpBurger);
            s.State.Wallet.Cash = 30000;
            if (!s.TruckBuy(model)) throw new Exception(s.TruckBuyReason(model));
            for (int i = 0; i < crew; i++)
            {
                Employee e = new Employee { Id = "t" + i, Name = "Crew " + i, Role = "Cook", Personality = "Calm", Cook = 3, Service = 3, Charm = 3, Quirk = "", Wage = i == 0 ? 8.0 : 6.5 };
                if (i == 0) e.Title = Balance.Growth.TitleLead;
                s.State.Staff.People.Add(e);
                s.TruckSetCrew(e.Id, true);
            }
            string[] menu = model == Balance.Truck.New ? new[] { Catalog.HotDog, Catalog.Fries, Catalog.Burger, Catalog.Soda, Catalog.Lemonade } : new[] { Catalog.HotDog, Catalog.Fries, Catalog.Soda, Catalog.Lemonade };
            foreach (string id in menu) s.TruckSetMenu(id, true);
            s.TruckFillEvenly();
            s.TruckSetLevel(level);
            int day = 2;
            while (!ev.IsOn(day)) day++;
            s.State.Day = day - 1;
            RunDay(s);
            s.State.Wallet.Cash = 30000;
            s.ClearOrder();
            foreach (string[] st in new[] { new[] { Catalog.HotDog, "1.25", "3" }, new[] { Catalog.Fries, "0.5", "3" }, new[] { Catalog.Burger, "1.5", "3" }, new[] { Catalog.Soda, "0.58", "3" }, new[] { Catalog.Lemonade, "0.38", "4" } })
            {
                s.State.Stock.Get(st[0]).Qty = 0;
                s.State.Stock.Receive(st[0], 250, double.Parse(st[2]), 250 * double.Parse(st[1], CultureInfo.InvariantCulture), 0);
            }
            s.State.RepHistory.Clear();
            if (ev.NeedReputation > 0) s.State.RepHistory.Add(4.0);
            s.State.NextEventId = rain ? "rain" : Catalog.EventQuiet;
            if (!s.TruckBook(day, ev.Id)) throw new Exception(s.TruckBookReason(day, ev.Id));
            if (!s.StartNextDay() || !s.TruckOut) throw new Exception("the truck did not leave for " + ev.Id);
            RunDay(s);
            return s.LastReport.Truck;
        }
    }
}
