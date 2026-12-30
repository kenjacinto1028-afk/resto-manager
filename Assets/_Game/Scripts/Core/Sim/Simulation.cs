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

    /// <summary>One line of the Restock window: a product and why it cannot be ordered yet (null = it can).</summary>
    public sealed class RestockRow
    {
        public ProductDef Product;
        public string Locked;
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
        private readonly double[] _momentTimes = new double[2];
        private int _momentNext;
        private double _progressTimer;
        private int _nextGuestId = 1;

        // ---------- creation ----------

        private Simulation()
        {
            Events = new GameEvents();
            Critic = new FoodCritic();
            Service = new ServiceLine(this);
            Service2 = new ServiceLine(this, 2);   // step 3.4: window 2 (works only with the second till)
            Ai = new GuestAI(this);
        }

        /// <summary>Start a brand new game (RULES §2). The seed makes bot runs repeatable.</summary>
        public static Simulation NewGame(uint seed)
        {
            Simulation s = new Simulation();
            s.State = GameState.NewGame(seed);
            s._pointsSeen = s.PointsEarned;   // step 5B.1
            s.BeginMorning();
            return s;
        }

        /// <summary>Restore the morning of a saved day.</summary>
        public static Simulation FromSave(SaveState save)
        {
            Simulation s = new Simulation();
            s.State = GameState.Load(save);
            s._pointsSeen = s.PointsEarned;   // step 5B.1: old points are not announced
            s.NoteLotDropped();   // step 5.4
            s.FitOldPot();   // menu pack 7
            s.BeginMorning();
            s.SyncStand();   // step 3.2: a stand whose people are not in the team is closed
            return s;
        }

        // ---------- read-only things the view needs ----------

        /// <summary>The day-1 food critic (RULES §14). Inactive after day 1.</summary>
        public FoodCritic Critic { get; private set; }

        /// <summary>A choice waiting for the player (the game pauses while this is not null), or null.</summary>
        public Moment PendingMoment { get; private set; }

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

        /// <summary>True when there are at least <paramref name="needed"/> seats and every one is taken (the "Full house" achievement).</summary>
        public bool AllSeatsTaken(int needed)
        {
            if (_seatTaken.Length < needed) return false;
            for (int i = 0; i < _seatTaken.Length; i++) if (!_seatTaken[i]) return false;
            return true;
        }

        public Progress Progress { get { return State.Progress; } }

        /// <summary>Check goals, chapters and achievements right now (the game does this twice a second by itself).</summary>
        internal void CheckProgressNow() { State.Progress.Check(this); }

        public bool Owns(string upgradeId) { return State.Owned.Contains(upgradeId); }
        public bool HasSign { get { return Owns(Catalog.UpSign); } }
        public bool HasFryer { get { return Owns(Catalog.UpFryer); } }
        public bool HasBurger { get { return Owns(Catalog.UpBurger); } }
        public bool HasLemonade { get { return Owns(Catalog.UpLemonade); } }
        /// <summary>Two or more tables or benches are placed (step 3.1; it used to be the Extra table upgrade).</summary>
        public bool HasSecondTable { get { return State.Furniture.SeatingItems >= 2; } }
        public bool HasCocoaPot { get { return Owns(Catalog.UpCocoaPot); } }
        public bool HasEspresso { get { return Owns(Catalog.UpEspresso); } }

        // ---------- suppliers (step 1.1) ----------

        /// <summary>Is this supplier open? Later ones open when enough chapters are completed.</summary>
        public bool SupplierUnlocked(string supplierId) { return State.SupplierOpen(supplierId) && !NoRestaurantFor(supplierId) && !NeedsLicence(supplierId); }
        private bool NeedsLicence(string supplierId) { SupplierDef d = Catalog.Supplier(supplierId); return d != null && d.NeedsUpgrade != null && !Owns(d.NeedsUpgrade); }   // step 4.8
        private bool NoRestaurantFor(string supplierId) { SupplierDef d = Catalog.Supplier(supplierId); return d != null && d.NeedsRestaurant && !AtRestaurant; }   // step 3.6

        /// <summary>Why a supplier is closed ("Unlocks at: Chapter 2 done"), or null when it is open.</summary>
        public string SupplierLockedReason(string supplierId) { return NoRestaurantFor(supplierId) ? "Unlocks with a rented restaurant" : Catalog.SupplierLockText(supplierId, State.UnlockChapters) ?? (!State.SupplierOpen(supplierId) ? "Unlocks when you open " + World.Name(Catalog.Supplier(supplierId).City) : null) ?? (NeedsLicence(supplierId) ? "Needs the alcohol licence" : null); }

        /// <summary>Step 4.8: why a purchase that needs this closed supplier is refused.</summary>
        private string SupplierNeedText(string supplierId)
        {
            SupplierDef d = Catalog.Supplier(supplierId);
            if (!CityOpen(d.City)) return "Open " + World.Name(d.City) + " first.";   // step 9.2
            return Catalog.SupplierUnlocked(supplierId, State.UnlockChapters) && NeedsLicence(supplierId) ? "Needs the alcohol licence." : "Needs the " + d.Name + " (Chapter " + d.UnlockChapters + " done).";
        }

        /// <summary>Is this menu item on the menu? (hot dog and soda always; the rest after the upgrade.)</summary>
        public bool OwnsItem(string itemId)
        {
            MenuItemDef d = Catalog.Item(itemId);
            if (d == null) return false;
            if (OwnDishState.IsOwnId(itemId) && State.OwnDishes.Find(itemId) == null) return false;   // step 6.14: a removed dish
            if (d.City != null && !CityOpen(d.City)) return false;   // step 9.2
            if (d.FoundIn != null && !State.Trips.Found.Contains(itemId)) return false;   // step 11.3
            if (d.RestaurantOnly && !AtRestaurant) return false;                             // step 3.7
            if (d.Machine != null && State.Furniture.MachineCount(d.Machine) == 0) return false;
            if (d.AlsoNeeds != null && State.Furniture.MachineCount(d.AlsoNeeds) == 0) return false;   // step 4.7
            if (d.RequiresUpgrade == Catalog.UpSpecial && d.Id != State.MenuMix.Chef.Special) return false;   // step 5.3: only this week's special
            // the recipe and everything it needs (herb fries need the fryer, even after selling the fryer back)
            for (string up = d.RequiresUpgrade; up != null; )
            {
                if (!Owns(up)) return false;
                UpgradeDef u = Catalog.Upgrade(up);
                up = u == null ? null : u.NeedsUpgrade;
            }
            return true;
        }

        /// <summary>True while at least one thing that can be sold as food is left (RULES §6 "sold out").</summary>
        public bool FoodLeft()
        {
            return ClassicFoodLeft() || NewMainLeft() || WagyuLeft();   // step 5.2
        }


        /// <summary>The food of the stand is left: a hot dog, fries or a burger.</summary>
        internal bool ClassicFoodLeft()
        {
            // step 4.2: an item switched off the menu does not count
            return (Avail(Catalog.HotDog) > 0 && !SwitchedOff(Catalog.HotDog)) || (HasFryer && Avail(Catalog.Fries) > 0 && !SwitchedOff(Catalog.Fries) && !PowerOff(Catalog.Fries))
                || (HasBurger && Avail(Catalog.Burger) > 0 && !SwitchedOff(Catalog.Burger));
        }

        /// <summary>Portions that can be served right now: on the shelf plus waiting in the warmer.</summary>
        public int Avail(string itemId)
        {
            MenuItemDef d = Catalog.Item(itemId);
            if (d != null && d.Uses != null)   // step 3.7: a dish can be made while all its ingredients are in stock
            {
                int n = int.MaxValue;
                for (int i = 0; i < d.Uses.Length; i++) n = Math.Min(n, State.Stock.Qty(d.Uses[i]));
                return n;
            }
            Tray t = State.Warmer.Get(itemId);
            return State.Stock.Qty(itemId) + (t == null ? 0 : t.Count);
        }

        /// <summary>Chance a passerby stops right now (before the sign bonus).</summary>
        public double StopChance()
        {
            return Demand.StopChance(State.Clock.Hour, PriceSenseDog(), HasFryer && !SwitchedOff(Catalog.Fries) && !PowerOff(Catalog.Fries), HasBurger && !SwitchedOff(Catalog.Burger), BurgerCrave, HerePlace.PriceSense)   // step 4.2: items off the menu do not draw people
                * (1.0 + Balance.Regulars.StopBoostPerFriend * State.Regulars.FriendsAt(State.City.Here))   // RULES §6: each regular at 4+ hearts +4% (step 4.5b: those of this street)
                * (State.ChaptersCompleted >= Balance.Progress.WordOfMouthChapter ? Balance.Progress.WordOfMouthMultiplier : 1.0)   // RULES §6/§17: Chapter 2 reward x1.05
                * CozyStopMultiplier()   // RULES §6: lingerers, musician, sing-along, ducking in from a shower
                * EspressoStopMultiplier()   // step 1.1: the espresso machine draws early birds and night owls
                * CleanStopMultiplier()   // step 1.3: x0.8 when the stand is a mess (under 40)
                * InspectorStopMultiplier()   // step 2.5: the health grade sticker
                * (StampActive ? Balance.Deals.StopMultiplier : 1.0)   // step 2.2: stamp card, passersby stop x1.06
                * SeasonStopMultiplier()     // step 1.2: summer food x0.9, a seasonal item on sale x1.05, Halloween candy x1.15
                * LabelStopMultiplier()      // step 3.7: what you are known as
                * Moments2StopMultiplier()  // step 4.5: moment boosts
                * (OwnerHas(OwnerCatalog.Host4) ? Balance.Owner.StopFactor : 1.0);   // step 5B.1
        }

        /// <summary>x1.10 in the breakfast (06-10) and late (22-06) bands once the espresso machine is owned, else 1.</summary>
        private double EspressoStopMultiplier()
        {
            if (!HasEspresso) return 1.0;
            int band = Demand.CraveIndex(State.Clock.Hour);
            return band == 0 || band == 4 ? Balance.Drinks.EspressoStopBoost : 1.0;
        }

        /// <summary>How many walkers pass per "hour-unit" right now (RULES §6 place x known x event).</summary>
        public double WalkerFactor()
        {
            double f = Demand.Walkers(State.Clock.Hour, HerePlace, State.Known, State.TodayEvent, State.Day);   // step 3.2: this street's traffic, weekends
            if (State.Rival.PactDays > 0 && !AtRestaurant && Rival.IsLunch(State.Clock.Minute)) f *= Balance.Rival.PactLunchWalkers;   // shared lunch special (RULES §15)
            f *= State.Weather.WalkerMultiplier(State.Clock.Minute);   // a shower: x1.7 at first, then x0.7 (RULES §11)
            f *= SeasonWalkerMultiplier();   // step 1.2: season, summer evenings, holiday late crowd
            f *= LabelWalkerMultiplier();    // step 3.7: a specialist gets word of mouth
            f *= TriviaWalkerMultiplier();   // step 4.8
            f *= 1.0 + State.Truck.BuzzOn(State.Day);   // step 4.1: a good food truck trip brings people to your place
            f *= Moments2WalkerMultiplier();   // step 4.5: events, moments and upgrades
            f *= Rules.Guests;   // step 7.2
            if (TipsOn && !AtRestaurant) f *= Balance.Tips.Walkers;
            if (!AtRestaurant && (MarcoDeal == "closed" || MarcoDeal == "fight")) f *= Balance.Stories.CornerShowWalkers;   // step 8.4
            f *= SilogWalkerMultiplier();   // menu pack 2: the early silog crowd
            f *= MatchWalkerMultiplier();   // step 9.1
            f *= CityWalkers;   // step 9.4
            f *= BuzzWalkerMultiplier();   // step 5B.3: yesterday's happy food lovers
            if (OwnerHas(OwnerCatalog.Ty5)) f *= Balance.Owner.WalkerFactor;   // step 5B.1
            return f;
        }

        /// <summary>
        /// How appealing your stand is compared with Marco's (RULES §13): your rating (the last 3 days; averaged with
        /// today once you have 5 ratings today) minus a penalty when your hot dog costs more than his, plus a little for
        /// a bigger menu and for specials. <paramref name="useToday"/> uses only today's rating (what decides the day at midnight).
        /// </summary>
        public double MyAppeal(bool useToday)
        {
            double ratio = State.Prices.Get(Catalog.HotDog) / State.Rival.Price;
            return AppealRating(useToday) - Balance.Rival.PricePenalty * (ratio - 1.0) + AppealVariety() + AppealSpecials();
        }

        private double AppealRating(bool useToday)
        {
            int n = Stats.Ratings.Count;
            double today = n > 0 ? Stats.AverageRating : Reputation;
            return useToday ? today : (n >= Balance.Rival.MyTodayMinRatings ? (Reputation + today) / 2.0 : Reputation);
        }

        private double AppealVariety()
        {
            int variety = (HasFryer ? 1 : 0) + (HasBurger ? 1 : 0) + (HasLemonade ? 1 : 0) + (HasCocoaPot ? 1 : 0) + (HasEspresso ? 1 : 0);
            return Balance.Rival.ExtraItemBonus * variety;
        }

        private double AppealSpecials() { return State.Specials.On && State.Specials.Total > 0 ? Balance.Rival.SpecialsBonus : 0.0; }

        /// <summary>Share of interested passersby who go across the road right now (Marco at the corner, the street's rival at a restaurant).</summary>
        public double RivalStealChance { get { double p; return RivalOpenHere(out p) ? p : 0.0; } }

        public PriceLabel PriceLabel { get { return State.Prices.Label(HasFryer); } }

        /// <summary>Cash minus the principal still owed to the bank (RULES §21).</summary>
        public double CashNotCountingLoans { get { return State.Bank.CashNotCountingLoans(State.Wallet.Cash); } }

        /// <summary>Profit so far today, not counting borrowed money (RULES §17).</summary>
        public double ProfitToday { get { return State.Ledger.ProfitToday(State.Wallet.Book); } }

        // ---------- internal helpers used by the guest code ----------

        internal int NextGuestId() { return _nextGuestId++; }

        /// <summary>On day 1 the first non-regular passerby after 11:00 is the food critic (RULES §14); step 4.4 street critics work the same way.</summary>
        internal bool TryMakeCritic(Guest g)
        {
            if (!Critic.Active || Critic.State != CriticState.Waiting || State.Clock.Closed || State.Clock.Minute < Critic.FromMinute) return false;
            Critic.State = CriticState.Sent;
            g.IsCritic = true;
            if (Critic.Def != null) g.CriticName = Critic.Def.Name;
            g.PatienceLeft *= Balance.Critic.PatienceMultiplier;
            return true;
        }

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

        // ---------- running time ----------

        /// <summary>
        /// Feed real elapsed time (already multiplied by the speed) into the game. It is chopped into
        /// steps of at most 0.1 s (RULES §1). Does nothing at midnight or after game over.
        /// </summary>
        public void Advance(double simSeconds)
        {
            if (simSeconds > Balance.Time.MaxSimSecondsPerFrame) simSeconds = Balance.Time.MaxSimSecondsPerFrame;
            if (_inShop) return;   // step 3.1: the game waits while the player is building
            while (simSeconds > 1e-9 && Phase == DayPhase.Open)
            {
                if (Asking) return;   // the game waits for the player's answer (a moment, or a story card)
                double dt = Math.Min(Balance.Time.MaxTickSeconds, simSeconds);
                Tick(dt);
                simSeconds -= dt;
            }
        }

        /// <summary>One simulation step of dt (at most 0.1) sim-seconds.</summary>
        public void Tick(double dt)
        {
            BindOwn();   // step 6.14
            if (_loadNotice != null) { Events.RaiseNotice(_loadNotice); _loadNotice = null; }   // step 5.4
            if (Phase != DayPhase.Open) return;
            GameClock clock = State.Clock;

            _now += dt;   // step 3.4
            clock.FastForward = clock.Closed && QueueList.Count == 0 && ServiceIdle();
            int hourBefore = (int)Math.Floor(clock.Hour);
            double minutesAdded = clock.Advance(dt);

            // wages are paid per hour on duty while the stand is running, not during fast-forward (RULES §10)
            if (!clock.FastForward)
            {
                TickGrowth(Math.Min(23, hourBefore), minutesAdded);   // step 2.1: XP and the day's tallies, same minutes as the wages
                double pay = PayNow(State.Staff.WagesPerHour(Math.Min(23, hourBefore), HasFryer) * minutesAdded / 60.0);   // step 5B.1
                if (pay > 0)
                {
                    State.Wallet.Spend(pay);
                    State.Ledger.Wages += pay;
                }
            }
            if (!clock.Closed && State.Staff.EveryStationStaffed(Math.Min(23, hourBefore), HasFryer)) Stats.FullCrewMinutes += minutesAdded;
            TickWarmer(minutesAdded);
            TickTruck();   // step 4.1: the truck runs on the same game minutes (its own dice)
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
                CleanClosing();   // step 1.3: closing clean-up
                Events.RaiseClosingTime();
            }

            if (!clock.Closed) TickBroth(minutesAdded);   // step 4.7: the pot only simmers while you are open
            if (!clock.Closed) TickPub();   // step 4.8: kegs and the trivia notice
            if (!clock.Closed && TableServiceOn) Stats.WaiterOnShift = true;   // step 5.3
            TickCozy(dt);
            TickClean(dt);
            _spawnTimer -= dt;
            if (_spawnTimer <= 0 && StandClosedReason != null) _spawnTimer = 1.0;   // step 7.3: nobody comes to a closed stand
            if (_spawnTimer <= 0)
            {
                Ai.Spawn();
                _spawnTimer = Rng.Range(Balance.Guests.SpawnMinSeconds, Balance.Guests.SpawnMaxSeconds) / Math.Max(0.05, WalkerFactor());
            }

            TickRegulars();
            TickInspector();   // step 2.5
            if (!JumpInRunning) TickMoments();   // step 11.1: moments, cook-offs and story cards wait for the rush to end
            TickSeasons();
            TickMoments2();   // step 4.5
            TickPet(dt);   // step 8.8
            _progressTimer -= dt;
            if (_progressTimer <= 0) { _progressTimer = 0.5; State.Progress.Check(this); State.Tutorial.Check(this); _storyLook = true; }
            State.Staff.UpdateFactors(Math.Min(23, (int)Math.Floor(clock.Hour)), clock.OpenMinute / 60, HasFryer);
            TickRush(dt);
            Service.Update(dt);
            if (HasTill2) Service2.Update(dt);   // step 3.4: window 2
            if (AtRestaurant) TickTables(dt);   // step 3.4: groups, tickets and waiters (nothing happens without a waiter on duty)
            TickDelivery(dt, minutesAdded);   // step 4.3: app orders and couriers (nothing while the app is off)

            for (int i = GuestList.Count - 1; i >= 0; i--)
            {
                if (i >= GuestList.Count) continue;
                Ai.Update(GuestList[i], dt);
            }
            FlushRemovals();
            TickJumpIn(dt);   // step 11.1: after the windows have moved (reads only, until you press Jump in)
            if (_storyLook && !JumpInRunning) { _storyLook = false; TickTrips(); TickCookOff(); TickStories(); }   // step 8.1: after the line has moved
        }

        /// <summary>Regulars who are planned for today walk up at their time (RULES §12).</summary>
        private void TickRegulars()
        {
            if (StandClosedReason != null) return;   // step 7.3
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

        /// <summary>Plan the day's two manager moments (RULES §15): about 10:24-12:36 and 14:12-18:42.</summary>
        private void PlanMoments()
        {
            unchecked
            {
                Rng rng = new Rng(State.Rng.State ^ (uint)(State.Day * 3266489917u) ^ 0x2C1B3C6Du);
                _momentTimes[0] = (Balance.Cozy.FirstMomentHour + rng.Range(0, Balance.Cozy.FirstMomentSpread)) * 60.0;
                _momentTimes[1] = (Balance.Cozy.SecondMomentHour + rng.Range(0, Balance.Cozy.SecondMomentSpread)) * 60.0;
            }
            PlanNoiseSlot();   // step 4.5
            _momentNext = 0;
            PendingMoment = null;
            // Marco comes by in the morning, before the lunch rush (RULES §13)
            if (State.Rival.Active && State.Rival.StopsByToday) _momentTimes[0] = Math.Min(_momentTimes[0], Balance.Rival.StopsByBeforeMinute - 10);
        }

        /// <summary>When a planned moment is due and the line is short, offer one that fits: Marco if he is due, else a random one (RULES §15).</summary>
        private void TickMoments()
        {
            if (PendingMoment != null || _momentNext >= _momentTimes.Length) return;
            GameClock clock = State.Clock;
            Rival rv = State.Rival;
            if (rv.StopsByToday && clock.Minute > Balance.Rival.StopsByLastMinute) rv.StopsByToday = false;   // too busy all morning: he gives up
            if (clock.Closed || clock.FastForward || clock.Minute < _momentTimes[_momentNext] || QueueList.Count > 1 || !ServiceIdle()) return;
            _momentNext++;
            if (TryHolidayMoment()) return;   // step 1.2: trick-or-treat / gifts take the first free slot
            if (TryEventMoment()) return;     // step 4.5: the road works sign and the generator
            if (rv.Active && rv.StopsByToday) OfferMoment(MomentIds.RivalVisit);
            else OfferRandomMoment();
        }

        /// <summary>Marco stops by: open the "team up / buy / no thanks" moment (once a day).</summary>
        internal void OfferRivalVisit()
        {
            Rival rv = State.Rival;
            rv.StopsByToday = false;
            Moment m = new Moment { Id = MomentIds.RivalVisit, Title = Rival.Owner + " from " + Rival.ShopName + " stops by",
                Text = "\"Hey, neighbour. Instead of fighting over the lunch crowd, how about a shared lunch special for the next 2 days? We both put it on the board and send people each other's way.\"" };
            m.Options.Add(new MomentOption { Label = "Deal, let's team up", Detail = "2 days: he sends no lunch guests away from you, +10% guests 11:30-14:00" });
            m.Options.Add(new MomentOption
            {
                Label = "Buy one of his hot dogs", Detail = Wallet.Money(rv.Price) + ": see what you are up against",
                DisabledReason = State.Wallet.Cash < rv.Price ? "Not enough cash." : null
            });
            m.Options.Add(new MomentOption { Label = "No thanks, may the best stand win", Detail = "Nothing changes (he likes you a bit less)" });
            PendingMoment = m;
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
                AcceptStock(def.ItemId, def.Portions, def.Quality, def.Price);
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
            JumpInClose();   // step 11.1: a rush still running ends here

            DeliveryMidnight();   // step 4.3: before the tickets are cleared below
            AbandonTableGroups();   // step 3.4: tables still waiting for food give up (nothing charged)
            TruckMidnight();   // step 4.1: the truck comes home: crew paid, leftovers back on the shelves (before the spoil report)
            // guests still eating give their rating now
            for (int i = 0; i < GuestList.Count; i++) if (GuestList[i].Order != null && !GuestList[i].Rated) Ai.Rate(GuestList[i]);

            NeedsMidnight();   // step 5B.3: after the last ratings
            OwnDishMidnight();   // step 6.14: before the goals, the report and the paper
            MasteryMidnight();   // step 11.2: likewise

            // loan payment comes before the bankrupt check (RULES §21)
            State.Bank.PayNight(State.Wallet, State.Ledger);
            Moments2Bills();   // step 4.5: the noise fine and the heater's gas, before the bankrupt check
            CityMidnight();   // step 3.2: the stand's day, the stand earning by itself, rent from the 8th night
            FranchiseMidnight();   // step 5.5: after the other places' ratings and history, before the bankrupt check and the chapters
            WorldMidnight();   // step 9.2: half pay on the road, and the goals (a reward counts before the bankrupt check)
            LandmarkMidnight();   // step 14.0: ticket money counts before the bankrupt check
            StaffMoneyMidnight();
            TownStoriesMidnight();   // steps 8.4 to 8.6   // step 8.3: loans come back and friends' places pay, before the bankrupt check
            PetMidnight();   // step 8.8
            TripMidnight();   // step 11.3: a postcard nobody answered
            CookOffMidnight();   // step 8.7: before the bankrupt check (a prize counts) and the paper
            TempMidnight();   // step 5.2: temps are paid before the bankrupt check, and are gone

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
                else if (!CityForgives(Catalog.Bands[i])) k = Math.Max(Balance.Known.Min, k - Balance.Known.Fade);   // step 9.4
                State.Known[id] = k;
            }

            if (Stats.Served > State.BestDayServed) State.BestDayServed = Stats.Served;
            YearMidnight();   // step 1.2: this year's totals (New Year's Eve prints them)
            State.LingeredYesterday = Stats.Lingered;   // tomorrow's small boost (RULES §6)

            // the rival: who won the day, how Marco reacts, and the paper announcing him (RULES §13)
            PendingMoment = null;
            StoryCardNow = null;   // step 8.1 (only possible without the Unity window): not answered, it comes again
            bool rivalWon = false;
            bool marco = MarcoHere;   // step 4.4: he only competes at the corner
            if (marco)
            {
                State.Rival.Midnight(Rng, MyAppeal(true), Stats.WentToRival, MarcoDeal != "partner");
                rivalWon = State.Rival.LastWon;
            }
            else if (State.Rival.PactDays > 0) State.Rival.PactDays--;   // a shared lunch special still runs out while you are away
            bool rivalAnnounced = Rules.Rival && !AtRestaurant && State.Rival.MaybeAnnounce(State.Day, State.Tutorial.On, State.DaysPlayed);
            List<StreetRival> streetAnnounced = new List<StreetRival>();
            StreetRival competed = StreetRivalsMidnight(streetAnnounced);   // step 4.4
            if (competed != null) rivalWon = competed.LastWon;
            CleanMidnight();   // step 1.3: closing score and the spotless streak
            _townNews.Clear();
            BondsMidnight();   // step 8.3: before the growth, so a clash counts towards handing in notice
            GrowthMidnight();   // step 2.1: morale, stress, raises, notices
            Moments2Staff();    // step 4.5: days worked, and a rest after going home ill
            StaffLeftMidnight();   // step 8.3: after the leavers have left
            State.Progress.Midnight(this);   // records, goals, chapter rewards, achievements (after the rival, so his streak counts)
            int skillPoints = OwnerMidnight();   // step 5B.1: after the chapters
            string newName = CuisineMidnight();   // step 3.7: today's sales join the 7-day mix; the "known as" label (after the chapters)
            List<ReviewEffect> reviews = CriticsMidnight();   // step 4.4: after the label (a Specialist is reviewed sooner)
            if (State.Suppliers.Pending != null) ApplyBadBatch(0);   // nobody answered (only possible without the Unity window): sent back
            StreetChangesMidnight();   // step 4.6: after the chapters, before the paper
            LoyaltyMidnight();   // step 2.3: fading points and level-ups
            InspectorChapterCheck();   // step 2.5: Chapter 2 just done? plan the first visit

            RescueRepay();   // step 1.6: the family loan takes its $20 on a good night
            bool over = Rules.Bankruptcy && State.Bank.CheckBankrupt(State.Wallet.Cash);
            if (!Rules.Bankruptcy) State.Bank.RedNights = 0;   // step 7.2: no Money trouble either
            RescueAfterCheck(over);   // step 1.6: Money trouble after the first red night
            if (over) State.Staff.ClearTempBookings();   // step 5.2

            ChallengeMidnight(over);   // step 7.3
            MarketMidnight(over);   // step 5B.2: tonight's supplier prices, after the chapters and before the paper and the order

            if (!over)
            {
                State.NextEventId = RollEvent(State.Day + 1);   // step 1.2: the season's list; holidays replace it
                State.NextEventId = NewEventFor(State.Day + 1, State.NextEventId);   // step 4.5: a running spell or a new event replaces it
                ApplyWeatherLock(Mode.Upcoming, State.Day + 1, ref State.NextEventId, State.NextWeather);   // step 7.2
                PlanTomorrowWeather();
                ApplyWeatherLock(Mode.Upcoming, State.Day + 1, ref State.NextEventId, State.NextWeather);
                CityWeather(true);   // step 9.2
            }

            LastReport = BuildReport(over);
            LastReport.SkillPoints = skillPoints;   // step 5B.1
            FillOwnDishReport(LastReport);   // step 6.14
            FillSpoilReport(LastReport);   // step 2.4
            RecordTrendDay(LastReport);   // step 6.13: the finished day goes into Trends
            LastReport.MarketLine = over ? "" : MarketReportLine();   // step 5B.2
            LastReport.NeedsLine = NeedsReportLine();   // step 5B.3
            LastReport.StaffLines.AddRange(Stats.StaffLines);
            LastReport.TeamLine = BuildTeamLine(Stats);
            LastReport.Inspection = Stats.Inspection;
            LastReport.InspectionLine = Stats.Inspection != null ? Stats.Inspection.ReportLine : "";
            LastReport.Truck = _truckReport;   // step 4.1
            LastReport.TruckLine = _truckReport != null ? _truckReport.Line : "";
            LastReport.RivalAnnounced = rivalAnnounced;
            LastReport.RivalWon = rivalWon;
            LastReport.MarcoToday = marco;   // step 4.4
            if (marco && MarcoDeal == "partner") LastReport.RivalWon = false;   // step 8.4: partners have no contest
            LastReport.StreetRivalId = competed != null ? competed.Id : "";
            LastReport.RivalActive = (marco && MarcoDeal != "partner") || competed != null;
            LastReport.RivalName = marco ? Rival.ShopName : competed != null ? competed.Def.Shop : "";
            for (int i = 0; i < streetAnnounced.Count; i++) LastReport.StreetAnnounced.Add(streetAnnounced[i].Id);
            LastReport.Reviews.AddRange(reviews);
            LastReport.KnownAsLine = KnownAsReportLine();   // step 3.7
            LastReport.CuisineLine = CuisineSoldLine();
            LastReport.NewKnownAs = newName;
            LastReport.News.AddRange(Newspaper.Build(this, LastReport));
            RescuePaper();   // step 1.6
            ClipPaper(LastReport);   // step 1.4: cuttings for the scrapbook
            if (Calendar.DayOfYear(State.Day) == Calendar.DaysPerYear) State.Year.Clear();   // the year in review is printed: start a new year
            Phase = over ? DayPhase.GameOver : DayPhase.Midnight;   // (a finished challenge stays at midnight)
            State.PendingOrder.Clear();
            State.PendingTiers.Clear();
            ClearStandingResult();
            ClearTruckCrewFlags();   // step 4.1: the crew are back for tomorrow's plans
            if (!over) SitesEndOfNight();   // step 5.1: tonight's planned staff moves and move to another restaurant, before the order is filled
            if (!over) FillStandingOrders();   // step 3.6: tonight's order starts with the standing lines
            Events.RaiseDayEnded(LastReport);
            if (over) Events.RaiseGameOver();
        }

        private DayReport BuildReport(bool over)
        {
            Ledger l = State.Ledger;
            DayReport r = new DayReport();
            r.Day = State.Day;
            r.TodayEventHeadline = State.TodayEvent.TodayTitle;
            r.Season = Season;
            r.Holiday = Holiday != null ? Holiday.HolidayName : null;
            r.OpenCash = l.OpenCash;
            r.Sales = l.Sales;
            r.Tips = l.Tips;   // step 11.1
            r.RushLine = JumpInReportLine();
            r.Wages = l.Wages;
            r.LeanTeam = OwnerHas(OwnerCatalog.Ty4);   // step 5B.1
            r.RushDeliveries = l.Rush;
            r.AdsAndEquipment = l.Equipment;
            r.Borrowed = l.Borrowed;
            r.LoanPayment = l.LoanPayment;
            r.Rent = l.Rent;                    // step 3.2
            r.Upkeep = l.Upkeep; r.Property = l.Property;   // step 5.4
            r.TruckSales = l.TruckSales; r.TruckCosts = l.TruckCosts; r.TruckWages = l.TruckWages; r.TruckSold = l.TruckSold;   // step 4.1
            r.StandSales = Stats.StandSales;
            r.StandLine = Stats.StandLine ?? "";
            r.StandingLine = StandingReportLine();   // step 3.6
            r.TilesWalked = Stats.TilesWalked;   // step 3.3
            r.WalkSeconds = Stats.WalkSeconds;
            r.KitchenLine = AtRestaurant ? KitchenReportLine(Stats.TilesWalked, Stats.WalkSeconds) : "";
            r.TableGroups = Stats.TableGroups; r.TableGuests = Stats.TableGuests; r.GroupsNoTable = Stats.GroupsNoTable; r.GroupsGaveUp = Stats.GroupsGaveUp; r.Window2Served = Stats.Window2Served;   // step 3.4
            r.TableLine = AtRestaurant ? TableServiceLine(Stats) : "";
            r.Window2Line = AtRestaurant && State.Furniture.HasTill2 ? "Window 2 served " + Stats.Window2Served + (Stats.Window2Served == 1 ? " guest." : " guests.") : "";
            r.PlaceName = HerePlace.Name;
            FillDeliveryReport(r);   // step 4.3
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
            r.OtherSpending = l.Other;
            r.ExtraIncome = l.Extra;   // step 4.5
            r.FriendPlaces = l.FriendPlaces;   // step 8.3
            r.MarcoShare = l.MarcoShare;   // step 8.4
            r.Rewards = l.Rewards;
            r.GoalsReached.AddRange(State.Progress.GoalsToday);
            r.ChaptersDone.AddRange(State.Progress.ChaptersToday);
            r.Achievements.AddRange(State.Progress.AchievementsToday);
            r.WentToRival = Stats.WentToRival;
            r.Greetings = Stats.Greetings;
            r.UsualReady = Stats.UsualReady;
            r.Lingered = Stats.Lingered;
            r.CleanOpen = Stats.CleanOpen; r.CleanClose = Stats.CleanClose; r.CleanLowest = Stats.CleanLowest;
            r.Spills = Stats.Spills; r.MessesWiped = Stats.MessesWiped; r.ClosingCleanUp = Stats.ClosingCleanUp;
            r.ExtraSodas = Stats.ExtraSodas;
            r.PatioCozy = CozyPoints;
            r.PatioLine = CozyPoints > 0 ? CozyText() : "";   // step 3.1
            r.DuckedIn = Stats.DuckedIn;
            r.SingAlong = Stats.SingAlong;
            r.Rained = State.Weather.AnyRainToday && State.Weather.Start < State.Clock.Minute;
            r.ShowerTomorrow = !over && State.NextWeather.Shower;
            r.Comments.AddRange(Stats.Comments);
            r.NewStories.AddRange(Stats.NewStories);
            r.MasteryLines.AddRange(Stats.MasteryLines);   // step 11.2
            r.LandmarkLines.AddRange(Stats.LandmarkLines);   // step 14.0
            r.FreeMeals = Stats.FreeMeals; r.FreeWorth = Stats.FreeWorth;
            foreach (KeyValuePair<string, int> kv in Stats.CombosSold) r.CombosSold[kv.Key] = kv.Value;
            r.SupplierLines.AddRange(Stats.SupplierLines);
            r.SuppliersLine = SuppliersLine(Stats.SupplierLines);
            r.FreeMealsLine = FreeMealsText(Stats.FreeMeals, Stats.FreeWorth) ?? "";
            r.DealsLine = DealsLine(Stats.CombosTotal, Stats.FreeMeals, Stats.FreeWorth);
            r.TriviaLine = TriviaReportLine();   // step 4.8
            r.Sites.AddRange(Stats.SiteRows);   // step 5.1
            for (int i = 0; i < Stats.SiteRows.Count; i++) r.SiteLines.Add(Stats.SiteRows[i].Line);
            r.SiteSales = l.SiteSales; r.SiteFood = l.SiteFood; r.SiteWages = l.SiteWages; r.SiteRent = l.SiteRent;
            r.SpiceLine = SpiceReportLine();   // menu pack 6
            r.FranchiseFees = l.FranchiseFees; r.FranchiseSigned = l.FranchiseSigned;   // step 5.5
            r.FranchiseLine = Stats.FranchiseCount > 0 ? "Franchises (" + Stats.FranchiseCount + "): +" + Dollars(l.FranchiseFees) + " fees" : "";
            for (int i = 0; i < State.Regulars.All.Count; i++)
            {
                Regular rg = State.Regulars.All[i];
                r.Regulars.Add(new RegularDayInfo
                {
                    Id = rg.Def.Id, Name = rg.Name, Met = rg.Met, Hearts = rg.Hearts,
                    Note = rg.Note.Length > 0 ? rg.Note : (rg.Came ? "Came" : (rg.Plan ? "Did not make it" : "Not today"))
                });
            }
            if (r.InTheRed && !over && Rules.Bankruptcy)
            {
                r.RedWarning = "You are " + Wallet.Money(-State.Wallet.Cash) + " in the red. Get back above $0 by tomorrow at midnight, or the stand goes bankrupt and the game is over. "
                    + (State.Bank.HasLoan ? "Sell more or pay less for stock." : "A loan from Money, Loans can tide you over.");
            }
            if (over)
            {
                r.RedWarning = "Day " + State.Day + " ended " + Wallet.Money(-State.Wallet.Cash) + " in the red, the second night in a row. The bank has closed the stand.";
            }
            r.NextEventHeadline = NextHeadline();   // step 4.5: "Road works, day 2 of 3"
            r.NextEventText = State.NextEvent.Text;
            foreach (KeyValuePair<string, int> kv in Stats.SoldByItem) r.SoldByItem[kv.Key] = kv.Value;
            for (int i = 0; i < Catalog.Items.Length; i++) r.StockLeft[Catalog.Items[i].Id] = State.Stock.Qty(Catalog.Items[i].Id);
            for (int i = 0; i < Catalog.Ingredients.Length; i++) r.StockLeft[Catalog.Ingredients[i].Id] = State.Stock.Qty(Catalog.Ingredients[i].Id);
            for (int i = 0; i < Catalog.Extras.Length; i++) r.StockLeft[Catalog.Extras[i].Id] = State.Stock.Qty(Catalog.Extras[i].Id);
            foreach (KeyValuePair<string, int> kv in Stats.ExtrasUsed) r.ExtrasUsed[kv.Key] = kv.Value;
            return r;
        }

        // ---------- the next morning ----------

        /// <summary>
        /// Pay for and receive the overnight order, then start the next day. Returns false (and does
        /// nothing) if it is not midnight or the order costs more than the cash.
        /// </summary>
        public bool StartNextDay()
        {
            BindOwn();   // step 6.14
            if (Phase != DayPhase.Midnight || ChallengeFinished) return false;
            double total = OrderTotal();
            if (total > 0 && total > State.Wallet.Cash + 1e-9) return false;
            if (OrderBlockReason() != null) return false;   // step 2.4: the cooler is too small for this order
            _rescueOpen = false;   // step 1.6

            ApplyPendingRules();   // step 7.2: rules changed yesterday count from this morning
            AgeStock();   // step 2.4: every batch loses a night; the ones at 0 go in the bin (the report already counted them)

            State.Wallet.Spend(total);
            List<KeyValuePair<string, int>> orderLines = new List<KeyValuePair<string, int>>(State.PendingOrder);
            bool any = LoyaltyDeliver(orderLines);   // step 2.3: points, bad batch held back, tiers, free samples
            if (any)
            {
                State.LastOrder.Clear();
                foreach (KeyValuePair<string, int> kv in State.PendingOrder) if (kv.Value > 0) State.LastOrder[kv.Key] = kv.Value;
            }
            State.PendingOrder.Clear();

            if (any) State.Tutorial.Note(Tutorial.FlagRestock);
            State.Day++;
            State.Sites.MovedTonight = false;   // step 5.1
            TravelMorning();   // step 9.2
            TripMorning();   // step 11.3: home again, or off (before the rests)
            CityMorning();   // step 3.2: move into the restaurant, or back to the stand
            State.TodayEventId = State.NextEventId;
            State.Weather.CopyPlan(State.NextWeather);
            ApplyWeatherLock(Rules, State.Day, ref State.TodayEventId, State.Weather);   // step 7.2
            if (State.TodayEvent.Snow) RainMudAtOpening();
            State.Specials.RollOver();   // last night's leftovers go on the board
            int newApplicants = State.Staff.NewMorning(Rng, State.Reputation);
            StoryApplicants();   // step 8.2
            GrowthMorning();   // step 2.1: who rests today (sick days roll the dice only for unhappy people)
            TempMorning();   // step 5.2: booked temps join (after the rests, before the opening time is worked out)
            BeginMorning();
            State.Ledger.RestockPaid = total; // information for the report (the ledger is not saved)
            Events.RaiseDayStarted(State.Day);
            if (newApplicants > 0) Events.RaiseNotice(newApplicants + " new applicant" + (newApplicants > 1 ? "s" : "") + ". See Team, Hire.");
            if (OpenedLate) Events.RaiseNotice("Opening late. Nobody was scheduled at " + GameClock.Format(State.Clock.PlannedOpenMinute) + ", so the stand opens at " + GameClock.Format(State.Clock.OpenMinute) + ".");
            return true;
        }

        /// <summary>Set up the morning: clock, empty street, fresh counters, save snapshot.</summary>
        private void BeginMorning()
        {
            GameClock clock = State.Clock;
            int planned = Math.Max(clock.PlannedOpenMinute, Rules.OpenFrom * 60);   // step 7.3
            TruckPlanMorning();   // step 4.1: the truck's crew are off today's grid before the opening time is worked out
            // nobody scheduled at the planned time: the stand opens at the first scheduled hour (RULES §1)
            int open = State.Staff.FirstStaffedHour(planned / 60, HasFryer) * 60;
            if (open < planned) open = planned;
            OpenedLate = open > planned;
            int cover = State.Staff.CoverEndHour(open / 60, HasFryer) * 60;
            int want = clock.WantedCloseMinute;
            int close = Math.Max(open + 60, Math.Min(want, cover));
            if (Rules.OpenUntil > 0) close = Math.Min(close, Rules.OpenUntil * 60);
            if (cover <= open || close < open) close = open;
            clock.StartDay(open, close);

            for (int i = 0; i < GuestList.Count; i++) Events.RaiseGuestRemoved(GuestList[i]);
            GuestList.Clear();
            QueueList.Clear();
            _removals.Clear();
            Service.Reset();
            Service2.Reset();   // step 3.4
            _groups.Clear(); _waiters.Clear(); _tickets.Clear(); _now = 0;
            State.Warmer.ClearFood();
            ClearStandingResult();   // step 3.6
            _drained = false;
            _seatTaken = new bool[0];
            _seatKeys = new int[0];   // a new morning: nobody is seated, so seats are not matched with the old ones
            RefreshSeats();
            Stats = new DayStats();
            State.OwnDishes.NewMorning();   // step 6.14: after the last guests are gone
            _kitchenToday.Clear();   // step 3.3: the heat map starts again every morning (it is kept through the night)
            FoldMorningSpoil();   // step 2.4
            BrothMorning();   // step 4.7
            PubMorning();   // step 4.8
            Stats.SupplierLines.AddRange(State.Suppliers.MorningLines);   // step 2.3: level-ups and samples from the overnight delivery (saved, so a loaded morning keeps them)
            GrowthDayLines();
            State.Progress.NewMorning();
            Critic.Reset(AtRestaurant ? 0 : State.DaysPlayed);   // the first day's critic visits the stand
            State.Regulars.PlanDay(State.Rng.State, State.Day, (StampActive ? Balance.Deals.RegularComeMultiplier : 1.0) * (OwnerHas(OwnerCatalog.Host2) ? Balance.Owner.RegularFactor : 1.0), State.City.Here);   // step 5B.1   // who comes today (own dice, so a loaded save plays the same)
            bool rivalOpened = false;
            if (Rules.Rival) rivalOpened = State.Rival.Morning(State.Rng.State, State.Day);
            else { State.Rival.StopsByToday = false; State.Rival.SignatureToday = false; }   // step 7.2
            if (AtRestaurant) { State.Rival.StopsByToday = false; rivalOpened = false; }   // step 4.4: Marco stays at the corner
            StreetChangesMorning();   // step 4.6
            StreetMorning();   // step 4.4: street rivals and this street's critic
            DailyCritic();   // step 7.3
            if (StandClosedReason != null) Events.RaiseNotice(StandClosedReason);
            FitMenuCap(FoodsNowOn());
            PlanMoments();
            if (State.Suppliers.Pending != null) PendingMoment = BuildBadMoment();   // step 2.3: a bad batch waits before the first guest
            CozyMorning();
            SeasonMorning();
            Moments2Morning();   // step 4.5
            CleanMorning();
            StoryMorning();   // step 8.1: after the regulars' plan, before the save snapshot
            CookOffTidy();   // step 8.7
            PetMorning();   // step 8.8
            JumpInMorning();   // step 11.1
            InspectorMorning();   // step 2.5: plan, fix and check today's visit (before the save snapshot)
            EnsureSpecial();   // step 5.3: a restaurant without this week's offers gets them (before the save snapshot)
            State.Wallet.OpenBooks();
            State.Ledger.Reset(State.Wallet.Cash);
            _spawnTimer = Balance.Guests.FirstSpawnSeconds;
            Phase = DayPhase.Open;
            State.Staff.UpdateFactors(open / 60, open / 60, HasFryer);

            _tasteSeed = State.Rng.State;   // step 3.1: guests' taste has its own dice, seeded from this (a loaded morning has the same number)
            DeliveryMorning();   // step 4.3: its own dice, seeded from the same number
            MorningSnapshot = new SaveState();
            State.Save(MorningSnapshot);
            TruckLeaveMorning();   // step 4.1: fees and loading happen after the snapshot, so a loaded morning sends it out again
            CookOffDayStart();   // step 8.7: the same for the cook-off portion
            PetDayStart();   // step 8.8
            if (Calendar.IsFirstDayOfSeason(State.Day)) Events.RaiseNotice(Calendar.Name(Season) + " is here. " + SeasonBlurb(Season));
            if (Holiday != null) Events.RaiseNotice("Today is " + Holiday.HolidayName + "! " + Holiday.Text);
            if (rivalOpened) Events.RaiseNotice(Rival.ShopName + " opened across the street. They want your lunch crowd: keep prices fair and ratings high.");
        }
    }
}
