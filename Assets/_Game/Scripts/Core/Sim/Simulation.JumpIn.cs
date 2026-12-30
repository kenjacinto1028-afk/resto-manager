using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>The three timing games of a rush hour.</summary>
    public enum JumpInKind { Cook, Pour, Serve }

    public enum JumpInGrade { Miss, Good, Perfect }

    /// <summary>One timing game. The view draws <see cref="Marker"/> or <see cref="Fill"/> and sends them back through <see cref="Simulation.JumpInAct"/>.</summary>
    public sealed class JumpInGame
    {
        public JumpInKind Kind { get; internal set; }
        public int GuestId { get; internal set; }
        /// <summary>Who and what, for the left side of the panel.</summary>
        public string GuestName { get; internal set; }
        public string OrderText { get; internal set; }
        /// <summary>The dish or drink this step is about, for the picture.</summary>
        public string DishId { get; internal set; }
        /// <summary>Seconds since the game came on screen, and how long it stays.</summary>
        public double Elapsed { get; internal set; }
        public double Window { get; internal set; }
        /// <summary>Cook: the middle of the green zone. Pour: the line. Both 0..1.</summary>
        public double Target { get; internal set; }
        /// <summary>Serve: four dishes, one of them theirs.</summary>
        public string[] Choices { get; internal set; }
        public bool Holding { get; internal set; }
        /// <summary>The first time this kind of game is played: show its hint.</summary>
        public bool Hint { get; internal set; }

        internal int Answer;
        internal double HoldAt;
        internal bool Active;
        internal Guest Guest;
        internal ServicePhase Phase;
        internal int Number;

        /// <summary>Cook: where the marker is, 0..1, there and back.</summary>
        public double Marker
        {
            get
            {
                double t = (Elapsed / Balance.JumpIn.SweepSeconds) % 2.0;
                return t <= 1.0 ? t : 2.0 - t;
            }
        }

        /// <summary>Pour: how full the glass is, 0..1.</summary>
        public double Fill { get { return Holding ? Math.Min(1.0, (Elapsed - HoldAt) / Balance.JumpIn.SweepSeconds) : 0.0; } }
    }

    /// <summary>One rush hour: live while it runs, then the result card.</summary>
    public sealed class JumpInRun
    {
        public bool Over { get; internal set; }
        public int Streak { get; internal set; }
        public int BestStreak { get; internal set; }
        public double Tips { get; internal set; }
        /// <summary>Orders you did at least one step of well.</summary>
        public int Helped { get; internal set; }
        public int Games { get; internal set; }
        public int Points { get; internal set; }
        /// <summary>Game minutes left of the 90.</summary>
        public double MinutesLeft { get; internal set; }
        public string Grade { get; internal set; }
        /// <summary>"Perfect!", "Good" or "Missed" for the last game, and how many seconds ago.</summary>
        public string LastWord { get; internal set; }
        public double LastWordAge { get; internal set; }

        internal double StartMinute;
        internal int Band, Count;
    }

    /// <summary>What your games did for one guest's order: paid out as a tip when the order is paid.</summary>
    internal sealed class JumpInOrder
    {
        public JumpInRun Run;
        public int Games, Pending;
        public double Share;
        public bool Missed, Paid, Tipped, Helped;
        public double Base;
    }

    /// <summary>
    /// Step 11.1 (spec docs/specs/11.1-rush-hour.md): rush hour. You help at window 1 with three small timing games. It never makes a step
    /// slower than the crew would: the games run beside the crew's own step and only shorten it. Nothing here draws from the main dice and
    /// nothing changes until <see cref="StartJumpIn"/> is pressed.
    /// </summary>
    public sealed partial class Simulation
    {
        private JumpInRun _jump, _jumpResult;
        private readonly List<JumpInGame> _jumpQueue = new List<JumpInGame>();
        private Guest _jumpSeen;
        private ServicePhase _jumpSeenPhase;
        private bool _jumpOffered;
        private int _jumpOfferBand;

        /// <summary>"Easier timing" from Settings: all zones twice as wide, same rewards. Not part of the save.</summary>
        public bool JumpInEasy { get; set; }

        public bool JumpInRunning { get { return _jump != null && !_jump.Over; } }
        /// <summary>The running rush, or null.</summary>
        public JumpInRun JumpIn { get { return JumpInRunning ? _jump : null; } }
        /// <summary>The finished rush's card (the game waits), or null.</summary>
        public JumpInRun JumpInResultNow { get { return _jumpResult; } }
        /// <summary>The game on screen, or null.</summary>
        public JumpInGame JumpInGameNow { get { return JumpInRunning && _jumpQueue.Count > 0 && _jumpQueue[0].Active ? _jumpQueue[0] : null; } }

        /// <summary>Show the "Jump in" button.</summary>
        public bool JumpInOffered { get { return _jumpOffered && _jumpOfferBand == JumpInBand() && CanStartJumpIn(); } }

        private int JumpInBand()
        {
            double m = State.Clock.Minute;
            if (m >= Balance.JumpIn.LunchFrom && m < Balance.JumpIn.LunchUntil) return 1;
            return m >= Balance.JumpIn.DinnerFrom && m < Balance.JumpIn.DinnerUntil ? 2 : 0;
        }

        /// <summary>Is rush hour part of this game yet?</summary>
        public bool JumpInUnlocked { get { return !State.Mode.IsChallenge && (State.Tutorial.DoneDay > 0 || State.DaysPlayed >= Balance.JumpIn.FromDay); } }

        private bool CanStartJumpIn()
        {
            int band = JumpInBand();
            if (band == 0 || !JumpInUnlocked || JumpInRunning || Phase != DayPhase.Open || State.Clock.Closed || Asking) return false;
            if (State.JumpIn.Day == State.Day && (State.JumpIn.Bands & band) != 0) return false;
            return StandClosedReason == null && CurrentCrew().Lead != null && FoodLeft();
        }

        /// <summary>Press "Jump in". False when the button is not there.</summary>
        public bool StartJumpIn()
        {
            if (!JumpInOffered) return false;
            JumpInState s = State.JumpIn;
            if (s.Day != State.Day) { s.Day = State.Day; s.Bands = 0; s.Grade = 0; }
            int band = JumpInBand();
            s.Bands |= band;
            _jump = new JumpInRun { StartMinute = State.Clock.Minute, Band = band, MinutesLeft = Balance.JumpIn.Minutes, LastWordAge = 100 };
            _jumpQueue.Clear();
            _jumpSeen = null;
            _jumpOffered = false;
            return true;
        }

        /// <summary>The Stop button: you keep what you earned.</summary>
        public void StopJumpIn() { if (JumpInRunning) EndJumpIn(); }

        public void CloseJumpInResult() { _jumpResult = null; }

        private void JumpInMorning()
        {
            _jump = _jumpResult = null;
            _jumpQueue.Clear();
            _jumpOffered = false;
        }

        /// <summary>Midnight: end a running rush, and its card does not stand in front of the day report.</summary>
        private void JumpInClose()
        {
            StopJumpIn();
            _jumpResult = null;
        }

        private void TickJumpIn(double dt)
        {
            if (!JumpInRunning)
            {
                // only looks: the button appears when enough guests wait, and stays until the band ends
                int band = JumpInBand();
                if (band != _jumpOfferBand) { _jumpOfferBand = band; _jumpOffered = false; }
                if (band != 0 && !_jumpOffered && QueueList.Count + _tickets.Count >= Balance.JumpIn.GuestsNeeded) _jumpOffered = true;
                return;
            }
            JumpInRun run = _jump;
            run.LastWordAge += dt;
            run.MinutesLeft = Math.Max(0.0, Balance.JumpIn.Minutes - (State.Clock.Minute - run.StartMinute));

            // a guest who gave up takes their games with them
            for (int i = _jumpQueue.Count - 1; i >= 0; i--)
            {
                JumpInGame q = _jumpQueue[i];
                if (q.Guest.State == GuestState.Leaving && !q.Guest.Jump.Paid) DropGame(i);
            }

            // a new step at your window gets its game
            Guest g = Service.Current;
            ServicePhase phase = Service.Phase;
            if (g != null && (g != _jumpSeen || phase != _jumpSeenPhase) && (phase == ServicePhase.Cook || phase == ServicePhase.Drink || phase == ServicePhase.HandOff))
                QueueGame(g, phase);
            _jumpSeen = g;
            _jumpSeenPhase = phase;

            if (_jumpQueue.Count > 0)
            {
                JumpInGame now = _jumpQueue[0];
                if (!now.Active) Activate(now);
                else
                {
                    now.Elapsed += dt;
                    if (now.Holding) { if (now.Fill >= 1.0) Resolve(now, JudgePour(now, 1.0)); }
                    else if (now.Elapsed >= now.Window - 1e-9) Resolve(now, JumpInGrade.Miss);
                }
            }

            if (State.Clock.Closed || run.MinutesLeft <= 0 || CurrentCrew().Lead == null || (!FoodLeft() && Service.Current == null)) EndJumpIn();
        }

        private void QueueGame(Guest g, ServicePhase phase)
        {
            if (g.Jump == null || g.Jump.Run != _jump) g.Jump = new JumpInOrder { Run = _jump };
            // you are behind: the oldest game that waits is let go (it does not count for or against you)
            while (_jumpQueue.Count > Balance.JumpIn.PendingGames) DropGame(1);
            g.Jump.Pending++;
            _jumpQueue.Add(new JumpInGame
            {
                Kind = phase == ServicePhase.Cook ? JumpInKind.Cook : phase == ServicePhase.Drink ? JumpInKind.Pour : JumpInKind.Serve,
                Guest = g, Phase = phase, GuestId = g.Id, Number = ++_jump.Count,
                GuestName = g.Name ?? "A guest", OrderText = g.Order.Text,
                DishId = phase == ServicePhase.Drink ? g.Order.Drink : MainDish(g.Order)
            });
        }

        private void Activate(JumpInGame q)
        {
            bool live = Service.Current == q.Guest && Service.Phase == q.Phase;
            double left = live ? Service.TimeLeft : 0.0;
            // own dice: seed of the morning + day + band + number of the game
            Rng dice;
            unchecked { dice = new Rng(_tasteSeed ^ (uint)(State.Day * 2654435761u) ^ (uint)(_jump.Band * 40503u + q.Number * 2246822519u) ^ 0x4A554D50u); }
            dice.NextUInt();
            double k = JumpInEasy ? Balance.JumpIn.EasyFactor : 1.0;
            if (q.Kind == JumpInKind.Cook) { q.Target = dice.Range(Balance.JumpIn.ZoneFrom, Balance.JumpIn.ZoneTo); q.Window = Math.Max(left, Balance.JumpIn.CookWindow); }
            else if (q.Kind == JumpInKind.Pour) { q.Target = dice.Range(Balance.JumpIn.LineFrom, Balance.JumpIn.LineTo); q.Window = Math.Max(left, Balance.JumpIn.PourWindow); }
            else { PickDishes(q, dice); q.Window = Balance.JumpIn.ServeWindow * k; }
            int bit = 1 << (int)q.Kind;
            q.Hint = (State.JumpIn.Hints & bit) == 0;
            State.JumpIn.Hints |= bit;
            q.Active = true;
        }

        /// <summary>The dish that names an order, for the Serve game.</summary>
        private static string MainDish(Order o)
        {
            return o.Dish ?? (o.Burger ? Catalog.Burger : o.Dog ? Catalog.HotDog : o.Kids ?? (o.Fries ? Catalog.Fries : o.Drink));
        }

        private void PickDishes(JumpInGame q, Rng dice)
        {
            Order o = q.Guest.Order;
            string right = MainDish(o);
            List<string> inOrder = new List<string> { right, o.Dish, o.Side, o.Dessert, o.Kids, o.Drink };
            if (o.Dog) inOrder.Add(Catalog.HotDog);
            if (o.Burger) inOrder.Add(Catalog.Burger);
            if (o.Fries) inOrder.Add(Catalog.Fries);
            // first from what you sell, then (a small menu) from any food there is
            List<string> pool = new List<string>(), spare = new List<string>();
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef d = Catalog.Items[i];
                if (d.IsDrink || OwnDishState.IsOwnId(d.Id) || inOrder.Contains(d.Id) || ((d.City != null || d.FoundIn != null) && !OwnsItem(d.Id))) continue;   // no dishes of other cities, no rare ones you have not found
                (OwnsItem(d.Id) && !SwitchedOff(d.Id) ? pool : spare).Add(d.Id);
            }
            List<string> picks = new List<string>();
            while (picks.Count < 3 && (pool.Count > 0 || spare.Count > 0))
            {
                List<string> from = pool.Count > 0 ? pool : spare;
                int i = dice.Int(0, from.Count - 1);
                picks.Add(from[i]);
                from.RemoveAt(i);
            }
            q.Answer = dice.Int(0, picks.Count);
            picks.Insert(q.Answer, right);
            q.Choices = picks.ToArray();
        }

        /// <summary>
        /// The only way your hands reach the game: the brain judges, the view only says where the marker is (cook), how full the glass is
        /// (pour) or which dish was picked, 0 to 3 (serve). For a pour, a negative number means the button went down. Null when nothing was judged.
        /// </summary>
        public JumpInGrade? JumpInAct(JumpInKind kind, double accuracy)
        {
            JumpInGame q = JumpInGameNow;
            if (q == null || q.Kind != kind) return null;
            if (kind == JumpInKind.Pour)
            {
                if (accuracy < 0) { if (!q.Holding) { q.Holding = true; q.HoldAt = q.Elapsed; } return null; }
                if (!q.Holding) return null;
            }
            double k = JumpInEasy ? Balance.JumpIn.EasyFactor : 1.0;
            JumpInGrade grade;
            if (kind == JumpInKind.Cook) grade = Zone(Math.Abs(accuracy - q.Target), Balance.JumpIn.CookPerfect * k, Balance.JumpIn.CookGood * k);
            else if (kind == JumpInKind.Pour) grade = JudgePour(q, accuracy);
            else
            {
                if (accuracy < 0 || accuracy >= q.Choices.Length) return null;
                grade = (int)accuracy != q.Answer ? JumpInGrade.Miss : q.Elapsed <= Balance.JumpIn.ServePerfectSeconds * k + 1e-9 ? JumpInGrade.Perfect : JumpInGrade.Good;
            }
            Resolve(q, grade);
            return grade;
        }

        private JumpInGrade JudgePour(JumpInGame q, double fill)
        {
            double k = JumpInEasy ? Balance.JumpIn.EasyFactor : 1.0;
            return Zone(Math.Abs(fill - q.Target), Balance.JumpIn.PourPerfect * k, Balance.JumpIn.PourGood * k);
        }

        private static JumpInGrade Zone(double off, double perfect, double good)
        {
            return off <= perfect + 1e-9 ? JumpInGrade.Perfect : off <= good + 1e-9 ? JumpInGrade.Good : JumpInGrade.Miss;
        }

        private void Resolve(JumpInGame q, JumpInGrade grade)
        {
            JumpInRun run = _jump;
            JumpInOrder o = q.Guest.Jump;
            _jumpQueue.Remove(q);
            run.Games++;
            o.Games++;
            o.Pending--;
            if (grade == JumpInGrade.Perfect) { run.Points += 2; o.Share += Balance.JumpIn.PerfectTip; run.BestStreak = Math.Max(run.BestStreak, ++run.Streak); }
            else if (grade == JumpInGrade.Good) { run.Points += 1; o.Share += Balance.JumpIn.GoodTip; }
            else { run.Streak = 0; o.Missed = true; }
            if (grade != JumpInGrade.Miss)
            {
                if (!o.Helped) { o.Helped = true; run.Helped++; }
                // the crew's step gets shorter, if it is still the same one
                if (Service.Current == q.Guest && Service.Phase == q.Phase)
                    Service.Shorten(grade == JumpInGrade.Perfect ? Service.TimeLeft : Service.TimeLeft / 2.0);
            }
            run.LastWord = grade == JumpInGrade.Perfect ? "Perfect!" : grade == JumpInGrade.Good ? "Good" : "Missed";
            run.LastWordAge = 0;
            TryTip(q.Guest);
        }

        private void DropGame(int i)
        {
            Guest g = _jumpQueue[i].Guest;
            _jumpQueue.RemoveAt(i);
            g.Jump.Pending--;
            TryTip(g);
        }

        /// <summary>The order was paid: the tip is on this amount.</summary>
        internal void JumpInPaid(Guest g, double amount)
        {
            g.Jump.Paid = true;
            g.Jump.Base = amount;
            TryTip(g);
        }

        /// <summary>Pay the tip once the order is paid and none of its games is still open.</summary>
        private void TryTip(Guest g)
        {
            JumpInOrder o = g.Jump;
            if (o.Tipped || !o.Paid || o.Pending > 0) return;
            o.Tipped = true;
            if (o.Games == 0 || o.Share <= 0) return;
            double tip = o.Base * (o.Share / o.Games) * (1.0 + Math.Min(Balance.JumpIn.StreakMax, Balance.JumpIn.StreakStep * o.Run.Streak));
            tip = Math.Round(tip, 2);
            AddTip(g, tip);
            Stats.RushTips += tip;
            o.Run.Tips += tip;
        }

        /// <summary>+0.3 when every step of the order you had a game for was good or better.</summary>
        internal double JumpInRatingBonus(Guest g, List<RatingReason> why)
        {
            JumpInOrder o = g.Jump;
            if (o == null || o.Games == 0 || o.Missed) return 0.0;
            RatingReason.Add(why, RatingReason.Staff, Balance.JumpIn.RatingBonus, "Quick and friendly");
            return Balance.JumpIn.RatingBonus;
        }

        private void EndJumpIn()
        {
            JumpInRun run = _jump;
            run.Over = true;   // first: a game that is let go counts for nothing
            while (_jumpQueue.Count > 0) DropGame(_jumpQueue.Count - 1);
            if (run.Games == 0) return;   // nothing was played: no card, no grade
            double share = run.Points / (2.0 * run.Games);
            int grade = share >= Balance.JumpIn.GradeA - 1e-9 ? 3 : share >= Balance.JumpIn.GradeB - 1e-9 ? 2 : 1;
            run.Grade = GradeLetter(grade);
            if (grade == 3 && State.JumpIn.Grade < 3) CheerCrew();   // once a day
            State.JumpIn.Grade = Math.Max(State.JumpIn.Grade, grade);
            Stats.RushRuns++;
            Stats.RushGrade = Math.Max(Stats.RushGrade, grade);
            _jumpResult = run;
        }

        private static string GradeLetter(int grade) { return grade >= 3 ? "A" : grade == 2 ? "B" : "C"; }

        private void CheerCrew()
        {
            int hour = Math.Min(23, (int)Math.Floor(State.Clock.Hour));
            List<string> on = new List<string>();
            foreach (string station in Stations.Every) on.Add(State.Staff.Schedule.At(station, hour));
            foreach (Employee e in State.Staff.People)
                if (!e.IsRelative && on.Contains(e.Id)) e.Morale = Math.Min(Balance.Growth.MoraleMax, e.Morale + Balance.JumpIn.MoraleForA);
        }

        private string JumpInReportLine()
        {
            return Stats.RushRuns == 0 ? "" : "Rush hour: grade " + GradeLetter(Stats.RushGrade) + ", " + Dollars(Stats.RushTips) + " tips";
        }
    }
}
