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
        public bool Hidden;          // step 3.1: not listed in the Shop (the id still works for old saves)
    }

    /// <summary>A spoilage group (step 2.4): how many nights food keeps in the fridge, and whether it takes cooler space.</summary>
    public sealed class SpoilGroup
    {
        public string Id;            // "A" ... "H"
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
        public int MapX, MapY;           // cell on the 3 x 2 map grid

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
        public const string HolNewYear = "hol_new_year";

        public const string LoanSmall = "loan_small";
        public const string LoanBusiness = "loan_business";
        public const string LoanExpansion = "loan_expansion";

        public const string EventQuiet = "quiet";

        /// <summary>RULES §3 menu: default price, limits, how you get it.</summary>
        public static readonly MenuItemDef[] Items =
        {
            new MenuItemDef { Id = HotDog,   Name = "Hot dog",      DefaultPrice = 4.0, MinPrice = 1.0, MaxPrice = 12.0, IsDrink = false, RequiresUpgrade = null,      RushLabel = "hot dogs" },
            new MenuItemDef { Id = Soda,     Name = "Soda",         DefaultPrice = 2.0, MinPrice = 0.5, MaxPrice = 8.0,  IsDrink = true,  RequiresUpgrade = null,      RushLabel = "sodas" },
            new MenuItemDef { Id = Fries,    Name = "Fries",        DefaultPrice = 3.0, MinPrice = 1.0, MaxPrice = 10.0, IsDrink = false, RequiresUpgrade = UpFryer,   RushLabel = "fries" },
            new MenuItemDef { Id = Burger,   Name = "Cheeseburger", DefaultPrice = 6.0, MinPrice = 2.0, MaxPrice = 14.0, IsDrink = false, RequiresUpgrade = UpBurger,  RushLabel = "burgers" },
            new MenuItemDef { Id = Lemonade, Name = "Lemonade",     DefaultPrice = 2.5, MinPrice = 0.5, MaxPrice = 8.0,  IsDrink = true,  RequiresUpgrade = UpLemonade, RushLabel = "lemonade" },
            new MenuItemDef { Id = Cocoa,       Name = "Hot cocoa",   DefaultPrice = 3.0, MinPrice = 0.5, MaxPrice = 9.0,  IsDrink = true,  RequiresUpgrade = UpCocoaPot, RushLabel = "cocoa" },
            new MenuItemDef { Id = Coffee,      Name = "Coffee",      DefaultPrice = 3.0, MinPrice = 0.5, MaxPrice = 9.0,  IsDrink = true,  RequiresUpgrade = UpEspresso, RushLabel = "coffee" },
            new MenuItemDef { Id = IcedCoffee,  Name = "Iced coffee", DefaultPrice = 4.0, MinPrice = 0.5, MaxPrice = 10.0, IsDrink = true,  RequiresUpgrade = UpEspresso, RushLabel = "iced coffee" },
            // step 1.2 seasonal menu (only sold in their season; no rush deliveries)
            new MenuItemDef { Id = HerbFries,       Name = "Spring herb fries", DefaultPrice = 3.5,  MinPrice = 1.0, MaxPrice = 10.0, IsDrink = false, RequiresUpgrade = UpHerbFries,  RushLabel = "herbs",      OnlyIn = Season.Spring },
            new MenuItemDef { Id = BerryTea,        Name = "Berry iced tea",    DefaultPrice = 2.75, MinPrice = 0.5, MaxPrice = 8.0,  IsDrink = true,  RequiresUpgrade = UpBerryTea,   RushLabel = "berry tea",  OnlyIn = Season.Summer },
            new MenuItemDef { Id = PumpkinLemonade, Name = "Pumpkin lemonade",  DefaultPrice = 3.25, MinPrice = 0.5, MaxPrice = 9.0,  IsDrink = true,  RequiresUpgrade = UpPumpkin,    RushLabel = "pumpkin lemonade", OnlyIn = Season.Autumn },
            new MenuItemDef { Id = PeppermintCocoa, Name = "Peppermint cocoa",  DefaultPrice = 3.5,  MinPrice = 0.5, MaxPrice = 9.0,  IsDrink = true,  RequiresUpgrade = UpPeppermint, RushLabel = "peppermint cocoa", OnlyIn = Season.Winter }
        };

        /// <summary>Step 1.1 suppliers. The first four are open from the start; the others open when a chapter is completed.</summary>
        public static readonly SupplierDef[] Suppliers =
        {
            new SupplierDef { Id = "bulk",    Name = "Bulk Foods Co.",  UnlockChapters = 0, Delivers = "wholesale food",              Blurb = "Big packs, low prices." },
            new SupplierDef { Id = "butcher", Name = "Local butcher",   UnlockChapters = 0, Delivers = "the butcher's meat",          Blurb = "Small packs of better meat." },
            new SupplierDef { Id = "corner",  Name = "Corner store",    UnlockChapters = 0, Delivers = "6-packs of soda",             Blurb = "Small packs, better soda." },
            new SupplierDef { Id = "farm",    Name = "Farm stand",      UnlockChapters = 0, Delivers = "farm produce",                Blurb = "Fresh potatoes, lemons and premium patties." },
            new SupplierDef { Id = "bakery",  Name = "Rosa's Bakery",   UnlockChapters = 1, Delivers = "brioche buns",                Blurb = "Brioche buns make every hot dog and burger better." },
            new SupplierDef { Id = "dairy",   Name = "Dairy co-op",     UnlockChapters = 2, Delivers = "cheese and milk + cocoa",     Blurb = "Cheese for fries and specials, and cocoa for the cocoa pot." },
            new SupplierDef { Id = "roaster", Name = "Coffee roaster",  UnlockChapters = 3, Delivers = "coffee beans and cold brew",  Blurb = "Beans and cold brew for the espresso machine." },
            new SupplierDef { Id = SupMarket, Name = "Seasonal market", UnlockChapters = 4, Delivers = "summer berries and autumn pumpkins", Blurb = "What's in season: berries in summer, pumpkins in autumn." },
            new SupplierDef { Id = Balance.CashCarry.Supplier, Name = "Cash & Carry", UnlockChapters = 0, Delivers = "wholesale packs", Blurb = "Huge packs at the lowest prices. Standard quality only.", NeedsRestaurant = true }   // step 3.6
        };

        /// <summary>Extras: ingredients that lift the quality of the food they go on while they are in stock.</summary>
        public static readonly ExtraDef[] Extras =
        {
            new ExtraDef { Id = Buns,   Name = "Brioche buns", SupplierId = "bakery", Boosts = new[] { HotDog, Burger },                   QualityBonus = Balance.Suppliers.ExtraQualityBonus, Hint = "+0.5 quality on hot dogs and burgers" },
            new ExtraDef { Id = Cheese, Name = "Cheese",       SupplierId = "dairy",  Boosts = new[] { Fries, SpecialDog, SpecialFries },  QualityBonus = Balance.Suppliers.ExtraQualityBonus, Hint = "+0.5 quality on fries and day-old specials" }
        };

        /// <summary>RULES §4 supplier packs (overnight order).</summary>
        public static readonly ProductDef[] Products =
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
            new ProductDef { Id = "cc_soda", Short = "soda", ItemId = Soda, Name = "Big soda case", Supplier = "Cash & Carry", SupplierId = Balance.CashCarry.Supplier, Portions = Balance.CashCarry.SodaPortions, PackPrice = Balance.CashCarry.SodaPrice, Quality = Balance.CashCarry.Quality }
        };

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
            new UpgradeDef { Id = UpPeppermint, Name = "Peppermint cocoa recipe", Where = "Recipes",Price = 50, IsRecipe = true, Description = "Winter only. Hot cocoa with a candy-cane kick, huge on cold evenings.", NeedsSupplier = "dairy", NeedsUpgrade = UpCocoaPot }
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
            new EventDef { Id = HolHarvest,     HolidayDay = 40, HolidayName = "Harvest & Halloween", Headline = "Holiday: Harvest & Halloween", Text = "Pumpkins on every step and kids in costumes. Have some candy ready.", GuestMultiplier = 1.2, SodaMultiplier = 1.0, PumpkinMultiplier = 1.5 },
            new EventDef { Id = HolWinter,      HolidayDay = 52, HolidayName = "Winter holidays",     Headline = "Holiday: Winter holidays",     Text = "Lights on every window and shoppers everywhere. Cocoa weather, and a good day to thank your regulars.", GuestMultiplier = 1.3, SodaMultiplier = 0.9, CocoaMultiplier = 2.0 },
            new EventDef { Id = HolNewYear,     HolidayDay = 56, HolidayName = "New Year's Eve",      Headline = "Holiday: New Year's Eve",      Text = "The last day of the year. Crowds build all evening for the midnight countdown.", GuestMultiplier = 1.1, SodaMultiplier = 1.2, LateMultiplier = 1.8 }
        };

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
        /// Step 3.2: the five neighbourhoods (the corner street is your stand). Starting numbers for the 3.8 balance pass. The Traffic numbers are higher
        /// than the spec's first guess (1.35 / 1.15 / 1.35 / 1.25): the service line, not the street, limits how many people you can serve, so the BalanceSim
        /// player (tools/BalanceSim city) only beat the stand after rent with these (see PROGRESS).
        /// </summary>
        public static readonly PlaceDef[] Neighbourhoods =
        {
            CornerStreet,
            new PlaceDef { Id = "office", Name = "Office block", RentPerNight = 90, Traffic = 2.4, Lunch = 1.8, Evening = 0.6, Late = 0.3, Night = 0.05, AfterBars = 0.05, Commute = 1.4, Weekend = 0.4, PriceSense = 0.8, Crowd = "Huge lunch, empty at night", GoodFor = "Fast food, many cooks at noon", MapX = 0, MapY = 0 },
            new PlaceDef { Id = "lowrent", Name = "Lower-rent block", RentPerNight = 45, Traffic = 1.5, Lunch = 0.85, Evening = 1.2, Late = 1.2, Night = 0.4, AfterBars = 0.3, Commute = 0.9, Weekend = 1.0, PriceSense = 1.4, Crowd = "Spread out, price sensitive", GoodFor = "Cheap menu, long hours", MapX = 2, MapY = 0 },
            new PlaceDef { Id = "nightlife", Name = "Nightlife street", RentPerNight = 120, Traffic = 1.8, Lunch = 0.6, Evening = 1.4, Late = 1.8, Night = 0.8, AfterBars = 2.2, Commute = 0.2, Weekend = 1.3, PriceSense = 0.9, Crowd = "Big after-bars crowd 22-03", GoodFor = "Open late, fries, late food", MapX = 0, MapY = 1 },
            new PlaceDef { Id = "park", Name = "Park side", RentPerNight = 70, Traffic = 1.65, Lunch = 1.0, Evening = 0.9, Late = 0.4, Night = 0.1, AfterBars = 0.1, Commute = 0.5, Weekend = 1.6, PriceSense = 1.0, Crowd = "Weekends, families", GoodFor = "Seats, lemonade, seasonal", MapX = 2, MapY = 1 }
        };

        /// <summary>A neighbourhood by its id, or null.</summary>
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
            new SpoilGroup { Id = "H", Name = "Drinks and dry goods",    Nights = Balance.Storage.NightsH, WalkInNights = Balance.Storage.WalkInNightsH, Cooler = false }
        };

        /// <summary>Every stock item (menu items and extras) names its group here. New items just add a line.</summary>
        private static readonly Dictionary<string, string> ItemGroups = new Dictionary<string, string>
        {
            { Buns, "C" }, { HerbFries, "C" }, { BerryTea, "C" },
            { HotDog, "D" }, { Burger, "D" }, { Fries, "D" },
            { Cheese, "E" }, { Cocoa, "E" }, { PeppermintCocoa, "E" },
            { Lemonade, "F" }, { IcedCoffee, "F" }, { PumpkinLemonade, "F" },
            { Coffee, "G" },
            { Soda, "H" }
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
            return GroupById(ItemGroups.TryGetValue(itemId, out g) ? g : "H");
        }

        /// <summary>Plural words for notices and the report: "hot dogs", "brioche buns".</summary>
        public static string PluralName(string itemId)
        {
            MenuItemDef d = Item(itemId);
            if (d != null) return d.RushLabel != null ? d.RushLabel : d.Name.ToLowerInvariant();
            ExtraDef x = Extra(itemId);
            return x != null ? x.Name.ToLowerInvariant() : itemId;
        }

        public static bool HasGroup(string itemId) { return ItemGroups.ContainsKey(itemId); }

        public static MenuItemDef Item(string id)
        {
            for (int i = 0; i < Items.Length; i++) if (Items[i].Id == id) return Items[i];
            return null;
        }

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
            new FurnitureDef { Id = "wall_art",       Name = "Framed print",  Kind = FurnitureDef.KindDecor,   Style = FurnitureDef.StyleCute,   Price = 55,  W = 2, D = 1, Cozy = 1.5, Venues = RestaurantOnly }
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

        public static FurnitureDef FurnitureItem(string id)
        {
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
            return 0.0;
        }

        /// <summary>Step 3.4: how many of this machine a kitchen can hold (the drinks station and the till: 1, grill and fryer: 2).</summary>
        public static int MaxCopies(string role)
        {
            return role == FurnitureDef.MachineGrill || role == FurnitureDef.MachineFryer ? Balance.Kitchen.MaxPerMachine : 1;
        }

        /// <summary>The machine with this role ("grill", "fryer", "drinks"), or null.</summary>
        public static FurnitureDef MachineFor(string role)
        {
            for (int i = 0; i < Machines.Length; i++) if (Machines[i].Machine == role) return Machines[i];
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
            return Events[0];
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
