using System;
using System.Collections.Generic;
using System.Text;

namespace Cafe.Core
{
    /// <summary>A base, main ingredient or extra for your own dish (step 6.14). The id is the ingredient.</summary>
    public sealed class OwnPart
    {
        public readonly string Id;      // ingredient id
        public readonly string Name;
        public readonly string Tags;    // letters out of "RFSAWUC", "" for none
        public readonly string Short;   // the word a suggested name uses

        internal OwnPart(string id, string name, string tags, string shortName = null) { Id = id; Name = name; Tags = tags; Short = shortName ?? name; }
    }

    /// <summary>A way of cooking your own dish: the machine, its cook factor and the mains it suits (step 6.14).</summary>
    public sealed class OwnStyle
    {
        public readonly string Id, Name, Machine, MachineName, Suits;
        public readonly double CookFactor;

        internal OwnStyle(string id, string name, string machine, string machineName, double factor, string suits)
        { Id = id; Name = name; Machine = machine; MachineName = machineName; CookFactor = factor; Suits = suits; }
    }

    /// <summary>What you have picked on the kitchen bench. Missing parts are null.</summary>
    public sealed class OwnDishDraft
    {
        public string Cuisine;
        public string Base;
        public string Main;
        public List<string> Extras = new List<string>();
        public string Style;

        public OwnDishDraft Copy() { return new OwnDishDraft { Cuisine = Cuisine, Base = Base, Main = Main, Extras = new List<string>(Extras ?? new List<string>()), Style = Style }; }

        /// <summary>The same recipe whatever order the extras were picked in (what a test cook remembers).</summary>
        public string Key()
        {
            List<string> e = new List<string>(Extras ?? new List<string>());
            e.Sort(StringComparer.Ordinal);
            return Cuisine + "|" + Base + "|" + Main + "|" + string.Join(",", e.ToArray()) + "|" + Style;
        }
    }

    /// <summary>
    /// Step 6.14 "Create your own dish" (spec docs/specs/6.14-own-dish.md): the part tables and the scoring. Pure: nothing here reads
    /// or changes a game. Menu packs add rows to these tables.
    /// </summary>
    public static class OwnDishCatalog
    {
        // ---------- parts ----------

        public static readonly OwnPart[] Bases =
        {
            new OwnPart(Catalog.Flatbread, "Flatbread", "", "flatbread"),
            new OwnPart(Catalog.Baguette, "Baguette", "", "baguette"),
            new OwnPart(Catalog.Tortillas, "Tortillas", "", "tortilla"),
            new OwnPart(Catalog.NaanDough, "Naan dough", "", "naan"),
            new OwnPart(Catalog.Dough, "Pizza dough", "", "pizza"),
            new OwnPart(Catalog.BaoBuns, "Bao buns", "", "bao"),
            new OwnPart(Catalog.JasmineRice, "Jasmine rice", "", "rice"),
            new OwnPart(Catalog.Basmati, "Basmati rice", "", "rice"),
            new OwnPart(Catalog.EggNoodles, "Egg noodles", "", "noodles"),
            new OwnPart(Catalog.RiceNoodles, "Rice noodles", "", "noodles"),
            new OwnPart(Catalog.RamenNoodles, "Ramen noodles", "", "ramen"),
            new OwnPart(Catalog.GlassNoodles, "Glass noodles", "", "noodles"),
            new OwnPart(Catalog.Pasta, "Spaghetti", "", "spaghetti"),
            new OwnPart(Catalog.BagelDough, "Bagels", "", "bagel"),   // menu pack 9
            new OwnPart(Catalog.ButterPastry, "Butter pastry", "", "pastry"),
            new OwnPart(Catalog.Macaroni, "Macaroni", "", "macaroni"),  // menu pack 10
            new OwnPart(Catalog.UdonNoodles, "Udon noodles", "", "udon"),  // menu pack 11
            new OwnPart(Catalog.Arborio, "Risotto rice", "", "rice"),  // menu pack 12
            new OwnPart(Catalog.MashPotatoes, "Mashing potatoes", "", "mash")   // menu pack 14
        };

        public static readonly OwnPart[] Mains =
        {
            new OwnPart(Catalog.Chicken, "Chicken", "U"),
            new OwnPart(Catalog.PorkBelly, "Pork belly", "R", "pork"),
            new OwnPart(Catalog.TacoMeat, "Taco meat", "US", "taco beef"),
            new OwnPart(Catalog.BulgogiBeef, "Marinated beef", "UW", "beef"),
            new OwnPart(Catalog.BeefBrisket, "Beef brisket", "R", "brisket"),
            new OwnPart(Catalog.Lamb, "Lamb", "R"),
            new OwnPart(Catalog.WhiteFish, "White fish", "F", "fish"),
            new OwnPart(Catalog.Shrimp, "Shrimp", "UW"),
            new OwnPart(Catalog.Duck, "Roast duck", "R", "duck"),
            new OwnPart(Catalog.Steak, "Steak", "RU"),
            new OwnPart(Catalog.Tofu, "Tofu", ""),
            new OwnPart(Catalog.Paneer, "Paneer", "C"),
            new OwnPart(Catalog.ChickpeaMix, "Chickpea mix", "U", "chickpea"),
            new OwnPart(Catalog.Lentils, "Lentils", "U", "lentil"),
            new OwnPart(Catalog.Mozzarella, "Mozzarella", "C"),
            new OwnPart(Catalog.Ribs, "Pork ribs", "R", "rib"),  // menu pack 10
            new OwnPart(Catalog.Longganisa, "Longganisa", "WR"),  // menu pack 13
            new OwnPart(Catalog.Sausages, "Sausages", "RU", "sausage")   // menu pack 14
        };

        public static readonly OwnPart[] Extras =
        {
            new OwnPart(Catalog.TomatoSauce, "Tomato sauce", "A"),
            new OwnPart(Catalog.Cream, "Cream", "C"),
            new OwnPart(Catalog.CurrySpices, "Curry spices", "S"),
            new OwnPart(Catalog.Gochujang, "Gochujang", "SW"),
            new OwnPart(Catalog.Miso, "Miso", "U"),
            new OwnPart(Catalog.ThaiCurryPaste, "Thai curry paste", "S"),
            new OwnPart(Catalog.CoconutMilk, "Coconut milk", "CW"),
            new OwnPart(Catalog.PeanutSauce, "Peanut sauce", "RW"),
            new OwnPart(Catalog.Tahini, "Tahini", "C"),
            new OwnPart(Catalog.Kimchi, "Kimchi", "AS"),
            new OwnPart(Catalog.Namul, "Seasoned vegetables", "F"),
            new OwnPart(Catalog.BokChoy, "Bok choy", "F"),
            new OwnPart(Catalog.Avocados, "Avocados", "CF"),
            new OwnPart(Catalog.Corn, "Corn", "W"),
            new OwnPart(Catalog.Vegetables, "Vegetables", "F"),
            new OwnPart(Catalog.VietHerbs, "Fresh herbs", "F"),
            new OwnPart(Catalog.ThaiHerbs, "Thai herbs", "FA"),
            new OwnPart(Catalog.Mango, "Mango", "WA"),
            new OwnPart(Catalog.Eggs, "Eggs", "R"),
            new OwnPart(Catalog.ZaatarCheese, "Cheese and za'atar", "UC"),
            new OwnPart(Catalog.Pepperoni, "Pepperoni", "US"),
            new OwnPart(Catalog.Pancetta, "Pancetta", "RU"),
            new OwnPart(Catalog.GreenPapaya, "Green papaya", "FA"),
            new OwnPart(Catalog.CreamCheese, "Cream cheese", "C"),  // menu pack 9
            new OwnPart(Catalog.Panko, "Breadcrumbs", "", "crumbed"),  // menu pack 11 (only fried)
            new OwnPart(Catalog.Hominy, "Hominy", "W"),  // menu pack 12
            new OwnPart(Catalog.SweetSourSauce, "Sweet and sour sauce", "U", "sweet and sour")   // menu pack 13: savoury; the spec's sweet and sour (WA) put white fish in 59% of the best recipes
        };

        public static readonly OwnStyle[] Styles =
        {
            new OwnStyle("grilled", "Grilled", FurnitureDef.MachineGrill, "a grill", 1.1, "UR"),
            new OwnStyle("fried", "Fried", FurnitureDef.MachineFryer, "a fryer", 1.0, "F"),
            new OwnStyle("stirfried", "Stir-fried", FurnitureDef.MachineWok, "a wok", 1.0, "US"),
            new OwnStyle("baked", "Baked", FurnitureDef.MachineOven, "an oven", 1.8, "CA"),
            new OwnStyle("steamed", "Steamed", FurnitureDef.MachineBamboo, "a bamboo steamer", 1.2, "F"),
            new OwnStyle("clayoven", "Clay oven", FurnitureDef.MachineTandoor, "a tandoor", 1.4, "SR")
        };

        /// <summary>The restaurant cuisines an own dish can belong to (all but Chef's kitchen).</summary>
        public static readonly string[] Cuisines = Array.FindAll(Catalog.DishCuisines, c => c != Catalog.Chef && c != Catalog.Local);

        public static OwnPart BasePart(string id) { return Find(Bases, id); }
        public static OwnPart MainPart(string id) { return Find(Mains, id); }
        public static OwnPart ExtraPart(string id) { return Find(Extras, id); }
        public static OwnStyle Style(string id) { for (int i = 0; i < Styles.Length; i++) if (Styles[i].Id == id) return Styles[i]; return null; }
        private static OwnPart Find(OwnPart[] l, string id) { for (int i = 0; i < l.Length; i++) if (l[i].Id == id) return l[i]; return null; }

        /// <summary>A whole recipe with known parts: cuisine, base, main, up to 3 different extras and a way of cooking.</summary>
        public static bool IsComplete(OwnDishDraft d)
        {
            if (d == null || Array.IndexOf(Cuisines, d.Cuisine) < 0 || BasePart(d.Base) == null || MainPart(d.Main) == null || Style(d.Style) == null || !ExtrasOk(d.Extras)) return false;
            if (NeedsFryer(d.Extras) && d.Style != "fried") return false;   // menu pack 11
            return !BakedOnly(d.Base) || d.Style == "baked";
        }

        /// <summary>Pizza dough and (menu pack 9) butter pastry have to be baked.</summary>
        public static bool BakedOnly(string baseId) { return baseId == Catalog.Dough || baseId == Catalog.ButterPastry; }

        /// <summary>menu pack 11: breadcrumbs only go on a fried dish.</summary>
        public static bool NeedsFryer(List<string> extras) { return extras != null && extras.Contains(Catalog.Panko); }

        public static bool ExtrasOk(List<string> extras)
        {
            if (extras == null) return true;
            if (extras.Count > Balance.OwnDish.MaxExtras) return false;
            for (int i = 0; i < extras.Count; i++) if (ExtraPart(extras[i]) == null || extras.IndexOf(extras[i]) != i) return false;
            return true;
        }

        /// <summary>Base, main and extras as ingredient ids, one portion each.</summary>
        public static string[] Uses(OwnDishDraft d)
        {
            List<string> l = new List<string> { d.Base, d.Main };
            if (d.Extras != null) l.AddRange(d.Extras);
            return l.ToArray();
        }

        public static double CookFactor(OwnDishDraft d)
        {
            OwnStyle s = Style(d.Style);
            return s == null ? 0.0 : s.CookFactor + Balance.OwnDish.ExtraCookFactor * (d.Extras == null ? 0 : d.Extras.Count);
        }

        // ---------- taste ----------

        private const string TagLetters = "RFSAWUC";
        private static readonly string[] TagNames = { "rich", "fresh", "spicy", "sour", "sweet", "savoury", "creamy" };
        private static readonly string[] GoodPairs = { "RF", "RA", "SC", "SW", "UA", "UF", "UW" };
        private static readonly string[] Clashes = { "CA", "SR", "WR" };

        private static string TagName(char t) { return TagNames[TagLetters.IndexOf(t)]; }
        private static string Cap(string s) { return s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s.Substring(1); }

        /// <summary>The words for a part's tags: "rich", "savoury".</summary>
        public static List<string> TagWords(string tags)
        {
            List<string> l = new List<string>();
            for (int i = 0; i < tags.Length; i++) l.Add(TagName(tags[i]));
            return l;
        }

        /// <summary>How often each tag appears over the main and the extras.</summary>
        private static int[] Count(OwnDishDraft d)
        {
            int[] n = new int[TagLetters.Length];
            OwnPart m = MainPart(d.Main);
            if (m != null) foreach (char c in m.Tags) n[TagLetters.IndexOf(c)]++;
            for (int i = 0; d.Extras != null && i < d.Extras.Count; i++)
            {
                OwnPart e = ExtraPart(d.Extras[i]);
                if (e != null) foreach (char c in e.Tags) n[TagLetters.IndexOf(c)]++;
            }
            return n;
        }

        private static bool Has(int[] n, string pair) { return n[TagLetters.IndexOf(pair[0])] > 0 && n[TagLetters.IndexOf(pair[1])] > 0; }

        private static bool Suits(OwnDishDraft d)
        {
            OwnStyle s = Style(d.Style);
            OwnPart m = MainPart(d.Main);
            if (s == null || m == null) return false;
            foreach (char c in m.Tags) if (s.Suits.IndexOf(c) >= 0) return true;
            return false;
        }

        /// <summary>Two or more of the parts are used by built-in dishes of this cuisine.</summary>
        private static bool HomeFood(OwnDishDraft d)
        {
            if (d.Base == null || d.Main == null) return false;
            int n = 0;
            foreach (string part in Uses(d))
                for (int i = 0; i < Catalog.BuiltInItems.Length; i++)
                {
                    MenuItemDef it = Catalog.BuiltInItems[i];
                    if (it.Cuisine == d.Cuisine && it.FoundIn == null && it.Uses != null && Array.IndexOf(it.Uses, part) >= 0) { n++; break; }
                }
            return n >= Balance.OwnDish.HomeParts;
        }

        /// <summary>The score without the home bonus and the secret part (before any clamping).</summary>
        public static int TasteScore(OwnDishDraft d)
        {
            int[] n = Count(d);
            int pairs = 0, score = Balance.OwnDish.ScoreBase;
            foreach (string p in GoodPairs) if (Has(n, p)) pairs++;
            score += Balance.OwnDish.PairBonus * Math.Min(Balance.OwnDish.MaxPairs, pairs);
            foreach (string c in Clashes) if (Has(n, c)) score -= Balance.OwnDish.ClashPenalty;
            for (int i = 0; i < n.Length; i++) if (n[i] > Balance.OwnDish.FreeRepeats) score -= Balance.OwnDish.RepeatPenalty * (n[i] - Balance.OwnDish.FreeRepeats);
            if (Suits(d)) score += Balance.OwnDish.StyleBonus;
            return score;
        }

        private static int Clamp(int v) { return Math.Max(0, Math.Min(100, v)); }

        private static int Unclamped(OwnDishDraft d) { return TasteScore(d) + (HomeFood(d) ? Balance.OwnDish.HomeBonus : 0); }

        /// <summary>The guess before a test cook: everything but the secret part.</summary>
        public static int Guess(OwnDishDraft d) { return Clamp(Unclamped(d)); }

        /// <summary>-6 to +6, from this game's salt and the recipe (the same recipe always gives the same number in one game). No dice.</summary>
        public static int Secret(uint salt, OwnDishDraft d)
        {
            List<string> parts = new List<string>(Uses(d));
            parts.Sort(StringComparer.Ordinal);
            string key = string.Join(",", parts.ToArray()) + "|" + d.Style;
            unchecked
            {
                uint h = 2166136261u ^ salt;
                for (int i = 0; i < key.Length; i++) h = (h ^ key[i]) * 16777619u;
                h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
                return (int)(h % (uint)(2 * Balance.OwnDish.SecretSpread + 1)) - Balance.OwnDish.SecretSpread;
            }
        }

        /// <summary>The real score, 0 to 100.</summary>
        public static int Score(uint salt, OwnDishDraft d) { return Clamp(Unclamped(d) + Secret(salt, d)); }

        public static string Word(int score)
        {
            return score >= 80 ? "Outstanding" : score >= 70 ? "Very good" : score >= 55 ? "Good" : score >= 40 ? "Plain" : "Odd";
        }

        /// <summary>The one sentence of a test cook: the first clash, too much of one tag, else the best pair.</summary>
        public static string Sentence(OwnDishDraft d)
        {
            int[] n = Count(d);
            foreach (string c in Clashes) if (Has(n, c)) return Cap(TagName(c[0])) + " and " + TagName(c[1]) + " fight each other.";
            for (int i = 0; i < n.Length; i++)
                if (n[i] > Balance.OwnDish.FreeRepeats)
                    return (n[i] == 3 ? "Three " : "Four ") + TagNames[i] + " things: a bit " + (TagLetters[i] == 'R' ? "heavy." : "much.");
            foreach (string p in GoodPairs) if (Has(n, p)) return Cap(TagName(p[0])) + " and " + TagName(p[1]) + " work well together.";
            return "Plain. It needs something to stand out.";
        }

        // ---------- money ----------

        /// <summary>The cheapest listed pack price of one portion of this ingredient (never today's market price).</summary>
        public static double PortionPrice(string ingredientId)
        {
            double best = 0;
            for (int i = 0; i < Catalog.Products.Length; i++)
            {
                ProductDef p = Catalog.Products[i];
                if (p.ItemId != ingredientId) continue;
                double each = p.PackPrice / p.Portions;
                if (best == 0 || each < best) best = each;
            }
            return best;
        }

        /// <summary>What one plate costs (the parts you have picked so far).</summary>
        public static double Cost(OwnDishDraft d)
        {
            double sum = 0;
            if (BasePart(d.Base) != null) sum += PortionPrice(d.Base);
            if (MainPart(d.Main) != null) sum += PortionPrice(d.Main);
            for (int i = 0; d.Extras != null && i < d.Extras.Count; i++) if (ExtraPart(d.Extras[i]) != null) sum += PortionPrice(d.Extras[i]);
            return sum;
        }

        private static double Grid(double v) { return Math.Floor(v / Balance.Menu.PriceStep + 0.5) * Balance.Menu.PriceStep; }

        public static double FairPrice(double cost, int score)
        {
            return Grid((Balance.OwnDish.FairBase + Balance.OwnDish.FairPerCost * cost) * (Balance.OwnDish.FairScoreBase + score / Balance.OwnDish.FairScoreDivisor));
        }

        // ---------- names ----------

        /// <summary>The name as it is kept, or null when it is not 2 to 24 letters, digits, spaces and ' - &amp; . after trimming.</summary>
        public static string CleanName(string name)
        {
            string t = (name ?? "").Trim();
            if (t.Length < Balance.OwnDish.NameMin || t.Length > Balance.OwnDish.NameMax) return null;
            for (int i = 0; i < t.Length; i++) if (!NameChar(t[i])) return null;
            return t;
        }

        private static bool NameChar(char c) { return char.IsLetterOrDigit(c) || c == ' ' || c == '\'' || c == '-' || c == '&' || c == '.'; }

        /// <summary>A saved name made usable: unknown characters go, too long is cut. "" when nothing is left.</summary>
        internal static string FixName(string name)
        {
            StringBuilder b = new StringBuilder();
            foreach (char c in name ?? "") if (NameChar(c)) b.Append(c);
            string t = b.ToString().Trim();
            if (t.Length > Balance.OwnDish.NameMax) t = t.Substring(0, Balance.OwnDish.NameMax).Trim();
            return t.Length < Balance.OwnDish.NameMin ? "" : t;
        }

        /// <summary>Style + main + base ("Grilled lamb flatbread"), shortened to fit; a number is added until <paramref name="taken"/> says it is free.</summary>
        public static string SuggestName(OwnDishDraft d, Predicate<string> taken)
        {
            OwnPart b = BasePart(d.Base), m = MainPart(d.Main);
            OwnStyle s = Style(d.Style);
            string main = m == null ? "" : m.Short.ToLowerInvariant(), bas = b == null ? "" : b.Short;
            string name = Join(s == null ? "" : s.Name, main, bas);
            if (name.Length > Balance.OwnDish.NameMax) name = Join(Cap(main), bas);
            if (name.Length > Balance.OwnDish.NameMax) name = Cap(main);
            name = Cap(name);
            if (name.Length < Balance.OwnDish.NameMin) name = "My dish";
            string free = name;
            for (int n = 2; taken != null && taken(free); n++)
            {
                string tail = " " + n;
                free = (name.Length + tail.Length > Balance.OwnDish.NameMax ? name.Substring(0, Balance.OwnDish.NameMax - tail.Length).Trim() : name) + tail;
            }
            return free;
        }

        private static string Join(params string[] words) { return string.Join(" ", Array.FindAll(words, w => w.Length > 0)); }
    }
}
