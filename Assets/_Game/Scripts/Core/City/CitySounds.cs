using System;

namespace Cafe.Core
{
    /// <summary>A passing sound (Audio/Calls): played once, now and then, after a pause between the two numbers (seconds).</summary>
    public sealed class CallDef
    {
        public string Name;
        /// <summary>Animals stay quiet in the rain.</summary>
        public bool Animal;
        public double MinPause, MaxPause, Volume;
    }

    /// <summary>Step 12.8: what one city sounds like (spec docs/specs/12.8-city-sounds.md).</summary>
    public sealed class CitySound
    {
        public string City;
        /// <summary>The loops in Audio/Ambience for day and night, without traffic and water.</summary>
        public string Day, Night;
        /// <summary>How busy the traffic loop is here (0 = none, home has it in its bed).</summary>
        public double Traffic;
        /// <summary>The water loop ("" = none) and how far north (z) its edge lies.</summary>
        public string Water = "";
        public double WaterZ;
        public CallDef[] DayCalls, NightCalls;
        /// <summary>The songs in Audio/Music for the day and the evening; more than one take turns.</summary>
        public string[] DaySongs, EveningSongs;
    }

    /// <summary>
    /// The sound table and the mix rules, with no Unity in them. tools/SoundMaker/make_sounds.py reads the numbers out of this file
    /// for its previews, so keep one constant per "const double" line and each call as one C(name, animal, min, max, volume).
    /// </summary>
    public static class CitySounds
    {
        public const string TrafficLoop = "traffic";

        public const double DayFrom = 6;
        public const double DayUntil = 20;
        public const double PauseFrom = 14.5;
        public const double PauseUntil = 17.5;
        public const double PauseFactor = 0.3;
        public const double SnowFactor = 0.5;
        /// <summary>Full rain takes this share off the bed.</summary>
        public const double RainDuck = 0.6;
        /// <summary>Animals stop calling above this much rain.</summary>
        public const double AnimalRain = 0.3;
        public const double NightMusic = 0.75;
        /// <summary>Water is at full level this near to the camera's point (metres), and at <see cref="WaterFarLevel"/> from <see cref="WaterFar"/> on.</summary>
        public const double WaterNear = 8;
        public const double WaterFar = 40;
        public const double WaterFarLevel = 0.3;
        public const double CrossFade = 3;
        public const double SpotFade = 0.4;

        // traffic over the day: straight lines between these points, wrapping at midnight
        public static readonly double[] TrafficHours = { 3, 8, 13, 17.5, 22 };
        public static readonly double[] TrafficLevels = { 0.15, 0.8, 0.6, 1.0, 0.45 };

        /// <summary>Loops of the street people (Audio/Spots), played with AudioDirector.Spot.</summary>
        public static readonly string[] Spots = { "busker_guitar", "busker_accordion", "busker_shamisen", "kids_playing" };
        /// <summary>A busker whose own loop is missing plays this one.</summary>
        public const string BuskerFallback = "busker_guitar";
        /// <summary>One-shots of the street people (Audio/Sfx), played with AudioDirector.Play.</summary>
        public static readonly string[] StreetSfx = { "bike_bell", "dog_bark" };

        // only home has a morning and a night song
        private static readonly string[] HomeMorning = { "morning_families" };
        private static readonly string[] HomeNight = { "night_dream_pop" };

        private static CallDef C(string name, bool animal, double min, double max, double volume)
        {
            return new CallDef { Name = name, Animal = animal, MinPause = min, MaxPause = max, Volume = volume };
        }

        /// <summary>Home first: it is also what an unknown city gets.</summary>
        public static readonly CitySound[] All =
        {
            new CitySound { City = Balance.World.Home, Day = "street_day", Night = "street_night", Traffic = 0,
                DayCalls = new[] { C("birds", true, 12, 35, 0.6) },
                NightCalls = new[] { C("dog_far", true, 30, 90, 0.45) },
                DaySongs = new[] { "day_opinions", "day_autumn" }, EveningSongs = new[] { "evening_city_in_the_rearview" } },
            new CitySound { City = World.PortSol, Day = "portsol_day", Night = "portsol_night", Traffic = 0.45, Water = "waves", WaterZ = 39,
                DayCalls = new[] { C("gull", true, 8, 24, 0.7) },
                NightCalls = new[] { C("ship_horn", false, 60, 150, 0.5) },
                DaySongs = new[] { "portsol_day", "portsol_day_2" }, EveningSongs = new[] { "portsol_evening" } },
            new CitySound { City = World.Kirabashi, Day = "kirabashi_day", Night = "kirabashi_night", Traffic = 0.4,
                DayCalls = new[] { C("crossing_chirp", false, 25, 60, 0.4), C("train", false, 30, 75, 0.65) },
                NightCalls = new[] { C("train", false, 30, 70, 0.6), C("chime", false, 14, 40, 0.55) },
                DaySongs = new[] { "kirabashi_day", "kirabashi_day_2" }, EveningSongs = new[] { "kirabashi_evening" } },
            new CitySound { City = World.Alpenhof, Day = "alpenhof_day", Night = "alpenhof_night", Traffic = 0.25,
                DayCalls = new[] { C("cowbells", false, 15, 40, 0.5), C("church_bell", false, 70, 160, 0.55) },
                NightCalls = new[] { C("owl", true, 20, 55, 0.6) },
                DaySongs = new[] { "alpenhof_day", "alpenhof_day_2" }, EveningSongs = new[] { "alpenhof_evening" } },
            new CitySound { City = World.Bellacosta, Day = "bellacosta_day", Night = "bellacosta_night", Traffic = 0.4,
                DayCalls = new[] { C("swallows", true, 9, 25, 0.55), C("church_bell", false, 70, 160, 0.55) },
                NightCalls = new[] { C("owl", true, 25, 70, 0.55), C("scooter", false, 35, 90, 0.45) },
                DaySongs = new[] { "bellacosta_day", "bellacosta_day_2" }, EveningSongs = new[] { "bellacosta_evening" } },
            new CitySound { City = World.Rivermouth, Day = "rivermouth_day", Night = "rivermouth_night", Traffic = 0.6, Water = "river", WaterZ = 26,
                DayCalls = new[] { C("tram_bell", false, 18, 45, 0.45), C("gull", true, 20, 50, 0.45) },
                NightCalls = new[] { C("ship_horn", false, 60, 150, 0.45), C("siren_far", false, 80, 200, 0.25) },
                DaySongs = new[] { "rivermouth_day", "rivermouth_day_2" }, EveningSongs = new[] { "rivermouth_evening" } },
        };

        /// <summary>The row of this city; home for anything unknown.</summary>
        public static CitySound For(string city)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].City == city) return All[i];
            return All[0];
        }

        public static bool IsDay(double hour) { return hour >= DayFrom && hour < DayUntil; }

        /// <summary>
        /// Which songs belong to this hour (0..24). Home has "morning", "day", "evening" and "night"; the other cities only
        /// "day" (6 to 17) and "evening" (the rest), so their evening song does not start again during the night.
        /// </summary>
        public static string MusicPeriod(CitySound s, double hour)
        {
            if (s.City != Balance.World.Home) return hour >= 6 && hour < 17 ? "day" : "evening";
            if (hour >= 6 && hour < 11) return "morning";
            if (hour >= 11 && hour < 17) return "day";
            if (hour >= 17 && hour < 21) return "evening";
            return "night";
        }

        /// <summary>The songs for a <see cref="MusicPeriod"/> of this city. Ready-made arrays: nothing is built per call.</summary>
        public static string[] Tracks(CitySound s, string period)
        {
            switch (period)
            {
                case "morning": return HomeMorning;
                case "day": return s.DaySongs;
                case "evening": return s.EveningSongs;
                default: return HomeNight;
            }
        }

        /// <summary>The traffic curve at this hour (0..24), before the city, the pause and the snow.</summary>
        public static double TrafficByHour(double hour)
        {
            int last = TrafficHours.Length - 1;
            hour = ((hour % 24.0) + 24.0) % 24.0;
            if (hour < TrafficHours[0]) hour += 24.0;   // the small hours belong to the line from the evening
            int i = 0;
            while (i < last && hour >= TrafficHours[i + 1]) i++;
            double from = TrafficHours[i], to = i == last ? TrafficHours[0] + 24.0 : TrafficHours[i + 1];
            double a = TrafficLevels[i], b = TrafficLevels[i == last ? 0 : i + 1];
            return a + (b - a) * (hour - from) / (to - from);
        }

        /// <summary>How loud the traffic loop is.</summary>
        public static double Traffic(CitySound s, double hour, bool snowing)
        {
            double level = TrafficByHour(hour) * s.Traffic;
            if (s.City == World.Bellacosta && hour >= PauseFrom && hour < PauseUntil) level *= PauseFactor;
            return snowing ? level * SnowFactor : level;
        }

        /// <summary>The bed's level under this much rain (0..1).</summary>
        public static double Bed(double rain) { return 1.0 - RainDuck * Math.Max(0.0, Math.Min(1.0, rain)); }

        public static bool CallAllowed(CallDef call, double rain) { return !call.Animal || rain <= AnimalRain; }

        /// <summary>How loud the water is when the camera looks at the ground point with this z (0 where there is no water).</summary>
        public static double Water(CitySound s, double targetZ)
        {
            if (s.Water.Length == 0) return 0.0;
            double far = (Math.Abs(s.WaterZ - targetZ) - WaterNear) / (WaterFar - WaterNear);
            return 1.0 - (1.0 - WaterFarLevel) * Math.Max(0.0, Math.Min(1.0, far));
        }

        /// <summary>The music's level: softer at night in a city, so that the night is heard.</summary>
        public static double Music(CitySound s, double hour) { return s.City != Balance.World.Home && !IsDay(hour) ? NightMusic : 1.0; }
    }
}
