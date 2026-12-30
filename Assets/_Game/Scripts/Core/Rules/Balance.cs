using System;

namespace Cafe.Core
{
    /// <summary>
    /// EVERY tunable number of the game lives in this file, grouped by the section of RULES.md it
    /// comes from (the "RULES §n" comments). If you want to change how the game feels (how fast
    /// time runs, how patient guests are, how much things cost) this is the only place to look.
    /// Nothing in here does anything by itself: it is just a list of numbers.
    /// </summary>
    public static class Balance
    {
        /// <summary>RULES §1 Time.</summary>
        public static class Time
        {
            public const double GameMinutesPerSimSecond = 1.6;   // RULES §1: 1 real second at 1x = 1.6 game minutes
            public const double MaxTickSeconds = 0.1;            // RULES §1: simulation step at most 0.1 s
            public const double MaxSimSecondsPerFrame = 1.0;     // safety cap so a lag spike cannot freeze the game
            public const int DefaultOpenMinute = 9 * 60;         // RULES §1: opens 09:00
            public const int DefaultCloseMinute = 17 * 60;       // RULES §1: default closing 17:00
            public const int EarliestCloseHour = 12;             // RULES §1: closing from 12:00 (or the next full hour)
            public const int MidnightMinute = 24 * 60;           // RULES §1: day ends at midnight
            public const double FastForwardMultiplier = 14.0;    // RULES §1: after closing, 14x to midnight
            public static readonly double[] SpeedSteps = { 0.0, 1.0, 2.0, 4.0, 8.0, 16.0 }; // RULES §1: Pause, 1x..16x
        }

        /// <summary>RULES §2 Starting state of a new game.</summary>
        public static class Start
        {
            public const double Cash = 120.0;                    // RULES §2
            public const int HotDogs = 15;                       // RULES §2
            public const double HotDogQuality = 3.0;             // RULES §2
            public const double HotDogCost = 1.25;               // RULES §2
            public const int Sodas = 15;                         // RULES §2
            public const double SodaQuality = 3.0;               // RULES §2
            public const double SodaCost = 0.58;                 // RULES §2
            public const int BaseSeats = 2;                      // RULES §2: one table
            public const int FirstChapter = 1;                   // not in RULES: chapter shown in the save summary (RULES §17)
            public const double StartReputation = 3.0;           // RULES §9: reputation starts at 3
        }

        /// <summary>RULES §3 Menu and prices.</summary>
        public static class Menu
        {
            public const double PriceStep = 0.25;                // RULES §3
            // Price label (RULES §3): ratio = dog/4*0.7 + soda/2*0.3  (with fryer: dog*0.55 + fries*0.25 + soda*0.2)
            public const double LabelDogWeight = 0.7;
            public const double LabelSodaWeight = 0.3;
            public const double LabelDogWeightFryer = 0.55;
            public const double LabelFriesWeightFryer = 0.25;
            public const double LabelSodaWeightFryer = 0.2;
            public const double LabelBudgetBelow = 0.85;         // under 0.85 = Budget
            public const double LabelPremiumAbove = 1.25;        // above 1.25 = Premium (up to 1.25 = Standard)
        }

        /// <summary>RULES §4 Stock, suppliers and deliveries.</summary>
        public static class Stock
        {
            public const int MaxPacksPerProduct = 10;            // RULES §4: 0-10 packs of each
            public const double RushDeliverySeconds = 40.0;      // RULES §4: arrives ~40 s later
        }

        /// <summary>RULES §5 Upgrades. Prices live in the Catalog; the "comes with" bundles are here.</summary>
        public static class Upgrades
        {
            public const double SignNoticeChance = 0.60;         // RULES §5: 60% of passersby notice the sign
            public const double SignStopMultiplier = 1.6;        // RULES §5: ...and are 1.6x more likely to stop
            public const double SignNoticeRangeX = 9.0;          // demo: noticed when within 9 m of the stand
            public const int ExtraTableSeats = 2;                // RULES §5: +2 seats
            public const int LemonadeBundleCups = 12;            // RULES §5: comes with 12 cups
            public const double LemonadeBundleQuality = 4.0;     // demo: receive q 4
            public const double LemonadeBundleCost = 4.5;        // demo: bundle worth $4.50
            public const int BurgerBundlePatties = 8;            // RULES §5: comes with 8 patties
            public const double BurgerBundleQuality = 3.0;       // demo: receive q 3
            public const double BurgerBundleCost = 12.0;         // demo: bundle worth $12
            public const int FryerBundlePortions = 10;           // RULES §5: comes with 10 portions
            public const double FryerBundleQuality = 3.0;        // demo: receive q 3
            public const double FryerBundleCost = 5.0;           // demo: bundle worth $5
            public const double BurgerInterestMultiplier = 1.10; // RULES §6: burger owned x1.10
            public const double FryerInterestMultiplier = 1.15;  // RULES §6: fryer owned x1.15
        }

        /// <summary>RULES §6 Guests and demand.</summary>
        public static class Guests
        {
            public const double MenuFitBestWeight = 0.6;        // RULES §6: menu fit = 0.6 x best item
            public const double MenuFitAvgWeight = 0.4;         // RULES §6: + 0.4 x average of food items

            public const double SpawnMinSeconds = 3.5;           // RULES §6: new passerby every 3.5-8 s / demand
            public const double SpawnMaxSeconds = 8.0;
            public const double FirstSpawnSeconds = 2.0;         // demo: spawnT starts at 2
            public const double LeftSideChance = 0.5;            // RULES §6: 50/50 from left or right
            public const double BaseStopChance = 0.40;           // RULES §6: chance a passerby stops = 0.40 x ...
            public const double PriceFactorExponent = 1.3;       // RULES §6: (4 / price)^1.3
            public const double PriceFactorMin = 0.2;            // RULES §6: kept between 0.2 and 1.6
            public const double PriceFactorMax = 1.6;
            public const int MaxQueue = 4;                       // RULES §6: line of 4 -> "Line too long"
            public const double PatienceMin = 26.0;              // RULES §6: 26-50 seconds
            public const double PatienceMax = 50.0;
            public const double WalkSpeedMin = 1.2;              // demo: walking speed in metres per sim-second
            public const double WalkSpeedMax = 1.9;
            public const double ClosedBubbleChance = 0.30;       // demo: some say "Closed for today"
            public const double StopDecisionFarX = 5.5;          // demo: decides when it is within 5.5 m of the stand ...
            public const double StopDecisionNearX = 1.0;         // ... but not yet past 1 m
            // Where they eat (RULES §6)
            public const double SeatChance = 0.70;               // 70% pick a free seat
            public const double SeatChanceRaining = 0.95;        // 95% when raining
            public const double StandChance = 0.40;              // 40% of the rest stand nearby, else to go
            public const double EatSeatMin = 9.0;                // eat 9-14 s at a seat
            public const double EatSeatMax = 14.0;
            public const double EatStandMin = 6.0;               // eat 6-9 s standing
            public const double EatStandMax = 9.0;
            public const double ToGoDelaySeconds = 6.0;          // demo: to-go guests rate 6 s after leaving
            // What they order (RULES §6)
            public const double FriesOnlyChanceWithBurger = 0.10; // RULES §6: with burger: 10% fries only (if fryer)
            public const double HotDogShareWithFryer = 0.80;      // RULES §6: with fryer (no burger): 80% hot dog, 20% fries only
            public const double BurgerChance = 0.35;              // RULES §6: burger chance 35%
            public const double BurgerChanceWithFryer = 0.30 / 0.90; // RULES §6: 33% with fryer
            public const double BurgerChanceMax = 0.80;           // RULES §6: max 80%
            public const double BurgerPriceAdjMin = 0.5;          // RULES §6: price factor kept 0.5-1.5
            public const double BurgerPriceAdjMax = 1.5;
            public const double FriesAddOnBase = 0.45;            // RULES §6: fries add-on 0.45 x (3 / fries price)^1.3
            public const double FriesAddOnExponent = 1.3;
            public const double FriesAddOnMaxFactor = 1.5;        // demo: price factor capped at 1.5
            public const double FriesAddOnMinFactor = 0.1;        // demo: price factor at least 0.1
            public const double FriesAddOnCap = 0.90;             // RULES §6: cap 90%
            public const double DrinkBase = 0.45;                 // RULES §6: drink chance 0.45 x event x (2 / soda price)^1.2
            public const double DrinkExponent = 1.2;
            public const double DrinkPriceFactorMax = 1.4;        // demo: price factor at most 1.4
            public const double DrinkPriceFactorMin = 0.1;        // demo: price factor at least 0.1
            public const double DrinkCap = 0.95;                  // RULES §6: cap 95%
            public const double LemonadeShare = 0.35;             // RULES §6: of drinkers 35% want lemonade
            public const double LemonadeHeatMultiplier = 1.6;     // RULES §6: x1.6 on heat-wave days
            public const double LemonadePriceFactorMin = 0.6;     // RULES §6: price factor 0.6-1.4
            public const double LemonadePriceFactorMax = 1.4;
            public const double LemonadeCap = 0.80;               // RULES §6: cap 80%
            public const double SubstituteMainChance = 0.50;      // RULES §6: main sold out, other main in stock -> 50% take it
        }

        /// <summary>Step 1.1 suppliers and the extras they sell (UNITY-PLAN Part A and B1). All numbers are playtest starting points.</summary>
        public static class Suppliers
        {
            public const double ExtraQualityBonus = 0.5;          // 1.1 spec: buns / cheese add +0.5 quality to each portion
            public const double QualityCap = 5.0;                 // quality never goes above 5 stars
            public const int CocoaBundleCups = 10;                // 1.1 spec: cocoa pot comes with 10 cups
            public const double CocoaBundleQuality = 4.0;         // 1.1 spec: q 4
            public const double CocoaBundleCost = 6.0;            // 1.1 spec: worth $6
            public const int EspressoBundleCoffees = 10;          // 1.1 spec: espresso machine comes with 10 coffees
            public const double EspressoBundleQuality = 4.0;      // 1.1 spec: q 4
            public const double EspressoBundleCost = 6.0;         // 1.1 spec: worth $6
        }

        /// <summary>Step 1.1 new drinks: coffee, iced coffee and hot cocoa. Shares are per craving band (breakfast, lunch, afternoon, dinner, late).</summary>
        public static class Drinks
        {
            public static readonly double[] CoffeeShare = { 0.40, 0.15, 0.20, 0.10, 0.15 };      // 1.1 spec: share of drinkers who pick coffee, by band
            public static readonly double[] IcedCoffeeShare = { 0.05, 0.12, 0.15, 0.06, 0.03 };  // 1.1 spec: iced coffee by band
            public static readonly double[] CocoaShare = { 0.15, 0.08, 0.10, 0.20, 0.18 };       // 1.1 spec: hot cocoa by band
            public const double IcedCoffeeHeatMultiplier = 1.6;   // 1.1 spec: iced coffee x1.6 on heat-wave days
            public const double CocoaRainMultiplier = 2.0;        // 1.1 spec: cocoa x2 while raining or on a rain-forecast day
            public const double CocoaHeatMultiplier = 0.3;        // 1.1 spec: cocoa x0.3 on heat-wave days
            public const double PriceFactorMin = 0.6;             // 1.1 spec: (fair / price) kept 0.6-1.4, like lemonade
            public const double PriceFactorMax = 1.4;
            public const double ChanceCap = 0.6;                  // 1.1 spec: each new drink is capped at 60%
            public const double CoffeeMorningBoost = 0.20;        // 1.1 spec: espresso owned and before 10:00: drink chance +0.20 ...
            public const double MorningBoostBeforeHour = 10.0;    // ... (cap = Guests.DrinkCap)
            public const double EspressoStopBoost = 1.10;         // 1.1 spec: stop chance x1.10 in the breakfast (06-10) and late (22-06) bands
            public const double CoffeeAlone = 1.6;                // 1.1 spec: coffee takes 1.6 s alone ...
            public const double CoffeeHelper = 0.9;               // ... 0.9 with a helper
            public const double CoffeeMultitasker = 0.4;          // ... 0.4 with a multitasker
            // hot cocoa uses the lemonade times, iced coffee uses the soda times (Balance.Service)
        }

        /// <summary>Step 1.2 seasons, seasonal menu and holidays. Arrays are indexed by season: spring, summer, autumn, winter.</summary>
        public static class Seasons
        {
            public static readonly double[] Walkers = { 1.0, 1.1, 1.0, 0.85 };          // B6: walkers by season
            public static readonly double[] EveningWalkers = { 1.0, 1.2, 1.0, 1.0 };     // B6: summer evenings x1.2 more
            public const double EveningFromHour = 18.0;                                  // "evening" = 18:00-22:00
            public const double EveningToHour = 22.0;
            public static readonly double[] ShowerChance = { 0.15, 0.10, 0.20, 0.0 };    // B6: spring 15%, autumn 20%, winter none (snow days instead)
            public static readonly double[] FoodInterest = { 1.0, 0.9, 1.0, 1.0 };       // B6: summer hot food x0.9 (stop chance)
            public static readonly double[] BurgerCrave = { 1.0, 1.0, 1.15, 1.0 };       // B6: autumn comfort food x1.15 (burger craving, burger choice)
            public static readonly double[] ChiliPick = { 1.0, 1.0, 1.15, 1.0 };         // B6: autumn chili dog special picked x1.15
            public static readonly double[] DrinkChance = { 1.0, 1.15, 1.0, 1.0 };       // summer: more people want a drink (cap stays 95%)
            public static readonly double[] ColdDrinks = { 1.0, 1.3, 1.0, 0.6 };         // B6: lemonade, iced coffee x1.3 summer, x0.6 winter
            public static readonly double[] HotDrinks = { 1.0, 1.0, 1.0, 1.5 };          // B6: coffee, cocoa x1.5 winter
            public const double SnowLingerFactor = 1.5;          // B6: snow day: guests linger as often as in rain, and x1.5 longer
            public const int LaunchDays = 3;                     // B6: "limited time!" first 3 days of the season...
            public const double LaunchBoost = 1.15;              // ... x1.15 interest in seasonal items
            public const double SeasonalStopBoost = 1.05;        // a seasonal item on sale (in stock) makes the stand a bit more interesting
            // seasonal drinks: share of drinkers by band (breakfast, lunch, afternoon, dinner, late)
            public static readonly double[] BerryTeaShare = { 0.05, 0.20, 0.28, 0.15, 0.05 };
            public static readonly double[] PumpkinShare = { 0.05, 0.15, 0.25, 0.15, 0.05 };
            public static readonly double[] PeppermintShare = { 0.15, 0.10, 0.15, 0.28, 0.20 };
            public const double BerryHeatMultiplier = 1.5;       // berry iced tea x1.5 on heat-wave days
            public const double PeppermintWeatherMultiplier = 1.5;   // peppermint cocoa x1.5 in rain or snow
            // spring herb fries
            public const double HerbPickChance = 0.35;           // fries eaters who switch to herb fries (x price factor x launch)
            public const double HerbPickCap = 0.6;
            public const double HerbQualityBonus = 0.5;          // fresh herbs: +0.5 quality (cap 5)
            // holiday moments
            public const double CandyCost = 5.0;                 // trick-or-treat: candy for the kids
            public const double CandyStopBoost = 1.15;           // +15% passersby stop for the rest of the day
            public const double GiftCostEach = 4.0;              // winter holidays: a small gift per regular met
            public const int NewYearCountdownMinute = 23 * 60 + 59;
        }

        /// <summary>RULES §6 "Place" (foot traffic) numbers for the Corner street.</summary>
        public static class Place
        {
            public const double LunchWeight = 3.0;               // RULES §6: 3.0 x lunch
            public const double LunchCentreHour = 12.6;          // lunch 12:36
            public const double LunchWidth = 1.0;
            public const double EveningWeight = 0.55;            // RULES §6: 0.55 x evening
            public const double EveningCentreHour = 18.0;        // evening 18:00
            public const double EveningWidth = 1.2;
            public const double LateWeight = 0.3;                // RULES §6: 0.3 x late
            public const double LateCentreHour = 21.5;           // late 21:30
            public const double LateWidth = 1.5;
            public const double DaytimeBase = 0.7;               // base 0.7 from 07:00
            public const double NightEndHour = 5.0;              // base = night level until 05:00 ...
            public const double MorningRampEndHour = 7.0;        // ... rising to 0.7 by 07:00
            public const double AfterBarsCentreHour = 0.6;       // after-bars crowd around 00:36
            public const double AfterBarsWidth = 1.1;
            public const double CommuteCentreHour = 7.5;         // breakfast commute around 07:30
            public const double CommuteWidth = 0.9;
        }

        /// <summary>RULES §6 "Known for being open" (night and morning bands).</summary>
        public static class Known
        {
            public const double Start = 0.20;                    // each band starts at 20%
            public const double Min = 0.20;                      // "Closed or quiet: -10% (min 20%)"
            public const double Max = 1.00;                      // "+20% (max 100%)"
            public const double Gain = 0.20;
            public const double Fade = 0.10;
            public const int GuestsNeededToGrow = 2;             // serve 2+ guests in a band
            public const double MultBase = 0.5;                  // walkers x (0.5 + 1.5 x known)
            public const double MultSlope = 1.5;
        }

        /// <summary>RULES §7 Service and staff speed.</summary>
        public static class Service
        {
            // Hot dog grill time (s) by Cooking skill 1..5 (index 0 unused)
            public static readonly double[] GrillSeconds = { 0, 4.4, 3.6, 3.0, 2.5, 2.0 };
            // Order / hand-off speed multiplier by Service skill 1..5 (index 0 unused)
            public static readonly double[] ServiceMultiplier = { 0, 1.25, 1.0, 0.85, 0.7, 0.6 };
            public const double OrderSeconds = 1.2;               // Order: 1.2 x service mult
            public const double OrderHelperFactor = 0.6;          // (x0.6 with a counter helper)
            public const double HandOffSeconds = 0.7;             // Hand-off: 0.7 x service mult
            public const double BurgerCookFactor = 1.4;           // burger x1.4
            public const double FriesCookFactor = 1.5;            // fries x1.5
            public const double MinCookSeconds = 0.2;             // demo: cook phase at least 0.2 s
            public const double SodaAlone = 0.9;                  // Drink: soda 0.9 alone
            public const double SodaHelper = 0.45;                // ... 0.45 with helper
            public const double LemonadeAlone = 1.4;              // lemonade 1.4 alone
            public const double LemonadeHelper = 0.75;            // ... 0.75 with helper
            public const double SodaMultitasker = 0.05;           // Multitasker helper: soda 0.05
            public const double LemonadeMultitasker = 0.3;        // ... lemonade 0.3
            public const double ChattyOrderFactor = 1.3;          // RULES §10 quirk: orders take 1.3x
            public const double BluntOrderFactor = 0.8;           // RULES §10 quirk: orders 0.8x time
        }

        /// <summary>RULES §8 Prep ahead (the warmer) and RULES §15 day-old specials.</summary>
        public static class Warmer
        {
            public const int TargetMin = 1;                       // RULES §8: warmer target 1-8
            public const int TargetMax = 8;
            public const int TargetDefault = 3;                   // RULES §8: default 3 ...
            public const int TargetDefaultFries = 4;              // ... fries 4
            public const double FreshDogMinutes = 45.0;           // RULES §8: hot dog fresh for 45 game min
            public const double TossDogMinutes = 90.0;            // ... thrown out at 90
            public const double FreshBurgerMinutes = 45.0;        // burger fresh 45
            public const double TossBurgerMinutes = 90.0;         // ... thrown out at 90
            public const double FreshFriesMinutes = 20.0;         // fries fresh 20
            public const double TossFriesMinutes = 45.0;          // ... thrown out at 45
            public const double TidyExtraMinutes = 15.0;          // RULES §10 Tidy: +15 min fresh (and before tossing)
            public const double TidyExtraFriesMinutes = 10.0;     // ... fries +10
            public const double StalePenalty = 1.5;               // RULES §8: stale = quality -1.5
            public const double StopBeforeCloseMinutes = 30.0;    // RULES §8: prepping stops 30 min before closing
            public const double FromWarmerSeconds = 0.35;         // RULES §7: from the warmer 0.35 s
        }

        /// <summary>RULES §15 Specials (leftovers sold the next day).</summary>
        public static class Specials
        {
            public const double DogPrice = 3.00;                  // RULES §3: chili dog $3.00
            public const double FriesPrice = 2.00;                // RULES §3: loaded fries $2.00
            public const double MinPrice = 0.50;                  // RULES §3: $0.50-$10
            public const double MaxPrice = 10.0;
            public const double PickChance = 0.40;                // RULES §6: 40% pick the special
            public const double Quality = 3.8;                    // RULES §9: specials count as quality 3.8
        }

        /// <summary>RULES §9 Ratings.</summary>
        public static class Rating
        {
            public const double Start = 5.0;                      // Start at 5
            public const double SecondsPerStarLost = 11.0;        // -1 per 11 seconds waited
            public const double QualityBaseline = 3.0;            // +(quality - 3) x 0.4
            public const double QualityWeight = 0.4;
            public const double PriceHighRatio = 1.35;            // price ratio above 1.35: -1
            public const double PriceHighPenalty = 1.0;
            public const double PriceLowRatio = 0.85;             // below 0.85: +0.5
            public const double PriceLowBonus = 0.5;
            public const double RandomPenaltyChance = 0.22;       // 22% random -1
            public const double CharmBaseline = 3.0;              // server: (Charm - 3) x 0.35
            public const double CharmWeight = 0.35;
            public const double ChatterboxBonus = 0.4;            // Chatterbox +0.4
            public const double NoSmallTalkPenalty = 0.4;         // No small talk -0.4
            public const double SecondChoicePenalty = 0.5;        // took second choice -0.5
            public const double DrinkSwapPenalty = 0.2;           // drink swapped -0.2
            public const double Min = 1.0;                        // rounded, kept 1-5
            public const double Max = 5.0;
            public const int ReputationDays = 3;                  // Reputation = average of the last 3 days
            public const double FoodQualityFallback = 3.0;        // demo: q || 3
        }

        /// <summary>RULES §12 Regulars (Phase 0.3).</summary>
        public static class Regulars
        {
            public const double ComeBase = 0.50;                  // RULES §12: each day each comes with chance 50%...
            public const double ComePerHeart = 0.08;              // ...+ 8% per heart
            public const int ArriveJitterMinutes = 36;            // RULES §12: at their time +-36 min
            public const int LastArriveMinute = 24 * 60 - 30;     // demo: nobody walks up in the last half hour before midnight
            public const int MaxHearts = 5;                       // RULES §12: hearts 0-5
            public const int HappyRating = 4;                     // rating 4+ = +1 heart
            public const int UnhappyRating = 2;                   // rating 2 or less = -1 heart
            public const double PatienceMultiplier = 1.5;         // RULES §6: regulars x1.5
            public const double StopBoostPerFriend = 0.04;        // RULES §6: each regular at 4+ hearts +4% stop chance
            public const int FriendHearts = 4;
            public static readonly int[] StreetStoryHearts = { 2, 4, 5 };   // step 4.5b: story lines (the spec's 2 / 4 / 6; hearts stop at 5)
            // rating bonuses (RULES §9 / §12)
            public const int HeartsBonusFrom = 3;                 // +0.3 if 3+ hearts
            public const double HeartsBonus = 0.3;
            public const double GreetedBonus = 0.3;
            public const double UsualReadyBonus = 0.6;
            public const double OwnSeatBonus = 0.2;
            // "likes" bonuses (RULES §12)
            public const double FastBelowSeconds = 10.0;          // waited < 10 s: +1
            public const double FastAboveSeconds = 20.0;          // waited > 20 s: -1
            public const int ChatCharm = 4;                       // server Charm 4+ (or Chatterbox) = +1
            public const double ValueOkRatio = 1.0;               // price ratio <= 1: +0.6
            public const double ValueOkBonus = 0.6;
            public const double ValueBadRatio = 1.2;              // price ratio > 1.2: -1.2
            public const double ValueBadPenalty = 1.2;
            public const double QualityGood = 4.0;                // quality >= 4: +1
            public const double QualityBad = 3.2;                 // quality < 3.2: -1
            public const double DogChangeNotice = 0.40;           // they notice a hot dog price change of $0.40 or more
            public const int GreetingsForAchievement = 10;        // RULES §18 Good neighbour
        }

        /// <summary>RULES §14 Day 1 food critic (Phase 0.3).</summary>
        public static class Critic
        {
            public const int FromMinute = 11 * 60;               // the first non-regular passerby after 11:00
            public const double PatienceMultiplier = 1.3;        // patience x1.3
        }

        /// <summary>RULES §17 Goals and chapters (Phase 0.3).</summary>
        public static class Progress
        {
            public const int WordOfMouthChapter = 2;             // Chapter 2 done: +5% guests for good
            public const double WordOfMouthMultiplier = 1.05;
            public const int TruckStarServed = 50;                 // step 4.2 goal "a truck day at 4 stars with 50+ served"
            public const double TruckStarStars = 4.0;
        }

        /// <summary>RULES §11 rain showers and RULES §15 cozy systems (Phase 0.3e).</summary>
        public static class Weather
        {
            public const int ForecastStartMinute = 9 * 60;       // RULES §11: rain forecast: rains from 09:00...
            public const double ForecastEndMinHour = 16.0;       // ...until 16:00-20:30
            public const double ForecastEndMaxHour = 20.5;
            public const double ShowerChance = 0.10;             // RULES §11: 10% shower on other days
            public const double ShowerStartMinHour = 11.0;       // starts between 11:00 and 16:30
            public const double ShowerStartMaxHour = 16.5;
            public const double ShowerMinMinutes = 60.0;         // lasts 60-140 game minutes
            public const double ShowerMaxMinutes = 140.0;
            public const double DuckMinutes = 25.0;              // first 25 min: people duck in
            public const double DuckWalkers = 1.7;               // x1.7 walkers while ducking in
            public const double DuckStopMultiplier = 1.6;        // x1.6 stop chance while ducking in
            public const double AfterDuckWalkers = 0.7;          // after that x0.7 walkers
            public const double UmbrellaChance = 0.65;           // 65% of walkers carry umbrellas
            public const double RainStopsLingerMin = 2.0;        // rain stops: rain lingerers leave in 2-6 s
            public const double RainStopsLingerMax = 6.0;
        }
        /// <summary>Step 1.3 cleanliness (UNITY-PLAN B5, spec docs/specs/1.3-cleanliness.md). All playtest starting points.</summary>
        public static class Clean
        {
            public const double Start = 90.0;                    // a new game starts at 90
            public const double StandDirtFactor = 0.5;           // stand x0.5 (bigger venues use 1.0 later)
            public const double DirtSeated = 0.4;                // a guest finishes eating at a seat (or lingering ends)
            public const double DirtToGo = 0.2;                  // to go / eats standing
            public const double BinToGoFactor = 0.8;             // Litter bin: to-go mess -20%
            public const double SpillChance = 0.03;              // per seated meal, rolled when they sit down to eat
            public const double SpillDirt = 3.0;
            public const double MudDirt = 5.0;                   // first rain of the day / snow day
            public const double IdleRatePerMinute = 0.5;         // per idle person, +1 per 2 game minutes
            public const double MessWork = 3.0;                  // cleaning points to wipe one mess (and what the score gets back)
            public const double ClosingBonus = 30.0;
            public const double SweepBonus = 15.0;               // the kid sweeps the sidewalk
            public const int MaxMesses = 4;
            public const double GoodFrom = 80.0;                 // 80-100 no change
            public const double OkFrom = 60.0;                   // 60-79 -0.3
            public const double StickyFrom = 40.0;               // 40-59 -0.7, under 40 -1.2
            public const double OkRating = -0.3;
            public const double StickyRating = -0.7;
            public const double MessRating = -1.2;
            public const double SpillSeatRating = -0.3;          // the guest's own seat has a mess
            public const double MessyStopMultiplier = 0.8;       // under 40
            public const double SpotlessScore = 90.0;            // "spotless week": 7 days in a row at 90+
            public const int SpotlessDays = 7;
            public const double MessyChipBelow = 60.0;           // "Messy tables" chip, paper scraps
            public const double ScrapsManyBelow = 40.0;
            public const double BinPrice = 80.0;
        }

        /// <summary>Step 1.4 scrapbook and photo mode (UNITY-PLAN B7, spec docs/specs/1.4-scrapbook-photo.md).</summary>
        public static class Scrapbook
        {
            public const int StoryParts = 5;                     // each regular's story has 5 parts, part N at N hearts
            public const int MaxClips = 200;                     // newest clippings kept
            public const int ShownPhotos = 50;                   // the Photos page: latest 50 (plus every pinned one)
            public const int MaxPhotos = 500;                    // records kept in the save
            public const int PhotoUnlockDay = 3;                 // photo mode: tutorial finished or skipped, or from day 3
        }

        /// <summary>Step 13.4 the ending (spec docs/specs/13.4-ending.md): how much fits on its pages.</summary>
        public static class Ending
        {
            public const int Clippings = 3;
            public const int Photos = 6;
            public const int People = 5;
            public const int Team = 3;
            public const int Stats = 8;
        }

        /// <summary>Step 1.5 seated-guest moments (looks only, spec 1.5-seated-moments.md).</summary>
        public static class Seated
        {
            public const double ChangeMin = 6.0, ChangeMax = 10.0;   // an activity lasts 6-10 sim seconds
            public const double ChatChance = 0.35;               // a table-mate is seated
            public const double LaughChance = 0.20;              // of Chat changes while lingering
            public const double LaughSeconds = 2.0;
            public const double PhotoChance = 0.15;              // once, first 3 s, not raining
            public const double PhotoSeconds = 3.0;
            public const double PigeonChance = 0.10;             // lingering, not raining
            public const double CardsChance = 0.30;              // two lingering at one table
            public const double FriesChance = 0.40;              // two at a table, one ordered fries
            public const double UmbrellaSeconds = 2.0;           // raining when they sit down
        }

        /// <summary>RULES §15 lingering, sing-along and moment effects (Phase 0.3e).</summary>
        public static class Cozy
        {
            public const double LingerChance = 0.25;             // after eating at a seat: 25%...
            public const double LingerChanceRain = 0.60;         // ...60% when raining
            public const double LingerHappyBonus = 0.15;         // +15% if they rated 4+
            public const double LingerChatBonus = 0.20;          // +20% for chat-loving regulars
            public const double LingerMin = 14.0, LingerMax = 24.0;   // stay 14-24 s...
            public const double LingerRainFactor = 1.6;          // ...x1.6 raining
            public const double ExtraSodaChance = 0.40;          // partway through, 40% buy one more soda
            public const double ExtraAtMin = 0.3, ExtraAtMax = 0.6;
            public const string PaperReaderId = "okafor";        // Mrs. Okafor reads the paper...
            public const int PaperBeforeMinute = 12 * 60 + 30;   // ...before 12:30...
            public const double PaperMin = 30.0, PaperMax = 40.0;   // ...for 30-40 s
            public const double YesterdayPerLingerer = 0.02;     // RULES §6: yesterday's lingerers +2% each...
            public const double YesterdayMax = 0.15;             // ...max +15%
            public const double NowPerLingerer = 0.06;           // guests lingering now +6% each...
            public const double NowMax = 0.20;                   // ...max +20%
            public const double SingFromHour = 19.3, SingToHour = 21.2;   // sing-along between ~19:18 and 21:12
            public const double SingRetryMinutes = 15.0;         // nobody seated: try again in 15 min
            public const int SingGiveUpMinute = 22 * 60 + 45;    // ...give up after 22:45
            public const double SingMinutes = 45.0;              // lasts 45 game min
            public const double SingStopMultiplier = 1.2;        // x1.2 stop chance
            public const double SingRating = 0.4;                // +0.4 ratings
            public const double SingStayExtraMin = 2.0, SingStayExtraMax = 6.0;
            public const double MusicianStopMultiplier = 1.15;   // street musician playing x1.15
            public const double MusicianMinutes = 120.0;         // plays 2 hours
            public const double MusicianTip = 3.0;               // $3 tip...
            public const double MusicianTipRating = 0.2;         // ...+0.2 ratings
            public const double MusicianNeedsMinutesLeft = 90.0; // only offered with 90+ min before closing
            public const double TidyCost = 3.0;                  // kid sweeps for $3...
            public const double TidyRating = 0.3;                // ...+0.3 ratings the rest of the day
            public const double TaxiCost = 6.0;                  // staff running late: taxi $6
            public const double LateMinutes = 30.0;              // ...or they start 30 min late
            public const double HappyDayRating = 0.3;            // ...and work happier (+0.3 ratings)
            public const int ComplaintAfterServed = 3;           // a complaint needs 3+ served
            public const int ButcherSausages = 8;                // butcher deal: 8 sausages...
            public const double ButcherQuality = 5.0;            // ...best quality...
            public const double ButcherPrice = 12.0;             // ...for $12
            public const double FirstMomentHour = 10.4, FirstMomentSpread = 2.2;    // moments ~10:24-12:36
            public const double SecondMomentHour = 14.2, SecondMomentSpread = 4.5;  // ...and ~14:12-18:42
        }
        /// <summary>RULES §16 Tutorial (Phase 0.3e).</summary>
        public static class Tutorial
        {
            public const double Reward = 50.0;                   // finishing all steps gives $50
            public const int RivalWaitsUntilDay = 5;             // the rival waits until day 5+ while it is on
            public const int ServeSteps = 5;                     // step 2: serve 5 guests
            public const int EveningMinute = 17 * 60 + 1;        // step 8: open with staff after 17:00
        }
        /// <summary>RULES §13 Rival: Marco's Dogs (Phase 0.3).</summary>
        public static class Rival
        {
            public const int AnnounceFromDay = 3;                // announced in the paper at the end of day 3 or later
            public const double StartPrice = 3.75;               // starts: hot dog $3.75
            public const double StartRating = 3.9;               // rating 3.9
            public const double MinPrice = 3.0;                  // they never go below $3...
            public const double MaxPrice = 5.0;                  // ...or above $5
            public const double PriceStep = 0.25;
            public const double MinRating = 3.2, MaxRating = 4.6;
            public const double RatingHome = 3.9;                // rating drifts 10% toward 3.9 each midnight
            public const double RatingPull = 0.10;
            public const double WinRatingGainMax = 0.12;         // if you win: rating creeps up 0-0.12 (max 4.6)
            public const double LoseRatingDriftMin = -0.12, LoseRatingDriftMax = 0.06;
            public const double WinCutPriceChance = 0.50;        // if you win: 50% they cut the price...
            public const double WinNewDishChance = 0.40;         // ...otherwise a new dish (always if they have none yet; 40% if they do)
            public const double LoseRaisePriceChance = 0.40;     // if they win: 40% they raise the price
            public const double SignatureDayChance = 0.45;       // 45% of days once they have a signature dish
            public const double SignatureBonus = 0.25;           // their appeal +0.25 on signature days
            public const double PricePenalty = 1.2;              // my appeal - 1.2 x (my price / theirs - 1)
            public const double ExtraItemBonus = 0.08;           // +0.08 per extra item (fries, burger, lemonade)
            public const double SpecialsBonus = 0.05;            // +0.05 if specials are on the board
            public const int MyTodayMinRatings = 5;              // today's ratings count once you have 5
            public const double StealBase = 0.08;                // share who go to them = 8% + 30% x (theirs - yours)
            public const double StealSlope = 0.30;
            public const double StealMin = 0.02, StealMax = 0.40;
            public const double LunchMultiplier = 1.4;           // x1.4 at lunch
            public const int LunchStartMinute = 11 * 60 + 30, LunchEndMinute = 14 * 60;
            public const double LoyalRegularFactor = 0.5;        // regulars at 1 heart or less go at half the chance
            public const int LoyalHearts = 1;
            public const double StopsByChance = 0.25;            // Marco stops by about 1 day in 4
            public const int StopsByBeforeMinute = 11 * 60 + 30; // planned before this (the morning)
            public const int StopsByLastMinute = 12 * 60 + 30;   // if the line stays busy until 12:30 he gives up for today
            public const int PactDays = 2;                       // team up = 2 days
            public const double PactLunchWalkers = 1.10;         // +10% guests 11:30-14:00 while a pact runs
            public const int StartMood = 2;
            public const int MaxMood = 5;
            public const double AtRivalMinSeconds = 4.0, AtRivalMaxSeconds = 7.0;
        }

        /// <summary>Step 4.4 street rivals (spec docs/specs/4.4-rivals-critics.md). The rest of the numbers are <see cref="Rival"/>'s.</summary>
        public static class StreetRival
        {
            public const double LevelStep = 0.05;                // price level step at midnight
            public const double RatingSpread = 0.7;              // rating stays within home +-0.7 (and 1-5)
            public const int OpenAfterNights = 3;                // nights in their street before they are announced
            public const int FastLine = 4;                       // Big Bun: with this many in your line...
            public const double FastBonus = 0.10;                // ...their steal chance +0.10 (before the cap)
            public const int MinMinutes = 60;                    // open this long in your hours = they competed
            public const double EventChance = 0.40;              // Taco Tina at your truck's event
            public const double PricePenalty = 0.8;              // step 4.9: my appeal - 0.8 x (my level / theirs - 1); at the corner Marco keeps 1.2
            public const double DishBonus = 0.03;                // step 4.9: +0.03 per restaurant dish (main, side, dessert) on the menu...
            public const double DishBonusMax = 0.30;             // ...at most +0.30
        }

        /// <summary>Step 4.4 street and festival critics.</summary>
        public static class StreetCritic
        {
            public const int FirstMin = 3, FirstMax = 6;         // nights after moving in
            public const int GapMin = 12, GapMax = 16;           // days between visits
            public const double SpecialistGap = 0.7;             // a Specialist is reviewed sooner
            public const double FestivalChance = 0.35;           // per truck event day
            public const int FestivalAfterMinutes = 60;          // first arrival after opening + 1 h
            public const int ReviewDays = 7;
            public const double StarDelta = 0.1;                 // per star above or below 3
            public const double MissedDelta = -0.1;
            public const double MaxDelta = 0.2;
            public const double SumCap = 0.3;
            public const int ReviewsKept = 30;
        }

        /// <summary>RULES §10 Staff and hiring (Phase 0.2).</summary>
        public static class Staff
        {
            public const int MaxHoursPerDay = 8;                  // RULES §10: max 8 hours per person per day
            public const int ShiftHours = 8;                      // RULES §10: shifts = planned open hours / 8, rounded up
            public const int MaxShifts = 3;                       // RULES §10: shifts 1-3
            public const int VenueExtraPeople = 0;                // RULES §10: walk-up stand has no extra roles
            public const int TiredAfterHours = 6;                 // RULES §10: after 6 hours worked that day...
            public const double TiredFactor = 1.15;               // ...15% slower (time x 1.15)
            public const int NightEndHour = 6;                    // RULES §10: night hours 00:00-06:00
            public const double NightWageFactor = 1.5;            // wages x 1.5 at night
            public const double NightSlowFactor = 1.1;            // everyone except Night owls 10% slower at night
            public const double QuirkFastFactor = 0.75;           // Night owl / Early bird: grill 25% faster (time x 0.75)
            public const int NightOwlFromHour = 18;               // Night owl: after 18:00 and before 06:00
            public const int EarlyBirdUntilHour = 12;             // Early bird: 06:00-12:00
            public const int FamilyFromHour = 9;                  // Relative only works 09:00...
            public const int FamilyToHour = 17;                   // ...to 17:00 (free)
            public const double SkillBase = 2.6;                  // RULES §10: skill = round(2.6 + (rep-3) x 0.8 + HR x 0.5 +-1.4)
            public const double SkillPerReputation = 0.8;
            public const double SkillPerHrLevel = 0.5;
            public const double SkillSpread = 1.4;
            public const double ReputationBaseline = 3.0;         // RULES §10: (reputation - 3)
            public const int SkillMin = 1;
            public const int SkillMax = 5;
            public const double WageBase = 2.0;                   // RULES §10: wage/h = 2.0 + 0.5 x (Cook+Service+Charm) +-0.5
            public const double WagePerSkillPoint = 0.5;
            public const double WageSpread = 0.5;
            public const double WageStep = 0.25;                  // rounded to $0.25
            public const int ApplicantDays = 3;                   // RULES §10: they leave after 3 days if not hired
            public const double WindowAdCost = 0.0;               // RULES §10: note in the window, free, 1-2 applicants
            public const int WindowAdMin = 1;
            public const int WindowAdMax = 2;
            public const double PaperAdCost = 20.0;               // RULES §10: newspaper ad $20, 3-5 applicants
            public const int PaperAdMin = 3;
            public const int PaperAdMax = 5;
        }

        /// <summary>Step 3.5 HR tab, job fair and contracts (docs/specs/3.5-hr-contracts.md). Playtest starting points.</summary>
        public static class Hr
        {
            public const int UnlockChapter = 3;                   // HR unlocks when Chapter 3 is done
            public const int ContractDays = 14;                   // a contract runs this long
            public const int WarnDays = 2;                        // the to-do list shows contracts with this many days left or fewer
            public const int PartHours = 4;                       // part-time: at most 4 hours a day
            public const double PartPlace = 0.5;                  // ...and half a place in the team limit
            public const double NightWage = 0.5;                  // night contract: +$0.50/h
            public const double MinFee = 10.0;                    // leaving early: one day's pay, at least this
            public const double TrainingCost = 40.0;
            public const double TrainingXp = 8.0;                 // XP (hours) in one skill, times the personality factor
            public const int MoraleTraining = 3;
            public const double FairCost = 60.0;                  // job fair
            public const int FairMin = 5;
            public const int FairMax = 8;
            public const double FairSkill = 0.5;                  // ...applicants are this much better
            public const double LevelCost = 300.0;                // HR office, per level
            public const int MaxLevel = 3;                        // each level: SkillPerHrLevel on new applicants
        }

        /// <summary>Step 2.1 staff growth (docs/specs/2.1-staff-growth.md). All numbers are playtest starting points.</summary>
        public static class Growth
        {
            public const int ReliefPeople = 1;                    // §4: the team limit gets one relief place
            // §2 skill XP (hours of work per level; index = current level 1-4)
            public static readonly double[] XpNeeded = { 0, 16, 40, 80, 160, 0 };
            public const double XpPerHour = 1.0;                  // Cook (grill/fryer) or Service (counter)
            public const double CharmXpPerHour = 0.5;             // counter also trains Charm
            public const double AmbitiousXp = 1.25;
            public const double LaidBackXp = 0.85;
            // §3 raises
            public const double RaisePerLevel = 0.5;              // dollars per hour per level gained
            public const int RaiseDays = 3;                       // ignored for 3 days = declined
            public const int MoraleRaiseAccepted = 10;
            public const int MoraleRaiseDeclined = -20;
            // §4 rest
            public const int RestAfterFive = 5;
            public const int RestAfterSix = 6;
            public const int MaxPushDays = 2;                     // staggering pushes a day off back at most 2 days
            public const double SickChance = 0.05;
            public const int ForcedRestDays = 2;
            public const int CoverMaxHours = 8;
            public const string RestFive = "after5";
            public const string RestSix = "after6";
            public const string RestManual = "manual";
            // §5 morale
            public const int MoraleStart = 70;
            public const int MoraleMax = 100;
            public const int MoraleHappyFrom = 80;
            public const int MoraleUnhappyBelow = 40;
            public const int MoraleQuitBelow = 20;
            public const int MoraleSettleBelow = 60;
            public const int MoraleSettleGain = 1;
            public const int MoralePromoted = 20;
            public const int MoraleTitleRemoved = -10;
            public const int MoraleGoodDay = 1;
            public const double GoodDayRating = 4.0;
            public const int MoraleRestDay = 4;
            public const int MoraleFirstRestBonus = 5;
            public const int MoraleBurnedOut = -15;               // once, when someone becomes burned out
            public const int MoraleStressedDay = -3;              // each day worked while Stressed (70+)
            public const int MoraleFullDay = -3;
            public const double FullDayHours = 8.0;
            public const int MoraleNightHour = -1;
            public const int MoraleCoworkerLeft = -5;
            public const int MoraleBusyLine = -4;
            public const double BusyMinHours = 4.0;
            public const int BusyLineLength = 3;
            public const double BusyShare = 0.75;
            public const double HappyFactor = 0.95;
            public const double UnhappyFactor = 1.10;
            public const double HappyCharm = 0.5;
            public const int QuitNoticeDays = 2;
            // §6 stress
            public const double StressLongStreak = 12;
            public const int StreakLimit = 5;                     // more than 5 days in a row
            public const double StressPerHourOver = 0.5;
            public const double WeekHoursLimit = 40;
            public const double StressRest = -35;
            public const double StressMax = 100;
            public const double StressStrainedFrom = 40;
            public const double StressStressedFrom = 70;
            public const double StressAfterBurnout = 40;
            public const double BurnedOutFactor = 1.25;
            public const double WrongOrderChance = 0.05;
            // §7 promotions
            public const int PromotionChapter = 3;
            public const string TitleLead = "lead";
            public const string TitleHead = "head";
            public const string TitleManager = "manager";
            public const int LeadSkill = 4;
            public const double LeadHours = 60;
            public const double LeadWage = 1.5;
            public const double LeadFactor = 0.95;
            public const double LeadLateMinutes = 15;
            public const int HeadCookSkill = 5;
            public const double HeadWage = 2.5;
            public const double HeadQuality = 0.3;
            public const int ManagerSkill = 4;
            public const double ManagerHours = 150;
            public const double ManagerWage = 6.0;
        }

        /// <summary>RULES §21 Bank.</summary>
        public static class Bank
        {
            public const int RedNightsForGameOver = 2;            // below $0 at midnight two nights in a row
            public const int BusinessLoanFromDay = 3;             // Business loan from day 3
            public const int ExpansionLoanChaptersNeeded = 1;     // Expansion loan after Chapter 1
        }

        /// <summary>RULES §11 - events.</summary>
        public static class Events
        {
            public const double QuietDayChance = 0.25;            // RULES §11: 25% chance of "Quiet day"
        }

        /// <summary>Step 4.5 manager moments (spec docs/specs/4.5-moments-events-upgrades.md).</summary>
        public static class Moments2
        {
            public const int UnlockChapters = 3;                  // everything new starts with Chapter 4
            public const int RaiseAfterDaysWorked = 7;
            public const int RaiseAskGapDays = 14;
            public const double RaiseBig = 1.0, RaiseSmall = 0.5;
            public const int RaiseBigMorale = 15, RaiseSmallMorale = 5, RaiseNoMorale = -10;
            public const int InfluencerAfterServed = 20;
            public const double InfluencerFreeChance = 0.70, InfluencerFreeStop = 1.15;
            public const double InfluencerHalfChance = 0.50, InfluencerHalfStop = 1.10;
            public const double BoostStopMax = 1.2;
            public const int NoiseAfterMinute = 21 * 60, NoiseCloseFromMinute = 23 * 60;
            public const double NoiseSlotChance = 0.25;           // a late second moment slot, so the neighbour can knock at all
            public const double NoiseSlotSpreadMinutes = 60.0;    // ...between 21:00 and 22:00
            public const double NoiseAlcoholFactor = 2.0;         // step 4.8: x this while you sell alcohol
            public const double NoiseDessertCost = 6.0, NoiseFineChance = 0.35, NoiseFine = 40.0;
            public const int WalletAfterServed = 10;
            public const int WalletBackMin = 60, WalletBackMax = 180;
            public const double WalletTip = 10.0;
            public const double CharityCost = 20.0, CharityStop = 1.08;
            public const int FilmFromMinute = 10 * 60, FilmToMinute = 16 * 60;
            public const double FilmFee = 60.0, FilmWalkers = 0.7, FilmMinutes = 120.0;
            public const int TourFromMinute = 11 * 60, TourToMinute = 15 * 60;
            public const int TourGuests = 8;
            public const double RestStress = 10.0, WashCleanliness = 10.0, WashStress = 15.0;
            public const int BirthdayAfterServed = 5;
            public const double BirthdayRegularChance = 0.5;
            public const int SampleBeforeMinute = 12 * 60;
            public const int SamplePortions = 6, SampleQuality = 5;
            public const double RegularTreatCost = 5.0;
            public const double UmbrellaCost = 15.0, UmbrellaRating = 0.2, UmbrellaStop = 1.1;
            public const double CatRating = 0.1;
            public const int CatLivesHereAfter = 3;
            public const int OfficeFromMinute = 10 * 60, OfficeToMinute = 12 * 60;
            public const int OfficePortions = 10;
            public const double OfficeDiscount = 0.8, OfficeFullPriceChance = 0.5;
            public const double TipCleanliness = 85.0, TipCost = 25.0, TipClean = 20.0;
            public const double SignCost = 25.0;
            public const double GeneratorCost = 60.0;
            public const double LionCost = 30.0, LionStop = 1.2, LionRating = 0.2;
        }

        /// <summary>Step 4.5 new events (the numbers of each one are in Catalog.NewEvents).</summary>
        public static class Events2
        {
            public const double NewEventChance = 0.15;
            public const double AfternoonFromHour = 13.0, AfternoonToHour = 17.0;
            public const double OfficeLunchFromHour = 11.0, OfficeLunchToHour = 14.0;
            public const double RoadWorksWalkers = 0.7;           // also the GuestMultiplier of the event
            public const double RoadWorksSignWalkers = 0.8;
            public const string OfficePlace = "office", NightlifePlace = "nightlife";
        }

        /// <summary>Step 4.5 upgrades: the awning, patio heater, neon sign and music speaker. Each works once per area.</summary>
        public static class Upgrades2
        {
            public const int UnlockChapters = Moments2.UnlockChapters;
            public const double AwningPrice = 180, HeaterPrice = 150, NeonPrice = 220, SpeakerPrice = 140;
            public const double ShadeWalkers = 1.1, ShadeRating = 0.2, ShelterWalkers = 1.1;
            public const double HeaterWalkers = 1.1, HeaterRating = 0.2, HeaterGas = 3.0;
            public const double NeonFromHour = 20.0, NeonWalkers = 1.2;
            public const double SpeakerStay = 1.15, SpeakerRating = 0.15;
        }

        /// <summary>Step 3.2 city map and renting (spec docs/specs/3.2-city-renting.md). Playtest starting points; 3.8 does the balance pass.</summary>
        public static class City
        {
            public const string CornerId = "corner";             // the stand
            public const int ChaptersNeeded = 3;                 // Chapter 3 done (it used to be Chapter 2 for the "bigger venue" placeholder)
            public const double SignCost = 2000.0;               // $2,000 cash not counting loans = first 7 nights of rent + a deposit
            public const int PrepaidNights = 7;                  // the first 7 nights are paid when you sign
            public const int RentFromNight = 8;                  // rent is taken each midnight from the 8th night in the restaurant
            public const int MinNightsToLeave = 7;               // you can end the lease after night 7
            public const int RestaurantMaxQueue = 6;             // the line (the stand keeps Guests.MaxQueue = 4)
            public const string RestaurantVenue = "restaurant";  // furniture items list the venues that sell them
            public const string AreaPrefix = "resto_";           // the dining room of a neighbourhood has the id "resto_" + id
            public const int RestaurantSeatCap = 60;             // safety limit only (space decides how many seats fit)
            // the dining room: the patio grows to the east and to the north; same counter, line and standing spot as the stand
            // (they are at x <= 4.3 and z >= 3.4; the bin at x 2.9; the menu boards at z 3.4; the sidewalk starts at z 4.6)
            public const double RoomX0 = 3.5, RoomZ0 = -6.0;
            public const double RoomWidth = 8.5, RoomDepth = 8.5;      // x 3.5 to 12.0, z -6.0 to 2.5
            public const double FreeTableX = 6.0, FreeTable1Z = -1.5, FreeTable2Z = -3.5;   // the two old tables that come with the restaurant
            public const int FreeTables = 2;
            public const int WeekendFirstDay = 5;                // (Day - 1) % 7 >= 5: days 6 and 7 of each week
            public const double StandBaselineDefault = 120.0;    // sales minus stock cost of a stand day when there is no history yet
            public const int StandHistoryMax = 7;                // days of history kept
            public const int StandStaffMax = 2;                  // people who can run the stand
            public const double StandOnePerson = 0.45;           // share of the baseline with 1 person...
            public const double StandTwoPeople = 0.60;           // ...and with 2
            public const double StandBadWeather = 0.70;          // rain or snow
            public const double StandHours = 8.0;                // hours counted as worked at the stand each day
            public const string ModeYou = "you";                 // the stand modes
            public const string ModeClosed = "closed";
            public const string ModeStaff = "staff";
        }

        /// <summary>Step 5.1 second location, the Manager and Chapter 6 (spec docs/specs/5.1-second-location.md).</summary>
        public static class Sites
        {
            public const int UnlockChapters = 5;          // Chapter 5 done: a second restaurant
            public const int ThirdChapters = 6;           // Chapter 6 done: a third
            public const int MaxSecond = 2;               // restaurants you can rent at once...
            public const int MaxThird = 3;                // ...and after Chapter 6
            public const int MaxParked = 2;               // the ones you are not in
            public const int MinHistoryDays = 3;          // days you must have run a place before it runs without you
            public const int HistoryMax = 7;
            public const double AwayShare = 0.80;         // your own presence is worth something (0.90 in the plan; the bot then made 69% of what you make yourself, the goal is 35-60%)
            public const double NoManagerFactor = 0.9;
            public const double NoManagerStars = 0.3;
            public const int MinCrew = 2;
            public const double Hours = 8.0;              // a day's work at a parked place (part-timers: their contract's hours)
            public const double RainFactor = 0.8;         // rain or snow
            public const double WeekendFactor = 1.25;
            public const double Swing = 0.05;             // sales x 0.95 to 1.05
            public const double CrowdPower = 0.5;         // economy pass: sales = people ^ this (measured in places you run yourself: about 0.45)
            public const double CleanManaged = 88.0;      // cleanliness moves toward this with a manager: grade A (85), or franchising would refuse the place (5.6, was 80)...
            public const double CleanUnmanaged = 55.0;    // ...and toward this without
            public const double CleanStep = 5.0;
            public const double CookXpShare = 0.5;        // the day's XP: half Cook, half Service
            public const int ManagerSkill = 4;            // Service and Charm
            public const double ManagerHours = 150.0;
            public const double ChapterCash = 3000.0;     // Chapter 6
            public const int GoalNights = 21;             // 5.6: was 14
            public const double GoalCash = 20000.0;        // 5.6: was 15,000
            public const string ModeRun = "run";
            public const string ModeClosed = "closed";
        }

        /// <summary>Step 9.1 the five newer home streets (spec docs/specs/9.1-home-neighbourhoods.md). All guesses until play-tested.</summary>
        public static class Places
        {
            public const int OldStreets = 7;              // the first rows of the street table: challenges keep to these, so weekly codes do not change
            public const int OldRegulars = 35, HomeRegulars = 60;
            public const int FirstChapters = 5, SecondChapters = 6;   // Old town and University quarter, then the other three
            public const string Campus = "campus", Quay = "quay", Stadium = "stadium";
            public const double HolidayTraffic = 0.55;    // the university in summer and the last week of winter
            public const int WinterHolidays = 7;
            public static readonly int[] MarketDays = { 3, 6 };   // of each week
            public const double MarketTraffic = 1.5, MarketCommute = 1.3;
            public const int MatchFirst = 4, MatchLast = 7;       // match day is one of these days of the week
            public const double MatchTraffic = 4.0, MatchFromHour = 11.0, MatchGroups = 1.5;
            public const double MatchEstimate = 2.0;      // the most a match day counts for a place without you
        }

        /// <summary>Step 9.2 the world map (spec docs/specs/9.2-9.5-cities.md).</summary>
        public static class World
        {
            public const string Home = "home";
            public const int UnlockChapters = 7;
            public static readonly double[] Prices = { 50000.0, 50000.0, 55000.0, 60000.0, 70000.0 };   // by how many you have open (step 9.5: 20 to 70 thousand gave cities too fast)
            public const double YourTrip = 150.0, StaffTrip = 60.0;
            public const int StaffDays = 3;                 // days on the way
            public const double TravelPay = 0.5;            // of a day's wage while on the way
            public const double AwayDelivery = 1.1;         // pack prices outside home, and a city supplier outside its own city
            public const double StartRating = 3.6, StartFranchise = 0.2, StartPerCity = 0.1, StartMax = 4.2;
            public const double AwayShare = 0.75;           // Sites.AwayShare in a city
            public const int GoalServed = 1500, GoalLocal = 150, GoalDays = 14;
            public const double GoalRating = 4.2, GoalCash = 5000.0;
            public const double LocalHere = 1.2, LocalAway = 0.6, LocalCrave = 0.9;   // the "Local specialities" cuisine
            // Port Sol
            public const double HeatCold = 2.0 / 1.6;       // on top of the usual heat-wave factor of cold drinks
            public const double HeatFrozen = 2.0;
            public const int QuietFrom = 43, QuietUntil = 56;
            public const double QuietRent = 0.5;
            // Kirabashi
            public const double RoomDepth = 4.0, OwnRoomDepth = 6.0;   // usual 8.5
            public const int Seats = 24, OwnSeats = 36;
            public const double FreeTable2X = 9.0, FreeTableZ = -0.5;   // the two old tables stand side by side
            public const double Patience = 0.8, FastMinutes = 15.0, FastRating = 0.2;
            public const double TyphoonWalkers = 0.15, TyphoonChance = 0.75;
            public const int TyphoonFrom = 22, TyphoonUntil = 41, TyphoonAhead = 2, FestivalAhead = 7;
            public const int SushiCook = 3;
            // Alpenhof
            public const double SnowWalkers = 1.2, HotDrinks = 1.5, PassChance = 0.12;
            // Bellacosta
            public const double PauseFrom = 14.5, PauseUntil = 17.5, PauseWalkers = 0.15, Stay = 1.25, Dessert = 1.3, GradeA = 1.05;
            // Rivermouth
            public const double RiverRainWalkers = 0.85, RainStay = 1.2, Coffee = 1.5;
            public const double CityDrinkChance = 0.12;     // a drinker wants the city's own hot drink
        }

        /// <summary>Step 4.6 changing neighbourhoods (spec docs/specs/4.6-changing-neighbourhoods.md).</summary>
        public static class StreetChange
        {
            public const int ChaptersNeeded = 4;        // nothing changes before Chapter 5
            public const int AnnounceDayOfSeason = 7;   // planned a week before the next season starts
            public const double TwoChangesChance = 0.5;
            public const int MaxSeasons = 3;
            public const int RoadDays = 7;
            public const double RentSwing = 0.15;       // rent follows traffic, at most 15% up or down
            public const double RentStep = 5.0;
        }

        /// <summary>Step 3.3 restaurant interior and layout efficiency (spec docs/specs/3.3-restaurant-interior.md). Playtest starting points.</summary>
        public static class Kitchen
        {
            // the kitchen: behind the counter, to the west of the dining room (same grid as the dining room, 16 cells further west)
            public const double X0 = -4.5, X1 = 3.0;             // kitchen floor x -4.5 to 3.0 (15 cells)
            public const double Z0 = -6.0, Z1 = 1.5;             // machines go at z -6.0 to 1.5 (15 cells)
            public const double AisleZ1 = 2.0;                   // the aisle z 1.5 to 2.0 is walkable but nothing is placed there (the counter is at z 2.0 to 2.6)
            public const double PassX0 = 0.0, PassZ0 = 1.5;      // the pass: the cell x 0.0 to 0.5, z 1.5 to 2.0, where food is handed over (the old stand window)
            public const double SecondsPerTile = 0.3;            // UNITY-PLAN C3: each tile of walking past the free ones adds 0.3 s per trip
            public const int FreeTiles = 2;                      // the first two tiles cost nothing
            public const int MaxPerMachine = 2;                  // step 3.4: up to two grills and two fryers (the drinks station stays one)
            public const int FreeCopies = 1;                     // the first copy of each machine is free and comes with the kitchen
            public const double LooksSecondsPerTile = 0.3;       // how fast staff walk for the looks: 1 tile per 0.3 s
            // default spots (middles) that come with a new kitchen: a little clumsy, not punishing. With the walking rules the grill is
            // 3 tiles from the pass (+0.3 s), the fryer 4 (+0.6 s) and the drinks station 4 (+0.6 s) (the Core checks count them)
            public const double GrillX = -1.25, GrillZ = 0.5;    // 3 x 2 cells at x -2.0 to -0.5, z 0.0 to 1.0: worked from the row z 1.0 to 1.5
            public const double FryerX = 2.0, FryerZ = 0.5;      // 2 x 2 cells at x 1.5 to 2.5, z 0.0 to 1.0: worked from the row z 1.0 to 1.5
            public const double DrinksX = 1.0, DrinksZ = -0.25;  // 2 x 1 cells at x 0.5 to 1.5, z -0.5 to 0.0: worked from the row z 0.0 to 0.5
            // step 3.4: the second till opens window 2 on the counter strip, with its own pass in the aisle behind it
            public const double Till2Price = 350.0, Grill2Price = 500.0, Fryer2Price = 400.0;
            public const double Till2X = -1.75, Till2Z = 2.25;   // the till: one cell at x -2.0 to -1.5, z 2.0 to 2.5 (fixed: no move, no turn)
            public const double Pass2X0 = -2.0, Pass2Z0 = 1.5;   // window 2's pass: the aisle cell behind the till
            public const double Window2X = -1.75;                // guests are served at window 2 here (street side, same z as window 1)
        }

        /// <summary>Step 5.4a your own building (spec docs/specs/5.4-own-building.md). Playtest starting points.</summary>
        public static class Lot
        {
            public const int UnlockChapters = 5;                  // Chapter 5 done: lots are for sale
            public const double Upkeep = 15.0;                    // a night, no rent (a guess, so owning is not entirely free)
            public const double SellShare = 0.80;                 // selling gives back 80% of the lot price...
            public const double FloorBack = 0.5;                  // ...and removing or selling floor gives back half
            public const double KitchenCellPrice = 20.0, DiningCellPrice = 15.0;
            public const int SeatCap = 120;                       // safety limit only
            public const int MaxWaiters = 5;
            public const int MaxCopies = 3;                       // grills and fryers in an own kitchen
            public const int MenuSlots = int.MaxValue;            // no limit
            public const int MorningMinutes = 30;                 // you can still build this long after opening, while nobody is there
            // both walk grids are always the size of the largest lot (D1): the kitchen x -8.5 to 3.0, z -10 to 2.0 (with the aisle);
            // the dining room x 3.5 to 16.0, z -10 to 2.5, plus the door row
            public const double KitchenX0 = -8.5, KitchenZ0 = -10.0;
            public const int KitchenCellsX = 23, KitchenCellsZ = 24;
            public const double DiningX0 = 3.5, DiningZ0 = -10.0;
            public const int DiningCellsX = 25, DiningCellsZ = 26;   // 25 deep + the door row
            public const int DoorCellsX = 4;                      // the cells inside the door that stay (4 x 2)
            public const double WalkInWidth = 2.0, WalkInDepth = 1.5;
            // step 5.4b: inside walls (an edge is one cell side of 0.5 m; a door and a window are two edges)
            public const double WallPrice = 10.0, HalfWallPrice = 8.0, DoorPrice = 60.0, WindowPrice = 40.0;
            public const double WallBack = 0.5;                   // removed, replaced, dropped or sold: half back
            public const double PickDistance = 0.75;              // a door or window goes to the nearest pair of edges within this
            public const double WindowCozy = 0.5;                 // cozy points a window...
            public const int WindowsMax = 6;                      // ...for this many windows
            public const int PrivateSeatsMin = 4, PrivateSeatsMax = 20, PrivateRoomsMax = 2;
            public const double PrivateRating = 0.1;              // a guest who sat in a private room
            public const int RoomNameMax = 20;
            public const double DoorGapX0 = 3.0, DoorGapX1 = 4.6; // the gap in the front wall
            public const double HideZ0 = -11.8;                   // street things are hidden from here (the walk-in) to the front, over the whole lot
            // Chapter 7 "Builder"
            public const double ChapterCash = 5000.0;
            public const int GoalNights = 25, GoalSeats = 50;   // 5.6: 40 (first 14); whole-story check: 25, nothing else was left to do for weeks
            public const int GoalServed = 140;                    // the spec's 180 was not reachable: 90% of the best day found (161), rounded down
            public const double GoalProfit = 1500.0;            // 5.6: 2,500 (first 1,000); whole-story check: 1,500, a relaxed player never got there

            /// <summary>The price of the lot on a street (fixed, not moved by step 4.6; raised in 5.6); 0 = no lot there.</summary>
            public static double Price(string place)
            {
                switch (place)
                {
                    case "office": return 27000.0;
                    case "lowrent": return 22000.0;
                    case "nightlife": return 30000.0;
                    case "park": return 24000.0;
                    case "station": return 26000.0;
                    case "theatre": return 29000.0;
                    default: { PlaceDef p = Catalog.Place(place); return p == null ? 0.0 : p.Lot; }   // step 9.1: the newer streets carry their own
                }
            }
        }

        /// <summary>Step 5.5 franchising (spec docs/specs/5.5-franchising.md, D16). Tuned with "BalanceSim franchise".</summary>
        public static class Franchise
        {
            public const int UnlockChapters = 7;
            public const int MinPlaces = 2, RatingDays = 14;
            public const double MinRating = 4.3;
            public const double SignPrice = 5000.0;              // the new owner pays you this once
            public const int SignEveryDays = 7, OpenAfterDays = 3;
            public const int MinItems = 4, MaxItems = 10;
            public const double FeeShare = 0.06;
            public const double StartQuality = 3.8, MinQuality = 1.0, MaxQuality = 5.0;
            public const int HistoryDays = 14;
            public const double Pull = 0.10;                      // the share of the way to the target each night
            public const double Step = 0.25;                      // the random step, plus or minus
            public static readonly double[] Target = { 3.2, 3.7, 4.4 };          // Relaxed, Good, Strict
            public static readonly double[] StandardSales = { 1.15, 1.0, 0.88 };
            public const double PriceTarget = 0.1, PriceSales = 0.05;            // High: sales +5%, target -0.1; Low the other way
            public const double SalesBase = 0.6, SalesPerStar = 0.1, Weekend = 1.2, SalesSwing = 0.1;
            public const double MinBase = 400.0, MaxBase = 1500.0;
            public const double AirportFactor = 1.3, HarbourFactor = 1.0, UniversityFactor = 0.9, MallFactor = 1.2, NextTownFactor = 0.8;
            public const double PatchQuality = 2.8, PatchStars = 0.1;
            public const int PatchDays = 7, CloseNights = 21, CloseWarning = 2;
            public const double VisitPrice = 150.0, VisitGain = 0.6;
            public const int VisitEveryDays = 3;
            public const double MenuChangeCost = 0.2;
            // Chapter 8 "Brand"
            public const double ChapterCash = 10000.0;
            public const int GoalCount = 3, GoodCount = 3, GoalServed = 14000;   // 5.6: 22,000 (first 25,000); whole-story check: 14,000, it was six weeks of waiting after every other goal
            public const double GoodStars = 4.0, GoalCash = 75000.0;            // 5.6: 100,000 (first 50,000); whole-story check: 75,000 for the relaxed player
        }

        /// <summary>Step 3.4: the restaurant shell's door (the gap in the front wall drawn by the 3.2 shell, x 3.0 to 4.6).</summary>
        public static class Restaurant
        {
            public const double DoorX = 4.25, DoorZ = 2.75;      // the door cell on the dining room's walk grid (x 4.0 to 4.5, z 2.5 to 3.0)
            public const double OutsideZ = 3.4;                  // guests come to the door from the street at this z
        }

        /// <summary>Step 3.4 several machines and waiters (spec docs/specs/3.4-machines-waiters.md). Playtest starting points.</summary>
        public static class Waiters
        {
            public static readonly double[] GroupSizeChances = { 0.40, 0.32, 0.17, 0.11 };   // a sitter comes with 1, 2, 3 or 4 people
            public const int TablesPerWaiter = 4;                // waiter places = ceil(tables / 4), 1 to 3
            public const int MaxWaiters = 3;
            public const double DoorPatienceSeconds = 90.0;      // a group waits this long at the door for a table
            public const double TablePatienceSeconds = 120.0;     // a seated group waits this long for its order to be taken
            public const double FoodPatienceSeconds = 180.0;     // ...and this long after ordering for the food
            public const double PerExtraGuest = 0.25;            // taking an order takes 25% longer for each extra person
            public const double LastCallMinutes = 15.0;          // no new groups in the last 15 min of the last waiter's shift; the waiter then stays until the groups inside are served
            public const double QuickServiceSeconds = 75.0;      // food within this long of ordering earns the bonus
            public const double TableDrinkBonus = 0.15;          // at a table a guest orders a drink 15 points more often (the waiter asks)
            public const double QuickServiceRating = 0.25;
            public const double SecondsPerTile = 0.3;            // waiters walk 1 tile per 0.3 s (like the kitchen)
            public const int MaxAtDoor = 8;                      // more people than this waiting at the door and passersby walk on
            public const double ChipAfterSeconds = 15.0;         // the "Group of 4 waiting for a table" chip shows after this long at the door
            public const double WaitGraceSeconds = 90.0;         // at a table the first 45 s of waiting (seated to served) cost no stars: a table is a slower pace than the window
        }

        /// <summary>World layout in metres (demo layout; x east, z south, stand window faces +z).</summary>
        public static class Layout
        {
            public static readonly double[] LaneZ = { 5.6, 6.8 };
            public const double LaneJitter = 0.25;
            public const double SidewalkZ0 = 4.6;
            public const double SidewalkZ1 = 8.0;
            public const double QueueZ = 3.5;
            public const double QueueSpacing = 0.75;
            public const double ExitX = 17.0;
            public const double EntryJitterX = 2.0;
            public const double TableX = 5.0;
            public const double Table1Z = 2.0;
            public const double Table2Z = -0.3;
            public const double SeatOffsetX = 0.85;
            public const double StandSpotX = 2.7;
            public const double StandSpotXRange = 1.6;
            public const double StandSpotZ = 3.4;
            public const double StandSpotZRange = 0.5;
            public const double LeaveZ = 5.3;
            public const double RivalX = -3.5;                   // Marco's stand across the road
            public const double RivalStandZ = 17.6;
            public const double RivalSpotZ = 15.9;               // where his customers stand
            public const double RivalCurbZ = 8.3;
        }

        /// <summary>Step 3.1 Shop at the stand (spec docs/specs/3.1-build-mode.md). Playtest starting points.</summary>
        public static class Build
        {
            public const string StandVenue = "stand";            // furniture items list the venues that sell them
            public const string StandAreaId = "stand_patio";
            public const double CellSize = 0.5;                  // the grid, in metres
            // the patio: the ground east of the stand where the two tables always stood. Checked against the scene: it stays clear of
            // the line (z 3.5), the standing spot (z 3.4-3.9), the specials and combo boards (z 3.4), the bin, the second fridge and the sidewalk (z 4.6).
            public const double PatioX0 = 3.5, PatioZ0 = -2.5;
            public const double PatioWidth = 5.5, PatioDepth = 5.0;
            public const int StandSeatCap = 40;                  // safety limit only (space decides how many seats fit); benches could in theory reach it
            public const int LayoutsMax = 12;                    // step 6.12: saved room layouts
            public const int LayoutNameMax = 24;                 // characters in a layout name
            public const int LayoutItemsMax = 200;               // pieces in one layout
            public const double RecolourPrice = 10.0;
            public const double SellBackFactor = 0.5;            // selling gives back 50% of what was paid (recolours are not refunded)
            public const int MaxColors = 3;                      // colour choices per item
            public const double TasteFactor = 1.5;               // cozy points that match a guest's taste count x1.5
            public const double RatingPerPoint = 0.04;           // rating bonus = min(0.4, 0.04 x the guest's points)
            public const double RatingMax = 0.4;
            public const double LingerPerPoint = 0.01;           // linger chance x (1 + min(0.10, 0.01 x cozy points))
            public const double LingerMax = 0.10;
            public const double OriginalX = Layout.TableX;       // the table you start with (table 1 of old games)
            public const double OriginalZ = Layout.Table1Z;
            public const double SecondTableZ = Layout.Table2Z;   // where the old "Extra table" upgrade put the second table
            public const double ChairOffsetX = Layout.SeatOffsetX;   // chairs of a 2-seat table sit this far left and right of its middle
            public const double BenchFrontReach = 0.6;           // people on a bench look straight ahead; this far in front is where their food would be
            public const int HistoryMax = 50;                    // undo steps kept in one shop visit
        }

        /// <summary>Step 1.6 bankruptcy rescue (spec docs/specs/1.6-bankruptcy-rescue.md).</summary>
        public static class Rescue
        {
            public const double SellBackFactor = 0.5;            // equipment sells back for 50% of its price
            public const double FamilyAmount = 200.0;            // family loan: $200, no interest
            public const double FamilyPerNight = 20.0;           // paid back $20 a night...
            public const int FamilyStartsAfterNights = 3;        // ...starting 3 nights later
            public const double FamilyMinCash = 20.0;            // ...only on nights that end above $20
            public static readonly string[] Sellable = { "street_sign", "extra_table", "lemonade", "fryer", "cocoa_pot", "espresso", "bin", "fridge2" };
        }

        /// <summary>Step 2.2 stamp card and combos (spec docs/specs/2.2-loyalty-combos.md). Playtest starting points.</summary>
        public static class Deals
        {
            public const int UnlockChapter = 2;                  // both open when Chapter 2 is done
            public const int StampsNeeded = 10;                  // the 10th meal is free (cards hold 0-9)
            public const double RegularComeMultiplier = 1.10;    // regulars' come chance while the card is on
            public const double StopMultiplier = 1.08;           // passersby stop chance while the card is on
            public const double StrangerCardChance = 0.15;       // a served stranger has a card
            public const double StrangerFreeChance = 0.10;       // ...and a card holder's meal is free
            public const int MaxCombosStand = 2;                 // restaurant tier: 4 later
            public const double PriceMinFactor = 0.50;           // combo price limits, of the usual total
            public const double PriceMaxFactor = 1.10;
            public const double DefaultPriceFactor = 0.90;       // price a new combo starts at
            public const double TakeBase = 0.35;                 // take chance = clamp(0.35 + 2.0 x saving, 0.10, 0.90)
            public const double TakePerSaving = 2.0;
            public const double TakeMin = 0.10;
            public const double TakeMax = 0.90;
            public const int HappyHourChapter = 4;               // happy hour is restaurant tier and not built yet
        }

        /// <summary>Step 2.3 supplier loyalty, quality tiers, free samples and bad batches (spec docs/specs/2.3-supplier-relationships.md). Playtest starting points.</summary>
        public static class Loyalty
        {
            public const int UnlockChapter = 2;                  // levels, discounts and tiers only work once Chapter 2 is done (points count from day 1)
            public const double PointsPerDollar = 1.0;           // dollars actually paid (after discount), rush gives none (Bulk Foods Co.)
            public const double LocalPointsPerDollar = 2.0;      // every other supplier
            public const int FadeEveryDays = 7;                  // every 7th midnight...
            public const double FadeShare = 0.02;                // ...an unused supplier loses 2% of its points (rounded down to whole points)
            public static readonly int[] LevelPoints = { 0, 400, 1500, 4000 };               // New customer, Regular, Valued, Partner
            public static readonly double[] Discount = { 0.0, 0.03, 0.06, 0.10 };
            public static readonly double[] BadFactor = { 1.0, 0.8, 0.6, 0.4 };
            public static readonly string[] LevelNames = { "New customer", "Regular", "Valued", "Partner" };
            public static readonly string[] LevelShort = { "New", "Regular", "Valued", "Partner" };
            public const int SelectLevel = 2;                    // Valued: Select tier
            public const int ReserveLevel = 3;                   // Partner: Reserve tier and the free sample
            public static readonly double[] TierPrice = { 1.0, 1.25, 1.60 };               // Standard, Select, Reserve
            public static readonly int[] TierStars = { 0, 1, 2 };
            public static readonly string[] TierNames = { "Standard", "Select", "Reserve" };
            public const double SampleChance = 0.10;             // a Partner adds a free pack of their cheapest product each morning
            public const double BadBase = 0.02;                  // per delivered product line
            public const double BadBulk = 0.04;                  // Bulk Foods Co.

            /// <summary>Step 3.6: wholesale suppliers (Bulk Foods Co. and Cash &amp; Carry): 1 point per dollar and the wholesale bad-batch chance.</summary>
            public static bool IsWholesale(string supplierId) { return supplierId == "bulk" || supplierId == CashCarry.Supplier; }
            public const int BadFirstDay = 6;                    // never on days 1-5
            public const int BadGapDays = 5;                     // at most one per supplier per 5 days
            public const double DiscountRefund = 0.5;            // "ask for a discount": half the line back
            public const double DiscountWaste = 0.25;            // ...and a quarter of the portions (rounded up) thrown out
            public const int DiscountPointsLost = 50;            // ...and the supplier remembers
            public const double UseAnywayStars = 1.0;            // "use it anyway": stock at -1 star (min 1)
            public const double UseAnywayDirt = 3.0;             // ...and cleanliness -3 (stand factor applies as in 1.3)
        }

        /// <summary>Step 2.4 storage and spoilage: how long food keeps, and how much the stand cooler holds.</summary>
        public static class Trends
        {
            public const int WeekDays = 7;               // RULES §21 (step 6.13): the short range, and the days the tips read
            public const int TipDays = 3;                // RULES §21 (step 6.13): days of data before there are tips
            public const int MaxTips = 3;                // RULES §21 (step 6.13)
            public const double LineShare = 0.10;        // RULES §21 (step 6.13): lost to line or tables, of served + lost
            public const double SoldOutShare = 0.05;     // RULES §21 (step 6.13): found sold out, of served + sold out
            public const double WasteShare = 0.08;       // RULES §21 (step 6.13): thrown away, of sales
            public const double ThinShare = 0.45;        // RULES §21 (step 6.13): cost of a dish, of its price
            public const int ThinSold = 10;              // RULES §21 (step 6.13): ...when at least this many sold
            public const double SlowShare = 0.02;        // RULES §21 (step 6.13): of all dishes sold
            public const int SlowMenu = 5;               // RULES §21 (step 6.13): ...with at least this many on the menu
            public const int QuietDays = 3;              // RULES §21 (step 6.13): open this many days in the hour
            public const double QuietGuests = 1.0;       // RULES §21 (step 6.13): served in that hour, on average
            public const double LowStars = 3.5;          // RULES §21 (step 6.13)
            // weekly cost estimates, only used to order the tips
            public const double SalePerGuest = 5.0;      // RULES §21 (step 6.13): a lost guest, without sales to average
            public const double SlowDishCost = 5.0;      // RULES §21 (step 6.13)
            public const double QuietHourCost = 8.0;     // RULES §21 (step 6.13): one quiet hour's pay
            public const double SalesPerStar = 0.2;      // RULES §21 (step 6.13): share of sales one missing star costs
            // silly numbers in a save are dropped
            public const double MaxMoney = 1e9;          // RULES §21 (step 6.13)
            public const int MaxCount = 1000000;         // RULES §21 (step 6.13)
        }

        public static class Storage
        {
            public const int CoolerPortions = 160;               // the stand cooler: groups A-F (nights in the fridge) share this space
            public const int Fridge2Portions = 120;              // the Second fridge adds this much (280 in total)
            public const int Fridge2Price = 250;
            public const int NightsA = 1;                        // A. very fresh
            public const int NightsB = 2;                        // B. made in-house
            public const int NightsC = 3;                        // C. bakery and soft fresh
            public const int NightsD = 5;                        // D. grill and fryer basics
            public const int NightsE = 6;                        // E. dairy
            public const int NightsF = 7;                        // F. week-long
            public const int NightsG = 30;                       // G. pantry and freezer (shelf, no limit at the stand)
            public const int NightsH = 60;                       // H. drinks and dry goods (shelf, no limit at the stand)
            public const int UseTodayNights = 1;                 // 1 night left = "use today"

            // step 3.6: the walk-in cooler of a rented restaurant
            public const int WalkInPrice = 1200;
            public const int WalkInPortions = 500;               // added to the cooler
            public const int WalkInNightsA = 2;                  // nights new food keeps while you have the walk-in
            public const int WalkInNightsB = 3;
            public const int WalkInNightsC = 5;
            public const int WalkInNightsD = 8;
            public const int WalkInNightsE = 9;
            public const int WalkInNightsF = 10;
            public const int WalkInNightsG = NightsG;            // shelf food does not change
            public const int WalkInNightsH = NightsH;
            public const double WalkInX = -3.0, WalkInZ = -6.75; // behind the kitchen's back wall: x -4.0 to -2.0, z -7.5 to -6.0
        }

        /// <summary>Step 3.6: the Cash &amp; Carry warehouse (about 15% below the cheapest wholesale price per portion).</summary>
        public static class CashCarry
        {
            public const string Supplier = "cashcarry";
            public const int Quality = 3;                        // standard quality only
            public const int HotDogPortions = 48, BurgerPortions = 48, FriesPortions = 60, SodaPortions = 48;
            public const double HotDogPrice = 51.00, BurgerPrice = 61.20, FriesPrice = 25.50, SodaPrice = 23.80;
        }

        /// <summary>Step 3.6: standing orders.</summary>
        public static class Standing
        {
            public const double PartnerExtraDiscount = 0.02;     // added to the level discount on the packs a standing line covers
            public const int MinPacks = 1;
            public const int MaxPacks = Stock.MaxPacksPerProduct;
            public const int AllDays = 127;                      // bit 0 Monday ... bit 6 Sunday
        }

        /// <summary>Step 2.5 health inspector (spec docs/specs/2.5-health-inspector.md).</summary>
        public static class Inspector
        {
            public const int UnlockChapter = 2;                  // no visits before Chapter 2 is done
            public const int MinGapDays = 12;                    // the next visit is planned 12-20 days after the last one
            public const int MaxGapDays = 20;
            public const int SoonThresholdDays = 8;              // a planned visit more than 8 days away can be moved sooner...
            public const int SoonMinDays = 5;                    // ...to 5-8 days from now
            public const int SoonMaxDays = 8;
            public const int ReinspectDays = 3;                  // after a Fail
            public const int FromMinute = 11 * 60;               // the visit comes between 11:00 and 16:00
            public const int ToMinute = 16 * 60;
            public const double StaySeconds = 20.0;              // stands by the stand this long
            public const double MessPenalty = 5.0;               // per mess on the tables
            public const double StalePenalty = 10.0;             // per stale portion in the warmer...
            public const double StaleMax = 20.0;                 // ...at most this much
            public const double BadBatchPenalty = 15.0;          // a bad batch was used in the last 3 days
            public const int BadBatchDays = 3;
            public const double OldStockPenalty = 10.0;          // use-today stock in the cooler...
            public const int OldStockPortions = 10;              // ...more than this many portions
            public const int GradeA = 85;                        // 85+ A, 65-84 B, 45-64 C, under 45 Fail
            public const int GradeB = 65;
            public const int GradeC = 45;
            public const double StopA = 1.05;                    // the sticker's stop chance
            public const double StopB = 1.0;
            public const double StopC = 0.9;
            public const double StopFail = 0.9;
            public const double Fine = 150.0;                    // a Fail
            public const int MaxAheadDays = 20;                  // silly saved values are pulled back to this
        }

        /// <summary>Step 3.7 Italian and Mexican food, menu slots and "known as" labels (spec docs/specs/3.7-italian-mexican.md). Playtest starting points.</summary>
        public static class Cuisine
        {
            public const int RestaurantSlots = 16;               // the restaurant menu holds 16 items (§5)
            // the big machines (§4)
            public const double OvenPrice = 1500.0, PastaPrice = 500.0, PlanchaPrice = 600.0, SteamerPrice = 300.0;
            // cuisine pick (§6): weight = appeal x craving x fans x price factor
            public const double AppealAmerican = 1.0, AppealItalian = 0.9, AppealMexican = 0.9;
            public static readonly double[] CraveItalian = { 0.2, 1.0, 0.7, 1.3, 0.6 };   // Breakfast, Lunch, Afternoon, Dinner, Late
            public static readonly double[] CraveMexican = { 0.3, 1.0, 0.8, 1.1, 1.4 };
            public const double FanWeight = 1.3;
            public const double PriceExponent = 1.5;             // (fair / price) ^ (1.5 x the place's price sense)
            public const double PriceFactorMin = 0.2, PriceFactorMax = 1.5;
            public const double SideChance = 0.30;               // garlic bread / nachos
            public const double DessertChance = 0.20;            // tiramisu / churros
            public const double TacoTwoChance = 0.60;            // 2 tacos, else 3
            public const int TacosFew = 2, TacosMany = 3;
            public const double HorchataChance = 0.35;           // a Mexican order
            public const double HorchataAnyChance = 0.08;        // any other order
            // cooking (§7): x grill seconds of the lead cook
            public const double MargheritaFactor = 1.8, PepperoniFactor = 1.8, CalzoneFactor = 2.0, GarlicBreadFactor = 0.8, SpaghettiFactor = 1.3;   // step 4.9: pizzas were 2.0, calzone 2.2, spaghetti 1.5
            public const double TacoFactor = 0.5, NachosFactor = 0.7, QuesadillaFactor = 0.9, BurritoFactor = 1.2, ChurrosFactor = 1.0;
            public const double TiramisuSeconds = 0.35;          // plating, no machine (every dish with no machine: tiramisu, panna cotta, guacamole, tres leches)
            // menu pack 1 (docs/specs/pack-1-italian-mexican-extras.md)
            public const double CarbonaraFactor = 1.4, MinestroneFactor = 1.2, BruschettaFactor = 0.7;
            public const double EnchiladasFactor = 1.3, TamalesFactor = 1.4, EloteFactor = 0.6;
            // menu pack 2: Filipino (docs/specs/pack-2-filipino.md)
            public const double WokPrice = 700.0;
            public const double AppealFilipino = 0.85;
            public static readonly double[] CraveFilipino = { 0.5, 1.1, 0.8, 1.2, 0.9 };   // Breakfast, Lunch, Afternoon, Dinner, Late (silog moves it, see below)
            public const double SilogMorningWalkers = 1.25;      // 06-10 with tapsilog on sale: early birds come for silog
            public const double SilogMorningWeight = 4.0;        // tapsilog against the other Filipino mains, 06-10
            public const double SilogLaterWeight = 0.4;          // ... the rest of the day
            public const double FilipinoGroupWeight = 1.25;      // a guest with company: big shared plates
            public const double FilipinoWinterWeight = 1.15;     // Christmas season
            public const double CalamansiChance = 0.35;          // a Filipino order
            public const double CalamansiAnyChance = 0.08;       // any other order
            public const double AdoboFactor = 1.4, PancitFactor = 1.2, LumpiaFactor = 0.8, GarlicRiceFactor = 0.5;
            public const double LechonKawaliFactor = 1.8, SisigFactor = 1.1, SinigangFactor = 1.5, TapsilogFactor = 1.0;
            // menu pack 3: Chinese (docs/specs/pack-3-chinese.md)
            public const double BambooPrice = 600.0;
            public const double AppealChinese = 0.9;
            public static readonly double[] CraveChinese = { 0.3, 1.2, 0.8, 1.2, 1.0 };   // Breakfast, Lunch, Afternoon, Dinner, Late
            public const double DimSumWeekendWeight = 1.3;      // weekend lunch and afternoon, dim sum basket on sale and a waiter on shift (the carts)
            public const double JasmineTeaChance = 0.4;         // a Chinese order
            public const double JasmineTeaAnyChance = 0.05;     // any other order
            public const double DumplingsFactor = 1.1, FriedRiceFactor = 0.6, ChowMeinFactor = 1.2, SpringRollsFactor = 0.8;
            public const double MapoTofuFactor = 1.2, PekingDuckFactor = 2.0, CharSiuBaoFactor = 0.9, DimSumFactor = 1.5;
            // menu pack 4: Korean (docs/specs/pack-4-korean.md)
            public const double KoreanGrillPrice = 750.0;
            public const double VentilationPrice = 450.0;       // table ventilation: needed for the Korean BBQ recipe
            public const double AppealKorean = 0.9;
            public static readonly double[] CraveKorean = { 0.2, 1.0, 0.7, 1.4, 1.3 };   // Breakfast, Lunch, Afternoon, Dinner, Late
            public const double BarleyTeaChance = 0.4;          // a Korean order
            public const double BarleyTeaAnyChance = 0.05;      // any other order
            public const double BibimbapFactor = 1.6, KimchiFriedRiceFactor = 1.1, TteokbokkiFactor = 0.9, KoreanChickenFactor = 1.8;
            public const double BulgogiFactor = 1.7, JapchaeFactor = 1.5;
            public const double KoreanBbqFactor = 0.6;          // only cutting and plating: the guests cook it themselves
            public const int KoreanBbqMinGroup = 2;             // table grills are for company
            public const double KoreanBbqWeight = 2.5;          // ...who pick it this much more often than another Korean main
            public const double KoreanBbqStay = 2.0;            // eating time x this: they grill at the table
            // menu pack 5: Indian (docs/specs/pack-5-indian.md)
            public const double TandoorPrice = 800.0;
            public const double AppealIndian = 0.9;
            public static readonly double[] CraveIndian = { 0.3, 1.2, 0.7, 1.4, 0.8 };   // Breakfast, Lunch, Afternoon, Dinner, Late
            public const double IndianDrinkChance = 0.4;        // an Indian order: lassi in spring and summer, chai in autumn and winter
            public const double IndianDrinkAnyChance = 0.05;    // any other order
            public const double ButterChickenFactor = 1.6, DalFactor = 1.1, NaanFactor = 0.6, SamosasFactor = 0.9;
            public const double BiryaniFactor = 1.7, PaneerTikkaFactor = 1.3, ThaliFactor = 1.8;
            // step 4.7: Japanese (docs/specs/4.7-japanese.md)
            public const double StockPotPrice = 800.0;
            public const double NoodlePrice = 700.0;
            public const double AppealJapanese = 0.9;
            public static readonly double[] CraveJapanese = { 0.2, 1.2, 0.6, 1.4, 1.1 };   // Breakfast, Lunch, Afternoon, Dinner, Late
            public const double JapaneseWetWinterWeight = 1.4;  // while it rains, and all winter (once)
            public const double GreenTeaChance = 0.4;           // a Japanese order
            public const double GreenTeaAnyChance = 0.05;       // any other order
            public const double ShoyuRamenFactor = 1.4, MisoRamenFactor = 1.5, KaraageFactor = 1.7, GyozaFactor = 0.8;   // step 4.9: were 1.2, 1.3, 1.2, 0.7
            // step 4.8: pub (docs/specs/4.8-pub.md)
            public const double BarPrice = 500.0;
            public const double TapsPrice = 1200.0;
            public const double AppealPub = 0.9;
            public static readonly double[] CravePub = { 0.05, 0.7, 0.7, 1.4, 1.8 };   // Breakfast, Lunch, Afternoon, Dinner, Late
            public const double PubDrinkBonus = 0.2;            // a Pub order, while alcohol is on hand
            public const double PubAlcoholChance = 0.7;         // a Pub order
            public const double ChimaekChance = 0.4;            // Korean fried chicken or Korean BBQ
            public const double AlcoholAnyChance = 0.04;        // any other order
            public const double AlcoholEveningChance = 0.10;    // ...from AlcoholEveningHour
            public const double AlcoholEveningHour = 17.0;
            public const double AlcoholFromHour = 12.0;
            public const double WingsFactor = 1.2, FishChipsFactor = 1.4, PubFriesFactor = 0.7;
            // menu pack 6: Thai (docs/specs/pack-6-thai.md)
            public const double AppealThai = 0.9;
            public static readonly double[] CraveThai = { 0.2, 1.2, 0.7, 1.3, 1.1 };   // Breakfast, Lunch, Afternoon, Dinner, Late
            public const double ThaiSummerWeight = 1.15;        // cold tea weather
            public const double ThaiDeliveryWeight = 1.5;       // a delivery order weighs Thai this much more
            public const double ThaiDeliveryRate = 1.15;        // with a Thai main to sell, the app brings this many more orders
            public const double ThaiIcedTeaChance = 0.45;       // a Thai order's drink
            public const double ThaiIcedTeaAnyChance = 0.05;    // any other order
            public const double PadThaiFactor = 1.2, GreenCurryFactor = 1.4, TomYumFactor = 1.2, MassamanFactor = 1.7, SatayFactor = 0.8;

            // menu pack 7: Vietnamese (docs/specs/pack-7-vietnamese.md)
            public const double AppealVietnamese = 0.9;
            public static readonly double[] CraveVietnamese = { 0.5, 1.5, 0.8, 1.1, 0.7 };   // Breakfast, Lunch, Afternoon, Dinner, Late
            public const double VietCoffeeChance = 0.40;        // a Vietnamese order's drink
            public const double VietCoffeeAnyChance = 0.05;     // any other order
            public const double PhoFactor = 1.2, BanhMiFactor = 0.5, BunChaFactor = 1.6, BanhXeoFactor = 1.5;   // banh mi: the fast lunch

            // menu pack 8: Middle Eastern (docs/specs/pack-8-middle-eastern.md)
            public const double RotisseriePrice = 750.0;
            public const double AppealMideast = 0.9;
            public static readonly double[] CraveMideast = { 0.2, 0.7, 0.5, 0.9, 2.8 };   // Breakfast, Lunch, Afternoon, Dinner, Late
            public const double MintTeaChance = 0.40;           // a Middle Eastern order's drink
            public const double MintTeaAnyChance = 0.05;        // any other order
            public const double ShawarmaFactor = 0.48, FalafelWrapFactor = 1.2, ManakishFactor = 1.3, MixedGrillFactor = 2.0, KnafehFactor = 1.0;   // shawarma is carved, not cooked to order
            // menu pack 9: Caf\u00e9 and bakery (docs/specs/packs-9-14-more-dishes.md)
            public const double AppealCafe = 0.9;
            public static readonly double[] CraveCafe = { 1.6, 1.0, 1.1, 0.3, 0.2 };   // Breakfast, Lunch, Afternoon, Dinner, Late
            public const double CafeCoffeeFactor = 2.0, CafeCoffeeCap = 0.9;   // a Caf\u00e9 order takes coffee this much more often
            public const double MatchaChance = 0.25;            // a Caf\u00e9 order's drink
            public const double MatchaAnyChance = 0.04;         // any other order
            public const double BrunchWeight = 1.3;             // weekend mornings and lunch
            public const int BrunchDishes = 2;                  // Caf\u00e9 mains (or Pancakes) on sale for brunch
            public const double QuicheFactor = 1.4, ClubSandwichFactor = 0.8, CroissantFactor = 0.6, BrownieFactor = 0.7, BananaBreadFactor = 0.8;

            // menu pack 10: American diner (docs/specs/packs-9-14-more-dishes.md)
            public const double DinerChancePerMain = 0.2;       // an American guest takes a diner order, per diner main on sale
            public const double DinerChanceCap = 0.45;
            public const double RootBeerChance = 0.20;          // a diner dish order's drink
            public const double RootBeerAnyChance = 0.03;       // any other order
            public const double PancakeMorningWeight = 1.5;     // pancakes against the other diner mains
            public const double PancakeUntilHour = 11.0;
            public const double NanaStewFactor = 1.5, FriedChickenFactor = 1.6, BbqRibsFactor = 2.0, CheesesteakFactor = 1.2, PancakesFactor = 1.0, CornDogFactor = 0.8;

            // menu pack 11: Japanese home cooking (docs/specs/packs-9-14-more-dishes.md)
            public const double OnigiriBusyWeight = 2.0;        // onigiri's share of the side pick on a delivery or at breakfast
            public const double UdonFactor = 1.1, KatsuCurryFactor = 1.6, OkonomiyakiFactor = 1.4, TempuraFactor = 0.9, TakoyakiFactor = 0.9, TaiyakiFactor = 0.7;

            // menu pack 12: Italian and Mexican, part 2 (docs/specs/packs-9-14-more-dishes.md)
            public const double AguaFrescaChance = 0.35;        // a Mexican order, after horchata missed
            public const double AguaFrescaAnyChance = 0.04;     // any other order
            public const double AguaFrescaSummerFactor = 1.5;   // both chances in summer
            public const double AffogatoWeight = 1.5;           // affogato's weight in the dessert pick ...
            public const double AffogatoFromHour = 11.0, AffogatoUntilHour = 16.0;   // ... between these hours
            public const double RisottoFactor = 1.9, LasagnaFactor = 2.0, AranciniFactor = 0.9, FocacciaFactor = 0.9, PozoleFactor = 1.6, TortasFactor = 1.0;

            // menu pack 13: Filipino and Chinese, part 2 (docs/specs/packs-9-14-more-dishes.md). Longsilog uses the Silog numbers above.
            public const double BibingkaHolidayWeight = 2.0;    // bibingka's weight in the dessert pick on the winter holidays
            public const double CongeeWeight = 1.5;             // congee's weight in the side pick at breakfast (06-10) or in rain, once even when both
            public const double LongsilogFactor = 1.0, KareKareFactor = 1.8, BibingkaFactor = 0.8, SweetSourPorkFactor = 1.2, WontonSoupFactor = 1.1;

            // menu pack 14: Pub and Chef, part 2 (prices are in Balance.Pack14)
            public const double BangersMashFactor = 1.1, BeefPieFactor = 1.7, LoadedWedgesFactor = 0.8, DuckConfitFactor = 1.7, WellingtonFactor = 2.2, FondantFactor = 0.7;

            public const double FoodCourtCookPenalty = 0.08;     // per cuisine beyond the second
            // "known as" (§8)
            public const int LabelChapter = 3;                   // labels start once this chapter is done
            public const int MixDays = 7;
            public const int MinSales = 30;
            public const double SpecialistShare = 0.75;
            public const double PairShare = 0.80;
            public const double CountShare = 0.10;               // a cuisine "counts" from this share
            public const int FoodCourtCuisines = 4;
            public const double SpecialistStop = 1.15, PairStop = 1.10, FoodCourtStop = 0.9;
            public const double SpecialistRating = 0.2, PairRating = 0.1, PoorPairRating = -0.1, FoodCourtRating = -0.2;
            public const double SpecialistWalkers = 1.05;
            public const double SpecialistFanStop = 1.05;        // on top, when the neighbourhood likes that cuisine
            public const int FoodCourtCommentEvery = 3;          // every 3rd rating mentions the muddled menu
        }

        /// <summary>Step 4.8 pub: the licence, kegs and trivia night (docs/specs/4.8-pub.md).</summary>
        public static class Pub
        {
            public const double LicencePrice = 500.0;
            public const int LicenceChapters = 4;       // opens with Chapter 5
            public const int GlassesPerKeg = 40;
            public const double TriviaKitPrice = 150.0;
            public const double TriviaFromHour = 18.0, TriviaToHour = 22.0;
            public const double TriviaWalkers = 1.3;
        }

        /// <summary>Menu pack 6 spice levels (docs/specs/pack-6-thai.md §4).</summary>
        public static class Spice
        {
            public const double MildWeight = 0.9;        // a Mild dish among the mains (or sides)
            public const double HotDrinkBonus = 0.15;    // Hot food: wants a drink more often (still under DrinkCap)
            public const double TooHotChance = 0.2;      // 1 in 5 guests with Hot food
            public const double TooHotRating = -0.5;
            public const double LoveHotRating = 0.1;     // everybody else
            public const double TooHotStars = 0.5;       // taken off an app review
            public const double RangeWeight = 1.1;       // a Mild and a Hot Thai main: Thai wanted more
        }

        /// <summary>Step 4.7 ramen broth (docs/specs/4.7-japanese.md §4).</summary>
        public static class Broth
        {
            public const int BowlsPerPot = 60;          // one bone portion = one bowl
            public const int MinBones = 10;
            public const double SimmerMinutes = 360.0;  // 6 game hours, only while you are open
            public const int AutoBelow = 30;            // "keep the broth going" starts a pot under this many bowls
        }

        /// <summary>Step 4.1 food truck (docs/specs/4.1-food-truck.md).</summary>
        /// <summary>Step 4.3 delivery apps (spec docs/specs/4.3-delivery-apps.md).</summary>
        public static class Delivery
        {
            public const string AppName = "Hungry Hop";
            public const int ChaptersNeeded = 3;                 // Chapter 3 done + a rented restaurant
            public const double FeeShare = 0.25;                 // the app keeps 25% of the bill
            public const double AppPrice = 1.30;                 // step 4.9: the whole bill is 30% higher on the app (customers expect it, no lost stars), which makes up for the fee
            public static readonly double[] OrdersPerHour =      // base orders per hour of the day, 0-23
            {
                0, 0, 0, 0, 0, 0, 0, 0.3, 0.3, 0.3, 0.3, 1.0, 1.0, 1.0, 0.5, 0.5, 0.5, 1.5, 1.5, 1.5, 2.5, 2.5, 2.5, 2.5
            };
            public const double WetMultiplier = 1.3;             // rain or snow
            public const double RepStep = 0.1, RepMin = 0.8, RepMax = 1.2;   // x(1 + 0.1 x (reputation - 3)), clamped
            public const double LowRating = 3.5, LowMultiplier = 0.5;
            public const double TopRating = 4.5, TopMultiplier = 1.2;
            public const double StartRating = 4.0;               // shown as "New" until the first review
            public const int ReviewsKept = 30;
            public const int MaxOpen = 6;
            public const double LastOrderMinutes = 15.0;
            public const double PackSeconds = 1.0;               // step 4.9: was 1.5; sim seconds, x the packer's serve factor
            public const double LateMinutes = 25.0, VeryLateMinutes = 40.0;   // game minutes, order in -> bag packed (spec said 20; bot: 19-24% late at 20, 9-16% at 25)
            public const double CourierMinMinutes = 8.0, CourierMaxMinutes = 16.0;
            public const double GoodFood = 3.5, OkFood = 2.5;    // review: food quality under these gives 4 / 3 stars
            public const double StalePenalty = 1.0, LatePenalty = 1.5, VeryLatePenalty = 3.0;
        }

        public static class Truck
        {
            public const int ChaptersNeeded = 4;                 // step 4.2: Chapter 4 done (reaching Chapter 5 "Talk of the town", with the Seasonal market)
            public const string Used = "used";
            public const string New = "new";
            public const double PriceUsed = 4500.0;
            public const double PriceNew = 9000.0;
            public const double SellBackFactor = 0.5;
            public const int FoodMenuUsed = 3;
            public const int FoodMenuNew = 4;
            public const int DrinkMenu = 2;
            public const int CarryUsed = 150;
            public const int CarryNew = 200;
            public const double NewOrderFactor = 0.85;           // the new truck serves 15% faster
            public const double Upkeep = 15.0;                   // fuel + parking, per trip day
            public const int UsedSpoilNights = 1;                // no fridge: leftovers lose this many extra nights
            public const int CrewMin = 2;
            public const int CrewMax = 3;
            public const double CrewSetupHours = 1.0;            // paid on top of the event hours
            public const int BookAheadMax = 14;
            public const double LevelMin = 1.0;
            public const double LevelMax = 1.6;
            public const double LevelStep = 0.1;
            public const double LevelDefault = 1.2;
            public const double PriceRound = 0.25;
            public const int FillStep = 5;                       // the - / + step of a load row
            public const int FoodShare = 2;                      // "Fill evenly": a food item gets twice a drink's share
            public const int DrinkShare = 1;
            public const double MaxStepSimSeconds = 0.1;
            public const double BaseGuestsPerHour = 12.0;
            public const double RepBase = 0.85;
            public const double RepPerStar = 0.05;
            public const double RepMiddle = 3.0;
            public const double RepMin = 0.7;
            public const double RepMax = 1.0;
            public const double GapMin = 0.6;
            public const double GapMax = 1.4;
            public const int LineMax = 8;
            public const double LikedWeight = 2.0;
            public const double PriceFactorExponent = 1.3;
            public const double PriceFactorMin = 0.2;
            public const double PriceFactorMax = 1.25;
            public const double BuyBase = 0.8;
            public const double BuyMax = 0.95;
            public const double DrinkOnlyChance = 0.3;
            public const double DrinkAddOnChance = 0.5;
            public const double DrinkLikedBoost = 1.5;
            public const double OrderSecondsTwo = 1.9;
            public const double OrderSecondsThree = 1.4;
            public const double LeadServiceStep = 0.04;
            public const int LeadServiceMiddle = 3;
            public const double LeadFactorMin = 0.8;
            public const double LeadFactorMax = 1.2;
            public const double ExtraItemSeconds = 0.3;
            public const double LikedRatingBonus = 0.3;
            public const double GoodFoodPerStar = 0.2;           // farmers' market: per star of quality above 3
            public const double GoodFoodBaseline = 3.0;
            public const int BuzzGuests = 20;
            public const double BuzzStars = 3.0;
            public const double BuzzPct = 0.02;
            public const int BuzzDays = 3;
            public const double BuzzCap = 0.06;
            public const int HistoryMax = 10;
            public const double EatMin = 6.0;                    // seconds a guest stands and eats by the truck
            public const double EatMax = 9.0;
        }

        /// <summary>Step 5.2 specialty importer (docs/specs/5.2-importer-agency.md §1).</summary>
        public static class Import
        {
            public const int UnlockChapters = 5;              // Chapter 5 done
            public const int WagyuPortions = 8;
            public const double WagyuPackPrice = 40.0;
            public const int CraftSodaPortions = 12;
            public const double CraftSodaPackPrice = 18.0;
            public const int Quality = 5;
            public const double BurgerPrice = 16.0, BurgerMin = 6.0, BurgerMax = 36.0;
            public const double SodaPrice = 5.0, SodaMin = 1.5, SodaMax = 12.0;
            public const double BurgerRecipe = 200.0;
            public const double SodaRecipe = 60.0;
            public const double WagyuCookFactor = 1.1;
            public const double WagyuShare = 0.35;            // of American burger wishes, x the price factor
            public const double CraftSodaShare = 0.30;        // of sodas while both are there, x the price factor
            public const double WagyuRating = 0.1;            // "5 stars+"
        }

        /// <summary>Step 5.2 hiring agency and one-day temps (spec §2, §3, §7).</summary>
        public static class Agency
        {
            public const int UnlockChapters = 5;              // Chapter 5 done
            public const double AdCost = 150.0;
            public const int Applicants = 3;
            public const int StarSkill = 4;                   // each agency applicant has one skill of this or more
            public const int StarSkillHigh = 5;
            public const double StarSkillHighChance = 0.25;
            public const int TempSkill = 4;                   // Cook (cook temp) or Service (server temp)
            public const int TempOtherSkill = 2;
            public const double TempWageFactor = 2.0;
            public const int TempMax = 2;                     // booked for one day
            public const int TempHours = 8;                   // a full day on the grid
            public const double GraceMinutes = 5;   // a temp who stays this long past a full hour is not billed for the next one
        }

        /// <summary>Menu pack 14: Pub and Chef, part 2 (docs/specs/packs-9-14-more-dishes.md).</summary>
        public static class Pack14
        {
            public const double BangersPrice = 10.0, BangersMin = 3.5, BangersMax = 25.0, BangersRecipe = 130.0;
            public const double PiePrice = 12.0, PieMin = 4.0, PieMax = 30.0, PieRecipe = 180.0;
            public const double WedgesPrice = 6.0, WedgesMin = 2.0, WedgesMax = 15.0, WedgesRecipe = 90.0;
            public const double CocktailPrice = 9.0, CocktailMin = 3.0, CocktailMax = 22.5, CocktailRecipe = 150.0;
            public const double DuckPrice = 22.0, DuckMin = 7.5, DuckMax = 55.0, DuckRecipe = 280.0;
            public const double WellingtonPrice = 36.0, WellingtonMin = 12.0, WellingtonMax = 90.0, WellingtonRecipe = 450.0;
            public const double FondantPrice = 9.0, FondantMin = 3.0, FondantMax = 22.5, FondantRecipe = 150.0;

            public const int SausagePortions = 20, MashPortions = 30, CocktailPortions = 24, PuffBeefPortions = 6;
            public const double SausagePack = 24.0, MashPack = 12.0, CocktailPack = 54.0, PuffBeefPack = 60.0;

            public const double WellingtonWeight = 0.5;          // Beef Wellington's weight in the pick between Chef mains
            public const double CocktailEveningHour = 20.0;      // from then ...
            public const double CocktailEveningWeight = 1.5;     // ... the cocktail counts this much in the pick between alcoholic drinks
        }

        /// <summary>Step 5.3 Chef's kitchen, Bistro and Fine dining (docs/specs/5.3-chefs-kitchen.md).</summary>
        public static class Chef
        {
            public const int UnlockChapters = 5;              // Chapter 5 done
            public const double RangePrice = 2000.0, WineFridgePrice = 800.0;
            public const double FineSetPrice = 320.0, FineSetCozy = 3.0;
            public const double SteakRecipe = 250.0, SpecialRecipe = 300.0, BruleeRecipe = 120.0;
            // dishes: price, lowest, highest
            public const double SoupPrice = 8.0, SoupMin = 3.0, SoupMax = 18.0;
            public const double ChickenPrice = 18.0, ChickenMin = 7.0, ChickenMax = 40.0;
            public const double SteakPrice = 24.0, SteakMin = 9.0, SteakMax = 52.0;
            public const double WinePrice = 9.0, WineMin = 3.0, WineMax = 20.0;
            public const double SpecialPrice = 26.0, SpecialMin = 10.0, SpecialMax = 56.0;
            public const double BruleePrice = 8.0, BruleeMin = 3.0, BruleeMax = 18.0;
            public const double SoupFactor = 0.6, ChickenFactor = 1.6, SteakFactor = 1.5, SpecialFactor = 1.8, BruleeFactor = 0.5;   // cook factors
            public const int TableGroupMin = 1;               // Chef food: any party a waiter serves (Korean BBQ: 2)
            // products: portions, pack price
            public const int SteakPortions = 10, ImportSteakPortions = 8, ChickenPortions = 10, VegetablePortions = 30, WineGlasses = 30;
            public const double SteakPack = 58.0, ImportSteakPack = 56.0, ChickenPack = 36.0, VegetablePack = 15.0, WinePack = 66.0;
            // demand
            public const double Appeal = 0.8;
            public static readonly double[] Crave = { 0.05, 0.6, 0.4, 1.6, 0.7 };   // Breakfast, Lunch, Afternoon, Dinner, Late
            public const double WineChance = 0.5;             // a Chef order that wants a drink, with wine in stock
            // the weekly special
            public const int Offers = 3;
            public const int DaysPerWeek = 7;                 // day 1 is a Monday
            public const int NewDays = 2;                     // Monday and Tuesday...
            public const double NewRating = 0.1;              // ...are "new this week"
            // Bistro and Fine dining
            public const int LabelDays = 7;
            public const int WaiterDays = 5;                  // ...of the last LabelDays
            public const int LoseAfterNights = 2;
            public const int BistroCuisines = 3;
            public const double BistroShare = 0.15;
            public const double BistroQuality = 4.0, FineQuality = 4.6;
            public const int FineMaxFoods = 10;               // drinks not counted
            public const int HeadCookSkill = 5;
            public const double FinePriceRatio = 1.15;        // average price / fair
            public const double CozyShare = 0.70;             // of Balance.Build.RatingMax
            public const double BistroStop = 1.1, FineStop = 0.8;
            public const double BistroRating = 0.2, FineRating = 0.3;
            public const double FineCozyCap = 2.0;            // x Balance.Build.RatingMax
            public const double FineFeltRatio = 1.6;          // guests accept this much over fair before it hurts
            public const int FineCriticGap = 7;               // days between the street critic's visits
        }

        /// <summary>Step 11.2: dish mastery (docs/specs/11.2-dish-mastery.md). By level: 0 New to 4 Mastered.</summary>
        public static class Mastery
        {
            public static readonly string[] Names = { "New", "Practised", "Skilled", "Expert", "Mastered" };
            public static readonly int[] Sold = { 0, 40, 150, 400, 1000 };                       // sold in total
            public static readonly double[] CookCut = { 0.0, 0.02, 0.03, 0.05, 0.06 };          // share off that food's cooking time
            public static readonly double[] Quality = { 0.0, 0.0, 0.1, 0.15, 0.2 };
            public const double SignatureWeight = 1.25;                                         // a Mastered signature without the skill
            public const int MaxLines = 3;                                                      // more level-ups than this: one line with the number
        }

        /// <summary>Step 5B.1: owner skills (docs/specs/5b.1-owner-skills.md).</summary>
        public static class Owner
        {
            public static readonly int[] GuestMilestones = { 250, 1000, 2500, 5000, 10000, 20000 };   // one point each, plus one per finished chapter
            public static readonly int[] Costs = { 1, 1, 2, 2, 3 };       // by rung, the same on all three paths
            public const double ResetPrice = 250;
            public const int ResetEveryDays = 14;
            public const double CookTimeFactor = 0.92;                    // chef1
            public const double TasteQuality = 0.2;                       // chef2
            public const int ExtraNights = 1;                             // chef3
            public const int ExtraSlots = 2;                              // chef4
            public const double SignatureQuality = 0.5;                   // chef5
            public const double SignatureWeight = 1.5;
            public const double PatienceFactor = 1.25;                    // host1
            public const double RegularFactor = 1.25;                     // host2
            public const int SmoothedPerDay = 5;                          // host3
            public const int SmoothMaxStars = 2;
            public const double StopFactor = 1.15;                        // host4
            public const double RatingBonus = 0.30;                       // host5
            public const double OrderDiscount = 0.03;                     // ty1
            public const double AppFeeShare = 0.18;                       // ty2
            public const double RentFactor = 0.90;                        // ty3
            public const double PayFactor = 0.96;                         // ty4
            public const double WalkerFactor = 1.06;                      // ty5
        }

        /// <summary>Step 5B.2: living ingredient prices (docs/specs/5b.2-ingredient-prices.md). Groups and shocks are in MarketCatalog.</summary>
        public static class Market
        {
            public const double Pull = 0.15;                 // how strongly a drift returns to 1 each night
            public const double DriftMin = 0.90;
            public const double DriftMax = 1.10;
            public const int MinPercent = 75;                // drift x season x shock stays in here
            public const int MaxPercent = 145;
            public const double CashCarryShare = 0.5;        // Cash & Carry moves half as much
            public const double ShockChance = 0.09;          // each midnight with no shock running or announced
            public const int NoticeNights = 2;               // a shock starts this many midnights after the warning
            public const int HistoryNights = 14;
            public const int LockNights = 14;                // tonight included
            public const int LockExtra = 3;                  // points on top of tonight's price
            public const int MaxLocks = 2;
            public const int BigMove = 5;                    // points since last night that make the report
            public const int ShowAbove = 5;                  // red above +5%, green below -5%
            public const double PriceNote = 0.03;            // Restock says "usually" from a 3% difference
            public const double DearShare = 0.45;            // Menu hint: ingredients over 45% of your price...
            public const double DearExtra = 0.03;            // ...and 3% or more dearer than usual
        }

        /// <summary>Step 5B.3: guest needs (docs/specs/5b.3-guest-needs.md). The needs are listed in Needs.cs.</summary>
        public static class Needs
        {
            // share of walkers at a restaurant
            // half the spec shares: at the full ones a meat-only menu lost about 20% of its profit in BalanceSim (target 3 to 8%)
            public const double VegetarianShare = 0.04;
            public const double VeganShare = 0.015;
            public const double GlutenShare = 0.015;
            public const double DairyShare = 0.015;
            public const double FamilyShare = 0.04;
            public const double FamilyWeekendShare = 0.07;
            public const double FoodieShare = 0.02;

            /// <summary>Street factors on the shares (the other streets and needs: 1).</summary>
            public static double StreetFactor(string placeId, string needId)
            {
                if (needId == Core.Needs.Family) return placeId == "park" ? 1.8 : placeId == "theatre" ? 0.5 : placeId == "nightlife" ? 0.2 : placeId == "station" ? 0.6 : placeId == "suburbs" ? 1.8 : placeId == "stadium" ? 1.3 : 1.0;
                if (needId == Core.Needs.Foodie) return placeId == "office" || placeId == "oldtown" ? 1.5 : placeId == "theatre" ? 2.0 : 1.0;
                if (needId == Core.Needs.Vegan || needId == Core.Needs.Vegetarian) return placeId == "campus" ? 1.5 : 1.0;   // step 9.1
                return 1.0;
            }

            public const int CoveredFits = 3;                // this many fitting mains...
            public const double CoveredStop = 1.35;          // ...and those guests stop x this
            public const double CornerStop = 1.15;           // gluten and milk allergy, with the allergy-safe corner
            public const double KidsMenuStop = 1.3;
            public const double NoKidsMenuStop = 0.7;
            public const double FoodieGoodQuality = 4.3;
            public const double FoodieGoodStop = 1.3;
            public const double FoodiePoorQuality = 3.5;
            public const double FoodiePoorStop = 0.6;
            public const double NothingBubbleChance = 0.5;

            public const double KidsPlatePrice = 0.6;        // of the dish's price (and of its fair price)
            public const double KidsCookFactor = 0.7;
            public const double KidSize = 0.7;               // how big the kid is drawn

            public const double FoodieRecommendQuality = 4.5;
            public const double FoodieRecommendRating = 0.4;
            public const double FoodieLetDownRating = -0.5;  // under FoodieGoodQuality
            public const double BuzzPerFoodie = 0.01;        // walkers tomorrow
            public const int BuzzMax = 5;
            public const double FitRating = 0.2;             // a food need served a dish that fits

            public const double MistakeChance = 0.04;        // gluten and milk allergy
            public const double CornerPrice = 300.0;
            public const int CornerChapters = 3;

            public const int HistoryDays = 7;
            public const int CountMax = 9999;                // for silly saves
            public const int HintDishes = 2;
        }

        /// <summary>RULES §20 and ARCHITECTURE §4 saves.</summary>
        /// <summary>Step 7.1 game modes (docs/specs/7.1-modes-sandbox.md).</summary>
        public static class Modes
        {
            public const double UnlimitedCash = 999999.0;        // unlimited money: the cash always reads this
            public const double MinStartCash = 100.0, MaxStartCash = 100000.0;
            public static readonly double[] CashChoices = { 100, 120, 250, 500, 1000, 2000, 5000, 10000, 20000, 50000, 100000 };
            public static readonly double[] GuestChoices = { 0.5, 0.75, 1.0, 1.5, 2.0, 3.0 };
            public const int KitchenFromChapter = 3;             // starting here or later gives the fryer, burger and lemonade
            public const string RainEvent = "rain";             // the event behind "always rain"
            public const double LowestMaxPrice = 3.0;            // step 7.3: a price limit is never below this
            public const int ChallengeInspectMinute = 720;       // the first planned visit of "inspector every N days"
            public const double TruckLeadWage = 8.0, TruckHelperWage = 6.5;
            public const int BronzeAwningMedals = 3, SilverAwningMedals = 6, GoldAwningMedals = 9;
        }

        /// <summary>Step 7.4: the weekly challenge.</summary>
        public static class Weekly
        {
            public const int WeeksKept = 8;
            public const int CornerChapter = 1, StreetChapter = 3;
            public const double CornerCash = 300, StreetCash = 3000;
            public const int RatingGuests = 100;                 // an average rating counts from this many guests
            public const double HardFactor = 0.85;               // medals per hard twist
            public const double StarStep = 0.3, HardStars = 0.1, MaxStars = 4.9;

            /// <summary>The bot's median by street, for 7 and 10 days: money made, guests served, average rating. tools/BalanceSim "challenge".</summary>
            public static double Base(string place, ChallengeScore score, int days)
            {
                double[] r = place == "office" ? new[] { 560.0, 1210, 370, 600, 2.5 }
                    : place == "lowrent" ? new[] { 570.0, 1170, 380, 590, 2.8 }
                    : place == "nightlife" ? new[] { 660.0, 1290, 410, 640, 2.6 }
                    : place == "park" ? new[] { 640.0, 1260, 370, 590, 2.7 }
                    : place == "station" ? new[] { 680.0, 1350, 410, 650, 2.4 }
                    : place == "theatre" ? new[] { 780.0, 1520, 400, 630, 2.2 }
                    : new[] { 160.0, 110, 350, 550, 4.4 };
                return score == ChallengeScore.Profit ? (days <= 7 ? r[0] : Math.Max(r[0], r[1])) : score == ChallengeScore.Guests ? r[days <= 7 ? 2 : 3] : r[4];   // ten days never ask less than seven
            }
        }

        /// <summary>Step 6.14: create your own dish (docs/specs/6.14-own-dish.md).</summary>
        public static class OwnDish
        {
            public static readonly int[] SlotsAt = { 3, 5, 6, 8 };   // chapters done for places 1 to 4
            public const double TestPrice = 40, AddPrice = 150, ChangePrice = 75;
            public const int MaxExtras = 3, TestsKept = 20, NameMin = 2, NameMax = 24;
            // the taste score
            public const int ScoreBase = 45, PairBonus = 7, MaxPairs = 5, ClashPenalty = 9, FreeRepeats = 2, RepeatPenalty = 6, StyleBonus = 6, HomeBonus = 5, HomeParts = 2, SecretSpread = 6;
            // quality: (score - 60) / 70 stars, kept between these
            public const double QualityMiddle = 60, QualityDivisor = 70, QualityMin = -0.5, QualityMax = 0.4;
            // how often it is picked
            public const double WeightBase = 0.7, WeightPerScore = 0.7, NewWeight = 1.3;
            public const int NewDays = 7;
            // fair price = (7 + 0.94 x cost) x (0.9 + score / 500): about the same money a plate whatever the parts, so dear ones are not the only good choice (BalanceSim owndish)
            public const double FairBase = 7, FairPerCost = 0.94, FairScoreBase = 0.9, FairScoreDivisor = 500, MinPriceShare = 1.0 / 3.0, MaxPriceShare = 2.5;
            public const double ExtraCookFactor = 0.1;
            // being talked about
            public const double RegularLineChance = 0.25, CriticStars = 0.25;
            public const int CriticGreat = 80, CriticGood = 70, CriticFair = 45, BigSeller = 500, InventorSold = 100;
        }

        public static class Pet
        {
            // step 8.8, docs/specs/8.8-cafe-pet.md (all guesses)
            public const int StartMood = 70, HappyFrom = 50, NameMax = 12;
            public const int FedMood = 10, HungryMood = 25, PetMood = 5, CrowdMood = 5, Crowd = 40, BasketMood = 3, NeighbourAfter = 5;
            public const double Cozy = 4.0, StayFactor = 1.05, Rating = 0.05, RegularRating = 0.1;
            public const double CatMess = 3.0, DogMess = 4.0, AutoFood = 3.0, HandFood = 2.0;
            public const double WelcomePrice = 40.0, GetPrice = 60.0;
            public const int DogChapters = 4, DogHearts = 5, SitHearts = 4;
            public const double SitChance = 0.6, WalkSpeed = 0.5, InspectorPenalty = 2.0;
            public const int StoriesFromDay = 14, BoostDays = 3, SausageMood = 10, SausageSulk = 5, PosterMood = 10;
            public const double StoryChance = 0.10, SausageMess = 2.0, PosterPull = 1.05, WindowPull = 1.08, PostcardCost = 20.0, PostcardIncome = 90.0;
        }

        public static class Stories
        {
            // step 8.1 and 8.2, docs/specs/8.1-story-engine.md
            public static readonly StoryGroup[] Offered = { StoryGroup.Family, StoryGroup.Rivals, StoryGroup.Town, StoryGroup.Regulars, StoryGroup.Staff };
            // step 8.4 to 8.6, docs/specs/8.4-8.6-rivals-family-town.md
            public const int RivalNights = 14, TinaTrips = 5;     // how well you know a street rival before their story starts
            public const int MarcoShare = 60;                     // a day, as his partner (printed on marco_4)
            public const double CornerShowWalkers = 1.05;         // passersby at the corner once he is bought out, or keeps fighting
            public const int NanaHearts = 3;
            public const double NanaRating = 0.2;
            public const int ChangeSeasons = 2;                   // a street change a story starts
            public const int UnlockChapters = 3;                  // chapters done, unless a card asks for more
            public const int FirstHearts = 5, LaterHearts = 4;    // a regular's first card, and the ones after
            public const int LetterDays = 14;                     // ready this long without a visit: it comes by post
            public const int SnoozeDays = 3;                      // "Not now"
            public const int DaysBetween = 2;                     // one card a day at most, and a day without
            public const int BusyLine = 4;                        // no card while this many wait...
            public const double MaxWaitSeconds = 30;              // ...or somebody waits longer than this
            public const int QuietFirstDays = 3;                  // none on days 1-3 of a new game
            public const int BigFromChapters = 5, BigFactor = 3, HugeFromChapters = 7, HugeFactor = 8, MoneyStep = 5;   // money size
            public const string FixedFirstOptionCard = "fam_6";   // amounts never multiplied: its first choice...
            public static readonly string[] FixedCards = { "marco_4", "tina_3", "one_advance", "one_dream" };   // ...and these cards
            public const double BoostCap = 1.2, RateCap = 0.2;    // strongest passersby and rating boost
            public const string PostcardFrom = "okafor";          // sends a card each New Year's Eve if away for good
            public const double TheoWage = 0.9, MiloWage = 0.8, MiloLearn = 1.5;
            public const int ApplicantDays = 7;
            public const int MaxDaysAhead = 400;                  // saved days further off than this are silly

            // step 8.3 staff friendships and stories, docs/specs/8.3-staff-stories.md
            public const int BondMin = -100, BondMax = 100;
            public const int SharedHours = 2;                     // hours together at one place that count as a shared shift
            public const int BondGoodMorale = 70, BondLowMorale = 30, BondHighStress = 70;
            public const int BondFadeDays = 7;                    // apart: 1 step towards 0 every so many days
            public const int FriendsFrom = 40, ClashFrom = -30;
            public const int BondMorale = 3;                      // morale a day for friends (+) and for a clash (-)
            public const double StaffCardChance = 0.10;           // a day, when a staff card fits
            public const int HouseFrom = 70, LessonFrom = 30, LessonGap = 2, ClashAgainDays = 28;
            public const int ExamDays = 14, AdvanceDays = 21, AdvanceMorale = 40, MumDays = 28, SongCharm = 4, SongDays = 14, SongAgainDays = 56;
            public const int DreamCook = 5, DreamDays = 84, DreamChapters = 5, DreamAgainDays = 112;
            public const int LoanDays = 5, MaxLoan = 80;
            public const double StayRaise = 3.0;
            public const int StayMorale = 20;
            public const int MaxFriendPlaces = 2;
            public const double FriendPlacePay = 25.0, FriendPlaceSwing = 0.2;
            public const int SmallRivalDays = 56;
            public const double SmallRivalShare = 0.03;
        }

        /// <summary>Step 11.1 rush hour (docs/specs/11.1-rush-hour.md). Times are sim-seconds at 1x, which is real seconds.</summary>
        public static class JumpIn
        {
            public const int LunchFrom = 11 * 60 + 30, LunchUntil = 14 * 60;
            public const int DinnerFrom = 17 * 60, DinnerUntil = 20 * 60;
            public const int GuestsNeeded = 3;                  // line and table tickets together
            public const double Minutes = 90.0;                 // game minutes, about 56 s at 1x
            public const int FromDay = 3;                       // without a finished tutorial

            public const double SweepSeconds = 1.6;             // one sweep of the marker, one full pour
            public const double CookWindow = 3.2;               // at least: there and back, so there is a second chance
            public const double PourWindow = 3.2;               // at least: time to start (a pour in progress never times out)
            public const double ServePerfectSeconds = 1.2;      // a right dish this fast is perfect...
            public const double ServeWindow = 2.4;              // ...and this long to pick at all
            public const double EasyFactor = 2.0;               // "Easier timing": zones twice as wide

            public const double CookPerfect = 0.06;             // half of the middle 12%
            public const double CookGood = 0.22;                // ...plus 16% on each side
            public const double PourPerfect = 0.04;
            public const double PourGood = 0.12;
            public const double ZoneFrom = 0.25, ZoneTo = 0.75; // where the green zone's middle can be
            public const double LineFrom = 0.55, LineTo = 0.85; // where the pour line can be

            public const double PerfectTip = 0.06;             // share of the bill, per step, averaged over the order (spec 15%, lowered for the aim of section 4)
            public const double GoodTip = 0.05;                // (spec 7%)
            public const double StreakStep = 0.10;              // per perfect in a row, on the tip
            public const double StreakMax = 0.50;
            public const double RatingBonus = 0.3;              // every step good or better
            public const double GradeA = 0.80, GradeB = 0.55;   // share of the best possible points
            public const int MoraleForA = 2;                    // once a day
            public const int PendingGames = 1;                  // games that may wait behind the one on screen
        }

        /// <summary>Tips all day: a guest who loved the visit tips on the way out; a slightly quieter street at the stand pays for it.</summary>
        public static class Tips
        {
            public const double FromScore = 5.0;      // the unrounded rating (Rating.Raw): nothing went wrong
            public const double FullScore = 6.0;      // the biggest tip from here on
            public const double LowShare = 0.03;      // share of the bill (menu price) at FromScore...
            public const double HighShare = 0.06;     // ...and at FullScore
            public const double RoundTo = 0.05;
            public const double Walkers = 0.94;       // on the people passing the stand, where most guests tip and margins are thin; restaurants keep theirs
        }

        /// <summary>Step 14.0, docs/specs/14.0-landmark.md (stages, styles and guests: LandmarkCatalog).</summary>
        public static class Landmark
        {
            public const int UnlockChapters = 8, GalaEvery = 7, FreshGalas = 3;
            public const int MasteryStage = 2, HeartStage = 3, GuestStage = 4, GalaSold = 100;
            public const double BackBase = 0.5, BackPerPoint = 0.004, HeartStars = 4.0;
        }

        public static class Trips
        {
            // step 11.3, docs/specs/11.3-food-trips.md (days and prices per city: TripCatalog)
            public const int UnlockChapters = 4, MinCook = 3;
            public const int CookHours = 12, HomeMorale = 10, CalmDays = 7;
            public const int CrateDays = 7;
            public const double CrateQuality = 0.3;
            public const int PostcardsKept = 40;
        }

        public static class CookOff
        {
            // step 8.7, docs/specs/8.7-cook-offs.md
            public const int UnlockChapters = 3;                 // chapters done
            public const int DayOfSeason = 6;                    // the contest
            public const int AnnounceDayOfSeason = 1;            // that night's paper, 4 days before (read on day 2)
            public const int LeaveHour = 14, BackHour = 17;      // the cook is away, then the jury
            public const int Fee = 40;                           // x the story size factor: 40 / 120 / 320
            public const int CookPoints = 8, QualityPoints = 6, FullFit = 12, HalfFit = 5, Die = 6;
            public const int Safe = 2, BigWin = 7, BigLoss = 3, Listen = 4, ListenMorale = 70;
            public const int Borrow = 2, ChangePlanWin = 4, ChangePlanLoss = 2, SkillNeeded = 4;
            public const int ServeNow = 1, TellStory = 4, LendSalt = 1;
            public const double LendPull = 1.03;
            public const int LendDays = 3;
            public const double OwnQualityScore = 25.0;          // an own dish: 1 + score / 25, at most 5
            public const double RivalSwing = 8.0;                // normal, around the rival's strength
            public const int RivalPerWin = 2, RivalWinsMost = 8, WinsLookBack = 4;
            public const double FirstPrize = 6.0, SecondPrize = 2.5, ThirdPrize = 1.0;   // x the fee
            public const double FirstPull = 1.12, SecondPull = 1.06;
            public const int FirstPullDays = 5, SecondPullDays = 3;
            public const int FirstMorale = 15, SecondMorale = 8, ThirdMorale = 5, LostMorale = 3;
            public const double FirstXp = 8.0;                   // cooking hours for the winner
            public const double MedalWeight = 1.1;               // the winning dish is wanted more...
            public const int MedalDays = 14;
            public const int LuxuryMain = 18, FineMain = 13, StreetMain = 10;   // prices for the themes
            public const int HistoryKept = 200;
        }

        public static class Save
        {
            public const string Format = "isocafe-save";
            public const int Version = 1;
            public const string GameVersion = "0.1.0";
            public const string AutoSlot = "autosave";
            public static readonly string[] ManualSlots = { "slot1", "slot2", "slot3" };
            public const int DailySlots = 7;                     // step 1.6: the rolling daily autosaves "day-1" ... "day-7"
            public const string DailyPrefix = "day-";
        }
    }
}
