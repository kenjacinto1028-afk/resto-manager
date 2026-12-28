using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>A market group: supplier prices of everything in it move together (step 5B.2).</summary>
    public sealed class MarketGoodDef
    {
        public string Id;            // saved in files, never change
        public string Name;          // "Fruit and vegetables"
        public string Short;         // "vegetables", for the report and the paper
        public double Wobble;        // the nightly dice, plus or minus
        public double[] Season;      // factor in Spring, Summer, Autumn, Winter
    }

    /// <summary>A jump in one group's price, warned two nights ahead (step 5B.2).</summary>
    public sealed class MarketShockDef
    {
        public string Id;            // saved in files, never change
        public string Group;
        public double Factor;
        public int MinNights, MaxNights;
        public Season[] Seasons;     // the seasons it can start in; null = all
        public string Short;         // "Late frost", for the News column
        public string Headline;
        public string Text;
    }

    /// <summary>Step 5B.2 living ingredient prices (spec docs/specs/5b.2-ingredient-prices.md, section 9 wins): the groups, what is in them and the shocks.</summary>
    public static class MarketCatalog
    {
        public const string Meat = "meat";
        public const string Poultry = "poultry";
        public const string Fish = "fish";
        public const string Veg = "veg";
        public const string Dairy = "dairy";
        public const string Grain = "grain";
        public const string Coffee = "coffee";
        public const string Steady = "steady";   // never moves, never saved

        public static readonly MarketGoodDef[] Groups =
        {
            new MarketGoodDef { Id = Meat,    Name = "Beef and pork",           Short = "beef and pork",   Wobble = 0.02,  Season = new[] { 1.00, 1.03, 0.98, 1.00 } },
            new MarketGoodDef { Id = Poultry, Name = "Chicken and duck",        Short = "chicken",         Wobble = 0.02,  Season = new[] { 1.00, 1.00, 1.00, 1.00 } },
            new MarketGoodDef { Id = Fish,    Name = "Fish",                    Short = "fish",            Wobble = 0.03,  Season = new[] { 1.00, 0.97, 1.00, 1.05 } },
            new MarketGoodDef { Id = Veg,     Name = "Fruit and vegetables",    Short = "vegetables",      Wobble = 0.03,  Season = new[] { 1.00, 0.92, 0.96, 1.12 } },
            new MarketGoodDef { Id = Dairy,   Name = "Dairy",                   Short = "dairy",           Wobble = 0.015, Season = new[] { 0.98, 1.02, 1.00, 1.00 } },
            new MarketGoodDef { Id = Grain,   Name = "Bread, rice and noodles", Short = "bread and rice",  Wobble = 0.015, Season = new[] { 1.02, 1.00, 0.96, 1.02 } },
            new MarketGoodDef { Id = Coffee,  Name = "Coffee and tea",          Short = "coffee and tea",  Wobble = 0.02,  Season = new[] { 1.00, 1.00, 1.00, 1.00 } },
            new MarketGoodDef { Id = Steady,  Name = "Steady goods",            Short = "steady goods",    Wobble = 0.0,   Season = new[] { 1.00, 1.00, 1.00, 1.00 } }
        };

        private const string FromThen = " from the day after tomorrow.";

        public static readonly MarketShockDef[] Shocks =
        {
            new MarketShockDef { Id = "frost", Group = Veg, Factor = 1.30, MinNights = 5, MaxNights = 8, Seasons = new[] { Season.Winter, Season.Spring }, Short = "Late frost",
                Headline = "Late frost hits the fields", Text = "Farmers expect a poor week. Vegetables and fruit will cost more" + FromThen },
            new MarketShockDef { Id = "drought", Group = Veg, Factor = 1.25, MinNights = 6, MaxNights = 9, Seasons = new[] { Season.Summer }, Short = "Drought",
                Headline = "No rain in sight", Text = "Dry fields mean fewer vegetables. Prices go up" + FromThen },
            new MarketShockDef { Id = "cattle", Group = Meat, Factor = 1.25, MinNights = 6, MaxNights = 9, Short = "Meat shortage",
                Headline = "Beef and pork in short supply", Text = "Butchers warn of higher prices" + FromThen },
            new MarketShockDef { Id = "coop", Group = Poultry, Factor = 1.30, MinNights = 5, MaxNights = 8, Short = "Farm clean-up",
                Headline = "Egg and chicken farms close for a clean-up", Text = "Chicken and eggs will be dearer" + FromThen },
            new MarketShockDef { Id = "storm", Group = Fish, Factor = 1.35, MinNights = 4, MaxNights = 6, Seasons = new[] { Season.Autumn, Season.Winter }, Short = "Storm",
                Headline = "Storm keeps the boats in", Text = "Fresh fish will be scarce" + FromThen },
            new MarketShockDef { Id = "milk", Group = Dairy, Factor = 1.20, MinNights = 5, MaxNights = 7, Short = "Milk lorry strike",
                Headline = "Milk lorry drivers on strike", Text = "Cheese and cream will cost more" + FromThen },
            new MarketShockDef { Id = "mill", Group = Grain, Factor = 1.20, MinNights = 6, MaxNights = 9, Short = "Flour mill repairs",
                Headline = "Flour mill stops for repairs", Text = "Bread, noodles and dough go up" + FromThen },
            new MarketShockDef { Id = "beans", Group = Coffee, Factor = 1.25, MinNights = 8, MaxNights = 12, Short = "Poor coffee harvest",
                Headline = "Poor coffee harvest", Text = "Roasters raise prices" + FromThen },
            new MarketShockDef { Id = "harvest", Group = Veg, Factor = 0.80, MinNights = 5, MaxNights = 8, Seasons = new[] { Season.Summer, Season.Autumn }, Short = "Bumper harvest",
                Headline = "Bumper harvest", Text = "More vegetables than anyone can sell. Prices drop" + FromThen },
            new MarketShockDef { Id = "meatdeal", Group = Meat, Factor = 0.85, MinNights = 5, MaxNights = 7, Short = "Butcher price war",
                Headline = "Butchers cut prices", Text = "A price war among butchers makes meat cheaper" + FromThen },
            new MarketShockDef { Id = "milkglut", Group = Dairy, Factor = 0.85, MinNights = 5, MaxNights = 7, Seasons = new[] { Season.Spring, Season.Summer }, Short = "Too much milk",
                Headline = "Too much milk", Text = "Dairies lower their prices" + FromThen }
        };

        // every ItemId a product restocks, by group. A later menu pack must add its items here (CheckMarket fails if one is missing).
        private static readonly string[][] Items =
        {
            new[] { Meat, "hotdog burger taco_meat pepperoni pancetta pork_belly tapa bulgogi_beef pork_bones lamb stewing_beef beef_brisket wagyu steak ribs longganisa sausages puff_beef" },
            new[] { Poultry, "chicken chicken_wings duck eggs gyoza_box whole_chicken" },
            new[] { Fish, "white_fish shrimp takoyaki_mix port_catch kira_salmon kira_tuna" },
            new[] { Veg, "fries lemonade herb_fries berry_tea pumpkin_lemonade avocados corn bok_choy kimchi namul calamansi tomato_sauce vegetables thai_herbs viet_herbs green_papaya mango agua_fresca potatoes_mash alp_potatoes bella_aubergines bella_granita_mix" },
            new[] { Dairy, "cheese mozzarella mascarpone cream cocoa peppermint_cocoa paneer tres_leches_cake halo_halo_mix bingsu_mix egg_tart_box tofu mango_lassi zaatar_cheese cream_cheese gelato ube_cake_box alp_cheese alpine_chocolate" },
            new[] { Grain, "buns dough naan_dough wonton_wrappers lumpia_wrappers rice_paper tortillas masa pasta pancit_noodles egg_noodles ramen_noodles rice_noodles glass_noodles "
                + "jasmine_rice basmati rice_beans rice_cakes lentils bao_buns samosa_pastry mochi_box gulab_mix churro_mix banh_xeo_batter chickpea_mix flatbread baguette baklava_box knafeh_mix butter_pastry bagel_dough cake_mix macaroni batter_mix udon_noodles panko taiyaki_mix lasagna_sheets arborio hominy bibingka_mix kira_sushi_rice bella_orecchiette river_sourdough river_scone_mix" },
            new[] { Coffee, "coffee iced_coffee barley_tea jasmine_tea masala_chai green_tea thai_iced_tea mint_tea viet_coffee matcha_latte flat_white" },
            new[] { Steady, "soda craft_soda curry_spices sinigang_base gochujang miso thai_curry_paste peanut_sauce tahini che_mix coconut_milk horchata beer_keg house_keg cider house_wine root_beer_float sweet_sour cocktail port_ice_syrup bella_olive_oil" }
        };

        private static readonly Dictionary<string, string> ByItem = BuildByItem();

        private static Dictionary<string, string> BuildByItem()
        {
            Dictionary<string, string> d = new Dictionary<string, string>();
            for (int i = 0; i < Items.Length; i++)
            {
                string[] ids = Items[i][1].Split(' ');
                for (int k = 0; k < ids.Length; k++) if (ids[k].Length > 0) d.Add(ids[k], Items[i][0]);
            }
            return d;
        }

        /// <summary>Is this item named in the table?</summary>
        public static bool IsListed(string itemId) { return itemId != null && ByItem.ContainsKey(itemId); }

        /// <summary>The group of an item (anything not named is steady).</summary>
        public static string GroupOf(string itemId)
        {
            string g;
            return itemId != null && ByItem.TryGetValue(itemId, out g) ? g : Steady;
        }

        public static MarketGoodDef Group(string id)
        {
            for (int i = 0; i < Groups.Length; i++) if (Groups[i].Id == id) return Groups[i];
            return null;
        }

        public static MarketShockDef Shock(string id)
        {
            for (int i = 0; i < Shocks.Length; i++) if (Shocks[i].Id == id) return Shocks[i];
            return null;
        }
    }
}
