using System;
using System.Collections.Generic;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for step 0.3e: rain showers, lingering, the sing-along, the manager moments and the tutorial.</summary>
    internal static partial class Program
    {
        /// <summary>A guest who just finished eating at seat <paramref name="seat"/> (not yet lingering).</summary>
        private static Guest SeatedGuest(Simulation sim, int seat)
        {
            Guest g = sim.Ai.Spawn();
            g.Decided = true;
            g.Order = new Order { Dog = true };
            g.Path.Clear();
            g.SeatIndex = seat;
            sim.TakeSeat(seat);
            g.Pos = sim.Seats[seat];
            g.State = GuestState.EatingAtSeat;
            g.EatTimer = 9999;
            return g;
        }

        private static void ClearStreet(Simulation sim)
        {
            for (int i = sim.GuestList.Count - 1; i >= 0; i--) { Guest g = sim.GuestList[i]; if (g.SeatIndex >= 0) sim.FreeSeat(g.SeatIndex); }
            sim.GuestList.Clear();
            sim.QueueList.Clear();
        }

        // ------------------------------------------------------------------ rain

        private static void CheckWeatherRules()
        {
            Weather w = new Weather();
            bool forecastOk = true;
            for (uint i = 1; i <= 300; i++)
            {
                w.Plan(Catalog.Event("rain"), new Rng(i));
                if (w.Shower || w.Start != 9 * 60 || w.End < 16 * 60 - 1e-9 || w.End > 20.5 * 60 + 1e-9) forecastOk = false;
            }
            Check("Rain forecast: rains from 09:00 until 16:00-20:30 (RULES §11)", forecastOk, "");

            int heat = 0;
            for (uint i = 1; i <= 2000; i++) { w.Plan(Catalog.Event("heat_wave"), new Rng(i)); if (w.AnyRainToday) heat++; }
            Check("Heat wave: never rains", heat == 0, heat + " rainy");

            int showers = 0;
            bool timesOk = true;
            for (uint i = 1; i <= 4000; i++)
            {
                w.Plan(Catalog.Event(Catalog.EventQuiet), new Rng(i * 7919));
                if (!w.AnyRainToday) continue;
                showers++;
                double len = w.End - w.Start;
                if (!w.Shower || w.Start < 11 * 60 - 1e-9 || w.Start > 16.5 * 60 + 1e-9 || len < 60 - 1e-9 || len > 140 + 1e-9) timesOk = false;
            }
            double share = showers / 4000.0;
            Check("Other days: about 10% get a shower", share > 0.08 && share < 0.12, F(share));
            Check("A shower starts 11:00-16:30 and lasts 60-140 game minutes", timesOk && showers > 0, "");

            // the shower live: ducking in, walkers and stop chance
            Simulation sim = FreshSim(3001);
            sim.State.Weather.Start = 12 * 60;
            sim.State.Weather.End = 13 * 60 + 30;
            sim.State.Weather.Shower = true;
            RunUntilMinute(sim, 11 * 60 + 50);
            List<string> notes = new List<string>();
            sim.Events.Notice += delegate (string t) { notes.Add(t); };
            RunUntilMinute(sim, 12 * 60 + 1);
            Check("The shower starts on time and says so", sim.Raining && sim.Weather.Shower && notes.Exists(n => n.StartsWith("A rain shower rolls in")), sim.Clock.Text);
            Check("People duck in for the first 25 minutes", Near(sim.Weather.DuckUntil, sim.Weather.Start + 25, 0.2) && sim.Weather.Ducking(sim.Clock.Minute), F(sim.Weather.DuckUntil));
            double wNow = sim.WalkerFactor(), sNow = sim.StopChance();
            sim.State.Weather.On = false;
            double wDry = sim.WalkerFactor(), sDry = sim.StopChance();
            sim.State.Weather.On = true;
            Check("Ducking in: walkers x1.7 and stop chance x1.6 (same minute, dry vs shower)", Near(wNow / wDry, 1.7, 1e-9) && Near(sNow / sDry, 1.6, 1e-9), F(wNow / wDry) + " / " + F(sNow / sDry));
            RunUntilMinute(sim, 12 * 60 + 30);
            Check("After 25 minutes: walkers x0.7, no more ducking in", Near(sim.Weather.WalkerMultiplier(sim.Clock.Minute), 0.7, 1e-9) && !sim.Weather.Ducking(sim.Clock.Minute), "");
            RunUntilMinute(sim, 13 * 60 + 31);
            Check("The rain stops on time and says so", !sim.Raining && notes.Exists(n => n.StartsWith("The rain stops")), "");
            Check("A rain-forecast day does not change walkers on top of its x0.6", new Func<bool>(delegate
            {
                Weather f = new Weather();
                f.Plan(Catalog.Event("rain"), new Rng(3));
                f.On = true;
                return f.WalkerMultiplier(10 * 60) == 1.0;
            })(), "");

            // over many seeds a midday shower brings duck-ins, umbrellas and counts as rain
            int ducked = 0, umbrellas = 0, dryUmbrellas = 0, rainServed = 0, dayWithFive = 0;
            for (uint seed = 3010; seed < 3020; seed++)
            {
                Simulation s = FreshSim(seed);
                s.State.Weather.Start = 11 * 60 + 30;
                s.State.Weather.End = 13 * 60 + 30;
                s.State.Weather.Shower = true;
                s.Events.GuestSpawned += delegate (Guest g)
                {
                    if (g.Umbrella && !s.Raining) dryUmbrellas++;
                    if (g.Umbrella) umbrellas++;
                };
                RunDay(s, null);
                ducked += s.Stats.DuckedIn;
                rainServed += s.Stats.ServedRain;
                if (s.Stats.DuckedIn >= 5 && s.State.Progress.Earned("duck")) dayWithFive++;
                if (s.Stats.DuckedIn >= 5 && !s.State.Progress.Earned("duck")) dayWithFive = -100;
            }
            Check("A midday shower: guests duck in, and serving in the rain counts", ducked > 0 && rainServed > 0, ducked + " ducked, " + rainServed + " served in rain");
            Check("Umbrellas only while it rains", umbrellas > 0 && dryUmbrellas == 0, umbrellas + " umbrellas");
            Check("'Any port in a storm' is earned on a day with 5+ duck-ins", dayWithFive >= 0, dayWithFive + " days");

            Simulation a = FreshSim(3030);
            a.Stats.DuckedIn = 4; a.CheckProgressNow();
            bool no4 = !a.State.Progress.Earned("duck");
            a.Stats.DuckedIn = 5; a.CheckProgressNow();
            Check("'Any port in a storm' needs 5 duck-ins in one day", no4 && a.State.Progress.Earned("duck"), "");
        }

        private static void CheckWeatherFlow()
        {
            // the paper hints at tomorrow's shower; the plan carries over to the morning and into saves
            int hinted = 0, notHinted = 0, wrong = 0, carried = 0;
            for (uint seed = 3100; seed < 3160; seed++)
            {
                Simulation s = FreshSim(seed);
                RunDay(s, null);
                DayReport r = s.LastReport;
                NewsStory fc = Story(r, "Tomorrow");
                bool hint = fc != null && fc.Text.Contains(Newspaper.ShowerHint);
                if (r.ShowerTomorrow) { hinted++; if (!hint) wrong++; } else { notHinted++; if (hint) wrong++; }
                double start = s.State.NextWeather.Start, end = s.State.NextWeather.End;
                s.ClearOrder();
                s.StartNextDay();
                if (s.Weather.Start == start && s.Weather.End == end && !s.Raining) carried++;
            }
            Check("The paper's weather desk hints at a shower exactly when one is planned for tomorrow", hinted > 0 && notHinted > 0 && wrong == 0, hinted + " hints, " + wrong + " wrong");
            Check("Tomorrow's rain plan becomes today's plan at the next morning", carried == 60, carried + "/60");

            Func<string> fixedTime = delegate { return "2026-12-07T10:00:00Z"; };
            Simulation sim = FreshSim(3200);
            sim.State.Weather.Start = 12 * 60;
            sim.State.Weather.End = 14 * 60;
            sim.State.Weather.Shower = true;
            sim.State.LingeredYesterday = 4;
            SaveService svc = new SaveService(new MemorySaveStore(), fixedTime);
            SaveState snap = new SaveState();
            sim.State.Save(snap);
            SaveFile file = new SaveFile { State = snap };
            string json = svc.ToJson(file);
            Simulation loaded = Simulation.FromSave(svc.FromJson(json).State);
            Check("Weather and yesterday's lingerers are saved with the morning", loaded.Weather.Shower && loaded.Weather.Start == 12 * 60 && loaded.Weather.End == 14 * 60 && loaded.State.LingeredYesterday == 4 && json.Contains("\"weather\""), "");
            SaveState snap2 = new SaveState();
            loaded.State.Save(snap2);
            Check("Weather: save -> load -> save gives identical JSON", svc.ToJson(new SaveFile { State = snap2 }) == json, "");
            Simulation dry = FreshSim(3201);
            SaveState ds = new SaveState();
            dry.State.Save(ds);
            Check("A dry day writes no weather block", !svc.ToJson(new SaveFile { State = ds }).Contains("\"weather\""), "");
            string old = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":4,\"cash\":80}}";
            Simulation oldSim = Simulation.FromSave(svc.FromJson(old).State);
            Check("Old save without weather: dry day, no lingerers yesterday", !oldSim.Weather.AnyRainToday && oldSim.State.LingeredYesterday == 0, "");
            Simulation oldRain = Simulation.FromSave(svc.FromJson("{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":4,\"todayEvent\":\"rain\"}}").State);
            Check("Old save on a rain-forecast day: today's rain is planned on load", oldRain.Weather.AnyRainToday && !oldRain.Weather.Shower && oldRain.Weather.Start == 9 * 60, "");
            string silly = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":4,\"weather\":{\"start\":2000,\"end\":-5,\"shower\":true},\"lingeredYesterday\":-3}}";
            Simulation sillySim = Simulation.FromSave(svc.FromJson(silly).State);
            Check("Silly weather block: times kept inside the day, negatives clamped", sillySim.Weather.Start <= 24 * 60 && sillySim.Weather.End >= sillySim.Weather.Start && sillySim.State.LingeredYesterday == 0, "");
        }

        // ------------------------------------------------------------------ lingering

        private static double LingerShare(uint seed, bool raining, int stars, bool regularChat)
        {
            Simulation sim = FreshSim(seed);
            sim.Clock.Minute = 13 * 60;
            sim.State.Weather.On = raining;
            int stayed = 0, n = 2000;
            for (int i = 0; i < n; i++)
            {
                Guest g = SeatedGuest(sim, 0);
                if (regularChat) g.Regular = sim.State.Regulars.All[0];
                if (sim.TryLinger(g, stars)) stayed++;
                sim.FreeSeat(0);
                sim.GuestList.Remove(g);
            }
            return stayed / (double)n;
        }

        private static void CheckLingerRules()
        {
            double dry = LingerShare(3300, false, 3, false), wet = LingerShare(3301, true, 3, false), happy = LingerShare(3302, false, 4, false), chat = LingerShare(3303, false, 3, true);
            Check("Lingering after eating at a seat: about 25% (dry)", dry > 0.22 && dry < 0.28, F(dry));
            Check("...about 60% while it rains", wet > 0.56 && wet < 0.64, F(wet));
            Check("...+15% when they rated 4+", happy > 0.36 && happy < 0.44, F(happy));
            Check("...+20% for chat-loving regulars (afternoon, so no paper)", chat > 0.41 && chat < 0.49, F(chat));

            Simulation sim = FreshSim(3310);
            sim.Clock.Minute = 13 * 60;
            bool timesOk = true, rainOk = true, standOk = true;
            int extraSodas = 0, lingerers = 0;
            for (int i = 0; i < 400; i++)
            {
                sim.State.Weather.On = i % 2 == 1;
                Guest g = SeatedGuest(sim, 0);
                if (!sim.TryLinger(g, 5)) { sim.FreeSeat(0); sim.GuestList.Remove(g); continue; }
                double t = g.LingerTimer;
                if (i % 2 == 0 && (t < 14 - 1e-9 || t > 24 + 1e-9)) timesOk = false;
                if (i % 2 == 1 && (t < 14 * 1.6 - 1e-9 || t > 24 * 1.6 + 1e-9 || !g.RainLinger || g.LingerText != "Waiting out the rain")) rainOk = false;
                lingerers++;
                double cashBefore = sim.Cash;
                int sodaBefore = sim.State.Stock.Qty(Catalog.Soda);
                if (sim.State.Stock.Qty(Catalog.Soda) < 2) sim.State.Stock.Receive(Catalog.Soda, 10, 3, 6);
                sodaBefore = sim.State.Stock.Qty(Catalog.Soda);
                cashBefore = sim.Cash;
                for (int k = 0; k < 600 && g.State == GuestState.Lingering; k++) sim.TickLinger(g, 0.1);
                if (sim.State.Stock.Qty(Catalog.Soda) == sodaBefore - 1 && Near(sim.Cash - cashBefore, sim.State.Prices.Get(Catalog.Soda), 1e-9)) extraSodas++;
                if (g.State != GuestState.Leaving || g.SeatIndex != -1 || sim.IsSeatTaken(0)) standOk = false;
                sim.GuestList.Remove(g);
            }
            double soda = extraSodas / (double)Math.Max(1, lingerers);
            Check("Lingerers stay 14-24 s", timesOk, "");
            Check("In the rain they stay 1.6x longer, 'Waiting out the rain'", rainOk, "");
            Check("About 40% buy one more soda while lingering (and pay for it)", soda > 0.33 && soda < 0.47, F(soda));
            Check("When they are done they free the seat and walk off", standOk, "");
            Check("Lingerers are counted", sim.Stats.Lingered == lingerers && sim.Stats.ExtraSodas == extraSodas, sim.Stats.Lingered + " / " + lingerers);

            // Mrs. Okafor and the morning paper
            Simulation ok = FreshSim(3320);
            ok.Clock.Minute = 10 * 60 + 40;
            Guest mo = SeatedGuest(ok, 0);
            mo.Regular = ok.State.Regulars.All[0];
            bool always = true;
            for (int i = 0; i < 50 && always; i++)
            {
                mo.State = GuestState.EatingAtSeat;
                if (!ok.TryLinger(mo, 1) || !mo.ReadingPaper || mo.LingerTimer < 30 - 1e-9 || mo.LingerTimer > 40 + 1e-9) always = false;
            }
            Check("Mrs. Okafor before 12:30 always reads the paper for 30-40 s (even after a bad visit)", always, "");
            int notes = 0;
            for (int i = 0; i < ok.Stats.Comments.Count; i++) if (ok.Stats.Comments[i].Text.Contains("morning paper")) notes++;
            Check("...and the report notes it once", notes == 1, notes + " notes");
            ok.Clock.Minute = 12 * 60 + 31;
            mo.State = GuestState.EatingAtSeat;
            mo.ReadingPaper = false;
            bool after = ok.TryLinger(mo, 1);
            Check("After 12:30 she lingers like anyone else (no paper)", !after || !mo.ReadingPaper, "");

            // rain stops: rain lingerers leave soon
            Simulation rs = FreshSim(3330);
            rs.State.Weather.Start = 12 * 60; rs.State.Weather.End = 12 * 60 + 30; rs.State.Weather.Shower = true;
            RunUntilMinute(rs, 12 * 60 + 5);
            ClearStreet(rs);
            Guest wet1 = SeatedGuest(rs, 0);
            int guard = 0;
            while (!rs.TryLinger(wet1, 5) && guard++ < 200) { wet1.State = GuestState.EatingAtSeat; }
            wet1.LingerTimer = 30;
            RunUntilMinute(rs, 12 * 60 + 31);
            Check("When the rain stops, people who stayed for the rain leave within 2-6 s", wet1.State == GuestState.Lingering ? wet1.LingerTimer <= 6 + 1e-9 : true, F(wet1.LingerTimer));

            // the stop-chance boosts
            Simulation b = FreshSim(3340);
            b.Clock.Minute = 13 * 60;
            double base0 = b.CozyStopMultiplier();
            b.State.LingeredYesterday = 3;
            double y3 = b.CozyStopMultiplier();
            b.State.LingeredYesterday = 20;
            double y20 = b.CozyStopMultiplier();
            b.State.LingeredYesterday = 0;
            List<Guest> ls = new List<Guest>();
            for (int i = 0; i < 2; i++) { Guest g = SeatedGuest(b, i); g.State = GuestState.Lingering; ls.Add(g); }
            double now2 = b.CozyStopMultiplier();
            for (int i = 0; i < 4; i++) { Guest g = b.Ai.Spawn(); g.State = GuestState.Lingering; }
            double now6 = b.CozyStopMultiplier();
            Check("Stop chance: yesterday's lingerers +2% each (3 -> x1.06), max +15%", Near(base0, 1, 1e-9) && Near(y3, 1.06, 1e-9) && Near(y20, 1.15, 1e-9), F(y3) + " " + F(y20));
            Check("Stop chance: lingering now +6% each (2 -> x1.12), max +20%", Near(now2, 1.12, 1e-9) && Near(now6, 1.2, 1e-9), F(now2) + " " + F(now6));

            // real days: some guests linger, the report and tomorrow's boost
            int total = 0;
            bool carryOk = true;
            for (uint seed = 3350; seed < 3355; seed++)
            {
                Simulation d = FreshSim(seed);
                RunDay(d, null);
                total += d.LastReport.Lingered;
                if (d.State.LingeredYesterday != d.LastReport.Lingered) carryOk = false;
            }
            Check("Real days: guests linger at the tables and the report counts them", total > 0, total + " over 5 days");
            Check("Midnight remembers today's lingerers for tomorrow's boost", carryOk, "");
        }

        // ------------------------------------------------------------------ sing-along

        private static void CheckSingAlong()
        {
            Simulation s = FreshSim(3400);
            s.Clock.CloseMinute = 23 * 60;
            s.Clock.WantedCloseMinute = 23 * 60;
            SoldOutAll(s);   // nobody else sits down, so we control who is seated
            RunUntilMinute(s, 19 * 60);
            ClearStreet(s);
            RunUntilMinute(s, 21 * 60 + 15);
            bool notYet = !s.SingAlongOn && !s.Stats.SingAlong;
            Guest g = SeatedGuest(s, 0);
            List<string> notes = new List<string>();
            s.Events.Notice += delegate (string t) { notes.Add(t); };
            RunUntilMinute(s, 21 * 60 + 32);
            Check("No sing-along while nobody is seated", notYet, "");
            Check("Someone seated: the sing-along starts (retrying every 15 min)", s.SingAlongOn && s.Stats.SingAlong && notes.Exists(n => n.StartsWith("Evening sing-along")), s.Clock.Text);
            double startedAt = s.Clock.Minute;
            Check("During the sing-along: +0.4 ratings and x1.2 stop chance", Near(s.CozyRatingBonus(), 0.4, 1e-9) && Near(s.CozyStopMultiplier(), 1.2, 1e-9), F(s.CozyStopMultiplier()));
            g.State = GuestState.EatingAtSeat;
            bool stays = s.TryLinger(g, 1);
            double left = (21 * 60 + 15 + 45 - s.Clock.Minute) / Balance.Time.GameMinutesPerSimSecond;   // it started at 21:15 or later
            Check("Seated guests stay for the song (always linger, at least until it ends)", stays && g.LingerTimer >= left && g.LingerText == "Singing along", F(g.LingerTimer) + " >= " + F(left));
            s.State.Progress.Check(s);
            Check("'Sing-along' achievement earned", s.State.Progress.Earned("sing"), "");
            int songComments = 0;
            for (int i = 0; i < s.Stats.Comments.Count; i++) if (s.Stats.Comments[i].Text.StartsWith("Started a sing-along")) songComments++;
            Check("The report notes who started the song", songComments == 1, songComments + "");
            RunUntilMinute(s, 22 * 60 + 30);
            Check("It lasts 45 game minutes and happens once a day", !s.SingAlongOn && notes.FindAll(n => n.StartsWith("Evening sing-along")).Count == 1, "");

            Simulation late = FreshSim(3401);
            late.Clock.CloseMinute = 23 * 60 + 30;
            SoldOutAll(late);
            RunUntilMinute(late, 19 * 60);
            ClearStreet(late);
            RunUntilMinute(late, 22 * 60 + 50);
            ClearStreet(late);
            SeatedGuest(late, 0);
            RunUntilMinute(late, 23 * 60 + 20);
            Check("No sing-along after 22:45", !late.Stats.SingAlong, "");

            Simulation shut = FreshSim(3402);
            RunDay(shut, null);
            Check("A stand that closed at 17:00 never hosts one", !shut.Stats.SingAlong && !shut.LastReport.SingAlong, "");
        }

        private static void SoldOutAll(Simulation s)
        {
            string[] items = { Catalog.HotDog, Catalog.Fries, Catalog.Burger };
            for (int i = 0; i < items.Length; i++) while (s.State.Stock.Qty(items[i]) > 0) s.State.Stock.TakeOne(items[i]);
        }

        // ------------------------------------------------------------------ manager moments

        private static Simulation MomentSim(uint seed)
        {
            Simulation s = FreshSim(seed);
            RunUntilMinute(s, 13 * 60);
            AnswerLastAllowed(s);   // a moment that popped up on the way is answered first
            ClearStreet(s);
            return s;
        }

        private static void CheckMoments()
        {
            // eligibility
            Simulation e = FreshSim(3500);
            RunUntilMinute(e, 9 * 60 + 2);
            List<string> early = e.EligibleMoments();
            Check("Morning of day 1: no complaint yet (needs 3 served), no idea (no regular met), no late staff (nobody hired)",
                !early.Contains(MomentIds.Complaint) && !early.Contains(MomentIds.Idea) && !early.Contains(MomentIds.StaffLate) && early.Contains(MomentIds.Butcher) && early.Contains(MomentIds.Sweep) && early.Contains(MomentIds.Musician), string.Join(",", early.ToArray()));
            e.Stats.Served = 3;
            e.State.Regulars.All[1].Met = true;
            List<string> later = e.EligibleMoments();
            Check("After 3 served and meeting a regular: complaint and idea can come", later.Contains(MomentIds.Complaint) && later.Contains(MomentIds.Idea), "");
            e.State.Wallet.Cash = 5;
            Check("The butcher only comes when you have $12", !e.EligibleMoments().Contains(MomentIds.Butcher), "");
            e.Clock.Minute = 15 * 60 + 40;
            Check("The musician only comes with 90+ minutes before closing", !e.EligibleMoments().Contains(MomentIds.Musician), "");
            e.Clock.Minute = 13 * 60;
            Check("Offering a moment pauses the game until you answer", e.OfferMoment(MomentIds.Sweep) && e.PendingMoment != null && !e.OfferMoment(MomentIds.Butcher), "");
            Check("Never the same moment twice in a row", !e.EligibleMoments().Contains(MomentIds.Sweep), "");

            // staff running late
            Simulation l = MomentSim(3510);
            Employee hire = new Employee { Id = "e1", Name = "Theo", Quirk = "", Wage = 3, Cook = 3, Service = 3, Charm = 3 };
            l.State.Staff.People.Add(hire);
            l.SetShift(Stations.Counter, 14, "e1");
            l.SetShift(Stations.Counter, 15, "e1");
            l.Clock.Minute = 13 * 60 + 20;
            Check("Staff running late: offered for someone whose shift starts next hour", l.EligibleMoments().Contains(MomentIds.StaffLate) && l.OfferMoment(MomentIds.StaffLate) && l.PendingMoment.Subject == "e1", "");
            l.ChooseMoment(0);
            Check("'Take your time': starts 30 min late and is happier today", Near(hire.LateUntil, 14 * 60 + 30, 1e-9) && hire.HappyToday, F(hire.LateUntil));
            RunUntilMinute(l, 14 * 60 + 10);
            Crew c1 = l.CurrentCrew();
            RunUntilMinute(l, 14 * 60 + 35);
            Crew c2 = l.CurrentCrew();
            Check("...not at the stand until 14:30, then on the counter", c1.Helper == null && c2.Helper == hire, "");
            Check("A happy-day server adds +0.3 to ratings", Balance.Cozy.HappyDayRating == 0.3, "");
            Simulation onHour = MomentSim(3513);
            Employee h4 = new Employee { Id = "e4", Name = "Ada", Quirk = "", Wage = 3, Cook = 3, Service = 3, Charm = 3 };
            onHour.State.Staff.People.Add(h4);
            onHour.SetShift(Stations.Counter, 14, "e4");
            onHour.Clock.Minute = 13 * 60;
            onHour.OfferMoment(MomentIds.StaffLate);
            onHour.ChooseMoment(0);
            Check("A late text exactly on the hour still makes them 30 min late for next hour's shift", Near(h4.LateUntil, 14 * 60 + 30, 1e-9), F(h4.LateUntil));
            Simulation t = MomentSim(3511);
            Employee h2 = new Employee { Id = "e2", Name = "Jo", Quirk = "", Wage = 3, Cook = 3, Service = 3, Charm = 3 };
            t.State.Staff.People.Add(h2);
            t.SetShift(Stations.Counter, 14, "e2");
            t.Clock.Minute = 13 * 60 + 20;
            t.OfferMoment(MomentIds.StaffLate);
            double c0 = t.Cash;
            t.ChooseMoment(1);
            Check("'Pay for a taxi': $6, on time", Near(c0 - t.Cash, 6, 1e-9) && h2.LateUntil == 0 && !h2.HappyToday && Near(t.State.Ledger.Other, 6, 1e-9), "");
            Simulation solo = MomentSim(3512);
            Employee h3 = new Employee { Id = "e3", Name = "Kai", Quirk = "", Wage = 3, Cook = 3, Service = 3, Charm = 3 };
            solo.State.Staff.People.Add(h3);
            solo.SetShift(Stations.Grill, 17, "e3");
            solo.Clock.Minute = 16 * 60 + 20;
            solo.OfferMoment(MomentIds.StaffLate);
            solo.ChooseMoment(0);
            solo.Clock.Minute = 17 * 60 + 10;
            solo.State.Staff.UpdateLate(solo.Clock.Minute);
            Check("If the only person on shift is late, nobody serves until they arrive", solo.CurrentCrew().Lead == null, "");
            hire.LateUntil = 0;

            // complaint
            Simulation cp = MomentSim(3520);
            cp.Stats.Served = 3;
            int r0 = cp.Stats.Ratings.Count, soda0 = cp.State.Stock.Qty(Catalog.Soda);
            cp.OfferMoment(MomentIds.Complaint);
            cp.ChooseMoment(0);
            Check("Complaint, free soda: one soda, a 4-star rating", cp.State.Stock.Qty(Catalog.Soda) == soda0 - 1 && cp.Stats.Ratings.Count == r0 + 1 && cp.Stats.Ratings[cp.Stats.Ratings.Count - 1] == 4, "");
            double cash1 = cp.Cash;
            cp.OfferMoment(MomentIds.Butcher); cp.ChooseMoment(1);
            cp.OfferMoment(MomentIds.Complaint);
            cp.ChooseMoment(1);
            Check("Complaint, refund: the hot dog price back, a 5-star rating", Near(cash1 - cp.Cash, cp.State.Prices.Get(Catalog.HotDog), 1e-9) && cp.Stats.Ratings[cp.Stats.Ratings.Count - 1] == 5, "");
            cp.OfferMoment(MomentIds.Butcher); cp.ChooseMoment(1);
            cp.OfferMoment(MomentIds.Complaint);
            cp.ChooseMoment(2);
            Check("Complaint, shrug: free, a 1-star rating", cp.Stats.Ratings[cp.Stats.Ratings.Count - 1] == 1, "");
            double keep = cp.Cash;
            cp.State.Wallet.Cash = 1.0;
            cp.OfferMoment(MomentIds.Complaint);
            Check("Not enough cash: the refund is greyed out", cp.PendingMoment.Options[1].DisabledReason != null && !cp.ChooseMoment(1), "");
            cp.ChooseMoment(2);
            cp.State.Wallet.Cash = keep;
            cp.OfferMoment(MomentIds.Butcher); cp.ChooseMoment(1);
            while (cp.State.Stock.Qty(Catalog.Soda) > 0) cp.State.Stock.TakeOne(Catalog.Soda);
            cp.OfferMoment(MomentIds.Complaint);
            Check("No soda left: the free-soda choice is greyed out", cp.PendingMoment.Options[0].DisabledReason != null && !cp.ChooseMoment(0), "");
            cp.ChooseMoment(2);

            // butcher
            Simulation bu = MomentSim(3530);
            int dogs0 = bu.State.Stock.Qty(Catalog.HotDog);
            double bc = bu.Cash;
            bu.OfferMoment(MomentIds.Butcher);
            bu.ChooseMoment(0);
            Check("Butcher deal: $12 for 8 best-quality sausages", bu.State.Stock.Qty(Catalog.HotDog) == dogs0 + 8 && Near(bc - bu.Cash, 12, 1e-9), "");

            // musician
            Simulation mu = MomentSim(3540);
            double s0 = mu.CozyStopMultiplier();
            mu.OfferMoment(MomentIds.Musician);
            mu.ChooseMoment(0);
            Check("Musician: plays for 2 hours, x1.15 stop chance, no rating bonus without a tip", mu.MusicianPlaying && Near(mu.CozyStopMultiplier() / s0, 1.15, 1e-9) && mu.CozyRatingBonus() == 0, "");
            RunUntilMinute(mu, 15 * 60 + 1);
            Check("...gone after 2 hours", !mu.MusicianPlaying, "");
            Simulation tip = MomentSim(3541);
            double tc = tip.Cash;
            tip.OfferMoment(MomentIds.Musician);
            tip.ChooseMoment(1);
            Check("Musician with a $3 tip: guests rate +0.2", Near(tc - tip.Cash, 3, 1e-9) && Near(tip.CozyRatingBonus(), 0.2, 1e-9), "");

            // sweep
            Simulation sw = MomentSim(3550);
            sw.OfferMoment(MomentIds.Sweep);
            sw.ChooseMoment(0);
            Check("Kid sweeps for $3: +0.3 ratings for the rest of the day, not offered again today", sw.TablesTidy && Near(sw.CozyRatingBonus(), 0.3, 1e-9) && !sw.EligibleMoments().Contains(MomentIds.Sweep), "");
            sw.OfferMoment(MomentIds.Butcher); sw.ChooseMoment(1);
            Check("...still tidy at 23:59", new Func<bool>(delegate { sw.Clock.Minute = 23 * 60 + 59; return sw.TablesTidy; })(), "");
            Check("Tidy tables and a tipped musician together: +0.5", new Func<bool>(delegate
            {
                Simulation all = MomentSim(3551);
                all.OfferMoment(MomentIds.Sweep); all.ChooseMoment(0);
                all.OfferMoment(MomentIds.Musician); all.ChooseMoment(1);
                all.State.Clock.Minute = 13 * 60 + 5;
                return Near(all.CozyRatingBonus(), 0.5, 1e-9);
            })(), "");

            // regular's idea
            Simulation id = MomentSim(3560);
            Regular pip = id.State.Regulars.All[2];
            pip.Met = true;
            int h0 = pip.Hearts;
            id.OfferMoment(MomentIds.Idea);
            Check("A regular's idea: their wish in quotes", id.PendingMoment.Text.Contains("a student discount") && pip.Wished, id.PendingMoment.Text);
            id.ChooseMoment(0);
            Check("'Great idea': +1 heart, and they never ask again", pip.Hearts == h0 + 1 && !id.EligibleMoments().Contains(MomentIds.Idea), "");
            SaveState ss = new SaveState();
            id.State.Save(ss);
            Simulation idl = Simulation.FromSave(ss);
            Check("Who already shared their idea is saved", idl.State.Regulars.All[2].Wished && !idl.State.Regulars.All[0].Wished, "");

            // real days: moments come twice a day at most, in quiet moments, never the same twice in a row
            int shown = 0, kinds = 0, maxPerDay = 0;
            bool repeat = false, timesOk = true;
            HashSet<string> seen = new HashSet<string>();
            Simulation run = Simulation.NewGame(3570);
            run.EndTutorial();
            string last = "";
            BotState bot = new BotState();
            for (int d = 1; d <= 12 && !run.IsGameOver; d++)
            {
                BotBuy(run);
                int today = 0, ticks = 0;
                while (run.Phase == DayPhase.Open && ticks++ < 200000)
                {
                    Moment m = run.PendingMoment;
                    if (m != null)
                    {
                        shown++; today++;
                        if (m.Id == last) repeat = true;
                        last = m.Id;
                        seen.Add(m.Id);
                        if (run.Clock.Minute < 10.4 * 60 - 1e-6 || run.Clock.Closed) timesOk = false;
                        AnswerLastAllowed(run);
                        if (run.PendingMoment != null) run.ChooseMoment(m.Options.Count - 1);
                    }
                    run.Tick(0.1);
                    if (ticks % 10 == 0) BotBuy(run);
                }
                maxPerDay = Math.Max(maxPerDay, today);
                if (run.IsGameOver) break;
                BotRestock(run, bot);
                if (!run.StartNextDay()) { run.ClearOrder(); run.StartNextDay(); }
            }
            kinds = seen.Count;
            Check("12 days: moments appear (at most 2 a day, after 10:24, while open)", shown >= 8 && maxPerDay <= 2 && timesOk, shown + " moments, max " + maxPerDay + "/day");
            Check("...several different kinds, never the same twice in a row", kinds >= 4 && !repeat, kinds + " kinds: " + string.Join(",", new List<string>(seen).ToArray()));
        }

        // ------------------------------------------------------------------ tutorial

        private static void CheckTutorial()
        {
            Check("The tutorial has 11 steps (RULES §16)", Tutorial.Steps.Length == 11, "");
            Simulation s = Simulation.NewGame(3600);
            Tutorial t = s.Tutorial;
            Check("A new game starts with the tutorial on step 1", t.On && t.Step == 0 && t.Current.Title == "Meet your guests", "");

            RunUntilMinute(s, 9 * 60 + 5);
            Check("Nothing ticks by itself before you do the thing", t.Step == 0, "");
            int gid = -1;
            for (int i = 0; i < 2000 && gid < 0; i++) { s.Tick(0.1); if (s.Guests.Count > 0) gid = s.Guests[0].Id; }
            GuestCard card = s.InspectGuest(gid);
            s.Tick(0.6);
            Check("Step 1: clicking a guest shows a card and ticks the step", card != null && card.Title != null && card.Doing != null && t.Step == 1, t.Step + "");
            Check("A guest who is gone gives no card", s.InspectGuest(-5) == null, "");

            int guard = 0;
            while (s.State.LifetimeServed < 5 && s.Phase == DayPhase.Open && guard++ < 100000) s.Tick(0.1);
            s.Tick(0.6);
            Check("Step 2: serving 5 guests ticks it", t.Step == 2, t.Step + "");

            double p = s.State.Prices.Get(Catalog.HotDog);
            s.SetPrice(Catalog.HotDog, p);
            s.StepPrice(Catalog.Soda, 1);
            s.Tick(0.6);
            bool samePrice = t.Step == 2;
            s.StepPrice(Catalog.HotDog, 1);
            s.Tick(0.6);
            Check("Step 3: the same price or another item's price does not count, changing the hot dog does", samePrice && t.Step == 3, t.Step + "");

            s.NoteSpeedUsed();
            s.Tick(0.6);
            Check("Step 4: using a faster speed ticks it", t.Step == 4, "");

            string byDay = t.Current.TextFor(s);
            RunDay(s, null);
            Check("Step 5 says to wait by day and what to order at midnight", byDay.Contains("until the stand closes") && t.NightText(s) != null && t.NightText(s).Contains("Confirm restock"), byDay);
            s.ClearOrder();
            s.StartNextDay();
            s.Tick(0.6);
            bool noOrder = t.Step == 4;
            RunDay(s, null);
            s.SetPacks("bulk_hotdog", 1);
            s.StartNextDay();
            s.Tick(0.6);
            Check("Step 5: opening the next day with at least one pack ordered (not with an empty order)", noOrder && t.Step == 5, t.Step + "");

            s.RunAd("window");
            s.Tick(0.6);
            Check("Step 6: placing a job ad", t.Step == 6, t.Step + " " + s.AdBlockReason("window"));
            Check("Step 7 right after the ad: wait for tomorrow, no window to open", t.Current.TextFor(s).Contains("tomorrow morning") && t.Current.PanelFor(s) == null, t.Current.TextFor(s));

            Employee hire = new Employee { Id = "e1", Name = "Theo", Quirk = "", Wage = 3, Cook = 3, Service = 3, Charm = 3 };
            s.State.Staff.People.Add(hire);
            s.Tick(0.6);
            bool notScheduled = t.Step == 6 && t.Current.PanelFor(s) == "Hours" && t.Current.TextFor(s).Contains("Auto-fill");
            s.SetShiftRun(Stations.Grill, 17, 21, "e1");
            s.Tick(0.6);
            Check("Step 7: hired but not scheduled does not count; with a shift it does", notScheduled && t.Step == 7, t.Step + "");

            s.SetCloseHour(21);
            RunUntilMinute(s, 17 * 60 + 5);
            s.Tick(0.6);
            Check("Step 8: open with staff after 17:00", t.Step == 8, t.Step + " close " + s.Clock.CloseMinute);

            s.SetPrepAhead(Catalog.HotDog, true);
            s.Tick(0.6);
            Check("Step 9: hot dogs on Prep ahead", t.Step == 9, "");

            s.State.Wallet.Cash = Math.Max(s.Cash, 200);
            s.BuyUpgrade(Catalog.UpLemonade);
            s.Tick(0.6);
            Check("Step 10: buying the lemonade pitcher", t.Step == 10, "");

            bool finished = false;
            s.Events.TutorialFinished += delegate { finished = true; };
            double cash0 = s.Cash, rewards0 = s.State.Ledger.Rewards;
            s.State.Regulars.Greetings = 1;
            s.Tick(0.6);
            Check("Step 11: greeting a regular finishes the tutorial", !t.On && t.Step == 11 && t.Current == null, "");
            Check("Finishing pays $50 as a reward (not profit) and tells the screen to open Goals", finished && Near(s.Cash - cash0, 50, 0.25) && Near(s.State.Ledger.Rewards - rewards0, 50, 1e-9) && t.DoneDay == s.Day, F(s.Cash - cash0));

            // skip and end
            Simulation sk = Simulation.NewGame(3601);
            sk.SkipTutorialStep();
            Check("Skip step moves on without doing it", sk.Tutorial.Step == 1 && sk.Tutorial.On, "");
            double c0 = sk.Cash;
            bool fin = false;
            sk.Events.TutorialFinished += delegate { fin = true; };
            for (int i = 0; i < 10; i++) sk.SkipTutorialStep();
            Check("Skipping the last step still finishes it and pays $50", !sk.Tutorial.On && fin && Near(sk.Cash - c0, 50, 1e-9), "");
            Simulation en = Simulation.NewGame(3602);
            double c1 = en.Cash;
            en.EndTutorial();
            en.SkipTutorialStep();
            Check("End tutorial: off for good, no reward", !en.Tutorial.On && en.Tutorial.DoneDay == 0 && Near(en.Cash, c1, 1e-9), "");

            // several steps already done tick through at once
            Simulation many = Simulation.NewGame(3603);
            many.NoteSpeedUsed();
            many.State.Tutorial.Note(Tutorial.FlagInspect);
            many.State.LifetimeServed = 9;
            many.StepPrice(Catalog.HotDog, -1);
            many.Tick(0.6);
            Check("Steps you already did tick through one after another", many.Tutorial.Step == 4, many.Tutorial.Step + "");

            // saves
            Func<string> fixedTime = delegate { return "2026-12-07T10:00:00Z"; };
            SaveService svc = new SaveService(new MemorySaveStore(), fixedTime);
            many.Tutorial.Hidden = true;
            SaveState ss = new SaveState();
            many.State.Save(ss);
            string json = svc.ToJson(new SaveFile { State = ss });
            Simulation ld = Simulation.FromSave(svc.FromJson(json).State);
            Check("Tutorial saved: step, hidden card and what you already did", ld.Tutorial.On && ld.Tutorial.Step == 4 && ld.Tutorial.Hidden && ld.Tutorial.Has(Tutorial.FlagSpeed) && ld.Tutorial.Has(Tutorial.FlagPrice), "");
            SaveState ss2 = new SaveState();
            ld.State.Save(ss2);
            Check("Tutorial: save -> load -> save gives identical JSON", svc.ToJson(new SaveFile { State = ss2 }) == json, "");
            Simulation old1 = Simulation.FromSave(svc.FromJson("{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":1}}").State);
            Simulation old6 = Simulation.FromSave(svc.FromJson("{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":6}}").State);
            Check("Old save without a tutorial: on for day 1, off for a game already under way", old1.Tutorial.On && !old6.Tutorial.On, "");
            Simulation silly = Simulation.FromSave(svc.FromJson("{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":2,\"tutorial\":{\"on\":true,\"step\":99,\"flags\":[\"\",\"speed\"]}}}").State);
            Check("Silly tutorial block: step kept in range (and finished), empty flags dropped", !silly.Tutorial.On && silly.Tutorial.Step == 11, "");
        }
    }
}
