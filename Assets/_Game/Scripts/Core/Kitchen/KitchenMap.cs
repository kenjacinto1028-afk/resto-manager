using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>One cell of the kitchen's walk grid (ix 0-14 from the west, iz 0-15 from the back wall).</summary>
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
        public int Tiles = -1;                   // steps from the pass to the work spot (0 = the work spot is the pass)
        public readonly List<KitchenCell> Cells = new List<KitchenCell>();   // pass first, work spot last (empty when unreachable)

        public bool Reachable { get { return Tiles >= 0; } }
        /// <summary>Extra seconds each trip to this machine adds: 0.3 s for every tile past the first two.</summary>
        public double ExtraSeconds { get { return Tiles < 0 ? 0.0 : Balance.Kitchen.SecondsPerTile * Math.Max(0, Tiles - Balance.Kitchen.FreeTiles); } }
    }

    /// <summary>The walking routes of every machine in one layout. Built by <see cref="KitchenMap.Compute"/>.</summary>
    public sealed class KitchenLayout
    {
        public readonly List<KitchenPath> Routes = new List<KitchenPath>();
        /// <summary>The first machine (role) that staff cannot get to, or null when all can.</summary>
        public string Unreachable;

        /// <summary>The route of the first machine with this role, or null when there is none.</summary>
        public KitchenPath Get(string role)
        {
            for (int i = 0; i < Routes.Count; i++) if (Routes[i].Role == role) return Routes[i];
            return null;
        }
    }

    /// <summary>
    /// The kitchen's walk grid (step 3.3): the kitchen floor plus the aisle in 0.5 m cells, four neighbours, no diagonals. A cell is blocked when a
    /// machine stands on it. Plain geometry, no state: give it the machines and it gives back the routes.
    /// </summary>
    public static class KitchenMap
    {
        public static int PassX { get { return (int)Math.Round((Balance.Kitchen.PassX0 - Balance.Kitchen.X0) / Balance.Build.CellSize); } }
        public static int PassZ { get { return (int)Math.Round((Balance.Kitchen.PassZ0 - Balance.Kitchen.Z0) / Balance.Build.CellSize); } }

        /// <summary>The middle of a cell in metres.</summary>
        public static Vec2 Middle(int ix, int iz)
        {
            return new Vec2(Balance.Kitchen.X0 + (ix + 0.5) * Balance.Build.CellSize, Balance.Kitchen.Z0 + (iz + 0.5) * Balance.Build.CellSize);
        }

        public static Vec2 Middle(KitchenCell c) { return Middle(c.X, c.Z); }

        /// <summary>The route as a list of cell middles in metres (pass first, work spot last).</summary>
        public static List<Vec2> Points(KitchenPath r)
        {
            List<Vec2> l = new List<Vec2>();
            if (r != null) for (int i = 0; i < r.Cells.Count; i++) l.Add(Middle(r.Cells[i]));
            return l;
        }

        private static readonly int[] Dx = { 0, 1, 0, -1 };
        private static readonly int[] Dz = { 1, 0, -1, 0 };

        /// <summary>Which way a machine faces after <paramref name="rot"/> quarter turns: +z at turn 0, then like seat spots (x, z) becomes (-z, x).</summary>
        public static void Front(int rot, out int fx, out int fz)
        {
            fx = 0; fz = 1;
            for (int r = 0; r < (rot & 3); r++) { int t = fx; fx = -fz; fz = t; }
        }

        private static bool Inside(int ix, int iz) { return ix >= 0 && iz >= 0 && ix < Balance.Kitchen.CellsX && iz < Balance.Kitchen.CellsZ; }

        /// <summary>The cells a machine covers (as indexes on the walk grid; cells outside the grid are left out).</summary>
        public static void Footprint(PlacedItem p, out int x0, out int z0, out int x1, out int z1)
        {
            double a0, b0, a1, b1;
            p.Rect(out a0, out b0, out a1, out b1);
            double c = Balance.Build.CellSize;
            x0 = (int)Math.Round((a0 - Balance.Kitchen.X0) / c);
            z0 = (int)Math.Round((b0 - Balance.Kitchen.Z0) / c);
            x1 = (int)Math.Round((a1 - Balance.Kitchen.X0) / c) - 1;
            z1 = (int)Math.Round((b1 - Balance.Kitchen.Z0) / c) - 1;
        }

        /// <summary>The routes of all machines in this list of items (anything that is not a machine is ignored).</summary>
        public static KitchenLayout Compute(IEnumerable<PlacedItem> items)
        {
            KitchenLayout lay = new KitchenLayout();
            List<PlacedItem> machines = new List<PlacedItem>();
            bool[,] blocked = new bool[Balance.Kitchen.CellsX, Balance.Kitchen.CellsZ];
            foreach (PlacedItem p in items)
            {
                if (p.Def == null || p.Def.Kind != FurnitureDef.KindMachine) continue;
                machines.Add(p);
                int x0, z0, x1, z1;
                Footprint(p, out x0, out z0, out x1, out z1);
                for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) if (Inside(x, z)) blocked[x, z] = true;
            }
            // breadth-first from the pass; the neighbour order is fixed so the same layout always gives the same path
            int[,] dist = new int[Balance.Kitchen.CellsX, Balance.Kitchen.CellsZ];
            int[,] from = new int[Balance.Kitchen.CellsX, Balance.Kitchen.CellsZ];
            for (int z = 0; z < Balance.Kitchen.CellsZ; z++) for (int x = 0; x < Balance.Kitchen.CellsX; x++) { dist[x, z] = -1; from[x, z] = -1; }
            int px = PassX, pz = PassZ;
            if (Inside(px, pz) && !blocked[px, pz])
            {
                Queue<KitchenCell> q = new Queue<KitchenCell>();
                dist[px, pz] = 0;
                q.Enqueue(new KitchenCell(px, pz));
                while (q.Count > 0)
                {
                    KitchenCell c = q.Dequeue();
                    for (int k = 0; k < 4; k++)
                    {
                        int nx = c.X + Dx[k], nz = c.Z + Dz[k];
                        if (!Inside(nx, nz) || blocked[nx, nz] || dist[nx, nz] >= 0) continue;
                        dist[nx, nz] = dist[c.X, c.Z] + 1;
                        from[nx, nz] = c.X * 1000 + c.Z;
                        q.Enqueue(new KitchenCell(nx, nz));
                    }
                }
            }
            for (int m = 0; m < machines.Count; m++)
            {
                PlacedItem p = machines[m];
                KitchenPath r = new KitchenPath { Role = p.Def.Machine, Uid = p.Uid };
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
                lay.Routes.Add(r);
            }
            return lay;
        }

        /// <summary>"grill", "fryer" or "drinks station": the name used in the refusal text.</summary>
        public static string RoleWord(string role)
        {
            FurnitureDef d = Catalog.MachineFor(role);
            return d == null ? role : d.Name.ToLowerInvariant();
        }
    }
}
