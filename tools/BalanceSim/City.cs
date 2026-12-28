using System;
using System.Collections.Generic;
using System.Linq;
using Cafe.Core;
using Newtonsoft.Json;

namespace BalanceSim
{
    /// <summary>
    /// Step 3.2 balance numbers. The same "Normal" player plays 24 days at the stand (once per seed); from that morning every arm copies the game
    /// and plays day 25 plus 14 more days: either staying at the stand (control) or renting a restaurant in a neighbourhood. Every arm is tried
    /// with six opening windows, so "sensible" means the best window the player could pick for that street and "careless" the worst.
    /// The team is frozen after the move so the arms differ only by the street. Profit = cash at the end (the deposit counts as cash) minus cash before
    /// signing, furniture not bought (free tables only).
    /// Step 3.3: the restaurant's kitchen layout matters (every tile past the first two adds 0.3 s a trip). By default the machines stay where the shell puts them
    /// (grill 5 tiles, fryer 6, drinks 7). With the environment variable CITYLAYOUT=tidy the player moves them next to the counter on the first morning at the restaurant.
    /// Run: dotnet run --project tools/BalanceSim -- city [seeds]        (CITYLAYOUT=tidy dotnet run --project tools/BalanceSim -- city 3)
    /// </summary>
    internal static partial class Program
    {
        private static readonly int PreDays = int.Parse(Environment.GetEnvironmentVariable("PREDAYS") ?? "24");     // days played once per seed; every arm starts from the morning of day 25
        private static int PlayDays = 14;    // days counted after signing (the signing is at midnight of day 25)
        private static readonly int[][] AllWindows = { new[] { 7, 18 }, new[] { 9, 18 }, new[] { 9, 21 }, new[] { 9, 24 }, new[] { 7, 24 }, new[] { 11, 24 } };
        private static readonly int[][] Windows = Environment.GetEnvironmentVariable("CITYWINDOWS") == null ? AllWindows : AllWindows.Where(w => w[0] + "-" + w[1] == Environment.GetEnvironmentVariable("CITYWINDOWS")).ToArray();
        private static readonly string L2 = Environment.GetEnvironmentVariable("L2") ?? "gcf";   // which window-2 stations the full bot staffs: g grill2, c counter2, f fryer2

        private sealed class Cell
        {
            public double Capex, Profit, Sales, LateSales, EarlySales, Served, Wages, Cogs, Rent;
            public int N, Bankrupt;
            // step 4.3: delivery
            public double WalkIn, Orders, DSales, DFees, DFood, Late, Missed, Cancelled, Rating;
            public int RatingN;
            public double Wins, Losses, Crossed;   // step 4.9: against the street's rival
            public double PerDay(double v) { return N == 0 ? 0 : v / N / PlayDays; }
        }

        private static bool Full = Environment.GetEnvironmentVariable("CITYLAYOUT") == "full";   // step 3.4: tidy + second till + second grill (+ fryer) + waiter(s) and a hired team
        private static bool Tidy = Environment.GetEnvironmentVariable("CITYLAYOUT") == "tidy" || Full;

        /// <summary>The auto-fill of the schedule. The tidy baseline (the 3.3 numbers) has no waiter on duty: their rows are cleared again.</summary>
        private static void Fill(Simulation sim)
        {
            if (FineMenu) HeadOnTheGrill(sim);   // step 5.3
            sim.AutoFillSchedule();
            if (WaiterAll && Full && sim.AtRestaurant && sim.State.Staff.People.Count > 1)
            {
                // step 5.3: WAITERALL=1 puts two people on Waiter 1, one for each half of the day, for dishes only tables order
                for (int h = 0; h < Schedule.Hours; h++) if (sim.State.Staff.Schedule.At(Stations.Waiter1, h) != "") sim.ClearShift(Stations.Waiter1, h);
                List<Employee> two = sim.State.Staff.People.Where(x => x.Title != Balance.Growth.TitleHead).OrderByDescending(x => x.Service).Take(2).ToList();
                for (int i = 0; i < two.Count; i++)
                {
                    sim.ClearShiftsOf(two[i].Id);
                    for (int h = i == 0 ? 8 : 16; h < (i == 0 ? 16 : 24); h++) sim.SetShift(Stations.Waiter1, h, two[i].Id);
                }
                sim.AutoFillSchedule();
                HashSet<int> at = Peaks(sim);
                foreach (string st in new[] { Stations.Grill2, Stations.Counter2, Stations.Fryer2, Stations.Waiter2, Stations.Waiter3 })
                    for (int h = 0; h < Schedule.Hours; h++)
                        if ((Array.IndexOf(Stations.Waiters, st) >= 0 || !at.Contains(h) || !L2.Contains(st == Stations.Grill2 ? 'g' : st == Stations.Counter2 ? 'c' : 'f')) && sim.State.Staff.Schedule.At(st, h) != "") sim.ClearShift(st, h);
                return;
            }
            if (Full && sim.AtRestaurant && NoWaiter == false && sim.State.Staff.People.Count > 0)
            {
                // the waiter is on at the busiest hours (5 hours, one person, same hours as window 2), the same hours as window 2; he is taken off the other stations
                for (int h = 0; h < Schedule.Hours; h++) if (sim.State.Staff.Schedule.At(Stations.Waiter1, h) != "") sim.ClearShift(Stations.Waiter1, h);
                Employee w = sim.State.Staff.People.OrderByDescending(x => x.Service).First();
                sim.ClearShiftsOf(w.Id);
                foreach (int h in Peaks(sim)) sim.SetShift(Stations.Waiter1, h, w.Id);
                sim.AutoFillSchedule();
            }
            HashSet<int> peaks = Full ? Peaks(sim) : null;
            foreach (string st in Stations.Every)
            {
                bool waiter = Array.IndexOf(Stations.Waiters, st) >= 0, extra = waiter || st == Stations.Grill2 || st == Stations.Counter2 || st == Stations.Fryer2;
                if (!extra) continue;
                for (int h = 0; h < Schedule.Hours; h++)
                {
                    bool keep = Full && ((st == Stations.Waiter1 && !NoWaiter) || (!waiter && peaks.Contains(h) && L2.Contains(st == Stations.Grill2 ? 'g' : st == Stations.Counter2 ? 'c' : 'f')));   // the second window, grill and fryer at lunch and in the evening, the waiter all day
                    if (!keep && sim.State.Staff.Schedule.At(st, h) != "") sim.ClearShift(st, h);
                }
            }
        }

        private static readonly bool WaiterAll = Environment.GetEnvironmentVariable("WAITERALL") == "1";

        /// <summary>Step 5.3: the head cook works the grill, where the +0.3 quality counts.</summary>
        private static void HeadOnTheGrill(Simulation sim)
        {
            Employee head = sim.State.Staff.People.FirstOrDefault(e => e.Title == Balance.Growth.TitleHead && e.SiteId.Length == 0);
            if (head == null || !sim.AtRestaurant) return;
            sim.ClearShiftsOf(head.Id);
            for (int h = 11; h < 23; h++) sim.SetShift(Stations.Grill, h, head.Id);
        }

        private static readonly int TeamCap = int.Parse(Environment.GetEnvironmentVariable("TEAMCAP") ?? "7");
        private static readonly int PeakHours = int.Parse(Environment.GetEnvironmentVariable("PEAKS") ?? "5");

        /// <summary>The busiest hours of this street inside the opening hours (by walkers): window 2 and the waiter work those.</summary>
        private static HashSet<int> Peaks(Simulation sim)
        {
            int from = sim.State.Clock.PlannedOpenMinute / 60, to = Math.Min(Schedule.Hours, (sim.State.Clock.CloseMinute + 59) / 60);
            if (Environment.GetEnvironmentVariable("PEAKMODE") == "fixed") return new HashSet<int>(Enumerable.Range(from, Math.Max(0, to - from)).Where(h => (h >= 11 && h < 14) || (h >= 17 && h < 21)));
            return new HashSet<int>(Enumerable.Range(from, Math.Max(0, to - from)).OrderByDescending(h => Demand.Walkers(h + 0.5, sim.HerePlace, sim.State.Known, sim.TodayEvent, 5)).Take(PeakHours));
        }

        private static readonly bool NoWaiter = Environment.GetEnvironmentVariable("FULLWAITER") == "0";   // lanes only, no waiter on duty
        private static double Gift;
        private static readonly double DownShare = double.Parse(Environment.GetEnvironmentVariable("DOWN") ?? "0.05", System.Globalization.CultureInfo.InvariantCulture);
        private static readonly int TableCount = int.Parse(Environment.GetEnvironmentVariable("TABLES") ?? "6");

        private static double BuyFull(Simulation sim)
        {
            if (!sim.AtRestaurant || sim.HasTill2) return 0;
            double before = sim.Cash;
            Gift = 0;
            if (sim.Cash < 3600) { Gift = 3600 - sim.Cash; sim.State.Wallet.Cash += Gift; before += Gift; }   // saved-up money for the buys; counted back out of the profit (cashBefore)
            sim.BuyTill2();
            sim.BuyMachineCopy(FurnitureDef.MachineGrill);
            if (sim.HasFryer) sim.BuyMachineCopy(FurnitureDef.MachineFryer);
            int tables = 0;   // a waiter needs places for groups of 3 and 4: up to 6 square tables (4 seats each) in the dining room
            for (double z = 1.0; z > -6 && tables < TableCount; z -= 2.5)
                for (double x = 11.0; x > 4 && tables < TableCount; x -= 2.5)
                    if (sim.Place("table_square", x, z, 0) != 0) tables++;
            return before - sim.Cash;
        }

        /// <summary>Machines right at the pass: grill 1 tile, drinks station 0, fryer 2 (nothing past the two free tiles).</summary>
        private static void TidyKitchen(Simulation sim)
        {
            bool firstGrill = true, firstFryer = true;
            foreach (PlacedItem p in sim.Furniture.ToList())
            {
                if (!p.Def.IsMachine || p.Def.Fixed) continue;
                if (p.Def.Machine == FurnitureDef.MachineGrill && !firstGrill) continue;   // step 3.4: a bought second copy stays where it was put
                if (p.Def.Machine == FurnitureDef.MachineFryer && !firstFryer) continue;
                if (p.Def.Machine == FurnitureDef.MachineGrill) firstGrill = false;
                if (p.Def.Machine == FurnitureDef.MachineFryer) firstFryer = false;
                if (p.Def.Machine == FurnitureDef.MachineGrill) sim.Move(p.Uid, -0.75, 1.0);
                else if (p.Def.Machine == FurnitureDef.MachineFryer) sim.Move(p.Uid, 1.5, 1.0);
                else if (p.Def.Machine == FurnitureDef.MachineDrinks) sim.Move(p.Uid, 0.5, 1.25);
            }
        }

        private static readonly bool Delivery = Environment.GetEnvironmentVariable("DELIVERY") == "1";   // step 4.3: the app is on from the first restaurant morning

        private static readonly string OwnerPath = Environment.GetEnvironmentVariable("SKILLS") ?? "";   // step 5B.1: chef | host | tycoon = the whole path from day 25 (ty2 only shows with DELIVERY=1)

        /// <summary>Step 5B.1: the signature dish is the food main on the menu that sold best today.</summary>
        private static void PickSignature(Simulation sim, DayReport r)
        {
            if (!sim.OwnerHas(OwnerCatalog.Chef5)) return;
            string best = sim.SignatureChoices().Where(id => Catalog.Item(id).Kind == "main")
                .OrderByDescending(id => { int n; r.SoldByItem.TryGetValue(id, out n); return n; }).FirstOrDefault();
            if (best != null) sim.State.Owner.Signature = best;
        }

        private static void PrintDelivery(Dictionary<string, Cell[]> cells, string[] places)
        {
            Console.WriteLine("Delivery " + (Delivery ? "on" : "off") + " (rented streets). Profit = sales - 25% fee - food at cost (the day's food cost share of sales).");
            Console.WriteLine("street".PadRight(11) + "window  orders/day  sales/day  delivery profit/day  late %  missed/day  cancelled/day  end rating  walk-in served/day  total served/day  profit/day");
            foreach (string p in places.Where(x => x != "corner"))
                for (int w = 0; w < Windows.Length; w++)
                {
                    Cell c = cells[p][w];
                    Console.WriteLine(p.PadRight(11) + (Windows[w][0] + "-" + Windows[w][1]).PadRight(8) + c.PerDay(c.Orders).ToString("0.0").PadLeft(10) + c.PerDay(c.DSales).ToString("0.0").PadLeft(11)
                        + c.PerDay(c.DSales - c.DFees - c.DFood).ToString("0.0").PadLeft(21) + (100.0 * c.Late / Math.Max(1, c.Orders)).ToString("0.0").PadLeft(8) + c.PerDay(c.Missed).ToString("0.0").PadLeft(12)
                        + c.PerDay(c.Cancelled).ToString("0.0").PadLeft(15) + (c.Rating / Math.Max(1, c.RatingN)).ToString("0.00").PadLeft(12) + c.PerDay(c.WalkIn).ToString("0.0").PadLeft(20)
                        + c.PerDay(c.Served).ToString("0.0").PadLeft(18) + c.PerDay(c.Profit).ToString("0.0").PadLeft(12));
                }
        }

        private static int CityMain(int seeds)
        {
            string only = Environment.GetEnvironmentVariable("CITYPLACES");   // e.g. "station,theatre": only these streets
            string[] places = only != null ? only.Split(',') : Catalog.Neighbourhoods.Select(p => p.Id).ToArray();
            string tweak = Environment.GetEnvironmentVariable("CITYTRAFFIC");   // e.g. "office=1.6,park=1.4": try other Traffic numbers without editing the catalogue
            if (tweak != null) foreach (string kv in tweak.Split(',')) { string[] a = kv.Split('='); Catalog.Place(a[0]).Traffic = double.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture); }
            Dictionary<string, Cell[]> cells = new Dictionary<string, Cell[]>();
            foreach (string p in places) cells[p] = Windows.Select(w => new Cell()).ToArray();
            for (uint seed = 1; seed <= seeds; seed++)
            {
                SaveState morning = PrepareMorning(seed * 7919 + 3);
                foreach (string p in places)
                    for (int w = 0; w < Windows.Length; w++) PlayArm(morning, p, Windows[w][0], Windows[w][1], cells[p][w]);
            }
            if (OwnerPath.Length > 0) Console.WriteLine("Owner skills: the whole " + OwnerPath + " path (step 5B.1)");
            Console.WriteLine("Kitchen layout: " + (Tidy ? "tidy (machines next to the pass)" : "default (as the shell comes)"));
            Console.WriteLine("Same player, " + PreDays + " days at the stand, then day 25 and " + PlayDays + " more days (" + seeds + " seeds). Profit/day = (cash at the end + deposit - cash before signing) / " + PlayDays + ", no furniture bought.");
            Console.WriteLine("window".PadRight(8) + string.Join("", places.Select(p => p.PadLeft(12))));
            for (int w = 0; w < Windows.Length; w++)
                Console.WriteLine((Windows[w][0] + "-" + Windows[w][1]).PadRight(8) + string.Join("", places.Select(p => cells[p][w].PerDay(cells[p][w].Profit).ToString("0.0").PadLeft(12))));
            Console.WriteLine("Profit/day excluding the one-time purchase (and guests/day):");
            for (int w = 0; w < Windows.Length; w++)
                Console.WriteLine((Windows[w][0] + "-" + Windows[w][1]).PadRight(8) + string.Join("", places.Select(p => (cells[p][w].PerDay(cells[p][w].Profit + cells[p][w].Capex).ToString("0.0") + "/" + cells[p][w].PerDay(cells[p][w].Served).ToString("0")).PadLeft(12))));
            PrintDelivery(cells, places);
            foreach (string p in places.Where(x => x != "corner"))
                for (int w = 0; w < Windows.Length; w++)
                    Console.WriteLine("rival " + p.PadRight(10) + (Windows[w][0] + "-" + Windows[w][1]).PadRight(6) + " days won-lost " + cells[p][w].Wins + "-" + cells[p][w].Losses + ", guests who crossed the road/day " + cells[p][w].PerDay(cells[p][w].Crossed).ToString("0.0"));
            PrintCuisine();
            foreach (KeyValuePair<string, int> kv in Labels.OrderByDescending(k => k.Value).Take(6)) Console.WriteLine("label at the end: " + kv.Key + " x" + kv.Value);
            Console.WriteLine();
            foreach (string p in places)
            {
                Cell[] c = cells[p];
                int best = 0, worst = 0;
                for (int w = 1; w < c.Length; w++) { if (c[w].Profit + c[w].Capex > c[best].Profit + c[best].Capex) best = w; if (c[w].Profit + c[w].Capex < c[worst].Profit + c[worst].Capex) worst = w; }
                foreach (int w in new[] { best, worst })
                {
                    Cell x = c[w];
                    Console.WriteLine(p.PadRight(10) + (w == best ? " best " : " worst") + " " + (Windows[w][0] + "-" + Windows[w][1]).PadRight(6)
                        + " profit/day " + x.PerDay(x.Profit).ToString("0.0").PadLeft(7) + "  sales/day " + x.PerDay(x.Sales).ToString("0.0").PadLeft(6) + "  after 22:00 " + x.PerDay(x.LateSales).ToString("0.0").PadLeft(6) + "  before 15:00 " + x.PerDay(x.EarlySales).ToString("0.0").PadLeft(6) + "  served/day " + x.PerDay(x.Served).ToString("0.0").PadLeft(6)
                        + "  excl. one-time purchase " + x.PerDay(x.Profit + x.Capex / Math.Max(1, x.N) * x.N).ToString("0.0").PadLeft(7) + "  wages/day " + x.PerDay(x.Wages).ToString("0.0").PadLeft(6) + "  cogs/day " + x.PerDay(x.Cogs).ToString("0.0").PadLeft(6) + "  rent after wk1/day " + x.PerDay(x.Rent).ToString("0.0").PadLeft(5) + "  bankrupt " + x.Bankrupt + "/" + x.N);
                }
            }
            return 0;
        }

        /// <summary>Plays the first 24 days (the player's normal routine) and returns the save of the morning of day 25.</summary>
        private static SaveState PrepareMorning(uint seed)
        {
            Simulation sim = Market(Simulation.NewGame(seed));
            sim.EndTutorial();
            for (int d = 1; d <= PreDays; d++)
            {
                Routine(sim, true);
                RunDay(sim);
                Evening(sim, true);
                Restock(sim);
                if (!sim.StartNextDay()) { sim.ClearOrder(); sim.StartNextDay(); }
            }
            return JsonConvert.DeserializeObject<SaveState>(JsonConvert.SerializeObject(sim.MorningSnapshot));
        }

        /// <summary>The morning routine of the Normal player: buy equipment, run a job ad while there is room.</summary>
        private static void Routine(Simulation sim, bool team)
        {
            Buy(sim);
            if (team && sim.Staff.PendingAdId == "" && sim.Staff.Applicants.Count == 0 && sim.TeamCount < sim.TeamMax && sim.Cash > 60)
                sim.RunAd(sim.Cash > 220 ? StaffCatalog.AdPaper : StaffCatalog.AdWindow);
        }

        /// <summary>The midnight routine: raises, promotions and hiring (only while <paramref name="team"/>), schedule, long hours, restock.</summary>
        private static void Evening(Simulation sim, bool team)
        {
            foreach (Employee e in sim.State.Staff.People.ToList())
            {
                if (e.IsRelative) continue;
                if (e.RaiseAsk > 0) sim.AcceptRaise(e.Id);
                if (team && e.Title == "" && !sim.AtRestaurant)
                {
                    if (sim.PromoteBlockReason(e.Id, Balance.Growth.TitleHead) == null) sim.Promote(e.Id, Balance.Growth.TitleHead);
                    else if (sim.PromoteBlockReason(e.Id, Balance.Growth.TitleLead) == null) sim.Promote(e.Id, Balance.Growth.TitleLead);
                }
            }
            if (sim.Cash > 150) sim.SetCloseHour(24);
            while (team && sim.Staff.Applicants.Count > 0 && sim.TeamCount < sim.TeamMax && (!Full || !sim.AtRestaurant || sim.TeamCount < TeamCap) && sim.Cash > 150)
            {
                Employee best = sim.Staff.Applicants.OrderByDescending(e => (e.Cook + e.Service) - e.Wage * 0.5).First();
                if (!sim.Hire(best.Id)) break;
            }
            Fill(sim);
            if (sim.Cash > 150) sim.SetCloseHour(sim.MaxCloseHour);
        }

        /// <summary>The sensible player reacts to a full line: when many people walk on because the line is long, prices go up a step; when it is quiet they come down.</summary>
        private static bool Pricing_ = Environment.GetEnvironmentVariable("NOPRICE") == null;

        private static void AdjustPrices(Simulation sim, DayReport r)
        {
            double share = r.LineTooLong / (double)Math.Max(1, r.Served + r.LineTooLong);
            int step = share > 0.20 ? 1 : share < (Full && sim.AtRestaurant && sim.HasTill2 ? DownShare : 0.07) ? -1 : 0;
            if (step == 0) return;
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef m = Catalog.Items[i];
                if (!sim.OwnsItem(m.Id) || m.OnlyIn != null) continue;
                if (FineMenu && m.Cuisine == Catalog.Chef) continue;   // step 5.3: priced in FineDay
                double now = sim.State.Prices.Get(m.Id), fair = m.DefaultPrice;
                if (step > 0 && now >= fair * 1.5) continue;
                if (step < 0 && now <= fair) continue;   // never below the usual price
                sim.StepPrice(m.Id, step);
            }
        }

        private static void PlayArm(SaveState morning, string place, int open, int close, Cell cell)
        {
            Simulation sim = Market(Simulation.FromSave(JsonConvert.DeserializeObject<SaveState>(JsonConvert.SerializeObject(morning))));
            if (OwnerPath.Length > 0) sim.State.Owner.Skills.AddRange(OwnerCatalog.Skills.Where(k => k.Path == OwnerPath).Select(k => k.Id));   // step 5B.1: no points needed
            cell.N++;
            double cashBefore = 0;
            bool rented = place != "corner";
            bool fineSeen = false;
            for (int d = PreDays + 1; d <= PreDays + 1 + PlayDays; d++)
            {
                Routine(sim, Full && rented);
                if (Tidy && sim.AtRestaurant) { if (Full) { cell.Capex += BuyFull(sim); cashBefore += Gift; Gift = 0; } TidyKitchen(sim); }
                if (sim.AtRestaurant && (Menu != "american" || WalkIn)) { Gift = 0; cell.Capex += BuyCuisine(sim); cashBefore += Gift; Gift = 0; }   // step 3.8: the cuisine's machines and recipes
                if (FineMenu && sim.AtRestaurant) { Gift = 0; cell.Capex += FineDay(sim); cashBefore += Gift; Gift = 0; }   // step 5.3
                AddOwn(sim);   // step 6.14: only in the owndish mode
                if (Delivery && sim.AtRestaurant && !sim.DeliveryOn) sim.SetDeliveryOn(true);
                if (Kids && sim.AtRestaurant && !sim.State.Needs.KidsMenu) sim.SetKidsMenu(true);   // step 5B.3
                RunDay(sim);
                DayReport r = sim.LastReport;
                if (OwnArmSold != null && d > PreDays + 1) foreach (KeyValuePair<string, int> kv in r.SoldByItem) { int was; OwnArmSold.TryGetValue(kv.Key, out was); OwnArmSold[kv.Key] = was + kv.Value; }
                PickSignature(sim, r);   // step 5B.1
                if (DayProfits != null) { DayProfits.Add(sim.ProfitToday); PickMasterySignature(sim); MasteryMastered = sim.MasteryFoodsAtLeast(MasteryState.MaxLevel); }   // step 11.2
                if (Environment.GetEnvironmentVariable("CITYTRACE") == place && open == (Environment.GetEnvironmentVariable("TRACEOPEN") == "9" ? 9 : 7) && close == (Environment.GetEnvironmentVariable("TRACEOPEN") == "9" ? 18 : 24))
                    Console.WriteLine(place + " d" + d + " passers " + r.Passersby + " served " + r.Served + " tooLong " + r.LineTooLong + " leftInLine " + r.LeftInLine + " soldOut " + r.SoldOut + " sales " + r.Sales.ToString("0") + " dog $" + sim.State.Prices.Get(Catalog.HotDog) + " rating " + r.AverageRating.ToString("0.00") + " rep " + r.Reputation.ToString("0.00") + " event " + sim.TodayEvent.Id + " groups " + r.TableGroups + " noTable " + r.GroupsNoTable + " gaveUp " + r.GroupsGaveUp + " seats " + sim.State.Furniture.SeatCount + " wages " + r.Wages.ToString("0") + " w2 " + r.Window2Served + " team " + sim.TeamCount + "/" + sim.TeamMax + " wHours " + Enumerable.Range(0, Schedule.Hours).Count(h => sim.State.Staff.Schedule.At(Stations.Waiter1, h) != "") + " walkersNoon " + sim.WalkerFactor().ToString("0.0") + RivalTrace(sim, place));
                if (Environment.GetEnvironmentVariable("SCHEDTRACE") == place && open == (Environment.GetEnvironmentVariable("TRACEOPEN") == "9" ? 9 : 7) && close == (Environment.GetEnvironmentVariable("TRACEOPEN") == "9" ? 18 : 24) && d == PreDays + 4) Console.WriteLine(string.Join("\n", Stations.Every.Select(st => st.PadRight(10) + string.Join("", Enumerable.Range(0, Schedule.Hours).Select(h => sim.State.Staff.Schedule.At(st, h) == "" ? "." : "#")))) + " wages " + r.Wages + " team " + sim.TeamCount);
                if (d > PreDays + 1)
                {
                    cell.Served += r.Served; cell.Sales += r.Sales; cell.LateSales += LateSales; cell.EarlySales += EarlySales; cell.Wages += r.Wages; cell.Cogs += r.StockUsedAtCost; cell.Rent += r.Rent;
                    cell.WalkIn += r.Served - r.DeliveryOrders; cell.Orders += r.DeliveryOrders; cell.DSales += r.DeliverySales; cell.DFees += r.AppFees;
                    cell.DFood += r.Sales > 0 ? r.DeliverySales * r.StockUsedAtCost / r.Sales : 0;
                    cell.Crossed += r.WentToRival;
                    cell.Late += r.DeliveryLate; cell.Missed += r.DeliveryMissed; cell.Cancelled += r.DeliveryCancelled;
                }
                if (sim.IsGameOver) { cell.Bankrupt++; return; }
                if (d > PreDays + 1) { bool had = fineSeen; CountLabel(sim); fineSeen = fineSeen || sim.FineDining; if (fineSeen && !had) FineFirst.Add(d - PreDays - 1); }
                Evening(sim, Full && rented);
                if (Pricing_) AdjustPrices(sim, r);
                if (d == PreDays + 1)
                {
                    sim.State.ChaptersCompleted = Math.Max(sim.State.ChaptersCompleted, rented ? Catalog.Place(place).UnlockChapters : 3);
                    if (sim.CashNotCountingLoans < Balance.City.SignCost + 200) sim.State.Wallet.Cash += Balance.City.SignCost + 200 - sim.CashNotCountingLoans;   // make sure they can sign
                    cashBefore = sim.Cash;
                    if (rented && !sim.RentRestaurant(place, false)) throw new Exception("rent refused: " + sim.CityRentReason(place));
                }
                sim.SetOpenHour(open); Fill(sim); sim.SetCloseHour(close);   // the arm's opening window
                Restock(sim);
                RestockCuisine(sim);   // step 3.8
                if (d == PreDays + 1 + PlayDays) break;
                if (!sim.StartNextDay()) { sim.ClearOrder(); sim.StartNextDay(); }
            }
            if (rented) { cell.Rating += sim.AppRating; cell.RatingN++; StreetRival rv = sim.StreetRivals.OnStreet(place); if (rv != null) { cell.Wins += rv.Wins; cell.Losses += rv.Losses; } }
            cell.Profit += sim.Cash + (rented ? sim.City.Deposit : 0) - cashBefore;
            if (rented) { string k = (sim.KnownAsName ?? "none") + " " + sim.CuisineShareText(); int lc; Labels.TryGetValue(k, out lc); Labels[k] = lc + 1; }
        }

        /// <summary>Step 4.9: why the day was won or lost against the street's rival.</summary>
        private static string RivalTrace(Simulation sim, string place)
        {
            StreetRival r = sim.StreetRivals.OnStreet(place);
            return r == null || !r.HasLast ? "" : " | rival " + (r.LastWon ? "won" : "lost") + " mine " + r.LastMine.ToString("0.00") + " theirs " + r.LastTheirs.ToString("0.00") + " my price level " + sim.MyPriceLevel.ToString("0.00") + " theirs " + r.LastLevel.ToString("0.00");
        }

        private static readonly Dictionary<string, int> Labels = new Dictionary<string, int>();
    }
}
