using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    // Step 5.4b make it yours (spec docs/specs/5.4-own-building.md, E1-E7): inside walls, doors and windows of an own building, the rooms
    // they make, the looks of each room and the outside paint. Plain data: furniture, guests and money are the Simulation's.

    /// <summary>Step 5.4b: what stands on an edge between two dining cells. The digits are saved. A door or window is two edges in one line: the first (lower x or z) and then the "2".</summary>
    public enum EdgeKind : byte { None, Wall, Half, Door, Door2, Window, Window2 }

    /// <summary>Step 5.4b: the wall tools.</summary>
    public enum WallTool { Wall, Half, Door, Window, Remove }

    /// <summary>Step 5.4b: one edge a wall tool looks at, in metres (X0 = X1: a line along z, else a line along x). <see cref="Why"/> is null when it can change.</summary>
    public struct WallEdge
    {
        public double X0, Z0, X1, Z1;
        public string Why;
    }

    /// <summary>Step 5.4b: what one use of a wall tool would do. <see cref="Reason"/> null = it can be built (with <see cref="Count"/> 0 there is nothing to change).</summary>
    public sealed class WallPreview
    {
        public WallTool Tool;
        /// <summary>Edges that change (green).</summary>
        public readonly List<WallEdge> Edges = new List<WallEdge>();
        /// <summary>Edges that are refused (red); when there is any, nothing is built.</summary>
        public readonly List<WallEdge> Refused = new List<WallEdge>();
        /// <summary>What it costs (negative = money back).</summary>
        public double Cost;
        public string Reason;
        /// <summary>Other wall pieces that go with it (always 0 for walls; floors use <see cref="FloorPreview.Dropped"/>).</summary>
        public int Dropped;
        public int Count { get { return Edges.Count; } }
        /// <summary>"6 edges, $60", "Door, $60", "3 edges, $15 back".</summary>
        public string PriceText
        {
            get
            {
                string n = Tool == WallTool.Door && Count > 0 ? "Door, " : Tool == WallTool.Window && Count > 0 ? "Window, " : Count + (Count == 1 ? " edge, " : " edges, ");
                return n + (Cost > 0 ? Simulation.Dollars(Cost) : Cost < 0 ? Simulation.Dollars(-Cost) + " back" : "free");
            }
        }
    }

    /// <summary>Step 5.4b: a room of the dining floor: cells joined without crossing a wall, a door or an outside edge (half walls do not divide).</summary>
    public sealed class DiningRoom
    {
        /// <summary>0 = the main room (with the entrance); the others by lowest z, then x.</summary>
        public int Index;
        /// <summary>Dining cells (the same numbers as <see cref="DiningMap"/>).</summary>
        public readonly List<KitchenCell> Cells = new List<KitchenCell>();
        public bool HasDoor;
        /// <summary>Your own name, or "Dining room", "Room 2"...</summary>
        public string Name = "";
        /// <summary>The dining room style of this room ("" = the one chosen in the Style window) and its colour.</summary>
        public string StyleId = "";
        public int StyleColor;
        /// <summary>The middle of the cell nearest to the room's centre, in metres (for the name on the floor).</summary>
        public Vec2 Middle;
    }

    /// <summary>Step 5.4b: a straight piece of wall, door or window in metres, for drawing.</summary>
    public struct WallPiece
    {
        public double X0, Z0, X1, Z1;
        /// <summary>Wall (also a plain outside wall), Half, Door or Window (a door or window is one piece of two edges).</summary>
        public EdgeKind Kind;
        /// <summary>Inside: a wall between two dining cells. Otherwise an outside wall and <see cref="Side"/> says which way is out.</summary>
        public bool Inside;
        public WallSide Side;
        public bool Street;
        /// <summary>The room on each side (-1 = none). Outside: <see cref="RoomA"/> is inside. Inside: <see cref="RoomA"/> has the lower x or z.</summary>
        public int RoomA, RoomB;
    }

    /// <summary>Step 5.4b: the look you gave one room, held by a cell of that room.</summary>
    internal sealed class RoomLook
    {
        public int X, Z;
        public string Name = "", Style = "";
        public int Color;
        public bool Plain { get { return Name.Length == 0 && Style.Length == 0; } }
        public RoomLook Copy() { return new RoomLook { X = X, Z = Z, Name = Name, Style = Style, Color = Color }; }
    }

    public sealed partial class FloorPlan
    {
        public const string InsideWallText = "Inside walls go on the dining floor.";
        public const string EntranceText = "Keep the entrance free.";
        public const string DoorPlaceText = "A door goes between two dining cells.";
        public const string WindowPlaceText = "A window goes in an outside wall of the dining room.";
        public const string FrontText = "The front is already all windows.";
        public const string ClosedOffText = "That closes off a room. Put a door in first.";
        public const string WallInWayText = "A wall is in the way.";

        // the edge on the west side of cell (x, z), a line along z, and the edge on its back side, a line along x
        internal readonly EdgeKind[,] Down = new EdgeKind[DiningW + 1, DiningD];
        internal readonly EdgeKind[,] Across = new EdgeKind[DiningW, DiningD + 1];
        internal readonly List<RoomLook> Looks = new List<RoomLook>();
        private string _paint = "";
        /// <summary>The outside paint of this building ("" = the street's colour).</summary>
        public string PaintId { get { return _paint; } internal set { _paint = value ?? ""; } }

        private const int EntranceX = 1, EntranceZ = DiningD - 1;   // the main room's anchor: inside the door

        private List<DiningRoom> _rooms;
        private int[,] _roomOf;
        private int _windows = -1;

        private void Changed() { _rooms = null; _roomOf = null; _windows = -1; }

        private struct Edge
        {
            public bool Down;   // a line along z
            public int X, Z;
            public Edge(bool down, int x, int z) { Down = down; X = x; Z = z; }
            /// <summary>The other half of a door or window that starts here.</summary>
            public Edge Next { get { return Down ? new Edge(true, X, Z + 1) : new Edge(false, X + 1, Z); } }
            public Edge Prev { get { return Down ? new Edge(true, X, Z - 1) : new Edge(false, X - 1, Z); } }
        }

        private static bool InArray(Edge e) { return e.X >= 0 && e.Z >= 0 && (e.Down ? e.X <= DiningW && e.Z < DiningD : e.X < DiningW && e.Z <= DiningD); }
        private EdgeKind At(Edge e) { return !InArray(e) ? EdgeKind.None : e.Down ? Down[e.X, e.Z] : Across[e.X, e.Z]; }
        private void Set(Edge e, EdgeKind k) { if (e.Down) Down[e.X, e.Z] = k; else Across[e.X, e.Z] = k; Changed(); }
        private bool LowFloor(Edge e) { return e.Down ? HasDining(e.X - 1, e.Z) : HasDining(e.X, e.Z - 1); }
        private bool HighFloor(Edge e) { return HasDining(e.X, e.Z); }
        private bool InsideEdge(Edge e) { return InArray(e) && LowFloor(e) && HighFloor(e); }

        /// <summary>Floor on exactly one side, not the street front and not the partition to the kitchen.</summary>
        private bool OutsideEdge(Edge e)
        {
            if (!InArray(e) || LowFloor(e) == HighFloor(e)) return false;
            if (!e.Down) return e.Z < DiningD;
            return e.X > 0 || !Kitchen[KitchenW - 1, e.Z < KitchenD ? e.Z : AisleRow];
        }

        /// <summary>Strictly inside the 4 x 2 cells at the door.</summary>
        private static bool AtEntrance(Edge e)
        {
            return e.Down ? e.X > 0 && e.X < Balance.Lot.DoorCellsX && e.Z >= AisleRow && e.Z < DiningD
                : e.X >= 0 && e.X < Balance.Lot.DoorCellsX && e.Z > AisleRow && e.Z < DiningD;
        }

        private static bool IsWindow(EdgeKind k) { return k == EdgeKind.Window || k == EdgeKind.Window2; }
        private static bool IsDoor(EdgeKind k) { return k == EdgeKind.Door || k == EdgeKind.Door2; }
        private static bool Stops(EdgeKind k) { return k == EdgeKind.Wall || k == EdgeKind.Half; }                 // nobody walks through
        private static bool Divides(EdgeKind k) { return k == EdgeKind.Wall || IsDoor(k); }                         // rooms end here

        private static double PriceOf(EdgeKind k)
        {
            return k == EdgeKind.Wall ? Balance.Lot.WallPrice : k == EdgeKind.Half ? Balance.Lot.HalfWallPrice
                : k == EdgeKind.Door ? Balance.Lot.DoorPrice : k == EdgeKind.Window ? Balance.Lot.WindowPrice : 0.0;
        }

        /// <summary>Every edge that holds something, back to front and west to east.</summary>
        private IEnumerable<Edge> Pieces()
        {
            for (int z = 0; z <= DiningD; z++)
                for (int x = 0; x <= DiningW; x++)
                {
                    if (z < DiningD && Down[x, z] != EdgeKind.None) yield return new Edge(true, x, z);
                    if (x < DiningW && Across[x, z] != EdgeKind.None) yield return new Edge(false, x, z);
                }
        }

        /// <summary>What the walls, doors and windows cost.</summary>
        public double PaidWalls()
        {
            double sum = 0;
            foreach (Edge e in Pieces()) sum += PriceOf(At(e));
            return sum;
        }

        /// <summary>Is there any wall, half wall or door (so people have to walk paths)?</summary>
        public bool HasBarriers
        {
            get
            {
                foreach (Edge e in Pieces()) if (!IsWindow(At(e))) return true;
                return false;
            }
        }

        /// <summary>How many windows there are.</summary>
        public int Windows
        {
            get
            {
                if (_windows < 0)
                {
                    _windows = 0;
                    foreach (Edge e in Pieces()) if (At(e) == EdgeKind.Window) _windows++;
                }
                return _windows;
            }
        }

        /// <summary>The cozy points of the windows.</summary>
        public double WindowCozy { get { return Balance.Lot.WindowCozy * Math.Min(Balance.Lot.WindowsMax, Windows); } }

        // ---------- what may stand where ----------

        private bool PairFits(Edge e, bool window)
        {
            Edge n = e.Next;
            if (window) return OutsideEdge(e) && OutsideEdge(n) && LowFloor(e) == LowFloor(n);
            return InsideEdge(e) && InsideEdge(n) && !AtEntrance(e) && !AtEntrance(n);
        }

        /// <summary>Take out the piece on this edge (a door or window: both halves). Returns what it cost.</summary>
        private double Take(Edge e)
        {
            EdgeKind k = At(e);
            if (k == EdgeKind.Door2 || k == EdgeKind.Window2)
            {
                EdgeKind first = k == EdgeKind.Door2 ? EdgeKind.Door : EdgeKind.Window;
                if (At(e.Prev) == first) { e = e.Prev; k = first; }
            }
            double paid = PriceOf(k);
            if (k == EdgeKind.None) return 0;
            Set(e, EdgeKind.None);
            if ((k == EdgeKind.Door && At(e.Next) == EdgeKind.Door2) || (k == EdgeKind.Window && At(e.Next) == EdgeKind.Window2)) Set(e.Next, EdgeKind.None);
            return paid;
        }

        /// <summary>Remove the pieces that are not allowed where they are (and lone halves). Returns how many; <paramref name="back"/> is half their price.</summary>
        internal int DropStray(out double back)
        {
            int n = 0;
            back = 0;
            foreach (Edge e in new List<Edge>(Pieces()))
            {
                EdgeKind k = At(e);
                if (k == EdgeKind.None) continue;   // went with its other half
                bool ok;
                if (Stops(k)) ok = InsideEdge(e) && !AtEntrance(e);
                else if (k == EdgeKind.Door || k == EdgeKind.Window) ok = At(e.Next) == (k == EdgeKind.Door ? EdgeKind.Door2 : EdgeKind.Window2) && PairFits(e, k == EdgeKind.Window);
                else ok = At(e.Prev) == (k == EdgeKind.Door2 ? EdgeKind.Door : EdgeKind.Window);
                if (ok) continue;
                back += Take(e) * Balance.Lot.WallBack;
                n++;
            }
            return n;
        }

        /// <summary>Is there a wall, door or window strictly inside this footprint (metres, dining room)?</summary>
        public bool WallInside(double x0, double z0, double x1, double z1)
        {
            foreach (Edge e in Pieces()) if (Inside(e, x0, z0, x1, z1)) return true;
            return false;
        }

        private static bool Inside(Edge e, double x0, double z0, double x1, double z1)
        {
            double mx = Balance.Lot.DiningX0 + (e.X + (e.Down ? 0.0 : 0.5)) * C, mz = Balance.Lot.DiningZ0 + (e.Z + (e.Down ? 0.5 : 0.0)) * C;
            return mx > x0 + 1e-6 && mx < x1 - 1e-6 && mz > z0 + 1e-6 && mz < z1 - 1e-6;
        }

        // ---------- walking ----------

        /// <summary>The blocked edges of the dining walk grid (with its door row). Both null when nothing blocks.</summary>
        internal void WalkEdges(out bool[,] down, out bool[,] across)
        {
            down = null; across = null;
            foreach (Edge e in Pieces())
            {
                if (!Stops(At(e))) continue;
                if (down == null) { down = new bool[DiningMap.CellsX + 1, DiningMap.CellsZ]; across = new bool[DiningMap.CellsX, DiningMap.CellsZ + 1]; }
                if (e.Down) down[e.X, e.Z] = true; else across[e.X, e.Z] = true;
            }
        }

        /// <summary>Can every dining cell be reached from the front over floor and through doors?</summary>
        public bool Open()
        {
            bool[,] blocked = new bool[DiningMap.CellsX, DiningMap.CellsZ];
            for (int z = 0; z < DiningMap.CellsZ; z++) for (int x = 0; x < DiningMap.CellsX; x++) blocked[x, z] = !HasDining(x, z);
            bool[,] down, across;
            WalkEdges(out down, out across);
            int[,] dist, from;
            GridSearch.Bfs(blocked, down, across, 0, AisleRow, out dist, out from);
            for (int z = 0; z < DiningD; z++) for (int x = 0; x < DiningW; x++) if (Dining[x, z] && dist[x, z] < 0) return false;
            return true;
        }

        // ---------- rooms ----------

        /// <summary>The rooms of the dining floor, the main room first.</summary>
        public IReadOnlyList<DiningRoom> Rooms()
        {
            if (_rooms != null) return _rooms;
            _rooms = new List<DiningRoom>();
            _roomOf = new int[DiningW, DiningD];
            for (int z = 0; z < DiningD; z++) for (int x = 0; x < DiningW; x++) _roomOf[x, z] = -1;
            if (HasDining(EntranceX, EntranceZ)) Flood(EntranceX, EntranceZ);
            for (int z = 0; z < DiningD; z++) for (int x = 0; x < DiningW; x++) if (Dining[x, z] && _roomOf[x, z] < 0) Flood(x, z);
            foreach (DiningRoom r in _rooms)
            {
                r.Name = r.Index == 0 ? "Dining room" : "Room " + (r.Index + 1);
                double sx = 0, sz = 0, best = double.MaxValue;
                foreach (KitchenCell c in r.Cells) { sx += c.X; sz += c.Z; }
                sx /= r.Cells.Count; sz /= r.Cells.Count;
                foreach (KitchenCell c in r.Cells)
                {
                    double d = (c.X - sx) * (c.X - sx) + (c.Z - sz) * (c.Z - sz);
                    if (d < best - 1e-9) { best = d; r.Middle = DiningMap.Middle(c); }
                }
            }
            foreach (RoomLook l in Looks)
            {
                if (!HasDining(l.X, l.Z)) continue;
                DiningRoom r = _rooms[_roomOf[l.X, l.Z]];
                if (r.Index == 0 && (l.X != EntranceX || l.Z != EntranceZ)) continue;
                if (l.Name.Length > 0) r.Name = l.Name;
                r.StyleId = l.Style; r.StyleColor = l.Color;
            }
            return _rooms;
        }

        private void Flood(int sx, int sz)
        {
            DiningRoom r = new DiningRoom { Index = _rooms.Count };
            _rooms.Add(r);
            Queue<KitchenCell> q = new Queue<KitchenCell>();
            _roomOf[sx, sz] = r.Index;
            q.Enqueue(new KitchenCell(sx, sz));
            while (q.Count > 0)
            {
                KitchenCell c = q.Dequeue();
                r.Cells.Add(c);
                for (int k = 0; k < 4; k++)
                {
                    int ax = c.X + GridSearch.Dx[k], az = c.Z + GridSearch.Dz[k];
                    EdgeKind e = k == 0 ? Across[c.X, c.Z + 1] : k == 1 ? Down[c.X + 1, c.Z] : k == 2 ? Across[c.X, c.Z] : Down[c.X, c.Z];
                    if (IsDoor(e)) r.HasDoor = true;
                    if (Divides(e) || !HasDining(ax, az) || _roomOf[ax, az] >= 0) continue;
                    _roomOf[ax, az] = r.Index;
                    q.Enqueue(new KitchenCell(ax, az));
                }
            }
        }

        private int RoomIndex(int ix, int iz)
        {
            if (!HasDining(ix, iz)) return -1;
            Rooms();
            return _roomOf[ix, iz];
        }

        /// <summary>The room at this point of the ground (metres), or null.</summary>
        public DiningRoom RoomAt(double x, double z)
        {
            KitchenCell c = DiningMap.CellAt(x, z);
            int i = RoomIndex(c.X, c.Z);
            return i < 0 ? null : _rooms[i];
        }

        // ---------- looks ----------

        private RoomLook LookOf(int room)
        {
            foreach (RoomLook l in Looks)
            {
                if (RoomIndex(l.X, l.Z) != room) continue;
                if (room > 0 || (l.X == EntranceX && l.Z == EntranceZ)) return l;
            }
            return null;
        }

        /// <summary>The look to change for this room (a new one is held by its first cell; the main room's by the entrance).</summary>
        internal RoomLook EditLook(int room)
        {
            RoomLook l = LookOf(room);
            if (l != null) return l;
            KitchenCell c = room == 0 ? new KitchenCell(EntranceX, EntranceZ) : Rooms()[room].Cells[0];
            l = new RoomLook { X = c.X, Z = c.Z };
            Looks.Add(l);
            return l;
        }

        /// <summary>After a look was changed: plain ones are forgotten and the rooms are worked out again.</summary>
        internal void LooksChanged()
        {
            Looks.RemoveAll(l => l.Plain);
            Changed();
        }

        /// <summary>
        /// After a change of floor or walls: a look that lost its floor moves to the first cell left of its old room (in <paramref name="old"/>)
        /// or goes; of two looks in one room the main one wins, then the first in the list.
        /// </summary>
        internal void FitLooks(FloorPlan old)
        {
            Changed();
            HashSet<int> taken = new HashSet<int> { 0 };
            for (int i = 0; i < Looks.Count; i++)
            {
                RoomLook l = Looks[i];
                if (l.X == EntranceX && l.Z == EntranceZ) continue;
                if (!HasDining(l.X, l.Z) && old != null && old.HasDining(l.X, l.Z))
                    foreach (KitchenCell c in old.Rooms()[old.RoomIndex(l.X, l.Z)].Cells)
                        if (HasDining(c.X, c.Z)) { l.X = c.X; l.Z = c.Z; break; }
                int room = RoomIndex(l.X, l.Z);
                if (room < 0 || !taken.Add(room)) Looks.RemoveAt(i--);
            }
            LooksChanged();
        }

        /// <summary>Undo and redo: a room that has no look now takes the one it had in the older plan.</summary>
        internal void TakeLooks(FloorPlan older)
        {
            foreach (RoomLook l in older.Looks)
            {
                int room = RoomIndex(l.X, l.Z);
                if (room < 0 || LookOf(room) != null || (room == 0 && (l.X != EntranceX || l.Z != EntranceZ))) continue;
                Looks.Add(l.Copy());
                Changed();
            }
        }

        // ---------- the wall tools (edges only; furniture, paths and money are the Simulation's) ----------

        private static WallEdge ToWallEdge(Edge e)
        {
            double x = Balance.Lot.DiningX0 + e.X * C, z = Balance.Lot.DiningZ0 + e.Z * C;
            return new WallEdge { X0 = x, Z0 = z, X1 = e.Down ? x : x + C, Z1 = e.Down ? z + C : z };
        }

        /// <summary>The one edge nearest to a point (in cell numbers).</summary>
        private static Edge Nearest(double u, double v)
        {
            if (Math.Abs(u - Math.Round(u)) <= Math.Abs(v - Math.Round(v))) return new Edge(true, (int)Math.Round(u), (int)Math.Floor(v));
            return new Edge(false, (int)Math.Floor(u), (int)Math.Round(v));
        }

        /// <summary>
        /// What a wall tool would change between two points of the ground (metres) and the floor after it (null when refused or nothing changes).
        /// Walls, half walls and Remove are dragged; a door or window goes to the pair of edges nearest the end point.
        /// </summary>
        public WallPreview PaintWalls(WallTool tool, double ax, double az, double bx, double bz, out FloorPlan after)
        {
            WallPreview r = new WallPreview { Tool = tool };
            FloorPlan p = Copy();
            double u0 = (ax - Balance.Lot.DiningX0) / C, v0 = (az - Balance.Lot.DiningZ0) / C;
            double u1 = (bx - Balance.Lot.DiningX0) / C, v1 = (bz - Balance.Lot.DiningZ0) / C;
            // (a drag far off the lot is cut a few cells outside it)
            u0 = Math.Max(-4, Math.Min(DiningW + 4, u0)); u1 = Math.Max(-4, Math.Min(DiningW + 4, u1));
            v0 = Math.Max(-4, Math.Min(DiningD + 4, v0)); v1 = Math.Max(-4, Math.Min(DiningD + 4, v1));
            if (tool == WallTool.Door || tool == WallTool.Window) p.PlacePair(r, tool == WallTool.Window, u1, v1);
            else
            {
                List<Edge> line = new List<Edge>();
                if ((u1 - u0) * (u1 - u0) + (v1 - v0) * (v1 - v0) >= 0.25)
                {
                    int cx = (int)Math.Round(u0), cz = (int)Math.Round(v0);
                    if (Math.Abs(u1 - u0) >= Math.Abs(v1 - v0))
                        for (int x = Math.Min(cx, (int)Math.Round(u1)); x < Math.Max(cx, (int)Math.Round(u1)); x++) line.Add(new Edge(false, x, cz));
                    else
                        for (int z = Math.Min(cz, (int)Math.Round(v1)); z < Math.Max(cz, (int)Math.Round(v1)); z++) line.Add(new Edge(true, cx, z));
                }
                if (line.Count == 0) line.Add(Nearest(u1, v1));
                foreach (Edge e in line)
                {
                    if (tool == WallTool.Remove)
                    {
                        EdgeKind k = p.At(e);
                        if (k == EdgeKind.None) continue;
                        Edge first = (k == EdgeKind.Door2 || k == EdgeKind.Window2) ? e.Prev : e;
                        r.Edges.Add(ToWallEdge(first));
                        if (IsDoor(k) || IsWindow(k)) r.Edges.Add(ToWallEdge(first.Next));
                        r.Cost -= p.Take(first) * Balance.Lot.WallBack;
                        continue;
                    }
                    WallEdge w = ToWallEdge(e);
                    if (!p.LowFloor(e) && !p.HighFloor(e)) w.Why = InsideWallText;
                    else if (AtEntrance(e)) w.Why = EntranceText;
                    if (w.Why != null) { r.Refused.Add(w); continue; }
                    EdgeKind want = tool == WallTool.Wall ? EdgeKind.Wall : EdgeKind.Half, now = p.At(e);
                    if (!p.InsideEdge(e) || now == want || IsDoor(now)) continue;
                    r.Cost += PriceOf(want) - PriceOf(now) * Balance.Lot.WallBack;
                    p.Set(e, want);
                    r.Edges.Add(w);
                }
            }
            if (r.Refused.Count > 0) r.Reason = r.Refused[0].Why;
            after = null;
            if (r.Reason == null && r.Count > 0) { p.FitLooks(this); after = p; }
            return r;
        }

        private void PlacePair(WallPreview r, bool window, double u, double v)
        {
            EdgeKind first = window ? EdgeKind.Window : EdgeKind.Door, second = window ? EdgeKind.Window2 : EdgeKind.Door2;
            double reach = Balance.Lot.PickDistance / C, best = double.MaxValue, same = double.MaxValue;
            bool bestWall = false, found = false;
            Edge pick = new Edge();
            for (int z = (int)Math.Floor(v) - 3; z <= (int)Math.Floor(v) + 3; z++)
                for (int x = (int)Math.Floor(u) - 3; x <= (int)Math.Floor(u) + 3; x++)
                    for (int o = 0; o < 2; o++)
                    {
                        Edge e = new Edge(o == 0, x, z);
                        if (!InArray(e) || !InArray(e.Next)) continue;
                        double du = u - (e.Down ? x : x + 1.0), dv = v - (e.Down ? z + 1.0 : z), d = Math.Sqrt(du * du + dv * dv);
                        double score = d + 0.01 * Math.Abs(e.Down ? du : dv);   // at the same distance, the line the pointer is on
                        if (d > reach + 1e-9 || !PairFits(e, window)) continue;
                        EdgeKind a = At(e), b = At(e.Next);
                        if (a == first && b == second) { same = Math.Min(same, score); continue; }
                        bool free = window ? a == EdgeKind.None && b == EdgeKind.None : (a == EdgeKind.None || Stops(a)) && (b == EdgeKind.None || Stops(b));
                        if (!free) continue;
                        bool wall = !window && Stops(a) && Stops(b);
                        if (found && (bestWall && !wall || bestWall == wall && score >= best - 1e-9)) continue;
                        found = true; pick = e; best = score; bestWall = wall;
                    }
            if (same <= 0.5 + 1e-9) return;   // it is there already
            if (!found)
            {
                if (same < double.MaxValue) return;
                Edge n = Nearest(u, v);
                r.Reason = window ? (Math.Abs(v - DiningD) <= 0.5 && HasDining((int)Math.Floor(u), DiningD - 1) ? FrontText : WindowPlaceText) : (AtEntrance(n) ? EntranceText : DoorPlaceText);
                return;
            }
            r.Edges.Add(ToWallEdge(pick));
            r.Edges.Add(ToWallEdge(pick.Next));
            r.Cost = PriceOf(first) - (PriceOf(At(pick)) + PriceOf(At(pick.Next))) * Balance.Lot.WallBack;
            Set(pick, first);
            Set(pick.Next, second);
        }

        /// <summary>The red edges of a preview that stand strictly inside this footprint (moved from the green ones).</summary>
        internal static void RefuseStanding(WallPreview r, double x0, double z0, double x1, double z1)
        {
            for (int i = r.Edges.Count - 1; i >= 0; i--)
            {
                WallEdge w = r.Edges[i];
                double mx = (w.X0 + w.X1) / 2.0, mz = (w.Z0 + w.Z1) / 2.0;
                if (!(mx > x0 + 1e-6 && mx < x1 - 1e-6 && mz > z0 + 1e-6 && mz < z1 - 1e-6)) continue;
                w.Why = StandingText;
                r.Edges.RemoveAt(i);
                r.Refused.Insert(0, w);
            }
        }

        // ---------- drawing (E7) ----------

        /// <summary>
        /// Everything to stand up: the outside walls (as <see cref="WallRuns"/>, cut at windows and where the room behind them changes) and the
        /// inside walls, half walls and doors, merged into straight pieces.
        /// </summary>
        public List<WallPiece> WallPieces()
        {
            FloorPart?[,] s = Shape();
            List<WallPiece> l = new List<WallPiece>();
            foreach (WallRun run in WallRuns())
            {
                bool down = run.Side == WallSide.West || run.Side == WallSide.East;
                int cells = (int)Math.Round((down ? run.Z1 - run.Z0 : run.X1 - run.X0) / C);
                WallPiece cur = new WallPiece();
                for (int i = 0; i < cells; i++)
                {
                    int col = (int)Math.Round((run.X0 - Balance.Lot.KitchenX0) / C) + (down ? (run.Side == WallSide.East ? -1 : 0) : i);
                    int row = (int)Math.Round((run.Z0 - Balance.Lot.KitchenZ0) / C) + (down ? i : (run.Side == WallSide.Front ? -1 : 0));
                    int x = col - (GapColumn + 1);
                    EdgeKind k = EdgeKind.None;
                    int room = -1;
                    if (s[col, row] == FloorPart.Door) room = RoomIndex(x, DiningD - 1);
                    else if (s[col, row] == FloorPart.Dining)
                    {
                        room = RoomIndex(x, row);
                        k = down ? Down[run.Side == WallSide.East ? x + 1 : x, row] : Across[x, run.Side == WallSide.Front ? row + 1 : row];
                    }
                    EdgeKind kind = IsWindow(k) ? EdgeKind.Window : EdgeKind.Wall;
                    double a = (down ? run.Z0 : run.X0) + i * C;
                    bool join = i > 0 && cur.RoomA == room && cur.Kind == kind && (kind != EdgeKind.Window || k == EdgeKind.Window2);
                    if (!join)
                    {
                        if (i > 0) l.Add(cur);
                        cur = new WallPiece { X0 = down ? run.X0 : a, Z0 = down ? a : run.Z0, Kind = kind, Side = run.Side, Street = run.Street, RoomA = room, RoomB = -1 };
                    }
                    cur.X1 = down ? run.X0 : a + C;
                    cur.Z1 = down ? a + C : run.Z0;
                }
                l.Add(cur);
            }
            for (int o = 0; o < 2; o++)
            {
                bool down = o == 0;
                int lines = down ? DiningW + 1 : DiningD + 1, along = down ? DiningD : DiningW;
                for (int line = 0; line < lines; line++)
                {
                    bool open = false;
                    WallPiece cur = new WallPiece();
                    for (int i = 0; i <= along; i++)
                    {
                        Edge e = down ? new Edge(true, line, i) : new Edge(false, i, line);
                        EdgeKind k = i < along && InsideEdge(e) ? At(e) : EdgeKind.None;
                        if (IsWindow(k)) k = EdgeKind.None;
                        EdgeKind kind = IsDoor(k) ? EdgeKind.Door : k;
                        int a = k == EdgeKind.None ? -1 : RoomIndex(down ? line - 1 : i, down ? i : line - 1), b = k == EdgeKind.None ? -1 : RoomIndex(e.X, e.Z);
                        bool join = open && cur.Kind == kind && cur.RoomA == a && cur.RoomB == b && (kind != EdgeKind.Door || k == EdgeKind.Door2);
                        if (open && !join) { l.Add(cur); open = false; }
                        if (k == EdgeKind.None) continue;
                        WallEdge w = ToWallEdge(e);
                        if (!open) cur = new WallPiece { X0 = w.X0, Z0 = w.Z0, Kind = kind, Inside = true, Side = down ? WallSide.West : WallSide.Back, RoomA = a, RoomB = b };
                        cur.X1 = w.X1; cur.Z1 = w.Z1;
                        open = true;
                    }
                }
            }
            return l;
        }

        // ---------- save ----------

        private static List<string> Digits(EdgeKind[,] g)
        {
            List<string> l = new List<string>();
            for (int z = 0; z < g.GetLength(1); z++)
            {
                char[] c = new char[g.GetLength(0)];
                for (int x = 0; x < c.Length; x++) c[x] = (char)('0' + (int)g[x, z]);
                l.Add(new string(c));
            }
            return l;
        }

        private static bool ReadDigits(List<string> rows, EdgeKind[,] g)
        {
            if (rows == null || rows.Count != g.GetLength(1)) return false;
            for (int z = 0; z < rows.Count; z++)
            {
                if (rows[z] == null || rows[z].Length != g.GetLength(0)) return false;
                for (int x = 0; x < rows[z].Length; x++)
                {
                    if (rows[z][x] < '0' || rows[z][x] > '6') return false;
                    g[x, z] = (EdgeKind)(rows[z][x] - '0');
                }
            }
            return true;
        }

        internal void SaveExtras(LotSave l)
        {
            foreach (Edge e in Pieces()) { l.Down = Digits(Down); l.Across = Digits(Across); break; }
            if (Looks.Count > 0)
            {
                l.Rooms = new List<RoomSave>();
                foreach (RoomLook r in Looks) l.Rooms.Add(new RoomSave { X = r.X, Z = r.Z, Name = r.Name, Style = r.Style, Color = r.Color });
            }
            if (!string.IsNullOrEmpty(PaintId)) l.Paint = PaintId;
        }

        /// <summary>A room name as it is kept: no control characters, trimmed, at most <see cref="Balance.Lot.RoomNameMax"/> characters.</summary>
        public static string CleanName(string text)
        {
            if (text == null) return "";
            System.Text.StringBuilder b = new System.Text.StringBuilder();
            foreach (char c in text) if (!char.IsControl(c)) b.Append(c);
            string s = b.ToString().Trim();
            int max = Balance.Lot.RoomNameMax;
            if (s.Length <= max) return s;
            return s.Substring(0, char.IsHighSurrogate(s[max - 1]) ? max - 1 : max).Trim();   // never half an emoji
        }

        /// <summary>The part B things of a save, cleaned up (the floor is read already). No money for anything that is dropped.</summary>
        internal void LoadExtras(LotSave l, StyleState style)
        {
            if (l.Down != null || l.Across != null)
            {
                if (!ReadDigits(l.Down, Down) || !ReadDigits(l.Across, Across)) { Array.Clear(Down, 0, Down.Length); Array.Clear(Across, 0, Across.Length); }
                Changed();
                double back;
                DropStray(out back);
                if (!Open())
                    foreach (Edge e in new List<Edge>(Pieces())) if (!IsWindow(At(e))) Set(e, EdgeKind.None);
            }
            for (int i = 0; l.Rooms != null && i < l.Rooms.Count; i++)
            {
                RoomSave r = l.Rooms[i];
                if (r == null || !HasDining(r.X, r.Z)) continue;
                RoomLook look = new RoomLook { X = r.X, Z = r.Z, Name = CleanName(r.Name) };
                StyleItem item = StyleCatalog.Get(r.Style);
                if (item != null && item.Kind == StyleKinds.Room && style.Owns(item.Id))
                {
                    look.Style = item.Id;
                    look.Color = r.Color >= 0 && r.Color < item.ColorNames.Length ? r.Color : 0;
                }
                Looks.Add(look);
            }
            FitLooks(null);
            StyleItem paint = StyleCatalog.Get(l.Paint);
            PaintId = paint != null && paint.Kind == StyleKinds.Paint && style.Owns(paint.Id) ? paint.Id : "";
        }
    }
}
