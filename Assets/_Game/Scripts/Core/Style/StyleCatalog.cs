using System;

namespace Cafe.Core
{
    /// <summary>The kinds of cosmetics (step 4.7b; paint: step 5.4b). The strings are used in saves and in the window.</summary>
    public static class StyleKinds
    {
        public const string Uniform = "uniform", Awning = "awning", Truck = "truck", Room = "room", Extra = "extra", Paint = "paint";
    }

    /// <summary>The three crews that wear a uniform (step 4.7b). "" means everyone.</summary>
    public static class StyleCrews
    {
        public const string Cook = "cook", Counter = "counter", Waiter = "waiter", Everyone = "";
        public static readonly string[] All = { Cook, Counter, Waiter };
    }

    /// <summary>One thing to buy in the Style window (step 4.7b). Names and data only: how it looks is in the Unity side (StyleLooks).</summary>
    public sealed class StyleItem
    {
        public string Id, Kind, Name, Theme = "";
        public double Price;
        public int UnlockChapters;
        public Season? Season;       // only sold in this season (worn all year)
        public string[] ColorNames;  // the first colour is the one it is sold in
        public string Description = "";
        /// <summary>Step 7.3: "medal" = a challenge reward (no price, not bought).</summary>
        public string Source = "";
        public bool IsMedal { get { return Source == StyleCatalog.SourceMedal; } }

        /// <summary>Free items are owned from the start.</summary>
        public bool Free { get { return Price <= 0 && !IsMedal; } }
    }

    /// <summary>
    /// Step 4.7b: every cosmetic (docs/specs/4.7b-cosmetics.md section 1). Looks only: nothing here changes ratings, guests, speed or cozy
    /// points and nothing rolls a die. Ids are saved and never change.
    /// </summary>
    public static class StyleCatalog
    {
        public const string SourceMedal = "medal";
        public const string AwningBronze = "a_bronze", AwningSilver = "a_silver", AwningGold = "a_gold";
        public const string Classic = "u_classic", AwningClassic = "a_classic", TruckFactory = "t_factory", RoomStreet = "r_street";
        public const string Lights = "x_lights", Bunting = "x_bunting", Flowers = "x_flowers", Neon = "x_neon";
        public const string ThemeClassic = "classic", ThemeFood = "food", ThemeCute = "cute", ThemeSeasonal = "seasonal";

        private static StyleItem U(string id, string name, string theme, double price, int chapters, string desc, params string[] colors)
        {
            return new StyleItem { Id = id, Kind = StyleKinds.Uniform, Name = name, Theme = theme, Price = price, UnlockChapters = chapters, Description = desc, ColorNames = colors };
        }

        private static StyleItem I(string kind, string id, string name, double price, string desc, params string[] colors)
        {
            return new StyleItem { Id = id, Kind = kind, Name = name, Price = price, Description = desc, ColorNames = colors };
        }

        private static StyleItem M(string id, string name, string how, string color)
        {
            return new StyleItem { Id = id, Kind = StyleKinds.Awning, Name = name, Price = 0, Source = SourceMedal, Description = how, ColorNames = new[] { color } };
        }

        private static StyleItem S(StyleItem i, Season season) { i.Season = season; return i; }

        public static readonly StyleItem[] All =
        {
            U(Classic, "Classic whites", ThemeClassic, 0, 0, "The whites and coloured aprons you started with.", "Classic"),
            U("u_street", "Street crew", ThemeClassic, 60, 0, "A cap, a polo shirt and a waist apron.", "Red", "Blue", "Mustard"),
            U("u_diner", "50s diner", ThemeFood, 90, 0, "Paper hats and bow ties.", "Cherry", "Mint", "Bubblegum"),
            U("u_barista", "Barista", ThemeFood, 90, 0, "A beret and a bib apron with a pocket.", "Forest", "Mocha", "Navy"),
            U("u_trattoria", "Trattoria", ThemeFood, 140, 1, "Striped shirt, scarf and straw boater.", "Red scarf", "Green scarf", "Blue scarf"),
            U("u_taqueria", "Taqueria", ThemeFood, 140, 1, "A bandana and embroidered trim.", "Sunset", "Turquoise", "Pink"),
            U("u_teahouse", "Tea house", ThemeFood, 160, 2, "A high-collar jacket with gold knot buttons.", "Ruby", "Jade", "Ink"),
            U("u_izakaya", "Izakaya", ThemeFood, 160, 2, "A happi coat and a headband.", "Indigo", "Crimson", "Black"),
            U("u_farm", "Farmhouse", ThemeCute, 120, 1, "Dungarees, a checked shirt and a straw hat.", "Denim", "Olive", "Berry"),
            U("u_cat", "Cat cafe", ThemeCute, 180, 1, "Cat ears and a bell collar.", "Pink", "Lavender", "Cream"),
            U("u_bistro", "Black tie bistro", ThemeClassic, 220, 2, "Waistcoat, bow tie and a long apron.", "Black", "Burgundy", "Navy"),
            S(U("u_spooky", "Spooky season", ThemeSeasonal, 100, 0, "Witch hats for the autumn.", "Purple", "Orange", "Green"), Season.Autumn),
            S(U("u_winter", "Winter holiday", ThemeSeasonal, 100, 0, "Jumpers and fluffy hats for the winter.", "Red", "Green", "Ice"), Season.Winter),

            I(StyleKinds.Awning, AwningClassic, "Classic stripes", 0, "Red and cream, as it was.", "Red and cream"),
            I(StyleKinds.Awning, "a_fresh", "Fresh stripes", 50, "Light stripes with cream.", "Mint", "Sky", "Lemon"),
            I(StyleKinds.Awning, "a_candy", "Candy stripes", 80, "Sweet shop colours.", "Pink and white", "Lilac and pink", "Peach and mint"),
            M(AwningBronze, "Bronze stripes", "Win any " + Balance.Modes.BronzeAwningMedals + " medals in Challenges.", "Bronze and cream"),
            M(AwningSilver, "Silver stripes", "Win " + Balance.Modes.SilverAwningMedals + " silver or gold medals in Challenges.", "Silver and white"),
            M(AwningGold, "Gold stripes", "Win " + Balance.Modes.GoldAwningMedals + " gold medals in Challenges.", "Gold and cream"),
            I(StyleKinds.Awning, "a_night", "Night market", 120, "Deep colours for the evening.", "Navy and gold", "Black and red", "Plum and teal"),

            I(StyleKinds.Truck, TruckFactory, "Factory paint", 0, "The truck's own colours.", "Factory"),
            I(StyleKinds.Truck, "t_retro", "Retro two-tone", 150, "A two-tone paint job from the old days.", "Cherry and cream", "Mint and cream", "Butter and brown"),
            I(StyleKinds.Truck, "t_bold", "Bold pop", 150, "Loud colours that turn heads.", "Orange and navy", "Magenta and yellow", "Lime and purple"),
            I(StyleKinds.Truck, "t_night", "Midnight", 250, "Dark paint with a shiny trim.", "Black and gold", "Navy and silver"),

            I(StyleKinds.Room, RoomStreet, "Street colours", 0, "The street's own tone.", "Street"),
            I(StyleKinds.Room, "r_diner", "Checkerboard diner", 300, "A black and white kind of floor.", "Red", "Teal", "Black"),
            I(StyleKinds.Room, "r_wood", "Warm wood", 300, "Plank floor and warm walls.", "Oak", "Walnut", "Honey"),
            I(StyleKinds.Room, "r_pastel", "Pastel cafe", 350, "Soft checks and pale walls.", "Pink", "Mint", "Lavender"),
            I(StyleKinds.Room, "r_moody", "Moody lounge", 450, "Dark planks for a quiet evening.", "Forest", "Plum", "Midnight"),

            I(StyleKinds.Extra, Lights, "String lights", 60, "Bulbs along the roof edge that glow after dark.", "Warm", "Rainbow"),
            I(StyleKinds.Extra, Bunting, "Bunting", 40, "A string of little flags.", "Party", "Red and white", "Pastel"),
            I(StyleKinds.Extra, Flowers, "Flower boxes", 50, "Flowers on the counter front.", "Mixed", "Red", "Lavender"),
            I(StyleKinds.Extra, Neon, "Neon OPEN sign", 120, "Lit while you are open.", "Pink", "Blue", "Green"),

            // step 5.4b: outside paint for a building you own, picked per building
            I(StyleKinds.Paint, "p_brick", "Brick red", 150, "Outside paint for your own building.", "Brick red"),
            I(StyleKinds.Paint, "p_sage", "Sage green", 150, "Outside paint for your own building.", "Sage green"),
            I(StyleKinds.Paint, "p_sky", "Sky blue", 150, "Outside paint for your own building.", "Sky blue"),
            I(StyleKinds.Paint, "p_butter", "Butter yellow", 150, "Outside paint for your own building.", "Butter yellow"),
            I(StyleKinds.Paint, "p_charcoal", "Charcoal", 150, "Outside paint for your own building.", "Charcoal"),
            I(StyleKinds.Paint, "p_cream", "Cream", 150, "Outside paint for your own building.", "Cream"),
        };

        public static StyleItem Get(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return All[i];
            return null;
        }

        /// <summary>The item a slot goes back to: the free one of its kind.</summary>
        public static string DefaultOf(string kind)
        {
            switch (kind)
            {
                case StyleKinds.Uniform: return Classic;
                case StyleKinds.Awning: return AwningClassic;
                case StyleKinds.Truck: return TruckFactory;
                case StyleKinds.Room: return RoomStreet;
                default: return "";
            }
        }
    }
}
