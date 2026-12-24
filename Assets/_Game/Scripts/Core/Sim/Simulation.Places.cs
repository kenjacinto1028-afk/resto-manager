using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// Step 9.1 (spec docs/specs/9.1-home-neighbourhoods.md): streets with a rhythm of their own. University holidays, market days at the
    /// harbour and match day at the stadium change the day's copy of the street, never its rent.
    /// </summary>
    public sealed partial class Simulation
    {
        private readonly Dictionary<string, PlaceDef> _dayPlaces = new Dictionary<string, PlaceDef>(StringComparer.Ordinal);
        private int _dayPlacesDay = -1;

        /// <summary>The street with today's rhythm on it; the row itself when today is an ordinary day there.</summary>
        private PlaceDef OnThisDay(PlaceDef p)
        {
            double traffic = StreetSeasonFactor(p, State.Day), commute = 1.0;
            if (IsMarketDay(p.Id, State.Day)) { traffic *= Balance.Places.MarketTraffic; commute = Balance.Places.MarketCommute; }
            if (traffic == 1.0 && commute == 1.0) return p;
            if (_dayPlacesDay != State.Day) { _dayPlaces.Clear(); _dayPlacesDay = State.Day; }
            PlaceDef c;
            // the street's own copy is asked for every time somebody walks by, so it is kept until the day or the street change is another
            if (_dayPlaces.TryGetValue(p.Id, out c) && c.Of == p) return c;
            c = p.Copy();
            c.Of = p;
            c.Traffic *= traffic;
            c.Commute *= commute;
            _dayPlaces[p.Id] = c;
            return c;
        }

        /// <summary>1 to 7.</summary>
        public static int DayOfWeek(int day) { return (Math.Max(1, day) - 1) % 7 + 1; }

        /// <summary>The university is empty all summer and in the last week of winter.</summary>
        public static bool CampusHolidays(int day)
        {
            Season s = Calendar.SeasonOf(day);
            return s == Season.Summer || (s == Season.Winter && Calendar.DayOfSeason(day) > Calendar.DaysPerSeason - Balance.Places.WinterHolidays);
        }

        public static bool IsMarketDay(string place, int day) { return place == Balance.Places.Quay && Array.IndexOf(Balance.Places.MarketDays, DayOfWeek(day)) >= 0; }

        /// <summary>
        /// Match day: one day of each week, from the week's own dice.
        /// shortcut: a game has no fixed seed of its own, so the fixture list is the same in every game; give it a saved seed if that is ever noticed.
        /// </summary>
        public static bool IsMatchDay(string place, int day)
        {
            if (place != Balance.Places.Stadium || day < 1) return false;
            int week = (day - 1) / 7;
            Rng rng;
            unchecked { rng = new Rng((uint)(week + 1) * 2654435761u ^ 0x4D415443u); }
            rng.NextUInt();
            return DayOfWeek(day) == rng.Int(Balance.Places.MatchFirst, Balance.Places.MatchLast);
        }

        /// <summary>The next match day from this day on (today counts). Always within two weeks, and the coming one is always known.</summary>
        public static int NextMatchDay(int day)
        {
            for (int d = Math.Max(1, day); ; d++) if (IsMatchDay(Balance.Places.Stadium, d)) return d;
        }

        /// <summary>What a whole season does to a street's walkers.</summary>
        private static double StreetSeasonFactor(PlaceDef p, int day)
        {
            CityDef c = World.City(p.City);
            if (c != null) return c.SeasonTraffic[(int)Calendar.SeasonOf(day)];   // step 9.2
            return p.Id == Balance.Places.Campus && CampusHolidays(day) ? Balance.Places.HolidayTraffic : 1.0;
        }

        /// <summary>
        /// How today compares with the street's normal, for the estimate of places without you. <paramref name="special"/> adds the single
        /// days (market, match). A match day counts at most double: the room and the team cannot take more.
        /// </summary>
        private double StreetDayFactor(string place, bool special)
        {
            PlaceDef p = Catalog.Place(place);
            if (p == null) return 1.0;
            double f = StreetSeasonFactor(p, State.Day);
            if (special && IsMarketDay(place, State.Day)) f *= Balance.Places.MarketTraffic;
            if (special && IsMatchDay(place, State.Day)) f *= Balance.Places.MatchEstimate;
            return f;
        }

        private bool MatchCrowdNow { get { return State.Clock.Hour >= Balance.Places.MatchFromHour && IsMatchDay(State.City.Here, State.Day); } }

        private double MatchWalkerMultiplier() { return MatchCrowdNow ? Balance.Places.MatchTraffic : 1.0; }

        /// <summary>The die for a group's size: on match day from 11:00 people come together 1.5 times as often.</summary>
        internal double GroupDie(double r)
        {
            if (!MatchCrowdNow) return r;
            double alone = Balance.Waiters.GroupSizeChances[0], now = 1.0 - (1.0 - alone) * Balance.Places.MatchGroups;
            return r < now ? r * alone / now : alone + (r - now) * (1.0 - alone) / (1.0 - now);
        }

        /// <summary>What is going on in this street today and next ("Term time", "Match day tomorrow"), or "".</summary>
        public string StreetRhythmText(string place)
        {
            int day = State.Day;
            if (place == Balance.Places.Campus)
            {
                bool now = CampusHolidays(day);
                int d = day;
                while (CampusHolidays(d) == now) d++;
                return now ? "Holidays until day " + (d - 1) : "Term time, holidays from day " + d;
            }
            if (place == Balance.Places.Quay)
            {
                if (IsMarketDay(place, day)) return "Market day today";
                int d = day;
                while (!IsMarketDay(place, d)) d++;
                return d == day + 1 ? "Market day tomorrow" : "Next market day in " + (d - day) + " days";
            }
            if (place == Balance.Places.Stadium)
            {
                int d = NextMatchDay(day) - day;
                return d == 0 ? "Match day today, from 11:00" : d == 1 ? "Match day tomorrow, from 11:00" : "Next match in " + d + " days (day " + (day + d) + ")";
            }
            return "";
        }

        /// <summary>The paper's headline when a match concerns you: you have a place there and it is tomorrow or a week away.</summary>
        internal string MatchStory()
        {
            if (!IsMine(Balance.Places.Stadium)) return null;
            if (IsMatchDay(Balance.Places.Stadium, State.Day + 1)) return "Match day tomorrow";
            return IsMatchDay(Balance.Places.Stadium, State.Day + 7) ? "Match a week from today (day " + (State.Day + 7) + ")" : null;
        }

        /// <summary>You rent or own a restaurant on this street, whether you are in it or not.</summary>
        public bool IsMine(string place) { return City.Rented == place || State.Sites.Find(place) != null; }

        /// <summary>Was this chapter finished today?</summary>
        internal bool ChapterDoneTonight(DayReport r, int chapter)
        {
            return r.ChaptersDone.Count > 0 && State.ChaptersCompleted >= chapter && State.ChaptersCompleted - r.ChaptersDone.Count < chapter;
        }
    }
}
