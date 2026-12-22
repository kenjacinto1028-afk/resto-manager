using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// Where staff walked today (step 3.3, not saved). Per cell of the walk grid: how many times a person stepped on it. Per machine: trips and tiles
    /// walked. Each trip counts the path twice (there and back), so the cells add up to the tiles walked. Cleared each morning and kept through the night,
    /// so the Shop at midnight still shows the day that just ended.
    /// </summary>
    public sealed class KitchenStats
    {
        public readonly int[,] Heat = new int[Balance.Kitchen.CellsX, Balance.Kitchen.CellsZ];
        public readonly Dictionary<string, int> Trips = new Dictionary<string, int>();
        public readonly Dictionary<string, int> Tiles = new Dictionary<string, int>();
        public readonly Dictionary<string, double> Seconds = new Dictionary<string, double>();   // extra seconds those trips added
        // step 3.4: the same numbers per placed machine (a kitchen can hold two grills), and the dining room's heat (waiter trips)
        public readonly Dictionary<int, int> TripsByUid = new Dictionary<int, int>();
        public readonly Dictionary<int, int> TilesByUid = new Dictionary<int, int>();
        public readonly Dictionary<int, double> SecondsByUid = new Dictionary<int, double>();
        public readonly int[,] DiningHeat = new int[DiningMap.CellsX, DiningMap.CellsZ];
        public int WaiterTrips;       // waiter walks counted today
        public int WaiterTiles;       // tiles they covered

        public int TotalTiles { get { int n = 0; foreach (KeyValuePair<string, int> kv in Tiles) n += kv.Value; return n; } }
        public double TotalSeconds { get { double n = 0; foreach (KeyValuePair<string, double> kv in Seconds) n += kv.Value; return n; } }
        public int TripsOf(string role) { int n; Trips.TryGetValue(role, out n); return n; }
        public int TripsOfUid(int uid) { int n; TripsByUid.TryGetValue(uid, out n); return n; }
        public int TilesOfUid(int uid) { int n; TilesByUid.TryGetValue(uid, out n); return n; }
        public double SecondsOfUid(int uid) { double n; SecondsByUid.TryGetValue(uid, out n); return n; }
        public int TilesOf(string role) { int n; Tiles.TryGetValue(role, out n); return n; }
        public double SecondsOf(string role) { double n; Seconds.TryGetValue(role, out n); return n; }

        public int MaxHeat
        {
            get
            {
                int m = 0;
                for (int z = 0; z < Balance.Kitchen.CellsZ; z++) for (int x = 0; x < Balance.Kitchen.CellsX; x++) m = Math.Max(m, Heat[x, z]);
                for (int z = 0; z < DiningMap.CellsZ; z++) for (int x = 0; x < DiningMap.CellsX; x++) m = Math.Max(m, DiningHeat[x, z]);   // step 3.4: waiters count too
                return m;
            }
        }

        public void Clear()
        {
            for (int z = 0; z < Balance.Kitchen.CellsZ; z++) for (int x = 0; x < Balance.Kitchen.CellsX; x++) Heat[x, z] = 0;
            Trips.Clear(); Tiles.Clear(); Seconds.Clear();
            TripsByUid.Clear(); TilesByUid.Clear(); SecondsByUid.Clear();
            for (int z = 0; z < DiningMap.CellsZ; z++) for (int x = 0; x < DiningMap.CellsX; x++) DiningHeat[x, z] = 0;
            WaiterTrips = 0; WaiterTiles = 0;
        }

        /// <summary>Step 3.4: a waiter walked these dining room cells (every cell stepped on counts once; the path is counted there and back by the caller).</summary>
        public void RecordWalk(IList<KitchenCell> cells)
        {
            if (cells == null || cells.Count == 0) return;
            for (int i = 0; i < cells.Count; i++)
                if (cells[i].X >= 0 && cells[i].Z >= 0 && cells[i].X < DiningMap.CellsX && cells[i].Z < DiningMap.CellsZ) DiningHeat[cells[i].X, cells[i].Z]++;
            WaiterTrips++;
            WaiterTiles += cells.Count;
        }

        /// <summary>One trip from the pass to the machine and back: every cell stepped on counts, the work spot and the pass once, the cells between twice.</summary>
        public void Record(KitchenPath r)
        {
            if (r == null || !r.Reachable) return;
            int n = r.Cells.Count;
            for (int i = 1; i < n; i++) Heat[r.Cells[i].X, r.Cells[i].Z]++;                // there
            for (int i = n - 2; i >= 0; i--) Heat[r.Cells[i].X, r.Cells[i].Z]++;          // and back
            int t;
            Trips.TryGetValue(r.Role, out t); Trips[r.Role] = t + 1;
            Tiles.TryGetValue(r.Role, out t); Tiles[r.Role] = t + 2 * r.Tiles;
            double s;
            Seconds.TryGetValue(r.Role, out s); Seconds[r.Role] = s + r.ExtraSeconds;
            TripsByUid.TryGetValue(r.Uid, out t); TripsByUid[r.Uid] = t + 1;
            TilesByUid.TryGetValue(r.Uid, out t); TilesByUid[r.Uid] = t + 2 * r.Tiles;
            double su;
            SecondsByUid.TryGetValue(r.Uid, out su); SecondsByUid[r.Uid] = su + r.ExtraSeconds;
        }
    }

    /// <summary>The extra seconds one trip adds, per machine, for the order being made (all 0 at the stand).</summary>
    public sealed class WalkExtras
    {
        public double Grill, Fryer, Drinks;
        /// <summary>Step 3.7: the big machines, by role.</summary>
        public readonly Dictionary<string, double> Big = new Dictionary<string, double>();
        /// <summary>Step 3.7: the cook step is this many times longer (a muddled "Food Court" menu).</summary>
        public double CookPenalty = 1.0;

        /// <summary>The walk to the machine with this role (0 when there is none).</summary>
        public double Of(string role)
        {
            if (role == FurnitureDef.MachineGrill) return Grill;
            if (role == FurnitureDef.MachineFryer) return Fryer;
            if (role == FurnitureDef.MachineDrinks) return Drinks;
            double s;
            return role != null && Big.TryGetValue(role, out s) ? s : 0.0;
        }
    }
}
