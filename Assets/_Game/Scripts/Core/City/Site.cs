using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Cafe.Core
{
    // Step 5.1 second location (spec docs/specs/5.1-second-location.md). The data of the restaurants you rent but are not in: what one
    // stores while parked (the save DTOs that already exist, never live objects), the history the midnight estimate is made from, the
    // planned moves, and the save block "sites". The rules live in Simulation.Sites.cs.

    /// <summary>Step 5.1: one day you ran a restaurant yourself, for the estimate.</summary>
    public sealed class SiteDay
    {
        [JsonProperty("sales")] public double Sales;          // without the delivery app's fee
        [JsonProperty("cost")] public double Cost;            // food used, at cost
        [JsonProperty("hours")] public double Hours;          // hours worked by the crew
        [JsonProperty("rating")] public double Rating;        // 0 = nobody rated
        [JsonProperty("factor")] public double Factor = 1.0;  // weekend x event x weather of that day
    }

    /// <summary>Step 5.1: what one parked restaurant did tonight (the report, and "yesterday" on its card).</summary>
    public sealed class SiteRow
    {
        [JsonProperty("place")] public string Place = "";
        [JsonProperty("name")] public string Name = "";
        [JsonProperty("manager")] public string Manager = "";   // "" = nobody manages it
        [JsonProperty("open")] public bool Open;
        [JsonProperty("sales")] public double Sales;
        [JsonProperty("food")] public double Food;              // food paid in cash
        [JsonProperty("credit")] public double FromCredit;      // food taken from what you left there
        [JsonProperty("wages")] public double Wages;
        [JsonProperty("rent")] public double Rent;              // step 5.4: the upkeep when the building is yours
        [JsonProperty("owned", DefaultValueHandling = DefaultValueHandling.Ignore)] public bool Owned;
        [JsonProperty("net")] public double Net;                // sales - food - wages - rent
        [JsonProperty("rating")] public double Rating;          // 0 = closed
        [JsonProperty("note")] public string Note = "";         // why it was closed
        [JsonProperty("line")] public string Line = "";
    }

    /// <summary>Step 5.1: everything that belongs to a restaurant and is put away while you are not there, in the save's own DTOs.</summary>
    public sealed class SiteRoomSave
    {
        [JsonProperty("stock")] public SortedDictionary<string, StockSave> Stock = new SortedDictionary<string, StockSave>(StringComparer.Ordinal);
        [JsonProperty("lastOrder")] public SortedDictionary<string, int> LastOrder = new SortedDictionary<string, int>(StringComparer.Ordinal);
        [JsonProperty("standing", NullValueHandling = NullValueHandling.Ignore)] public StandingSave Standing;
        [JsonProperty("known")] public SortedDictionary<string, double> Known = new SortedDictionary<string, double>(StringComparer.Ordinal);
        [JsonProperty("repHistory")] public List<double> RepHistory = new List<double>();
        [JsonProperty("clean", NullValueHandling = NullValueHandling.Ignore)] public CleanSave Clean;
        [JsonProperty("inspector", NullValueHandling = NullValueHandling.Ignore)] public InspectorSave Inspector;
        [JsonProperty("menuOff", NullValueHandling = NullValueHandling.Ignore)] public List<string> MenuOff;
        [JsonProperty("menuMix", NullValueHandling = NullValueHandling.Ignore)] public MenuMixSave MenuMix;
        [JsonProperty("broth", NullValueHandling = NullValueHandling.Ignore)] public BrothSave Broth;
        [JsonProperty("triviaDay", DefaultValueHandling = DefaultValueHandling.Ignore)] public int TriviaDay;
        [JsonProperty("delivery", NullValueHandling = NullValueHandling.Ignore)] public DeliverySave Delivery;
        [JsonProperty("specials")] public SpecialsSave Specials = new SpecialsSave();
        [JsonProperty("prep")] public SortedDictionary<string, PrepSave> Prep = new SortedDictionary<string, PrepSave>(StringComparer.Ordinal);
        [JsonProperty("schedule")] public SortedDictionary<string, List<string>> Schedule;
        [JsonProperty("openMin")] public int OpenMin = Balance.Time.DefaultOpenMinute;
        [JsonProperty("closeWantMin")] public int CloseWantMin = Balance.Time.DefaultCloseMinute;
        [JsonProperty("lingeredYesterday", DefaultValueHandling = DefaultValueHandling.Ignore)] public int LingeredYesterday;
        /// <summary>The dining room and kitchen (the stand's patio is not part of a site).</summary>
        [JsonProperty("furniture")] public List<FurnitureItemSave> Furniture = new List<FurnitureItemSave>();

        internal SiteRoomSave Copy() { return JsonConvert.DeserializeObject<SiteRoomSave>(JsonConvert.SerializeObject(this)); }
    }

    /// <summary>Step 5.1: one parked restaurant in the save.</summary>
    public sealed class SiteSave
    {
        [JsonProperty("place")] public string Place = "";
        [JsonProperty("nightsRented")] public int NightsRented;
        [JsonProperty("deposit")] public double Deposit;
        [JsonProperty("mode")] public string Mode = Balance.Sites.ModeRun;
        [JsonProperty("signed", DefaultValueHandling = DefaultValueHandling.Ignore)] public int Signed;
        [JsonProperty("foodCredit", DefaultValueHandling = DefaultValueHandling.Ignore)] public double FoodCredit;
        [JsonProperty("history")] public List<SiteDay> History = new List<SiteDay>();
        [JsonProperty("last", NullValueHandling = NullValueHandling.Ignore)] public SiteRow Last;
        [JsonProperty("room")] public SiteRoomSave Room = new SiteRoomSave();
        [JsonProperty("lot", NullValueHandling = NullValueHandling.Ignore)] public LotSave Lot;   // step 5.4
    }

    /// <summary>Step 5.1: the "sites" block: parked restaurants and the history of the one you are in.</summary>
    public sealed class SitesSave
    {
        [JsonProperty("parked")] public List<SiteSave> Parked = new List<SiteSave>();
        [JsonProperty("active")] public List<SiteDay> Active = new List<SiteDay>();
        [JsonProperty("activeSigned", DefaultValueHandling = DefaultValueHandling.Ignore)] public int ActiveSigned;
    }

    /// <summary>Step 5.1: a restaurant you rent but are not in.</summary>
    public sealed class Site
    {
        public string Place = "";
        public int NightsRented;
        public double Deposit;
        /// <summary>Step 5.4: what you paid for the lot (0 = rented), and its floor.</summary>
        public double LotPaid;
        public FloorPlan Plan;
        /// <summary>"run" or "closed".</summary>
        public string Mode = Balance.Sites.ModeRun;
        /// <summary>The day its lease was signed (0 = your first restaurant); parked places are worked out in this order.</summary>
        public int Signed;
        /// <summary>Fresh food you left behind, at cost: it pays this place's food first, the rest comes back to you.</summary>
        public double FoodCredit;
        /// <summary>The last days you ran it yourself, oldest first.</summary>
        public readonly List<SiteDay> History = new List<SiteDay>();
        /// <summary>Last night (null until it has had a night without you).</summary>
        public SiteRow Last;
        /// <summary>What is put away there.</summary>
        public SiteRoomSave Room = new SiteRoomSave();

        public bool Closed { get { return Mode == Balance.Sites.ModeClosed; } }
    }

    /// <summary>Step 5.1: <see cref="GameState.Sites"/>.</summary>
    public sealed class SiteBook
    {
        /// <summary>The restaurants you rent but are not in, in the order their leases were signed.</summary>
        public readonly List<Site> Parked = new List<Site>();
        /// <summary>The history of the restaurant you are in.</summary>
        public readonly List<SiteDay> Active = new List<SiteDay>();
        public int ActiveSigned;

        // plans for the end of tonight. Never saved: a save is always a morning, so loading it undoes them.
        /// <summary>The parked place you go to at the end of tonight ("" = none).</summary>
        public string SwitchTo = "";
        /// <summary>A second lease signed today that you move into at the end of tonight ("" = none).</summary>
        public string NewLease = "";
        internal int NewLeaseDay;
        internal double NewLotPaid;   // step 5.4: the new place is a lot you bought, not a lease
        /// <summary>Who comes with you on tonight's move.</summary>
        public readonly List<string> Coming = new List<string>();
        /// <summary>You already moved at this midnight (one move a night).</summary>
        public bool MovedTonight;
        /// <summary>Step 9.2: what tonight's trips to another city cost so far (given back when the plan is called off).</summary>
        internal double TripPaid;

        public Site Find(string place)
        {
            for (int i = 0; i < Parked.Count; i++) if (Parked[i].Place == place) return Parked[i];
            return null;
        }

        public bool Moving { get { return SwitchTo.Length > 0 || NewLease.Length > 0; } }

        internal void ClearPlan() { SwitchTo = ""; NewLease = ""; NewLeaseDay = 0; NewLotPaid = 0; Coming.Clear(); TripPaid = 0; }

        internal void Add(Site s)
        {
            int at = 0;
            while (at < Parked.Count && (Parked[at].Signed < s.Signed || (Parked[at].Signed == s.Signed && string.CompareOrdinal(Parked[at].Place, s.Place) < 0))) at++;
            Parked.Insert(at, s);
        }

        internal void Record(SiteDay d)
        {
            Active.Add(d);
            while (Active.Count > Balance.Sites.HistoryMax) Active.RemoveAt(0);
        }

        internal void Save(SaveState s)
        {
            if (Parked.Count == 0 && Active.Count == 0) { s.Sites = null; return; }
            SitesSave o = new SitesSave { ActiveSigned = Parked.Count > 0 ? ActiveSigned : 0 };
            o.Active.AddRange(Active);   // a day is never changed once it is written
            for (int i = 0; i < Parked.Count; i++)
            {
                Site p = Parked[i];
                SiteSave x = new SiteSave
                {
                    Place = p.Place, NightsRented = p.NightsRented, Deposit = p.Deposit, Mode = p.Mode, Signed = p.Signed, FoodCredit = p.FoodCredit,
                    Last = p.Last, Lot = LotSave.Of(p.LotPaid, p.Plan), Room = p.Room.Copy()   // a copy: tonight changes the room (rating, cleanliness), the morning snapshot must not
                };
                x.History.AddRange(p.History);
                o.Parked.Add(x);
            }
            s.Sites = o;
        }

        /// <summary>
        /// Restore from a save (after the city block and the team). Silly values: an unknown or repeated street, or the street you are on,
        /// is dropped; more than 2 parked places (and one for each open city) are cut; numbers are clamped; without a restaurant of your own there is nothing parked.
        /// </summary>
        internal void Load(SaveState s, CityState city, StyleState style, int cities)
        {
            Parked.Clear(); Active.Clear(); ActiveSigned = 0; ClearPlan(); MovedTonight = false;
            SitesSave o = s.Sites;
            if (o == null || !city.HasLease) return;
            ActiveSigned = Math.Max(0, o.ActiveSigned);
            CopyDays(o.Active, Active);
            if (!city.AtRestaurant) return;
            for (int i = 0; o.Parked != null && i < o.Parked.Count && Parked.Count < Balance.Sites.MaxParked + cities; i++)
            {
                SiteSave x = o.Parked[i];
                PlaceDef p = x == null ? null : Catalog.Place(x.Place);
                if (p == null || p.IsCorner || p.Id == city.Rented || Find(p.Id) != null) continue;
                Site site = new Site
                {
                    Place = p.Id,
                    NightsRented = Math.Max(0, Math.Min(100000, x.NightsRented)),
                    Deposit = Clamp(x.Deposit, 0, Balance.City.SignCost),
                    Mode = x.Mode == Balance.Sites.ModeClosed ? Balance.Sites.ModeClosed : Balance.Sites.ModeRun,
                    Signed = Math.Max(0, x.Signed),
                    FoodCredit = Clamp(x.FoodCredit, 0, 1000000),
                    Last = x.Last != null && x.Last.Place == p.Id ? x.Last : null,
                    Room = Clean(x.Room)
                };
                site.LotPaid = LotSave.PaidOf(x.Lot, p.Id);   // step 5.4
                if (site.LotPaid > 0) { site.Plan = FloorPlan.FromSave(x.Lot, style); site.Deposit = 0; }
                CopyDays(x.History, site.History);
                Add(site);
            }
        }

        /// <summary>Hand-edited nulls become empty (the systems' own Load functions fix the values).</summary>
        private static SiteRoomSave Clean(SiteRoomSave r)
        {
            SiteRoomSave c = r == null ? new SiteRoomSave() : r.Copy();
            SiteRoomSave d = new SiteRoomSave();
            if (c.Stock == null) c.Stock = d.Stock;
            if (c.LastOrder == null) c.LastOrder = d.LastOrder;
            if (c.Known == null) c.Known = d.Known;
            if (c.RepHistory == null) c.RepHistory = d.RepHistory;
            if (c.Specials == null) c.Specials = d.Specials;
            if (c.Prep == null) c.Prep = d.Prep;
            if (c.Furniture == null) c.Furniture = d.Furniture;
            c.Furniture.RemoveAll(f => f == null);
            if (c.Schedule != null)
                foreach (string k in new List<string>(c.Schedule.Keys)) if (c.Schedule[k] == null) c.Schedule.Remove(k);
            return c;
        }

        private static void CopyDays(List<SiteDay> from, List<SiteDay> to)
        {
            if (from == null) return;
            for (int i = Math.Max(0, from.Count - Balance.Sites.HistoryMax); i < from.Count; i++)
            {
                SiteDay d = from[i];
                if (d == null) continue;
                to.Add(new SiteDay
                {
                    Sales = Clamp(d.Sales, 0, 1000000), Cost = Clamp(d.Cost, 0, 1000000), Hours = Clamp(d.Hours, 0, 1000),
                    Rating = Clamp(d.Rating, 0, 5), Factor = double.IsNaN(d.Factor) || d.Factor <= 0 ? 1.0 : Clamp(d.Factor, 0.05, 100)
                });
            }
        }

        private static double Clamp(double v, double lo, double hi) { return double.IsNaN(v) || double.IsInfinity(v) ? lo : Math.Max(lo, Math.Min(hi, v)); }
    }

    public sealed partial class GameState
    {
        /// <summary>Step 5.1: write what belongs to the restaurant you are in into a site, with the same Save functions a save file uses.</summary>
        internal void ParkActive(Site site)
        {
            SaveState t = new SaveState();
            Save(t);
            SiteRoomSave r = new SiteRoomSave
            {
                LastOrder = t.LastOrder, Standing = t.Standing, Known = t.Known, RepHistory = t.RepHistory, Clean = t.Clean, Inspector = t.Inspector,
                MenuOff = t.MenuOff, MenuMix = t.MenuMix, Broth = t.Broth, TriviaDay = t.TriviaDay, Delivery = t.Delivery, Specials = t.Specials,
                Prep = t.Prep, Schedule = t.Schedule, OpenMin = t.OpenMin, CloseWantMin = t.CloseWantMin, LingeredYesterday = t.LingeredYesterday
            };
            foreach (KeyValuePair<string, StockSave> kv in t.Stock)
                if (kv.Value.Qty > 0 || kv.Value.AvgCost != 0 || kv.Value.AvgQuality != 3.0 || kv.Value.Had) r.Stock[kv.Key] = kv.Value;   // never-bought shelves are not worth storing
            for (int i = 0; t.Furniture != null && i < t.Furniture.Items.Count; i++)
                if (t.Furniture.Items[i].Area != null) r.Furniture.Add(t.Furniture.Items[i]);
            site.Room = r;
        }

        /// <summary>Step 5.1: everything of a restaurant except its furniture and schedule, through each system's own Load.</summary>
        internal void LoadRoom(SiteRoomSave room)
        {
            SiteRoomSave r = room.Copy();
            SaveState f = new SaveState
            {
                Stock = r.Stock, LastOrder = r.LastOrder, Standing = r.Standing, MenuOff = r.MenuOff, MenuMix = r.MenuMix, Inspector = r.Inspector,
                Delivery = r.Delivery, Specials = r.Specials, Prep = r.Prep
            };
            Stock = new Inventory();
            Stock.Load(f);
            CopyOrderIn(f.LastOrder, LastOrder);
            DropLockedSupplierOrders();
            Standing.Load(f);
            Known.Clear();
            for (int i = 0; i < Catalog.Bands.Length; i++) Known[Catalog.Bands[i].Id] = Balance.Known.Start;
            foreach (KeyValuePair<string, double> kv in r.Known) Known[kv.Key] = Math.Max(Balance.Known.Min, Math.Min(Balance.Known.Max, kv.Value));
            RepHistory.Clear();
            RepHistory.AddRange(r.RepHistory);
            Clean.Load(r.Clean);
            Inspector.Load(f, Day);
            // a visit whose day passed while you were away is forgotten (a new one is planned), not sprung on you
            if (r.Inspector != null && r.Inspector.NextDay > 0 && r.Inspector.NextDay < (Clock.Midnight ? Day + 1 : Day)) { Inspector.NextDay = 0; Inspector.NextMinute = 0; Inspector.MovedSooner = false; }
            MenuMix.Load(f);
            Broth.Load(r.Broth);
            TriviaDay = Math.Max(0, Math.Min(7, r.TriviaDay));
            Delivery.Restore(f);
            Specials.Load(f);
            Warmer.Load(f);
            LingeredYesterday = Math.Max(0, r.LingeredYesterday);
            Clock.PlannedOpenMinute = r.OpenMin;
            Clock.WantedCloseMinute = r.CloseWantMin;
        }

        /// <summary>Step 5.1: take a parked restaurant out again (the counterpart of <see cref="ParkActive"/>; the schedule comes after the stations are known).</summary>
        internal void Unpark(Site site)
        {
            LoadRoom(site.Room);
            Furniture.LoadRoom(site.Room.Copy().Furniture, Balance.City.AreaPrefix + site.Place, Owned, site.Plan == null ? null : site.Plan.Copy());   // the same clean-up as a load
            if (Furniture.LoadRefund > 0 && !Mode.Rules.FreeBuilding) Wallet.Add(Furniture.LoadRefund);
        }
    }
}
