using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// A small breadth-first search on a grid of cells with four neighbours and no diagonals, shared by the kitchen's walk grid (step 3.3) and the
    /// dining room's (step 3.4). The neighbour order is fixed (south, east, north, west) so the same layout always gives the same path.
    /// </summary>
    public static class GridSearch
    {
        public static readonly int[] Dx = { 0, 1, 0, -1 };
        public static readonly int[] Dz = { 1, 0, -1, 0 };

        /// <summary>
        /// Steps from (sx, sz) to every free cell (-1 = not reached), and for each reached cell the cell it came from as x * 1000 + z (-1 for the start).
        /// A start on a blocked cell or outside the grid reaches nothing.
        /// </summary>
        public static void Bfs(bool[,] blocked, int sx, int sz, out int[,] dist, out int[,] from)
        {
            int nx = blocked.GetLength(0), nz = blocked.GetLength(1);
            dist = new int[nx, nz];
            from = new int[nx, nz];
            for (int z = 0; z < nz; z++) for (int x = 0; x < nx; x++) { dist[x, z] = -1; from[x, z] = -1; }
            if (sx < 0 || sz < 0 || sx >= nx || sz >= nz || blocked[sx, sz]) return;
            Queue<KitchenCell> q = new Queue<KitchenCell>();
            dist[sx, sz] = 0;
            q.Enqueue(new KitchenCell(sx, sz));
            while (q.Count > 0)
            {
                KitchenCell c = q.Dequeue();
                for (int k = 0; k < 4; k++)
                {
                    int ax = c.X + Dx[k], az = c.Z + Dz[k];
                    if (ax < 0 || az < 0 || ax >= nx || az >= nz || blocked[ax, az] || dist[ax, az] >= 0) continue;
                    dist[ax, az] = dist[c.X, c.Z] + 1;
                    from[ax, az] = c.X * 1000 + c.Z;
                    q.Enqueue(new KitchenCell(ax, az));
                }
            }
        }

        /// <summary>The cells from the start of a search to (x, z), start first. Empty when (x, z) was not reached.</summary>
        public static List<KitchenCell> PathTo(int[,] dist, int[,] from, int x, int z)
        {
            List<KitchenCell> l = new List<KitchenCell>();
            if (x < 0 || z < 0 || x >= dist.GetLength(0) || z >= dist.GetLength(1) || dist[x, z] < 0) return l;
            int cx = x, cz = z;
            while (cx >= 0)
            {
                l.Insert(0, new KitchenCell(cx, cz));
                int f = from[cx, cz];
                if (f < 0) break;
                cx = f / 1000; cz = f % 1000;
            }
            return l;
        }
    }
}
