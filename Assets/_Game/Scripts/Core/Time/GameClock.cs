using System;
using System.Globalization;

namespace Cafe.Core
{
    /// <summary>
    /// The day clock. Time is counted in game minutes since midnight (09:00 = 540). One simulation
    /// second equals 1.6 game minutes (RULES §1). The clock knows when the stand opens and closes,
    /// and whether we are in the fast-forward stretch between closing time and midnight.
    /// Speed buttons and pause are the view's business (the runner decides how many sim-seconds to
    /// feed in), so they are not stored here.
    /// </summary>
    public sealed class GameClock
    {
        /// <summary>Game minutes since midnight. 540 = 09:00, 1440 = midnight.</summary>
        public double Minute;
        /// <summary>Minute the stand opened today (later than planned when nobody was scheduled at the planned time).</summary>
        public int OpenMinute = Balance.Time.DefaultOpenMinute;
        /// <summary>The opening time the player chose in Hours (what a save stores). A change applies from the next morning.</summary>
        public int PlannedOpenMinute = Balance.Time.DefaultOpenMinute;
        /// <summary>Minute the stand closes today (what is actually used).</summary>
        public int CloseMinute = Balance.Time.DefaultCloseMinute;
        /// <summary>The closing time the player asked for; each morning it is cut back to staff coverage.</summary>
        public int WantedCloseMinute = Balance.Time.DefaultCloseMinute;
        /// <summary>True once closing time has passed: no new guests, the line is still served.</summary>
        public bool Closed;
        /// <summary>True while fast-forwarding (closed and nobody left to serve).</summary>
        public bool FastForward;
        /// <summary>True at midnight, while the end-of-day screen is up.</summary>
        public bool Midnight;

        public GameClock() { Minute = OpenMinute; }

        public double Hour { get { return Minute / 60.0; } }

        /// <summary>Move the clock forward by some simulation seconds. Returns the game minutes added.</summary>
        public double Advance(double simSeconds)
        {
            double add = simSeconds * Balance.Time.GameMinutesPerSimSecond * (FastForward ? Balance.Time.FastForwardMultiplier : 1.0);
            Minute += add;
            return add;
        }

        /// <summary>Set up a fresh morning.</summary>
        public void StartDay(int openMinute, int closeMinute)
        {
            OpenMinute = openMinute;
            CloseMinute = closeMinute;
            Minute = openMinute;
            Closed = false;
            FastForward = false;
            Midnight = false;
        }

        /// <summary>"09:00" style text for a number of minutes (wraps at 24h, 1440 shows "24:00").</summary>
        public static string Format(double minutes)
        {
            int m = (int)Math.Floor(minutes);
            int h = m / 60;
            int mm = m % 60;
            return h.ToString("00", CultureInfo.InvariantCulture) + ":" + mm.ToString("00", CultureInfo.InvariantCulture);
        }

        public string Text { get { return Format(Minute); } }
    }
}
