using System;
using System.Collections.Generic;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Step 1.3: cleanliness (spec docs/specs/1.3-cleanliness.md section 10).</summary>
    internal static partial class Program
    {
        private static void CheckClean()
        {
            CheckCleanDirt();
            CheckCleanCleaning();
            CheckCleanClosing();
            CheckCleanEffects();
            CheckCleanProgress();
            CheckCleanSaves();
            CheckCleanBots();
        }

        /// <summary>A fresh game at 10:00 with a known score and no mess.</summary>
        private static Simulation CleanSim(uint seed, double score)
        {
            Simulation sim = FreshSim(seed);
            sim.State.Clean.Score = score;
            sim.State.Clean.MessSeats.Clear();
            sim.Clock.Minute = 10 * 60;
            return sim;
        }

        // ------------------------------------------------------------------ dirt

        private static void CheckCleanDirt()
        {
            Simulation sim = FreshSim(9300);
            Check("Cleanliness: a new game starts at 90, no messes, streak 0", Near(sim.Cleanliness, 90, 1e-9) && sim.CleanlinessShown == 90 && sim.MessCount == 0 && sim.SpotlessStreak == 0, "");
            Check("Cleanliness numbers: stand x0.5, seated 0.4, to-go 0.2, spill 3% / 3, mud 5, bin x0.8",
                Balance.Clean.StandDirtFactor == 0.5 && Balance.Clean.DirtSeated == 0.4 && Balance.Clean.DirtToGo == 0.2 && Balance.Clean.SpillChance == 0.03
                && Balance.Clean.SpillDirt == 3 && Balance.Clean.MudDirt == 5 && Balance.Clean.BinToGoFactor == 0.8, "");

            Simulation a = CleanSim(9301, 90);
            a.DirtSeated();
            Check("A guest finishes eating at a seat: -0.2 at the stand", Near(a.Cleanliness, 89.8, 1e-9), F(a.Cleanliness));
            Simulation b = CleanSim(9302, 90);
            b.DirtToGo();
            Check("A guest leaves with food to go (or eats standing): -0.1", Near(b.Cleanliness, 89.9, 1e-9), F(b.Cleanliness));
            Simulation c = CleanSim(9303, 90);
            c.State.Owned.Add(Catalog.UpBin);
            c.DirtToGo();
            Check("Litter bin: to-go mess is -0.08; seated is still -0.2", Near(c.Cleanliness, 89.92, 1e-9) && c.HasBin, F(c.Cleanliness));
            c.DirtSeated();
            Check("...seated unchanged by the bin", Near(c.Cleanliness, 89.72, 1e-9), F(c.Cleanliness));

            // rain mud: once, at the first shower
            Simulation r = CleanSim(9304, 90);
            r.Clock.Closed = true;   // closed: nobody cleans, so only the mud moves the score
            r.State.Weather.Start = r.Clock.Minute - 1;
            r.State.Weather.End = r.Clock.Minute + 600;
            r.Tick(0.1);
            double afterFirst = r.Cleanliness;
            for (int i = 0; i < 4 && r.Phase == DayPhase.Open; i++) r.Tick(0.1);
            Check("Rain: mud -2.5 once when the first shower starts", Near(afterFirst, 87.5, 1e-9) && Near(r.Cleanliness, 87.5, 1e-9), F(afterFirst) + " / " + F(r.Cleanliness));
            r.RainMud();
            Check("...a second shower the same day adds nothing", Near(r.Cleanliness, 87.5, 1e-9), "");

            // snow day: mud when the stand opens (and not again when the morning is loaded)
            Simulation s = FreshSim(9305);
            RunDay(s, null);
            double closeScore = s.LastReport.CleanClose;
            s.State.NextEventId = Catalog.EventSnow;
            s.StartNextDay();
            Check("Snow day: -2.5 mud at opening", s.Snowing && Near(s.Cleanliness, closeScore - 2.5, 1e-9) && Near(s.Stats.CleanOpen, closeScore - 2.5, 1e-9), F(closeScore) + " -> " + F(s.Cleanliness));
            Simulation s2 = Simulation.FromSave(s.MorningSnapshot);
            Check("...loading that morning does not add the mud twice", Near(s2.Cleanliness, s.Cleanliness, 1e-9), F(s2.Cleanliness));

            // spill dice
            Simulation sp = CleanSim(9306, 90);
            uint before = sp.State.Rng.State;
            sp.MaybeSpill(0);
            Rng probe = new Rng(before);
            probe.Chance(Balance.Clean.SpillChance);
            Check("A seated meal rolls the main dice exactly once for a spill", sp.State.Rng.State == probe.State, "");
            Simulation sp2 = CleanSim(9307, 90);
            int spills = 0, rolls = 40000;
            for (int i = 0; i < rolls; i++)
            {
                int n = sp2.MessCount;
                sp2.MaybeSpill(i % 2);
                if (sp2.MessCount > n) spills++;
                sp2.State.Clean.MessSeats.Clear();
            }
            double rate = spills / (double)rolls;
            Check("Spill chance is about 3% over many seated meals", rate > 0.027 && rate < 0.033, F(rate * 100) + "%");
            Simulation sp3 = CleanSim(9308, 90);
            sp3.State.Rng = new Rng(1);
            int guard = 0;
            while (sp3.MessCount == 0 && guard++ < 1000) sp3.MaybeSpill(1);
            Check("A spill: -1.5 and a visible mess at that seat, counted in today's stats", sp3.MessCount == 1 && sp3.SeatMessy(1) && !sp3.SeatMessy(0) && Near(sp3.Cleanliness, 88.5, 1e-9) && sp3.Stats.Spills == 1, F(sp3.Cleanliness));
            sp3.State.Rng = new Rng(1);
            int before2 = sp3.Stats.Spills;
            for (int i = 0; i < 2000; i++) sp3.MaybeSpill(1);
            Check("A seat that is already messy does not get a second mess", sp3.MessCount == 1 && sp3.Stats.Spills == before2, "");

            // clamp
            Simulation cl = CleanSim(9309, 99);
            cl.AddClean(50);
            double top = cl.Cleanliness;
            cl.AddClean(-500);
            Check("Cleanliness stays between 0 and 100", Near(top, 100, 1e-9) && Near(cl.Cleanliness, 0, 1e-9) && Near(cl.Stats.CleanLowest, 0, 1e-9), "");

            // real days: dirt comes from real guests and goes with real cleaning
            int totalSpills = 0; bool dipped = true;
            for (uint seed = 1; seed <= 4; seed++)
            {
                Simulation day = FreshSim(9310 + seed);
                RunDay(day, delegate (Simulation x) { x.State.Clean.Score = 100; });
                totalSpills += day.LastReport.Spills;
                if (!(day.LastReport.CleanLowest < 100)) dipped = false;
            }
            Check("A real day: guests do make the stand dirty, and some spills happen over a few days", dipped && totalSpills >= 1, "spills " + totalSpills);
        }

        // ------------------------------------------------------------------ cleaning

        private static void CheckCleanCleaning()
        {
            // one idle person (the relative alone, nobody being served): +0.5 per game minute
            Simulation a = CleanSim(9320, 50);
            a.Clock.Minute = 10 * 60;
            double dt = 1.0 / Balance.Time.GameMinutesPerSimSecond;   // one game minute
            a.TickClean(dt);
            Check("Idle cleaning: one idle person +0.5 per game minute (+1 per 2 minutes)", a.IdleStaff() == 1 && Near(a.Cleanliness, 50.5, 1e-9), F(a.Cleanliness));

            // two idle people
            Simulation two = CleanSim(9321, 50);
            Employee helper = new Employee { Id = "h1", Name = "Theo", Quirk = "", Wage = 3, Cook = 3, Service = 3, Charm = 3 };
            two.State.Staff.People.Add(helper);
            for (int h = 9; h < 17; h++) two.SetShift(Stations.Counter, h, "h1");
            two.TickClean(dt);
            Check("Two idle people: +1 per game minute", two.IdleStaff() == 2 && Near(two.Cleanliness, 51.0, 1e-9), F(two.Cleanliness));

            // busy people do not clean
            Simulation busy = FreshSim(9322);
            busy.State.Clean.Score = 50;
            int guard = 0;
            while (busy.Service.Phase == ServicePhase.Idle && guard++ < 5000) busy.Tick(0.1);
            busy.State.Clean.Score = 50;
            double s0 = busy.Cleanliness;
            Check("Alone and serving a guest: nobody is idle, nothing is cleaned", busy.Service.Phase != ServicePhase.Idle && busy.IdleStaff() == 0, busy.Service.Phase.ToString());
            busy.TickClean(dt);
            Check("...so the score does not move", Near(busy.Cleanliness, s0, 1e-12), "");
            Simulation busy2 = FreshSim(9323);
            busy2.State.Staff.People.Add(new Employee { Id = "h1", Name = "Theo", Quirk = "", Wage = 3, Cook = 3, Service = 3, Charm = 3 });
            for (int h = 9; h < 17; h++) busy2.SetShift(Stations.Counter, h, "h1");
            guard = 0;
            while (busy2.Service.Phase != ServicePhase.Cook && guard++ < 20000) busy2.Tick(0.1);
            Check("With a helper at the counter while the grill is cooking: the helper is idle, the cook is not", busy2.Service.Phase == ServicePhase.Cook && busy2.IdleStaff() == 1, busy2.Service.Phase + " idle " + busy2.IdleStaff());

            // not while closed, not with nobody on duty
            Simulation closed = CleanSim(9324, 50);
            closed.Clock.Closed = true;
            closed.TickClean(dt);
            Check("Nobody cleans while the stand is closed", Near(closed.Cleanliness, 50, 1e-12) && closed.IdleStaff() == 0, "");
            Simulation nobody = CleanSim(9325, 50);
            nobody.Clock.Minute = 20 * 60;   // the relative's shift is 09:00-17:00
            nobody.TickClean(dt);
            Check("Nobody cleans when nobody is on duty", Near(nobody.Cleanliness, 50, 1e-12) && nobody.IdleStaff() == 0, "");

            // messes first: 3 points wipes the oldest, which gives back the 1.5 the spill took
            Simulation m = CleanSim(9326, 80);
            m.State.Clean.MessSeats.Add(0);
            m.State.Clean.MessSeats.Add(1);
            m.CleanBy(2.9);
            Check("A mess needs 3 points of cleaning: after 2.9 it is still there and the score has not moved", m.MessCount == 2 && Near(m.Cleanliness, 80, 1e-9), "");
            m.CleanBy(0.6);
            Check("After 3 points the oldest mess is wiped (+1.5 back); the spare 0.5 starts on the next mess", m.MessCount == 1 && !m.SeatMessy(0) && m.SeatMessy(1) && Near(m.Cleanliness, 81.5, 1e-9) && m.Stats.MessesWiped == 1, F(m.Cleanliness));
            m.CleanBy(3.0);
            Check("...then that one is wiped too and the leftover goes to the score", m.MessCount == 0 && m.Stats.MessesWiped == 2 && Near(m.Cleanliness, 81.5 + 1.5 + 0.5, 1e-9), F(m.Cleanliness));

            // the kid with the broom
            Simulation k = CleanSim(9327, 60);
            k.State.Clean.MessSeats.Add(0);
            k.State.Wallet.Cash = 50;
            Check("The sweep moment is offered and taken", k.OfferMoment(MomentIds.Sweep), "");
            k.ChooseMoment(0);
            Check("Kid sweeps the sidewalk: +15 cleanliness and every mess wiped", Near(k.Cleanliness, 75, 1e-9) && k.MessCount == 0 && k.TablesTidy, F(k.Cleanliness));
        }

        // ------------------------------------------------------------------ closing

        private static void CheckCleanClosing()
        {
            Simulation a = CleanSim(9330, 50);
            a.State.Clean.MessSeats.Add(0);
            a.Clock.Minute = a.Clock.CloseMinute - 0.05;
            a.Tick(0.1);
            Check("Closing clean-up: someone worked the last open hour: +30 and every mess wiped", a.Clock.Closed && a.Stats.ClosingCleanUp && a.MessCount == 0 && Near(a.Cleanliness, 80, 0.2), F(a.Cleanliness));

            Simulation b = CleanSim(9331, 50);
            b.State.Clean.MessSeats.Add(0);
            b.ClearShift(Stations.Grill, 16);   // nobody on the last hour (the game would close early, so put the closing time back)
            b.Clock.CloseMinute = 17 * 60;
            b.Clock.Minute = b.Clock.CloseMinute - 0.05;
            b.Tick(0.1);
            Check("No clean-up when nobody was scheduled for the last open hour", b.Clock.Closed && !b.Stats.ClosingCleanUp && b.MessCount == 1 && b.Cleanliness < 52, F(b.Cleanliness));

            Simulation c = FreshSim(9332);
            RunDay(c, null);
            for (int h = 0; h < 24; h++) c.State.Staff.Schedule.Put(Stations.Grill, h, Roster.RelativeId);
            c.SetCloseHour(24);
            c.StartNextDay();
            c.State.Clean.Score = 40;
            RunDay(c, null);
            Check("Open 24h: no closing, so no clean-up bonus", !c.LastReport.ClosingCleanUp && c.Clock.CloseMinute >= 24 * 60, c.LastReport.ClosingCleanUp + " close " + c.Clock.CloseMinute);

            Simulation d = FreshSim(9333);
            d.State.Clean.Score = 10;
            RunDay(d, null);
            Check("A normal day ends with the clean-up and the report knows it", d.LastReport.ClosingCleanUp && d.LastReport.CleanClose >= 40, F(d.LastReport.CleanClose));

            DayReport r = new DayReport { CleanOpen = 88, CleanClose = 93, CleanLowest = 74, Spills = 1, ClosingCleanUp = true };
            Check("Day summary line", r.CleanLine == "Cleanliness 88 → 93 (lowest 74), 1 spill, closing clean-up +30.", r.CleanLine);
            DayReport r2 = new DayReport { CleanOpen = 90, CleanClose = 85, CleanLowest = 85, Spills = 0, ClosingCleanUp = false };
            Check("...plural and no clean-up", r2.CleanLine == "Cleanliness 90 → 85 (lowest 85), 0 spills, no closing clean-up.", r2.CleanLine);
        }

        // ------------------------------------------------------------------ effects

        private static void CheckCleanEffects()
        {
            Check("Rating penalty per band: 80+ none, 60-79 -0.3, 40-59 -0.7, under 40 -1.2",
                Near(Simulation.CleanRatingEffect(100), 0, 1e-9) && Near(Simulation.CleanRatingEffect(80), 0, 1e-9) && Near(Simulation.CleanRatingEffect(79.9), -0.3, 1e-9)
                && Near(Simulation.CleanRatingEffect(60), -0.3, 1e-9) && Near(Simulation.CleanRatingEffect(59), -0.7, 1e-9) && Near(Simulation.CleanRatingEffect(40), -0.7, 1e-9)
                && Near(Simulation.CleanRatingEffect(39), -1.2, 1e-9) && Near(Simulation.CleanRatingEffect(0), -1.2, 1e-9), "");
            Check("Colour bands for the top bar: green 80+, amber 60-79, orange 40-59, red under 40",
                Simulation.CleanBand(90) == 0 && Simulation.CleanBand(70) == 1 && Simulation.CleanBand(50) == 2 && Simulation.CleanBand(10) == 3, "");

            double[] scores = { 90, 70, 50, 20 };
            double[] want = { 0, -0.3, -0.7, -1.2 };
            string[] words = { null, null, "Tables were sticky.", "The place was a mess." };
            bool ok = true; string why = "";
            for (int i = 0; i < scores.Length; i++)
            {
                Simulation s = CleanSim((uint)(9340 + i), scores[i]);
                Guest g = new Guest { SeatIndex = -1 };
                string note;
                double p = s.CleanRatingPenalty(g, out note);
                if (!Near(p, want[i], 1e-9) || note != words[i]) { ok = false; why += scores[i] + ":" + F(p) + "/" + note + " "; }
            }
            Check("Rating penalty and comment at each band (sticky under 60, a mess under 40)", ok, why);

            Simulation sp = CleanSim(9345, 90);
            sp.State.Clean.MessSeats.Add(1);
            string n1, n2;
            double onSpill = sp.CleanRatingPenalty(new Guest { SeatIndex = 1 }, out n1);
            double elsewhere = sp.CleanRatingPenalty(new Guest { SeatIndex = 0 }, out n2);
            Check("A guest at the messy seat: extra -0.3 and 'There was a spill on my table.'; a guest elsewhere is unaffected", Near(onSpill, -0.3, 1e-9) && n1 == "There was a spill on my table." && Near(elsewhere, 0, 1e-9) && n2 == null, F(onSpill));
            sp.State.Clean.Score = 50;
            double both = sp.CleanRatingPenalty(new Guest { SeatIndex = 1 }, out n1);
            Check("...it adds to the band penalty and replaces the sticky comment", Near(both, -1.0, 1e-9) && n1 == "There was a spill on my table.", F(both));

            // real ratings: a spotless stand against a filthy one, same seed
            double clean = DayRating(9346, 100), filthy = DayRating(9346, 10);
            Check("Real guests: a filthy stand gets lower ratings than a clean one (" + F(filthy) + " vs " + F(clean) + ")", filthy < clean - 0.3, "");
            bool sticky = false, mess = false;
            Simulation low = FreshSim(9347);
            RunDay(low, delegate (Simulation x) { x.State.Clean.Score = 30; });
            for (int i = 0; i < low.LastReport.Comments.Count; i++) if (low.LastReport.Comments[i].Text.Contains("The place was a mess.")) mess = true;
            Simulation mid = FreshSim(9347);
            RunDay(mid, delegate (Simulation x) { x.State.Clean.Score = 50; });
            for (int i = 0; i < mid.LastReport.Comments.Count; i++) if (mid.LastReport.Comments[i].Text.Contains("Tables were sticky.")) sticky = true;
            Check("Guests write the comments: 'The place was a mess.' under 40, 'Tables were sticky.' at 40-59", mess && sticky, "");

            // stop chance
            Simulation hi = CleanSim(9348, 90), lo = CleanSim(9348, 30), mi = CleanSim(9348, 45);
            Check("Stop chance x0.8 under 40, unchanged at 40+", Near(lo.StopChance() / hi.StopChance(), 0.8, 1e-9) && Near(mi.StopChance() / hi.StopChance(), 1.0, 1e-9), "");

            // the bin in the shop
            UpgradeDef bin = Catalog.Upgrade(Catalog.UpBin);
            Check("Litter bin: id 'bin', $80, in Upgrades, not a recipe", bin != null && bin.Id == "bin" && bin.Price == 80 && bin.Where == "Upgrades" && !bin.IsRecipe && bin.Name == "Litter bin", "");
            Simulation shop = FreshSim(9349);
            shop.State.Wallet.Cash = 200;
            bool bought = shop.BuyUpgrade(Catalog.UpBin);
            Check("The bin can be bought for $80", bought && shop.HasBin && Near(shop.Cash, 120, 1e-9), F(shop.Cash));
        }

        private static double DayRating(uint seed, double score)
        {
            double sum = 0; int n = 0;
            for (uint i = 0; i < 3; i++)
            {
                Simulation s = FreshSim(seed + i * 17);
                RunDay(s, delegate (Simulation x) { x.State.Clean.Score = score; });
                if (s.LastReport.Served > 0) { sum += s.LastReport.AverageRating; n++; }
            }
            return n == 0 ? 0 : sum / n;
        }

        // ------------------------------------------------------------------ achievement

        private static void CheckCleanProgress()
        {
            AchievementDef a = ProgressCatalog.Achievement("spotless");
            Check("Spotless week achievement exists with the paper's line", a != null && a.Name == "Spotless week" && a.Story == "has kept its counter spotless for a week", "");
            Simulation sim = FreshSim(9360);
            bool earnedEarly = false;
            int streakAt6 = 0;
            for (int d = 1; d <= 7; d++)
            {
                RunDay(sim, delegate (Simulation x) { x.State.Clean.Score = 96; });
                if (d == 6) { streakAt6 = sim.SpotlessStreak; earnedEarly = sim.Progress.Earned("spotless"); }
                sim.StartNextDay();
            }
            Check("Seven days in a row at 90+ earns Spotless week (not after six)", streakAt6 == 6 && !earnedEarly && sim.SpotlessStreak == 7 && sim.Progress.Earned("spotless"), "streak " + sim.SpotlessStreak);

            Simulation brk = FreshSim(9361);
            for (int d = 1; d <= 5; d++) { RunDay(brk, delegate (Simulation x) { x.State.Clean.Score = 96; }); brk.StartNextDay(); }
            int at5 = brk.SpotlessStreak;
            RunDay(brk, delegate (Simulation x) { x.State.Clean.Score = 70; x.State.Clean.MessSeats.Clear(); });
            // the closing clean-up gives +30, so look at what the day really ended on
            double ended = brk.LastReport.CleanClose;
            Check("A day under 90 breaks the streak", at5 == 5 && (ended >= 90 ? brk.SpotlessStreak == 6 : brk.SpotlessStreak == 0), "ended " + F(ended));
            Simulation low = FreshSim(9362);
            low.State.Clean.SpotlessStreak = 4;
            low.State.Clean.Score = 85;
            low.Clock.Minute = Balance.Time.MidnightMinute - 0.01;
            low.Clock.Closed = true;
            low.Tick(0.1);
            Check("A day that ends at 85 sets the streak back to 0", low.Phase != DayPhase.Open && low.SpotlessStreak == 0 && Near(low.LastReport.CleanClose, 85, 1e-9), low.SpotlessStreak + " / " + F(low.LastReport.CleanClose));
        }

        // ------------------------------------------------------------------ saves

        private static void CheckCleanSaves()
        {
            Func<string> fixedTime = delegate { return "2026-12-07T10:00:00Z"; };
            Simulation sim = FreshSim(9370);
            RunDay(sim, null);   // a save is a morning snapshot: set things up at midnight, then open the next day
            sim.State.Clean.Score = 77.5;
            sim.State.Clean.SpotlessStreak = 3;
            sim.State.Clean.MessSeats.Add(1);
            sim.State.Clean.MessSeats.Add(0);
            sim.State.Owned.Add(Catalog.UpBin);
            sim.StartNextDay();
            MemorySaveStore mem = new MemorySaveStore();
            SaveService svc = new SaveService(mem, fixedTime);
            svc.Save("slot1", sim);
            string json1 = mem.Read("slot1");
            Simulation loaded = svc.Load("slot1");
            SaveService svc2 = new SaveService(new MemorySaveStore(), fixedTime);
            svc2.Save("slot1", loaded);
            string json2 = ((MemorySaveStore)GetStore(svc2)).Read("slot1");
            Check("Clean save: save -> load -> save gives identical JSON, with a clean block", json1 == json2 && json1.Contains("\"clean\""), "");
            Check("Load keeps score, mess count (on the first seats), streak and the bin",
                Near(loaded.Cleanliness, 77.5, 1e-9) && loaded.MessCount == 2 && loaded.SeatMessy(0) && loaded.SeatMessy(1) && loaded.SpotlessStreak == 3 && loaded.HasBin, "");

            Simulation fresh = FreshSim(9371);
            SaveService svc3 = new SaveService(new MemorySaveStore(), fixedTime);
            svc3.Save("slot1", fresh);
            Check("A default clean state writes no clean block (no version bump)", !((MemorySaveStore)GetStore(svc3)).Read("slot1").Contains("\"clean\"") && fresh.State.Clean.IsDefault, "");

            string old = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":5,\"cash\":80}}";
            Simulation oldSim = Simulation.FromSave(svc.FromJson(old).State);
            Check("Old save without a clean block: score 90, no messes, streak 0", Near(oldSim.Cleanliness, 90, 1e-9) && oldSim.MessCount == 0 && oldSim.SpotlessStreak == 0, "");
            string silly = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":5,\"clean\":{\"score\":950,\"messes\":99,\"spotlessStreak\":-8}}}";
            Simulation s1 = Simulation.FromSave(svc.FromJson(silly).State);
            Check("Silly clean block: score capped at 100, messes at 4, streak at 0", Near(s1.Cleanliness, 100, 1e-9) && s1.MessCount == 4 && s1.SpotlessStreak == 0, "");
            string silly2 = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":5,\"clean\":{\"score\":-30,\"messes\":-2,\"spotlessStreak\":4}}}";
            Simulation s2 = Simulation.FromSave(svc.FromJson(silly2).State);
            Check("...and a negative score and negative messes go to 0", Near(s2.Cleanliness, 0, 1e-9) && s2.MessCount == 0 && s2.SpotlessStreak == 4, "");
        }

        // ------------------------------------------------------------------ bots

        private static void CheckCleanBots()
        {
            // a normal player with one helper at the counter all day
            double minClose = 100, minLowest = 100; int days = 0; bool nan = false;
            for (uint seed = 1; seed <= 4; seed++)
            {
                Simulation sim = Simulation.NewGame(seed * 6151);
                BotState bot = new BotState();
                sim.State.Staff.People.Add(new Employee { Id = "h1", Name = "Theo", Quirk = "", Wage = 3, Cook = 3, Service = 3, Charm = 3 });
                for (int h = 9; h < 17; h++) sim.SetShift(Stations.Counter, h, "h1");
                for (int d = 1; d <= 20; d++)
                {
                    BotBuy(sim);
                    RunDay(sim, BotBuy);
                    DayReport r = sim.LastReport;
                    days++;
                    minClose = Math.Min(minClose, r.CleanClose);
                    minLowest = Math.Min(minLowest, r.CleanLowest);
                    if (double.IsNaN(r.CleanClose)) nan = true;
                    if (sim.IsGameOver) break;
                    BotRestock(sim, bot);
                    if (!sim.StartNextDay()) { sim.ClearOrder(); sim.StartNextDay(); }
                }
            }
            Console.WriteLine("Clean bot with one helper: " + days + " days, lowest end-of-day score " + F(minClose) + ", lowest moment of any day " + F(minLowest));
            Check("20-day bot with one helper ends every normal day at 80+ (lowest end of day: " + F(minClose) + ")", days >= 60 && minClose >= 80 && !nan, "days " + days);

            // the relative alone: never out of range, never a crash
            double lo = 100, hi = 0; bool fine = true; int aloneDays = 0;
            for (uint seed = 1; seed <= 4; seed++)
            {
                Simulation sim = Simulation.NewGame(seed * 4093);
                BotState bot = new BotState();
                try
                {
                    for (int d = 1; d <= 20; d++)
                    {
                        RunBotDay(sim, bot);
                        DayReport r = sim.LastReport;
                        aloneDays++;
                        lo = Math.Min(lo, Math.Min(r.CleanClose, r.CleanLowest));
                        hi = Math.Max(hi, r.CleanClose);
                        if (double.IsNaN(r.CleanClose) || sim.Cleanliness < 0 || sim.Cleanliness > 100 || sim.MessCount > Balance.Clean.MaxMesses) fine = false;
                        if (sim.IsGameOver) break;
                        BotRestock(sim, bot);
                        if (!sim.StartNextDay()) { sim.ClearOrder(); sim.StartNextDay(); }
                    }
                }
                catch (Exception e) { fine = false; Console.WriteLine(e); }
            }
            Console.WriteLine("Clean bot alone: " + aloneDays + " days, lowest " + F(lo) + ", highest end of day " + F(hi));
            Check("A bot alone with no helper stays between 0 and 100 and never crashes", fine && lo >= 0 && hi <= 100, "lowest " + F(lo));
        }
    }
}
