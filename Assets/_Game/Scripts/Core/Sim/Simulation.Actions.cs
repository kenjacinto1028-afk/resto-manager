using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// The second half of <see cref="Simulation"/>: everything the player can DO (change a price,
    /// buy an upgrade, order stock, take a loan...). Every method checks the rules and either does
    /// the thing or does nothing. The "...BlockReason" methods return null when the action is allowed,
    /// or a short sentence saying why not (handy for greying out buttons and showing a hint).
    /// </summary>
    public sealed partial class Simulation
    {
        // ---------- prices (RULES §3) ----------

        /// <summary>Set a price (kept inside its limits and on the $0.25 grid).</summary>
        public void SetPrice(string itemId, double price)
        {
            if (Phase == DayPhase.GameOver || !OwnsItem(itemId)) return;
            double before = State.Prices.Get(itemId);
            State.Prices.Set(itemId, price);
            if (itemId == Catalog.HotDog && State.Prices.Get(itemId) != before) State.Tutorial.Note(Tutorial.FlagPrice);
        }

        /// <summary>Move a price by whole $0.25 steps (use +1 / -1).</summary>
        public void StepPrice(string itemId, int steps)
        {
            if (Phase == DayPhase.GameOver || !OwnsItem(itemId)) return;
            if (steps > 0 && PriceUpBlockReason(State.Prices.Get(itemId)) != null) return;   // step 7.3
            double before = State.Prices.Get(itemId);
            State.Prices.Step(itemId, steps);
            if (itemId == Catalog.HotDog && State.Prices.Get(itemId) != before) State.Tutorial.Note(Tutorial.FlagPrice);
        }

        // ---------- hours (RULES §1) ----------

        /// <summary>The latest hour the stand can stay open (set by who is scheduled; 17 for the relative).</summary>
        public int MaxCloseHour { get { return State.Staff.CoverEndHour(State.Clock.OpenMinute / 60, HasFryer); } }

        /// <summary>
        /// Ask for a closing hour. Allowed from 12:00 (or the next full hour) up to the last hour
        /// someone is scheduled. Today's closing moves at once if the stand is still open.
        /// </summary>
        public void SetCloseHour(int hour)
        {
            if (Phase == DayPhase.GameOver) return;
            GameClock c = State.Clock;
            int wanted = Math.Max(Balance.Time.EarliestCloseHour, Math.Min(24, hour));
            if (Rules.OpenUntil > 0) wanted = Math.Min(wanted, Rules.OpenUntil);   // step 7.3
            c.WantedCloseMinute = wanted * 60;
            if (Phase == DayPhase.Open && !c.Closed)
            {
                int minClose = Math.Max(Balance.Time.EarliestCloseHour, (int)Math.Floor(c.Hour) + 1);
                int h = Math.Min(MaxCloseHour, Math.Max(minClose, wanted));
                if (Rules.OpenUntil > 0) h = Math.Min(h, Rules.OpenUntil);
                c.CloseMinute = h * 60;
            }
        }

        /// <summary>Choose when the stand opens (0-11, RULES §1). Applies from the next morning.</summary>
        public void SetOpenHour(int hour)
        {
            if (Phase == DayPhase.GameOver) return;
            State.Clock.PlannedOpenMinute = Math.Max(EarliestOpenHour, Math.Min(LatestOpenHour, hour)) * 60;
        }

        // ---------- staff, hiring and the schedule (RULES §10) ----------

        /// <summary>Planned open hours (opening time to the closing time you asked for), used for the team limit.</summary>
        public double PlannedHours
        {
            get
            {
                GameClock c = State.Clock;
                double asked = (c.WantedCloseMinute - c.PlannedOpenMinute) / 60.0;
                double today = (c.CloseMinute - c.OpenMinute) / 60.0;
                return Math.Max(1.0, Math.Max(asked, today));
            }
        }

        public int Shifts { get { return Roster.ShiftsNeeded(PlannedHours); } }
        /// <summary>The most people you can have: 1 per piece of equipment per shift (your relative counts).</summary>
        public int TeamMax { get { return Roster.TeamMax(PlannedHours, HasFryer, State.Staff.ExtraStations.Count) + StandStaffCount; } }   // step 3.2: plus the people who run the stand
        /// <summary>Places taken: relative and full or night contracts 1, part-time half (step 3.5).</summary>
        public double TeamCount { get { return State.Staff.TeamPlaces; } }
        /// <summary>"3.5 / 5".</summary>
        public string TeamText { get { return Contracts.PlacesText(TeamCount) + " / " + TeamMax; } }
        public Roster Staff { get { return State.Staff; } }

        /// <summary>Why a job ad cannot be run now, or null when it can.</summary>
        public string AdBlockReason(string adId)
        {
            AdDef ad = StaffCatalog.Ad(adId);
            if (ad == null) return "Unknown ad.";
            if (State.UnlockChapters < ad.UnlockChapters) return "Unlocks with Chapter " + ad.UnlockChapters;   // step 5.2
            if (ad.NeedsHr && !HrUnlocked) return HrLockedText;   // step 3.5
            if (Phase != DayPhase.Open) return "You can only place an ad during the day.";
            if (State.Staff.PendingAdId != "") return "An ad is already running. Applicants arrive tomorrow morning.";
            if (ad.Cost > 0 && (State.Wallet.Cash < 0 || !State.Wallet.CanAfford(ad.Cost))) return "Not enough cash.";
            return null;
        }

        /// <summary>Run a job ad (one at a time). Applicants show up next morning.</summary>
        public bool RunAd(string adId)
        {
            if (AdBlockReason(adId) != null) return false;
            AdDef ad = StaffCatalog.Ad(adId);
            if (ad.Cost > 0)
            {
                State.Wallet.Spend(ad.Cost);
                State.Ledger.Equipment += ad.Cost;
            }
            State.Staff.PendingAdId = adId;
            State.Tutorial.Note(Tutorial.FlagAd);
            Events.RaiseNotice(ad.Name + " placed. Applicants will show up tomorrow morning.");
            return true;
        }

        /// <summary>Why this applicant cannot be hired now, or null when they can.</summary>
        public string HireBlockReason(string applicantId, string contract = Contracts.Full)
        {
            if (State.Staff.FindApplicant(applicantId) == null) return "That applicant is gone.";
            if (Phase == DayPhase.GameOver) return "The bank has closed the stand.";
            if (!Contracts.IsType(contract)) return "Unknown contract.";
            if (contract != Contracts.Full && !HrUnlocked) return HrLockedText;   // step 3.5: before that everybody is full-time
            if (StaffCapReason() != null) return StaffCapReason();   // step 7.3
            if (TeamCount + Contracts.PlaceOf(contract) > TeamMax + 1e-9)
                return "Team is full (" + TeamMax + "): 1 person per equipment per shift. Plan longer hours, buy equipment or move to a bigger venue for more.";
            return null;
        }

        public bool Hire(string applicantId, string contract = Contracts.Full)
        {
            if (HireBlockReason(applicantId, contract) != null) return false;
            Employee e = State.Staff.Hire(applicantId);
            if (e == null) return false;
            e.Contract = contract;   // step 3.5
            e.ContractDays = Balance.Hr.ContractDays;
            e.Renew = true;
            e.TrainSkill = "";
            e.Wage += Contracts.WageExtra(contract);
            if (e.WeekendsOnly && !Demand.IsWeekend(State.Day)) { e.RestToday = 5; State.Staff.MarkTodayDirty(); }   // step 8.2
            Events.RaiseNotice(e.Name + " joined the team. Put them on the schedule in Team, Hours.");
            return true;
        }

        /// <summary>Take an applicant off the list for good (step 6.18).</summary>
        public bool DismissApplicant(string applicantId)
        {
            if (Phase == DayPhase.GameOver) return false;
            return State.Staff.Applicants.RemoveAll(a => a.Id == applicantId) > 0;
        }

        /// <summary>Why this person cannot be let go, or null when they can.</summary>
        public string LetGoBlockReason(string empId)
        {
            Employee e = State.Staff.Find(empId);
            if (e == null) return "Unknown person.";
            if (e.IsRelative) return "Your relative is family: they stay.";
            if (Phase == DayPhase.GameOver) return "The bank has closed the stand.";
            if (e.OnTruck) return e.Name + " is on the truck today.";   // step 4.1
            if (e.IsTemp) return TempOnlyText;   // step 5.2
            if (State.Trips.Away(e.Id, State.Day)) return e.Name + " is away on a trip.";   // step 11.3
            return null;
        }

        public bool LetGo(string empId)
        {
            if (LetGoBlockReason(empId) != null) return false;
            Employee e = State.Staff.Find(empId);
            string name = e.Name;
            double fee = LetGoFee(empId);
            if (e.TrainSkill != "" && !e.InTraining) RefundTraining(e);   // step 3.5
            bool ok = State.Staff.LetGo(empId);
            if (ok && State.Trips.Who == empId) { Receive(State.Trips.Paid); State.Trips.ClearTrip(); }   // step 11.3: booked and not yet gone
            if (ok && fee > 0)
            {
                State.Wallet.Spend(fee);   // step 3.5: may go below $0, as with any bill
                State.Ledger.Wages += fee;
            }
            if (ok) { SyncStand(); AfterScheduleChange(); Events.RaiseNotice(name + " packs up and leaves. They look pretty sad about it."); }
            return ok;
        }

        /// <summary>Why this person cannot go on this station at this hour, or null when it is fine.</summary>
        public string ShiftBlockReason(string station, int hour, string empId)
        {
            if (Phase == DayPhase.GameOver) return "The bank has closed the stand.";
            return State.Staff.AssignBlockReason(station, hour, empId, HasFryer);
        }

        /// <summary>Put a person on a station for one hour.</summary>
        public bool SetShift(string station, int hour, string empId)
        {
            if (ShiftBlockReason(station, hour, empId) != null) return false;
            State.Staff.Assign(station, hour, empId, HasFryer);
            AfterScheduleChange();
            return true;
        }

        /// <summary>Put a person on a station for several hours in a row (stops at the first thing that blocks them). Returns hours added.</summary>
        public int SetShiftRun(string station, int fromHour, int toHourExclusive, string empId)
        {
            if (Phase == DayPhase.GameOver) return 0;
            int n = State.Staff.AssignRun(station, fromHour, toHourExclusive, empId, HasFryer);
            if (n > 0) AfterScheduleChange();
            return n;
        }

        /// <summary>Empty one hour of one station.</summary>
        public void ClearShift(string station, int hour)
        {
            if (Phase == DayPhase.GameOver) return;
            State.Staff.ClearHour(station, hour);
            AfterScheduleChange();
        }

        /// <summary>Take one person off the whole schedule (they stay on the team).</summary>
        public void ClearShiftsOf(string empId)
        {
            if (Phase == DayPhase.GameOver) return;
            State.Staff.Schedule.Remove(empId);
            AfterScheduleChange();
        }

        /// <summary>Fill the empty hours (grill first, then counter, then fryer).</summary>
        public void AutoFillSchedule()
        {
            if (Phase == DayPhase.GameOver) return;
            State.Staff.AutoFill(LiveOpenHour, HasFryer, LiveCloseHour);
            AfterScheduleChange();
        }

        /// <summary>
        /// You can only be open while someone is scheduled: if a change to the grid leaves today's
        /// closing time beyond the staffed hours, the stand closes at the end of the current hour.
        /// Shifts added later move closing back up towards the time you asked for (step 6.18).
        /// </summary>
        private void AfterScheduleChange()
        {
            GameClock c = State.Clock;
            if (Phase != DayPhase.Open || c.Closed) return;
            int cover = State.Staff.CoverEndHour(c.OpenMinute / 60, HasFryer) * 60;
            int minClose = ((int)Math.Floor(c.Minute / 60.0) + 1) * 60;
            int limit = Math.Max(cover, minClose);
            if (c.CloseMinute > limit) c.CloseMinute = limit;
            // the inspector's closing sets Closed, which returned above
            int asked = Math.Min(cover, c.WantedCloseMinute);
            if (Rules.OpenUntil > 0) asked = Math.Min(asked, Rules.OpenUntil * 60);
            if (asked > c.Minute && asked > c.CloseMinute) c.CloseMinute = asked;
        }

        // ---------- upgrades and recipes (RULES §5) ----------

        /// <summary>Why this upgrade cannot be bought right now, or null if it can.</summary>
        public string BuyBlockReason(string upgradeId)
        {
            UpgradeDef u = Catalog.Upgrade(upgradeId);
            if (u == null) return "Unknown item.";
            if (Owns(upgradeId)) return "Already owned.";
            if (upgradeId == Catalog.UpTable && Phase == DayPhase.Open && ExtraTableBlockReason() != null) return ExtraTableBlockReason();
            if ((u.NeedsSupplier == Catalog.SupDeli || u.NeedsSupplier == Catalog.SupMercado || u.NeedsSupplier == Catalog.SupSariSari || u.NeedsSupplier == Catalog.SupAsian || u.NeedsSupplier == Catalog.SupKorean || u.NeedsSupplier == Catalog.SupSpice || u.NeedsSupplier == Catalog.SupBrewery || u.NeedsSupplier == Catalog.SupFish || u.NeedsSupplier == Catalog.SupImport || u.NeedsSupplier == Catalog.SupMedit || u.NeedsRestaurant) && !AtRestaurant) return "Only at a restaurant.";   // step 3.7, menu packs 2-5 and 8, step 4.8
            if (u.UnlockChapters > 0)   // step 4.8: the alcohol licence
            {
                if (!AtRestaurant) return "Only at a restaurant.";
                if (State.UnlockChapters < u.UnlockChapters) return "Opens after Chapter " + u.UnlockChapters + ".";
            }
            if (upgradeId == Catalog.UpTrivia && !HasBar) return "Needs the Bar counter first.";   // step 4.8
            if (u.NeedsSupplier != null && !SupplierUnlocked(u.NeedsSupplier)) return SupplierNeedText(u.NeedsSupplier);
            if (u.NeedsSupplierLevel > 0 && SupplierLevel(u.NeedsSupplier) < u.NeedsSupplierLevel)   // menu pack 1: family recipes
            {
                SupplierDef sup = Catalog.Supplier(u.NeedsSupplier);
                return "Needs the " + sup.Name + " to count you as " + LevelName(u.NeedsSupplierLevel) + " (" + SupplierPoints(u.NeedsSupplier) + " / " + Balance.Loyalty.LevelPoints[u.NeedsSupplierLevel] + " points).";
            }
            if (u.NeedsUpgrade != null && !Owns(u.NeedsUpgrade))
            {
                UpgradeDef need = Catalog.Upgrade(u.NeedsUpgrade);
                return "Needs the " + (need != null ? need.Name : u.NeedsUpgrade) + " first.";
            }
            if (Phase != DayPhase.Open) return "You can only buy during the day.";
            if (State.Wallet.Cash < 0) return "You cannot buy anything while your cash is below $0.";
            if (System.Array.IndexOf(Rules.BlockedUpgrades, upgradeId) >= 0) return (Mode.IsSandbox ? "These rules do" : "This challenge does") + " not allow this.";   // step 7.3
            if (!State.Wallet.CanAfford(UpgradeCost(u))) return "Not enough cash.";
            return null;
        }

        /// <summary>Buy an upgrade or recipe with cash. Returns true if bought.</summary>
        public bool BuyUpgrade(string upgradeId)
        {
            if (BuyBlockReason(upgradeId) != null) return false;
            UpgradeDef u = Catalog.Upgrade(upgradeId);
            State.Wallet.Spend(UpgradeCost(u));
            State.Ledger.Equipment += UpgradeCost(u);
            HashSet<string> before = SellableSet();   // step 3.7: new dishes may not fit on the menu
            State.Owned.Add(upgradeId);
            if (upgradeId == Catalog.UpSpecial) EnsureSpecial();   // step 5.3: offers at once
            HashSet<string> foods = FoodsNowOn();   // step 7.3: a new food starts off when the menu is full
            if (upgradeId == Catalog.UpTable) BuyExtraTable();   // step 3.1: a classic table where the second table stood
            else GiveBundle(upgradeId);
            Events.RaiseNotice(u.Name + " bought.");
            FitNewItems(before);
            FitMenuCap(foods);
            return true;
        }

        /// <summary>The starting stock (and machine) that comes with a new piece of equipment.</summary>
        private void GiveBundle(string upgradeId)
        {
            switch (upgradeId)
            {
                case Catalog.UpLemonade:
                    AcceptStock(Catalog.Lemonade, Balance.Upgrades.LemonadeBundleCups, Balance.Upgrades.LemonadeBundleQuality, Balance.Upgrades.LemonadeBundleCost);
                    break;
                case Catalog.UpBurger:
                    AcceptStock(Catalog.Burger, Balance.Upgrades.BurgerBundlePatties, Balance.Upgrades.BurgerBundleQuality, Balance.Upgrades.BurgerBundleCost);
                    break;
                case Catalog.UpFryer:
                    AcceptStock(Catalog.Fries, Balance.Upgrades.FryerBundlePortions, Balance.Upgrades.FryerBundleQuality, Balance.Upgrades.FryerBundleCost);
                    SyncMachines();   // step 3.3: at a restaurant the fryer machine appears in the kitchen
                    break;
                case Catalog.UpCocoaPot:
                    AcceptStock(Catalog.Cocoa, Balance.Suppliers.CocoaBundleCups, Balance.Suppliers.CocoaBundleQuality, Balance.Suppliers.CocoaBundleCost);
                    break;
                case Catalog.UpEspresso:
                    AcceptStock(Catalog.Coffee, Balance.Suppliers.EspressoBundleCoffees, Balance.Suppliers.EspressoBundleQuality, Balance.Suppliers.EspressoBundleCost);
                    break;
            }
        }

        /// <summary>What you still need before you can rent a restaurant (the Recipes window and the City window show it).</summary>
        public string VenueStatusText()
        {
            bool chapter = State.UnlockChapters >= Balance.City.ChaptersNeeded;
            bool money = CashNotCountingLoans >= Balance.City.SignCost;
            if (City.HasLease) return "You rent a restaurant. See Town.";
            if (chapter && money) return "Ready: open Town and rent a restaurant.";
            string need = chapter ? "" : "Chapter " + Balance.City.ChaptersNeeded + " finished";
            if (!money) need += (need.Length > 0 ? " and " : "") + Dollars(Balance.City.SignCost) + " cash, not counting loans";
            return "Needs " + need + ".";
        }

        // ---------- rush delivery (RULES §4) ----------

        /// <summary>Why a rush delivery of this item cannot be ordered now, or null if it can.</summary>
        public string RushBlockReason(string itemId)
        {
            RushDef d = Catalog.RushFor(itemId);
            if (d == null) return "Unknown item.";
            if (Phase != DayPhase.Open) return "Rush deliveries are only during the day.";
            if (!OwnsItem(itemId)) return "Not on your menu yet.";
            if (RushSecondsLeft(itemId) >= 0) return "A delivery of this is already on its way.";
            if (!State.Wallet.CanAfford(d.Price) || State.Wallet.Cash < 0) return "Not enough cash.";
            if (PassClosedTonight) return "The pass is closed today.";   // step 9.4
            return RushCoolerReason(d);   // step 2.4
        }

        /// <summary>Seconds until the rush delivery of this item arrives, or -1 when none is on its way.</summary>
        public double RushSecondsLeft(string itemId)
        {
            for (int i = 0; i < _rush.Count; i++) if (_rush[i].ItemId == itemId) return Math.Max(0, _rush[i].SecondsLeft);
            return -1;
        }

        /// <summary>Order a rush delivery; the stock arrives about 40 seconds later.</summary>
        public bool RushBuy(string itemId)
        {
            if (RushBlockReason(itemId) != null) return false;
            RushDef d = Catalog.RushFor(itemId);
            State.Wallet.Spend(d.Price);
            State.Ledger.Rush += d.Price;
            _rush.Add(new RushOrder { ItemId = itemId, SecondsLeft = Balance.Stock.RushDeliverySeconds });
            Events.RaiseNotice("Rush order placed. " + d.Portions + " " + d.Label + " will arrive in about 40 seconds.");
            return true;
        }

        // ---------- overnight order (RULES §4) ----------

        /// <summary>The season of the next overnight delivery (tomorrow morning).</summary>
        public Season DeliverySeason { get { return Calendar.SeasonOf(State.Day + 1); } }

        /// <summary>Can this product be ordered? Its supplier must be open, and it must be for a menu item you own or for an extra (buns, cheese).</summary>
        public bool CanOrderProduct(ProductDef p)
        {
            return p != null && SupplierUnlocked(p.SupplierId) && WalkInNeededReason(p) == null && OnOffer(p)
                && Catalog.InSeason(p.OnlyIn, DeliverySeason);   // step 1.2: seasonal stock only for a delivery in its season
        }

        /// <summary>Is this product for something you stock: a menu item you own, an extra, or (at a restaurant) an ingredient? Step 3.7: restaurant-only packs need the restaurant.</summary>
        private bool OnOffer(ProductDef p)
        {
            if (p.RestaurantOnly && !AtRestaurant) return false;
            if (p.Id == Catalog.NanaStewPack && !Owns(Catalog.UpNanaStew)) return false;   // step 8.5
            if (Catalog.IsIngredient(p.ItemId)) return AtRestaurant;
            return OwnsItem(p.ItemId) || Catalog.IsExtra(p.ItemId);
        }

        /// <summary>Step 3.7: the lease is over: the restaurant's groceries come out of tonight's order.</summary>
        private void DropRestaurantPacks()
        {
            for (int i = 0; i < Catalog.Products.Length; i++)
            {
                ProductDef p = Catalog.Products[i];
                if (p.RestaurantOnly || Catalog.IsIngredient(p.ItemId) || p.ItemId == Catalog.Horchata || p.ItemId == Catalog.Calamansi || p.ItemId == Catalog.JasmineTea || p.ItemId == Catalog.BarleyTea || p.ItemId == Catalog.MangoLassi || p.ItemId == Catalog.MasalaChai || p.ItemId == Catalog.GreenTea || p.ItemId == Catalog.ThaiIcedTea || p.ItemId == Catalog.VietCoffee || p.ItemId == Catalog.MintTea) { State.PendingOrder.Remove(p.Id); State.PendingTiers.Remove(p.Id); }
            }
        }

        /// <summary>Step 3.7: an ingredient you have never had ("New" in Restock).</summary>
        public bool NeverBought(string itemId) { return Catalog.IsIngredient(itemId) && State.Stock.Qty(itemId) == 0 && State.Stock.AvgCost(itemId) <= 0; }

        /// <summary>Step 3.6: Cash &amp; Carry's cooler packs are too big without the walk-in cooler.</summary>
        public string WalkInNeededReason(ProductDef p)
        {
            return p != null && p.SupplierId == Balance.CashCarry.Supplier && UsesCooler(p.ItemId) && !HasWalkIn ? "Needs the walk-in cooler." : null;
        }

        /// <summary>Step 3.6: the walk-in went (sold, lease over): its packs come out of tonight's order.</summary>
        private void DropWalkInPacks()
        {
            for (int i = 0; i < Catalog.Products.Length; i++)
            {
                ProductDef p = Catalog.Products[i];
                if (WalkInNeededReason(p) != null) { State.PendingOrder.Remove(p.Id); State.PendingTiers.Remove(p.Id); }
            }
        }

        /// <summary>The products that are on offer: supplier open, and the item is on your menu (or it is an extra).</summary>
        public List<ProductDef> OrderableProducts()
        {
            List<ProductDef> l = new List<ProductDef>();
            for (int i = 0; i < Catalog.Products.Length; i++) if (CanOrderProduct(Catalog.Products[i])) l.Add(Catalog.Products[i]);
            return l;
        }

        /// <summary>
        /// Every product you could ever order for what is on your menu (and the extras), each with the reason it cannot be ordered
        /// yet ("Unlocks at: Chapter 2 done") or null when it can. The Restock window greys out the locked ones.
        /// </summary>
        public List<RestockRow> AllProductsForRestock()
        {
            List<RestockRow> l = new List<RestockRow>();
            for (int i = 0; i < Catalog.Products.Length; i++)
            {
                ProductDef p = Catalog.Products[i];
                if (!OnOffer(p)) continue;
                string locked = SupplierLockedReason(p.SupplierId) ?? WalkInNeededReason(p);
                if (locked == null && !Catalog.InSeason(p.OnlyIn, DeliverySeason)) locked = "Only for " + Calendar.Name(p.OnlyIn.Value).ToLowerInvariant() + " deliveries";
                l.Add(new RestockRow { Product = p, Locked = locked });
            }
            return l;
        }

        public int PacksOrdered(string productId)
        {
            int n;
            State.PendingOrder.TryGetValue(productId, out n);
            return n;
        }

        /// <summary>Set how many packs of a product to order (0-10). Only while the end-of-day screen is up.</summary>
        public void SetPacks(string productId, int packs)
        {
            ProductDef p = Catalog.Product(productId);
            if (p == null || Phase != DayPhase.Midnight || !CanOrderProduct(p)) return;
            packs = PassReason(p.SupplierId) != null ? 0 : Math.Max(0, Math.Min(Balance.Stock.MaxPacksPerProduct, packs));   // step 9.4: nothing crosses a closed pass
            if (packs > PacksOrdered(productId) && UsesCooler(p.ItemId))   // step 2.4: the cooler is full, so a bigger jump keeps only the packs that fit
            {
                int room = CoolerSize - CoolerAfterDelivery();
                packs = Math.Min(packs, PacksOrdered(productId) + (room > 0 ? room / p.Portions : 0));
            }
            if (packs == 0) State.PendingOrder.Remove(productId); else State.PendingOrder[productId] = packs;
            if (packs == 0) State.PendingTiers.Remove(productId);
        }

        public void AddPacks(string productId, int delta) { SetPacks(productId, PacksOrdered(productId) + delta); }

        /// <summary>"Reorder last": repeat yesterday's order.</summary>
        public bool ReorderLast()
        {
            if (Phase != DayPhase.Midnight || State.LastOrder.Count == 0) return false;
            State.PendingOrder.Clear();
            State.PendingTiers.Clear();
            List<KeyValuePair<string, int>> copy = new List<KeyValuePair<string, int>>(State.LastOrder);
            for (int i = 0; i < copy.Count; i++)
            {
                SetPacks(copy[i].Key, copy[i].Value);
                int tier;
                if (State.Suppliers.LastTiers.TryGetValue(copy[i].Key, out tier)) SetTier(copy[i].Key, tier);   // step 2.3: the tiers too
            }
            return true;
        }

        public bool HasLastOrder { get { return State.LastOrder.Count > 0; } }

        public void ClearOrder() { State.PendingOrder.Clear(); State.PendingTiers.Clear(); }

        /// <summary>What the overnight order costs in total.</summary>
        public double OrderTotal()
        {
            double t = 0;
            foreach (KeyValuePair<string, int> kv in State.PendingOrder)
            {
                ProductDef p = Catalog.Product(kv.Key);
                if (p != null) t += OrderLineCost(p.Id, kv.Value);   // step 3.6: with the standing bonus
            }
            return t;
        }

        /// <summary>True when "Open tomorrow" is possible (it is midnight and the order is affordable).</summary>
        public bool CanStartNextDay { get { return Phase == DayPhase.Midnight && !ChallengeFinished && (OrderTotal() <= 0 || OrderTotal() <= State.Wallet.Cash + 1e-9) && OrderBlockReason() == null; } }

        // ---------- the bank (RULES §21) ----------

        public string LoanBlockReason(string loanId)
        {
            LoanDef d = Catalog.Loan(loanId);
            if (d == null) return "Unknown loan.";
            if (Phase == DayPhase.GameOver) return "The bank has closed the stand.";
            if (Rules.NoLoans) return RulesSay + " no loans.";   // step 7.3
            if (State.Bank.HasLoan) return "One loan at a time.";
            return State.Bank.LockedReason(d, DaysPlayed, State.UnlockChapters);
        }

        /// <summary>Borrow money. Works during the day and on the end-of-day screen.</summary>
        public bool TakeLoan(string loanId)
        {
            if (LoanBlockReason(loanId) != null) return false;
            LoanDef d = Catalog.Loan(loanId);
            bool ok = State.Bank.Take(d, DaysPlayed, State.UnlockChapters, State.Wallet, State.Ledger);
            if (ok) Events.RaiseNotice(d.Name + ": " + Wallet.Money(d.Amount) + " added to your cash.");
            return ok;
        }

        /// <summary>Pay the loan off early: costs only the principal still owed.</summary>
        public bool PayOffLoan()
        {
            if (Phase == DayPhase.GameOver) return false;
            bool ok = State.Bank.PayOff(State.Wallet, State.Ledger);
            if (ok) Events.RaiseNotice("Loan paid off. No more nightly payments.");
            return ok;
        }

        // ---------- regulars (RULES §12) ----------

        private Guest FindGuest(int guestId)
        {
            for (int i = 0; i < GuestList.Count; i++) if (GuestList[i].Id == guestId) return GuestList[i];
            return null;
        }

        /// <summary>Why you cannot greet this guest right now, or null when you can (a regular, in line or at the window, not greeted yet).</summary>
        public string GreetBlockReason(int guestId)
        {
            Guest g = FindGuest(guestId);
            if (g == null || g.Regular == null) return "Only regulars can be greeted.";
            if (Phase != DayPhase.Open) return "The stand is closed.";
            if (g.Greeted) return "Already greeted today.";
            if (g.State != GuestState.ToQueue && g.State != GuestState.Queued && g.State != GuestState.Ordering) return "Greet them while they are in line.";
            return null;
        }

        /// <summary>Greet a regular: +1 heart, once per visit. Meeting someone this way counts as meeting them.</summary>
        public bool Greet(int guestId)
        {
            if (GreetBlockReason(guestId) != null) return false;
            Guest g = FindGuest(guestId);
            Regular r = g.Regular;
            g.Greeted = true;
            bool first = !r.Met;
            r.Met = true;
            GainHeart(r);
            State.Regulars.Greetings++;
            Stats.Greetings++;
            if (first) Events.RaiseNotice("You met " + r.Name + ". " + r.Def.Blurb + ". See Guests, Regulars.");
            Say(g, first ? "Oh, hello! I'm " + r.Name + ". Nice to meet you!" : Rng.Pick(new[] { "You remembered me!", "Hello to you too!", "Always a warm welcome here." }), 2.8);
            return true;
        }

        // ---------- manager moments (RULES §15) ----------

        /// <summary>Answer the waiting moment with option number <paramref name="index"/> (0 = first). Returns false if nothing was waiting or the option is not allowed.</summary>
        public bool ChooseMoment(int index)
        {
            Moment m = PendingMoment;
            if (m == null || index < 0 || index >= m.Options.Count || m.Options[index].DisabledReason != null) return false;
            PendingMoment = null;
            Rival rv = State.Rival;
            if (m.Id == MomentIds.RivalVisit)
            {
                if (index == 0)
                {
                    rv.PactDays = Balance.Rival.PactDays;
                    rv.ChangeMood(1);
                    Events.RaiseNotice("You shake on it. A shared lunch special goes up on both boards.");
                }
                else if (index == 1)
                {
                    State.Wallet.Spend(rv.Price);
                    State.Ledger.Other += rv.Price;
                    rv.ChangeMood(1);
                    rv.Known = true;
                    Events.RaiseNotice("Not bad. His rating is about " + rv.Rating.ToString("0.0") + " stars" + (rv.Signature != null ? " and his " + rv.Signature + " is the talk of the street" : "") + ".");
                }
                else
                {
                    rv.ChangeMood(-1);
                    Events.RaiseNotice(Rival.Owner + " grins. \"Fair enough. See you at lunch.\"");
                }
            }
            else ApplyCozyMoment(m, index);
            return true;
        }

        // ---------- tutorial (RULES §16) ----------

        /// <summary>The player used a faster speed (2x or more): the Unity side calls this from the speed buttons.</summary>
        public void NoteSpeedUsed() { State.Tutorial.Note(Tutorial.FlagSpeed); }

        /// <summary>Skip the current tutorial step (skipping the last one still finishes it and pays the $50).</summary>
        public void SkipTutorialStep() { State.Tutorial.Advance(this, true); }

        /// <summary>End the tutorial early (no reward). The Unity side asks "Sure?" first.</summary>
        public void EndTutorial() { State.Tutorial.End(this); }
    }
}
