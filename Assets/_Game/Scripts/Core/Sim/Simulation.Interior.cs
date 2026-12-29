using System;
using System.Collections.Generic;
using System.Globalization;

namespace Cafe.Core
{
    /// <summary>
    /// Step 3.3 restaurant interior (spec docs/specs/3.3-restaurant-interior.md): the kitchen's grill, fryer and drinks station are machines you place
    /// in the Shop. Staff walk between the counter (the pass) and a machine, and every tile past the first two adds 0.3 s to that trip. This file holds
    /// the walking numbers, the heat map counts and the texts for the Shop. At the stand every extra is 0, so a stand game plays exactly as before.
    /// </summary>
    public sealed partial class Simulation
    {
        /// <summary>The machine roles in the order the Shop lists them.</summary>
        public static readonly string[] KitchenRoles = { FurnitureDef.MachineGrill, FurnitureDef.MachineFryer, FurnitureDef.MachineDrinks,
            FurnitureDef.MachineOven, FurnitureDef.MachinePasta, FurnitureDef.MachinePlancha, FurnitureDef.MachineSteamer, FurnitureDef.MachineWok, FurnitureDef.MachineBamboo, FurnitureDef.MachineKoreanGrill, FurnitureDef.MachineTandoor, FurnitureDef.MachineStockPot, FurnitureDef.MachineNoodle, FurnitureDef.MachineBar, FurnitureDef.MachineTaps,
            FurnitureDef.MachineRange, FurnitureDef.MachineWineFridge, FurnitureDef.MachineRotisserie };

        private KitchenLayout _kitchen = new KitchenLayout();
        private readonly KitchenStats _kitchenToday = new KitchenStats();

        /// <summary>Where staff walked today (not saved). Cleared each morning, kept through the night.</summary>
        public KitchenStats KitchenToday { get { return _kitchenToday; } }

        /// <summary>The routes are worked out again whenever the furniture changes.</summary>
        private void RefreshKitchen() { _kitchen = KitchenMap.Compute(State.Furniture.Items, State.Furniture.Plan); }

        /// <summary>The fryer was bought or sold back: keep the kitchen's machines in step (a bought fryer appears at its default spot).</summary>
        internal void SyncMachines()
        {
            FurnitureState f = State.Furniture;
            if (!f.AtRestaurant) return;
            double back = f.DropFryerMachine(State.Owned);
            if (back > 0) State.Wallet.Add(BuildCost(back));   // step 3.4: a bought second fryer is sold back for half with the Fryer
            f.EnsureMachines(State.Owned);
            FurnitureChanged();
        }

        // ---------- the numbers ----------

        /// <summary>The route of the copy of a machine that a window uses (null at the stand or when there is no such machine). Step 3.4: lane 1 takes the copy with the fewest tiles from pass 1, lane 2 the other (or the only) one, counted from pass 2.</summary>
        private KitchenPath PathOf(string role, int lane = 1) { return AtRestaurant ? _kitchen.Assigned(role, lane == 2 && !_kitchen.HasLane2 ? 1 : lane) : null; }

        /// <summary>Is this machine placed (and in a kitchen)?</summary>
        public bool KitchenHas(string role) { return PathOf(role) != null; }

        /// <summary>Tiles from a window's pass to the place the machine is worked from (0 at the stand, or when there is no such machine).</summary>
        public int KitchenTiles(string role, int lane = 1) { KitchenPath p = PathOf(role, lane); return p == null || !p.Reachable ? 0 : p.Tiles; }

        /// <summary>Seconds one trip to this machine adds: 0.3 s for each tile past the first two (0 at the stand).</summary>
        public double KitchenExtra(string role, int lane = 1) { KitchenPath p = PathOf(role, lane); return p == null ? 0.0 : p.ExtraSeconds; }

        /// <summary>The route as a list of cell middles in metres, from the pass to the machine (for the looks). Empty at the stand.</summary>
        public List<Vec2> KitchenRoute(string role, int lane = 1) { List<Vec2> l = new List<Vec2>(); KitchenRouteInto(role, l, lane); return l; }

        /// <summary>As <see cref="KitchenRoute"/>, but fills a list the caller keeps (the looks ask every frame, so no new list each time).</summary>
        public void KitchenRouteInto(string role, List<Vec2> into, int lane = 1)
        {
            into.Clear();
            KitchenPath p = PathOf(role, lane);
            if (p == null) return;
            for (int i = 0; i < p.Cells.Count; i++) into.Add(KitchenMap.Middle(p.Cells[i]));
        }

        /// <summary>What a trip adds right now for the grill, the fryer and the drinks station of a window.</summary>
        internal WalkExtras KitchenWalk(int lane = 1)
        {
            WalkExtras w = new WalkExtras { Grill = KitchenExtra(FurnitureDef.MachineGrill, lane), Fryer = KitchenExtra(FurnitureDef.MachineFryer, lane), Drinks = KitchenExtra(FurnitureDef.MachineDrinks, lane) };
            for (int i = 0; i < Catalog.BigMachines.Length; i++) w.Big[Catalog.BigMachines[i].Machine] = KitchenExtra(Catalog.BigMachines[i].Machine, lane);
            w.CookPenalty = FoodCourtPenalty;   // step 3.7
            return w;
        }

        /// <summary>One trip to a machine and back: counted for the heat map and the day's totals.</summary>
        internal void KitchenTrip(string role, int lane = 1)
        {
            KitchenPath p = PathOf(role, lane);
            if (p == null || !p.Reachable) return;
            _kitchenToday.Record(p);
            Stats.TilesWalked += 2 * p.Tiles;
            Stats.WalkSeconds += p.ExtraSeconds;
        }

        /// <summary>The trips of the cook step of an order: the grill for a dog or burger cooked to order, the fryer for fries cooked to order. Food from the warmer needs none.</summary>
        internal void KitchenCookTrips(Order o, int lane = 1)
        {
            if (!AtRestaurant) return;
            if (o.Dog && !o.DogPre) KitchenTrip(FurnitureDef.MachineGrill, lane);
            if (o.Burger && !o.BurgerPre) KitchenTrip(FurnitureDef.MachineGrill, lane);
            if (o.Fries && !o.FriesPre) KitchenTrip(FurnitureDef.MachineFryer, lane);
            if ((o.Kids == Catalog.HotDog || o.Kids == Catalog.Burger) && !o.KidsPre) KitchenTrip(FurnitureDef.MachineGrill, lane);   // step 5B.3
            List<string> roles = o.DishMachines();   // step 3.7: one trip per machine used
            for (int i = 0; i < roles.Count; i++) KitchenTrip(roles[i], lane);
        }

        /// <summary>Which machine makes a menu food (fries: the fryer, everything else on the warmer: the grill).</summary>
        internal static string MachineOfFood(string itemId) { return itemId == Catalog.Fries ? FurnitureDef.MachineFryer : FurnitureDef.MachineGrill; }

        // ---------- reasons ----------

        /// <summary>"Staff could not get to the fryer." when the machines standing like this leave one cut off from the pass, or null.</summary>
        private string ReachReason(PlacedItem candidate)
        {
            string role = State.Furniture.UnreachableWith(candidate);
            return role == null ? null : "Staff could not get to the " + KitchenMap.RoleWord(role) + ".";
        }

        /// <summary>
        /// Tiles from the pass if this machine stood here (snapped to the grid, with this turn), for the live count while it is held. -1 when it cannot go
        /// there or staff could not reach a machine. <paramref name="lane"/> says which window's pass the count starts from (0 = the one this copy would serve).
        /// </summary>
        public int KitchenTilesIf(int uid, double x, double z, int rot, int lane = 0)
        {
            int l;
            return KitchenTilesFor(uid, null, x, z, rot, lane, out l);
        }

        private int KitchenTilesFor(int uid, FurnitureDef newDef, double x, double z, int rot, int lane, out int usedLane)
        {
            usedLane = 1;
            PlacedItem p = uid > 0 ? State.Furniture.ByUid(uid) : null;
            FurnitureDef def = p != null ? p.Def : newDef;
            if (def == null || !def.IsMachine || def.Fixed || !AtRestaurant) return -1;
            rot = ((rot % 4) + 4) % 4;
            Vec2 c = Area.Snap(def, rot, x, z);
            int candUid = uid > 0 ? uid : -1;
            PlacedItem cand = new PlacedItem { Uid = candUid, Id = def.Id, X = c.X, Z = c.Z, Rot = rot };
            if (State.Furniture.FitReason(Area, def, rot, c.X, c.Z, candUid) != null) return -1;
            List<PlacedItem> l = new List<PlacedItem>();
            for (int i = 0; i < State.Furniture.Items.Count; i++) if (State.Furniture.Items[i].Uid != candUid) l.Add(State.Furniture.Items[i]);
            l.Add(cand);
            KitchenLayout lay = KitchenMap.Compute(l, State.Furniture.Plan);
            if (lay.Unreachable != null) return -1;
            if (lane == 0)
            {
                KitchenPath a1 = lay.Assigned(def.Machine, 1);
                lane = lay.HasLane2 && (a1 == null || a1.Uid != candUid) ? 2 : 1;
            }
            usedLane = lane;
            KitchenPath path = lay.Of(candUid, lane);
            return path == null || !path.Reachable ? -1 : path.Tiles;
        }

        /// <summary>"Grill: 3 tiles (+0.3 s)" for the live count while a machine is held ("Grill 2 · window 2: 3 tiles (+0.3 s)" for the copy window 2 uses), or "" when the spot does not work.</summary>
        public string KitchenTilesText(int uid, double x, double z, int rot)
        {
            PlacedItem p = State.Furniture.ByUid(uid);
            return p == null ? "" : TilesTextFor(uid, p.Def, x, z, rot);
        }

        /// <summary>The same live count for a machine you are about to buy (no item yet).</summary>
        public string KitchenTilesTextNew(string furnitureId, double x, double z, int rot)
        {
            FurnitureDef d = Catalog.FurnitureItem(furnitureId);
            return d == null ? "" : TilesTextFor(-1, d, x, z, rot);
        }

        private string TilesTextFor(int uid, FurnitureDef d, double x, double z, int rot)
        {
            int lane;
            int t = KitchenTilesFor(uid, uid > 0 ? null : d, x, z, rot, 0, out lane);
            if (t < 0) return "";
            double extra = Balance.Kitchen.SecondsPerTile * Math.Max(0, t - Balance.Kitchen.FreeTiles);
            string name = d.Name;
            if (lane == 2 && d.Machine != FurnitureDef.MachineDrinks) name += " 2 · window 2";
            return name + ": " + t + (t == 1 ? " tile" : " tiles") + " (+" + extra.ToString("0.0", CultureInfo.InvariantCulture) + " s)";
        }

        // ---------- texts for the Shop and the day report ----------

        /// <summary>"4 min 10 s" or "45 s".</summary>
        public static string WalkTimeText(double seconds)
        {
            int s = (int)Math.Round(seconds);
            return s < 60 ? s + " s" : (s / 60) + " min " + (s % 60) + " s";
        }

        /// <summary>"Walking today: 1,240 tiles · +4 min 10 s" for the Layout table.</summary>
        public string KitchenSummaryText()
        {
            return "Walking today: " + _kitchenToday.TotalTiles.ToString("#,##0", CultureInfo.InvariantCulture) + " tiles · +" + WalkTimeText(_kitchenToday.TotalSeconds);
        }

        /// <summary>
        /// "Tip: move the drinks station closer to the counter to save 1.5 s per order." for the machine that costs the most, or "" when every
        /// machine is within two tiles.
        /// </summary>
        public string KitchenTip()
        {
            string best = null;
            double most = 0;
            for (int i = 0; i < KitchenRoles.Length; i++)
            {
                double e = KitchenExtra(KitchenRoles[i]);
                if (e > most + 1e-9) { most = e; best = KitchenRoles[i]; }
            }
            if (best == null) return "";
            return "Tip: move the " + KitchenMap.RoleWord(best) + " closer to the counter to save " + most.ToString("0.0", CultureInfo.InvariantCulture) + " s per order.";
        }

        /// <summary>"Kitchen: staff walked 1,240 tiles (+4 min)." for the day report, "" at the stand.</summary>
        internal static string KitchenReportLine(int tiles, double seconds)
        {
            string t = seconds < 90 ? Math.Round(seconds) + " s" : Math.Round(seconds / 60.0) + " min";
            return "Kitchen: staff walked " + tiles.ToString("#,##0", CultureInfo.InvariantCulture) + (tiles == 1 ? " tile" : " tiles") + " (+" + t + ").";
        }

        // ---------- refusals for machines ----------

        private string MachineSellReason(PlacedItem p)
        {
            return "The kitchen needs its " + KitchenMap.RoleWord(p.Def.Machine) + ".";
        }
    }
}
