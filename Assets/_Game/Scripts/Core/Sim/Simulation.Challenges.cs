using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// Step 7.3 and 7.4: the challenge games and their extra rules (docs/specs/7.3-challenges.md). Every extra rule is off by
    /// default, so Story and ordinary Sandbox games never come here.
    /// </summary>
    public sealed partial class Simulation
    {
        // ---------- a new challenge ----------

        /// <summary>A new game of this challenge. <paramref name="placeId"/> counts only when you pick the street.</summary>
        public static Simulation NewChallenge(ChallengeDef def, uint seed, string placeId = null)
        {
            if (def == null) throw new ArgumentNullException("def");
            if (def.Week > 0) seed = (uint)def.Week;   // the same week for everybody
            return NewModeGame(seed, Modes.Challenge, def.Rules(placeId), new ChallengeRun { Id = def.Id, Week = def.Week });
        }

        /// <summary>The challenge being played, or null.</summary>
        public ChallengeDef Challenge
        {
            get
            {
                ChallengeRun run = Mode.Run;
                if (run == null) return null;
                if (_challenge == null || _challenge.Id != run.Id || _challenge.Week != run.Week) _challenge = ChallengeCatalog.Resolve(run.Id, run.Week);
                return _challenge;
            }
        }
        private ChallengeDef _challenge;

        /// <summary>The last day is over: the score is fixed and no more days can be played.</summary>
        public bool ChallengeFinished { get { return Mode.Run != null && Mode.Run.Finished; } }

        public int ChallengeDaysLeft { get { return Challenge == null ? 0 : Math.Max(0, Challenge.Days - DaysPlayed + (Phase == DayPhase.Open ? 1 : 0)); } }

        /// <summary>The score as it stands now (fixed once the challenge is finished).</summary>
        public double ChallengeScoreNow()
        {
            ChallengeDef def = Challenge;
            ChallengeRun run = Mode.Run;
            if (def == null) return 0;
            if (run.Finished) return run.FinalScore;
            bool live = Phase == DayPhase.Open;
            switch (def.Score)
            {
                case ChallengeScore.Cash: return Math.Round(Cash - State.Bank.PrincipalLeft, 2);
                case ChallengeScore.Profit: return Math.Round(Cash - State.Bank.PrincipalLeft - Rules.StartCash, 2);
                case ChallengeScore.DaysWon: return State.Rival.Wins;
                case ChallengeScore.CriticStars:
                    double stars = 0;
                    for (int i = 0; i < State.Critics.Reviews.Count; i++) stars += State.Critics.Reviews[i].Stars;
                    return State.Critics.Reviews.Count == 0 ? 0 : Math.Round(stars / State.Critics.Reviews.Count, 2);
                case ChallengeScore.AStreak: return run.AStreak;
                case ChallengeScore.Guests: return State.LifetimeServed;
                case ChallengeScore.TruckGuests: return run.TruckServed + (live && TruckToday != null ? TruckToday.Served : 0);
                default: return State.LifetimeServed >= Balance.Weekly.RatingGuests ? Math.Round(ChallengeRating, 2) : 0;
            }
        }

        /// <summary>The average rating of the whole challenge, today included.</summary>
        public double ChallengeRating
        {
            get
            {
                if (Mode.Run == null) return 0;
                double sum = Mode.Run.RatingSum;
                int n = Mode.Run.RatingCount;
                if (Phase == DayPhase.Open) for (int i = 0; i < Stats.Ratings.Count; i++) { sum += Stats.Ratings[i]; n++; }
                return n == 0 ? 0 : sum / n;
            }
        }

        /// <summary>Wages paid over the challenge ("What helped").</summary>
        public double ChallengeWages { get { return Mode.Run == null ? 0 : Mode.Run.Wages + (Phase == DayPhase.Open ? State.Ledger.Wages + State.Ledger.TruckWages : 0); } }

        /// <summary>Midnight, after the bankrupt check: add up the day and finish on the last one. Bankrupt = no score.</summary>
        private void ChallengeMidnight(bool over)
        {
            ChallengeRun run = Mode.Run;
            if (run == null || run.Finished) return;
            for (int i = 0; i < Stats.Ratings.Count; i++) { run.RatingSum += Stats.Ratings[i]; run.RatingCount++; }
            run.Wages += State.Ledger.Wages + State.Ledger.TruckWages;
            if (_truckReport != null) run.TruckServed += _truckReport.Served;
            ChallengeDef def = Challenge;
            if (over || def == null || DaysPlayed < def.Days) return;
            Phase = DayPhase.Midnight;   // the live parts of the score are all added up now
            run.FinalScore = ChallengeScoreNow();
            run.Finished = true;
            int medal = def.MedalFor(run.FinalScore);
            Events.RaiseNotice(def.Name + " is over: " + def.ScoreText(run.FinalScore) + ". " + ChallengeDef.MedalName(medal) + ".");
        }

        // ---------- keep playing ----------

        public string KeepPlayingBlockReason() { return ChallengeFinished || ChallengeUnreadable ? null : "Finish the challenge first."; }

        /// <summary>A challenge save whose progress cannot be read (an unknown challenge or a damaged file): it can only go on as a Sandbox game.</summary>
        public bool ChallengeUnreadable { get { return Mode.IsChallenge && Mode.Run == null; } }

        /// <summary>Turn the finished (or unreadable) challenge into a Sandbox game with the same rules. From now on it saves under the sandbox names.</summary>
        public bool KeepPlaying()
        {
            if (KeepPlayingBlockReason() != null) return false;
            Mode.Id = Modes.Sandbox;
            Mode.Run = null;
            if (MorningSnapshot != null) MorningSnapshot.Mode = Mode.Write();
            return true;
        }

        // ---------- the extra rules ----------

        private string RulesSay { get { return Mode.IsSandbox ? "These rules allow" : "This challenge allows"; } }

        /// <summary>People you pay for, temps booked for tomorrow included.</summary>
        public int HiredCount
        {
            get
            {
                int n = TempsBookedTotal;
                for (int i = 0; i < State.Staff.People.Count; i++) if (!State.Staff.People[i].IsRelative && !State.Staff.People[i].IsTemp) n++;
                return n;
            }
        }

        private string StaffCapReason()
        {
            return Rules.MaxStaff > 0 && HiredCount >= Rules.MaxStaff ? RulesSay + " " + Rules.MaxStaff + " hired people." : null;
        }

        /// <summary>Why this opening hour cannot be chosen (null = it can).</summary>
        public string OpenHourBlockReason(int hour)
        {
            if (Rules.OpenFrom > 0 && hour < Rules.OpenFrom) return RulesSay + " opening from " + GameClock.Format(Rules.OpenFrom * 60) + " only.";
            if (Rules.OpenUntil > 0 && hour >= Rules.OpenUntil) return RulesSay + " opening until " + GameClock.Format(Rules.OpenUntil * 60) + " only.";
            return null;
        }

        /// <summary>Why this closing hour cannot be chosen (null = it can).</summary>
        public string CloseHourBlockReason(int hour)
        {
            return Rules.OpenUntil > 0 && hour > Rules.OpenUntil ? RulesSay + " opening until " + GameClock.Format(Rules.OpenUntil * 60) + " only." : null;
        }

        /// <summary>The hours the rules allow, for the Hours screen (null = no limit).</summary>
        public string HoursRuleText
        {
            get
            {
                if (Rules.OpenFrom <= 0 && Rules.OpenUntil <= 0) return null;
                return RulesSay + " opening " + (Rules.OpenFrom > 0 ? "from " + GameClock.Format(Rules.OpenFrom * 60) + (Rules.OpenUntil > 0 ? " " : "") : "")
                    + (Rules.OpenUntil > 0 ? "until " + GameClock.Format(Rules.OpenUntil * 60) : "") + " only.";
            }
        }

        /// <summary>The latest opening hour that can be chosen.</summary>
        public int LatestOpenHour { get { return Rules.OpenFrom > 0 ? 23 : Rules.OpenUntil > 0 ? Math.Min(11, Rules.OpenUntil - 1) : 11; } }
        public int EarliestOpenHour { get { return Rules.OpenFrom; } }

        /// <summary>Why the price of this item cannot go up (null = it can).</summary>
        public string PriceUpBlockReason(double priceNow)
        {
            return Rules.MaxPrice > 0 && priceNow >= Rules.MaxPrice - 1e-9 ? RulesSay + " nothing over " + Dollars(Rules.MaxPrice) + "." : null;
        }

        /// <summary>Why the stand sells nothing (null = it is open).</summary>
        public string StandClosedReason { get { return Rules.StandClosed && !AtRestaurant ? "The stand stays closed. The truck does the serving." : null; } }

        /// <summary>More foods than the rules allow: the extra ones start switched off, the stand's classics staying first.</summary>
        private void FitMenuCap(HashSet<string> keep = null)
        {
            if (Rules.MaxMenu <= 0) return;
            List<string> on = new List<string>();
            for (int pass = 0; pass < 3; pass++)
                for (int i = 0; i < Catalog.Items.Length; i++)
                {
                    MenuItemDef d = Catalog.Items[i];
                    if (d.IsDrink || !OnSale(d.Id) || on.Contains(d.Id)) continue;
                    bool kept = keep != null && keep.Contains(d.Id);
                    if (pass == 0 ? kept : pass == 1 ? IsClassic(d.Id) : true) on.Add(d.Id);
                }
            for (int i = Rules.MaxMenu; i < on.Count; i++) State.MenuMix.Off.Add(on[i]);
        }

        private HashSet<string> FoodsNowOn()
        {
            HashSet<string> s = new HashSet<string>();
            for (int i = 0; i < Catalog.Items.Length; i++) if (!Catalog.Items[i].IsDrink && OnSale(Catalog.Items[i].Id)) s.Add(Catalog.Items[i].Id);
            return s;
        }

        /// <summary>A critic of this street (or of the corner) comes today.</summary>
        private void DailyCritic()
        {
            if (!Rules.CriticEveryDay || Critic.Active) return;
            CriticDef c = AtRestaurant ? Catalog.StreetCritic(City.Here) : null;
            if (c != null) Critic.Visit(c);
            else Critic.Reset(1);
        }

        // ---------- the start of a game with extra rules ----------

        private void StartExtras(ModeRules r)
        {
            foreach (string id in r.StartUpgrades)
            {
                if (Catalog.Upgrade(id) == null || State.Owned.Contains(id)) continue;
                State.Owned.Add(id);
                GiveBundle(id);
            }
            LoanDef loan = Catalog.Loan(r.StartLoan);
            if (loan != null)
            {
                State.Bank.LoanId = loan.Id;   // the money was spent before you came
                State.Bank.NightsLeft = loan.Nights;
                State.Bank.LoansTaken++;
            }
            if (r.StartTruck.Length > 0) StartWithTruck(r.StartTruck);
            if (r.StartGrade.Length > 0) State.Inspector.Grade = r.StartGrade;
            if (r.StartClean > 0) State.Clean.Score = r.StartClean;
            if (r.InspectorEvery > 0)
            {
                State.Inspector.NextDay = State.Day + r.InspectorEvery - 1;
                State.Inspector.NextMinute = Balance.Modes.ChallengeInspectMinute;
            }
            if (r.RivalAtStart)
            {
                State.Rival.Announced = true;
                State.Rival.OpensDay = State.Day;
            }
            if (r.OpenFrom > 0)
            {
                State.Clock.PlannedOpenMinute = r.OpenFrom * 60;
                State.Clock.WantedCloseMinute = (r.OpenUntil > 0 ? r.OpenUntil : 24) * 60;
                State.Staff.Schedule.ClearAll();
                State.Staff.AutoFill(r.OpenFrom, HasFryer, LiveCloseHour);
            }
            else if (r.OpenUntil > 0 && State.Clock.WantedCloseMinute > r.OpenUntil * 60) State.Clock.WantedCloseMinute = r.OpenUntil * 60;
            if (r.MaxPrice > 0)
                for (int i = 0; i < Catalog.Items.Length; i++)
                    State.Prices.Set(Catalog.Items[i].Id, State.Prices.Get(Catalog.Items[i].Id));
            FitMenuCap();
        }

        /// <summary>The truck and a crew for it: a Shift lead and a helper.</summary>
        private void StartWithTruck(string model)
        {
            Truck.Model = model;
            for (int i = 0; i < 2; i++)
            {
                Employee e = new Employee
                {
                    Id = "crew" + (i + 1), Name = i == 0 ? "Robin" : "Sam", Role = "Cook", Personality = "Cheerful",
                    Cook = 4, Service = 4, Charm = 3, Quirk = "", Wage = i == 0 ? Balance.Modes.TruckLeadWage : Balance.Modes.TruckHelperWage
                };
                if (i == 0)
                {
                    e.Title = Balance.Growth.TitleLead;
                    e.TotalHours = Balance.Growth.LeadHours;
                }
                State.Staff.People.Add(e);
                Truck.Crew.Add(e.Id);
            }
        }
    }
}
