using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Cafe.Core
{
    /// <summary>One dish you made up (step 6.14). Its id is "own_1" to "own_4", by its place.</summary>
    public sealed class OwnDish
    {
        public const string IdPrefix = "own_";

        public int Slot;              // 1 to 4
        public string Name = "";
        public OwnDishDraft Recipe = new OwnDishDraft();
        public int Score;
        public int MadeDay;
        public int Sold;              // up to last midnight (ask Simulation.OwnDishSold for today's too)
        public double StarsSum;
        public int StarsCount;
        public int FirstSaleDay;      // 0 = not sold yet
        public string FirstSalePlace = "";
        public bool Told500;          // the paper has printed "500 sold"

        public string Id { get { return IdPrefix + Slot; } }
        public double Stars { get { return StarsCount == 0 ? 0.0 : StarsSum / StarsCount; } }

        internal double TodayStarsSum;   // not saved: a save is a morning
        internal int TodayStarsCount;
        internal double PriceWhenRemoved;   // guests who ordered before it went still pay this
    }

    /// <summary>
    /// Step 6.14: your own dishes, the salt of their secret part and the recipes you have test-cooked. Shared by all your places.
    /// Saved in the optional "ownDishes" block. It also holds the ready-made menu items the catalogue hands out while this game runs.
    /// </summary>
    public sealed class OwnDishState
    {
        public uint Salt;                 // 0 = nothing test-cooked yet
        public readonly List<string> Tested = new List<string>();     // recipe keys, newest last
        public readonly List<OwnDish> Dishes = new List<OwnDish>();   // by slot

        /// <summary>Built-in items plus your dishes; null while you have none (then the catalogue uses its own array).</summary>
        internal MenuItemDef[] All;

        // dishes removed today: guests who already ordered one can still be served and named
        private readonly Dictionary<string, MenuItemDef> _goneItems = new Dictionary<string, MenuItemDef>();
        private readonly Dictionary<string, double> _goneFactors = new Dictionary<string, double>();

        public static bool IsOwnId(string id) { return id != null && id.StartsWith(OwnDish.IdPrefix, StringComparison.Ordinal); }

        public OwnDish Find(string id)
        {
            if (!IsOwnId(id)) return null;
            for (int i = 0; i < Dishes.Count; i++) if (Dishes[i].Id == id) return Dishes[i];
            return null;
        }

        internal MenuItemDef Gone(string id) { MenuItemDef d; return id != null && _goneItems.TryGetValue(id, out d) ? d : null; }

        internal double CookFactor(string id)
        {
            OwnDish d = Find(id);
            if (d != null) return OwnDishCatalog.CookFactor(d.Recipe);
            double f;
            return id != null && _goneFactors.TryGetValue(id, out f) ? f : 0.0;
        }

        internal void NewMorning()
        {
            _goneItems.Clear();
            _goneFactors.Clear();
            for (int i = 0; i < Dishes.Count; i++) { Dishes[i].TodayStarsSum = 0; Dishes[i].TodayStarsCount = 0; }
        }

        internal void Add(OwnDish d)
        {
            int at = 0;
            while (at < Dishes.Count && Dishes[at].Slot < d.Slot) at++;
            Dishes.Insert(at, d);
            Rebuild();
        }

        internal void Remove(OwnDish d)
        {
            _goneItems[d.Id] = Item(d);
            _goneFactors[d.Id] = OwnDishCatalog.CookFactor(d.Recipe);
            Dishes.Remove(d);
            Rebuild();
        }

        /// <summary>Call after any change to a dish.</summary>
        internal void Rebuild()
        {
            if (Dishes.Count == 0) { All = null; return; }
            MenuItemDef[] built = Catalog.BuiltInItems;
            MenuItemDef[] all = new MenuItemDef[built.Length + Dishes.Count];
            Array.Copy(built, all, built.Length);
            for (int i = 0; i < Dishes.Count; i++) all[built.Length + i] = Item(Dishes[i]);
            All = all;
        }

        /// <summary>The menu item of one dish: a restaurant main like any other.</summary>
        private static MenuItemDef Item(OwnDish d)
        {
            string[] uses = OwnDishCatalog.Uses(d.Recipe);
            double fair = OwnDishCatalog.FairPrice(OwnDishCatalog.Cost(d.Recipe), d.Score);
            double step = Balance.Menu.PriceStep;
            bool spicy = OwnDishCatalog.MainPart(d.Recipe.Main).Tags.IndexOf('S') >= 0;
            for (int i = 0; i < d.Recipe.Extras.Count; i++) spicy |= OwnDishCatalog.ExtraPart(d.Recipe.Extras[i]).Tags.IndexOf('S') >= 0;
            FoodFlags has = FoodFlags.None;
            for (int i = 0; i < uses.Length; i++) has |= Catalog.Ingredient(uses[i]).Has;
            return new MenuItemDef
            {
                Id = d.Id, Name = d.Name, DefaultPrice = fair,
                MinPrice = Math.Ceiling(fair * Balance.OwnDish.MinPriceShare / step - 1e-9) * step,
                MaxPrice = Math.Floor(fair * Balance.OwnDish.MaxPriceShare / step + 1e-9) * step,
                Cuisine = d.Recipe.Cuisine, RestaurantOnly = true, Machine = OwnDishCatalog.Style(d.Recipe.Style).Machine,
                Uses = uses, Vegetarian = (has & FoodFlags.Meat) == 0, Spicy = spicy, Kind = "main"
            };
        }

        // ---------- saving ----------

        internal void Save(SaveState s)
        {
            if (Salt == 0 && Tested.Count == 0 && Dishes.Count == 0) { s.OwnDishes = null; return; }
            OwnDishesSave o = new OwnDishesSave { Salt = Salt };
            o.Tested.AddRange(Tested);
            foreach (OwnDish d in Dishes)
                o.Dishes.Add(new OwnDishSave
                {
                    Slot = d.Slot, Name = d.Name, Cuisine = d.Recipe.Cuisine, Base = d.Recipe.Base, Main = d.Recipe.Main, Extras = new List<string>(d.Recipe.Extras),
                    Style = d.Recipe.Style, Score = d.Score, MadeDay = d.MadeDay, Sold = d.Sold, StarsSum = d.StarsSum, StarsCount = d.StarsCount,
                    FirstDay = d.FirstSaleDay, FirstPlace = d.FirstSalePlace.Length == 0 ? null : d.FirstSalePlace, Told500 = d.Told500
                });
            s.OwnDishes = JObject.FromObject(o);
        }

        /// <summary>A dish with an unknown or missing part, or a place used twice, is dropped; names and numbers are fixed.</summary>
        internal void Load(SaveState s, int today)
        {
            Salt = 0; Tested.Clear(); Dishes.Clear(); All = null;
            JObject block = s.OwnDishes as JObject;
            if (block == null) return;
            uint salt;
            if (block["salt"] != null && uint.TryParse(block["salt"].ToString(), out salt)) Salt = salt;
            if (Salt == 0) Salt = s.RngState | 1u;
            JArray tested = block["tested"] as JArray;
            for (int i = 0; tested != null && i < tested.Count; i++)
                if (tested[i].Type == JTokenType.String && !Tested.Contains((string)tested[i])) Tested.Add((string)tested[i]);
            while (Tested.Count > Balance.OwnDish.TestsKept) Tested.RemoveAt(0);
            JArray dishes = block["dishes"] as JArray;
            List<string> names = new List<string>();
            for (int i = 0; dishes != null && i < dishes.Count; i++)
            {
                OwnDishSave x = null;
                try { x = dishes[i].ToObject<OwnDishSave>(); }
                catch (Exception) { }   // one broken dish must not lose the save
                if (x == null || x.Slot < 1 || x.Slot > Balance.OwnDish.SlotsAt.Length || Dishes.Exists(d => d.Slot == x.Slot)) continue;
                OwnDishDraft r = new OwnDishDraft { Cuisine = x.Cuisine, Base = x.Base, Main = x.Main, Extras = x.Extras ?? new List<string>(), Style = x.Style };
                if (!OwnDishCatalog.IsComplete(r)) continue;
                double sum = double.IsNaN(x.StarsSum) || double.IsInfinity(x.StarsSum) ? 0.0 : Math.Max(0.0, x.StarsSum);
                int count = Math.Max(0, x.StarsCount);
                OwnDish dish = new OwnDish
                {
                    Slot = x.Slot, Recipe = r, Score = OwnDishCatalog.Score(Salt, r), MadeDay = Math.Max(0, Math.Min(today, x.MadeDay)),
                    Sold = Math.Max(0, Math.Min(1000000000, x.Sold)), StarsSum = Math.Min(sum, count * Balance.Rating.Max), StarsCount = count,
                    FirstSaleDay = Math.Max(0, Math.Min(today, x.FirstDay)), FirstSalePlace = x.FirstPlace ?? "", Told500 = x.Told500
                };
                Predicate<string> taken = n => names.Contains(n.ToLowerInvariant()) || Array.Exists(Catalog.BuiltInItems, b => string.Equals(b.Name, n, StringComparison.OrdinalIgnoreCase));
                string name = OwnDishCatalog.FixName(x.Name);
                if (name.Length == 0 || taken(name)) name = OwnDishCatalog.SuggestName(r, taken);
                dish.Name = name;
                names.Add(name.ToLowerInvariant());
                int at = 0;
                while (at < Dishes.Count && Dishes[at].Slot < dish.Slot) at++;
                Dishes.Insert(at, dish);
            }
            Rebuild();
        }
    }

    public sealed class OwnDishesSave
    {
        [JsonProperty("salt")] public uint Salt;
        [JsonProperty("tested")] public List<string> Tested = new List<string>();
        [JsonProperty("dishes")] public List<OwnDishSave> Dishes = new List<OwnDishSave>();
    }

    public sealed class OwnDishSave
    {
        [JsonProperty("slot")] public int Slot;
        [JsonProperty("name")] public string Name = "";
        [JsonProperty("cuisine")] public string Cuisine;
        [JsonProperty("base")] public string Base;
        [JsonProperty("main")] public string Main;
        [JsonProperty("extras")] public List<string> Extras = new List<string>();
        [JsonProperty("style")] public string Style;
        [JsonProperty("score")] public int Score;
        [JsonProperty("made")] public int MadeDay;
        [JsonProperty("sold")] public int Sold;
        [JsonProperty("starsSum")] public double StarsSum;
        [JsonProperty("starsCount")] public int StarsCount;
        [JsonProperty("firstDay", DefaultValueHandling = DefaultValueHandling.Ignore)] public int FirstDay;
        [JsonProperty("firstPlace", NullValueHandling = NullValueHandling.Ignore)] public string FirstPlace;
        [JsonProperty("told500", DefaultValueHandling = DefaultValueHandling.Ignore)] public bool Told500;
    }
}
