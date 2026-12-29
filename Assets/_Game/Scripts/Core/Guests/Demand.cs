using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// The maths of "how many people walk by and how many stop" (RULES §6):
    /// customers = PLACE (who walks by at each hour) x MENU (what people crave) x how KNOWN you are.
    /// All functions are pure (same input, same answer) so they are easy to test.
    /// </summary>
    public static class Demand
    {
        private static double Bump(double hour, double centre, double width)
        {
            double z = (hour - centre) / width;
            return Math.Exp(-z * z);
        }

        /// <summary>Days 6 and 7 of each week (step 3.2). Day 0 or less means "a weekday" (no day given).</summary>
        public static bool IsWeekend(int day) { return day > 0 && (day - 1) % 7 >= Balance.City.WeekendFirstDay; }

        /// <summary>
        /// Walkers-per-hour factor at an hour of the day (0..24). Rain showers are not in 0.1. Step 3.2: the place scales the whole
        /// street and each bump, and on days 6 and 7 the weekend factor; <paramref name="day"/> 0 (the default) means a weekday.
        /// </summary>
        public static double Walkers(double hour, PlaceDef place, IDictionary<string, double> known, EventDef ev, int day = 0)
        {
            double lunch = Bump(hour, Balance.Place.LunchCentreHour, Balance.Place.LunchWidth);
            double eve = Balance.Place.EveningWeight * Bump(hour, Balance.Place.EveningCentreHour, Balance.Place.EveningWidth);
            double late = Balance.Place.LateWeight * Bump(hour, Balance.Place.LateCentreHour, Balance.Place.LateWidth);
            double baseLevel;
            if (hour < Balance.Place.NightEndHour) baseLevel = place.Night;
            else if (hour < Balance.Place.MorningRampEndHour)
                baseLevel = place.Night + (Balance.Place.DaytimeBase - place.Night) * (hour - Balance.Place.NightEndHour) / (Balance.Place.MorningRampEndHour - Balance.Place.NightEndHour);
            else baseLevel = Balance.Place.DaytimeBase;
            double after = place.AfterBars * Bump(hour, Balance.Place.AfterBarsCentreHour, Balance.Place.AfterBarsWidth);
            double commute = place.Commute * Bump(hour, Balance.Place.CommuteCentreHour, Balance.Place.CommuteWidth);
            double sum = baseLevel + Balance.Place.LunchWeight * lunch * place.Lunch + eve * place.Evening + late * place.Late + after + commute;
            return sum * place.Traffic * (IsWeekend(day) ? place.Weekend : 1.0) * KnownMultiplier(hour, known) * ev.GuestMultiplier;
        }

        /// <summary>Night/morning bands: walkers x (0.5 + 1.5 x known). Daytime is always 1.</summary>
        public static double KnownMultiplier(double hour, IDictionary<string, double> known)
        {
            BandDef b = Catalog.BandAt(hour);
            if (b == null) return 1.0;
            double k;
            if (!known.TryGetValue(b.Id, out k)) k = Balance.Known.Start;
            return Balance.Known.MultBase + Balance.Known.MultSlope * k;
        }

        /// <summary>Index into the craving tables: 0 breakfast, 1 lunch, 2 afternoon, 3 dinner, 4 late.</summary>
        public static int CraveIndex(double hour)
        {
            if (hour >= 6 && hour < 10) return 0;
            if (hour >= 10 && hour < 15) return 1;
            if (hour >= 15 && hour < 18) return 2;
            if (hour >= 18 && hour < 22) return 3;
            return 4;
        }

        /// <summary>How much people want your food right now = 0.6 x best item + 0.4 x average of your food items.</summary>
        public static double MenuFit(double hour, bool hasBurger, bool hasFries, double burgerCrave = 1.0)
        {
            int i = CraveIndex(hour);
            List<double> c = new List<double>();
            c.Add(Catalog.CraveHotDog[i]);
            if (hasBurger) c.Add(Catalog.CraveBurger[i] * burgerCrave);   // step 1.2: autumn comfort food x1.15
            if (hasFries) c.Add(Catalog.CraveFries[i]);
            double best = 0, sum = 0;
            for (int k = 0; k < c.Count; k++) { best = Math.Max(best, c[k]); sum += c[k]; }
            return Balance.Guests.MenuFitBestWeight * best + Balance.Guests.MenuFitAvgWeight * (sum / c.Count);
        }

        /// <summary>(fair / price) ^ 1.3 for the hot dog, kept between 0.2 and 1.6.</summary>
        public static double StopPriceFactor(double dogPrice, double priceSense = 1.0)
        {
            double r = dogPrice / Pricing.Fair(Catalog.HotDog);
            double f = Math.Pow(1.0 / r, Balance.Guests.PriceFactorExponent * priceSense);   // step 3.2: price-sensitive streets react more
            return Math.Max(Balance.Guests.PriceFactorMin, Math.Min(Balance.Guests.PriceFactorMax, f));
        }

        /// <summary>Chance a passerby stops, before the sign bonus: 0.40 x cravings x fryer x burger x price.</summary>
        public static double StopChance(double hour, double dogPrice, bool hasFryer, bool hasBurger, double burgerCrave = 1.0, double priceSense = 1.0)
        {
            return Balance.Guests.BaseStopChance
                * MenuFit(hour, hasBurger, hasFryer, burgerCrave)
                * (hasFryer ? Balance.Upgrades.FryerInterestMultiplier : 1.0)
                * (hasBurger ? Balance.Upgrades.BurgerInterestMultiplier : 1.0)
                * StopPriceFactor(dogPrice, priceSense);
        }

        /// <summary>Hot-dog guests add fries with chance 0.45 x (3 / fries price)^1.3 (cap 90%).</summary>
        public static double FriesAddOn(double friesPrice)
        {
            double f = Math.Pow(Pricing.Fair(Catalog.Fries) / friesPrice, Balance.Guests.FriesAddOnExponent);
            f = Math.Max(Balance.Guests.FriesAddOnMinFactor, Math.Min(Balance.Guests.FriesAddOnMaxFactor, f));
            return Math.Min(Balance.Guests.FriesAddOnCap, Balance.Guests.FriesAddOnBase * f);
        }

        /// <summary>Hot dog price ratio divided by burger price ratio, kept 0.5-1.5.</summary>
        public static double BurgerPriceAdjust(double dogPrice, double burgerPrice)
        {
            double a = (dogPrice / Pricing.Fair(Catalog.HotDog)) / (burgerPrice / Pricing.Fair(Catalog.Burger));
            return Math.Max(Balance.Guests.BurgerPriceAdjMin, Math.Min(Balance.Guests.BurgerPriceAdjMax, a));
        }

        /// <summary>Chance a guest with the burger recipe wants a burger (instead of a hot dog).</summary>
        public static double BurgerChance(bool hasFryer, double dogPrice, double burgerPrice, double burgerCrave = 1.0)
        {
            double basePct = hasFryer ? Balance.Guests.BurgerChanceWithFryer : Balance.Guests.BurgerChance;
            return Math.Min(Balance.Guests.BurgerChanceMax, basePct * burgerCrave * BurgerPriceAdjust(dogPrice, burgerPrice));
        }

        /// <summary>Chance of a drink: 0.45 x event soda factor x (2 / soda price)^1.2 (cap 95%).</summary>
        public static double DrinkChance(double sodaPrice, EventDef ev)
        {
            double f = Math.Pow(Pricing.Fair(Catalog.Soda) / sodaPrice, Balance.Guests.DrinkExponent);
            f = Math.Max(Balance.Guests.DrinkPriceFactorMin, Math.Min(Balance.Guests.DrinkPriceFactorMax, f));
            return Math.Min(Balance.Guests.DrinkCap, Balance.Guests.DrinkBase * ev.SodaMultiplier * f);
        }

        /// <summary>Of the drinkers, the share who want lemonade (35%, x1.6 on heat-wave days).</summary>
        public static double LemonadeChance(double sodaPrice, double lemonPrice, EventDef ev, Season season = Season.Spring)
        {
            double adj = (sodaPrice / Pricing.Fair(Catalog.Soda)) / (lemonPrice / Pricing.Fair(Catalog.Lemonade));
            adj = Math.Max(Balance.Guests.LemonadePriceFactorMin, Math.Min(Balance.Guests.LemonadePriceFactorMax, adj));
            return Math.Min(Balance.Guests.LemonadeCap, Balance.Guests.LemonadeShare * (ev.HeatWave ? Balance.Guests.LemonadeHeatMultiplier : 1.0) * adj
                * Balance.Seasons.ColdDrinks[(int)season]);   // step 1.2: x1.3 summer, x0.6 winter
        }

        /// <summary>Drink chance with the espresso machine's morning boost: +0.20 before 10:00, never above the usual cap (step 1.1).</summary>
        public static double DrinkChanceWithBoost(double sodaPrice, EventDef ev, double hour, bool hasEspresso, Season season = Season.Spring)
        {
            double c = Math.Min(Balance.Guests.DrinkCap, DrinkChance(sodaPrice, ev) * Balance.Seasons.DrinkChance[(int)season]);   // step 1.2: summer x1.15
            if (hasEspresso && hour < Balance.Drinks.MorningBoostBeforeHour) c = Math.Min(Balance.Guests.DrinkCap, c + Balance.Drinks.CoffeeMorningBoost);
            return c;
        }

        /// <summary>
        /// Chance that a drinker picks one of the new drinks (coffee, iced coffee, hot cocoa): the share for the time of
        /// day, x the weather factor, x a price factor (fair / price, 0.6-1.4), at most 60% (step 1.1).
        /// </summary>
        public static double NewDrinkChance(string drinkId, double hour, double price, EventDef ev, bool raining, Season season = Season.Spring)
        {
            int band = CraveIndex(hour);
            double share;
            double weather = 1.0;
            switch (drinkId)
            {
                case Catalog.Coffee:
                    share = Balance.Drinks.CoffeeShare[band];
                    weather = Balance.Seasons.HotDrinks[(int)season];
                    break;
                case Catalog.IcedCoffee:
                    share = Balance.Drinks.IcedCoffeeShare[band];
                    if (ev.HeatWave) weather = Balance.Drinks.IcedCoffeeHeatMultiplier;
                    weather *= Balance.Seasons.ColdDrinks[(int)season];
                    break;
                case Catalog.Cocoa:
                    share = Balance.Drinks.CocoaShare[band];
                    if (raining || ev.Rain || ev.Snow) weather = Balance.Drinks.CocoaRainMultiplier;
                    else if (ev.HeatWave) weather = Balance.Drinks.CocoaHeatMultiplier;
                    weather *= Balance.Seasons.HotDrinks[(int)season] * ev.CocoaMultiplier;
                    break;
                default:
                    return 0.0;
            }
            double f = Pricing.Fair(drinkId) / price;
            f = Math.Max(Balance.Drinks.PriceFactorMin, Math.Min(Balance.Drinks.PriceFactorMax, f));
            return Math.Min(Balance.Drinks.ChanceCap, share * weather * f);
        }
    }
}
