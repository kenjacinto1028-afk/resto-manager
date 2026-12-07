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
    }

    /// <summary>A pack you can order overnight from a supplier (RULES §4).</summary>
    public sealed class ProductDef
    {
        public string Id;            // "bulk_hotdog", "butcher_hotdog" ...
        public string ItemId;        // which menu item this restocks
        public string Name;
        public string Supplier;
        public int Portions;
        public double PackPrice;
        public int Quality;          // stars 1-5

        public double PerPortion { get { return PackPrice / Portions; } }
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
        public bool IsRecipe;        // recipes live under Menu > Research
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
    }

    /// <summary>A neighbourhood. Different numbers = different foot traffic (RULES §6).</summary>
    public sealed class PlaceDef
    {
        public string Name;
        public double Night;         // walkers per hour factor at night
        public double AfterBars;
        public double Commute;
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
            new MenuItemDef { Id = Lemonade, Name = "Lemonade",     DefaultPrice = 2.5, MinPrice = 0.5, MaxPrice = 8.0,  IsDrink = true,  RequiresUpgrade = UpLemonade, RushLabel = "lemonade" }
        };

        /// <summary>RULES §4 supplier packs (overnight order).</summary>
        public static readonly ProductDef[] Products =
        {
            new ProductDef { Id = "bulk_hotdog",     ItemId = HotDog,   Name = "Wholesale hot-dog pack", Supplier = "Bulk Foods Co.", Portions = 24, PackPrice = 30, Quality = 3 },
            new ProductDef { Id = "butcher_hotdog",  ItemId = HotDog,   Name = "Butcher's hot-dog pack", Supplier = "Local butcher",  Portions = 8,  PackPrice = 18, Quality = 5 },
            new ProductDef { Id = "bulk_soda",       ItemId = Soda,     Name = "Soda case",              Supplier = "Bulk Foods Co.", Portions = 24, PackPrice = 14, Quality = 3 },
            new ProductDef { Id = "corner_soda",     ItemId = Soda,     Name = "Soda 6-pack",            Supplier = "Corner store",   Portions = 6,  PackPrice = 5,  Quality = 4 },
            new ProductDef { Id = "bulk_fries",      ItemId = Fries,    Name = "Frozen fries bag",       Supplier = "Bulk Foods Co.", Portions = 30, PackPrice = 15, Quality = 3 },
            new ProductDef { Id = "farm_fries",      ItemId = Fries,    Name = "Hand-cut potatoes",      Supplier = "Farm stand",     Portions = 12, PackPrice = 10, Quality = 5 },
            new ProductDef { Id = "butcher_burger",  ItemId = Burger,   Name = "Beef patties + buns",    Supplier = "Local butcher",  Portions = 12, PackPrice = 18, Quality = 3 },
            new ProductDef { Id = "farm_burger",     ItemId = Burger,   Name = "Premium patties",        Supplier = "Farm stand",     Portions = 10, PackPrice = 20, Quality = 5 },
            new ProductDef { Id = "farm_lemons",     ItemId = Lemonade, Name = "Lemons + sugar",         Supplier = "Farm stand",     Portions = 24, PackPrice = 9,  Quality = 4 }
        };

        /// <summary>RULES §4 rush deliveries.</summary>
        public static readonly RushDef[] Rush =
        {
            new RushDef { ItemId = HotDog,   Label = "hot dogs", Portions = 12, Price = 30, Quality = 3 },
            new RushDef { ItemId = Soda,     Label = "sodas",    Portions = 12, Price = 14, Quality = 3 },
            new RushDef { ItemId = Fries,    Label = "fries",    Portions = 15, Price = 15, Quality = 3 },
            new RushDef { ItemId = Burger,   Label = "burgers",  Portions = 10, Price = 24, Quality = 3 },
            new RushDef { ItemId = Lemonade, Label = "lemonade", Portions = 12, Price = 10, Quality = 4 }
        };

        /// <summary>RULES §5 upgrades, equipment and recipes.</summary>
        public static readonly UpgradeDef[] Upgrades =
        {
            new UpgradeDef { Id = UpSign,     Name = "Street sign",         Where = "Upgrades",         Price = 120, IsRecipe = false, Description = "60% of passersby notice it and are 1.6x more likely to stop." },
            new UpgradeDef { Id = UpTable,    Name = "Extra table",         Where = "Upgrades",         Price = 150, IsRecipe = false, Description = "+2 seats (4 in total)." },
            new UpgradeDef { Id = UpLemonade, Name = "Lemonade pitcher",    Where = "Menu > Research",  Price = 75,  IsRecipe = true,  Description = "Adds lemonade. Comes with 12 cups." },
            new UpgradeDef { Id = UpBurger,   Name = "Cheeseburger recipe", Where = "Menu > Research",  Price = 200, IsRecipe = true,  Description = "Adds burgers (uses the grill). Comes with 8 patties. +10% passerby interest." },
            new UpgradeDef { Id = UpFryer,    Name = "Fryer",               Where = "Menu > Research",  Price = 400, IsRecipe = true,  Description = "Adds fries and a Fryer station. Comes with 10 portions. +15% passerby interest." }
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

        /// <summary>RULES §6 the corner street (the demo place).</summary>
        public static readonly PlaceDef CornerStreet = new PlaceDef { Name = "Corner street", Night = 0.3, AfterBars = 0.45, Commute = 0.8 };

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

        public static RushDef RushFor(string itemId)
        {
            for (int i = 0; i < Rush.Length; i++) if (Rush[i].ItemId == itemId) return Rush[i];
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
            return Events[0];
        }

        public static BandDef BandAt(double hour)
        {
            for (int i = 0; i < Bands.Length; i++) if (hour >= Bands[i].FromHour && hour < Bands[i].ToHour) return Bands[i];
            return null;
        }
    }
}
