using System;
using System.Collections.Generic;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Step 2.1: staff growth (spec docs/specs/2.1-staff-growth.md section 11).</summary>
    internal static partial class Program
    {
        private static void CheckGrowth()
        {
            CheckGrowthXp();
            CheckGrowthRaises();
            CheckGrowthRest();
            CheckGrowthCover();
            CheckGrowthMorale();
            CheckGrowthStress();
            CheckGrowthPromotions();
            CheckGrowthReport();
            CheckGrowthSaves();
            CheckGrowthBot();
        }

        private static Employee GHire(Simulation sim, string name, int cook, int service, int charm, double wage, string personality, string quirk)
        {
            Employee e = AddPerson(sim, name, cook, service, charm, quirk, wage);
            e.Personality = personality;
            return e;
        }

        private static Employee GHire(Simulation sim, string name)
        {
            return GHire(sim, name, 3, 3, 3, 4.0, "Calm", "");
        }

        /// <summary>Run the clock until the given game minute (the stand stays open).</summary>
        private static void GTickTo(Simulation sim, double minute)
        {
            int guard = 0;
            while (sim.Phase == DayPhase.Open && sim.Clock.Minute < minute && guard++ < 100000) sim.Tick(0.1);
        }

        /// <summary>Set one midnight's tallies for a person and run the growth midnight (everyone else is processed too).</summary>
        private static void GMid(Simulation sim, Employee e, double workedMin, double nightMin, double busyMin, int rest)
        {
            e.WorkedMinutes = workedMin; e.NightMinutes = nightMin; e.BusyMinutes = busyMin; e.RestToday = rest;
            sim.GrowthMidnight();
        }

        private static bool Has(List<string> lines, string part)
        {
            for (int i = 0; i < lines.Count; i++) if (lines[i].Contains(part)) return true;
            return false;
        }

        private static void GNextDay(Simulation sim)
        {
            if (sim.Phase == DayPhase.Open) RunDay(sim, null);
            if (!sim.StartNextDay()) { sim.ClearOrder(); sim.StartNextDay(); }
        }

        // ------------------------------------------------------------------ XP

        private static void CheckGrowthXp()
        {
            Check("Growth numbers: XP 16/40/80/160 hours, raise $0.50 per level for 3 days, morale 70, rest after 5, relief place 1",
                GrowthRules.XpNeeded(1) == 16 && GrowthRules.XpNeeded(2) == 40 && GrowthRules.XpNeeded(3) == 80 && GrowthRules.XpNeeded(4) == 160 && GrowthRules.XpNeeded(5) == 0
                && Balance.Growth.RaisePerLevel == 0.5 && Balance.Growth.RaiseDays == 3 && Balance.Growth.MoraleStart == 70 && Balance.Growth.RestAfterFive == 5 && Balance.Growth.ReliefPeople == 1, "");

            Simulation sim = FreshSim(21000);
            sim.State.Owned.Add(Catalog.UpFryer);
            Employee a = GHire(sim, "Ann", 3, 3, 3, 4.0, "Ambitious", "");
            Employee b = GHire(sim, "Bob", 3, 3, 3, 4.0, "Laid-back", "");
            Employee c = GHire(sim, "Cy", 3, 3, 3, 4.0, "Cheerful", "");
            sim.SetShift(Stations.Grill, 9, a.Id);
            sim.SetShift(Stations.Counter, 9, b.Id);
            sim.SetShift(Stations.Fryer, 9, c.Id);
            GTickTo(sim, 10 * 60);
            double ha = a.WorkedMinutes / 60.0, hb = b.WorkedMinutes / 60.0, hc = c.WorkedMinutes / 60.0;
            Check("An hour on the grill: Cook XP 1.25 per hour for an Ambitious person, nothing for Service or Charm",
                ha > 0.98 && Near(a.XpCook, ha * 1.25, 1e-6) && a.XpService == 0 && a.XpCharm == 0, F(a.XpCook) + " in " + F(ha) + " h");
            Check("An hour at the counter: Service 1 and Charm 0.5 per hour, x0.85 for Laid-back",
                Near(b.XpService, hb * 0.85, 1e-6) && Near(b.XpCharm, hb * 0.425, 1e-6) && b.XpCook == 0, F(b.XpService) + " / " + F(b.XpCharm));
            Check("An hour at the fryer: Cook XP (x1 for Cheerful)", Near(c.XpCook, hc, 1e-6) && c.XpService == 0, F(c.XpCook));

            // not paid minutes (closed, fast-forward) give no XP: resting person on nobody's grid gives none
            Employee idle = GHire(sim, "Idle", 3, 3, 3, 4.0, "Calm", "");
            GTickTo(sim, 11 * 60);
            Check("Someone who is not on the grid gets no XP", idle.XpCook == 0 && idle.XpService == 0 && idle.WorkedMinutes == 0, "");

            // level-up
            Simulation l = FreshSim(21001);
            List<string> notes = new List<string>();
            l.Events.Notice += delegate (string t) { notes.Add(t); };
            Employee m = GHire(l, "Mara", 2, 3, 3, 4.0, "Calm", "");
            l.SetShift(Stations.Grill, 9, m.Id);
            m.XpCook = 39.99;
            GTickTo(l, 9 * 60 + 5);
            Check("Cook 2 needs 40 hours: at 40 she becomes Cook 3, XP starts again at 0, notice and report line",
                m.Cook == 3 && m.XpCook < 0.2 && Has(notes, "Mara got better at cooking (Cook 3).") && Has(l.Stats.StaffLines, "Cook 3") && l.Stats.LevelUps == 1, m.Cook + " " + F(m.XpCook));
            Check("A hired person's level-up waits for a raise request", m.LevelsPending == 1, "");
            Simulation t = FreshSim(21002);
            Employee top = GHire(t, "Top", 5, 3, 3, 4.0, "Calm", "");
            t.SetShift(Stations.Grill, 9, top.Id);
            GTickTo(t, 10 * 60);
            Check("Level 5 is the cap: no more XP and no level 6", top.Cook == 5 && top.XpCook == 0, F(top.XpCook));
            Simulation s2 = FreshSim(21003);
            Employee sv = GHire(s2, "Sue", 3, 4, 1, 4.0, "Calm", "");
            s2.SetShift(Stations.Counter, 9, sv.Id);
            sv.XpService = 159.99; sv.XpCharm = 15.99;
            GTickTo(s2, 9 * 60 + 5);
            Check("Counter work levels Service (4 needs 160) and Charm (1 to 2 needs 16) separately", sv.Service == 5 && sv.Charm == 2 && sv.LevelsPending == 2, sv.Service + " " + sv.Charm);

            // the relative
            Simulation r = FreshSim(21004);
            Employee rel = r.Staff.Find("relative");
            rel.XpCook = 39.99;
            GTickTo(r, 9 * 60 + 5);
            r.GrowthMidnight();
            Check("The relative gains XP and levels up (Cook 3) but never asks for a raise", rel.Cook == 3 && rel.RaiseAsk == 0 && rel.LevelsPending == 0 && !Has(r.Stats.StaffLines, "raise"), "");
            Check("The relative has no morale, stress, rest day, switch or title",
                rel.Morale == 70 && rel.Stress == 0 && !r.SetDayOffTomorrow("relative", true) && !r.SetRestSetting("relative", "after6")
                && r.PromoteBlockReason("relative", "lead") == "Family. Not going anywhere.", "");
        }

        // ------------------------------------------------------------------ raises

        private static void CheckGrowthRaises()
        {
            Simulation sim = FreshSim(21010);
            Employee p = GHire(sim, "Pia", 3, 3, 3, 4.0, "Calm", "");
            sim.State.Staff.Schedule.ClearAll();
            p.LevelsPending = 2;
            sim.GrowthMidnight();
            Check("Two levels gained add up into one raise request of $1.00/h, open for 3 days", Near(p.RaiseAsk, 1.0, 1e-9) && p.RaiseDays == 3 && p.LevelsPending == 0, F(p.RaiseAsk));
            Check("The day report says she asks for a raise and the team line counts it", Has(sim.Stats.StaffLines, "Pia asks for a raise") && Simulation.BuildTeamLine(sim.Stats).Contains("1 raise asked"), "");
            p.LevelsPending = 1;
            sim.GrowthMidnight();
            Check("A level gained before the answer joins the same request (+$0.50)", Near(p.RaiseAsk, 1.5, 1e-9) && p.RaiseDays == 2, F(p.RaiseAsk) + " " + p.RaiseDays);
            double w0 = p.Wage; int m0 = p.Morale;
            Check("Accept: wage +$1.50 and morale +10", sim.AcceptRaise(p.Id) && Near(p.Wage, w0 + 1.5, 1e-9) && p.Morale == m0 + 10 && p.RaiseAsk == 0, F(p.Wage));
            Check("Nothing left to accept or decline", !sim.AcceptRaise(p.Id) && !sim.DeclineRaise(p.Id), "");
            p.LevelsPending = 1;
            sim.GrowthMidnight();
            m0 = p.Morale; w0 = p.Wage;
            Check("Decline: morale -20, wage unchanged", sim.DeclineRaise(p.Id) && p.Morale == m0 - 20 && Near(p.Wage, w0, 1e-9), "");
            Check("The relative cannot be asked or answered", !sim.AcceptRaise("relative"), "");

            // ignored for 3 days = declined
            Simulation ig = FreshSim(21011);
            Employee q = GHire(ig, "Quin", 3, 3, 3, 4.0, "Calm", "");
            ig.State.Staff.Schedule.ClearAll();
            q.LevelsPending = 1;
            ig.GrowthMidnight();
            ig.GrowthMidnight();
            ig.GrowthMidnight();
            bool stillOpen = q.RaiseAsk > 0 && q.Morale == 70;
            ig.GrowthMidnight();
            Check("Ignored for 3 days it counts as declined: still open after 2 more nights, then gone with morale -20",
                stillOpen && q.RaiseAsk == 0 && q.Morale == 50 && Has(ig.Stats.StaffLines, "no answer"), q.Morale.ToString());
        }

        // ------------------------------------------------------------------ rest days

        private static void CheckGrowthRest()
        {
            Check("Rest settings: default after 5 days, 6 days or only when I say; unknown ids are refused",
                new Employee().RestSetting == "after5" && GrowthRules.RestAfter("after5") == 5 && GrowthRules.RestAfter("after6") == 6 && GrowthRules.RestAfter("manual") == 0
                && !FreshSim(21020).SetRestSetting("relative", "nope"), "");

            Simulation sim = FreshSim(21021);
            Employee a = GHire(sim, "Ann");
            sim.State.Staff.Schedule.ClearAll();
            for (int h = 9; h < 17; h++) sim.SetShift(Stations.Grill, h, a.Id);
            for (int d = 1; d <= 5; d++) GNextDay(sim);
            Check("After 5 working days in a row (default setting) she rests on the 6th morning and the stand is covered", a.Streak == 5 && a.Resting && sim.Staff.Today.HoursOf(a.Id) == 0 && sim.Staff.Today.HoursOf("relative") == 8, a.Streak + " " + a.RestToday);
            GNextDay(sim);
            Check("After the rest day she works again with a fresh count (streak 0, then 1)", !a.Resting && a.Streak == 0, a.Streak + " " + a.RestToday);

            Simulation s6 = FreshSim(21022);
            Employee b = GHire(s6, "Bea");
            s6.SetRestSetting(b.Id, "after6");
            RunDay(s6, null);
            b.Streak = 5;
            s6.StartNextDay();
            Check("'Day off after 6 days': 5 in a row is not enough", !b.Resting, "");
            RunDay(s6, null);
            b.Streak = 6;
            s6.StartNextDay();
            bool at6 = b.Resting;
            s6.SetRestSetting(b.Id, "manual");
            RunDay(s6, null);
            b.Streak = 30;
            s6.StartNextDay();
            Check("...6 is; 'Only when I say' never rests by itself (even after 30 days)", at6 && !b.Resting, "");

            Simulation sw = FreshSim(21023);
            Employee c = GHire(sw, "Cy");
            sw.State.Staff.Schedule.ClearAll();
            for (int h = 9; h < 17; h++) sw.SetShift(Stations.Counter, h, c.Id);
            sw.SetDayOffTomorrow(c.Id, true);
            GNextDay(sw);
            bool offToday = c.Resting && !c.OffTomorrow;
            GNextDay(sw);
            Check("'Day off tomorrow': rests the next day only, the switch turns itself off", offToday && !c.Resting, "");

            // staggering
            Simulation st = FreshSim(21024);
            Employee x = GHire(st, "Xan"), y = GHire(st, "Yul"), z = GHire(st, "Zed");
            RunDay(st, null);
            x.Streak = 5; y.Streak = 5; z.Streak = 6;
            st.StartNextDay();
            Check("Staggering: two people due on the same day: the first rests, the second is pushed back (and one with a longer streak too)", x.Resting && !y.Resting && !z.Resting, "");
            Simulation st2 = FreshSim(21025);
            Employee x2 = GHire(st2, "Xan"), y2 = GHire(st2, "Yul"), z2 = GHire(st2, "Zed");
            RunDay(st2, null);
            x2.Streak = 5; y2.Streak = 6; z2.Streak = 7;
            st2.StartNextDay();
            Check("...but never more than 2 days: with 7 in a row (5 + 2) they rest too", x2.Resting && !y2.Resting && z2.Resting, "");
            Simulation st3 = FreshSim(21026);
            Employee x3 = GHire(st3, "Xan"), y3 = GHire(st3, "Yul");
            RunDay(st3, null);
            x3.OffTomorrow = true; y3.OffTomorrow = true;
            st3.StartNextDay();
            Check("A day-off switch is never pushed back: both rest", x3.Resting && y3.Resting, "");

            // sick days
            Simulation sk = FreshSim(21027);
            Employee happyOne = GHire(sk, "Hal"), sad = GHire(sk, "Sam");
            sad.Morale = 30; happyOne.Morale = 60;
            int sickSad = 0, sickOk = 0, n = 4000;
            for (int i = 0; i < n; i++)
            {
                sk.GrowthMorning();
                if (sad.RestToday == 2) sickSad++;
                if (happyOne.RestToday == 2) sickOk++;
            }
            double frac = sickSad / (double)n;
            Check("Sick days: an Unhappy person (morale 30) calls in sick about 5% of mornings (" + F(frac * 100) + "%), an Okay one never", frac > 0.035 && frac < 0.065 && sickOk == 0, sickSad + " of " + n);
            List<string> notes = new List<string>();
            sk.Events.Notice += delegate (string t) { notes.Add(t); };
            for (int i = 0; i < 400 && !Has(notes, "Sam called in sick."); i++) sk.GrowthMorning();
            Check("The notice says 'Sam called in sick.'", Has(notes, "Sam called in sick."), "");
        }

        // ------------------------------------------------------------------ cover and today's grid

        private static void CheckGrowthCover()
        {
            Simulation sim = FreshSim(21030);
            Roster r = sim.State.Staff;
            Employee a = GHire(sim, "Ann", 3, 3, 3, 4.0, "Calm", "");
            Employee b = GHire(sim, "Bob", 3, 3, 3, 5.0, "Calm", "");
            Employee c = GHire(sim, "Cat", 4, 3, 3, 6.0, "Calm", "");
            Employee d = GHire(sim, "Dan", 4, 3, 3, 5.0, "Calm", "");
            r.Schedule.ClearAll();
            for (int h = 9; h < 17; h++) sim.SetShift(Stations.Counter, h, "relative");
            sim.SetShift(Stations.Grill, 10, a.Id);
            sim.SetShift(Stations.Grill, 11, a.Id);
            a.RestToday = 1; r.MarkTodayDirty();
            Check("Cover: idle people first, then the best skill, then the lowest wage (Dan, then Cat once Dan has an hour)",
                r.CoverFor(a.Id, 10) == d.Id && r.CoverFor(a.Id, 11) == c.Id && r.Today.At(Stations.Grill, 10) == d.Id && r.Today.At(Stations.Grill, 11) == c.Id,
                r.CoverFor(a.Id, 10) + " " + r.CoverFor(a.Id, 11));
            Check("The base grid you painted never changes", r.Schedule.At(Stations.Grill, 10) == a.Id && r.Schedule.HoursOf(a.Id) == 2, "");
            Check("A resting person is not on today's grid; crew and on duty come from it", r.Today.HoursOf(a.Id) == 0 && r.CrewAt(10, false).Lead == d && !r.OnDuty(10, false).Contains(a), "");
            Check("Wages follow today's grid: the cover is paid (Dan $5), not the resting person ($4)", Near(r.WagesPerHour(10, false), 5.0, 1e-9), F(r.WagesPerHour(10, false)));
            // switching the rest off rebuilds at once; editing the base grid does too
            a.RestToday = 0; r.MarkTodayDirty();
            Check("When the rest is switched off the grid is rebuilt: Ann is back", r.Today.At(Stations.Grill, 10) == a.Id, "");
            a.RestToday = 1; r.MarkTodayDirty();
            sim.SetShift(Stations.Grill, 12, a.Id);
            Check("Editing the base grid while someone rests rebuilds today's grid with a cover for the new hour", r.CoverFor(a.Id, 12) != "" && r.Today.At(Stations.Grill, 12) != a.Id, "");

            // 8-hour cap, relative only 09-17, uncovered hour stays empty
            Simulation s2 = FreshSim(21031);
            Roster r2 = s2.State.Staff;
            Employee f = GHire(s2, "Fay", 3, 3, 3, 4.0, "Calm", "");
            Employee g = GHire(s2, "Gus", 3, 3, 3, 4.0, "Calm", "");
            r2.Schedule.ClearAll();
            for (int h = 9; h < 17; h++) s2.SetShift(Stations.Counter, h, "relative");   // busy, so not an idle cover
            for (int h = 9; h < 16; h++) s2.SetShift(Stations.Grill, h, f.Id);   // 7 hours: 9..15
            for (int h = 16; h < 19; h++) s2.SetShift(Stations.Grill, h, g.Id);
            g.RestToday = 1; r2.MarkTodayDirty();
            Check("Cover: someone with 7 hours takes one more (16:00) but not a ninth hour; the rest stay empty",
                r2.CoverFor(g.Id, 16) == f.Id && r2.CoverFor(g.Id, 17) == "" && r2.Today.At(Stations.Grill, 18) == "" && r2.Today.HoursOf(f.Id) == 8, r2.CoverFor(g.Id, 16));
            Simulation s3 = FreshSim(21032);
            Roster r3 = s3.State.Staff;
            Employee h1 = GHire(s3, "Hal", 3, 3, 3, 4.0, "Calm", "");
            r3.Schedule.ClearAll();
            s3.SetShift(Stations.Grill, 8, h1.Id); s3.SetShift(Stations.Grill, 9, h1.Id); s3.SetShift(Stations.Grill, 20, h1.Id);
            h1.RestToday = 1; r3.MarkTodayDirty();
            Check("The relative covers only 09:00-17:00 (not 08:00 or 20:00)", r3.CoverFor(h1.Id, 8) == "" && r3.CoverFor(h1.Id, 9) == "relative" && r3.CoverFor(h1.Id, 20) == "", "");
            Simulation s6 = FreshSim(21040);
            Roster r6 = s6.State.Staff;
            Employee nobody = GHire(s6, "Ned", 3, 3, 3, 4.0, "Calm", "");
            r6.Schedule.ClearAll();
            s6.SetShift(Stations.Grill, 10, nobody.Id);
            nobody.RestToday = 1; r6.MarkTodayDirty();
            Check("Before the hire, the relative (idle, 09-17) covers the grill hour", r6.CoverFor(nobody.Id, 10) == "relative", r6.CoverFor(nobody.Id, 10));
            r6.Applicants.Add(new Employee { Id = "newbie", Name = "Nia", Cook = 3, Service = 3, Charm = 3, Wage = 4.0 });
            Check("A hire during the day is a cover candidate at once: Nia (Cook 3, better than the relative's 2) takes the hour", s6.Hire("newbie") && r6.CoverFor(nobody.Id, 10) == "newbie", r6.CoverFor(nobody.Id, 10));

            // opening and closing times read today's grid
            Simulation s4 = FreshSim(21033);
            Employee ev = GHire(s4, "Eve", 3, 3, 3, 4.0, "Calm", "");
            for (int h = 17; h < 22; h++) s4.SetShift(Stations.Grill, h, ev.Id);
            s4.SetCloseHour(22);
            RunDay(s4, null);
            ev.OffTomorrow = true;
            s4.StartNextDay();
            Check("A resting evening person with nobody to cover: the stand closes at 17:00 instead of 22:00", ev.Resting && s4.Clock.CloseMinute == 17 * 60 && s4.MaxCloseHour == 17 && s4.Staff.Schedule.CoverEnd(9, false) == 22, s4.Clock.CloseMinute.ToString());
            Simulation s5 = FreshSim(21034);
            Employee early = GHire(s5, "Ed", 3, 3, 3, 4.0, "Calm", "");
            for (int h = 6; h < 9; h++) s5.SetShift(Stations.Grill, h, early.Id);
            s5.SetOpenHour(6);
            RunDay(s5, null);
            s5.StartNextDay();
            bool openedEarly = s5.Clock.OpenMinute == 6 * 60;
            RunDay(s5, null);
            early.OffTomorrow = true;
            s5.StartNextDay();
            Check("A resting early person with nobody to cover: the stand opens late at 09:00 (and says so)", openedEarly && s5.OpenedLate && s5.Clock.OpenMinute == 9 * 60, s5.Clock.OpenMinute.ToString());

            Check("Team limit gets the relief place: stations x shifts + 1", Roster.TeamMax(8, false) == 3 && Roster.TeamMax(8, true) == 4 && Balance.Growth.ReliefPeople == 1, "");
        }

        // ------------------------------------------------------------------ morale

        private static void CheckGrowthMorale()
        {
            Simulation s = FreshSim(21040);
            Employee e = GHire(s, "Moe");
            s.State.Staff.Schedule.ClearAll();
            GMid(s, e, 480, 0, 0, 0);
            Check("Worked 8 hours: morale -3", e.Morale == 67, e.Morale.ToString());
            e.Morale = 70; s.Stats.Ratings.Add(5); s.Stats.Ratings.Add(4);
            GMid(s, e, 480, 0, 0, 0);
            Check("A good day (worked, the day's average rating 4.0+): +1", e.Morale == 68, e.Morale.ToString());
            e.Morale = 70; s.Stats.Ratings.Clear(); s.Stats.Ratings.Add(3);
            GMid(s, e, 240, 0, 0, 0);
            Check("A 3.0 day is not a good day; 4 hours changes nothing", e.Morale == 70, e.Morale.ToString());
            e.Morale = 70; s.Stats.Ratings.Clear();
            GMid(s, e, 300, 180, 0, 0);
            Check("Each night hour worked (00:00-06:00): -1 (3 hours = -3)", e.Morale == 67, e.Morale.ToString());
            e.Quirk = StaffCatalog.QuirkNightOwl; e.Morale = 70;
            GMid(s, e, 300, 180, 0, 0);
            Check("...but not for a Night owl", e.Morale == 70, e.Morale.ToString());
            e.Quirk = ""; e.Morale = 70; e.Streak = 2;
            GMid(s, e, 0, 0, 0, 1);
            Check("A rest day: +4", e.Morale == 74, e.Morale.ToString());
            e.Morale = 70; e.Streak = 5;
            GMid(s, e, 0, 0, 0, 1);
            Check("The first rest day after 5 days in a row: +5 more (+9)", e.Morale == 79, e.Morale.ToString());
            e.Morale = 50; e.Streak = 0;
            GMid(s, e, 0, 0, 0, 0);
            int settle = e.Morale;
            e.Morale = 60;
            GMid(s, e, 0, 0, 0, 0);
            Check("Settling: +1 every midnight while under 60 (50 -> 51), none at 60", settle == 51 && e.Morale == 60, settle + " " + e.Morale);
            e.Morale = 70;
            GMid(s, e, 300, 0, 240, 0);
            int busy = e.Morale;
            e.Morale = 70;
            GMid(s, e, 300, 0, 200, 0);
            int notBusy = e.Morale;
            e.Morale = 70;
            GMid(s, e, 180, 0, 180, 0);
            Check("A busy line all shift (4+ hours, line of 3+ for 75%+ of the time): -4; 67% or under 4 hours: nothing", busy == 66 && notBusy == 70 && e.Morale == 70, busy + " " + notBusy + " " + e.Morale);
            e.Morale = 99; e.Streak = 5;
            GMid(s, e, 0, 0, 0, 1);
            int cap = e.Morale;
            e.Morale = 2;
            e.Streak = 0;
            GMid(s, e, 480, 300, 0, 0);
            Check("Morale stays between 0 and 100", cap == 100 && e.Morale >= 0, cap + " " + e.Morale);

            // immediate changes
            Simulation p = FreshSim(21041);
            p.State.ChaptersCompleted = 3;
            Employee lead = GHire(p, "Lea", 4, 3, 3, 4.0, "Calm", "");
            lead.TotalHours = 60;
            Employee other = GHire(p, "Oto");
            Employee other2 = GHire(p, "Ola");
            int m0 = lead.Morale;
            Check("Promoted: +20 at once", p.Promote(lead.Id, "lead") && lead.Morale == m0 + 20, lead.Morale.ToString());
            m0 = lead.Morale;
            Check("Title removed: -10 and the extra wage goes", p.RemoveTitle(lead.Id) && lead.Morale == m0 - 10 && Near(lead.Wage, 4.0, 1e-9), lead.Morale + " $" + F(lead.Wage));
            int oo = other.Morale;
            Check("A coworker let go: everyone else -5 at once (the relative has no morale)", p.LetGo(other2.Id) && other.Morale == oo - 5 && lead.Morale == m0 - 10 - 5 && p.Staff.Find("relative").Morale == 70, other.Morale.ToString());

            // speeds and charm
            Roster r = new Roster();
            Employee happy = new Employee { Id = "h", Name = "H", Morale = 85 };
            Employee okay = new Employee { Id = "o", Name = "O", Morale = 50 };
            Employee sad = new Employee { Id = "slot1", Name = "S", Morale = 39 };
            Employee fine = new Employee { Id = "f", Name = "F", Morale = 40 };
            r.People.Add(happy); r.People.Add(okay); r.People.Add(sad); r.People.Add(fine);
            r.UpdateFactors(12, 12);
            Check("Happy (80+): 5% faster; Okay (40-79): no change; Unhappy (under 40): 10% slower",
                Near(happy.ServeMult, 0.95, 1e-9) && Near(happy.CookMult, 0.95, 1e-9) && okay.ServeMult == 1.0 && Near(sad.ServeMult, 1.10, 1e-9) && fine.ServeMult == 1.0, F(happy.ServeMult) + " " + F(sad.ServeMult));
            Employee relHappy = new Employee { Morale = 100 };
            r.People.Add(relHappy);
            r.UpdateFactors(12, 12);
            Check("The relative is never sped up or slowed by morale", relHappy.ServeMult == 1.0, "");
            double rawHappy = Rating.Raw(5, 4, 1, new Employee { Id = "x", Name = "X", Morale = 85, Charm = 3, Quirk = "" }, false, false, new Rng(7));
            double rawOkay = Rating.Raw(5, 4, 1, new Employee { Id = "x", Name = "X", Morale = 60, Charm = 3, Quirk = "" }, false, false, new Rng(7));
            Check("A happy server counts as Charm +0.5 for the guest's rating", Near(rawHappy - rawOkay, 0.5 * Balance.Rating.CharmWeight, 1e-9), F(rawHappy - rawOkay));

            // notice and leaving
            Simulation q = FreshSim(21042);
            List<string> notes = new List<string>();
            q.Events.Notice += delegate (string t) { notes.Add(t); };
            Employee jo = GHire(q, "Jo");
            Employee pal = GHire(q, "Pal");
            q.State.Staff.Schedule.ClearAll();
            jo.Morale = 19;
            GMid(q, jo, 0, 0, 0, 0);
            Check("Morale 20 at midnight: no notice (19 settles to 20)", jo.Morale == 20 && jo.NoticeDays == 0, jo.Morale.ToString());
            jo.Morale = 15;
            GMid(q, jo, 0, 0, 0, 0);
            Check("Under 20 at midnight: they hand in their notice: 'Jo has handed in their notice and leaves in 2 days.'", jo.NoticeDays == 2 && Has(notes, "Jo has handed in their notice and leaves in 2 days."), jo.Morale + " " + jo.NoticeDays);
            GMid(q, jo, 0, 0, 0, 0);
            bool stays = q.State.Staff.Find(jo.Id) != null && jo.NoticeDays == 1;
            int palMorale = pal.Morale;
            GMid(q, jo, 0, 0, 0, 0);
            Check("They work 2 more days and leave at the second midnight; coworkers are not upset", stays && q.State.Staff.Find(jo.Id) == null && pal.Morale == palMorale && Has(notes, "Jo has left the stand."), "");
        }

        // ------------------------------------------------------------------ stress and burnout

        private static void CheckGrowthStress()
        {
            Simulation s = FreshSim(21050);
            Employee e = GHire(s, "Sid");
            s.State.Staff.Schedule.ClearAll();
            e.Streak = 5; e.Stress = 0;
            GMid(s, e, 480, 0, 0, 0);
            Check("More than 5 days in a row (the 6th worked day): +12 stress", e.Streak == 6 && Near(e.Stress, 12, 1e-9), F(e.Stress));
            Employee f = GHire(s, "Fin");
            f.Streak = 0; f.Stress = 0;
            f.Hours7.Clear();
            for (int i = 0; i < 6; i++) f.Hours7.Add(8);
            GMid(s, f, 480, 0, 0, 0);
            Check("Hours over 40 in the last 7 days: +0.5 per hour (56 hours = +8)", Near(f.Stress, 8.0, 1e-9) && f.Hours7.Count == 7, F(f.Stress));
            f.Stress = 50; f.Streak = 3;
            GMid(s, f, 0, 0, 0, 1);
            double afterRest = f.Stress;
            f.Stress = 20;
            GMid(s, f, 0, 0, 0, 1);
            Check("A rest day: -35 (never below 0)", Near(afterRest, 15, 1e-9) && f.Stress == 0, F(afterRest));
            Employee b = new Employee { Id = "band" };
            string bands = "";
            double[] v = { 0, 39.9, 40, 69.9, 70, 99.9, 100 };
            for (int i = 0; i < v.Length; i++) { b.Stress = v[i]; bands += GrowthRules.BandName(GrowthRules.BandOf(b)) + ","; }
            Check("Bands: 0-39 Fresh, 40-69 Strained, 70-99 Stressed, 100 Burned out", bands == "Fresh,Fresh,Strained,Strained,Stressed,Stressed,Burned out,", bands);

            // burned out
            Simulation bo = FreshSim(21051);
            Employee g = GHire(bo, "Gil");
            bo.State.Staff.Schedule.ClearAll();
            g.Stress = 95; g.Streak = 6;
            GMid(bo, g, 480, 0, 0, 0);
            Check("Reaching 100: burned out, 2 forced rest days start tomorrow (and the day report says so)", g.Stress >= 100 - 1e-9 && g.ForcedRest == 2 && Has(bo.Stats.StaffLines, "Gil is burned out"), F(g.Stress));
            Check("Becoming burned out: -15 morale once (70 - 3 full day - 3 stressed day - 15 = 49)", g.Morale == 49, g.Morale.ToString());
            Simulation sd = FreshSim(21052);
            Employee sg = GHire(sd, "Sam");
            sd.State.Staff.Schedule.ClearAll();
            sg.Morale = 70; sg.Stress = 69; sg.Streak = 0; sg.Hours7.Clear();
            GMid(sd, sg, 240, 0, 0, 0);
            Check("A day worked below Stressed (stress 69): no stressed-day loss", sg.Morale == 70, sg.Morale.ToString());
            sg.Morale = 70; sg.Stress = 70; sg.Streak = 0; sg.Hours7.Clear();
            GMid(sd, sg, 240, 0, 0, 0);
            Check("A day worked while Stressed (70+): -3 morale at midnight", sg.Morale == 67, sg.Morale.ToString());
            sg.Morale = 70; sg.Stress = 80; sg.Streak = 0; sg.Hours7.Clear();
            GMid(sd, sg, 0, 0, 0, 1);
            Check("...a rest day while Stressed has no stressed-day loss (+4 only)", sg.Morale == 74, sg.Morale.ToString());
            bo.GrowthMorning();
            bool rest1 = g.RestToday == 3;
            GMid(bo, g, 0, 0, 0, g.RestToday);
            bool still100 = g.Stress >= 100 - 1e-9 && g.ForcedRest == 1;
            bo.GrowthMorning();
            bool rest2 = g.RestToday == 3;
            GMid(bo, g, 0, 0, 0, g.RestToday);
            bo.GrowthMorning();
            Check("Two forced rest days (no stress relief during them), then stress is set to 40 and they work again", rest1 && still100 && rest2 && Near(g.Stress, 40, 1e-9) && g.ForcedRest == 0 && !g.Resting, F(g.Stress));
            Roster r = new Roster();
            Employee slow = new Employee { Id = "b", Name = "B", Morale = 60, Stress = 100 };
            r.People.Add(slow);
            r.UpdateFactors(12, 12);
            Check("A burned-out person is 25% slower (x1.25)", Near(slow.ServeMult, 1.25, 1e-9) && Near(slow.CookMult, 1.25, 1e-9), F(slow.ServeMult));
            int wrong = 0, n = 20000;
            Employee burned = new Employee { Id = "w", Name = "W", Stress = 100 };
            for (int i = 0; i < n; i++) if (bo.RollWrongOrder(burned, burned)) wrong++;
            int wrongFresh = 0;
            Employee fresh = new Employee { Id = "w2", Name = "W2", Stress = 10 };
            for (int i = 0; i < 2000; i++) if (bo.RollWrongOrder(fresh, fresh)) wrongFresh++;
            double wf = wrong / (double)n;
            Check("A burned-out person gets about 5% of orders wrong (" + F(wf * 100) + "%), a fresh one never", wf > 0.04 && wf < 0.06 && wrongFresh == 0, wrong + " of " + n);
            uint before = bo.State.Rng.State;
            bo.RollWrongOrder(fresh, fresh);
            Check("No dice are rolled unless someone is burned out (old games play the same)", bo.State.Rng.State == before, "");

            // wrong order lowers the rating and shows in the comment
            Simulation rs = FreshSim(21052);
            Employee srv = GHire(rs, "Rob", 3, 3, 1, 4.0, "Calm", "");
            Guest ok = new Guest { SeatIndex = -1, Order = new Order { Dog = true }, Server = srv, Quality = 3.4, Waited = 8 };
            rs.State.Rng.State = 4242;
            rs.Ai.Rate(ok);
            Guest bad = new Guest { SeatIndex = -1, Order = new Order { Dog = true }, Server = srv, Quality = 3.4, Waited = 8, WrongOrder = true };
            rs.State.Rng.State = 4242;
            rs.Ai.Rate(bad);
            Check("A wrong order: rating -1 and the comment 'They got my order wrong.'", bad.RatingGiven == ok.RatingGiven - 1 && rs.Stats.Comments[rs.Stats.Comments.Count - 1].Text.Contains("They got my order wrong."), ok.RatingGiven + " vs " + bad.RatingGiven);
        }

        // ------------------------------------------------------------------ promotions

        private static void CheckGrowthPromotions()
        {
            Simulation sim = FreshSim(21060);
            Employee a = GHire(sim, "Ann", 5, 4, 4, 4.0, "Calm", "");
            Employee b = GHire(sim, "Ben", 5, 2, 2, 4.0, "Calm", "");
            a.TotalHours = 200; b.TotalHours = 10;
            Check("Before Chapter 3 the Promote buttons say 'Unlocks with Chapter 3'", sim.PromoteBlockReason(a.Id, "lead") == "Unlocks with Chapter 3" && sim.PromoteBlockReason(a.Id, "head") == "Unlocks with Chapter 3" && !sim.Promote(a.Id, "lead"), "");
            sim.State.ChaptersCompleted = 3;
            Check("Shift lead needs 60 hours worked (Ben has 10) and any skill 4+", sim.PromoteBlockReason(b.Id, "lead") != null && sim.PromoteBlockReason(b.Id, "lead").Contains("60 hours"), sim.PromoteBlockReason(b.Id, "lead"));
            Employee low = GHire(sim, "Low", 3, 3, 3, 4.0, "Calm", "");
            low.TotalHours = 100;
            Check("...a person whose best skill is 3 cannot be a shift lead", sim.PromoteBlockReason(low.Id, "lead") != null && sim.PromoteBlockReason(low.Id, "lead").Contains("skill of 4"), "");
            Check("Head cook needs Cook 5 (Ann has it, Low does not)", sim.PromoteBlockReason(a.Id, "head") == null && sim.PromoteBlockReason(low.Id, "head") == "Needs Cook 5.", "");
            Check("Manager: 'Needs a restaurant' for everyone for now", sim.PromoteBlockReason(a.Id, "manager") == "Needs a restaurant" && !sim.Promote(a.Id, "manager"), "");
            double w0 = a.Wage;
            Check("Promote Ann to Head cook: wage +$2.50, title set", sim.Promote(a.Id, "head") && a.Title == "head" && Near(a.Wage, w0 + 2.5, 1e-9), F(a.Wage));
            Check("Only one head cook per stand; one title per person", sim.PromoteBlockReason(b.Id, "head").Contains("already the head cook") && sim.PromoteBlockReason(a.Id, "lead") != null && sim.PromoteBlockReason(a.Id, "lead").StartsWith("Already"), "");
            b.TotalHours = 100; b.Service = 4;
            double wb = b.Wage;
            Check("Shift lead with a skill of 4 and 60+ hours: wage +$1.50", sim.Promote(b.Id, "lead") && Near(b.Wage, wb + 1.5, 1e-9), "");
            Check("Remove title takes the extra wage away", sim.RemoveTitle(a.Id) && a.Title == "" && Near(a.Wage, w0, 1e-9) && sim.PromoteBlockReason(a.Id, "lead") == null, "");

            // head cook: quality +0.3 on the grill or fryer only while on duty
            Simulation q = FreshSim(21061);
            q.State.ChaptersCompleted = 3;
            Employee hc = GHire(q, "Hec", 5, 3, 3, 4.0, "Calm", "");
            q.SetShift(Stations.Counter, 10, hc.Id);
            q.Promote(hc.Id, "head");
            q.Clock.Minute = 10 * 60 + 5;
            double atCounter = q.HeadCookBonus();
            q.ClearShift(Stations.Counter, 10);
            q.SetShift(Stations.Grill, 10, hc.Id);
            double atGrill = q.HeadCookBonus();
            hc.RestToday = 1; q.Staff.MarkTodayDirty();
            double resting = q.HeadCookBonus();
            Check("Head cook: +0.3 quality only while on duty at the grill (not at the counter, not resting)", atCounter == 0 && Near(atGrill, 0.3, 1e-9) && resting == 0, F(atGrill));

            List<double> plain = new List<double>(), boosted = new List<double>();
            for (int pass = 0; pass < 2; pass++)
            {
                Simulation x = FreshSim(21062);
                x.State.ChaptersCompleted = 3;
                Employee h = GHire(x, "Hec", 5, 3, 3, 4.0, "Calm", "");
                for (int hr = 9; hr < 17; hr++) x.SetShift(Stations.Grill, hr, h.Id);
                if (pass == 1) h.Title = "head";
                List<double> into = pass == 0 ? plain : boosted;
                x.Events.Served += delegate (Guest g, double bill) { into.Add(g.Quality); };
                RunDay(x, null);
            }
            bool allUp = plain.Count >= 5 && plain.Count == boosted.Count;
            for (int i = 0; allUp && i < plain.Count; i++) if (!Near(boosted[i], Math.Min(5.0, plain[i] + 0.3), 1e-9)) allUp = false;
            Check("In a real day every order cooked while the head cook is on the grill is +0.3 (max 5): " + plain.Count + " orders", allUp, "");

            // shift lead speed
            Roster r = new Roster();
            Employee lead = new Employee { Id = "l", Name = "L", Title = "lead" };
            Employee mate = new Employee { Id = "m", Name = "M" };
            Employee off = new Employee { Id = "o", Name = "O" };
            r.People.Add(lead); r.People.Add(mate); r.People.Add(off);
            r.Schedule.Put(Stations.Grill, 12, "l"); r.Schedule.Put(Stations.Counter, 12, "m");
            r.UpdateFactors(12, 12, false);
            Check("A shift lead on duty: everyone else on duty is 5% faster (the lead and people off duty are not)", Near(mate.ServeMult, 0.95, 1e-9) && lead.ServeMult == 1.0 && off.ServeMult == 1.0, F(mate.ServeMult));

            // late moment
            Simulation lm = FreshSim(21063);
            lm.State.ChaptersCompleted = 3;
            lm.State.Staff.Schedule.ClearAll();
            Employee tl = GHire(lm, "Theo", 4, 4, 3, 4.0, "Calm", "");
            Employee late = GHire(lm, "Lee");
            for (int h = 9; h < 17; h++) lm.SetShift(Stations.Grill, h, tl.Id);
            for (int h = 14; h < 17; h++) lm.SetShift(Stations.Counter, h, late.Id);
            List<string> notes = new List<string>();
            lm.Events.Notice += delegate (string t) { notes.Add(t); };
            lm.Clock.Minute = 13 * 60 + 30;
            bool shown = lm.OfferMoment(MomentIds.StaffLate);
            Check("Without a shift lead the 'running late' moment pauses the game", shown && lm.PendingMoment != null && lm.PendingMoment.Id == MomentIds.StaffLate, "");
            lm.ChooseMoment(0);
            Check("...and the late person is 30 minutes late", Near(late.LateUntil, 14 * 60 + 30, 1e-9), F(late.LateUntil));
            late.LateUntil = 0; late.HappyToday = false;
            tl.Title = "lead";
            bool handled = lm.OfferMoment(MomentIds.StaffLate);
            Check("With a shift lead on duty it does not pause: the late person is only 15 minutes late and a notice says so",
                handled && lm.PendingMoment == null && Near(late.LateUntil, 14 * 60 + 15, 1e-9) && Has(notes, "Theo (shift lead) sorted out a late start."), F(late.LateUntil));
        }

        // ------------------------------------------------------------------ day report

        private static void CheckGrowthReport()
        {
            Simulation sim = FreshSim(21070);
            sim.State.Staff.Schedule.ClearAll();
            Employee kai = GHire(sim, "Kai", 2, 3, 3, 4.0, "Calm", "");
            for (int h = 9; h < 17; h++) sim.SetShift(Stations.Grill, h, kai.Id);
            kai.XpCook = 39.9;
            kai.Streak = 4;
            RunDay(sim, null);
            DayReport rep = sim.LastReport;
            Check("Day report staff lines: level-up, raise asked, rests tomorrow with the reason",
                Has(rep.StaffLines, "Kai got better at cooking (Cook 3).") && Has(rep.StaffLines, "Kai asks for a raise of $0.50/h.") && Has(rep.StaffLines, "Kai rests tomorrow (due a day off)."), string.Join(" | ", rep.StaffLines.ToArray()));
            Check("The Day summary line: 'Team: 1 level-up, 1 raise asked, Kai resting tomorrow.'", rep.TeamLine == "Team: 1 level-up, 1 raise asked, Kai resting tomorrow.", rep.TeamLine);
            Simulation plain = FreshSim(21071);
            RunDay(plain, null);
            Check("A game with only the relative has no staff lines and no team line", plain.LastReport.StaffLines.Count == 0 && plain.LastReport.TeamLine == "", plain.LastReport.TeamLine);
            sim.StartNextDay();
            Check("Next morning Kai (5 days in a row after tonight) rests and a sick or rest day is reported", kai.Streak == 5 && kai.Resting, kai.Streak + " " + kai.RestToday);
            Simulation sk = FreshSim(21072);
            Employee tom = GHire(sk, "Tom");
            tom.RestToday = 2;
            RunDay(sk, null);
            sk.StartNextDay();
            // a loaded morning lists today's sick people in the day lines
            SaveState snap = sk.MorningSnapshot;
            for (int i = 0; i < snap.Staff.Count; i++) if (snap.Staff[i].Id == tom.Id) snap.Staff[i].RestToday = 2;
            Simulation loaded = Simulation.FromSave(snap);
            Check("A saved morning keeps who is sick today, so the loaded day lists it", Has(loaded.Stats.StaffLines, "Tom called in sick today.") && loaded.Staff.Find(tom.Id).Resting && loaded.Staff.Today.HoursOf(tom.Id) == 0, "");
        }

        // ------------------------------------------------------------------ saves

        private static void CheckGrowthSaves()
        {
            Func<string> fixedTime = delegate { return "2026-12-08T10:00:00Z"; };
            Simulation sim = FreshSim(21080);
            RunDay(sim, null);
            Employee e = GHire(sim, "Ivy", 3, 4, 2, 4.5, "Ambitious", "");
            e.XpCook = 12.5; e.XpService = 3; e.XpCharm = 1.5; e.Morale = 83; e.Stress = 42; e.Streak = 3;
            e.Hours7.Add(8); e.Hours7.Add(0); e.Hours7.Add(7.5);
            e.TotalHours = 91; e.Title = "lead"; e.RestSetting = "after6"; e.OffTomorrow = true; e.ForcedRest = 1; e.NoticeDays = 1; e.RaiseAsk = 1.0; e.RaiseDays = 2;
            sim.StartNextDay();
            MemorySaveStore mem = new MemorySaveStore();
            SaveService svc = new SaveService(mem, fixedTime);
            svc.Save("slot1", sim);
            string json1 = mem.Read("slot1");
            Simulation back = svc.Load("slot1");
            SaveService svc2 = new SaveService(new MemorySaveStore(), fixedTime);
            svc2.Save("slot1", back);
            string json2 = ((MemorySaveStore)GetStore(svc2)).Read("slot1");
            Check("Growth save: save -> load -> save gives identical JSON and writes growthV 1", json1 == json2 && (json1.Contains("\"growthV\": 1") || json1.Contains("\"growthV\":1")), "");
            Employee g = back.Staff.Find(e.Id);
            Check("Everything round-trips: XP, morale, stress, streak, hours, title, rest, switch, rest days, notice, raise",
                g != null && Near(g.XpCook, 12.5, 1e-9) && Near(g.XpService, 3, 1e-9) && Near(g.XpCharm, 1.5, 1e-9) && g.Morale == 83 && Near(g.Stress, 42, 1e-9)
                && g.Streak == 3 && g.Hours7.Count == 3 && Near(g.Hours7[2], 7.5, 1e-9) && Near(g.TotalHours, 91, 1e-9) && g.Title == "lead" && g.RestSetting == "after6"
                && g.ForcedRest == 1 && g.NoticeDays == 1 && Near(g.RaiseAsk, 1.0, 1e-9) && g.RaiseDays == 2, "");

            SaveService p = new SaveService(new MemorySaveStore(), fixedTime);
            string old = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":5,\"cash\":80,\"staff\":[{\"id\":\"relative\",\"name\":\"Your relative\",\"cook\":2,\"service\":2,\"charm\":4,\"quirk\":\"family\"},"
                + "{\"id\":\"emp3\",\"name\":\"Old Ollie\",\"personality\":\"Calm\",\"cook\":3,\"service\":3,\"charm\":3,\"quirk\":\"\",\"wage\":5.0}]}}";
            Simulation o = Simulation.FromSave(p.FromJson(old).State);
            Employee ol = o.Staff.Find("emp3");
            Check("Old save (no growthV): XP 0, morale 70, stress 0, streak 0, no title, rest after 5 days",
                ol != null && ol.XpCook == 0 && ol.XpService == 0 && ol.Morale == 70 && ol.Stress == 0 && ol.Streak == 0 && ol.Title == "" && ol.RestSetting == "after5" && ol.RaiseAsk == 0 && !ol.Resting, "");

            string silly = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":5,\"staff\":[{\"id\":\"relative\",\"name\":\"R\",\"cook\":2,\"service\":2,\"charm\":4,\"quirk\":\"family\",\"growthV\":1,\"morale\":5,\"title\":\"lead\",\"stress\":88},"
                + "{\"id\":\"emp3\",\"name\":\"Silly\",\"cook\":3,\"service\":3,\"charm\":3,\"wage\":4,\"growthV\":1,\"morale\":500,\"stress\":-9,\"xpCook\":9999,\"xpService\":-4,\"streak\":-2,\"hours7\":[1,2,3,4,5,6,7,8,9,99],"
                + "\"totalHours\":-5,\"title\":\"king\",\"rest\":\"weekends\",\"forcedRest\":9,\"noticeDays\":9,\"raiseAsk\":99,\"raiseDays\":50,\"restToday\":9}]}}";
            Simulation s = Simulation.FromSave(p.FromJson(silly).State);
            Employee sl = s.Staff.Find("emp3");
            Employee rl = s.Staff.Find("relative");
            Check("Silly values are fixed: morale and stress 0-100, XP 0 to the level's need (Cook 3 = 80), unknown title and rest dropped, lists and days capped",
                sl.Morale == 100 && sl.Stress == 0 && Near(sl.XpCook, 80, 1e-9) && sl.XpService == 0 && sl.Streak == 0 && sl.Hours7.Count == 7 && sl.Hours7[6] == 24 && sl.TotalHours == 0
                && sl.Title == "" && sl.RestSetting == "after5" && sl.ForcedRest == 2 && sl.NoticeDays == 2 && sl.RaiseAsk == 10 && sl.RaiseDays == 3 && sl.RestToday == 0, sl.Morale + " " + F(sl.XpCook) + " " + sl.Hours7.Count);
            Check("...and the relative never keeps a morale, stress or title from a save", rl.Morale == 70 && rl.Stress == 0 && rl.Title == "", "");
        }

        // ------------------------------------------------------------------ the 28-day bot

        private static void CheckGrowthBot()
        {
            bool burned = false, nan = false, over = false, lowMorale = false;
            double moraleSum = 0; int moraleN = 0; int restDays = 0, levelUps = 0;
            for (uint seed = 1; seed <= 2; seed++)
            {
                Simulation sim = Simulation.NewGame(seed * 4409 + 3);
                BotState bot = new BotState();
                Employee a = GHire(sim, "Ann", 3, 3, 3, 4.0, "Calm", "");
                Employee b = GHire(sim, "Bob", 3, 3, 3, 4.0, "Calm", "");
                Employee c = GHire(sim, "Cam", 3, 3, 3, 4.0, "Calm", "");
                sim.State.Staff.Schedule.ClearAll();
                for (int h = 9; h < 17; h++) { sim.SetShift(Stations.Grill, h, a.Id); sim.SetShift(Stations.Counter, h, b.Id); }
                for (int d = 1; d <= 28; d++)
                {
                    BotBuy(sim);
                    RunDay(sim, BotBuy);
                    DayReport r = sim.LastReport;
                    levelUps += sim.Stats.LevelUps;
                    if (double.IsNaN(r.CloseCash)) nan = true;
                    List<Employee> team = sim.Staff.People;
                    for (int i = 0; i < team.Count; i++)
                    {
                        if (team[i].IsRelative) continue;
                        if (team[i].Stress >= 100 || team[i].ForcedRest > 0) burned = true;
                        if (team[i].Resting) restDays++;
                    }
                    moraleSum += (a.Morale + b.Morale) / 2.0; moraleN++;
                    if (sim.IsGameOver) { over = true; break; }
                    BotRestock(sim, bot);
                    if (!sim.StartNextDay()) { sim.ClearOrder(); sim.StartNextDay(); }
                    // the bot answers raise requests with yes
                    for (int i = 0; i < sim.Staff.People.Count; i++) if (sim.Staff.People[i].RaiseAsk > 0) sim.AcceptRaise(sim.Staff.People[i].Id);
                }
                if (a.Morale < 40) lowMorale = true;
            }
            double avg = moraleSum / Math.Max(1, moraleN);
            Console.WriteLine("Growth bot: 2 x 28 days, average morale " + F(avg) + ", rest days taken " + restDays + ", level-ups " + levelUps);
            Check("28-day bot with the default rest and 8-hour shifts: nobody ever burns out, average morale stays 50+ (" + F(avg) + "), rest days really happen",
                !burned && !nan && !over && avg >= 50 && restDays >= 8, "avg " + F(avg) + ", rests " + restDays + (lowMorale ? ", someone ended under 40" : ""));
        }
    }
}
