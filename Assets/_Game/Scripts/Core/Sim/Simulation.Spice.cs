using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>How hot a spicy dish is made (menu pack 6). Medium is the default.</summary>
    public enum SpiceLevel { Mild, Medium, Hot }

    /// <summary>Menu pack 6: the dishes not set to Medium. Saved in the optional "spice" block.</summary>
    public sealed class SpiceState
    {
        private const string MildText = "mild", HotText = "hot";

        public readonly Dictionary<string, SpiceLevel> Levels = new Dictionary<string, SpiceLevel>();

        public SpiceLevel Of(string itemId)
        {
            SpiceLevel l;
            return itemId != null && Levels.TryGetValue(itemId, out l) ? l : SpiceLevel.Medium;
        }

        internal void Set(string itemId, SpiceLevel level)
        {
            if (level == SpiceLevel.Medium) Levels.Remove(itemId);
            else Levels[itemId] = level;
        }

        internal void Save(SaveState s)
        {
            if (Levels.Count == 0) { s.Spice = null; return; }
            s.Spice = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, SpiceLevel> kv in Levels) s.Spice[kv.Key] = kv.Value == SpiceLevel.Mild ? MildText : HotText;
        }

        /// <summary>Restore from a save: unknown items, dishes that are not spicy and unknown levels are dropped.</summary>
        internal void Load(SaveState s)
        {
            Levels.Clear();
            if (s.Spice == null) return;
            foreach (KeyValuePair<string, string> kv in s.Spice)
            {
                MenuItemDef d = Catalog.Item(kv.Key);
                if (d == null || !d.Spicy) continue;
                if (kv.Value == MildText) Levels[d.Id] = SpiceLevel.Mild;
                else if (kv.Value == HotText) Levels[d.Id] = SpiceLevel.Hot;
            }
        }
    }

    /// <summary>
    /// Menu pack 6 spice levels (spec docs/specs/pack-6-thai.md §4). Without a Mild or Hot dish nothing here rolls a die or changes anything.
    /// </summary>
    public sealed partial class Simulation
    {
        public const string TooHotText = "Whew, too hot!";

        public SpiceLevel SpiceOf(string itemId) { return State.Spice.Of(itemId); }

        /// <summary>Free, any time, only for a spicy dish you own.</summary>
        public bool SetSpice(string itemId, SpiceLevel level)
        {
            MenuItemDef d = Catalog.Item(itemId);
            if (Phase == DayPhase.GameOver || d == null || !d.Spicy || !OwnsItem(itemId)) return false;
            if (level != SpiceLevel.Mild && level != SpiceLevel.Medium && level != SpiceLevel.Hot) return false;
            State.Spice.Set(itemId, level);
            return true;
        }

        /// <summary>A Mild dish is picked a little less among the mains (or sides).</summary>
        internal double SpiceWeight(string itemId) { return SpiceOf(itemId) == SpiceLevel.Mild ? Balance.Spice.MildWeight : 1.0; }

        /// <summary>Does this order hold a dish made Hot?</summary>
        internal bool HasHotDish(Order o) { return IsHot(o.Dish) || IsHot(o.Side) || IsHot(o.Dessert) || IsHot(o.Kids); }

        private bool IsHot(string itemId) { return itemId != null && SpiceOf(itemId) == SpiceLevel.Hot; }

        internal double SpiceRatingBonus(Guest g) { return !g.HotFood ? 0.0 : g.TooHot ? Balance.Spice.TooHotRating : Balance.Spice.LoveHotRating; }

        /// <summary>A Mild and a Hot Thai main on the menu and in stock: something for everyone.</summary>
        public bool SpiceRangeOn
        {
            get
            {
                bool mild = false, hot = false;
                List<MenuItemDef> mains = AvailableMains(Catalog.Thai);
                for (int i = 0; i < mains.Count; i++)
                {
                    SpiceLevel l = SpiceOf(mains[i].Id);
                    if (l == SpiceLevel.Mild) mild = true;
                    if (l == SpiceLevel.Hot) hot = true;
                }
                return mild && hot;
            }
        }

        /// <summary>The day report's line, "" when no Hot food was sold.</summary>
        private string SpiceReportLine()
        {
            int n = Stats.HotGuests;
            return n == 0 ? "" : "Hot dishes: " + n + (n == 1 ? " guest, " : " guests, ") + Stats.TooHotGuests + " found it too hot.";
        }

        /// <summary>
        /// The Asian grocer (and, for menu pack 7, the butcher and bakery) were already around before these packs: a rep only hands their
        /// new products out once you own a dish that uses them, so a kitchen without Thai or Vietnamese food plays as before.
        /// </summary>
        /// <summary>menu pack 11: its dishes are new users of older goods (shrimp), which stay idle until such a dish is yours.</summary>
        private static bool IsPack11(string id)
        {
            return id == Catalog.Udon || id == Catalog.KatsuCurry || id == Catalog.Okonomiyaki || id == Catalog.Tempura || id == Catalog.Takoyaki || id == Catalog.Onigiri || id == Catalog.Taiyaki;
        }

        /// <summary>menu pack 12: its dishes are new users of older goods (baguettes, vegetables) and of its own four.</summary>
        private static bool IsPack12(string id)
        {
            return id == Catalog.Risotto || id == Catalog.Lasagna || id == Catalog.Arancini || id == Catalog.Focaccia || id == Catalog.Affogato || id == Catalog.Pozole || id == Catalog.Tortas;
        }

        /// <summary>menu pack 13: its dishes are new users of older goods (stewing beef, peanut sauce, coconut milk, eggs, ...) and of its own four.</summary>
        private static bool IsPack13(string id)
        {
            return id == Catalog.Longsilog || id == Catalog.KareKare || id == Catalog.UbeCake || id == Catalog.Bibingka || id == Catalog.SweetSourPork || id == Catalog.WontonSoup || id == Catalog.Congee;
        }

        /// <summary>menu pack 14: its dishes are new users of older goods (stewing beef, pastry, vegetables, duck, cake mix, ...) and of its own three.</summary>
        private static bool IsPack14(string id)
        {
            return id == Catalog.BangersMash || id == Catalog.BeefPie || id == Catalog.LoadedWedges || id == Catalog.DuckConfit || id == Catalog.BeefWellington || id == Catalog.Fondant;
        }

        private bool IdleNewGrocery(ProductDef p)
        {
            if (CityGoods.IsCityGood(p.ItemId)) return NeverHad(p.ItemId);   // step 9.3: a free sample never puts a city dish on the menu
            if (Catalog.Item(p.ItemId) != null) return false;   // menu pack 10: a corn dog uses hot dogs, which the stand has always had
            if (p.ItemId == Catalog.UdonNoodles) return WaitsForNoodles(Catalog.Udon);   // menu pack 11: a free sample never puts udon on the menu
            if (p.ItemId == Catalog.Panko || p.ItemId == Catalog.TakoyakiMix || p.ItemId == Catalog.TaiyakiMix)
                return !Array.Exists(Catalog.Items, d => d.Uses != null && Array.IndexOf(d.Uses, p.ItemId) >= 0 && OwnsItem(d.Id));
            bool isNew = false;
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef d = Catalog.Items[i];
                if (d.Uses == null || Array.IndexOf(d.Uses, p.ItemId) < 0) continue;
                if (d.City != null || d.FoundIn != null) { if (OwnsItem(d.Id)) return false; continue; }   // steps 9.3 and 11.3
                if (d.Cuisine != Catalog.Thai && d.Cuisine != Catalog.Vietnamese && d.Cuisine != Catalog.Chef && d.Cuisine != Catalog.Cafe && d.Cuisine != Catalog.American && !IsPack11(d.Id) && !IsPack12(d.Id) && !IsPack13(d.Id) && !IsPack14(d.Id)) return false;   // step 5.3, menu packs 9 and 10   // chicken, pork belly and tofu are older
                if (OwnsItem(d.Id)) return false;
                isNew = true;
            }
            return isNew;
        }
    }
}
