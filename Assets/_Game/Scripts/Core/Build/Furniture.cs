using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>One seat spot of a furniture item, in metres from the item's middle (before turning).</summary>
    public struct SeatSpot
    {
        public double Dx, Dz;
        public SeatSpot(double dx, double dz) { Dx = dx; Dz = dz; }
    }

    /// <summary>
    /// Something you can buy and place on a build area (step 3.1). Data only: the rules live in <see cref="FurnitureState"/>
    /// and <c>Simulation.Build.cs</c>. Ids are saved in files and never change.
    /// </summary>
    public sealed class FurnitureDef
    {
        public const string KindTable = "table";
        public const string KindSeating = "seating";
        public const string KindDecor = "decor";
        public const string StyleModern = "modern";
        public const string StyleRustic = "rustic";
        public const string StyleCute = "cute";

        public string Id;
        public string Name;
        public string Kind;          // table / seating / decor
        public string Style;         // modern / rustic / cute
        public double Price;
        public int W, D;             // footprint in cells before turning (width along x, depth along z)
        public SeatSpot[] SeatSpots = new SeatSpot[0];
        public double Cozy;
        public string[] ColorNames = new string[0];   // 0-3 choices; the first is the colour it is sold in
        public string[] Venues = { Balance.Build.StandVenue };

        public int Seats { get { return SeatSpots.Length; } }
        public bool HasSeats { get { return SeatSpots.Length > 0; } }
        public int Colors { get { return ColorNames.Length; } }
        public bool SoldAt(string venue) { return Array.IndexOf(Venues, venue) >= 0; }
        /// <summary>Cells along x / z once turned (odd turns swap them).</summary>
        public int WidthCells(int rot) { return (rot & 1) == 0 ? W : D; }
        public int DepthCells(int rot) { return (rot & 1) == 0 ? D : W; }
        public double Width(int rot) { return WidthCells(rot) * Balance.Build.CellSize; }
        public double Depth(int rot) { return DepthCells(rot) * Balance.Build.CellSize; }
    }

    /// <summary>A rectangle of ground where furniture can be placed (the stand's patio now, the restaurant's rooms later).</summary>
    public sealed class BuildArea
    {
        public string Id;
        public string Venue;
        public double X0, Z0, Width, Depth;
        public double Cell = Balance.Build.CellSize;
        public string[] Kinds = { FurnitureDef.KindTable, FurnitureDef.KindSeating, FurnitureDef.KindDecor };
        public int SeatCap;

        public static readonly BuildArea StandPatio = new BuildArea
        {
            Id = Balance.Build.StandAreaId,
            Venue = Balance.Build.StandVenue,
            X0 = Balance.Build.PatioX0,
            Z0 = Balance.Build.PatioZ0,
            Width = Balance.Build.PatioWidth,
            Depth = Balance.Build.PatioDepth,
            SeatCap = Balance.Build.StandSeatCap
        };

        /// <summary>Step 3.2: the dining room of a rented restaurant (one per neighbourhood; the same grid, wider and deeper than the patio).</summary>
        public static BuildArea Restaurant(string placeId)
        {
            return new BuildArea
            {
                Id = Balance.City.AreaPrefix + placeId,
                Venue = Balance.City.RestaurantVenue,
                X0 = Balance.City.RoomX0,
                Z0 = Balance.City.RoomZ0,
                Width = Balance.City.RoomWidth,
                Depth = Balance.City.RoomDepth,
                SeatCap = Balance.City.RestaurantSeatCap
            };
        }

        /// <summary>The area with this id (the patio, or the dining room of a neighbourhood you can rent), or null.</summary>
        public static BuildArea ById(string id)
        {
            if (id == StandPatio.Id) return StandPatio;
            if (id != null && id.StartsWith(Balance.City.AreaPrefix, StringComparison.Ordinal))
            {
                string place = id.Substring(Balance.City.AreaPrefix.Length);
                PlaceDef d = Catalog.Place(place);
                if (d != null && !d.IsCorner) return Restaurant(place);
            }
            return null;
        }

        public bool IsRestaurant { get { return Venue == Balance.City.RestaurantVenue; } }
        /// <summary>"patio" or "dining room", for refusal texts.</summary>
        public string Word { get { return IsRestaurant ? "dining room" : "patio"; } }

        public int CellsX { get { return (int)Math.Round(Width / Cell); } }
        public int CellsZ { get { return (int)Math.Round(Depth / Cell); } }
        public bool Allows(FurnitureDef d) { return d != null && Array.IndexOf(Kinds, d.Kind) >= 0 && d.SoldAt(Venue); }

        /// <summary>The middle of the item after snapping a wanted middle (for example the mouse) to the grid.</summary>
        public Vec2 Snap(FurnitureDef d, int rot, double mx, double mz)
        {
            double w = d.Width(rot), dd = d.Depth(rot);
            double x0 = X0 + Math.Round((mx - w / 2.0 - X0) / Cell) * Cell;
            double z0 = Z0 + Math.Round((mz - dd / 2.0 - Z0) / Cell) * Cell;
            return new Vec2(x0 + w / 2.0, z0 + dd / 2.0);
        }

        /// <summary>Is a footprint whole inside the area?</summary>
        public bool Contains(double x0, double z0, double x1, double z1)
        {
            const double e = 1e-6;
            return x0 >= X0 - e && z0 >= Z0 - e && x1 <= X0 + Width + e && z1 <= Z0 + Depth + e;
        }
    }

    /// <summary>One placed piece of furniture (saved in the "furniture" block).</summary>
    public sealed class PlacedItem
    {
        public int Uid;
        public string Id = "";
        public double X, Z;          // middle, metres
        public int Rot;              // 0-3, quarter turns
        public int Color;            // index into the item's colour choices
        public double Paid;          // what it cost (recolours are not counted)
        public bool Original;        // the table you start with (regulars' favourite seats)

        public FurnitureDef Def { get { return Catalog.FurnitureItem(Id); } }

        public PlacedItem Copy() { return new PlacedItem { Uid = Uid, Id = Id, X = X, Z = Z, Rot = Rot, Color = Color, Paid = Paid, Original = Original }; }

        /// <summary>Footprint in metres.</summary>
        public void Rect(out double x0, out double z0, out double x1, out double z1)
        {
            FurnitureDef d = Def;
            double w = d.Width(Rot), dd = d.Depth(Rot);
            x0 = X - w / 2.0; x1 = X + w / 2.0; z0 = Z - dd / 2.0; z1 = Z + dd / 2.0;
        }

        /// <summary>Where the seat spots are on the ground after turning.</summary>
        public Vec2 SeatPos(int i)
        {
            SeatSpot s = Def.SeatSpots[i];
            double dx = s.Dx, dz = s.Dz;
            for (int r = 0; r < (Rot & 3); r++) { double t = dx; dx = -dz; dz = t; }   // one quarter turn: (x, z) becomes (-z, x)
            return new Vec2(X + dx, Z + dz);
        }
    }

    /// <summary>
    /// Everything placed on the patio, in the order it was placed (seats are built in that order), plus the geometry
    /// rules (fits in the area, does not overlap). Money and guests are handled by <c>Simulation.Build.cs</c>.
    /// </summary>
    public sealed class FurnitureState
    {
        public int NextUid = 1;
        /// <summary>What is placed in the area you are in now (the patio at the stand, the dining room at a restaurant). Everything else reads this list.</summary>
        public readonly List<PlacedItem> Items = new List<PlacedItem>();
        /// <summary>Which area <see cref="Items"/> belongs to (step 3.2).</summary>
        public string AreaId = Balance.Build.StandAreaId;
        /// <summary>What is put away in the other area while you are away from it (the patio's items while you are at the restaurant), and its id ("" = nothing).</summary>
        public readonly List<PlacedItem> Other = new List<PlacedItem>();
        public string OtherAreaId = "";

        public static FurnitureState NewGame()
        {
            FurnitureState f = new FurnitureState();
            f.AddDefaultTable(true);
            return f;
        }

        /// <summary>A classic table where the old tables stood: the original one (table 1) or the second one (table 2).</summary>
        internal PlacedItem AddDefaultTable(bool original)
        {
            FurnitureDef d = Catalog.FurnitureItem(Catalog.FurnTableClassic);
            PlacedItem p = new PlacedItem
            {
                Uid = NextUid++, Id = d.Id, X = Balance.Build.OriginalX,
                Z = original ? Balance.Build.OriginalZ : Balance.Build.SecondTableZ,
                Rot = 0, Color = 0, Paid = original ? 0.0 : Catalog.Upgrade(Catalog.UpTable).Price, Original = original
            };
            Items.Add(p);
            return p;
        }

        public PlacedItem ByUid(int uid)
        {
            for (int i = 0; i < Items.Count; i++) if (Items[i].Uid == uid) return Items[i];
            return null;
        }

        public int IndexOf(int uid)
        {
            for (int i = 0; i < Items.Count; i++) if (Items[i].Uid == uid) return i;
            return -1;
        }

        public PlacedItem Original { get { for (int i = 0; i < Items.Count; i++) if (Items[i].Original) return Items[i]; return null; } }

        /// <summary>The stand's own table wherever you are now (the regulars' favourite): in the patio's items or put away. Null once it is sold.</summary>
        public PlacedItem StandOriginal
        {
            get
            {
                PlacedItem p = Original;
                if (p != null) return p;
                for (int i = 0; i < Other.Count; i++) if (Other[i].Original) return Other[i];
                return null;
            }
        }

        public bool AtRestaurant { get { return AreaId != Balance.Build.StandAreaId; } }

        /// <summary>
        /// Move into a rented restaurant: the patio's items are put away, the dining room starts with the two old tables (paid $0, they sell
        /// for $0). Whatever was left of an older lease is gone.
        /// </summary>
        internal void EnterRestaurant(string areaId)
        {
            if (AtRestaurant) LeaveRestaurant();
            Other.Clear();
            Other.AddRange(Items);
            Items.Clear();
            OtherAreaId = AreaId;
            AreaId = areaId;
            FurnitureDef d = Catalog.FurnitureItem(Catalog.FurnTableClassic);
            for (int i = 0; i < Balance.City.FreeTables; i++)
                Items.Add(new PlacedItem { Uid = NextUid++, Id = d.Id, X = Balance.City.FreeTableX, Z = i == 0 ? Balance.City.FreeTable1Z : Balance.City.FreeTable2Z, Rot = 0, Color = 0, Paid = 0.0, Original = false });
        }

        /// <summary>Back to the stand: the dining room's items go (the lease is over), the patio's items come back.</summary>
        internal void LeaveRestaurant()
        {
            if (!AtRestaurant) return;
            Items.Clear();
            Items.AddRange(Other);
            Other.Clear();
            AreaId = Balance.Build.StandAreaId;
            OtherAreaId = "";
        }

        public int SeatCount { get { int n = 0; for (int i = 0; i < Items.Count; i++) n += Items[i].Def.Seats; return n; } }

        /// <summary>Tables and benches placed (what "second table" means now).</summary>
        public int SeatingItems { get { int n = 0; for (int i = 0; i < Items.Count; i++) if (Items[i].Def.HasSeats) n++; return n; } }

        public double CozyPoints { get { double c = 0; for (int i = 0; i < Items.Count; i++) c += Items[i].Def.Cozy; return c; } }

        /// <summary>Cozy points as one guest sees them: items that match their taste count x1.5.</summary>
        public double CozyPointsFor(string taste)
        {
            double c = 0;
            for (int i = 0; i < Items.Count; i++)
            {
                FurnitureDef d = Items[i].Def;
                c += d.Cozy * (taste != null && d.Style == taste ? Balance.Build.TasteFactor : 1.0);
            }
            return c;
        }

        /// <summary>Why this footprint does not work in this area (null = it fits). <paramref name="ignoreUid"/> is an item that is being moved.</summary>
        public string FitReason(BuildArea area, FurnitureDef d, int rot, double cx, double cz, int ignoreUid)
        {
            double w = d.Width(rot), dd = d.Depth(rot);
            double x0 = cx - w / 2.0, x1 = cx + w / 2.0, z0 = cz - dd / 2.0, z1 = cz + dd / 2.0;
            if (!area.Contains(x0, z0, x1, z1)) return "That is outside the " + area.Word + ".";
            const double e = 1e-6;
            for (int i = 0; i < Items.Count; i++)
            {
                PlacedItem o = Items[i];
                if (o.Uid == ignoreUid) continue;
                double a0, b0, a1, b1;
                o.Rect(out a0, out b0, out a1, out b1);
                if (x0 < a1 - e && a0 < x1 - e && z0 < b1 - e && b0 < z1 - e) return "Something is already there.";
            }
            return null;
        }

        // ---------- save / load ----------

        internal void Save(SaveState s)
        {
            FurnitureSave f = new FurnitureSave { NextUid = NextUid };
            // the patio's items first (no "area", like before), then the dining room's, whichever list holds them now
            List<PlacedItem> stand = AtRestaurant ? Other : Items;
            List<PlacedItem> room = AtRestaurant ? Items : Other;
            string roomId = AtRestaurant ? AreaId : OtherAreaId;
            for (int i = 0; i < stand.Count; i++) f.Items.Add(ToSave(stand[i], null));
            for (int i = 0; i < room.Count; i++) f.Items.Add(ToSave(room[i], roomId));
            s.Furniture = f;
        }

        private static FurnitureItemSave ToSave(PlacedItem p, string area)
        {
            return new FurnitureItemSave { Uid = p.Uid, Id = p.Id, X = p.X, Z = p.Z, Rot = p.Rot, Color = p.Color, Paid = p.Paid, Original = p.Original, Area = string.IsNullOrEmpty(area) ? null : area };
        }

        /// <summary>
        /// Restore from a save. No block: the default layout, plus the second table when the old "Extra table" is owned.
        /// With a block, silly values are fixed in this order: unknown ids dropped, items outside the area dropped, overlapping
        /// items dropped (first placed wins), more seats than the cap dropped; turn and colour clamped, negative paid = 0.
        /// </summary>
        internal void Load(SaveState s, ICollection<string> owned, string restaurantAreaId = null, bool hereIsRestaurant = false)
        {
            Items.Clear();
            Other.Clear();
            AreaId = Balance.Build.StandAreaId;
            OtherAreaId = "";
            NextUid = 1;
            FurnitureSave f = s.Furniture;
            if (f == null)
            {
                AddDefaultTable(true);
                if (owned.Contains(Catalog.UpTable)) AddDefaultTable(false);
                if (hereIsRestaurant && restaurantAreaId != null)   // a restaurant save without furniture (hand-made): an empty dining room, the patio waits
                {
                    Other.AddRange(Items); Items.Clear();
                    OtherAreaId = Balance.Build.StandAreaId; AreaId = restaurantAreaId;
                }
                return;
            }
            List<FurnitureItemSave> saved = f.Items ?? new List<FurnitureItemSave>();   // a hand-edited "items": null is an empty list
            List<FurnitureItemSave> standSaved = new List<FurnitureItemSave>(), roomSaved = new List<FurnitureItemSave>();
            for (int i = 0; i < saved.Count; i++)
            {
                FurnitureItemSave o = saved[i];
                if (o == null) continue;                                                     // a hand-edited null entry
                if (string.IsNullOrEmpty(o.Area) || o.Area == Balance.Build.StandAreaId) standSaved.Add(o);
                else if (restaurantAreaId != null && o.Area == restaurantAreaId) roomSaved.Add(o);   // any other area is not the one you rent: dropped
            }
            HashSet<int> uids = new HashSet<int>();
            int maxUid = 0;
            List<PlacedItem> stand = Sanitize(standSaved, BuildArea.StandPatio, true, uids, ref maxUid);
            List<PlacedItem> room = restaurantAreaId == null ? new List<PlacedItem>() : Sanitize(roomSaved, BuildArea.ById(restaurantAreaId), false, uids, ref maxUid);
            NextUid = Math.Max(Math.Max(1, f.NextUid), maxUid + 1);
            for (int i = 0; i < stand.Count; i++) if (stand[i].Uid == 0) stand[i].Uid = NextUid++;
            for (int i = 0; i < room.Count; i++) if (room[i].Uid == 0) room[i].Uid = NextUid++;
            if (hereIsRestaurant && restaurantAreaId != null)
            {
                Items.AddRange(room); AreaId = restaurantAreaId;
                Other.AddRange(stand); OtherAreaId = Balance.Build.StandAreaId;
            }
            else
            {
                Items.AddRange(stand);
                Other.AddRange(room); OtherAreaId = restaurantAreaId ?? "";
            }
        }

        /// <summary>The load fixes for one area (see <see cref="Load"/>); the original table only exists on the patio.</summary>
        private List<PlacedItem> Sanitize(List<FurnitureItemSave> saved, BuildArea area, bool allowOriginal, HashSet<int> uids, ref int maxUid)
        {
            List<PlacedItem> raw = new List<PlacedItem>();
            for (int i = 0; i < saved.Count; i++)
            {
                FurnitureItemSave o = saved[i];
                FurnitureDef d = Catalog.FurnitureItem(o.Id);
                if (d == null || !area.Allows(d)) continue;                                   // unknown id
                if (double.IsNaN(o.X) || double.IsNaN(o.Z) || double.IsInfinity(o.X) || double.IsInfinity(o.Z)) continue;
                PlacedItem p = new PlacedItem
                {
                    Uid = o.Uid, Id = d.Id, X = o.X, Z = o.Z,
                    Rot = Math.Max(0, Math.Min(3, o.Rot)),
                    Color = Math.Max(0, Math.Min(Math.Max(0, d.Colors - 1), o.Color)),
                    Paid = double.IsNaN(o.Paid) || double.IsInfinity(o.Paid) ? 0.0 : Math.Max(0.0, o.Paid),   // infinity would refund infinite cash on a sell
                    Original = allowOriginal && o.Original
                };
                raw.Add(p);
            }
            // out of the area
            List<PlacedItem> inside = new List<PlacedItem>();
            for (int i = 0; i < raw.Count; i++)
            {
                double a0, b0, a1, b1;
                raw[i].Rect(out a0, out b0, out a1, out b1);
                if (area.Contains(a0, b0, a1, b1)) inside.Add(raw[i]);
            }
            // overlapping (first placed wins) and over the seat cap
            List<PlacedItem> kept = new List<PlacedItem>();
            int seats = 0;
            bool haveOriginal = false;
            for (int i = 0; i < inside.Count; i++)
            {
                PlacedItem p = inside[i];
                bool clash = false;
                for (int k = 0; k < kept.Count && !clash; k++)
                {
                    double x0, z0, x1, z1, a0, b0, a1, b1;
                    p.Rect(out x0, out z0, out x1, out z1);
                    kept[k].Rect(out a0, out b0, out a1, out b1);
                    const double e = 1e-6;
                    if (x0 < a1 - e && a0 < x1 - e && z0 < b1 - e && b0 < z1 - e) clash = true;
                }
                if (clash) continue;
                if (seats + p.Def.Seats > area.SeatCap) continue;
                seats += p.Def.Seats;
                if (p.Original && (haveOriginal || p.Id != Catalog.FurnTableClassic)) p.Original = false;
                if (p.Original) haveOriginal = true;
                if (p.Uid <= 0 || !uids.Add(p.Uid)) p.Uid = 0;   // numbers are handed out again by the caller
                else maxUid = Math.Max(maxUid, p.Uid);
                kept.Add(p);
            }
            return kept;
        }
    }
}
