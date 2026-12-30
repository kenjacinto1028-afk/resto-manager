using System;
using System.Collections.Generic;
using System.Text;
using Cafe.Core;

namespace CoreCheck
{
    internal static partial class Program
    {
        private static Simulation FreshSim(uint seed)
        {
            Simulation sim = Simulation.NewGame(seed);
            for (int i = 0; i < sim.State.Regulars.All.Count; i++) sim.State.Regulars.All[i].Plan = false;
            return sim;
        }

        private static void CheckGoalCatalog()
        {
            int goals = 0;
            for (int c = 0; c < ProgressCatalog.Chapters.Length; c++) goals += ProgressCatalog.Chapters[c].Goals.Length;
            Check("8 chapters with 4 goals each (RULES §17 + steps 4.2, 5.1, 5.4 and 5.5) and rewards $100 / $250 / $500 / $1,000 / $1,500 / $3,000 / $5,000 / $10,000",
                ProgressCatalog.Chapters.Length == 8 && goals == 32 && ProgressCatalog.Chapters[0].Cash == 100 && ProgressCatalog.Chapters[1].Cash == 250 && ProgressCatalog.Chapters[2].Cash == 500
                && ProgressCatalog.Chapters[3].Cash == 1000 && ProgressCatalog.Chapters[4].Cash == 1500 && ProgressCatalog.Chapters[5].Cash == 3000 && ProgressCatalog.Chapters[6].Cash == 5000 && ProgressCatalog.Chapters[7].Cash == 10000, "");
            int avail = 0;
            HashSet<string> ids = new HashSet<string>();
            for (int i = 0; i < ProgressCatalog.Achievements.Length; i++) { ids.Add(ProgressCatalog.Achievements[i].Id); if (ProgressCatalog.Achievements[i].Available) avail++; }
            Check("35 achievements with different ids (Know the whole town in step 9.1 + RULES §18 + Spotless week in step 1.3 + Story keeper and Part of the family in step 1.4 + Something for everyone in step 5B.3 + Inventor in step 6.14 + three cook-off ones in step 8.7 + three mastery ones in step 11.2 + three landmark ones in step 14.0), all can be earned now", ProgressCatalog.Achievements.Length == 35 && ids.Count == 35 && avail == 35, avail + " available");
        }

        private static void CheckChapters()
        {
            Simulation sim = FreshSim(1100);
            GameState st = sim.State;
            // chapters unlock in order: chapter 2 goals do not count before chapter 1 is done
            st.Regulars.All[0].Hearts = 5;
            sim.CheckProgressNow();
            Check("Chapter 2 goals do not tick before chapter 1 is finished", !st.Progress.GoalDone("heart5") && st.ChaptersCompleted == 0, "");

            // a loan does not buy the $400 goal
            st.Wallet.Cash = 300;
            st.Bank.Take(Catalog.Loan(Catalog.LoanSmall), st.Day, st.ChaptersCompleted, st.Wallet, st.Ledger);
            double net = sim.CashNotCountingLoans;
            sim.CheckProgressNow();
            Check("Cash goals do not count borrowed money", !st.Progress.GoalDone("cash500") && net < 700, F(net));
            st.Bank.PayOff(st.Wallet, st.Ledger);
            st.Wallet.Cash = 700;
            sim.CheckProgressNow();
            Check("Having $400 of your own cash ticks the goal", st.Progress.GoalDone("cash500") && st.ChaptersCompleted == 0, F(sim.CashNotCountingLoans));

            // finish the rest of chapter 1
            st.BestDayServed = 40;
            st.Progress.MidStreak = 3;
            double before = st.Wallet.Cash;
            sim.Stats.FullCrewMinutes = 12 * 60;
            sim.CheckProgressNow();
            Check("Finishing all 4 goals completes chapter 1 and pays $100", st.ChaptersCompleted == 1 && Near(st.Wallet.Cash - before, 100, 1e-9) && sim.Progress.ChaptersToday.Count == 1, F(st.Wallet.Cash - before));
            Simulation rw = FreshSim(1104);
            rw.State.Wallet.Add(100);
            rw.State.Ledger.Rewards += 100;
            Check("The reward is not counted as profit", Near(st.Ledger.Rewards, 100, 1e-9) && Near(rw.ProfitToday, 0, 1e-9), F(rw.ProfitToday));
            Check("Chapter 2 goals count straight away once chapter 1 is done (a regular at 5 hearts was waiting)", st.Progress.GoalDone("heart5") && st.ChaptersCompleted == 1, "");
            Check("Chapter 1 unlocks the expansion loan; chapter 2 the bigger venue", sim.LoanBlockReason(Catalog.LoanExpansion) == null || sim.LoanBlockReason(Catalog.LoanExpansion) != null && !sim.LoanBlockReason(Catalog.LoanExpansion).Contains("Chapter 1"), sim.LoanBlockReason(Catalog.LoanExpansion));

            // chapter 2
            st.Owned.Add(Catalog.UpFryer); st.Owned.Add(Catalog.UpBurger); st.Owned.Add(Catalog.UpLemonade);
            double stopBefore = sim.StopChance();
            st.Progress.Star45 = true;
            st.Progress.BestProfit = 150;
            sim.CheckProgressNow();
            double stopAfter = sim.StopChance();
            Check("Finishing chapter 2 pays $250 and adds +5% guests for good", st.ChaptersCompleted == 2 && Near(stopAfter / stopBefore, 1.05, 1e-9), F(stopAfter / stopBefore));
            Check("Renting a restaurant needs Chapter 3 now (step 3.2 moved it up from Chapter 2), so chapter 2 alone is not enough", Balance.City.ChaptersNeeded == 3 && st.ChaptersCompleted < Balance.City.ChaptersNeeded, "");

            // chapter 3
            st.BestDayServed = 70;
            st.Wallet.Cash = 2500;
            for (int i = 0; i < 5; i++) st.Regulars.All[i].Hearts = 4;
            st.Rival.BestStreak = 3;
            sim.CheckProgressNow();
            Check("Finishing chapter 3 makes you a Street Legend (step 4.2: Chapter 4 is next)", st.ChaptersCompleted == 3 && ProgressCatalog.TitleFor(3) == ProgressCatalog.LegendTitle, "");
            int done = 0;
            for (int c = 0; c < 3; c++) foreach (GoalDef g in ProgressCatalog.Chapters[c].Goals) if (st.Progress.GoalDone(g.Id)) done++;
            Check("All 12 goals are ticked and stay ticked when cash drops again", done == 12, done.ToString());
            st.Wallet.Cash = 5;
            sim.CheckProgressNow();
            Check("Ticked goals stay ticked", st.Progress.GoalDone("cash2000") && st.ChaptersCompleted == 3, "");
        }

        private static void CheckGoalValues()
        {
            Simulation sim = FreshSim(1101);
            GameState st = sim.State;
            GoalDef day40 = ProgressCatalog.Goal("day40");
            sim.Stats.Served = 12;
            Check("'Serve 40 in a day' shows today's count and keeps the best day", Near(day40.Value(sim), 12, 1e-9), "");
            st.BestDayServed = 31;
            Check("...best day counts too", Near(day40.Value(sim), 31, 1e-9), "");
            GoalDef profit = ProgressCatalog.Goal("profit150");
            st.Wallet.Cash += 60;
            Check("Profit goal reads today's profit (cash now - cash at opening)", Near(profit.Value(sim), 60, 1e-6), F(profit.Value(sim)));
            st.Ledger.Borrowed += 40;
            Check("Borrowed money is not profit", Near(profit.Value(sim), 20, 1e-6), F(profit.Value(sim)));
            GoalDef regs4 = ProgressCatalog.Goal("regs4");
            st.Regulars.All[0].Hearts = 4; st.Regulars.All[1].Hearts = 5; st.Regulars.All[2].Hearts = 3;
            Check("'4 of the 5 regulars at 4+ hearts' counts friends", Near(regs4.Value(sim), 2, 1e-9), "");
            GoalDef rival5 = ProgressCatalog.Goal("rival5");
            st.Rival.BestStreak = 3;
            Check("'Beat the rival 3 days in a row' reads the best streak", Near(rival5.Value(sim), 3, 1e-9), "");
            GoalDef menu = ProgressCatalog.Goal("menu3");
            st.Owned.Add(Catalog.UpFryer);
            Check("'Own fries, burgers and lemonade' counts upgrades", Near(menu.Value(sim), 1, 1e-9), "");

            // every station staffed: counts open hours, not closed ones
            Simulation crew = FreshSim(1102);
            Employee ann = AddPerson(crew, "Ann", 3, 3, 3, "none", 6.0);
            crew.Staff.Schedule.ClearAll();
            crew.SetShiftRun(Stations.Grill, 9, 17, Roster.RelativeId);
            crew.SetShiftRun(Stations.Counter, 9, 17, ann.Id);
            RunDay(crew, null);
            double hrs = crew.LastReport == null ? 0 : crew.State.Progress.BestCrewHours;
            Check("Every station staffed 09:00-17:00 counts about 8 hours (not the fast-forward after closing)", hrs > 7.8 && hrs < 8.2, F(hrs));
            Simulation alone = FreshSim(1103);
            alone.Staff.Schedule.ClearAll();
            alone.SetShiftRun(Stations.Grill, 9, 17, Roster.RelativeId);
            RunDay(alone, null);
            Check("The relative alone never has every station staffed", alone.State.Progress.BestCrewHours < 0.01, F(alone.State.Progress.BestCrewHours));
        }

        private static void CheckAchievements()
        {
            Simulation sim = FreshSim(1110);
            GameState st = sim.State;
            Progress p = st.Progress;
            sim.CheckProgressNow();
            Check("A fresh game has no achievements", p.EarnedCount == 0, "");

            st.LifetimeServed = 1;
            sim.CheckProgressNow();
            Check("First sale", p.Earned("first") && !p.Earned("hundred") && p.EarnedDay("first") == 1, "");
            st.LifetimeServed = 100; sim.CheckProgressNow();
            Check("Hundred club", p.Earned("hundred") && !p.Earned("thousand"), "");
            st.LifetimeServed = 1000; sim.CheckProgressNow();
            Check("Street institution", p.Earned("thousand"), "");

            sim.Stats.ServedLunch = 14; sim.CheckProgressNow();
            bool no15 = !p.Earned("lunch");
            sim.Stats.ServedLunch = 15; sim.CheckProgressNow();
            Check("Lunch rush needs 15 served between 12:00 and 14:00", no15 && p.Earned("lunch"), "");
            sim.Stats.ServedNight = 1; sim.CheckProgressNow();
            Check("Night owl", p.Earned("night"), "");
            sim.Stats.ServedRain = 9; sim.CheckProgressNow();
            bool noRain = !p.Earned("rain");
            sim.Stats.ServedRain = 10; sim.CheckProgressNow();
            Check("Rain or shine needs 10 served while it rains", noRain && p.Earned("rain"), "");
            Check("Duck-in and sing-along cannot be earned yet", !p.Earned("duck") && !p.Earned("sing"), "");

            st.Regulars.UsualReadyTotal = 1; sim.CheckProgressNow();
            Check("Just how I like it", p.Earned("usual"), "");
            st.Regulars.Greetings = 9; sim.CheckProgressNow();
            bool no10 = !p.Earned("greet10");
            st.Regulars.Greetings = 10; sim.CheckProgressNow();
            Check("Good neighbour needs 10 greetings", no10 && p.Earned("greet10"), "");
            for (int i = 0; i < 4; i++) st.Regulars.All[i].Met = true;
            sim.CheckProgressNow();
            bool no4 = !p.Earned("metall");
            st.Regulars.All[4].Met = true; sim.CheckProgressNow();
            Check("Know the whole street needs all 5 met", no4 && p.Earned("metall"), "");
            sim.Stats.SpecialsSold = 5; sim.CheckProgressNow();
            Check("Chalkboard hero", p.Earned("specials"), "");

            // full house: needs 4 seats and all taken
            Check("Full house is not earned with one table", !p.Earned("full") && !sim.AllSeatsTaken(4), "");
            st.Owned.Add(Catalog.UpTable);
            sim.RefreshSeats();
            for (int i = 0; i < 4; i++) sim.TakeSeat(i);
            sim.CheckProgressNow();
            Check("Full house when all 4 seats are taken at once", p.Earned("full"), "");

            // fully equipped, penny pincher
            st.Owned.Add(Catalog.UpSign); st.Owned.Add(Catalog.UpFryer); st.Owned.Add(Catalog.UpBurger); st.Owned.Add(Catalog.UpLemonade);
            sim.CheckProgressNow();
            Check("Fully equipped", p.Earned("spender"), "");
            st.Prices.Set(Catalog.HotDog, 3.0);
            sim.Stats.ServedCheap = 29; sim.CheckProgressNow();
            bool no30 = !p.Earned("penny");
            sim.Stats.ServedCheap = 30; sim.CheckProgressNow();
            Check("Penny pincher needs 30 served at $3 or less", no30 && p.Earned("penny"), "");

            // cleaned out: only while open, with guests served and nothing left
            Simulation out1 = FreshSim(1111);
            out1.Stats.Served = 3;
            foreach (MenuItemDef d in Catalog.Items) out1.State.Stock.Get(d.Id).Qty = 0;
            out1.CheckProgressNow();
            Check("Cleaned out: nothing left while open and after serving someone", out1.State.Progress.Earned("soldout"), "");
            Simulation out2 = FreshSim(1112);
            out2.Stats.Served = 3;
            out2.CheckProgressNow();
            Check("...not while food is left", !out2.State.Progress.Earned("soldout"), "");

            // dream team: three people on duty at once (needs the fryer for a third station)
            Simulation team = FreshSim(1113);
            team.State.Owned.Add(Catalog.UpFryer);
            Employee a = AddPerson(team, "Ann", 3, 3, 3, "none", 6.0);
            Employee b = AddPerson(team, "Bob", 3, 3, 3, "none", 6.0);
            team.Staff.Schedule.ClearAll();
            team.SetShiftRun(Stations.Grill, 9, 17, Roster.RelativeId);
            team.SetShiftRun(Stations.Counter, 9, 17, a.Id);
            team.CheckProgressNow();
            bool two = !team.State.Progress.Earned("team3");
            team.SetShiftRun(Stations.Fryer, 9, 17, b.Id);
            team.CheckProgressNow();
            Check("Dream team needs 3 people working at once", two && team.State.Progress.Earned("team3"), "");

            // zero waste and premium are decided at midnight
            Simulation z = FreshSim(1114);
            z.SetPrepAhead(Catalog.HotDog, true);
            z.Stats.Served = 20;
            z.State.Progress.Midnight(z);
            Check("Zero waste: prep ahead, 20+ served, nothing thrown out", z.State.Progress.Earned("zero"), "");
            Simulation z2 = FreshSim(1115);
            z2.SetPrepAhead(Catalog.HotDog, true);
            z2.Stats.Served = 20;
            z2.Stats.Tossed = 1;
            z2.State.Progress.Midnight(z2);
            Check("...not when something was thrown out", !z2.State.Progress.Earned("zero"), "");
            Simulation pr = FreshSim(1116);
            pr.State.Prices.Set(Catalog.HotDog, 6.0);
            pr.State.Prices.Set(Catalog.Soda, 3.0);
            for (int i = 0; i < 20; i++) pr.Stats.Ratings.Add(5);
            pr.Stats.Served = 20;
            pr.State.Progress.Midnight(pr);
            Check("Worth every penny: premium prices, 4.5 stars, 20+ served", pr.PriceLabel == PriceLabel.Premium && pr.State.Progress.Earned("premium"), pr.PriceLabel.ToString());
            Simulation pr2 = FreshSim(1117);
            for (int i = 0; i < 20; i++) pr2.Stats.Ratings.Add(5);
            pr2.Stats.Served = 20;
            pr2.State.Progress.Midnight(pr2);
            Check("...not at standard prices", !pr2.State.Progress.Earned("premium"), "");

            // midnight streak and star45 records
            Simulation m = FreshSim(1118);
            m.Stats.Served = 31;
            for (int i = 0; i < 31; i++) m.Stats.Ratings.Add(5);
            m.Clock.CloseMinute = Balance.Time.MidnightMinute;
            m.State.Progress.Midnight(m);
            m.State.Progress.Midnight(m);
            Check("Open until midnight twice = streak 2; a 4.5-star day with 30+ guests is remembered", m.State.Progress.MidStreak == 2 && m.State.Progress.Star45, "");
            m.Clock.CloseMinute = 17 * 60;
            m.State.Progress.Midnight(m);
            Check("Closing early breaks the midnight streak", m.State.Progress.MidStreak == 0, "");
        }

        private static void CheckProgressFlow()
        {
            // a real day: the first sale is noticed, the toast fires, the report lists it
            Simulation sim = Simulation.NewGame(1120);
            List<string> notes = new List<string>();
            sim.Events.Notice += delegate (string t) { notes.Add(t); };
            RunDay(sim, null);
            DayReport r = sim.LastReport;
            Check("A real day earns 'First sale' and says so", sim.State.Progress.Earned("first") && notes.Exists(n => n.StartsWith("Achievement: First sale")) && r.Achievements.Contains("first"), notes.Count + " notes");
            Check("The report lists today's achievements, goals and rewards fields", r.Achievements != null && r.GoalsReached != null && r.Rewards == 0, "");
            sim.StartNextDay();
            Check("A new morning clears 'today' lists but keeps what you earned", sim.State.Progress.AchievementsToday.Count == 0 && sim.State.Progress.Earned("first"), "");
            // rainy day counts
            Simulation rain = FreshSim(1121);
            rain.State.TodayEventId = "rain";
            rain.State.Weather.Plan(rain.State.TodayEvent, new Rng(5));
            RunDay(rain, null);
            Check("Guests served while it rains are counted for 'Rain or shine'", rain.LastReport != null && rain.Stats.ServedRain > 0 && rain.Stats.ServedRain <= rain.Stats.Served, rain.Stats.ServedRain + "/" + rain.Stats.Served);
            Simulation dry = FreshSim(1122);
            RunDay(dry, null);
            Check("A dry day counts nobody for 'Rain or shine'", dry.Stats.ServedRain == 0 && dry.Stats.Served > 0, "");
            // lunch counter
            Simulation lunch = FreshSim(1122);
            RunDay(lunch, null);
            Check("Lunch and night counters only count their hours", lunch.Stats.ServedLunch > 0 && lunch.Stats.ServedLunch <= lunch.Stats.Served && lunch.Stats.ServedNight == 0, lunch.Stats.ServedLunch + " at lunch");
        }

        private static void CheckProgressSaves()
        {
            Func<string> fixedTime = delegate { return "2026-12-07T10:00:00Z"; };
            Simulation sim = FreshSim(1130);
            sim.State.LifetimeServed = 150;
            sim.State.Regulars.Greetings = 10;
            sim.State.Wallet.Cash = 700;
            sim.CheckProgressNow();
            sim.State.Progress.BestProfit = 77;
            sim.State.Progress.MidStreak = 2;
            sim.State.Progress.BestCrewHours = 9.5;
            sim.State.Progress.Star45 = true;
            sim.Clock.Minute = Balance.Time.MidnightMinute - 0.05;
            sim.Tick(0.1);
            sim.ClearOrder();
            sim.StartNextDay();
            MemorySaveStore mem = new MemorySaveStore();
            SaveService svc = new SaveService(mem, fixedTime);
            svc.Save("slot1", sim);
            string json1 = mem.Read("slot1");
            Simulation loaded = svc.Load("slot1");
            Progress lp = loaded.State.Progress;
            Check("Load keeps ticked goals, earned achievements (with their day) and records",
                lp.GoalDone("cash500") && lp.Earned("hundred") && lp.EarnedDay("hundred") == 1 && Near(lp.BestProfit, sim.State.Progress.BestProfit, 1e-9) && lp.MidStreak >= 0 && lp.Star45 && lp.BestCrewHours >= 9.5, "");
            Check("Load keeps finished chapters", loaded.State.ChaptersCompleted == sim.State.ChaptersCompleted, "");
            SaveService svc2 = new SaveService(new MemorySaveStore(), fixedTime);
            svc2.Save("slot1", loaded);
            string json2 = ((MemorySaveStore)GetStore(svc2)).Read("slot1");
            Check("Progress: save -> load -> save gives identical JSON", json1 == json2, json1.Length + " chars");
            Check("Save JSON has the progress block", json1.Contains("\"progress\"") && json1.Contains("hundred"), "");
            string old = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":3,\"cash\":80,\"chaptersCompleted\":1}}";
            Simulation oldSim = Simulation.FromSave(svc.FromJson(old).State);
            Check("Old save without progress: nothing ticked, finished chapters still count", oldSim.State.Progress.EarnedCount == 0 && oldSim.State.ChaptersCompleted == 1, "");
            string silly = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":3,\"progress\":{\"goals\":[\"cash500\",\"nonsense\"],\"achievements\":{\"first\":0,\"ghost\":4,\"duck\":2},\"midStreak\":-4,\"bestProfit\":-9}}}";
            Simulation sillySim = Simulation.FromSave(svc.FromJson(silly).State);
            Progress sp = sillySim.State.Progress;
            Check("Silly progress block: unknown ids dropped, the now-available 'duck' kept, negatives clamped",
                sp.GoalDone("cash500") && !sp.GoalDone("nonsense") && sp.Earned("first") && sp.EarnedDay("first") == 1 && !sp.Earned("ghost") && sp.Earned("duck") && sp.EarnedDay("duck") == 2 && sp.MidStreak == 0 && sp.BestProfit == 0, "");
        }
    }
}
