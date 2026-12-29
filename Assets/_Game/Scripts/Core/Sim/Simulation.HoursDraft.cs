using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// Step 6.18: the hours you are still choosing. The Hours tab paints on a copy of the grid with its own opening and closing hour;
    /// nothing reaches the real schedule until <see cref="ApplyHours"/>. The draft is not saved, and it belongs to one place.
    /// </summary>
    public sealed partial class Simulation
    {
        private sealed class HoursDraft
        {
            public string Place;
            public int Version;                  // the live grid's version the draft was last lined up with
            public Schedule Base = new Schedule(), Grid = new Schedule();
            public int BaseOpen, BaseClose, Open, Close;
        }

        private HoursDraft _draft;

        private int LiveOpenHour { get { return State.Clock.PlannedOpenMinute / 60; } }
        private int LiveCloseHour { get { return State.Clock.WantedCloseMinute / 60; } }

        /// <summary>The draft, lined up with the live values: if those changed meanwhile, live plus your own differences.</summary>
        private HoursDraft Draft()
        {
            Schedule live = State.Staff.Schedule;
            HoursDraft d = _draft;
            if (d == null || d.Place != State.City.Here)
            {
                d = _draft = new HoursDraft { Place = State.City.Here, Version = live.Version };
                d.Base.CopyFrom(live);
                d.Grid.CopyFrom(live);
                d.BaseOpen = d.Open = LiveOpenHour;
                d.BaseClose = d.Close = LiveCloseHour;
                return d;
            }
            if (d.Version != live.Version)
            {
                Schedule merged = new Schedule();
                merged.CopyFrom(live);
                PutDifferences(merged, d.Base, d.Grid, null);   // people who are gone are refused, so they drop out
                d.Grid = merged;
                d.Base.CopyFrom(live);
                d.Version = live.Version;
            }
            if (d.BaseOpen != LiveOpenHour) { if (d.Open == d.BaseOpen) d.Open = LiveOpenHour; d.BaseOpen = LiveOpenHour; }
            if (d.BaseClose != LiveCloseHour) { if (d.Close == d.BaseClose) d.Close = LiveCloseHour; d.BaseClose = LiveCloseHour; }
            return d;
        }

        /// <summary>
        /// Put onto <paramref name="target"/> every cell where <paramref name="to"/> differs from <paramref name="from"/>: all the changed
        /// cells are emptied first, then people are placed (so a swap works at the hour limit). What is not allowed goes in fails.
        /// </summary>
        private void PutDifferences(Schedule target, Schedule from, Schedule to, List<string> fails)
        {
            List<Tuple<string, int, string>> changed = new List<Tuple<string, int, string>>();   // station, hour, who was there
            foreach (string st in Stations.Every)
                for (int h = 0; h < Schedule.Hours; h++)
                    if (from.At(st, h) != to.At(st, h)) changed.Add(Tuple.Create(st, h, target.At(st, h)));
            foreach (Tuple<string, int, string> c in changed) target.Put(c.Item1, c.Item2, "");
            List<Tuple<string, int, string>> refused = new List<Tuple<string, int, string>>();
            foreach (Tuple<string, int, string> c in changed)
            {
                string id = to.At(c.Item1, c.Item2);
                if (id == "") continue;
                string why = State.Staff.AssignBlockReason(target, c.Item1, c.Item2, id, HasFryer);
                if (why == null) { target.Put(c.Item1, c.Item2, id); continue; }
                refused.Add(c);
                if (fails != null) fails.Add(Stations.Label(c.Item1) + " " + GameClock.Format(c.Item2 * 60) + ": " + why);
            }
            foreach (Tuple<string, int, string> c in refused)   // leave whoever was there, if that still works
                if (c.Item3 != "" && State.Staff.AssignBlockReason(target, c.Item1, c.Item2, c.Item3, HasFryer) == null) target.Put(c.Item1, c.Item2, c.Item3);
        }

        // ---------- read ----------

        public Schedule DraftSchedule { get { return Draft().Grid; } }
        public int DraftOpenHour { get { return Draft().Open; } }
        public int DraftCloseHour { get { return Draft().Close; } }

        /// <summary>Does this cell differ from the real schedule?</summary>
        public bool HoursCellChanged(string station, int hour) { return Draft().Grid.At(station, hour) != State.Staff.Schedule.At(station, hour); }

        /// <summary>Something on the Hours tab is not confirmed yet.</summary>
        public bool HoursDirty
        {
            get
            {
                HoursDraft d = Draft();
                if (d.Open != LiveOpenHour || d.Close != LiveCloseHour) return true;
                foreach (string st in Stations.Every)
                    for (int h = 0; h < Schedule.Hours; h++)
                        if (d.Grid.At(st, h) != State.Staff.Schedule.At(st, h)) return true;
                return false;
            }
        }

        /// <summary>The hour (exclusive) the draft is staffed to, counting from the first staffed hour after opening; -1 when nobody is.</summary>
        public int DraftStaffedUntil
        {
            get
            {
                HoursDraft d = Draft();
                int first = d.Grid.FirstStaffedHour(d.Open, HasFryer);
                return d.Grid.AnyoneOn(first, HasFryer) ? d.Grid.CoverEnd(first, HasFryer) : -1;
            }
        }

        /// <summary>What the draft's people cost in this hour (temps are paid at midnight).</summary>
        public double DraftWagesPerHour(int hour)
        {
            Schedule grid = Draft().Grid;
            List<Employee> on = new List<Employee>();
            foreach (string st in State.Staff.ActiveStations(HasFryer))
            {
                Employee e = State.Staff.Find(grid.At(st, hour));
                if (e != null && !e.IsTemp && !on.Contains(e)) on.Add(e);
            }
            double sum = 0;
            foreach (Employee e in on) sum += e.Wage;
            return sum * (hour < Balance.Staff.NightEndHour ? Balance.Staff.NightWageFactor : 1.0);
        }

        // ---------- change ----------

        public string DraftShiftBlockReason(string station, int hour, string empId)
        {
            if (Phase == DayPhase.GameOver) return "The bank has closed the stand.";
            return State.Staff.AssignBlockReason(Draft().Grid, station, hour, empId, HasFryer);
        }

        public bool DraftSetShift(string station, int hour, string empId)
        {
            if (DraftShiftBlockReason(station, hour, empId) != null) return false;
            Draft().Grid.Put(station, hour, empId);
            return true;
        }

        public void DraftClearShift(string station, int hour)
        {
            if (Phase != DayPhase.GameOver) Draft().Grid.Put(station, hour, "");
        }

        public void DraftClearShiftsOf(string empId)
        {
            if (Phase != DayPhase.GameOver) Draft().Grid.Remove(empId);
        }

        public void DraftAutoFill()
        {
            if (Phase == DayPhase.GameOver) return;
            HoursDraft d = Draft();
            State.Staff.AutoFill(d.Grid, d.Open, HasFryer, d.Close);
        }

        public void DraftSetOpenHour(int hour)
        {
            if (Phase != DayPhase.GameOver) Draft().Open = Math.Max(EarliestOpenHour, Math.Min(LatestOpenHour, hour));
        }

        public void DraftSetCloseHour(int hour)
        {
            if (Phase == DayPhase.GameOver) return;
            int wanted = Math.Max(Balance.Time.EarliestCloseHour, Math.Min(24, hour));
            if (Rules.OpenUntil > 0) wanted = Math.Min(wanted, Rules.OpenUntil);
            Draft().Close = wanted;
        }

        public void UndoHours() { _draft = null; }

        /// <summary>Make the draft real. Returns what could not be placed (normally nothing).</summary>
        public List<string> ApplyHours()
        {
            List<string> fails = new List<string>();
            if (Phase == DayPhase.GameOver || !HoursDirty) return fails;
            HoursDraft d = Draft();
            bool newOpen = d.Open != LiveOpenHour, newClose = d.Close != LiveCloseHour;
            PutDifferences(State.Staff.Schedule, State.Staff.Schedule, d.Grid, fails);
            if (newOpen) SetOpenHour(d.Open);
            if (newClose) SetCloseHour(d.Close);   // after the grid, so today's closing sees the new cover
            AfterScheduleChange();
            _draft = null;
            Events.RaiseNotice((fails.Count > 0 ? "New hours confirmed, but some shifts could not be placed." : "New hours confirmed.") + (newOpen ? " The new opening time starts tomorrow." : ""));
            return fails;
        }
    }
}
