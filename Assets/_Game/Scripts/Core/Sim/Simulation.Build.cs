using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// The Shop at the stand (step 3.1, spec docs/specs/3.1-build-mode.md): buy, place, move, turn, recolour and sell
    /// furniture on the patio, with undo and redo. Seats come from the furniture. Every action has a "...BlockReason" that
    /// says why it is refused (null = allowed); the action itself does nothing when refused. Guests' taste has its own
    /// deterministic dice, never <c>State.Rng</c>.
    /// </summary>
    public sealed partial class Simulation
    {
        // ---------- seats built from the furniture ----------

        private int[] _seatKeys = new int[0];        // per seat: item uid x 16 + seat number on that item (stable while others are sold)
        private int[] _seatGroup = new int[0];       // per seat: uid of the table or bench it belongs to
        private Vec2[] _seatFace = new Vec2[0];      // per seat: unit direction from the seat to the middle of its table
        private Vec2[] _seatCentre = new Vec2[0];    // per seat: the middle of its table or bench
        private bool _inShop;
        private uint _tasteSeed = 1;

        /// <summary>The ground the player may build on (the patio at the stand, the dining room at a restaurant).</summary>
        public BuildArea Area { get { return BuildArea.For(State.Furniture) ?? BuildArea.StandPatio; } }   // step 3.2: the dining room at a restaurant
        /// <summary>What is placed on the patio, in the order it was placed.</summary>
        public IReadOnlyList<PlacedItem> Furniture { get { return State.Furniture.Items; } }
        /// <summary>Which table or bench (item uid) seat <paramref name="i"/> belongs to, or 0.</summary>
        public int SeatGroup(int i) { return i >= 0 && i < _seatGroup.Length ? _seatGroup[i] : 0; }
        /// <summary>The direction a person on this seat faces (towards their table).</summary>
        public Vec2 SeatFacing(int i) { return i >= 0 && i < _seatFace.Length ? _seatFace[i] : new Vec2(0, 1); }
        /// <summary>The middle of the table or bench seat <paramref name="i"/> belongs to.</summary>
        public Vec2 SeatTableCentre(int i) { return i >= 0 && i < _seatCentre.Length ? _seatCentre[i] : new Vec2(0, 0); }
        /// <summary>Step 6.2, looks only: this seat is on a bench, so there is no table in front of it.</summary>
        public bool SeatOnBench(int i)
        {
            PlacedItem p = i >= 0 && i < _seatGroup.Length ? State.Furniture.ByUid(_seatGroup[i]) : null;
            return p != null && p.Def.Kind == FurnitureDef.KindSeating;
        }
        /// <summary>Step 6.2, looks only: this seat is on a booth's long bench.</summary>
        public bool SeatInBooth(int i)
        {
            PlacedItem p = i >= 0 && i < _seatGroup.Length ? State.Furniture.ByUid(_seatGroup[i]) : null;
            return p != null && p.Id == Catalog.FurnBooth;
        }
        /// <summary>Step 9.1, looks only: this seat is a stool at a long counter: people look straight at it.</summary>
        public bool SeatAtCounter(int i)
        {
            PlacedItem p = i >= 0 && i < _seatGroup.Length ? State.Furniture.ByUid(_seatGroup[i]) : null;
            return p != null && p.Id == Catalog.FurnRamenBar;
        }
        public int SeatCap { get { return Area.SeatCap; } }
        public bool InShop { get { return _inShop; } }

        /// <summary>Rebuild the seat list from the furniture. Guests, taken seats and messes follow their seats, not their numbers.</summary>
        internal void RefreshSeats()
        {
            RefreshKitchen();   // step 3.3: the walking routes follow the furniture
            SyncStations();     // step 3.4: window 2 and the waiters exist (or not) with the furniture
            // the old "Extra table" is owned but no second table is placed (an old-style save or state): put one where it always stood
            if (State.Owned.Contains(Catalog.UpTable) && State.Furniture.SeatingItems < 2 && State.Furniture.SeatCount + 2 <= Area.SeatCap) BuyExtraTable(false);
            int[] oldKeys = _seatKeys;
            bool[] oldTaken = _seatTaken;
            List<Vec2> pos = new List<Vec2>();
            List<int> keys = new List<int>(), groups = new List<int>();
            List<Vec2> faces = new List<Vec2>(), centres = new List<Vec2>();
            IList<PlacedItem> items = State.Furniture.Items;
            for (int i = 0; i < items.Count; i++)
            {
                PlacedItem p = items[i];
                int n = p.Def.Seats;
                for (int k = 0; k < n; k++)
                {
                    Vec2 s = p.SeatPos(k);
                    pos.Add(s);
                    keys.Add(p.Uid * 16 + k);
                    groups.Add(p.Uid);
                    if (p.Def.Kind == FurnitureDef.KindSeating)
                    {
                        // a bench has a front (local +z): people look straight ahead, a step in front of them is their "table"
                        double dx = 0, dz = 1;
                        for (int r = 0; r < (p.Rot & 3); r++) { double t = dx; dx = -dz; dz = t; }
                        faces.Add(new Vec2(dx, dz));
                        centres.Add(new Vec2(s.X + dx * Balance.Build.BenchFrontReach, s.Z + dz * Balance.Build.BenchFrontReach));
                        continue;
                    }
                    double fx = p.X - s.X, fz = p.Z - s.Z, len = Math.Sqrt(fx * fx + fz * fz);
                    centres.Add(new Vec2(p.X, p.Z));
                    faces.Add(len < 1e-9 ? new Vec2(0, 1) : new Vec2(fx / len, fz / len));
                }
            }
            _seatPositions = pos;
            _dining = AtRestaurant ? DiningMap.Compute(items, State.Furniture.Plan) : null;   // step 3.4: where guests and waiters can walk
            _seatPrivate = PrivateSeats(groups);   // step 5.4b
            _seatKeys = keys.ToArray();
            _seatGroup = groups.ToArray();
            _seatFace = faces.ToArray();
            _seatCentre = centres.ToArray();
            Dictionary<int, int> now = new Dictionary<int, int>();
            for (int i = 0; i < _seatKeys.Length; i++) now[_seatKeys[i]] = i;

            bool[] taken = new bool[_seatKeys.Length];
            for (int i = 0; i < oldTaken.Length && i < oldKeys.Length; i++)
            {
                int j;
                if (oldTaken[i] && now.TryGetValue(oldKeys[i], out j)) taken[j] = true;
            }
            _seatTaken = taken;

            if (oldKeys.Length > 0)
            {
                for (int i = 0; i < GuestList.Count; i++)
                {
                    Guest g = GuestList[i];
                    if (g.SeatIndex < 0) continue;
                    int j;
                    g.SeatIndex = g.SeatIndex < oldKeys.Length && now.TryGetValue(oldKeys[g.SeatIndex], out j) ? j : -1;
                }
                List<int> mess = State.Clean.MessSeats;
                for (int i = mess.Count - 1; i >= 0; i--)
                {
                    int j;
                    if (mess[i] < oldKeys.Length && now.TryGetValue(oldKeys[mess[i]], out j)) mess[i] = j; else mess.RemoveAt(i);
                }
            }
        }

        /// <summary>Another table or bench was placed or removed: keep "Extra table" in step (goals, achievements, regular comments use it).</summary>
        private void FurnitureChanged()
        {
            State.SyncExtraTable();
            RefreshSeats();
            DropWalkInPacks();   // step 3.6
        }

        /// <summary>Seat number (0 front-left, 1 front-right) of the original table, or -1 when it is gone.</summary>
        internal int FavouriteSeatIndex(int fav)
        {
            PlacedItem o = State.Furniture.Original;
            if (o == null || fav < 0 || fav >= o.Def.Seats) return -1;
            int key = o.Uid * 16 + fav;
            for (int i = 0; i < _seatKeys.Length; i++) if (_seatKeys[i] == key) return i;
            return -1;
        }

        /// <summary>Where a regular likes to sit, for the Regulars window ("Any seat" once their table is sold).</summary>
        public string FavSeatText(RegularDef d)
        {
            if (d.FavSeat < 0) return RegularCatalog.SeatText(d.FavSeat);
            return State.Furniture.Original == null ? "Any seat" : RegularCatalog.SeatText(d.FavSeat);
        }

        // ---------- the Shop on / off ----------

        public string ShopBlockReason()
        {
            if (Phase == DayPhase.GameOver) return "The game is over.";
            if (Phase != DayPhase.Open && !(Phase == DayPhase.Midnight && OwnsHere)) return "You can only shop during the day.";   // step 5.4: at midnight you can build
            if (PendingMoment != null) return "Answer the question first.";
            return null;
        }

        /// <summary>Open the Shop: the game waits and a new undo history starts.</summary>
        public bool EnterShop()
        {
            if (ShopBlockReason() != null) return false;
            _inShop = true;
            _undo.Clear(); _redo.Clear();
            return true;
        }

        /// <summary>Leave the Shop: the undo history is cleared.</summary>
        public void ExitShop()
        {
            _inShop = false;
            _undo.Clear(); _redo.Clear();
        }

        // ---------- who is in the way ----------

        /// <summary>"Someone is sitting there" / "Wipe the table first" for a table or bench, or null.</summary>
        private string OccupiedReason(PlacedItem p)
        {
            if (!p.Def.HasSeats) return null;
            for (int i = 0; i < _seatGroup.Length; i++)
            {
                if (_seatGroup[i] != p.Uid) continue;
                if (_seatTaken[i]) return "Someone is sitting there.";
            }
            for (int i = 0; i < _seatGroup.Length; i++)
                if (_seatGroup[i] == p.Uid && State.Clean.MessSeats.Contains(i)) return "Wipe the table first.";
            return null;
        }

        private string PhaseReason()
        {
            if (Phase == DayPhase.GameOver) return "The game is over.";
            return null;
        }

        private string BuyPhaseReason()
        {
            if (Phase != DayPhase.Open) return "You can only buy during the day.";
            if (State.Wallet.Cash < 0) return "You cannot buy anything while your cash is below $0.";
            return null;
        }

        // ---------- place ----------

        /// <summary>Why this item cannot be bought and put here (null = it can). x and z are the wanted middle; they are snapped to the grid.</summary>
        public string PlaceBlockReason(string furnitureId, double x, double z, int rot)
        {
            FurnitureDef d = Catalog.FurnitureItem(furnitureId);
            if (d == null) return "Unknown item.";
            if (d.IsMachine)
            {
                // step 3.3: the first copies come with the kitchen; step 3.4: the second till, grill and fryer are bought
                if (d.Machine != FurnitureDef.MachineWalkIn && !d.Big && (!AtRestaurant || (!d.Fixed && !State.Furniture.HasTill2))) return "Machines come with the kitchen.";
                string cr = CopyBlockReason(d.Machine);
                if (cr != null) return cr;
            }
            if (!Area.Allows(d)) return "That does not fit here.";
            string locked = FurnitureLockedReason(d);   // step 4.5
            if (locked != null) return locked;
            rot = ((rot % 4) + 4) % 4;
            if (d.Fixed) rot = 0;
            Vec2 c = d.Fixed ? FurnitureState.FixedSpot(d, State.Furniture.Plan) : Area.Snap(d, rot, x, z);
            return PlaceCheck(d, rot, c.X, c.Z, PriceOf(d), true);
        }

        /// <summary>Step 4.5: "Unlocks with Chapter 4" while the item is not in the Shop yet, else null.</summary>
        public string FurnitureLockedReason(FurnitureDef d)
        {
            if (d.Id == Catalog.FurnPetBasket)   // step 8.8: free with a pet, one to a room
                return !HasPet ? "You need a pet first." : PetBasketPlaced() != null ? "You already have one here." : null;
            return State.UnlockChapters >= d.UnlockChapters ? null : "Unlocks with Chapter " + (d.UnlockChapters + 1);
        }

        /// <summary>What buying this item costs: its price, or for a second till, grill or fryer the price of the copy.</summary>
        private double PriceOf(FurnitureDef d) { return BuildCost(d.IsMachine ? Catalog.CopyPrice(d.Machine) : d.Price); }

        private string PlaceCheck(FurnitureDef d, int rot, double cx, double cz, double price, bool needCash)
        {
            string r = PhaseReason();
            if (r != null) return r;
            if (needCash) { r = BuyPhaseReason(); if (r != null) return r; }
            r = State.Furniture.FitReason(Area, d, rot, cx, cz, -1);
            if (r != null) return r;
            if (State.Furniture.SeatCount + d.Seats > Area.SeatCap) return "No room for more seats here (" + Area.SeatCap + " at most).";
            PlacedItem cand = new PlacedItem { Uid = -1, Id = d.Id, X = cx, Z = cz, Rot = rot };
            r = d.IsMachine ? (d.Fixed ? null : ReachReason(cand)) : DiningReason(cand);   // step 3.4: staff reach the machines, guests reach the seats
            if (r != null) return r;
            if (needCash && !State.Wallet.CanAfford(price)) return "Not enough cash.";
            return null;
        }

        /// <summary>Buy an item and put it down. Returns its number (uid), or 0 when refused.</summary>
        public int Place(string furnitureId, double x, double z, int rot, int color = 0)
        {
            if (PlaceBlockReason(furnitureId, x, z, rot) != null) return 0;
            FurnitureDef d = Catalog.FurnitureItem(furnitureId);
            rot = ((rot % 4) + 4) % 4;
            Vec2 c = Area.Snap(d, rot, x, z);
            FurnitureState f = State.Furniture;
            if (d.Fixed) { rot = 0; c = FurnitureState.FixedSpot(d, f.Plan); }
            double price = PriceOf(d);
            PlacedItem p = new PlacedItem
            {
                Uid = f.NextUid++, Id = d.Id, X = c.X, Z = c.Z, Rot = rot,
                Color = Math.Max(0, Math.Min(Math.Max(0, d.Colors - 1), color)), Paid = d.IsMachine ? Catalog.CopyPrice(d.Machine) : price, Original = false   // a bought machine copy is told apart by what it is worth
            };
            HashSet<string> before = d.Big ? SellableSet() : null;   // step 3.7
            f.Items.Add(p);
            State.Wallet.Spend(price);
            State.Ledger.Equipment += price;
            FurnitureChanged();
            Record(new BuildOp { Kind = OpAdd, After = p.Copy(), Index = f.Items.Count - 1, Cash = -price, Text = "placing " + d.Name });
            Events.RaiseNotice(d.Name + " placed.");
            if (before != null) FitNewItems(before);
            return p.Uid;
        }

        private static string FixedStaysText(FurnitureDef d) { return d.Machine == FurnitureDef.MachineWalkIn ? "The walk-in cooler stays where it is." : "The till stays on the counter."; }

        // ---------- move, turn ----------

        /// <summary>Why this item cannot be moved to this spot (null = it can). The middle is snapped to the grid; the turn stays as it is.</summary>
        public string MoveBlockReason(int uid, double x, double z)
        {
            PlacedItem p = State.Furniture.ByUid(uid);
            if (p == null) return "That item is gone.";
            if (p.Def.Fixed) return FixedStaysText(p.Def);   // step 3.4
            string r = PhaseReason() ?? OccupiedReason(p);
            if (r != null) return r;
            Vec2 c = Area.Snap(p.Def, p.Rot, x, z);
            r = State.Furniture.FitReason(Area, p.Def, p.Rot, c.X, c.Z, uid);
            if (r != null) return r;
            PlacedItem cand = new PlacedItem { Uid = uid, Id = p.Id, X = c.X, Z = c.Z, Rot = p.Rot };
            return p.Def.IsMachine ? ReachReason(cand) : DiningReason(cand);   // step 3.3: staff must still get to every machine; step 3.4: guests must still reach every seat
        }

        public bool Move(int uid, double x, double z)
        {
            if (MoveBlockReason(uid, x, z) != null) return false;
            PlacedItem p = State.Furniture.ByUid(uid);
            Vec2 c = Area.Snap(p.Def, p.Rot, x, z);
            if (Math.Abs(c.X - p.X) < 1e-9 && Math.Abs(c.Z - p.Z) < 1e-9) return true;   // already there: nothing to undo
            PlacedItem before = p.Copy();
            p.X = c.X; p.Z = c.Z;
            RefreshSeats();
            Record(new BuildOp { Kind = OpChange, Before = before, After = p.Copy(), Cash = 0, Text = "moving " + p.Def.Name });
            return true;
        }

        /// <summary>Why this item cannot be turned a quarter turn (null = it can).</summary>
        public string TurnBlockReason(int uid)
        {
            PlacedItem p = State.Furniture.ByUid(uid);
            if (p == null) return "That item is gone.";
            if (p.Def.Fixed) return FixedStaysText(p.Def);   // step 3.4
            string r = PhaseReason() ?? OccupiedReason(p);
            if (r != null) return r;
            int rot = (p.Rot + 1) & 3;
            Vec2 c = Area.Snap(p.Def, rot, p.X, p.Z);
            string fit = State.Furniture.FitReason(Area, p.Def, rot, c.X, c.Z, uid);
            if (fit != null) return "No room to turn it here.";
            PlacedItem cand = new PlacedItem { Uid = uid, Id = p.Id, X = c.X, Z = c.Z, Rot = rot };
            return p.Def.IsMachine ? ReachReason(cand) : DiningReason(cand);
        }

        public bool Turn(int uid)
        {
            if (TurnBlockReason(uid) != null) return false;
            PlacedItem p = State.Furniture.ByUid(uid);
            PlacedItem before = p.Copy();
            p.Rot = (p.Rot + 1) & 3;
            Vec2 c = Area.Snap(p.Def, p.Rot, p.X, p.Z);
            p.X = c.X; p.Z = c.Z;
            RefreshSeats();
            Record(new BuildOp { Kind = OpChange, Before = before, After = p.Copy(), Cash = 0, Text = "turning " + p.Def.Name });
            return true;
        }

        // ---------- recolour ----------

        public string RecolourBlockReason(int uid, int color)
        {
            PlacedItem p = State.Furniture.ByUid(uid);
            if (p == null) return "That item is gone.";
            string r = PhaseReason();
            if (r != null) return r;
            if (p.Def.IsMachine) return "Machines come in one colour.";
            if (p.Def.Colors < 2) return "This item only comes in one colour.";
            if (color < 0 || color >= p.Def.Colors) return "No such colour.";
            if (color == p.Color) return "It already has that colour.";
            if (Phase != DayPhase.Open) return "You can only buy during the day.";
            if (State.Wallet.Cash < 0) return "You cannot buy anything while your cash is below $0.";
            if (!State.Wallet.CanAfford(BuildCost(Balance.Build.RecolourPrice))) return "Not enough cash.";
            return null;
        }

        public bool Recolour(int uid, int color)
        {
            if (RecolourBlockReason(uid, color) != null) return false;
            PlacedItem p = State.Furniture.ByUid(uid);
            PlacedItem before = p.Copy();
            p.Color = color;
            double cost = BuildCost(Balance.Build.RecolourPrice);
            State.Wallet.Spend(cost);
            State.Ledger.Equipment += cost;
            Record(new BuildOp { Kind = OpChange, Before = before, After = p.Copy(), Cash = -cost, Text = "recolouring " + p.Def.Name });
            return true;
        }

        // ---------- sell ----------

        /// <summary>What selling gives back: 50% of what was paid.</summary>
        public double SellPrice(int uid)
        {
            PlacedItem p = State.Furniture.ByUid(uid);
            return p == null ? 0.0 : BuildCost(p.Paid * Balance.Build.SellBackFactor);
        }

        public string SellBlockReason(int uid)
        {
            PlacedItem p = State.Furniture.ByUid(uid);
            if (p == null) return "That item is gone.";
            if (p.Def.IsMachine)
            {
                if (p.Def.Machine == FurnitureDef.MachineWalkIn) return PhaseReason() ?? WalkInSellReason();   // step 3.6
                if (p.Def.Machine == FurnitureDef.MachineStockPot && PotSimmering) return PhaseReason() ?? PotSellReason();   // step 4.7
                if (p.Def.Fixed)
                {
                    // step 3.4: the second till goes last: the second grill and fryer need it
                    if (State.Furniture.PaidMachines > 0) return "Sell the second grill and fryer first.";
                    return PhaseReason();
                }
                if (p.Paid > 0) return PhaseReason();   // a bought second copy can be sold
                return MachineSellReason(p);
            }
            return PhaseReason() ?? OccupiedReason(p);
        }

        public bool Sell(int uid)
        {
            if (SellBlockReason(uid) != null) return false;
            FurnitureState f = State.Furniture;
            int idx = f.IndexOf(uid);
            PlacedItem p = f.Items[idx];
            double refund = SellPrice(uid);
            f.Items.RemoveAt(idx);
            State.Wallet.Add(refund);
            FurnitureChanged();
            Record(new BuildOp { Kind = OpRemove, Before = p.Copy(), Index = idx, Cash = refund, Text = "selling " + p.Def.Name });
            Events.RaiseNotice(p.Def.Name + " sold for " + Wallet.Money(refund) + ".");
            return true;
        }

        // ---------- undo and redo ----------

        private const int OpAdd = 0, OpRemove = 1, OpChange = 2, OpPlan = 3, OpBatch = 4;   // step 5.4: the floor; step 6.12: many items at once

        private sealed class BuildOp
        {
            public int Kind;
            public PlacedItem Before, After;   // the item before and after (Add: only After, Remove: only Before)
            public int Index;                  // where in the placement order it was added or removed
            public double Cash;                // what the action did to the cash (negative = it cost money)
            public string Text;
            public FloorPlan PlanBefore, PlanAfter;   // step 5.4
            public List<PlacedItem> ListBefore, ListAfter;   // step 6.12: the whole room before and after
            public double Bought;   // step 6.12: what the action added to equipment spending
            public bool Pending;    // step 6.18: not confirmed yet
        }

        private readonly List<BuildOp> _undo = new List<BuildOp>();
        private readonly List<BuildOp> _redo = new List<BuildOp>();

        private void Record(BuildOp op)
        {
            _redo.Clear();
            Push(op);
        }

        // step 6.18: a change that costs or gives money starts "pending"; free changes after it go along with it (Cancel has to take them back too)
        private bool PendingOnTop { get { return _undo.Count > 0 && _undo[_undo.Count - 1].Pending; } }

        private static bool Money(BuildOp op) { return op.Cash != 0 || op.Bought != 0; }

        private void Push(BuildOp op)
        {
            op.Pending = Money(op) || PendingOnTop;
            _undo.Add(op);
            TrimHistory();
        }

        /// <summary>Only confirmed changes drop off the history, so Cancel can always take back everything that is pending.</summary>
        private void TrimHistory() { while (_undo.Count > Balance.Build.HistoryMax && !_undo[0].Pending) _undo.RemoveAt(0); }

        /// <summary>Step 6.18: how many bought, sold or recoloured things wait for "Confirm purchases".</summary>
        public int ShopPending
        {
            get { int n = 0; for (int i = 0; i < _undo.Count; i++) if (_undo[i].Pending && Money(_undo[i])) n++; return n; }
        }

        /// <summary>What the pending changes cost together (below 0: you get money back).</summary>
        public double ShopPendingCost
        {
            get { double c = 0; for (int i = 0; i < _undo.Count; i++) if (_undo[i].Pending) c -= _undo[i].Cash; return c; }
        }

        public void ConfirmPending()
        {
            for (int i = 0; i < _undo.Count; i++) _undo[i].Pending = false;
            TrimHistory();
        }

        /// <summary>Undo everything that is pending. Stops with the reason when one cannot be undone (null = all gone).</summary>
        public string CancelPending()
        {
            while (PendingOnTop)
            {
                string r = UndoBlockReason();
                if (r != null) return r;
                Undo();
            }
            return null;
        }

        public bool CanUndo { get { return _undo.Count > 0; } }
        public bool CanRedo { get { return _redo.Count > 0; } }
        /// <summary>"placing Bench" etc. for the tooltip, or "" when there is nothing to undo.</summary>
        public string UndoText { get { return _undo.Count > 0 ? _undo[_undo.Count - 1].Text : ""; } }
        public string RedoText { get { return _redo.Count > 0 ? _redo[_redo.Count - 1].Text : ""; } }

        public string UndoBlockReason() { return _undo.Count == 0 ? "Nothing to undo." : ApplyOp(_undo[_undo.Count - 1], false, true); }
        public string RedoBlockReason() { return _redo.Count == 0 ? "Nothing to redo." : ApplyOp(_redo[_redo.Count - 1], true, true); }

        public bool Undo()
        {
            if (UndoBlockReason() != null) return false;
            BuildOp op = _undo[_undo.Count - 1];
            ApplyOp(op, false, false);
            _undo.RemoveAt(_undo.Count - 1);
            _redo.Add(op);
            return true;
        }

        public bool Redo()
        {
            if (RedoBlockReason() != null) return false;
            BuildOp op = _redo[_redo.Count - 1];
            ApplyOp(op, true, false);
            _redo.RemoveAt(_redo.Count - 1);
            Push(op);   // step 6.18: a redone purchase is pending again
            return true;
        }

        /// <summary>
        /// Do an action again (forward) or take it back. With <paramref name="checkOnly"/> it only says why it cannot be done
        /// (null = fine). Taking back gives back exactly what the action cost; a sell taken back takes the refund away again.
        /// </summary>
        private string ApplyOp(BuildOp op, bool forward, bool checkOnly)
        {
            FurnitureState f = State.Furniture;
            string r = PhaseReason();
            if (r != null) return r;
            if (op.Kind == OpPlan) return ApplyPlanOp(op, forward, checkOnly);   // step 5.4
            if (op.Kind == OpBatch) return ApplyBatchOp(op, forward, checkOnly);   // step 6.12
            bool adding = (op.Kind == OpAdd && forward) || (op.Kind == OpRemove && !forward);
            bool removing = (op.Kind == OpAdd && !forward) || (op.Kind == OpRemove && forward);
            double cash = forward ? op.Cash : -op.Cash;   // what this step does to the cash
            PlacedItem target = null;                      // the item in its new state
            if (op.Kind == OpChange) target = forward ? op.After : op.Before;
            else if (adding) target = op.Kind == OpAdd ? op.After : op.Before;

            if (removing)
            {
                PlacedItem gone = f.ByUid((op.Kind == OpAdd ? op.After : op.Before).Uid);
                if (gone == null) return "That item is gone.";
                r = OccupiedReason(gone);
                if (r == null && gone.Def.Machine == FurnitureDef.MachineWalkIn) r = WalkInSellReason();   // step 3.6
                if (r == null && gone.Def.Machine == FurnitureDef.MachineStockPot) r = PotSellReason();   // step 4.7
                if (r != null) return r;
            }
            else if (op.Kind == OpChange)
            {
                PlacedItem cur = f.ByUid(target.Uid);
                if (cur == null) return "That item is gone.";
                r = OccupiedReason(cur);
                if (r != null) return r;
            }
            if (adding)
            {
                if (f.ByUid(target.Uid) != null) return "Something is already there.";
                if (cash < 0 && Phase != DayPhase.Open) return "You can only buy during the day.";
            }
            if (target != null && target.Def.Machine == FurnitureDef.MachineWalkIn && f.Plan != null)
            {
                // step 5.4: the floor may have moved the walk-in since
                target = target.Copy();
                Vec2 w = FurnitureState.FixedSpot(target.Def, f.Plan);
                target.X = w.X; target.Z = w.Z;
            }
            if (target != null)
            {
                r = f.FitReason(Area, target.Def, target.Rot, target.X, target.Z, target.Uid);
                if (r != null) return r;
                if (adding && f.SeatCount + target.Def.Seats > Area.SeatCap) return "No room for more seats here (" + Area.SeatCap + " at most).";
                if (target.Def.IsMachine) { if (!target.Def.Fixed) { r = ReachReason(target); if (r != null) return r; } }   // step 3.3
                else { r = DiningReason(target); if (r != null) return r; }   // step 3.4
            }
            if (cash < 0 && !State.Wallet.CanAfford(-cash)) return "Not enough cash.";
            if (checkOnly) return null;

            if (removing)
            {
                int uid = (op.Kind == OpAdd ? op.After : op.Before).Uid;
                f.Items.RemoveAt(f.IndexOf(uid));
                FurnitureChanged();
            }
            else if (adding)
            {
                PlacedItem back = target.Copy();
                f.Items.Insert(Math.Max(0, Math.Min(f.Items.Count, op.Index)), back);
                f.NextUid = Math.Max(f.NextUid, back.Uid + 1);
                FurnitureChanged();
            }
            else
            {
                PlacedItem cur = f.ByUid(target.Uid);
                cur.X = target.X; cur.Z = target.Z; cur.Rot = target.Rot; cur.Color = target.Color;
                RefreshSeats();
            }
            State.Wallet.Add(cash);
            if (op.Kind == OpAdd) State.Ledger.Equipment += forward ? -op.Cash : op.Cash;   // placing counts as equipment spending; taking it back removes it again
            else if (op.Kind == OpChange && op.Cash < 0) State.Ledger.Equipment += forward ? -op.Cash : op.Cash;
            return null;
        }

        // ---------- the old "Extra table" upgrade ----------

        /// <summary>A free place for one more classic table, preferably where the old second table stood. Null when there is none.</summary>
        private Vec2? FindTableSpot()
        {
            FurnitureDef d = Catalog.FurnitureItem(Catalog.FurnTableClassic);
            FurnitureState f = State.Furniture;
            if (f.FitReason(Area, d, 0, Balance.Build.OriginalX, Balance.Build.SecondTableZ, -1) == null) return new Vec2(Balance.Build.OriginalX, Balance.Build.SecondTableZ);
            for (int iz = 0; iz < Area.CellsZ; iz++)
                for (int ix = 0; ix < Area.CellsX; ix++)
                {
                    double cx = Area.X0 + (ix + d.W / 2.0) * Area.Cell, cz = Area.Z0 + (iz + d.D / 2.0) * Area.Cell;
                    if (f.FitReason(Area, d, 0, cx, cz, -1) == null) return new Vec2(cx, cz);
                }
            return null;
        }

        /// <summary>Why the old Extra table upgrade cannot be bought (it is only used by old code and the checks; the Shop replaces it).</summary>
        private string ExtraTableBlockReason()
        {
            if (State.Furniture.SeatCount + 2 > Area.SeatCap) return "No room for more seats here.";
            return FindTableSpot() == null ? "No free spot for a table on the patio." : null;
        }

        /// <summary>Buying the old upgrade puts a classic table where table 2 stood (or the first free spot).</summary>
        private void BuyExtraTable(bool refresh = true)
        {
            Vec2? spot = FindTableSpot();
            FurnitureState f = State.Furniture;
            if (spot.HasValue && f.FitReason(Area, Catalog.FurnitureItem(Catalog.FurnTableClassic), 0, spot.Value.X, spot.Value.Z, -1) == null)
            {
                PlacedItem p = f.AddDefaultTable(false);
                p.X = spot.Value.X; p.Z = spot.Value.Z;
            }
            if (refresh) FurnitureChanged();
        }

        /// <summary>Selling the old Extra table back (Money trouble): the most recently placed spare table or bench goes.</summary>
        private void SellExtraTableItem()
        {
            FurnitureState f = State.Furniture;
            int pick = -1;
            for (int i = f.Items.Count - 1; i >= 0 && pick < 0; i--)
                if (!f.Items[i].Original && f.Items[i].Def.HasSeats && f.Items[i].Id == Catalog.FurnTableClassic) pick = i;
            for (int i = f.Items.Count - 1; i >= 0 && pick < 0; i--)
                if (!f.Items[i].Original && f.Items[i].Def.HasSeats) pick = i;
            if (pick >= 0) f.Items.RemoveAt(pick);
            FurnitureChanged();
        }

        // ---------- coziness ----------

        /// <summary>Cozy points of everything placed.</summary>
        public double CozyPoints { get { return State.Furniture.CozyPoints + PetCozy; } }   // step 8.8

        /// <summary>Rating bonus for a guest with this taste (min of 0.4 and 0.04 per point; matching items count x1.5).</summary>
        public double CozyRatingFor(string taste)
        {
            double max = Balance.Build.RatingMax * (FineDining ? Balance.Chef.FineCozyCap : 1.0);   // step 5.3
            return Math.Min(max, Balance.Build.RatingPerPoint * (State.Furniture.CozyPointsFor(taste) + PetCozy));
        }

        /// <summary>Rating bonus without a taste (what the build panel shows).</summary>
        public double CozyRatingPlain { get { return CozyRatingFor(null); } }

        /// <summary>The linger chance is multiplied by this (1 + min(0.10, 0.01 per point), plain points).</summary>
        public double LingerMultiplier { get { return 1.0 + Math.Min(Balance.Build.LingerMax, Balance.Build.LingerPerPoint * CozyPoints); } }

        internal double PatioRatingBonus(Guest g) { return CozyRatingFor(g.Taste); }

        public string CozyText()
        {
            double pts = CozyPoints;
            int ling = (int)Math.Round(100.0 * (LingerMultiplier - 1.0));
            return "Cozy " + PointsText(pts) + " (up to +" + CozyRatingPlain.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " rating, +" + ling + "% lingering)";
        }

        public static string PointsText(double pts) { return pts.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture); }

        // ---------- guest taste ----------

        private static readonly string[] Tastes = { FurnitureDef.StyleModern, FurnitureDef.StyleRustic, FurnitureDef.StyleCute };

        /// <summary>A guest's taste: its own dice from the morning's seed, the day and the guest number. The main Rng is never touched.</summary>
        internal string RollTaste(int guestId)
        {
            uint seed;
            unchecked { seed = _tasteSeed ^ ((uint)State.Day * 0x9E3779B1u) ^ ((uint)guestId * 0x85EBCA6Bu); }
            Rng r = new Rng(seed);
            r.NextUInt();
            return Tastes[r.Int(0, Tastes.Length - 1)];
        }
    }
}
