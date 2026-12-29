using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// How far you have come: which goals are ticked, which achievements are earned and the few
    /// lifetime numbers the goals need. <see cref="Check"/> runs about twice a second and at midnight.
    /// The number of finished chapters lives in <see cref="GameState.ChaptersCompleted"/> (the bank and
    /// the venue read it).
    /// </summary>
    public sealed class Progress
    {
        private readonly HashSet<string> _goalsDone = new HashSet<string>();
        private readonly Dictionary<string, int> _earned = new Dictionary<string, int>();

        public double BestProfit { get; internal set; }
        public int MidStreak { get; internal set; }
        public bool Star45 { get; internal set; }
        public double BestCrewHours { get; internal set; }
        /// <summary>Step 4.2: truck days run in total (the trip history keeps only the newest 10) and whether one reached 4 stars with 50+ served.</summary>
        public int TruckTrips { get; internal set; }
        public bool TruckStar { get; internal set; }

        /// <summary>Step 5.1, Chapter 6: nights a parked restaurant had sales, whether a Manager ran one without you, and a profit in two places on one day.</summary>
        public int SecondNights { get; internal set; }
        public bool ManagerRan { get; internal set; }
        public bool BothProfit { get; internal set; }

        private void SitesMidnight(Simulation sim)
        {
            double siteNet = 0;
            bool sales = false, managed = false, parkedProfit = false;
            for (int i = 0; i < sim.Stats.SiteRows.Count; i++)
            {
                SiteRow r = sim.Stats.SiteRows[i];
                siteNet += r.Net;
                if (r.Sales <= 0) continue;
                sales = true;
                if (r.Manager.Length > 0) managed = true;
                if (r.Net > 0) parkedProfit = true;
            }
            if (sales) SecondNights++;
            if (managed) ManagerRan = true;
            if (parkedProfit && sim.ProfitToday - siteNet - sim.State.Ledger.FranchiseFees > 1e-9) BothProfit = true;   // your own place: the day's profit without the other places' money and the franchise fees (5.5)
        }

        /// <summary>Step 5.4, Chapter 7: nights an own building was open, and the best day's profit of all places and the truck together.</summary>
        public int OwnNights { get; internal set; }
        public double BestTotalProfit { get; internal set; }

        private void LotMidnight(Simulation sim)
        {
            bool own = sim.OwnsHere && sim.Stats.Served > 0;
            for (int i = 0; i < sim.Stats.SiteRows.Count; i++) own |= sim.Stats.SiteRows[i].Owned && sim.Stats.SiteRows[i].Sales > 0;
            if (own) OwnNights++;
            if (sim.State.ChaptersCompleted >= Balance.Lot.UnlockChapters) BestTotalProfit = Math.Max(BestTotalProfit, sim.TotalProfitToday);
        }

        /// <summary>Step 5.5: the last 14 days' ratings over your places, and whether all franchises (3 or more) had 4 stars on one day.</summary>
        public readonly List<double> Rating14 = new List<double>();
        public bool FranchiseGood { get; internal set; }

        /// <summary>Step 13.4: the day the ending was watched, 0 = not yet.</summary>
        public int EndingDay { get; internal set; }

        /// <summary>Step 4.2: a truck day finished (called before the midnight check).</summary>
        internal void TruckDayDone(int served, double stars)
        {
            TruckTrips++;
            if (served >= Balance.Progress.TruckStarServed && stars >= Balance.Progress.TruckStarStars - 1e-9) TruckStar = true;
        }

        // set at midnight, used by the "Zero waste" and "Worth every penny" achievements, cleared each morning
        public bool ZeroWasteToday { get; internal set; }
        public bool PremiumToday { get; internal set; }

        /// <summary>Goals reached today (their text), for the report. Cleared each morning.</summary>
        public readonly List<string> GoalsToday = new List<string>();
        /// <summary>Achievements earned today (ids), for the newspaper. Cleared each morning.</summary>
        public readonly List<string> AchievementsToday = new List<string>();
        /// <summary>Chapters finished today (their names).</summary>
        public readonly List<string> ChaptersToday = new List<string>();

        public bool GoalDone(string id) { return _goalsDone.Contains(id); }
        public bool Earned(string id) { return _earned.ContainsKey(id); }
        /// <summary>The day an achievement was earned, or 0.</summary>
        public int EarnedDay(string id) { int d; return _earned.TryGetValue(id, out d) ? d : 0; }
        public int EarnedCount { get { return _earned.Count; } }
        public int AvailableCount { get { int n = 0; for (int i = 0; i < ProgressCatalog.Achievements.Length; i++) if (ProgressCatalog.Achievements[i].Available) n++; return n; } }

        /// <summary>Step 7.2: a game that starts at a later chapter has the earlier goals ticked (no rewards).</summary>
        internal void SkipChapters(int chapters)
        {
            for (int c = 0; c < chapters && c < ProgressCatalog.Chapters.Length; c++)
                for (int i = 0; i < ProgressCatalog.Chapters[c].Goals.Length; i++) _goalsDone.Add(ProgressCatalog.Chapters[c].Goals[i].Id);
        }

        internal void NewMorning()
        {
            GoalsToday.Clear();
            AchievementsToday.Clear();
            ChaptersToday.Clear();
            ZeroWasteToday = false;
            PremiumToday = false;
        }

        /// <summary>Tick off goals, finish chapters (paying the reward) and award achievements.</summary>
        internal void Check(Simulation sim)
        {
            GameState st = sim.State;
            if (st.Mode.IsChallenge) return;   // step 7.3: the challenge has its own goal; chapter rewards would spoil the score
            // a chapter at a time; finishing one may let the next one's goals count straight away
            for (int guard = 0; guard < ProgressCatalog.Chapters.Length && st.ChaptersCompleted < ProgressCatalog.Chapters.Length; guard++)
            {
                ChapterDef c = ProgressCatalog.Chapters[st.ChaptersCompleted];
                bool all = true;
                for (int i = 0; i < c.Goals.Length; i++)
                {
                    GoalDef g = c.Goals[i];
                    if (_goalsDone.Contains(g.Id) || sim.GoalSkipReason(g.Id) != null) continue;   // a switched-off rule never blocks a chapter
                    if (g.Value(sim) >= g.Target - 1e-9)
                    {
                        _goalsDone.Add(g.Id);
                        GoalsToday.Add(g.Text);
                        sim.Events.RaiseNotice("Goal reached: " + g.Text + ".");
                    }
                    else all = false;
                }
                if (!all) break;
                st.ChaptersCompleted++;
                st.Wallet.Add(c.Cash);
                st.Ledger.Rewards += c.Cash;
                ChaptersToday.Add(c.Name);
                for (int k = 0; k < Catalog.Suppliers.Length; k++)
                {
                    SupplierDef sup = Catalog.Suppliers[k];
                    if (sup.UnlockChapters == st.ChaptersCompleted && sup.NeedsUpgrade == null) sim.Events.RaiseNotice(sup.Name + " now delivers: " + sup.Delivers + ".");
                }
                if (st.ChaptersCompleted == Balance.Deals.UnlockChapter) sim.Events.RaiseNotice("New: Deals. Set up a stamp card or a combo in Food, Deals.");
                if (st.ChaptersCompleted == Balance.Truck.ChaptersNeeded) sim.Events.RaiseNotice("New: the food truck. Open Town, Truck to buy one and book events.");   // step 4.2
                if (st.ChaptersCompleted == Balance.StreetChange.ChaptersNeeded) sim.Events.RaiseNotice("New: Station square and Theatre row have restaurants to rent. See Town.");   // step 4.6
                if (st.ChaptersCompleted == Balance.Agency.UnlockChapters) sim.Events.RaiseNotice("New: the hiring agency and one-day temps. See Team, Hire.");   // step 5.2
                if (st.ChaptersCompleted == Balance.Sites.UnlockChapters) sim.Events.RaiseNotice("New: a second restaurant. Run yours for " + Balance.Sites.MinHistoryDays + " days, then see City.");   // step 5.1
                if (st.ChaptersCompleted == Balance.Sites.ThirdChapters) sim.Events.RaiseNotice("New: you can rent a third restaurant. See Town.");
                if (st.ChaptersCompleted == Balance.Franchise.UnlockChapters) sim.Events.RaiseNotice("New: franchising. See Town, Franchises.");   // step 5.5
                string title = st.Mode.IsStory ? ProgressCatalog.TitleFor(st.ChaptersCompleted) : "";   // step 7.1: titles are for Story
                bool newTitle = title.Length > 0 && title != ProgressCatalog.TitleFor(st.ChaptersCompleted - 1);
                sim.Events.RaiseNotice("Chapter complete: " + c.Name + "! Reward: " + c.RewardText + "."
                    + (newTitle ? " You are now the " + title + "." : "")
                    + (st.ChaptersCompleted < ProgressCatalog.Chapters.Length ? " Next chapter: " + ProgressCatalog.Chapters[st.ChaptersCompleted].Name + "." : ""));
            }
            for (int i = 0; st.Mode.IsStory && i < ProgressCatalog.Achievements.Length; i++)   // step 7.1: achievements are for Story
            {
                AchievementDef a = ProgressCatalog.Achievements[i];
                if (!a.Available || _earned.ContainsKey(a.Id) || !a.Check(sim)) continue;
                _earned[a.Id] = st.Day;
                AchievementsToday.Add(a.Id);
                sim.Events.RaiseNotice("Achievement: " + a.Name + ". " + a.Description);
            }
        }

        /// <summary>Midnight: the day's records (best profit, midnight streak, best crew hours, 4.5-star day), then a last check.</summary>
        internal void Midnight(Simulation sim)
        {
            DayStats s = sim.Stats;
            GameState st = sim.State;
            BestProfit = Math.Max(BestProfit, sim.ProfitToday);
            BestCrewHours = Math.Max(BestCrewHours, s.FullCrewMinutes / 60.0);
            MidStreak = st.Clock.CloseMinute >= Balance.Time.MidnightMinute && s.Served > 0 ? MidStreak + 1 : 0;
            if (s.AverageRating >= 4.5 && s.Served >= 30) Star45 = true;
            ZeroWasteToday = st.Warmer.Get(Catalog.HotDog).PrepAhead && s.Served >= 20 && s.Tossed == 0;
            PremiumToday = sim.PriceLabel == PriceLabel.Premium && s.AverageRating >= 4.5 && s.Served >= 20;
            SitesMidnight(sim);   // step 5.1
            LotMidnight(sim);   // step 5.4
            Check(sim);
        }

        public void Save(SaveState s)
        {
            ProgressSave p = new ProgressSave { BestProfit = BestProfit, MidStreak = MidStreak, Star45 = Star45, BestCrewHours = BestCrewHours, TruckTrips = TruckTrips, TruckStar = TruckStar,
                SecondNights = SecondNights, ManagerRan = ManagerRan, BothProfit = BothProfit,
                OwnNights = OwnNights, BestTotalProfit = BestTotalProfit };
            p.FranchiseGood = FranchiseGood;   // step 5.5
            p.EndingDay = EndingDay;   // step 13.4
            if (Rating14.Count > 0) p.Rating14 = new List<double>(Rating14);
            List<string> ids = new List<string>(_goalsDone);
            ids.Sort(StringComparer.Ordinal);
            p.Goals.AddRange(ids);
            foreach (KeyValuePair<string, int> kv in _earned) p.Achievements[kv.Key] = kv.Value;
            s.Progress = p;
        }

        public void Load(SaveState s)
        {
            // step 4.2: a save from before the counter knows its trips only from the truck's history (newest 10)
            int trips = 0; bool star = false;
            for (int i = 0; s.Truck != null && s.Truck.History != null && i < s.Truck.History.Count; i++)
            {
                TruckTripSave t = s.Truck.History[i];
                if (t == null) continue;
                trips++;
                if (t.Served >= Balance.Progress.TruckStarServed && t.Stars >= Balance.Progress.TruckStarStars - 1e-9) star = true;
            }
            TruckTrips = trips; TruckStar = star;
            if (s.Progress == null) return;   // old save: nothing ticked yet
            TruckTrips = Math.Max(trips, Math.Min(100000, s.Progress.TruckTrips));
            TruckStar = star || s.Progress.TruckStar;
            SecondNights = Math.Max(0, Math.Min(100000, s.Progress.SecondNights));   // step 5.1
            ManagerRan = s.Progress.ManagerRan;
            BothProfit = s.Progress.BothProfit;
            OwnNights = Math.Max(0, Math.Min(100000, s.Progress.OwnNights));   // step 5.4
            BestTotalProfit = Math.Max(0, s.Progress.BestTotalProfit);
            BestProfit = Math.Max(0, s.Progress.BestProfit);
            FranchiseGood = s.Progress.FranchiseGood;   // step 5.5
            EndingDay = Math.Max(0, s.Progress.EndingDay);   // step 13.4
            Rating14.Clear();
            List<double> r14 = s.Progress.Rating14;
            for (int i = Math.Max(0, (r14 == null ? 0 : r14.Count) - Balance.Franchise.RatingDays); r14 != null && i < r14.Count; i++)
                Rating14.Add(double.IsNaN(r14[i]) ? Balance.Start.StartReputation : Math.Max(1.0, Math.Min(5.0, r14[i])));
            MidStreak = Math.Max(0, s.Progress.MidStreak);
            Star45 = s.Progress.Star45;
            BestCrewHours = Math.Max(0, s.Progress.BestCrewHours);
            _goalsDone.Clear();
            for (int i = 0; i < s.Progress.Goals.Count; i++) if (ProgressCatalog.Goal(s.Progress.Goals[i]) != null) _goalsDone.Add(s.Progress.Goals[i]);
            _earned.Clear();
            foreach (KeyValuePair<string, int> kv in s.Progress.Achievements)
            {
                AchievementDef a = ProgressCatalog.Achievement(kv.Key);
                if (a != null && a.Available) _earned[kv.Key] = Math.Max(1, kv.Value);
            }
        }
    }
}
