using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// Step 5.4a your own building (spec docs/specs/5.4-own-building.md): buying a lot, selling it (through the same code as ending a lease)
    /// and building its floor. Every action has a reason text (null = allowed). A lot is a site like a rented restaurant: the same area id,
    /// the same parking, only no rent and no deposit. Numbers: <see cref="Balance.Lot"/>; the floor: <see cref="FloorPlan"/>.
    /// </summary>
    public sealed partial class Simulation
    {
        public const string AlreadyOwnText = "You already own this lot.";
        public const string NotYourLotText = "You do not own that lot.";
        public const string PayLoanFirstText = "Pay back your loan first.";
        public const string SellAtMidnightText = "You can only sell at midnight.";
        public const string BuildLockedText = "Buy a lot to change walls and floors.";
        public const string BuildClosedText = "You can only build while closed.";

        // ---------- what you own ----------

        /// <summary>Is this restaurant's lot yours (the one you are in, signed for, or parked)?</summary>
        public bool OwnsPlace(string place)
        {
            if (City.HasLease && place == City.Rented) return City.LotPaid > 0;
            Site s = State.Sites.Find(place);
            return s != null && s.LotPaid > 0;
        }

        /// <summary>Are you in your own building now?</summary>
        public bool OwnsHere { get { return AtRestaurant && State.Furniture.Plan != null; } }

        /// <summary>Do you own a building anywhere?</summary>
        public bool OwnsBuilding
        {
            get
            {
                if (City.HasLease && City.LotPaid > 0) return true;
                for (int i = 0; i < State.Sites.Parked.Count; i++) if (State.Sites.Parked[i].LotPaid > 0) return true;
                return false;
            }
        }

        /// <summary>The floor of the own building you are in (null otherwise). Read only: change it with <see cref="PaintFloor"/>.</summary>
        public FloorPlan Floor { get { return State.Furniture.Plan; } }

        /// <summary>"Reserve: open because you own a building." in Restock, or "".</summary>
        public string ReserveOpenText { get { return OwnsBuilding ? "Reserve: open because you own a building." : ""; } }

        /// <summary>Instead of the rent rule on an own lot.</summary>
        public static string OwnedRuleText { get { return "Your own building: no rent, " + Dollars(Balance.Lot.Upkeep) + " upkeep every midnight."; } }

        /// <summary>The upkeep tonight for the place you are in (0 when rented or at the stand).</summary>
        public double UpkeepTonight { get { return City.AtRestaurant && City.LotPaid > 0 ? Balance.Lot.Upkeep : 0.0; } }

        /// <summary>The most seats in one of your own buildings now (Chapter 7).</summary>
        public int OwnSeats
        {
            get
            {
                int best = OwnsHere ? State.Furniture.SeatCount : 0;
                for (int i = 0; i < State.Sites.Parked.Count; i++)
                {
                    Site s = State.Sites.Parked[i];
                    if (s.LotPaid <= 0) continue;
                    int n = 0;
                    for (int k = 0; k < s.Room.Furniture.Count; k++) { FurnitureDef d = Catalog.FurnitureItem(s.Room.Furniture[k].Id); if (d != null) n += d.Seats; }
                    best = Math.Max(best, n);
                }
                return best;
            }
        }

        /// <summary>The day's profit of every place together, the food truck's trip too (Chapter 7).</summary>
        public double TotalProfitToday { get { return ProfitToday + State.Ledger.TruckSales - State.Ledger.TruckCosts - State.Ledger.TruckWages; } }

        private bool OwesMoney { get { return State.Bank.HasLoan || State.Rescue.FamilyLoanLeft > 0; } }

        // ---------- buying ----------

        /// <summary>What the lot on a street costs.</summary>
        public static double LotPrice(string place) { return Balance.Lot.Price(place); }

        /// <summary>
        /// Why you cannot buy the lot on this street (null = you can). Where you rent already, the building is yours at once and the other
        /// arguments do not matter; with a restaurant elsewhere it is the second-lease road (<paramref name="coming"/>); with none it is the
        /// first-lease road (<paramref name="keepStand"/>, <paramref name="staff"/>).
        /// </summary>
        public string BuyLotReason(string place, bool keepStand = false, IList<string> staff = null, IList<string> coming = null)
        {
            PlaceDef p = Catalog.Place(place);
            if (p == null) return "Unknown neighbourhood.";
            if (p.IsCorner) return "That is your own stand.";
            if (Phase == DayPhase.GameOver) return "The game is over.";
            SiteBook b = State.Sites;
            if (OwnsPlace(p.Id) || (b.NewLease == p.Id && b.NewLotPaid > 0)) return AlreadyOwnText;
            if (State.UnlockChapters < Balance.Lot.UnlockChapters) return "Finish Chapter " + Balance.Lot.UnlockChapters + " first.";
            if (b.NewLease == p.Id || (City.Rented == p.Id && !City.AtRestaurant)) return MovingTomorrowText;
            bool rentHere = (City.HasLease && City.Rented == p.Id) || b.Find(p.Id) != null;
            bool first = !City.HasLease;
            if (!rentHere && !first)
            {
                string second = SecondLeaseReason(p, coming);
                if (second != null) return second;
            }
            if (first && ClosedCityReason(p) != null) return ClosedCityReason(p);   // step 9.2
            if (RescueOpen) return "Sort out the money trouble first.";
            if (first && DaysPlayed <= 1 && Phase == DayPhase.Open) return "Finish your first day first.";
            double price = LotPrice(p.Id);
            if (CashNotCountingLoans < price - 1e-9) return "You need " + Dollars(price) + " not counting loans.";
            if (first && keepStand) return StandStaffReason(staff);
            return null;
        }

        /// <summary>Buy the lot (see <see cref="BuyLotReason"/>). The money is property, not the day's cost.</summary>
        public bool BuyLot(string place, bool keepStand = false, IList<string> staff = null, IList<string> coming = null)
        {
            if (BuyLotReason(place, keepStand, staff, coming) != null) return false;
            PlaceDef p = PlaceNow(place);
            double price = LotPrice(p.Id);
            State.Wallet.Spend(price);
            State.Ledger.Property += price;
            Site parked = State.Sites.Find(p.Id);
            CityState c = City;
            if (parked != null || (c.HasLease && c.Rented == p.Id))
            {
                // you rent there: the deposit comes back, everything stays where it is, no rent from tonight
                double deposit = parked != null ? parked.Deposit : c.Deposit;
                State.Wallet.Add(deposit);
                State.Ledger.Property -= deposit;
                if (parked != null) { parked.Deposit = 0; parked.LotPaid = price; parked.Plan = FloorPlan.Starter(); }
                else
                {
                    c.Deposit = 0; c.LotPaid = price;
                    State.Furniture.Plan = FloorPlan.Starter();
                    _undo.Clear(); _redo.Clear();
                    FurnitureChanged();
                }
                Events.RaiseNotice("The building in " + p.TheName + " is yours. No more rent." + (deposit > 0 ? " You get your " + Dollars(deposit) + " deposit back." : ""));
                return true;
            }
            if (c.HasLease) { SignSecondLease(p, coming, price); return true; }
            State.Sites.Active.Clear();
            State.Sites.ActiveSigned = 0;
            c.Rented = p.Id;
            c.MovesInDay = State.Day + 1;
            c.NightsRented = 0;
            c.Deposit = 0;
            c.LotPaid = price;
            c.StandMode = keepStand ? Balance.City.ModeStaff : Balance.City.ModeClosed;
            c.StandStaff.Clear();
            if (keepStand) AddStaffIds(staff);
            Events.RaiseNotice("You bought a building in " + p.TheName + ". You move in tomorrow morning.");
            return true;
        }

        // ---------- selling (the same road as ending a lease) ----------

        /// <summary>80% of the lot price and 50% of the floor and walls you paid for (0 when rented).</summary>
        private static double LotMoneyBack(double lotPaid, FloorPlan plan)
        {
            return lotPaid <= 0 ? 0.0 : lotPaid * Balance.Lot.SellShare + (plan == null ? 0.0 : plan.PaidFloor() * Balance.Lot.FloorBack + plan.PaidWalls() * Balance.Lot.WallBack);
        }

        /// <summary>Why this lot cannot be sold now (null = it can).</summary>
        public string SellLotReason(string place)
        {
            if (Phase == DayPhase.GameOver) return "The game is over.";
            if (!OwnsPlace(place)) return NotYourLotText;
            return place == City.Rented ? EndLeaseReason() : EndSiteLeaseReason(place);
        }

        /// <summary>Everything selling pays: the lot, the floor, the walls and half of the furniture there.</summary>
        public double SellLotMoney(string place)
        {
            if (!OwnsPlace(place)) return 0;
            if (place != City.Rented) return EndSiteLeaseMoney(place);
            double sum = LotMoneyBack(City.LotPaid, State.Furniture.Plan);
            if (City.AtRestaurant) for (int i = 0; i < State.Furniture.Items.Count; i++) sum += State.Furniture.Items[i].Paid * Balance.Build.SellBackFactor;
            return sum;
        }

        public bool SellLot(string place)
        {
            if (SellLotReason(place) != null) return false;
            return place == City.Rented ? EndLease() : EndSiteLease(place);
        }

        // ---------- building ----------

        private bool Deserted()
        {
            if (Service.Busy || Service2.Busy || _tickets.Count > 0) return false;
            for (int i = 0; i < GuestList.Count; i++)
            {
                GuestState s = GuestList[i].State;
                if (s != GuestState.Walking && s != GuestState.Leaving && s != GuestState.ToRival && s != GuestState.AtRival) return false;
            }
            return true;
        }

        /// <summary>Why the floor cannot be changed now (null = it can): your own building, at midnight or just after opening while nobody is there.</summary>
        public string BuildBlockReason()
        {
            if (Phase == DayPhase.GameOver) return "The game is over.";
            if (!OwnsHere) return BuildLockedText;
            if (PendingMoment != null) return "Answer the question first.";
            if (Phase == DayPhase.Midnight) return null;
            return State.Clock.Minute <= State.Clock.OpenMinute + Balance.Lot.MorningMinutes && Deserted() ? null : BuildClosedText;
        }

        /// <summary>What furniture and paths say about a new floor (null = fine).</summary>
        private string PlanReason(FloorPlan after)
        {
            IList<PlacedItem> items = State.Furniture.Items;
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i].Def.Fixed) continue;
                double x0, z0, x1, z1;
                items[i].Rect(out x0, out z0, out x1, out z1);
                if (!after.Covers(items[i].Def.IsMachine, x0, z0, x1, z1)) return FloorPlan.StandingText;
                if (!items[i].Def.IsMachine && after.WallInside(x0, z0, x1, z1)) return FloorPlan.StandingText;   // step 5.4b
            }
            if (!after.FloorJoined()) return FloorPlan.ConnectText;
            if (!after.Open()) return FloorPlan.ClosedOffText;   // step 5.4b
            string role = KitchenMap.Compute(items, after).Unreachable;
            if (role != null) return "Staff could not get to the " + KitchenMap.RoleWord(role) + ".";
            if (_dining != null && DiningMap.Compute(items, after).Bad > _dining.Bad) return FloorPlan.GuestText;
            return null;
        }

        private FloorPreview PreviewFloor(FloorTool tool, double x0, double z0, double x1, double z1, out FloorPlan after)
        {
            after = null;
            string when = BuildBlockReason();
            if (State.Furniture.Plan == null) return new FloorPreview { Tool = tool, Reason = when };
            FloorPreview r = State.Furniture.Plan.Paint(tool, x0, z0, x1, z1, out after);
            // step 9.4: a building in Kirabashi cannot grow further back
            if (tool != FloorTool.Remove && World.CityOf(City.Rented) == World.Kirabashi)
                for (int i = 0; i < r.Cells.Count && r.Reason == null; i++)
                    if (!r.Cells[i].Kitchen && r.Cells[i].Z < Area.Zones[1].Z0) r.Reason = "Buildings in Kirabashi stop here.";
            // cells something stands on are shown red
            if (tool == FloorTool.Remove)
                for (int i = r.Cells.Count - 1; i >= 0; i--)
                {
                    FloorCell c = r.Cells[i];
                    if (!SomethingStands(c)) continue;
                    c.Why = FloorPlan.StandingText;
                    r.Cost += c.Refund;
                    r.Cells.RemoveAt(i);
                    r.Refused.Insert(0, c);
                }
            if (when != null) r.Reason = when;
            else if (r.Reason == null)
            {
                r.Reason = r.Refused.Count > 0 ? r.Refused[0].Why : PlanReason(after);
                if (r.Reason == null && r.Cost > 0 && !State.Wallet.CanAfford(r.Cost)) r.Reason = "You need " + Dollars(r.Cost) + ".";
            }
            if (r.Reason != null) after = null;
            return r;
        }

        private bool SomethingStands(FloorCell c)
        {
            IList<PlacedItem> items = State.Furniture.Items;
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i].Def.Fixed || items[i].Def.IsMachine != c.Kitchen) continue;
                double x0, z0, x1, z1;
                items[i].Rect(out x0, out z0, out x1, out z1);
                if (c.X > x0 && c.X < x1 && c.Z > z0 && c.Z < z1) return true;
            }
            return false;
        }

        /// <summary>
        /// What dragging a floor tool from one point of the ground to another (metres) would do: the cells that change and the ones refused,
        /// the price, and why it cannot be built (null = it can).
        /// </summary>
        public FloorPreview PreviewFloor(FloorTool tool, double x0, double z0, double x1, double z1)
        {
            FloorPlan after;
            return PreviewFloor(tool, x0, z0, x1, z1, out after);
        }

        public string PaintFloorReason(FloorTool tool, double x0, double z0, double x1, double z1) { return PreviewFloor(tool, x0, z0, x1, z1).Reason; }

        /// <summary>Build or remove the floor. False when refused or when nothing would change. Can be undone like furniture.</summary>
        public bool PaintFloor(FloorTool tool, double x0, double z0, double x1, double z1)
        {
            FloorPlan after;
            FloorPreview r = PreviewFloor(tool, x0, z0, x1, z1, out after);
            if (r.Reason != null || r.Count == 0) return false;
            BuildOp op = new BuildOp
            {
                Kind = OpPlan, PlanBefore = State.Furniture.Plan, PlanAfter = after, Cash = -r.Cost,
                Text = (tool == FloorTool.Remove ? "removing " : "building ") + r.Count + (r.Count == 1 ? " floor cell" : " floor cells")
            };
            SetPlan(after, -r.Cost);
            Record(op);
            return true;
        }

        private void SetPlan(FloorPlan plan, double cash)
        {
            State.Furniture.Plan = plan.Copy();
            State.Furniture.PlaceWalkIn();
            State.Wallet.Add(cash);
            State.Ledger.Property -= cash;
            RefreshSeats();
        }

        /// <summary>Undo or redo of a floor change: the same checks as a new one.</summary>
        private string ApplyPlanOp(BuildOp op, bool forward, bool checkOnly)
        {
            // step 5.4b: the floor and walls of the older plan, the looks and paint of now
            FloorPlan stored = forward ? op.PlanAfter : op.PlanBefore;
            FloorPlan to = stored.Copy();
            if (State.Furniture.Plan != null)
            {
                to.Looks.Clear();
                foreach (RoomLook l in State.Furniture.Plan.Looks) to.Looks.Add(l.Copy());
                to.PaintId = State.Furniture.Plan.PaintId;
                to.FitLooks(State.Furniture.Plan);
                to.TakeLooks(stored);
            }
            double cash = forward ? op.Cash : -op.Cash;
            string r = BuildBlockReason() ?? PlanReason(to);
            if (r != null) return r;
            if (cash < 0 && !State.Wallet.CanAfford(-cash)) return "You need " + Dollars(-cash) + ".";
            if (!checkOnly) SetPlan(to, cash);
            return null;
        }

        // ---------- loading ----------

        private string _loadNotice;

        /// <summary>Furniture a load found on no floor was sold back: say so once somebody listens.</summary>
        private void NoteLotDropped()
        {
            FurnitureState f = State.Furniture;
            if (f.LotDropped <= 0) return;
            _loadNotice = f.LotDropped + (f.LotDropped == 1 ? " item" : " items") + " stood on no floor" + (f.Plan != null && f.Plan.HasBarriers ? " or across a wall" : "") + " and " + (f.LotDropped == 1 ? "was" : "were") + " sold back for " + Wallet.Money(f.LotDroppedPaid) + ".";
        }
    }
}
