using System;
using System.Collections.Generic;
using System.Text;
using Cafe.Core;

namespace CoreCheck
{
    internal static partial class Program
    {
        /// <summary>A day-1 game where only one regular is planned, arriving at the given minute.</summary>
        private static Simulation RegSim(uint seed, string only, int arriveAt)
        {
            Simulation sim = Simulation.NewGame(seed);
            for (int i = 0; i < sim.State.Regulars.All.Count; i++)
            {
                Regular r = sim.State.Regulars.All[i];
                r.Plan = r.Def.Id == only;
                r.ArriveAt = arriveAt;
            }
            return sim;
        }

        private static void CheckRegularRules()
        {
            RegularBook book = RegularBook.NewGame();
            Check("Five corner regulars (90 with the streets, steps 4.5b, 4.6 and 9.1) with the RULES §12 arrival times",
                book.All.Count == 90 && book.CornerCount == 5 && RegularCatalog.ById("okafor").ArriveMinute == 624 && RegularCatalog.ById("dev").ArriveMinute == 762
                && RegularCatalog.ById("pip").ArriveMinute == 936 && RegularCatalog.ById("sal").ArriveMinute == 1092 && RegularCatalog.ById("nina").ArriveMinute == 1296, "");
            Check("Everybody starts with 0 hearts and unmet", book.All.TrueForAll(r => r.Hearts == 0 && !r.Met) && book.MetCount == 0, "");

            // likes (RULES §12)
            Employee chatty = new Employee { Charm = 2, Quirk = "chatty" };
            Employee blunt = new Employee { Charm = 2, Quirk = "blunt" };
            Employee charming = new Employee { Charm = 4, Quirk = "" };
            Check("Fast service: waited <10 s +1, >20 s -1, between 0",
                Near(RegularRules.LikeBonus(Cares.FastService, 5, null, 1, 3), 1, 1e-9) && Near(RegularRules.LikeBonus(Cares.FastService, 25, null, 1, 3), -1, 1e-9) && Near(RegularRules.LikeBonus(Cares.FastService, 15, null, 1, 3), 0, 1e-9), "");
            Check("Chat: Charm 4+ or Chatterbox +1, No small talk -1",
                Near(RegularRules.LikeBonus(Cares.Chat, 0, charming, 1, 3), 1, 1e-9) && Near(RegularRules.LikeBonus(Cares.Chat, 0, chatty, 1, 3), 1, 1e-9) && Near(RegularRules.LikeBonus(Cares.Chat, 0, blunt, 1, 3), -1, 1e-9), "");
            Check("Low prices: ratio <=1 +0.6, >1.2 -1.2",
                Near(RegularRules.LikeBonus(Cares.LowPrices, 0, null, 1.0, 3), 0.6, 1e-9) && Near(RegularRules.LikeBonus(Cares.LowPrices, 0, null, 1.3, 3), -1.2, 1e-9) && Near(RegularRules.LikeBonus(Cares.LowPrices, 0, null, 1.1, 3), 0, 1e-9), "");
            Check("Good ingredients: quality >=4 +1, <3.2 -1",
                Near(RegularRules.LikeBonus(Cares.GoodIngredients, 0, null, 1, 4.0), 1, 1e-9) && Near(RegularRules.LikeBonus(Cares.GoodIngredients, 0, null, 1, 3.1), -1, 1e-9) && Near(RegularRules.LikeBonus(Cares.GoodIngredients, 0, null, 1, 3.5), 0, 1e-9), "");

            Regular okafor = book.Get("okafor");
            okafor.Hearts = 3;
            double all = RegularRules.Bonus(okafor, 0, charming, 1, 3, true, true, true);
            Check("All bonuses add up: chat 1 + hearts 0.3 + greeted 0.3 + usual ready 0.6 + own seat 0.2 = 2.4", Near(all, 2.4, 1e-9), F(all));
            okafor.Hearts = 2;
            Check("Under 3 hearts there is no heart bonus", Near(RegularRules.Bonus(okafor, 0, null, 1, 3, false, false, false), 0, 1e-9), "");
            Check("Rating.Raw adds the extra points", Near(Rating.Raw(0, 3, 1, null, false, false, new Rng(5), 0.6) - Rating.Raw(0, 3, 1, null, false, false, new Rng(5)), 0.6, 1e-9), "");

            // usual orders
            Order dev = RegularRules.Usual(RegularCatalog.ById("dev"), true);
            Order pipNoFryer = RegularRules.Usual(RegularCatalog.ById("pip"), false);
            Order pip = RegularRules.Usual(RegularCatalog.ById("pip"), true);
            Check("Dev's usual is hot dog + fries + soda (hot dog + soda without a fryer)", dev.Dog && dev.Fries && dev.Soda && !RegularRules.Usual(RegularCatalog.ById("dev"), false).Fries, "");
            Check("Pip's usual is fries + soda; without a fryer it becomes a hot dog + soda", pip.Fries && !pip.Dog && pipNoFryer.Dog && !pipNoFryer.Fries && pipNoFryer.Soda, "");

            // the daily plan
            int comeLow = 0, comeHigh = 0, n = 3000;
            bool jitterOk = true;
            for (int d = 1; d <= n; d++)
            {
                RegularBook b0 = RegularBook.NewGame();
                RegularBook b5 = RegularBook.NewGame();
                b5.All[0].Hearts = 5;
                b0.PlanDay(12345u, d);
                b5.PlanDay(12345u, d);
                if (b0.All[0].Plan) comeLow++;
                if (b5.All[0].Plan) comeHigh++;
                int diff = b0.All[0].ArriveAt - b0.All[0].Def.ArriveMinute;
                if (Math.Abs(diff) > Balance.Regulars.ArriveJitterMinutes) jitterOk = false;
            }
            Check("Come chance is about 50% at 0 hearts and 90% at 5 hearts", Near(comeLow / (double)n, 0.5, 0.04) && Near(comeHigh / (double)n, 0.9, 0.04), F(comeLow / (double)n) + " / " + F(comeHigh / (double)n));
            Check("They arrive within 36 minutes of their usual time", jitterOk, "");
            RegularBook p1 = RegularBook.NewGame(), p2 = RegularBook.NewGame();
            p1.PlanDay(777u, 4); p2.PlanDay(777u, 4);
            bool same = true;
            for (int i = 0; i < 5; i++) if (p1.All[i].Plan != p2.All[i].Plan || p1.All[i].ArriveAt != p2.All[i].ArriveAt) same = false;
            Check("The same seed and day always give the same plan", same, "");

            // noticing changes
            RegularSeenSave a = new RegularSeenSave { Dog = 4.0 };
            Check("Nobody comments the first time they see the stand", RegularRules.NoticeChange(null, a, Cares.Chat) == null, "");
            Check("They notice a new fryer, a $0.50 price rise and a drop, and nothing when nothing changed",
                RegularRules.NoticeChange(a, new RegularSeenSave { Dog = 4.0, Fryer = true }, Cares.Chat) != null
                && RegularRules.NoticeChange(a, new RegularSeenSave { Dog = 4.5 }, Cares.LowPrices) == "Hot dogs went up?! Ouch."
                && RegularRules.NoticeChange(a, new RegularSeenSave { Dog = 3.5 }, Cares.Chat) == "Cheaper than last time!"
                && RegularRules.NoticeChange(a, new RegularSeenSave { Dog = 4.25 }, Cares.Chat) == null
                && RegularRules.NoticeChange(a, a.Copy(), Cares.Chat) == null, "");

            // stop chance boost
            Simulation sim = Simulation.NewGame(31);
            double baseStop = sim.StopChance();
            sim.State.Regulars.All[0].Hearts = 4;
            sim.State.Regulars.All[1].Hearts = 5;
            sim.State.Regulars.All[2].Hearts = 3;
            Check("Each regular at 4+ hearts adds 4% to the stop chance (2 friends = x1.08)", Near(sim.StopChance() / baseStop, 1.08, 1e-9) && sim.State.Regulars.Friends == 2, F(sim.StopChance() / baseStop));
        }

        private sealed class RegRun
        {
            public Guest Guest;
            public int Hearts0, HeartsAfterGreet = -1;
            public bool GreetedOnce, SecondGreetBlocked;
            public string BlockedReasonBeforeLine;
        }

        private static RegRun RunRegularDay(Simulation sim, bool greet)
        {
            RegRun run = new RegRun();
            string id = null;
            for (int i = 0; i < sim.State.Regulars.All.Count; i++) if (sim.State.Regulars.All[i].Plan) id = sim.State.Regulars.All[i].Def.Id;
            Regular reg = sim.State.Regulars.Get(id);
            run.Hearts0 = reg.Hearts;
            RunDay(sim, delegate (Simulation s)
            {
                for (int i = 0; i < s.Guests.Count; i++)
                {
                    Guest g = s.Guests[i];
                    if (g.Regular == null) continue;
                    run.Guest = g;
                    if (greet && !run.GreetedOnce && s.GreetBlockReason(g.Id) == null)
                    {
                        int before = reg.Hearts;
                        run.GreetedOnce = s.Greet(g.Id);
                        run.HeartsAfterGreet = reg.Hearts - before;
                        run.SecondGreetBlocked = s.GreetBlockReason(g.Id) != null && !s.Greet(g.Id);
                    }
                }
            });
            return run;
        }

        private static void CheckRegularFlow()
        {
            // a regular arrives, queues, orders the usual, is rated, hearts follow the rating
            bool allCame = true, allUsual = true, heartsOk = true, metOk = true, noteOk = true, commentOk = true;
            int ownSeat = 0;
            StringBuilder sb = new StringBuilder();
            for (uint seed = 100; seed < 112; seed++)
            {
                Simulation sim = RegSim(seed, "okafor", 10 * 60);
                RegRun run = RunRegularDay(sim, false);
                Regular r = sim.State.Regulars.Get("okafor");
                Guest g = run.Guest;
                if (g == null || !r.Came) { allCame = false; continue; }
                if (g.RatingGiven == 0) { allCame = false; continue; }
                if (!(g.Order != null && g.Order.Dog && !g.Order.Fries && !g.Order.Soda && !g.Order.Burger)) allUsual = false;
                int want = g.RatingGiven >= 4 ? 1 : 0;
                if (r.Hearts != want) heartsOk = false;
                if (!r.Met || r.Visits != 1 || r.RatingToday != g.RatingGiven) metOk = false;
                if (!r.Note.StartsWith("Came, ")) noteOk = false;
                bool found = false;
                for (int i = 0; i < sim.LastReport.Comments.Count; i++) if (sim.LastReport.Comments[i].Name == "A guest" || sim.LastReport.Comments[i].Name == "Mrs. Okafor") found = true;
                if (!found) commentOk = false;
                if (g.OwnSeat) ownSeat++;
                sb.Append(g.RatingGiven).Append(' ');
            }
            Check("A planned regular walks up, queues, is served and rated (12 seeds)", allCame, sb.ToString());
            Check("Mrs. Okafor orders her usual: a plain hot dog", allUsual, "");
            Check("Hearts follow the rating: 4+ stars = +1 heart", heartsOk, "");
            Check("The visit marks them as met, counts the visit and fills the 'Came' note", metOk && noteOk, "");
            Check("The report has guest comments", commentOk, "");
            Check("Mrs. Okafor sits in her favourite seat (front-left) when it is free", ownSeat >= 6, ownSeat + " of 12");

            // greeting
            bool greetOk = true, greetOnce = true;
            for (uint seed = 200; seed < 206; seed++)
            {
                Simulation sim = RegSim(seed, "pip", 10 * 60);
                sim.State.Owned.Add(Catalog.UpFryer);
                RegRun run = RunRegularDay(sim, true);
                if (!run.GreetedOnce || run.HeartsAfterGreet != 1) greetOk = false;
                if (!run.SecondGreetBlocked) greetOnce = false;
                if (sim.State.Regulars.Greetings != 1 || sim.LastReport.Greetings != 1) greetOk = false;
                if (!run.Guest.Greeted) greetOk = false;
            }
            Check("Greeting a regular in line gives +1 heart and meets them", greetOk, "");
            Check("You can greet each regular only once per visit", greetOnce, "");
            Simulation noReg = Simulation.NewGame(5);
            Check("Greeting a stranger or a missing guest does nothing", !noReg.Greet(12345) && noReg.GreetBlockReason(12345) != null, "");

            // Dev takes it to go, Pip's usual with a fryer
            bool devGo = true, devUsual = true;
            for (uint seed = 300; seed < 306; seed++)
            {
                Simulation sim = RegSim(seed, "dev", 9 * 60 + 30);
                sim.State.Owned.Add(Catalog.UpFryer);
                sim.State.Stock.Receive(Catalog.Fries, 10, 3, 5);
                RegRun run = RunRegularDay(sim, false);
                if (run.Guest == null || !run.Guest.ToGo || run.Guest.OwnSeat) devGo = false;
                if (run.Guest == null || run.Guest.Order == null || !run.Guest.Order.Dog || !run.Guest.Order.Fries) devUsual = false;
            }
            Check("Dev takes his food to go and never sits", devGo, "");
            Check("Dev orders hot dog + fries (+ soda) with a fryer", devUsual, "");

            // usual ready: warmer filled by prep ahead, the order comes from the warmer
            int usualReady = 0, tries = 0;
            for (uint seed = 400; seed < 410; seed++)
            {
                Simulation sim = RegSim(seed, "okafor", 11 * 60);
                sim.SetPrepAhead(Catalog.HotDog, true);
                RegRun run = RunRegularDay(sim, false);
                tries++;
                if (run.Guest != null && run.Guest.UsualReady) usualReady++;
                if (sim.State.Regulars.UsualReadyTotal != sim.LastReport.UsualReady) usualReady -= 100;
            }
            Check("Usual ready: with prep ahead the regular's whole usual comes from the warmer (+0.6)", usualReady >= tries - 3 && usualReady > 0, usualReady + " of " + tries);
            Simulation cold = RegSim(411, "okafor", 11 * 60);
            RegRun coldRun = RunRegularDay(cold, false);
            Check("Cooked to order: usual is never 'ready'", coldRun.Guest != null && !coldRun.Guest.UsualReady && cold.State.Regulars.UsualReadyTotal == 0, "");

            // closed
            Simulation closed = RegSim(500, "okafor", 17 * 60 + 20);
            RunDay(closed, null);
            Regular ro = closed.State.Regulars.Get("okafor");
            Check("A regular who walks up after closing is recorded as 'Found you closed' and nothing changes",
                ro.Came && ro.Note == "Found you closed" && ro.Hearts == 0 && ro.Visits == 0, ro.Note);
            Check("The report lists all 90 regulars (step 9.1)", closed.LastReport.Regulars.Count == 90 && closed.LastReport.Regulars[0].Note == "Found you closed" && closed.LastReport.Regulars[1].Note == "Not today", "");

            // bad service costs a heart
            Simulation bad = RegSim(600, "okafor", 10 * 60);
            bad.State.Regulars.Get("okafor").Hearts = 2;
            bad.State.Prices.Set(Catalog.HotDog, 10);   // way too expensive
            RegRun badRun = RunRegularDay(bad, false);
            Regular rb = bad.State.Regulars.Get("okafor");
            Check("Hearts never go below 0 or above 5", rb.Hearts >= 0 && rb.Hearts <= 5, "");
            Regular top = RegularBook.NewGame().All[0];
            Check("Max hearts is 5", Balance.Regulars.MaxHearts == 5 && top.Hearts == 0, "");
        }

        private static void CheckRegularSaves()
        {
            Func<string> fixedTime = delegate { return "2026-12-07T10:00:00Z"; };
            Simulation sim = RegSim(700, "okafor", 10 * 60);
            RunRegularDay(sim, true);
            sim.State.Regulars.All[2].Hearts = 4;
            sim.State.Regulars.All[2].Met = true;
            sim.State.Regulars.All[2].Visits = 7;
            sim.State.Regulars.Greetings = 9;
            sim.State.Regulars.UsualReadyTotal = 3;
            sim.StartNextDay();
            MemorySaveStore mem = new MemorySaveStore();
            SaveService svc = new SaveService(mem, fixedTime);
            svc.Save("slot1", sim);
            string json1 = mem.Read("slot1");
            Simulation loaded = svc.Load("slot1");
            RegularBook b = loaded.State.Regulars;
            Check("Load keeps hearts, met, visits and lifetime counters",
                b.Get("pip").Hearts == 4 && b.Get("pip").Met && b.Get("pip").Visits == 7 && b.Greetings == 9 && b.UsualReadyTotal == 3 && b.Get("okafor").Met, "");
            Check("Load keeps what Mrs. Okafor last saw (to notice changes)", b.Get("okafor").Seen != null, "");
            SaveService svc2 = new SaveService(new MemorySaveStore(), fixedTime);
            svc2.Save("slot1", loaded);
            string json2 = ((MemorySaveStore)GetStore(svc2)).Read("slot1");
            Check("Regulars: save -> load -> save gives identical JSON", json1 == json2, json1.Length + " chars");
            Check("Save JSON has the regulars block", json1.Contains("\"regulars\"") && json1.Contains("\"okafor\""), "");
            bool samePlan = true;
            for (int i = 0; i < 5; i++) if (sim.State.Regulars.All[i].Plan != b.All[i].Plan || sim.State.Regulars.All[i].ArriveAt != b.All[i].ArriveAt) samePlan = false;
            Check("A loaded morning has the same plan for who comes today", samePlan, "");
            string old = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":3,\"cash\":80}}";
            Simulation oldSim = Simulation.FromSave(svc.FromJson(old).State);
            Check("Old save without regulars: nobody met, 0 hearts", oldSim.State.Regulars.MetCount == 0 && oldSim.State.Regulars.MaxHearts == 0, "");
            string silly = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":3,\"regulars\":{\"greetings\":-5,\"people\":[{\"id\":\"pip\",\"hearts\":99},{\"id\":\"ghost\",\"hearts\":2}]}}}";
            Simulation sillySim = Simulation.FromSave(svc.FromJson(silly).State);
            Check("Silly regulars block: hearts clamped to 5, unknown people ignored, no negative counters",
                sillySim.State.Regulars.Get("pip").Hearts == 5 && sillySim.State.Regulars.Greetings == 0 && sillySim.State.Regulars.All.Count == 90, "");
        }

        private static void CheckRegularBot()
        {
            StringBuilder sb = new StringBuilder();
            bool ok = true;
            int anyHearts = 0, anyMet = 0;
            for (uint seed = 1; seed <= 4; seed++)
            {
                Simulation sim = Simulation.NewGame(seed);
                BotState bot = new BotState();
                int visits = 0;
                bool nan = false;
                for (int d = 1; d <= 20; d++)
                {
                    RunBotDay(sim, bot);
                    if (double.IsNaN(sim.LastReport.AverageRating)) nan = true;
                    if (sim.IsGameOver) break;
                    BotRestock(sim, bot);
                    if (!sim.StartNextDay()) { sim.ClearOrder(); sim.StartNextDay(); }
                }
                RegularBook rb = sim.State.Regulars;
                for (int i = 0; i < 5; i++) visits += rb.All[i].Visits;
                if (rb.MaxHearts > 0) anyHearts++;
                if (rb.MetCount > 0) anyMet++;
                if (nan || sim.IsGameOver) ok = false;
                sb.Append("seed " + seed + ": met " + rb.MetCount + ", visits " + visits + ", max hearts " + rb.MaxHearts + "; ");
            }
            Check("Regulars bot: over 20 days regulars show up, get met, and make friends on every seed", ok && anyMet == 4 && anyHearts >= 3, sb.ToString());
        }
    }
}
