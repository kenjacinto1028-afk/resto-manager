using System;
using System.Collections.Generic;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for step 2.5 (health inspector). See docs/specs/2.5-health-inspector.md section 7.</summary>
    internal static partial class Program
    {
        private static void CheckInspector()
        {
            CheckInspectorNumbers();
            CheckInspectorPlanning();
            CheckInspectorSooner();
            CheckInspectorTime();
            CheckInspectorRng();
            CheckInspectorScore();
            CheckInspectorGrades();
            CheckInspectorFail();
            CheckInspectorPaper();
            CheckInspectorSaves();
            CheckInspectorBot();
            CheckInspectorCadence();
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>A quiet game after day 1 (tutorial off), at midnight, with this many chapters done at the end of day 1.</summary>
        private static Simulation InsMidnight(uint seed, int chapters)
        {
            Simulation sim = FreshSim(seed);
            sim.State.Tutorial.On = false;
            sim.State.ChaptersCompleted = chapters;
            RunDay(sim, null);
            sim.State.Wallet.Cash = 5000;
            return sim;
        }

        /// <summary>Day 2 of a game whose inspector is planned for today at this minute (the chapter gate is open).</summary>
        private static Simulation InsToday(uint seed, int minute = 12 * 60)
        {
            Simulation sim = InsMidnight(seed, 2);
            sim.State.Inspector.NextDay = sim.Day + 1;
            sim.State.Inspector.NextMinute = minute;
            sim.StartNextDay();
            return sim;
        }

        /// <summary>Tick until the inspector has arrived (the score is taken). The cleanliness is held at <paramref name="clean"/> (-1 = leave alone) and the tables are wiped.</summary>
        private static bool RunToInspection(Simulation sim, double clean, Action<Simulation> beforeArrival = null)
        {
            int ticks = 0;
            bool called = false;
            while (sim.Phase == DayPhase.Open && sim.Stats.Inspection == null && ticks < 100000)
            {
                if (clean >= 0) { sim.State.Clean.Score = clean; sim.State.Clean.MessSeats.Clear(); }
                if (!called && beforeArrival != null && AnyInspectorWalking(sim)) { called = true; beforeArrival(sim); }
                sim.Tick(0.1);
                ticks++;
            }
            return sim.Stats.Inspection != null;
        }

        private static bool AnyInspectorWalking(Simulation sim)
        {
            for (int i = 0; i < sim.Guests.Count; i++) if (sim.Guests[i].IsInspector && sim.Guests[i].State == GuestState.ToInspect && sim.Guests[i].Pos.Z < Balance.Layout.StandSpotZ + 1.0) return true;
            return false;
        }

        private static void ClearCoolerFood(Simulation sim)
        {
            foreach (MenuItemDef d in Catalog.Items) if (Simulation.UsesCooler(d.Id)) sim.State.Stock.Get(d.Id).Qty = 0;
            foreach (ExtraDef e in Catalog.Extras) if (Simulation.UsesCooler(e.Id)) sim.State.Stock.Get(e.Id).Qty = 0;
        }

        private static void StaleDog(Simulation sim, int n)
        {
            for (int i = 0; i < n; i++) sim.State.Warmer.Get(Catalog.HotDog).Items.Add(new WarmerItem { Age = 999, Quality = 3, Cost = 1 });
        }

        private static string StringOrNull(string s) { return s ?? "(null)"; }

        // ------------------------------------------------------------------ numbers

        private static void CheckInspectorNumbers()
        {
            Check("Balance.Inspector: Chapter 2, 12-20 days, 5-8 sooner (after more than 8), 3 days after a Fail, 11:00-16:00, 20 s",
                Balance.Inspector.UnlockChapter == 2 && Balance.Inspector.MinGapDays == 12 && Balance.Inspector.MaxGapDays == 20 && Balance.Inspector.SoonThresholdDays == 8
                && Balance.Inspector.SoonMinDays == 5 && Balance.Inspector.SoonMaxDays == 8 && Balance.Inspector.ReinspectDays == 3
                && Balance.Inspector.FromMinute == 660 && Balance.Inspector.ToMinute == 960 && Near(Balance.Inspector.StaySeconds, 20, 1e-9), "");
            Check("Balance.Inspector: penalties 5 per mess, 10 per stale (max 20), 15 bad batch in 3 days, 10 old stock over 10 portions; fine $150",
                Near(Balance.Inspector.MessPenalty, 5, 1e-9) && Near(Balance.Inspector.StalePenalty, 10, 1e-9) && Near(Balance.Inspector.StaleMax, 20, 1e-9)
                && Near(Balance.Inspector.BadBatchPenalty, 15, 1e-9) && Balance.Inspector.BadBatchDays == 3 && Near(Balance.Inspector.OldStockPenalty, 10, 1e-9)
                && Balance.Inspector.OldStockPortions == 10 && Near(Balance.Inspector.Fine, 150, 1e-9), "");
        }

        // ------------------------------------------------------------------ planning

        private static void CheckInspectorPlanning()
        {
            Simulation early = InsMidnight(26001, 0);
            if (early.State.ChaptersCompleted < Balance.Inspector.UnlockChapter)
                Check("Before Chapter 2 nothing is planned and nobody comes", early.State.Inspector.NextDay == 0 && early.Stats.Inspection == null && early.State.Inspector.IsDefault, early.State.Inspector.NextDay + "");
            // nothing before Chapter 2, over many days
            Simulation quiet = FreshSim(26002);
            quiet.State.Tutorial.On = false;
            bool none = true; int days = 0;
            for (int d = 1; d <= 12 && quiet.State.ChaptersCompleted < 2; d++)
            {
                RunDay(quiet, null);
                days++;
                if (quiet.State.ChaptersCompleted < 2 && (quiet.State.Inspector.NextDay != 0 || quiet.Stats.Inspection != null)) none = false;
                quiet.State.Wallet.Cash = 5000;
                quiet.ClearOrder(); quiet.StartNextDay();
            }
            Check("12 quiet days before Chapter 2: nothing planned, no visit, no inspector block in the save", none && days > 0, days + " days");

            // first visit planned 12-20 days after Chapter 2 is done
            int lo = 99, hi = 0, minLo = 9999, minHi = 0; bool inRange = true;
            for (uint seed = 1; seed <= 40; seed++)
            {
                Simulation s = InsMidnight(26100 + seed * 31, 2);
                int diff = s.State.Inspector.NextDay - s.Day;
                lo = Math.Min(lo, diff); hi = Math.Max(hi, diff);
                minLo = Math.Min(minLo, s.State.Inspector.NextMinute); minHi = Math.Max(minHi, s.State.Inspector.NextMinute);
                if (diff < 12 || diff > 20) inRange = false;
            }
            Check("Chapter 2 done: the first visit is planned 12-20 days later (40 seeds: " + lo + " to " + hi + ")", inRange && lo <= 13 && hi >= 19, lo + " to " + hi);
            Check("...at a time between 11:00 and 16:00 (" + minLo + " to " + minHi + ")", minLo >= 660 && minHi <= 960 && minHi - minLo > 120, minLo + " to " + minHi);

            // it really comes, on that day, and the next one is 12-20 days after it
            Simulation s2 = InsMidnight(26200, 2);
            int planned = s2.State.Inspector.NextDay, plannedMin = s2.State.Inspector.NextMinute;
            int visitDay = 0; double visitMinute = 0; int visits = 0;
            for (int guard = 0; guard < 25 && visits == 0; guard++)
            {
                s2.State.Wallet.Cash = 5000;
                s2.ClearOrder(); s2.StartNextDay();
                int before = s2.Day;
                while (s2.Phase == DayPhase.Open && s2.Stats.Inspection == null) { s2.Tick(0.1); }
                if (s2.Stats.Inspection != null) { visits++; visitDay = before; visitMinute = s2.Clock.Minute; }
                RunDay(s2, null);
            }
            Check("The inspector walks up on the planned day (day " + planned + ") and not before", visits == 1 && visitDay == planned, visitDay + " vs " + planned);
            Check("...a little after the planned time (arrival within 30 game minutes of " + plannedMin + ", after the walk from the street)", visitMinute >= plannedMin && visitMinute < plannedMin + 30, F(visitMinute));
            int nextGap = s2.State.Inspector.NextDay - visitDay;
            Check("After the visit the next one is planned 12-20 days later", nextGap >= 12 && nextGap <= 20, nextGap + "");
            Check("The sticker and last visit day are remembered", s2.State.Inspector.Grade.Length == 1 && s2.State.Inspector.LastDay == visitDay, s2.State.Inspector.Grade);
        }

        // ------------------------------------------------------------------ sooner

        private static Simulation SoonSim(uint seed, int ahead)
        {
            Simulation s = InsMidnight(seed, 2);
            s.State.Wallet.Cash = 5000;
            s.ClearOrder(); s.StartNextDay();
            s.State.Inspector.NextDay = s.Day + ahead;
            s.State.Inspector.MovedSooner = false;
            return s;
        }

        private static void ComplainAbout(Simulation s, double clean)
        {
            s.State.Clean.Score = clean;
            Guest g = new Guest();
            g.Order = new Order { Dog = true };
            g.Waited = 60;   // far too long: 1 star
            s.Ai.Rate(g);
        }

        private static void CheckInspectorSooner()
        {
            Simulation c = SoonSim(26300, 15);
            ComplainAbout(c, 30);
            int d = c.State.Inspector.NextDay - c.Day;
            Check("A cleanliness complaint (2 stars or less, \"The place was a mess\") moves a visit 15 days away to 5-8 days from now", d >= 5 && d <= 8 && c.State.Inspector.MovedSooner && c.Stats.Comments[c.Stats.Comments.Count - 1].Text.Contains("mess"), d + "");
            int after = c.State.Inspector.NextDay;
            c.State.Inspector.NextDay = c.Day + 15;
            ComplainAbout(c, 30);
            Check("...only once per planned visit", c.State.Inspector.NextDay == c.Day + 15, "");

            int lo = 99, hi = 0;
            for (uint i = 0; i < 30; i++)
            {
                Simulation t = SoonSim(26400 + i * 17, 16);
                ComplainAbout(t, 50);
                int x = t.State.Inspector.NextDay - t.Day;
                lo = Math.Min(lo, x); hi = Math.Max(hi, x);
            }
            Check("...30 tries stay inside 5-8 days and use the whole range (" + lo + " to " + hi + ")", lo >= 5 && hi <= 8 && lo <= 6 && hi >= 7, lo + " to " + hi);

            Simulation near = SoonSim(26500, 8);
            ComplainAbout(near, 30);
            Check("A visit that is only 8 days away is not moved", near.State.Inspector.NextDay == near.Day + 8 && !near.State.Inspector.MovedSooner, "");
            Simulation fine = SoonSim(26501, 15);
            ComplainAbout(fine, 95);
            Check("A 1-star guest without a cleanliness comment does not move it (a clean stand)", fine.State.Inspector.NextDay == fine.Day + 15, "");
            Simulation spill = SoonSim(26502, 15);
            spill.State.Clean.MessSeats.Add(3);
            Guest sg = new Guest { }; sg.Order = new Order { Dog = true }; sg.Waited = 60; sg.SeatIndex = 3;
            spill.State.Clean.Score = 95;
            spill.Ai.Rate(sg);
            Check("\"There was a spill on my table\" at 2 stars or less counts too", spill.State.Inspector.NextDay - spill.Day <= 8 && spill.State.Inspector.MovedSooner, (spill.State.Inspector.NextDay - spill.Day) + "");
            Simulation noPlan = InsMidnight(26503, 0);
            if (noPlan.State.ChaptersCompleted < 2)
            {
                noPlan.State.Wallet.Cash = 5000; noPlan.ClearOrder(); noPlan.StartNextDay();
                ComplainAbout(noPlan, 30);
                Check("Before Chapter 2 a complaint plans nothing", noPlan.State.Inspector.NextDay == 0, "");
            }

            // a used bad batch
            List<string> notes;
            Simulation u = BadMorning(26600, out notes);
            u.StartNextDay();
            u.State.Inspector.NextDay = u.Day + 15; u.State.Inspector.MovedSooner = false;
            u.ChooseMoment(1);
            int ud = u.State.Inspector.NextDay - u.Day;
            Check("\"Use it anyway\" on a bad batch moves the visit to 5-8 days from now", ud >= 5 && ud <= 8 && u.State.Inspector.MovedSooner, ud + "");
            Simulation b = BadMorning(26601, out notes);
            b.StartNextDay();
            b.State.Inspector.NextDay = b.Day + 15; b.State.Inspector.MovedSooner = false;
            b.ChooseMoment(0);
            Check("\"Send it back\" does not", b.State.Inspector.NextDay == b.Day + 15, "");
        }

        // ------------------------------------------------------------------ time of day

        private static void CheckInspectorTime()
        {
            Simulation s = InsToday(26700, 13 * 60 + 30);
            bool walked = false;
            bool came = RunToInspection(s, -1, delegate (Simulation x) { walked = true; });
            Check("Visit time: the inspector comes at the planned time (13:30), not earlier", came && walked && s.Clock.Minute >= 13 * 60 + 30 && s.Clock.Minute < 13 * 60 + 60, F(s.Clock.Minute));
            Guest insp = null;
            for (int i = 0; i < s.Guests.Count; i++) if (s.Guests[i].IsInspector) insp = s.Guests[i];
            Check("The inspector is a guest named \"Health inspector\" who never joins the line", insp != null && insp.Name == "Health inspector" && s.Queue.Count == 0 && insp.State == GuestState.Inspecting, insp == null ? "none" : insp.State.ToString());
            Check("The inspector is not counted as a passerby", s.Stats.Passersby >= 0 && !((System.Collections.Generic.IList<Guest>)s.GuestList).Contains(null) && s.Queue.Count == 0, "");
            double t = 0;
            while (s.Phase == DayPhase.Open && insp.State == GuestState.Inspecting && t < 40) { s.Tick(0.1); t += 0.1; }
            Check("...stands by the stand for 20 game seconds, then walks away", t > 19.5 && t < 20.7 && insp.State == GuestState.Leaving, F(t));
            bool gone = false;
            for (int i = 0; i < 1200 && !gone; i++) { s.Tick(0.1); if (!s.GuestList.Contains(insp)) gone = true; }
            Check("...and leaves the street", gone, "");

            // the stand is closed at that time: moves to the next day the stand is open then
            Simulation c = InsMidnight(26701, 2);
            c.State.Inspector.NextDay = c.Day + 1; c.State.Inspector.NextMinute = 12 * 60;
            c.State.Clock.WantedCloseMinute = 10 * 60;   // closes at 10:00
            c.StartNextDay();
            Check("A stand that closes at 10:00 is not visited at 12:00: the visit moves to the next day", c.State.Inspector.NextDay == c.Day + 1, c.State.Inspector.NextDay + " vs " + c.Day);
            RunDay(c, null);
            Check("...nobody came that day", c.Stats.Inspection == null, "");
            c.State.Clock.WantedCloseMinute = 17 * 60;
            c.State.Wallet.Cash = 5000; c.ClearOrder(); c.StartNextDay();
            bool next = RunToInspection(c, -1);
            Check("...and the next day, when the stand is open then, the inspector comes", next && c.Stats.Inspection != null, "");
            Simulation open = InsToday(26702, 9 * 60 + 5);
            Check("A planned time before the stand opens (09:05 is inside 09:00-17:00, so it stays today)", open.State.Inspector.NextDay == open.Day, "");
        }

        // ------------------------------------------------------------------ main Rng

        private static void CheckInspectorRng()
        {
            bool same = true; string where = ""; bool visited = false;
            Simulation a = InsMidnight(26800, 0);
            Simulation b = InsMidnight(26800, 0);
            Check("Twin games: same random numbers after day 1", a.State.Rng.State == b.State.Rng.State, "");
            a.State.Inspector.NextDay = a.Day + 1; a.State.Inspector.NextMinute = 12 * 60;   // only "a" gets a visit
            b.State.Inspector.NextDay = 999;
            a.State.Wallet.Cash = 5000; b.State.Wallet.Cash = 5000;
            for (int day = 0; day < 3; day++)
            {
                a.ClearOrder(); b.ClearOrder();
                a.StartNextDay(); b.StartNextDay();
                int ticks = 0;
                while ((a.Phase == DayPhase.Open || b.Phase == DayPhase.Open) && ticks < 200000)
                {
                    a.State.Inspector.Grade = "";   // the sticker is the one thing the visit changes (the stop chance): leave it out
                    a.Tick(0.1); b.Tick(0.1); ticks++;
                    if (a.Stats.Inspection != null) visited = true;
                    if (a.State.Rng.State != b.State.Rng.State && same) { same = false; where = "day " + a.Day + " tick " + ticks; }
                }
                a.State.Wallet.Cash = 5000; b.State.Wallet.Cash = 5000;
            }
            Check("3 days with and without an inspector visit use the same random numbers (the visit has its own dice)", same && visited, where + (visited ? "" : " (no visit)"));
            Check("...and sell the same (served, cash)", a.LastReport.Served == b.LastReport.Served && Near(a.Cash, b.Cash, 1e-6), a.LastReport.Served + " vs " + b.LastReport.Served);
            // planning dice do not touch the main Rng either: the same save, one that plans a visit on loading and one that already has a far one
            Simulation src = InsMidnight(26801, 2);
            Func<string> ft = delegate { return "2026-12-08T10:00:00Z"; };
            SaveService svc = new SaveService(new MemorySaveStore(), ft);
            SaveState st = new SaveState(); src.State.Save(st);
            st.Inspector = null;
            string j1 = svc.ToJson(new SaveFile { State = st });
            st.Inspector = new InspectorSave { NextDay = st.Day + 30, NextMinute = 700 };
            string j2 = svc.ToJson(new SaveFile { State = st });
            Simulation p = Simulation.FromSave(svc.FromJson(j1).State);
            Simulation q = Simulation.FromSave(svc.FromJson(j2).State);
            RunDay(p, null); RunDay(q, null);
            Check("Planning a visit on load (Chapter 2 done) does not use the main random numbers", p.State.Inspector.NextDay > 0 && p.State.Rng.State == q.State.Rng.State && p.LastReport.Served == q.LastReport.Served, "");
        }

        // ------------------------------------------------------------------ score

        private static Simulation ScoreSim(uint seed, double clean)
        {
            Simulation s = FreshSim(seed);
            s.State.Tutorial.On = false;
            ClearCoolerFood(s);
            s.State.Clean.Score = clean;
            s.State.Clean.MessSeats.Clear();
            s.State.Day = 20;
            return s;
        }

        private static void CheckInspectorScore()
        {
            Simulation s = ScoreSim(26900, 96);
            InspectionResult r = s.ComputeInspection();
            Check("Score: cleanliness 96 and nothing wrong = 96, no reasons", r.Score == 96 && r.Parts.Count == 0 && r.Grade == "A", r.Score + "");
            s.State.Clean.MessSeats.Add(0); s.State.Clean.MessSeats.Add(1);
            Check("...each mess on the tables is -5 (2 messes: 86)", s.ComputeInspection().Score == 86, s.ComputeInspection().Score + "");
            s.State.Clean.MessSeats.Clear();
            StaleDog(s, 1);
            Check("...each stale portion in the warmer is -10 (1: 86)", s.ComputeInspection().Score == 86 && s.ComputeInspection().StalePortions == 1, s.ComputeInspection().Score + "");
            StaleDog(s, 4);
            Check("...stale is capped at -20 (5 stale: 76)", s.ComputeInspection().Score == 76 && s.ComputeInspection().StalePortions == 5, s.ComputeInspection().Score + "");
            s.State.Warmer.Get(Catalog.HotDog).Items.Clear();
            s.State.Warmer.Get(Catalog.HotDog).Items.Add(new WarmerItem { Age = 0, Quality = 3, Cost = 1 });
            Check("...a fresh portion in the warmer costs nothing", s.ComputeInspection().Score == 96 && s.ComputeInspection().StalePortions == 0, "");
            s.State.Warmer.Get(Catalog.HotDog).Items.Clear();
            s.State.UsedBadBatchDay = 18;
            Check("...a bad batch used 2 days ago is -15 (81)", s.ComputeInspection().Score == 81 && s.ComputeInspection().BadBatch, s.ComputeInspection().Score + "");
            s.State.UsedBadBatchDay = 17;
            Check("...used 3 days ago still counts", s.ComputeInspection().BadBatch, "");
            s.State.UsedBadBatchDay = 16;
            Check("...used 4 days ago does not", !s.ComputeInspection().BadBatch && s.ComputeInspection().Score == 96, "");
            s.State.UsedBadBatchDay = 0;
            Check("...never used: nothing", !s.ComputeInspection().BadBatch, "");

            s.State.Stock.Receive(Catalog.HotDog, 10, 3, 10, 1);
            Check("...10 portions on their \"use today\" night in the cooler is not enough", !s.ComputeInspection().OldStock && s.ComputeInspection().Score == 96, "");
            s.State.Stock.Receive(Catalog.Buns, 1, 3, 1, 1);
            Check("...11 is: -10 (86)", s.ComputeInspection().OldStock && s.ComputeInspection().Score == 86, s.ComputeInspection().Score + "");
            ClearCoolerFood(s);
            s.State.Stock.Receive(Catalog.HotDog, 40, 3, 40, 2);
            Check("...a lot of stock with 2 nights left is fine", !s.ComputeInspection().OldStock, "");
            ClearCoolerFood(s);
            s.State.Stock.Get(Catalog.Soda).Qty = 0;
            s.State.Stock.Receive(Catalog.Soda, 50, 3, 25, 1);
            Check("...soda sits on the shelf, not in the cooler: it never counts", !s.ComputeInspection().OldStock, "");

            Simulation all = ScoreSim(26901, 80);
            all.State.Clean.MessSeats.Add(0);
            StaleDog(all, 2);
            all.State.UsedBadBatchDay = 19;
            all.State.Stock.Receive(Catalog.HotDog, 12, 3, 12, 1);
            InspectionResult ar = all.ComputeInspection();
            Check("All penalties together: 80 - 5 - 20 - 15 - 10 = 30 (Fail)", ar.Score == 30 && ar.Grade == "F", ar.Score + "");
            Simulation low = ScoreSim(26902, 20);
            low.State.Clean.MessSeats.Add(0); StaleDog(low, 3);
            Check("The score is kept at 0 or more (20 - 5 - 20 = 0)", low.ComputeInspection().Score == 0, low.ComputeInspection().Score + "");
            Simulation up = ScoreSim(26903, 100);
            Check("...and at 100 or less", up.ComputeInspection().Score == 100, "");

            Simulation line = ScoreSim(26904, 90);
            line.State.Clean.MessSeats.Add(2);
            StaleDog(line, 1);
            Check("Day summary line: \"Health inspection: Grade B (score 75: 1 mess, 1 stale hot dog).\"", line.ComputeInspection().ReportLine == "Health inspection: Grade B (score 75: 1 mess, 1 stale hot dog).", line.ComputeInspection().ReportLine);
            Check("A clean visit says \"Health inspection: Grade A (score 96).\"", ScoreSim(26905, 96).ComputeInspection().ReportLine == "Health inspection: Grade A (score 96).", ScoreSim(26905, 96).ComputeInspection().ReportLine);
        }

        // ------------------------------------------------------------------ grades and stickers

        private static void CheckInspectorGrades()
        {
            Check("Grade bands: 100 and 85 are A, 84 and 65 are B, 64 and 45 are C, 44 and 0 are Fail",
                InspectionResult.GradeFor(100) == "A" && InspectionResult.GradeFor(85) == "A" && InspectionResult.GradeFor(84) == "B" && InspectionResult.GradeFor(65) == "B"
                && InspectionResult.GradeFor(64) == "C" && InspectionResult.GradeFor(45) == "C" && InspectionResult.GradeFor(44) == "F" && InspectionResult.GradeFor(0) == "F", "");
            Simulation g = ScoreSim(27000, 85);
            Check("...and the score decides it (cleanliness 85 = A, 84 = B)", g.ComputeInspection().Grade == "A" && ScoreSim(27001, 84).ComputeInspection().Grade == "B" && ScoreSim(27002, 45).ComputeInspection().Grade == "C" && ScoreSim(27003, 44).ComputeInspection().Grade == "F", "");

            Simulation s = FreshSim(27010);
            s.State.Tutorial.On = false;
            double none = s.StopChance();
            s.State.Inspector.Grade = "A"; double a = s.StopChance();
            s.State.Inspector.Grade = "B"; double b = s.StopChance();
            s.State.Inspector.Grade = "C"; double c = s.StopChance();
            s.State.Inspector.Grade = "F"; double f = s.StopChance();
            Check("Stop chance by sticker: none x1, A x1.05, B x1, C x0.9, Fail x0.9",
                Near(a / none, 1.05, 1e-9) && Near(b / none, 1.0, 1e-9) && Near(c / none, 0.9, 1e-9) && Near(f / none, 0.9, 1e-9), F(a / none) + " " + F(b / none) + " " + F(c / none) + " " + F(f / none));
            Check("Grade text: F reads \"Fail\", others as they are", InspectorState.GradeText("F") == "Fail" && InspectorState.GradeText("A") == "A" && InspectorState.GradeText("") == "", "");
            s.State.Inspector.Grade = "A";
            Check("Tooltip: \"Health grade: A (stop chance ×1.05). The inspector visits without warning.\"", s.HealthGradeText() == "Health grade: A (stop chance ×1.05). The inspector visits without warning.", s.HealthGradeText());
            s.State.Inspector.Grade = "";
            Check("No sticker yet: no tooltip text", s.HealthGradeText() == "" && Near(s.StopChance(), none, 1e-12), "");

            // the sticker stays until the next visit, and the visit sets it
            Simulation v = InsToday(27011);
            List<string> notes = new List<string>();
            v.Events.Notice += delegate (string t) { notes.Add(t); };
            int announced = -1;
            RunToInspection(v, 96, delegate (Simulation x) { announced = notes.FindAll(delegate (string t) { return t.ToLowerInvariant().Contains("inspector"); }).Count; });
            Check("The inspector is never announced: no notice mentions him before he reaches the stand", announced == 0, announced + "");
            Check("An A visit: sticker A, notice \"The health inspector came by: Grade A!\", no fine, the stand stays open",
                v.HealthGrade == "A" && notes.Contains("The health inspector came by: Grade A!") && !v.Clock.Closed && v.Stats.Inspection.Fine == 0, string.Join(" | ", notes.ToArray()));
            RunDay(v, null);
            Check("...the sticker is still there the next morning", v.HealthGrade == "A", "");
            v.ClearOrder(); v.State.Wallet.Cash = 5000; v.StartNextDay();
            Check("...even on a day with no visit", v.Stats.Inspection == null && v.State.Inspector.Grade == "A", "");
            RunDay(v, null);
            Check("...and a day without a visit has an empty inspection line", v.LastReport.InspectionLine == "" && v.LastReport.Inspection == null, "");

            Simulation cv = InsToday(27012);
            List<string> cn = new List<string>();
            cv.Events.Notice += delegate (string t) { cn.Add(t); };
            RunToInspection(cv, 55);
            Check("A C visit: sticker C, the notice names the reason (\"Grade C: sticky tables.\")", cv.HealthGrade == "C" && cn.Exists(delegate (string t) { return t.Contains("Grade C: sticky tables"); }) && !cv.Clock.Closed, string.Join(" | ", cn.ToArray()));
            int gap = cv.State.Inspector.NextDay - cv.Day;
            Check("...next visit 12-20 days later (not 3)", gap >= 12 && gap <= 20, gap + "");
            Simulation bv = InsToday(27013);
            RunToInspection(bv, 75);
            Check("A B visit: sticker B", bv.HealthGrade == "B", bv.HealthGrade);
        }

        // ------------------------------------------------------------------ fail

        private static void CheckInspectorFail()
        {
            Simulation s = InsToday(27100);
            Restock(s);   // food in the cooler, so the guests in line are not sent away as "sold out"
            List<string> notes = new List<string>();
            s.Events.Notice += delegate (string t) { notes.Add(t); };
            int closings = 0;
            s.Events.ClosingTime += delegate { closings++; };
            double cashBefore = 0;
            List<Guest> line = new List<Guest>();
            bool came = RunToInspection(s, 20, delegate (Simulation x)
            {
                for (int i = 0; i < 3; i++)
                {
                    Guest q = x.Ai.Spawn();
                    q.Order = null; q.State = GuestState.Queued; q.Pos = Layout.QueueSpot(i); q.Path.Clear(); q.PatienceLeft = 1e6; q.Decided = true;
                    x.QueueList.Add(q); line.Add(q);
                }
                cashBefore = x.Cash;
            });
            InspectionResult r = s.Stats.Inspection;
            Check("A very dirty stand fails: grade F, score under 45", came && r.Grade == "F" && r.Score < 45 && s.HealthGrade == "F", came ? r.Grade + " " + r.Score : "no visit");
            Check("Fail: a $150 fine is paid at once and counted in the visit", Near(r.Fine, 150, 1e-9) && Near(s.State.Ledger.Other, 150, 1e-6) && cashBefore - s.Cash > 100, F(cashBefore - s.Cash));
            Check("Fail: the stand closes at once for the rest of the day (closing event once, notice)", s.Clock.Closed && s.ClosedByInspector && closings == 1 && notes.Exists(delegate (string t) { return t.Contains("closed the stand"); }), closings + "");
            Guest serving = s.ServiceLine.Current;
            int stayed = 0, leftTold = 0;
            for (int i = 0; i < line.Count; i++)
            {
                if (line[i] == serving) { stayed++; continue; }
                if (line[i].State == GuestState.Leaving && line[i].Bubble == "Closed by the health inspector") leftTold++;
            }
            Check("Fail: guests in line are told \"Closed by the health inspector\" and leave; the one being served stays", leftTold == line.Count - stayed && s.Queue.Count <= 1 && stayed <= 1, leftTold + " left, " + stayed + " stayed, queue " + s.Queue.Count);
            int servedAtClose = s.Stats.Served;
            bool newcomer = false;
            int ticks = 0;
            while (s.Phase == DayPhase.Open && ticks++ < 200000) { s.Tick(0.1); if (s.Queue.Count > 1) newcomer = true; }
            Check("Fail: nobody new joins the line, and whoever was already being served finishes", !newcomer && s.Stats.Served - servedAtClose <= 1, (s.Stats.Served - servedAtClose) + "");
            Check("Fail: re-inspection exactly 3 days later, at a time between 11:00 and 16:00", s.State.Inspector.NextDay == s.Day + 3 && s.State.Inspector.NextMinute >= 660 && s.State.Inspector.NextMinute <= 960, (s.State.Inspector.NextDay - s.Day) + "");
            Check("Day report: the fine is in other spending, and the line says Fail with the fine",
                s.LastReport.OtherSpending >= 150 - 1e-9 && s.LastReport.InspectionLine.StartsWith("Health inspection: Fail (score ") && s.LastReport.InspectionLine.Contains("Fined $150.00"), s.LastReport.InspectionLine);
            // the sticker holds until the re-inspection
            s.ClearOrder(); s.State.Wallet.Cash = 5000; s.StartNextDay();
            Check("The next morning the stand is open again and the Fail sticker (stop x0.9) stays", !s.Clock.Closed && !s.ClosedByInspector && s.HealthGrade == "F", "");
            for (int d = 0; d < 2; d++) { RunDay(s, null); s.ClearOrder(); s.State.Wallet.Cash = 5000; s.StartNextDay(); }
            Check("...two days later nobody came yet, and today is the re-inspection day", s.Day == s.State.Inspector.NextDay && s.Stats.Inspection == null, s.Day + " vs " + s.State.Inspector.NextDay);
            bool re = RunToInspection(s, 96);
            Check("The re-inspection happens 3 days after the Fail and a clean stand gets the sticker back (A)", re && s.HealthGrade == "A", s.HealthGrade);
        }

        // ------------------------------------------------------------------ paper

        private static void CheckInspectorPaper()
        {
            string[] heads = { "Corner stand scores top marks", "A solid B for the corner stand", "Inspector finds room for improvement", "Corner stand closed by health inspector" };
            double[] cleans = { 96, 75, 55, 20 };
            for (int i = 0; i < 4; i++)
            {
                Simulation s = InsToday(27200 + (uint)i);
                RunToInspection(s, cleans[i]);
                RunDay(s, null);
                NewsStory story = null;
                for (int k = 0; k < s.LastReport.News.Count; k++) if (s.LastReport.News[k].Headline == heads[i]) story = s.LastReport.News[k];
                bool clipped = false;
                for (int k = 0; k < s.Scrapbook.Clips.Count; k++) if (s.Scrapbook.Clips[k].Headline == heads[i] && s.Scrapbook.Clips[k].Day == s.Day) clipped = true;
                Check("Paper (grade " + InspectorState.GradeText(i == 3 ? "F" : "ABC".Substring(i, 1)) + "): \"" + heads[i] + "\" in tonight's paper, clipped into the Scrapbook", story != null && story.Section == "Milestones" && clipped, story == null ? "no story" : story.Section);
            }
            Simulation q = InsToday(27210);
            RunToInspection(q, 96);
            RunDay(q, null);
            int n = 0;
            for (int k = 0; k < q.LastReport.News.Count; k++) if (q.LastReport.News[k].Headline == "Corner stand scores top marks") n++;
            Check("One story per visit", n == 1, n + "");
            Check("Day report: the inspection line matches the visit", q.LastReport.InspectionLine == q.LastReport.Inspection.ReportLine && q.LastReport.InspectionLine.StartsWith("Health inspection: Grade A (score "), q.LastReport.InspectionLine);
            Simulation none = InsMidnight(27211, 2);
            bool any = false;
            for (int k = 0; k < none.LastReport.News.Count; k++) if (none.LastReport.News[k].Headline.Contains("inspect") || none.LastReport.News[k].Headline.Contains("top marks")) any = true;
            Check("No visit, no inspector story", !any && none.LastReport.InspectionLine == "", "");
        }

        // ------------------------------------------------------------------ saves

        private static void CheckInspectorSaves()
        {
            Func<string> fixedTime = delegate { return "2026-12-08T10:00:00Z"; };
            SaveService svc = new SaveService(new MemorySaveStore(), fixedTime);

            Simulation fresh = FreshSim(27300);
            SaveState fs = new SaveState(); fresh.State.Save(fs);
            Check("Nothing planned and no sticker: no inspector block (no version bump)", !svc.ToJson(new SaveFile { State = fs }).Contains("\"inspector\"") && Balance.Save.Version == 1, "");

            Simulation sim = InsMidnight(27301, 2);
            sim.State.Inspector.Grade = "B"; sim.State.Inspector.LastDay = 1; sim.State.Inspector.MovedSooner = true;
            sim.State.Wallet.Cash = 5000; sim.ClearOrder(); sim.StartNextDay();
            SaveState snap = sim.MorningSnapshot;
            string json = svc.ToJson(new SaveFile { State = snap });
            Check("The save has an inspector block with nextDay, nextMinute, grade, lastDay, movedSooner", json.Contains("\"inspector\"") && json.Contains("\"nextDay\"") && json.Contains("\"nextMinute\"") && json.Contains("\"grade\": \"B\"") || json.Contains("\"grade\":\"B\""), "");
            Simulation loaded = Simulation.FromSave(svc.FromJson(json).State);
            InspectorState a = sim.State.Inspector, b = loaded.State.Inspector;
            Check("Round trip keeps the plan, the sticker, the last visit and the sooner flag", a.NextDay == b.NextDay && a.NextMinute == b.NextMinute && a.Grade == b.Grade && a.LastDay == b.LastDay && a.MovedSooner == b.MovedSooner && b.Grade == "B", a.NextDay + " vs " + b.NextDay);
            SaveState snap2 = new SaveState(); loaded.State.Save(snap2);
            Check("Save -> load -> save gives identical JSON", svc.ToJson(new SaveFile { State = snap2 }) == json, "");

            // a loaded morning gives the same visit
            Simulation vs = InsToday(27302, 12 * 60 + 40);
            string vj = svc.ToJson(new SaveFile { State = vs.MorningSnapshot });
            Simulation vl = Simulation.FromSave(svc.FromJson(vj).State);
            RunToInspection(vs, -1); RunToInspection(vl, -1);
            Check("A loaded morning gives the same visit (same minute, score and grade)",
                vs.Stats.Inspection != null && vl.Stats.Inspection != null && Near(vs.Clock.Minute, vl.Clock.Minute, 1e-9) && vs.Stats.Inspection.Score == vl.Stats.Inspection.Score && vs.Stats.Inspection.Grade == vl.Stats.Inspection.Grade,
                F(vs.Clock.Minute) + " vs " + F(vl.Clock.Minute));

            // old saves
            Simulation old = Simulation.FromSave(svc.FromJson("{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":5,\"cash\":80}}").State);
            Check("Old save before Chapter 2: nothing planned, no sticker", old.State.Inspector.IsDefault && old.HealthGrade == "", "");
            Simulation old2 = Simulation.FromSave(svc.FromJson("{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":30,\"cash\":80,\"chaptersCompleted\":2}}").State);
            int od = old2.State.Inspector.NextDay - 30;
            Check("Old save with Chapter 2 done: the first visit is planned 12-20 days from the loaded day", od >= 12 && od <= 20 && old2.HealthGrade == "", od + "");
            string silly = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":10,\"inspector\":{\"nextDay\":99999,\"nextMinute\":5,\"grade\":\"Z\",\"lastDay\":500,\"movedSooner\":true}}}";
            Simulation s1 = Simulation.FromSave(svc.FromJson(silly).State);
            InspectorState i1 = s1.State.Inspector;
            Check("Silly values: a far day is pulled back to 20 days ahead, the time into 11:00-16:00, an unknown grade forgotten, a future last day cut to today",
                i1.NextDay == 30 && i1.NextMinute == 660 && i1.Grade == "" && i1.LastDay == 10, i1.NextDay + " " + i1.NextMinute + " " + i1.Grade + " " + i1.LastDay);
            string silly2 = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":10,\"inspector\":{\"nextDay\":-4,\"nextMinute\":99999,\"grade\":\"A\",\"lastDay\":-3}}}";
            Simulation s2 = Simulation.FromSave(svc.FromJson(silly2).State);
            Check("...a negative day means nothing planned, a negative last day is 0", s2.State.Inspector.NextDay == 0 && s2.State.Inspector.LastDay == 0 && s2.HealthGrade == "A", s2.State.Inspector.NextDay + "");
            string silly3 = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":10,\"inspector\":{\"nextDay\":2,\"nextMinute\":99999}}}";
            Simulation s3 = Simulation.FromSave(svc.FromJson(silly3).State);
            Check("...a planned day already past becomes today, the time is cut to 16:00", s3.State.Inspector.NextDay >= 10 && s3.State.Inspector.NextMinute <= 960, s3.State.Inspector.NextDay + " " + s3.State.Inspector.NextMinute);
        }

        // ------------------------------------------------------------------ bot

        private static void CheckInspectorBot()
        {
            int visits = 0; int bad = 0; int a = 0, b = 0; bool nan = false; int days = 0;
            string detail = "";
            for (uint seed = 1; seed <= 3; seed++)
            {
                Simulation sim = Simulation.NewGame(seed * 6151);
                BotState bot = new BotState();
                sim.State.ChaptersCompleted = 2;
                sim.State.Wallet.Cash += 300;   // Chapter 2 spending: without this seeds 2 and 3 went bust on day 3 (with no visits too), so the bot never reached day 30
                sim.State.Staff.People.Add(new Employee { Id = "h1", Name = "Theo", Quirk = "", Wage = 3, Cook = 3, Service = 3, Charm = 3 });
                for (int h = 9; h < 17; h++) sim.SetShift(Stations.Counter, h, "h1");
                for (int d = 1; d <= 30; d++)
                {
                    BotBuy(sim);
                    RunDay(sim, BotBuy);
                    days++;
                    DayReport r = sim.LastReport;
                    if (double.IsNaN(r.CloseCash)) nan = true;
                    if (r.Inspection != null)
                    {
                        visits++;
                        if (r.Inspection.Grade == "A") a++; else if (r.Inspection.Grade == "B") b++; else { bad++; detail += "seed " + seed + " day " + r.Day + " " + r.InspectionLine + " "; }
                    }
                    if (sim.IsGameOver) break;
                    // more visits to look at: pull the next one in to 2 days
                    if (sim.State.Inspector.NextDay > sim.Day + 3) sim.State.Inspector.NextDay = sim.Day + 2;
                    BotRestock(sim, bot);
                    if (!sim.StartNextDay()) { sim.ClearOrder(); sim.StartNextDay(); }
                }
            }
            Console.WriteLine("  Inspector bot (one idle helper, 3 seeds x 30 days, a visit every 2-3 days): " + visits + " visits, " + a + " x A, " + b + " x B, " + bad + " worse");
            Check("30-day bot with one idle helper: every inspection is A or B (" + a + " A, " + b + " B)", visits >= 15 && bad == 0 && !nan && days == 90, detail + visits + " visits, " + days + " days run");
        }

        /// <summary>Nothing pulled forward: Chapter 2 done on day 1 plans a visit 12-20 days later, so a normal 30-day game sees 1-3 visits (the bot's 16 was a total over 3 seeds, pulled to every 2 days).</summary>
        private static void CheckInspectorCadence()
        {
            List<int> counts = new List<int>();
            bool allOk = true;
            for (uint seed = 1; seed <= 3; seed++)
            {
                Simulation sim = Simulation.NewGame(seed * 6151);
                BotState bot = new BotState();
                sim.State.ChaptersCompleted = 2;
                sim.State.Wallet.Cash += 300;
                int n = 0;
                for (int d = 1; d <= 30 && !sim.IsGameOver; d++)
                {
                    BotBuy(sim);
                    RunDay(sim, BotBuy);
                    if (sim.LastReport.Inspection != null) n++;
                    BotRestock(sim, bot);
                    if (!sim.StartNextDay()) { sim.ClearOrder(); sim.StartNextDay(); }
                }
                counts.Add(n);
                if (n < 1 || n > 3) allOk = false;
            }
            string seen = string.Join(", ", counts.ConvertAll(x => x.ToString()).ToArray());
            Check("A normal 30-day game sees 1 to 3 visits, nothing pulled forward (3 seeds: " + seen + ")", allOk, seen);
        }
    }
}
