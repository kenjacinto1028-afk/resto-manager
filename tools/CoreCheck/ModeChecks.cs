using System;
using System.Collections.Generic;
using System.Linq;
using Cafe.Core;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace CoreCheck
{
    /// <summary>Step 7.1 and 7.2: game modes and sandbox (docs/specs/7.1-modes-sandbox.md).</summary>
    internal static partial class Program
    {
        private static void CheckModes()
        {
            CheckModeStorySame();
            CheckModePresets();
            CheckModeStarts();
            CheckModeRules();
            CheckModeMoney();
            CheckModeSaves();
            CheckModeReviewFixes();
        }

        private static void CheckModeReviewFixes()
        {
            // the agency and the inspector follow "all unlocked"
            Simulation all = ModeGame(new ModeRules { AllUnlocked = true, StartCash = 50000 });
            Check("modes: all unlocked opens the staffing agency", all.State.ChaptersCompleted == 0 && all.AgencyUnlocked, "");
            all.State.Wallet.Cash = 50000;
            ModeDay(all, new BotState());
            Check("modes: all unlocked brings the inspector", all.State.Inspector.NextDay > 0, all.State.Inspector.NextDay + "");
            System.Reflection.MethodInfo fits = typeof(Simulation).GetMethod("MomentFits", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Simulation noIns = ModeGame(new ModeRules { AllUnlocked = true, Inspector = false });
            all.State.Clean.Score = noIns.State.Clean.Score = 10;
            Check("modes: the inspector tip needs an inspector", (bool)fits.Invoke(all, new object[] { MomentIds.InspectorTip }) && !(bool)fits.Invoke(noIns, new object[] { MomentIds.InspectorTip }), "");

            // staff trouble off: an unhappy or happy person works like anybody else
            Simulation moody = ModeGame(new ModeRules { StaffMood = false });
            Employee sad = new Employee { Id = "sad", Name = "Sad", Role = "Cook", Personality = "Cheerful", Cook = 3, Service = 3, Charm = 3, Quirk = "", Wage = 7, Morale = 10 };
            moody.State.Staff.People.Add(sad);
            moody.State.Staff.Schedule.ClearAll();
            moody.State.Staff.AutoFill(9, false);
            moody.State.Staff.MarkTodayDirty();
            RunDay(moody, null);
            Check("modes: with staff trouble off an old bad mood slows nobody", Math.Abs(sad.ServeMult - 1.0) < 1e-9 || Math.Abs(sad.ServeMult - Balance.Staff.TiredFactor) < 1e-9, sad.ServeMult + "");
            Employee glad = new Employee { Id = "x", Name = "X", Morale = 85, Charm = 3, Quirk = "" };
            Check("modes: with staff trouble off a happy server adds no charm",
                Math.Abs(Rating.Raw(5, 4, 1, glad, false, false, new Rng(7), 0, Balance.Rating.PriceHighRatio, false)
                    - Rating.Raw(5, 4, 1, new Employee { Id = "y", Name = "Y", Morale = 60, Charm = 3, Quirk = "" }, false, false, new Rng(7))) < 1e-9, "");

            // "no bad batch in the first 5 days" counts your days, not the calendar's
            int early = 0, later = 0;
            List<KeyValuePair<string, int>> lines = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("bulk_hotdog", 5), new KeyValuePair<string, int>("butcher_burger", 5) };
            for (uint seed = 1; seed <= 200; seed++)
            {
                Simulation w = ModeGame(new ModeRules { StartSeason = 3 }, seed);
                w.State.Tutorial.On = false;
                for (int day = 1; day <= 4; day++) if (w.PickBadBatch(lines, w.State.Day + day) != null) early++;
                if (w.PickBadBatch(lines, w.State.Day + 5) != null) later++;
            }
            Check("modes: a later season still has 5 days without a bad batch", early == 0 && later > 0, early + " / " + later);
        }

        private static Simulation ModeGame(ModeRules r, uint seed = 71) { return Simulation.NewGame(seed, Modes.Sandbox, r); }

        private static string Snap(Simulation sim, bool dropMode)
        {
            JObject o = JObject.Parse(JsonConvert.SerializeObject(sim.MorningSnapshot));
            if (dropMode)
            {
                o.Remove("mode");
                if (o["progress"] is JObject p) p.Remove("achievements");
                // the newspaper's milestone story is about achievements
                if (o["scrapbook"] is JObject book && book["clips"] is JArray clips)
                    for (int i = clips.Count - 1; i >= 0; i--)
                        if ((string)clips[i]["section"] == "Milestones") clips[i].Remove();
            }
            return o.ToString(Formatting.None);
        }

        /// <summary>One bot day and on to the next morning. False when the game is over.</summary>
        private static bool ModeDay(Simulation sim, BotState bot)
        {
            RunBotDay(sim, bot);
            if (sim.Phase == DayPhase.GameOver) return false;
            BotRestock(sim, bot);
            if (!sim.StartNextDay()) { sim.ClearOrder(); if (!sim.StartNextDay()) return false; }
            return true;
        }

        private static void CheckModeStorySame()
        {
            Simulation a = Simulation.NewGame(71);
            Simulation b = Simulation.NewGame(71, Modes.Story, new ModeRules { Rival = false, StartCash = 5000 });
            Simulation s = ModeGame(new ModeRules(), 71);
            BotState ba = new BotState(), bb = new BotState(), bs = new BotState();
            bool same = true, sandboxSame = true, noBlock = true;
            int diffDay = 0, days = 0;
            for (int d = 0; d < 30; d++)
            {
                if (Snap(a, false) != Snap(b, false)) same = false;
                if (Snap(a, true) != Snap(s, true)) { sandboxSame = false; if (diffDay == 0) diffDay = a.Day; }
                if (Snap(a, false).Contains("\"mode\":{\"id\"")) noBlock = false;
                days = a.Day;
                bool go = ModeDay(a, ba);
                bool gb = ModeDay(b, bb);
                bool gs = ModeDay(s, bs);
                if (go != gb || go != gs) same = false;
                if (!go) break;
            }
            Check("modes: a story game ignores sandbox rules and plays the same for 30 days", same && days >= 30, "day " + days);
            Check("modes: a story save has no mode block", noBlock && a.MorningSnapshot.Mode == null, "");
            Check("modes: default sandbox rules change nothing but the achievements (30 days)", sandboxSame, "first difference day " + diffDay);
            Check("modes: story earns achievements, sandbox none", a.Progress.EarnedCount > 0 && s.Progress.EarnedCount == 0, a.Progress.EarnedCount + " / " + s.Progress.EarnedCount);
        }

        private static void CheckModePresets()
        {
            foreach (ModePreset p in ModePreset.All)
            {
                string error = null;
                int days = 0;
                try
                {
                    Simulation sim = ModeGame(p.Make(), 5);
                    BotState bot = new BotState();
                    for (; days < 10; days++) if (!ModeDay(sim, bot)) break;
                }
                catch (Exception e) { error = e.GetType().Name + " " + e.Message; }
                Check("modes: preset " + p.Name + " starts and runs 10 days", error == null && days == 10, error ?? days + " days");
            }
        }

        private static void CheckModeStarts()
        {
            List<string> bad = new List<string>();
            int made = 0;
            for (int chapter = 0; chapter <= ProgressCatalog.Chapters.Length; chapter++)
                foreach (PlaceDef place in Catalog.Neighbourhoods.Where(p => p.City == "home"))
                    for (int season = 0; season < 4; season++)
                    {
                        string id = "chapter " + chapter + " " + place.Id + " season " + season;
                        try
                        {
                            Simulation sim = ModeGame(new ModeRules { StartChapter = chapter, StartPlace = place.Id, StartSeason = season }, 9);
                            made++;
                            bool ok = sim.Day == 1 + season * 14 && sim.DaysPlayed == 1 && sim.State.ChaptersCompleted == chapter && Near(sim.Cash, 120, 1e-9)
                                && sim.AtRestaurant == !place.IsCorner && (place.IsCorner || (sim.City.Rented == place.Id && sim.City.Deposit == 0))
                                && sim.State.Tutorial.On == (chapter == 0 && place.IsCorner) && (chapter < 3 || sim.Owns(Catalog.UpFryer));
                            Simulation back = Simulation.FromSave(JsonConvert.DeserializeObject<SaveState>(JsonConvert.SerializeObject(sim.MorningSnapshot)));
                            ok = ok && back.Day == sim.Day && back.DaysPlayed == 1 && back.Mode.IsSandbox && back.AtRestaurant == sim.AtRestaurant
                                && back.State.ChaptersCompleted == chapter && back.Mode.Rules.StartPlace == place.Id;
                            RunDay(sim, null);
                            ok = ok && sim.Phase != DayPhase.Open && (sim.Phase == DayPhase.GameOver || sim.StartNextDay());
                            if (!ok) bad.Add(id);
                        }
                        catch (Exception e) { bad.Add(id + ": " + e.GetType().Name + " " + e.Message); }
                    }
            Check("modes: every start chapter x street x season makes a game that saves, loads and runs a day", bad.Count == 0 && made > 0,
                made + " games, " + bad.Count + " bad " + (bad.Count > 0 ? bad[0] : ""));

            Simulation c5 = ModeGame(new ModeRules { StartChapter = 5 });
            Check("modes: a start chapter ticks the earlier goals and pays nothing", c5.State.Progress.GoalDone(ProgressCatalog.Chapters[0].Goals[0].Id) && Near(c5.Cash, 120, 1e-9), "cash " + F(c5.Cash));
            Check("modes: the first day of a winter street game is its first day", ModeGame(new ModeRules { StartSeason = 3, StartPlace = "office" }).DaysPlayed == 1, "");
        }

        private static void CheckModeRules()
        {
            // rival
            Simulation on = ModeGame(new ModeRules()), off = ModeGame(new ModeRules { Rival = false });
            BotState b1 = new BotState(), b2 = new BotState();
            for (int d = 0; d < 14; d++) { on.State.Wallet.Cash = off.State.Wallet.Cash = 500; ModeDay(on, b1); ModeDay(off, b2); }
            Check("modes: rival on announces Marco, off never does", on.State.Rival.Announced && !off.State.Rival.Announced && !off.State.Rival.Active && !off.MarcoHere, "");
            Simulation street = ModeGame(new ModeRules { Rival = false, StartPlace = "office", StartCash = 50000 });
            BotState b3 = new BotState();
            for (int d = 0; d < 14; d++) ModeDay(street, b3);
            bool anyStreet = false;
            foreach (StreetRival r in street.State.StreetRivals.All) anyStreet |= r.Announced || r.Active;
            Check("modes: rival off covers the street rivals", !anyStreet, "");

            // inspector
            Simulation ins = ModeGame(new ModeRules { Inspector = false, StartChapter = 2, StartCash = 50000 });
            BotState b4 = new BotState();
            bool planned = false;
            for (int d = 0; d < 20; d++) { ModeDay(ins, b4); planned |= ins.State.Inspector.NextDay > 0; }
            Check("modes: inspector off plans no visit", !planned, "");

            // spoilage
            Simulation sp = ModeGame(new ModeRules { Spoilage = false }), sp2 = ModeGame(new ModeRules());
            foreach (Simulation x in new[] { sp, sp2 }) x.State.Stock.Receive(Catalog.HotDog, 40, 2, 40.0, 1);
            int had = sp.State.Stock.Qty(Catalog.HotDog), had2 = sp2.State.Stock.Qty(Catalog.HotDog);
            foreach (Simulation x in new[] { sp, sp2 }) { x.State.Wallet.Cash = 500; RunDay(x, null); x.ClearOrder(); x.StartNextDay(); }
            int sold = had - sp.State.Stock.Qty(Catalog.HotDog);
            Check("modes: without spoilage unsold food stays on the shelf", sp.State.Stock.Qty(Catalog.HotDog) > sp2.State.Stock.Qty(Catalog.HotDog) && sold <= sp.LastReport.Served * 2 + 1,
                sp.State.Stock.Qty(Catalog.HotDog) + " vs " + sp2.State.Stock.Qty(Catalog.HotDog) + " of " + had + "/" + had2);

            // bankruptcy
            Simulation br = ModeGame(new ModeRules { Bankruptcy = false }), br2 = ModeGame(new ModeRules());
            bool rescue = false;
            for (int d = 0; d < 4; d++)
            {
                br.State.Wallet.Cash = br2.State.Wallet.Cash = -5000;
                RunDay(br, null); RunDay(br2, null);
                rescue |= br.RescueOpen;
                br.ClearOrder(); br2.ClearOrder();
                br.StartNextDay(); br2.StartNextDay();
            }
            Check("modes: without bankruptcy the game goes on below $0 with no Money trouble", br.Phase == DayPhase.Open && !rescue && br2.Phase == DayPhase.GameOver, br.Phase + " / " + br2.Phase);

            // staff trouble
            Simulation st = ModeGame(new ModeRules { StaffMood = false, StartCash = 50000 }), st2 = ModeGame(new ModeRules { StartCash = 50000 });
            foreach (Simulation x in new[] { st, st2 }) { x.RunAd("window"); }
            for (int d = 0; d < 3; d++) foreach (Simulation x in new[] { st, st2 }) { RunDay(x, null); x.ClearOrder(); x.StartNextDay(); }
            if (st.State.Staff.Applicants.Count > 0 && st2.State.Staff.Applicants.Count > 0)
            {
                st.Hire(st.State.Staff.Applicants[0].Id);
                st2.Hire(st2.State.Staff.Applicants[0].Id);
            }
            int staffHad = st.State.Staff.People.Count;
            foreach (Simulation x in new[] { st, st2 })
                foreach (Employee e in x.State.Staff.People) { e.Morale = 1; e.Stress = Balance.Growth.StressMax; }
            foreach (Simulation x in new[] { st, st2 }) { RunDay(x, null); x.ClearOrder(); x.StartNextDay(); }
            bool calm = staffHad > 0 && st.State.Staff.People.Count == staffHad;
            foreach (Employee e in st.State.Staff.People) calm &= e.Morale == 1 && e.Stress == 0 && e.ForcedRest == 0 && e.NoticeDays == 0 && e.RaiseAsk == 0;
            bool upset = false;
            foreach (Employee e in st2.State.Staff.People) upset |= e.Stress > 0 || e.ForcedRest > 0 || e.NoticeDays > 0;
            Check("modes: without staff trouble morale stays and nobody burns out, sulks or leaves", calm && upset, "hired " + staffHad);

            // needs and market
            Simulation nm = ModeGame(new ModeRules { NeedsAndMarket = false, StartChapter = 5 });
            Simulation nm2 = ModeGame(new ModeRules { StartChapter = 5 });
            Check("modes: needs and market off freezes both", nm.State.Market.Frozen && nm.State.Needs.Frozen && !nm2.State.Market.Frozen && !nm2.State.Needs.Frozen, "");

            // guests
            Simulation g1 = ModeGame(new ModeRules()), g2 = ModeGame(new ModeRules { Guests = 2.0 }), g3 = ModeGame(new ModeRules { Guests = 0.5 });
            Check("modes: guests x2 and x0.5 scale the passersby", Near(g2.WalkerFactor(), g1.WalkerFactor() * 2, 1e-9) && Near(g3.WalkerFactor(), g1.WalkerFactor() * 0.5, 1e-9), F(g1.WalkerFactor()));

            // everything unlocked
            Simulation all = ModeGame(new ModeRules { AllUnlocked = true });
            Check("modes: everything unlocked opens the locks but not the chapters", all.State.ChaptersCompleted == 0 && all.State.UnlockChapters == ProgressCatalog.Chapters.Length
                && all.CityRentReason("station") != "Finish Chapter 4 first." && all.SupplierLevel("butcher") == Balance.Loyalty.ReserveLevel, all.CityRentReason("station") ?? "");

            // weather lock
            foreach (string w in new[] { ModeRules.WeatherSunny, ModeRules.WeatherRain, ModeRules.WeatherSnow })
            {
                Simulation wl = ModeGame(new ModeRules { WeatherLock = w, StartCash = 50000 });
                BotState wb = new BotState();
                int wrong = 0, days = 0;
                for (; days < 40; days++)
                {
                    if (Calendar.HolidayOn(wl.Day) == null)
                    {
                        EventDef ev = wl.TodayEvent;
                        bool ok = w == ModeRules.WeatherSunny ? !ev.Rain && !ev.Snow && !wl.State.Weather.AnyRainToday
                            : w == ModeRules.WeatherRain ? ev.Id == Balance.Modes.RainEvent && wl.State.Weather.AnyRainToday
                            : ev.Id == Catalog.EventSnow && !wl.State.Weather.AnyRainToday;
                        if (!ok) wrong++;
                    }
                    if (!ModeDay(wl, wb)) break;
                }
                Check("modes: weather lock " + w + " holds for 40 days", wrong == 0 && days == 40, wrong + " wrong of " + days);
            }

            // free building
            Simulation fb = ModeGame(new ModeRules { FreeBuilding = true, StartPlace = "office" });
            Simulation paid = ModeGame(new ModeRules { StartPlace = "office", StartCash = 50000 });
            UpgradeDef sign = Catalog.Upgrade(Catalog.UpSign);
            double before = fb.Cash, paidBefore = paid.Cash;
            bool bought = fb.BuyUpgrade(sign.Id) && paid.BuyUpgrade(sign.Id);
            Check("modes: free building costs and refunds nothing", bought && Near(fb.Cash, before, 1e-9) && Near(paid.Cash, paidBefore - sign.Price, 1e-9)
                && fb.UpgradeCost(sign) == 0 && fb.BuildCost(100) == 0 && fb.SellBackPrice(sign.Id) == 0 && paid.SellBackPrice(sign.Id) > 0, F(fb.Cash));

            // changing rules during a game
            Simulation ch = ModeGame(new ModeRules());
            ModeRules next = ch.Mode.Upcoming.Clone();
            next.Rival = false; next.Guests = 3.0; next.StartCash = 99999; next.StartChapter = 4;
            ch.SetRules(next);
            bool atOnce = ch.Mode.Rules.Guests == 3.0 && ch.Mode.Rules.Rival && !ch.Mode.Upcoming.Rival && ch.Mode.Upcoming.StartChapter == 0 && ch.Mode.Upcoming.StartCash == Balance.Start.Cash;
            Simulation reloaded = Simulation.FromSave(ch.MorningSnapshot);
            RunDay(ch, null); ch.ClearOrder(); ch.StartNextDay();
            Check("modes: guests change at once, other rules next morning, start rules never", atOnce && !ch.Mode.Rules.Rival && ch.Mode.Pending == null, "");
            Check("modes: a rule changed today survives save and load", !reloaded.Mode.Rules.Rival && reloaded.Mode.Rules.Guests == 3.0, "");
            Check("modes: a story game refuses rule changes", !Simulation.NewGame(3).SetRules(next), "");
        }

        private static void CheckModeMoney()
        {
            Simulation sim = ModeGame(new ModeRules { UnlimitedMoney = true, AllUnlocked = true });
            BotState bot = new BotState();
            bool full = sim.Cash == Balance.Modes.UnlimitedCash;
            double spentProfit = 0;
            for (int d = 0; d < 10; d++)
            {
                if (d == 1) { foreach (UpgradeDef u in Catalog.Upgrades) if (sim.BuyBlockReason(u.Id) == null) { sim.BuyUpgrade(u.Id); full &= sim.Cash == Balance.Modes.UnlimitedCash; } }
                RunBotDay(sim, bot);
                full &= sim.Cash == Balance.Modes.UnlimitedCash;
                spentProfit = sim.ProfitToday;
                BotRestock(sim, bot);
                if (!sim.StartNextDay()) { full = false; break; }
                full &= sim.Cash == Balance.Modes.UnlimitedCash;
            }
            Check("modes: unlimited money never drops", full, F(sim.Cash));
            Check("modes: with unlimited money the day still has a real profit for goals", Math.Abs(spentProfit) < 100000 && sim.State.LifetimeServed > 0, F(spentProfit));

            Simulation t = ModeGame(new ModeRules());
            double profit = t.ProfitToday;
            ModeRules r = t.Mode.Upcoming.Clone();
            r.UnlimitedMoney = true;
            t.SetRules(r);
            bool turnedOn = t.Cash == Balance.Modes.UnlimitedCash && Near(t.ProfitToday, profit, 1e-6);
            r.UnlimitedMoney = false;
            t.SetRules(r);
            Check("modes: switching unlimited money is not profit", turnedOn && Near(t.ProfitToday, profit, 1e-6), F(t.ProfitToday));
        }

        private static void CheckModeSaves()
        {
            MemorySaveStore store = new MemorySaveStore();
            int tick = 0;
            SaveService saves = new SaveService(store, () => "2026-01-01T00:00:" + (tick++).ToString("00") + "Z");

            Simulation story = Simulation.NewGame(11);
            saves.Save("autosave", story);
            saves.Save("slot1", story);
            saves.SaveDaily(story);
            string storyText = store.Read("autosave"), slotText = store.Read("slot1"), dayText = store.Read("day-1");

            Simulation box = ModeGame(new ModeRules { Rival = false, Guests = 1.5, WeatherLock = ModeRules.WeatherRain, StartSeason = 1 });
            bool refused = !saves.Save("autosave", box) && !saves.Save("slot1", box) && !saves.Save("day-1", box) && !saves.Save("challenge-slot1", box)
                && !saves.Save("sandbox-slot1", story);
            Check("modes: a game is never written under another mode's save name", refused && store.Read("autosave") == storyText, "");

            saves.Prefix = Modes.Prefix(Modes.Sandbox);
            saves.Save(saves.Slot("autosave"), box);
            saves.Save(saves.Slot("slot1"), box);
            BotState bot = new BotState();
            for (int d = 0; d < 10; d++) { saves.SaveDaily(box); ModeDay(box, bot); }
            saves.RestartFromLastWeek();
            saves.ClearDaily(Modes.Sandbox);
            saves.ClearDaily(Modes.Story);
            Check("modes: sandbox saving, pruning and restarting leave the story files alone",
                store.Read("autosave") == storyText && store.Read("slot1") == slotText && store.Read("day-1") == dayText && saves.DailyList().Count == 0, "");

            for (int d = 0; d < 3; d++) { saves.SaveDaily(box); ModeDay(box, bot); }
            Simulation again = saves.RestartFromLastWeek();
            Check("modes: last week's restart stays in its mode", again != null && again.Mode.IsSandbox && saves.DailyList().Count == 1, "");
            saves.Prefix = "";
            Simulation back = saves.RestartFromLastWeek();
            Check("modes: the story restart loads a story", back != null && back.Mode.IsStory, "");

            Simulation loaded = saves.Load("sandbox-slot1");
            Check("modes: rules survive save and load", loaded != null && loaded.Mode.IsSandbox && !loaded.Mode.Rules.Rival && loaded.Mode.Rules.Guests == 1.5
                && loaded.Mode.Rules.WeatherLock == ModeRules.WeatherRain && loaded.Mode.Rules.StartSeason == 1 && loaded.DaysPlayed == 1 && loaded.Day == 15, "");

            List<SlotInfo> allSaves = saves.ListAll();
            Check("modes: the load table lists every mode", allSaves.Count == 4 && allSaves.FindAll(s => s.Mode == Modes.Sandbox).Count == 2 && saves.List().Count == 4
                && saves.List()[0].Name == "autosave", allSaves.Count.ToString());
            Check("modes: the game opens with the newest autosave of any mode", saves.NewestAutosave() == "sandbox-autosave", saves.NewestAutosave());
            saves.Save("autosave", story);
            Check("modes: and with the story once that is newest", saves.NewestAutosave() == "autosave", saves.NewestAutosave());
            Check("modes: each mode knows its own autosave", saves.HasAutosave(Modes.Story) && saves.HasAutosave(Modes.Sandbox) && !saves.HasAutosave(Modes.Challenge), "");

            // old, silly and foreign saves
            JObject root = JObject.Parse(storyText);
            Simulation old = Simulation.FromSave(saves.FromJson(storyText).State);
            Check("modes: a save without a mode block is a story with the default rules", ((JObject)root["state"])["mode"] == null && old.Mode.IsStory && old.Mode.Rules.Differences().Count == 0, "");

            root["state"]["mode"] = JObject.Parse("{\"id\":\"sandbox\",\"firstDay\":500,\"rules\":{\"guests\":17,\"startCash\":-4,\"startChapter\":99,\"startPlace\":\"moon\",\"startSeason\":\"monsoon\",\"weather\":\"frogs\",\"rival\":\"no\",\"newRule\":true}}");
            store.Write("sandbox-slot2", root.ToString());
            Simulation silly = saves.Load("sandbox-slot2");
            Check("modes: silly values go to the nearest choice and unknown rules are ignored", silly != null && silly.Mode.Rules.Guests == 3.0 && silly.Mode.Rules.StartCash == 100
                && silly.Mode.Rules.StartChapter == ProgressCatalog.Chapters.Length && silly.Mode.Rules.StartPlace == Balance.City.CornerId && silly.Mode.Rules.StartSeason == 0
                && silly.Mode.Rules.WeatherLock == ModeRules.WeatherOff && silly.Mode.Rules.Rival && silly.Mode.FirstDay == silly.Day, "");

            root["state"]["mode"] = JObject.Parse("{\"id\":\"space\"}");
            store.Write("slot2", root.ToString());
            Simulation unknown = saves.Load("slot2");
            saves.Prefix = "";
            Check("modes: an unknown mode never writes over the story", unknown != null && unknown.Mode.IsSandbox && !saves.Save("autosave", unknown), "");

            store.Write("sandbox-slot3", storyText);
            Simulation foreign = saves.Load("sandbox-slot3");
            Check("modes: a story file under a sandbox name loads as sandbox", foreign != null && foreign.Mode.IsSandbox && !saves.Save("autosave", foreign), "");
        }
    }
}
