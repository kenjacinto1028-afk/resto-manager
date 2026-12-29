using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Cafe.Core
{
    /// <summary>Step 5.5: a spot at the edge of the map where somebody else may run a place under your name.</summary>
    public sealed class FranchiseSpot
    {
        public string Id, Name;
        public string Where;              // "at the airport"
        public double Factor;
    }

    /// <summary>Step 5.5: one running franchise (spec docs/specs/5.5-franchising.md). Numbers only, no scene.</summary>
    public sealed class Franchise
    {
        public string Spot = "";
        public int OpensDay;              // the first fee is that night (signing day + 3)
        public double Quality = Balance.Franchise.StartQuality;
        public readonly List<double> Qualities = new List<double>();   // the last 14 nights, oldest first
        public double Total;              // your fees so far
        public int LastVisit;             // day of the last visit (0 = never)
        public int LowNights;             // nights in a row under the bad-patch limit
        public double LastSales;          // last night's sales (0 = not open yet)
        /// <summary>What the last visit found (not saved).</summary>
        public readonly List<string> VisitLines = new List<string>();

        public double LastFee { get { return Math.Round(LastSales * Balance.Franchise.FeeShare, 2); } }
        public bool OpenOn(int day) { return OpensDay <= day; }
        public string Name { get { FranchiseSpot s = FranchiseState.SpotById(Spot); return s == null ? Spot : s.Name; } }
        public string Where { get { FranchiseSpot s = FranchiseState.SpotById(Spot); return s == null ? "" : s.Where; } }
    }

    /// <summary>Step 5.5: your brand, your franchises and a running bad patch. Saved in the optional "franchise" block.</summary>
    public sealed class FranchiseState
    {
        public const int PriceLow = -1, PriceNormal = 0, PriceHigh = 1;
        public const int Relaxed = 0, Good = 1, Strict = 2;
        private static readonly string[] PriceIds = { "low", "normal", "high" };
        private static readonly string[] StandardIds = { "relaxed", "good", "strict" };

        public static readonly FranchiseSpot[] Spots =
        {
            new FranchiseSpot { Id = "airport", Name = "Airport", Where = "at the airport", Factor = Balance.Franchise.AirportFactor },
            new FranchiseSpot { Id = "harbour", Name = "Ferry terminal", Where = "at the ferry terminal", Factor = Balance.Franchise.HarbourFactor },
            new FranchiseSpot { Id = "university", Name = "College hall", Where = "at the college hall", Factor = Balance.Franchise.UniversityFactor },
            new FranchiseSpot { Id = "mall", Name = "Outlet centre", Where = "at the outlet centre", Factor = Balance.Franchise.MallFactor },
            new FranchiseSpot { Id = "nexttown", Name = "Next town", Where = "in the next town", Factor = Balance.Franchise.NextTownFactor }
        };

        public static FranchiseSpot SpotById(string id)
        {
            for (int i = 0; i < Spots.Length; i++) if (Spots[i].Id == id) return Spots[i];
            return null;
        }

        /// <summary>Menu item ids of the brand; empty = the brand is not set.</summary>
        public readonly List<string> Items = new List<string>();
        public int Price = PriceNormal;
        public int Standard = Good;
        /// <summary>The running franchises, in <see cref="Spots"/> order.</summary>
        public readonly List<Franchise> List = new List<Franchise>();
        /// <summary>The last day of the running bad patch (0 = none yet).</summary>
        public int PatchUntil;

        public bool BrandSet { get { return Items.Count >= Balance.Franchise.MinItems; } }

        public Franchise At(string spot)
        {
            for (int i = 0; i < List.Count; i++) if (List[i].Spot == spot) return List[i];
            return null;
        }

        /// <summary>What the running bad patch does to your rating on this day (0 = nothing).</summary>
        public double DeltaOn(int day) { return PatchUntil >= day && PatchUntil > 0 ? -Balance.Franchise.PatchStars : 0.0; }

        internal void Add(Franchise f)
        {
            int at = 0;
            while (at < List.Count && Order(List[at].Spot) < Order(f.Spot)) at++;
            List.Insert(at, f);
        }

        private static int Order(string spot)
        {
            for (int i = 0; i < Spots.Length; i++) if (Spots[i].Id == spot) return i;
            return Spots.Length;
        }

        internal void Save(SaveState s)
        {
            if (!BrandSet && List.Count == 0 && PatchUntil <= 0) { s.Franchise = null; return; }
            FranchiseSave o = new FranchiseSave { Price = PriceIds[Price + 1], Standard = StandardIds[Standard], PatchUntil = PatchUntil };
            o.Items.AddRange(Items);
            for (int i = 0; i < List.Count; i++)
            {
                Franchise f = List[i];
                FranchiseSpotSave x = new FranchiseSpotSave { Spot = f.Spot, Opens = f.OpensDay, Quality = f.Quality, Total = f.Total, Visit = f.LastVisit, Low = f.LowNights, Sales = f.LastSales };
                x.Qualities.AddRange(f.Qualities);
                o.List.Add(x);
            }
            s.Franchise = o;
        }

        /// <summary>
        /// Restore from a save (after the upgrades). Silly values (D11 and section 8): an unknown or repeated spot is dropped; a dish is
        /// dropped when unknown, repeated, a weekly special or its recipe is not owned; fewer than 4 left = the brand is not set.
        /// </summary>
        internal void Load(SaveState s, int day, ICollection<string> owned)
        {
            Items.Clear(); List.Clear(); Price = PriceNormal; Standard = Good; PatchUntil = 0;
            FranchiseSave o = s.Franchise;
            if (o == null) return;
            int price = Array.IndexOf(PriceIds, o.Price);
            Price = price < 0 ? PriceNormal : price - 1;
            Standard = Array.IndexOf(StandardIds, o.Standard);
            if (Standard < 0) Standard = Good;
            PatchUntil = Math.Max(0, Math.Min(day + Balance.Franchise.PatchDays, o.PatchUntil));
            for (int i = 0; o.Items != null && i < o.Items.Count && Items.Count < Balance.Franchise.MaxItems; i++)
            {
                MenuItemDef d = o.Items[i] == null ? null : Catalog.Item(o.Items[i]);
                if (d == null || Items.Contains(d.Id) || d.RequiresUpgrade == Catalog.UpSpecial || !HasRecipe(d, owned)) continue;
                Items.Add(d.Id);
            }
            if (!BrandSet) Items.Clear();
            for (int i = 0; o.List != null && i < o.List.Count; i++)
            {
                FranchiseSpotSave x = o.List[i];
                if (x == null || SpotById(x.Spot) == null || At(x.Spot) != null) continue;
                Franchise f = new Franchise
                {
                    Spot = x.Spot,
                    OpensDay = Math.Max(1, Math.Min(day + Balance.Franchise.OpenAfterDays, x.Opens)),
                    Quality = CleanQuality(x.Quality),
                    Total = Money(x.Total),
                    LastVisit = Math.Max(0, Math.Min(day, x.Visit)),
                    LowNights = Math.Max(0, Math.Min(Balance.Franchise.CloseNights - 1, x.Low)),
                    LastSales = Money(x.Sales)
                };
                for (int k = Math.Max(0, (x.Qualities == null ? 0 : x.Qualities.Count) - Balance.Franchise.HistoryDays); x.Qualities != null && k < x.Qualities.Count; k++)
                    f.Qualities.Add(CleanQuality(x.Qualities[k]));
                Add(f);
            }
        }

        private static bool HasRecipe(MenuItemDef d, ICollection<string> owned)
        {
            for (string up = d.RequiresUpgrade; up != null; )
            {
                if (!owned.Contains(up)) return false;
                UpgradeDef u = Catalog.Upgrade(up);
                up = u == null ? null : u.NeedsUpgrade;
            }
            return true;
        }

        private static double CleanQuality(double q)
        {
            return double.IsNaN(q) ? Balance.Franchise.StartQuality : Math.Max(Balance.Franchise.MinQuality, Math.Min(Balance.Franchise.MaxQuality, q));
        }

        private static double Money(double v) { return double.IsNaN(v) || double.IsInfinity(v) ? 0.0 : Math.Max(0.0, Math.Min(1e9, v)); }
    }

    public sealed class FranchiseSpotSave
    {
        [JsonProperty("spot")] public string Spot = "";
        [JsonProperty("opens")] public int Opens;
        [JsonProperty("quality")] public double Quality = Balance.Franchise.StartQuality;
        [JsonProperty("qualities")] public List<double> Qualities = new List<double>();
        [JsonProperty("total")] public double Total;
        [JsonProperty("visit", DefaultValueHandling = DefaultValueHandling.Ignore)] public int Visit;
        [JsonProperty("low", DefaultValueHandling = DefaultValueHandling.Ignore)] public int Low;
        [JsonProperty("sales", DefaultValueHandling = DefaultValueHandling.Ignore)] public double Sales;
    }

    public sealed class FranchiseSave
    {
        [JsonProperty("items")] public List<string> Items = new List<string>();
        [JsonProperty("price")] public string Price = "normal";
        [JsonProperty("standard")] public string Standard = "good";
        [JsonProperty("list")] public List<FranchiseSpotSave> List = new List<FranchiseSpotSave>();
        [JsonProperty("patchUntil", DefaultValueHandling = DefaultValueHandling.Ignore)] public int PatchUntil;
    }
}
