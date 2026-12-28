using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// The health inspector (step 2.5, spec docs/specs/2.5-health-inspector.md): an unannounced visit every 12-20 days once Chapter 2 is done,
    /// a score from cleanliness, messes, stale food and old stock, a grade sticker that nudges the stop chance, and a closing fine on a Fail.
    /// The visit is planned with its own dice (never the main Rng), so the rest of the game's random numbers are not disturbed.
    /// </summary>
    public sealed partial class Simulation
    {
        private bool _inspectorToday;       // a visit is still to come today (live; set in BeginMorning)
        private bool _closedByInspector;    // the inspector closed the stand today (live)

        // ---------- what the view can read ----------

        public InspectorState Inspector { get { return State.Inspector; } }
        /// <summary>The sticker: "" (none yet), "A", "B", "C" or "F".</summary>
        public string HealthGrade { get { return State.Inspector.Grade; } }
        /// <summary>The stand was closed by the inspector for the rest of today (the red CLOSED sign).</summary>
        public bool ClosedByInspector { get { return _closedByInspector; } }

        /// <summary>Tooltip text for the grade: "Health grade: A (stop chance x1.05). The inspector visits without warning."</summary>
        public string HealthGradeText()
        {
            string g = State.Inspector.Grade;
            if (g.Length == 0) return "";
            double m = InspectionResult.StopMultiplier(g);
            return "Health grade: " + InspectorState.GradeText(g) + " (stop chance ×" + m.ToString("0.0#", System.Globalization.CultureInfo.InvariantCulture) + "). The inspector visits without warning.";
        }

        /// <summary>The sticker's multiplier on the stop chance (1 before the first visit).</summary>
        internal double InspectorStopMultiplier() { return InspectionResult.StopMultiplier(State.Inspector.Grade); }

        // ---------- planning ----------

        /// <summary>Separate dice from the seed and the day, so the main game's random numbers are never used.</summary>
        private Rng InspectorDice(int day, uint salt)
        {
            unchecked { return new Rng(State.Rng.State ^ (uint)(day * 2246822519u) ^ salt); }
        }

        /// <summary>Plan the next visit 12-20 days after this day, at a random time between 11:00 and 16:00.</summary>
        private void InspectorPlan(int fromDay)
        {
            if (!Rules.Inspector) return;   // step 7.2: nothing is planned; the grade you have stays
            Rng rng = InspectorDice(fromDay, 0x7A3B1D55u);
            InspectorState ins = State.Inspector;
            ins.NextDay = fromDay + rng.Int(Balance.Inspector.MinGapDays, Balance.Inspector.MaxGapDays);
            if (Rules.InspectorEvery > 0) ins.NextDay = fromDay + Rules.InspectorEvery;   // step 7.3
            ins.NextMinute = rng.Int(Balance.Inspector.FromMinute, Balance.Inspector.ToMinute);
            ins.MovedSooner = false;
        }

        /// <summary>Chapter 2 is done and nothing is planned yet: plan the first visit.</summary>
        private void InspectorChapterCheck()
        {
            if (State.Inspector.NextDay == 0 && State.UnlockChapters >= Balance.Inspector.UnlockChapter) InspectorPlan(State.Day);
        }

        /// <summary>A cleanliness complaint or a used bad batch: a visit more than 8 days away comes 5-8 days from now. Once per planned visit.</summary>
        internal void InspectorSooner()
        {
            InspectorState ins = State.Inspector;
            if (Rules.InspectorEvery > 0 || ins.NextDay <= 0 || ins.MovedSooner || ins.NextDay - State.Day <= Balance.Inspector.SoonThresholdDays) return;
            Rng rng = InspectorDice(State.Day, 0x5C0FFEE1u);
            ins.NextDay = State.Day + rng.Int(Balance.Inspector.SoonMinDays, Balance.Inspector.SoonMaxDays);
            ins.MovedSooner = true;
        }

        /// <summary>Called in BeginMorning before the save snapshot: plan if due, and if today is the day make sure the stand is open at that time.</summary>
        private void InspectorMorning()
        {
            _inspectorToday = false;
            _closedByInspector = false;
            InspectorState ins = State.Inspector;
            if (!Rules.Inspector) { ins.NextDay = 0; ins.NextMinute = 0; ins.MovedSooner = false; return; }   // step 7.2
            InspectorChapterCheck();
            if (ins.NextDay <= 0) return;
            if (ins.NextDay < State.Day) ins.NextDay = State.Day;
            if (ins.NextDay != State.Day) return;
            GameClock clock = State.Clock;
            if (ins.NextMinute >= clock.OpenMinute && ins.NextMinute < clock.CloseMinute) _inspectorToday = true;
            else ins.NextDay = State.Day + 1;   // closed at that time: the next day the stand is open then
        }

        // ---------- the visit ----------

        internal void TickInspector()
        {
            if (!_inspectorToday || State.Clock.Closed || State.Clock.Minute < State.Inspector.NextMinute) return;
            _inspectorToday = false;
            SpawnInspector();
        }

        private void SpawnInspector()
        {
            Rng rng = InspectorDice(State.Day, 0x1B873593u);   // not the main Rng: the walk-in does not disturb anything else
            int dir = rng.Chance(0.5) ? 1 : -1;
            double z = Balance.Layout.LaneZ[rng.Int(0, Balance.Layout.LaneZ.Length - 1)];
            double x = dir > 0 ? -Balance.Layout.ExitX : Balance.Layout.ExitX;
            double spotX = Balance.Layout.StandSpotX + 0.8;
            Guest g = new Guest();
            g.Id = NextGuestId();
            g.IsInspector = true;
            g.Dir = dir;
            g.Pos = new Vec2(x, z);
            g.Heading = new Vec2(dir, 0);
            g.Speed = (Balance.Guests.WalkSpeedMin + Balance.Guests.WalkSpeedMax) * 0.5;
            g.Look = 0.5;
            g.PatienceLeft = g.MaxPatience = 1e9;
            g.State = GuestState.ToInspect;
            g.Path.Add(new Vec2(spotX, z));
            g.Path.Add(new Vec2(spotX, Balance.Layout.StandSpotZ));
            GuestList.Add(g);
            Events.RaiseGuestSpawned(g);
        }

        /// <summary>The inspector reaches the stand: the score is taken now.</summary>
        internal void InspectorArrived(Guest g)
        {
            InspectionResult res = ComputeInspection();
            InspectorState ins = State.Inspector;
            ins.Grade = res.Grade;
            if (Mode.Run != null) Mode.Run.AStreak = res.Grade == "A" ? Mode.Run.AStreak + 1 : 0;   // step 7.3
            ins.LastDay = State.Day;
            Stats.Inspection = res;
            if (res.Failed)
            {
                res.Fine = Balance.Inspector.Fine;
                Spend(res.Fine);   // counted as other spending
                Rng rng = InspectorDice(State.Day, 0x2545F491u);
                ins.NextDay = State.Day + Balance.Inspector.ReinspectDays;
                ins.NextMinute = rng.Int(Balance.Inspector.FromMinute, Balance.Inspector.ToMinute);
                ins.MovedSooner = false;
            }
            else InspectorPlan(State.Day);
            Say(g, res.Failed ? "Fail" : res.GradeLabel, 4.0);
            Events.RaiseNotice(res.Notice);
            if (res.Failed) CloseByInspector();
        }

        /// <summary>A Fail: the stand closes at once for the rest of the day. Guests in line leave; the one being served finishes.</summary>
        private void CloseByInspector()
        {
            GameClock clock = State.Clock;
            _closedByInspector = true;
            if (!clock.Closed)
            {
                clock.Closed = true;
                Events.RaiseClosingTime();
            }
            List<Guest> waiting = new List<Guest>();
            for (int i = 0; i < QueueList.Count; i++) if (QueueList[i] != Service.Current) waiting.Add(QueueList[i]);
            for (int i = 0; i < waiting.Count; i++)
            {
                Guest q = waiting[i];
                RemoveFromQueue(q);
                Say(q, "Closed by the health inspector", 3.0);
                Ai.Leave(q);
            }
            Events.RaiseNotice("The inspector closed the stand for the rest of the day. $" + Balance.Inspector.Fine.ToString("0") + " fine. The re-inspection is in " + Balance.Inspector.ReinspectDays + " days.");
        }

        /// <summary>The inspector is done standing around: walk off along their own side (no dice).</summary>
        internal void InspectorLeaves(Guest g)
        {
            g.State = GuestState.Leaving;
            g.EatTimer = 0;
            g.Path.Clear();
            g.Path.Add(new Vec2(g.Pos.X, Balance.Layout.LeaveZ));
            g.Path.Add(new Vec2(g.Dir > 0 ? Balance.Layout.ExitX : -Balance.Layout.ExitX, Balance.Layout.LaneZ[0]));
        }

        // ---------- the score ----------

        /// <summary>What an inspection would find right now (no side effects).</summary>
        public InspectionResult ComputeInspection()
        {
            InspectionResult r = new InspectionResult();
            double clean = State.Clean.Score;
            r.Cleanliness = clean;
            double score = clean;

            r.Messes = State.Clean.MessSeats.Count;
            double messPen = r.Messes * Balance.Inspector.MessPenalty;

            int staleCount = 0, staleMost = 0;
            List<string> staleParts = new List<string>();
            for (int i = 0; i < Warmer.ItemIds.Length; i++)
            {
                string id = Warmer.ItemIds[i];
                Tray t = State.Warmer.Get(id);
                int n = 0;
                for (int k = 0; k < t.Items.Count; k++) if (t.Items[k].Age >= FreshLimit(id)) n++;
                if (n == 0) continue;
                staleCount += n;
                staleParts.Add(n + " stale " + Tray.ItemWord(id, n != 1));
                if (n > staleMost) { staleMost = n; r.StaleItem = id; }
            }
            r.StalePortions = staleCount;
            double stalePen = Math.Min(Balance.Inspector.StaleMax, staleCount * Balance.Inspector.StalePenalty);

            int used = State.UsedBadBatchDay;
            r.BadBatch = used > 0 && State.Day - used >= 0 && State.Day - used <= Balance.Inspector.BadBatchDays;
            double badPen = r.BadBatch ? Balance.Inspector.BadBatchPenalty : 0.0;

            int old = 0;
            for (int i = 0; i < Catalog.Items.Length; i++) if (UsesCooler(Catalog.Items[i].Id)) old += State.Stock.Get(Catalog.Items[i].Id).QtyWithNights(Balance.Storage.UseTodayNights);
            for (int i = 0; i < Catalog.Extras.Length; i++) if (UsesCooler(Catalog.Extras[i].Id)) old += State.Stock.Get(Catalog.Extras[i].Id).QtyWithNights(Balance.Storage.UseTodayNights);
            for (int i = 0; i < Catalog.Ingredients.Length; i++) if (UsesCooler(Catalog.Ingredients[i].Id)) old += State.Stock.Get(Catalog.Ingredients[i].Id).QtyWithNights(Balance.Storage.UseTodayNights);
            r.OldStock = old > Balance.Inspector.OldStockPortions;
            double oldPen = r.OldStock ? Balance.Inspector.OldStockPenalty : 0.0;

            double petPen = PetInKitchen ? Balance.Pet.InspectorPenalty : 0.0;   // step 8.8
            score = score - messPen - stalePen - badPen - oldPen - petPen;
            r.Score = (int)Math.Round(Math.Max(0.0, Math.Min(100.0, score)));
            r.Grade = InspectionResult.GradeFor(r.Score);

            // the reasons, in report order
            if (clean < Balance.Clean.GoodFrom) r.Parts.Add("cleanliness " + (int)Math.Round(clean));
            if (r.Messes > 0) r.Parts.Add(r.Messes + (r.Messes == 1 ? " mess" : " messes"));
            r.Parts.AddRange(staleParts);
            if (r.BadBatch) r.Parts.Add("a bad batch used");
            if (r.OldStock) r.Parts.Add("old stock in the cooler");
            if (petPen > 0) r.Parts.Add("an animal in the kitchen");

            // the two biggest reasons for the notice
            List<KeyValuePair<double, string>> why = new List<KeyValuePair<double, string>>();
            double dirt = clean < Balance.Clean.GoodFrom ? 100.0 - clean : 0.0;
            if (dirt > 0) why.Add(new KeyValuePair<double, string>(dirt, clean < Balance.Clean.StickyFrom ? "a messy stand" : (clean < Balance.Clean.OkFrom ? "sticky tables" : "a little grime")));
            if (messPen > 0) why.Add(new KeyValuePair<double, string>(messPen, "spills on the tables"));
            if (stalePen > 0) why.Add(new KeyValuePair<double, string>(stalePen, "stale " + (r.StaleItem == Catalog.Fries ? "fries" : (r.StaleItem == Catalog.Burger ? "burgers" : "hot dogs")) + " in the warmer"));
            if (badPen > 0) why.Add(new KeyValuePair<double, string>(badPen, "the bad batch you used"));
            if (oldPen > 0) why.Add(new KeyValuePair<double, string>(oldPen, "old stock in the cooler"));
            if (petPen > 0) why.Add(new KeyValuePair<double, string>(petPen, "an animal in the kitchen"));
            for (int i = 0; i < why.Count; i++)   // stable sort, biggest first
                for (int j = i + 1; j < why.Count; j++)
                    if (why[j].Key > why[i].Key) { KeyValuePair<double, string> t = why[i]; why[i] = why[j]; why[j] = t; }
            if (why.Count == 1) r.Biggest = why[0].Value;
            else if (why.Count >= 2) r.Biggest = why[0].Value + " and " + why[1].Value;
            return r;
        }
    }
}
