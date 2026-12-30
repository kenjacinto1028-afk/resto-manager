using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// Step 7.1 and 7.2 game modes and sandbox (docs/specs/7.1-modes-sandbox.md). A Story game uses the default rules and
    /// nothing here changes it. No dice.
    /// </summary>
    public sealed partial class Simulation
    {
        public ModeState Mode { get { return State.Mode; } }
        private ModeRules Rules { get { return State.Mode.Rules; } }

        /// <summary>How long you have played: 1 on the first day, whatever its day number is.</summary>
        public int DaysPlayed { get { return State.DaysPlayed; } }

        /// <summary>Your title, "" when there is none. Only Story gives titles.</summary>
        public string PlayerTitle { get { return !Mode.IsStory ? "" : LandmarkComplete ? ProgressCatalog.LandmarkTitle : ProgressCatalog.TitleFor(State.ChaptersCompleted); } }

        // ---------- goals a switched-off rule makes impossible ----------

        /// <summary>
        /// "no rivals" or "no inspector" when a sandbox rule makes this goal impossible (it then counts as done for as long as
        /// the rule is off), else null.
        /// </summary>
        public string GoalSkipReason(string goalId)
        {
            if (goalId == "rival5") return Rules.Rival ? null : "no rivals";
            if (goalId != "franchise3" && goalId != "franchisegood") return null;
            // with no inspector a sticker below A can never be changed, and a franchise needs grade A everywhere
            if (Rules.Inspector || FranchisesOpen >= Balance.Franchise.GoalCount) return null;
            bool stuck = State.Inspector.Grade.Length > 0 && State.Inspector.Grade != "A";
            for (int i = 0; i < State.Sites.Parked.Count; i++)
            {
                InspectorSave ins = State.Sites.Parked[i].Room.Inspector;
                stuck |= ins != null && !string.IsNullOrEmpty(ins.Grade) && ins.Grade != "A";
            }
            return stuck ? "no inspector" : null;
        }

        // ---------- a new game ----------

        /// <summary>A new game in this mode. Story ignores the rules and is the game it always was.</summary>
        public static Simulation NewGame(uint seed, string modeId, ModeRules rules)
        {
            if (modeId == null || modeId == Modes.Story) return NewGame(seed);
            return NewModeGame(seed, modeId, rules, null);
        }

        private static Simulation NewModeGame(uint seed, string modeId, ModeRules rules, ChallengeRun run)
        {
            Simulation s = new Simulation();
            GameState g = GameState.NewGame(seed);
            s.State = g;
            ModeRules r = (rules ?? new ModeRules()).Clone();
            r.Fix();
            g.Mode = new ModeState { Id = modeId == Modes.Challenge ? Modes.Challenge : Modes.Sandbox, Rules = r, Run = run };
            g.Day = 1 + r.StartSeason * Calendar.DaysPerSeason;
            g.Mode.FirstDay = g.Day;
            g.Wallet.Cash = r.StartCash;
            g.ApplyRuleFlags();
            s.Stats = new DayStats();   // something for the starting stock to count into; BeginMorning makes today's
            s.StartAtChapter(r.StartChapter);
            if (run != null || r.StartChapter > 0 || r.StartPlace != Balance.City.CornerId) g.Tutorial.On = false;
            if (r.StartPlace != Balance.City.CornerId) s.StartOnStreet(r.StartPlace);
            s.StartExtras(r);
            s.ApplyWeatherLock(r, g.Day, ref g.TodayEventId, g.Weather);
            s._pointsSeen = s.PointsEarned;
            s.BeginMorning();
            return s;
        }

        /// <summary>The chapters before this one count as done, with their goals ticked and no rewards. From Chapter 3 you have the fryer, burger and lemonade.</summary>
        private void StartAtChapter(int chapter)
        {
            if (chapter <= 0) return;
            State.ChaptersCompleted = chapter;
            State.Progress.SkipChapters(chapter);
            if (chapter < Balance.Modes.KitchenFromChapter) return;
            foreach (string id in new[] { Catalog.UpFryer, Catalog.UpBurger, Catalog.UpLemonade })
            {
                State.Owned.Add(id);
                GiveBundle(id);
            }
        }

        /// <summary>Day 1 in a rented restaurant: the normal lease, without its chapter lock and without paying (the first week counts as paid).</summary>
        private void StartOnStreet(string placeId)
        {
            SignFirstLease(PlaceNow(placeId), false, null, 0.0);
            City.MovesInDay = State.Day;
            CityMorning();
        }

        // ---------- changing the rules during a game ----------

        /// <summary>Why the rules cannot be changed (null = they can).</summary>
        public string RulesBlockReason()
        {
            if (!Mode.IsSandbox) return "Rules can only be changed in Sandbox.";
            if (Phase == DayPhase.GameOver) return "The game is over.";
            return null;
        }

        /// <summary>
        /// Change the sandbox rules. Guests and unlimited money count at once, the rest from the next morning. Start rules stay as they
        /// were. The morning's save gets the new rules, so saving keeps them.
        /// </summary>
        public bool SetRules(ModeRules wanted)
        {
            if (wanted == null || RulesBlockReason() != null) return false;
            ModeRules next = wanted.WithStartOf(Rules);
            next.Fix();
            bool wasUnlimited = Rules.UnlimitedMoney;
            Rules.Guests = next.Guests;
            Rules.UnlimitedMoney = next.UnlimitedMoney;
            if (wasUnlimited != next.UnlimitedMoney)
            {
                double before = State.Wallet.Book;
                State.Wallet.SetUnlimited(next.UnlimitedMoney);
                State.Ledger.OpenCash += State.Wallet.Book - before;   // switching is not profit
            }
            Mode.Pending = Differ(next, Rules) ? next : null;
            if (MorningSnapshot != null) MorningSnapshot.Mode = Mode.Write();
            return true;
        }

        private static bool Differ(ModeRules a, ModeRules b) { return !Newtonsoft.Json.Linq.JToken.DeepEquals(a.Write(), b.Write()); }

        /// <summary>Called as the next day starts: rules changed yesterday are now in force.</summary>
        private void ApplyPendingRules()
        {
            if (Mode.Pending == null) return;
            Mode.Rules = Mode.Pending;
            Mode.Pending = null;
            State.ApplyRuleFlags();
        }

        // ---------- weather lock ----------

        /// <summary>
        /// "Always sunny / rain / snow": the day's event and rain are replaced. Holidays stay (with rain they are wet, without snow).
        /// Safe to call twice.
        /// </summary>
        private void ApplyWeatherLock(ModeRules rules, int day, ref string eventId, Weather weather)
        {
            string w = rules.WeatherLock;
            if (Array.IndexOf(rules.SnowDays, day - State.Mode.FirstDay + 1) >= 0) w = ModeRules.WeatherSnow;   // step 7.3
            if (w == ModeRules.WeatherOff) return;
            if (Calendar.HolidayOn(day) == null)
            {
                EventDef e = Catalog.Event(eventId);
                string to = w == ModeRules.WeatherRain ? Balance.Modes.RainEvent : w == ModeRules.WeatherSnow ? Catalog.EventSnow : e.Rain || e.Snow ? Catalog.EventQuiet : eventId;
                if (to != eventId) { eventId = to; State.Spell.Clear(); }
            }
            if (w != ModeRules.WeatherRain) weather.Clear();
            else if (!weather.AnyRainToday || weather.Shower)
                weather.Plan(Catalog.Event(Balance.Modes.RainEvent), new Rng(State.Rng.State ^ (uint)day), 0.0);
        }

        // ---------- free building ----------

        /// <summary>What building work, furniture, machines and cosmetics cost under today's rules.</summary>
        public double BuildCost(double price) { return Rules.FreeBuilding ? 0.0 : price; }

        /// <summary>Is this upgrade a thing for the room (free with free building)? Recipes and the licence are not.</summary>
        private static bool IsEquipment(UpgradeDef u) { return u.Where == "Shop" && !u.IsRecipe && u.Id != Catalog.UpLicence; }

        /// <summary>What this upgrade costs under today's rules.</summary>
        public double UpgradeCost(UpgradeDef u) { return u == null ? 0.0 : IsEquipment(u) ? BuildCost(u.Price) : u.Price; }
    }
}
