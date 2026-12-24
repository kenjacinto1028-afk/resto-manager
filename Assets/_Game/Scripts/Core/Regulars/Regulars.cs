using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>What a regular cares about most (RULES §12). It changes how their visit is rated.</summary>
    public enum Cares { Chat, FastService, LowPrices, GoodIngredients }

    /// <summary>The fixed facts about one named local (RULES §12): the corner five, or one of a rented street's five (step 4.5b).</summary>
    public sealed class RegularDef
    {
        public string Id;               // saved in files, never change
        public string Name;
        public string Blurb;
        public int ArriveMinute;        // about when they come, in minutes since midnight
        public bool UsualDog, UsualFries, UsualSoda;
        public Cares Cares;
        public int FavSeat;             // 0 = front-left, 1 = front-right, -1 = takes it to go, -2 = sits at any table (step 4.5b)
        public double Look;             // 0..1 colour pick, fixed so you can tell them apart
        public string[] Hello;          // things they say in line
        public string Wish;             // their idea in the "Regular has an idea" moment (RULES §15)

        // step 4.5b: the street regulars (all null / false for the corner five)
        public string Street;           // the rented street they belong to
        public bool WeekendsOnly;       // only comes on days 6 and 7 of each week
        public string[] Dishes;         // item ids: their usual is the first one you can sell
        public string[] Drinks;         // item ids: plus the first drink you can pour
        public string[] Story;          // 3 lines, unlocked at Balance.Regulars.StreetStoryHearts

        public const int ToGo = -1, AnySeat = -2;
    }

    /// <summary>The regulars: the corner five first (never reorder them: their dice come from the index), then five per rented street. Edit the numbers here to change who they are.</summary>
    public static class RegularCatalog
    {
        public static readonly RegularDef[] All = PlaceData.After(new[]
        {
            new RegularDef { Id = "okafor", Name = "Mrs. Okafor", Blurb = "Retired teacher, walks her terrier every morning", ArriveMinute = 10 * 60 + 24, UsualDog = true, Cares = Cares.Chat, FavSeat = 0, Look = 0.10, Hello = new[] { "Morning, dear!", "Lovely day for it.", "My usual, please." }, Wish = "a little breakfast menu" },
            new RegularDef { Id = "dev", Name = "Dev", Blurb = "Office worker on a tight lunch break", ArriveMinute = 12 * 60 + 42, UsualDog = true, UsualFries = true, UsualSoda = true, Cares = Cares.FastService, FavSeat = -1, Look = 0.35, Hello = new[] { "Quick one today!", "Back again!", "Twenty minutes, go!" }, Wish = "a loyalty card" },
            new RegularDef { Id = "pip", Name = "Pip", Blurb = "Art student, always counting coins", ArriveMinute = 15 * 60 + 36, UsualFries = true, UsualSoda = true, Cares = Cares.LowPrices, FavSeat = 1, Look = 0.60, Hello = new[] { "Hiii!", "Payday is far away...", "Still cheap, right?" }, Wish = "a student discount" },
            new RegularDef { Id = "sal", Name = "Old Sal", Blurb = "Ran the diner on this street for 30 years", ArriveMinute = 18 * 60 + 12, UsualDog = true, UsualSoda = true, Cares = Cares.GoodIngredients, FavSeat = 0, Look = 0.80, Hello = new[] { "Let's see if it's still good.", "Evening, kid.", "Smells right tonight." }, Wish = "the butcher's sausages every day" },
            new RegularDef { Id = "nina", Name = "Nina", Blurb = "Night-shift nurse, grabs dinner on her way in", ArriveMinute = 21 * 60 + 36, UsualDog = true, UsualSoda = true, Cares = Cares.FastService, FavSeat = 1, Look = 0.95, Hello = new[] { "Shift starts soon!", "You're a lifesaver.", "Still open, thank goodness." }, Wish = "staying open until midnight" },

            // step 4.5b (docs/specs/4.5b-street-regulars.md): five more on each rented street
            // Office block
            new RegularDef { Id = "priya", Name = "Priya Raman", Blurb = "Junior lawyer, eats at her desk", Street = "office", ArriveMinute = 12 * 60 + 10, Cares = Cares.FastService, FavSeat = RegularDef.ToGo, Look = 0.02,
                Dishes = new[] { Catalog.ChowMein, Catalog.Burger, Catalog.Burrito }, Drinks = new[] { Catalog.IcedCoffee, Catalog.Soda },
                Hello = new[] { "Ten minutes, I swear.", "Court at two!", "The usual, please!" }, Wish = "ordering ahead on my phone",
                Story = new[] { "Priya is three months into her first job, on the 9th floor of the tower.", "She's been given her first big case and hasn't slept much.", "She won it. She says your lunches got her through." } },
            new RegularDef { Id = "gus", Name = "Gus Hartley", Blurb = "Security guard at the tower, on his break", Street = "office", ArriveMinute = 9 * 60 + 30, Cares = Cares.Chat, FavSeat = RegularDef.AnySeat, Look = 0.22,
                Dishes = new[] { Catalog.HotDog, Catalog.Burger }, Drinks = new[] { Catalog.Coffee, Catalog.Cocoa },
                Hello = new[] { "Quiet one up there today.", "Morning, boss.", "Saw a hawk on the roof!" }, Wish = "a breakfast roll",
                Story = new[] { "Gus has guarded the tower's front door for 22 years.", "He knows everyone's name in the building, even the CEO's dog.", "He's retiring next spring, and wants his farewell lunch here." } },
            new RegularDef { Id = "mei", Name = "Mei Chen", Blurb = "Accountant who rates every lunch in a notebook", Street = "office", ArriveMinute = 12 * 60 + 45, Cares = Cares.GoodIngredients, FavSeat = RegularDef.AnySeat, Look = 0.42,
                Dishes = new[] { Catalog.DimSum, Catalog.Dumplings, Catalog.MapoTofu, Catalog.ChowMein }, Drinks = new[] { Catalog.JasmineTea, Catalog.Coffee },
                Hello = new[] { "Let's see the score today.", "Notebook's ready.", "Hello again." }, Wish = "a dish of the day",
                Story = new[] { "Mei has scored every lunch on this block since she started. You're on page 41.", "She shows you the page: you're her second highest score.", "You're now first. She underlined it twice." } },
            new RegularDef { Id = "tom", Name = "Tom Brennan", Blurb = "Start-up founder, always on the phone", Street = "office", ArriveMinute = 13 * 60 + 20, Cares = Cares.FastService, FavSeat = RegularDef.ToGo, Look = 0.62,
                Dishes = new[] { Catalog.Burrito, Catalog.Burger, Catalog.PepperoniPizza }, Drinks = new[] { Catalog.IcedCoffee, Catalog.Coffee },
                Hello = new[] { "Sorry, on a call!", "Quick, quick!", "You're a legend." }, Wish = "a loyalty app",
                Story = new[] { "Tom's start-up makes an app for... he's still working that out.", "They just got their first investor.", "He brought the investor here. It went well." } },
            new RegularDef { Id = "ruth", Name = "Ruth Adeyemi", Blurb = "Cleans the offices, finishes at six", Street = "office", ArriveMinute = 18 * 60 + 15, Cares = Cares.LowPrices, FavSeat = RegularDef.AnySeat, Look = 0.82,
                Dishes = new[] { Catalog.FriedRice, Catalog.HotDog, Catalog.Fries }, Drinks = new[] { Catalog.Soda, Catalog.JasmineTea },
                Hello = new[] { "Long day!", "Evening, love.", "Feet are killing me." }, Wish = "an evening discount",
                Story = new[] { "Ruth cleans six floors of the tower every night before her bus home.", "She's saving up to visit her sister in Lagos.", "She's booked the flight. She'll send you a postcard." } },
            // Lower-rent block
            new RegularDef { Id = "marisol", Name = "Marisol Vega", Blurb = "Runs the laundromat next door", Street = "lowrent", ArriveMinute = 11 * 60 + 30, Cares = Cares.Chat, FavSeat = RegularDef.AnySeat, Look = 0.07,
                Dishes = new[] { Catalog.Tacos, Catalog.Enchiladas, Catalog.Quesadilla }, Drinks = new[] { Catalog.Horchata, Catalog.Soda },
                Hello = new[] { "The dryers are on, I've got 40 minutes!", "Hola, neighbour!", "Smells good in here." }, Wish = "a lunch deal",
                Story = new[] { "Marisol took over the laundromat from her mother.", "She's painting it bright yellow this summer.", "She puts your menu up on her notice board." } },
            new RegularDef { Id = "jun", Name = "Jun Dela Cruz", Blurb = "Bus driver on the evening route", Street = "lowrent", ArriveMinute = 19 * 60 + 30, Cares = Cares.FastService, FavSeat = RegularDef.ToGo, Look = 0.27,
                Dishes = new[] { Catalog.Tapsilog, Catalog.Adobo, Catalog.Burger }, Drinks = new[] { Catalog.Calamansi, Catalog.Coffee },
                Hello = new[] { "Bus leaves in ten!", "Salamat!", "Same again, boss." }, Wish = "staying open later",
                Story = new[] { "Jun drives the 42 bus and knows every stop by heart.", "His daughter just started university.", "She's top of her class. Jun can't stop smiling." } },
            new RegularDef { Id = "kofi", Name = "Kofi Mensah", Blurb = "Student nurse sharing a flat with four others", Street = "lowrent", ArriveMinute = 17 * 60 + 40, Cares = Cares.LowPrices, FavSeat = RegularDef.AnySeat, Look = 0.47,
                Dishes = new[] { Catalog.Pancit, Catalog.Tacos, Catalog.HotDog }, Drinks = new[] { Catalog.Soda },
                Hello = new[] { "Exam week...", "Hi hi!", "Cheapest thing that's still good?" }, Wish = "a student meal deal",
                Story = new[] { "Kofi studies nursing and works weekends at the hospital.", "He passed his practical, the hard one.", "He's a qualified nurse now. First proper pay day: he orders two." } },
            new RegularDef { Id = "lupe", Name = "Doña Lupe", Blurb = "Has lived on this block for fifty years", Street = "lowrent", ArriveMinute = 15 * 60 + 0, Cares = Cares.GoodIngredients, FavSeat = RegularDef.AnySeat, Look = 0.67,
                Dishes = new[] { Catalog.Tamales, Catalog.Enchiladas, Catalog.Adobo }, Drinks = new[] { Catalog.Horchata, Catalog.Cocoa },
                Hello = new[] { "Let me see what you've made.", "Ay, mijo.", "My mother made these better. But not bad." }, Wish = "real corn tortillas",
                Story = new[] { "Lupe has seen four restaurants open and close in this spot.", "She tells you which ones she liked, and why.", "She says yours is the first one she'd bet on." } },
            new RegularDef { Id = "ray", Name = "Ray Kowalski", Blurb = "Mechanic from the garage on the corner", Street = "lowrent", ArriveMinute = 12 * 60 + 30, Cares = Cares.LowPrices, FavSeat = RegularDef.AnySeat, Look = 0.87,
                Dishes = new[] { Catalog.Burger, Catalog.Burrito, Catalog.LechonKawali }, Drinks = new[] { Catalog.Soda, Catalog.Lemonade },
                Hello = new[] { "Grease on my hands, sorry!", "Big one, please.", "Engine trouble all morning." }, Wish = "a bigger burger",
                Story = new[] { "Ray fixes half the cars on the block, often for free.", "He's teaching his nephew the trade.", "He fixed your delivery van's squeak without asking." } },
            // Nightlife street
            new RegularDef { Id = "kiko", Name = "DJ Kiko", Blurb = "Plays the club across the road until late", Street = "nightlife", ArriveMinute = 23 * 60 + 10, Cares = Cares.Chat, FavSeat = RegularDef.ToGo, Look = 0.12,
                Dishes = new[] { Catalog.Nachos, Catalog.Sisig, Catalog.Burger }, Drinks = new[] { Catalog.IcedCoffee, Catalog.Soda },
                Hello = new[] { "Set break!", "Turn it up in here!", "Fuel, please." }, Wish = "a late-night menu",
                Story = new[] { "Kiko has played the club across the road every weekend for six years.", "He's making his own record.", "He named a track after your place." } },
            new RegularDef { Id = "bea", Name = "Bea Santos", Blurb = "Bartender grabbing dinner before her shift", Street = "nightlife", ArriveMinute = 19 * 60 + 10, Cares = Cares.FastService, FavSeat = RegularDef.AnySeat, Look = 0.32,
                Dishes = new[] { Catalog.Sisig, Catalog.Tacos, Catalog.Burrito }, Drinks = new[] { Catalog.Calamansi, Catalog.Soda },
                Hello = new[] { "Shift in twenty.", "Hey, you!", "Make it quick and spicy." }, Wish = "a staff discount for the bars",
                Story = new[] { "Bea runs the bar at the Blue Door and mixes the best drinks on the street.", "She's saving to open her own little bar.", "She's signed the lease. You're invited to opening night." } },
            new RegularDef { Id = "frank", Name = "Frank Moretti", Blurb = "Retired jazz pianist, a night owl", Street = "nightlife", ArriveMinute = 21 * 60 + 30, Cares = Cares.GoodIngredients, FavSeat = RegularDef.AnySeat, Look = 0.52,
                Dishes = new[] { Catalog.Carbonara, Catalog.Margherita, Catalog.Minestrone }, Drinks = new[] { Catalog.Coffee, Catalog.Lemonade },
                Hello = new[] { "Evening, maestro.", "Something good tonight?", "Ah, the night is young." }, Wish = "live music on Fridays",
                Story = new[] { "Frank played piano in clubs on this street for forty years.", "He still plays every Thursday, for free.", "He wrote a little song about your kitchen. It's mostly about the carbonara." } },
            new RegularDef { Id = "zoe", Name = "Zoe Park", Blurb = "Comedy-club regular, reviews everything out loud", Street = "nightlife", ArriveMinute = 22 * 60 + 20, Cares = Cares.Chat, FavSeat = RegularDef.AnySeat, Look = 0.72,
                Dishes = new[] { Catalog.Nachos, Catalog.Quesadilla, Catalog.Fries }, Drinks = new[] { Catalog.Horchata, Catalog.Soda },
                Hello = new[] { "Okay, new material: your menu.", "Five stars, no notes. Kidding.", "What's funny today?" }, Wish = "a joke on every receipt",
                Story = new[] { "Zoe tells jokes at the comedy club on open-mic nights.", "She got her first paid spot.", "She did a whole bit about your place. It killed." } },
            new RegularDef { Id = "lenny", Name = "Lenny Fox", Blurb = "Taxi driver who knows every shortcut", Street = "nightlife", ArriveMinute = 22 * 60 + 50, Cares = Cares.FastService, FavSeat = RegularDef.ToGo, Look = 0.92,
                Dishes = new[] { Catalog.HotDog, Catalog.Burrito, Catalog.Tacos }, Drinks = new[] { Catalog.Coffee },
                Hello = new[] { "Meter's running!", "Quick one, mate.", "Traffic's mad tonight." }, Wish = "a drive-up window",
                Story = new[] { "Lenny has driven a taxi in this city for 30 years.", "He knows a shortcut to anywhere. He tells you three.", "He sends his passengers your way. 'Best late food in town,' he says." } },
            // Park side
            new RegularDef { Id = "ines", Name = "Inès Laurent", Blurb = "Painter who sets up her easel by the pond", Street = "park", ArriveMinute = 10 * 60 + 30, Cares = Cares.Chat, FavSeat = RegularDef.AnySeat, Look = 0.17,
                Dishes = new[] { Catalog.Bruschetta, Catalog.PannaCotta, Catalog.Margherita }, Drinks = new[] { Catalog.Coffee, Catalog.Lemonade },
                Hello = new[] { "The light is perfect today.", "Bonjour!", "May I paint your window?" }, Wish = "a little terrace",
                Story = new[] { "Inès paints the park in every season.", "She's painting your place next.", "She gives you the painting. You hang it by the door." } },
            new RegularDef { Id = "walter", Name = "Walter and Biscuit", Blurb = "Retired postman and his beagle", Street = "park", ArriveMinute = 9 * 60 + 40, Cares = Cares.Chat, FavSeat = RegularDef.AnySeat, Look = 0.37,
                Dishes = new[] { Catalog.HotDog, Catalog.GarlicBread }, Drinks = new[] { Catalog.Cocoa, Catalog.Coffee },
                Hello = new[] { "Biscuit says hello.", "Morning! Woof, he says.", "Just the usual for us both." }, Wish = "dog biscuits by the till",
                Story = new[] { "Walter delivered post to every house round the park for 35 years.", "Biscuit is 12 and still the fastest beagle in the park.", "Walter tells you he walks this way now just for you. And Biscuit." } },
            new RegularDef { Id = "jade", Name = "Jade Morgan", Blurb = "Runs the Saturday park run (weekends only)", Street = "park", WeekendsOnly = true, ArriveMinute = 11 * 60 + 0, Cares = Cares.FastService, FavSeat = RegularDef.ToGo, Look = 0.57,
                Dishes = new[] { Catalog.Minestrone, Catalog.Quesadilla }, Drinks = new[] { Catalog.Lemonade, Catalog.IcedCoffee },
                Hello = new[] { "PB today!", "Water first, then food!", "Run with us next week?" }, Wish = "something healthy",
                Story = new[] { "Jade started the Saturday park run with four friends. Now it's two hundred.", "She's training for her first marathon.", "She finished it. She brings her medal to show you." } },
            new RegularDef { Id = "novak", Name = "The Novak family", Blurb = "Two parents and three kids (weekends only)", Street = "park", WeekendsOnly = true, ArriveMinute = 13 * 60 + 0, Cares = Cares.LowPrices, FavSeat = RegularDef.AnySeat, Look = 0.77,
                Dishes = new[] { Catalog.Margherita, Catalog.PepperoniPizza, Catalog.Spaghetti }, Drinks = new[] { Catalog.Lemonade, Catalog.Soda },
                Hello = new[] { "Table for five!", "The kids chose here again.", "Pizza, pizza, pizza!" }, Wish = "a kids' menu",
                Story = new[] { "The Novaks come every Sunday after the playground.", "The youngest just lost her first tooth. On a pizza crust.", "The kids drew you a picture. It's you, very tall, holding a pizza." } },
            new RegularDef { Id = "ana", Name = "Ana Ruiz", Blurb = "Botanist at the glasshouse", Street = "park", ArriveMinute = 15 * 60 + 30, Cares = Cares.GoodIngredients, FavSeat = RegularDef.AnySeat, Look = 0.97,
                Dishes = new[] { Catalog.Carbonara, Catalog.Spaghetti, Catalog.Tiramisu }, Drinks = new[] { Catalog.Coffee },
                Hello = new[] { "Something fresh?", "The orchids bloomed!", "Good afternoon." }, Wish = "herbs from the glasshouse",
                Story = new[] { "Ana looks after rare plants at the park's glasshouse.", "She brings you a cutting of basil.", "Your basil plant is thriving. She's proud of you both." } },
            // step 4.6 (docs/specs/4.6-changing-neighbourhoods.md): Station square, then Theatre row
            new RegularDef { Id = "hana", Name = "Hana Kim", Blurb = "Catches the 08:12 every morning", Street = "station", ArriveMinute = 7 * 60 + 50, Cares = Cares.FastService, FavSeat = RegularDef.ToGo, Look = 0.08,
                Dishes = new[] { Catalog.KimchiFriedRice, Catalog.HotDog }, Drinks = new[] { Catalog.Coffee, Catalog.IcedCoffee },
                Hello = new[] { "Six minutes to my train!", "Morning! Go, go, go.", "You saved my day." }, Wish = "a breakfast to go",
                Story = new[] { "Hana takes the 08:12 to a job she isn't sure about.", "She drew a comic on the train. You're in it.", "A publisher said yes. She still takes the 08:12, but smiling." } },
            new RegularDef { Id = "bert", Name = "Bert Lawson", Blurb = "Station master with a silver whistle", Street = "station", ArriveMinute = 10 * 60 + 15, Cares = Cares.Chat, FavSeat = RegularDef.AnySeat, Look = 0.28,
                Dishes = new[] { Catalog.Burger, Catalog.HotDog }, Drinks = new[] { Catalog.Coffee, Catalog.Cocoa },
                Hello = new[] { "All trains on time!", "Mind the gap, friend.", "Tea break, five minutes." }, Wish = "a station clock on the wall",
                Story = new[] { "Bert has waved off trains here for 31 years.", "He lets you blow the whistle. Once.", "On his birthday the drivers all toot as they pass your window." } },
            new RegularDef { Id = "amara", Name = "Amara Diallo", Blurb = "Sells flowers by the ticket hall", Street = "station", ArriveMinute = 13 * 60 + 30, Cares = Cares.GoodIngredients, FavSeat = RegularDef.AnySeat, Look = 0.48,
                Dishes = new[] { Catalog.Minestrone, Catalog.Pancit, Catalog.Burger }, Drinks = new[] { Catalog.Lemonade, Catalog.JasmineTea },
                Hello = new[] { "Fresh ones today.", "Smell this rose!", "Busy morning." }, Wish = "flowers on the tables",
                Story = new[] { "Amara started with one bucket of tulips.", "She now does the flowers for the big hotel.", "She leaves a small bunch by your till every Monday." } },
            new RegularDef { Id = "felix", Name = "Felix Braun", Blurb = "Courier who eats standing up", Street = "station", ArriveMinute = 12 * 60 + 0, Cares = Cares.LowPrices, FavSeat = RegularDef.ToGo, Look = 0.68,
                Dishes = new[] { Catalog.Burrito, Catalog.HotDog, Catalog.Fries }, Drinks = new[] { Catalog.Soda },
                Hello = new[] { "Can't stop, sorry!", "What's cheap and hot?", "Forty parcels to go." }, Wish = "a wrap I can eat on the bike",
                Story = new[] { "Felix knows every stairwell in the city.", "He's saving for a bike that doesn't squeak.", "New bike! He rides one lap of the square to show you." } },
            new RegularDef { Id = "rosa_m", Name = "Rosa Marino", Blurb = "Violin teacher on her way home", Street = "station", ArriveMinute = 18 * 60 + 20, Cares = Cares.Chat, FavSeat = RegularDef.AnySeat, Look = 0.88,
                Dishes = new[] { Catalog.Spaghetti, Catalog.Tacos, Catalog.Burger }, Drinks = new[] { Catalog.Lemonade, Catalog.Coffee },
                Hello = new[] { "My ears are ringing.", "Good evening!", "Somebody practised today." }, Wish = "quiet music at dinner",
                Story = new[] { "Rosa teaches violin to eleven children. Two of them practise.", "Her smallest pupil got into the city orchestra.", "The orchestra plays in the station hall. She keeps you a seat." } },
            new RegularDef { Id = "edith", Name = "Edith Vale", Blurb = "Wardrobe mistress, pins in her sleeve", Street = "theatre", ArriveMinute = 16 * 60 + 40, Cares = Cares.Chat, FavSeat = RegularDef.AnySeat, Look = 0.13,
                Dishes = new[] { Catalog.GarlicBread, Catalog.Dumplings, Catalog.Fries }, Drinks = new[] { Catalog.Coffee, Catalog.JasmineTea },
                Hello = new[] { "Mind the pins, dear.", "Forty costumes to press.", "Sit with me a minute." }, Wish = "an early supper before the show",
                Story = new[] { "Edith has sewn costumes on this street since she was nineteen.", "She mends your apron without being asked.", "Your name is stitched inside the king's cloak. For luck." } },
            new RegularDef { Id = "marcus", Name = "Marcus Bell", Blurb = "Actor who eats before every show", Street = "theatre", ArriveMinute = 17 * 60 + 30, Cares = Cares.GoodIngredients, FavSeat = RegularDef.AnySeat, Look = 0.33,
                Dishes = new[] { Catalog.Bulgogi, Catalog.Carbonara, Catalog.Burger }, Drinks = new[] { Catalog.BarleyTea, Catalog.Lemonade },
                Hello = new[] { "To eat, or not to eat!", "Curtain's at eight.", "My finest audience." }, Wish = "a dish named after me",
                Story = new[] { "Marcus has played the butler in nine different plays.", "He's up for the lead at last.", "Opening night. He thanks you in his bow." } },
            new RegularDef { Id = "lila", Name = "Lila Novak-Reyes", Blurb = "Stagehand with ten minutes to spare", Street = "theatre", ArriveMinute = 18 * 60 + 50, Cares = Cares.FastService, FavSeat = RegularDef.ToGo, Look = 0.53,
                Dishes = new[] { Catalog.Burrito, Catalog.HotDog, Catalog.Fries }, Drinks = new[] { Catalog.IcedCoffee, Catalog.Soda },
                Hello = new[] { "Ten minutes, tops!", "I smell of paint, sorry.", "Don't let me miss my cue." }, Wish = "sandwiches for the crew",
                Story = new[] { "Lila moves whole castles in the dark.", "She designed her first set. It's a little restaurant.", "It looks a lot like yours. The critics loved it." } },
            new RegularDef { Id = "hugo", Name = "Hugo Grant", Blurb = "Sees every play twice", Street = "theatre", ArriveMinute = 19 * 60 + 10, Cares = Cares.GoodIngredients, FavSeat = RegularDef.AnySeat, Look = 0.73,
                Dishes = new[] { Catalog.Carbonara, Catalog.MapoTofu, Catalog.Margherita }, Drinks = new[] { Catalog.Coffee, Catalog.Soda },
                Hello = new[] { "Row F, seat 12, as always.", "Tonight's a good one.", "I'll tell you the ending." }, Wish = "a dessert for the interval",
                Story = new[] { "Hugo has kept every ticket since 1974.", "He used to come with his wife. He still books two seats.", "Tonight he asks if you'd like the second seat." } },
            new RegularDef { Id = "penny", Name = "Penny Achebe", Blurb = "Usher who saves for drama school", Street = "theatre", ArriveMinute = 22 * 60 + 10, Cares = Cares.LowPrices, FavSeat = RegularDef.AnySeat, Look = 0.93,
                Dishes = new[] { Catalog.Margherita, Catalog.FriedRice, Catalog.Fries }, Drinks = new[] { Catalog.Soda },
                Hello = new[] { "House was full tonight!", "My feet!", "What's left that's cheap?" }, Wish = "a late student price",
                Story = new[] { "Penny knows every line of every show, from the back row.", "She has an audition on Friday. She practises on you.", "She got in. She starts in autumn, and still drops by." } }
        }, PlaceData.Regulars);   // step 9.1

        public static RegularDef ById(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return All[i];
            return null;
        }

        public static string CaresText(Cares c)
        {
            switch (c)
            {
                case Cares.Chat: return "A friendly chat";
                case Cares.FastService: return "Fast service";
                case Cares.LowPrices: return "Low prices";
                default: return "Good ingredients";
            }
        }

        public static string SeatText(int fav)
        {
            if (fav == RegularDef.AnySeat) return "Any free table";   // step 4.5b
            return fav < 0 ? "Takes it to go" : (fav == 0 ? "Front table, left" : "Front table, right");
        }
    }

    /// <summary>One regular's story so far (saved) plus what is planned for today (not saved, re-rolled each morning).</summary>
    public sealed class Regular
    {
        public RegularDef Def { get; internal set; }
        public int Hearts { get; internal set; }
        public bool Met { get; internal set; }
        public int Visits { get; internal set; }
        /// <summary>They already shared their idea with you (the moment comes once per regular).</summary>
        public bool Wished { get; internal set; }

        // what they saw last time (to comment on changes). Null until they have seen the stand once.
        internal RegularSeenSave Seen;

        // today
        /// <summary>Will they come today?</summary>
        public bool Plan { get; internal set; }
        /// <summary>Minute of the day they walk up.</summary>
        public int ArriveAt { get; internal set; }
        public bool Came { get; internal set; }
        /// <summary>Stars they gave today (0 = none yet).</summary>
        public int RatingToday { get; internal set; }
        /// <summary>Served where you are today (step 8.1).</summary>
        public bool ServedToday { get; internal set; }
        /// <summary>Short status for the Regulars window, e.g. "Came, 4 stars" or "Found you closed". Empty = nothing yet.</summary>
        public string Note { get; internal set; }

        public string Name { get { return Def.Name; } }
    }

    /// <summary>All the regulars, their hearts, and the lifetime counters that achievements read.</summary>
    public sealed class RegularBook
    {
        public readonly List<Regular> All = new List<Regular>();
        public int Greetings { get; internal set; }
        public int UsualReadyTotal { get; internal set; }

        public static RegularBook NewGame()
        {
            RegularBook b = new RegularBook();
            for (int i = 0; i < RegularCatalog.All.Length; i++) b.All.Add(new Regular { Def = RegularCatalog.All[i], Note = "" });
            return b;
        }

        public Regular Get(string id)
        {
            for (int i = 0; i < All.Count; i++) if (All[i].Def.Id == id) return All[i];
            return null;
        }

        public int MetCount { get { int n = 0; for (int i = 0; i < All.Count; i++) if (All[i].Met) n++; return n; } }

        /// <summary>Step 9.1: have you met everyone in this stretch of the table?</summary>
        public bool MetIn(int from, int count)
        {
            for (int i = from; i < from + count; i++) if (!All[i].Met) return false;
            return true;
        }

        /// <summary>Step 4.5b: how many of the corner five there are, and how many of them you have met.</summary>
        public int CornerCount { get { int n = 0; for (int i = 0; i < All.Count; i++) if (All[i].Def.Street == null) n++; return n; } }
        public int CornerMetCount { get { int n = 0; for (int i = 0; i < All.Count; i++) if (All[i].Def.Street == null && All[i].Met) n++; return n; } }

        /// <summary>Step 4.5b: friends (4+ hearts) among the people who live where you are: the corner five, plus that street's five.</summary>
        public int FriendsAt(string street)
        {
            int n = 0;
            for (int i = 0; i < All.Count; i++) if (All[i].Hearts >= Balance.Regulars.FriendHearts && (All[i].Def.Street == null || All[i].Def.Street == street)) n++;
            return n;
        }

        /// <summary>How many regulars are at 4+ hearts.</summary>
        public int Friends { get { int n = 0; for (int i = 0; i < All.Count; i++) if (All[i].Hearts >= Balance.Regulars.FriendHearts) n++; return n; } }

        public int MaxHearts { get { int m = 0; for (int i = 0; i < All.Count; i++) m = Math.Max(m, All[i].Hearts); return m; } }

        public bool AllAtLeast(int hearts) { for (int i = 0; i < All.Count; i++) if (All[i].Hearts < hearts) return false; return true; }

        /// <summary>
        /// Decide who comes today. The dice come from a private generator seeded by the game's seed and
        /// the day number, so the plan is the same after loading a save (the main generator is not used).
        /// </summary>
        public void PlanDay(uint seedState, int day, double comeMultiplier = 1.0, string street = null)
        {
            for (int i = 0; i < All.Count; i++)
            {
                Regular r = All[i];
                unchecked
                {
                    Rng rng = new Rng(seedState ^ (uint)(day * 2654435761u) ^ (uint)((i + 1) * 40503u));
                    r.Plan = rng.Chance((Balance.Regulars.ComeBase + Balance.Regulars.ComePerHeart * r.Hearts) * comeMultiplier);   // step 2.2: stamp card x1.10
                    r.ArriveAt = r.Def.ArriveMinute + (int)Math.Round(rng.Range(-Balance.Regulars.ArriveJitterMinutes, Balance.Regulars.ArriveJitterMinutes));
                    r.ArriveAt = Math.Min(r.ArriveAt, Balance.Regulars.LastArriveMinute - 1);   // step 4.5b: a late regular (DJ Kiko) still makes it before the last half hour
                }
                // step 4.5b: a street regular only comes while you work in their street (their own dice, so nothing else moves)
                if (r.Def.Street != null && (r.Def.Street != street || (r.Def.WeekendsOnly && !Demand.IsWeekend(day)))) r.Plan = false;
                r.Came = false;
                r.RatingToday = 0;
                r.ServedToday = false;
                r.Note = "";
            }
        }

        public void Save(SaveState s)
        {
            RegularsSave rs = new RegularsSave { Greetings = Greetings, UsualReady = UsualReadyTotal };
            for (int i = 0; i < All.Count; i++)
            {
                Regular r = All[i];
                rs.People.Add(new RegularSave { Id = r.Def.Id, Hearts = r.Hearts, Met = r.Met, Visits = r.Visits, Wished = r.Wished, Seen = r.Seen == null ? null : r.Seen.Copy() });
            }
            s.Regulars = rs;
        }

        public void Load(SaveState s)
        {
            if (s.Regulars == null) return;   // old save: nobody met yet
            Greetings = Math.Max(0, s.Regulars.Greetings);
            UsualReadyTotal = Math.Max(0, s.Regulars.UsualReady);
            for (int i = 0; i < s.Regulars.People.Count; i++)
            {
                RegularSave rs = s.Regulars.People[i];
                Regular r = Get(rs.Id);
                if (r == null) continue;
                r.Hearts = Math.Max(0, Math.Min(Balance.Regulars.MaxHearts, rs.Hearts));
                r.Met = rs.Met;
                r.Visits = Math.Max(0, rs.Visits);
                r.Wished = rs.Wished;
                r.Seen = rs.Seen == null ? null : rs.Seen.Copy();
            }
        }
    }

    /// <summary>The rules about how a regular's visit is rated and what they notice.</summary>
    public static class RegularRules
    {
        /// <summary>The extra rating points for what this regular cares about (RULES §12).</summary>
        public static double LikeBonus(Cares cares, double waitedSeconds, Employee server, double priceRatio, double quality)
        {
            switch (cares)
            {
                case Cares.FastService:
                    return waitedSeconds < Balance.Regulars.FastBelowSeconds ? 1.0 : (waitedSeconds > Balance.Regulars.FastAboveSeconds ? -1.0 : 0.0);
                case Cares.Chat:
                    if (server == null) return 0.0;
                    if (server.Charm >= Balance.Regulars.ChatCharm || server.Quirk == "chatty") return 1.0;
                    return server.Quirk == "blunt" ? -1.0 : 0.0;
                case Cares.LowPrices:
                    return priceRatio <= Balance.Regulars.ValueOkRatio ? Balance.Regulars.ValueOkBonus : (priceRatio > Balance.Regulars.ValueBadRatio ? -Balance.Regulars.ValueBadPenalty : 0.0);
                default:
                    return quality >= Balance.Regulars.QualityGood ? 1.0 : (quality < Balance.Regulars.QualityBad ? -1.0 : 0.0);
            }
        }

        /// <summary>Total extra rating for a regular: likes + hearts + greeted + usual ready + own seat.</summary>
        public static double Bonus(Regular r, double waited, Employee server, double priceRatio, double quality, bool greeted, bool usualReady, bool ownSeat)
        {
            double b = LikeBonus(r.Def.Cares, waited, server, priceRatio, quality);
            if (r.Hearts >= Balance.Regulars.HeartsBonusFrom) b += Balance.Regulars.HeartsBonus;
            if (greeted) b += Balance.Regulars.GreetedBonus;
            if (usualReady) b += Balance.Regulars.UsualReadyBonus;
            if (ownSeat) b += Balance.Regulars.OwnSeatBonus;
            return b;
        }

        /// <summary>What they want right now: the usual, adjusted to what is on the menu (Pip's fries become a hot dog without a fryer, RULES §12).</summary>
        public static Order Usual(RegularDef d, bool hasFryer)
        {
            Order o = new Order { Dog = d.UsualDog, Fries = d.UsualFries && hasFryer, Soda = d.UsualSoda };
            if (!o.Dog && d.UsualFries && !hasFryer) o.Dog = true;
            return o;
        }

        public static string UsualText(RegularDef d, bool hasFryer) { return Usual(d, hasFryer).Text; }

        /// <summary>What a regular sees today. Step 4.5b: for a street regular the price slot holds the average price of their own dishes.</summary>
        public static RegularSeenSave Snapshot(Simulation sim, RegularDef d = null)
        {
            PlacedItem orig = sim.State.Furniture.StandOriginal;   // step 3.1: their own table (step 3.2: still the stand's while you are at the restaurant, so moving never says "Where did my table go?")
            return new RegularSeenSave
            {
                OrigGone = orig == null,
                OrigX = orig != null ? orig.X : Balance.Build.OriginalX, OrigZ = orig != null ? orig.Z : Balance.Build.OriginalZ,
                OrigRot = orig != null ? orig.Rot : 0, OrigColor = orig != null ? orig.Color : 0,
                Sign = sim.HasSign, Table = sim.HasSecondTable, Fryer = sim.HasFryer, Burger = sim.HasBurger, Lemon = sim.HasLemonade,
                Cocoa = sim.HasCocoaPot, Espresso = sim.HasEspresso, Buns = sim.State.Stock.Qty(Catalog.Buns) > 0,
                Dog = d != null && d.Street != null ? ListPrice(sim, d) : sim.State.Prices.Get(Catalog.HotDog), Special = sim.State.Specials.On && (sim.State.Specials.Dog + sim.State.Specials.Fries) > 0
            };
        }

        private static double ListPrice(Simulation sim, RegularDef d)
        {
            double sum = 0;
            for (int i = 0; i < d.Dishes.Length; i++) sum += sim.State.Prices.Get(d.Dishes[i]);
            return d.Dishes.Length > 0 ? sum / d.Dishes.Length : 0;
        }

        /// <summary>What they say about something new at the stand, or null (RULES §12 "they comment on changes").</summary>
        public static string NoticeChange(RegularSeenSave old, RegularSeenSave now, Cares cares, bool streetRegular = false)
        {
            if (old == null) return null;
            if (now.Fryer && !old.Fryer) return "Fries now? Oh, wonderful!";
            if (now.Burger && !old.Burger) return "Burgers too? I might have to switch!";
            if (now.Lemon && !old.Lemon) return "Lemonade! Just what a sunny day needs.";
            if (now.Cocoa && !old.Cocoa) return "Hot cocoa? You'll see me on rainy days.";
            if (now.Espresso && !old.Espresso) return "Real coffee! I can stop by before work now.";
            if (!streetRegular && now.Buns && !old.Buns) return "Is that a brioche bun? Fancy!";
            if (!streetRegular && now.Sign && !old.Sign) return "Nice new sign out front!";
            if (!streetRegular && now.Table && !old.Table) return "Another table! Cozier already.";
            if (!streetRegular && now.OrigGone && !old.OrigGone) return "Where did my table go?";   // step 3.1: build mode
            if (!streetRegular && !now.OrigGone && !old.OrigGone && (Math.Abs(now.OrigX - old.OrigX) > 1e-6 || Math.Abs(now.OrigZ - old.OrigZ) > 1e-6 || now.OrigRot != old.OrigRot)) return "They moved my table!";
            if (!streetRegular && !now.OrigGone && !old.OrigGone && now.OrigColor != old.OrigColor) return "New colour on my table. Nice.";
            if (now.Dog > old.Dog + Balance.Regulars.DogChangeNotice - 1e-9) return cares == Cares.LowPrices && !streetRegular ? "Hot dogs went up?! Ouch." : "Prices went up a bit, huh.";
            if (now.Dog < old.Dog - Balance.Regulars.DogChangeNotice + 1e-9) return "Cheaper than last time!";
            if (!streetRegular && now.Special && !old.Special) return "Ooh, a specials board!";
            return null;
        }
    }

    /// <summary>Step 4.5b: what a regular's usual is right now.</summary>
    public sealed partial class Simulation
    {
        /// <summary>
        /// A street regular's usual right now: the first dish on their list you can sell (on the menu, in stock or cookable), plus the first drink
        /// you can pour. Null when none of their dishes fits (they then order like a stranger). No dice.
        /// </summary>
        public Order StreetUsual(RegularDef d)
        {
            Order o = null;
            for (int i = 0; i < d.Dishes.Length && o == null; i++)
            {
                string id = d.Dishes[i];
                if (!UsualSellable(id)) continue;
                if (id == Catalog.HotDog) o = new Order { Dog = true };
                else if (id == Catalog.Burger) o = new Order { Burger = true };
                else if (id == Catalog.Fries) o = new Order { Fries = true };
                else
                {
                    string kind = Catalog.Item(id).Kind;
                    if (kind == "side") o = new Order { Side = id };
                    else if (kind == "dessert") o = new Order { Dessert = id };
                    else o = new Order { Dish = id, DishCount = id == Catalog.Tacos ? Math.Min(Avail(id), Balance.Cuisine.TacosFew) : 1 };
                }
            }
            if (o == null) return null;
            for (int i = 0; i < d.Drinks.Length && o.Drink == null; i++)
                if (Sellable(d.Drinks[i]) && State.Stock.Qty(d.Drinks[i]) > 0) o.Drink = d.Drinks[i];
            return o;
        }

        private bool UsualSellable(string id)
        {
            if (id == Catalog.Fries && !HasFryer) return false;
            if (id == Catalog.Burger && !HasBurger) return false;
            return Sellable(id) && Avail(id) > 0;
        }

        /// <summary>The usual as the windows show it, for any regular.</summary>
        public string UsualText(RegularDef d)
        {
            if (d.Street == null) return RegularRules.UsualText(d, HasFryer && !SwitchedOff(Catalog.Fries));
            Order o = StreetUsual(d);
            if (o == null) return "Nothing on their list today";
            string t = o.Text;
            return char.ToUpperInvariant(t[0]) + t.Substring(1);
        }
    }
}
