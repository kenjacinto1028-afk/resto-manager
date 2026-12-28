using System;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json.Linq;

namespace Cafe.Core
{
    /// <summary>
    /// Step 11.2 dish mastery (docs/specs/11.2-dish-mastery.md): how many of each food your kitchen has sold, for the whole company,
    /// up to last midnight. Saved in the optional "mastery" block. Ids this version does not know are kept.
    /// </summary>
    public sealed class MasteryState
    {
        public const int MaxCount = 1000000000;

        public readonly Dictionary<string, int> Sold = new Dictionary<string, int>();

        public static int MaxLevel { get { return Balance.Mastery.Sold.Length - 1; } }

        public static int LevelFor(int sold)
        {
            int l = 0;
            while (l < MaxLevel && sold >= Balance.Mastery.Sold[l + 1]) l++;
            return l;
        }

        public int Of(string id) { int n; return id != null && Sold.TryGetValue(id, out n) ? n : 0; }

        public int Level(string id) { return LevelFor(Of(id)); }

        internal void Add(string id, int n) { if (n > 0) Sold[id] = (int)Math.Min(MaxCount, (long)Of(id) + n); }

        /// <summary>A hot dog sold as the chili dog special is still a hot dog, loaded fries are fries.</summary>
        public static string FoodOf(string soldId) { return soldId == Catalog.SpecialDog ? Catalog.HotDog : soldId == Catalog.SpecialFries ? Catalog.Fries : soldId; }

        internal void Save(SaveState s)
        {
            if (Sold.Count == 0) { s.Mastery = null; return; }
            JObject o = new JObject();
            foreach (KeyValuePair<string, int> kv in Sold) o[kv.Key] = kv.Value;
            s.Mastery = o;
        }

        /// <summary>
        /// Silly numbers are dropped or capped. No block is a save from before mastery: with <paramref name="seed"/> it starts from what
        /// the game knows (own dishes: their sales; other foods: the days in the Trends book). Once a count is saved this never runs again.
        /// </summary>
        internal void Load(SaveState s, TrendBook trends, OwnDishState own, bool seed)
        {
            Sold.Clear();
            JObject o = s.Mastery as JObject;
            if (o != null)
            {
                foreach (KeyValuePair<string, JToken> kv in o)
                {
                    double v;
                    if (kv.Value == null || (kv.Value.Type != JTokenType.Integer && kv.Value.Type != JTokenType.Float)) continue;
                    if (!double.TryParse(kv.Value.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out v) || double.IsNaN(v) || v < 1) continue;
                    Sold[kv.Key] = (int)Math.Min(MaxCount, v);
                }
                return;
            }
            if (!seed) return;
            foreach (OwnDish d in own.Dishes) Add(d.Id, d.Sold);
            foreach (TrendDay day in trends.Days)
                foreach (KeyValuePair<string, TrendDish> kv in day.Dishes)
                {
                    string id = FoodOf(kv.Key);
                    if (!OwnDishState.IsOwnId(id) && OwnerCatalog.IsFood(id)) Add(id, kv.Value.Sold);
                }
        }
    }
}
