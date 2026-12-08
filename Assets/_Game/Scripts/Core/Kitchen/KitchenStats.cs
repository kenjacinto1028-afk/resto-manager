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

        public int TotalTiles { get { int n = 0; foreach (KeyValuePair<string, int> kv in Tiles) n += kv.Value; return n; } }
        public double TotalSeconds { get { double n = 0; foreach (KeyValuePair<string, double> kv in Seconds) n += kv.Value; return n; } }
        public int TripsOf(string role) { int n; Trips.TryGetValue(role, out n); return n; }
        public int TilesOf(string role) { int n; Tiles.TryGetValue(role, out n); return n; }
        public double SecondsOf(string role) { double n; Seconds.TryGetValue(role, out n); return n; }

        public int MaxHeat
        {
            get
            {
                int m = 0;
                for (int z = 0; z < Balance.Kitchen.CellsZ; z++) for (int x = 0; x < Balance.Kitchen.CellsX; x++) m = Math.Max(m, Heat[x, z]);
                return m;
            }
        }

        public void Clear()
        {
            for (int z = 0; z < Balance.Kitchen.CellsZ; z++) for (int x = 0; x < Balance.Kitchen.CellsX; x++) Heat[x, z] = 0;
            Trips.Clear(); Tiles.Clear(); Seconds.Clear();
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
        }
    }

    /// <summary>The extra seconds one trip adds, per machine, for the order being made (all 0 at the stand).</summary>
    public sealed class WalkExtras
    {
        public double Grill, Fryer, Drinks;
    }
}
