using System;
using System.Collections.Generic;
using System.Linq;
using Cafe.Core;
using Cafe.Unity;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace CoreCheck
{
    /// <summary>Step 7.3 and 7.4: challenges and the weekly challenge (docs/specs/7.3-challenges.md).</summary>
    internal static partial class Program
    {
        private static void CheckChallenges()
        {
            CheckGoalSkips();
            CheckChallengeStarts();
            CheckChallengeRules();
            CheckChallengePlay();
            CheckChallengeEnd();
            CheckRecords();
            CheckWeekly();
            CheckChallengeReviewFixes();
        }

        private static void CheckChallengeReviewFixes()
        {
            // "no loans" also in Money trouble, and there is still a way on
            Simulation s = Ch("debt");
            s.State.Wallet.Cash = -100;
            RunDay(s, null);
            Check("rules: no loans also means no family loan in Money trouble", s.RescueOpen && s.FamilyLoanBlockReason() == "This challenge allows no loans."
                && !s.TakeFamilyLoan() && !s.TakeEmergencyLoan() && s.State.Rescue.FamilyLoanLeft == 0, s.Phase + " " + s.FamilyLoanBlockReason());
            s.DeclineRescue();
            s.ClearOrder();
            Check("rules: and I'll manage still goes on", !s.RescueOpen && s.StartNextDay() && s.Phase == DayPhase.Open, s.Phase + "");

            // a challenge that cannot be read
            foreach (string run in new[] { "{\"id\":\"nosuch\"}", "7", null })
            {
                MemorySaveStore store = new MemorySaveStore();
                SaveService saves = new SaveService(store, () => "2026-01-01T00:00:00Z");
                Simulation c = Ch("winter");
                SaveState morning = JsonConvert.DeserializeObject<SaveState>(JsonConvert.SerializeObject(c.MorningSnapshot));
                JObject mode = (JObject)morning.Mode;
                if (run == null) mode.Remove("run"); else mode["run"] = JToken.Parse(run);
                Simulation lost = Simulation.FromSave(morning);
                saves.Prefix = "challenge-";
                saves.SaveDaily(lost);
                bool ok = lost.ChallengeUnreadable && lost.Challenge == null && !saves.Save("sandbox-slot1", lost) && !saves.Save("slot1", lost)
                    && !store.Exists("autosave") && !store.Exists("sandbox-autosave") && lost.KeepPlayingBlockReason() == null && lost.KeepPlaying()
                    && lost.State.Mode.IsSandbox && lost.State.Mode.Rules.SnowDays.Length == 4 && !lost.ChallengeUnreadable;
                Check("challenges: an unreadable run (" + (run ?? "missing") + ") can go on in Sandbox, only when asked", ok, saves.LastError);
            }
            Check("challenges: a readable one in progress cannot keep playing", !Ch("winter").KeepPlaying() && !Simulation.NewGame(71).KeepPlaying(), "");

            // records: the backup, the notice, old weeks, the redraw counter, "try again"
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "records-" + Guid.NewGuid().ToString("N"));
            FileSaveStore disk = new FileSaveStore(folder);
            ChallengeDef d = ChallengeCatalog.Get("winter");
            Records r = new Records();
            int before = r.Version;
            r.Offer(d, d.Gold, 0, "2026-01-01");
            Check("records: the version goes up when a record changes, and only then", r.Version == before + 1 && !r.Offer(d, d.Bronze, 0, "x") && r.Version == before + 1, "");
            r.Save(disk);
            r.Save(disk);
            string main = System.IO.Path.Combine(folder, Records.StoreName + ".json");
            System.IO.File.Delete(main);
            Records gone = Records.Load(disk);
            Check("records: a missing file with a backup loads the backup", gone.Restored && gone.Medals(3) == 1 && gone.Notice.Contains("restored from the backup"), gone.Notice);
            System.IO.File.WriteAllText(main, "{{{");
            Records bad = Records.Load(disk);
            Check("records: a damaged file with a backup says it was restored", bad.Restored && bad.Medals(3) == 1 && bad.Notice.Contains("restored"), bad.Notice);
            System.IO.File.WriteAllText(main + ".bak", "{{{");
            Records both = Records.Load(disk);
            Check("records: with both damaged it says they start from empty", !both.Restored && both.Challenges.Count == 0 && both.Notice.Contains("start again from empty"), both.Notice);
            disk.Delete(Records.StoreName);
            Check("records: nothing there, nothing to say", Records.Load(disk).Notice == null, "");
            System.IO.Directory.Delete(folder);

            Records weeks = new Records();
            for (int w = 101; w <= 108; w++) weeks.Offer(WeeklyChallenge.For(w), 5, 0, "d");
            int v = weeks.Version;
            Check("records: a week older than the eight kept is not a new record", !weeks.Offer(WeeklyChallenge.For(90), 999999, 0, "d") && weeks.Version == v && weeks.Weeks.Count == 8, "");
            Check("weekly: try again starts this week's, others the same one", ChallengeCatalog.Again(WeeklyChallenge.For(100), 103).Week == 103 && ChallengeCatalog.Again(d, 103) == d, "");
            bool never = Catalog.Neighbourhoods.All(p => Balance.Weekly.Base(p.Id, ChallengeScore.Profit, 10) >= Balance.Weekly.Base(p.Id, ChallengeScore.Profit, 7));
            Check("weekly: ten days never ask for less money than seven", never, "");
        }

        private static Simulation Ch(string id, string place = null) { return Simulation.NewChallenge(ChallengeCatalog.Get(id), 71, place); }

        /// <summary>One day without the bot's shopping (it would not know these rules any better) and on to tomorrow.</summary>
        private static bool ChDay(Simulation sim, BotState bot)
        {
            RunBotDay(sim, bot);
            if (sim.Phase == DayPhase.GameOver || sim.ChallengeFinished) return false;
            BotRestock(sim, bot);
            if (!sim.StartNextDay()) { sim.ClearOrder(); if (!sim.StartNextDay()) return false; }
            return true;
        }

        private static bool OnMenu(Simulation sim, string item) { return (bool)typeof(Simulation).GetMethod("OnSale", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(sim, new object[] { item }); }

        private static void CheckGoalSkips()
        {
            Simulation off = ModeGame(new ModeRules { Rival = false, StartChapter = 2 });
            Simulation on = ModeGame(new ModeRules { StartChapter = 2 });
            Check("goals: with rivals off the rival goal is skipped and says why", off.GoalSkipReason("rival5") == "no rivals" && on.GoalSkipReason("rival5") == null, "");
            ChapterDef three = ProgressCatalog.Chapters.First(c => c.Goals.Any(g => g.Id == "rival5"));
            int index = Array.IndexOf(ProgressCatalog.Chapters, three);
            foreach (Simulation s in new[] { off, on })
            {
                // meet every other goal of the rival chapter
                s.State.Progress.SkipChapters(index);
                HashSet<string> done = (HashSet<string>)typeof(Progress).GetField("_goalsDone", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(s.State.Progress);
                foreach (GoalDef g in three.Goals.Where(g => g.Id != "rival5")) done.Add(g.Id);
                s.State.Progress.Check(s);
            }
            Check("goals: a skipped goal does not block the chapter", off.State.ChaptersCompleted == index + 1 && on.State.ChaptersCompleted == index,
                off.State.ChaptersCompleted + " / " + on.State.ChaptersCompleted);
            Check("goals: a skipped goal is not recorded as done", !off.State.Progress.GoalDone("rival5"), "");

            Simulation ins = ModeGame(new ModeRules { Inspector = false, StartChapter = 7 });
            Check("goals: no inspector and no sticker: the franchise goals stay", ins.GoalSkipReason("franchise3") == null && ins.GoalSkipReason("franchisegood") == null, "");
            ins.State.Inspector.Grade = "B";
            Check("goals: no inspector and a B that can never change: the franchise goals are skipped",
                ins.GoalSkipReason("franchise3") == "no inspector" && ins.GoalSkipReason("franchisegood") == "no inspector" && ins.GoalSkipReason("rival5") == null, "");
            Simulation story = Simulation.NewGame(71);
            story.State.Inspector.Grade = "B";
            Check("goals: nothing is skipped in Story", ProgressCatalog.Chapters.All(c => c.Goals.All(g => story.GoalSkipReason(g.Id) == null)), "");
        }

        private static void CheckChallengeStarts()
        {
            Check("challenges: twelve of them, with rising medal numbers",
                ChallengeCatalog.All.Length == 12 && ChallengeCatalog.All.Select(d => d.Id).Distinct().Count() == 12 && ChallengeCatalog.All.All(d => d.Bronze < d.Silver && d.Silver < d.Gold), "");
            foreach (ChallengeDef d in ChallengeCatalog.All)
            {
                Simulation s = Simulation.NewChallenge(d, 71);
                ModeRules r = s.State.Mode.Rules;
                bool ok = s.State.Mode.IsChallenge && s.Challenge == d && s.Phase == DayPhase.Open && s.DaysPlayed == 1 && s.ChallengeDaysLeft == d.Days
                    && Math.Abs(s.Cash - r.StartCash) < 0.01 && s.State.ChaptersCompleted >= Math.Min(r.StartChapter, 1) && !s.State.Tutorial.On
;
                SaveService saves = new SaveService(new MemorySaveStore());
                saves.Prefix = "challenge-";
                saves.SaveDaily(s);
                Simulation back = saves.Load(saves.Slot(SaveService.DailySlotFor(1)));
                ok = ok && back != null && back.State.Mode.IsChallenge && back.Challenge.Id == d.Id
                    && JsonConvert.SerializeObject(back.MorningSnapshot.Mode) == JsonConvert.SerializeObject(s.MorningSnapshot.Mode);
                Check("challenges: " + d.Id + " starts, saves and loads with its rules", ok, saves.LastError);
            }
        }

        private static void CheckChallengeRules()
        {
            Simulation s = Ch("winter");
            string snow = "";
            BotState bot = new BotState();
            for (int d = 1; d <= 6; d++) { snow += s.TodayEvent.Id == Catalog.EventSnow ? "s" : "-"; s.State.Wallet.Cash = 500; if (!ChDay(s, bot)) break; }
            Check("rules: winter snows on days 3 and 6", snow.Length == 6 && snow[2] == 's' && snow[5] == 's', snow);

            s = Ch("debt");
            s.State.Wallet.Cash = 5000;
            Check("rules: inherited debt owes the expansion loan and allows no other", s.State.Bank.LoanId == Catalog.LoanExpansion && s.State.Bank.PrincipalLeft > 1999
                && s.LoanBlockReason(Catalog.LoanSmall) == "This challenge allows no loans." && !s.TakeLoan(Catalog.LoanSmall) && Math.Abs(s.ChallengeScoreNow() - (5000 - s.State.Bank.PrincipalLeft)) < 0.01, s.LoanBlockReason(Catalog.LoanSmall));

            s = Ch("nightowl");
            bool hours = s.State.Clock.OpenMinute >= 18 * 60;
            s.SetOpenHour(8);
            hours &= s.State.Clock.PlannedOpenMinute == 18 * 60 && s.OpenHourBlockReason(8).StartsWith("This challenge allows opening from") && s.OpenHourBlockReason(19) == null;
            s.State.Wallet.Cash = 3000;
            ChDay(s, new BotState());
            Check("rules: night owl opens only from 18:00", hours && s.State.Clock.OpenMinute >= 18 * 60 && s.State.Clock.CloseMinute <= 24 * 60, s.State.Clock.OpenMinute + "");

            s = Ch("nightowl");
            RunDay(s, null);
            Check("rules: night owl has somebody to serve on the first evening", s.LastReport.Served > 0 && !Simulation.NewGame(71).State.Staff.CanWork(Simulation.NewGame(71).State.Staff.People[0], 20), s.LastReport.Served + "");

            s = Ch("skeleton");
            s.State.Wallet.Cash = 9000;
            s.RunAd("window");
            int hired = 0;
            for (int i = 0; i < 5; i++)
            {
                s.State.Staff.Applicants.Add(new Employee { Id = "t" + i, Name = "T" + i, Role = "Cook", Personality = "Cheerful", Wage = 7, Quirk = "" });
                if (s.Hire("t" + i, Contracts.Full)) hired++;
            }
            Check("rules: skeleton crew allows 2 hired people and no promotions", hired == 2 && s.HiredCount == 2
                && s.HireBlockReason("t4", Contracts.Full) == "This challenge allows 2 hired people." && s.TempBlockReason("Cook") != null
                && s.PromoteBlockReason(s.State.Staff.People.Last().Id, Balance.Growth.TitleLead) == "This challenge allows no promotions.", hired + " " + s.HireBlockReason("t4", Contracts.Full));

            s = Ch("rival");
            Check("rules: Marco is open on day 1", s.MarcoHere && s.State.Rival.Active, "");

            s = Ch("critics");
            s.State.Wallet.Cash = 9000;
            bool critic = s.Critic.Active;
            ChDay(s, new BotState());
            Check("rules: a critic comes every day", critic && s.Critic.Active, "");

            s = Ch("gradec");
            Check("rules: grade C rescue starts dirty with a C and an inspector on day 5", s.State.Inspector.Grade == "C" && Math.Abs(s.State.Clean.Score - 40) < 0.5
                && s.State.Inspector.NextDay == 5 && s.ChallengeScoreNow() == 0, s.State.Inspector.NextDay + " " + s.State.Clean.Score);

            s = Ch("budget");
            foreach (MenuItemDef m in Catalog.Items) { s.State.Prices.Set(m.Id, 99); for (int i = 0; i < 40; i++) s.StepPrice(m.Id, 1); }
            s.State.Specials.SetPrice(Catalog.SpecialFries, 9);
            Check("rules: budget bites caps every price at $5", Catalog.Items.All(m => s.State.Prices.Get(m.Id) <= 5.0001) && s.State.Specials.PriceOf(Catalog.SpecialFries) <= 5.0001
                && s.PriceUpBlockReason(5) == "This challenge allows nothing over $5." && s.PriceUpBlockReason(4) == null, s.PriceUpBlockReason(5));

            s = Ch("rain");
            Check("rules: rainy season rains", s.State.Weather.AnyRainToday, s.TodayEvent.Id);

            s = Ch("onedish");
            s.State.Wallet.Cash = 5000;
            bool one = s.FoodsOnMenu == 1 && OnMenu(s, Catalog.Items.First(m => !m.IsDrink).Id)
                && s.BuyBlockReason(Catalog.UpFryer) == "This challenge does not allow this." && s.BuyBlockReason(Catalog.UpBurger) != null && !s.BuyUpgrade(Catalog.UpBurger);
            Check("rules: one-dish wonder has one food and no burger or fryer", one, s.FoodsOnMenu + " " + s.BuyBlockReason(Catalog.UpFryer));
            // the same limit with a menu that can grow
            Simulation two = Simulation.NewGame(71, Modes.Sandbox, new ModeRules { MaxMenu = 1 });
            two.State.Wallet.Cash = 5000;
            two.BuyUpgrade(Catalog.UpBurger);
            bool full = two.FoodsOnMenu == 1 && OnMenu(two, "hotdog") && !OnMenu(two, "burger") && two.OnMenuBlockReason("burger", true).StartsWith("These rules allow 1 food");
            full &= two.SetOnMenu("lemonade", true) || two.OnMenuBlockReason("burger", true) != null;
            full &= two.SetOnMenu("hotdog", false) == false;   // one food has to stay
            Check("rules: a dish unlocked later starts switched off when the menu is full", full, two.FoodsOnMenu + " " + two.OnMenuBlockReason("burger", true));

            s = Ch("truck");
            s.State.Wallet.Cash = 2000;
            int events = s.TruckUpcoming().Count;
            RunDay(s, null);
            Check("rules: truck tour keeps the stand closed", s.StandClosedReason != null && s.LastReport.Served == 0, s.LastReport.Served + "");
            Check("rules: truck tour has a truck, a crew with a lead and at least 5 events", s.Truck.Model == Balance.Truck.Used && s.TruckCrewReason() == null && events >= 5,
                events + " events; " + s.TruckCrewReason());

            s = Ch("fresh", "park");
            Simulation big = Simulation.NewGame(71, Modes.Sandbox, new ModeRules { StartCash = 2500, StartChapter = 3, StartPlace = "park" });
            Check("rules: fresh start is on the street you pick, with half a cooler", s.State.City.Here == "park" && s.CoolerSize == big.CoolerSize / 2, s.CoolerSize + " / " + big.CoolerSize);

            // a few more that only the weekly uses
            Simulation w = Simulation.NewGame(71, Modes.Sandbox, new ModeRules { OpenUntil = 18, StartChapter = 2 });
            w.SetCloseHour(22);
            Check("rules: open until 18:00", w.State.Clock.WantedCloseMinute <= 18 * 60 && w.State.Clock.CloseMinute <= 18 * 60 && w.CloseHourBlockReason(20) != null, "");

            string json = JsonConvert.SerializeObject(Ch("gradec").MorningSnapshot);
            SaveState state = JsonConvert.DeserializeObject<SaveState>(json);
            Simulation loaded = Simulation.FromSave(state);
            Check("rules: extra rules survive save and load", loaded.State.Mode.Rules.InspectorEvery == 5 && loaded.State.Mode.Rules.StartClean == 40 && loaded.Challenge.Id == "gradec", "");
        }

        private static void CheckChallengePlay()
        {
            foreach (ChallengeDef d in ChallengeCatalog.All)
            {
                Simulation s = Simulation.NewChallenge(d, 71);
                s.State.Mode.Rules.Bankruptcy = false;   // the simple bot does not hire: only reach the end
                BotState bot = new BotState();
                int days = 1;
                string error = null;
                try { while (ChDay(s, bot) && days <= d.Days + 2) days++; }
                catch (Exception e) { error = e.ToString(); }
                double score = s.ChallengeScoreNow();
                Check("challenges: " + d.Id + " plays to the last day, scores and ends",
                    error == null && s.ChallengeFinished && days == d.Days && s.DaysPlayed == d.Days && !double.IsNaN(score) && !s.CanStartNextDay && !s.StartNextDay(),
                    (error ?? "") + " day " + days + ", score " + score.ToString("0.##") + ", " + s.Phase);
            }
        }

        private static void CheckChallengeEnd()
        {
            ChallengeDef d = ChallengeCatalog.Get("winter");
            Check("medals: borders", d.MedalFor(d.Bronze - 0.01) == 0 && d.MedalFor(d.Bronze) == 1 && d.MedalFor(d.Silver - 0.01) == 1 && d.MedalFor(d.Silver) == 2
                && d.MedalFor(d.Gold - 0.01) == 2 && d.MedalFor(d.Gold) == 3, "");

            Simulation broke = Ch("winter");
            BotState bot = new BotState();
            for (int i = 0; i < 8 && broke.Phase != DayPhase.GameOver; i++)
            {
                broke.State.Wallet.Cash = -5000;
                RunDay(broke, null);
                broke.ClearOrder();
                broke.StartNextDay();
            }
            Records none = new Records();
            Check("challenges: bankrupt ends it with no result", broke.Phase == DayPhase.GameOver && !broke.ChallengeFinished && !none.Offer(broke, "2026-01-01") && !broke.KeepPlaying(), broke.Phase + "");

            MemorySaveStore store = new MemorySaveStore();
            SaveService saves = new SaveService(store, () => "2026-01-01T00:00:00Z");
            Simulation story = Simulation.NewGame(71), box = ModeGame(new ModeRules());
            saves.Prefix = ""; saves.SaveDaily(story); saves.Save("slot1", story);
            saves.Prefix = "sandbox-"; saves.SaveDaily(box); saves.Save("sandbox-slot1", box);
            string[] others = { "slot1", "sandbox-slot1", saves.Prefix + SaveService.DailySlotFor(1), SaveService.DailySlotFor(1) };
            string before = string.Join("|", others.Select(n => store.Exists(n) ? store.Read(n) : "-"));

            Simulation c = Ch("rain");
            c.State.Mode.Rules.Bankruptcy = false;
            saves.Prefix = "challenge-";
            saves.SaveDaily(c);
            bool refused = !saves.Save("slot1", c) && !saves.Save("sandbox-slot1", c) && saves.Save("challenge-slot1", c);
            while (ChDay(c, bot)) saves.SaveDaily(c);
            Check("challenges: a challenge never writes story or sandbox saves", refused && before == string.Join("|", others.Select(n => store.Exists(n) ? store.Read(n) : "-")), saves.LastError);

            double score = c.ChallengeScoreNow();
            Records rec = new Records();
            bool first = rec.Offer(c, "2026-01-01");
            // load the last morning and play the last day again, badly
            saves.Prefix = "challenge-";
            SlotInfo last = saves.DailyList().OrderByDescending(i => i.Day).First();
            Simulation again = saves.Load(last.Name);
            again.State.Mode.Rules.Bankruptcy = false;
            again.State.Wallet.Cash = -500;
            RunDay(again, null);
            Check("challenges: replaying the last day cannot lower the record", first && again.ChallengeFinished && !rec.Offer(again, "2026-01-02") && rec.Best(c.Challenge).Score == score
                && rec.Best(c.Challenge).Date == "2026-01-01", again.ChallengeScoreNow() + " / " + score);
            rec.Offer(d, d.Silver, d.Silver, "2026-01-01");
            Check("records: a worse score keeps the best one", !rec.Offer(d, d.Bronze, d.Bronze, "2026-01-02") && rec.Best(d).Score == d.Silver && rec.Best(d).Medal == 2, "");

            double cash = c.Cash;
            bool kept = c.KeepPlaying();
            Check("challenges: keep playing turns it into a sandbox game with the same rules", kept && c.State.Mode.IsSandbox && c.Challenge == null && !c.ChallengeFinished
                && c.State.Mode.Rules.WeatherLock == ModeRules.WeatherRain && c.CanStartNextDay, "");
            saves.Prefix = "sandbox-";
            bool saved = saves.SaveDaily(c);
            bool next = c.StartNextDay();
            Check("challenges: and it saves under the sandbox names and goes on", saved && next && c.Phase == DayPhase.Open && c.MorningSnapshot.Mode != null
                && JsonConvert.SerializeObject(c.MorningSnapshot.Mode).Contains("sandbox") && !JsonConvert.SerializeObject(c.MorningSnapshot.Mode).Contains("\"run\""), saves.LastError);
        }

        private static void CheckRecords()
        {
            MemorySaveStore store = new MemorySaveStore();
            Check("records: no file is just empty records", !Records.Load(store).Damaged && Records.Load(store).Challenges.Count == 0, "");
            Records r = new Records();
            foreach (ChallengeDef d in ChallengeCatalog.All.Take(9)) r.Offer(d, d.Gold, 0, "2026-02-03");
            for (int w = 1; w <= 12; w++) r.Offer(WeeklyChallenge.For(w), 5, 0, "2026-02-03");
            r.Save(store);
            Records back = Records.Load(store);
            Check("records: written and read", !back.Damaged && back.Challenges.Count == 9 && back.Medals(3) == 9 && back.Challenges["debt"].Date == "2026-02-03", "");
            Check("records: the newest 8 weeks are kept", back.Weeks.Count == 8 && back.Weeks.Keys.Min() == 5, back.Weeks.Count + "");
            bool clean = true;
            foreach (string junk in new[] { "", "not json", "[1,2]", "{}", "{\"format\":\"isocafe-records\",\"challenges\":5,\"weeks\":{\"x\":1}}",
                "{\"format\":\"isocafe-records\",\"challenges\":{\"winter\":{\"score\":\"a\",\"medal\":99,\"date\":7},\"zzz\":{}}}" })
            {
                MemorySaveStore bad = new MemorySaveStore();
                bad.Write(Records.StoreName, junk);
                try { Records x = Records.Load(bad); clean &= x.Challenges.Count <= 1 && x.Medals(1) <= 1; x.Save(bad); }
                catch (Exception e) { clean = false; Console.WriteLine(e.Message); }
            }
            Check("records: a damaged file never crashes", clean, "");
            MemorySaveStore dmg = new MemorySaveStore();
            dmg.Write(Records.StoreName, "{{{");
            Check("records: and says so", Records.Load(dmg).Damaged, "");
            SaveService saves = new SaveService(store);
            Check("records: the file is not a save slot", !SaveService.IsValidSlot(Records.StoreName) && saves.List().All(i => i.Name != Records.StoreName), "");

            Check("awnings: three medals, then silver, then gold", back.Rewards().Count == 3 && new Records().Rewards().Count == 0, "");
            Simulation s = Simulation.NewGame(71);
            string blocked = s.StyleBlockReason(StyleCatalog.AwningBronze);
            s.State.Wallet.Cash = 1000;
            bool noBuy = !s.BuyStyle(StyleCatalog.AwningBronze) && !s.State.Style.Owns(StyleCatalog.AwningBronze);
            s.SetMedalRewards(back.Rewards());
            Check("awnings: won, not bought, and never in the save", blocked != null && blocked.Contains("medals") && noBuy && s.State.Style.Owns(StyleCatalog.AwningGold)
                && s.State.Style.Owned.Count == 0, blocked);
        }

        private static void CheckWeekly()
        {
            Check("weekly: weeks start on Monday", WeeklyChallenge.WeekOf(4) == 0 && WeeklyChallenge.WeekOf(10) == 0 && WeeklyChallenge.WeekOf(11) == 1
                && WeeklyChallenge.DaysLeft(4) == 7 && WeeklyChallenge.DaysLeft(10) == 1, "");
            bool same = true, valid = true, fight = false;
            string why = "";
            for (int week = 2900; week < 3100; week++)
            {
                ChallengeDef a = WeeklyChallenge.For(week), b = WeeklyChallenge.For(week);
                ModeRules r = a.Rules();
                same &= a.Text == b.Text && a.Gold == b.Gold && a.Days == b.Days && a.Score == b.Score && JsonConvert.SerializeObject(r.Differences()) == JsonConvert.SerializeObject(b.Rules().Differences());
                string[] t = WeeklyChallenge.TwistIds(week);
                bool ok = (a.Days == 7 || a.Days == 10) && a.Bronze < a.Silver && a.Silver < a.Gold && Catalog.Place(r.StartPlace) != null && t[0] != t[1]
                    && (a.Score == ChallengeScore.Profit || a.Score == ChallengeScore.Guests || a.Score == ChallengeScore.Rating);
                if (!ok) { valid = false; why = week + " " + a.Text + " " + a.Bronze + "/" + a.Silver + "/" + a.Gold; }
                if (t.Contains("busy") && t.Contains("quiet")) fight = true;
                if (t.Contains("until18") && r.StartPlace == "nightlife") fight = true;
                if (a.Score == ChallengeScore.Profit && Catalog.Place(r.StartPlace).RentPerNight > 100 && r.MaxPrice > 0) fight = true;
            }
            Check("weekly: the same week gives the same challenge", same, "");
            Check("weekly: 200 weeks are all valid", valid, why);
            Check("weekly: no twists that fight each other", !fight, "");
            bool starts = true;
            for (int week = 3000; week < 3012; week++)
            {
                Simulation a = Simulation.NewChallenge(WeeklyChallenge.For(week), 1), b = Simulation.NewChallenge(WeeklyChallenge.For(week), 2);
                starts &= a.State.Mode.Run.Week == week && a.Challenge.Days == WeeklyChallenge.For(week).Days && JsonConvert.SerializeObject(a.MorningSnapshot) == JsonConvert.SerializeObject(b.MorningSnapshot);
            }
            Check("weekly: everybody gets the same first morning", starts, "");
        }
    }
}
