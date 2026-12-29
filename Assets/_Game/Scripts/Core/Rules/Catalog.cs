using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>One thing on the menu (hot dog, soda...). Think of it as a row in a table.</summary>
    public sealed class MenuItemDef
    {
        public string Id;            // saved in files, never change: "hotdog", "soda", "fries", "burger", "lemonade"
        public string Name;
        public double DefaultPrice;  // also the "fair" price used by every price formula (RULES §3)
        public double MinPrice;
        public double MaxPrice;
        public bool IsDrink;
        public string RequiresUpgrade; // null = on the menu from the start
        public string RushLabel;     // for the Rush delivery list
        /// <summary>Seasonal items (step 1.2) are only sold in this season; null = all year.</summary>
        public Season? OnlyIn;
        /// <summary>Step 3.7: "american", "cafe", "italian", "mexican", or "" for neutral.</summary>
        public string Cuisine = "";
        public bool RestaurantOnly;  // only sold at a rented restaurant
        public bool TableOnly;       // menu pack 4: only a group at a table can order it (Korean BBQ; step 5.3: Chef food)
        public int MinGroup;         // step 5.3: the smallest party that may order a TableOnly dish (Korean BBQ 2, Chef 1)
        public bool Vegetarian;      // menu pack 5: no meat or fish
        public FoodFlags Has;        // step 5B.3: what is in an item sold from its own stock
        public FoodFlags Adds;       // step 5B.3: what the ingredients of a dish do not show
        public bool Spicy;           // menu pack 6: the player sets it Mild, Medium or Hot
        public bool Alcohol;         // step 4.8: from 12:00, never on a delivery, never to a regular, never a combo drink
        public string Machine;       // machine role that makes it, or null
        public string AlsoNeeds;     // step 4.7: a second machine role it cannot do without (ramen: the stock pot); cooking and walking use Machine only
        public string[] Uses;        // ingredient ids, one portion each; null = the item's own stock
        public string Kind = "main"; // "main", "side", "dessert", "drink"
        public string City;          // step 9.3: the city it comes from (null = home): yours while that city is open
        public double CityCook;      // step 9.3: cook factor of a city dish
        public string FoundIn;       // step 11.3: a rare dish, yours once a trip to this city found it (null = not rare); CityCook is its cook factor
    }

    /// <summary>Step 3.7: an ingredient of Italian or Mexican dishes. Not on the menu; its stock lives in the Inventory keyed by id.</summary>
    public sealed class IngredientDef
    {
        public string Id;
        public string Name;
        public string PluralName;
        public string Group;         // spoilage group
        public FoodFlags Has;        // step 5B.3: meat or fish, dairy, egg, gluten
    }

    /// <summary>A pack you can order overnight from a supplier (RULES §4).</summary>
    public sealed class ProductDef
    {
        public string Id;            // "bulk_hotdog", "butcher_hotdog" ...
        public string ItemId;        // which menu item this restocks
        public string Name;
        public string Supplier;      // display name of the supplier
        public string Short = "";    // short name for notices ("patties", "brioche buns"); step 2.3
        public string SupplierId;    // "bulk", "butcher", "corner", "farm", "bakery", "dairy", "roaster" (see Catalog.Suppliers)
        public int Portions;
        public double PackPrice;
        public int Quality;          // stars 1-5
        /// <summary>Seasonal stock (step 1.2) can only be ordered for a delivery in this season; null = all year.</summary>
        public Season? OnlyIn;
        /// <summary>Step 3.7: only shown and ordered while you are at a rented restaurant (for suppliers that are open earlier).</summary>
        public bool RestaurantOnly;

        public double PerPortion { get { return PackPrice / Portions; } }
    }

    /// <summary>A supplier you can order from overnight. Later ones open when a chapter is completed (step 1.1).</summary>
    public sealed class SupplierDef
    {
        public string Id;              // "bulk", "butcher", "corner", "farm", "bakery", "dairy", "roaster"
        public string Name;
        public int UnlockChapters;     // chapters that must be completed (0 = open from the start)
        public string Delivers;        // short words for the toast: "brioche buns"
        public string Blurb;
        public bool NeedsRestaurant;   // step 3.6: only delivers while you are at a rented restaurant
        public string City;            // step 9.2: delivers once this city is open (null = home)
        public string NeedsUpgrade;    // step 4.8: null, or an upgrade you must own too (the Brewery: the alcohol licence)
    }

    /// <summary>
    /// An ingredient that is not on the menu but makes food better while it is in stock (brioche buns, cheese).
    /// Its stock lives in the same Inventory as the menu items, keyed by its id.
    /// </summary>
    public sealed class ExtraDef
    {
        public string Id;              // "buns", "cheese"
        public string Name;
        public string SupplierId;      // who sells it ("bakery", "dairy")
        public string[] Boosts;        // ids of the food it improves ("hotdog", "chili_dog" ...)
        public double QualityBonus;    // added to the quality of each portion made with it (cap 5)
        public string Hint;            // sub-line in the Restock window
        public FoodFlags Has;        // step 5B.3
    }

    /// <summary>A rush delivery option (RULES §4): one of each item at a time, arrives about 40 s later.</summary>
    public sealed class RushDef
    {
        public string ItemId;
        public string Label;
        public int Portions;
        public double Price;
        public int Quality;
    }

    /// <summary>Something you can buy with cash during the day (RULES §5).</summary>
    public sealed class UpgradeDef
    {
        public string Id;            // "street_sign", "extra_table", "lemonade", "burger", "fryer"
        public string Name;
        public string Where;         // which window sells it (text for the UI)
        public string Description;
        public double Price;
        public bool IsRecipe;        // recipes live in the Recipes window (id "upgrades")
        public string NeedsSupplier; // null, or the id of a supplier that must be unlocked first
        public string NeedsUpgrade;  // null, or the id of an upgrade you must own first (step 1.2: herb fries need the fryer)
        public int NeedsSupplierLevel;   // menu pack 1: 0 = any; 1 Regular, 2 Valued, 3 Partner at NeedsSupplier
        public bool Hidden;          // step 3.1: not listed in the Shop (the id still works for old saves)
        public int UnlockChapters;   // step 4.8: 0 = none; else restaurant only, once this many chapters are done
        public bool NeedsRestaurant; // menu pack 9: its supplier serves the stand too, so the recipe says this itself
    }

    /// <summary>A spoilage group (step 2.4): how many nights food keeps in the fridge, and whether it takes cooler space.</summary>
    public sealed class SpoilGroup
    {
        public string Id;            // "A" ... "I" (step 4.8)
        public string Name;
        public int Nights;
        public int WalkInNights;     // step 3.6: nights with the walk-in cooler
        public bool Cooler;          // groups A-F use cooler space, G and H go on the shelf
    }

    /// <summary>A bank loan (RULES §21).</summary>
    public sealed class LoanDef
    {
        public string Id;            // "loan_small" ...
        public string Name;
        public double Amount;
        public int Nights;
        public double Rate;          // 0.15 = 15%
        public string Description;

        /// <summary>What is taken from cash each midnight: amount x (1 + interest) / nights.</summary>
        public double NightlyPayment { get { return Amount * (1.0 + Rate) / Nights; } }
        public double TotalPaid { get { return Amount * (1.0 + Rate); } }
    }

    /// <summary>A newspaper event for a day (RULES §11).</summary>
    public sealed class EventDef
    {
        public string Id;            // "quiet", "street_fair" ...
        public string Headline;
        public string Text;
        public double GuestMultiplier;
        public double SodaMultiplier;
        public bool HeatWave;        // lemonade x1.6
        public bool Rain;            // rain-forecast day: people prefer to sit
        public bool Snow;            // step 1.2: snow day (winter only): snow falls all day, people linger
        /// <summary>Step 1.2 holidays: the day of the year (1-56) this holiday falls on; 0 = not a holiday.</summary>
        public int HolidayDay;
        public string HolidayName;   // "Spring street fair" (holidays only)
        public double LateMultiplier = 1.0;     // holidays: extra walkers from 20:00 to midnight
        public double CocoaMultiplier = 1.0;    // holidays: hot cocoa and peppermint cocoa
        public double PumpkinMultiplier = 1.0;  // holidays: pumpkin lemonade
        public bool IsHoliday { get { return HolidayDay > 0; } }
        // step 4.5: all optional, 1.0 (or off) for every older event
        /// <summary>Step 4.5 events: the short name for "Today: ..." (null = the headline).</summary>
        public string Name;
        public string TodayTitle { get { return Name ?? Headline; } }
        public int Days = 1;                        // step 4.5: more than 1 = a multi-day spell
        public Season[] Seasons;                    // step 4.5: the seasons it can be rolled in (null = all)
        public double AfternoonMultiplier = 1.0;    // step 4.5: extra walkers 13:00-17:00
        public double OfficeLunchMultiplier = 1.0;  // step 4.5: walkers at lunch at the Office block
        public double NightlifeLateMultiplier;      // step 4.5: replaces LateMultiplier on the Nightlife street (0 = same)
        public bool PowerCut;                       // step 4.5: nothing made on the fryer can be sold
        public double CuisineBoost = 1.0;           // step 4.5: this cuisine is wanted more...
        public string CuisineBoostId;               // ...this one
        public string City;                         // step 9.2: only swapped in there (null = everywhere)
    }

    /// <summary>
    /// A neighbourhood. Different numbers = different foot traffic (RULES §6, step 3.2). Every new number defaults to 1.0, so a place
    /// that only sets the three old ones plays exactly as before.
    /// </summary>
    public sealed class PlaceDef
    {
        public string Id = Balance.City.CornerId;
        public string Name;
        public double Traffic = 1.0;     // x all walkers
        public double Lunch = 1.0;       // x the lunch bump
        public double Evening = 1.0;     // x the evening bump
        public double Late = 1.0;        // x the late bump
        public double Night;             // walkers per hour factor at night
        public double AfterBars;
        public double Commute;
        public double Weekend = 1.0;     // x walkers on days 6 and 7 of each week
        public double PriceSense = 1.0;  // x the price-factor exponent (above 1 = price sensitive)
        public double RentPerNight;
        public string Crowd = "";        // short text for the map
        public string GoodFor = "";
        /// <summary>Step 3.7: cuisines the neighbourhood likes ("italian"...).</summary>
        public string[] Fans = new string[0];
        public int MapX, MapY;           // cell on the city map grid
        /// <summary>Step 4.6: chapters that must be done before you can rent here.</summary>
        public int UnlockChapters = Balance.City.ChaptersNeeded;
        /// <summary>Step 9.2: the city it lies in.</summary>
        public string City = Balance.World.Home;
        /// <summary>Step 9.1: the price of the lot (the older streets have theirs in Balance.Lot.Price).</summary>
        public double Lot;

        /// <summary>"the Office block", but "Station square" and "Theatre row" (names that take no "the").</summary>
        public string TheName { get { return NoThe ? Name : "the " + Name; } }
        public bool NoThe;

        /// <summary>Step 4.6: a copy to put a street change on (the catalogue row is never edited).</summary>
        public PlaceDef Copy() { return (PlaceDef)MemberwiseClone(); }
        /// <summary>Step 9.1: the row this day's copy was made from.</summary>
        internal PlaceDef Of;

        public bool IsCorner { get { return Id == Balance.City.CornerId; } }
        /// <summary>Prepaid first week of the $2,000.</summary>
        public double FirstWeek { get { return RentPerNight * Balance.City.PrepaidNights; } }
        /// <summary>What is left of the $2,000 after the first week: the deposit that comes back when the lease ends.</summary>
        public double DepositAmount { get { return Math.Max(0.0, Balance.City.SignCost - FirstWeek); } }
    }

    /// <summary>A time band for "known for being open" (RULES §6).</summary>
    public sealed class BandDef
    {
        public string Id;
        public string Name;
        public double FromHour;
        public double ToHour;
    }

    /// <summary>
    /// All the data tables of the game (menu items, suppliers, upgrades, loans, events), as lists with
    /// string ids. Adding a new item later is just adding a row here: old saves keep working because
    /// everything is looked up by its string id, never by its position.
    /// </summary>
    public static class Catalog
    {
        public const string HotDog = "hotdog";
        public const string Soda = "soda";
        public const string Fries = "fries";
        public const string Burger = "burger";
        public const string Lemonade = "lemonade";

        /// <summary>Day-old specials (RULES §15). Not menu items: they only exist as leftovers.</summary>
        public const string SpecialDog = "chili_dog";
        public const string SpecialFries = "loaded_fries";

        public const string UpSign = "street_sign";
        public const string UpTable = "extra_table";
        public const string UpLemonade = "lemonade";
        public const string UpBurger = "burger";
        public const string UpFryer = "fryer";
        public const string UpCocoaPot = "cocoa_pot";
        public const string UpBin = "bin";   // step 1.3
        public const string UpEspresso = "espresso";
        public const string UpFridge2 = "fridge2";   // step 2.6

        public const string Cocoa = "cocoa";
        public const string Coffee = "coffee";
        public const string IcedCoffee = "iced_coffee";

        /// <summary>Extras (ingredients that are not menu items).</summary>
        public const string Buns = "buns";
        public const string Cheese = "cheese";

        /// <summary>Step 3.7: cuisines, dishes, ingredients, suppliers, recipes and machines.</summary>
        public const string American = "american";
        public const string Cafe = "cafe";
        public const string Italian = "italian";
        public const string Mexican = "mexican";
        public const string Filipino = "filipino";            // menu pack 2
        public const string Chinese = "chinese";              // menu pack 3
        public const string Korean = "korean";                // menu pack 4
        public const string Indian = "indian";                // menu pack 5
        public const string Japanese = "japanese";            // step 4.7
        public const string Pub = "pub";                      // step 4.8
        public const string Thai = "thai";                    // menu pack 6
        public const string Vietnamese = "vietnamese";        // menu pack 7
        public const string Chef = "chef";                    // step 5.3
        public const string Mideast = "mideast";              // menu pack 8
        public const string Local = "local";   // step 9.3: dishes of a city that belong to no other cuisine
        public static readonly string[] Cuisines = { American, Cafe, Italian, Mexican, Filipino, Chinese, Korean, Indian, Japanese, Pub, Thai, Vietnamese, Chef, Mideast, Local };
        public static readonly string[] CuisineNames = { "American", "Caf\u00e9", "Italian", "Mexican", "Filipino", "Chinese", "Korean", "Indian", "Japanese", "Pub", "Thai", "Vietnamese", "Chef's kitchen", "Middle Eastern", "Local specialities" };
        /// <summary>Menu pack 2: the restaurant cuisines (dishes made from ingredients on a big machine), in the order guests weigh them after American.</summary>
        public static readonly string[] DishCuisines = { Italian, Mexican, Filipino, Chinese, Korean, Indian, Japanese, Pub, Thai, Vietnamese, Chef, Mideast, Cafe, Local };   // menu pack 9: Caf\u00e9 food, after all others

        public const string Margherita = "margherita";
        public const string PepperoniPizza = "pepperoni_pizza";
        public const string Spaghetti = "spaghetti";
        public const string GarlicBread = "garlic_bread";
        public const string Calzone = "calzone";
        public const string Tiramisu = "tiramisu";
        public const string Tacos = "tacos";
        public const string Burrito = "burrito";
        public const string Nachos = "nachos";
        public const string Quesadilla = "quesadilla";
        public const string Churros = "churros";
        public const string Horchata = "horchata";
        // menu pack 1 (Italian and Mexican extras)
        public const string Carbonara = "carbonara";
        public const string Minestrone = "minestrone";
        public const string Bruschetta = "bruschetta";
        public const string PannaCotta = "panna_cotta";
        public const string Enchiladas = "enchiladas";
        public const string Tamales = "tamales";
        public const string Elote = "elote";
        public const string Guacamole = "guacamole";
        public const string TresLeches = "tres_leches";
        // menu pack 2 (Filipino)
        public const string Adobo = "adobo";
        public const string Pancit = "pancit";
        public const string Lumpia = "lumpia";
        public const string GarlicRice = "garlic_rice";
        public const string LechonKawali = "lechon_kawali";
        public const string Sisig = "sisig";
        public const string Sinigang = "sinigang";
        public const string Tapsilog = "tapsilog";
        public const string HaloHalo = "halo_halo";
        public const string Calamansi = "calamansi";
        // menu pack 3 (Chinese)
        public const string Dumplings = "dumplings";
        public const string FriedRice = "fried_rice";
        public const string ChowMein = "chow_mein";
        public const string SpringRolls = "spring_rolls";
        public const string MapoTofu = "mapo_tofu";
        public const string PekingDuck = "peking_duck";
        public const string CharSiuBao = "char_siu_bao";
        public const string DimSum = "dim_sum";
        public const string EggTarts = "egg_tarts";
        public const string JasmineTea = "jasmine_tea";
        // menu pack 4 (Korean)
        public const string Bibimbap = "bibimbap";
        public const string KimchiFriedRice = "kimchi_fried_rice";
        public const string Tteokbokki = "tteokbokki";
        public const string KimchiPlate = "kimchi_plate";
        public const string KoreanChicken = "korean_chicken";
        public const string Bulgogi = "bulgogi";
        public const string Japchae = "japchae";
        public const string KoreanBbq = "korean_bbq";
        public const string Bingsu = "bingsu";
        public const string BarleyTea = "barley_tea";
        // menu pack 5 (Indian)
        public const string ButterChicken = "butter_chicken";
        public const string Dal = "dal";
        public const string Naan = "naan";
        public const string Samosas = "samosas";
        public const string Biryani = "biryani";
        public const string PaneerTikka = "paneer_tikka";
        public const string Thali = "thali";
        public const string GulabJamun = "gulab_jamun";
        public const string MangoLassi = "mango_lassi";
        public const string MasalaChai = "masala_chai";
        // step 4.7 (Japanese)
        public const string ShoyuRamen = "shoyu_ramen";
        public const string MisoRamen = "miso_ramen";
        public const string Karaage = "karaage";
        public const string Gyoza = "gyoza";
        public const string Mochi = "mochi";
        public const string GreenTea = "green_tea";
        // step 4.8 (pub)
        public const string Wings = "wings";
        public const string FishChips = "fish_chips";
        public const string PubFries = "pub_fries";
        public const string DraftBeer = "draft_beer";
        public const string Cider = "cider";
        public const string HouseBrew = "house_brew";
        // menu pack 6 (Thai)
        public const string PadThai = "pad_thai";
        public const string GreenCurry = "green_curry";
        public const string TomYum = "tom_yum";
        public const string Massaman = "massaman";
        public const string Satay = "satay";
        public const string SomTam = "som_tam";
        public const string MangoStickyRice = "mango_sticky_rice";
        public const string ThaiIcedTea = "thai_iced_tea";
        // menu pack 7 (Vietnamese)
        public const string Pho = "pho";
        public const string BanhMi = "banh_mi";
        public const string SummerRolls = "summer_rolls";
        public const string BunCha = "bun_cha";
        public const string BanhXeo = "banh_xeo";
        public const string Che = "che";
        public const string VietCoffee = "viet_coffee";
        // menu pack 8 (Middle Eastern)
        public const string Shawarma = "shawarma";
        public const string FalafelWrap = "falafel_wrap";
        public const string Hummus = "hummus";
        public const string Manakish = "manakish";
        public const string MixedGrill = "mixed_grill";
        public const string Baklava = "baklava";
        public const string Knafeh = "knafeh";
        public const string MintTea = "mint_tea";
        // menu pack 9 (Caf\u00e9 and bakery)
        public const string Quiche = "quiche";
        public const string ClubSandwich = "club_sandwich";
        public const string CheeseBagel = "cheese_bagel";
        public const string Croissant = "croissant";
        public const string Cheesecake = "cheesecake";
        public const string Brownie = "brownie";
        public const string BananaBread = "banana_bread";
        public const string MatchaLatte = "matcha_latte";
        // menu pack 10 (American diner)
        public const string NanaStew = "nana_stew";   // step 8.5: the family story gives it, never bought
        public const string NanaStewPack = "butcher_stewing_beef";
        public const string FriedChicken = "fried_chicken";
        public const string BbqRibs = "bbq_ribs";
        public const string Cheesesteak = "cheesesteak";
        public const string Pancakes = "pancakes";
        public const string CornDog = "corn_dog";
        public const string MacCheese = "mac_cheese";
        public const string RootBeerFloat = "root_beer_float";
        // menu pack 11 (Japanese home cooking)
        public const string Udon = "udon";
        public const string KatsuCurry = "katsu_curry";
        public const string Okonomiyaki = "okonomiyaki";
        public const string Tempura = "tempura";
        public const string Takoyaki = "takoyaki";
        public const string Onigiri = "onigiri";
        public const string Taiyaki = "taiyaki";
        // menu pack 12 (Italian and Mexican, part 2)
        public const string Risotto = "risotto";
        public const string Lasagna = "lasagna";
        public const string Arancini = "arancini";
        public const string Focaccia = "focaccia";
        public const string Affogato = "affogato";
        public const string Pozole = "pozole";
        public const string Tortas = "tortas";
        public const string AguaFresca = "agua_fresca";
        // menu pack 13 (Filipino and Chinese, part 2)
        public const string Longsilog = "longsilog";
        public const string KareKare = "kare_kare";
        public const string UbeCake = "ube_cake";
        public const string Bibingka = "bibingka";
        public const string SweetSourPork = "sweet_sour_pork";
        public const string WontonSoup = "wonton_soup";
        public const string Congee = "congee";
        // menu pack 14 (Pub and Chef, part 2)
        public const string BangersMash = "bangers_mash";
        public const string BeefPie = "beef_pie";
        public const string LoadedWedges = "loaded_wedges";
        public const string Cocktail = "cocktail";
        public const string DuckConfit = "duck_confit";
        public const string BeefWellington = "beef_wellington";
        public const string Fondant = "chocolate_fondant";

        public const string Dough = "dough";
        public const string Mozzarella = "mozzarella";
        public const string TomatoSauce = "tomato_sauce";
        public const string Pepperoni = "pepperoni";
        public const string Pasta = "pasta";
        public const string Mascarpone = "mascarpone";
        public const string Tortillas = "tortillas";
        public const string TacoMeat = "taco_meat";
        public const string Avocados = "avocados";
        public const string RiceBeans = "rice_beans";
        public const string ChurroMix = "churro_mix";
        public const string Pancetta = "pancetta";            // menu pack 1
        public const string Cream = "cream";
        public const string Masa = "masa";
        public const string Corn = "corn";
        public const string TresLechesCake = "tres_leches_cake";
        public const string Chicken = "chicken";              // menu pack 2
        public const string PorkBelly = "pork_belly";
        public const string JasmineRice = "jasmine_rice";
        public const string PancitNoodles = "pancit_noodles";
        public const string LumpiaWrappers = "lumpia_wrappers";
        public const string Tapa = "tapa";
        public const string SinigangBase = "sinigang_base";
        public const string HaloHaloMix = "halo_halo_mix";
        public const string EggNoodles = "egg_noodles";       // menu pack 3
        public const string WontonWrappers = "wonton_wrappers";
        public const string BokChoy = "bok_choy";
        public const string Tofu = "tofu";
        public const string Duck = "duck";
        public const string BaoBuns = "bao_buns";
        public const string EggTartBox = "egg_tart_box";
        public const string Kimchi = "kimchi";                // menu pack 4
        public const string BulgogiBeef = "bulgogi_beef";
        public const string Gochujang = "gochujang";
        public const string RiceCakes = "rice_cakes";
        public const string GlassNoodles = "glass_noodles";
        public const string Namul = "namul";
        public const string BingsuMix = "bingsu_mix";
        public const string CurrySpices = "curry_spices";     // menu pack 5
        public const string Lentils = "lentils";
        public const string Basmati = "basmati";
        public const string Paneer = "paneer";
        public const string NaanDough = "naan_dough";
        public const string SamosaPastry = "samosa_pastry";
        public const string GulabMix = "gulab_mix";
        public const string RamenNoodles = "ramen_noodles";   // step 4.7
        public const string PorkBones = "pork_bones";         // no dish uses them: the stock pot turns them into broth
        public const string Broth = "broth";                  // made in the stock pot, never ordered
        public const string Eggs = "eggs";
        public const string Miso = "miso";
        public const string GyozaBox = "gyoza_box";
        public const string MochiBox = "mochi_box";
        public const string RiceNoodles = "rice_noodles";     // menu pack 6
        public const string Shrimp = "shrimp";
        public const string ThaiCurryPaste = "thai_curry_paste";
        public const string CoconutMilk = "coconut_milk";
        public const string StewingBeef = "stewing_beef";
        public const string PeanutSauce = "peanut_sauce";
        public const string ThaiHerbs = "thai_herbs";
        public const string GreenPapaya = "green_papaya";
        public const string Mango = "mango";
        public const string RicePaper = "rice_paper";         // menu pack 7 (rice noodles are shared with Thai)
        public const string VietHerbs = "viet_herbs";
        public const string BanhXeoBatter = "banh_xeo_batter";
        public const string CheMix = "che_mix";
        public const string BeefBrisket = "beef_brisket";
        public const string Baguette = "baguette";
        public const string ChickenWings = "chicken_wings";   // step 4.8
        public const string WhiteFish = "white_fish";

        /// <summary>Step 5.3: Chef's kitchen dishes, ingredients and recipes.</summary>
        public const string SoupDay = "soup_day", RoastChicken = "roast_chicken", SteakFrites = "steak_frites", HouseWine = "house_wine", CremeBrulee = "creme_brulee";
        public const string SpecialShortRib = "special_short_rib", SpecialHerbChicken = "special_herb_chicken", SpecialPoivre = "special_steak_poivre", SpecialRisotto = "special_risotto", SpecialFish = "special_fish";
        public static readonly string[] ChefSpecials = { SpecialShortRib, SpecialHerbChicken, SpecialPoivre, SpecialRisotto, SpecialFish };
        public const string Steak = "steak", WholeChicken = "whole_chicken", Vegetables = "vegetables";
        public const string UpSteak = "steak_frites_recipe", UpSpecial = "chef_special_recipe", UpBrulee = "creme_brulee_recipe";
        public const string BeerKeg = "beer_keg";             // sealed; tapped kegs are the drinks' own stock
        public const string HouseKeg = "house_keg";
        public const string Wagyu = "wagyu";                   // step 5.2
        public const string WagyuBurger = "wagyu_burger";
        public const string CraftSoda = "craft_soda";
        public const string UpWagyu = "wagyu_burger_recipe";
        public const string UpCraftSoda = "craft_soda_recipe";
        public const string SupImport = "import";

        public const string Flatbread = "flatbread";          // menu pack 8
        public const string ChickpeaMix = "chickpea_mix";
        public const string Tahini = "tahini";
        public const string Lamb = "lamb";
        public const string ZaatarCheese = "zaatar_cheese";
        public const string BaklavaBox = "baklava_box";
        public const string KnafehMix = "knafeh_mix";
        public const string ButterPastry = "butter_pastry";  // menu pack 9
        public const string BagelDough = "bagel_dough";
        public const string CakeMix = "cake_mix";
        public const string CreamCheese = "cream_cheese";
        public const string Ribs = "ribs";                   // menu pack 10
        public const string Macaroni = "macaroni";
        public const string BatterMix = "batter_mix";
        public const string UdonNoodles = "udon_noodles";     // menu pack 11
        public const string Panko = "panko";
        public const string TakoyakiMix = "takoyaki_mix";
        public const string TaiyakiMix = "taiyaki_mix";
        public const string LasagnaSheets = "lasagna_sheets";   // menu pack 12
        public const string Arborio = "arborio";
        public const string Gelato = "gelato";
        public const string Hominy = "hominy";
        public const string Sausages = "sausages";   // menu pack 14 (not the hot dogs, nor the butcher's moment)
        public const string MashPotatoes = "potatoes_mash";
        public const string PuffBeef = "puff_beef";
        public const string Longganisa = "longganisa";   // menu pack 13
        public const string BibingkaMix = "bibingka_mix";
        public const string UbeCakeBox = "ube_cake_box";
        public const string SweetSourSauce = "sweet_sour";

        public const string SupDeli = "deli";
        public const string SupMercado = "mercado";
        public const string SupSariSari = "sarisari";         // menu pack 2
        public const string SupAsian = "asian";               // menu pack 3 (Japanese later too)
        public const string SupKorean = "korean";             // menu pack 4
        public const string SupSpice = "spice";               // menu pack 5
        public const string SupBrewery = "brewery";           // step 4.8
        public const string SupFish = "fish";                 // step 4.8
        public const string SupMedit = "medit";               // menu pack 8

        public const string UpCalzone = "calzone_recipe";
        public const string UpTiramisu = "tiramisu_recipe";
        public const string UpQuesadilla = "quesadilla_recipe";
        public const string UpChurros = "churros_recipe";
        public const string UpHorchata = "horchata_recipe";
        public const string UpCarbonara = "carbonara_recipe";  // menu pack 1
        public const string UpMinestrone = "minestrone_recipe";
        public const string UpBruschetta = "bruschetta_recipe";
        public const string UpPannaCotta = "panna_cotta_recipe";
        public const string UpEnchiladas = "enchiladas_recipe";
        public const string UpTamales = "tamales_recipe";
        public const string UpElote = "elote_recipe";
        public const string UpGuacamole = "guacamole_recipe";
        public const string UpTresLeches = "tres_leches_recipe";
        public const string UpLechonKawali = "lechon_kawali_recipe";   // menu pack 2
        public const string UpSisig = "sisig_recipe";
        public const string UpSinigang = "sinigang_recipe";
        public const string UpTapsilog = "tapsilog_recipe";
        public const string UpHaloHalo = "halo_halo_recipe";
        public const string UpCalamansi = "calamansi_recipe";
        public const string UpFriedRice = "fried_rice_recipe";   // menu pack 3
        public const string UpChowMein = "chow_mein_recipe";
        public const string UpSpringRolls = "spring_rolls_recipe";
        public const string UpMapoTofu = "mapo_tofu_recipe";
        public const string UpPekingDuck = "peking_duck_recipe";
        public const string UpCharSiuBao = "char_siu_bao_recipe";
        public const string UpDimSum = "dim_sum_recipe";
        public const string UpEggTarts = "egg_tarts_recipe";
        public const string UpJasmineTea = "jasmine_tea_recipe";
        public const string UpVentilation = "table_ventilation";   // menu pack 4: not a recipe, sold in the Shop
        public const string UpAllergy = "allergy_corner";          // step 5B.3: sold in the Shop
        public const string UpKimchiFriedRice = "kimchi_fried_rice_recipe";
        public const string UpTteokbokki = "tteokbokki_recipe";
        public const string UpKimchiPlate = "kimchi_plate_recipe";
        public const string UpKoreanChicken = "korean_chicken_recipe";
        public const string UpBulgogi = "bulgogi_recipe";
        public const string UpJapchae = "japchae_recipe";
        public const string UpKoreanBbq = "korean_bbq_recipe";
        public const string UpBingsu = "bingsu_recipe";
        public const string UpBarleyTea = "barley_tea_recipe";
        public const string UpDal = "dal_recipe";              // menu pack 5
        public const string UpNaan = "naan_recipe";
        public const string UpSamosas = "samosas_recipe";
        public const string UpBiryani = "biryani_recipe";
        public const string UpPaneerTikka = "paneer_tikka_recipe";
        public const string UpThali = "thali_recipe";
        public const string UpGulabJamun = "gulab_jamun_recipe";
        public const string UpMangoLassi = "mango_lassi_recipe";
        public const string UpMasalaChai = "masala_chai_recipe";
        public const string UpMisoRamen = "miso_ramen_recipe";   // step 4.7
        public const string UpKaraage = "karaage_recipe";
        public const string UpMochi = "mochi_recipe";
        public const string UpFishChips = "fish_chips_recipe";   // step 4.8
        public const string UpHouseBrew = "house_brew_recipe";
        public const string UpPadThai = "pad_thai_recipe";     // menu pack 6
        public const string UpGreenCurry = "green_curry_recipe";
        public const string UpTomYum = "tom_yum_recipe";
        public const string UpMassaman = "massaman_recipe";
        public const string UpSatay = "satay_recipe";
        public const string UpSomTam = "som_tam_recipe";
        public const string UpMangoStickyRice = "mango_sticky_rice_recipe";
        public const string UpThaiIcedTea = "thai_iced_tea_recipe";
        public const string UpBanhMi = "banh_mi_recipe";      // menu pack 7 (phở comes with the stock pot)
        public const string UpSummerRolls = "summer_rolls_recipe";
        public const string UpBunCha = "bun_cha_recipe";
        public const string UpBanhXeo = "banh_xeo_recipe";
        public const string UpChe = "che_recipe";
        public const string UpVietCoffee = "viet_coffee_recipe";
        public const string UpFalafelWrap = "falafel_wrap_recipe";   // menu pack 8 (shawarma comes with the rotisserie)
        public const string UpHummus = "hummus_recipe";
        public const string UpManakish = "manakish_recipe";
        public const string UpMixedGrill = "mixed_grill_recipe";
        public const string UpBaklava = "baklava_recipe";
        public const string UpKnafeh = "knafeh_recipe";
        public const string UpMintTea = "mint_tea_recipe";
        public const string UpQuiche = "quiche_recipe";       // menu pack 9
        public const string UpClubSandwich = "club_sandwich_recipe";
        public const string UpCheeseBagel = "cheese_bagel_recipe";
        public const string UpCroissant = "croissant_recipe";
        public const string UpCheesecake = "cheesecake_recipe";
        public const string UpBrownie = "brownie_recipe";
        public const string UpBananaBread = "banana_bread_recipe";
        public const string UpMatchaLatte = "matcha_latte_recipe";
        public const string UpNanaStew = "nana_stew_recipe";   // step 8.5
        public const string UpFriedChicken = "fried_chicken_recipe";   // menu pack 10
        public const string UpBbqRibs = "bbq_ribs_recipe";
        public const string UpCheesesteak = "cheesesteak_recipe";
        public const string UpPancakes = "pancakes_recipe";
        public const string UpCornDog = "corn_dog_recipe";
        public const string UpMacCheese = "mac_cheese_recipe";
        public const string UpRootBeerFloat = "root_beer_float_recipe";
        public const string UpKatsuCurry = "katsu_curry_recipe";   // menu pack 11 (udon comes with the machines)
        public const string UpOkonomiyaki = "okonomiyaki_recipe";
        public const string UpTempura = "tempura_recipe";
        public const string UpTakoyaki = "takoyaki_recipe";
        public const string UpOnigiri = "onigiri_recipe";
        public const string UpTaiyaki = "taiyaki_recipe";
        public const string UpRisotto = "risotto_recipe";       // menu pack 12
        public const string UpLasagna = "lasagna_recipe";
        public const string UpArancini = "arancini_recipe";
        public const string UpFocaccia = "focaccia_recipe";
        public const string UpAffogato = "affogato_recipe";
        public const string UpPozole = "pozole_recipe";
        public const string UpTortas = "tortas_recipe";
        public const string UpAguaFresca = "agua_fresca_recipe";
        public const string UpLongsilog = "longsilog_recipe";   // menu pack 13
        public const string UpKareKare = "kare_kare_recipe";
        public const string UpUbeCake = "ube_cake_recipe";
        public const string UpBibingka = "bibingka_recipe";
        public const string UpSweetSourPork = "sweet_sour_pork_recipe";
        public const string UpWontonSoup = "wonton_soup_recipe";
        public const string UpCongee = "congee_recipe";
        public const string UpBangersMash = "bangers_mash_recipe";   // menu pack 14
        public const string UpBeefPie = "beef_pie_recipe";
        public const string UpLoadedWedges = "loaded_wedges_recipe";
        public const string UpCocktail = "cocktail_recipe";
        public const string UpDuckConfit = "duck_confit_recipe";
        public const string UpWellington = "beef_wellington_recipe";
        public const string UpFondant = "chocolate_fondant_recipe";
        public const string UpLicence = "alcohol_licence";      // not a recipe, sold in the Shop
        public const string UpTrivia = "trivia_night";          // not a recipe, sold in the Shop

        /// <summary>Step 1.2 seasonal menu items, their recipes and the new supplier.</summary>
        public const string HerbFries = "herb_fries";
        public const string BerryTea = "berry_tea";
        public const string PumpkinLemonade = "pumpkin_lemonade";
        public const string PeppermintCocoa = "peppermint_cocoa";
        public const string UpHerbFries = "herb_fries_recipe";
        public const string UpBerryTea = "berry_tea_recipe";
        public const string UpPumpkin = "pumpkin_recipe";
        public const string UpPeppermint = "peppermint_recipe";
        public const string SupMarket = "market";
        public const string EventSnow = "snow";
        public const string HolSpringFair = "hol_spring_fair";
        public const string HolSummerNight = "hol_summer_night";
        public const string HolHarvest = "hol_harvest";
        public const string HolWinter = "hol_winter";
        public const string HolLunar = "hol_lunar";   // step 4.5
        public const string HolDiwali = "hol_diwali";   // menu pack 5
        public const string EventConcert = "concert", EventSchoolHolidays = "school_holidays", EventPowerCut = "power_cut", EventRoadWorks = "road_works";   // step 4.5
        public const string HolNewYear = "hol_new_year";

        public const string LoanSmall = "loan_small";
        public const string LoanBusiness = "loan_business";
        public const string LoanExpansion = "loan_expansion";

        public const string EventQuiet = "quiet";

        /// <summary>RULES §3 menu: default price, limits, how you get it.</summary>
        /// <summary>Every menu item: the built-in ones, plus your own dishes while a game that has some is running (step 6.14).</summary>
        public static MenuItemDef[] Items { get { return _own == null || _own.All == null ? BuiltInItems : _own.All; } }

        private static OwnDishState _own;   // the dishes of the running game

        /// <summary>Step 6.14: from now on hand out this game's own dishes (none for a game without them).</summary>
        internal static void BindOwn(OwnDishState own) { _own = own; }

        public static readonly MenuItemDef[] BuiltInItems = PlaceData.After(new[]
        {
            new MenuItemDef { Id = HotDog,   Name = "Hot dog",      DefaultPrice = 4.0, MinPrice = 1.0, MaxPrice = 12.0, IsDrink = false, RequiresUpgrade = null,      RushLabel = "hot dogs", Cuisine = American, Has = FoodFlags.Meat | FoodFlags.Gluten },
            new MenuItemDef { Id = Soda,     Name = "Soda",         DefaultPrice = 2.0, MinPrice = 0.5, MaxPrice = 8.0,  IsDrink = true,  RequiresUpgrade = null,      RushLabel = "sodas", Kind = "drink" },
            new MenuItemDef { Id = Fries,    Name = "Fries",        DefaultPrice = 3.0, MinPrice = 1.0, MaxPrice = 10.0, IsDrink = false, RequiresUpgrade = UpFryer,   RushLabel = "fries", Cuisine = American, Kind = "side" },
            new MenuItemDef { Id = Burger,   Name = "Cheeseburger", DefaultPrice = 6.0, MinPrice = 2.0, MaxPrice = 14.0, IsDrink = false, RequiresUpgrade = UpBurger,  RushLabel = "burgers", Cuisine = American, Has = FoodFlags.Meat | FoodFlags.Gluten | FoodFlags.Dairy },
            new MenuItemDef { Id = Lemonade, Name = "Lemonade",     DefaultPrice = 2.5, MinPrice = 0.5, MaxPrice = 8.0,  IsDrink = true,  RequiresUpgrade = UpLemonade, RushLabel = "lemonade", Kind = "drink" },
            new MenuItemDef { Id = Cocoa,       Name = "Hot cocoa",   DefaultPrice = 3.0, MinPrice = 0.5, MaxPrice = 9.0,  IsDrink = true,  RequiresUpgrade = UpCocoaPot, RushLabel = "cocoa", Cuisine = Cafe, Kind = "drink" },
            new MenuItemDef { Id = Coffee,      Name = "Coffee",      DefaultPrice = 3.0, MinPrice = 0.5, MaxPrice = 9.0,  IsDrink = true,  RequiresUpgrade = UpEspresso, RushLabel = "coffee", Cuisine = Cafe, Kind = "drink" },
            new MenuItemDef { Id = IcedCoffee,  Name = "Iced coffee", DefaultPrice = 4.0, MinPrice = 0.5, MaxPrice = 10.0, IsDrink = true,  RequiresUpgrade = UpEspresso, RushLabel = "iced coffee", Cuisine = Cafe, Kind = "drink" },
            // step 1.2 seasonal menu (only sold in their season; no rush deliveries)
            new MenuItemDef { Id = HerbFries,       Name = "Spring herb fries", DefaultPrice = 3.5,  MinPrice = 1.0, MaxPrice = 10.0, IsDrink = false, RequiresUpgrade = UpHerbFries,  RushLabel = "herbs",      OnlyIn = Season.Spring, Cuisine = American, Kind = "side" },
            new MenuItemDef { Id = BerryTea,        Name = "Berry iced tea",    DefaultPrice = 2.75, MinPrice = 0.5, MaxPrice = 8.0,  IsDrink = true,  RequiresUpgrade = UpBerryTea,   RushLabel = "berry tea",  OnlyIn = Season.Summer, Kind = "drink" },
            new MenuItemDef { Id = PumpkinLemonade, Name = "Pumpkin lemonade",  DefaultPrice = 3.25, MinPrice = 0.5, MaxPrice = 9.0,  IsDrink = true,  RequiresUpgrade = UpPumpkin,    RushLabel = "pumpkin lemonade", OnlyIn = Season.Autumn, Kind = "drink" },
            new MenuItemDef { Id = PeppermintCocoa, Name = "Peppermint cocoa",  DefaultPrice = 3.5,  MinPrice = 0.5, MaxPrice = 9.0,  IsDrink = true,  RequiresUpgrade = UpPeppermint, RushLabel = "peppermint cocoa", OnlyIn = Season.Winter, Cuisine = Cafe, Kind = "drink" },
            // step 3.7: Italian and Mexican (restaurant only)
            new MenuItemDef { Id = Margherita, Name = "Margherita pizza", DefaultPrice = 10.0, MinPrice = 3.0, MaxPrice = 25.0, IsDrink = false, RequiresUpgrade = null, RushLabel = "margherita pizzas", Cuisine = Italian, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineOven, Uses = new[] { Dough, Mozzarella, TomatoSauce }, Vegetarian = true },
            new MenuItemDef { Id = PepperoniPizza, Name = "Pepperoni pizza", DefaultPrice = 12.0, MinPrice = 3.0, MaxPrice = 28.0, IsDrink = false, RequiresUpgrade = null, RushLabel = "pepperoni pizzas", Cuisine = Italian, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineOven, Uses = new[] { Dough, Mozzarella, TomatoSauce, Pepperoni } },
            new MenuItemDef { Id = Spaghetti, Name = "Spaghetti pomodoro", DefaultPrice = 10.0, MinPrice = 3.0, MaxPrice = 25.0, IsDrink = false, RequiresUpgrade = null, RushLabel = "spaghetti", Cuisine = Italian, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachinePasta, Uses = new[] { Pasta, TomatoSauce }, Vegetarian = true },
            new MenuItemDef { Id = GarlicBread, Name = "Garlic bread", DefaultPrice = 4.0, MinPrice = 1.0, MaxPrice = 10.0, IsDrink = false, RequiresUpgrade = null, RushLabel = "garlic bread", Cuisine = Italian, Kind = "side", RestaurantOnly = true, Machine = FurnitureDef.MachineOven, Uses = new[] { Dough }, Vegetarian = true, Adds = FoodFlags.Dairy },
            new MenuItemDef { Id = Calzone, Name = "Calzone", DefaultPrice = 11.0, MinPrice = 3.0, MaxPrice = 25.0, IsDrink = false, RequiresUpgrade = UpCalzone, RushLabel = "calzones", Cuisine = Italian, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineOven, Uses = new[] { Dough, Mozzarella, Pepperoni } },
            new MenuItemDef { Id = Tiramisu, Name = "Tiramisu", DefaultPrice = 5.0, MinPrice = 1.5, MaxPrice = 12.0, IsDrink = false, RequiresUpgrade = UpTiramisu, RushLabel = "tiramisu", Cuisine = Italian, Kind = "dessert", RestaurantOnly = true, Uses = new[] { Mascarpone } },
            new MenuItemDef { Id = Tacos, Name = "Tacos (each)", DefaultPrice = 3.0, MinPrice = 1.0, MaxPrice = 8.0, IsDrink = false, RequiresUpgrade = null, RushLabel = "tacos", Cuisine = Mexican, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachinePlancha, Uses = new[] { Tortillas, TacoMeat } },
            new MenuItemDef { Id = Burrito, Name = "Burrito", DefaultPrice = 9.0, MinPrice = 3.0, MaxPrice = 20.0, IsDrink = false, RequiresUpgrade = null, RushLabel = "burritos", Cuisine = Mexican, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineSteamer, Uses = new[] { Tortillas, TacoMeat, RiceBeans } },
            new MenuItemDef { Id = Nachos, Name = "Nachos", DefaultPrice = 6.0, MinPrice = 2.0, MaxPrice = 14.0, IsDrink = false, RequiresUpgrade = null, RushLabel = "nachos", Cuisine = Mexican, Kind = "side", RestaurantOnly = true, Machine = FurnitureDef.MachinePlancha, Uses = new[] { Tortillas, Avocados }, Vegetarian = true },
            new MenuItemDef { Id = Quesadilla, Name = "Quesadilla", DefaultPrice = 7.0, MinPrice = 2.0, MaxPrice = 16.0, IsDrink = false, RequiresUpgrade = UpQuesadilla, RushLabel = "quesadillas", Cuisine = Mexican, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachinePlancha, Uses = new[] { Tortillas, Cheese }, Vegetarian = true },
            new MenuItemDef { Id = Churros, Name = "Churros", DefaultPrice = 4.0, MinPrice = 1.0, MaxPrice = 10.0, IsDrink = false, RequiresUpgrade = UpChurros, RushLabel = "churros", Cuisine = Mexican, Kind = "dessert", RestaurantOnly = true, Machine = FurnitureDef.MachineFryer, Uses = new[] { ChurroMix } },
            new MenuItemDef { Id = Horchata, Name = "Horchata", DefaultPrice = 3.0, MinPrice = 0.5, MaxPrice = 8.0, IsDrink = true, RequiresUpgrade = UpHorchata, RushLabel = "horchata mix", Cuisine = Mexican, Kind = "drink", RestaurantOnly = true },
            // menu pack 1: Italian and Mexican extras (docs/specs/pack-1-italian-mexican-extras.md), all from a recipe
            new MenuItemDef { Id = Carbonara,  Name = "Carbonara",          DefaultPrice = 12.0, MinPrice = 3.0, MaxPrice = 28.0, IsDrink = false, RequiresUpgrade = UpCarbonara,  RushLabel = "carbonara",      Cuisine = Italian, Kind = "main",    RestaurantOnly = true, Machine = FurnitureDef.MachinePasta,   Uses = new[] { Pasta, Pancetta, Cream } },
            new MenuItemDef { Id = Minestrone, Name = "Minestrone",         DefaultPrice = 8.0,  MinPrice = 2.0, MaxPrice = 20.0, IsDrink = false, RequiresUpgrade = UpMinestrone, RushLabel = "minestrone",     Cuisine = Italian, Kind = "main",    RestaurantOnly = true, Machine = FurnitureDef.MachinePasta,   Uses = new[] { Pasta, TomatoSauce }, Vegetarian = true },
            new MenuItemDef { Id = Bruschetta, Name = "Bruschetta",         DefaultPrice = 5.0,  MinPrice = 1.5, MaxPrice = 12.0, IsDrink = false, RequiresUpgrade = UpBruschetta, RushLabel = "bruschetta",     Cuisine = Italian, Kind = "side",    RestaurantOnly = true, Machine = FurnitureDef.MachineOven,    Uses = new[] { Dough, TomatoSauce }, Vegetarian = true },
            new MenuItemDef { Id = PannaCotta, Name = "Panna cotta",        DefaultPrice = 5.0,  MinPrice = 1.5, MaxPrice = 12.0, IsDrink = false, RequiresUpgrade = UpPannaCotta, RushLabel = "panna cotta",    Cuisine = Italian, Kind = "dessert", RestaurantOnly = true, Uses = new[] { Cream } },
            new MenuItemDef { Id = Enchiladas, Name = "Enchiladas",         DefaultPrice = 10.0, MinPrice = 3.0, MaxPrice = 24.0, IsDrink = false, RequiresUpgrade = UpEnchiladas, RushLabel = "enchiladas",     Cuisine = Mexican, Kind = "main",    RestaurantOnly = true, Machine = FurnitureDef.MachinePlancha, Uses = new[] { Tortillas, TacoMeat, Cheese } },
            new MenuItemDef { Id = Tamales,    Name = "Tamales",            DefaultPrice = 8.0,  MinPrice = 2.0, MaxPrice = 20.0, IsDrink = false, RequiresUpgrade = UpTamales,    RushLabel = "tamales",        Cuisine = Mexican, Kind = "main",    RestaurantOnly = true, Machine = FurnitureDef.MachineSteamer, Uses = new[] { Masa, TacoMeat } },
            new MenuItemDef { Id = Elote,      Name = "Elote",              DefaultPrice = 4.0, MinPrice = 1.0, MaxPrice = 10.0, IsDrink = false, RequiresUpgrade = UpElote,      RushLabel = "elote",          Cuisine = Mexican, Kind = "side",    RestaurantOnly = true, Machine = FurnitureDef.MachinePlancha, Uses = new[] { Corn }, Vegetarian = true, Adds = FoodFlags.Dairy },
            new MenuItemDef { Id = Guacamole,  Name = "Guacamole",          DefaultPrice = 5.0,  MinPrice = 1.5, MaxPrice = 12.0, IsDrink = false, RequiresUpgrade = UpGuacamole,  RushLabel = "guacamole",      Cuisine = Mexican, Kind = "side",    RestaurantOnly = true, Uses = new[] { Avocados, Tortillas }, Vegetarian = true },
            new MenuItemDef { Id = TresLeches, Name = "Tres leches cake",   DefaultPrice = 5.0,  MinPrice = 1.5, MaxPrice = 12.0, IsDrink = false, RequiresUpgrade = UpTresLeches, RushLabel = "tres leches",    Cuisine = Mexican, Kind = "dessert", RestaurantOnly = true, Uses = new[] { TresLechesCake } },
            // menu pack 2: Filipino (docs/specs/pack-2-filipino.md). The first four come with the wok burner; the rest are recipes.
            new MenuItemDef { Id = Adobo,        Name = "Chicken adobo",   DefaultPrice = 9.0,  MinPrice = 3.0, MaxPrice = 22.0, IsDrink = false, RequiresUpgrade = null,           RushLabel = "chicken adobo",  Cuisine = Filipino, Kind = "main",    RestaurantOnly = true, Machine = FurnitureDef.MachineWok, Uses = new[] { Chicken, JasmineRice } },
            new MenuItemDef { Id = Pancit,       Name = "Pancit",          DefaultPrice = 8.0,  MinPrice = 2.0, MaxPrice = 20.0, IsDrink = false, RequiresUpgrade = null,           RushLabel = "pancit",         Cuisine = Filipino, Kind = "main",    RestaurantOnly = true, Machine = FurnitureDef.MachineWok, Uses = new[] { PancitNoodles, Chicken } },
            new MenuItemDef { Id = Lumpia,       Name = "Lumpia",          DefaultPrice = 5.0,  MinPrice = 1.5, MaxPrice = 12.0, IsDrink = false, RequiresUpgrade = null,           RushLabel = "lumpia",         Cuisine = Filipino, Kind = "side",    RestaurantOnly = true, Machine = FurnitureDef.MachineWok, Uses = new[] { LumpiaWrappers, PorkBelly } },
            new MenuItemDef { Id = GarlicRice,   Name = "Garlic rice",     DefaultPrice = 3.0,  MinPrice = 1.0, MaxPrice = 8.0,  IsDrink = false, RequiresUpgrade = null,           RushLabel = "garlic rice",    Cuisine = Filipino, Kind = "side",    RestaurantOnly = true, Machine = FurnitureDef.MachineWok, Uses = new[] { JasmineRice }, Vegetarian = true },
            new MenuItemDef { Id = LechonKawali, Name = "Lechon kawali",   DefaultPrice = 12.0, MinPrice = 3.0, MaxPrice = 28.0, IsDrink = false, RequiresUpgrade = UpLechonKawali, RushLabel = "lechon kawali",  Cuisine = Filipino, Kind = "main",    RestaurantOnly = true, Machine = FurnitureDef.MachineWok, Uses = new[] { PorkBelly, JasmineRice } },
            new MenuItemDef { Id = Sisig,        Name = "Sisig",           DefaultPrice = 10.0, MinPrice = 3.0, MaxPrice = 24.0, IsDrink = false, RequiresUpgrade = UpSisig,        RushLabel = "sisig",          Cuisine = Filipino, Kind = "main",    RestaurantOnly = true, Machine = FurnitureDef.MachineWok, Uses = new[] { PorkBelly } },
            new MenuItemDef { Id = Sinigang,     Name = "Sinigang",        DefaultPrice = 9.0,  MinPrice = 3.0, MaxPrice = 22.0, IsDrink = false, RequiresUpgrade = UpSinigang,     RushLabel = "sinigang",       Cuisine = Filipino, Kind = "main",    RestaurantOnly = true, Machine = FurnitureDef.MachineWok, Uses = new[] { PorkBelly, SinigangBase } },
            new MenuItemDef { Id = Tapsilog,     Name = "Tapsilog",        DefaultPrice = 8.0,  MinPrice = 2.0, MaxPrice = 20.0, IsDrink = false, RequiresUpgrade = UpTapsilog,     RushLabel = "tapsilog",       Cuisine = Filipino, Kind = "main",    RestaurantOnly = true, Machine = FurnitureDef.MachineWok, Uses = new[] { Tapa, JasmineRice } },
            new MenuItemDef { Id = HaloHalo,     Name = "Halo-halo",       DefaultPrice = 5.0,  MinPrice = 1.5, MaxPrice = 12.0, IsDrink = false, RequiresUpgrade = UpHaloHalo,     RushLabel = "halo-halo",      Cuisine = Filipino, Kind = "dessert", RestaurantOnly = true, Uses = new[] { HaloHaloMix } },
            new MenuItemDef { Id = Calamansi,    Name = "Calamansi juice", DefaultPrice = 3.0,  MinPrice = 0.5, MaxPrice = 8.0,  IsDrink = true,  RequiresUpgrade = UpCalamansi,    RushLabel = "calamansi",      Cuisine = Filipino, Kind = "drink",   RestaurantOnly = true },
            // menu pack 3: Chinese (docs/specs/pack-3-chinese.md). Dumplings come with the bamboo steamer; the rest are recipes (the wok dishes cook on the pack 2 wok burner).
            new MenuItemDef { Id = Dumplings,   Name = "Dumplings",      DefaultPrice = 8.0,  MinPrice = 2.0, MaxPrice = 20.0, IsDrink = false, RequiresUpgrade = null,         RushLabel = "dumplings",      Cuisine = Chinese, Kind = "main",    RestaurantOnly = true, Machine = FurnitureDef.MachineBamboo, Uses = new[] { WontonWrappers, PorkBelly } },
            new MenuItemDef { Id = FriedRice,   Name = "Fried rice",     DefaultPrice = 4.0,  MinPrice = 1.0, MaxPrice = 10.0, IsDrink = false, RequiresUpgrade = UpFriedRice,   RushLabel = "fried rice",     Cuisine = Chinese, Kind = "side",    RestaurantOnly = true, Machine = FurnitureDef.MachineWok,    Uses = new[] { JasmineRice, BokChoy }, Vegetarian = true },
            new MenuItemDef { Id = ChowMein,    Name = "Chow mein",      DefaultPrice = 9.0,  MinPrice = 3.0, MaxPrice = 22.0, IsDrink = false, RequiresUpgrade = UpChowMein,    RushLabel = "chow mein",      Cuisine = Chinese, Kind = "main",    RestaurantOnly = true, Machine = FurnitureDef.MachineWok,    Uses = new[] { EggNoodles, Chicken } },
            new MenuItemDef { Id = SpringRolls, Name = "Spring rolls",   DefaultPrice = 5.0,  MinPrice = 1.5, MaxPrice = 12.0, IsDrink = false, RequiresUpgrade = UpSpringRolls, RushLabel = "spring rolls",   Cuisine = Chinese, Kind = "side",    RestaurantOnly = true, Machine = FurnitureDef.MachineWok,    Uses = new[] { WontonWrappers, BokChoy }, Vegetarian = true },
            new MenuItemDef { Id = MapoTofu,    Name = "Mapo tofu",      DefaultPrice = 9.0,  MinPrice = 3.0, MaxPrice = 22.0, IsDrink = false, RequiresUpgrade = UpMapoTofu,    RushLabel = "mapo tofu",      Cuisine = Chinese, Kind = "main",    RestaurantOnly = true, Machine = FurnitureDef.MachineWok,    Uses = new[] { Tofu, JasmineRice } },
            new MenuItemDef { Id = PekingDuck,  Name = "Peking duck",    DefaultPrice = 16.0, MinPrice = 5.0, MaxPrice = 36.0, IsDrink = false, RequiresUpgrade = UpPekingDuck,  RushLabel = "Peking duck",    Cuisine = Chinese, Kind = "main",    RestaurantOnly = true, Machine = FurnitureDef.MachineWok,    Uses = new[] { Duck, BaoBuns } },
            new MenuItemDef { Id = CharSiuBao,  Name = "Char siu bao",   DefaultPrice = 5.0,  MinPrice = 1.5, MaxPrice = 12.0, IsDrink = false, RequiresUpgrade = UpCharSiuBao,  RushLabel = "char siu bao",   Cuisine = Chinese, Kind = "side",    RestaurantOnly = true, Machine = FurnitureDef.MachineBamboo, Uses = new[] { BaoBuns, PorkBelly } },
            new MenuItemDef { Id = DimSum,      Name = "Dim sum basket", DefaultPrice = 12.0, MinPrice = 3.0, MaxPrice = 28.0, IsDrink = false, RequiresUpgrade = UpDimSum,      RushLabel = "dim sum",        Cuisine = Chinese, Kind = "main",    RestaurantOnly = true, Machine = FurnitureDef.MachineBamboo, Uses = new[] { WontonWrappers, BaoBuns, PorkBelly } },
            new MenuItemDef { Id = EggTarts,    Name = "Egg tarts",      DefaultPrice = 4.0,  MinPrice = 1.0, MaxPrice = 10.0, IsDrink = false, RequiresUpgrade = UpEggTarts,    RushLabel = "egg tarts",      Cuisine = Chinese, Kind = "dessert", RestaurantOnly = true, Uses = new[] { EggTartBox } },
            new MenuItemDef { Id = JasmineTea,  Name = "Jasmine tea",    DefaultPrice = 3.0,  MinPrice = 0.5, MaxPrice = 8.0,  IsDrink = true,  RequiresUpgrade = UpJasmineTea,  RushLabel = "jasmine tea",    Cuisine = Chinese, Kind = "drink",   RestaurantOnly = true },
            // menu pack 4: Korean (docs/specs/pack-4-korean.md). Bibimbap comes with the Korean grill; the rest are recipes (two on the wok burner, the chicken in the fryer).
            new MenuItemDef { Id = Bibimbap, Name = "Bibimbap", DefaultPrice = 9.0, MinPrice = 3.0, MaxPrice = 24.0, IsDrink = false, RequiresUpgrade = null, RushLabel = "bibimbap", Cuisine = Korean, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineKoreanGrill, Uses = new[] { JasmineRice, Namul, BulgogiBeef } },
            new MenuItemDef { Id = KimchiFriedRice, Name = "Kimchi fried rice", DefaultPrice = 8.0, MinPrice = 2.0, MaxPrice = 20.0, IsDrink = false, RequiresUpgrade = UpKimchiFriedRice, RushLabel = "kimchi fried rice", Cuisine = Korean, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineWok, Uses = new[] { JasmineRice, Kimchi } },
            new MenuItemDef { Id = Tteokbokki, Name = "Tteokbokki", DefaultPrice = 5.0, MinPrice = 1.5, MaxPrice = 12.0, IsDrink = false, RequiresUpgrade = UpTteokbokki, RushLabel = "tteokbokki", Cuisine = Korean, Kind = "side", RestaurantOnly = true, Machine = FurnitureDef.MachineKoreanGrill, Uses = new[] { RiceCakes, Gochujang } },
            new MenuItemDef { Id = KimchiPlate, Name = "Kimchi plate", DefaultPrice = 3.0, MinPrice = 1.0, MaxPrice = 8.0, IsDrink = false, RequiresUpgrade = UpKimchiPlate, RushLabel = "kimchi", Cuisine = Korean, Kind = "side", RestaurantOnly = true, Uses = new[] { Kimchi } },
            new MenuItemDef { Id = KoreanChicken, Name = "Korean fried chicken", DefaultPrice = 10.0, MinPrice = 3.0, MaxPrice = 26.0, IsDrink = false, RequiresUpgrade = UpKoreanChicken, RushLabel = "Korean fried chicken", Cuisine = Korean, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineFryer, Uses = new[] { Chicken, Gochujang } },
            new MenuItemDef { Id = Bulgogi, Name = "Bulgogi", DefaultPrice = 10.0, MinPrice = 3.0, MaxPrice = 28.0, IsDrink = false, RequiresUpgrade = UpBulgogi, RushLabel = "bulgogi", Cuisine = Korean, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineKoreanGrill, Uses = new[] { BulgogiBeef, JasmineRice } },
            new MenuItemDef { Id = Japchae, Name = "Japchae", DefaultPrice = 9.0, MinPrice = 3.0, MaxPrice = 22.0, IsDrink = false, RequiresUpgrade = UpJapchae, RushLabel = "japchae", Cuisine = Korean, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineWok, Uses = new[] { GlassNoodles, Namul }, Vegetarian = true },
            new MenuItemDef { Id = KoreanBbq, Name = "Korean BBQ", DefaultPrice = 18.0, MinPrice = 6.0, MaxPrice = 44.0, IsDrink = false, RequiresUpgrade = UpKoreanBbq, RushLabel = "Korean BBQ", Cuisine = Korean, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineKoreanGrill, Uses = new[] { BulgogiBeef, PorkBelly, Kimchi }, TableOnly = true, MinGroup = Balance.Cuisine.KoreanBbqMinGroup },
            new MenuItemDef { Id = Bingsu, Name = "Bingsu", DefaultPrice = 5.0, MinPrice = 2.0, MaxPrice = 14.0, IsDrink = false, RequiresUpgrade = UpBingsu, RushLabel = "bingsu", Cuisine = Korean, Kind = "dessert", RestaurantOnly = true, Uses = new[] { BingsuMix } },
            new MenuItemDef { Id = BarleyTea, Name = "Barley tea", DefaultPrice = 3.0, MinPrice = 0.5, MaxPrice = 8.0, IsDrink = true, RequiresUpgrade = UpBarleyTea, RushLabel = "barley tea", Cuisine = Korean, Kind = "drink", RestaurantOnly = true },
            // menu pack 5: Indian (docs/specs/pack-5-indian.md). Butter chicken comes with the tandoor; the rest are recipes (the samosas in the fryer).
            new MenuItemDef { Id = ButterChicken, Name = "Butter chicken", DefaultPrice = 10.0, MinPrice = 3.0, MaxPrice = 26.0, IsDrink = false, RequiresUpgrade = null, RushLabel = "butter chicken", Cuisine = Indian, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineTandoor, Uses = new[] { Chicken, CurrySpices, Basmati }, Adds = FoodFlags.Dairy },
            new MenuItemDef { Id = Dal, Name = "Dal", DefaultPrice = 7.0, MinPrice = 2.0, MaxPrice = 18.0, IsDrink = false, RequiresUpgrade = UpDal, RushLabel = "dal", Cuisine = Indian, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineTandoor, Uses = new[] { Lentils, CurrySpices, Basmati }, Vegetarian = true },
            new MenuItemDef { Id = Naan, Name = "Naan", DefaultPrice = 3.0, MinPrice = 1.0, MaxPrice = 8.0, IsDrink = false, RequiresUpgrade = UpNaan, RushLabel = "naan", Cuisine = Indian, Kind = "side", RestaurantOnly = true, Machine = FurnitureDef.MachineTandoor, Uses = new[] { NaanDough }, Vegetarian = true },
            new MenuItemDef { Id = Samosas, Name = "Samosas", DefaultPrice = 5.0, MinPrice = 1.5, MaxPrice = 12.0, IsDrink = false, RequiresUpgrade = UpSamosas, RushLabel = "samosas", Cuisine = Indian, Kind = "side", RestaurantOnly = true, Machine = FurnitureDef.MachineFryer, Uses = new[] { SamosaPastry, CurrySpices }, Vegetarian = true },
            new MenuItemDef { Id = Biryani, Name = "Biryani", DefaultPrice = 11.0, MinPrice = 3.0, MaxPrice = 28.0, IsDrink = false, RequiresUpgrade = UpBiryani, RushLabel = "biryani", Cuisine = Indian, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineTandoor, Uses = new[] { Basmati, Chicken, CurrySpices } },
            new MenuItemDef { Id = PaneerTikka, Name = "Paneer tikka", DefaultPrice = 9.0, MinPrice = 3.0, MaxPrice = 24.0, IsDrink = false, RequiresUpgrade = UpPaneerTikka, RushLabel = "paneer tikka", Cuisine = Indian, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineTandoor, Uses = new[] { Paneer, CurrySpices }, Vegetarian = true },
            new MenuItemDef { Id = Thali, Name = "Thali", DefaultPrice = 13.0, MinPrice = 4.0, MaxPrice = 30.0, IsDrink = false, RequiresUpgrade = UpThali, RushLabel = "thali", Cuisine = Indian, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineTandoor, Uses = new[] { Lentils, Paneer, Basmati, NaanDough }, Vegetarian = true },
            new MenuItemDef { Id = GulabJamun, Name = "Gulab jamun", DefaultPrice = 4.0, MinPrice = 1.0, MaxPrice = 10.0, IsDrink = false, RequiresUpgrade = UpGulabJamun, RushLabel = "gulab jamun", Cuisine = Indian, Kind = "dessert", RestaurantOnly = true, Uses = new[] { GulabMix } },
            new MenuItemDef { Id = MangoLassi, Name = "Mango lassi", DefaultPrice = 4.0, MinPrice = 1.0, MaxPrice = 10.0, IsDrink = true, RequiresUpgrade = UpMangoLassi, RushLabel = "mango lassi", Cuisine = Indian, Kind = "drink", RestaurantOnly = true },
            new MenuItemDef { Id = MasalaChai, Name = "Masala chai", DefaultPrice = 3.0, MinPrice = 0.5, MaxPrice = 8.0, IsDrink = true, RequiresUpgrade = UpMasalaChai, RushLabel = "masala chai", Cuisine = Indian, Kind = "drink", RestaurantOnly = true },
            // step 4.7: Japanese (docs/specs/4.7-japanese.md). Shoyu ramen and gyoza come with the machines (ramen needs both); the rest are recipes.
            new MenuItemDef { Id = ShoyuRamen, Name = "Shoyu ramen",      DefaultPrice = 10.0, MinPrice = 4.0, MaxPrice = 28.0, IsDrink = false, RequiresUpgrade = null,        RushLabel = "shoyu ramen",      Cuisine = Japanese, Kind = "main",    RestaurantOnly = true, Machine = FurnitureDef.MachineNoodle, AlsoNeeds = FurnitureDef.MachineStockPot, Uses = new[] { RamenNoodles, Broth, PorkBelly, Eggs } },
            new MenuItemDef { Id = MisoRamen,  Name = "Spicy miso ramen", DefaultPrice = 12.0, MinPrice = 4.0, MaxPrice = 30.0, IsDrink = false, RequiresUpgrade = UpMisoRamen, RushLabel = "spicy miso ramen", Cuisine = Japanese, Kind = "main",    RestaurantOnly = true, Machine = FurnitureDef.MachineNoodle, AlsoNeeds = FurnitureDef.MachineStockPot, Uses = new[] { RamenNoodles, Broth, PorkBelly, Miso } },
            new MenuItemDef { Id = Karaage,    Name = "Karaage",          DefaultPrice = 8.0,  MinPrice = 2.0, MaxPrice = 20.0, IsDrink = false, RequiresUpgrade = UpKaraage,   RushLabel = "karaage",          Cuisine = Japanese, Kind = "main",    RestaurantOnly = true, Machine = FurnitureDef.MachineFryer, Uses = new[] { Chicken, JasmineRice } },
            new MenuItemDef { Id = Gyoza,      Name = "Gyoza",            DefaultPrice = 6.0,  MinPrice = 2.0, MaxPrice = 14.0, IsDrink = false, RequiresUpgrade = null,        RushLabel = "gyoza",            Cuisine = Japanese, Kind = "side",    RestaurantOnly = true, Machine = FurnitureDef.MachineNoodle, Uses = new[] { GyozaBox } },
            new MenuItemDef { Id = Mochi,      Name = "Mochi",            DefaultPrice = 4.0,  MinPrice = 1.0, MaxPrice = 10.0, IsDrink = false, RequiresUpgrade = UpMochi,     RushLabel = "mochi",            Cuisine = Japanese, Kind = "dessert", RestaurantOnly = true, Uses = new[] { MochiBox } },
            new MenuItemDef { Id = GreenTea,   Name = "Iced green tea",   DefaultPrice = 3.0,  MinPrice = 0.5, MaxPrice = 8.0,  IsDrink = true,  RequiresUpgrade = null,        RushLabel = "green tea",        Cuisine = Japanese, Kind = "drink",   RestaurantOnly = true, Machine = FurnitureDef.MachineNoodle },
            // step 4.8: pub food (docs/specs/4.8-pub.md). Every item needs the bar counter.
            new MenuItemDef { Id = Wings,     Name = "Chicken wings", DefaultPrice = 9.0,  MinPrice = 3.0, MaxPrice = 22.0, IsDrink = false, RequiresUpgrade = UpFryer,     RushLabel = "chicken wings", Cuisine = Pub, Kind = "main",  RestaurantOnly = true, Machine = FurnitureDef.MachineFryer, AlsoNeeds = FurnitureDef.MachineBar, Uses = new[] { ChickenWings } },
            new MenuItemDef { Id = FishChips, Name = "Fish & chips",  DefaultPrice = 13.0, MinPrice = 4.0, MaxPrice = 30.0, IsDrink = false, RequiresUpgrade = UpFishChips, RushLabel = "fish & chips",  Cuisine = Pub, Kind = "main",  RestaurantOnly = true, Machine = FurnitureDef.MachineFryer, AlsoNeeds = FurnitureDef.MachineBar, Uses = new[] { WhiteFish, Fries }, Adds = FoodFlags.Gluten },
            new MenuItemDef { Id = PubFries,  Name = "Pub fries",     DefaultPrice = 4.0,  MinPrice = 1.0, MaxPrice = 10.0, IsDrink = false, RequiresUpgrade = UpFryer,     RushLabel = "pub fries",     Cuisine = Pub, Kind = "side",  RestaurantOnly = true, Machine = FurnitureDef.MachineFryer, AlsoNeeds = FurnitureDef.MachineBar, Uses = new[] { Fries } },
            new MenuItemDef { Id = DraftBeer, Name = "Draft beer",    DefaultPrice = 6.0,  MinPrice = 2.0, MaxPrice = 14.0, IsDrink = true,  RequiresUpgrade = null,        RushLabel = "draft beer",    Cuisine = Pub, Kind = "drink", RestaurantOnly = true, Machine = FurnitureDef.MachineTaps, AlsoNeeds = FurnitureDef.MachineBar, Alcohol = true },
            new MenuItemDef { Id = Cider,     Name = "Cider",         DefaultPrice = 6.0,  MinPrice = 2.0, MaxPrice = 14.0, IsDrink = true,  RequiresUpgrade = null,        RushLabel = "cider",         Cuisine = Pub, Kind = "drink", RestaurantOnly = true, Machine = FurnitureDef.MachineTaps, AlsoNeeds = FurnitureDef.MachineBar, Alcohol = true },
            new MenuItemDef { Id = HouseBrew, Name = "House brew",    DefaultPrice = 7.0,  MinPrice = 2.0, MaxPrice = 16.0, IsDrink = true,  RequiresUpgrade = UpHouseBrew, RushLabel = "house brew",    Cuisine = Pub, Kind = "drink", RestaurantOnly = true, Machine = FurnitureDef.MachineTaps, AlsoNeeds = FurnitureDef.MachineBar, Alcohol = true },
            // menu pack 6: Thai (docs/specs/pack-6-thai.md). All recipes; the wok dishes cook on the pack 2 wok burner.
            new MenuItemDef { Id = PadThai, Name = "Pad thai", DefaultPrice = 9.0, MinPrice = 3.0, MaxPrice = 22.0, IsDrink = false, RequiresUpgrade = UpPadThai, RushLabel = "pad thai", Cuisine = Thai, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineWok, Uses = new[] { RiceNoodles, Shrimp }, Spicy = true },
            new MenuItemDef { Id = GreenCurry, Name = "Green curry", DefaultPrice = 10.0, MinPrice = 3.0, MaxPrice = 26.0, IsDrink = false, RequiresUpgrade = UpGreenCurry, RushLabel = "green curry", Cuisine = Thai, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineWok, Uses = new[] { ThaiCurryPaste, CoconutMilk, Chicken, JasmineRice }, Spicy = true },
            new MenuItemDef { Id = TomYum, Name = "Tom yum", DefaultPrice = 9.0, MinPrice = 3.0, MaxPrice = 22.0, IsDrink = false, RequiresUpgrade = UpTomYum, RushLabel = "tom yum", Cuisine = Thai, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineWok, Uses = new[] { Shrimp, ThaiHerbs }, Spicy = true },
            new MenuItemDef { Id = Massaman, Name = "Massaman curry", DefaultPrice = 12.0, MinPrice = 3.0, MaxPrice = 28.0, IsDrink = false, RequiresUpgrade = UpMassaman, RushLabel = "massaman curry", Cuisine = Thai, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineWok, Uses = new[] { ThaiCurryPaste, CoconutMilk, StewingBeef, JasmineRice }, Spicy = true },
            new MenuItemDef { Id = Satay, Name = "Satay", DefaultPrice = 5.0, MinPrice = 1.5, MaxPrice = 12.0, IsDrink = false, RequiresUpgrade = UpSatay, RushLabel = "satay", Cuisine = Thai, Kind = "side", RestaurantOnly = true, Machine = FurnitureDef.MachineWok, Uses = new[] { Chicken, PeanutSauce } },
            new MenuItemDef { Id = SomTam, Name = "Som tam", DefaultPrice = 5.0, MinPrice = 1.5, MaxPrice = 12.0, IsDrink = false, RequiresUpgrade = UpSomTam, RushLabel = "som tam", Cuisine = Thai, Kind = "side", RestaurantOnly = true, Uses = new[] { GreenPapaya, ThaiHerbs }, Spicy = true },
            new MenuItemDef { Id = MangoStickyRice, Name = "Mango sticky rice", DefaultPrice = 5.0, MinPrice = 1.5, MaxPrice = 12.0, IsDrink = false, RequiresUpgrade = UpMangoStickyRice, RushLabel = "mango sticky rice", Cuisine = Thai, Kind = "dessert", RestaurantOnly = true, Uses = new[] { Mango, CoconutMilk } },
            new MenuItemDef { Id = ThaiIcedTea, Name = "Thai iced tea", DefaultPrice = 4.0, MinPrice = 1.0, MaxPrice = 10.0, IsDrink = true, RequiresUpgrade = UpThaiIcedTea, RushLabel = "Thai iced tea", Cuisine = Thai, Kind = "drink", RestaurantOnly = true },
            // menu pack 7: Vietnamese (docs/specs/pack-7-vietnamese.md). No new machine: ph\u1edf from the stock pot, the rest on the grill or by hand.
            new MenuItemDef { Id = Pho, Name = "Ph\u1edf", DefaultPrice = 11.0, MinPrice = 4.0, MaxPrice = 28.0, IsDrink = false, RequiresUpgrade = null, RushLabel = "ph\u1edf", Cuisine = Vietnamese, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineStockPot, Uses = new[] { RiceNoodles, Broth, BeefBrisket, VietHerbs } },
            new MenuItemDef { Id = BanhMi, Name = "B\u00e1nh m\u00ec", DefaultPrice = 6.0, MinPrice = 2.0, MaxPrice = 16.0, IsDrink = false, RequiresUpgrade = UpBanhMi, RushLabel = "b\u00e1nh m\u00ec", Cuisine = Vietnamese, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineGrill, Uses = new[] { Baguette, PorkBelly, VietHerbs } },
            new MenuItemDef { Id = SummerRolls, Name = "Fresh spring rolls", DefaultPrice = 5.0, MinPrice = 1.5, MaxPrice = 12.0, IsDrink = false, RequiresUpgrade = UpSummerRolls, RushLabel = "fresh spring rolls", Cuisine = Vietnamese, Kind = "side", RestaurantOnly = true, Uses = new[] { RicePaper, Tofu, VietHerbs }, Vegetarian = true },
            new MenuItemDef { Id = BunCha, Name = "B\u00fan ch\u1ea3", DefaultPrice = 10.0, MinPrice = 3.0, MaxPrice = 26.0, IsDrink = false, RequiresUpgrade = UpBunCha, RushLabel = "b\u00fan ch\u1ea3", Cuisine = Vietnamese, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineGrill, Uses = new[] { RiceNoodles, PorkBelly, VietHerbs } },
            new MenuItemDef { Id = BanhXeo, Name = "B\u00e1nh x\u00e8o", DefaultPrice = 10.0, MinPrice = 3.0, MaxPrice = 24.0, IsDrink = false, RequiresUpgrade = UpBanhXeo, RushLabel = "b\u00e1nh x\u00e8o", Cuisine = Vietnamese, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineGrill, Uses = new[] { BanhXeoBatter, PorkBelly, VietHerbs } },
            new MenuItemDef { Id = Che, Name = "Ch\u00e8", DefaultPrice = 4.0, MinPrice = 1.0, MaxPrice = 10.0, IsDrink = false, RequiresUpgrade = UpChe, RushLabel = "ch\u00e8", Cuisine = Vietnamese, Kind = "dessert", RestaurantOnly = true, Uses = new[] { CheMix } },
            new MenuItemDef { Id = VietCoffee, Name = "Vietnamese iced coffee", DefaultPrice = 4.0, MinPrice = 1.0, MaxPrice = 10.0, IsDrink = true, RequiresUpgrade = UpVietCoffee, RushLabel = "Vietnamese iced coffee", Cuisine = Vietnamese, Kind = "drink", RestaurantOnly = true },
            // step 5.2: from the specialty importer (docs/specs/5.2-importer-agency.md)
            new MenuItemDef { Id = WagyuBurger, Name = "Wagyu burger", DefaultPrice = Balance.Import.BurgerPrice, MinPrice = Balance.Import.BurgerMin, MaxPrice = Balance.Import.BurgerMax, IsDrink = false, RequiresUpgrade = UpWagyu, RushLabel = "wagyu burgers", Cuisine = American, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineGrill, Uses = new[] { Wagyu }, Adds = FoodFlags.Gluten },
            new MenuItemDef { Id = CraftSoda, Name = "Craft soda", DefaultPrice = Balance.Import.SodaPrice, MinPrice = Balance.Import.SodaMin, MaxPrice = Balance.Import.SodaMax, IsDrink = true, RequiresUpgrade = UpCraftSoda, RushLabel = "craft sodas", Cuisine = American, Kind = "drink", RestaurantOnly = true },
            // step 5.3: Chef's kitchen (docs/specs/5.3-chefs-kitchen.md). Served at tables only; soup and roast chicken come with the range.
            new MenuItemDef { Id = SoupDay, Name = "Soup of the day", DefaultPrice = Balance.Chef.SoupPrice, MinPrice = Balance.Chef.SoupMin, MaxPrice = Balance.Chef.SoupMax, IsDrink = false, RequiresUpgrade = null, RushLabel = "soup of the day", Cuisine = Chef, Kind = "side", RestaurantOnly = true, TableOnly = true, MinGroup = Balance.Chef.TableGroupMin, Machine = FurnitureDef.MachineRange, Uses = new[] { Vegetables, Cream }, Vegetarian = true },
            new MenuItemDef { Id = RoastChicken, Name = "Roast chicken", DefaultPrice = Balance.Chef.ChickenPrice, MinPrice = Balance.Chef.ChickenMin, MaxPrice = Balance.Chef.ChickenMax, IsDrink = false, RequiresUpgrade = null, RushLabel = "roast chicken", Cuisine = Chef, Kind = "main", RestaurantOnly = true, TableOnly = true, MinGroup = Balance.Chef.TableGroupMin, Machine = FurnitureDef.MachineRange, Uses = new[] { WholeChicken, Vegetables } },
            new MenuItemDef { Id = SteakFrites, Name = "Steak frites", DefaultPrice = Balance.Chef.SteakPrice, MinPrice = Balance.Chef.SteakMin, MaxPrice = Balance.Chef.SteakMax, IsDrink = false, RequiresUpgrade = UpSteak, RushLabel = "steak frites", Cuisine = Chef, Kind = "main", RestaurantOnly = true, TableOnly = true, MinGroup = Balance.Chef.TableGroupMin, Machine = FurnitureDef.MachineRange, Uses = new[] { Steak, Vegetables }, AlsoNeeds = FurnitureDef.MachineFryer },
            new MenuItemDef { Id = HouseWine, Name = "House wine", DefaultPrice = Balance.Chef.WinePrice, MinPrice = Balance.Chef.WineMin, MaxPrice = Balance.Chef.WineMax, IsDrink = true, RequiresUpgrade = UpLicence, RushLabel = "house wine", Cuisine = Chef, Kind = "drink", RestaurantOnly = true, Machine = FurnitureDef.MachineWineFridge, Alcohol = true },
            new MenuItemDef { Id = SpecialShortRib, Name = "Chef's special: Braised short rib", DefaultPrice = Balance.Chef.SpecialPrice, MinPrice = Balance.Chef.SpecialMin, MaxPrice = Balance.Chef.SpecialMax, IsDrink = false, RequiresUpgrade = UpSpecial, RushLabel = "short rib", Cuisine = Chef, Kind = "main", RestaurantOnly = true, TableOnly = true, MinGroup = Balance.Chef.TableGroupMin, Machine = FurnitureDef.MachineRange, Uses = new[] { BeefBrisket, Vegetables } },
            new MenuItemDef { Id = SpecialHerbChicken, Name = "Chef's special: Herb-crusted chicken", DefaultPrice = Balance.Chef.SpecialPrice, MinPrice = Balance.Chef.SpecialMin, MaxPrice = Balance.Chef.SpecialMax, IsDrink = false, RequiresUpgrade = UpSpecial, RushLabel = "herb chicken", Cuisine = Chef, Kind = "main", RestaurantOnly = true, TableOnly = true, MinGroup = Balance.Chef.TableGroupMin, Machine = FurnitureDef.MachineRange, Uses = new[] { WholeChicken, Vegetables } },
            new MenuItemDef { Id = SpecialPoivre, Name = "Chef's special: Steak au poivre", DefaultPrice = Balance.Chef.SpecialPrice, MinPrice = Balance.Chef.SpecialMin, MaxPrice = Balance.Chef.SpecialMax, IsDrink = false, RequiresUpgrade = UpSpecial, RushLabel = "steak au poivre", Cuisine = Chef, Kind = "main", RestaurantOnly = true, TableOnly = true, MinGroup = Balance.Chef.TableGroupMin, Machine = FurnitureDef.MachineRange, Uses = new[] { Steak, Cream } },
            new MenuItemDef { Id = SpecialRisotto, Name = "Chef's special: Mushroom risotto", DefaultPrice = Balance.Chef.SpecialPrice, MinPrice = Balance.Chef.SpecialMin, MaxPrice = Balance.Chef.SpecialMax, IsDrink = false, RequiresUpgrade = UpSpecial, RushLabel = "mushroom risotto", Cuisine = Chef, Kind = "main", RestaurantOnly = true, TableOnly = true, MinGroup = Balance.Chef.TableGroupMin, Machine = FurnitureDef.MachineRange, Uses = new[] { Vegetables, Cream, JasmineRice }, Vegetarian = true },
            new MenuItemDef { Id = SpecialFish, Name = "Chef's special: Pan-fried fish", DefaultPrice = Balance.Chef.SpecialPrice, MinPrice = Balance.Chef.SpecialMin, MaxPrice = Balance.Chef.SpecialMax, IsDrink = false, RequiresUpgrade = UpSpecial, RushLabel = "pan-fried fish", Cuisine = Chef, Kind = "main", RestaurantOnly = true, TableOnly = true, MinGroup = Balance.Chef.TableGroupMin, Machine = FurnitureDef.MachineRange, Uses = new[] { WhiteFish, Vegetables, Cream } },
            new MenuItemDef { Id = CremeBrulee, Name = "Cr\u00e8me br\u00fbl\u00e9e", DefaultPrice = Balance.Chef.BruleePrice, MinPrice = Balance.Chef.BruleeMin, MaxPrice = Balance.Chef.BruleeMax, IsDrink = false, RequiresUpgrade = UpBrulee, RushLabel = "cr\u00e8me br\u00fbl\u00e9e", Cuisine = Chef, Kind = "dessert", RestaurantOnly = true, TableOnly = true, MinGroup = Balance.Chef.TableGroupMin, Machine = FurnitureDef.MachineRange, Uses = new[] { Cream, Eggs } },
            // menu pack 8: Middle Eastern (docs/specs/pack-8-middle-eastern.md). Shawarma comes with the vertical rotisserie; the rest are recipes (falafel in the fryer).
            new MenuItemDef { Id = Shawarma, Name = "Shawarma", DefaultPrice = 9.0, MinPrice = 3.0, MaxPrice = 22.0, IsDrink = false, RequiresUpgrade = null, RushLabel = "shawarma", Cuisine = Mideast, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineRotisserie, Uses = new[] { Chicken, Flatbread, Tahini } },
            new MenuItemDef { Id = FalafelWrap, Name = "Falafel wrap", DefaultPrice = 7.0, MinPrice = 2.0, MaxPrice = 18.0, IsDrink = false, RequiresUpgrade = UpFalafelWrap, RushLabel = "falafel wraps", Cuisine = Mideast, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineFryer, Uses = new[] { ChickpeaMix, Flatbread, Tahini }, Vegetarian = true },
            new MenuItemDef { Id = Hummus, Name = "Hummus plate", DefaultPrice = 5.0, MinPrice = 1.5, MaxPrice = 12.0, IsDrink = false, RequiresUpgrade = UpHummus, RushLabel = "hummus", Cuisine = Mideast, Kind = "side", RestaurantOnly = true, Uses = new[] { ChickpeaMix, Tahini, Flatbread }, Vegetarian = true },
            new MenuItemDef { Id = Manakish, Name = "Manakish", DefaultPrice = 7.0, MinPrice = 2.0, MaxPrice = 18.0, IsDrink = false, RequiresUpgrade = UpManakish, RushLabel = "manakish", Cuisine = Mideast, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineGrill, Uses = new[] { Flatbread, ZaatarCheese }, Vegetarian = true },
            new MenuItemDef { Id = MixedGrill, Name = "Mixed grill", DefaultPrice = 13.0, MinPrice = 5.0, MaxPrice = 34.0, IsDrink = false, RequiresUpgrade = UpMixedGrill, RushLabel = "mixed grill", Cuisine = Mideast, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineGrill, Uses = new[] { Lamb, Chicken, Flatbread } },
            new MenuItemDef { Id = Baklava, Name = "Baklava", DefaultPrice = 4.0, MinPrice = 1.0, MaxPrice = 10.0, IsDrink = false, RequiresUpgrade = UpBaklava, RushLabel = "baklava", Cuisine = Mideast, Kind = "dessert", RestaurantOnly = true, Uses = new[] { BaklavaBox } },
            new MenuItemDef { Id = Knafeh, Name = "Knafeh", DefaultPrice = 5.0, MinPrice = 2.0, MaxPrice = 14.0, IsDrink = false, RequiresUpgrade = UpKnafeh, RushLabel = "knafeh", Cuisine = Mideast, Kind = "dessert", RestaurantOnly = true, Machine = FurnitureDef.MachineGrill, Uses = new[] { KnafehMix } },
            new MenuItemDef { Id = MintTea, Name = "Mint tea", DefaultPrice = 3.0, MinPrice = 0.5, MaxPrice = 8.0, IsDrink = true, RequiresUpgrade = UpMintTea, RushLabel = "mint tea", Cuisine = Mideast, Kind = "drink", RestaurantOnly = true },
            // menu pack 9: Caf\u00e9 and bakery (docs/specs/packs-9-14-more-dishes.md). All are recipes; the pizza oven does the baking.
            new MenuItemDef { Id = Quiche, Name = "Quiche", DefaultPrice = 9.0, MinPrice = 3.0, MaxPrice = 22.5, IsDrink = false, RequiresUpgrade = UpQuiche, RushLabel = "quiche", Cuisine = Cafe, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineOven, Uses = new[] { ButterPastry, Eggs, Cream, Vegetables }, Vegetarian = true },
            new MenuItemDef { Id = ClubSandwich, Name = "Club sandwich", DefaultPrice = 9.0, MinPrice = 3.0, MaxPrice = 22.5, IsDrink = false, RequiresUpgrade = UpClubSandwich, RushLabel = "club sandwiches", Cuisine = Cafe, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineGrill, Uses = new[] { Baguette, Chicken, Pancetta } },
            new MenuItemDef { Id = CheeseBagel, Name = "Cream cheese bagel", DefaultPrice = 6.0, MinPrice = 2.0, MaxPrice = 15.0, IsDrink = false, RequiresUpgrade = UpCheeseBagel, RushLabel = "bagels", Cuisine = Cafe, Kind = "main", RestaurantOnly = true, Uses = new[] { BagelDough, CreamCheese }, Vegetarian = true },
            new MenuItemDef { Id = Croissant, Name = "Croissant", DefaultPrice = 4.0, MinPrice = 1.5, MaxPrice = 10.0, IsDrink = false, RequiresUpgrade = UpCroissant, RushLabel = "croissants", Cuisine = Cafe, Kind = "side", RestaurantOnly = true, Machine = FurnitureDef.MachineOven, Uses = new[] { ButterPastry }, Vegetarian = true },
            new MenuItemDef { Id = Cheesecake, Name = "Cheesecake", DefaultPrice = 6.0, MinPrice = 2.0, MaxPrice = 15.0, IsDrink = false, RequiresUpgrade = UpCheesecake, RushLabel = "cheesecake", Cuisine = Cafe, Kind = "dessert", RestaurantOnly = true, Uses = new[] { CreamCheese, CakeMix, Eggs } },
            new MenuItemDef { Id = Brownie, Name = "Brownie", DefaultPrice = 4.0, MinPrice = 1.5, MaxPrice = 10.0, IsDrink = false, RequiresUpgrade = UpBrownie, RushLabel = "brownies", Cuisine = Cafe, Kind = "dessert", RestaurantOnly = true, Machine = FurnitureDef.MachineOven, Uses = new[] { CakeMix, Eggs } },
            new MenuItemDef { Id = BananaBread, Name = "Banana bread", DefaultPrice = 4.0, MinPrice = 1.5, MaxPrice = 10.0, IsDrink = false, RequiresUpgrade = UpBananaBread, RushLabel = "banana bread", Cuisine = Cafe, Kind = "dessert", RestaurantOnly = true, Machine = FurnitureDef.MachineOven, Uses = new[] { CakeMix } },
            new MenuItemDef { Id = MatchaLatte, Name = "Matcha latte", DefaultPrice = 5.0, MinPrice = 1.5, MaxPrice = 12.5, IsDrink = true, RequiresUpgrade = UpMatchaLatte, RushLabel = "matcha latte", Cuisine = Cafe, Kind = "drink", RestaurantOnly = true },
            // menu pack 10: American diner (docs/specs/packs-9-14-more-dishes.md). Corn dog takes a hot dog from the stand's own stock.
            new MenuItemDef { Id = NanaStew, Name = "Nana's stew", DefaultPrice = 12.0, MinPrice = 4.0, MaxPrice = 30.0, IsDrink = false, RequiresUpgrade = UpNanaStew, RushLabel = "Nana's stew", Cuisine = American, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineGrill, Uses = new[] { StewingBeef, Vegetables, Baguette } },   // step 8.5
            new MenuItemDef { Id = FriedChicken, Name = "Fried chicken", DefaultPrice = 9.0, MinPrice = 3.0, MaxPrice = 22.5, IsDrink = false, RequiresUpgrade = UpFriedChicken, RushLabel = "fried chicken", Cuisine = American, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineFryer, Uses = new[] { Chicken, BatterMix, Vegetables } },
            new MenuItemDef { Id = BbqRibs, Name = "BBQ ribs", DefaultPrice = 14.0, MinPrice = 4.5, MaxPrice = 35.0, IsDrink = false, RequiresUpgrade = UpBbqRibs, RushLabel = "BBQ ribs", Cuisine = American, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineGrill, Uses = new[] { Ribs, Corn, TomatoSauce } },
            new MenuItemDef { Id = Cheesesteak, Name = "Philly cheesesteak", DefaultPrice = 10.0, MinPrice = 3.5, MaxPrice = 25.0, IsDrink = false, RequiresUpgrade = UpCheesesteak, RushLabel = "cheesesteaks", Cuisine = American, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineGrill, Uses = new[] { TacoMeat, Mozzarella, Baguette } },
            new MenuItemDef { Id = Pancakes, Name = "Pancakes", DefaultPrice = 7.0, MinPrice = 2.5, MaxPrice = 17.5, IsDrink = false, RequiresUpgrade = UpPancakes, RushLabel = "pancakes", Cuisine = American, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineGrill, Uses = new[] { BatterMix, Eggs, Cream }, Vegetarian = true },
            new MenuItemDef { Id = CornDog, Name = "Corn dog", DefaultPrice = 5.0, MinPrice = 1.5, MaxPrice = 12.5, IsDrink = false, RequiresUpgrade = UpCornDog, RushLabel = "corn dogs", Cuisine = American, Kind = "side", RestaurantOnly = true, Machine = FurnitureDef.MachineFryer, Uses = new[] { HotDog, BatterMix }, Adds = FoodFlags.Meat | FoodFlags.Gluten },
            new MenuItemDef { Id = MacCheese, Name = "Mac and cheese", DefaultPrice = 5.0, MinPrice = 1.5, MaxPrice = 12.5, IsDrink = false, RequiresUpgrade = UpMacCheese, RushLabel = "mac and cheese", Cuisine = American, Kind = "side", RestaurantOnly = true, Uses = new[] { Macaroni, Cream, Mozzarella }, Vegetarian = true },
            new MenuItemDef { Id = RootBeerFloat, Name = "Root beer float", DefaultPrice = 5.0, MinPrice = 1.5, MaxPrice = 12.5, IsDrink = true, RequiresUpgrade = UpRootBeerFloat, RushLabel = "root beer and ice cream", Cuisine = American, Kind = "drink", RestaurantOnly = true },
            // menu pack 11: Japanese home cooking. Udon comes with the noodle boiler and stock pot; the rest are recipes.
            new MenuItemDef { Id = Udon, Name = "Udon soup", DefaultPrice = 10.0, MinPrice = 3.5, MaxPrice = 25.0, IsDrink = false, RequiresUpgrade = null, RushLabel = "udon soup", Cuisine = Japanese, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineNoodle, AlsoNeeds = FurnitureDef.MachineStockPot, Uses = new[] { UdonNoodles, Broth, Eggs, BokChoy } },
            new MenuItemDef { Id = KatsuCurry, Name = "Katsu curry", DefaultPrice = 11.0, MinPrice = 3.5, MaxPrice = 27.5, IsDrink = false, RequiresUpgrade = UpKatsuCurry, RushLabel = "katsu curry", Cuisine = Japanese, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineFryer, Uses = new[] { Chicken, Panko, JasmineRice, CurrySpices } },
            new MenuItemDef { Id = Okonomiyaki, Name = "Okonomiyaki", DefaultPrice = 9.0, MinPrice = 3.0, MaxPrice = 22.5, IsDrink = false, RequiresUpgrade = UpOkonomiyaki, RushLabel = "okonomiyaki", Cuisine = Japanese, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineGrill, Uses = new[] { TakoyakiMix, PorkBelly, Eggs } },
            new MenuItemDef { Id = Tempura, Name = "Shrimp tempura", DefaultPrice = 8.0, MinPrice = 2.5, MaxPrice = 20.0, IsDrink = false, RequiresUpgrade = UpTempura, RushLabel = "tempura", Cuisine = Japanese, Kind = "side", RestaurantOnly = true, Machine = FurnitureDef.MachineFryer, Uses = new[] { Shrimp, Panko } },
            new MenuItemDef { Id = Takoyaki, Name = "Takoyaki", DefaultPrice = 6.0, MinPrice = 2.0, MaxPrice = 15.0, IsDrink = false, RequiresUpgrade = UpTakoyaki, RushLabel = "takoyaki", Cuisine = Japanese, Kind = "side", RestaurantOnly = true, Machine = FurnitureDef.MachineGrill, Uses = new[] { TakoyakiMix } },
            new MenuItemDef { Id = Onigiri, Name = "Onigiri", DefaultPrice = 4.0, MinPrice = 1.5, MaxPrice = 10.0, IsDrink = false, RequiresUpgrade = UpOnigiri, RushLabel = "onigiri", Cuisine = Japanese, Kind = "side", RestaurantOnly = true, Uses = new[] { JasmineRice, Miso } },
            new MenuItemDef { Id = Taiyaki, Name = "Taiyaki", DefaultPrice = 4.0, MinPrice = 1.5, MaxPrice = 10.0, IsDrink = false, RequiresUpgrade = UpTaiyaki, RushLabel = "taiyaki", Cuisine = Japanese, Kind = "dessert", RestaurantOnly = true, Machine = FurnitureDef.MachineGrill, Uses = new[] { TaiyakiMix } },
            // menu pack 12: Italian and Mexican, part 2. All from a recipe.
            new MenuItemDef { Id = Risotto, Name = "Mushroom risotto", DefaultPrice = 11.0, MinPrice = 3.5, MaxPrice = 27.5, IsDrink = false, RequiresUpgrade = UpRisotto, RushLabel = "mushroom risotto", Cuisine = Italian, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachinePasta, Uses = new[] { Arborio, Cream, Vegetables }, Vegetarian = true },
            new MenuItemDef { Id = Lasagna, Name = "Lasagna", DefaultPrice = 13.0, MinPrice = 4.5, MaxPrice = 32.5, IsDrink = false, RequiresUpgrade = UpLasagna, RushLabel = "lasagna", Cuisine = Italian, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineOven, Uses = new[] { LasagnaSheets, TacoMeat, TomatoSauce, Mozzarella } },
            new MenuItemDef { Id = Arancini, Name = "Arancini", DefaultPrice = 6.0, MinPrice = 2.0, MaxPrice = 15.0, IsDrink = false, RequiresUpgrade = UpArancini, RushLabel = "arancini", Cuisine = Italian, Kind = "side", RestaurantOnly = true, Machine = FurnitureDef.MachineFryer, Uses = new[] { Arborio, Mozzarella }, Vegetarian = true },
            new MenuItemDef { Id = Focaccia, Name = "Focaccia", DefaultPrice = 4.0, MinPrice = 1.5, MaxPrice = 10.0, IsDrink = false, RequiresUpgrade = UpFocaccia, RushLabel = "focaccia", Cuisine = Italian, Kind = "side", RestaurantOnly = true, Machine = FurnitureDef.MachineOven, Uses = new[] { Dough }, Vegetarian = true },
            new MenuItemDef { Id = Affogato, Name = "Affogato", DefaultPrice = 5.0, MinPrice = 1.5, MaxPrice = 12.5, IsDrink = false, RequiresUpgrade = UpAffogato, RushLabel = "gelato", Cuisine = Italian, Kind = "dessert", RestaurantOnly = true, Uses = new[] { Gelato } },
            new MenuItemDef { Id = Pozole, Name = "Pozole", DefaultPrice = 10.0, MinPrice = 3.5, MaxPrice = 25.0, IsDrink = false, RequiresUpgrade = UpPozole, RushLabel = "pozole", Cuisine = Mexican, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineSteamer, Uses = new[] { Hominy, PorkBelly, Tortillas } },
            new MenuItemDef { Id = Tortas, Name = "Torta", DefaultPrice = 9.0, MinPrice = 3.0, MaxPrice = 22.5, IsDrink = false, RequiresUpgrade = UpTortas, RushLabel = "tortas", Cuisine = Mexican, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachinePlancha, Uses = new[] { Baguette, TacoMeat, Avocados } },
            new MenuItemDef { Id = AguaFresca, Name = "Agua fresca", DefaultPrice = 3.0, MinPrice = 1.0, MaxPrice = 7.5, IsDrink = true, RequiresUpgrade = UpAguaFresca, RushLabel = "agua fresca", Cuisine = Mexican, Kind = "drink", RestaurantOnly = true },
            // menu pack 13: Filipino and Chinese, part 2. All from a recipe; bibingka is winter only.
            new MenuItemDef { Id = Longsilog, Name = "Longsilog", DefaultPrice = 8.0, MinPrice = 2.5, MaxPrice = 20.0, IsDrink = false, RequiresUpgrade = UpLongsilog, RushLabel = "longsilog", Cuisine = Filipino, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineWok, Uses = new[] { Longganisa, JasmineRice, Eggs } },
            new MenuItemDef { Id = KareKare, Name = "Kare-kare", DefaultPrice = 12.0, MinPrice = 4.0, MaxPrice = 30.0, IsDrink = false, RequiresUpgrade = UpKareKare, RushLabel = "kare-kare", Cuisine = Filipino, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineWok, Uses = new[] { StewingBeef, PeanutSauce, BokChoy, JasmineRice } },
            new MenuItemDef { Id = UbeCake, Name = "Ube cake", DefaultPrice = 5.0, MinPrice = 1.5, MaxPrice = 12.5, IsDrink = false, RequiresUpgrade = UpUbeCake, RushLabel = "ube cake", Cuisine = Filipino, Kind = "dessert", RestaurantOnly = true, Uses = new[] { UbeCakeBox } },
            new MenuItemDef { Id = Bibingka, Name = "Bibingka", DefaultPrice = 4.0, MinPrice = 1.5, MaxPrice = 10.0, IsDrink = false, RequiresUpgrade = UpBibingka, RushLabel = "bibingka", Cuisine = Filipino, Kind = "dessert", RestaurantOnly = true, Machine = FurnitureDef.MachineOven, Uses = new[] { BibingkaMix, CoconutMilk }, OnlyIn = Season.Winter },
            new MenuItemDef { Id = SweetSourPork, Name = "Sweet and sour pork", DefaultPrice = 10.0, MinPrice = 3.5, MaxPrice = 25.0, IsDrink = false, RequiresUpgrade = UpSweetSourPork, RushLabel = "sweet and sour pork", Cuisine = Chinese, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineWok, Uses = new[] { PorkBelly, SweetSourSauce, JasmineRice } },
            new MenuItemDef { Id = WontonSoup, Name = "Wonton soup", DefaultPrice = 9.0, MinPrice = 3.0, MaxPrice = 22.5, IsDrink = false, RequiresUpgrade = UpWontonSoup, RushLabel = "wonton soup", Cuisine = Chinese, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineBamboo, Uses = new[] { WontonWrappers, PorkBelly, BokChoy } },
            new MenuItemDef { Id = Congee, Name = "Congee", DefaultPrice = 4.0, MinPrice = 1.5, MaxPrice = 10.0, IsDrink = false, RequiresUpgrade = UpCongee, RushLabel = "congee", Cuisine = Chinese, Kind = "side", RestaurantOnly = true, Uses = new[] { JasmineRice, Eggs } },
            // menu pack 14: Pub and Chef, part 2. All from a recipe; the Chef dishes are for guests at a table.
            new MenuItemDef { Id = BangersMash, Name = "Bangers and mash", DefaultPrice = Balance.Pack14.BangersPrice, MinPrice = Balance.Pack14.BangersMin, MaxPrice = Balance.Pack14.BangersMax, IsDrink = false, RequiresUpgrade = UpBangersMash, RushLabel = "bangers and mash", Cuisine = Pub, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineGrill, AlsoNeeds = FurnitureDef.MachineBar, Uses = new[] { Sausages, MashPotatoes } },
            new MenuItemDef { Id = BeefPie, Name = "Beef and ale pie", DefaultPrice = Balance.Pack14.PiePrice, MinPrice = Balance.Pack14.PieMin, MaxPrice = Balance.Pack14.PieMax, IsDrink = false, RequiresUpgrade = UpBeefPie, RushLabel = "beef and ale pie", Cuisine = Pub, Kind = "main", RestaurantOnly = true, Machine = FurnitureDef.MachineOven, AlsoNeeds = FurnitureDef.MachineBar, Uses = new[] { StewingBeef, ButterPastry, Vegetables } },
            new MenuItemDef { Id = LoadedWedges, Name = "Loaded wedges", DefaultPrice = Balance.Pack14.WedgesPrice, MinPrice = Balance.Pack14.WedgesMin, MaxPrice = Balance.Pack14.WedgesMax, IsDrink = false, RequiresUpgrade = UpLoadedWedges, RushLabel = "loaded wedges", Cuisine = Pub, Kind = "side", RestaurantOnly = true, Machine = FurnitureDef.MachineFryer, AlsoNeeds = FurnitureDef.MachineBar, Uses = new[] { MashPotatoes, Pancetta, Mozzarella } },
            new MenuItemDef { Id = Cocktail, Name = "Cocktail", DefaultPrice = Balance.Pack14.CocktailPrice, MinPrice = Balance.Pack14.CocktailMin, MaxPrice = Balance.Pack14.CocktailMax, IsDrink = true, RequiresUpgrade = UpCocktail, RushLabel = "cocktails", Cuisine = Pub, Kind = "drink", RestaurantOnly = true, Machine = FurnitureDef.MachineBar, Alcohol = true },
            new MenuItemDef { Id = DuckConfit, Name = "Duck confit", DefaultPrice = Balance.Pack14.DuckPrice, MinPrice = Balance.Pack14.DuckMin, MaxPrice = Balance.Pack14.DuckMax, IsDrink = false, RequiresUpgrade = UpDuckConfit, RushLabel = "duck confit", Cuisine = Chef, Kind = "main", RestaurantOnly = true, TableOnly = true, MinGroup = Balance.Chef.TableGroupMin, Machine = FurnitureDef.MachineRange, Uses = new[] { Duck, Vegetables, Cream } },
            new MenuItemDef { Id = BeefWellington, Name = "Beef Wellington", DefaultPrice = Balance.Pack14.WellingtonPrice, MinPrice = Balance.Pack14.WellingtonMin, MaxPrice = Balance.Pack14.WellingtonMax, IsDrink = false, RequiresUpgrade = UpWellington, RushLabel = "beef Wellington", Cuisine = Chef, Kind = "main", RestaurantOnly = true, TableOnly = true, MinGroup = Balance.Chef.TableGroupMin, Machine = FurnitureDef.MachineRange, Uses = new[] { PuffBeef, Vegetables } },
            new MenuItemDef { Id = Fondant, Name = "Chocolate fondant", DefaultPrice = Balance.Pack14.FondantPrice, MinPrice = Balance.Pack14.FondantMin, MaxPrice = Balance.Pack14.FondantMax, IsDrink = false, RequiresUpgrade = UpFondant, RushLabel = "chocolate fondant", Cuisine = Chef, Kind = "dessert", RestaurantOnly = true, TableOnly = true, MinGroup = Balance.Chef.TableGroupMin, Machine = FurnitureDef.MachineRange, Uses = new[] { CakeMix, Eggs, Cream } }
        }, PlaceData.After(CityGoods.Items(), TripCatalog.Items()));

        /// <summary>Step 1.1 suppliers. The first four are open from the start; the others open when a chapter is completed.</summary>
        public static readonly SupplierDef[] Suppliers = PlaceData.After(new[]
        {
            new SupplierDef { Id = "bulk",    Name = "Bulk Foods Co.",  UnlockChapters = 0, Delivers = "wholesale food",              Blurb = "Big packs, low prices." },
            new SupplierDef { Id = "butcher", Name = "Local butcher",   UnlockChapters = 0, Delivers = "the butcher's meat",          Blurb = "Small packs of better meat, with steaks, whole chickens and sausages for a restaurant." },
            new SupplierDef { Id = "corner",  Name = "Corner store",    UnlockChapters = 0, Delivers = "6-packs of soda",             Blurb = "Small packs, better soda." },
            new SupplierDef { Id = "farm",    Name = "Farm stand",      UnlockChapters = 0, Delivers = "farm produce",                Blurb = "Fresh potatoes, lemons and premium patties, and vegetables and mashing potatoes for a restaurant." },
            new SupplierDef { Id = "bakery",  Name = "Rosa's Bakery",   UnlockChapters = 1, Delivers = "brioche buns",                Blurb = "Brioche buns make every hot dog and burger better." },
            new SupplierDef { Id = "dairy",   Name = "Dairy co-op",     UnlockChapters = 2, Delivers = "cheese and milk + cocoa",     Blurb = "Cheese for fries and specials, and cocoa for the cocoa pot." },
            new SupplierDef { Id = "roaster", Name = "Coffee roaster",  UnlockChapters = 3, Delivers = "coffee beans and cold brew",  Blurb = "Beans and cold brew for the espresso machine." },
            new SupplierDef { Id = SupMarket, Name = "Seasonal market", UnlockChapters = 4, Delivers = "summer berries and autumn pumpkins", Blurb = "What's in season: berries in summer, pumpkins in autumn." },
            new SupplierDef { Id = Balance.CashCarry.Supplier, Name = "Cash & Carry", UnlockChapters = 0, Delivers = "wholesale packs", Blurb = "Huge packs at the lowest prices. Standard quality only.", NeedsRestaurant = true },   // step 3.6
            new SupplierDef { Id = SupDeli,    Name = "Italian deli", UnlockChapters = 3, Delivers = "Italian groceries", Blurb = "Dough, mozzarella, sauces, pasta, lasagna sheets, risotto rice and gelato for the pizza oven and pasta cooker.", NeedsRestaurant = true },   // step 3.7
            new SupplierDef { Id = SupMercado, Name = "Mercado",      UnlockChapters = 3, Delivers = "Mexican groceries", Blurb = "Tortillas, meat, avocados, rice, beans and hominy for the plancha and steamer.", NeedsRestaurant = true },
            new SupplierDef { Id = SupSariSari, Name = "Sari-sari grocer", UnlockChapters = 3, Delivers = "Filipino groceries", Blurb = "Chicken, pork belly, rice, noodles, wrappers, longganisa and cakes for the wok burner and more.", NeedsRestaurant = true },   // menu pack 2
            new SupplierDef { Id = SupAsian, Name = "Asian grocer", UnlockChapters = 3, Delivers = "Chinese, Japanese, Thai and Vietnamese groceries", Blurb = "Noodles, wrappers, tofu, duck, bao buns and sweet and sour sauce for the wok burner and bamboo steamer. Ramen noodles, udon, miso, gyoza, mochi, breadcrumbs and takoyaki and taiyaki batter for Japanese food. Rice noodles, shrimp, curry paste, coconut milk and fruit for Thai food. Rice paper, herbs, pancake batter and coffee for Vietnamese food.", NeedsRestaurant = true },   // menu pack 3
            new SupplierDef { Id = SupKorean, Name = "Korean market", UnlockChapters = 3, Delivers = "Korean groceries", Blurb = "Kimchi, marinated beef, rice cakes and gochujang for the Korean grill, wok burner and fryer.", NeedsRestaurant = true },   // menu pack 4
            new SupplierDef { Id = SupSpice, Name = "Spice merchant", UnlockChapters = 3, Delivers = "Indian groceries", Blurb = "Spices, lentils, basmati rice, paneer and naan dough for the tandoor and fryer.", NeedsRestaurant = true },   // menu pack 5
            new SupplierDef { Id = SupBrewery, Name = "Brewery", UnlockChapters = 4, Delivers = "beer and cider", Blurb = "Kegs and cider for the beer taps.", NeedsRestaurant = true, NeedsUpgrade = UpLicence },   // step 4.8
            new SupplierDef { Id = SupFish, Name = "Fishmonger", UnlockChapters = 4, Delivers = "fresh white fish", Blurb = "White fish fillets for fish & chips.", NeedsRestaurant = true },   // step 4.8
            new SupplierDef { Id = SupImport, Name = "Specialty importer", UnlockChapters = Balance.Import.UnlockChapters, Delivers = "Wagyu patties, steaks, wine, cocktails and craft sodas", Blurb = "Expensive and excellent. For menus with premium prices.", NeedsRestaurant = true },   // step 5.2
            new SupplierDef { Id = SupMedit, Name = "Mediterranean importer", UnlockChapters = 3, Delivers = "Middle Eastern groceries", Blurb = "Flatbread, chickpea mix, tahini, lamb and sweets for the vertical rotisserie, grill and fryer.", NeedsRestaurant = true }   // menu pack 8
        }, CityGoods.Suppliers());

        /// <summary>Extras: ingredients that lift the quality of the food they go on while they are in stock.</summary>
        public static readonly ExtraDef[] Extras =
        {
            new ExtraDef { Id = Buns,   Name = "Brioche buns", SupplierId = "bakery", Boosts = new[] { HotDog, Burger },                   QualityBonus = Balance.Suppliers.ExtraQualityBonus, Hint = "+0.5 quality on hot dogs and burgers", Has = FoodFlags.Gluten },
            new ExtraDef { Id = Cheese, Name = "Cheese",       SupplierId = "dairy",  Boosts = new[] { Fries, SpecialDog, SpecialFries },  QualityBonus = Balance.Suppliers.ExtraQualityBonus, Hint = "+0.5 quality on fries and day-old specials", Has = FoodFlags.Dairy }
        };

        /// <summary>Step 3.7: what the Italian and Mexican dishes are made of (one portion of each per dish).</summary>
        public static readonly IngredientDef[] Ingredients = PlaceData.After(new[]
        {
            new IngredientDef { Id = Dough, Name = "Pizza dough", PluralName = "pizza dough", Group = "C", Has = FoodFlags.Gluten },
            new IngredientDef { Id = Mozzarella, Name = "Mozzarella", PluralName = "mozzarella", Group = "E", Has = FoodFlags.Dairy },
            new IngredientDef { Id = TomatoSauce, Name = "Tomato sauce", PluralName = "tomato sauce", Group = "G" },
            new IngredientDef { Id = Pepperoni, Name = "Pepperoni", PluralName = "pepperoni", Group = "G", Has = FoodFlags.Meat },
            new IngredientDef { Id = Pasta, Name = "Dried spaghetti", PluralName = "dried spaghetti", Group = "H", Has = FoodFlags.Gluten },
            new IngredientDef { Id = Mascarpone, Name = "Mascarpone + ladyfingers", PluralName = "mascarpone + ladyfingers", Group = "E", Has = FoodFlags.Dairy | FoodFlags.Egg | FoodFlags.Gluten },
            new IngredientDef { Id = Tortillas, Name = "Tortillas", PluralName = "tortillas", Group = "G" },
            new IngredientDef { Id = TacoMeat, Name = "Taco meat", PluralName = "taco meat", Group = "D", Has = FoodFlags.Meat },
            new IngredientDef { Id = Avocados, Name = "Avocados", PluralName = "avocados", Group = "F" },
            new IngredientDef { Id = RiceBeans, Name = "Rice and beans", PluralName = "rice and beans", Group = "H" },
            new IngredientDef { Id = ChurroMix, Name = "Churro dough", PluralName = "churro dough", Group = "G", Has = FoodFlags.Gluten },
            // menu pack 1
            new IngredientDef { Id = Pancetta, Name = "Pancetta", PluralName = "pancetta", Group = "D", Has = FoodFlags.Meat },
            new IngredientDef { Id = Cream, Name = "Cream", PluralName = "cream", Group = "E", Has = FoodFlags.Dairy },
            new IngredientDef { Id = Masa, Name = "Masa (corn dough)", PluralName = "masa", Group = "H" },
            new IngredientDef { Id = Corn, Name = "Corn cobs", PluralName = "corn cobs", Group = "F" },
            new IngredientDef { Id = TresLechesCake, Name = "Tres leches cake", PluralName = "tres leches cake", Group = "E", Has = FoodFlags.Dairy | FoodFlags.Egg | FoodFlags.Gluten },
            // menu pack 2
            new IngredientDef { Id = Chicken, Name = "Chicken thighs", PluralName = "chicken thighs", Group = "D", Has = FoodFlags.Meat },
            new IngredientDef { Id = PorkBelly, Name = "Pork belly", PluralName = "pork belly", Group = "D", Has = FoodFlags.Meat },
            new IngredientDef { Id = JasmineRice, Name = "Jasmine rice", PluralName = "jasmine rice", Group = "H" },
            new IngredientDef { Id = PancitNoodles, Name = "Pancit noodles", PluralName = "pancit noodles", Group = "H", Has = FoodFlags.Gluten },
            new IngredientDef { Id = LumpiaWrappers, Name = "Lumpia wrappers", PluralName = "lumpia wrappers", Group = "G", Has = FoodFlags.Gluten },
            new IngredientDef { Id = Tapa, Name = "Beef tapa", PluralName = "beef tapa", Group = "D", Has = FoodFlags.Meat },
            new IngredientDef { Id = SinigangBase, Name = "Tamarind soup base", PluralName = "tamarind soup base", Group = "G" },
            new IngredientDef { Id = HaloHaloMix, Name = "Halo-halo mix", PluralName = "halo-halo mix", Group = "E", Has = FoodFlags.Dairy },
            // menu pack 3
            new IngredientDef { Id = EggNoodles, Name = "Egg noodles", PluralName = "egg noodles", Group = "H", Has = FoodFlags.Egg | FoodFlags.Gluten },
            new IngredientDef { Id = WontonWrappers, Name = "Wonton wrappers", PluralName = "wonton wrappers", Group = "G", Has = FoodFlags.Gluten },
            new IngredientDef { Id = BokChoy, Name = "Bok choy", PluralName = "bok choy", Group = "F" },
            new IngredientDef { Id = Tofu, Name = "Tofu", PluralName = "tofu", Group = "E" },
            new IngredientDef { Id = Duck, Name = "Roast duck", PluralName = "roast duck", Group = "D", Has = FoodFlags.Meat },
            new IngredientDef { Id = BaoBuns, Name = "Bao buns", PluralName = "bao buns", Group = "G", Has = FoodFlags.Gluten },
            new IngredientDef { Id = EggTartBox, Name = "Egg tarts", PluralName = "egg tarts", Group = "E", Has = FoodFlags.Dairy | FoodFlags.Egg | FoodFlags.Gluten },
            // menu pack 4
            new IngredientDef { Id = Kimchi, Name = "Kimchi", PluralName = "kimchi", Group = "F" },
            new IngredientDef { Id = BulgogiBeef, Name = "Marinated beef", PluralName = "marinated beef", Group = "D", Has = FoodFlags.Meat },
            new IngredientDef { Id = Gochujang, Name = "Gochujang", PluralName = "gochujang", Group = "G", Has = FoodFlags.Gluten },
            new IngredientDef { Id = RiceCakes, Name = "Rice cakes", PluralName = "rice cakes", Group = "G" },
            new IngredientDef { Id = GlassNoodles, Name = "Glass noodles", PluralName = "glass noodles", Group = "H" },
            new IngredientDef { Id = Namul, Name = "Seasoned vegetables", PluralName = "seasoned vegetables", Group = "F" },
            new IngredientDef { Id = BingsuMix, Name = "Bingsu mix", PluralName = "bingsu mix", Group = "E", Has = FoodFlags.Dairy },
            // menu pack 5
            new IngredientDef { Id = CurrySpices, Name = "Curry spices", PluralName = "curry spices", Group = "H" },
            new IngredientDef { Id = Lentils, Name = "Lentils", PluralName = "lentils", Group = "H" },
            new IngredientDef { Id = Basmati, Name = "Basmati rice", PluralName = "basmati rice", Group = "H" },
            new IngredientDef { Id = Paneer, Name = "Paneer", PluralName = "paneer", Group = "E", Has = FoodFlags.Dairy },
            new IngredientDef { Id = NaanDough, Name = "Naan dough", PluralName = "naan dough", Group = "G", Has = FoodFlags.Dairy | FoodFlags.Gluten },
            new IngredientDef { Id = SamosaPastry, Name = "Samosa pastry", PluralName = "samosa pastry", Group = "G", Has = FoodFlags.Gluten },
            new IngredientDef { Id = GulabMix, Name = "Gulab jamun mix", PluralName = "gulab jamun mix", Group = "G", Has = FoodFlags.Dairy | FoodFlags.Gluten },
            // step 4.7
            new IngredientDef { Id = RamenNoodles, Name = "Ramen noodles", PluralName = "ramen noodles", Group = "C", Has = FoodFlags.Gluten },
            new IngredientDef { Id = PorkBones, Name = "Pork bones", PluralName = "pork bones", Group = "D", Has = FoodFlags.Meat },
            new IngredientDef { Id = Broth, Name = "Broth", PluralName = "bowls of broth", Group = "B", Has = FoodFlags.Meat },
            new IngredientDef { Id = Eggs, Name = "Eggs", PluralName = "eggs", Group = "F", Has = FoodFlags.Egg },
            new IngredientDef { Id = Miso, Name = "Miso paste", PluralName = "miso paste", Group = "G", Has = FoodFlags.Gluten },
            new IngredientDef { Id = GyozaBox, Name = "Gyoza", PluralName = "gyoza", Group = "D", Has = FoodFlags.Meat | FoodFlags.Gluten },
            new IngredientDef { Id = MochiBox, Name = "Mochi", PluralName = "mochi", Group = "G" },
            new IngredientDef { Id = ChickenWings, Name = "Chicken wings", PluralName = "portions of wings", Group = "D", Has = FoodFlags.Meat },   // step 4.8
            new IngredientDef { Id = WhiteFish, Name = "White fish", PluralName = "white fish fillets", Group = "D", Has = FoodFlags.Meat },
            new IngredientDef { Id = Steak, Name = "Steak", PluralName = "steaks", Group = "D", Has = FoodFlags.Meat },   // step 5.3
            new IngredientDef { Id = WholeChicken, Name = "Whole chicken", PluralName = "whole chickens", Group = "D", Has = FoodFlags.Meat },
            new IngredientDef { Id = Vegetables, Name = "Vegetables", PluralName = "vegetables", Group = "F" },
            new IngredientDef { Id = BeerKeg, Name = "Beer keg (sealed)", PluralName = "glasses of sealed beer", Group = "H" },
            new IngredientDef { Id = HouseKeg, Name = "House brew keg (sealed)", PluralName = "glasses of sealed house brew", Group = "H" },
            // menu pack 6
            new IngredientDef { Id = RiceNoodles, Name = "Rice noodles", PluralName = "rice noodles", Group = "H" },
            new IngredientDef { Id = Shrimp, Name = "Shrimp", PluralName = "shrimp", Group = "G", Has = FoodFlags.Meat },
            new IngredientDef { Id = ThaiCurryPaste, Name = "Thai curry paste", PluralName = "Thai curry paste", Group = "H" },
            new IngredientDef { Id = CoconutMilk, Name = "Coconut milk", PluralName = "coconut milk", Group = "H" },
            new IngredientDef { Id = StewingBeef, Name = "Stewing beef", PluralName = "stewing beef", Group = "D", Has = FoodFlags.Meat },
            new IngredientDef { Id = PeanutSauce, Name = "Peanut sauce", PluralName = "peanut sauce", Group = "H" },
            new IngredientDef { Id = ThaiHerbs, Name = "Thai herbs", PluralName = "Thai herbs", Group = "F" },
            new IngredientDef { Id = GreenPapaya, Name = "Green papaya", PluralName = "green papaya", Group = "F" },
            new IngredientDef { Id = Mango, Name = "Mango", PluralName = "mangoes", Group = "F" },
            // menu pack 7
            new IngredientDef { Id = RicePaper, Name = "Rice paper", PluralName = "rice paper", Group = "H" },
            new IngredientDef { Id = VietHerbs, Name = "Fresh herbs", PluralName = "fresh herbs", Group = "F" },
            new IngredientDef { Id = BanhXeoBatter, Name = "Crispy pancake batter", PluralName = "crispy pancake batter", Group = "H" },
            new IngredientDef { Id = CheMix, Name = "Ch\u00e8 mix", PluralName = "ch\u00e8 mix", Group = "E" },
            new IngredientDef { Id = BeefBrisket, Name = "Beef brisket", PluralName = "beef brisket", Group = "D", Has = FoodFlags.Meat },
            new IngredientDef { Id = Baguette, Name = "Baguettes", PluralName = "baguettes", Group = "C", Has = FoodFlags.Gluten },
            new IngredientDef { Id = Wagyu, Name = "Wagyu patties", PluralName = "Wagyu patties", Group = "D", Has = FoodFlags.Meat },   // step 5.2
            // menu pack 8
            new IngredientDef { Id = Flatbread, Name = "Flatbread", PluralName = "flatbread", Group = "G", Has = FoodFlags.Gluten },
            new IngredientDef { Id = ChickpeaMix, Name = "Chickpea mix", PluralName = "chickpea mix", Group = "H" },
            new IngredientDef { Id = Tahini, Name = "Tahini", PluralName = "tahini", Group = "H" },
            new IngredientDef { Id = Lamb, Name = "Lamb", PluralName = "lamb", Group = "D", Has = FoodFlags.Meat },
            new IngredientDef { Id = ZaatarCheese, Name = "Cheese and za'atar", PluralName = "cheese and za'atar", Group = "E", Has = FoodFlags.Dairy },
            new IngredientDef { Id = BaklavaBox, Name = "Baklava box", PluralName = "baklava", Group = "G", Has = FoodFlags.Dairy | FoodFlags.Gluten },
            new IngredientDef { Id = KnafehMix, Name = "Knafeh mix", PluralName = "knafeh mix", Group = "E", Has = FoodFlags.Dairy | FoodFlags.Gluten },
            // menu pack 9
            new IngredientDef { Id = ButterPastry, Name = "Butter pastry (frozen)", PluralName = "butter pastry", Group = "G", Has = FoodFlags.Gluten | FoodFlags.Dairy },
            new IngredientDef { Id = BagelDough, Name = "Bagels", PluralName = "bagels", Group = "C", Has = FoodFlags.Gluten },
            new IngredientDef { Id = CakeMix, Name = "Cake and brownie mix", PluralName = "cake and brownie mix", Group = "H", Has = FoodFlags.Gluten | FoodFlags.Egg | FoodFlags.Dairy },
            new IngredientDef { Id = CreamCheese, Name = "Cream cheese", PluralName = "cream cheese", Group = "E", Has = FoodFlags.Dairy },
            // menu pack 10
            new IngredientDef { Id = Ribs, Name = "Pork ribs", PluralName = "pork ribs", Group = "D", Has = FoodFlags.Meat },
            new IngredientDef { Id = Macaroni, Name = "Macaroni", PluralName = "macaroni", Group = "H", Has = FoodFlags.Gluten },
            new IngredientDef { Id = BatterMix, Name = "Pancake and batter mix", PluralName = "batter mix", Group = "H", Has = FoodFlags.Gluten | FoodFlags.Egg | FoodFlags.Dairy },
            // menu pack 11: the takoyaki batter has octopus in it (Meat means meat or fish)
            new IngredientDef { Id = UdonNoodles, Name = "Udon noodles", PluralName = "udon noodles", Group = "C", Has = FoodFlags.Gluten },
            new IngredientDef { Id = Panko, Name = "Breadcrumbs", PluralName = "breadcrumbs", Group = "H", Has = FoodFlags.Gluten },
            new IngredientDef { Id = TakoyakiMix, Name = "Takoyaki batter with octopus", PluralName = "takoyaki batter", Group = "G", Has = FoodFlags.Meat | FoodFlags.Gluten | FoodFlags.Egg },
            new IngredientDef { Id = TaiyakiMix, Name = "Taiyaki batter with red bean", PluralName = "taiyaki batter", Group = "G", Has = FoodFlags.Gluten | FoodFlags.Egg },
            // menu pack 12
            new IngredientDef { Id = LasagnaSheets, Name = "Lasagna sheets", PluralName = "lasagna sheets", Group = "H", Has = FoodFlags.Gluten | FoodFlags.Egg },
            new IngredientDef { Id = Arborio, Name = "Risotto rice", PluralName = "risotto rice", Group = "H" },
            new IngredientDef { Id = Gelato, Name = "Gelato tub", PluralName = "gelato", Group = "G", Has = FoodFlags.Dairy | FoodFlags.Egg },
            new IngredientDef { Id = Hominy, Name = "Hominy corn", PluralName = "hominy", Group = "H" },
            // menu pack 13
            new IngredientDef { Id = Longganisa, Name = "Longganisa sausages", PluralName = "longganisa", Group = "D", Has = FoodFlags.Meat },
            new IngredientDef { Id = BibingkaMix, Name = "Bibingka mix", PluralName = "bibingka mix", Group = "H", Has = FoodFlags.Egg | FoodFlags.Dairy },
            new IngredientDef { Id = UbeCakeBox, Name = "Ube cake", PluralName = "ube cake", Group = "E", Has = FoodFlags.Gluten | FoodFlags.Dairy | FoodFlags.Egg },
            new IngredientDef { Id = SweetSourSauce, Name = "Sweet and sour sauce", PluralName = "sweet and sour sauce", Group = "G" },
            // menu pack 14
            new IngredientDef { Id = Sausages, Name = "Butcher sausages", PluralName = "butcher sausages", Group = "D", Has = FoodFlags.Meat | FoodFlags.Gluten },
            new IngredientDef { Id = MashPotatoes, Name = "Mashing potatoes", PluralName = "mashing potatoes", Group = "F" },
            new IngredientDef { Id = PuffBeef, Name = "Beef fillet in pastry", PluralName = "beef fillets in pastry", Group = "D", Has = FoodFlags.Meat | FoodFlags.Gluten | FoodFlags.Dairy }
        }, CityGoods.Ingredients());

        /// <summary>RULES §4 supplier packs (overnight order).</summary>
        public static readonly ProductDef[] Products = PlaceData.After(new[]
        {
            new ProductDef { Id = "bulk_hotdog", Short = "hot dogs",     ItemId = HotDog,   Name = "Wholesale hot-dog pack", Supplier = "Bulk Foods Co.", SupplierId = "bulk", Portions = 24, PackPrice = 30, Quality = 3 },
            new ProductDef { Id = "butcher_hotdog", Short = "hot dogs",  ItemId = HotDog,   Name = "Butcher's hot-dog pack", Supplier = "Local butcher", SupplierId = "butcher", Portions = 8,  PackPrice = 18, Quality = 5 },
            new ProductDef { Id = "bulk_soda", Short = "soda",       ItemId = Soda,     Name = "Soda case",              Supplier = "Bulk Foods Co.", SupplierId = "bulk", Portions = 24, PackPrice = 14, Quality = 3 },
            new ProductDef { Id = "corner_soda", Short = "soda",     ItemId = Soda,     Name = "Soda 6-pack",            Supplier = "Corner store", SupplierId = "corner", Portions = 6,  PackPrice = 5,  Quality = 4 },
            new ProductDef { Id = "bulk_fries", Short = "frozen fries",      ItemId = Fries,    Name = "Frozen fries bag",       Supplier = "Bulk Foods Co.", SupplierId = "bulk", Portions = 30, PackPrice = 15, Quality = 3 },
            new ProductDef { Id = "farm_fries", Short = "potatoes",      ItemId = Fries,    Name = "Hand-cut potatoes",      Supplier = "Farm stand", SupplierId = "farm", Portions = 12, PackPrice = 10, Quality = 5 },
            new ProductDef { Id = "butcher_burger", Short = "patties",  ItemId = Burger,   Name = "Beef patties + buns",    Supplier = "Local butcher", SupplierId = "butcher", Portions = 12, PackPrice = 18, Quality = 3 },
            new ProductDef { Id = "farm_burger", Short = "patties",     ItemId = Burger,   Name = "Premium patties",        Supplier = "Farm stand", SupplierId = "farm", Portions = 10, PackPrice = 20, Quality = 5 },
            new ProductDef { Id = "farm_lemons", Short = "lemons",     ItemId = Lemonade, Name = "Lemons + sugar",         Supplier = "Farm stand", SupplierId = "farm", Portions = 24, PackPrice = 9,  Quality = 4 },
            new ProductDef { Id = "bakery_buns", Short = "brioche buns",       ItemId = Buns,        Name = "Brioche buns",           Supplier = "Rosa's Bakery",  SupplierId = "bakery",  Portions = 20, PackPrice = 6,  Quality = 5 },
            new ProductDef { Id = "dairy_cheese", Short = "cheese",      ItemId = Cheese,      Name = "Cheese slices",          Supplier = "Dairy co-op",    SupplierId = "dairy",   Portions = 30, PackPrice = 15, Quality = 4 },
            new ProductDef { Id = "dairy_cocoa", Short = "cocoa",       ItemId = Cocoa,       Name = "Milk + cocoa",           Supplier = "Dairy co-op",    SupplierId = "dairy",   Portions = 20, PackPrice = 12, Quality = 4 },
            new ProductDef { Id = "roaster_beans", Short = "coffee beans",     ItemId = Coffee,      Name = "Coffee beans",           Supplier = "Coffee roaster", SupplierId = "roaster", Portions = 30, PackPrice = 18, Quality = 4 },
            new ProductDef { Id = "roaster_coldbrew", Short = "cold brew",  ItemId = IcedCoffee,  Name = "Cold brew",              Supplier = "Coffee roaster", SupplierId = "roaster", Portions = 20, PackPrice = 20, Quality = 5 },
            // step 1.2 seasonal stock: only for deliveries in its season
            new ProductDef { Id = "farm_herbs", Short = "spring herbs",        ItemId = HerbFries,       Name = "Fresh spring herbs",     Supplier = "Farm stand",      SupplierId = "farm",    Portions = 20, PackPrice = 8,  Quality = 5, OnlyIn = Season.Spring },
            new ProductDef { Id = "market_berries", Short = "berries",    ItemId = BerryTea,        Name = "Summer berries + tea",   Supplier = "Seasonal market", SupplierId = SupMarket, Portions = 20, PackPrice = 12, Quality = 5, OnlyIn = Season.Summer },
            new ProductDef { Id = "market_pumpkin", Short = "pumpkin spice",    ItemId = PumpkinLemonade, Name = "Pumpkin spice + lemons", Supplier = "Seasonal market", SupplierId = SupMarket, Portions = 20, PackPrice = 12, Quality = 5, OnlyIn = Season.Autumn },
            new ProductDef { Id = "dairy_peppermint", Short = "peppermint cocoa mix",  ItemId = PeppermintCocoa, Name = "Peppermint cocoa mix",   Supplier = "Dairy co-op",     SupplierId = "dairy",   Portions = 20, PackPrice = 14, Quality = 5, OnlyIn = Season.Winter },
            // step 3.6: Cash & Carry
            new ProductDef { Id = "cc_hotdog", Short = "hot dogs", ItemId = HotDog, Name = "Big hot-dog pack", Supplier = "Cash & Carry", SupplierId = Balance.CashCarry.Supplier, Portions = Balance.CashCarry.HotDogPortions, PackPrice = Balance.CashCarry.HotDogPrice, Quality = Balance.CashCarry.Quality },
            new ProductDef { Id = "cc_burger", Short = "patties", ItemId = Burger, Name = "Patties + buns box", Supplier = "Cash & Carry", SupplierId = Balance.CashCarry.Supplier, Portions = Balance.CashCarry.BurgerPortions, PackPrice = Balance.CashCarry.BurgerPrice, Quality = Balance.CashCarry.Quality },
            new ProductDef { Id = "cc_fries", Short = "frozen fries", ItemId = Fries, Name = "Big fries sack", Supplier = "Cash & Carry", SupplierId = Balance.CashCarry.Supplier, Portions = Balance.CashCarry.FriesPortions, PackPrice = Balance.CashCarry.FriesPrice, Quality = Balance.CashCarry.Quality },
            new ProductDef { Id = "cc_soda", Short = "soda", ItemId = Soda, Name = "Big soda case", Supplier = "Cash & Carry", SupplierId = Balance.CashCarry.Supplier, Portions = Balance.CashCarry.SodaPortions, PackPrice = Balance.CashCarry.SodaPrice, Quality = Balance.CashCarry.Quality },
            // step 3.7: Italian and Mexican ingredients
            new ProductDef { Id = "deli_dough", Short = "pizza dough", ItemId = Dough, Name = "Pizza dough balls", Supplier = "Italian deli", SupplierId = "deli", Portions = 20, PackPrice = 16, Quality = 4 },
            new ProductDef { Id = "deli_mozzarella", Short = "mozzarella", ItemId = Mozzarella, Name = "Mozzarella", Supplier = "Italian deli", SupplierId = "deli", Portions = 20, PackPrice = 18, Quality = 4 },
            new ProductDef { Id = "dairy_mozzarella", Short = "mozzarella", ItemId = Mozzarella, Name = "Fresh mozzarella", Supplier = "Dairy co-op", SupplierId = "dairy", Portions = 15, PackPrice = 18, Quality = 5, RestaurantOnly = true },
            new ProductDef { Id = "deli_sauce", Short = "tomato sauce", ItemId = TomatoSauce, Name = "Tomato sauce", Supplier = "Italian deli", SupplierId = "deli", Portions = 30, PackPrice = 12, Quality = 4 },
            new ProductDef { Id = "deli_pepperoni", Short = "pepperoni", ItemId = Pepperoni, Name = "Sliced pepperoni", Supplier = "Italian deli", SupplierId = "deli", Portions = 30, PackPrice = 15, Quality = 4 },
            new ProductDef { Id = "deli_pasta", Short = "dried spaghetti", ItemId = Pasta, Name = "Dried spaghetti", Supplier = "Italian deli", SupplierId = "deli", Portions = 30, PackPrice = 21, Quality = 4 },
            new ProductDef { Id = "deli_mascarpone", Short = "mascarpone", ItemId = Mascarpone, Name = "Mascarpone + ladyfingers", Supplier = "Italian deli", SupplierId = "deli", Portions = 12, PackPrice = 18, Quality = 5 },
            new ProductDef { Id = "mercado_tortillas", Short = "tortillas", ItemId = Tortillas, Name = "Tortillas", Supplier = "Mercado", SupplierId = "mercado", Portions = 40, PackPrice = 10, Quality = 4 },
            new ProductDef { Id = "mercado_pork", Short = "taco meat", ItemId = TacoMeat, Name = "Marinated pork", Supplier = "Mercado", SupplierId = "mercado", Portions = 24, PackPrice = 19, Quality = 4 },
            new ProductDef { Id = "butcher_taco_beef", Short = "taco meat", ItemId = TacoMeat, Name = "Taco beef", Supplier = "Local butcher", SupplierId = "butcher", Portions = 16, PackPrice = 20, Quality = 5, RestaurantOnly = true },
            new ProductDef { Id = "mercado_avocados", Short = "avocados", ItemId = Avocados, Name = "Avocados", Supplier = "Mercado", SupplierId = "mercado", Portions = 20, PackPrice = 14, Quality = 4 },
            new ProductDef { Id = "mercado_rice_beans", Short = "rice and beans", ItemId = RiceBeans, Name = "Rice and beans", Supplier = "Mercado", SupplierId = "mercado", Portions = 30, PackPrice = 9, Quality = 4 },
            new ProductDef { Id = "mercado_churro", Short = "churro dough", ItemId = ChurroMix, Name = "Churro dough", Supplier = "Mercado", SupplierId = "mercado", Portions = 24, PackPrice = 12, Quality = 4 },
            new ProductDef { Id = "mercado_horchata", Short = "horchata mix", ItemId = Horchata, Name = "Horchata mix", Supplier = "Mercado", SupplierId = "mercado", Portions = 24, PackPrice = 10, Quality = 4 },
            // menu pack 1
            new ProductDef { Id = "deli_pancetta", Short = "pancetta", ItemId = Pancetta, Name = "Diced pancetta", Supplier = "Italian deli", SupplierId = "deli", Portions = 20, PackPrice = 18, Quality = 4 },
            new ProductDef { Id = "deli_cream", Short = "cream", ItemId = Cream, Name = "Cream", Supplier = "Italian deli", SupplierId = "deli", Portions = 20, PackPrice = 12, Quality = 4 },
            new ProductDef { Id = "dairy_cream", Short = "cream", ItemId = Cream, Name = "Farm cream", Supplier = "Dairy co-op", SupplierId = "dairy", Portions = 15, PackPrice = 12, Quality = 5, RestaurantOnly = true },
            new ProductDef { Id = "mercado_masa", Short = "masa", ItemId = Masa, Name = "Masa harina", Supplier = "Mercado", SupplierId = "mercado", Portions = 30, PackPrice = 9, Quality = 4 },
            new ProductDef { Id = "mercado_corn", Short = "corn cobs", ItemId = Corn, Name = "Corn cobs", Supplier = "Mercado", SupplierId = "mercado", Portions = 20, PackPrice = 10, Quality = 4 },
            new ProductDef { Id = "mercado_tres_leches", Short = "tres leches cake", ItemId = TresLechesCake, Name = "Tres leches cake (12 slices)", Supplier = "Mercado", SupplierId = "mercado", Portions = 12, PackPrice = 15, Quality = 4 },
            // menu pack 2: the Sari-sari grocer
            new ProductDef { Id = "sarisari_chicken", Short = "chicken thighs", ItemId = Chicken, Name = "Chicken thighs", Supplier = "Sari-sari grocer", SupplierId = SupSariSari, Portions = 20, PackPrice = 16, Quality = 4 },
            new ProductDef { Id = "butcher_chicken", Short = "chicken thighs", ItemId = Chicken, Name = "Free-range chicken", Supplier = "Local butcher", SupplierId = "butcher", Portions = 15, PackPrice = 18, Quality = 5, RestaurantOnly = true },
            new ProductDef { Id = "sarisari_pork_belly", Short = "pork belly", ItemId = PorkBelly, Name = "Pork belly", Supplier = "Sari-sari grocer", SupplierId = SupSariSari, Portions = 20, PackPrice = 22, Quality = 4 },
            new ProductDef { Id = "sarisari_rice", Short = "jasmine rice", ItemId = JasmineRice, Name = "Jasmine rice sack", Supplier = "Sari-sari grocer", SupplierId = SupSariSari, Portions = 30, PackPrice = 10, Quality = 4 },
            new ProductDef { Id = "sarisari_noodles", Short = "pancit noodles", ItemId = PancitNoodles, Name = "Pancit canton noodles", Supplier = "Sari-sari grocer", SupplierId = SupSariSari, Portions = 30, PackPrice = 12, Quality = 4 },
            new ProductDef { Id = "sarisari_wrappers", Short = "lumpia wrappers", ItemId = LumpiaWrappers, Name = "Lumpia wrappers", Supplier = "Sari-sari grocer", SupplierId = SupSariSari, Portions = 30, PackPrice = 12, Quality = 4 },
            new ProductDef { Id = "sarisari_tapa", Short = "beef tapa", ItemId = Tapa, Name = "Marinated beef tapa", Supplier = "Sari-sari grocer", SupplierId = SupSariSari, Portions = 20, PackPrice = 20, Quality = 4 },
            new ProductDef { Id = "sarisari_sinigang", Short = "tamarind soup base", ItemId = SinigangBase, Name = "Tamarind soup base", Supplier = "Sari-sari grocer", SupplierId = SupSariSari, Portions = 30, PackPrice = 9, Quality = 4 },
            new ProductDef { Id = "sarisari_halo_halo", Short = "halo-halo mix", ItemId = HaloHaloMix, Name = "Halo-halo mix (ube, beans, milk)", Supplier = "Sari-sari grocer", SupplierId = SupSariSari, Portions = 12, PackPrice = 14, Quality = 4 },
            new ProductDef { Id = "sarisari_calamansi", Short = "calamansi", ItemId = Calamansi, Name = "Calamansi + syrup", Supplier = "Sari-sari grocer", SupplierId = SupSariSari, Portions = 24, PackPrice = 9, Quality = 4 },
            // menu pack 3: the Asian grocer
            new ProductDef { Id = "asian_noodles", Short = "egg noodles", ItemId = EggNoodles, Name = "Egg noodles", Supplier = "Asian grocer", SupplierId = SupAsian, Portions = 30, PackPrice = 12, Quality = 4 },
            new ProductDef { Id = "asian_wrappers", Short = "wonton wrappers", ItemId = WontonWrappers, Name = "Wonton wrappers", Supplier = "Asian grocer", SupplierId = SupAsian, Portions = 30, PackPrice = 10, Quality = 4 },
            new ProductDef { Id = "asian_bok_choy", Short = "bok choy", ItemId = BokChoy, Name = "Bok choy", Supplier = "Asian grocer", SupplierId = SupAsian, Portions = 20, PackPrice = 10, Quality = 4 },
            new ProductDef { Id = "asian_tofu", Short = "tofu", ItemId = Tofu, Name = "Silken tofu", Supplier = "Asian grocer", SupplierId = SupAsian, Portions = 20, PackPrice = 14, Quality = 4 },
            new ProductDef { Id = "asian_duck", Short = "roast duck", ItemId = Duck, Name = "Roast duck (12 plates)", Supplier = "Asian grocer", SupplierId = SupAsian, Portions = 12, PackPrice = 30, Quality = 4 },
            new ProductDef { Id = "asian_bao", Short = "bao buns", ItemId = BaoBuns, Name = "Bao buns (frozen)", Supplier = "Asian grocer", SupplierId = SupAsian, Portions = 24, PackPrice = 12, Quality = 4 },
            new ProductDef { Id = "asian_egg_tarts", Short = "egg tarts", ItemId = EggTartBox, Name = "Egg tarts (box of 12)", Supplier = "Asian grocer", SupplierId = SupAsian, Portions = 12, PackPrice = 14, Quality = 4 },
            new ProductDef { Id = "asian_jasmine_tea", Short = "jasmine tea", ItemId = JasmineTea, Name = "Jasmine tea leaves", Supplier = "Asian grocer", SupplierId = SupAsian, Portions = 30, PackPrice = 10, Quality = 4 },
            new ProductDef { Id = "asian_rice", Short = "jasmine rice", ItemId = JasmineRice, Name = "Jasmine rice sack", Supplier = "Asian grocer", SupplierId = SupAsian, Portions = 30, PackPrice = 10, Quality = 4 },
            new ProductDef { Id = "asian_pork_belly", Short = "pork belly", ItemId = PorkBelly, Name = "Pork belly", Supplier = "Asian grocer", SupplierId = SupAsian, Portions = 20, PackPrice = 22, Quality = 4 },
            new ProductDef { Id = "asian_chicken", Short = "chicken thighs", ItemId = Chicken, Name = "Chicken thighs", Supplier = "Asian grocer", SupplierId = SupAsian, Portions = 20, PackPrice = 16, Quality = 4 },
            // menu pack 4: the Korean market
            new ProductDef { Id = "korean_kimchi", Short = "kimchi", ItemId = Kimchi, Name = "Kimchi tub", Supplier = "Korean market", SupplierId = SupKorean, Portions = 30, PackPrice = 14, Quality = 4 },
            new ProductDef { Id = "korean_beef", Short = "marinated beef", ItemId = BulgogiBeef, Name = "Marinated beef slices", Supplier = "Korean market", SupplierId = SupKorean, Portions = 20, PackPrice = 28, Quality = 4 },
            new ProductDef { Id = "korean_gochujang", Short = "gochujang", ItemId = Gochujang, Name = "Gochujang chili paste", Supplier = "Korean market", SupplierId = SupKorean, Portions = 30, PackPrice = 10, Quality = 4 },
            new ProductDef { Id = "korean_rice_cakes", Short = "rice cakes", ItemId = RiceCakes, Name = "Rice cakes", Supplier = "Korean market", SupplierId = SupKorean, Portions = 30, PackPrice = 12, Quality = 4 },
            new ProductDef { Id = "korean_glass_noodles", Short = "glass noodles", ItemId = GlassNoodles, Name = "Sweet potato glass noodles", Supplier = "Korean market", SupplierId = SupKorean, Portions = 30, PackPrice = 15, Quality = 4 },
            new ProductDef { Id = "korean_namul", Short = "seasoned vegetables", ItemId = Namul, Name = "Seasoned vegetables (namul)", Supplier = "Korean market", SupplierId = SupKorean, Portions = 24, PackPrice = 12, Quality = 4 },
            new ProductDef { Id = "korean_bingsu", Short = "bingsu mix", ItemId = BingsuMix, Name = "Bingsu mix (red bean, milk, fruit)", Supplier = "Korean market", SupplierId = SupKorean, Portions = 12, PackPrice = 16, Quality = 4 },
            new ProductDef { Id = "korean_barley_tea", Short = "barley tea", ItemId = BarleyTea, Name = "Roasted barley tea", Supplier = "Korean market", SupplierId = SupKorean, Portions = 30, PackPrice = 10, Quality = 4 },
            new ProductDef { Id = "korean_rice", Short = "jasmine rice", ItemId = JasmineRice, Name = "Rice sack", Supplier = "Korean market", SupplierId = SupKorean, Portions = 30, PackPrice = 10, Quality = 4 },
            new ProductDef { Id = "korean_pork_belly", Short = "pork belly", ItemId = PorkBelly, Name = "Pork belly slices", Supplier = "Korean market", SupplierId = SupKorean, Portions = 20, PackPrice = 22, Quality = 4 },
            new ProductDef { Id = "korean_chicken", Short = "chicken thighs", ItemId = Chicken, Name = "Chicken thighs", Supplier = "Korean market", SupplierId = SupKorean, Portions = 20, PackPrice = 16, Quality = 4 },
            // menu pack 5: the Spice merchant
            new ProductDef { Id = "spice_curry", Short = "curry spices", ItemId = CurrySpices, Name = "Curry spice blend", Supplier = "Spice merchant", SupplierId = SupSpice, Portions = 40, PackPrice = 12, Quality = 4 },
            new ProductDef { Id = "spice_lentils", Short = "lentils", ItemId = Lentils, Name = "Red lentils", Supplier = "Spice merchant", SupplierId = SupSpice, Portions = 30, PackPrice = 10, Quality = 4 },
            new ProductDef { Id = "spice_basmati", Short = "basmati rice", ItemId = Basmati, Name = "Basmati rice sack", Supplier = "Spice merchant", SupplierId = SupSpice, Portions = 30, PackPrice = 11, Quality = 4 },
            new ProductDef { Id = "spice_paneer", Short = "paneer", ItemId = Paneer, Name = "Paneer block", Supplier = "Spice merchant", SupplierId = SupSpice, Portions = 20, PackPrice = 20, Quality = 4 },
            new ProductDef { Id = "spice_naan", Short = "naan dough", ItemId = NaanDough, Name = "Naan dough balls", Supplier = "Spice merchant", SupplierId = SupSpice, Portions = 30, PackPrice = 12, Quality = 4 },
            new ProductDef { Id = "spice_samosa", Short = "samosa pastry", ItemId = SamosaPastry, Name = "Samosa pastry sheets", Supplier = "Spice merchant", SupplierId = SupSpice, Portions = 30, PackPrice = 15, Quality = 4 },
            new ProductDef { Id = "spice_gulab", Short = "gulab jamun mix", ItemId = GulabMix, Name = "Gulab jamun mix", Supplier = "Spice merchant", SupplierId = SupSpice, Portions = 20, PackPrice = 16, Quality = 4 },
            new ProductDef { Id = "spice_lassi", Short = "mango lassi", ItemId = MangoLassi, Name = "Mango lassi", Supplier = "Spice merchant", SupplierId = SupSpice, Portions = 20, PackPrice = 15, Quality = 4 },
            new ProductDef { Id = "spice_chai", Short = "masala chai", ItemId = MasalaChai, Name = "Masala chai blend", Supplier = "Spice merchant", SupplierId = SupSpice, Portions = 30, PackPrice = 10, Quality = 4 },
            new ProductDef { Id = "spice_chicken", Short = "chicken thighs", ItemId = Chicken, Name = "Chicken thighs", Supplier = "Spice merchant", SupplierId = SupSpice, Portions = 20, PackPrice = 16, Quality = 4 },
            // step 4.7: Japanese groceries (broth has no product: it is made in the stock pot)
            new ProductDef { Id = "asian_ramen", Short = "ramen noodles", ItemId = RamenNoodles, Name = "Fresh ramen noodles", Supplier = "Asian grocer", SupplierId = SupAsian, Portions = 20, PackPrice = 12, Quality = 4 },
            new ProductDef { Id = "butcher_bones", Short = "pork bones", ItemId = PorkBones, Name = "Pork bones", Supplier = "Local butcher", SupplierId = "butcher", Portions = 30, PackPrice = 9, Quality = 4, RestaurantOnly = true },
            new ProductDef { Id = "farm_eggs", Short = "eggs", ItemId = Eggs, Name = "Farm eggs", Supplier = "Farm stand", SupplierId = "farm", Portions = 30, PackPrice = 9, Quality = 5, RestaurantOnly = true },
            new ProductDef { Id = "asian_miso", Short = "miso paste", ItemId = Miso, Name = "Miso paste", Supplier = "Asian grocer", SupplierId = SupAsian, Portions = 40, PackPrice = 10, Quality = 4 },
            new ProductDef { Id = "asian_gyoza", Short = "gyoza", ItemId = GyozaBox, Name = "Gyoza (frozen)", Supplier = "Asian grocer", SupplierId = SupAsian, Portions = 24, PackPrice = 24, Quality = 4 },
            new ProductDef { Id = "asian_mochi", Short = "mochi", ItemId = MochiBox, Name = "Mochi (box of 20)", Supplier = "Asian grocer", SupplierId = SupAsian, Portions = 20, PackPrice = 18, Quality = 4 },
            new ProductDef { Id = "asian_green_tea", Short = "green tea", ItemId = GreenTea, Name = "Iced green tea", Supplier = "Asian grocer", SupplierId = SupAsian, Portions = 30, PackPrice = 10, Quality = 4 },
            // step 4.8: pub
            new ProductDef { Id = "butcher_wings", Short = "chicken wings", ItemId = ChickenWings, Name = "Chicken wings", Supplier = "Local butcher", SupplierId = "butcher", Portions = 24, PackPrice = 48, Quality = 4, RestaurantOnly = true },
            new ProductDef { Id = "fish_white", Short = "white fish", ItemId = WhiteFish, Name = "White fish fillets", Supplier = "Fishmonger", SupplierId = SupFish, Portions = 20, PackPrice = 56, Quality = 5, RestaurantOnly = true },
            new ProductDef { Id = "brew_beer", Short = "beer keg", ItemId = BeerKeg, Name = "Keg of beer (40 glasses)", Supplier = "Brewery", SupplierId = SupBrewery, Portions = 40, PackPrice = 50, Quality = 4, RestaurantOnly = true },
            new ProductDef { Id = "brew_house", Short = "house brew keg", ItemId = HouseKeg, Name = "Keg of house brew (40 glasses)", Supplier = "Brewery", SupplierId = SupBrewery, Portions = 40, PackPrice = 64, Quality = 4, RestaurantOnly = true },
            new ProductDef { Id = "brew_cider", Short = "cider", ItemId = Cider, Name = "Cider (24 bottles)", Supplier = "Brewery", SupplierId = SupBrewery, Portions = 24, PackPrice = 34, Quality = 4, RestaurantOnly = true },
            // menu pack 6: Thai food from the Asian grocer
            new ProductDef { Id = "asian_rice_noodles", Short = "rice noodles", ItemId = RiceNoodles, Name = "Rice noodles", Supplier = "Asian grocer", SupplierId = SupAsian, Portions = 30, PackPrice = 10, Quality = 4 },
            new ProductDef { Id = "asian_shrimp", Short = "shrimp", ItemId = Shrimp, Name = "Frozen shrimp", Supplier = "Asian grocer", SupplierId = SupAsian, Portions = 20, PackPrice = 24, Quality = 4 },
            new ProductDef { Id = "asian_curry_paste", Short = "curry paste", ItemId = ThaiCurryPaste, Name = "Thai curry paste", Supplier = "Asian grocer", SupplierId = SupAsian, Portions = 40, PackPrice = 12, Quality = 4 },
            new ProductDef { Id = "asian_coconut_milk", Short = "coconut milk", ItemId = CoconutMilk, Name = "Coconut milk", Supplier = "Asian grocer", SupplierId = SupAsian, Portions = 24, PackPrice = 14, Quality = 4 },
            new ProductDef { Id = "asian_beef", Short = "stewing beef", ItemId = StewingBeef, Name = "Stewing beef", Supplier = "Asian grocer", SupplierId = SupAsian, Portions = 20, PackPrice = 34, Quality = 4 },
            new ProductDef { Id = "asian_peanut_sauce", Short = "peanut sauce", ItemId = PeanutSauce, Name = "Peanut sauce", Supplier = "Asian grocer", SupplierId = SupAsian, Portions = 30, PackPrice = 10, Quality = 4 },
            new ProductDef { Id = "asian_thai_herbs", Short = "Thai herbs", ItemId = ThaiHerbs, Name = "Lemongrass, lime and chili", Supplier = "Asian grocer", SupplierId = SupAsian, Portions = 20, PackPrice = 10, Quality = 4 },
            new ProductDef { Id = "asian_papaya", Short = "green papaya", ItemId = GreenPapaya, Name = "Green papaya", Supplier = "Asian grocer", SupplierId = SupAsian, Portions = 20, PackPrice = 12, Quality = 4 },
            new ProductDef { Id = "asian_mango", Short = "mango", ItemId = Mango, Name = "Mango", Supplier = "Asian grocer", SupplierId = SupAsian, Portions = 20, PackPrice = 16, Quality = 4 },
            new ProductDef { Id = "asian_thai_tea", Short = "Thai tea", ItemId = ThaiIcedTea, Name = "Thai tea mix", Supplier = "Asian grocer", SupplierId = SupAsian, Portions = 20, PackPrice = 12, Quality = 4 },
            // menu pack 7: Vietnamese food
            new ProductDef { Id = "asian_rice_paper", Short = "rice paper", ItemId = RicePaper, Name = "Rice paper", Supplier = "Asian grocer", SupplierId = SupAsian, Portions = 40, PackPrice = 10, Quality = 4 },
            new ProductDef { Id = "asian_herbs", Short = "fresh herbs", ItemId = VietHerbs, Name = "Fresh herbs", Supplier = "Asian grocer", SupplierId = SupAsian, Portions = 24, PackPrice = 10, Quality = 4 },
            new ProductDef { Id = "asian_batter", Short = "pancake batter", ItemId = BanhXeoBatter, Name = "Crispy pancake batter", Supplier = "Asian grocer", SupplierId = SupAsian, Portions = 30, PackPrice = 9, Quality = 4 },
            new ProductDef { Id = "asian_che", Short = "ch\u00e8 mix", ItemId = CheMix, Name = "Ch\u00e8 mix", Supplier = "Asian grocer", SupplierId = SupAsian, Portions = 15, PackPrice = 13, Quality = 4 },
            new ProductDef { Id = "butcher_brisket", Short = "brisket", ItemId = BeefBrisket, Name = "Beef brisket", Supplier = "Local butcher", SupplierId = "butcher", Portions = 20, PackPrice = 24, Quality = 4, RestaurantOnly = true },
            new ProductDef { Id = NanaStewPack, Short = "stewing beef", ItemId = StewingBeef, Name = "Stewing beef", Supplier = "Local butcher", SupplierId = "butcher", Portions = 20, PackPrice = 34, Quality = 4, RestaurantOnly = true },   // step 8.5
            new ProductDef { Id = "bakery_baguette", Short = "baguettes", ItemId = Baguette, Name = "Baguettes", Supplier = "Rosa's Bakery", SupplierId = "bakery", Portions = 20, PackPrice = 10, Quality = 5, RestaurantOnly = true },
            new ProductDef { Id = "asian_viet_coffee", Short = "coffee", ItemId = VietCoffee, Name = "Vietnamese coffee", Supplier = "Asian grocer", SupplierId = SupAsian, Portions = 30, PackPrice = 15, Quality = 4 },
            // step 5.2: specialty importer (restaurant only)
            new ProductDef { Id = "import_wagyu", Short = "Wagyu patties", ItemId = Wagyu, Name = "Wagyu patties", Supplier = "Specialty importer", SupplierId = SupImport, Portions = Balance.Import.WagyuPortions, PackPrice = Balance.Import.WagyuPackPrice, Quality = Balance.Import.Quality, RestaurantOnly = true },
            new ProductDef { Id = "import_craft_soda", Short = "craft sodas", ItemId = CraftSoda, Name = "Craft sodas", Supplier = "Specialty importer", SupplierId = SupImport, Portions = Balance.Import.CraftSodaPortions, PackPrice = Balance.Import.CraftSodaPackPrice, Quality = Balance.Import.Quality, RestaurantOnly = true },
            // step 5.3: Chef's kitchen
            new ProductDef { Id = "butcher_steak", Short = "steaks", ItemId = Steak, Name = "Butcher steaks", Supplier = "Local butcher", SupplierId = "butcher", Portions = Balance.Chef.SteakPortions, PackPrice = Balance.Chef.SteakPack, Quality = 4, RestaurantOnly = true },
            new ProductDef { Id = "import_steak", Short = "steaks", ItemId = Steak, Name = "Aged steaks", Supplier = "Specialty importer", SupplierId = SupImport, Portions = Balance.Chef.ImportSteakPortions, PackPrice = Balance.Chef.ImportSteakPack, Quality = Balance.Import.Quality, RestaurantOnly = true },
            new ProductDef { Id = "butcher_whole_chicken", Short = "whole chickens", ItemId = WholeChicken, Name = "Whole chickens", Supplier = "Local butcher", SupplierId = "butcher", Portions = Balance.Chef.ChickenPortions, PackPrice = Balance.Chef.ChickenPack, Quality = 4, RestaurantOnly = true },
            new ProductDef { Id = "farm_vegetables", Short = "vegetables", ItemId = Vegetables, Name = "Farm vegetables", Supplier = "Farm stand", SupplierId = "farm", Portions = Balance.Chef.VegetablePortions, PackPrice = Balance.Chef.VegetablePack, Quality = 5, RestaurantOnly = true },
            new ProductDef { Id = "import_wine", Short = "house wine", ItemId = HouseWine, Name = "House wine (30 glasses)", Supplier = "Specialty importer", SupplierId = SupImport, Portions = Balance.Chef.WineGlasses, PackPrice = Balance.Chef.WinePack, Quality = Balance.Import.Quality, RestaurantOnly = true },
            // menu pack 8: the Mediterranean importer
            new ProductDef { Id = "medit_flatbread", Short = "flatbread", ItemId = Flatbread, Name = "Flatbread stacks", Supplier = "Mediterranean importer", SupplierId = SupMedit, Portions = 30, PackPrice = 9, Quality = 4 },
            new ProductDef { Id = "medit_chickpeas", Short = "chickpea mix", ItemId = ChickpeaMix, Name = "Chickpea mix", Supplier = "Mediterranean importer", SupplierId = SupMedit, Portions = 30, PackPrice = 12, Quality = 4 },
            new ProductDef { Id = "medit_tahini", Short = "tahini", ItemId = Tahini, Name = "Tahini tub", Supplier = "Mediterranean importer", SupplierId = SupMedit, Portions = 40, PackPrice = 12, Quality = 4 },
            new ProductDef { Id = "medit_lamb", Short = "lamb", ItemId = Lamb, Name = "Lamb cuts", Supplier = "Mediterranean importer", SupplierId = SupMedit, Portions = 16, PackPrice = 28, Quality = 4 },
            new ProductDef { Id = "medit_zaatar", Short = "cheese and za'atar", ItemId = ZaatarCheese, Name = "Cheese and za'atar", Supplier = "Mediterranean importer", SupplierId = SupMedit, Portions = 20, PackPrice = 14, Quality = 4 },
            new ProductDef { Id = "medit_baklava", Short = "baklava", ItemId = BaklavaBox, Name = "Baklava box", Supplier = "Mediterranean importer", SupplierId = SupMedit, Portions = 20, PackPrice = 16, Quality = 4 },
            new ProductDef { Id = "medit_knafeh", Short = "knafeh mix", ItemId = KnafehMix, Name = "Knafeh mix", Supplier = "Mediterranean importer", SupplierId = SupMedit, Portions = 12, PackPrice = 14, Quality = 4 },
            new ProductDef { Id = "medit_chicken", Short = "chicken thighs", ItemId = Chicken, Name = "Chicken thighs", Supplier = "Mediterranean importer", SupplierId = SupMedit, Portions = 20, PackPrice = 16, Quality = 4 },
            new ProductDef { Id = "medit_mint_tea", Short = "mint tea", ItemId = MintTea, Name = "Fresh mint tea blend", Supplier = "Mediterranean importer", SupplierId = SupMedit, Portions = 30, PackPrice = 9, Quality = 4 },
            // menu pack 9: from the bakery, dairy and roaster you already have
            new ProductDef { Id = "bakery_pastry", Short = "butter pastry", ItemId = ButterPastry, Name = "Butter pastry (frozen)", Supplier = "Rosa's Bakery", SupplierId = "bakery", Portions = 30, PackPrice = 15, Quality = 5, RestaurantOnly = true },
            new ProductDef { Id = "bakery_bagels", Short = "bagels", ItemId = BagelDough, Name = "Bagels", Supplier = "Rosa's Bakery", SupplierId = "bakery", Portions = 24, PackPrice = 12, Quality = 5, RestaurantOnly = true },
            new ProductDef { Id = "bakery_cake_mix", Short = "cake mix", ItemId = CakeMix, Name = "Cake and brownie mix", Supplier = "Rosa's Bakery", SupplierId = "bakery", Portions = 30, PackPrice = 18, Quality = 5, RestaurantOnly = true },
            new ProductDef { Id = "dairy_cream_cheese", Short = "cream cheese", ItemId = CreamCheese, Name = "Cream cheese", Supplier = "Dairy co-op", SupplierId = "dairy", Portions = 24, PackPrice = 14, Quality = 5, RestaurantOnly = true },
            new ProductDef { Id = "roaster_matcha", Short = "matcha", ItemId = MatchaLatte, Name = "Matcha", Supplier = "Coffee roaster", SupplierId = "roaster", Portions = 25, PackPrice = 18, Quality = 4, RestaurantOnly = true },
            // menu pack 10: from the butcher, Bulk Foods and the corner store
            new ProductDef { Id = "butcher_ribs", Short = "pork ribs", ItemId = Ribs, Name = "Pork ribs", Supplier = "Local butcher", SupplierId = "butcher", Portions = 16, PackPrice = 34, Quality = 4, RestaurantOnly = true },
            new ProductDef { Id = "bulk_macaroni", Short = "macaroni", ItemId = Macaroni, Name = "Macaroni", Supplier = "Bulk Foods Co.", SupplierId = "bulk", Portions = 40, PackPrice = 12, Quality = 3, RestaurantOnly = true },
            new ProductDef { Id = "bulk_batter", Short = "batter mix", ItemId = BatterMix, Name = "Pancake and batter mix", Supplier = "Bulk Foods Co.", SupplierId = "bulk", Portions = 40, PackPrice = 10, Quality = 3, RestaurantOnly = true },
            new ProductDef { Id = "corner_root_beer", Short = "root beer", ItemId = RootBeerFloat, Name = "Root beer and ice cream", Supplier = "Corner store", SupplierId = "corner", Portions = 20, PackPrice = 18, Quality = 4, RestaurantOnly = true },
            // menu pack 11: Japanese home cooking from the Asian grocer
            new ProductDef { Id = "asian_udon", Short = "udon noodles", ItemId = UdonNoodles, Name = "Udon noodles", Supplier = "Asian grocer", SupplierId = SupAsian, Portions = 20, PackPrice = 10, Quality = 4 },
            new ProductDef { Id = "asian_panko", Short = "breadcrumbs", ItemId = Panko, Name = "Breadcrumbs", Supplier = "Asian grocer", SupplierId = SupAsian, Portions = 40, PackPrice = 10, Quality = 4 },
            new ProductDef { Id = "asian_takoyaki", Short = "takoyaki batter", ItemId = TakoyakiMix, Name = "Takoyaki batter with octopus", Supplier = "Asian grocer", SupplierId = SupAsian, Portions = 20, PackPrice = 22, Quality = 4 },
            new ProductDef { Id = "asian_taiyaki", Short = "taiyaki batter", ItemId = TaiyakiMix, Name = "Taiyaki batter with red bean", Supplier = "Asian grocer", SupplierId = SupAsian, Portions = 24, PackPrice = 18, Quality = 4 },
            // menu pack 12
            new ProductDef { Id = "deli_lasagna", Short = "lasagna sheets", ItemId = LasagnaSheets, Name = "Lasagna sheets", Supplier = "Italian deli", SupplierId = SupDeli, Portions = 30, PackPrice = 18, Quality = 4 },
            new ProductDef { Id = "deli_arborio", Short = "risotto rice", ItemId = Arborio, Name = "Risotto rice", Supplier = "Italian deli", SupplierId = SupDeli, Portions = 30, PackPrice = 18, Quality = 4 },
            new ProductDef { Id = "deli_gelato", Short = "gelato", ItemId = Gelato, Name = "Gelato tub", Supplier = "Italian deli", SupplierId = SupDeli, Portions = 24, PackPrice = 20, Quality = 4 },
            new ProductDef { Id = "mercado_hominy", Short = "hominy", ItemId = Hominy, Name = "Hominy corn", Supplier = "Mercado", SupplierId = SupMercado, Portions = 30, PackPrice = 12, Quality = 4 },
            new ProductDef { Id = "mercado_agua", Short = "agua fresca", ItemId = AguaFresca, Name = "Agua fresca", Supplier = "Mercado", SupplierId = SupMercado, Portions = 24, PackPrice = 12, Quality = 4, RestaurantOnly = true },
            // menu pack 13
            new ProductDef { Id = "sarisari_longganisa", Short = "longganisa", ItemId = Longganisa, Name = "Longganisa sausages", Supplier = "Sari-sari grocer", SupplierId = SupSariSari, Portions = 20, PackPrice = 20, Quality = 4 },
            new ProductDef { Id = "sarisari_bibingka", Short = "bibingka mix", ItemId = BibingkaMix, Name = "Bibingka mix", Supplier = "Sari-sari grocer", SupplierId = SupSariSari, Portions = 24, PackPrice = 16, Quality = 4, OnlyIn = Season.Winter },
            new ProductDef { Id = "sarisari_ube_cake", Short = "ube cake", ItemId = UbeCakeBox, Name = "Ube cake", Supplier = "Sari-sari grocer", SupplierId = SupSariSari, Portions = 12, PackPrice = 16, Quality = 4 },
            new ProductDef { Id = "asian_sweet_sour", Short = "sweet and sour sauce", ItemId = SweetSourSauce, Name = "Sweet and sour sauce", Supplier = "Asian grocer", SupplierId = SupAsian, Portions = 30, PackPrice = 10, Quality = 4 },
            // menu pack 14
            new ProductDef { Id = "butcher_sausages", Short = "butcher sausages", ItemId = Sausages, Name = "Butcher sausages", Supplier = "Local butcher", SupplierId = "butcher", Portions = Balance.Pack14.SausagePortions, PackPrice = Balance.Pack14.SausagePack, Quality = 4, RestaurantOnly = true },
            new ProductDef { Id = "farm_mash", Short = "mashing potatoes", ItemId = MashPotatoes, Name = "Mashing potatoes", Supplier = "Farm stand", SupplierId = "farm", Portions = Balance.Pack14.MashPortions, PackPrice = Balance.Pack14.MashPack, Quality = 5, RestaurantOnly = true },
            new ProductDef { Id = "import_cocktails", Short = "cocktails", ItemId = Cocktail, Name = "Cocktail mixers and spirits", Supplier = "Specialty importer", SupplierId = SupImport, Portions = Balance.Pack14.CocktailPortions, PackPrice = Balance.Pack14.CocktailPack, Quality = Balance.Import.Quality, RestaurantOnly = true },
            new ProductDef { Id = "import_wellington", Short = "beef fillets in pastry", ItemId = PuffBeef, Name = "Beef fillet in pastry", Supplier = "Specialty importer", SupplierId = SupImport, Portions = Balance.Pack14.PuffBeefPortions, PackPrice = Balance.Pack14.PuffBeefPack, Quality = Balance.Import.Quality, RestaurantOnly = true }
        }, CityGoods.Products());

        /// <summary>RULES §4 rush deliveries.</summary>
        public static readonly RushDef[] Rush =
        {
            new RushDef { ItemId = HotDog,   Label = "hot dogs", Portions = 12, Price = 30, Quality = 3 },
            new RushDef { ItemId = Soda,     Label = "sodas",    Portions = 12, Price = 14, Quality = 3 },
            new RushDef { ItemId = Fries,    Label = "fries",    Portions = 15, Price = 15, Quality = 3 },
            new RushDef { ItemId = Burger,   Label = "burgers",  Portions = 10, Price = 24, Quality = 3 },
            new RushDef { ItemId = Lemonade, Label = "lemonade", Portions = 12, Price = 10, Quality = 4 },
            new RushDef { ItemId = Cocoa,      Label = "cocoa",       Portions = 10, Price = 9,  Quality = 4 },
            new RushDef { ItemId = Coffee,     Label = "coffee",      Portions = 12, Price = 10, Quality = 4 },
            new RushDef { ItemId = IcedCoffee, Label = "iced coffee", Portions = 10, Price = 14, Quality = 5 }
        };

        /// <summary>RULES §5 upgrades, equipment and recipes.</summary>
        public static readonly UpgradeDef[] Upgrades =
        {
            new UpgradeDef { Id = UpSign,     Name = "Street sign",         Where = "Shop",             Price = 120, IsRecipe = false, Description = "60% of passersby notice it and are 1.6x more likely to stop." },
            new UpgradeDef { Id = UpTable,    Name = "Extra table",         Where = "Shop",             Price = 150, IsRecipe = false, Hidden = true, Description = "+2 seats (4 in total)." },
            new UpgradeDef { Id = UpBin,      Name = "Litter bin",          Where = "Shop",             Price = Balance.Clean.BinPrice, IsRecipe = false, Description = "Guests leaving with food to go make 20% less mess." },
            new UpgradeDef { Id = UpFridge2,  Name = "Second fridge",       Where = "Shop",             Price = Balance.Storage.Fridge2Price, IsRecipe = false, Description = "Room for " + Balance.Storage.Fridge2Portions + " more portions of fresh food." },
            new UpgradeDef { Id = UpLemonade, Name = "Lemonade pitcher",    Where = "Recipes", Price = 75,  IsRecipe = true,  Description = "Adds lemonade. Comes with 12 cups." },
            new UpgradeDef { Id = UpBurger,   Name = "Cheeseburger recipe", Where = "Recipes", Price = 200, IsRecipe = true,  Description = "Adds burgers (uses the grill). Comes with 8 patties. +10% passerby interest." },
            new UpgradeDef { Id = UpFryer,    Name = "Fryer",               Where = "Recipes", Price = 400, IsRecipe = true,  Description = "Adds fries and a Fryer station. Comes with 10 portions. +15% passerby interest." },
            new UpgradeDef { Id = UpCocoaPot, Name = "Cocoa pot",        Where = "Recipes", Price = 120, IsRecipe = true,  Description = "Adds hot cocoa. Comes with 10 cups.", NeedsSupplier = "dairy" },
            new UpgradeDef { Id = UpEspresso, Name = "Espresso machine", Where = "Recipes", Price = 900, IsRecipe = true,  Description = "Adds coffee and iced coffee. Comes with 10 coffees. More early birds and night owls stop.", NeedsSupplier = "roaster" },
            // step 1.2 seasonal recipes: buy any time, sold only in their season
            new UpgradeDef { Id = UpHerbFries,  Name = "Herb fries recipe",       Where = "Recipes",Price = 60, IsRecipe = true, Description = "Spring only. Fresh herbs from the Farm stand on your fries: +0.5 quality, $3.50.", NeedsUpgrade = UpFryer },
            new UpgradeDef { Id = UpBerryTea,   Name = "Berry iced tea recipe",   Where = "Recipes",Price = 40, IsRecipe = true, Description = "Summer only. A cold afternoon favourite, best in a heat wave.", NeedsSupplier = SupMarket },
            new UpgradeDef { Id = UpPumpkin,    Name = "Pumpkin lemonade recipe", Where = "Recipes",Price = 40, IsRecipe = true, Description = "Autumn only. A harvest twist on your lemonade.", NeedsSupplier = SupMarket, NeedsUpgrade = UpLemonade },
            new UpgradeDef { Id = UpPeppermint, Name = "Peppermint cocoa recipe", Where = "Recipes",Price = 50, IsRecipe = true, Description = "Winter only. Hot cocoa with a candy-cane kick, huge on cold evenings.", NeedsSupplier = "dairy", NeedsUpgrade = UpCocoaPot },
            // step 3.7: the signature dishes (the starter dishes come with their machine)
            new UpgradeDef { Id = UpCalzone,    Name = "Calzone recipe",    Where = "Recipes", Price = 200, IsRecipe = true, Description = "Italian. A folded pizza from the pizza oven, $11.", NeedsSupplier = SupDeli },
            new UpgradeDef { Id = UpTiramisu,   Name = "Tiramisu recipe",   Where = "Recipes", Price = 150, IsRecipe = true, Description = "Italian dessert, $5. No machine needed.", NeedsSupplier = SupDeli },
            new UpgradeDef { Id = UpQuesadilla, Name = "Quesadilla recipe", Where = "Recipes", Price = 150, IsRecipe = true, Description = "Mexican. Tortilla and cheese on the plancha, $7.", NeedsSupplier = SupMercado },
            new UpgradeDef { Id = UpChurros,    Name = "Churros recipe",    Where = "Recipes", Price = 150, IsRecipe = true, Description = "Mexican dessert from the fryer, $4.", NeedsSupplier = SupMercado, NeedsUpgrade = UpFryer },
            new UpgradeDef { Id = UpHorchata,   Name = "Horchata recipe",   Where = "Recipes", Price = 40,  IsRecipe = true, Description = "Mexican drink, $3. No machine needed.", NeedsSupplier = SupMercado },
            // menu pack 1: the family recipes need the supplier to count you as a Regular
            new UpgradeDef { Id = UpCarbonara,  Name = "Carbonara recipe",   Where = "Recipes", Price = 200, IsRecipe = true, Description = "Italian. The deli's family recipe: pasta, pancetta and cream from the pasta cooker, $12.", NeedsSupplier = SupDeli, NeedsSupplierLevel = 1 },
            new UpgradeDef { Id = UpMinestrone, Name = "Minestrone recipe",  Where = "Recipes", Price = 100, IsRecipe = true, Description = "Italian. A cheap, filling soup from the pasta cooker, $8.", NeedsSupplier = SupDeli },
            new UpgradeDef { Id = UpBruschetta, Name = "Bruschetta recipe",  Where = "Recipes", Price = 120, IsRecipe = true, Description = "Italian side. Toasted bread and tomato from the pizza oven, $5.", NeedsSupplier = SupDeli },
            new UpgradeDef { Id = UpPannaCotta, Name = "Panna cotta recipe", Where = "Recipes", Price = 150, IsRecipe = true, Description = "Italian dessert, $5. No machine needed.", NeedsSupplier = SupDeli },
            new UpgradeDef { Id = UpEnchiladas, Name = "Enchiladas recipe",  Where = "Recipes", Price = 200, IsRecipe = true, Description = "Mexican. The Mercado's family recipe: rolled tortillas, meat and cheese on the plancha, $10.", NeedsSupplier = SupMercado, NeedsSupplierLevel = 1 },
            new UpgradeDef { Id = UpTamales,    Name = "Tamales recipe",     Where = "Recipes", Price = 150, IsRecipe = true, Description = "Mexican. Corn dough and meat from the steamer, $8.", NeedsSupplier = SupMercado },
            new UpgradeDef { Id = UpElote,      Name = "Elote recipe",       Where = "Recipes", Price = 80,  IsRecipe = true, Description = "Mexican side. Street corn from the plancha, $4.", NeedsSupplier = SupMercado },
            new UpgradeDef { Id = UpGuacamole,  Name = "Guacamole recipe",   Where = "Recipes", Price = 60,  IsRecipe = true, Description = "Mexican side, guacamole and chips, $5. No machine needed.", NeedsSupplier = SupMercado },
            new UpgradeDef { Id = UpTresLeches, Name = "Tres leches recipe", Where = "Recipes", Price = 150, IsRecipe = true, Description = "Mexican dessert, $5. No machine needed.", NeedsSupplier = SupMercado },
            // menu pack 2: Filipino signatures (chicken adobo, pancit, lumpia and garlic rice come with the wok burner)
            new UpgradeDef { Id = UpLechonKawali, Name = "Lechon kawali recipe", Where = "Recipes", Price = 200, IsRecipe = true, Description = "Filipino. The sari-sari grocer's family recipe: crispy fried pork belly with rice from the wok burner, $12.", NeedsSupplier = SupSariSari, NeedsSupplierLevel = 1 },
            new UpgradeDef { Id = UpSisig,        Name = "Sisig recipe",         Where = "Recipes", Price = 150, IsRecipe = true, Description = "Filipino. Sizzling chopped pork from the wok burner, a late-night favourite, $10.", NeedsSupplier = SupSariSari },
            new UpgradeDef { Id = UpSinigang,     Name = "Sinigang recipe",      Where = "Recipes", Price = 150, IsRecipe = true, Description = "Filipino. Sour tamarind soup with pork, from the wok burner, $9.", NeedsSupplier = SupSariSari },
            new UpgradeDef { Id = UpTapsilog,     Name = "Tapsilog recipe",      Where = "Recipes", Price = 120, IsRecipe = true, Description = "Filipino. Beef tapa with garlic rice and egg, from the wok burner, $8. Brings extra guests from 06:00 to 10:00; fewer want it later.", NeedsSupplier = SupSariSari },
            new UpgradeDef { Id = UpHaloHalo,     Name = "Halo-halo recipe",     Where = "Recipes", Price = 150, IsRecipe = true, Description = "Filipino dessert: shaved ice, ube, beans and milk, $5. No machine needed.", NeedsSupplier = SupSariSari },
            new UpgradeDef { Id = UpCalamansi,    Name = "Calamansi juice recipe", Where = "Recipes", Price = 40, IsRecipe = true, Description = "Filipino drink, $3. No machine needed.", NeedsSupplier = SupSariSari },
            // menu pack 3: Chinese (dumplings come with the bamboo steamer; the wok dishes also need the wok burner)
            new UpgradeDef { Id = UpFriedRice,   Name = "Fried rice recipe",     Where = "Recipes", Price = 60,  IsRecipe = true, Description = "Chinese side. Fried rice with bok choy from the wok burner, $4.", NeedsSupplier = SupAsian },
            new UpgradeDef { Id = UpChowMein,    Name = "Chow mein recipe",      Where = "Recipes", Price = 80,  IsRecipe = true, Description = "Chinese. Egg noodles and chicken from the wok burner, $9.", NeedsSupplier = SupAsian },
            new UpgradeDef { Id = UpSpringRolls, Name = "Spring rolls recipe",   Where = "Recipes", Price = 60,  IsRecipe = true, Description = "Chinese side. Crispy rolls from the wok burner, $5.", NeedsSupplier = SupAsian },
            new UpgradeDef { Id = UpMapoTofu,    Name = "Mapo tofu recipe",      Where = "Recipes", Price = 150, IsRecipe = true, Description = "Chinese. Spicy tofu with rice from the wok burner, $9.", NeedsSupplier = SupAsian },
            new UpgradeDef { Id = UpPekingDuck,  Name = "Peking duck recipe",    Where = "Recipes", Price = 250, IsRecipe = true, Description = "Chinese. Crispy duck with steamed buns from the wok burner, $16. A slow, pricey showpiece.", NeedsSupplier = SupAsian },
            new UpgradeDef { Id = UpCharSiuBao,  Name = "Char siu bao recipe",   Where = "Recipes", Price = 120, IsRecipe = true, Description = "Chinese side. BBQ pork buns from the bamboo steamer, $5.", NeedsSupplier = SupAsian },
            new UpgradeDef { Id = UpDimSum,      Name = "Dim sum basket recipe", Where = "Recipes", Price = 200, IsRecipe = true, Description = "Chinese. The Asian grocer's family recipe: a basket of dumplings and buns from the bamboo steamer, $12. Weekend carts need a waiter.", NeedsSupplier = SupAsian, NeedsSupplierLevel = 1 },
            new UpgradeDef { Id = UpEggTarts,    Name = "Egg tarts recipe",      Where = "Recipes", Price = 100, IsRecipe = true, Description = "Chinese dessert, $4. No machine needed.", NeedsSupplier = SupAsian },
            new UpgradeDef { Id = UpJasmineTea,  Name = "Jasmine tea recipe",    Where = "Recipes", Price = 40,  IsRecipe = true, Description = "Chinese drink, $3. No machine needed.", NeedsSupplier = SupAsian },
            // menu pack 4: Korean (bibimbap comes with the Korean grill)
            new UpgradeDef { Id = UpVentilation, Name = "Table ventilation", Where = "Shop", Price = Balance.Cuisine.VentilationPrice, IsRecipe = false, Description = "Fans that pull the smoke away from the tables. Needed for the Korean BBQ recipe.", NeedsSupplier = SupKorean },
            new UpgradeDef { Id = UpAllergy, Name = "Allergy-safe corner", Where = "Shop", Price = Balance.Needs.CornerPrice, IsRecipe = false, UnlockChapters = Balance.Needs.CornerChapters, Description = "Separate boards, pans and labels. No more gluten or milk mistakes, and more guests with those allergies stop." },   // step 5B.3
            new UpgradeDef { Id = UpKimchiFriedRice, Name = "Kimchi fried rice recipe", Where = "Recipes", Price = 80, IsRecipe = true, Description = "Korean. Rice and kimchi from the wok burner, $8.", NeedsSupplier = SupKorean },
            new UpgradeDef { Id = UpTteokbokki, Name = "Tteokbokki recipe", Where = "Recipes", Price = 60, IsRecipe = true, Description = "Korean side. Spicy rice cakes from the Korean grill, $5.", NeedsSupplier = SupKorean },
            new UpgradeDef { Id = UpKimchiPlate, Name = "Kimchi plate recipe", Where = "Recipes", Price = 40, IsRecipe = true, Description = "Korean side, $3. No machine needed.", NeedsSupplier = SupKorean },
            new UpgradeDef { Id = UpKoreanChicken, Name = "Korean fried chicken recipe", Where = "Recipes", Price = 200, IsRecipe = true, Description = "Korean. The Korean market's family recipe: crispy chicken in sweet chili sauce from the fryer, $10.", NeedsSupplier = SupKorean, NeedsSupplierLevel = 1, NeedsUpgrade = UpFryer },
            new UpgradeDef { Id = UpBulgogi, Name = "Bulgogi recipe", Where = "Recipes", Price = 150, IsRecipe = true, Description = "Korean. Marinated beef with rice from the Korean grill, $10.", NeedsSupplier = SupKorean },
            new UpgradeDef { Id = UpJapchae, Name = "Japchae recipe", Where = "Recipes", Price = 120, IsRecipe = true, Description = "Korean. Glass noodles with vegetables from the wok burner, $9.", NeedsSupplier = SupKorean },
            new UpgradeDef { Id = UpKoreanBbq, Name = "Korean BBQ recipe", Where = "Recipes", Price = 250, IsRecipe = true, Description = "Korean. Groups of 2 or more grill it at their table, $18 each. They stay twice as long. Needs a waiter.", NeedsSupplier = SupKorean, NeedsUpgrade = UpVentilation },
            new UpgradeDef { Id = UpBingsu, Name = "Bingsu recipe", Where = "Recipes", Price = 120, IsRecipe = true, Description = "Korean dessert: shaved ice with red bean, milk and fruit, $5. No machine needed.", NeedsSupplier = SupKorean },
            new UpgradeDef { Id = UpBarleyTea, Name = "Barley tea recipe", Where = "Recipes", Price = 40, IsRecipe = true, Description = "Korean drink, $3. No machine needed.", NeedsSupplier = SupKorean },
            // menu pack 5: Indian (butter chicken comes with the tandoor)
            new UpgradeDef { Id = UpDal, Name = "Dal recipe", Where = "Recipes", Price = 60, IsRecipe = true, Description = "Indian, vegetarian. Spiced lentils with rice from the tandoor, $7.", NeedsSupplier = SupSpice },
            new UpgradeDef { Id = UpNaan, Name = "Naan recipe", Where = "Recipes", Price = 50, IsRecipe = true, Description = "Indian side. Flatbread from the tandoor, $3.", NeedsSupplier = SupSpice },
            new UpgradeDef { Id = UpSamosas, Name = "Samosas recipe", Where = "Recipes", Price = 80, IsRecipe = true, Description = "Indian side. Crisp spiced pastries from the fryer, $5.", NeedsSupplier = SupSpice, NeedsUpgrade = UpFryer },
            new UpgradeDef { Id = UpBiryani, Name = "Biryani recipe", Where = "Recipes", Price = 200, IsRecipe = true, Description = "Indian. The Spice merchant's family recipe: spiced rice with chicken from the tandoor, $11.", NeedsSupplier = SupSpice, NeedsSupplierLevel = 1 },
            new UpgradeDef { Id = UpPaneerTikka, Name = "Paneer tikka recipe", Where = "Recipes", Price = 120, IsRecipe = true, Description = "Indian, vegetarian. Spiced paneer skewers from the tandoor, $9.", NeedsSupplier = SupSpice },
            new UpgradeDef { Id = UpThali, Name = "Thali recipe", Where = "Recipes", Price = 180, IsRecipe = true, Description = "Indian, vegetarian. A plate with dal, paneer, rice and naan, $13.", NeedsSupplier = SupSpice },
            new UpgradeDef { Id = UpGulabJamun, Name = "Gulab jamun recipe", Where = "Recipes", Price = 80, IsRecipe = true, Description = "Indian dessert: sweet milk dumplings in syrup, $4. No machine needed.", NeedsSupplier = SupSpice },
            new UpgradeDef { Id = UpMangoLassi, Name = "Mango lassi recipe", Where = "Recipes", Price = 60, IsRecipe = true, Description = "Indian drink, $4. Popular in spring and summer. No machine needed.", NeedsSupplier = SupSpice },
            new UpgradeDef { Id = UpMasalaChai, Name = "Masala chai recipe", Where = "Recipes", Price = 40, IsRecipe = true, Description = "Indian drink, $3. Popular in autumn and winter. No machine needed.", NeedsSupplier = SupSpice },
            // step 4.7: Japanese (shoyu ramen, gyoza and iced green tea come with the machines)
            new UpgradeDef { Id = UpMisoRamen, Name = "Spicy miso ramen recipe", Where = "Recipes", Price = 180, IsRecipe = true, Description = "Japanese. The Asian grocer's family recipe: spicy miso ramen from the noodle boiler and stock pot, $12.", NeedsSupplier = SupAsian, NeedsSupplierLevel = 1 },
            new UpgradeDef { Id = UpKaraage, Name = "Karaage recipe", Where = "Recipes", Price = 100, IsRecipe = true, Description = "Japanese. Crispy fried chicken with rice from the fryer, $8.", NeedsSupplier = SupAsian, NeedsUpgrade = UpFryer },
            new UpgradeDef { Id = UpMochi, Name = "Mochi recipe", Where = "Recipes", Price = 80, IsRecipe = true, Description = "Japanese dessert: soft rice cakes, $4. No machine needed.", NeedsSupplier = SupAsian },
            // step 4.8: pub (wings and pub fries come with the fryer and the bar counter)
            new UpgradeDef { Id = UpFishChips, Name = "Fish & chips recipe", Where = "Recipes", Price = 180, IsRecipe = true, Description = "Pub. Battered white fish and fries from the fryer, $13. Needs the bar counter.", NeedsSupplier = SupFish, NeedsUpgrade = UpFryer },
            new UpgradeDef { Id = UpHouseBrew, Name = "House brew recipe", Where = "Recipes", Price = 200, IsRecipe = true, Description = "Pub. The Brewery's family recipe: your own beer on tap, $7.", NeedsSupplier = SupBrewery, NeedsSupplierLevel = 1 },
            new UpgradeDef { Id = UpLicence, Name = "Alcohol licence", Where = "Shop", Price = Balance.Pub.LicencePrice, IsRecipe = false, Description = "Lets you sell beer and cider. Opens the Brewery.", UnlockChapters = Balance.Pub.LicenceChapters },
            new UpgradeDef { Id = UpTrivia, Name = "Trivia night kit", Where = "Shop", Price = Balance.Pub.TriviaKitPrice, IsRecipe = false, Description = "A quiz one evening a week: 30% more people walk by from 18:00 to 22:00." },
            // menu pack 6: Thai
            new UpgradeDef { Id = UpPadThai, Name = "Pad thai recipe", Where = "Recipes", Price = 80, IsRecipe = true, Description = "Thai, spicy. Rice noodles and shrimp from the wok burner, $9.", NeedsSupplier = SupAsian },
            new UpgradeDef { Id = UpGreenCurry, Name = "Green curry recipe", Where = "Recipes", Price = 120, IsRecipe = true, Description = "Thai, spicy. Chicken in coconut curry with rice from the wok burner, $10.", NeedsSupplier = SupAsian },
            new UpgradeDef { Id = UpTomYum, Name = "Tom yum recipe", Where = "Recipes", Price = 120, IsRecipe = true, Description = "Thai, spicy. Hot and sour shrimp soup from the wok burner, $9.", NeedsSupplier = SupAsian },
            new UpgradeDef { Id = UpMassaman, Name = "Massaman curry recipe", Where = "Recipes", Price = 200, IsRecipe = true, Description = "Thai, spicy. The Asian grocer's family recipe: beef curry with rice from the wok burner, $12.", NeedsSupplier = SupAsian, NeedsSupplierLevel = 1 },
            new UpgradeDef { Id = UpSatay, Name = "Satay recipe", Where = "Recipes", Price = 60, IsRecipe = true, Description = "Thai side. Chicken skewers with peanut sauce from the wok burner, $5.", NeedsSupplier = SupAsian },
            new UpgradeDef { Id = UpSomTam, Name = "Som tam recipe", Where = "Recipes", Price = 60, IsRecipe = true, Description = "Thai side, spicy. Green papaya salad, $5. No machine needed.", NeedsSupplier = SupAsian },
            new UpgradeDef { Id = UpMangoStickyRice, Name = "Mango sticky rice recipe", Where = "Recipes", Price = 80, IsRecipe = true, Description = "Thai dessert: mango with sweet coconut milk, $5. No machine needed.", NeedsSupplier = SupAsian },
            new UpgradeDef { Id = UpThaiIcedTea, Name = "Thai iced tea recipe", Where = "Recipes", Price = 50, IsRecipe = true, Description = "Thai drink, $4. It cools a hot dish. No machine needed.", NeedsSupplier = SupAsian },
            // menu pack 7: Vietnamese (ph\u1edf comes with the stock pot)
            new UpgradeDef { Id = UpBanhMi, Name = "B\u00e1nh m\u00ec recipe", Where = "Recipes", Price = 80, IsRecipe = true, Description = "Vietnamese. A pork and herb baguette from the grill, $6. Quick to make.", NeedsSupplier = SupAsian },
            new UpgradeDef { Id = UpSummerRolls, Name = "Fresh spring rolls recipe", Where = "Recipes", Price = 50, IsRecipe = true, Description = "Vietnamese side. Rice paper rolls with tofu and herbs, $5. No machine needed.", NeedsSupplier = SupAsian },
            new UpgradeDef { Id = UpBunCha, Name = "B\u00fan ch\u1ea3 recipe", Where = "Recipes", Price = 160, IsRecipe = true, Description = "Vietnamese. The Asian grocer's family recipe: grilled pork with rice noodles from the grill, $11.", NeedsSupplier = SupAsian, NeedsSupplierLevel = 1 },
            new UpgradeDef { Id = UpBanhXeo, Name = "B\u00e1nh x\u00e8o recipe", Where = "Recipes", Price = 140, IsRecipe = true, Description = "Vietnamese. A crispy pork pancake from the grill, $10.", NeedsSupplier = SupAsian },
            new UpgradeDef { Id = UpChe, Name = "Ch\u00e8 recipe", Where = "Recipes", Price = 70, IsRecipe = true, Description = "Vietnamese dessert: a sweet coconut bowl, $4. No machine needed.", NeedsSupplier = SupAsian },
            new UpgradeDef { Id = UpVietCoffee, Name = "Vietnamese iced coffee recipe", Where = "Recipes", Price = 50, IsRecipe = true, Description = "Vietnamese drink, $4. No machine needed.", NeedsSupplier = SupAsian },
            // step 5.2: specialty importer
            new UpgradeDef { Id = UpWagyu, Name = "Wagyu burger recipe", Where = "Recipes", Price = Balance.Import.BurgerRecipe, IsRecipe = true, Description = "A premium burger from the grill, $16. Guests who want a burger sometimes pick it, and rate it a little higher.", NeedsSupplier = SupImport },
            new UpgradeDef { Id = UpCraftSoda, Name = "Craft soda recipe", Where = "Recipes", Price = Balance.Import.SodaRecipe, IsRecipe = true, Description = "A premium soda, $5. Some soda drinkers pick it. No machine needed.", NeedsSupplier = SupImport },
            // step 5.3
            new UpgradeDef { Id = UpSteak, Name = "Steak frites recipe", Where = "Recipes", Price = Balance.Chef.SteakRecipe, IsRecipe = true, Description = "Chef's kitchen. Steak and fries from the range and fryer, $24. Guests at a table only.", NeedsUpgrade = UpFryer, UnlockChapters = Balance.Chef.UnlockChapters },
            new UpgradeDef { Id = UpSpecial, Name = "Chef's weekly special recipe", Where = "Recipes", Price = Balance.Chef.SpecialRecipe, IsRecipe = true, Description = "Chef's kitchen. A new special to pick every week, $26. Guests at a table only.", UnlockChapters = Balance.Chef.UnlockChapters },
            new UpgradeDef { Id = UpBrulee, Name = "Cr\u00e8me br\u00fbl\u00e9e recipe", Where = "Recipes", Price = Balance.Chef.BruleeRecipe, IsRecipe = true, Description = "Chef's kitchen dessert from the range, $8. Guests at a table only.", UnlockChapters = Balance.Chef.UnlockChapters },
            // menu pack 8: Middle Eastern (shawarma comes with the vertical rotisserie)
            new UpgradeDef { Id = UpFalafelWrap, Name = "Falafel wrap recipe", Where = "Recipes", Price = 80, IsRecipe = true, Description = "Middle Eastern, vegetarian. Crisp falafel and tahini in flatbread from the fryer, $7.", NeedsSupplier = SupMedit, NeedsUpgrade = UpFryer },
            new UpgradeDef { Id = UpHummus, Name = "Hummus plate recipe", Where = "Recipes", Price = 50, IsRecipe = true, Description = "Middle Eastern side, vegetarian. Hummus with flatbread, $5. No machine needed.", NeedsSupplier = SupMedit },
            new UpgradeDef { Id = UpManakish, Name = "Manakish recipe", Where = "Recipes", Price = 100, IsRecipe = true, Description = "Middle Eastern, vegetarian. Flatbread with cheese and za'atar from the grill, $7.", NeedsSupplier = SupMedit },
            new UpgradeDef { Id = UpMixedGrill, Name = "Mixed grill recipe", Where = "Recipes", Price = 200, IsRecipe = true, Description = "Middle Eastern. The Mediterranean importer's family recipe: lamb and chicken from the grill, $15.", NeedsSupplier = SupMedit, NeedsSupplierLevel = 1 },
            new UpgradeDef { Id = UpBaklava, Name = "Baklava recipe", Where = "Recipes", Price = 70, IsRecipe = true, Description = "Middle Eastern dessert: layered nut pastry in syrup, $4. No machine needed.", NeedsSupplier = SupMedit },
            new UpgradeDef { Id = UpKnafeh, Name = "Knafeh recipe", Where = "Recipes", Price = 110, IsRecipe = true, Description = "Middle Eastern dessert: warm cheese pastry in syrup from the grill, $6.", NeedsSupplier = SupMedit },
            new UpgradeDef { Id = UpMintTea, Name = "Mint tea recipe", Where = "Recipes", Price = 40, IsRecipe = true, Description = "Middle Eastern drink, $3. No machine needed.", NeedsSupplier = SupMedit },
            // menu pack 9: Caf\u00e9 and bakery (restaurant only; their suppliers also serve the stand)
            new UpgradeDef { Id = UpQuiche, Name = "Quiche recipe", Where = "Recipes", Price = 120, IsRecipe = true, Description = "Caf\u00e9, vegetarian. Egg and vegetable tart from the pizza oven, $9.", NeedsSupplier = "bakery", NeedsRestaurant = true },
            new UpgradeDef { Id = UpClubSandwich, Name = "Club sandwich recipe", Where = "Recipes", Price = 100, IsRecipe = true, Description = "Caf\u00e9. Chicken and pancetta in a toasted baguette from the grill, $9.", NeedsSupplier = "bakery", NeedsRestaurant = true },
            new UpgradeDef { Id = UpCheeseBagel, Name = "Cream cheese bagel recipe", Where = "Recipes", Price = 60, IsRecipe = true, Description = "Caf\u00e9, vegetarian. A bagel with cream cheese, $6. No machine needed.", NeedsSupplier = "bakery", NeedsRestaurant = true },
            new UpgradeDef { Id = UpCroissant, Name = "Croissant recipe", Where = "Recipes", Price = 60, IsRecipe = true, Description = "Caf\u00e9 side, vegetarian. Butter croissants from the pizza oven, $4.", NeedsSupplier = "bakery", NeedsRestaurant = true },
            new UpgradeDef { Id = UpCheesecake, Name = "Cheesecake recipe", Where = "Recipes", Price = 90, IsRecipe = true, Description = "Caf\u00e9 dessert, $6. No machine needed.", NeedsSupplier = "dairy", NeedsRestaurant = true },
            new UpgradeDef { Id = UpBrownie, Name = "Brownie recipe", Where = "Recipes", Price = 60, IsRecipe = true, Description = "Caf\u00e9 dessert: chocolate brownies from the pizza oven, $4.", NeedsSupplier = "bakery", NeedsRestaurant = true },
            new UpgradeDef { Id = UpBananaBread, Name = "Banana bread recipe", Where = "Recipes", Price = 60, IsRecipe = true, Description = "Caf\u00e9 dessert from the pizza oven, $4.", NeedsSupplier = "bakery", NeedsRestaurant = true },
            new UpgradeDef { Id = UpMatchaLatte, Name = "Matcha latte recipe", Where = "Recipes", Price = 60, IsRecipe = true, Description = "Caf\u00e9 drink, $5. No machine needed.", NeedsSupplier = "roaster", NeedsRestaurant = true },
            // menu pack 10: American diner (restaurant only; several of their suppliers also serve the stand)
            new UpgradeDef { Id = UpNanaStew, Name = "Nana's stew", Where = "Recipes", Price = 0, IsRecipe = true, Hidden = true, Description = "Page 31 of the notebook.", NeedsRestaurant = true },   // step 8.5
            new UpgradeDef { Id = UpFriedChicken, Name = "Fried chicken recipe", Where = "Recipes", Price = 120, IsRecipe = true, Description = "Diner main: crispy chicken with slaw from the fryer, $9.", NeedsSupplier = "butcher", NeedsRestaurant = true },
            new UpgradeDef { Id = UpBbqRibs, Name = "BBQ ribs recipe", Where = "Recipes", Price = 220, IsRecipe = true, Description = "Diner main: pork ribs and corn from the grill, $14.", NeedsSupplier = SupMercado, NeedsRestaurant = true },
            new UpgradeDef { Id = UpCheesesteak, Name = "Philly cheesesteak recipe", Where = "Recipes", Price = 150, IsRecipe = true, Description = "Diner main: beef and melted cheese in a baguette from the grill, $10.", NeedsSupplier = "dairy", NeedsRestaurant = true },
            new UpgradeDef { Id = UpPancakes, Name = "Pancakes recipe", Where = "Recipes", Price = 100, IsRecipe = true, Description = "Diner main, vegetarian. A stack from the grill, $7. Wanted more until 11:00.", NeedsSupplier = "dairy", NeedsRestaurant = true },
            new UpgradeDef { Id = UpCornDog, Name = "Corn dog recipe", Where = "Recipes", Price = 80, IsRecipe = true, Description = "Diner side: one of your hot dogs, battered and fried, $5.", NeedsSupplier = "bulk", NeedsRestaurant = true },
            new UpgradeDef { Id = UpMacCheese, Name = "Mac and cheese recipe", Where = "Recipes", Price = 80, IsRecipe = true, Description = "Diner side, vegetarian, $5. No machine needed.", NeedsSupplier = "dairy", NeedsRestaurant = true },
            new UpgradeDef { Id = UpRootBeerFloat, Name = "Root beer float recipe", Where = "Recipes", Price = 60, IsRecipe = true, Description = "Diner drink, $5. No machine needed.", NeedsSupplier = "corner", NeedsRestaurant = true },
            // menu pack 11: Japanese home cooking
            new UpgradeDef { Id = UpKatsuCurry, Name = "Katsu curry recipe", Where = "Recipes", Price = 160, IsRecipe = true, Description = "Japanese. A crumbed chicken cutlet with curry and rice from the fryer, $11.", NeedsSupplier = SupAsian, NeedsRestaurant = true, NeedsUpgrade = UpFryer },
            new UpgradeDef { Id = UpOkonomiyaki, Name = "Okonomiyaki recipe", Where = "Recipes", Price = 150, IsRecipe = true, Description = "Japanese. A savoury pancake with pork from the grill, $9.", NeedsSupplier = SupAsian, NeedsRestaurant = true },
            new UpgradeDef { Id = UpTempura, Name = "Shrimp tempura recipe", Where = "Recipes", Price = 110, IsRecipe = true, Description = "Japanese side. Crisp fried shrimp from the fryer, $8.", NeedsSupplier = SupAsian, NeedsRestaurant = true, NeedsUpgrade = UpFryer },
            new UpgradeDef { Id = UpTakoyaki, Name = "Takoyaki recipe", Where = "Recipes", Price = 100, IsRecipe = true, Description = "Japanese side. Octopus balls from the grill, $6.", NeedsSupplier = SupAsian, NeedsRestaurant = true },
            new UpgradeDef { Id = UpOnigiri, Name = "Onigiri recipe", Where = "Recipes", Price = 50, IsRecipe = true, Description = "Japanese side. Rice balls with miso, $4. No machine needed. Popular with delivery and at breakfast.", NeedsSupplier = SupAsian, NeedsRestaurant = true },
            new UpgradeDef { Id = UpTaiyaki, Name = "Taiyaki recipe", Where = "Recipes", Price = 70, IsRecipe = true, Description = "Japanese dessert: fish shaped cakes with red bean from the grill, $4.", NeedsSupplier = SupAsian, NeedsRestaurant = true },
            // menu pack 12: Italian and Mexican, part 2
            new UpgradeDef { Id = UpRisotto, Name = "Mushroom risotto recipe", Where = "Recipes", Price = 160, IsRecipe = true, Description = "Italian, vegetarian. Creamy rice and vegetables from the pasta cooker, $11.", NeedsSupplier = SupDeli, NeedsRestaurant = true },
            new UpgradeDef { Id = UpLasagna, Name = "Lasagna recipe", Where = "Recipes", Price = 200, IsRecipe = true, Description = "Italian. Layers of pasta, meat, tomato and mozzarella from the pizza oven, $13.", NeedsSupplier = SupDeli, NeedsRestaurant = true },
            new UpgradeDef { Id = UpArancini, Name = "Arancini recipe", Where = "Recipes", Price = 110, IsRecipe = true, Description = "Italian side, vegetarian. Fried rice balls with mozzarella from the fryer, $6.", NeedsSupplier = SupDeli, NeedsRestaurant = true, NeedsUpgrade = UpFryer },
            new UpgradeDef { Id = UpFocaccia, Name = "Focaccia recipe", Where = "Recipes", Price = 60, IsRecipe = true, Description = "Italian side, vegetarian. Flat bread from the pizza oven, $4. Uses pizza dough.", NeedsSupplier = SupDeli, NeedsRestaurant = true },
            new UpgradeDef { Id = UpAffogato, Name = "Affogato recipe", Where = "Recipes", Price = 70, IsRecipe = true, Description = "Italian dessert: gelato with espresso, $5. No machine needed. Popular from 11:00 to 16:00.", NeedsSupplier = SupDeli, NeedsRestaurant = true },
            new UpgradeDef { Id = UpPozole, Name = "Pozole recipe", Where = "Recipes", Price = 150, IsRecipe = true, Description = "Mexican. Hominy and pork soup with tortillas from the steamer, $10.", NeedsSupplier = SupMercado, NeedsRestaurant = true },
            new UpgradeDef { Id = UpTortas, Name = "Torta recipe", Where = "Recipes", Price = 120, IsRecipe = true, Description = "Mexican. A meat and avocado sandwich from the plancha, $9.", NeedsSupplier = SupMercado, NeedsRestaurant = true },
            new UpgradeDef { Id = UpAguaFresca, Name = "Agua fresca recipe", Where = "Recipes", Price = 50, IsRecipe = true, Description = "Mexican drink, $3. No machine needed. Popular in summer.", NeedsSupplier = SupMercado, NeedsRestaurant = true },
            // menu pack 13: Filipino and Chinese, part 2
            new UpgradeDef { Id = UpLongsilog, Name = "Longsilog recipe", Where = "Recipes", Price = 120, IsRecipe = true, Description = "Filipino. Longganisa with garlic rice and egg, from the wok burner, $8. Brings extra guests from 06:00 to 10:00; fewer want it later.", NeedsSupplier = SupSariSari, NeedsRestaurant = true },
            new UpgradeDef { Id = UpKareKare, Name = "Kare-kare recipe", Where = "Recipes", Price = 180, IsRecipe = true, Description = "Filipino. Beef and bok choy in peanut sauce with rice, from the wok burner, $12.", NeedsSupplier = SupSariSari, NeedsRestaurant = true },
            new UpgradeDef { Id = UpUbeCake, Name = "Ube cake recipe", Where = "Recipes", Price = 80, IsRecipe = true, Description = "Filipino dessert: purple yam cake, $5. No machine needed.", NeedsSupplier = SupSariSari, NeedsRestaurant = true },
            new UpgradeDef { Id = UpBibingka, Name = "Bibingka recipe", Where = "Recipes", Price = 80, IsRecipe = true, Description = "Winter only. A Filipino Christmas rice cake from the pizza oven, $4. Most wanted on the winter holidays.", NeedsSupplier = SupSariSari, NeedsRestaurant = true },
            new UpgradeDef { Id = UpSweetSourPork, Name = "Sweet and sour pork recipe", Where = "Recipes", Price = 130, IsRecipe = true, Description = "Chinese. Pork in sweet and sour sauce with rice, from the wok burner, $10.", NeedsSupplier = SupAsian, NeedsRestaurant = true },
            new UpgradeDef { Id = UpWontonSoup, Name = "Wonton soup recipe", Where = "Recipes", Price = 120, IsRecipe = true, Description = "Chinese. Pork wontons and bok choy in broth, from the bamboo steamer, $9.", NeedsSupplier = SupAsian, NeedsRestaurant = true },
            new UpgradeDef { Id = UpCongee, Name = "Congee recipe", Where = "Recipes", Price = 60, IsRecipe = true, Description = "Chinese side: rice porridge with egg, $4. No machine needed. Popular at breakfast and in the rain.", NeedsSupplier = SupAsian, NeedsRestaurant = true },
            // menu pack 14: Pub and Chef, part 2
            new UpgradeDef { Id = UpBangersMash, Name = "Bangers and mash recipe", Where = "Recipes", Price = Balance.Pack14.BangersRecipe, IsRecipe = true, Description = "Pub. Butcher sausages and mash from the grill, $10. Needs the bar counter.", NeedsSupplier = "butcher", NeedsRestaurant = true },
            new UpgradeDef { Id = UpBeefPie, Name = "Beef and ale pie recipe", Where = "Recipes", Price = Balance.Pack14.PieRecipe, IsRecipe = true, Description = "Pub. A beef and ale pie from the pizza oven, $12. Needs the bar counter.", NeedsSupplier = SupAsian, NeedsRestaurant = true },
            new UpgradeDef { Id = UpLoadedWedges, Name = "Loaded wedges recipe", Where = "Recipes", Price = Balance.Pack14.WedgesRecipe, IsRecipe = true, Description = "Pub side: wedges with pancetta and mozzarella from the fryer, $6. Needs the bar counter.", NeedsSupplier = "farm", NeedsUpgrade = UpFryer, NeedsRestaurant = true },
            new UpgradeDef { Id = UpCocktail, Name = "Cocktail recipe", Where = "Recipes", Price = Balance.Pack14.CocktailRecipe, IsRecipe = true, Description = "Pub drink, $9, from the bar counter. Alcohol: from 12:00, most popular from 20:00.", NeedsSupplier = SupImport, NeedsUpgrade = UpLicence, NeedsRestaurant = true },
            new UpgradeDef { Id = UpDuckConfit, Name = "Duck confit recipe", Where = "Recipes", Price = Balance.Pack14.DuckRecipe, IsRecipe = true, Description = "Chef's kitchen. Duck with vegetables and cream from the range, $22. Guests at a table only.", NeedsSupplier = SupAsian, UnlockChapters = Balance.Chef.UnlockChapters, NeedsRestaurant = true },
            new UpgradeDef { Id = UpWellington, Name = "Beef Wellington recipe", Where = "Recipes", Price = Balance.Pack14.WellingtonRecipe, IsRecipe = true, Description = "Chef's kitchen. Beef fillet in pastry from the range, $36. Guests at a table only.", NeedsSupplier = SupImport, UnlockChapters = Balance.Chef.UnlockChapters, NeedsRestaurant = true },
            new UpgradeDef { Id = UpFondant, Name = "Chocolate fondant recipe", Where = "Recipes", Price = Balance.Pack14.FondantRecipe, IsRecipe = true, Description = "Chef's kitchen dessert, warm from the range, $9. Guests at a table only.", NeedsSupplier = "bakery", UnlockChapters = Balance.Chef.UnlockChapters, NeedsRestaurant = true }
        };

        /// <summary>RULES §21 loans.</summary>
        public static readonly LoanDef[] Loans =
        {
            new LoanDef { Id = LoanSmall,     Name = "Small loan",     Amount = 300,  Nights = 10, Rate = 0.15, Description = "For a bad week." },
            new LoanDef { Id = LoanBusiness,  Name = "Business loan",  Amount = 800,  Nights = 14, Rate = 0.20, Description = "Enough for a fryer and a fuller team. From day 3." },
            new LoanDef { Id = LoanExpansion, Name = "Expansion loan", Amount = 2000, Nights = 20, Rate = 0.30, Description = "Big money, big nightly payments. Needs Chapter 1 done." }
        };

        /// <summary>RULES §11 newspaper events.</summary>
        public static readonly EventDef[] Events =
        {
            new EventDef { Id = "quiet",        Headline = "Quiet day ahead",                      Text = "Nothing special is planned in town. Expect a normal day.",                                                                  GuestMultiplier = 1.0,  SodaMultiplier = 1.0 },
            new EventDef { Id = "street_fair",  Headline = "Street fair on Main Street",           Text = "Crowds are expected all day. More walkers, more hungry mouths.",                                                            GuestMultiplier = 1.5,  SodaMultiplier = 1.0 },
            new EventDef { Id = "heat_wave",    Headline = "Heat wave coming",                     Text = "Temperatures soar tomorrow. Fewer people out, but everyone wants a cold drink.",                                             GuestMultiplier = 0.85, SodaMultiplier = 1.5, HeatWave = true },
            new EventDef { Id = "rain",         Headline = "Rain forecast",                        Text = "Showers most of the day. Far fewer people will be walking by, but those at your tables may stay to wait it out.",         GuestMultiplier = 0.6,  SodaMultiplier = 0.9, Rain = true },
            new EventDef { Id = "office_lunch", Headline = "Office lunch rush",                    Text = "A big firm nearby has a staff day. The lunch peak will be busier than usual.",                                              GuestMultiplier = 1.25, SodaMultiplier = 1.0 },
            new EventDef { Id = "marathon",     Headline = "Marathon through the neighbourhood",   Text = "Runners and spectators everywhere. Plenty of thirsty visitors.",                                                             GuestMultiplier = 1.3,  SodaMultiplier = 1.3 }
        };

        /// <summary>Step 1.2 snow day: only rolled in winter (it takes the heat wave's place).</summary>
        public static readonly EventDef SnowDay = new EventDef
        {
            Id = EventSnow, Headline = "Snow day", Text = "Snow is falling all day. Fewer people out, but anyone who sits down will want to stay warm a while. Hot drinks will fly.",
            GuestMultiplier = 0.6, SodaMultiplier = 0.7, Snow = true
        };

        /// <summary>Step 1.2 holidays: fixed days of the year, they replace the random event of that day.</summary>
        public static readonly EventDef[] Holidays =
        {
            new EventDef { Id = HolSpringFair,  HolidayDay = 9,  HolidayName = "Spring street fair",  Headline = "Holiday: Spring street fair",  Text = "Stalls, music and blossoms all along Main Street. Big crowds all day.", GuestMultiplier = 1.5, SodaMultiplier = 1.0 },
            new EventDef { Id = HolSummerNight, HolidayDay = 23, HolidayName = "Summer night",        Headline = "Holiday: Summer night",        Text = "The longest evening of the year. The whole town is out late: stay open past 20:00 for the night crowd.", GuestMultiplier = 1.1, SodaMultiplier = 1.2, LateMultiplier = 2.0 },
            new EventDef { Id = HolDiwali,      HolidayDay = 33, HolidayName = "Diwali",              Headline = "Holiday: Diwali",              Text = "Small lamps glow in every window tonight. Families are out late to share food and sweets, and Indian dishes are wanted.", GuestMultiplier = 1.2, SodaMultiplier = 1.0, LateMultiplier = 1.3, CuisineBoost = 1.5, CuisineBoostId = Indian },
            new EventDef { Id = HolHarvest,     HolidayDay = 40, HolidayName = "Harvest & Halloween", Headline = "Holiday: Harvest & Halloween", Text = "Pumpkins on every step and kids in costumes. Have some candy ready.", GuestMultiplier = 1.2, SodaMultiplier = 1.0, PumpkinMultiplier = 1.5 },
            new EventDef { Id = HolLunar,       HolidayDay = 47, HolidayName = "Lunar New Year",      Headline = "Holiday: Lunar New Year",      Text = "Red lanterns down every street and a lion dance in the afternoon. Dumplings and noodles bring luck, and the whole town wants some.", GuestMultiplier = 1.3, SodaMultiplier = 1.0, LateMultiplier = 1.3, CuisineBoost = 1.5, CuisineBoostId = Chinese },
            new EventDef { Id = HolWinter,      HolidayDay = 52, HolidayName = "Winter holidays",     Headline = "Holiday: Winter holidays",     Text = "Lights on every window and shoppers everywhere. Cocoa weather, and a good day to thank your regulars.", GuestMultiplier = 1.3, SodaMultiplier = 0.9, CocoaMultiplier = 2.0 },
            new EventDef { Id = HolNewYear,     HolidayDay = 56, HolidayName = "New Year's Eve",      Headline = "Holiday: New Year's Eve",      Text = "The last day of the year. Crowds build all evening for the midnight countdown.", GuestMultiplier = 1.1, SodaMultiplier = 1.2, LateMultiplier = 1.8 }
        };

        /// <summary>Step 4.5: events rolled for tomorrow after the old roll (15%, from Chapter 4). They never stack.</summary>
        public static readonly EventDef[] NewEvents =
        {
            new EventDef { Id = EventConcert, Name = "Concert nearby", Headline = "Big concert in the park tomorrow night", Text = "Gates open at 18:00 and the crowd will want food and drinks on the way home. Stay open late.",
                GuestMultiplier = 1.1, SodaMultiplier = 1.3, LateMultiplier = 1.6, NightlifeLateMultiplier = 1.9 },
            new EventDef { Id = EventSchoolHolidays, Name = "School holidays", Headline = "School's out for a week", Text = "Kids and parents fill the streets in the afternoon. Treats and cold drinks will sell.",
                GuestMultiplier = 1.15, SodaMultiplier = 1.0, AfternoonMultiplier = 1.2, OfficeLunchMultiplier = 0.9, Days = 5, Seasons = new[] { Season.Spring, Season.Summer } },
            new EventDef { Id = EventPowerCut, Name = "Power cut", Headline = "Power works on your street tomorrow", Text = "The grid company is cutting power to fryers and big appliances for the day. Grills on gas are fine.",
                GuestMultiplier = 1.0, SodaMultiplier = 1.0, PowerCut = true },
            new EventDef { Id = EventRoadWorks, Name = "Road works", Headline = "Road works start tomorrow", Text = "The street outside will be dug up for three days. Expect fewer people walking by.",
                GuestMultiplier = Balance.Events2.RoadWorksWalkers, SodaMultiplier = 1.0, Days = 3 }
        };

        public static EventDef NewEvent(string id)
        {
            for (int i = 0; i < NewEvents.Length; i++) if (NewEvents[i].Id == id) return NewEvents[i];
            return null;
        }

        /// <summary>Step 4.5: is this item made on the fryer (fries, herb fries, churros)? A power cut stops it.</summary>
        public static bool IsFryerItem(string itemId)
        {
            MenuItemDef d = Item(itemId);
            return d != null && (d.Id == Fries || d.Id == HerbFries || d.Id == SteakFrites || d.Machine == FurnitureDef.MachineFryer);
        }

        /// <summary>The random events a season can roll (25% quiet is rolled before this): summer has two heat waves, winter has snow days instead.</summary>
        public static EventDef[] EventPool(Season s)
        {
            if (s == Season.Summer)
            {
                EventDef[] l = new EventDef[Events.Length + 1];
                Array.Copy(Events, l, Events.Length);
                l[Events.Length] = Event("heat_wave");
                return l;
            }
            if (s == Season.Winter)
            {
                EventDef[] l = new EventDef[Events.Length + 1];
                for (int i = 0; i < Events.Length; i++) l[i] = Events[i].HeatWave ? SnowDay : Events[i];
                l[Events.Length] = SnowDay;
                return l;
            }
            return Events;
        }

        /// <summary>RULES §6 the corner street (the demo place).</summary>
        public static readonly PlaceDef CornerStreet = new PlaceDef { Id = Balance.City.CornerId, Name = "Corner street", Night = 0.3, AfterBars = 0.45, Commute = 0.8, Crowd = "Mixed, small", GoodFor = "Learning", MapX = 1, MapY = 0 };

        /// <summary>
        /// Step 3.2: the neighbourhoods (the corner street is your stand; step 4.6 added two). Starting numbers for the 3.8 balance pass. The Traffic numbers are higher
        /// than the spec's first guess (1.35 / 1.15 / 1.35 / 1.25): the service line, not the street, limits how many people you can serve, so the BalanceSim
        /// player (tools/BalanceSim city) only beat the stand after rent with these (see PROGRESS).
        /// </summary>
        public static readonly PlaceDef[] Neighbourhoods = PlaceData.After(new[]
        {
            CornerStreet,
            new PlaceDef { Id = "office", Fans = new[] { American, Cafe, Chinese, Japanese, Vietnamese }, Name = "Office block", RentPerNight = 90, Traffic = 2.4, Lunch = 1.8, Evening = 0.6, Late = 0.3, Night = 0.05, AfterBars = 0.05, Commute = 1.4, Weekend = 0.4, PriceSense = 0.8, Crowd = "Huge lunch, empty at night", GoodFor = "Fast food, many cooks at noon", MapX = 0, MapY = 0 },
            new PlaceDef { Id = "lowrent", Fans = new[] { American, Mexican, Filipino }, Name = "Lower-rent block", RentPerNight = 45, Traffic = 1.5, Lunch = 0.85, Evening = 1.2, Late = 1.2, Night = 0.4, AfterBars = 0.3, Commute = 0.9, Weekend = 1.0, PriceSense = 1.4, Crowd = "Spread out, price sensitive", GoodFor = "Cheap menu, long hours", MapX = 2, MapY = 0 },
            new PlaceDef { Id = "nightlife", Fans = new[] { Mexican, American, Korean, Pub, Mideast }, Name = "Nightlife street", RentPerNight = 120, Traffic = 1.8, Lunch = 0.6, Evening = 1.4, Late = 1.8, Night = 0.8, AfterBars = 2.2, Commute = 0.2, Weekend = 1.3, PriceSense = 0.9, Crowd = "Big after-bars crowd 22-03", GoodFor = "Open late, fries, late food", MapX = 0, MapY = 1 },
            new PlaceDef { Id = "park", Fans = new[] { Cafe, Italian, Indian, Chef }, Name = "Park side", RentPerNight = 70, Traffic = 1.65, Lunch = 1.0, Evening = 0.9, Late = 0.4, Night = 0.1, AfterBars = 0.1, Commute = 0.5, Weekend = 1.6, PriceSense = 1.0, Crowd = "Weekends, families", GoodFor = "Seats, lemonade, seasonal", MapX = 2, MapY = 1 },
            // step 4.6: two streets that open with Chapter 5
            new PlaceDef { Id = "station", NoThe = true, UnlockChapters = 4, Fans = new[] { American, Cafe, Filipino, Thai, Vietnamese, Mideast }, Name = "Station square", RentPerNight = 70, Traffic = 2.4, Lunch = 0.9, Evening = 1.3, Late = 0.5, Night = 0.15, AfterBars = 0.2, Commute = 2.2, Weekend = 0.7, PriceSense = 1.0, Crowd = "Morning and evening rush, quiet weekends", GoodFor = "Early opening, coffee, food to go", MapX = 1, MapY = 1 },
            new PlaceDef { Id = "theatre", NoThe = true, UnlockChapters = 4, Fans = new[] { Italian, Chinese, Korean, Chef }, Name = "Theatre row", RentPerNight = 90, Traffic = 2.4, Lunch = 0.7, Evening = 1.7, Late = 1.1, Night = 0.15, AfterBars = 0.5, Commute = 0.3, Weekend = 1.4, PriceSense = 0.75, Crowd = "Evenings before and after the show", GoodFor = "Dinner, tables, higher prices", MapX = 3, MapY = 1 }
        }, PlaceData.Streets);   // step 9.1

        /// <summary>A neighbourhood by its id, or null.</summary>
        // ---------- step 4.4: rivals and critics per street ----------

        public const string RivalBigBun = "bigbun", RivalTina = "tina", RivalAurelie = "aurelie", RivalQuickTrack = "quicktrack", RivalVelvet = "velvet";
        public const string CriticFestival = "crit_fest";

        public static readonly RivalDef[] StreetRivals = PlaceData.After(new[]
        {
            new RivalDef
            {
                Id = RivalBigBun, Shop = "Big Bun Burgers", Owner = "Dale", Style = "Burger chain: cheap, fast", Item = Burger, ItemPlural = "Burgers",
                StartLevel = 0.85, MinLevel = 0.75, MaxLevel = 1.00, Home = 3.5, Fast = true,
                Spots = new[] { new RivalSpot { Street = "office", From = 0, To = 24 * 60, PeakFrom = 11 * 60 + 30, PeakTo = 14 * 60, Peak = 1.6 } },
                Dishes = new[] { "Double stack", "Bacon BBQ burger", "Chicken crunch", "Loaded fries" },
                AnnounceHeadline = "A burger chain is coming to the Office block",
                AnnounceText = "Big Bun Burgers opens a branch tomorrow. \"Fast, cheap and everywhere,\" says store manager Dale."
            },
            new RivalDef
            {
                Id = RivalTina, Shop = "Taco Tina", Owner = "Tina", Style = "Taco truck: moves around", Item = Tacos, ItemPlural = "Tacos",
                StartLevel = 1.00, MinLevel = 0.85, MaxLevel = 1.15, Home = 3.8, Events = true,
                Spots = new[]
                {
                    new RivalSpot { Street = "lowrent", From = 10 * 60, To = 19 * 60, PeakFrom = 11 * 60 + 30, PeakTo = 14 * 60, Peak = 1.4 },
                    new RivalSpot { Street = "nightlife", From = 20 * 60, To = 24 * 60, PeakFrom = 22 * 60, PeakTo = 24 * 60, Peak = 1.4 }
                },
                Dishes = new[] { "Birria tacos", "Elote cup", "Fish tacos", "Churro bites" },
                AnnounceHeadline = "A taco truck rolls into town",
                AnnounceText = "Taco Tina parks on the Lower-rent block by day and the Nightlife street at night. \"Follow the smell of birria,\" she says."
            },
            new RivalDef
            {
                Id = RivalAurelie, Shop = "Maison Aurélie", Owner = "Aurélie", Style = "Fancy café: premium", Item = Coffee, ItemPlural = "Coffee",
                StartLevel = 1.40, MinLevel = 1.20, MaxLevel = 1.60, Home = 4.1, Premium = true,
                Spots = new[] { new RivalSpot { Street = "park", From = 0, To = 24 * 60, Peak = 1.4, PeakWeekends = true } },
                Dishes = new[] { "Lemon tart", "Croque monsieur", "Matcha latte", "Almond croissant" },
                AnnounceHeadline = "A fancy café opens by the park",
                AnnounceText = "Maison Aurélie serves pastries and coffee at prices to match. \"Quality takes time,\" says Aurélie."
            },
            new RivalDef
            {
                Id = RivalQuickTrack, Shop = "Quick Track", Owner = "Marge", Style = "Station kiosk: grab and go", Item = Coffee, ItemPlural = "Coffee",
                StartLevel = 0.90, MinLevel = 0.80, MaxLevel = 1.05, Home = 3.6, Fast = true,
                Spots = new[] { new RivalSpot { Street = "station", From = 0, To = 24 * 60, PeakFrom = 7 * 60, PeakTo = 9 * 60 + 30, Peak = 1.6 } },
                Dishes = new[] { "Breakfast bap", "Sausage roll", "Platform porridge", "Commuter combo" },
                AnnounceHeadline = "A kiosk opens at the station",
                AnnounceText = "Quick Track starts serving tomorrow. \"In your hand before your train leaves,\" says Marge."
            },
            new RivalDef
            {
                Id = RivalVelvet, Shop = "The Velvet Fork", Owner = "Laurent", Style = "Bistro: dinner before the show", Item = Spaghetti, ItemPlural = "Spaghetti",
                StartLevel = 1.30, MinLevel = 1.15, MaxLevel = 1.50, Home = 4.0, Premium = true,
                Spots = new[] { new RivalSpot { Street = "theatre", From = 0, To = 24 * 60, PeakFrom = 17 * 60 + 30, PeakTo = 20 * 60, Peak = 1.5 } },
                Dishes = new[] { "Steak frites", "Onion soup", "Cr\u00e8me br\u00fbl\u00e9e", "Curtain-call platter" },
                AnnounceHeadline = "A bistro opens on Theatre row",
                AnnounceText = "The Velvet Fork serves its first dinner tomorrow. \"Curtain up at eight, dessert by seven,\" says Laurent."
            }
        }, PlaceData.Rivals);   // step 9.1

        public static readonly CriticDef[] Critics = PlaceData.After(new[]
        {
            new CriticDef { Id = "crit_office", Name = "Grace Lin", Outlet = "The Daily Bite", Column = "Lunch Hour", Street = "office", FromMinute = 11 * 60 },
            new CriticDef { Id = "crit_lowrent", Name = "Benny Lark", Outlet = "the \"Cheap Eats\" guide", Column = "Cheap Eats", Street = "lowrent", FromMinute = 11 * 60 },
            new CriticDef { Id = "crit_nightlife", Name = "Vic Moreau", Outlet = "the \"Late Plate\" blog", Column = "Late Plate", Street = "nightlife", FromMinute = 20 * 60 },
            new CriticDef { Id = "crit_park", Name = "Hattie Bloom", Outlet = "The Daily Bite", Column = "Weekend Out", Street = "park", FromMinute = 11 * 60 },
            new CriticDef { Id = CriticFestival, Name = "Juno Park", Outlet = "Festival Fare", Column = "Festival Fare", Street = "", FromMinute = 0 },
            new CriticDef { Id = "crit_station", Name = "Omar Haddad", Outlet = "The Daily Bite", Column = "Platform Bites", Street = "station", FromMinute = 8 * 60 },
            new CriticDef { Id = "crit_theatre", Name = "Celeste Dupont", Outlet = "the \"Second Act\" magazine", Column = "Second Act", Street = "theatre", FromMinute = 17 * 60 }
        }, PlaceData.Critics);   // step 9.1

        public static CriticDef Critic(string id)
        {
            for (int i = 0; i < Critics.Length; i++) if (Critics[i].Id == id) return Critics[i];
            return null;
        }

        public static CriticDef StreetCritic(string street)
        {
            for (int i = 0; i < Critics.Length; i++) if (Critics[i].Street == street) return Critics[i];
            PlaceDef p = Place(street);   // step 9.2: a city's critic visits every street there
            for (int i = 0; p != null && i < Critics.Length; i++) if (Critics[i].City != null && Critics[i].City == p.City) return Critics[i];
            return null;
        }

        /// <summary>Step 5.1: the name of a place, or the id when there is no such place.</summary>
        public static string PlaceName(string id) { PlaceDef p = Place(id); return p == null ? id : p.Name; }

        public static PlaceDef Place(string id)
        {
            if (id == null) return null;
            for (int i = 0; i < Neighbourhoods.Length; i++) if (Neighbourhoods[i].Id == id) return Neighbourhoods[i];
            return null;
        }

        /// <summary>RULES §6 known bands.</summary>
        public static readonly BandDef[] Bands =
        {
            new BandDef { Id = "late",  Name = "Late night",    FromHour = 0, ToHour = 3 },
            new BandDef { Id = "night", Name = "Small hours",   FromHour = 3, ToHour = 6 },
            new BandDef { Id = "morn",  Name = "Early morning", FromHour = 6, ToHour = 9 }
        };

        /// <summary>RULES §6 cravings: Breakfast 6-10, Lunch 10-15, Afternoon 15-18, Dinner 18-22, Late 22-06.</summary>
        public static readonly double[] CraveHotDog = { 0.6, 1.0, 0.9, 1.0, 1.25 };
        public static readonly double[] CraveBurger = { 0.4, 1.0, 0.8, 1.1, 1.25 };
        public static readonly double[] CraveFries = { 0.3, 0.95, 1.0, 1.0, 1.35 };

        // ---------- spoilage groups (step 2.4) ----------

        public static readonly SpoilGroup[] SpoilGroups =
        {
            new SpoilGroup { Id = "A", Name = "Very fresh",              Nights = Balance.Storage.NightsA, WalkInNights = Balance.Storage.WalkInNightsA, Cooler = true },
            new SpoilGroup { Id = "B", Name = "Made in-house",           Nights = Balance.Storage.NightsB, WalkInNights = Balance.Storage.WalkInNightsB, Cooler = true },
            new SpoilGroup { Id = "C", Name = "Bakery and soft fresh",   Nights = Balance.Storage.NightsC, WalkInNights = Balance.Storage.WalkInNightsC, Cooler = true },
            new SpoilGroup { Id = "D", Name = "Grill and fryer basics",  Nights = Balance.Storage.NightsD, WalkInNights = Balance.Storage.WalkInNightsD, Cooler = true },
            new SpoilGroup { Id = "E", Name = "Dairy",                   Nights = Balance.Storage.NightsE, WalkInNights = Balance.Storage.WalkInNightsE, Cooler = true },
            new SpoilGroup { Id = "F", Name = "Week-long",               Nights = Balance.Storage.NightsF, WalkInNights = Balance.Storage.WalkInNightsF, Cooler = true },
            new SpoilGroup { Id = "G", Name = "Pantry and freezer",      Nights = Balance.Storage.NightsG, WalkInNights = Balance.Storage.WalkInNightsG, Cooler = false },
            new SpoilGroup { Id = "H", Name = "Drinks and dry goods",    Nights = Balance.Storage.NightsH, WalkInNights = Balance.Storage.WalkInNightsH, Cooler = false },
            new SpoilGroup { Id = "I", Name = "Tapped keg",              Nights = Balance.Storage.NightsF, WalkInNights = Balance.Storage.WalkInNightsF, Cooler = false }   // step 4.8: under the bar
        };

        /// <summary>Every stock item (menu items and extras) names its group here. New items just add a line.</summary>
        private static readonly Dictionary<string, string> ItemGroups = new Dictionary<string, string>
        {
            { Buns, "C" }, { HerbFries, "C" }, { BerryTea, "C" },
            { HotDog, "D" }, { Burger, "D" }, { Fries, "D" },
            { Cheese, "E" }, { Cocoa, "E" }, { PeppermintCocoa, "E" },
            { Lemonade, "F" }, { IcedCoffee, "F" }, { PumpkinLemonade, "F" },
            { Coffee, "G" },
            { Soda, "H" },
            { Horchata, "H" },  // step 3.7 (ingredients name their group in the Ingredients table)
            { Calamansi, "F" }, // menu pack 2
            { JasmineTea, "H" },  // menu pack 3
            { BarleyTea, "H" },  // menu pack 4
            { MangoLassi, "E" }, // menu pack 5
            { MasalaChai, "H" }, // menu pack 5
            { GreenTea, "H" },   // step 4.7
            { ThaiIcedTea, "H" },  // menu pack 6
            { VietCoffee, "H" },   // menu pack 7
            { MintTea, "H" },      // menu pack 8
            { MatchaLatte, "H" },  // menu pack 9
            { RootBeerFloat, "G" },  // menu pack 10
            { AguaFresca, "F" },     // menu pack 12
            { HouseWine, "H" },    // step 5.3
            { Cocktail, "H" },     // menu pack 14
            { CityGoods.AlpineChocolate, "H" }, { CityGoods.FlatWhite, "H" },   // step 9.4
            { CraftSoda, "H" },    // step 5.2
            { Cider, "H" }, { DraftBeer, "I" }, { HouseBrew, "I" }   // step 4.8
        };

        public static SpoilGroup GroupById(string id)
        {
            for (int i = 0; i < SpoilGroups.Length; i++) if (SpoilGroups[i].Id == id) return SpoilGroups[i];
            return null;
        }

        /// <summary>The spoilage group of a stock item. An item nobody listed counts as a long-lasting shelf item (group H).</summary>
        public static SpoilGroup GroupOf(string itemId)
        {
            string g;
            if (ItemGroups.TryGetValue(itemId, out g)) return GroupById(g);
            IngredientDef ing = Ingredient(itemId);
            return GroupById(ing != null ? ing.Group : "H");
        }

        /// <summary>Plural words for notices and the report: "hot dogs", "brioche buns".</summary>
        public static string PluralName(string itemId)
        {
            MenuItemDef d = Item(itemId);
            if (d != null) return d.RushLabel != null ? d.RushLabel : d.Name.ToLowerInvariant();
            ExtraDef x = Extra(itemId);
            if (x != null) return x.Name.ToLowerInvariant();
            IngredientDef ing = Ingredient(itemId);
            return ing != null ? ing.PluralName : itemId;
        }

        public static bool HasGroup(string itemId) { return ItemGroups.ContainsKey(itemId) || Ingredient(itemId) != null; }

        public static IngredientDef Ingredient(string id)
        {
            for (int i = 0; i < Ingredients.Length; i++) if (Ingredients[i].Id == id) return Ingredients[i];
            return null;
        }

        public static bool IsIngredient(string id) { return Ingredient(id) != null; }

        /// <summary>Stock that is not on the menu: an extra (buns, cheese) or an ingredient.</summary>
        public static bool IsSupply(string id) { return IsExtra(id) || IsIngredient(id); }

        /// <summary>The name of a stock item: menu item, extra or ingredient.</summary>
        public static string StockName(string id)
        {
            MenuItemDef d = Item(id);
            if (d != null) return d.Name;
            ExtraDef x = Extra(id);
            if (x != null) return x.Name;
            IngredientDef ing = Ingredient(id);
            return ing != null ? ing.Name : id;
        }

        /// <summary>"Used by: Margherita pizza, Pepperoni pizza, Calzone" for an ingredient or cheese; "" when no dish uses it.</summary>
        public static string UsedByText(string id)
        {
            List<string> l = new List<string>();
            if (id == PorkBones) return "Used for: broth";   // step 4.7: no dish takes them straight
            if (id == BeerKeg) return "Used for: Draft beer";   // step 4.8: tapped into the drinks
            if (id == HouseKeg) return "Used for: House brew";
            for (int i = 0; i < Items.Length; i++) if (Items[i].FoundIn == null && Items[i].Uses != null && Array.IndexOf(Items[i].Uses, id) >= 0) l.Add(Items[i].Id == Tacos ? "Tacos" : Items[i].Name);
            return l.Count == 0 ? "" : "Used by: " + string.Join(", ", l.ToArray());
        }

        /// <summary>Index into <see cref="Cuisines"/>, or -1 for neutral.</summary>
        public static int CuisineIndex(string cuisine) { return Array.IndexOf(Cuisines, cuisine); }
        public static string CuisineName(string cuisine) { int i = CuisineIndex(cuisine); return i < 0 ? "Neutral" : CuisineNames[i]; }

        /// <summary>The cuisine a sold item counts for ("" = neutral). Day-old specials are American.</summary>
        public static string CuisineOf(string itemId)
        {
            if (itemId == SpecialDog || itemId == SpecialFries) return American;
            MenuItemDef d = Item(itemId);
            return d == null ? "" : d.Cuisine;
        }

        public static MenuItemDef Item(string id)
        {
            MenuItemDef[] items = Items;
            for (int i = 0; i < items.Length; i++) if (items[i].Id == id) return items[i];
            return _own == null ? null : _own.Gone(id);   // step 6.14: a dish removed today, for guests who already ordered it
        }

        /// <summary>Step 6.14: the cook factor of an own dish.</summary>
        internal static double OwnCookFactor(string id) { return _own == null ? 0.0 : _own.CookFactor(id); }

        public static ProductDef Product(string id)
        {
            for (int i = 0; i < Products.Length; i++) if (Products[i].Id == id) return Products[i];
            return null;
        }

        public static SupplierDef Supplier(string id)
        {
            for (int i = 0; i < Suppliers.Length; i++) if (Suppliers[i].Id == id) return Suppliers[i];
            return null;
        }

        public static ExtraDef Extra(string id)
        {
            for (int i = 0; i < Extras.Length; i++) if (Extras[i].Id == id) return Extras[i];
            return null;
        }

        /// <summary>True for an ingredient that is not a menu item (brioche buns, cheese).</summary>
        public static bool IsExtra(string id) { return Extra(id) != null; }

        /// <summary>The extra that improves this food (buns for hot dogs and burgers, cheese for fries and specials), or null.</summary>
        public static ExtraDef ExtraFor(string foodId)
        {
            for (int i = 0; i < Extras.Length; i++)
                for (int k = 0; k < Extras[i].Boosts.Length; k++) if (Extras[i].Boosts[k] == foodId) return Extras[i];
            return null;
        }

        /// <summary>Is this supplier open when <paramref name="chaptersCompleted"/> chapters are done?</summary>
        public static bool SupplierUnlocked(string supplierId, int chaptersCompleted)
        {
            SupplierDef d = Supplier(supplierId);
            return d == null || chaptersCompleted >= d.UnlockChapters;
        }

        /// <summary>"Unlocks at: Chapter 2 done" for a closed supplier, or null when it is open.</summary>
        public static string SupplierLockText(string supplierId, int chaptersCompleted)
        {
            SupplierDef d = Supplier(supplierId);
            if (d == null || chaptersCompleted >= d.UnlockChapters) return null;
            return "Unlocks at: Chapter " + d.UnlockChapters + " done";
        }

        public static RushDef RushFor(string itemId)
        {
            for (int i = 0; i < Rush.Length; i++) if (Rush[i].ItemId == itemId) return Rush[i];
            return null;
        }

        // ---------- furniture (step 3.1) ----------

        public const string FurnTableClassic = "table_classic";
        public const string FurnTableBistro = "table_bistro";
        public const string FurnTablePicnic = "table_picnic";
        public const string FurnBench = "bench";
        public const string FurnTableSquare = "table_square";
        public const string FurnBooth = "booth";
        public const string FurnAwning = "awning";           // step 4.5: the four upgrades
        public const string FurnHeater = "patio_heater";
        public const string FurnNeon = "neon_sign";
        public const string FurnSpeaker = "music_speaker";
        public const string FurnGrill = "m_grill";           // step 3.3: the kitchen's machines
        public const string FurnFryer = "m_fryer";
        public const string FurnDrinks = "m_drinks";
        public const string FurnTill2 = "m_till2";           // step 3.4: the second till (window 2)
        public const string FurnWalkIn = "m_walkin";         // step 3.6: the walk-in cooler

        private static readonly string[] TableColors = { "Natural", "White", "Teal" };
        private static readonly string[] BenchColors = { "Natural", "White", "Teal" };

        private static readonly string[] BothVenues = { Balance.Build.StandVenue, Balance.City.RestaurantVenue };
        private static readonly string[] RestaurantOnly = { Balance.City.RestaurantVenue };

        // square table 2.0 x 2.0 m: one chair on each side; booth 2.0 x 1.5 m: two seats on each long side (all inside the footprint)
        private static SeatSpot[] SquareSeats() { return new[] { new SeatSpot(-0.8, 0), new SeatSpot(0.8, 0), new SeatSpot(0, -0.8), new SeatSpot(0, 0.8) }; }
        private static SeatSpot[] BoothSeats() { return new[] { new SeatSpot(-0.5, -0.6), new SeatSpot(0.5, -0.6), new SeatSpot(-0.5, 0.6), new SeatSpot(0.5, 0.6) }; }

        private static SeatSpot[] TwoChairs() { return new[] { new SeatSpot(-Balance.Build.ChairOffsetX, 0), new SeatSpot(Balance.Build.ChairOffsetX, 0) }; }

        /// <summary>Everything you can place (the Shop). Prices and cozy points are the spec's; footprints and seat spots follow the models.</summary>
        public static readonly FurnitureDef[] Furniture =
        {
            new FurnitureDef { Id = FurnTableClassic, Name = "Classic table", Kind = FurnitureDef.KindTable,   Style = FurnitureDef.StyleRustic, Price = 150, W = 4, D = 2, SeatSpots = TwoChairs(), Cozy = 0,   ColorNames = TableColors, Venues = BothVenues },
            new FurnitureDef { Id = FurnTableBistro,  Name = "Bistro table",  Kind = FurnitureDef.KindTable,   Style = FurnitureDef.StyleModern, Price = 180, W = 4, D = 2, SeatSpots = TwoChairs(), Cozy = 0.5, ColorNames = TableColors, Venues = BothVenues },
            new FurnitureDef { Id = FurnTablePicnic,  Name = "Picnic table",  Kind = FurnitureDef.KindTable,   Style = FurnitureDef.StyleCute,   Price = 260, W = 4, D = 4, SeatSpots = new[] { new SeatSpot(-0.8, 0), new SeatSpot(0.8, 0), new SeatSpot(0, -0.8), new SeatSpot(0, 0.8) }, Cozy = 1, ColorNames = TableColors },
            new FurnitureDef { Id = FurnBench,        Name = "Bench",         Kind = FurnitureDef.KindSeating, Style = FurnitureDef.StyleRustic, Price = 90,  W = 3, D = 1, SeatSpots = new[] { new SeatSpot(-0.4, 0), new SeatSpot(0.4, 0) }, Cozy = 0, ColorNames = BenchColors, Venues = BothVenues },
            new FurnitureDef { Id = "plant_pot",      Name = "Potted plant",  Kind = FurnitureDef.KindDecor,   Style = FurnitureDef.StyleCute,   Price = 20,  W = 1, D = 1, Cozy = 1, ColorNames = new[] { "Terracotta", "White" }, Venues = BothVenues },
            new FurnitureDef { Id = "planter_box",    Name = "Flower box",    Kind = FurnitureDef.KindDecor,   Style = FurnitureDef.StyleRustic, Price = 35,  W = 2, D = 1, Cozy = 1, ColorNames = new[] { "Natural", "White", "Teal" }, Venues = BothVenues },
            new FurnitureDef { Id = "big_planter",    Name = "Big planter",   Kind = FurnitureDef.KindDecor,   Style = FurnitureDef.StyleRustic, Price = 45,  W = 2, D = 2, Cozy = 2, ColorNames = new[] { "Natural", "White" }, Venues = BothVenues },
            new FurnitureDef { Id = "string_lights",  Name = "String lights", Kind = FurnitureDef.KindDecor,   Style = FurnitureDef.StyleCute,   Price = 60,  W = 4, D = 1, Cozy = 2, ColorNames = new[] { "Warm", "Pastel" } },
            new FurnitureDef { Id = "parasol",        Name = "Parasol",       Kind = FurnitureDef.KindDecor,   Style = FurnitureDef.StyleModern, Price = 80,  W = 2, D = 2, Cozy = 2, ColorNames = new[] { "Cream", "Teal", "Coral" } },
            new FurnitureDef { Id = "street_lamp",    Name = "Street lamp",   Kind = FurnitureDef.KindDecor,   Style = FurnitureDef.StyleModern, Price = 120, W = 1, D = 1, Cozy = 2 },
            // step 3.2: sold in the restaurant only
            new FurnitureDef { Id = FurnTableSquare,  Name = "Square table",  Kind = FurnitureDef.KindTable,   Style = FurnitureDef.StyleModern, Price = 220, W = 4, D = 4, SeatSpots = SquareSeats(), Cozy = 0.5, ColorNames = TableColors, Venues = RestaurantOnly },
            new FurnitureDef { Id = FurnBooth,        Name = "Booth",         Kind = FurnitureDef.KindTable,   Style = FurnitureDef.StyleRustic, Price = 340, W = 4, D = 3, SeatSpots = BoothSeats(), Cozy = 1.5, ColorNames = TableColors, Venues = RestaurantOnly },
            new FurnitureDef { Id = "floor_lamp",     Name = "Floor lamp",    Kind = FurnitureDef.KindDecor,   Style = FurnitureDef.StyleModern, Price = 65,  W = 1, D = 1, Cozy = 1.5, Venues = RestaurantOnly },
            new FurnitureDef { Id = "wall_art",       Name = "Framed print",  Kind = FurnitureDef.KindDecor,   Style = FurnitureDef.StyleCute,   Price = 55,  W = 2, D = 1, Cozy = 1.5, Venues = RestaurantOnly },
            // step 4.5: upgrades with an effect (once per area), in the Shop from Chapter 4
            new FurnitureDef { Id = FurnAwning,  Name = "Awning",        Kind = FurnitureDef.KindDecor, Style = FurnitureDef.StyleRustic, Price = Balance.Upgrades2.AwningPrice,  W = 4, D = 1, Cozy = 1,   Venues = BothVenues, UnlockChapters = Balance.Upgrades2.UnlockChapters,
                Effect = "Shade: summer days and heat waves, passersby x1.1 and seated guests +0.2. Shelter: passersby x1.1 while it rains." },
            new FurnitureDef { Id = FurnHeater,  Name = "Patio heater",  Kind = FurnitureDef.KindDecor, Style = FurnitureDef.StyleModern, Price = Balance.Upgrades2.HeaterPrice,  W = 1, D = 1, Cozy = 1,   Venues = BothVenues, UnlockChapters = Balance.Upgrades2.UnlockChapters,
                Effect = "Winter and snow days: passersby x1.1 and seated guests +0.2. Gas: $3 a day in winter." },
            new FurnitureDef { Id = FurnNeon,    Name = "Neon sign",     Kind = FurnitureDef.KindDecor, Style = FurnitureDef.StyleModern, Price = Balance.Upgrades2.NeonPrice,    W = 2, D = 1, Cozy = 0.5, Venues = BothVenues, UnlockChapters = Balance.Upgrades2.UnlockChapters,
                Effect = "From 20:00: passersby x1.2." },
            new FurnitureDef { Id = FurnSpeaker, Name = "Music speaker", Kind = FurnitureDef.KindDecor, Style = FurnitureDef.StyleCute,   Price = Balance.Upgrades2.SpeakerPrice, W = 1, D = 1, Cozy = 1,   Venues = BothVenues, UnlockChapters = Balance.Upgrades2.UnlockChapters,
                Effect = "Seated guests stay 15% longer and rate +0.15." },
            // step 4.7: the ramen bar, a long counter with three stools in a row
            new FurnitureDef { Id = FurnRamenBar, Name = "Ramen bar", Kind = FurnitureDef.KindTable, Style = FurnitureDef.StyleRustic, Price = 260, W = 4, D = 2, SeatSpots = new[] { new SeatSpot(-0.65, 0.25), new SeatSpot(0, 0.25), new SeatSpot(0.65, 0.25) }, Cozy = 1, ColorNames = TableColors, Venues = RestaurantOnly },
            new FurnitureDef { Id = FurnFineSet, Name = "Fine table set", Kind = FurnitureDef.KindTable, Style = FurnitureDef.StyleModern, Price = Balance.Chef.FineSetPrice, W = 4, D = 2, SeatSpots = TwoChairs(), Cozy = Balance.Chef.FineSetCozy, ColorNames = TableColors, Venues = RestaurantOnly, UnlockChapters = Balance.Chef.UnlockChapters }   // step 5.3
        };

        /// <summary>
        /// Step 3.3: the machines of a restaurant kitchen. They are not bought: they come with the kitchen (free, one of each, the fryer once you own the
        /// Fryer upgrade) and can be moved and turned. Kept apart from <see cref="Furniture"/> so the Shop's furniture tabs never list them.
        /// </summary>
        public static readonly FurnitureDef[] Machines =
        {
            new FurnitureDef { Id = FurnGrill,  Name = "Grill",          Kind = FurnitureDef.KindMachine, Machine = FurnitureDef.MachineGrill,  Style = FurnitureDef.StyleModern, Price = 0, W = 3, D = 2, Cozy = 0, Venues = RestaurantOnly },
            new FurnitureDef { Id = FurnFryer,  Name = "Fryer",          Kind = FurnitureDef.KindMachine, Machine = FurnitureDef.MachineFryer,  Style = FurnitureDef.StyleModern, Price = 0, W = 2, D = 2, Cozy = 0, Venues = RestaurantOnly },
            new FurnitureDef { Id = FurnDrinks, Name = "Drinks station", Kind = FurnitureDef.KindMachine, Machine = FurnitureDef.MachineDrinks, Style = FurnitureDef.StyleModern, Price = 0, W = 2, D = 1, Cozy = 0, Venues = RestaurantOnly }
        };

        /// <summary>
        /// Step 3.4: the second till. A fixed item on the counter strip (no move, no turn), bought in the Shop's Kitchen tab, restaurant only. It is not in
        /// <see cref="Machines"/> (those are the three that come with the kitchen). The second grill and second fryer are second copies of the grill and fryer.
        /// </summary>
        public static readonly FurnitureDef Till2 =
            new FurnitureDef { Id = FurnTill2, Name = "Second till", Kind = FurnitureDef.KindMachine, Machine = FurnitureDef.MachineTill, Style = FurnitureDef.StyleModern,
                Price = Balance.Kitchen.Till2Price, W = 1, D = 1, Cozy = 0, Fixed = true, Venues = RestaurantOnly };

        /// <summary>Step 3.6: the walk-in cooler. A fixed item behind the kitchen's back wall (not on the walk grid), bought in the Shop's Kitchen tab.</summary>
        public static readonly FurnitureDef WalkIn =
            new FurnitureDef { Id = FurnWalkIn, Name = "Walk-in cooler", Kind = FurnitureDef.KindMachine, Machine = FurnitureDef.MachineWalkIn, Style = FurnitureDef.StyleModern,
                Price = Balance.Storage.WalkInPrice, W = 4, D = 3, Cozy = 0, Fixed = true, Venues = RestaurantOnly };

        public const string FurnOven = "m_oven";             // step 3.7: the big machines
        public const string FurnPasta = "m_pasta";
        public const string FurnPlancha = "m_plancha";
        public const string FurnSteamer = "m_steamer";
        public const string FurnWok = "m_wok";               // menu pack 2
        public const string FurnBamboo = "m_bamboo";         // menu pack 3
        public const string FurnKoreanGrill = "m_kgrill";    // menu pack 4
        public const string FurnTandoor = "m_tandoor";       // menu pack 5
        public const string FurnRotisserie = "m_rotisserie";   // menu pack 8
        public const string FurnStockPot = "m_stockpot";     // step 4.7
        public const string FurnBar = "m_bar";               // step 4.8
        public const string FurnTaps = "m_taps";             // step 4.8
        public const string FurnNoodle = "m_noodle";
        public const string FurnRamenBar = "ramen_bar";
        public const string FurnRange = "m_range", FurnWineFridge = "m_winefridge", FurnFineSet = "fine_set";   // step 5.3

        /// <summary>Step 3.7: the big machines for Italian and Mexican food: bought in the Shop's Kitchen tab, one of each, restaurant only.</summary>
        public static readonly FurnitureDef[] BigMachines =
        {
            new FurnitureDef { Id = FurnOven,    Name = "Pizza oven",   Kind = FurnitureDef.KindMachine, Machine = FurnitureDef.MachineOven,    Style = FurnitureDef.StyleModern, Price = Balance.Cuisine.OvenPrice,    W = 3, D = 2, Big = true, Venues = RestaurantOnly },
            new FurnitureDef { Id = FurnPasta,   Name = "Pasta cooker", Kind = FurnitureDef.KindMachine, Machine = FurnitureDef.MachinePasta,   Style = FurnitureDef.StyleModern, Price = Balance.Cuisine.PastaPrice,   W = 2, D = 2, Big = true, Venues = RestaurantOnly },
            new FurnitureDef { Id = FurnPlancha, Name = "Plancha",      Kind = FurnitureDef.KindMachine, Machine = FurnitureDef.MachinePlancha, Style = FurnitureDef.StyleModern, Price = Balance.Cuisine.PlanchaPrice, W = 3, D = 2, Big = true, Venues = RestaurantOnly },
            new FurnitureDef { Id = FurnSteamer, Name = "Steamer",      Kind = FurnitureDef.KindMachine, Machine = FurnitureDef.MachineSteamer, Style = FurnitureDef.StyleModern, Price = Balance.Cuisine.SteamerPrice, W = 2, D = 1, Big = true, Venues = RestaurantOnly },
            new FurnitureDef { Id = FurnWok,     Name = "Wok burner",   Kind = FurnitureDef.KindMachine, Machine = FurnitureDef.MachineWok,     Style = FurnitureDef.StyleModern, Price = Balance.Cuisine.WokPrice,     W = 2, D = 2, Big = true, Venues = RestaurantOnly },   // menu pack 2
            new FurnitureDef { Id = FurnBamboo,  Name = "Bamboo steamer", Kind = FurnitureDef.KindMachine, Machine = FurnitureDef.MachineBamboo, Style = FurnitureDef.StyleModern, Price = Balance.Cuisine.BambooPrice, W = 2, D = 1, Big = true, Venues = RestaurantOnly },   // menu pack 3
            new FurnitureDef { Id = FurnKoreanGrill, Name = "Korean grill", Kind = FurnitureDef.KindMachine, Machine = FurnitureDef.MachineKoreanGrill, Style = FurnitureDef.StyleModern, Price = Balance.Cuisine.KoreanGrillPrice, W = 2, D = 1, Big = true, Venues = RestaurantOnly },   // menu pack 4
            new FurnitureDef { Id = FurnTandoor, Name = "Tandoor", Kind = FurnitureDef.KindMachine, Machine = FurnitureDef.MachineTandoor, Style = FurnitureDef.StyleModern, Price = Balance.Cuisine.TandoorPrice, W = 2, D = 2, Big = true, Venues = RestaurantOnly },   // menu pack 5
            new FurnitureDef { Id = FurnStockPot, Name = "Stock pot", Kind = FurnitureDef.KindMachine, Machine = FurnitureDef.MachineStockPot, Style = FurnitureDef.StyleModern, Price = Balance.Cuisine.StockPotPrice, W = 2, D = 2, Big = true, Venues = RestaurantOnly },   // step 4.7
            new FurnitureDef { Id = FurnNoodle, Name = "Noodle boiler", Kind = FurnitureDef.KindMachine, Machine = FurnitureDef.MachineNoodle, Style = FurnitureDef.StyleModern, Price = Balance.Cuisine.NoodlePrice, W = 2, D = 1, Big = true, Venues = RestaurantOnly },   // step 4.7
            new FurnitureDef { Id = FurnBar, Name = "Bar counter", Kind = FurnitureDef.KindMachine, Machine = FurnitureDef.MachineBar, Style = FurnitureDef.StyleModern, Price = Balance.Cuisine.BarPrice, W = 3, D = 1, Big = true, Venues = RestaurantOnly },   // step 4.8
            new FurnitureDef { Id = FurnTaps, Name = "Beer taps", Kind = FurnitureDef.KindMachine, Machine = FurnitureDef.MachineTaps, Style = FurnitureDef.StyleModern, Price = Balance.Cuisine.TapsPrice, W = 2, D = 1, Big = true, Venues = RestaurantOnly },   // step 4.8
            new FurnitureDef { Id = FurnRange, Name = "Range + oven", Kind = FurnitureDef.KindMachine, Machine = FurnitureDef.MachineRange, Style = FurnitureDef.StyleModern, Price = Balance.Chef.RangePrice, W = 3, D = 2, Big = true, Venues = RestaurantOnly, UnlockChapters = Balance.Chef.UnlockChapters },   // step 5.3
            new FurnitureDef { Id = FurnWineFridge, Name = "Wine fridge", Kind = FurnitureDef.KindMachine, Machine = FurnitureDef.MachineWineFridge, Style = FurnitureDef.StyleModern, Price = Balance.Chef.WineFridgePrice, W = 1, D = 1, Big = true, Venues = RestaurantOnly, UnlockChapters = Balance.Chef.UnlockChapters },
            new FurnitureDef { Id = FurnRotisserie, Name = "Vertical rotisserie", Kind = FurnitureDef.KindMachine, Machine = FurnitureDef.MachineRotisserie, Style = FurnitureDef.StyleModern, Price = Balance.Cuisine.RotisseriePrice, W = 2, D = 1, Big = true, Venues = RestaurantOnly }   // menu pack 8
        };

        /// <summary>The supplier that must be open before this big machine can be bought, or null.</summary>
        public static string SupplierForMachine(string role)
        {
            if (role == FurnitureDef.MachineOven || role == FurnitureDef.MachinePasta) return SupDeli;
            if (role == FurnitureDef.MachinePlancha || role == FurnitureDef.MachineSteamer) return SupMercado;
            if (role == FurnitureDef.MachineWok) return SupSariSari;   // menu pack 2
            if (role == FurnitureDef.MachineBamboo) return SupAsian;   // menu pack 3
            if (role == FurnitureDef.MachineKoreanGrill) return SupKorean;   // menu pack 4
            if (role == FurnitureDef.MachineTandoor) return SupSpice;   // menu pack 5
            if (role == FurnitureDef.MachineRotisserie) return SupMedit;   // menu pack 8
            if (role == FurnitureDef.MachineStockPot || role == FurnitureDef.MachineNoodle) return SupAsian;   // step 4.7
            if (role == FurnitureDef.MachineTaps) return SupBrewery;   // step 4.8 (the bar counter needs no supplier)
            return null;
        }

        /// <summary>Step 8.8: the pet's basket. Not in <see cref="Furniture"/>: the Shop shows it only with a pet, and it costs nothing.</summary>
        public const string FurnPetBasket = "pet_basket";
        public static readonly FurnitureDef PetBasket =
            new FurnitureDef { Id = FurnPetBasket, Name = "Pet basket", Kind = FurnitureDef.KindDecor, Style = FurnitureDef.StyleCute, Price = 0, W = 1, D = 1, Cozy = 0, Venues = RestaurantOnly, Effect = "Free with your pet: it sleeps here." };

        public static FurnitureDef FurnitureItem(string id)
        {
            if (id == FurnPetBasket) return PetBasket;
            for (int i = 0; i < BigMachines.Length; i++) if (BigMachines[i].Id == id) return BigMachines[i];
            for (int i = 0; i < Furniture.Length; i++) if (Furniture[i].Id == id) return Furniture[i];
            for (int i = 0; i < Machines.Length; i++) if (Machines[i].Id == id) return Machines[i];
            if (id == FurnTill2) return Till2;
            if (id == FurnWalkIn) return WalkIn;
            return null;
        }

        /// <summary>Step 3.4: what a bought copy costs: the second till, the second grill, the second fryer (0 for anything else).</summary>
        public static double CopyPrice(string role)
        {
            if (role == FurnitureDef.MachineTill) return Balance.Kitchen.Till2Price;
            if (role == FurnitureDef.MachineGrill) return Balance.Kitchen.Grill2Price;
            if (role == FurnitureDef.MachineFryer) return Balance.Kitchen.Fryer2Price;
            if (role == FurnitureDef.MachineWalkIn) return Balance.Storage.WalkInPrice;
            for (int i = 0; i < BigMachines.Length; i++) if (BigMachines[i].Machine == role) return BigMachines[i].Price;
            return 0.0;
        }

        /// <summary>Step 3.4: how many of this machine a kitchen can hold (the drinks station and the till: 1, grill and fryer: 2).</summary>
        public static int MaxCopies(string role, bool ownBuilding = false)
        {
            return role == FurnitureDef.MachineGrill || role == FurnitureDef.MachineFryer ? (ownBuilding ? Balance.Lot.MaxCopies : Balance.Kitchen.MaxPerMachine) : 1;   // step 5.4: three in your own
        }

        /// <summary>The machine with this role ("grill", "fryer", "drinks"), or null.</summary>
        public static FurnitureDef MachineFor(string role)
        {
            for (int i = 0; i < Machines.Length; i++) if (Machines[i].Machine == role) return Machines[i];
            for (int i = 0; i < BigMachines.Length; i++) if (BigMachines[i].Machine == role) return BigMachines[i];
            if (role == FurnitureDef.MachineTill) return Till2;
            if (role == FurnitureDef.MachineWalkIn) return WalkIn;
            return null;
        }

        public static UpgradeDef Upgrade(string id)
        {
            for (int i = 0; i < Upgrades.Length; i++) if (Upgrades[i].Id == id) return Upgrades[i];
            return null;
        }

        public static LoanDef Loan(string id)
        {
            if (id == null) return null;
            for (int i = 0; i < Loans.Length; i++) if (Loans[i].Id == id) return Loans[i];
            return null;
        }

        public static EventDef Event(string id)
        {
            for (int i = 0; i < Events.Length; i++) if (Events[i].Id == id) return Events[i];
            if (id == EventSnow) return SnowDay;
            for (int i = 0; i < Holidays.Length; i++) if (Holidays[i].Id == id) return Holidays[i];
            return NewEvent(id) ?? World.Event(id) ?? Events[0];   // step 9.2
        }

        /// <summary>True when this item or product is sold in this season (all-year ones always).</summary>
        public static bool InSeason(Season? onlyIn, Season now) { return onlyIn == null || onlyIn.Value == now; }

        /// <summary>The seasonal drinks, in the order a drinker considers them (before coffee, iced coffee and cocoa).</summary>
        public static readonly string[] SeasonalDrinks = { BerryTea, PumpkinLemonade, PeppermintCocoa };

        public static BandDef BandAt(double hour)
        {
            for (int i = 0; i < Bands.Length; i++) if (hour >= Bands[i].FromHour && hour < Bands[i].ToHour) return Bands[i];
            return null;
        }
    }
}
