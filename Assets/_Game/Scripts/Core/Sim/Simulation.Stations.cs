using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// Step 3.4 several machines and waiters (spec docs/specs/3.4-machines-waiters.md), part 1: which stations exist (window 2, the waiters), the team
    /// limit, buying the second till, grill and fryer, and the refusal when a placement would leave a seat unreachable. Lanes are in
    /// Simulation.Lanes.cs, table service in Simulation.TableService.cs.
    /// </summary>
    public sealed partial class Simulation
    {
        private DiningLayout _dining;

        /// <summary>The dining room's walk grid (null at the stand).</summary>
        public DiningLayout Dining { get { return _dining; } }

        // ---------- which stations exist ----------

        /// <summary>Waiter places at a restaurant: 1 per 4 tables (benches and booths count as one each), at least 1, at most 3.</summary>
        public static int WaiterPlacesFor(int tables, int max = Balance.Waiters.MaxWaiters)
        {
            int n = (tables + Balance.Waiters.TablesPerWaiter - 1) / Balance.Waiters.TablesPerWaiter;
            return Math.Max(1, Math.Min(max, n));
        }

        /// <summary>Tables, booths and benches in the dining room (the things that give seats).</summary>
        public int TableCount { get { return State.Furniture.SeatingItems; } }

        /// <summary>The stations that exist now, in order: grill, counter, fryer (if owned), grill 2, counter 2, fryer 2, waiter 1-3.</summary>
        public string[] ActiveStations() { return State.Staff.ActiveStations(HasFryer); }

        /// <summary>The rows of the Hours grid: grill, counter and fryer (locked until the Fryer), then the extra stations that exist (window 2, the second grill and fryer, the waiters).</summary>
        public string[] HoursRows()
        {
            List<string> l = new List<string>(Stations.All);
            foreach (string st in ActiveStations()) if (!l.Contains(st)) l.Add(st);
            return l.ToArray();
        }

        /// <summary>How many stations exist now (the stand: 2 or 3).</summary>
        public int StationCount { get { return ActiveStations().Length; } }

        /// <summary>Keep the roster's extra stations in step with the furniture (called after every layout change and every morning).</summary>
        internal void SyncStations()
        {
            List<string> extras = new List<string>();
            FurnitureState f = State.Furniture;
            if (AtRestaurant && f.AtRestaurant)
            {
                if (f.HasTill2)
                {
                    if (f.MachineCount(FurnitureDef.MachineGrill) >= 2) extras.Add(Stations.Grill2);
                    extras.Add(Stations.Counter2);
                    if (HasFryer && f.MachineCount(FurnitureDef.MachineFryer) >= 2) extras.Add(Stations.Fryer2);
                }
                int places = WaiterPlacesFor(f.SeatingItems, f.Plan != null ? Balance.Lot.MaxWaiters : Balance.Waiters.MaxWaiters);   // step 5.4: up to 5 in your own building
                for (int i = 0; i < places; i++) extras.Add(Stations.Waiters[i]);
            }
            State.Staff.SetExtraStations(extras);
        }

        /// <summary>Window 2 exists (the second till is placed at a restaurant).</summary>
        public bool HasTill2 { get { return AtRestaurant && State.Furniture.HasTill2; } }

        // ---------- buying the second till, grill and fryer ----------

        /// <summary>Why a second till / grill / fryer cannot be bought now (null = it can be). The Shop's cards show this text greyed.</summary>
        public string CopyBlockReason(string role)
        {
            if (!AtRestaurant) return role == FurnitureDef.MachineWalkIn ? "Only in a rented restaurant." : "Only at a restaurant.";
            FurnitureState f = State.Furniture;
            string sup = Catalog.SupplierForMachine(role);
            bool chef = role == FurnitureDef.MachineRange || role == FurnitureDef.MachineWineFridge;
            if (chef && State.UnlockChapters < Balance.Chef.UnlockChapters) return "Opens after Chapter " + Balance.Chef.UnlockChapters + ".";   // step 5.3
            if (sup != null || role == FurnitureDef.MachineBar || chef)   // step 3.7: the big machines (step 4.8: the bar counter has no supplier)
            {
                if (sup != null && !SupplierUnlocked(sup)) return SupplierNeedText(sup);
                if (f.MachineCount(role) > 0) return "You already have one.";
                if (role == FurnitureDef.MachineTaps && !HasBar) return "Needs the Bar counter first.";   // step 4.8
            }
            else if (role == FurnitureDef.MachineWalkIn)   // step 3.6
            {
                if (f.MachineCount(role) > 0) return "You already have the walk-in cooler.";
            }
            else if (role == FurnitureDef.MachineTill)
            {
                if (f.HasTill2) return "You already have the second till.";
            }
            else if (role == FurnitureDef.MachineGrill || role == FurnitureDef.MachineFryer)
            {
                if (f.MachineCount(role) >= Catalog.MaxCopies(role, f.Plan != null)) return f.Plan != null ? "You already have three." : "You already have two.";   // step 5.4
                if (role == FurnitureDef.MachineFryer && !HasFryer) return "Needs the Fryer first.";
                if (!f.HasTill2) return "Needs the second till.";
                if (f.MachineCount(role) < Balance.Kitchen.FreeCopies) return "Machines come with the kitchen.";
            }
            else return "Machines come with the kitchen.";
            if (Phase != DayPhase.Open) return "You can only buy during the day.";
            if (State.Wallet.Cash < 0) return "You cannot buy anything while your cash is below $0.";
            if (!State.Wallet.CanAfford(BuildCost(Catalog.CopyPrice(role)))) return "Not enough cash.";
            return null;
        }

        /// <summary>Buy the second till: it goes on the counter by itself (no ghost). Returns the item number, or 0 when refused.</summary>
        public int BuyTill2()
        {
            return Place(Catalog.FurnTill2, Balance.Kitchen.Till2X, Balance.Kitchen.Till2Z, 0);
        }

        /// <summary>Step 3.6: buy the walk-in cooler: it goes behind the kitchen by itself. Returns the item number, or 0 when refused.</summary>
        public int BuyWalkIn()
        {
            Vec2 at = FurnitureState.FixedSpot(Catalog.WalkIn, State.Furniture.Plan);   // step 5.4
            return Place(Catalog.FurnWalkIn, at.X, at.Z, 0);
        }

        /// <summary>
        /// The best free spot for a bought second grill or fryer: the one with the fewest tiles from window 2's pass (the first spot found on a tie,
        /// scanning from the back-left). False when nothing fits. Used by bots and by a plain click on the card; the player can place it anywhere.
        /// </summary>
        public bool SuggestMachineSpot(string role, out double x, out double z)
        {
            x = 0; z = 0;
            FurnitureDef d = Catalog.MachineFor(role);
            if (d == null || d.Fixed) return false;
            FurnitureState f = State.Furniture;
            int bestTiles = int.MaxValue;
            bool found = false;
            for (int iz = 0; iz < KitchenMap.CellsZ; iz++)
                for (int ix = 0; ix < KitchenMap.CellsX; ix++)
                {
                    double cx = KitchenMap.X0 + (ix + d.W / 2.0) * Area.Cell, cz = KitchenMap.Z0 + (iz + d.D / 2.0) * Area.Cell;
                    if (f.FitReason(Area, d, 0, cx, cz, -1) != null) continue;
                    PlacedItem cand = new PlacedItem { Uid = -1, Id = d.Id, X = cx, Z = cz, Rot = 0 };
                    if (ReachReason(cand) != null) continue;
                    List<PlacedItem> l = new List<PlacedItem>(f.Items);
                    l.Add(cand);
                    KitchenLayout lay = KitchenMap.Compute(l, f.Plan);
                    KitchenPath path = lay.Of(-1, f.HasTill2 ? 2 : 1);
                    if (path == null || !path.Reachable) continue;
                    if (path.Tiles < bestTiles) { bestTiles = path.Tiles; x = cx; z = cz; found = true; }
                }
            return found;
        }

        /// <summary>Buy a second grill or fryer and put it at the suggested spot. Returns the item number, or 0 when refused or there is no room.</summary>
        public int BuyMachineCopy(string role)
        {
            FurnitureDef d = Catalog.MachineFor(role);
            if (d == null || CopyBlockReason(role) != null) return 0;
            double x, z;
            if (!SuggestMachineSpot(role, out x, out z)) return 0;
            return Place(d.Id, x, z, 0);
        }

        // ---------- the Kitchen tab's rows (one per placed machine) ----------

        /// <summary>The item numbers of the placed grills, fryers and drinks stations, grill first, in the order placed.</summary>
        public List<int> KitchenMachineUids()
        {
            List<int> l = new List<int>();
            if (!AtRestaurant) return l;
            for (int r = 0; r < KitchenRoles.Length; r++)
            {
                List<PlacedItem> ms = State.Furniture.MachinesOf(KitchenRoles[r]);
                for (int i = 0; i < ms.Count; i++) l.Add(ms[i].Uid);
            }
            return l;
        }

        /// <summary>The placed copy of a machine a window works at (for the looks), or null.</summary>
        public PlacedItem KitchenMachineAt(string role, int lane)
        {
            KitchenPath p = PathOf(role, lane);
            return p == null ? null : State.Furniture.ByUid(p.Uid);
        }

        /// <summary>"Grill", or "Grill 2" for the second copy.</summary>
        public string KitchenMachineName(int uid)
        {
            PlacedItem p = State.Furniture.ByUid(uid);
            if (p == null) return "";
            List<PlacedItem> ms = State.Furniture.MachinesOf(p.Def.Machine);
            int n = ms.FindIndex(m => m.Uid == uid);
            return n > 0 ? p.Def.Name + " " + (n + 1) : p.Def.Name;
        }

        /// <summary>Which window uses this copy: "Window 1", "Window 2", "Both" (drinks, or the only copy) or "Spare" (a copy no window picked).</summary>
        public string KitchenLaneText(int uid)
        {
            PlacedItem p = State.Furniture.ByUid(uid);
            if (p == null || !AtRestaurant) return "";
            if (!_kitchen.HasLane2) return "Window 1";
            KitchenPath a1 = _kitchen.Assigned(p.Def.Machine, 1), a2 = _kitchen.Assigned(p.Def.Machine, 2);
            bool one = a1 != null && a1.Uid == uid, two = a2 != null && a2.Uid == uid;
            return one && two ? "Both" : one ? "Window 1" : two ? "Window 2" : "Spare";
        }

        /// <summary>Tiles from the pass of the window that uses this copy (window 1's pass for a spare one).</summary>
        public int KitchenTilesOfUid(int uid)
        {
            KitchenPath p = KitchenPathOfUid(uid);
            return p == null || !p.Reachable ? 0 : p.Tiles;
        }

        public double KitchenExtraOfUid(int uid) { KitchenPath p = KitchenPathOfUid(uid); return p == null ? 0.0 : p.ExtraSeconds; }

        private KitchenPath KitchenPathOfUid(int uid)
        {
            if (!AtRestaurant) return null;
            PlacedItem p = State.Furniture.ByUid(uid);
            if (p == null) return null;
            KitchenPath a1 = _kitchen.Assigned(p.Def.Machine, 1);
            if (_kitchen.HasLane2 && (a1 == null || a1.Uid != uid))
            {
                KitchenPath a2 = _kitchen.Assigned(p.Def.Machine, 2);
                if (a2 != null && a2.Uid == uid) return a2;
            }
            return _kitchen.Of(uid, 1);
        }

        // ---------- guests must reach every seat ----------

        /// <summary>"Guests could not reach that table." when this item (standing here instead of where it stood) leaves a seat or the kitchen door unreachable and worse than it was.</summary>
        private string DiningReason(PlacedItem candidate)
        {
            if (!AtRestaurant || _dining == null) return null;
            List<PlacedItem> l = new List<PlacedItem>();
            IList<PlacedItem> items = State.Furniture.Items;
            for (int i = 0; i < items.Count; i++) if (items[i].Uid != candidate.Uid) l.Add(items[i]);
            l.Add(candidate);
            return DiningMap.Compute(l, State.Furniture.Plan).Bad > _dining.Bad ? "Guests could not reach that table." : null;
        }
    }
}
