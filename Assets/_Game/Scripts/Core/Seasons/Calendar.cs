using System;

namespace Cafe.Core
{
    /// <summary>The four seasons (step 1.2). Saved nowhere: the season always comes from the day number.</summary>
    public enum Season { Spring = 0, Summer = 1, Autumn = 2, Winter = 3 }

    /// <summary>
    /// The game calendar (step 1.2, UNITY-PLAN B6): a year is 4 seasons of 14 days = 56 days, day 1 is the
    /// first day of spring. Everything here is worked out from the day number, so there is nothing to save.
    /// </summary>
    public static class Calendar
    {
        public const int DaysPerSeason = 14;
        public const int DaysPerYear = DaysPerSeason * 4;

        public static readonly string[] SeasonNames = { "Spring", "Summer", "Autumn", "Winter" };

        /// <summary>1-56: which day of the year this game day is.</summary>
        public static int DayOfYear(int day) { return (Math.Max(1, day) - 1) % DaysPerYear + 1; }

        /// <summary>1, 2, 3...: the year of this game day.</summary>
        public static int YearOf(int day) { return (Math.Max(1, day) - 1) / DaysPerYear + 1; }

        public static Season SeasonOf(int day) { return (Season)((DayOfYear(day) - 1) / DaysPerSeason); }

        /// <summary>1-14: the day within its season.</summary>
        public static int DayOfSeason(int day) { return (DayOfYear(day) - 1) % DaysPerSeason + 1; }

        public static string Name(Season s) { return SeasonNames[(int)s]; }

        /// <summary>True on the first day of a season (but not day 1 of a new game).</summary>
        public static bool IsFirstDayOfSeason(int day) { return day > 1 && DayOfSeason(day) == 1; }

        /// <summary>The holiday on this game day, or null (holidays repeat every year).</summary>
        public static EventDef HolidayOn(int day)
        {
            int d = DayOfYear(day);
            for (int i = 0; i < Catalog.Holidays.Length; i++) if (Catalog.Holidays[i].HolidayDay == d) return Catalog.Holidays[i];
            return null;
        }

        // the days of the year the decorations hang, in the order of Catalog.Holidays
        private static readonly int[] DecorFrom = { 7, 21, 31, 36, 45, 48, 55 }, DecorTo = { 9, 23, 33, 40, 47, 54, 56 };

        /// <summary>The holiday whose decorations are up on this game day (some days before it, and a little after the winter one), or null.</summary>
        public static EventDef HolidayDecorOn(int day)
        {
            int d = DayOfYear(day);
            for (int i = 0; i < Catalog.Holidays.Length; i++) if (d >= DecorFrom[i] && d <= DecorTo[i]) return Catalog.Holidays[i];
            return null;
        }

        /// <summary>The next holiday from this day on (today counts), and how many days until it (0 = today).</summary>
        public static EventDef NextHoliday(int day, out int daysUntil)
        {
            for (int k = 0; k <= DaysPerYear; k++)
            {
                EventDef h = HolidayOn(day + k);
                if (h != null) { daysUntil = k; return h; }
            }
            daysUntil = -1;
            return null;
        }

        /// <summary>The first game day of a season in the same year as <paramref name="day"/>.</summary>
        public static int FirstDayOf(Season s, int day)
        {
            return (YearOf(day) - 1) * DaysPerYear + (int)s * DaysPerSeason + 1;
        }

        /// <summary>"Spring, day 5 of 14".</summary>
        public static string Describe(int day)
        {
            return Name(SeasonOf(day)) + ", day " + DayOfSeason(day) + " of " + DaysPerSeason;
        }
    }
}
