using System.Collections.Generic;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for step 6.18 part A: the hours draft, closing time that rises again, dismissing applicants.</summary>
    internal static partial class Program
    {
        private static void CheckHoursDraft()
        {
            CheckClosingRises();
            CheckDraftStaysAway();
            CheckAutoFillStopsAtClosing();
            CheckDraftSwapAtTheLimit();
            CheckDraftRebase();
            CheckDismissApplicant();
        }

        private static string Grid(Schedule s)
        {
            string t = "";
            foreach (string st in Stations.Every)
                for (int h = 0; h < Schedule.Hours; h++) if (s.At(st, h) != "") t += st + h + "=" + s.At(st, h) + ";";
            return t;
        }

        /// <summary>The player's case: asked for 24:00 while staffed to 22:00, then scheduled a hire 16-24.</summary>
        private static void CheckClosingRises()
        {
            Simulation sim = HSim(11);
            Employee a = HHire(sim);
            sim.SetShiftRun(Stations.Grill, 17, 22, a.Id);
            sim.SetCloseHour(24);
            Check("asking for 24:00 while staffed to 22:00 closes at 22:00", sim.Clock.CloseMinute == 22 * 60, GameClock.Format(sim.Clock.CloseMinute));
            Employee b = HHire(sim);
            for (int h = 16; h < 24; h++) sim.DraftSetShift(Stations.Counter, h, b.Id);
            Check("a draft shift does not move today's closing", sim.Clock.CloseMinute == 22 * 60, GameClock.Format(sim.Clock.CloseMinute));
            List<string> fails = sim.ApplyHours();
            Check("confirming the later shift raises closing to 24:00", fails.Count == 0 && sim.Clock.CloseMinute == 24 * 60, GameClock.Format(sim.Clock.CloseMinute));

            sim.ClearShiftsOf(b.Id);
            Check("taking the shift away cuts closing again", sim.Clock.CloseMinute == 22 * 60, GameClock.Format(sim.Clock.CloseMinute));
            sim.SetShiftRun(Stations.Counter, 16, 24, b.Id);
            Check("a live shift raises it too", sim.Clock.CloseMinute == 24 * 60, GameClock.Format(sim.Clock.CloseMinute));

            sim.ClearShiftsOf(b.Id);
            sim.Clock.Closed = true;   // closed early on purpose (the inspector)
            sim.SetShiftRun(Stations.Counter, 16, 24, b.Id);
            Check("a closed stand stays closed", sim.Clock.Closed && sim.Clock.CloseMinute == 22 * 60, GameClock.Format(sim.Clock.CloseMinute));
        }

        private static void CheckDraftStaysAway()
        {
            Simulation sim = HSim(12);
            Employee a = HHire(sim);
            string before = Grid(sim.Staff.Schedule);
            int open = sim.Clock.PlannedOpenMinute, close = sim.Clock.WantedCloseMinute, today = sim.Clock.CloseMinute;
            Check("a fresh draft is not dirty", !sim.HoursDirty, "");
            sim.DraftSetShift(Stations.Counter, 12, a.Id);
            sim.DraftClearShift(Stations.Grill, 9);
            sim.DraftSetOpenHour(8);
            sim.DraftSetCloseHour(20);
            sim.DraftAutoFill();
            Check("draft edits leave the live grid and times alone", Grid(sim.Staff.Schedule) == before && sim.Clock.PlannedOpenMinute == open
                && sim.Clock.WantedCloseMinute == close && sim.Clock.CloseMinute == today, "");
            Check("the draft is dirty and marks the changed cell", sim.HoursDirty && sim.HoursCellChanged(Stations.Counter, 12) && sim.DraftOpenHour == 8 && sim.DraftCloseHour == 20, "");
            sim.UndoHours();
            Check("undo brings the live values back", !sim.HoursDirty && Grid(sim.DraftSchedule) == before && sim.DraftOpenHour == open / 60 && sim.DraftCloseHour == close / 60, "");
            sim.DraftSetOpenHour(8);
            int todayOpen = sim.Clock.OpenMinute;
            sim.ApplyHours();
            Check("a new opening time starts tomorrow", sim.Clock.PlannedOpenMinute == 8 * 60 && sim.Clock.OpenMinute == todayOpen && !sim.HoursDirty, "");
        }

        private static void CheckAutoFillStopsAtClosing()
        {
            Simulation sim = HSim(12);
            Employee a = HHire(sim);
            sim.DraftSetOpenHour(9);
            sim.DraftSetCloseHour(17);
            sim.DraftAutoFill();
            int late = 0, counter = 0;
            for (int h = 0; h < Schedule.Hours; h++)
            {
                if (sim.DraftSchedule.At(Stations.Counter, h) == a.Id) counter++;
                if (h >= 17 && sim.DraftSchedule.StationOf(a.Id, h) != "") late++;
            }
            Check("auto-fill gives nobody hours after closing time", late == 0, late + " late hours");
            Check("...so a new hire works the counter while you are open", counter == 8, counter + " hours");
        }

        private static void CheckDraftSwapAtTheLimit()
        {
            Simulation sim = HSim(13);
            Employee a = HHire(sim);
            sim.SetShiftRun(Stations.Counter, 9, 17, a.Id);
            sim.DraftClearShift(Stations.Counter, 9);
            bool set = sim.DraftSetShift(Stations.Counter, 17, a.Id);
            List<string> fails = sim.ApplyHours();
            Schedule s = sim.Staff.Schedule;
            Check("moving an hour at the 8 hour limit works on confirm", set && fails.Count == 0 && s.At(Stations.Counter, 9) == "" && s.At(Stations.Counter, 17) == a.Id && s.HoursOf(a.Id) == 8, string.Join(" ", fails.ToArray()));

            sim.DraftClearShift(Stations.Grill, 10);
            sim.DraftClearShift(Stations.Counter, 10);
            sim.DraftSetShift(Stations.Grill, 10, a.Id);
            sim.DraftSetShift(Stations.Counter, 10, Roster.RelativeId);
            fails = sim.ApplyHours();
            Check("two people swap stations in the same hour", fails.Count == 0 && s.At(Stations.Grill, 10) == a.Id && s.At(Stations.Counter, 10) == Roster.RelativeId, string.Join(" ", fails.ToArray()));
        }

        private static void CheckDraftRebase()
        {
            Simulation sim = HSim(14);
            sim.SetCloseHour(24);
            Employee a = HHire(sim), b = HHire(sim);
            sim.SetShiftRun(Stations.Counter, 9, 13, a.Id);
            sim.DraftSetShift(Stations.Counter, 14, a.Id);
            sim.DraftSetShift(Stations.Counter, 18, b.Id);
            sim.LetGo(a.Id);
            Schedule d = sim.DraftSchedule;
            Check("someone leaving drops them from the draft and keeps your other changes",
                d.HoursOf(a.Id) == 0 && d.At(Stations.Counter, 18) == b.Id && sim.HoursDirty, Grid(d));
            sim.SetShift(Stations.Grill, 17, b.Id);
            Check("a live change shows in the draft", sim.DraftSchedule.At(Stations.Grill, 17) == b.Id && sim.DraftSchedule.At(Stations.Counter, 18) == b.Id, "");
            sim.ApplyHours();
            Check("confirm places the kept change", sim.Staff.Schedule.At(Stations.Counter, 18) == b.Id && sim.Staff.Schedule.HoursOf(a.Id) == 0, "");
        }

        private static void CheckDismissApplicant()
        {
            Simulation sim = HSim(15);
            Employee a = HApplicant(sim), b = HApplicant(sim);
            int n = sim.Staff.Applicants.Count;
            Check("dismissing takes one applicant off the list", sim.DismissApplicant(a.Id) && sim.Staff.Applicants.Count == n - 1
                && sim.Staff.FindApplicant(a.Id) == null && sim.Staff.FindApplicant(b.Id) != null, "");
            Check("dismissing someone gone does nothing", !sim.DismissApplicant(a.Id) && sim.Staff.Applicants.Count == n - 1, "");
        }
    }
}
