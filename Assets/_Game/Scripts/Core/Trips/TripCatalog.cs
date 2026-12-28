using System;

namespace Cafe.Core
{
    /// <summary>One city you can send somebody to (step 11.3).</summary>
    public sealed class TripDef
    {
        public string City;
        public int Days, Price;
        public string[] Dishes;   // the two rare recipes
    }

    /// <summary>One answer on a postcard. Money is paid by you; morale and Cooking hours go to the traveller.</summary>
    public sealed class TripAnswer
    {
        public string Label, Detail;
        public int Cost, Hours, Morale, TeamMorale;
    }

    /// <summary>A postcard with two answers. The second is the free one, taken when nobody answers by closing.</summary>
    public sealed class TripCard
    {
        public string Id, Text;
        public TripAnswer First, Second;
    }

    /// <summary>
    /// Step 11.3 (spec docs/specs/11.3-food-trips.md): the five trips, the ten rare dishes they bring home and the six postcards.
    /// The dishes use ingredients that already exist, have no recipe price and are yours once found.
    /// </summary>
    public static class TripCatalog
    {
        public const string Recipe = "recipe", Spice = "spice";

        public static readonly TripDef[] Trips =
        {
            new TripDef { City = World.PortSol, Days = 3, Price = 400, Dishes = new[] { "coconut_shrimp", "jerk_chicken" } },
            new TripDef { City = World.Kirabashi, Days = 4, Price = 700, Dishes = new[] { "omurice", "chicken_nanban" } },
            new TripDef { City = World.Alpenhof, Days = 3, Price = 500, Dishes = new[] { "schnitzel", "spaetzle" } },
            new TripDef { City = World.Bellacosta, Days = 4, Price = 600, Dishes = new[] { "gnocchi", "cacciatore" } },
            new TripDef { City = World.Rivermouth, Days = 3, Price = 450, Dishes = new[] { "fishcakes", "shepherds_pie" } }
        };

        public static TripDef Trip(string city)
        {
            for (int i = 0; i < Trips.Length; i++) if (Trips[i].City == city) return Trips[i];
            return null;
        }

        private static MenuItemDef Dish(string city, string id, string name, string cuisine, double price, string machine, double cook, params string[] uses)
        {
            return new MenuItemDef
            {
                Id = id, Name = name, FoundIn = city, Cuisine = cuisine, Kind = "main", DefaultPrice = price, MinPrice = Math.Round(price / 3.0 * 2.0) / 2.0, MaxPrice = Math.Round(price * 2.5 * 2.0) / 2.0,
                RushLabel = name.ToLowerInvariant(), RestaurantOnly = true, Machine = machine, CityCook = cook, Uses = uses
            };
        }

        internal static MenuItemDef[] Items()
        {
            const string grill = FurnitureDef.MachineGrill, fryer = FurnitureDef.MachineFryer, oven = FurnitureDef.MachineOven, pasta = FurnitureDef.MachinePasta;
            return new[]
            {
                Dish(World.PortSol, "coconut_shrimp", "Coconut shrimp", Catalog.Local, 14, fryer, 1.1, Catalog.Shrimp, Catalog.CoconutMilk, Catalog.Panko),
                Dish(World.PortSol, "jerk_chicken", "Jerk chicken", Catalog.Local, 11.5, grill, 1.4, Catalog.Chicken, Catalog.CurrySpices, Catalog.JasmineRice),
                Dish(World.Kirabashi, "omurice", "Omurice", Catalog.Japanese, 11.5, grill, 1.1, Catalog.Eggs, Catalog.JasmineRice, Catalog.Chicken),
                Dish(World.Kirabashi, "chicken_nanban", "Chicken nanban", Catalog.Japanese, 11.5, fryer, 1.2, Catalog.Chicken, Catalog.Eggs, Catalog.JasmineRice),
                Dish(World.Alpenhof, "schnitzel", "Schnitzel", Catalog.Local, 12, fryer, 1.3, Catalog.Chicken, Catalog.Panko, Catalog.MashPotatoes),
                Dish(World.Alpenhof, "spaetzle", "Cheese sp\u00e4tzle", Catalog.Local, 12, pasta, 1.1, Catalog.Eggs, Catalog.Mozzarella, Catalog.Cream),
                Dish(World.Bellacosta, "gnocchi", "Gnocchi", Catalog.Italian, 13, pasta, 1.2, Catalog.MashPotatoes, Catalog.TomatoSauce, Catalog.Mozzarella),
                Dish(World.Bellacosta, "cacciatore", "Chicken cacciatore", Catalog.Italian, 14, oven, 1.8, Catalog.Chicken, Catalog.TomatoSauce, Catalog.Vegetables),
                Dish(World.Rivermouth, "fishcakes", "Fishcakes", Catalog.Pub, 12, fryer, 1.1, Catalog.WhiteFish, Catalog.MashPotatoes, Catalog.Panko),
                Dish(World.Rivermouth, "shepherds_pie", "Shepherd's pie", Catalog.Pub, 14, oven, 1.8, Catalog.Lamb, Catalog.MashPotatoes, Catalog.Vegetables)
            };
        }

        private static TripAnswer A(string label, string detail, int cost = 0, int hours = 0, int morale = 0, int team = 0)
        {
            return new TripAnswer { Label = label, Detail = detail, Cost = cost, Hours = hours, Morale = morale, TeamMorale = team };
        }

        private static TripCard C(string id, string text, TripAnswer first, TripAnswer second) { return new TripCard { Id = id, Text = text, First = first, Second = second }; }

        /// <summary>In a fixed order: the dice use the position.</summary>
        public static readonly TripCard[] Cards =
        {
            C("market", "\"The market opens at five. Shall I go?\"",
                A("Go early", "+6 hours of Cooking experience, morale -5", hours: 6, morale: -5), A("Sleep in", "Morale +5", morale: 5)),
            C("lesson", "\"They'll let me cook with them for $60.\"",
                A("Pay", "-$60, +8 hours of Cooking experience", cost: 60, hours: 8), A("Just watch", "Nothing happens")),
            C("notebook", "\"An old cook will sell me her notebook for $40.\"",
                A("Buy it", "-$40, +5 hours of Cooking experience", cost: 40, hours: 5), A("Say no thanks", "Nothing happens")),
            C("dinner", "\"Dinner by the water costs $30. Shall I treat myself?\"",
                A("Go on", "-$30, morale +12", cost: 30, morale: 12), A("Eat at a stall", "Morale +3", morale: 3)),
            C("rush", "\"The kitchen here is short tonight. Should I help out?\"",
                A("Roll up your sleeves", "+8 hours of Cooking experience, morale -8", hours: 8, morale: -8), A("Enjoy the evening", "Morale +5", morale: 5)),
            C("bakery", "\"I found the best little bakery. A box for the team?\"",
                A("Yes please", "-$25, the whole team morale +4", cost: 25, team: 4), A("Just enjoy it yourself", "Morale +3", morale: 3))
        };

        public static TripCard Card(string id)
        {
            for (int i = 0; i < Cards.Length; i++) if (Cards[i].Id == id) return Cards[i];
            return null;
        }
    }
}
