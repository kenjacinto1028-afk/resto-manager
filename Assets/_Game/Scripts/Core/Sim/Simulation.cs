using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>Which part of the day loop we are in.</summary>
    public enum DayPhase
    {
        /// <summary>The stand is running (this includes the closing line and the fast-forward to midnight).</summary>
        Open,
        /// <summary>It is midnight: the day report is up, the player restocks and presses "Open tomorrow".</summary>
        Midnight,
        /// <summary>Bankrupt: two nights in a row below $0.</summary>
        GameOver
    }

    /// <summary>A rush delivery on its way.</summary>
    public sealed class RushOrder
    {
        public string ItemId;
        public double SecondsLeft;
    }

    /// <summary>
    /// The heart of the game ("the brain"). It owns the <see cref="GameState"/> and everything that only
    /// exists during a day: the guests on the street, the line, the cooking timer. Call
    /// <see cref="Advance"/> every frame with the elapsed simulation seconds; read the public
    /// properties to draw things; call the "player action" methods (SetPrice, BuyUpgrade, ...)
    /// from buttons. This class never touches Unity.
    ///
    /// The file is split in two: this file runs the day (tick, midnight, next morning), the file
    /// Simulation.Actions.cs holds everything the player can do.
    /// </summary>
    public sealed partial class Simulation
    {
        public GameState State { get; private set; }
        public GameEvents Events { get; private set; }
        public DayPhase Phase { get; private set; }
        public DayStats Stats { get; private set; }
        /// <summary>True when today's opening is later than planned because nobody was scheduled at the planned time.</summary>
        public bool OpenedLate { get; private set; }
        /// <summary>The report of the last midnight (null before the first one).</summary>
        public DayReport LastReport { get; private set; }
        /// <summary>The save-game snapshot of the current morning (what a save writes).</summary>
        public SaveState MorningSnapshot { get; private set; }

        internal readonly List<Guest> GuestList = new List<Guest>();
        internal readonly List<Guest> QueueList = new List<Guest>();
        internal ServiceLine Service { get; private set; }
        internal GuestAI Ai { get; private set; }

        private readonly List<Guest> _removals = new List<Guest>();
        private readonly List<RushOrder> _rush = new List<RushOrder>();
        private List<Vec2> _seatPositions = new List<Vec2>();
        private bool[] _seatTaken = new bool[0];
        private double _spawnTimer;
        private int _nextGuestId = 1;

        // ---------- creation ----------

        private Simulation()
        {
            Events = new GameEvents();
            Service = new ServiceLine(this);
            Ai = new GuestAI(this);
        }

        /// <summary>Start a brand new game (RULES §2). The seed makes bot runs repeatable.</summary>
        public static Simulation NewGame(uint seed)
        {
            Simulation s = new Simulation();
            s.State = GameState.NewGame(seed);
            s.BeginMorning();
            return s;
        }

        /// <summary>Restore the morning of a saved day.</summary>
        public static Simulation FromSave(SaveState save)
        {
            Simulation s = new Simulation();
            s.State = GameState.Load(save);
            s.BeginMorning();
            return s;
        }

        // ---------- read-only things the view needs ----------

        public IReadOnlyList<Guest> Guests { get { return GuestList; } }
        public IReadOnlyList<Guest> Queue { get { return QueueList; } }
        public IReadOnlyList<Vec2> Seats { get { return _seatPositions; } }
        public bool IsSeatTaken(int i) { return i >= 0 && i < _seatTaken.Length && _seatTaken[i]; }
        public IReadOnlyList<RushOrder> RushOrders { get { return _rush; } }
        public ServiceLine ServiceLine { get { return Service; } }
        public GameClock Clock { get { return State.Clock; } }
        public double Cash { get { return State.Wallet.Cash; } }
        public int Day { get { return State.Day; } }
        public bool IsGameOver { get { return Phase == DayPhase.GameOver; } }
        public EventDef TodayEvent { get { return State.TodayEvent; } }
        public EventDef NextEvent { get { return State.NextEvent; } }
        public double Reputation { get { return State.Reputation; } }
        public Crew CurrentCrew() { return State.Staff.CrewAt((int)Math.Floor(State.Clock.Hour), HasFryer); }

        public bool Owns(string upgradeId) { return State.Owned.Contains(upgradeId); }
        public bool HasSign { get { return Owns(Catalog.UpSign); } }
        public bool HasFryer { get { return Owns(Catalog.UpFryer); } }
        public bool HasBurger { get { return Owns(Catalog.UpBurger); } }
        public bool HasLemonade { get { return Owns(Catalog.UpLemonade); } }
        public bool HasSecondTable { get { return Owns(Catalog.UpTable); } }

        /// <summary>Is this menu item on the menu? (hot dog and soda always; the rest after the upgrade.)</summary>
        public bool OwnsItem(string itemId)
        {
            MenuItemDef d = Catalog.Item(itemId);
            if (d == null) return false;
            return d.RequiresUpgrade == null || Owns(d.RequiresUpgrade);
        }

        /// <summary>True while at least one thing that can be sold as food is left (RULES §6 "sold out").</summary>
        public bool FoodLeft()
        {
            return Avail(Catalog.HotDog) > 0 || (HasFryer && Avail(Catalog.Fries) > 0) || (HasBurger && Avail(Catalog.Burger) > 0);
        }

        /// <summary>Portions that can be served right now: on the shelf plus waiting in the warmer.</summary>
        public int Avail(string itemId)
        {
            Tray t = State.Warmer.Get(itemId);
            return State.Stock.Qty(itemId) + (t == null ? 0 : t.Count);
        }

        /// <summary>Chance a passerby stops right now (before the sign bonus).</summary>
        public double StopChance()
        {
            return Demand.StopChance(State.Clock.Hour, State.Prices.Get(Catalog.HotDog), HasFryer, HasBurger)
                * (1.0 + Balance.Regulars.StopBoostPerFriend * State.Regulars.Friends);   // RULES §6: each regular at 4+ hearts +4%
        }

        /// <summary>How many walkers pass per "hour-unit" right now (RULES §6 place x known x event).</summary>
        public double WalkerFactor()
        {
            return Demand.Walkers(State.Clock.Hour, Catalog.CornerStreet, State.Known, State.TodayEvent);
        }

        public PriceLabel PriceLabel { get { return State.Prices.Label(HasFryer); } }

        /// <summary>Cash minus the principal still owed to the bank (RULES §21).</summary>
        public double CashNotCountingLoans { get { return State.Bank.CashNotCountingLoans(State.Wallet.Cash); } }

        /// <summary>Profit so far today, not counting borrowed money (RULES §17).</summary>
        public double ProfitToday { get { return State.Ledger.ProfitToday(State.Wallet.Cash); } }

        // ---------- internal helpers used by the guest code ----------

        internal int NextGuestId() { return _nextGuestId++; }

        internal void Say(Guest g, string text, double seconds)
        {
            g.Bubble = text;
            g.BubbleTimer = seconds;
        }

        internal IList<Vec2> SeatPositions { get { return _seatPositions; } }

        internal int PickFreeSeat()
        {
            List<int> free = new List<int>();
            for (int i = 0; i < _seatTaken.Length; i++) if (!_seatTaken[i]) free.Add(i);
            if (free.Count == 0) return -1;
            return Rng.Pick(free);
        }

        private Rng Rng { get { return State.Rng; } }

        internal void TakeSeat(int i) { _seatTaken[i] = true; }
        internal void FreeSeat(int i) { if (i >= 0 && i < _seatTaken.Length) _seatTaken[i] = false; }

        internal void MarkForRemoval(Guest g) { if (!_removals.Contains(g)) _removals.Add(g); }

        /// <summary>Take a guest out of the line and make everyone behind step forward.</summary>
        internal void RemoveFromQueue(Guest g)
        {
            int i = QueueList.IndexOf(g);
            if (i < 0) return;
            QueueList.RemoveAt(i);
            ReflowQueue();
        }

        private void ReflowQueue()
        {
            for (int i = 0; i < QueueList.Count; i++)
            {
                Guest q = QueueList[i];
                q.Slot = i;
                q.Path.Clear();
                q.Path.Add(Layout.QueueSpot(i));
                q.AtSlot = false;
            }
        }

        private void RefreshSeats()
        {
            _seatPositions = Layout.Seats(HasSecondTable);
            bool[] taken = new bool[_seatPositions.Count];
            for (int i = 0; i < taken.Length && i < _seatTaken.Length; i++) taken[i] = _seatTaken[i];
            _seatTaken = taken;
        }

        // ---------- running time ----------

        /// <summary>
        /// Feed real elapsed time (already multiplied by the speed) into the game. It is chopped into
        /// steps of at most 0.1 s (RULES §1). Does nothing at midnight or after game over.
        /// </summary>
        public void Advance(double simSeconds)
        {
            if (simSeconds > Balance.Time.MaxSimSecondsPerFrame) simSeconds = Balance.Time.MaxSimSecondsPerFrame;
            while (simSeconds > 1e-9 && Phase == DayPhase.Open)
            {
                double dt = Math.Min(Balance.Time.MaxTickSeconds, simSeconds);
                Tick(dt);
                simSeconds -= dt;
            }
        }

        /// <summary>One simulation step of dt (at most 0.1) sim-seconds.</summary>
        public void Tick(double dt)
        {
            if (Phase != DayPhase.Open) return;
            GameClock clock = State.Clock;

            clock.FastForward = clock.Closed && QueueList.Count == 0 && Service.Current == null;
            int hourBefore = (int)Math.Floor(clock.Hour);
            double minutesAdded = clock.Advance(dt);

            // wages are paid per hour on duty while the stand is running, not during fast-forward (RULES §10)
            if (!clock.FastForward)
            {
                double pay = State.Staff.WagesPerHour(Math.Min(23, hourBefore), HasFryer) * minutesAdded / 60.0;
                if (pay > 0)
                {
                    State.Wallet.Spend(pay);
                    State.Ledger.Wages += pay;
                }
            }
            TickWarmer(minutesAdded);
            if (clock.FastForward) CloseDrain();
            if (clock.Minute >= Balance.Time.MidnightMinute)
            {
                clock.Minute = Balance.Time.MidnightMinute;
                EndDay();
                return;
            }
            if (!clock.Closed && clock.Minute >= clock.CloseMinute)
            {
                clock.Closed = true;
                Events.RaiseNotice("Closing time. No new guests are admitted. The last orders will be finished.");
                Events.RaiseClosingTime();
            }

            _spawnTimer -= dt;
            if (_spawnTimer <= 0)
            {
                Ai.Spawn();
                _spawnTimer = Rng.Range(Balance.Guests.SpawnMinSeconds, Balance.Guests.SpawnMaxSeconds) / Math.Max(0.05, WalkerFactor());
            }

            TickRegulars();
            State.Staff.UpdateFactors(Math.Min(23, (int)Math.Floor(clock.Hour)), clock.OpenMinute / 60);
            TickRush(dt);
            Service.Update(dt);

            for (int i = GuestList.Count - 1; i >= 0; i--)
            {
                if (i >= GuestList.Count) continue;
                Ai.Update(GuestList[i], dt);
            }
            FlushRemovals();
        }

        /// <summary>Regulars who are planned for today walk up at their time (RULES §12).</summary>
        private void TickRegulars()
        {
            double minute = State.Clock.Minute;
            for (int i = 0; i < State.Regulars.All.Count; i++)
            {
                Regular r = State.Regulars.All[i];
                if (!r.Plan || r.Came || minute < r.ArriveAt) continue;
                r.Came = true;
                if (minute >= Balance.Regulars.LastArriveMinute) continue;   // too late to bother
                Ai.Spawn(r);
            }
        }

        private void FlushRemovals()
        {
            if (_removals.Count == 0) return;
            for (int i = 0; i < _removals.Count; i++)
            {
                Guest g = _removals[i];
                if (g.SeatIndex >= 0) { FreeSeat(g.SeatIndex); g.SeatIndex = -1; }
                if (g.Order != null && !g.Rated) Ai.Rate(g);
                QueueList.Remove(g);
                GuestList.Remove(g);
                Events.RaiseGuestRemoved(g);
            }
            _removals.Clear();
        }

        private void TickRush(double dt)
        {
            for (int i = _rush.Count - 1; i >= 0; i--)
            {
                RushOrder r = _rush[i];
                r.SecondsLeft -= dt;
                if (r.SecondsLeft > 0) continue;
                RushDef def = Catalog.RushFor(r.ItemId);
                State.Stock.Receive(def.ItemId, def.Portions, def.Quality, def.Price);
                _rush.RemoveAt(i);
                Events.RaiseNotice("Delivery arrived. +" + def.Portions + " " + def.Label + ".");
            }
        }

        // ---------- midnight ----------

        /// <summary>Midnight: nightly loan payment, ratings, word of mouth, tomorrow's news, the report.</summary>
        private void EndDay()
        {
            GameClock clock = State.Clock;
            clock.Closed = true;
            clock.FastForward = false;
            clock.Midnight = true;
            CloseDrain();

            // guests still eating give their rating now
            for (int i = 0; i < GuestList.Count; i++) if (GuestList[i].Order != null && !GuestList[i].Rated) Ai.Rate(GuestList[i]);

            // loan payment comes before the bankrupt check (RULES §21)
            State.Bank.PayNight(State.Wallet, State.Ledger);

            if (Stats.Ratings.Count > 0) State.RepHistory.Add(Stats.AverageRating);

            // word of mouth in the night/morning bands (RULES §6)
            for (int i = 0; i < Catalog.Bands.Length; i++)
            {
                string id = Catalog.Bands[i].Id;
                int served;
                Stats.ServedByBand.TryGetValue(id, out served);
                double k;
                if (!State.Known.TryGetValue(id, out k)) k = Balance.Known.Start;
                if (served >= Balance.Known.GuestsNeededToGrow) k = Math.Min(Balance.Known.Max, k + Balance.Known.Gain);
                else k = Math.Max(Balance.Known.Min, k - Balance.Known.Fade);
                State.Known[id] = k;
            }

            if (Stats.Served > State.BestDayServed) State.BestDayServed = Stats.Served;

            bool over = State.Bank.CheckBankrupt(State.Wallet.Cash);

            if (!over)
            {
                State.NextEventId = Rng.Chance(Balance.Events.QuietDayChance)
                    ? Catalog.EventQuiet
                    : Rng.Pick(Catalog.Events).Id;
            }

            LastReport = BuildReport(over);
            Phase = over ? DayPhase.GameOver : DayPhase.Midnight;
            State.PendingOrder.Clear();
            Events.RaiseDayEnded(LastReport);
            if (over) Events.RaiseGameOver();
        }

        private DayReport BuildReport(bool over)
        {
            Ledger l = State.Ledger;
            DayReport r = new DayReport();
            r.Day = State.Day;
            r.TodayEventHeadline = State.TodayEvent.Headline;
            r.OpenCash = l.OpenCash;
            r.Sales = l.Sales;
            r.Wages = l.Wages;
            r.RushDeliveries = l.Rush;
            r.AdsAndEquipment = l.Equipment;
            r.Borrowed = l.Borrowed;
            r.LoanPayment = l.LoanPayment;
            r.CloseCash = State.Wallet.Cash;
            r.StockUsedAtCost = l.StockUsedCost;
            r.RestockPaidLastNight = l.RestockPaid;
            r.Served = Stats.Served;
            r.Passersby = Stats.Passersby;
            r.LeftInLine = Stats.LeftInLine;
            r.LineTooLong = Stats.LineTooLong;
            r.SoldOut = Stats.SoldOut;
            r.SignNoticed = Stats.SignNoticed;
            r.AverageRating = Stats.AverageRating;
            for (int i = 0; i < Stats.Ratings.Count; i++) r.StarCounts[Stats.Ratings[i]]++;
            r.Reputation = State.Reputation;
            r.BestDayServed = State.BestDayServed;
            r.InTheRed = State.Wallet.Cash < 0;
            r.GameOver = over;
            r.LoanOwed = State.Bank.PrincipalLeft;
            r.FromWarmer = Stats.FromWarmer;
            r.SpecialsSold = Stats.SpecialsSold;
            r.Tossed = Stats.Tossed;
            r.TossedCost = Stats.TossedCost;
            r.SavedForTomorrow = Stats.SavedForTomorrow;
            r.Greetings = Stats.Greetings;
            r.UsualReady = Stats.UsualReady;
            r.Comments.AddRange(Stats.Comments);
            for (int i = 0; i < State.Regulars.All.Count; i++)
            {
                Regular rg = State.Regulars.All[i];
                r.Regulars.Add(new RegularDayInfo
                {
                    Id = rg.Def.Id, Name = rg.Name, Met = rg.Met, Hearts = rg.Hearts,
                    Note = rg.Note.Length > 0 ? rg.Note : (rg.Came ? "Came" : (rg.Plan ? "Did not make it" : "Not today"))
                });
            }
            if (r.InTheRed && !over)
            {
                r.RedWarning = "You are " + Wallet.Money(-State.Wallet.Cash) + " in the red. Get back above $0 by tomorrow at midnight, or the stand goes bankrupt and the game is over. "
                    + (State.Bank.HasLoan ? "Sell more or pay less for stock." : "A loan from the Bank can tide you over.");
            }
            if (over)
            {
                r.RedWarning = "Day " + State.Day + " ended " + Wallet.Money(-State.Wallet.Cash) + " in the red, the second night in a row. The bank has closed the stand.";
            }
            r.NextEventHeadline = State.NextEvent.Headline;
            r.NextEventText = State.NextEvent.Text;
            foreach (KeyValuePair<string, int> kv in Stats.SoldByItem) r.SoldByItem[kv.Key] = kv.Value;
            for (int i = 0; i < Catalog.Items.Length; i++) r.StockLeft[Catalog.Items[i].Id] = State.Stock.Qty(Catalog.Items[i].Id);
            return r;
        }

        // ---------- the next morning ----------

        /// <summary>
        /// Pay for and receive the overnight order, then start the next day. Returns false (and does
        /// nothing) if it is not midnight or the order costs more than the cash.
        /// </summary>
        public bool StartNextDay()
        {
            if (Phase != DayPhase.Midnight) return false;
            double total = OrderTotal();
            if (total > 0 && total > State.Wallet.Cash + 1e-9) return false;

            State.Wallet.Spend(total);
            bool any = false;
            foreach (KeyValuePair<string, int> kv in State.PendingOrder)
            {
                ProductDef p = Catalog.Product(kv.Key);
                if (p == null || kv.Value <= 0) continue;
                State.Stock.Receive(p.ItemId, p.Portions * kv.Value, p.Quality, p.PackPrice * kv.Value);
                any = true;
            }
            if (any)
            {
                State.LastOrder.Clear();
                foreach (KeyValuePair<string, int> kv in State.PendingOrder) if (kv.Value > 0) State.LastOrder[kv.Key] = kv.Value;
            }
            State.PendingOrder.Clear();

            State.Day++;
            State.TodayEventId = State.NextEventId;
            State.Specials.RollOver();   // last night's leftovers go on the board
            int newApplicants = State.Staff.NewMorning(Rng, State.Reputation);
            BeginMorning();
            State.Ledger.RestockPaid = total; // information for the report (the ledger is not saved)
            Events.RaiseDayStarted(State.Day);
            if (newApplicants > 0) Events.RaiseNotice(newApplicants + " new applicant" + (newApplicants > 1 ? "s" : "") + ". See Staff > Available to hire.");
            if (OpenedLate) Events.RaiseNotice("Opening late. Nobody was scheduled at " + GameClock.Format(State.Clock.PlannedOpenMinute) + ", so the stand opens at " + GameClock.Format(State.Clock.OpenMinute) + ".");
            return true;
        }

        /// <summary>Set up the morning: clock, empty street, fresh counters, save snapshot.</summary>
        private void BeginMorning()
        {
            GameClock clock = State.Clock;
            int planned = clock.PlannedOpenMinute;
            // nobody scheduled at the planned time: the stand opens at the first scheduled hour (RULES §1)
            int open = State.Staff.FirstStaffedHour(planned / 60, HasFryer) * 60;
            if (open < planned) open = planned;
            OpenedLate = open > planned;
            int cover = State.Staff.CoverEndHour(open / 60, HasFryer) * 60;
            int want = clock.WantedCloseMinute;
            int close = Math.Max(open + 60, Math.Min(want, cover));
            if (cover <= open) close = open;
            clock.StartDay(open, close);

            for (int i = 0; i < GuestList.Count; i++) Events.RaiseGuestRemoved(GuestList[i]);
            GuestList.Clear();
            QueueList.Clear();
            _removals.Clear();
            Service.Reset();
            State.Warmer.ClearFood();
            _drained = false;
            _seatTaken = new bool[0];
            RefreshSeats();
            Stats = new DayStats();
            State.Regulars.PlanDay(State.Rng.State, State.Day);   // who comes today (own dice, so a loaded save plays the same)
            State.Ledger.Reset(State.Wallet.Cash);
            _spawnTimer = Balance.Guests.FirstSpawnSeconds;
            Phase = DayPhase.Open;
            State.Staff.UpdateFactors(open / 60, open / 60);

            MorningSnapshot = new SaveState();
            State.Save(MorningSnapshot);
        }
    }
}
