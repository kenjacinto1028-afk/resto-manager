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

        public static BuildArea ById(string id) { return id == StandPatio.Id ? StandPatio : null; }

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
        public readonly List<PlacedItem> Items = new List<PlacedItem>();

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
            if (!area.Contains(x0, z0, x1, z1)) return "That is outside the patio.";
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
            for (int i = 0; i < Items.Count; i++)
            {
                PlacedItem p = Items[i];
                f.Items.Add(new FurnitureItemSave { Uid = p.Uid, Id = p.Id, X = p.X, Z = p.Z, Rot = p.Rot, Color = p.Color, Paid = p.Paid, Original = p.Original });
            }
            s.Furniture = f;
        }

        /// <summary>
        /// Restore from a save. No block: the default layout, plus the second table when the old "Extra table" is owned.
        /// With a block, silly values are fixed in this order: unknown ids dropped, items outside the area dropped, overlapping
        /// items dropped (first placed wins), more seats than the cap dropped; turn and colour clamped, negative paid = 0.
        /// </summary>
        internal void Load(SaveState s, ICollection<string> owned)
        {
            Items.Clear();
            NextUid = 1;
            FurnitureSave f = s.Furniture;
            if (f == null)
            {
                AddDefaultTable(true);
                if (owned.Contains(Catalog.UpTable)) AddDefaultTable(false);
                return;
            }
            BuildArea area = BuildArea.StandPatio;
            List<PlacedItem> raw = new List<PlacedItem>();
            int maxUid = 0;
            List<FurnitureItemSave> saved = f.Items ?? new List<FurnitureItemSave>();   // a hand-edited "items": null is an empty list
            for (int i = 0; i < saved.Count; i++)
            {
                FurnitureItemSave o = saved[i];
                if (o == null) continue;                                                     // a hand-edited null entry
                FurnitureDef d = Catalog.FurnitureItem(o.Id);
                if (d == null || !area.Allows(d)) continue;                                   // unknown id
                if (double.IsNaN(o.X) || double.IsNaN(o.Z) || double.IsInfinity(o.X) || double.IsInfinity(o.Z)) continue;
                PlacedItem p = new PlacedItem
                {
                    Uid = o.Uid, Id = d.Id, X = o.X, Z = o.Z,
                    Rot = Math.Max(0, Math.Min(3, o.Rot)),
                    Color = Math.Max(0, Math.Min(Math.Max(0, d.Colors - 1), o.Color)),
                    Paid = double.IsNaN(o.Paid) || double.IsInfinity(o.Paid) ? 0.0 : Math.Max(0.0, o.Paid),   // infinity would refund infinite cash on a sell
                    Original = o.Original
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
            int seats = 0;
            bool haveOriginal = false;
            HashSet<int> uids = new HashSet<int>();
            for (int i = 0; i < inside.Count; i++)
            {
                PlacedItem p = inside[i];
                if (FitReason(area, p.Def, p.Rot, p.X, p.Z, -1) != null) continue;
                if (seats + p.Def.Seats > area.SeatCap) continue;
                seats += p.Def.Seats;
                if (p.Original && (haveOriginal || p.Id != Catalog.FurnTableClassic)) p.Original = false;
                if (p.Original) haveOriginal = true;
                if (p.Uid <= 0 || !uids.Add(p.Uid)) p.Uid = 0;   // numbers are handed out again below
                else maxUid = Math.Max(maxUid, p.Uid);
                Items.Add(p);
            }
            NextUid = Math.Max(Math.Max(1, f.NextUid), maxUid + 1);
            for (int i = 0; i < Items.Count; i++) if (Items[i].Uid == 0) Items[i].Uid = NextUid++;
        }
    }
}
