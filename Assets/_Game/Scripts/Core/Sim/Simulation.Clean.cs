using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>The stand's cleanliness score, the messes at the seats and the spotless streak (step 1.3). Saved in the "clean" block.</summary>
    public sealed class CleanState
    {
        public double Score = Balance.Clean.Start;
        /// <summary>Seats that have a mess, oldest first.</summary>
        public readonly List<int> MessSeats = new List<int>();
        public int SpotlessStreak;

        public bool IsDefault { get { return Score == Balance.Clean.Start && MessSeats.Count == 0 && SpotlessStreak == 0; } }

        internal void Load(CleanSave s)
        {
            Score = Balance.Clean.Start;
            MessSeats.Clear();
            SpotlessStreak = 0;
            if (s == null) return;
            Score = double.IsNaN(s.Score) ? Balance.Clean.Start : Math.Max(0.0, Math.Min(100.0, s.Score));
            int n = Math.Max(0, Math.Min(Balance.Clean.MaxMesses, s.Messes));
            for (int i = 0; i < n; i++) MessSeats.Add(i);   // which seat is not saved: first seats
            SpotlessStreak = Math.Max(0, s.SpotlessStreak);
        }
    }

    /// <summary>
    /// Cleanliness (step 1.3, UNITY-PLAN B5, spec docs/specs/1.3-cleanliness.md): guests make the stand dirty, idle staff
    /// clean it, and the score nudges ratings and (very low) the stop chance. No dice except one spill roll per seated meal.
    /// </summary>
    public sealed partial class Simulation
    {
        private double _messWork;      // cleaning points already put into the oldest mess (live)
        private bool _mudDone;         // today's rain mud was applied (live)

        // ---------- what the view can read ----------

        /// <summary>The cleanliness score, 0-100.</summary>
        public double Cleanliness { get { return State.Clean.Score; } }
        public int CleanlinessShown { get { return (int)Math.Round(State.Clean.Score); } }
        public bool HasBin { get { return Owns(Catalog.UpBin); } }
        public int MessCount { get { return State.Clean.MessSeats.Count; } }
        /// <summary>This seat has a mess on it.</summary>
        public bool SeatMessy(int seat) { return State.Clean.MessSeats.Contains(seat); }
        public int SpotlessStreak { get { return State.Clean.SpotlessStreak; } }

        /// <summary>Rating effect of a cleanliness score (0, -0.3, -0.7 or -1.2).</summary>
        public static double CleanRatingEffect(double score)
        {
            if (score >= Balance.Clean.GoodFrom) return 0.0;
            if (score >= Balance.Clean.OkFrom) return Balance.Clean.OkRating;
            if (score >= Balance.Clean.StickyFrom) return Balance.Clean.StickyRating;
            return Balance.Clean.MessRating;
        }

        /// <summary>Colour band for the top bar: 0 green (80+), 1 amber (60-79), 2 orange (40-59), 3 red.</summary>
        public static int CleanBand(double score)
        {
            if (score >= Balance.Clean.GoodFrom) return 0;
            if (score >= Balance.Clean.OkFrom) return 1;
            if (score >= Balance.Clean.StickyFrom) return 2;
            return 3;
        }

        /// <summary>One sentence on what the current score does (tooltip).</summary>
        public string CleanEffectText()
        {
            double s = State.Clean.Score;
            if (s >= Balance.Clean.GoodFrom) return "No effect on ratings or passersby.";
            if (s >= Balance.Clean.OkFrom) return "Ratings are 0.3 lower.";
            if (s >= Balance.Clean.StickyFrom) return "Ratings are 0.7 lower. Tables feel sticky.";
            return "Ratings are 1.2 lower and 20% fewer passersby stop.";
        }

        /// <summary>x0.8 on the stop chance when the stand is a mess (under 40).</summary>
        internal double CleanStopMultiplier()
        {
            return State.Clean.Score < Balance.Clean.StickyFrom ? Balance.Clean.MessyStopMultiplier : 1.0;
        }

        /// <summary>Extra stars (negative) a guest gives for the state of the stand right now, and the comment it earns.</summary>
        internal double CleanRatingPenalty(Guest g, out string comment)
        {
            double s = State.Clean.Score;
            double p = CleanRatingEffect(s);
            comment = null;
            if (s < Balance.Clean.OkFrom && s >= Balance.Clean.StickyFrom) comment = "Tables were sticky.";
            else if (s < Balance.Clean.StickyFrom) comment = "The place was a mess.";
            if (g.SeatIndex >= 0 && SeatMessy(g.SeatIndex))
            {
                p += Balance.Clean.SpillSeatRating;
                comment = "There was a spill on my table.";
            }
            return p;
        }

        // ---------- dirt and cleaning ----------

        /// <summary>Move the score (clamped 0-100) and remember the lowest point of the day.</summary>
        internal void AddClean(double delta)
        {
            CleanState c = State.Clean;
            c.Score = Math.Max(0.0, Math.Min(100.0, c.Score + delta));
            if (c.Score < Stats.CleanLowest) Stats.CleanLowest = c.Score;
        }

        private void Dirt(double amount) { AddClean(-amount * Balance.Clean.StandDirtFactor); }

        /// <summary>A guest finished a meal at a seat (or their lingering ended).</summary>
        internal void DirtSeated() { Dirt(Balance.Clean.DirtSeated); }

        /// <summary>A guest left with food to go or finished eating standing up. The Litter bin makes it 20% less.</summary>
        internal void DirtToGo() { Dirt(Balance.Clean.DirtToGo * (HasBin ? Balance.Clean.BinToGoFactor : 1.0)); }

        /// <summary>Rolled once for every seated meal, when the guest sits down to eat: 3% a spill and a mess at that seat.</summary>
        internal void MaybeSpill(int seat)
        {
            if (!Rng.Chance(Balance.Clean.SpillChance) || seat < 0) return;
            CleanState c = State.Clean;
            if (c.MessSeats.Contains(seat) || c.MessSeats.Count >= Balance.Clean.MaxMesses) return;
            c.MessSeats.Add(seat);
            Stats.Spills++;
            Dirt(Balance.Clean.SpillDirt);
            Events.RaiseNotice("A spill at one of the tables. Somebody has to wipe it.");
        }

        /// <summary>Snow day: mud when the stand opens (called from StartNextDay, so loading a saved morning does not add it twice).</summary>
        private void RainMudAtOpening() { Dirt(Balance.Clean.MudDirt); }

        /// <summary>Mud on the street: the first rain of the day, or a snow day when the stand opens.</summary>
        internal void RainMud()
        {
            if (_mudDone) return;
            _mudDone = true;
            Dirt(Balance.Clean.MudDirt);
        }

        private void WipeAllMesses()
        {
            Stats.MessesWiped += State.Clean.MessSeats.Count;
            State.Clean.MessSeats.Clear();
            _messWork = 0;
        }

        /// <summary>The kid sweeps the sidewalk: +15 and every mess wiped.</summary>
        private void SweepClean()
        {
            AddClean(Balance.Clean.SweepBonus);
            WipeAllMesses();
        }

        /// <summary>How many on-duty people are free to clean right now (not cooking, serving or prepping).</summary>
        public int IdleStaff()
        {
            GameClock clock = State.Clock;
            if (clock.Closed) return 0;
            int hour = Math.Min(23, (int)Math.Floor(clock.Hour));
            List<Employee> duty = State.Staff.OnDuty(hour, HasFryer);
            if (duty.Count == 0) return 0;
            Crew crew = CurrentCrew();
            List<Employee> busy = new List<Employee>();
            Employee front = crew.Helper != null ? crew.Helper : crew.Lead;
            switch (Service.Phase)
            {
                case ServicePhase.Order:
                case ServicePhase.Drink:
                case ServicePhase.HandOff:
                    busy.Add(front);
                    break;
                case ServicePhase.Cook:
                    busy.Add(crew.Lead);
                    if (crew.Fry != null) busy.Add(crew.Fry);
                    break;
            }
            // step 3.4: window 2's crew and the waiters on a job
            if (HasTill2 && Service2.Current != null)
            {
                Crew c2 = Crew2();
                if (c2.Lead != null)
                {
                    Employee front2 = c2.Helper != null ? c2.Helper : c2.Lead;
                    if (Service2.Phase == ServicePhase.Cook) { busy.Add(c2.Lead); if (c2.Fry != null) busy.Add(c2.Fry); }
                    else busy.Add(front2);
                }
            }
            for (int i = 0; i < _waiters.Count; i++) if (_waiters[i].Stage != WaiterStage.Idle) busy.Add(_waiters[i].Person);
            // Filling the warmer in a free moment counts as busy too.
            if (State.Warmer.Get(Catalog.HotDog).Busy || State.Warmer.Get(Catalog.Burger).Busy) busy.Add(crew.Lead);
            if (State.Warmer.Get(Catalog.Fries).Busy) busy.Add(crew.Fry != null ? crew.Fry : crew.Lead);
            int idle = 0;
            for (int i = 0; i < duty.Count; i++) if (!busy.Contains(duty[i])) idle++;
            return idle;
        }

        internal void TickClean(double dt)
        {
            if (State.Clock.Closed) return;
            int idle = IdleStaff();
            if (idle == 0) return;
            CleanBy(idle * Balance.Clean.IdleRatePerMinute * dt * Balance.Time.GameMinutesPerSimSecond);
        }

        /// <summary>Put this many cleaning points to work: the oldest mess first, then the score.</summary>
        internal void CleanBy(double points)
        {
            CleanState c = State.Clean;
            while (points > 1e-12 && c.MessSeats.Count > 0)
            {
                double use = Math.Min(points, Balance.Clean.MessWork - _messWork);
                _messWork += use;
                points -= use;
                if (_messWork >= Balance.Clean.MessWork - 1e-9)
                {
                    c.MessSeats.RemoveAt(0);
                    _messWork = 0;
                    Stats.MessesWiped++;
                    AddClean(Balance.Clean.SpillDirt * Balance.Clean.StandDirtFactor);   // the wipe gives back what the spill took
                }
            }
            if (points > 1e-12) AddClean(points);
        }

        /// <summary>Closing time: if somebody was scheduled for the last open hour, a clean-up of +30 and every mess wiped.</summary>
        private void CleanClosing()
        {
            GameClock clock = State.Clock;
            int last = Math.Max(0, Math.Min(23, (int)Math.Ceiling(clock.CloseMinute / 60.0) - 1));
            if (State.Staff.OnDuty(last, HasFryer).Count == 0) return;
            Stats.ClosingCleanUp = true;
            AddClean(Balance.Clean.ClosingBonus);
            WipeAllMesses();
        }

        private void CleanMorning()
        {
            _messWork = 0;
            _mudDone = false;
            Stats.CleanOpen = State.Clean.Score;
            Stats.CleanLowest = State.Clean.Score;
            Stats.CleanClose = State.Clean.Score;
        }

        /// <summary>Called when the day ends: the closing score, and the spotless streak.</summary>
        private void CleanMidnight()
        {
            Stats.CleanClose = State.Clean.Score;
            State.Clean.SpotlessStreak = State.Clean.Score >= Balance.Clean.SpotlessScore ? State.Clean.SpotlessStreak + 1 : 0;
        }
    }
}
