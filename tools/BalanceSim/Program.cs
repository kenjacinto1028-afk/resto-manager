using System;
using System.Collections.Generic;
using System.Linq;
using Cafe.Core;

namespace BalanceSim
{
    /// <summary>
    /// Step 2.6 balance pass (Opus). Plays 60-day games with three "player styles" on many seeds and
    /// prints averages for the Phase 2 systems: staff growth, deals, supplier loyalty, spoilage, inspector.
    /// Run: dotnet run --project tools/BalanceSim [-- days seeds]
    /// </summary>
    internal static partial class Program
    {
        private static bool Stamp = Environment.GetEnvironmentVariable("NOSTAMP") == null;
        private static bool Trace = Environment.GetEnvironmentVariable("TRACE") != null;
        private static readonly bool NoMarket = Environment.GetEnvironmentVariable("MARKET") == "0";   // step 5B.2: freeze supplier prices, to compare
        private static readonly bool NoNeeds = Environment.GetEnvironmentVariable("NEEDS") == "0";   // step 5B.3: nobody has a need, to compare
        private static readonly bool Kids = Environment.GetEnvironmentVariable("KIDS") == "1";        // step 5B.3: the kids' menu is on
        // step 8.1: STORIES=on answers every story card with its first choice, STORIES=cheap with the cheapest; unset = cards are left (same as no stories).
        private static readonly string Stories = Environment.GetEnvironmentVariable("STORIES") ?? "";
        private static readonly bool Friends = Environment.GetEnvironmentVariable("FRIENDS") == "1";   // stress test: Chapter 3 done and every regular at 5 hearts from day 1
        private static int _cards;

        private static void AnswerStory(Simulation sim)
        {
            if (Stories.Length == 0 || sim.StoryCardNow == null) return;
            StoryCardView v = sim.StoryCardNow;
            StoryCard c = StoryCards.Card(v.Card);
            int factor = StoryCards.SizeFactor(sim.State.UnlockChapters), pick = -1;
            for (int i = 0; i < v.Options.Count; i++)
                if (v.Options[i].DisabledReason == null && (pick < 0 || (Stories == "cheap" && StoryCards.Money(c, i, factor) > StoryCards.Money(c, pick, factor)))) pick = i;
            if (sim.ChooseStory(pick)) _cards++;
            sim.CloseStory();
        }

        private static Simulation Market(Simulation s) { if (NoMarket) s.State.Market.Frozen = true; if (NoNeeds) s.State.Needs.Frozen = true; return s; }
        private enum Style { Normal, Deals, Stingy }

        private sealed class Stats
        {
            public int Games, Bankrupt;
            public double Served, Cash14, Cash30, Cash60, Wages, Sales;
            public double Ch1Day, Ch2Day, Ch3Day; public int Ch1N, Ch2N, Ch3N;
            public double MoraleSum; public int MoraleN;
            public int Burnouts, Quits, Sick, LevelUps, RaisesAsked, Promotions, Rested;
            public double StressPeak;
            public double SpoiledCost, StockCost; public int Spoiled;
            public int SoldOutDays, CoolerTight;
            public int Combos, FreeMeals; public double FreeWorth;
            public int BadBatches;
            public Dictionary<string, int> Grades = new Dictionary<string, int>();
            public double BulkLevel; public double TeamEnd;
            public double PerDayServedLate; public int LateN;   // days 31-60
        }

        private static int Main(string[] args)
        {
            ModeRules.ChecksWithoutTips = Environment.GetEnvironmentVariable("TIPS") == "0";   // tips all day: play without them, to compare
            if (args.Length > 0 && args[0] == "city") return CityMain(args.Length > 1 ? int.Parse(args[1]) : 3);   // step 3.2: restaurant arms
            if (args.Length > 0 && args[0] == "truck") return TruckMain(args.Length > 1 ? int.Parse(args[1]) : 20);   // step 4.9: truck trips
            if (args.Length > 0 && args[0] == "sites") return SitesMain(args.Length > 1 ? int.Parse(args[1]) : 2);   // step 5.1: a second restaurant
            if (args.Length > 0 && args[0] == "franchise") return FranchiseMain(args.Length > 1 ? int.Parse(args[1]) : 200);   // step 5.5: the franchise night
            if (args.Length > 0 && args[0] == "empire") return EmpireMain(args.Length > 1 ? int.Parse(args[1]) : 6, args.Length > 2 ? int.Parse(args[2]) : 240);   // step 5.6: the whole game
            if (args.Length > 0 && args[0] == "story") return StoryMain(int.Parse(args[1]), args.Length > 2 ? int.Parse(args[2]) : 180);   // the whole story as a player meets it, one seed per process
            if (args.Length > 0 && args[0] == "world") return EmpireMain(args.Length > 1 ? int.Parse(args[1]) : 3, args.Length > 2 ? int.Parse(args[2]) : 400, true);   // step 9.5: and on to the five cities
            if (args.Length > 0 && args[0] == "challenge") return ChallengeMain(args.Length > 1 ? int.Parse(args[1]) : 5);   // step 7.3
            if (args.Length > 0 && args[0] == "owndish") { bool all = args.Length > 1 && args[1] == "all"; int at = all ? 2 : 1; return OwnDishMain(args.Length > at ? int.Parse(args[at]) : all ? 12 : 24, all); }   // step 6.14
            if (args.Length > 0 && args[0] == "owndish-worker") return OwnDishWorker(uint.Parse(args[1]), int.Parse(args[2]));
            if (args.Length > 0 && args[0] == "mastery") return MasteryMain(args.Length > 1 ? int.Parse(args[1]) : 32);   // step 11.2
            if (args.Length > 0 && args[0] == "mastery-worker") return MasteryWorker(args[1] == "1", int.Parse(args[2]), int.Parse(args[3]));
            if (args.Length > 0 && args[0] == "staff") return StaffMain(args.Length > 1 ? int.Parse(args[1]) : 40, args.Length > 2 ? int.Parse(args[2]) : 56);   // step 8.3
            if (args.Length > 0 && args[0] == "marco") return MarcoMain(args.Length > 1 ? int.Parse(args[1]) : 40);   // step 8.4
            if (args.Length > 0 && args[0] == "pet") return PetMain(args.Length > 1 ? int.Parse(args[1]) : 20, args.Length > 2 ? int.Parse(args[2]) : 28);   // step 8.8
            if (args.Length > 0 && args[0] == "cookoff") return CookOffMain(args.Length > 1 ? int.Parse(args[1]) : 20, args.Length > 2 ? int.Parse(args[2]) : 224);   // step 8.7
            if (args.Length > 0 && args[0] == "stories") return StoriesMain(args.Length > 1 ? int.Parse(args[1]) : 100, args.Length > 2 ? int.Parse(args[2]) : 56);   // step 8.1
            if (args.Length > 0 && args[0] == "rush") return RushMain(args.Length > 1 ? int.Parse(args[1]) : 8, args.Length > 2 ? int.Parse(args[2]) : 24);   // step 11.1
            if (args.Length > 0 && args[0] == "rush-worker") return RushWorker(args[1], int.Parse(args[2]), int.Parse(args[3]));
            if (args.Length > 0 && args[0] == "tips") return TipsMain(args.Length > 1 ? int.Parse(args[1]) : 8);   // tips all day
            if (args.Length > 0 && args[0] == "tips-worker") return TipsWorker(int.Parse(args[1]), int.Parse(args[2]), int.Parse(args[3]));
            if (args.Length > 0 && args[0] == "trips") return TripsMain(args.Length > 1 ? int.Parse(args[1]) : 16, args.Length > 2 ? int.Parse(args[2]) : 28);   // step 11.3
            if (args.Length > 0 && args[0] == "trips-worker") return TripsWorker(int.Parse(args[1]), args.Length > 2 ? int.Parse(args[2]) : 28);   // one seed, to run side by side
            int days = args.Length > 0 ? int.Parse(args[0]) : 60;
            int seeds = args.Length > 1 ? int.Parse(args[1]) : 8;
            foreach (Style st in new[] { Style.Normal, Style.Deals, Style.Stingy })
            {
                Stats s = new Stats();
                for (uint seed = 1; seed <= seeds; seed++) Play(st, seed * 7919 + 3, days, s);
                Print(st, s, days);
            }
            return 0;
        }

        private static void Play(Style style, uint seed, int days, Stats s)
        {
            Simulation sim = Market(Simulation.NewGame(seed));
            sim.EndTutorial();
            if (TeamOf > 0) { sim.Mode.Rules.Stories = BondsOn; sim.State.ChaptersCompleted = 3; }
            Dictionary<string, int> sold = new Dictionary<string, int>();
            int prevChapters = 0;
            bool combosSet = false;
            s.Games++;
            for (int d = 1; d <= days; d++)
            {
                if (Friends) BefriendAll(sim);
                if (CookOffArm != null) EnterCookOff(sim);
                Buy(sim);
                if (sim.Staff.PendingAdId == "" && sim.Staff.Applicants.Count == 0 && sim.TeamCount < sim.TeamMax && sim.Cash > 60 && (TeamOf == 0 || sim.State.Staff.People.Count < TeamOf))
                    sim.RunAd(sim.Cash > 220 ? StaffCatalog.AdPaper : StaffCatalog.AdWindow);
                if (style == Style.Deals && sim.DealsBlockReason() == null)
                {
                    if (!sim.State.Deals.StampOn && Stamp) sim.SetStampCard(true);
                    if (!combosSet && sim.HasFryer && sim.AddCombo(Catalog.HotDog, true, true))
                    {
                        sim.SetComboPrice(0, Math.Round(sim.ComboTotal(sim.State.Deals.Combos[0]) * 0.9 * 4) / 4);
                        combosSet = true;
                    }
                }
                if (MarcoEnding != null && d == MarcoFromDay)   // step 8.4: the ending was chosen yesterday
                {
                    if (!sim.State.Rival.Active) MarcoLate++;
                    _marcoCash = sim.Cash;
                    if (MarcoEnding != "")
                    {
                        sim.State.Stories.Done.Add(new StoryDone { Card = "marco_4", Option = 0, Day = sim.Day - 1 });
                        sim.State.Stories.MarcoEnd = MarcoEnding;
                    }
                }
                if (_rushPaired) RushDay(sim);   // step 11.1
                RunDay(sim);
                DayReport r = sim.LastReport;
                if (DayProfits != null) { DayProfits.Add(sim.ProfitToday); PickMasterySignature(sim); MasteryMastered = sim.MasteryFoodsAtLeast(MasteryState.MaxLevel); }   // step 11.2
                _income += r.Sales + r.Tips + r.ExtraIncome + r.TruckSales + r.SiteSales;

                s.Served += r.Served;
                if (MarcoEnding != null && d >= MarcoFromDay) { _marcoServed += r.Served; _marcoSales += r.Sales; _marcoShare += r.MarcoShare; }
                if (d > 30) { s.PerDayServedLate += r.Served; s.LateN++; }
                s.Wages += r.Wages; s.Sales += r.Sales;
                s.Spoiled += r.SpoiledPortions; s.SpoiledCost += r.SpoiledCost; s.StockCost += r.RestockPaidLastNight;
                if (r.SoldOut > 0) s.SoldOutDays++;
                s.Combos += r.CombosTotal; s.FreeMeals += r.FreeMeals; s.FreeWorth += r.FreeWorth;
                if (r.Inspection != null) { int g; s.Grades.TryGetValue(r.Inspection.Grade, out g); s.Grades[r.Inspection.Grade] = g + 1; }
                foreach (string line in r.StaffLines)
                {
                    string l = line.ToLowerInvariant();
                    if (l.Contains("burned out")) s.Burnouts++;
                    if (l.Contains("notice")) s.Quits++;
                    if (l.Contains("sick")) s.Sick++;
                    if (l.Contains("got better") || l.Contains("level")) s.LevelUps++;
                    if (l.Contains("raise")) s.RaisesAsked++;
                    if (l.Contains("promot")) s.Promotions++;
                }
                foreach (Employee e in sim.State.Staff.People)
                {
                    if (e.IsRelative) continue;
                    s.MoraleSum += e.Morale; s.MoraleN++;
                    s.StressPeak = Math.Max(s.StressPeak, e.Stress);
                    if (e.Resting) s.Rested++;
                }
                if (Trace && seed == 7922) Console.WriteLine(style + " d" + d + " cash " + F(sim.Cash) + " sales " + F(r.Sales) + " wages " + F(r.Wages) + " served " + r.Served + " team " + sim.TeamCount + " wage/h " + string.Join(",", sim.State.Staff.People.Select(e => e.Wage.ToString("0.00") + e.Title)) + " open " + sim.Clock.OpenMinute/60 + "-" + sim.Clock.CloseMinute/60 + " stock " + F(r.RestockPaidLastNight) + " other " + F(r.OtherSpending+r.AdsAndEquipment) + " soldout " + r.SoldOut + " left " + string.Join(",", r.StockLeft.Where(k=>k.Value>0||sim.OwnsItem(k.Key)).Select(k=>k.Key+":"+k.Value)) + " sold " + string.Join(",", r.SoldByItem.Select(k=>k.Key+":"+k.Value)) + " owns fryer " + sim.HasFryer);
                if (d == 14) s.Cash14 += sim.Cash;
                if (d == 30) s.Cash30 += sim.Cash;
                int ch = sim.State.ChaptersCompleted;
                for (int k = prevChapters + 1; k <= ch; k++)
                {
                    if (k == 1) { s.Ch1Day += d; s.Ch1N++; }
                    if (k == 2) { s.Ch2Day += d; s.Ch2N++; }
                    if (k == 3) { s.Ch3Day += d; s.Ch3N++; }
                }
                prevChapters = ch;
                if (sim.IsGameOver) { s.Bankrupt++; if (CookOffArm != null) Console.WriteLine("  bankrupt: seed " + seed + ", day " + d + ", cash " + F(sim.Cash) + ", last entry fee " + sim.CookOff.Fee + ", cook-offs " + sim.CookOff.History.Count); return; }

                // night: people, then the order
                foreach (Employee e in sim.State.Staff.People.ToList())
                {
                    if (e.IsRelative) continue;
                    if (e.RaiseAsk > 0) { if (style == Style.Stingy) sim.DeclineRaise(e.Id); else sim.AcceptRaise(e.Id); }
                    if (style == Style.Stingy) sim.SetRestSetting(e.Id, Balance.Growth.RestManual);
                    if (style != Style.Stingy && e.Title == "")
                    {
                        if (sim.PromoteBlockReason(e.Id, Balance.Growth.TitleHead) == null) { sim.Promote(e.Id, Balance.Growth.TitleHead); s.Promotions++; }
                        else if (sim.PromoteBlockReason(e.Id, Balance.Growth.TitleLead) == null) { sim.Promote(e.Id, Balance.Growth.TitleLead); s.Promotions++; }
                    }
                }
                if (sim.Cash > 150) sim.SetCloseHour(24);
                while (sim.Staff.Applicants.Count > 0 && sim.TeamCount < sim.TeamMax && sim.Cash > 150 && (TeamOf == 0 || sim.State.Staff.People.Count < TeamOf))
                {
                    Employee best = sim.Staff.Applicants.OrderByDescending(e => (e.Cook + e.Service) - e.Wage * 0.5).First();
                    if (!sim.Hire(best.Id)) break;
                }
                sim.AutoFillSchedule();
                if (sim.Cash > 150) sim.SetCloseHour(sim.MaxCloseHour);
                if (Restock(sim)) s.CoolerTight++;
                if (Friends) BefriendAll(sim);
                if (!sim.StartNextDay()) { sim.ClearOrder(); sim.StartNextDay(); }
                if (sim.PendingMoment != null && sim.PendingMoment.Id == MomentIds.BadBatch) s.BadBatches++;
            }
            _finalCash = sim.Cash;
            sim.BondCounts(out _friends, out _clashes);
            s.Cash60 += sim.Cash;
            s.BulkLevel += sim.SupplierLevel("bulk");
            s.TeamEnd += sim.TeamCount;
        }

        private static void BefriendAll(Simulation sim)
        {
            sim.State.ChaptersCompleted = Math.Max(3, sim.State.ChaptersCompleted);
            foreach (Regular r in sim.State.Regulars.All) r.Hearts = Balance.Regulars.MaxHearts;
        }

        private static int TeamOf;          // step 8.3: hire up to this many people (0 = as many as fit)
        private static bool BondsOn;

        /// <summary>Step 8.3: a team of six, with the friendships and staff cards and without them, on the same seeds.</summary>
        private static int StaffMain(int seeds, int days)
        {
            TeamOf = 6;
            foreach (bool on in new[] { false, true })
            {
                BondsOn = on;
                _cards = 0;
                Stats s = new Stats();
                double cash = 0, friends = 0, clashes = 0;
                for (uint seed = 1; seed <= seeds; seed++)
                {
                    _finalCash = 0;
                    Play(Style.Normal, seed * 7919 + 3, days, s);
                    cash += _finalCash;
                    friends += _friends; clashes += _clashes;
                }
                Console.WriteLine((on ? "with 8.3:   " : "without 8.3:") + " " + seeds + " games, " + days + " days: profit " + F(cash / seeds - Balance.Start.Cash) + ", average morale " + F(s.MoraleSum / Math.Max(1, s.MoraleN))
                    + ", team " + F(s.TeamEnd / seeds) + ", quits " + F(s.Quits / (double)seeds) + ", friends " + F(friends / seeds) + " pairs, clashes " + F(clashes / seeds) + ", cards " + F(_cards / (double)seeds) + ", bankrupt " + s.Bankrupt);
            }
            return 0;
        }

        private static int _friends, _clashes;

        private static string MarcoEnding;   // step 8.4: null = not a Marco run
        private const int MarcoFromDay = 15;
        private static int MarcoLate;
        private static double _marcoCash, _marcoServed, _marcoSales, _marcoShare;

        /// <summary>Step 8.4: each way Marco's story can end, over 28 days at the corner, on the same seeds. The $2,500 of the buy-out is not counted.</summary>
        private static int MarcoMain(int seeds)
        {
            foreach (string end in new[] { "", "partner", "closed", "fight" })
            {
                MarcoEnding = end;
                MarcoLate = 0;
                Stats s = new Stats();
                double profit = 0;
                _marcoServed = _marcoSales = _marcoShare = 0;
                for (uint seed = 1; seed <= seeds; seed++)
                {
                    _finalCash = 0;
                    Play(Style.Normal, seed * 7919 + 3, MarcoFromDay + 27, s);
                    profit += _finalCash - _marcoCash;
                }
                Console.WriteLine((end == "" ? "as before" : end).PadRight(10) + " " + seeds + " games, 28 days: profit " + F(profit / seeds) + ", sales " + F(_marcoSales / seeds) + ", served " + F(_marcoServed / seeds)
                    + ", Marco's share " + F(_marcoShare / seeds) + ", bankrupt " + s.Bankrupt + (MarcoLate > 0 ? ", Marco not yet open in " + MarcoLate : ""));
            }
            return 0;
        }

        /// <summary>Step 8.1 check 9: the normal bot over many seeds; run with STORIES unset, on and cheap and compare.</summary>
        private static int StoriesMain(int seeds, int days)
        {
            Stats s = new Stats();
            double cash = 0, sales = 0;
            int bankrupt = 0;
            for (uint seed = 1; seed <= seeds; seed++)
            {
                Stats one = new Stats();
                _finalCash = 0;
                Play(Style.Normal, seed * 7919 + 3, days, one);
                bankrupt += one.Bankrupt;
                cash += _finalCash; sales += one.Sales;
            }
            Console.WriteLine("STORIES=" + (Stories.Length == 0 ? "off" : Stories) + (Friends ? " FRIENDS" : "") + ": " + seeds + " games, " + days + " days: cash at end " + F(cash / seeds)
                + ", profit " + F(cash / seeds - Balance.Start.Cash) + ", sales " + F(sales / seeds) + ", cards answered " + F(_cards / (double)seeds) + "/game, bankrupt " + bankrupt);
            return 0;
        }

        private static double _finalCash, _income;

        private static bool? CookOffArm;   // step 8.7: null = not a cook-off run
        private static int _entered, _fees;
        private static readonly int[] _places = new int[4];

        private static void EnterCookOff(Simulation sim)
        {
            sim.State.ChaptersCompleted = Math.Max(Balance.CookOff.UnlockChapters, sim.State.ChaptersCompleted);
            if (CookOffArm != true || !sim.CookOffOpen || sim.CookOff.Entered) return;
            CookOffTheme theme = sim.CookOffThemeNow;
            foreach (Employee e in sim.CookOffCooks().OrderByDescending(x => x.Cook))
                foreach (MenuItemDef d in sim.CookOffDishes().OrderByDescending(x => theme.Fit(x)).ThenByDescending(x => sim.Avail(x.Id)))
                    if (sim.EnterCookOff(e.Id, d.Id)) { _entered++; _fees += sim.CookOff.Fee; return; }
        }

        private static void AnswerCookOff(Simulation sim)
        {
            CookOffView v = sim.CookOffNow;
            while (v.Stage < 2) sim.ChooseCookOff(0);
            _places[v.Place - 1]++;
            sim.CloseCookOff();
        }

        /// <summary>Step 8.7: the normal bot with Chapter 3 done, entering every cook-off and entering none, on the same seeds.</summary>
        private static int CookOffMain(int seeds, int days)
        {
            double[] income = new double[2], cash = new double[2];
            foreach (bool enter in new[] { false, true })
            {
                CookOffArm = enter;
                _income = 0;
                int bankrupt = 0;
                for (uint seed = 1; seed <= seeds; seed++)
                {
                    Stats one = new Stats();
                    _finalCash = 0;
                    Play(Style.Normal, seed * 7919 + 3, days, one);
                    bankrupt += one.Bankrupt;
                    cash[enter ? 1 : 0] += _finalCash / seeds;
                }
                income[enter ? 1 : 0] = _income / seeds;
                Console.WriteLine((enter ? "enters all: " : "enters none:") + " " + seeds + " games, " + days + " days: income " + F(income[enter ? 1 : 0]) + ", cash at end " + F(cash[enter ? 1 : 0]) + ", bankrupt " + bankrupt
                    + (enter ? ", entered " + F(_entered / (double)seeds) + "/game, fees " + F(_fees / (double)seeds) + ", places " + string.Join("/", _places) : ""));
            }
            Console.WriteLine("income " + F((income[1] / income[0] - 1) * 100) + "%, cash " + F((cash[1] / cash[0] - 1) * 100) + "%");
            return 0;
        }

        /// <summary>Step 8.8: a rented restaurant with a cook and a server, stock given, with no pet, a cat and a dog on the same seeds.</summary>
        private static int PetMain(int seeds, int days)
        {
            double none = 0;
            foreach (string kind in new[] { "", PetBook.Cat, PetBook.Dog })
            {
                double income = 0, mood = 0;
                long served = 0;
                int cards = 0;
                for (uint seed = 1; seed <= seeds; seed++)
                {
                    Simulation sim = Market(Simulation.NewGame(seed * 7919 + 3));
                    sim.EndTutorial();
                    sim.State.ChaptersCompleted = 3;
                    sim.State.Wallet.Cash = 20000;
                    PetDayRun(sim, ref cards);
                    if (!sim.RentRestaurant("park", false)) throw new Exception("rent refused: " + sim.CityRentReason("park", false));
                    sim.StartNextDay();
                    foreach (string station in new[] { Stations.Grill, Stations.Counter })
                    {
                        Employee e = new Employee { Id = "p" + station, Name = "Pat " + station, Role = "Cook", Personality = "Calm", Cook = 3, Service = 3, Charm = 3, Quirk = "", Wage = 8 };
                        sim.State.Staff.People.Add(e);
                        for (int h = 10; h < 18; h++) sim.State.Staff.Assign(station, h, e.Id, sim.HasFryer);
                        e.RestSetting = Balance.Growth.RestManual;
                    }
                    sim.State.Staff.MarkTodayDirty();
                    if (kind != "")
                    {
                        sim.State.Pet.RefusedCat = true;
                        if (!sim.GetPet(kind)) throw new Exception(sim.GetPetBlockReason());
                        sim.NamePet("Waffle", 0);
                    }
                    for (int d = 0; d < days; d++)
                    {
                        sim.State.Stock.Receive(Catalog.HotDog, 60, 3, 40);
                        sim.State.Stock.Receive(Catalog.Soda, 60, 3, 10);
                        sim.PetIt();
                        PetDayRun(sim, ref cards);
                        income += (sim.LastReport.Sales + sim.LastReport.ExtraIncome) / seeds;
                        served += sim.LastReport.Served;
                        if (d < days - 1) { sim.ClearOrder(); sim.State.Wallet.Cash = Math.Max(sim.Cash, 5000); if (!sim.StartNextDay()) throw new Exception("no next day"); }
                    }
                    mood += sim.State.Pet.Mood / (double)seeds;
                }
                if (kind == "") none = income;
                Console.WriteLine((kind == "" ? "no pet" : kind).PadRight(7) + " " + seeds + " games, " + days + " days: income " + F(income) + (kind == "" ? "" : " (" + F((income / none - 1) * 100) + "%)")
                    + ", served " + F(served / (double)seeds) + (kind == "" ? "" : ", mood at end " + F(mood) + ", pet cards " + F(cards / (double)seeds) + "/game"));
            }
            return 0;
        }

        private static void PetDayRun(Simulation sim, ref int cards)
        {
            for (int ticks = 0; sim.Phase == DayPhase.Open && ticks < 300000; ticks++)
            {
                if (sim.PendingMoment != null) sim.ChooseMoment(0);
                if (sim.StoryCardNow != null)
                {
                    if (sim.StoryCardNow.Arc != "pet") sim.SkipStory();
                    else { if (!sim.ChooseStory(0)) sim.ChooseStory(1); cards++; sim.CloseStory(); }
                }
                sim.Tick(0.1);
            }
        }

        private static readonly string[] BuyOrder = { Catalog.UpSign, Catalog.UpLemonade, Catalog.UpTable, Catalog.UpBurger, Catalog.UpFryer, "fridge2", Catalog.UpBin };

        private static void Buy(Simulation sim)
        {
            foreach (string id in BuyOrder)
            {
                UpgradeDef u = Catalog.Upgrade(id);
                if (sim.Owns(u.Id)) continue;
                if (sim.Cash - u.Price >= 100.0) sim.BuyUpgrade(u.Id);
                break;
            }
        }

        private static double LateSales;   // menu pack 8: what the last played day sold from 22:00
        private static double EarlySales;  // menu pack 9: and before 15:00

        private static void RunDay(Simulation sim)
        {
            if (_tipsPaired) TipsDay(sim);
            int ticks = 0;
            double before22 = 0, before15 = 0;
            while (sim.Phase == DayPhase.Open && ticks < 300000)
            {
                if (sim.PendingMoment != null) sim.ChooseMoment(0);
                AnswerStory(sim);
                if (sim.CookOffNow != null) AnswerCookOff(sim);
                if (sim.State.Clock.Hour < 22) before22 = sim.State.Ledger.Sales;
                if (sim.State.Clock.Hour < 15) before15 = sim.State.Ledger.Sales;
                sim.Tick(0.1);
                ticks++;
            }
            LateSales = sim.LastReport == null ? 0 : sim.LastReport.Sales - before22;
            EarlySales = before15;
        }

        private static readonly string[] OrderProducts = { "bulk_hotdog", "bulk_soda", "bulk_fries", "butcher_burger", "farm_lemons" };
        private static readonly Dictionary<string, int> Baseline = new Dictionary<string, int> { { "hotdog", 25 }, { "soda", 18 }, { "fries", 10 }, { "burger", 8 }, { "lemonade", 8 } };

        /// <summary>1.5 days of sales per item; if the cooler can't hold it all, every cooler item is cut by the same share. Returns true when the cooler forced a smaller order.</summary>
        private static bool Restock(Simulation sim)
        {
            DayReport r = sim.LastReport;
            sim.ClearOrder();
            Dictionary<string, int> need = new Dictionary<string, int>();
            int coolerNeed = 0;
            foreach (string pid in OrderProducts)
            {
                ProductDef p = Catalog.Product(pid);
                if (!sim.OwnsItem(p.ItemId)) continue;
                if (Focus && sim.AtRestaurant && Menu != "american" && Catalog.Item(p.ItemId).Cuisine == Catalog.American) continue;   // step 3.8: the focused player lets the classic food run out
                int soldN; r.SoldByItem.TryGetValue(p.ItemId, out soldN);
                int corn; if (p.ItemId == Catalog.HotDog && r.SoldByItem.TryGetValue(Catalog.CornDog, out corn)) soldN += corn;   // menu pack 10
                int usage = Math.Max(soldN, Baseline[p.ItemId]);
                if (r.SoldOut > 0) usage = (int)Math.Ceiling(usage * 1.3);
                int n = (int)Math.Ceiling(usage * 1.5) - sim.State.Stock.Qty(p.ItemId);
                if (n <= 0) continue;
                need[pid] = n;
                if (Simulation.UsesCooler(p.ItemId)) coolerNeed += n;
            }
            int room = sim.CoolerSize - sim.State.Stock.CoolerUsed(2);
            double scale = coolerNeed > room ? Math.Max(0, room) / (double)coolerNeed : 1.0;
            bool tight = scale < 1.0;
            foreach (KeyValuePair<string, int> kv in need)
            {
                ProductDef p = Catalog.Product(kv.Key);
                double n = Simulation.UsesCooler(p.ItemId) ? kv.Value * scale : kv.Value;
                int packs = Simulation.UsesCooler(p.ItemId) ? (int)Math.Floor(n / p.Portions) : (int)Math.Ceiling(n / p.Portions);
                if (packs == 0 && n > p.Portions * 0.4) packs = 1;
                if (packs > 0) sim.SetPacks(p.Id, packs);
            }
            int guard = 0;
            while (sim.OrderTotal() > sim.Cash && guard++ < 200)
            {
                ProductDef worst = null;
                foreach (string pid in OrderProducts)
                {
                    ProductDef p = Catalog.Product(pid);
                    if (sim.PacksOrdered(p.Id) > 0 && (worst == null || p.PackPrice * sim.PacksOrdered(p.Id) > worst.PackPrice * sim.PacksOrdered(worst.Id))) worst = p;
                }
                if (worst == null) break;
                sim.AddPacks(worst.Id, -1);
            }
            return tight;
        }

        private static string F(double v) { return v.ToString("0.0"); }

        private static void Print(Style st, Stats s, int days)
        {
            int n = s.Games, alive = n - s.Bankrupt;
            Console.WriteLine("=== " + st + " (" + n + " games, " + days + " days) ===");
            Console.WriteLine("bankrupt " + s.Bankrupt + "; served/day " + F(s.Served / (n * (double)days)) + " (days 31+: " + F(s.LateN > 0 ? s.PerDayServedLate / s.LateN : 0) + ")"
                + "; cash d14 " + F(s.Cash14 / n) + ", d30 " + F(s.Cash30 / n) + ", d60 " + F(alive > 0 ? s.Cash60 / alive : 0));
            Console.WriteLine("chapters: ch1 day " + F(s.Ch1N > 0 ? s.Ch1Day / s.Ch1N : 0) + " (" + s.Ch1N + "/" + n + "), ch2 day " + F(s.Ch2N > 0 ? s.Ch2Day / s.Ch2N : 0) + " (" + s.Ch2N + "), ch3 day " + F(s.Ch3N > 0 ? s.Ch3Day / s.Ch3N : 0) + " (" + s.Ch3N + ")");
            Console.WriteLine("wages share of sales " + F(100 * s.Wages / Math.Max(1, s.Sales)) + "%; team at end " + F(s.TeamEnd / (double)Math.Max(1, alive)));
            Console.WriteLine("staff per game: morale avg " + F(s.MoraleN > 0 ? s.MoraleSum / s.MoraleN : 0) + ", stress peak " + F(s.StressPeak) + ", burnouts " + F(s.Burnouts / (double)n) + ", quits " + F(s.Quits / (double)n) + ", sick " + F(s.Sick / (double)n)
                + ", level-ups " + F(s.LevelUps / (double)n) + ", raise lines " + F(s.RaisesAsked / (double)n) + ", promotions " + F(s.Promotions / (double)n) + ", rest-days " + F(s.Rested / (double)n));
            Console.WriteLine("stock: spoiled " + F(s.Spoiled / (double)n) + " portions/game ($" + F(s.SpoiledCost / n) + ", " + F(100 * s.SpoiledCost / Math.Max(1, s.StockCost)) + "% of stock bought); sold-out days " + F(s.SoldOutDays / (double)n) + "; cooler-limited nights " + F(s.CoolerTight / (double)n) + "; bad batches " + F(s.BadBatches / (double)n) + "; Bulk level at end " + F(s.BulkLevel / Math.Max(1, alive)));
            Console.WriteLine("deals: combos/day " + F(s.Combos / (n * (double)days)) + ", free meals/game " + F(s.FreeMeals / (double)n) + " ($" + F(s.FreeWorth / n) + ")");
            Console.WriteLine("inspections: " + string.Join(", ", s.Grades.OrderBy(k => k.Key).Select(k => k.Key + "=" + k.Value)));
            Console.WriteLine();
        }
    }
}
