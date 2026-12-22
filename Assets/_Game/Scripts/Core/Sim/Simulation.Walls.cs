using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// Step 5.4b make it yours (spec docs/specs/5.4-own-building.md, E1-E6): building inside walls, doors and windows, the rooms they make,
    /// their names and styles, private rooms and the outside paint. The walls themselves: <see cref="FloorPlan"/>.
    /// </summary>
    public sealed partial class Simulation
    {
        private bool[] _seatPrivate = new bool[0];   // per seat: in a private room that counts

        // ---------- building ----------

        private WallPreview PreviewWall(WallTool tool, double x0, double z0, double x1, double z1, out FloorPlan after)
        {
            after = null;
            string when = BuildBlockReason();
            if (State.Furniture.Plan == null) return new WallPreview { Tool = tool, Reason = when };
            WallPreview r = State.Furniture.Plan.PaintWalls(tool, x0, z0, x1, z1, out after);
            // edges through something that stands there are shown red
            if (tool != WallTool.Remove)
            {
                IList<PlacedItem> items = State.Furniture.Items;
                for (int i = 0; i < items.Count; i++)
                {
                    if (items[i].Def.Fixed || items[i].Def.IsMachine) continue;
                    double a0, b0, a1, b1;
                    items[i].Rect(out a0, out b0, out a1, out b1);
                    FloorPlan.RefuseStanding(r, a0, b0, a1, b1);
                }
                if (r.Refused.Count > 0) r.Reason = r.Refused[0].Why;
            }
            if (when != null) r.Reason = when;
            else if (r.Reason == null && after != null)
            {
                r.Reason = PlanReason(after);
                if (r.Reason == null && r.Cost > 0 && !State.Wallet.CanAfford(r.Cost)) r.Reason = "You need " + Dollars(r.Cost) + ".";
            }
            if (r.Reason != null) after = null;
            return r;
        }

        /// <summary>
        /// What a wall tool would do between two points of the ground (metres; for a door or window the second point is the pointer):
        /// the edges that change and the ones refused, the price, and why it cannot be built (null = it can).
        /// </summary>
        public WallPreview PreviewWall(WallTool tool, double x0, double z0, double x1, double z1)
        {
            FloorPlan after;
            return PreviewWall(tool, x0, z0, x1, z1, out after);
        }

        public string WallReason(WallTool tool, double x0, double z0, double x1, double z1) { return PreviewWall(tool, x0, z0, x1, z1).Reason; }

        /// <summary>Build or remove walls. False when refused or when nothing would change. Can be undone like furniture.</summary>
        public bool PaintWall(WallTool tool, double x0, double z0, double x1, double z1)
        {
            FloorPlan after;
            WallPreview r = PreviewWall(tool, x0, z0, x1, z1, out after);
            if (r.Reason != null || after == null) return false;
            string what = tool == WallTool.Door ? "a door" : tool == WallTool.Window ? "a window" : tool == WallTool.Half ? "half walls" : "walls";
            BuildOp op = new BuildOp
            {
                Kind = OpPlan, PlanBefore = State.Furniture.Plan, PlanAfter = after, Cash = -r.Cost,
                Text = (tool == WallTool.Remove ? "removing " : "building ") + what
            };
            SetPlan(after, -r.Cost);
            Record(op);
            return true;
        }

        // ---------- rooms ----------

        /// <summary>The rooms of your own building, the main room first (empty elsewhere).</summary>
        public IReadOnlyList<DiningRoom> Rooms { get { return State.Furniture.Plan == null ? new DiningRoom[0] : State.Furniture.Plan.Rooms(); } }

        private int[] SeatsByRoom(FloorPlan plan)
        {
            int[] n = new int[plan.Rooms().Count];
            IList<PlacedItem> items = State.Furniture.Items;
            for (int i = 0; i < items.Count; i++)
            {
                if (!items[i].Def.HasSeats) continue;
                DiningRoom room = plan.RoomAt(items[i].X, items[i].Z);
                if (room != null) n[room.Index] += items[i].Def.Seats;
            }
            return n;
        }

        private static bool PrivateSize(int seats) { return seats >= Balance.Lot.PrivateSeatsMin && seats <= Balance.Lot.PrivateSeatsMax; }

        /// <summary>The private rooms that count: most seats first, then list order.</summary>
        private static List<int> PrivateRooms(int[] seats)
        {
            List<int> l = new List<int>();
            for (int i = 1; i < seats.Length; i++) if (PrivateSize(seats[i])) l.Add(i);
            l.Sort((a, b) => seats[a] != seats[b] ? seats[b].CompareTo(seats[a]) : a.CompareTo(b));
            if (l.Count > Balance.Lot.PrivateRoomsMax) l.RemoveRange(Balance.Lot.PrivateRoomsMax, l.Count - Balance.Lot.PrivateRoomsMax);
            return l;
        }

        /// <summary>Per seat (<paramref name="groups"/>: its table's uid): is it in a private room that counts?</summary>
        private bool[] PrivateSeats(List<int> groups)
        {
            bool[] l = new bool[groups.Count];
            FloorPlan plan = State.Furniture.Plan;
            if (plan == null || plan.Rooms().Count < 2) return l;
            List<int> rooms = PrivateRooms(SeatsByRoom(plan));
            for (int i = 0; i < groups.Count; i++)
            {
                PlacedItem p = State.Furniture.ByUid(groups[i]);
                DiningRoom room = p == null ? null : plan.RoomAt(p.X, p.Z);
                l[i] = room != null && rooms.Contains(room.Index);
            }
            return l;
        }

        /// <summary>Is this seat in a private room that counts (+0.1 rating)?</summary>
        public bool SeatIsPrivate(int seat) { return seat >= 0 && seat < _seatPrivate.Length && _seatPrivate[seat]; }

        private bool HasRoom(int index) { return index >= 0 && index < Rooms.Count; }

        /// <summary>The seats of the tables in this room.</summary>
        public int RoomSeats(int index) { return HasRoom(index) ? SeatsByRoom(State.Furniture.Plan)[index] : 0; }

        /// <summary>Is this room one of the private rooms that count?</summary>
        public bool RoomIsPrivate(int index) { return HasRoom(index) && PrivateRooms(SeatsByRoom(State.Furniture.Plan)).Contains(index); }

        /// <summary>"Private +0.1", or why not ("" for the main room).</summary>
        public string RoomPrivateText(int index)
        {
            if (!HasRoom(index) || index == 0) return "";
            if (RoomIsPrivate(index)) return "Private +" + Balance.Lot.PrivateRating.ToString("0.0#", System.Globalization.CultureInfo.InvariantCulture);
            if (!PrivateSize(RoomSeats(index))) return "Needs " + Balance.Lot.PrivateSeatsMin + " to " + Balance.Lot.PrivateSeatsMax + " seats";
            return "Only " + Balance.Lot.PrivateRoomsMax + " private rooms count";
        }

        // looks and paint are free, any time, and not an undo step; the plan is never changed in place
        private FloorPlan NewLooks()
        {
            State.Furniture.Plan = State.Furniture.Plan.Copy();
            return State.Furniture.Plan;
        }

        /// <summary>Name a room of your own building ("" = the default name). False when there is no such room.</summary>
        public bool RenameRoom(int index, string text)
        {
            if (Phase == DayPhase.GameOver || !OwnsHere || !HasRoom(index)) return false;
            FloorPlan p = NewLooks();
            p.EditLook(index).Name = FloorPlan.CleanName(text);
            p.LooksChanged();
            return true;
        }

        /// <summary>Why this room cannot get this style (null = it can). "" is the style chosen in the Style window.</summary>
        public string RoomStyleReason(int index, string id, int color = 0)
        {
            if (Phase == DayPhase.GameOver) return "The game is over.";
            if (!OwnsHere) return BuildLockedText;
            if (!HasRoom(index)) return "No such room.";
            if (string.IsNullOrEmpty(id)) return null;
            StyleItem i = StyleCatalog.Get(id);
            if (i == null || i.Kind != StyleKinds.Room || color < 0 || color >= i.ColorNames.Length) return "Unknown item.";
            return State.Style.Owns(id) ? null : "Buy it in the Style window first.";
        }

        public bool SetRoomStyle(int index, string id, int color = 0)
        {
            if (RoomStyleReason(index, id, color) != null) return false;
            FloorPlan p = NewLooks();
            RoomLook l = p.EditLook(index);
            l.Style = id ?? "";
            l.Color = l.Style.Length == 0 ? 0 : color;
            p.LooksChanged();
            return true;
        }

        /// <summary>Paint your own building outside ("" = the street's colour). The paint must be bought in the Style window.</summary>
        public bool SetPaint(string id)
        {
            if (Phase == DayPhase.GameOver || !OwnsHere) return false;
            id = id ?? "";
            if (id.Length > 0)
            {
                StyleItem i = StyleCatalog.Get(id);
                if (i == null || i.Kind != StyleKinds.Paint || !State.Style.Owns(id)) return false;
            }
            NewLooks().PaintId = id;
            return true;
        }
    }
}
