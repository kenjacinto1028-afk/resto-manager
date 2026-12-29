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
        public const string KindMachine = "machine";      // step 3.3: the kitchen's grill, fryer and drinks station
        public const string MachineGrill = "grill";
        public const string MachineFryer = "fryer";
        public const string MachineDrinks = "drinks";
        public const string MachineTill = "till";         // step 3.4: the second till on the counter (fixed, window 2)
        public const string MachineWalkIn = "walkin";     // step 3.6: the walk-in cooler behind the kitchen (fixed)
        public const string MachineOven = "oven";         // step 3.7: the big machines
        public const string MachinePasta = "pasta";
        public const string MachinePlancha = "plancha";
        public const string MachineSteamer = "steamer";
        public const string MachineWok = "wok";           // menu pack 2: the wok burner (Filipino food; Chinese wok dishes too)
        public const string MachineBamboo = "bamboo";     // menu pack 3: the bamboo steamer (Chinese dim sum)
        public const string MachineKoreanGrill = "kgrill"; // menu pack 4: the Korean grill (hot stone bowls, bulgogi and the little table grills)
        public const string MachineTandoor = "tandoor";   // menu pack 5: the clay oven (Indian food)
        public const string MachineStockPot = "stockpot"; // step 4.7: the broth pot (ramen)
        public const string MachineNoodle = "noodle";     // step 4.7: the noodle boiler (ramen, gyoza, green tea)
        public const string MachineBar = "bar";           // step 4.8: the bar counter (pub food)
        public const string MachineRange = "range";       // step 5.3: range + oven
        public const string MachineRotisserie = "rotisserie";   // menu pack 8: the vertical rotisserie (shawarma)
        public const string MachineWineFridge = "winefridge";
        public const string MachineTaps = "taps";         // step 4.8: the beer taps
        public const string StyleModern = "modern";
        public const string StyleRustic = "rustic";
        public const string StyleCute = "cute";

        public string Id;
        public string Name;
        public string Kind;          // table / seating / decor / machine
        public string Machine = "";  // step 3.3: grill / fryer / drinks for a machine, "" for the rest. A machine is worked from its +z side at turn 0.
        public string Style;         // modern / rustic / cute
        public double Price;
        public int W, D;             // footprint in cells before turning (width along x, depth along z)
        public SeatSpot[] SeatSpots = new SeatSpot[0];
        public double Cozy;
        public string[] ColorNames = new string[0];   // 0-3 choices; the first is the colour it is sold in
        public string[] Venues = { Balance.Build.StandVenue };
        /// <summary>Step 3.4: stands in one fixed place (the second till): no move, no turn, not placed with the mouse.</summary>
        public bool Fixed;
        /// <summary>Step 3.7: a big machine (bought, one of each; not one of the kitchen's free ones or a second copy).</summary>
        public bool Big;
        /// <summary>Step 4.5: chapters you must have completed before the Shop sells it (0 = always).</summary>
        public int UnlockChapters;
        /// <summary>Step 4.5: what the item does, for the Shop card ("" = only looks and cozy points).</summary>
        public string Effect = "";

        public int Seats { get { return SeatSpots.Length; } }
        public bool IsMachine { get { return Kind == KindMachine; } }
        /// <summary>The plural word for refusal texts: "Machines", "Tables", "Benches", "Decorations".</summary>
        public string KindWord { get { return Kind == KindMachine ? "Machines" : Kind == KindTable ? "Tables" : Kind == KindSeating ? "Benches" : "Decorations"; } }
        public bool HasSeats { get { return SeatSpots.Length > 0; } }
        public int Colors { get { return ColorNames.Length; } }
        public bool SoldAt(string venue) { return Array.IndexOf(Venues, venue) >= 0; }
        /// <summary>Cells along x / z once turned (odd turns swap them).</summary>
        public int WidthCells(int rot) { return (rot & 1) == 0 ? W : D; }
        public int DepthCells(int rot) { return (rot & 1) == 0 ? D : W; }
        public double Width(int rot) { return WidthCells(rot) * Balance.Build.CellSize; }
        public double Depth(int rot) { return DepthCells(rot) * Balance.Build.CellSize; }
    }

    /// <summary>A part of a build area that only allows some kinds (step 3.3: the restaurant's kitchen and dining room).</summary>
    public sealed class BuildZone
    {
        public string Name;          // "kitchen", "dining room"
        public double X0, Z0, X1, Z1;
        public string[] Kinds;

        public bool Holds(double x0, double z0, double x1, double z1)
        {
            const double e = 1e-6;
            return x0 >= X0 - e && z0 >= Z0 - e && x1 <= X1 + e && z1 <= Z1 + e;
        }

        public bool AllowsKind(string kind) { return Array.IndexOf(Kinds, kind) >= 0; }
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
        /// <summary>Step 3.3: rooms inside the area (null = the whole area allows <see cref="Kinds"/>). An item must fit whole inside one room that allows its kind.</summary>
        public BuildZone[] Zones;
        /// <summary>Step 5.4: the floor of an own building (null = the whole room is floor). Zones are then the largest lot's boxes.</summary>
        public FloorPlan Plan;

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

        /// <summary>Step 3.2/3.3: a rented restaurant. One area with two rooms: the kitchen (machines) and the dining room (tables, benches, decor).</summary>
        public static BuildArea Restaurant(string placeId)
        {
            // step 9.4: rooms in Kirabashi are half as deep: the back of the floor is somebody else's
            bool tiny = World.CityOf(placeId) == World.Kirabashi;
            double back = tiny ? Balance.City.RoomZ0 + Balance.City.RoomDepth - Balance.World.RoomDepth : Balance.City.RoomZ0;
            return new BuildArea
            {
                Id = Balance.City.AreaPrefix + placeId,
                Venue = Balance.City.RestaurantVenue,
                X0 = Balance.Kitchen.X0,
                Z0 = Balance.City.RoomZ0,
                Width = Balance.City.RoomX0 + Balance.City.RoomWidth - Balance.Kitchen.X0,   // x -4.5 to 12.0
                Depth = Balance.City.RoomDepth,
                Kinds = new[] { FurnitureDef.KindTable, FurnitureDef.KindSeating, FurnitureDef.KindDecor, FurnitureDef.KindMachine },
                SeatCap = tiny ? Balance.World.Seats : Balance.City.RestaurantSeatCap,
                Zones = new[]
                {
                    new BuildZone { Name = "kitchen", X0 = Balance.Kitchen.X0, Z0 = Balance.Kitchen.Z0, X1 = Balance.Kitchen.X1, Z1 = Balance.Kitchen.Z1, Kinds = new[] { FurnitureDef.KindMachine } },
                    new BuildZone { Name = "dining room", X0 = Balance.City.RoomX0, Z0 = back, X1 = Balance.City.RoomX0 + Balance.City.RoomWidth, Z1 = Balance.City.RoomZ0 + Balance.City.RoomDepth,
                        Kinds = new[] { FurnitureDef.KindTable, FurnitureDef.KindSeating, FurnitureDef.KindDecor } }
                }
            };
        }

        /// <summary>Step 5.4: an own building. The same id as the rented restaurant on that street; the zones are the largest lot, the floor says the rest.</summary>
        public static BuildArea OwnLot(string placeId, FloorPlan plan)
        {
            BuildArea a = Restaurant(placeId);
            a.X0 = Balance.Lot.KitchenX0; a.Z0 = Balance.Lot.KitchenZ0;
            a.Width = Balance.Lot.DiningX0 + Balance.Lot.DiningCellsX * Balance.Build.CellSize - a.X0;   // x -8.5 to 16.0
            a.Depth = Balance.City.RoomZ0 + Balance.City.RoomDepth - a.Z0;
            bool tiny = World.CityOf(placeId) == World.Kirabashi;   // step 9.4
            a.SeatCap = tiny ? Balance.World.OwnSeats : Balance.Lot.SeatCap;
            a.Plan = plan;
            a.Zones[0].X0 = Balance.Lot.KitchenX0; a.Zones[0].Z0 = Balance.Lot.KitchenZ0;
            a.Zones[1].Z0 = tiny ? Balance.City.RoomZ0 + Balance.City.RoomDepth - Balance.World.OwnRoomDepth : Balance.Lot.DiningZ0; a.Zones[1].X1 = a.X0 + a.Width;
            return a;
        }

        /// <summary>Step 5.4: the area you are in now: <see cref="ById"/> plus the floor of an own building. Use this wherever the current area is meant.</summary>
        public static BuildArea For(FurnitureState f) { return For(f.AreaId, f.Plan); }

        public static BuildArea For(string areaId, FloorPlan plan)
        {
            BuildArea a = ById(areaId);
            return plan != null && a != null && a.IsRestaurant ? OwnLot(areaId.Substring(Balance.City.AreaPrefix.Length), plan) : a;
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

        /// <summary>
        /// Why a footprint is not in a room that allows this kind (null = it is). "Machines go in the kitchen." when it is whole inside the other room,
        /// "That is outside the dining room." when it is in neither (the aisle, the edge, a footprint across the partition).
        /// </summary>
        public string ZoneReason(FurnitureDef d, double x0, double z0, double x1, double z1)
        {
            if (Zones == null) return null;
            BuildZone other = null;
            for (int i = 0; i < Zones.Length; i++)
            {
                if (!Zones[i].Holds(x0, z0, x1, z1)) continue;
                // step 5.4: in an own building every cell under it must be floor too
                if (Zones[i].AllowsKind(d.Kind))
                {
                    if (Plan == null) return null;
                    if (!Plan.Covers(d.Kind == FurnitureDef.KindMachine, x0, z0, x1, z1)) return "That is outside the " + Zones[i].Name + ".";
                    return d.Kind != FurnitureDef.KindMachine && Plan.WallInside(x0, z0, x1, z1) ? FloorPlan.WallInWayText : null;   // step 5.4b
                }
                other = Zones[i];
            }
            if (other == null) return "That is outside the " + Word + ".";
            for (int i = 0; i < Zones.Length; i++) if (Zones[i].AllowsKind(d.Kind)) return d.KindWord + " go in the " + Zones[i].Name + ".";
            return "That does not fit here.";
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
        /// <summary>Step 5.4: the floor of the restaurant you are in when the building is yours (null = a rented shell, or the stand). Site data: it parks with the site.</summary>
        public FloorPlan Plan { get; internal set; }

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
        internal void EnterRestaurant(string areaId, ICollection<string> owned, FloorPlan plan = null)
        {
            if (AtRestaurant) LeaveRestaurant();
            Other.Clear();
            Other.AddRange(Items);
            Items.Clear();
            OtherAreaId = AreaId;
            AreaId = areaId;
            Plan = plan;
            FurnitureDef d = Catalog.FurnitureItem(Catalog.FurnTableClassic);
            bool tiny = World.CityOf(areaId.Substring(Balance.City.AreaPrefix.Length)) == World.Kirabashi;   // step 9.4
            for (int i = 0; i < Balance.City.FreeTables; i++)
                Items.Add(new PlacedItem { Uid = NextUid++, Id = d.Id, X = tiny && i > 0 ? Balance.World.FreeTable2X : Balance.City.FreeTableX, Z = tiny ? Balance.World.FreeTableZ : i == 0 ? Balance.City.FreeTable1Z : Balance.City.FreeTable2Z, Rot = 0, Color = 0, Paid = 0.0, Original = false });
            EnsureMachines(owned);   // step 3.3: the kitchen comes with its machines
        }

        // ---------- machines (step 3.3) ----------

        /// <summary>How many placed machines have this role.</summary>
        public int MachineCount(string role)
        {
            int n = 0;
            for (int i = 0; i < Items.Count; i++) if (Items[i].Def.IsMachine && Items[i].Def.Machine == role) n++;
            return n;
        }

        /// <summary>Step 3.4: all placed machines with this role, in the order they were placed.</summary>
        public List<PlacedItem> MachinesOf(string role)
        {
            List<PlacedItem> l = new List<PlacedItem>();
            for (int i = 0; i < Items.Count; i++) if (Items[i].Def.IsMachine && Items[i].Def.Machine == role) l.Add(Items[i]);
            return l;
        }

        /// <summary>Step 3.4: is the second till placed?</summary>
        public bool HasTill2 { get { return MachineCount(FurnitureDef.MachineTill) > 0; } }

        /// <summary>Step 3.4: the machine copies you bought (grill or fryer with Paid above 0, not the free first copies).</summary>
        public int PaidMachines { get { int n = 0; for (int i = 0; i < Items.Count; i++) if (Items[i].Def.IsMachine && !Items[i].Def.Fixed && !Items[i].Def.Big && Items[i].Paid > 0) n++; return n; } }

        /// <summary>The placed machine with this role (the first), or null.</summary>
        public PlacedItem MachineOf(string role)
        {
            for (int i = 0; i < Items.Count; i++) if (Items[i].Def.IsMachine && Items[i].Def.Machine == role) return Items[i];
            return null;
        }

        /// <summary>Does staff reach every machine if this item stood at this spot (an item that is being moved is ignored where it was)? Null = yes, otherwise the role that is cut off.</summary>
        public string UnreachableWith(PlacedItem candidate)
        {
            List<PlacedItem> l = new List<PlacedItem>();
            for (int i = 0; i < Items.Count; i++) if (candidate == null || Items[i].Uid != candidate.Uid) l.Add(Items[i]);
            if (candidate != null) l.Add(candidate);
            return KitchenMap.Compute(l, Plan).Unreachable;
        }

        /// <summary>
        /// Put every missing machine at its default spot (the fryer only when you own it). A taken default spot is replaced by the first spot that fits,
        /// scanning the kitchen from the back-left row by row. Returns true when something was added. Does nothing away from the restaurant.
        /// </summary>
        internal bool EnsureMachines(ICollection<string> owned)
        {
            if (!AtRestaurant) return false;
            BuildArea area = BuildArea.For(this);
            if (area == null || area.Zones == null) return false;
            bool added = false;
            for (int m = 0; m < Catalog.Machines.Length; m++)
            {
                FurnitureDef d = Catalog.Machines[m];
                if (d.Fixed) continue;   // step 3.4: the till is bought, not given
                if (d.Machine == FurnitureDef.MachineFryer && !owned.Contains(Catalog.UpFryer)) continue;
                while (MachineCount(d.Machine) < Balance.Kitchen.FreeCopies)
                {
                    double x, z;
                    if (!FindMachineSpot(area, d, out x, out z)) break;
                    Items.Add(new PlacedItem { Uid = NextUid++, Id = d.Id, X = x, Z = z, Rot = 0, Color = 0, Paid = 0.0, Original = false });
                    added = true;
                }
            }
            return added;
        }

        private bool FindMachineSpot(BuildArea area, FurnitureDef d, out double x, out double z)
        {
            double dx = d.Id == Catalog.FurnGrill ? Balance.Kitchen.GrillX : d.Id == Catalog.FurnFryer ? Balance.Kitchen.FryerX : Balance.Kitchen.DrinksX;
            double dz = d.Id == Catalog.FurnGrill ? Balance.Kitchen.GrillZ : d.Id == Catalog.FurnFryer ? Balance.Kitchen.FryerZ : Balance.Kitchen.DrinksZ;
            if (MachineSpotOk(area, d, dx, dz)) { x = dx; z = dz; return true; }
            for (int iz = 0; iz < KitchenMap.CellsZ; iz++)
                for (int ix = 0; ix < KitchenMap.CellsX; ix++)
                {
                    double cx = KitchenMap.X0 + (ix + d.W / 2.0) * area.Cell, cz = KitchenMap.Z0 + (iz + d.D / 2.0) * area.Cell;
                    if (MachineSpotOk(area, d, cx, cz)) { x = cx; z = cz; return true; }
                }
            x = 0; z = 0;
            return false;
        }

        private bool MachineSpotOk(BuildArea area, FurnitureDef d, double cx, double cz)
        {
            if (FitReason(area, d, 0, cx, cz, -1) != null) return false;
            return UnreachableWith(new PlacedItem { Uid = -1, Id = d.Id, X = cx, Z = cz, Rot = 0 }) == null;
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
            Plan = null;
        }

        public int SeatCount { get { int n = 0; for (int i = 0; i < Items.Count; i++) n += Items[i].Def.Seats; return n; } }

        /// <summary>Tables and benches placed (what "second table" means now).</summary>
        public int SeatingItems { get { int n = 0; for (int i = 0; i < Items.Count; i++) if (Items[i].Def.HasSeats) n++; return n; } }

        public double CozyPoints { get { double c = Plan == null ? 0.0 : Plan.WindowCozy; for (int i = 0; i < Items.Count; i++) c += Items[i].Def.Cozy; return c; } }

        /// <summary>Cozy points as one guest sees them: items that match their taste count x1.5.</summary>
        public double CozyPointsFor(string taste)
        {
            double c = Plan == null ? 0.0 : Plan.WindowCozy;   // step 5.4b: windows
            for (int i = 0; i < Items.Count; i++)
            {
                FurnitureDef d = Items[i].Def;
                c += d.Cozy * (taste != null && d.Style == taste ? Balance.Build.TasteFactor : 1.0);
            }
            return c;
        }

        /// <summary>The one spot a fixed item stands in (the second till on the counter, the walk-in behind the back wall).</summary>
        public static Vec2 FixedSpot(FurnitureDef d, FloorPlan plan = null)
        {
            if (d.Machine != FurnitureDef.MachineWalkIn) return new Vec2(Balance.Kitchen.Till2X, Balance.Kitchen.Till2Z);
            return plan != null ? plan.WalkInSpot : new Vec2(Balance.Storage.WalkInX, Balance.Storage.WalkInZ);   // step 5.4: it stands behind your own back wall
        }

        private static bool AtFixedSpot(FurnitureDef d, int rot, double x, double z, FloorPlan plan)
        {
            Vec2 s = FixedSpot(d, plan);
            return rot == 0 && Math.Abs(x - s.X) < 1e-6 && Math.Abs(z - s.Z) < 1e-6;
        }

        /// <summary>Why this footprint does not work in this area (null = it fits). <paramref name="ignoreUid"/> is an item that is being moved.</summary>
        public string FitReason(BuildArea area, FurnitureDef d, int rot, double cx, double cz, int ignoreUid)
        {
            double w = d.Width(rot), dd = d.Depth(rot);
            double x0 = cx - w / 2.0, x1 = cx + w / 2.0, z0 = cz - dd / 2.0, z1 = cz + dd / 2.0;
            // step 3.6: the walk-in stands behind the back wall, outside the area
            if (d.Machine != FurnitureDef.MachineWalkIn && !area.Contains(x0, z0, x1, z1)) return "That is outside the " + area.Word + ".";
            if (d.Fixed)
            {
                // step 3.4: the second till stands in one place on the counter, outside both rooms
                if (!AtFixedSpot(d, rot, cx, cz, area.Plan)) return d.Machine == FurnitureDef.MachineWalkIn ? "The walk-in only goes behind the kitchen." : "The till only goes on the counter.";
            }
            else
            {
                string zone = area.ZoneReason(d, x0, z0, x1, z1);
                if (zone != null) return zone;
            }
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

        /// <summary>Step 5.4: after the floor changed, the walk-in stands behind the new back wall.</summary>
        internal void PlaceWalkIn()
        {
            for (int i = 0; i < Items.Count; i++)
                if (Items[i].Def.Machine == FurnitureDef.MachineWalkIn)
                {
                    Vec2 s = FixedSpot(Items[i].Def, Plan);
                    Items[i].X = s.X; Items[i].Z = s.Z;
                }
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
        internal void Load(SaveState s, ICollection<string> owned, string restaurantAreaId = null, bool hereIsRestaurant = false, FloorPlan plan = null)
        {
            Plan = hereIsRestaurant && restaurantAreaId != null ? plan : null;   // step 5.4
            LotDroppedPaid = 0; LotDropped = 0;
            Items.Clear();
            Other.Clear();
            AreaId = Balance.Build.StandAreaId;
            OtherAreaId = "";
            NextUid = 1;
            LoadRefund = 0;
            FurnitureSave f = s.Furniture;
            if (f == null)
            {
                AddDefaultTable(true);
                if (owned.Contains(Catalog.UpTable)) AddDefaultTable(false);
                if (hereIsRestaurant && restaurantAreaId != null)   // a restaurant save without furniture (hand-made): an empty dining room, the patio waits
                {
                    Other.AddRange(Items); Items.Clear();
                    OtherAreaId = Balance.Build.StandAreaId; AreaId = restaurantAreaId;
                    EnsureMachines(owned);   // step 3.3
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
            List<PlacedItem> room = restaurantAreaId == null ? new List<PlacedItem>() : Sanitize(roomSaved, BuildArea.For(restaurantAreaId, Plan), false, uids, ref maxUid);
            NextUid = Math.Max(Math.Max(1, f.NextUid), maxUid + 1);
            for (int i = 0; i < stand.Count; i++) if (stand[i].Uid == 0) stand[i].Uid = NextUid++;
            for (int i = 0; i < room.Count; i++) if (room[i].Uid == 0) room[i].Uid = NextUid++;
            if (hereIsRestaurant && restaurantAreaId != null)
            {
                Items.AddRange(room); AreaId = restaurantAreaId;
                Other.AddRange(stand); OtherAreaId = Balance.Build.StandAreaId;
                LoadRefund += DropFryerMachine(owned);
                EnsureMachines(owned);   // step 3.3: a restaurant save from before the machines gets the three defaults
            }
            else
            {
                Items.AddRange(stand);
                Other.AddRange(room); OtherAreaId = restaurantAreaId ?? "";
            }
        }

        /// <summary>Step 5.1: swap the dining room you are in for another restaurant's (the patio stays put away), with the same clean-up as a load.</summary>
        internal void LoadRoom(List<FurnitureItemSave> saved, string areaId, ICollection<string> owned, FloorPlan plan = null)
        {
            Plan = plan;
            LotDroppedPaid = 0; LotDropped = 0;
            Items.Clear();
            AreaId = areaId;
            LoadRefund = 0;
            HashSet<int> uids = new HashSet<int>();
            for (int i = 0; i < Other.Count; i++) uids.Add(Other[i].Uid);
            int maxUid = 0;
            List<PlacedItem> room = Sanitize(saved, BuildArea.For(areaId, Plan), false, uids, ref maxUid);
            NextUid = Math.Max(NextUid, maxUid + 1);
            for (int i = 0; i < room.Count; i++) if (room[i].Uid == 0) room[i].Uid = NextUid++;
            Items.AddRange(room);
            LoadRefund += DropFryerMachine(owned);
            EnsureMachines(owned);
        }

        /// <summary>A fryer machine without the Fryer upgrade is not a real thing: it goes. A bought second fryer is sold back for half; that cash is returned.</summary>
        internal double DropFryerMachine(ICollection<string> owned)
        {
            double refund = 0;
            if (owned.Contains(Catalog.UpFryer)) return refund;
            for (int i = Items.Count - 1; i >= 0; i--)
                if (Items[i].Def.IsMachine && Items[i].Def.Machine == FurnitureDef.MachineFryer) { refund += Items[i].Paid * Balance.Build.SellBackFactor; Items.RemoveAt(i); }
            return refund;
        }

        /// <summary>Step 3.4: cash owed to the player by load fixes (a second grill or fryer without the second till is sold back for half). The caller adds it to the wallet.</summary>
        internal double LoadRefund;
        /// <summary>Step 5.4: the last load sold back this many items that stood on no floor of an own building, for the price paid (part of <see cref="LoadRefund"/>).</summary>
        internal int LotDropped;
        internal double LotDroppedPaid;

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
                if (area.Plan != null && raw[i].Def.Machine == FurnitureDef.MachineWalkIn) { Vec2 w = FixedSpot(raw[i].Def, area.Plan); raw[i].X = w.X; raw[i].Z = w.Z; }   // step 5.4
                raw[i].Rect(out a0, out b0, out a1, out b1);
                if (raw[i].Def.Fixed)   // step 3.4: the second till: only in its one place (step 3.6: the walk-in too, outside the area)
                {
                    if (AtFixedSpot(raw[i].Def, raw[i].Rot, raw[i].X, raw[i].Z, area.Plan) && (raw[i].Def.Machine == FurnitureDef.MachineWalkIn || area.Contains(a0, b0, a1, b1))) inside.Add(raw[i]);
                    continue;
                }
                if (area.Contains(a0, b0, a1, b1) && area.ZoneReason(raw[i].Def, a0, b0, a1, b1) == null) inside.Add(raw[i]);   // step 3.3: also whole inside a room that allows it
                else if (area.Plan != null) { LotDropped++; LotDroppedPaid += raw[i].Paid; LoadRefund += raw[i].Paid; }   // step 5.4: paid back in full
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
                if (p.Def.IsMachine)
                {
                    if (p.Def.Fixed)
                    {
                        // step 3.4: one second till (step 3.6: one walk-in); its price is the catalogue price
                        bool have = false;
                        for (int k = 0; k < kept.Count; k++) if (kept[k].Id == p.Id) have = true;
                        if (have) continue;
                        p.Paid = p.Def.Price; p.Color = 0;
                    }
                    else
                    {
                        // step 3.3: a second free copy of a machine is dropped (first wins); step 3.4: a bought copy (Paid above 0) is the second grill or fryer
                        bool bought = p.Paid > 0 || p.Def.Big;   // step 3.7: a big machine is always a bought one
                        int free = 0, paid = 0;
                        for (int k = 0; k < kept.Count; k++)
                            if (kept[k].Def.IsMachine && kept[k].Def.Machine == p.Def.Machine) { if (kept[k].Paid > 0) paid++; else free++; }
                        if (bought) { if (free + paid >= Catalog.MaxCopies(p.Def.Machine, area.Plan != null) || paid >= Math.Max(1, Catalog.MaxCopies(p.Def.Machine, area.Plan != null) - Balance.Kitchen.FreeCopies) || Catalog.CopyPrice(p.Def.Machine) <= 0) continue; }
                        else if (free >= Balance.Kitchen.FreeCopies) continue;
                        List<PlacedItem> test = new List<PlacedItem>(kept);
                        test.Add(p);
                        if (KitchenMap.Compute(test, area.Plan).Unreachable != null) continue;   // one that would cut staff off from a machine is dropped
                        p.Paid = bought ? Catalog.CopyPrice(p.Def.Machine) : 0.0; p.Color = 0;   // free first copies cost nothing, bought ones the catalogue price
                    }
                }
                if (seats + p.Def.Seats > area.SeatCap) continue;
                seats += p.Def.Seats;
                if (p.Original && (haveOriginal || p.Id != Catalog.FurnTableClassic)) p.Original = false;
                if (p.Original) haveOriginal = true;
                if (p.Uid <= 0 || !uids.Add(p.Uid)) p.Uid = 0;   // numbers are handed out again by the caller
                else maxUid = Math.Max(maxUid, p.Uid);
                kept.Add(p);
            }
            // step 3.4: a second grill or fryer needs the second till; without it the copy is sold back for half
            bool tillKept = false;
            for (int i = 0; i < kept.Count; i++) if (kept[i].Def.Machine == FurnitureDef.MachineTill) tillKept = true;
            if (!tillKept)
                for (int i = kept.Count - 1; i >= 0; i--)
                    if (kept[i].Def.IsMachine && !kept[i].Def.Fixed && !kept[i].Def.Big && kept[i].Paid > 0) { LoadRefund += kept[i].Paid * Balance.Build.SellBackFactor; kept.RemoveAt(i); }
            return kept;
        }
    }
}
