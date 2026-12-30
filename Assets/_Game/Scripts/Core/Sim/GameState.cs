using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// The one root object that holds everything a save needs: day number, clock, cash, stock, prices,
    /// owned upgrades, how well known you are, past ratings, events, the overnight order, the bank, the
    /// staff and the random generator. The runtime stuff that only exists during a day (guests walking
    /// around, the line, the cooking timer) lives in <see cref="Simulation"/> instead, because a save
    /// is always a "start of the morning" snapshot.
    /// </summary>
    public sealed partial class GameState
    {
        public int Day = 1;
        /// <summary>Step 7.1: the game mode and its rules. Left out of a Story save.</summary>
        public ModeState Mode = new ModeState();
        /// <summary>How long you have played: 1 on the first day (a sandbox game may begin in a later season).</summary>
        public int DaysPlayed { get { return Day - Mode.FirstDay + 1; } }
        /// <summary>Chapters done, for "is this open yet?" only: all of them with "everything unlocked".</summary>
        public int UnlockChapters { get { return Mode.Rules.AllUnlocked ? ProgressCatalog.Chapters.Length : ChaptersCompleted; } }

        /// <summary>Hand today's rules to the parts that keep their own switch.</summary>
        internal void ApplyRuleFlags()
        {
            ModeRules r = Mode.Rules;
            if (Wallet.Unlimited != r.UnlimitedMoney) Wallet.SetUnlimited(r.UnlimitedMoney);
            Market.RuleOff = !r.NeedsAndMarket;
            Needs.RuleOff = !r.NeedsAndMarket;
            Staff.MoodOff = !r.StaffMood;
            Prices.Cap = r.MaxPrice;
            Specials.Cap = r.MaxPrice;
            Staff.RelativeAnyHour = r.OpenFrom > 0;
        }
        public readonly GameClock Clock = new GameClock();
        public readonly Wallet Wallet = new Wallet();
        public readonly Ledger Ledger = new Ledger();
        public Inventory Stock = new Inventory();
        public readonly Pricing Prices = new Pricing();
        public readonly HashSet<string> Owned = new HashSet<string>();
        public readonly Dictionary<string, double> Known = new Dictionary<string, double>();
        public readonly List<double> RepHistory = new List<double>();
        public string TodayEventId = Catalog.EventQuiet;
        public string NextEventId = Catalog.EventQuiet;
        public readonly Dictionary<string, int> PendingOrder = new Dictionary<string, int>();
        public readonly Dictionary<string, int> LastOrder = new Dictionary<string, int>();
        /// <summary>Tonight's quality tier per product (0 Standard, 1 Select, 2 Reserve; step 2.3). Only exists at midnight, so it is not saved.</summary>
        public readonly Dictionary<string, int> PendingTiers = new Dictionary<string, int>();
        public readonly Bank Bank = new Bank();
        public Roster Staff = new Roster();
        public readonly Warmer Warmer = new Warmer();
        public readonly Specials Specials = new Specials();
        public RegularBook Regulars = RegularBook.NewGame();
        public readonly Rival Rival = new Rival();
        /// <summary>The rivals of the rented streets, and the critics' visits and reviews (step 4.4).</summary>
        public readonly StreetRivalBook StreetRivals = new StreetRivalBook();
        public readonly CriticBook Critics = new CriticBook();
        public readonly Progress Progress = new Progress();
        /// <summary>Step 4.5: the running multi-day event, and what manager moments leave behind.</summary>
        public readonly Spell Spell = new Spell();
        /// <summary>Changing neighbourhoods (step 4.6).</summary>
        public readonly StreetChangeBook StreetChanges = new StreetChangeBook();
        public readonly Moments2State Moments2 = new Moments2State();
        /// <summary>Step 4.7b: the cosmetics you own and wear.</summary>
        public readonly StyleState Style = new StyleState();
        /// <summary>Today's rain (saved with the morning).</summary>
        public readonly Weather Weather = new Weather();
        /// <summary>Tomorrow's rain, planned at midnight with tomorrow's event (the paper hints at a shower).</summary>
        public readonly Weather NextWeather = new Weather();
        public readonly Tutorial Tutorial = new Tutorial();
        /// <summary>Guests who lingered at the tables yesterday (RULES §6: +2% each today, max +15%).</summary>
        public int LingeredYesterday;
        /// <summary>This year's running totals (step 1.2), printed on New Year's Eve.</summary>
        public readonly YearTotals Year = new YearTotals();
        /// <summary>Cleanliness score, messes and the spotless streak (step 1.3).</summary>
        public readonly CleanState Clean = new CleanState();
        /// <summary>Story levels, clippings and photo records (step 1.4).</summary>
        public readonly ScrapbookState Scrapbook = new ScrapbookState();
        public readonly RescueState Rescue = new RescueState();
        /// <summary>Stamp card and combos (step 2.2).</summary>
        public readonly DealsState Deals = new DealsState();
        /// <summary>Supplier loyalty points, tiers of the last order and a waiting bad batch (step 2.3).</summary>
        public readonly SupplierBook Suppliers = new SupplierBook();
        /// <summary>Standing orders and the last delivery they were part of (step 3.6).</summary>
        public readonly StandingBook Standing = new StandingBook();
        /// <summary>Dishes switched off the menu and the "known as" mix (step 3.7).</summary>
        public readonly MenuMixState MenuMix = new MenuMixState();
        /// <summary>Step 4.7: the stock pot.</summary>
        public readonly BrothState Broth = new BrothState();
        /// <summary>Step 4.8: the trivia night weekday, 1 (Monday) to 7 (Sunday); 0 = off.</summary>
        public int TriviaDay;
        /// <summary>Menu pack 6: the spicy dishes set to Mild or Hot.</summary>
        public readonly SpiceState Spice = new SpiceState();
        /// <summary>The health inspector's plan and sticker (step 2.5).</summary>
        public readonly InspectorState Inspector = new InspectorState();
        /// <summary>Which place you work in, the lease and the stand while you are away (step 3.2).</summary>
        public readonly CityState City = new CityState();
        /// <summary>Step 5.1: the restaurants you rent but are not in, and the history of the one you are in.</summary>
        public readonly SiteBook Sites = new SiteBook();
        /// <summary>Step 5.5: your brand and the franchises.</summary>
        public readonly FranchiseState Franchise = new FranchiseState();
        public readonly BrandState Brand = new BrandState();   // step 6.10
        /// <summary>Step 6.10: the day 2 invitation was opened or closed.</summary>
        public bool BrandInviteClosed;
        /// <summary>Step 5B.1: the owner's skills.</summary>
        public readonly OwnerState Owner = new OwnerState();
        /// <summary>Step 5B.2: the supplier market (prices start to move after Chapter 2).</summary>
        public readonly MarketState Market = new MarketState();
        /// <summary>Step 5B.3: the kids' menu, the week's guests with needs and the food lovers' buzz.</summary>
        public readonly NeedsState Needs = new NeedsState();
        /// <summary>Step 6.12: the saved room layouts.</summary>
        public readonly LayoutBook Layouts = new LayoutBook();
        /// <summary>Step 6.14: the dishes you made up, shared by all your places.</summary>
        public readonly OwnDishState OwnDishes = new OwnDishState();
        public readonly MasteryState Mastery = new MasteryState();   // step 11.2
        /// <summary>Step 8.1: where the story cards have got to.</summary>
        public readonly StoryState Stories = new StoryState();
        public readonly BondState Bonds = new BondState();   // step 8.3
        /// <summary>Step 11.3: food trips.</summary>
        public readonly TripState Trips = new TripState();

        /// <summary>A traveller who is not there ends the trip and the price comes back; one who is away today is put down as away.</summary>
        private void LoadTrips(Newtonsoft.Json.Linq.JToken token)
        {
            Trips.Load(token, Day);
            if (!Trips.On) return;
            Employee e = Staff.Find(Trips.Who);
            if (e == null || e.IsRelative || e.IsTemp || Trips.City == "") { Wallet.Add(Trips.Paid); Trips.ClearTrip(); }
            else if (Trips.Away(e.Id, Day)) e.RestToday = 6;
        }

        public readonly CookOffState CookOff = new CookOffState();   // step 8.7
        public readonly PetState Pet = new PetState();               // step 8.8
        public readonly JumpInState JumpIn = new JumpInState();      // step 11.1
        /// <summary>Step 6.13: one entry per finished day, for the Trends window.</summary>
        public readonly TrendBook Trends = new TrendBook();
        /// <summary>The food truck: what you own, its setup, bookings and trip history (step 4.1).</summary>
        public readonly TruckState Truck = new TruckState();
        /// <summary>The delivery app: on or off, its reviews and the orders delivered (step 4.3).</summary>
        public readonly DeliveryState Delivery = new DeliveryState();
        /// <summary>Tables, benches and decor in the area you are in (step 3.1; the patio at the stand, the dining room at a restaurant).</summary>
        public FurnitureState Furniture = FurnitureState.NewGame();
        /// <summary>The last day a bad batch was used anyway (0 = never). For the inspector in a later step.</summary>
        public int UsedBadBatchDay { get { return Suppliers.UsedBadBatchDay; } set { Suppliers.UsedBadBatchDay = value; } }
        public Rng Rng = new Rng(1);
        public int ChaptersCompleted;
        public int LifetimeServed;
        public int BestDayServed;
        /// <summary>Blocks of newer save files that this version does not understand (kept and written back).</summary>
        public Dictionary<string, Newtonsoft.Json.Linq.JToken> Extra = new Dictionary<string, Newtonsoft.Json.Linq.JToken>();

        public static GameState NewGame(uint seed)
        {
            GameState g = new GameState();
            Catalog.BindOwn(g.OwnDishes);   // step 6.14: a new game has no own dishes, and must not see another game's
            g.Rng = new Rng(seed);
            g.Wallet.Cash = Balance.Start.Cash;
            g.Stock = Inventory.NewGame();
            g.Staff = Roster.NewGame();
            for (int i = 0; i < Catalog.Bands.Length; i++) g.Known[Catalog.Bands[i].Id] = Balance.Known.Start;
            g.Clock.StartDay(Balance.Time.DefaultOpenMinute, Balance.Time.DefaultCloseMinute);
            g.Ledger.Reset(g.Wallet.Cash);
            return g;
        }

        public EventDef TodayEvent { get { return Catalog.Event(TodayEventId); } }
        public EventDef NextEvent { get { return Catalog.Event(NextEventId); } }

        /// <summary>Reputation = average of the last 3 days' ratings; 3 until there is data (RULES §9).</summary>
        public double Reputation
        {
            get
            {
                int n = Math.Min(Balance.Rating.ReputationDays, RepHistory.Count);
                double s = 0;
                for (int i = RepHistory.Count - n; i < RepHistory.Count; i++) s += RepHistory[i];
                double rep = n == 0 ? Balance.Start.StartReputation : s / n;
                double reviews = Critics.DeltaOn(Day) + Franchise.DeltaOn(Day);   // step 4.4: critics' reviews move it for a week; step 5.5: a franchise's bad patch too
                return reviews == 0 ? rep : Math.Max(1.0, Math.Min(5.0, rep + reviews));
            }
        }

        /// <summary>Fill a SaveState with everything (each system adds its own part).</summary>
        public void Save(SaveState s)
        {
            s.Day = Day;
            s.Mode = Mode.Write();   // step 7.1
            s.OpenMin = Clock.PlannedOpenMinute;
            s.CloseWantMin = Clock.WantedCloseMinute;
            s.Cash = Wallet.Cash;
            s.RngState = Rng.State;
            Prices.Save(s);
            Stock.Save(s);
            s.Owned.Clear();
            s.Owned.AddRange(Owned);
            s.Owned.Sort(StringComparer.Ordinal);
            s.Known.Clear();
            foreach (KeyValuePair<string, double> kv in Known) s.Known[kv.Key] = kv.Value;
            s.RepHistory.Clear();
            s.RepHistory.AddRange(RepHistory);
            s.TodayEvent = TodayEventId;
            s.NextEvent = NextEventId;
            CopyOrder(PendingOrder, s.PendingOrder);
            CopyOrder(LastOrder, s.LastOrder);
            Bank.Save(s);
            s.Lifetime.Served = LifetimeServed;
            s.Lifetime.BestDay = BestDayServed;
            s.ChaptersCompleted = ChaptersCompleted;
            Staff.Save(s);
            Warmer.Save(s);
            Specials.Save(s);
            Regulars.Save(s);
            Rival.Save(s);
            StreetRivals.Save(s);
            Critics.Save(s);
            Spell.Save(s);
            StreetChanges.Save(s);
            Moments2.Save(s);
            Progress.Save(s);
            Weather.Save(s);
            Tutorial.Save(s);
            s.LingeredYesterday = LingeredYesterday;
            s.Year = Year.Served > 0 || Year.Sales > 0 ? new YearSave { Served = Year.Served, Sales = Year.Sales, BestDay = Year.BestDay, BestDayNumber = Year.BestDayNumber } : null;
            s.Clean = Clean.IsDefault ? null : new CleanSave { Score = Clean.Score, Messes = Clean.MessSeats.Count, SpotlessStreak = Clean.SpotlessStreak };
            Scrapbook.Save(s);
            Rescue.Save(s);
            Deals.Save(s);
            Suppliers.Save(s);
            Standing.Save(s);
            MenuMix.Save(s);
            Broth.Save(s);   // step 4.7
            Spice.Save(s);   // menu pack 6
            s.TriviaDay = TriviaDay;   // step 4.8
            Inspector.Save(s);
            Furniture.Save(s);
            City.Save(s);
            if (s.City != null && City.LotPaid > 0) s.City.Lot = LotSave.Of(City.LotPaid, Furniture.Plan);   // step 5.4
            Sites.Save(s);   // step 5.1
            Franchise.Save(s);   // step 5.5
            s.Brand = Brand.Write();   // step 6.10
            s.BrandInviteClosed = BrandInviteClosed && !Brand.Set;
            Owner.Save(s);   // step 5B.1
            Market.Save(s);   // step 5B.2
            Needs.Save(s);   // step 5B.3
            Layouts.Save(s);   // step 6.12
            Trends.Save(s);   // step 6.13
            OwnDishes.Save(s);   // step 6.14
            Mastery.Save(s);   // step 11.2
            s.Stories = Stories.Write();   // step 8.1
            s.Bonds = Bonds.Write();   // step 8.3
            s.CookOff = CookOff.Write();   // step 8.7
            s.Pet = Pet.Write();   // step 8.8
            s.JumpIn = JumpIn.Write();   // step 11.1
            s.World = World.Write();   // step 9.2
            s.Trips = Trips.Write();   // step 11.3
            s.Landmark = Landmark.Write();   // step 14.0
            Truck.Save(s);
            Delivery.Save(s);
            Style.Save(s);   // step 4.7b
            s.Extra.Clear();
            foreach (KeyValuePair<string, Newtonsoft.Json.Linq.JToken> kv in Extra) s.Extra[kv.Key] = kv.Value;
        }

        /// <summary>Restore from a SaveState. Missing fields keep their new-game defaults.</summary>
        public static GameState Load(SaveState s)
        {
            GameState g = NewGame(s.RngState);
            g.Day = Math.Max(1, s.Day);
            g.Mode = ModeState.Read(s, g.Day);   // step 7.1: first, so "everything unlocked" keeps its orders and prices
            g.World.Load(s.World);   // step 9.2: before the orders and the sites
            g.Wallet.Cash = s.Cash;
            g.Rng.State = s.RngState;
            g.OwnDishes.Load(s, g.Day);   // step 6.14: before prices, menu switches, the signature, the brand and the sites
            g.Prices.Load(s);
            // start from empty shelves, then apply what the file says
            g.Stock = new Inventory();
            g.Stock.Load(s);
            g.Owned.Clear();
            for (int i = 0; i < s.Owned.Count; i++) if (Catalog.Upgrade(s.Owned[i]) != null) g.Owned.Add(s.Owned[i]);
            foreach (KeyValuePair<string, double> kv in s.Known) g.Known[kv.Key] = Math.Max(Balance.Known.Min, Math.Min(Balance.Known.Max, kv.Value));
            g.RepHistory.Clear();
            g.RepHistory.AddRange(s.RepHistory);
            g.TodayEventId = Catalog.Event(s.TodayEvent).Id;
            g.NextEventId = Catalog.Event(s.NextEvent).Id;
            CopyOrderIn(s.PendingOrder, g.PendingOrder);
            CopyOrderIn(s.LastOrder, g.LastOrder);
            g.Bank.Load(s);
            g.LifetimeServed = s.Lifetime.Served;
            g.BestDayServed = s.Lifetime.BestDay;
            g.ChaptersCompleted = s.ChaptersCompleted;
            g.DropLockedSupplierOrders();
            g.Staff.Load(s);
            g.Warmer.Load(s);
            g.Specials.Load(s);
            g.Regulars.Load(s);
            g.Stories.Load(s.Stories, g.Day);   // step 8.1
            g.Bonds.Load(s.Bonds, g.Staff, g.Day);   // step 8.3
            g.CookOff.Load(s.CookOff, g.Day);   // step 8.7
            g.LoadTrips(s.Trips);   // step 11.3 (after the staff)
            g.Landmark.Load(s.Landmark, g.Day);   // step 14.0
            g.Pet.Load(s.Pet, g.Day);   // step 8.8
            g.JumpIn.Load(s.JumpIn, g.Day);   // step 11.1
            g.Rival.Load(s);
            g.StreetRivals.Load(s);
            g.Critics.Load(s);
            g.Spell.Load(s, g.Day);   // step 4.5
            g.StreetChanges.Load(s, g.Day);   // step 4.6
            g.Moments2.Load(s);
            g.Progress.Load(s);
            g.Franchise.Load(s, g.Day, g.Owned);   // step 5.5 (after the upgrades)
            g.Brand.Load(s.Brand);   // step 6.10
            g.BrandInviteClosed = s.BrandInviteClosed;
            g.Owner.Load(s, g.Day, OwnerCatalog.PointsFor(g.ChaptersCompleted, g.LifetimeServed));   // step 5B.1 (after the chapters and guests served)
            g.Market.Load(s, g.Day, g.UnlockChapters);   // step 5B.2 (after the chapters)
            g.Needs.Load(s, g.Day);   // step 5B.3
            g.Layouts.Load(s);   // step 6.12
            g.Trends.Load(s, g.Day);   // step 6.13
            g.Mastery.Load(s, g.Trends, g.OwnDishes, !g.Mode.IsChallenge && !ModeRules.ChecksWithoutMastery);   // step 11.2 (after the own dishes and Trends)
            // without the skill Signature dish only a Mastered food stays the signature
            if (!g.Owner.Skills.Contains(OwnerCatalog.Chef5) && g.Mastery.Level(g.Owner.Signature) < MasteryState.MaxLevel) g.Owner.Signature = "";
            g.Weather.Load(s);
            // a save from before rain existed, on a rain-forecast day: plan today's rain now (RULES §11)
            if (s.Weather == null && g.TodayEvent.Rain) g.Weather.Plan(g.TodayEvent, new Rng(s.RngState ^ 0x9E3779B9u), 0.0);
            if (s.Year != null)
            {
                g.Year.Served = Math.Max(0, s.Year.Served);
                g.Year.Sales = Math.Max(0, s.Year.Sales);
                g.Year.BestDay = Math.Max(0, s.Year.BestDay);
                g.Year.BestDayNumber = Math.Max(0, s.Year.BestDayNumber);
            }
            g.Clean.Load(s.Clean);
            g.Scrapbook.Load(s, g.Regulars);
            g.Rescue.Load(s);
            g.Deals.Load(s, g);   // after prices and upgrades, so the fixes know them
            g.Suppliers.Load(s);
            g.Standing.Load(s);
            g.MenuMix.Load(s);
            g.Broth.Load(s.Broth);   // step 4.7
            g.Spice.Load(s);   // menu pack 6
            g.TriviaDay = Math.Max(0, Math.Min(7, s.TriviaDay));   // step 4.8
            g.Inspector.Load(s, g.Day);
            g.City.Load(s, g.Day);   // step 3.2
            g.Truck.Restore(s, g.Staff, g.Day);   // step 4.1 (after the staff)
            g.Delivery.Restore(s);   // step 4.3
            g.Style.Load(s);   // step 4.7b
            FloorPlan plan = g.City.LotPaid > 0 && g.City.AtRestaurant ? FloorPlan.FromSave(s.City.Lot, g.Style) : null;   // step 5.4
            g.Furniture.Load(s, g.Owned, g.City.HasLease ? Balance.City.AreaPrefix + g.City.Rented : null, g.City.AtRestaurant, plan);   // step 3.1
            if (g.Furniture.LoadRefund > 0 && !g.Mode.Rules.FreeBuilding) g.Wallet.Add(g.Furniture.LoadRefund);   // step 3.4: a second grill or fryer without the second till is sold back for half
            g.LoadSites(s);   // step 5.1 (after the team, the city and the furniture)
            g.SyncExtraTable();
            for (int slot = 1; slot <= Balance.OwnDish.SlotsAt.Length; slot++)   // step 6.14: nothing is left of a dish that is not there
                if (g.OwnDishes.Find(OwnDish.IdPrefix + slot) == null) g.ForgetOwnDish(OwnDish.IdPrefix + slot);
            g.Tutorial.Load(s);
            g.LingeredYesterday = Math.Max(0, s.LingeredYesterday);
            g.Extra = new Dictionary<string, Newtonsoft.Json.Linq.JToken>(s.Extra);
            g.Clock.StartDay(s.OpenMin, s.OpenMin + 60);
            g.Clock.PlannedOpenMinute = s.OpenMin;
            g.Clock.WantedCloseMinute = s.CloseWantMin;
            g.ApplyRuleFlags();
            return g;
        }

        /// <summary>Step 5.1: the parked places; a person whose place is gone (or who runs the stand) comes back to where you are.</summary>
        private void LoadSites(SaveState s)
        {
            Sites.Load(s, City, Style, Mode.Rules.AllCities ? Cafe.Core.World.Cities.Length : World.Open.Count);
            for (int i = 0; i < Staff.People.Count; i++)
            {
                Employee e = Staff.People[i];
                if (e.SiteId.Length > 0 && (Sites.Find(e.SiteId) == null || City.StandStaff.Contains(e.Id))) e.SiteId = "";
            }
            for (int i = 0; i < Sites.Parked.Count; i++)
                foreach (FurnitureItemSave f in Sites.Parked[i].Room.Furniture)
                    if (f.Uid >= Furniture.NextUid && f.Uid < int.MaxValue / 32) Furniture.NextUid = f.Uid + 1;   // parked numbers stay taken
        }

        /// <summary>Step 6.14: take an own dish id out of everything, so the next dish with it starts clean.</summary>
        internal void ForgetOwnDish(string id)
        {
            Prices.Remove(id);
            Stock.Remove(id);
            Spice.Set(id, SpiceLevel.Medium);
            MenuMix.Off.Remove(id);
            for (int i = 0; i < Sites.Parked.Count; i++)
            {
                SiteRoomSave room = Sites.Parked[i].Room;
                room.Stock.Remove(id);
                if (room.MenuOff != null && room.MenuOff.Remove(id) && room.MenuOff.Count == 0) room.MenuOff = null;
            }
            if (Owner.Signature == id) Owner.Signature = "";
            Franchise.Items.Remove(id);
            Trends.Forget(id);
            Mastery.Sold.Remove(id);
        }

        /// <summary>"Extra table" is owned exactly while two or more tables or benches are placed (so achievements and regular comments keep working).</summary>
        internal void SyncExtraTable()
        {
            if (Furniture.SeatingItems >= 2) Owned.Add(Catalog.UpTable); else Owned.Remove(Catalog.UpTable);
        }

        /// <summary>Forget order lines whose supplier is still closed (step 1.1), e.g. from a hand-edited save.</summary>
        private void DropLockedSupplierOrders()
        {
            DropLocked(PendingOrder);
            DropLocked(LastOrder);
        }

        private void DropLocked(Dictionary<string, int> order)
        {
            List<string> bad = new List<string>();
            foreach (KeyValuePair<string, int> kv in order)
            {
                ProductDef p = Catalog.Product(kv.Key);
                if (p == null || !SupplierOpen(p.SupplierId)) bad.Add(kv.Key);
            }
            for (int i = 0; i < bad.Count; i++) order.Remove(bad[i]);
        }

        private static void CopyOrder(Dictionary<string, int> from, SortedDictionary<string, int> to)
        {
            to.Clear();
            foreach (KeyValuePair<string, int> kv in from) if (kv.Value > 0) to[kv.Key] = kv.Value;
        }

        private static void CopyOrderIn(SortedDictionary<string, int> from, Dictionary<string, int> to)
        {
            to.Clear();
            foreach (KeyValuePair<string, int> kv in from)
            {
                if (Catalog.Product(kv.Key) != null && kv.Value > 0) to[kv.Key] = Math.Min(kv.Value, Balance.Stock.MaxPacksPerProduct);
            }
        }
    }
}
