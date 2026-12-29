using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// The dining room's walk grid at a restaurant (step 3.4): the dining floor in 0.5 m cells (a rented one: x 3.5 to 12.0, z -6.0 to 2.5) plus the door cell below its
    /// south wall. Four neighbours, no diagonals. A cell is blocked by the footprint of a table, booth, bench or decoration, except the cell next to a
    /// seat on its open side (the seat's approach cell). Everything a guest or waiter walks is a path on this grid (cell middles).
    /// </summary>
    public sealed class DiningLayout
    {
        public bool[,] Blocked;
        public int[,] Dist, From;                       // a search from the door cell
        public int[] ApproachX = new int[0], ApproachZ = new int[0];   // per seat (same order as the Simulation's seats): the cell guests step to, -1 = none
        public bool[,] Down, Across;                    // step 5.4b: walls between cells (null without walls), see GridSearch.Bfs
        public int BadSeats;                            // seats no guest can reach from the door
        public bool GatewayOk;                          // waiters can get from the door side to the cell next to the kitchen
        /// <summary>How bad the layout is (0 = every seat and the kitchen gateway can be reached). Used to refuse a change that makes it worse.</summary>
        public int Bad { get { return BadSeats + (GatewayOk ? 0 : 100); } }

        /// <summary>A search from a cell over this floor, walls and all.</summary>
        public void Search(int sx, int sz, out int[,] dist, out int[,] from) { GridSearch.Bfs(Blocked, Down, Across, sx, sz, out dist, out from); }

        public bool Reaches(int seat) { return seat >= 0 && seat < ApproachX.Length && ApproachX[seat] >= 0 && Dist[ApproachX[seat], ApproachZ[seat]] >= 0; }

        /// <summary>The cells from the door to a seat's approach cell (door first). Empty when the seat cannot be reached.</summary>
        public List<KitchenCell> DoorToSeat(int seat)
        {
            if (!Reaches(seat)) return new List<KitchenCell>();
            return GridSearch.PathTo(Dist, From, ApproachX[seat], ApproachZ[seat]);
        }

        /// <summary>The cells from a seat's approach cell to the door (the way out).</summary>
        public List<KitchenCell> SeatToDoor(int seat)
        {
            List<KitchenCell> l = DoorToSeat(seat);
            l.Reverse();
            return l;
        }
    }

    /// <summary>Geometry of the dining room's walk grid (see <see cref="DiningLayout"/>). Plain functions, no state.</summary>
    public static class DiningMap
    {
        // step 5.4: the grid is always the size of the largest lot; cells without floor are blocked
        public const double X0 = Balance.Lot.DiningX0, Z0 = Balance.Lot.DiningZ0;
        public const int CellsX = Balance.Lot.DiningCellsX, CellsZ = Balance.Lot.DiningCellsZ;   // the floor plus the door row
        public const int DoorIx = 1, DoorIz = CellsZ - 1;   // the door cell: x 4.0 to 4.5, z 2.5 to 3.0 (its middle is Balance.Restaurant.DoorX / DoorZ)
        public const int GateIx = 0, GateIz = (int)((Balance.Kitchen.PassZ0 - Z0) / Balance.Build.CellSize);   // the dining cell by the kitchen opening: x 3.5 to 4.0, z 1.5 to 2.0 (the aisle row)
        private static readonly FloorPlan Shell = FloorPlan.Starter();   // a rented restaurant (never changed)

        public static Vec2 Middle(int ix, int iz)
        {
            return new Vec2(X0 + (ix + 0.5) * Balance.Build.CellSize, Z0 + (iz + 0.5) * Balance.Build.CellSize);
        }

        public static Vec2 Middle(KitchenCell c) { return Middle(c.X, c.Z); }

        /// <summary>The cell a point is in (may be outside the grid).</summary>
        public static KitchenCell CellAt(double x, double z)
        {
            return new KitchenCell((int)Math.Floor((x - X0) / Balance.Build.CellSize), (int)Math.Floor((z - Z0) / Balance.Build.CellSize));
        }

        public static bool Inside(int ix, int iz) { return ix >= 0 && iz >= 0 && ix < CellsX && iz < CellsZ; }

        public static List<Vec2> Points(IList<KitchenCell> cells)
        {
            List<Vec2> l = new List<Vec2>();
            for (int i = 0; i < cells.Count; i++) l.Add(Middle(cells[i]));
            return l;
        }

        /// <summary>The way along the aisle from a point behind the counter to the gateway cell: cell middles going east, then the gap in the partition.</summary>
        public static void AisleToGate(double fromX, List<Vec2> into)
        {
            double z = Balance.Kitchen.PassZ0 + Balance.Build.CellSize / 2.0;   // the aisle row
            int ix = (int)Math.Floor((fromX - KitchenMap.X0) / Balance.Build.CellSize);
            int west = (int)Math.Round((Balance.Kitchen.X0 - KitchenMap.X0) / Balance.Build.CellSize);   // step 5.4: never west of the starter's aisle
            for (int x = Math.Max(west, ix); x < KitchenMap.CellsX; x++)
                into.Add(new Vec2(KitchenMap.X0 + (x + 0.5) * Balance.Build.CellSize, z));
            into.Add(new Vec2(Balance.Kitchen.X1 + Balance.Build.CellSize / 2.0, z));   // the gap between the kitchen and the dining room
        }

        /// <summary>Compute the grid for the placed items. Seats are numbered in item order like the Simulation's seats.</summary>
        public static DiningLayout Compute(IList<PlacedItem> items, FloorPlan plan = null)
        {
            DiningLayout lay = new DiningLayout();
            bool[,] blocked = new bool[CellsX, CellsZ];
            double c = Balance.Build.CellSize;
            FloorPlan floor = plan ?? Shell;
            for (int z = 0; z < FloorPlan.DiningD; z++) for (int x = 0; x < CellsX; x++) blocked[x, z] = !floor.Dining[x, z];
            for (int i = 0; i < items.Count; i++)
            {
                PlacedItem p = items[i];
                if (p.Def == null || p.Def.IsMachine) continue;
                double a0, b0, a1, b1;
                p.Rect(out a0, out b0, out a1, out b1);
                int x0 = (int)Math.Round((a0 - X0) / c), z0 = (int)Math.Round((b0 - Z0) / c);
                int x1 = (int)Math.Round((a1 - X0) / c) - 1, z1 = (int)Math.Round((b1 - Z0) / c) - 1;
                for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) if (Inside(x, z)) blocked[x, z] = true;
            }
            for (int x = 0; x < CellsX; x++) if (x != DoorIx) blocked[x, DoorIz] = true;   // the south wall: only the door cell is open
            lay.Blocked = blocked;
            floor.WalkEdges(out lay.Down, out lay.Across);   // step 5.4b
            lay.Search(DoorIx, DoorIz, out lay.Dist, out lay.From);
            List<int> ax = new List<int>(), az = new List<int>();
            int bad = 0;
            for (int i = 0; i < items.Count; i++)
            {
                PlacedItem p = items[i];
                if (p.Def == null) continue;
                for (int k = 0; k < p.Def.Seats; k++)
                {
                    int cx, cz;
                    Approach(p, k, lay, out cx, out cz);
                    ax.Add(cx); az.Add(cz);
                    if (cx < 0 || lay.Dist[cx, cz] < 0) bad++;
                }
            }
            lay.ApproachX = ax.ToArray(); lay.ApproachZ = az.ToArray();
            lay.BadSeats = bad;
            lay.GatewayOk = lay.Dist[GateIx, GateIz] >= 0;
            return lay;
        }

        /// <summary>Step 5.4b: does the straight line between two points cross a blocked edge?</summary>
        private static bool BehindWall(DiningLayout lay, double ax, double az, double bx, double bz)
        {
            double c = Balance.Build.CellSize;
            double u0 = (ax - X0) / c, v0 = (az - Z0) / c, u1 = (bx - X0) / c, v1 = (bz - Z0) / c;
            return Crosses(lay.Down, false, u0, v0, u1, v1) || Crosses(lay.Across, true, v0, u0, v1, u1);
        }

        // the grid lines of one direction between u0 and u1, and the edge on each where the line passes (both at a corner)
        private static bool Crosses(bool[,] edges, bool swapped, double u0, double v0, double u1, double v1)
        {
            for (int k = (int)Math.Floor(Math.Min(u0, u1)) + 1; k < Math.Max(u0, u1); k++)
            {
                double v = v0 + (k - u0) / (u1 - u0) * (v1 - v0);
                for (int i = (int)Math.Floor(v - 1e-6); i <= (int)Math.Floor(v + 1e-6); i++)
                {
                    int x = swapped ? i : k, z = swapped ? k : i;
                    if (x >= 0 && z >= 0 && x < edges.GetLength(0) && z < edges.GetLength(1) && edges[x, z]) return true;
                }
            }
            return false;
        }

        /// <summary>The free cell a guest steps to before sitting: the one nearest to a point a little in front of the seat, on its open side (within 0.8 m of that point). -1 when the open side is closed.</summary>
        private static void Approach(PlacedItem p, int k, DiningLayout lay, out int cx, out int cz)
        {
            bool[,] blocked = lay.Blocked;
            Vec2 s = p.SeatPos(k);
            double px, pz;
            if (p.Def.Kind == FurnitureDef.KindSeating)
            {
                px = 0; pz = 1;   // a bench is sat on facing its local +z
                for (int r = 0; r < (p.Rot & 3); r++) { double t = px; px = -pz; pz = t; }
            }
            else
            {
                px = s.X - p.X; pz = s.Z - p.Z;
                double len = Math.Sqrt(px * px + pz * pz);
                if (len < 1e-9) { px = 0; pz = 1; } else { px /= len; pz /= len; }
            }
            double tx = s.X + px * 0.6, tz = s.Z + pz * 0.6;
            cx = -1; cz = -1;
            double best = double.MaxValue;
            for (int z = 0; z < CellsZ; z++)
                for (int x = 0; x < CellsX; x++)
                {
                    if (blocked[x, z]) continue;
                    Vec2 m = Middle(x, z);
                    double d = (m.X - tx) * (m.X - tx) + (m.Z - tz) * (m.Z - tz);
                    if (d > 0.8 * 0.8) continue;   // only the cells on the seat's open side count
                    if (d >= best - 1e-9) continue;
                    if (lay.Down != null && BehindWall(lay, s.X + (p.X - s.X) * 1e-3, s.Z + (p.Z - s.Z) * 1e-3, m.X, m.Z)) continue;   // step 5.4b: the seat's side of the wall
                    best = d; cx = x; cz = z;
                }
        }
    }
}
