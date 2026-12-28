using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>One cell of the kitchen's walk grid (from the west and the back of the largest lot, step 5.4).</summary>
    public struct KitchenCell
    {
        public int X, Z;
        public KitchenCell(int x, int z) { X = x; Z = z; }
    }

    /// <summary>
    /// How staff walk from the pass (where food is handed over) to one machine (step 3.3): the cell they stand on to work it, and the
    /// shortest path of whole tiles. <see cref="Tiles"/> counts steps; it is -1 when the machine cannot be reached.
    /// </summary>
    public sealed class KitchenPath
    {
        public string Role = "";                 // grill / fryer / drinks
        public int Uid;                          // the placed machine
        public int Lane = 1;                     // step 3.4: which window's pass the path starts from (1, or 2 with the second till)
        public int Tiles = -1;                   // steps from the pass to the work spot (0 = the work spot is the pass)
        public readonly List<KitchenCell> Cells = new List<KitchenCell>();   // pass first, work spot last (empty when unreachable)

        public bool Reachable { get { return Tiles >= 0; } }
        /// <summary>Extra seconds each trip to this machine adds: 0.3 s for every tile past the first two.</summary>
        public double ExtraSeconds { get { return Tiles < 0 ? 0.0 : Balance.Kitchen.SecondsPerTile * Math.Max(0, Tiles - Balance.Kitchen.FreeTiles); } }
    }

    /// <summary>The walking routes of every machine in one layout. Built by <see cref="KitchenMap.Compute"/>.</summary>
    public sealed class KitchenLayout
    {
        /// <summary>One path per placed machine, from window 1's pass (in the order the machines were placed).</summary>
        public readonly List<KitchenPath> Routes = new List<KitchenPath>();
        /// <summary>Step 3.4: the same machines from window 2's pass (empty without the second till).</summary>
        public readonly List<KitchenPath> Routes2 = new List<KitchenPath>();
        /// <summary>The first machine (role) that staff cannot get to, or null when all can.</summary>
        public string Unreachable;
        /// <summary>Step 3.4: the second till is placed, so window 2 has its own pass.</summary>
        public bool HasLane2 { get { return Routes2.Count > 0 || Till2; } }
        internal bool Till2;

        /// <summary>The route (from window 1's pass) of the first machine with this role, or null when there is none.</summary>
        public KitchenPath Get(string role)
        {
            for (int i = 0; i < Routes.Count; i++) if (Routes[i].Role == role) return Routes[i];
            return null;
        }

        /// <summary>Step 3.4: all routes of a window for this role (one per copy, in the order placed).</summary>
        public List<KitchenPath> Copies(string role, int lane)
        {
            List<KitchenPath> l = new List<KitchenPath>();
            List<KitchenPath> src = lane == 2 ? Routes2 : Routes;
            for (int i = 0; i < src.Count; i++) if (src[i].Role == role) l.Add(src[i]);
            return l;
        }

        /// <summary>Step 3.4: the route of one placed machine from a window's pass, or null.</summary>
        public KitchenPath Of(int uid, int lane)
        {
            List<KitchenPath> src = lane == 2 ? Routes2 : Routes;
            for (int i = 0; i < src.Count; i++) if (src[i].Uid == uid) return src[i];
            return null;
        }

        /// <summary>Step 3.4: the copy lane 1 uses (fewest tiles from pass 1, the one placed first on a tie) and the one lane 2 uses (the other copy, or the same one when there is only one).</summary>
        public KitchenPath Assigned(string role, int lane)
        {
            List<KitchenPath> c1 = Copies(role, 1);
            if (c1.Count == 0) return null;
            int best = 0;
            for (int i = 1; i < c1.Count; i++)
            {
                int a = c1[i].Reachable ? c1[i].Tiles : int.MaxValue, b = c1[best].Reachable ? c1[best].Tiles : int.MaxValue;
                if (a < b) best = i;
            }
            if (lane == 1) return c1[best];
            if (c1.Count == 1 || role == FurnitureDef.MachineDrinks) return Of(c1[best].Uid, 2);
            // lane 2 takes another copy; with three (step 5.4) the one nearest its own pass
            KitchenPath two = null;
            int near = int.MaxValue;
            for (int i = 0; i < c1.Count; i++)
            {
                if (i == best) continue;
                KitchenPath p = Of(c1[i].Uid, 2);
                int t = p != null && p.Reachable ? p.Tiles : int.MaxValue;
                if (two == null || t < near) { two = p; near = t; }
            }
            return two;
        }
    }

    /// <summary>
    /// The kitchen's walk grid (step 3.3): the kitchen floor plus the aisle in 0.5 m cells, four neighbours, no diagonals. A cell is blocked when a
    /// machine stands on it. Plain geometry, no state: give it the machines and it gives back the routes.
    /// </summary>
    public static class KitchenMap
    {
        // step 5.4: the grid is always the size of the largest lot; cells without floor are blocked
        public const double X0 = Balance.Lot.KitchenX0, Z0 = Balance.Lot.KitchenZ0;
        public const int CellsX = Balance.Lot.KitchenCellsX, CellsZ = Balance.Lot.KitchenCellsZ;
        private static readonly FloorPlan Shell = FloorPlan.Starter();   // a rented restaurant (never changed)

        public static int PassX { get { return (int)Math.Round((Balance.Kitchen.PassX0 - X0) / Balance.Build.CellSize); } }
        public static int PassZ { get { return (int)Math.Round((Balance.Kitchen.PassZ0 - Z0) / Balance.Build.CellSize); } }
        /// <summary>Step 3.4: window 2's pass (the aisle cell behind the second till).</summary>
        public static int Pass2X { get { return (int)Math.Round((Balance.Kitchen.Pass2X0 - X0) / Balance.Build.CellSize); } }
        public static int Pass2Z { get { return (int)Math.Round((Balance.Kitchen.Pass2Z0 - Z0) / Balance.Build.CellSize); } }

        /// <summary>The middle of a cell in metres.</summary>
        public static Vec2 Middle(int ix, int iz)
        {
            return new Vec2(X0 + (ix + 0.5) * Balance.Build.CellSize, Z0 + (iz + 0.5) * Balance.Build.CellSize);
        }

        public static Vec2 Middle(KitchenCell c) { return Middle(c.X, c.Z); }

        /// <summary>The route as a list of cell middles in metres (pass first, work spot last).</summary>
        public static List<Vec2> Points(KitchenPath r)
        {
            List<Vec2> l = new List<Vec2>();
            if (r != null) for (int i = 0; i < r.Cells.Count; i++) l.Add(Middle(r.Cells[i]));
            return l;
        }

        /// <summary>Which way a machine faces after <paramref name="rot"/> quarter turns: +z at turn 0, then like seat spots (x, z) becomes (-z, x).</summary>
        public static void Front(int rot, out int fx, out int fz)
        {
            fx = 0; fz = 1;
            for (int r = 0; r < (rot & 3); r++) { int t = fx; fx = -fz; fz = t; }
        }

        private static bool Inside(int ix, int iz) { return ix >= 0 && iz >= 0 && ix < CellsX && iz < CellsZ; }

        /// <summary>The cells a machine covers (as indexes on the walk grid; cells outside the grid are left out).</summary>
        public static void Footprint(PlacedItem p, out int x0, out int z0, out int x1, out int z1)
        {
            double a0, b0, a1, b1;
            p.Rect(out a0, out b0, out a1, out b1);
            double c = Balance.Build.CellSize;
            x0 = (int)Math.Round((a0 - X0) / c);
            z0 = (int)Math.Round((b0 - Z0) / c);
            x1 = (int)Math.Round((a1 - X0) / c) - 1;
            z1 = (int)Math.Round((b1 - Z0) / c) - 1;
        }

        /// <summary>The routes of all machines in this list of items (anything that is not a machine is ignored; the second till only opens window 2's pass).</summary>
        public static KitchenLayout Compute(IEnumerable<PlacedItem> items, FloorPlan plan = null)
        {
            KitchenLayout lay = new KitchenLayout();
            List<PlacedItem> machines = new List<PlacedItem>();
            bool[,] blocked = new bool[CellsX, CellsZ];
            FloorPlan floor = plan ?? Shell;
            for (int z = 0; z < CellsZ; z++) for (int x = 0; x < CellsX; x++) blocked[x, z] = !floor.Kitchen[x, z];
            bool till2 = false;
            foreach (PlacedItem p in items)
            {
                if (p.Def == null || p.Def.Kind != FurnitureDef.KindMachine) continue;
                if (p.Def.Fixed) { if (p.Def.Machine == FurnitureDef.MachineTill) till2 = true; continue; }   // step 3.4: the till stands on the counter, not on the walk grid (step 3.6: nor does the walk-in)
                machines.Add(p);
                int x0, z0, x1, z1;
                Footprint(p, out x0, out z0, out x1, out z1);
                for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) if (Inside(x, z)) blocked[x, z] = true;
            }
            lay.Till2 = till2;
            int lanes = till2 ? 2 : 1;
            for (int lane = 1; lane <= lanes; lane++)
            {
                int[,] dist, from;
                int px = lane == 1 ? PassX : Pass2X, pz = lane == 1 ? PassZ : Pass2Z;
                GridSearch.Bfs(blocked, px, pz, out dist, out from);
                for (int m = 0; m < machines.Count; m++)
                {
                    PlacedItem p = machines[m];
                    KitchenPath r = new KitchenPath { Role = p.Def.Machine, Uid = p.Uid, Lane = lane };
                    int x0, z0, x1, z1, fx, fz;
                    Footprint(p, out x0, out z0, out x1, out z1);
                    Front(p.Rot, out fx, out fz);
                    // the free cells right in front of the front edge; the nearest one to the pass is where the person stands
                    int bestX = -1, bestZ = -1, best = int.MaxValue;
                    for (int z = z0; z <= z1; z++)
                        for (int x = x0; x <= x1; x++)
                        {
                            bool edge = (fz == 1 && z == z1) || (fz == -1 && z == z0) || (fx == 1 && x == x1) || (fx == -1 && x == x0);
                            if (!edge) continue;
                            int sx = x + fx, sz = z + fz;
                            if (!Inside(sx, sz) || blocked[sx, sz] || dist[sx, sz] < 0) continue;
                            if (dist[sx, sz] < best) { best = dist[sx, sz]; bestX = sx; bestZ = sz; }
                        }
                    if (bestX >= 0)
                    {
                        r.Tiles = best;
                        int cx = bestX, cz = bestZ;
                        while (cx >= 0)
                        {
                            r.Cells.Insert(0, new KitchenCell(cx, cz));
                            int f = from[cx, cz];
                            if (f < 0) break;
                            cx = f / 1000; cz = f % 1000;
                        }
                    }
                    else if (lay.Unreachable == null) lay.Unreachable = r.Role;
                    if (lane == 1) lay.Routes.Add(r); else lay.Routes2.Add(r);
                }
            }
            return lay;
        }

        /// <summary>"grill", "fryer" or "drinks station": the name used in the refusal text.</summary>
        public static string RoleWord(string role)
        {
            FurnitureDef d = Catalog.MachineFor(role);
            if (role == FurnitureDef.MachineKoreanGrill) return d.Name;   // menu pack 4: keeps its capital
            return d == null ? role : d.Name.ToLowerInvariant();
        }
    }
}
