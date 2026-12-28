using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>A cook-off theme (step 8.7): which dishes fit it.</summary>
    public sealed class CookOffTheme
    {
        public string Id, Name, Wants;
        internal Func<MenuItemDef, bool> Full, Half;
        /// <summary>Four dishes the rivals bring.</summary>
        internal string[] RivalDishes;

        /// <summary>12 (fits), 5 (half fits) or 0.</summary>
        public int Fit(MenuItemDef d) { return Full(d) ? Balance.CookOff.FullFit : Half(d) ? Balance.CookOff.HalfFit : 0; }
    }

    /// <summary>Someone you can meet at a cook-off.</summary>
    public sealed class CookOffRival
    {
        public string Id, Name;
        public int Strength;
    }

    public static class CookOffBook
    {
        private static bool Main(MenuItemDef d) { return d.Kind == "main"; }

        private static bool Uses(MenuItemDef d, params string[] what)
        {
            for (int i = 0; d.Uses != null && i < d.Uses.Length; i++) if (Array.IndexOf(what, d.Uses[i]) >= 0) return true;
            return false;
        }

        private static bool Is(string value, params string[] what) { return Array.IndexOf(what, value) >= 0; }

        private static bool SoupOrDumplings(MenuItemDef d)
        {
            return Is(d.Id, Catalog.Minestrone, Catalog.Sinigang, Catalog.TomYum, Catalog.SoupDay, Catalog.Pozole, Catalog.Dumplings, Catalog.DimSum, Catalog.Gyoza);
        }

        private static bool Price(MenuItemDef d, int from) { return Main(d) && d.DefaultPrice >= from; }

        /// <summary>Can this be entered at all? Food, and the café's drinks.</summary>
        public static bool CanEnter(MenuItemDef d) { return d.Kind != "drink" || d.Cuisine == Catalog.Cafe; }

        public static readonly CookOffTheme[] Themes =
        {
            new CookOffTheme { Id = "street", Name = "Street food", Wants = "Mexican, American or Middle Eastern mains, or any side. A cheap main half fits.",
                Full = d => d.Kind == "side" || (Main(d) && Is(d.Cuisine, Catalog.Mexican, Catalog.American, Catalog.Mideast)),
                Half = d => Main(d) && d.DefaultPrice <= Balance.CookOff.StreetMain,
                RivalDishes = new[] { "loaded hot dog", "corn on a stick", "kebab wrap", "cheese fries" } },
            new CookOffTheme { Id = "noodles", Name = "Noodles and pasta", Wants = "Anything with noodles or pasta. Soups and dumplings half fit.",
                Full = d => Uses(d, Catalog.Pasta, Catalog.PancitNoodles, Catalog.EggNoodles, Catalog.RamenNoodles, Catalog.RiceNoodles, Catalog.GlassNoodles, Catalog.UdonNoodles, Catalog.LasagnaSheets),
                Half = SoupOrDumplings,
                RivalDishes = new[] { "tagliatelle", "cold sesame noodles", "baked macaroni", "dumpling soup" } },
            new CookOffTheme { Id = "fire", Name = "Playing with fire", Wants = "Spicy dishes. Mains from the grill, oven, tandoor, plancha or wok half fit.",
                Full = d => d.Spicy,
                Half = d => Main(d) && Is(d.Machine, FurnitureDef.MachineGrill, FurnitureDef.MachineTandoor, FurnitureDef.MachinePlancha, FurnitureDef.MachineWok, FurnitureDef.MachineOven),
                RivalDishes = new[] { "ghost pepper wings", "flamed ribs", "chilli noodles", "charred peppers" } },
            new CookOffTheme { Id = "garden", Name = "From the garden", Wants = "Vegetarian mains. Dishes with vegetables, bok choy or avocado half fit.",
                Full = d => Main(d) && d.Vegetarian,
                Half = d => Uses(d, Catalog.Vegetables, Catalog.BokChoy, Catalog.Avocados),
                RivalDishes = new[] { "roast beet salad", "pumpkin tart", "stuffed peppers", "pea risotto" } },
            new CookOffTheme { Id = "sweet", Name = "Sweet finish", Wants = "Desserts. Café drinks half fit.",
                Full = d => d.Kind == "dessert",
                Half = d => d.IsDrink && d.Cuisine == Catalog.Cafe,
                RivalDishes = new[] { "lemon tart", "chocolate pot", "apple pie", "honey cake" } },
            new CookOffTheme { Id = "sea", Name = "Out of the water", Wants = "Shrimp, white fish or tuna. Japanese and Thai mains half fit.",
                Full = d => Uses(d, Catalog.Shrimp, Catalog.WhiteFish),
                Half = d => Main(d) && Is(d.Cuisine, Catalog.Japanese, Catalog.Thai),
                RivalDishes = new[] { "fried calamari", "fish pie", "shrimp rolls", "grilled sardines" } },
            new CookOffTheme { Id = "comfort", Name = "Comfort food", Wants = "Stewing beef, brisket, broth or cream. American, pub and Filipino mains and schnitzel half fit.",
                Full = d => Uses(d, Catalog.StewingBeef, Catalog.BeefBrisket, Catalog.Broth, Catalog.Cream),
                Half = d => (Main(d) && Is(d.Cuisine, Catalog.American, Catalog.Pub, Catalog.Filipino)) || d.Id == "schnitzel",   // step 11.3
                RivalDishes = new[] { "meat loaf", "shepherd's pie", "chicken soup", "macaroni cheese" } },
            new CookOffTheme { Id = "luxury", Name = "One perfect plate", Wants = "Chef dishes and mains of $18 or more. Mains of $13 or more half fit.",
                Full = d => d.Cuisine == Catalog.Chef || Price(d, Balance.CookOff.LuxuryMain),
                Half = d => Price(d, Balance.CookOff.FineMain),
                RivalDishes = new[] { "duck in cherry sauce", "truffle tagliolini", "lobster bisque", "rack of lamb" } }
        };

        public static CookOffTheme Theme(string id)
        {
            for (int i = 0; i < Themes.Length; i++) if (Themes[i].Id == id) return Themes[i];
            return null;
        }

        /// <summary>The six from around town, then those who fill empty places.</summary>
        public static readonly CookOffRival[] Rivals =
        {
            new CookOffRival { Id = "marco", Name = "Marco", Strength = 55 },
            new CookOffRival { Id = "bigbun", Name = "Dale", Strength = 48 },
            new CookOffRival { Id = "tina", Name = "Tina", Strength = 60 },
            new CookOffRival { Id = "quicktrack", Name = "Marge", Strength = 50 },
            new CookOffRival { Id = "aurelie", Name = "Aurélie", Strength = 68 },
            new CookOffRival { Id = "velvet", Name = "Laurent", Strength = 70 },
            new CookOffRival { Id = "harbour", Name = "The Harbour Grill", Strength = 52 },
            new CookOffRival { Id = "pia", Name = "Nonna Pia", Strength = 62 },
            new CookOffRival { Id = "mill", Name = "The Old Mill", Strength = 57 }   // only when you know nobody in town at all
        };
        public const int TownRivals = 6;

        public static CookOffRival Rival(string id)
        {
            for (int i = 0; i < Rivals.Length; i++) if (Rivals[i].Id == id) return Rivals[i];
            return null;
        }

        // ---------- the sums (also used by the checks) ----------

        public static double Score(int cook, double quality, int fit, int first, int second, int die)
        {
            return Balance.CookOff.CookPoints * cook + Balance.CookOff.QualityPoints * quality + fit + first + second + die;
        }

        /// <summary>A rival's score: their strength, a normal swing and what your wins taught them.</summary>
        public static double RivalScore(CookOffRival r, int wins, Rng dice)
        {
            double u = 1.0 - dice.NextDouble(), v = dice.NextDouble();
            double normal = Math.Sqrt(-2.0 * Math.Log(u)) * Math.Cos(2.0 * Math.PI * v);
            return r.Strength + Balance.CookOff.RivalSwing * normal + Math.Min(Balance.CookOff.RivalWinsMost, Balance.CookOff.RivalPerWin * wins);
        }
    }
}
