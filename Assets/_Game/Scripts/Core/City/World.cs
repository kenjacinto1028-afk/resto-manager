using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace Cafe.Core
{
    /// <summary>Step 9.2: a city on the world map: a group of streets with weather, a festival, goods and one rule of its own (spec docs/specs/9.2-9.5-cities.md).</summary>
    public sealed class CityDef
    {
        public string Id, Name, Feel;
        /// <summary>The rule in two words, what it does, and what to do about it.</summary>
        public string Rule, RuleText, Tip;
        /// <summary>Walkers in spring, summer, autumn and winter.</summary>
        public double[] SeasonTraffic;
        public string Weather;
        public string Festival, FestivalText;
        public int FestivalFrom, FestivalDays = 1;   // day of the year
        public double FestivalFactor;
        public string Supplier;
        /// <summary>Where the pin is on the world map, 0 to 1 from the left and from the top.</summary>
        public double X, Y;

        /// <summary>The festival is on, unless a holiday is on the same day.</summary>
        public bool FestivalOn(int day)
        {
            int d = Calendar.DayOfYear(day);
            return d >= FestivalFrom && d < FestivalFrom + FestivalDays && Calendar.HolidayOn(day) == null;
        }

        /// <summary>"Boardwalk week, days 17 to 20 of the year".</summary>
        public string FestivalWhen { get { return Festival + (FestivalDays == 1 ? ", day " + FestivalFrom : ", days " + FestivalFrom + " to " + (FestivalFrom + FestivalDays - 1)) + " of the year"; } }
    }

    /// <summary>Step 9.2: the cities and the days that only happen there.</summary>
    public static class World
    {
        public const string PortSol = "portsol", Kirabashi = "kirabashi", Alpenhof = "alpenhof", Bellacosta = "bellacosta", Rivermouth = "rivermouth";
        public const string PortHeat = "port_heat", AlpSnow = "alp_snow", RiverRain = "river_rain", Typhoon = "kira_typhoon";
        private const string FestPrefix = "fest_", RainId = "rain";

        /// <summary>In the order they are listed; never reorder (dice use the position).</summary>
        public static readonly CityDef[] Cities =
        {
            new CityDef
            {
                Id = PortSol, Name = "Port Sol", Feel = "A beach town that lives for its summer",
                Rule = "Hot and thirsty", RuleText = "On hot days cold drinks and frozen desserts sell twice as well. Without a walk-in cooler, frozen food keeps one night less in summer.",
                Tip = "Winter is quiet. Run it with a small team, or close it for the season: a closed place pays half rent from day 43 to 56.",
                SeasonTraffic = new[] { 1.0, 1.9, 0.9, 0.55 }, Weather = "Never snows. Summer rain turns into heat.",
                Festival = "Boardwalk week", FestivalText = "Music on the pier and a stall every ten steps. The whole coast is here.", FestivalFrom = 17, FestivalDays = 4, FestivalFactor = 1.4,
                Supplier = "sup_portsol", X = 0.20, Y = 0.74
            },
            new CityDef
            {
                Id = Kirabashi, Name = "Kirabashi", Feel = "Neon, trains and tiny rooms",
                Rule = "Small and fast", RuleText = "Rooms are half as deep: 24 seats at most, 36 in your own building. Guests wait 20% less, but a meal on the table within 15 minutes pleases them.",
                Tip = "Up to twice a year a typhoon keeps almost everybody home. You hear of it two days before; closing that day costs you nothing.",
                SeasonTraffic = new[] { 1.0, 1.0, 1.05, 1.0 }, Weather = "Snow falls as rain.",
                Festival = "Lantern night", FestivalText = "Ten thousand lanterns go up over the river. Nobody cooks at home tonight.", FestivalFrom = 36, FestivalFactor = 2.0,
                Supplier = "sup_kirabashi", X = 0.85, Y = 0.28
            },
            new CityDef
            {
                Id = Alpenhof, Name = "Alpenhof", Feel = "Skis at the door, cheese on the fire",
                Rule = "Winter is summer", RuleText = "Snow brings more people, not fewer, and hot drinks sell 1.5 times as well. Some winter days the pass is closed: only the Alpine dairy delivers.",
                Tip = "The day before the pass closes you are warned. Order for two days then.",
                SeasonTraffic = new[] { 0.55, 0.9, 0.8, 1.9 }, Weather = "Autumn and winter rain falls as snow. No heat waves.",
                Festival = "Winter market", FestivalText = "Wooden stalls, warm hands and a brass band in the snow.", FestivalFrom = 48, FestivalDays = 4, FestivalFactor = 1.4,
                Supplier = "sup_alpine", X = 0.56, Y = 0.16
            },
            new CityDef
            {
                Id = Bellacosta, Name = "Bellacosta", Feel = "Long lunches and longer evenings",
                Rule = "The long pause", RuleText = "From 14:30 to 17:30 the streets are empty. Guests stay 25% longer and order more dessert. The inspector comes twice as often: grade B costs what C costs at home, grade A brings 5% more guests.",
                Tip = "Close in the pause if you like: nobody will hold it against you.",
                SeasonTraffic = new[] { 1.05, 1.15, 1.1, 0.8 }, Weather = "Never snows, and half of the rain stays away.",
                Festival = "Harvest feast", FestivalText = "One table down the whole of the main street, and everyone is somebody's cousin.", FestivalFrom = 36, FestivalDays = 3, FestivalFactor = 1.5,
                Supplier = "sup_bella", X = 0.68, Y = 0.66
            },
            new CityDef
            {
                Id = Rivermouth, Name = "Rivermouth", Feel = "The biggest city, under the biggest cloud",
                Rule = "Rain and coffee", RuleText = "It rains half the time, but here people barely mind, and whoever comes in from it stays 20% longer. Coffee sells 1.5 times as well. The critic comes twice as often.",
                Tip = "The highest rents and the most people. Bring your best team.",
                SeasonTraffic = new[] { 1.0, 1.0, 1.05, 1.0 }, Weather = "Half of all ordinary days are rainy.",
                Festival = "Coffee week", FestivalText = "Every roaster in the country pours for free on the bridge. Then everyone is hungry.", FestivalFrom = 2, FestivalDays = 4, FestivalFactor = 1.3,
                Supplier = "sup_river", X = 0.36, Y = 0.36
            }
        };

        /// <summary>Weather as these cities know it. They are only ever swapped in, never rolled.</summary>
        private static readonly EventDef[] CityEvents = MakeEvents();

        private static EventDef[] MakeEvents()
        {
            List<EventDef> l = new List<EventDef>
            {
                new EventDef { Id = PortHeat, City = PortSol, Headline = "Beach heat in Port Sol", Text = "The sand is too hot to walk on. Everyone wants something cold, twice.", GuestMultiplier = 1.0, SodaMultiplier = 2.0, HeatWave = true },
                new EventDef { Id = AlpSnow, City = Alpenhof, Headline = "Fresh snow in Alpenhof", Text = "Perfect snow since the morning. The lifts are full, and they will all come down hungry and cold.", GuestMultiplier = Balance.World.SnowWalkers, SodaMultiplier = 0.7, Snow = true, CocoaMultiplier = 1.5 },
                new EventDef { Id = RiverRain, City = Rivermouth, Headline = "Rain in Rivermouth", Text = "Umbrellas up, business as usual. Those who come in from the wet will stay a while.", GuestMultiplier = Balance.World.RiverRainWalkers, SodaMultiplier = 0.9, Rain = true },
                new EventDef { Id = Typhoon, City = Kirabashi, Headline = "Typhoon over Kirabashi", Text = "Trains stop and shutters are down. Almost nobody will be out. Stay closed if you like.", GuestMultiplier = Balance.World.TyphoonWalkers, SodaMultiplier = 1.0, Rain = true }
            };
            for (int i = 0; i < Cities.Length; i++)
                l.Add(new EventDef { Id = FestPrefix + Cities[i].Id, City = Cities[i].Id, Name = Cities[i].Festival, Headline = Cities[i].Festival + " in " + Cities[i].Name, Text = Cities[i].FestivalText, GuestMultiplier = Cities[i].FestivalFactor, SodaMultiplier = 1.0 });
            return l.ToArray();
        }

        public static EventDef Event(string id)
        {
            for (int i = 0; i < CityEvents.Length; i++) if (CityEvents[i].Id == id) return CityEvents[i];
            return null;
        }

        /// <summary>The city with this id, or null (home is not one of them).</summary>
        public static CityDef City(string id)
        {
            for (int i = 0; i < Cities.Length; i++) if (Cities[i].Id == id) return Cities[i];
            return null;
        }

        /// <summary>"home" or the id of the city a street lies in.</summary>
        public static string CityOf(string place)
        {
            PlaceDef p = Catalog.Place(place);
            return p == null ? Balance.World.Home : p.City;
        }

        public static string Name(string city) { CityDef c = City(city); return c == null ? "Home" : c.Name; }

        public static List<PlaceDef> Streets(string city)
        {
            List<PlaceDef> l = new List<PlaceDef>();
            for (int i = 0; i < Catalog.Neighbourhoods.Length; i++) if (Catalog.Neighbourhoods[i].City == city) l.Add(Catalog.Neighbourhoods[i]);
            return l;
        }

        // ---------- days worked out from the calendar ----------
        // shortcut: like the match days of 9.1 these are the same in every game; give the game a saved seed if that is ever noticed.

        private static Rng Dice(int number, uint salt)
        {
            Rng r;
            unchecked { r = new Rng((uint)(number + 1) * 2654435761u ^ salt); }
            r.NextUInt();
            return r;
        }

        /// <summary>A typhoon in Kirabashi: at most one in the last week of summer and the week after, and one later in autumn.</summary>
        public static bool TyphoonOn(int day)
        {
            int d = Calendar.DayOfYear(day);
            if (day < 1 || d < Balance.World.TyphoonFrom || d > Balance.World.TyphoonUntil) return false;
            Rng r = Dice(Calendar.YearOf(day), 0x54595048u);
            int span = (Balance.World.TyphoonUntil - Balance.World.TyphoonFrom + 1) / 2;
            for (int i = 0; i < 2; i++)
            {
                bool comes = r.Chance(Balance.World.TyphoonChance);
                int on = Balance.World.TyphoonFrom + i * span + r.Int(0, span - 1);
                if (comes && on == d) return Calendar.HolidayOn(day) == null && !City(Kirabashi).FestivalOn(day);
            }
            return false;
        }

        /// <summary>The road to Alpenhof is shut on the morning of this day.</summary>
        public static bool PassClosed(int day) { return day > 1 && Calendar.SeasonOf(day) == Season.Winter && Dice(day, 0x50415353u).Chance(Balance.World.PassChance); }

        /// <summary>What this day's event becomes in this city (the id it was, when nothing changes). <paramref name="half"/> is that day's own die.</summary>
        internal static string Swap(string city, int day, string raw, double half)
        {
            CityDef c = City(city);
            EventDef ev = Catalog.Event(raw);
            if (c == null || ev.IsHoliday) return raw;
            if (city == Kirabashi && TyphoonOn(day)) return Typhoon;
            if (c.FestivalOn(day)) return FestPrefix + c.Id;
            Season s = Calendar.SeasonOf(day);
            switch (city)
            {
                case PortSol: return ev.Snow ? Catalog.EventQuiet : ev.HeatWave || (ev.Rain && s == Season.Summer) ? PortHeat : raw;
                case Kirabashi: return ev.Snow ? RainId : raw;
                case Alpenhof: return ev.Snow || (ev.Rain && (s == Season.Autumn || s == Season.Winter)) ? AlpSnow : ev.HeatWave ? Catalog.EventQuiet : raw;
                case Bellacosta: return ev.Snow || (ev.Rain && half < 0.5) ? Catalog.EventQuiet : raw;
                default: return ev.Rain || (!ev.Snow && !ev.HeatWave && ev.Days == 1 && half < 0.5) ? RiverRain : raw;
            }
        }
    }

    /// <summary>Step 9.2: what you have done in one city.</summary>
    public sealed class CityProgress
    {
        /// <summary>Guests served and dishes of the city sold while you were there yourself.</summary>
        public int Served, Local;
        /// <summary>Your average rating on the last days you were there.</summary>
        public readonly List<double> Ratings = new List<double>();
        public bool Done;

        public double Average
        {
            get
            {
                double s = 0;
                for (int i = 0; i < Ratings.Count; i++) s += Ratings[i];
                return Ratings.Count == 0 ? 0.0 : s / Ratings.Count;
            }
        }

        public bool ServedDone { get { return Served >= Balance.World.GoalServed; } }
        public bool RatingDone { get { return Ratings.Count >= Balance.World.GoalDays && Average >= Balance.World.GoalRating - 1e-9; } }
        public bool LocalDone { get { return Local >= Balance.World.GoalLocal; } }
    }

    /// <summary>Step 9.2: <see cref="GameState.World"/>. Saved in the optional "world" block; none = you never left home.</summary>
    public sealed class WorldState
    {
        /// <summary>The cities you have opened, in the order you did.</summary>
        public readonly List<string> Open = new List<string>();
        /// <summary>City tickets not used yet.</summary>
        public int Tickets;
        private readonly Dictionary<string, CityProgress> _progress = new Dictionary<string, CityProgress>(StringComparer.Ordinal);

        public CityProgress Of(string city)
        {
            CityProgress p;
            if (!_progress.TryGetValue(city, out p)) _progress[city] = p = new CityProgress();
            return p;
        }

        public int Finished { get { int n = 0; foreach (CityProgress p in _progress.Values) if (p.Done) n++; return n; } }

        internal JToken Write()
        {
            if (Open.Count == 0 && _progress.Count == 0) return null;
            JObject cities = new JObject();
            for (int i = 0; i < World.Cities.Length; i++)
            {
                CityProgress p;
                if (!_progress.TryGetValue(World.Cities[i].Id, out p)) continue;
                cities[World.Cities[i].Id] = new JObject { ["served"] = p.Served, ["local"] = p.Local, ["ratings"] = new JArray(p.Ratings), ["done"] = p.Done };
            }
            return new JObject { ["open"] = new JArray(Open), ["tickets"] = Tickets, ["cities"] = cities };
        }

        /// <summary>Unknown and repeated cities are dropped, silly numbers clamped, wrong kinds ignored.</summary>
        internal void Load(JToken t)
        {
            Open.Clear(); _progress.Clear(); Tickets = 0;
            JObject o = t as JObject;
            if (o == null) return;
            if (o["open"] is JArray open)
                foreach (JToken x in open) if (x.Type == JTokenType.String && World.City((string)x) != null && !Open.Contains((string)x)) Open.Add((string)x);
            Tickets = Int(o["tickets"], 100);
            JObject cities = o["cities"] as JObject;
            for (int i = 0; cities != null && i < World.Cities.Length; i++)
            {
                JObject c = cities[World.Cities[i].Id] as JObject;
                if (c == null) continue;
                CityProgress p = Of(World.Cities[i].Id);
                p.Served = Int(c["served"], 1000000);
                p.Local = Int(c["local"], 1000000);
                p.Done = c["done"] != null && c["done"].Type == JTokenType.Boolean && (bool)c["done"];
                if (c["ratings"] is JArray r)
                    foreach (JToken x in r) if ((x.Type == JTokenType.Float || x.Type == JTokenType.Integer) && p.Ratings.Count < Balance.World.GoalDays) p.Ratings.Add(Math.Max(1.0, Math.Min(5.0, (double)x)));
            }
        }

        private static int Int(JToken t, int max) { return t == null || (t.Type != JTokenType.Integer && t.Type != JTokenType.Float) ? 0 : (int)Math.Max(0, Math.Min(max, (double)t)); }
    }
}
