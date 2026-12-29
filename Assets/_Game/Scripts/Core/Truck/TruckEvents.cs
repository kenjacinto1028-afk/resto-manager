using System;

namespace Cafe.Core
{
    /// <summary>One event the food truck can go to (step 4.1 spec section 2).</summary>
    public sealed class TruckEventDef
    {
        public string Id;
        public string Name;
        public string Scene;             // "park", "night", "festival", "stadium", "fair", "lights"
        public Season[] Seasons;
        public int[] Days;               // days of the season (1-14)
        public int OpenHour, CloseHour;
        public double Fee;
        public double Crowd;
        public double Patience;
        public double PriceUpTo;         // guests find prices fine up to fair x this
        public string[] Likes;           // item ids
        public bool LikesAutumnItems;    // ...and every autumn-only item
        public bool GoodFood;            // quality above 3 stars is noticed
        public double NeedReputation;    // 0 = none
        public bool NeedGradeA;          // no health sticker yet is fine
        public double RainMultiplier = 1.0;
        public double SnowMultiplier = 1.0;
        public string Blurb;

        public double Hours { get { return CloseHour - OpenHour; } }
        public string HoursText { get { return OpenHour.ToString("00") + "-" + CloseHour.ToString("00"); } }

        /// <summary>Does this event take place on this day of the game?</summary>
        public bool IsOn(int day)
        {
            if (day < 1) return false;
            return Array.IndexOf(Seasons, Calendar.SeasonOf(day)) >= 0 && Array.IndexOf(Days, Calendar.DayOfSeason(day)) >= 0;
        }

        /// <summary>Is this item liked here? (A heat wave day adds the cold drinks, at every event.)</summary>
        public bool IsLiked(string itemId, bool heatWave)
        {
            if (heatWave && Array.IndexOf(TruckEvents.ColdDrinks, itemId) >= 0) return true;
            if (Array.IndexOf(Likes, itemId) >= 0) return true;
            if (!LikesAutumnItems) return false;
            MenuItemDef d = Catalog.Item(itemId);
            return d != null && d.OnlyIn == Season.Autumn;
        }
    }

    /// <summary>The six events (spec section 2). Numbers for the truck itself are in <see cref="Balance.Truck"/>.</summary>
    public static class TruckEvents
    {
        public static readonly string[] ColdDrinks = { Catalog.Soda, Catalog.Lemonade, Catalog.IcedCoffee, Catalog.BerryTea, Catalog.PumpkinLemonade };

        private static readonly Season[] AllSeasons = { Season.Spring, Season.Summer, Season.Autumn, Season.Winter };

        public static readonly TruckEventDef[] All =
        {
            new TruckEventDef { Id = "farmers", Name = "Farmers' market", Scene = "park", Seasons = new[] { Season.Spring, Season.Summer, Season.Autumn }, Days = new[] { 6, 13 },
                OpenHour = 8, CloseHour = 14, Fee = 40, Crowd = 1.5, Patience = 0.8, PriceUpTo = 1.1, Likes = new[] { Catalog.Lemonade, Catalog.BerryTea, Catalog.PumpkinLemonade },
                GoodFood = true, RainMultiplier = 0.4, SnowMultiplier = 0.5, Blurb = "Saturday morning stalls in the park. Shoppers like fresh lemonade and good food." },
            new TruckEventDef { Id = "night", Name = "Night market", Scene = "night", Seasons = AllSeasons, Days = new[] { 5, 12 },
                OpenHour = 18, CloseHour = 24, Fee = 70, Crowd = 2.0, Patience = 0.8, PriceUpTo = 1.2, Likes = new[] { Catalog.Fries, Catalog.Burger, Catalog.HerbFries },
                RainMultiplier = 0.4, SnowMultiplier = 0.6, Blurb = "Friday night street food under string lights. Hungry people want fries and burgers." },
            new TruckEventDef { Id = "festival", Name = "Music festival", Scene = "festival", Seasons = new[] { Season.Summer }, Days = new[] { 12, 13, 14 },
                OpenHour = 12, CloseHour = 23, Fee = 175, Crowd = 4.0, Patience = 0.7, PriceUpTo = 1.4, Likes = new[] { Catalog.Soda, Catalog.Lemonade, Catalog.IcedCoffee, Catalog.BerryTea },
                NeedReputation = 3.8, RainMultiplier = 0.2, Blurb = "A huge summer crowd that drinks all day and will not wait long." },
            new TruckEventDef { Id = "stadium", Name = "Stadium game day", Scene = "stadium", Seasons = AllSeasons, Days = new[] { 3, 7, 10, 14 },
                OpenHour = 16, CloseHour = 19, Fee = 70, Crowd = 3.0, Patience = 0.7, PriceUpTo = 1.3, Likes = new[] { Catalog.HotDog, Catalog.Soda },
                NeedGradeA = true, RainMultiplier = 0.3, SnowMultiplier = 0.7, Blurb = "Fans pour in before the game: hot dogs and soda, fast." },
            new TruckEventDef { Id = "pumpkin", Name = "Pumpkin fair", Scene = "fair", Seasons = new[] { Season.Autumn }, Days = new[] { 10, 11 },
                OpenHour = 10, CloseHour = 18, Fee = 90, Crowd = 2.0, Patience = 0.8, PriceUpTo = 1.1, Likes = new[] { Catalog.Cocoa }, LikesAutumnItems = true,
                RainMultiplier = 0.4, Blurb = "Families picking pumpkins. Autumn specials and hot cocoa go well." },
            new TruckEventDef { Id = "lights", Name = "Winter lights", Scene = "lights", Seasons = new[] { Season.Winter }, Days = new[] { 8, 9, 10, 11, 12, 13, 14 },
                OpenHour = 17, CloseHour = 23, Fee = 90, Crowd = 2.0, Patience = 0.8, PriceUpTo = 1.1, Likes = new[] { Catalog.Cocoa, Catalog.Coffee, Catalog.PeppermintCocoa },
                RainMultiplier = 0.5, SnowMultiplier = 1.0, Blurb = "Strollers under the winter lights warm their hands on cocoa and coffee." },
        };

        /// <summary>Step 8.4: only there once Tina's story has started it, so it is not in <see cref="All"/>. Summer day 11 is the free summer day nearest day 26 of the year.</summary>
        public static readonly TruckEventDef TruckDay = new TruckEventDef { Id = "truckday", Name = "Truck Day", Scene = "festival", Seasons = new[] { Season.Summer }, Days = new[] { 11 },
            OpenHour = 12, CloseHour = 23, Fee = 175, Crowd = 4.0, Patience = 0.7, PriceUpTo = 1.4, Likes = new[] { Catalog.Soda, Catalog.Lemonade, Catalog.IcedCoffee, Catalog.BerryTea },
            RainMultiplier = 0.2, Blurb = "Your day with Tina: trucks from all over town, and a crowd as big as the music festival." };

        public static TruckEventDef Get(string id)
        {
            if (id == TruckDay.Id) return TruckDay;
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return All[i];
            return null;
        }
    }
}
