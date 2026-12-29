using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// Where you are and what you rent (step 3.2, spec docs/specs/3.2-city-renting.md): the corner stand or a rented restaurant, the lease
    /// (nights, deposit, move-in day) and what happens to the stand while you are away. The rules live in <c>Simulation.City.cs</c>.
    /// Saved in the optional "city" block.
    /// </summary>
    public sealed class CityState
    {
        /// <summary>"corner" (the stand) or the id of the neighbourhood you work in now.</summary>
        public string Here = Balance.City.CornerId;
        /// <summary>The neighbourhood you rent ("" = nothing). It can be set while you still work at the stand (you move in next morning).</summary>
        public string Rented = "";
        /// <summary>The morning you move in (0 = none planned).</summary>
        public int MovesInDay;
        /// <summary>Nights spent in the restaurant (rent is taken from the 8th).</summary>
        public int NightsRented;
        /// <summary>The part of the $2,000 that comes back when the lease ends.</summary>
        public double Deposit;
        /// <summary>Step 5.4: what you paid for the lot (0 = rented). Then there is no rent and no deposit.</summary>
        public double LotPaid;
        /// <summary>"you", "closed" or "staff".</summary>
        public string StandMode = Balance.City.ModeYou;
        public readonly List<string> StandStaff = new List<string>();
        /// <summary>Sales minus stock cost of the last days you ran the stand yourself, oldest first (at most 7).</summary>
        public readonly List<double> StandHistory = new List<double>();

        public bool AtRestaurant { get { return Here != Balance.City.CornerId; } }
        public bool HasLease { get { return Rented.Length > 0; } }

        public bool IsDefault
        {
            get
            {
                return Here == Balance.City.CornerId && Rented.Length == 0 && MovesInDay == 0 && NightsRented == 0 && Deposit <= 0
                    && StandMode == Balance.City.ModeYou && StandStaff.Count == 0 && StandHistory.Count == 0;
            }
        }

        /// <summary>The average of the stand's history, or the default when there is none.</summary>
        public double Baseline
        {
            get
            {
                if (StandHistory.Count == 0) return Balance.City.StandBaselineDefault;
                double sum = 0;
                for (int i = 0; i < StandHistory.Count; i++) sum += StandHistory[i];
                return sum / StandHistory.Count;
            }
        }

        public void RecordStandDay(double value)
        {
            StandHistory.Add(value);
            while (StandHistory.Count > Balance.City.StandHistoryMax) StandHistory.RemoveAt(0);
        }

        public void ClearLease()
        {
            Rented = ""; MovesInDay = 0; NightsRented = 0; Deposit = 0; LotPaid = 0;
            StandMode = Balance.City.ModeYou;
            StandStaff.Clear();
        }

        internal void Save(SaveState s)
        {
            if (IsDefault) { s.City = null; return; }
            CitySave c = new CitySave
            {
                Here = Here, Rented = Rented, MovesInDay = MovesInDay, NightsRented = NightsRented, Deposit = Deposit, StandMode = StandMode
            };
            c.StandStaff.AddRange(StandStaff);
            c.StandHistory.AddRange(StandHistory);
            c.Lot = LotSave.Of(LotPaid, null);   // step 5.4: GameState.Save adds the floor
            s.City = c;
        }

        /// <summary>
        /// Restore from a save. No block: at the corner, nothing rented. Silly values: an unknown id is the corner / not rented, a
        /// negative number is 0, a restaurant you are in without a lease sends you back to the corner, history keeps the 7 newest.
        /// Staff ids that are not in the team are dropped later (<see cref="Simulation"/> knows the team).
        /// </summary>
        internal void Load(SaveState s, int day)
        {
            Here = Balance.City.CornerId; Rented = ""; MovesInDay = 0; NightsRented = 0; Deposit = 0; LotPaid = 0; StandMode = Balance.City.ModeYou;
            StandStaff.Clear(); StandHistory.Clear();
            CitySave c = s.City;
            if (c == null) return;
            PlaceDef rented = Catalog.Place(c.Rented);
            if (rented != null && !rented.IsCorner)
            {
                Rented = rented.Id;
                Deposit = double.IsNaN(c.Deposit) || double.IsInfinity(c.Deposit) ? 0 : Math.Max(0.0, Math.Min(Balance.City.SignCost, c.Deposit));
                NightsRented = Math.Max(0, Math.Min(100000, c.NightsRented));
                LotPaid = LotSave.PaidOf(c.Lot, Rented);   // step 5.4
                if (LotPaid > 0) Deposit = 0;
                PlaceDef here = Catalog.Place(c.Here);
                if (here != null && here.Id == Rented) Here = Rented;
                if (Here == Balance.City.CornerId) MovesInDay = Math.Max(day, c.MovesInDay);   // a lease you have not moved into yet: move in on the planned day (at the latest today)
                if (c.StandMode == Balance.City.ModeStaff || c.StandMode == Balance.City.ModeClosed) StandMode = c.StandMode;
                if (c.StandStaff != null)
                    for (int i = 0; i < c.StandStaff.Count && StandStaff.Count < Balance.City.StandStaffMax; i++)
                        if (!string.IsNullOrEmpty(c.StandStaff[i]) && c.StandStaff[i] != Roster.RelativeId && !StandStaff.Contains(c.StandStaff[i])) StandStaff.Add(c.StandStaff[i]);
                if (StandMode == Balance.City.ModeStaff && StandStaff.Count == 0) StandMode = Balance.City.ModeClosed;
            }
            if (c.StandHistory != null)
            {
                int from = Math.Max(0, c.StandHistory.Count - Balance.City.StandHistoryMax);
                for (int i = from; i < c.StandHistory.Count; i++)
                    StandHistory.Add(double.IsNaN(c.StandHistory[i]) || double.IsInfinity(c.StandHistory[i]) ? 0.0 : Math.Max(0.0, Math.Min(100000.0, c.StandHistory[i])));
            }
        }
    }
}
