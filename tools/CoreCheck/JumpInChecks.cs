using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Cafe.Core;
using Newtonsoft.Json.Linq;

namespace CoreCheck
{
    /// <summary>Checks for step 11.1 (rush hour). See docs/specs/11.1-rush-hour.md, section 6.</summary>
    internal static partial class Program
    {
        // ---------- the same game without a press ----------

        // worked out on the code as it was without step 11.1 (commit 43586f1, cities joined in)
        private const ulong JkHash = 13762863776370534650UL;

        /// <summary>10 days at the stand and 6 in a restaurant, every morning's and midnight's save and report. Uses nothing of step 11.1.</summary>
        private static string JkLog()
        {
            StringBuilder log = new StringBuilder();
            foreach (bool restaurant in new[] { false, true })
            {
                Simulation s = restaurant ? KResto(11100) : Simulation.NewGame(11101);
                s.EndTutorial();
                for (int d = 0; d < (restaurant ? 6 : 10); d++)
                {
                    Restock(s);
                    SiRun(s);
                    log.Append(s.LastReport.Served).Append(' ').Append(s.LastReport.Sales).Append(' ').Append(s.LastReport.AverageRating).Append(' ')
                       .Append(s.State.Rng.State).Append(' ').Append(SiNow(s)).Append('\n');
                    s.State.Wallet.Cash = Math.Max(s.Cash, 500);
                    s.ClearOrder();
                    s.StartNextDay();
                }
            }
            // step 11.3 added ten rare dishes to the price list of every save: leave them out, the rest must be the same
            string ids = string.Join("|", Catalog.Items.Where(d => d.FoundIn != null).Select(d => d.Id));
            string text = System.Text.RegularExpressions.Regex.Replace(log.ToString(), "\\r?\\n?\\s*\"(" + ids + ")\":\\s*(\\{[^{}]*\\}|[0-9.]+),", "");
            return System.Text.RegularExpressions.Regex.Replace(text, ",\\r?\\n?\\s*\"(" + ids + ")\":\\s*(\\{[^{}]*\\}|[0-9.]+)", "");
        }

        private static void CheckJumpInUnchanged()
        {
            ulong h = OwFnv(JkLog());
            Check("11.1: without a press, 16 days at the stand and in a restaurant are the same as before", h == JkHash, h + "UL");
        }

        // ---------- helpers ----------

        /// <summary>A quiet stand on day 3 at 12:00 with a helper-free relative and full shelves.</summary>
        private static Simulation JkStand(uint seed)
        {
            Simulation s = Simulation.NewGame(seed);
            s.EndTutorial();
            s.State.Day = 3;
            CQuietSky(s);
            Restock(s);
            s.State.Clock.Minute = 12 * 60;
            return s;
        }

        /// <summary>Put this many new guests in the line.</summary>
        private static void JkLine(Simulation s, int n)
        {
            for (int i = 0; i < n; i++)
            {
                Guest g = s.Ai.Spawn();
                g.State = GuestState.Queued;
                s.QueueList.Add(g);
                g.Slot = s.QueueList.Count - 1;
                g.Pos = Layout.QueueSpot(g.Slot);
                g.Path.Clear();
                g.AtSlot = true;
                g.PatienceLeft = 500;
            }
        }

        private static Simulation JkRushing(uint seed, bool easy = false)
        {
            Simulation s = JkStand(seed);
            s.JumpInEasy = easy;
            JkLine(s, 3);
            s.Tick(0.05);
            if (!s.StartJumpIn()) throw new Exception("no rush: " + s.Clock.Text + " " + s.Queue.Count);
            return s;
        }

        /// <summary>Tick until a game of this kind is on screen (others are left to the crew and dropped), with a line that never runs out.</summary>
        private static JumpInGame JkGame(Simulation s, JumpInKind kind)
        {
            for (int i = 0; i < 3000 && s.Phase == DayPhase.Open; i++)
            {
                JumpInGame g = s.JumpInGameNow;
                if (g != null && g.Kind == kind) return g;
                if (s.Queue.Count < 2) JkLine(s, 2);
                s.Tick(0.05);
            }
            return null;
        }

        /// <summary>Play the game on screen right.</summary>
        private static JumpInGrade? JkPerfect(Simulation s)
        {
            JumpInGame g = s.JumpInGameNow;
            if (g == null) return null;
            if (g.Kind == JumpInKind.Cook) return s.JumpInAct(JumpInKind.Cook, g.Target);
            if (g.Kind == JumpInKind.Serve) return s.JumpInAct(JumpInKind.Serve, g.Answer);
            s.JumpInAct(JumpInKind.Pour, -1);
            return s.JumpInAct(JumpInKind.Pour, g.Target);
        }

        private static JumpInGrade? JkPlay(Simulation s, JumpInGrade want)
        {
            JumpInGame g = s.JumpInGameNow;
            if (want == JumpInGrade.Perfect) return JkPerfect(s);
            double off = want == JumpInGrade.Miss ? 0.4 : g.Kind == JumpInKind.Cook ? 0.15 : 0.09;
            if (g.Kind == JumpInKind.Serve)
            {
                if (want == JumpInGrade.Miss) return s.JumpInAct(JumpInKind.Serve, (g.Answer + 1) % 4);
                g.Elapsed = Balance.JumpIn.ServePerfectSeconds + 0.2;
                return s.JumpInAct(JumpInKind.Serve, g.Answer);
            }
            if (g.Kind == JumpInKind.Pour) s.JumpInAct(JumpInKind.Pour, -1);
            return s.JumpInAct(g.Kind, g.Target + (g.Target + off > 1 ? -off : off));
        }

        // ---------- the checks ----------

        private static void CheckJumpInButton()
        {
            Simulation s = JkStand(11110);
            JkLine(s, 2);
            s.Tick(0.05);
            Check("11.1: two waiting guests show no button", !s.JumpInOffered && !s.StartJumpIn(), "");
            JkLine(s, 1);
            s.Tick(0.05);
            Check("11.1: three waiting guests at lunch do", s.JumpInOffered, "");
            s.QueueList.RemoveRange(1, s.QueueList.Count - 1);
            s.Tick(0.05);
            Check("11.1: ...and it stays until the band ends", s.JumpInOffered, "");
            s.State.Clock.Minute = 14 * 60;
            s.Tick(0.05);
            Check("11.1: gone at 14:00", !s.JumpInOffered, "");

            Simulation early = JkStand(11111);
            early.State.Day = 2;
            JkLine(early, 3); early.Tick(0.05);
            bool before = early.JumpInOffered;
            early.State.Tutorial.DoneDay = 2;
            Check("11.1: day 3, or the finished tutorial", !before && early.JumpInOffered, "");

            Simulation morning = JkStand(11112);
            morning.State.Clock.Minute = 10 * 60;
            JkLine(morning, 3); morning.Tick(0.05);
            Check("11.1: not outside lunch and dinner", !morning.JumpInOffered, "");

            Simulation ch = Simulation.NewChallenge(ChallengeCatalog.All[0], 11113, null);
            ch.EndTutorial();
            ch.State.Day += 5;
            ch.State.Clock.Minute = 12 * 60;
            Restock(ch);
            JkLine(ch, 4); ch.Tick(0.05);
            Check("11.1: off in a challenge", !ch.JumpInUnlocked && !ch.JumpInOffered && !ch.StartJumpIn(), "");
            Simulation box = Simulation.NewGame(11114, Modes.Sandbox, null);
            box.EndTutorial();
            box.State.Day += 3;
            Check("11.1: on in the sandbox", box.JumpInUnlocked, "");

            Simulation m = JkStand(11115);
            JkLine(m, 3); m.Tick(0.05);
            m.OfferMoment(MomentIds.RivalVisit);
            m.OfferRivalVisit();
            Check("11.1: with a moment open the button waits", m.PendingMoment != null && !m.JumpInOffered, "");
        }

        private static void CheckJumpInResults()
        {
            foreach (JumpInKind kind in new[] { JumpInKind.Cook, JumpInKind.Pour, JumpInKind.Serve })
            {
                foreach (JumpInGrade want in new[] { JumpInGrade.Perfect, JumpInGrade.Good, JumpInGrade.Miss })
                {
                    Simulation s = JkRushing(11120);
                    JumpInGame g = null;
                    double left = 0;
                    // a guest with a drink comes along soon
                    for (int i = 0; i < 40 && (g == null || left <= 0.06); i++)
                    {
                        g = JkGame(s, kind);
                        left = g != null && s.ServiceLine.CurrentGuestId == g.GuestId ? s.ServiceLine.TimeLeft : 0;
                        if (left <= 0.06) { s.Tick(3.0 < g.Window ? 0.1 : 0.1); if (s.JumpInGameNow == g) JkPlay(s, JumpInGrade.Miss); }
                    }
                    ServicePhase phase = s.ServiceLine.Phase;
                    JumpInGrade? got = JkPlay(s, want);
                    double after = s.ServiceLine.TimeLeft;
                    double expect = want == JumpInGrade.Perfect ? 0 : want == JumpInGrade.Good ? left / 2 : left;
                    Check("11.1: " + kind + " " + want + ": the step goes " + (want == JumpInGrade.Perfect ? "at once" : want == JumpInGrade.Good ? "half" : "as before"),
                        got == want && s.ServiceLine.Phase == phase && Near(after, expect, 1e-9), got + " " + F(left) + " -> " + F(after));
                }
            }
            Simulation e = JkRushing(11121, true);
            JumpInGame c = JkGame(e, JumpInKind.Cook);
            Check("11.1: easier timing: the zones are twice as wide", e.JumpInAct(JumpInKind.Cook, c.Target + (c.Target < 0.5 ? 0.11 : -0.11)) == JumpInGrade.Perfect, "");

            Simulation t = JkRushing(11122);
            c = JkGame(t, JumpInKind.Cook);
            for (int i = 0; i < 200 && t.JumpInGameNow == c; i++) t.Tick(0.05);
            Check("11.1: nothing pressed: the game goes away, a miss", t.JumpInGameNow != c && c.Elapsed >= c.Window - 0.06 && t.JumpIn.Streak == 0, F(c.Elapsed) + " of " + F(c.Window));
            c = JkGame(t, JumpInKind.Pour);
            t.JumpInAct(JumpInKind.Pour, -1);
            for (int i = 0; i < 31; i++) t.Tick(0.05);
            bool holding = t.JumpInGameNow == c;
            for (int i = 0; i < 2; i++) t.Tick(0.05);
            Check("11.1: a pour held to the brim is judged by itself after 1.6 s", holding && t.JumpInGameNow != c && t.JumpIn.LastWord == "Missed", F(c.Elapsed));

            Simulation d = JkRushing(11120), d2 = JkRushing(11120);
            JumpInGame a = JkGame(d, JumpInKind.Serve), b = JkGame(d2, JumpInKind.Serve);
            Check("11.1: four different dishes, one of them theirs, from own dice", a.Choices.Length == 4 && a.Choices.Distinct().Count() == 4 && a.Choices.SequenceEqual(b.Choices) && a.Answer == b.Answer && d.State.Rng.State == d2.State.Rng.State, string.Join(",", a.Choices));

            // step 12.4: the view gets the dish of every step, for its picture
            Simulation p = JkRushing(11120);
            JumpInGame cook = JkGame(p, JumpInKind.Cook), pour = JkGame(p, JumpInKind.Pour), serve = JkGame(p, JumpInKind.Serve);
            Check("12.4: DishId: cook the dish, pour the drink, serve the right one of the four",
                cook.DishId != null && Catalog.Item(cook.DishId) != null && pour.DishId != null && Catalog.Item(pour.DishId).IsDrink && serve.DishId == serve.Choices[serve.Answer],
                cook.DishId + " " + pour.DishId + " " + serve.DishId);
        }

        private static void CheckJumpInNeverSlower()
        {
            // the same morning three times: not pressed, rushed and ignored, rushed and played perfectly
            List<double>[] served = new List<double>[3];
            Simulation[] sims = new Simulation[3];
            for (int k = 0; k < 3; k++)
            {
                Simulation s = JkStand(11130);
                s.State.Rng.State = 5;
                JkLine(s, 4);
                s.Tick(0.05);
                if (k > 0 && !s.StartJumpIn()) throw new Exception("no rush");
                List<double> at = new List<double>();
                s.Events.Served += (g, bill) => at.Add(s.State.Clock.Minute);
                for (int i = 0; i < 1100; i++) { if (k == 2) JkPerfect(s); s.Tick(0.05); }
                served[k] = at;
                sims[k] = s;
            }
            Check("11.1: ignored, the games change nothing: same guests served at the same times, same dice, same money",
                served[0].SequenceEqual(served[1]) && sims[0].State.Rng.State == sims[1].State.Rng.State && Near(sims[0].Cash, sims[1].Cash, 1e-9), served[0].Count + " " + served[1].Count);
            Check("11.1: played perfectly, nobody is served later than by the crew alone",
                served[2].Count >= served[0].Count && served[2].Count > 0 && served[2].Zip(served[0], (x, y) => x <= y + 1e-9).All(x => x), served[2].Count + " against " + served[0].Count);
        }

        private static void CheckJumpInTipsAndGrade()
        {
            Simulation s = JkRushing(11140);
            double sales = 0, worst = 0;
            int orders = 0;
            s.Events.Served += (g, bill) => sales += bill;
            for (int i = 0; i < 1500 && s.JumpInRunning; i++)
            {
                if (s.Queue.Count < 2) JkLine(s, 2);
                double tips = s.State.Ledger.Tips, before = s.State.Ledger.Sales;
                JkPerfect(s);
                s.Tick(0.05);
                double tip = s.State.Ledger.Tips - tips, bill = s.State.Ledger.Sales - before;
                if (tip > 0 && bill > 0) { worst = Math.Max(worst, tip / bill); orders++; }
            }
            double share = s.State.Ledger.Tips / s.State.Ledger.Sales;
            double low = Balance.JumpIn.PerfectTip, cap = low * (1 + Balance.JumpIn.StreakMax);
            Check("11.1: perfect tips stay between the perfect share and the cap (share x 1.5)", share > low && share <= cap + 1e-4 && worst <= cap + 0.002, F(share) + " " + F(worst) + " " + orders);
            Check("11.1: tips are money of their own: cash, ledger, the profit of the day", s.State.Ledger.Tips > 0 && Near(s.ProfitToday, s.State.Ledger.Sales + s.State.Ledger.Tips, 1e-6), F(s.ProfitToday));
            JumpInRun r = s.JumpInResultNow;
            Check("11.1: 90 game minutes, then the card with grade A; the game waits", r != null && r.Over && r.Grade == "A" && Near(s.State.Clock.Minute, 12 * 60 + 90, 1.0) && s.Asking && r.Helped > 0 && r.BestStreak >= 5, s.State.Clock.Text + " " + (r == null ? "" : r.Grade + " " + r.BestStreak));
            double min = s.State.Clock.Minute;
            s.Advance(0.5);
            bool waited = s.State.Clock.Minute == min;
            s.CloseJumpInResult();
            s.Advance(0.5);
            Check("11.1: Continue goes on", waited && s.State.Clock.Minute > min && s.JumpInResultNow == null, "");
            JkLine(s, 3); s.Tick(0.05);
            Check("11.1: once per band", !s.JumpInOffered && !s.StartJumpIn(), "");
            s.State.Clock.WantedCloseMinute = s.State.Clock.CloseMinute = 22 * 60;
            s.State.Clock.Minute = 17 * 60 + 1;
            JkLine(s, 3); s.Tick(0.05);
            Check("11.1: dinner has its own", s.StartJumpIn() && s.State.JumpIn.Bands == 3, "");
            s.StopJumpIn();
            Check("11.1: stopped before any game: no card, no grade", s.JumpInResultNow == null && !s.JumpInRunning, "");
            SiRun(s);
            Check("11.1: the day report: one line, and Trends counts the tips in sales", s.LastReport.RushLine == "Rush hour: grade A, " + Simulation.Dollars(s.LastReport.Tips) + " tips" && s.LastReport.Tips > 0
                && Near(s.State.Trends.Days.Last().Sales, s.LastReport.Sales + s.LastReport.Tips, 1e-6), s.LastReport.RushLine);

            // a free meal tips on the menu price
            Simulation f = JkRushing(11141);
            Guest first = null;
            JkGame(f, JumpInKind.Cook);
            first = f.ServiceLine.CurrentGuestId < 0 ? null : f.Guests.First(g => g.Id == f.ServiceLine.CurrentGuestId);
            first.Free = true;
            double cash = f.Cash;
            for (int i = 0; i < 600 && f.State.Ledger.Tips <= 0; i++) { JkPerfect(f); f.Tick(0.05); }
            Check("11.1: a free meal can still tip", f.State.Ledger.Tips > 0 && f.State.Ledger.Sales == 0 && Near(f.Cash - cash, f.State.Ledger.Tips, 1e-9), F(f.State.Ledger.Tips));
        }

        private static void CheckJumpInRatingAndMorale()
        {
            Simulation s = JkRushing(11150);
            Employee a = SfHand(s, "emp1", "Ana");
            a.Morale = 60;
            SfShift(s, a, 1, 9, 18);
            Guest first = null;
            for (int i = 0; i < 400; i++)
            {
                if (first == null && s.ServiceLine.CurrentGuestId >= 0) first = s.Guests.First(g => g.Id == s.ServiceLine.CurrentGuestId);
                if (s.Queue.Count < 2) JkLine(s, 2);
                JkPerfect(s);
                s.Tick(0.05);
            }
            List<RatingReason> why = new List<RatingReason>();
            double bonus = s.JumpInRatingBonus(first, why);
            Check("11.1: every step good: +0.3, \"Quick and friendly\"", Near(bonus, 0.3, 1e-9) && why.Count == 1 && why[0].Text == "Quick and friendly", F(bonus));
            first.Jump.Missed = true;
            Check("11.1: one miss and there is no rating bonus", s.JumpInRatingBonus(first, why) == 0 && s.JumpInRatingBonus(new Guest(), why) == 0, "");
            s.StopJumpIn();
            Check("11.1: Stop keeps what you earned; grade A: the crew on duty +2 morale", s.JumpInResultNow.Grade == "A" && s.JumpInResultNow.Tips > 0 && a.Morale == 62, a.Morale.ToString());
            s.CloseJumpInResult();
            s.State.Clock.CloseMinute = 22 * 60;
            s.State.Clock.Minute = 17 * 60 + 1;
            JkLine(s, 3); s.Tick(0.05);
            s.StartJumpIn();
            for (int i = 0; i < 300; i++) { if (s.Queue.Count < 2) JkLine(s, 2); JkPerfect(s); s.Tick(0.05); }
            s.StopJumpIn();
            Check("11.1: ...once a day", s.JumpInResultNow.Grade == "A" && a.Morale == 62, a.Morale.ToString());
        }

        private static void CheckJumpInEnds()
        {
            Simulation s = JkRushing(11160);
            s.State.Clock.CloseMinute = 12 * 60 + 5;
            for (int i = 0; i < 100; i++) s.Tick(0.05);
            Check("11.1: ends at closing time", !s.JumpInRunning && s.State.Clock.Closed, "");

            Simulation o = JkRushing(11161);
            JkGame(o, JumpInKind.Cook);
            o.State.Stock.Get(Catalog.HotDog).Qty = 0;
            for (int i = 0; i < 400; i++) o.Tick(0.05);
            Check("11.1: ends when the food is gone", !o.JumpInRunning && !o.FoodLeft(), "");

            Simulation g = JkRushing(11162);
            JumpInGame q = JkGame(g, JumpInKind.Cook);
            Guest gone = g.Guests.First(x => x.Id == q.GuestId);
            g.Ai.Leave(gone);
            g.ServiceLine.Drop(gone);
            g.RemoveFromQueue(gone);
            g.Tick(0.05);
            Check("11.1: a guest who leaves takes their game with them: no score, no tip", g.JumpInGameNow != q && g.JumpInRunning && g.State.Ledger.Tips == 0 && gone.Jump.Games == 0 && gone.Jump.Pending == 0, "");

            Simulation mid = JkRushing(11163);
            JkGame(mid, JumpInKind.Cook);
            JkPerfect(mid);
            mid.State.Clock.Minute = 1439.9;
            mid.Tick(0.1);
            Check("11.1: midnight ends a running rush, no card over the report", mid.Phase == DayPhase.Midnight && !mid.JumpInRunning && mid.JumpInResultNow == null, "");
        }

        private static void CheckJumpInRestaurant()
        {
            // two windows: only window 1 gets games, window 2 keeps its pace
            Simulation s = WResto(11170, true);
            WStaff(s, "w1", Stations.Grill);
            WStaff(s, "w2", Stations.Grill2);
            WStaff(s, "w3", Stations.Counter2);
            s.State.Day = 5;
            CQuietSky(s);
            s.State.Clock.Minute = 12 * 60;
            s.State.Staff.UpdateFactors(12, s.State.Clock.OpenMinute / 60, s.HasFryer);
            JkLine(s, 4);
            s.Tick(0.05);
            if (!s.StartJumpIn()) throw new Exception("no rush at the restaurant");
            bool onlyOne = true, second = false;
            for (int i = 0; i < 600 && s.JumpInRunning; i++)
            {
                if (s.Queue.Count < 3) JkLine(s, 3);
                JumpInGame g = s.JumpInGameNow;
                if (g != null && s.ServiceLine2 != null && s.ServiceLine2.CurrentGuestId == g.GuestId) onlyOne = false;
                if (s.ServiceLine2 != null && s.ServiceLine2.CurrentGuestId >= 0) second = true;
                JkPerfect(s);
                s.Tick(0.05);
            }
            Check("11.1: with two windows you help at window 1 only", onlyOne && second && s.State.Ledger.Tips > 0, F(s.State.Ledger.Tips));

            // a table's ticket: cook (and pour), never a hand-off
            Simulation t = WResto(11171, false);
            WStaff(t, "w1", Stations.Grill);
            WStaff(t, "w4", Stations.Waiter1);
            t.State.Day = 5;
            CQuietSky(t);
            t.State.Clock.Minute = 12 * 60;
            t.State.Staff.UpdateFactors(12, t.State.Clock.OpenMinute / 60, t.HasFryer);
            JkLine(t, 3);
            t.Tick(0.05);
            if (!t.StartJumpIn()) throw new Exception("no rush with tables");
            Dictionary<int, List<JumpInKind>> ticketGames = new Dictionary<int, List<JumpInKind>>();
            for (int i = 0; i < 1100 && t.JumpInRunning; i++)
            {
                JumpInGame g = t.JumpInGameNow;
                if (g != null && t.Guests.Any(x => x.Id == g.GuestId && x.OnTicket))
                {
                    if (!ticketGames.ContainsKey(g.GuestId)) ticketGames[g.GuestId] = new List<JumpInKind>();
                    ticketGames[g.GuestId].Add(g.Kind);
                }
                JkPerfect(t);
                t.Tick(0.05);
            }
            Check("11.1: table tickets have no hand-off game", ticketGames.Count > 0 && ticketGames.Values.All(l => !l.Contains(JumpInKind.Serve)), ticketGames.Count + " tickets");

            // a delivery: no serve game
            Simulation d = DSim(11172);
            d.State.Day = 5;
            d.State.Clock.Minute = 12 * 60;
            d.QueueList.Clear();
            JkLine(d, 3);
            d.Tick(0.05);
            if (!d.StartJumpIn()) throw new Exception("no rush with delivery");
            d.QueueList.Clear();
            Guest courier = d.Ai.Spawn();
            courier.Delivery = true;
            d.ServiceLine.RollOrder(courier, d.CurrentCrew().Lead, d.CurrentCrew().Lead);
            courier.State = GuestState.Queued; courier.Slot = 0; courier.Pos = Layout.QueueSpot(0); courier.Path.Clear(); courier.AtSlot = true; courier.PatienceLeft = 500;
            courier.OnTicket = true;
            courier.TicketAt = 0;
            d._tickets.Add(courier);
            List<JumpInKind> packed = new List<JumpInKind>();
            JumpInGame last = null;
            for (int i = 0; i < 600; i++)
            {
                JumpInGame g = d.JumpInGameNow;
                if (g != null && g != last && g.GuestId == courier.Id) { last = g; packed.Add(g.Kind); }
                JkPerfect(d);
                d.Tick(0.05);
                d.State.Clock.Closed = false;
            }
            Check("11.1: a delivery has no serve game", packed.Count > 0 && !packed.Contains(JumpInKind.Serve), string.Join(",", packed));
        }

        private static void CheckJumpInCity()
        {
            foreach (string street in new[] { "boardwalk", World.Streets(World.Kirabashi)[0].Id })
            {
                Simulation s = WoIn(11190, street);
                WoOn(s, s.State.Day);
                CQuietSky(s);
                Restock(s);
                s.State.Staff.UpdateFactors(12, s.State.Clock.OpenMinute / 60, s.HasFryer);
                JkLine(s, 3);
                s.Tick(0.05);
                bool started = s.StartJumpIn();
                for (int i = 0; i < 500 && s.JumpInRunning; i++) { if (s.Queue.Count < 2) JkLine(s, 2); JkPerfect(s); s.Tick(0.05); }
                Check("11.1: works in a city restaurant (" + street + "): games, tips, grade", started && s.State.Ledger.Tips > 0, started + " " + F(s.State.Ledger.Tips) + " " + s.State.City.Here);
            }
        }

        private static void CheckJumpInSaves()
        {
            Simulation s = JkStand(11180);
            Check("11.1: nothing rushed, nothing saved", !SiNow(s).Contains("jumpIn"), "");
            s = JkRushing(11180);
            JkGame(s, JumpInKind.Cook);
            bool hint = s.JumpInGameNow.Hint;
            JkPerfect(s);
            JumpInGame again = JkGame(s, JumpInKind.Cook);
            Check("11.1: the hint is shown the first time only", hint && again != null && !again.Hint, "");
            s.StopJumpIn();
            Simulation t = SiLoad(SiNow(s));
            Check("11.1: save and load keep day, band, grade and hints; nothing of the running rush", t.State.JumpIn.Day == 3 && t.State.JumpIn.Bands == 1 && t.State.JumpIn.Grade == s.State.JumpIn.Grade && t.State.JumpIn.Grade > 0 && (t.State.JumpIn.Hints & 1) == 1 && !t.JumpInRunning && t.JumpInResultNow == null, SiNow(t).Length.ToString());
            SaveState bad = new SaveState();
            s.State.Save(bad);
            bad.JumpIn = JToken.Parse("{\"day\":999,\"bands\":77,\"grade\":-4,\"hints\":1e30}");
            t = Simulation.FromSave(bad);
            Check("11.1: silly values are dropped", t.State.JumpIn.Day == 0 && t.State.JumpIn.Bands == 0 && t.State.JumpIn.Grade == 0 && t.State.JumpIn.Hints == 0, "");
            bad.JumpIn = JToken.Parse("\"nonsense\"");
            Check("11.1: ...and a broken block too", Simulation.FromSave(bad).State.JumpIn.Day == 0, "");
        }
    }
}
