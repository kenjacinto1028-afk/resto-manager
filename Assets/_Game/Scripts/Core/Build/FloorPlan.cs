using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    // Step 5.4a your own building (spec docs/specs/5.4-own-building.md): the floor of a building you own, its outline and the walls.
    // Both walk grids are always the size of the largest lot; a cell without floor is blocked (D1). Plain data, no state of the game.

    /// <summary>Step 5.4: the three floor tools.</summary>
    public enum FloorTool { Kitchen, Dining, Remove }

    /// <summary>Step 5.4: what a piece of floor is (the last three are added by the outline: the gap column, the counter strip and the door row).</summary>
    public enum FloorPart { Kitchen, Dining, Gap, Counter, Door }

    /// <summary>Step 5.4: which side of the floor a wall run is on (the outside is that way): Back is -z, Front is +z (the street).</summary>
    public enum WallSide { Back, Front, West, East }

    /// <summary>Step 5.4: a rectangle of floor in metres.</summary>
    public struct FloorRect
    {
        public double X0, Z0, X1, Z1;
        public FloorPart Part;
        /// <summary>Step 5.4b: the dining room this floor belongs to (the door row: the room behind it), -1 elsewhere.</summary>
        public int Room;
    }

    /// <summary>Step 5.4: a straight piece of outside wall in metres (X0 = X1 for West and East, Z0 = Z1 for Back and Front).</summary>
    public struct WallRun
    {
        public double X0, Z0, X1, Z1;
        public WallSide Side;
        /// <summary>On the street front (z 3.0): sill, posts and the door gap (x <see cref="Balance.Lot.DoorGapX0"/> to X1) go here.</summary>
        public bool Street;
    }

    /// <summary>Step 5.4: one cell a floor tool looks at (the middle in metres). <see cref="Why"/> is null when it can change.</summary>
    public struct FloorCell
    {
        public double X, Z;
        public bool Kitchen;        // which side's floor
        public string Why;
        public double Refund;       // what removing it gives back
    }

    /// <summary>Step 5.4: what one drag of a floor tool would do. <see cref="Reason"/> null = it can be built.</summary>
    public sealed class FloorPreview
    {
        public FloorTool Tool;
        /// <summary>The dragged rectangle snapped to whole cells, in metres.</summary>
        public double X0, Z0, X1, Z1;
        /// <summary>Cells that change (green).</summary>
        public readonly List<FloorCell> Cells = new List<FloorCell>();
        /// <summary>Cells that are refused (red); when there is any, nothing is built.</summary>
        public readonly List<FloorCell> Refused = new List<FloorCell>();
        /// <summary>What it costs (negative = money back).</summary>
        public double Cost;
        public string Reason;
        /// <summary>Step 5.4b: wall pieces that go because of this change (their half price is in <see cref="Cost"/>).</summary>
        public int Dropped;
        public int Count { get { return Cells.Count; } }
        /// <summary>"24 cells, $360" (or "24 cells, $180 back", "24 cells, free").</summary>
        public string PriceText
        {
            get
            {
                string n = Count + (Count == 1 ? " cell, " : " cells, ");
                return n + (Cost > 0 ? Simulation.Dollars(Cost) : Cost < 0 ? Simulation.Dollars(-Cost) + " back" : "free")
                    + (Dropped > 0 ? " (" + Dropped + (Dropped == 1 ? " wall piece goes)" : " wall pieces go)") : "");
            }
        }
    }

    /// <summary>
    /// Step 5.4: the floor of an own building: two grids of 0.5 m cells, the kitchen side (west) and the dining side (east), each the size of
    /// the largest lot. The front (counter, aisle, door, gateway) never moves.
    /// </summary>
    public sealed partial class FloorPlan
    {
        public const string OutsideText = "Outside your lot.";
        public const string SideText = "The kitchen goes on the left, the dining room on the right.";
        public const string FixedText = "This part has to stay.";
        public const string StandingText = "Something is standing there.";
        public const string ConnectText = "Every floor has to connect.";
        public const string GuestText = "Guests could not get to a table.";

        public const int KitchenW = Balance.Lot.KitchenCellsX, KitchenD = Balance.Lot.KitchenCellsZ;
        public const int DiningW = Balance.Lot.DiningCellsX, DiningD = Balance.Lot.DiningCellsZ - 1;   // the door row is not floor you paint
        private const double C = Balance.Build.CellSize;

        /// <summary>[ix, iz] like the walk grids.</summary>
        public readonly bool[,] Kitchen = new bool[KitchenW, KitchenD];
        public readonly bool[,] Dining = new bool[DiningW, DiningD];

        // the starter building (the rented shell) and the cells that have to stay, in cell numbers
        private const int StarterKitchenX = (int)((Balance.Kitchen.X0 - Balance.Lot.KitchenX0) / C);
        private const int StarterZ = (int)((Balance.Kitchen.Z0 - Balance.Lot.KitchenZ0) / C);
        private const int StarterDiningW = (int)(Balance.City.RoomWidth / C);
        private const int AisleRow = (int)((Balance.Kitchen.PassZ0 - Balance.Lot.KitchenZ0) / C);

        public static bool KitchenStarter(int ix, int iz) { return ix >= StarterKitchenX && iz >= StarterZ; }
        public static bool DiningStarter(int ix, int iz) { return ix < StarterDiningW && iz >= StarterZ; }
        /// <summary>The aisle row and the row in front of it, from the starter's west edge.</summary>
        public static bool KitchenFixed(int ix, int iz) { return ix >= StarterKitchenX && iz >= AisleRow - 1; }
        /// <summary>The 4 x 2 cells inside the door (the gateway cell is one of them).</summary>
        public static bool DiningFixed(int ix, int iz) { return ix < Balance.Lot.DoorCellsX && iz >= AisleRow; }

        public bool HasKitchen(int ix, int iz) { return ix >= 0 && iz >= 0 && ix < KitchenW && iz < KitchenD && Kitchen[ix, iz]; }
        public bool HasDining(int ix, int iz) { return ix >= 0 && iz >= 0 && ix < DiningW && iz < DiningD && Dining[ix, iz]; }

        /// <summary>The same floor as a rented restaurant. A new copy each time.</summary>
        public static FloorPlan Starter()
        {
            FloorPlan p = new FloorPlan();
            for (int z = 0; z < KitchenD; z++) for (int x = 0; x < KitchenW; x++) p.Kitchen[x, z] = KitchenStarter(x, z);
            for (int z = 0; z < DiningD; z++) for (int x = 0; x < DiningW; x++) p.Dining[x, z] = DiningStarter(x, z);
            return p;
        }

        public FloorPlan Copy()
        {
            FloorPlan p = new FloorPlan();
            Array.Copy(Kitchen, p.Kitchen, Kitchen.Length);
            Array.Copy(Dining, p.Dining, Dining.Length);
            Array.Copy(Down, p.Down, Down.Length);   // step 5.4b: walls, looks and paint (not the room cache)
            Array.Copy(Across, p.Across, Across.Length);
            foreach (RoomLook l in Looks) p.Looks.Add(l.Copy());
            p.PaintId = PaintId;
            return p;
        }

        /// <summary>Is every cell under this footprint (metres) floor of that side?</summary>
        public bool Covers(bool kitchen, double x0, double z0, double x1, double z1)
        {
            double ox = kitchen ? Balance.Lot.KitchenX0 : Balance.Lot.DiningX0, oz = kitchen ? Balance.Lot.KitchenZ0 : Balance.Lot.DiningZ0;
            int a = (int)Math.Floor((x0 - ox) / C + 1e-6), b = (int)Math.Floor((z0 - oz) / C + 1e-6);
            int c = (int)Math.Ceiling((x1 - ox) / C - 1e-6) - 1, d = (int)Math.Ceiling((z1 - oz) / C - 1e-6) - 1;
            for (int z = b; z <= d; z++) for (int x = a; x <= c; x++) if (!(kitchen ? HasKitchen(x, z) : HasDining(x, z))) return false;
            return true;
        }

        /// <summary>What the floor outside the starter building cost. Starter cells are free both ways.</summary>
        public double PaidFloor()
        {
            double sum = 0;
            for (int z = 0; z < KitchenD; z++) for (int x = 0; x < KitchenW; x++) if (Kitchen[x, z] && !KitchenStarter(x, z)) sum += Balance.Lot.KitchenCellPrice;
            for (int z = 0; z < DiningD; z++) for (int x = 0; x < DiningW; x++) if (Dining[x, z] && !DiningStarter(x, z)) sum += Balance.Lot.DiningCellPrice;
            return sum;
        }

        // ---------- connected ----------

        private static bool[,] Loose(bool[,] floor, int sx, int sz)
        {
            int nx = floor.GetLength(0), nz = floor.GetLength(1);
            bool[,] blocked = new bool[nx, nz];
            for (int z = 0; z < nz; z++) for (int x = 0; x < nx; x++) blocked[x, z] = !floor[x, z];
            int[,] dist, from;
            GridSearch.Bfs(blocked, sx, sz, out dist, out from);
            bool[,] loose = new bool[nx, nz];
            for (int z = 0; z < nz; z++) for (int x = 0; x < nx; x++) loose[x, z] = floor[x, z] && dist[x, z] < 0;
            return loose;
        }

        /// <summary>Is every cell of both sides joined to the front, walls counted (step 5.4b)?</summary>
        public bool Connected() { return FloorJoined() && Open(); }

        /// <summary>The floor alone, walls not counted.</summary>
        internal bool FloorJoined()
        {
            foreach (bool b in Loose(Kitchen, StarterKitchenX, AisleRow)) if (b) return false;
            foreach (bool b in Loose(Dining, 0, AisleRow)) if (b) return false;
            return true;
        }

        /// <summary>Take away the floor that is not joined to the front (a hand-edited save).</summary>
        internal void DropLoose()
        {
            bool[,] k = Loose(Kitchen, StarterKitchenX, AisleRow), d = Loose(Dining, 0, AisleRow);
            for (int z = 0; z < KitchenD; z++) for (int x = 0; x < KitchenW; x++) if (k[x, z]) Kitchen[x, z] = false;
            for (int z = 0; z < DiningD; z++) for (int x = 0; x < DiningW; x++) if (d[x, z]) Dining[x, z] = false;
        }

        // ---------- the walk-in ----------

        /// <summary>The walk-in's middle: x -4.0 to -2.0, directly behind the rearmost floor cell of those four columns (D2).</summary>
        public Vec2 WalkInSpot
        {
            get
            {
                int from = (int)Math.Round((Balance.Storage.WalkInX - Balance.Lot.WalkInWidth / 2.0 - Balance.Lot.KitchenX0) / C);
                int cells = (int)Math.Round(Balance.Lot.WalkInWidth / C);
                int rear = AisleRow;
                for (int x = from; x < from + cells; x++) for (int z = 0; z < rear; z++) if (Kitchen[x, z]) { rear = z; break; }
                return new Vec2(Balance.Storage.WalkInX, Balance.Lot.KitchenZ0 + rear * C - Balance.Lot.WalkInDepth / 2.0);
            }
        }

        // ---------- the drag of a floor tool (cells only; furniture, paths and money are the Simulation's) ----------

        /// <summary>
        /// The cells a drag from (ax, az) to (bx, bz) would change, the ones it is refused on, and the floor after it (null when refused).
        /// Metres on the ground; every cell between the two points counts.
        /// </summary>
        public FloorPreview Paint(FloorTool tool, double ax, double az, double bx, double bz, out FloorPlan after)
        {
            FloorPreview r = new FloorPreview { Tool = tool };
            int c0 = Column(Math.Min(ax, bx)), c1 = Column(Math.Max(ax, bx)), r0 = Row(Math.Min(az, bz)), r1 = Row(Math.Max(az, bz));
            r.X0 = Balance.Lot.KitchenX0 + c0 * C; r.X1 = Balance.Lot.KitchenX0 + (c1 + 1) * C;
            r.Z0 = Balance.Lot.KitchenZ0 + r0 * C; r.Z1 = Balance.Lot.KitchenZ0 + (r1 + 1) * C;
            FloorPlan p = Copy();
            int diningFrom = (int)Math.Round((Balance.Lot.DiningX0 - Balance.Lot.KitchenX0) / C);
            int lotW = diningFrom + DiningW;
            for (int row = r0; row <= r1; row++)
                for (int col = c0; col <= c1; col++)
                {
                    bool kitchenSide = col < KitchenW, diningSide = col >= diningFrom && col < lotW;
                    bool inLot = col >= 0 && col < lotW && row >= 0 && row < (kitchenSide ? KitchenD : DiningD);
                    FloorCell cell = new FloorCell { X = Balance.Lot.KitchenX0 + (col + 0.5) * C, Z = Balance.Lot.KitchenZ0 + (row + 0.5) * C, Kitchen = col < diningFrom };
                    int d = col - diningFrom;
                    if (tool == FloorTool.Remove)
                    {
                        if (!inLot || !(kitchenSide ? p.HasKitchen(col, row) : diningSide && p.HasDining(d, row))) continue;
                        if (kitchenSide ? KitchenFixed(col, row) : DiningFixed(d, row)) { cell.Why = FixedText; r.Refused.Add(cell); continue; }
                        if (kitchenSide) { p.Kitchen[col, row] = false; if (!KitchenStarter(col, row)) cell.Refund = Balance.Lot.KitchenCellPrice * Balance.Lot.FloorBack; }
                        else { p.Dining[d, row] = false; if (!DiningStarter(d, row)) cell.Refund = Balance.Lot.DiningCellPrice * Balance.Lot.FloorBack; }
                        r.Cost -= cell.Refund;
                        r.Cells.Add(cell);
                        continue;
                    }
                    bool k = tool == FloorTool.Kitchen;
                    if (!inLot) { cell.Why = OutsideText; r.Refused.Add(cell); continue; }
                    if (k ? !kitchenSide : !diningSide) { cell.Why = SideText; r.Refused.Add(cell); continue; }
                    cell.Kitchen = k;
                    if (k) { if (p.Kitchen[col, row]) continue; p.Kitchen[col, row] = true; if (!KitchenStarter(col, row)) r.Cost += Balance.Lot.KitchenCellPrice; }
                    else { if (p.Dining[d, row]) continue; p.Dining[d, row] = true; if (!DiningStarter(d, row)) r.Cost += Balance.Lot.DiningCellPrice; }
                    r.Cells.Add(cell);
                }
            double back;
            r.Dropped = p.DropStray(out back);   // step 5.4b: walls and windows that no longer fit go, half comes back
            r.Cost -= back;
            if (r.Refused.Count > 0) r.Reason = r.Refused[0].Why;
            else if (!p.FloorJoined()) r.Reason = ConnectText;
            else if (!p.Open()) r.Reason = ClosedOffText;
            else p.FitLooks(this);
            after = r.Reason == null ? p : null;
            return r;
        }

        // (a drag far off the lot is cut a few cells outside it: enough to show red)
        private static int Column(double x) { return Math.Max(-4, Math.Min(56, (int)Math.Floor((x - Balance.Lot.KitchenX0) / C))); }
        private static int Row(double z) { return Math.Max(-4, Math.Min(30, (int)Math.Floor((z - Balance.Lot.KitchenZ0) / C))); }

        // ---------- the outline (D8) ----------

        private const int GapColumn = Balance.Lot.KitchenCellsX;
        private const int ShapeW = Balance.Lot.KitchenCellsX + 1 + Balance.Lot.DiningCellsX;
        private const int ShapeD = Balance.Lot.DiningCellsZ;   // up to the front at z 3.0

        /// <summary>The whole ground the building covers: the floor, plus the counter strip, the door row and the gap column.</summary>
        private FloorPart?[,] Shape()
        {
            FloorPart?[,] s = new FloorPart?[ShapeW, ShapeD];
            for (int x = 0; x < KitchenW; x++)
                for (int z = 0; z < ShapeD; z++)
                {
                    if (z < KitchenD) { if (Kitchen[x, z]) s[x, z] = FloorPart.Kitchen; }
                    else if (Kitchen[x, AisleRow]) s[x, z] = FloorPart.Counter;
                }
            for (int x = 0; x < DiningW; x++)
                for (int z = 0; z < ShapeD; z++)
                {
                    int col = GapColumn + 1 + x;
                    if (z < DiningD) { if (Dining[x, z]) s[col, z] = FloorPart.Dining; }
                    else if (Dining[x, DiningD - 1]) s[col, z] = FloorPart.Door;
                }
            for (int z = 0; z < ShapeD; z++) if (s[GapColumn - 1, z] != null && s[GapColumn + 1, z] != null) s[GapColumn, z] = FloorPart.Gap;
            return s;
        }

        private static double MetreX(int col) { return Balance.Lot.KitchenX0 + col * C; }
        private static double MetreZ(int row) { return Balance.Lot.KitchenZ0 + row * C; }

        /// <summary>The floor as merged rectangles, one kind at a time.</summary>
        public List<FloorRect> FloorRects()
        {
            FloorPart?[,] s = Shape();
            bool[,] used = new bool[ShapeW, ShapeD];
            int[,] room = new int[ShapeW, ShapeD];   // step 5.4b: rectangles merge only within a room
            for (int z = 0; z < ShapeD; z++)
                for (int x = 0; x < ShapeW; x++)
                    room[x, z] = s[x, z] == FloorPart.Dining || s[x, z] == FloorPart.Door ? RoomIndex(x - (GapColumn + 1), Math.Min(z, DiningD - 1)) : -1;
            List<FloorRect> l = new List<FloorRect>();
            for (int z = 0; z < ShapeD; z++)
                for (int x = 0; x < ShapeW; x++)
                {
                    if (used[x, z] || s[x, z] == null) continue;
                    FloorPart part = s[x, z].Value;
                    int w = 1, d = 1;
                    int r = room[x, z];
                    while (x + w < ShapeW && !used[x + w, z] && s[x + w, z] == part && room[x + w, z] == r) w++;
                    for (; z + d < ShapeD; d++)
                    {
                        bool all = true;
                        for (int i = 0; i < w && all; i++) all = !used[x + i, z + d] && s[x + i, z + d] == part && room[x + i, z + d] == r;
                        if (!all) break;
                    }
                    for (int j = 0; j < d; j++) for (int i = 0; i < w; i++) used[x + i, z + j] = true;
                    l.Add(new FloorRect { X0 = MetreX(x), Z0 = MetreZ(z), X1 = MetreX(x + w), Z1 = MetreZ(z + d), Part = part, Room = r });
                }
            return l;
        }

        /// <summary>The outside walls as merged straight runs (every edge between the building's ground and nothing).</summary>
        public List<WallRun> WallRuns()
        {
            FloorPart?[,] s = Shape();
            Func<int, int, bool> on = (x, z) => x >= 0 && z >= 0 && x < ShapeW && z < ShapeD && s[x, z] != null;
            List<WallRun> l = new List<WallRun>();
            foreach (WallSide side in new[] { WallSide.Back, WallSide.Front })
                for (int z = 0; z < ShapeD; z++)
                {
                    int dz = side == WallSide.Back ? -1 : 1, line = side == WallSide.Back ? z : z + 1, start = -1;
                    for (int x = 0; x <= ShapeW; x++)
                    {
                        bool edge = on(x, z) && !on(x, z + dz);
                        if (edge && start < 0) start = x;
                        if (!edge && start >= 0)
                        {
                            l.Add(new WallRun { X0 = MetreX(start), X1 = MetreX(x), Z0 = MetreZ(line), Z1 = MetreZ(line), Side = side, Street = side == WallSide.Front && line == ShapeD });
                            start = -1;
                        }
                    }
                }
            foreach (WallSide side in new[] { WallSide.West, WallSide.East })
                for (int x = 0; x < ShapeW; x++)
                {
                    int dx = side == WallSide.West ? -1 : 1, line = side == WallSide.West ? x : x + 1, start = -1;
                    for (int z = 0; z <= ShapeD; z++)
                    {
                        bool edge = on(x, z) && !on(x + dx, z);
                        if (edge && start < 0) start = z;
                        if (!edge && start >= 0)
                        {
                            l.Add(new WallRun { X0 = MetreX(line), X1 = MetreX(line), Z0 = MetreZ(start), Z1 = MetreZ(z), Side = side });
                            start = -1;
                        }
                    }
                }
            return l;
        }

        /// <summary>Where the low partition between kitchen and dining room stands: rectangles of the gap column behind the aisle opening.</summary>
        public List<FloorRect> PartitionRuns()
        {
            FloorPart?[,] s = Shape();
            List<FloorRect> l = new List<FloorRect>();
            int start = -1;
            for (int z = 0; z <= AisleRow; z++)
            {
                bool on = z < AisleRow && s[GapColumn, z] != null;
                if (on && start < 0) start = z;
                if (!on && start >= 0)
                {
                    l.Add(new FloorRect { X0 = MetreX(GapColumn), X1 = MetreX(GapColumn + 1), Z0 = MetreZ(start), Z1 = MetreZ(z), Part = FloorPart.Gap, Room = -1 });
                    start = -1;
                }
            }
            return l;
        }

        // ---------- save ----------

        private static List<string> Rows(bool[,] g)
        {
            List<string> l = new List<string>();
            for (int z = 0; z < g.GetLength(1); z++)
            {
                char[] c = new char[g.GetLength(0)];
                for (int x = 0; x < c.Length; x++) c[x] = g[x, z] ? '1' : '0';
                l.Add(new string(c));
            }
            return l;
        }

        public List<string> KitchenRows() { return Rows(Kitchen); }
        public List<string> DiningRows() { return Rows(Dining); }

        private static bool ReadRows(List<string> rows, bool[,] g)
        {
            if (rows == null || rows.Count != g.GetLength(1)) return false;
            for (int z = 0; z < rows.Count; z++)
            {
                if (rows[z] == null || rows[z].Length != g.GetLength(0)) return false;
                for (int x = 0; x < rows[z].Length; x++)
                {
                    if (rows[z][x] != '0' && rows[z][x] != '1') return false;
                    g[x, z] = rows[z][x] == '1';
                }
            }
            return true;
        }

        /// <summary>Step 5.4b: the whole building from its save block: floor, then walls, rooms and paint.</summary>
        internal static FloorPlan FromSave(LotSave l, StyleState style)
        {
            FloorPlan p = FromRows(l.Kitchen, l.Dining);
            p.LoadExtras(l, style);
            return p;
        }

        /// <summary>From the save's rows. Wrong size or a missing fixed cell gives the starter building; floor not joined to the front is dropped.</summary>
        public static FloorPlan FromRows(List<string> kitchen, List<string> dining)
        {
            FloorPlan p = new FloorPlan();
            bool ok = ReadRows(kitchen, p.Kitchen) && ReadRows(dining, p.Dining);
            for (int z = 0; z < KitchenD && ok; z++) for (int x = 0; x < KitchenW; x++) if (KitchenFixed(x, z) && !p.Kitchen[x, z]) ok = false;
            for (int z = 0; z < DiningD && ok; z++) for (int x = 0; x < DiningW; x++) if (DiningFixed(x, z) && !p.Dining[x, z]) ok = false;
            if (!ok) return Starter();
            p.DropLoose();
            return p;
        }
    }
}
