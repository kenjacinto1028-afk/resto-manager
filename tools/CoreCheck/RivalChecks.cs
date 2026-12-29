using System;
using System.Collections.Generic;
using System.Text;
using Cafe.Core;

namespace CoreCheck
{
    internal static partial class Program
    {
        private static Simulation RivalSim(uint seed)
        {
            Simulation sim = Simulation.NewGame(seed);
            sim.State.Rival.Announced = true;
            sim.State.Rival.Active = true;
            sim.State.Rival.OpensDay = 1;
            for (int i = 0; i < sim.State.Regulars.All.Count; i++) sim.State.Regulars.All[i].Plan = false;
            return sim;
        }

        private static void CheckRivalRules()
        {
            Simulation sim = Simulation.NewGame(900);
            Rival rv = sim.State.Rival;
            Check("Marco starts with a $3.75 hot dog, rating 3.9, no signature dish, mood 2, not open", rv.Price == 3.75 && rv.Rating == 3.9 && rv.Signature == null && rv.Mood == 2 && !rv.Active && !rv.Announced, "");

            // my appeal: rating 3 (no data yet) - 1.2 x (4/3.75 - 1) = 2.92
            Check("Your appeal = rating 3 - 1.2 x (4 / 3.75 - 1) = 2.92 with the starting menu", Near(sim.MyAppeal(false), 3.0 - 1.2 * (4.0 / 3.75 - 1.0), 1e-9), F(sim.MyAppeal(false)));
            sim.State.Owned.Add(Catalog.UpFryer);
            sim.State.Owned.Add(Catalog.UpBurger);
            double with2 = sim.MyAppeal(false);
            sim.State.Owned.Add(Catalog.UpLemonade);
            double with3 = sim.MyAppeal(false);
            Check("Each extra item (fries, burger, lemonade) adds 0.08", Near(with2 - (3.0 - 1.2 * (4.0 / 3.75 - 1.0)), 0.16, 1e-9) && Near(with3 - with2, 0.08, 1e-9), "");
            sim.Specials.SaveForTomorrow(Catalog.HotDog, 2, 1.0);
            sim.Specials.RollOver();
            Check("Specials on the board add 0.05", Near(sim.MyAppeal(false) - with3, 0.05, 1e-9), "");
            Simulation cheap = Simulation.NewGame(901);
            cheap.State.Prices.Set(Catalog.HotDog, 3.0);
            Check("A cheaper hot dog than his raises your appeal", cheap.MyAppeal(false) > 3.0, F(cheap.MyAppeal(false)));
            for (int i = 0; i < 6; i++) cheap.Stats.Ratings.Add(5);
            cheap.State.RepHistory.Add(3.0);
            Check("With 5+ ratings today your appeal averages the 3-day rating with today's", Near(cheap.MyAppeal(false), (3.0 + 5.0) / 2.0 - 1.2 * (3.0 / 3.75 - 1.0), 1e-9) && Near(cheap.MyAppeal(true), 5.0 - 1.2 * (3.0 / 3.75 - 1.0), 1e-9), "");

            // his appeal and the share who cross the road
            Rival r = new Rival();
            r.Active = true;
            r.Signature = "Corn dog";
            r.SignatureToday = true;
            Check("His appeal is his rating, +0.25 on signature days", Near(r.Appeal, 4.15, 1e-9), "");
            r.SignatureToday = false;
            Check("...and just his rating otherwise", Near(r.Appeal, 3.9, 1e-9), "");
            Check("Share who go to him = 8% + 30% x (theirs - yours): equal appeal gives 8%", Near(r.StealChance(3.9, 9 * 60), 0.08, 1e-9), "");
            Check("...kept between 2% and 40%", Near(r.StealChance(9.0, 9 * 60), 0.02, 1e-9) && Near(r.StealChance(0.0, 9 * 60), 0.40, 1e-9), "");
            Check("...x1.4 at lunch (11:30-14:00)", Near(r.StealChance(3.9, 12 * 60), 0.08 * 1.4, 1e-9) && Near(r.StealChance(3.9, 11 * 60 + 29), 0.08, 1e-9) && Near(r.StealChance(3.9, 14 * 60), 0.08, 1e-9), "");
            r.PactDays = 2;
            Check("With the shared lunch special he takes no lunch guests, but still some at other times", r.StealChance(3.0, 12 * 60) == 0.0 && r.StealChance(3.0, 15 * 60) > 0.0, "");
            Check("Nobody goes to him before he opens", new Rival().StealChance(0, 12 * 60) == 0.0, "");

            // announcement and opening
            Rival a = new Rival();
            Check("Not announced before day 3", !a.MaybeAnnounce(1) && !a.MaybeAnnounce(2) && !a.Announced, "");
            Check("Announced at the end of day 3, opens on day 4", a.MaybeAnnounce(3) && a.Announced && a.OpensDay == 4 && !a.MaybeAnnounce(4), "");
            Check("He opens in the morning of day 4 and not before", !a.Morning(5u, 3) && !a.Active && a.Morning(5u, 4) && a.Active && !a.Morning(5u, 5), "");

            // midnight reactions: win
            int cut = 0, newDish = 0, rose = 0, n = 2000;
            bool bounds = true;
            for (int i = 0; i < n; i++)
            {
                Rival w = new Rival { Active = true };
                Rng rng = new Rng((uint)(1000 + i));
                w.Midnight(rng, 9.0, 0);   // you win
                if (w.Price < 3.75) cut++;
                if (w.Signature != null) newDish++;
                if (w.Rating < 3.2 || w.Rating > 4.6 || w.Price < 3.0 || w.Price > 5.0) bounds = false;
                Rival l = new Rival { Active = true };
                l.Midnight(rng, 0.0, 0);   // he wins
                if (l.Price > 3.75) rose++;
                if (l.Rating < 3.2 || l.Rating > 4.6 || l.Price < 3.0 || l.Price > 5.0) bounds = false;
            }
            Check("When you win, about half the time he cuts his price $0.25", Near(cut / (double)n, 0.5, 0.05), F(cut / (double)n));
            Check("When you win and he cuts nothing, he launches a signature dish (about half the time overall)", Near(newDish / (double)n, 0.5, 0.05), F(newDish / (double)n));
            Check("When he wins, about 40% of the time he raises his price", Near(rose / (double)n, 0.4, 0.05), F(rose / (double)n));
            Check("His price stays $3-$5 and his rating 3.2-4.6", bounds, "");
            Rival st = new Rival { Active = true };
            Rng r2 = new Rng(3);
            st.Midnight(r2, 9, 4); st.Midnight(r2, 9, 0); st.Midnight(r2, 0, 0); st.Midnight(r2, 9, 0);
            Check("Wins, losses and streak are counted; a loss resets the streak but the best is kept", st.Wins == 3 && st.Losses == 1 && st.Streak == 1 && st.BestStreak == 2, st.Wins + "/" + st.Losses + " streak " + st.Streak + " best " + st.BestStreak);
            Check("The last day is remembered for the paper", st.HasLast && st.LastWon, "");
            Rival pact = new Rival { Active = true, PactDays = 2 };
            pact.Midnight(new Rng(1), 9, 0);
            Check("The shared lunch special runs down by one each midnight (2 days: today and tomorrow)", pact.PactDays == 1, "");
            Rival drift = new Rival { Active = true, Rating = 4.6 };
            drift.Midnight(new Rng(1), 0.0, 0);
            Check("His rating drifts toward 3.9 (a 4.6 rating can never grow past 4.6)", drift.Rating <= 4.6 && drift.Rating >= 3.2, F(drift.Rating));
            Check("His rating is shown to the nearest half star until you taste his food", Near(new Rival { Rating = 3.9 }.ShownRating, 4.0, 1e-9) && Near(new Rival { Rating = 3.7 }.ShownRating, 3.5, 1e-9) && Near(new Rival { Rating = 3.9, Known = true }.ShownRating, 3.9, 1e-9), "");
            Check("Mood stays 0-5", new Func<bool>(delegate { Rival m = new Rival(); m.ChangeMood(10); bool top = m.Mood == 5; m.ChangeMood(-10); return top && m.Mood == 0; })(), "");
        }

        /// <summary>
        /// Run a day until Marco's visit pops up (or the day ends). Returns true if his moment appeared.
        /// Other manager moments (late staff, musician...) are answered with their last allowed choice.
        /// </summary>
        private static bool RunUntilMoment(Simulation sim)
        {
            int ticks = 0;
            while (sim.Phase == DayPhase.Open && ticks < 100000)
            {
                Moment m = sim.PendingMoment;
                if (m != null)
                {
                    if (m.Id == MomentIds.RivalVisit) return true;
                    AnswerLastAllowed(sim);
                }
                sim.Tick(0.1);
                ticks++;
            }
            return false;
        }

        private static void AnswerLastAllowed(Simulation sim)
        {
            Moment m = sim.PendingMoment;
            if (m == null) return;
            for (int i = m.Options.Count - 1; i >= 0; i--) if (m.Options[i].DisabledReason == null) { sim.ChooseMoment(i); return; }
        }

        private static void CheckRivalMoment()
        {
            // he stops by (when the dice say so) in the morning, the game waits for the answer
            Simulation sim = RivalSim(910);
            sim.State.Rival.StopsByToday = true;
            bool got = RunUntilMoment(sim);
            Moment m = sim.PendingMoment;
            Check("Marco stops by in the morning when planned: a moment with 3 choices appears", got && m != null && m.Id == MomentIds.RivalVisit && m.Options.Count == 3 && sim.Clock.Minute < 12 * 60 + 40, got ? sim.Clock.Text : "none");
            double before = sim.Clock.Minute;
            sim.Advance(1.0);
            Check("The game waits while a moment is open", Near(sim.Clock.Minute, before, 1e-9), "");
            Check("A choice out of range is refused", !sim.ChooseMoment(7) && sim.PendingMoment != null, "");
            double cashBefore = sim.Cash;
            double pw = sim.WalkerFactor();
            Check("Team up: 2 days of shared lunch special, mood +1, he sends no lunch guests away", sim.ChooseMoment(0) && sim.State.Rival.PactDays == 2 && sim.State.Rival.Mood == 3 && sim.PendingMoment == null, "");
            sim.Clock.Minute = 12 * 60;
            Simulation noPact = RivalSim(910);
            noPact.Clock.Minute = 12 * 60;
            Check("Team up: +10% guests at lunch", Near(sim.WalkerFactor() / noPact.WalkerFactor(), 1.10, 1e-9), F(sim.WalkerFactor() / noPact.WalkerFactor()));
            Check("Team up: no lunch guests go to him", sim.RivalStealChance == 0.0, "");

            Simulation buy = RivalSim(911);
            buy.OfferRivalVisit();
            double cash0 = buy.Cash;
            bool ok = buy.ChooseMoment(1);
            Check("Buying his hot dog costs his price, shows his real rating and raises his mood", ok && Near(cash0 - buy.Cash, 3.75, 1e-9) && buy.State.Rival.Known && buy.State.Rival.Mood == 3 && Near(buy.State.Ledger.Other, 3.75, 1e-9), "");

            Simulation poor2 = RivalSim(912);
            poor2.State.Wallet.Cash = 1.0;
            poor2.OfferRivalVisit();
            Check("Buying is greyed out without the cash", poor2.PendingMoment != null && poor2.PendingMoment.Options[1].DisabledReason != null && !poor2.ChooseMoment(1) && poor2.PendingMoment != null, "");

            Simulation no = RivalSim(913);
            no.OfferRivalVisit();
            Check("Saying no lowers his mood and changes nothing else", no.ChooseMoment(2) && no.State.Rival.Mood == 1 && no.State.Rival.PactDays == 0, "");

            // planned morning visits come before the lunch rush
            Simulation morn = Simulation.NewGame(918);
            morn.State.Rival.Announced = true;
            morn.State.Rival.OpensDay = 2;
            BotState mbot = new BotState();
            int visits = 0;
            bool early = true;
            for (int d = 1; d <= 40 && !morn.IsGameOver; d++)
            {
                if (morn.State.Rival.Active && morn.State.Rival.StopsByToday)
                {
                    if (RunUntilMoment(morn)) { visits++; if (morn.Clock.Minute > 12 * 60 + 30) early = false; morn.ChooseMoment(2); }
                }
                RunBotDay(morn, mbot);
                if (morn.IsGameOver) break;
                BotRestock(morn, mbot);
                if (!morn.StartNextDay()) { morn.ClearOrder(); morn.StartNextDay(); }
            }
            Check("Over 40 days Marco visits some mornings (about 1 day in 4), and not after 12:30", visits >= 2 && visits <= 20 && early, visits + " visits");

            // not every day, only after he has opened, never twice
            Simulation none = RivalSim(914);
            none.State.Rival.StopsByToday = false;
            Check("No visit on days he is not planned to stop by", !RunUntilMoment(none), "");
            Simulation closedRival = Simulation.NewGame(915);
            closedRival.State.Rival.StopsByToday = true;
            Check("No visit before he has opened", !RunUntilMoment(closedRival), "");
            Simulation once = RivalSim(916);
            once.OfferRivalVisit();
            once.ChooseMoment(2);
            Check("He stops by only once a day", !RunUntilMoment(once), "");

            // a moment left unanswered at midnight is dropped
            Simulation drop = RivalSim(917);
            drop.OfferRivalVisit();
            drop.Clock.Minute = Balance.Time.MidnightMinute - 0.05;
            drop.Tick(0.1);
            Check("A moment left open at midnight is dropped", drop.Phase == DayPhase.Midnight && drop.PendingMoment == null, "");
        }

        private static void CheckRivalFlow()
        {
            // with Marco open, some guests cross the road and come back off the street
            int totalWent = 0, stuck = 0, sawToRival = 0, sawAtRival = 0;
            int regLoyal = 0, regWent = 0;
            for (uint seed = 920; seed < 926; seed++)
            {
                Simulation sim = RivalSim(seed);
                sim.State.Rival.Rating = 4.6;   // a strong rival
                sim.State.Regulars.Get("okafor").Plan = true;
                sim.State.Regulars.Get("okafor").ArriveAt = 10 * 60;
                sim.State.Regulars.Get("okafor").Hearts = 4;   // loyal: must never go
                sim.State.Regulars.Get("pip").Plan = true;
                sim.State.Regulars.Get("pip").ArriveAt = 10 * 60;
                sim.State.Regulars.Get("pip").Hearts = 0;      // not loyal: may go
                Guest okafor = null, pip = null;
                HashSet<int> goers = new HashSet<int>(), removed = new HashSet<int>();
                sim.Events.GuestRemoved += delegate (Guest rg) { removed.Add(rg.Id); };
                RunDay(sim, delegate (Simulation s)
                {
                    for (int i = 0; i < s.Guests.Count; i++)
                    {
                        Guest g = s.Guests[i];
                        if (g.State == GuestState.ToRival) { sawToRival++; goers.Add(g.Id); }
                        if (g.State == GuestState.AtRival) { sawAtRival++; goers.Add(g.Id); }
                        if (g.Regular != null && g.Regular.Def.Id == "okafor") okafor = g;
                        if (g.Regular != null && g.Regular.Def.Id == "pip") pip = g;
                    }
                });
                totalWent += sim.LastReport.WentToRival;
                int gone = 0;
                foreach (int id in goers) if (removed.Contains(id)) gone++;
                if (goers.Count - gone > 2) stuck++;   // a guest or two may still be walking at midnight
                if (sim.State.Regulars.Get("okafor").Note.StartsWith("Went to")) regLoyal++;
                if (sim.State.Regulars.Get("pip").Note.StartsWith("Went to")) regWent++;
            }
            Check("With a strong rival guests cross the road, stand at his counter and leave again", totalWent > 20 && sawToRival > 0 && sawAtRival > 0, totalWent + " went");
            Check("Guests who crossed the road walk off the street afterwards (nobody gets stuck)", stuck == 0, "");
            Check("A regular at 4 hearts never goes to the rival", regLoyal == 0, "");
            Check("A regular at 0 hearts sometimes does (and it is noted)", regWent >= 1, regWent + " of 6");

            // stranger flow without a rival is unchanged: nobody goes
            Simulation none = Simulation.NewGame(930);
            RunDay(none, null);
            Check("Before he opens nobody goes to the rival", none.LastReport.WentToRival == 0 && !none.LastReport.RivalActive, "");

            // appeal decides the day at midnight
            Simulation win = RivalSim(931);
            win.State.Rival.Rating = 3.2;
            for (int i = 0; i < 8; i++) win.Stats.Ratings.Add(5);
            win.Clock.Minute = Balance.Time.MidnightMinute - 0.05;
            win.Tick(0.1);
            Check("A great day beats a weak rival; the report and rival record say so", win.LastReport.RivalWon && win.State.Rival.Wins == 1 && win.State.Rival.Streak == 1, "");
            Simulation lose = RivalSim(932);
            lose.State.Rival.Rating = 4.6;
            for (int i = 0; i < 8; i++) lose.Stats.Ratings.Add(2);
            lose.Clock.Minute = Balance.Time.MidnightMinute - 0.05;
            lose.Tick(0.1);
            Check("A poor day loses to a strong rival", !lose.LastReport.RivalWon && lose.State.Rival.Losses == 1 && lose.State.Rival.Streak == 0, "");

            // announcement flow: end of day 3 -> day 4 he is open
            Simulation flow = Simulation.NewGame(933);
            flow.EndTutorial();
            bool a1 = false, a2 = false, a3 = false;
            for (int d = 1; d <= 4; d++)
            {
                RunDay(flow, null);
                if (d == 1) a1 = flow.LastReport.RivalAnnounced || flow.State.Rival.Announced;
                if (d == 2) a2 = flow.LastReport.RivalAnnounced || flow.State.Rival.Announced;
                if (d == 3) a3 = flow.LastReport.RivalAnnounced && flow.State.Rival.Announced && !flow.State.Rival.Active;
                flow.ClearOrder();
                flow.State.Wallet.Cash = Math.Max(flow.State.Wallet.Cash, 100);
                flow.StartNextDay();
            }
            Check("The paper announces Marco at the end of day 3 (not day 1 or 2) and he is open on day 4", !a1 && !a2 && a3 && flow.State.Rival.Active && flow.Day == 5, "day " + flow.Day);

            // while the tutorial is still on he waits until the end of day 5 (RULES §13)
            Rival tut = new Rival();
            Check("With the tutorial on, the paper waits until the end of day 5", !tut.MaybeAnnounce(3, true) && !tut.MaybeAnnounce(4, true) && tut.MaybeAnnounce(5, true) && tut.OpensDay == 6, "");
        }

        private static void CheckRivalSaves()
        {
            Func<string> fixedTime = delegate { return "2026-12-07T10:00:00Z"; };
            Simulation sim = RivalSim(940);
            Rival rv = sim.State.Rival;
            rv.Price = 4.25; rv.Rating = 4.1; rv.Signature = "Corn dog"; rv.Mood = 4; rv.Known = true; rv.PactDays = 1; rv.Wins = 5; rv.Losses = 2; rv.Streak = 3; rv.BestStreak = 4;
            rv.HasLast = true; rv.LastWon = true; rv.LastMine = 3.5; rv.LastTheirs = 3.9; rv.LastLost = 6; rv.LastPrice = 4.0; rv.LastSignature = "Corn dog";
            sim.Clock.Minute = Balance.Time.MidnightMinute - 0.05;
            sim.Tick(0.1);
            sim.ClearOrder();
            sim.StartNextDay();
            MemorySaveStore mem = new MemorySaveStore();
            SaveService svc = new SaveService(mem, fixedTime);
            svc.Save("slot1", sim);
            string json1 = mem.Read("slot1");
            Simulation loaded = svc.Load("slot1");
            Rival lr = loaded.State.Rival;
            Check("Load keeps the rival: open, price, rating, dish, mood, record", lr.Active && lr.Announced && lr.Signature == "Corn dog" && lr.Mood == sim.State.Rival.Mood && lr.Wins == sim.State.Rival.Wins && lr.Losses == sim.State.Rival.Losses && lr.BestStreak >= 4 && lr.Known, "");
            Check("Load keeps today's rolls (signature day, stops by)", lr.SignatureToday == sim.State.Rival.SignatureToday && lr.StopsByToday == sim.State.Rival.StopsByToday, "");
            Check("Load keeps the last day for the paper", lr.HasLast && lr.LastLost >= 0, "");
            SaveService svc2 = new SaveService(new MemorySaveStore(), fixedTime);
            svc2.Save("slot1", loaded);
            string json2 = ((MemorySaveStore)GetStore(svc2)).Read("slot1");
            Check("Rival: save -> load -> save gives identical JSON", json1 == json2, json1.Length + " chars");
            Check("Save JSON has the rival block", json1.Contains("\"rival\"") && json1.Contains("Corn dog"), "");
            string old = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":3,\"cash\":80}}";
            Simulation oldSim = Simulation.FromSave(svc.FromJson(old).State);
            Check("Old save without a rival: nobody across the road", !oldSim.State.Rival.Active && !oldSim.State.Rival.Announced && oldSim.State.Rival.Price == 3.75, "");
            string silly = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":6,\"rival\":{\"active\":true,\"announced\":true,\"price\":99,\"rating\":-4,\"mood\":50,\"pact\":9,\"wins\":-3,\"signature\":\"\"}}}";
            Simulation sillySim = Simulation.FromSave(svc.FromJson(silly).State);
            Rival sr = sillySim.State.Rival;
            Check("Silly rival block: price, rating, mood and counters are clamped", sr.Price == 5.0 && sr.Rating == 3.2 && sr.Mood == 5 && sr.PactDays == 2 && sr.Wins == 0 && sr.Signature == null, "");
        }

        private static void CheckRivalBot()
        {
            StringBuilder sb = new StringBuilder();
            bool ok = true;
            int sawRival = 0, anyWent = 0;
            for (uint seed = 1; seed <= 4; seed++)
            {
                Simulation sim = Simulation.NewGame(seed);
                BotState bot = new BotState();
                int went = 0, activeDays = 0;
                bool nan = false;
                for (int d = 1; d <= 20; d++)
                {
                    RunBotDay(sim, bot);
                    if (sim.PendingMoment != null) sim.ChooseMoment(0);
                    DayReport r = sim.LastReport;
                    went += r.WentToRival;
                    if (r.RivalActive) activeDays++;
                    if (double.IsNaN(r.AverageRating) || double.IsNaN(r.CloseCash)) nan = true;
                    if (sim.IsGameOver) break;
                    BotRestock(sim, bot);
                    if (!sim.StartNextDay()) { sim.ClearOrder(); sim.StartNextDay(); }
                }
                Rival rv = sim.State.Rival;
                if (rv.Active) sawRival++;
                if (went > 0) anyWent++;
                if (nan || sim.IsGameOver) ok = false;
                if (rv.Wins + rv.Losses != activeDays) ok = false;
                sb.Append("seed " + seed + ": open " + activeDays + " days, won " + rv.Wins + " lost " + rv.Losses + ", " + went + " guests crossed, his price " + F(rv.Price) + ", rating " + F(rv.Rating) + "; ");
            }
            Check("Rival bot: over 20 days Marco opens, takes some guests, and every open day is a win or a loss", ok && sawRival == 4 && anyWent >= 3, sb.ToString());
        }
    }
}
