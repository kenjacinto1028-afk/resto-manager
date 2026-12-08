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
        public static readonly string[] KitchenRoles = { FurnitureDef.MachineGrill, FurnitureDef.MachineFryer, FurnitureDef.MachineDrinks };

        private KitchenLayout _kitchen = new KitchenLayout();
        private readonly KitchenStats _kitchenToday = new KitchenStats();

        /// <summary>Where staff walked today (not saved). Cleared each morning, kept through the night.</summary>
        public KitchenStats KitchenToday { get { return _kitchenToday; } }

        /// <summary>The routes are worked out again whenever the furniture changes.</summary>
        private void RefreshKitchen() { _kitchen = KitchenMap.Compute(State.Furniture.Items); }

        /// <summary>The fryer was bought or sold back: keep the kitchen's machines in step (a bought fryer appears at its default spot).</summary>
        internal void SyncMachines()
        {
            FurnitureState f = State.Furniture;
            if (!f.AtRestaurant) return;
            f.DropFryerMachine(State.Owned);
            f.EnsureMachines(State.Owned);
            FurnitureChanged();
        }

        // ---------- the numbers ----------

        /// <summary>The route of a machine (null at the stand or when there is no such machine).</summary>
        private KitchenPath PathOf(string role) { return AtRestaurant ? _kitchen.Get(role) : null; }

        /// <summary>Is this machine placed (and in a kitchen)?</summary>
        public bool KitchenHas(string role) { return PathOf(role) != null; }

        /// <summary>Tiles from the pass to the place the machine is worked from (0 at the stand, or when there is no such machine).</summary>
        public int KitchenTiles(string role) { KitchenPath p = PathOf(role); return p == null || !p.Reachable ? 0 : p.Tiles; }

        /// <summary>Seconds one trip to this machine adds: 0.3 s for each tile past the first two (0 at the stand).</summary>
        public double KitchenExtra(string role) { KitchenPath p = PathOf(role); return p == null ? 0.0 : p.ExtraSeconds; }

        /// <summary>The route as a list of cell middles in metres, from the pass to the machine (for the looks). Empty at the stand.</summary>
        public List<Vec2> KitchenRoute(string role) { List<Vec2> l = new List<Vec2>(); KitchenRouteInto(role, l); return l; }

        /// <summary>As <see cref="KitchenRoute"/>, but fills a list the caller keeps (the looks ask every frame, so no new list each time).</summary>
        public void KitchenRouteInto(string role, List<Vec2> into)
        {
            into.Clear();
            KitchenPath p = PathOf(role);
            if (p == null) return;
            for (int i = 0; i < p.Cells.Count; i++) into.Add(KitchenMap.Middle(p.Cells[i]));
        }

        /// <summary>What a trip adds right now for the grill, the fryer and the drinks station.</summary>
        internal WalkExtras KitchenWalk()
        {
            return new WalkExtras { Grill = KitchenExtra(FurnitureDef.MachineGrill), Fryer = KitchenExtra(FurnitureDef.MachineFryer), Drinks = KitchenExtra(FurnitureDef.MachineDrinks) };
        }

        /// <summary>One trip to a machine and back: counted for the heat map and the day's totals.</summary>
        internal void KitchenTrip(string role)
        {
            KitchenPath p = PathOf(role);
            if (p == null || !p.Reachable) return;
            _kitchenToday.Record(p);
            Stats.TilesWalked += 2 * p.Tiles;
            Stats.WalkSeconds += p.ExtraSeconds;
        }

        /// <summary>The trips of the cook step of an order: the grill for a dog or burger cooked to order, the fryer for fries cooked to order. Food from the warmer needs none.</summary>
        internal void KitchenCookTrips(Order o)
        {
            if (!AtRestaurant) return;
            if (o.Dog && !o.DogPre) KitchenTrip(FurnitureDef.MachineGrill);
            if (o.Burger && !o.BurgerPre) KitchenTrip(FurnitureDef.MachineGrill);
            if (o.Fries && !o.FriesPre) KitchenTrip(FurnitureDef.MachineFryer);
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
        /// there or staff could not reach a machine.
        /// </summary>
        public int KitchenTilesIf(int uid, double x, double z, int rot)
        {
            PlacedItem p = State.Furniture.ByUid(uid);
            if (p == null || !p.Def.IsMachine || !AtRestaurant) return -1;
            rot = ((rot % 4) + 4) % 4;
            Vec2 c = Area.Snap(p.Def, rot, x, z);
            PlacedItem cand = new PlacedItem { Uid = uid, Id = p.Id, X = c.X, Z = c.Z, Rot = rot };
            if (State.Furniture.FitReason(Area, p.Def, rot, c.X, c.Z, uid) != null) return -1;
            List<PlacedItem> l = new List<PlacedItem>();
            for (int i = 0; i < State.Furniture.Items.Count; i++) if (State.Furniture.Items[i].Uid != uid) l.Add(State.Furniture.Items[i]);
            l.Add(cand);
            KitchenLayout lay = KitchenMap.Compute(l);
            KitchenPath path = lay.Get(p.Def.Machine);
            return path == null || !path.Reachable ? -1 : path.Tiles;
        }

        /// <summary>"Grill: 3 tiles (+0.3 s)" for the live count while a machine is held, or "" when the spot does not work.</summary>
        public string KitchenTilesText(int uid, double x, double z, int rot)
        {
            PlacedItem p = State.Furniture.ByUid(uid);
            int t = KitchenTilesIf(uid, x, z, rot);
            if (p == null || t < 0) return "";
            double extra = Balance.Kitchen.SecondsPerTile * Math.Max(0, t - Balance.Kitchen.FreeTiles);
            return p.Def.Name + ": " + t + (t == 1 ? " tile" : " tiles") + " (+" + extra.ToString("0.0", CultureInfo.InvariantCulture) + " s)";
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
