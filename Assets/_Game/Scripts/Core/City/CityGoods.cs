namespace Cafe.Core
{
    /// <summary>
    /// Steps 9.3 and 9.4 (spec docs/specs/9.2-9.5-cities.md section 4): what the cities add to the catalogue: dishes, ingredients, their
    /// suppliers and packs. Always appended after the older rows. The dishes have no recipe price: they come with the city.
    /// </summary>
    internal static class CityGoods
    {
        internal const string Catch = "port_catch", IceSyrup = "port_ice_syrup", SushiRice = "kira_sushi_rice", Salmon = "kira_salmon", Tuna = "kira_tuna",
            AlpCheese = "alp_cheese", AlpPotatoes = "alp_potatoes", Orecchiette = "bella_orecchiette", OliveOil = "bella_olive_oil", Aubergines = "bella_aubergines", GranitaMix = "bella_granita_mix",
            Sourdough = "river_sourdough", SconeMix = "river_scone_mix";
        internal const string AlpineChocolate = "alpine_chocolate", FlatWhite = "flat_white", Fondue = "fondue", ShavedIce = "shaved_ice", Granita = "granita";

        /// <summary>Only a city's supplier has it.</summary>
        internal static bool IsCityGood(string itemId)
        {
            for (int i = Catalog.Products.Length - 1; i >= 0; i--) if (Catalog.Products[i].ItemId == itemId) { SupplierDef s = Catalog.Supplier(Catalog.Products[i].SupplierId); return s != null && s.City != null; }
            return false;
        }

        private static MenuItemDef Dish(string city, string id, string name, string cuisine, string kind, double price, string machine, double cook, params string[] uses)
        {
            return new MenuItemDef
            {
                Id = id, Name = name, City = city, Cuisine = cuisine, Kind = kind, DefaultPrice = price, MinPrice = System.Math.Round(price / 3.0 * 2.0) / 2.0, MaxPrice = System.Math.Round(price * 2.5 * 2.0) / 2.0,
                RushLabel = name.ToLowerInvariant(), RestaurantOnly = true, Machine = machine, CityCook = cook, Uses = uses
            };
        }

        private static MenuItemDef Drink(string city, string id, string name, double price, FoodFlags has)
        {
            return new MenuItemDef { Id = id, Name = name, City = city, Cuisine = Catalog.Cafe, Kind = "drink", IsDrink = true, DefaultPrice = price, MinPrice = 1.5, MaxPrice = price * 2.5, RushLabel = name.ToLowerInvariant(), RestaurantOnly = true, Has = has };
        }

        internal static MenuItemDef[] Items()
        {
            const string grill = FurnitureDef.MachineGrill, plancha = FurnitureDef.MachinePlancha, oven = FurnitureDef.MachineOven, pasta = FurnitureDef.MachinePasta;
            MenuItemDef fondue = Dish(World.Alpenhof, Fondue, "Cheese fondue", Catalog.Local, "main", 16, null, 0, AlpCheese, Catalog.Baguette);
            fondue.TableOnly = true;
            fondue.MinGroup = 2;
            return new[]
            {
                Dish(World.PortSol, "port_fish_tacos", "Fish tacos", Catalog.Mexican, "main", 11, plancha, 0.9, Catch, Catalog.Tortillas, Catalog.Avocados),
                Dish(World.PortSol, "ceviche", "Ceviche", Catalog.Local, "side", 8, null, 0, Catch, Catalog.Corn),
                Dish(World.PortSol, "paella", "Seafood paella", Catalog.Local, "main", 16, plancha, 2.0, Catalog.JasmineRice, Catalog.Shrimp, Catch, Catalog.Vegetables),
                Dish(World.PortSol, ShavedIce, "Shaved ice", Catalog.Local, "dessert", 4, null, 0, IceSyrup),
                Dish(World.Kirabashi, "nigiri", "Salmon nigiri", Catalog.Japanese, "main", 13, null, 0, SushiRice, Salmon),
                Dish(World.Kirabashi, "tuna_roll", "Tuna roll", Catalog.Japanese, "main", 11, null, 0, SushiRice, Tuna),
                Dish(World.Kirabashi, "chirashi", "Chirashi bowl", Catalog.Japanese, "main", 17, null, 0, SushiRice, Salmon, Tuna),
                Dish(World.Kirabashi, "yakitori", "Yakitori", Catalog.Japanese, "side", 6, grill, 0.8, Catalog.Chicken),
                fondue,
                Dish(World.Alpenhof, "raclette", "Raclette", Catalog.Local, "main", 13, grill, 1.0, AlpCheese, AlpPotatoes),
                Dish(World.Alpenhof, "rosti", "R\u00f6sti", Catalog.Local, "side", 6, grill, 0.9, AlpPotatoes, Catalog.Eggs),
                Drink(World.Alpenhof, AlpineChocolate, "Alpine hot chocolate", 5, FoodFlags.Dairy),
                Dish(World.Bellacosta, "orecchiette", "Orecchiette", Catalog.Italian, "main", 13, pasta, 1.2, Orecchiette, OliveOil, Catalog.Vegetables),
                Dish(World.Bellacosta, "parmigiana", "Parmigiana", Catalog.Italian, "main", 13, oven, 1.8, Aubergines, Catalog.TomatoSauce, Catalog.Mozzarella),
                Dish(World.Bellacosta, "caprese", "Caprese", Catalog.Italian, "side", 8, null, 0, Catalog.Mozzarella, Catalog.TomatoSauce, OliveOil),
                Dish(World.Bellacosta, Granita, "Granita", Catalog.Local, "dessert", 5, null, 0, GranitaMix),
                Dish(World.Rivermouth, "breakfast_plate", "Full breakfast", Catalog.Local, "main", 11, grill, 1.2, Catalog.Eggs, Catalog.Pancetta, Sourdough),
                Dish(World.Rivermouth, "toastie", "Cheese toastie", Catalog.Cafe, "main", 8, grill, 0.8, Sourdough, Catalog.Mozzarella),
                Dish(World.Rivermouth, "scone", "Scone with cream", Catalog.Cafe, "dessert", 5, oven, 0.6, SconeMix, Catalog.Cream),
                Drink(World.Rivermouth, FlatWhite, "Flat white", 5, FoodFlags.Dairy)
            };
        }

        internal static SupplierDef[] Suppliers()
        {
            return new[]
            {
                Sup(World.PortSol, "Port Sol fish quay", "the day's catch", "Whatever the boats brought in, and syrup for shaved ice."),
                Sup(World.Kirabashi, "Kirabashi fish hall", "sushi rice, salmon and tuna", "The auction starts at four in the morning."),
                Sup(World.Alpenhof, "Alpine dairy", "mountain cheese and potatoes", "Delivers through any snow."),
                Sup(World.Bellacosta, "Bellacosta mill", "fresh pasta and olive oil", "Pasta made this morning, oil pressed last autumn."),
                Sup(World.Rivermouth, "Rivermouth bakers", "sourdough and scones", "Bread, scone mix and very good coffee beans.")
            };
        }

        private static SupplierDef Sup(string city, string name, string delivers, string blurb) { return new SupplierDef { Id = World.City(city).Supplier, City = city, Name = name, Delivers = delivers, Blurb = blurb, NeedsRestaurant = true }; }

        internal static IngredientDef[] Ingredients()
        {
            return new[]
            {
                new IngredientDef { Id = Catch, Name = "Local catch", PluralName = "local catch", Group = "D", Has = FoodFlags.Meat },
                new IngredientDef { Id = IceSyrup, Name = "Shaved ice syrup", PluralName = "shaved ice syrup", Group = "H" },
                new IngredientDef { Id = SushiRice, Name = "Sushi rice", PluralName = "sushi rice", Group = "H" },
                new IngredientDef { Id = Salmon, Name = "Salmon", PluralName = "salmon", Group = "D", Has = FoodFlags.Meat },
                new IngredientDef { Id = Tuna, Name = "Tuna", PluralName = "tuna", Group = "D", Has = FoodFlags.Meat },
                new IngredientDef { Id = AlpCheese, Name = "Mountain cheese", PluralName = "mountain cheese", Group = "E", Has = FoodFlags.Dairy },
                new IngredientDef { Id = AlpPotatoes, Name = "Mountain potatoes", PluralName = "mountain potatoes", Group = "F" },
                new IngredientDef { Id = Orecchiette, Name = "Fresh orecchiette", PluralName = "fresh orecchiette", Group = "C", Has = FoodFlags.Gluten },
                new IngredientDef { Id = OliveOil, Name = "Olive oil", PluralName = "olive oil", Group = "H" },
                new IngredientDef { Id = Aubergines, Name = "Aubergines", PluralName = "aubergines", Group = "F" },
                new IngredientDef { Id = GranitaMix, Name = "Granita", PluralName = "granita", Group = "G" },
                new IngredientDef { Id = Sourdough, Name = "Sourdough", PluralName = "sourdough", Group = "C", Has = FoodFlags.Gluten },
                new IngredientDef { Id = SconeMix, Name = "Scone mix", PluralName = "scone mix", Group = "H", Has = FoodFlags.Gluten | FoodFlags.Dairy }
            };
        }

        private static ProductDef Pack(string city, string item, string name, int portions, double price)
        {
            CityDef c = World.City(city);
            string supplier = city == World.PortSol ? "Port Sol fish quay" : city == World.Kirabashi ? "Kirabashi fish hall" : city == World.Alpenhof ? "Alpine dairy" : city == World.Bellacosta ? "Bellacosta mill" : "Rivermouth bakers";
            return new ProductDef { Id = c.Supplier + "_" + item, ItemId = item, Name = name, Short = name.ToLowerInvariant(), Supplier = supplier, SupplierId = c.Supplier, Portions = portions, PackPrice = price, Quality = 5, RestaurantOnly = true };
        }

        internal static ProductDef[] Products()
        {
            return new[]
            {
                Pack(World.PortSol, Catch, "Local catch", 20, 30), Pack(World.PortSol, IceSyrup, "Shaved ice syrup", 40, 18),
                Pack(World.Kirabashi, SushiRice, "Sushi rice", 40, 12), Pack(World.Kirabashi, Salmon, "Salmon", 20, 44), Pack(World.Kirabashi, Tuna, "Tuna", 20, 48),
                Pack(World.Alpenhof, AlpCheese, "Mountain cheese", 20, 44), Pack(World.Alpenhof, AlpPotatoes, "Mountain potatoes", 30, 18), Pack(World.Alpenhof, AlpineChocolate, "Drinking chocolate", 30, 18),
                Pack(World.Bellacosta, Orecchiette, "Fresh orecchiette", 25, 20), Pack(World.Bellacosta, OliveOil, "Olive oil", 50, 10), Pack(World.Bellacosta, Aubergines, "Aubergines", 20, 12), Pack(World.Bellacosta, GranitaMix, "Granita", 40, 22),
                Pack(World.Rivermouth, Sourdough, "Sourdough", 25, 10), Pack(World.Rivermouth, SconeMix, "Scone mix", 30, 15), Pack(World.Rivermouth, FlatWhite, "Flat white beans", 30, 18)
            };
        }
    }
}
