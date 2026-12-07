using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// Seated-guest moments (step 1.5, spec docs/specs/1.5-seated-moments.md): what a guest at a table does for show
    /// (chat, photo of the food, feed a pigeon, cards...). Looks only: it uses its own dice (<c>_seatFx</c>), never
    /// <c>State.Rng</c> and never the other looks dice, so it cannot change how the game plays.
    /// </summary>
    public sealed partial class Simulation
    {
        private Rng _seatFx = new Rng(11);
        /// <summary>Switch for the checks: off = every seated guest just eats.</summary>
        internal bool SeatActivitiesOn = true;

        /// <summary>Text for the guest card, or null for plain eating.</summary>
        public static string ActivityText(SeatActivity a)
        {
            switch (a)
            {
                case SeatActivity.Chat: return "Chatting";
                case SeatActivity.Laugh: return "Laughing";
                case SeatActivity.ReadPaper: return "Reading the morning paper";
                case SeatActivity.Photo: return "Taking a photo of the food";
                case SeatActivity.FeedPigeon: return "Feeding a pigeon";
                case SeatActivity.PlayCards: return "Playing cards";
                case SeatActivity.ShareFries: return "Sharing fries";
                case SeatActivity.ShakeUmbrella: return "Shaking out an umbrella";
                default: return null;
            }
        }

        private readonly Guest[] _seatMap = new Guest[16];
        private bool _seatMapOn;

        private static int TableOf(int seat) { return seat / Balance.Seated.SeatsPerTable; }

        /// <summary>Another seated guest at the same table, or null.</summary>
        internal Guest TableMate(Guest g)
        {
            if (g.SeatIndex < 0) return null;
            if (_seatMapOn)
            {
                // the cache built for this tick (one pass over the guests instead of one per call)
                int first = TableOf(g.SeatIndex) * Balance.Seated.SeatsPerTable;
                for (int k = first; k < first + Balance.Seated.SeatsPerTable && k < _seatMap.Length; k++)
                    if (k != g.SeatIndex && _seatMap[k] != null) return _seatMap[k];
                return null;
            }
            for (int i = 0; i < GuestList.Count; i++)
            {
                Guest o = GuestList[i];
                if (o != g && o.SeatIndex >= 0 && TableOf(o.SeatIndex) == TableOf(g.SeatIndex)
                    && (o.State == GuestState.EatingAtSeat || o.State == GuestState.Lingering)) return o;
            }
            return null;
        }

        private static bool Seated(Guest g) { return g.SeatIndex >= 0 && (g.State == GuestState.EatingAtSeat || g.State == GuestState.Lingering); }

        private void SetActivity(Guest g, SeatActivity a, double seconds)
        {
            g.Activity = a;
            g.ActivityTimer = seconds;
        }

        /// <summary>Is the current activity still allowed (rain started, partner left...)?</summary>
        private bool ActivityStillValid(Guest g)
        {
            Guest mate = TableMate(g);
            bool raining = State.Weather.On;
            switch (g.Activity)
            {
                case SeatActivity.Chat: return mate != null;
                case SeatActivity.Laugh: return mate != null && g.State == GuestState.Lingering;
                case SeatActivity.ReadPaper: return g.ReadingPaper;
                case SeatActivity.Photo: return !raining;
                case SeatActivity.FeedPigeon: return !raining && g.State == GuestState.Lingering;
                case SeatActivity.PlayCards: return mate != null && g.State == GuestState.Lingering && mate.State == GuestState.Lingering;
                case SeatActivity.ShareFries: return mate != null && (FriesOrdered(g) || FriesOrdered(mate));
                case SeatActivity.ShakeUmbrella: return raining;
                default: return true;
            }
        }

        private static bool FriesOrdered(Guest g) { return g.Order != null && g.Order.Fries; }

        /// <summary>
        /// Picks a new activity for a seated guest. <paramref name="sitDown"/> is the pick when they sit down;
        /// otherwise it is a change while eating or lingering. Both guests of a pair activity get it.
        /// </summary>
        internal void PickActivity(Guest g, bool sitDown)
        {
            Rng d = _seatFx;
            double secs = d.Range(Balance.Seated.ChangeMin, Balance.Seated.ChangeMax);
            if (g.ReadingPaper) { SetActivity(g, SeatActivity.ReadPaper, secs); return; }
            bool raining = State.Weather.On;
            bool lingering = g.State == GuestState.Lingering;
            Guest mate = TableMate(g);
            SeatActivity before = g.Activity;

            if (sitDown && raining) { SetActivity(g, SeatActivity.ShakeUmbrella, Balance.Seated.UmbrellaSeconds); return; }
            if (sitDown && !raining && d.Chance(Balance.Seated.PhotoChance)) { SetActivity(g, SeatActivity.Photo, Balance.Seated.PhotoSeconds); return; }
            if (mate != null && !mate.ReadingPaper && (FriesOrdered(g) || FriesOrdered(mate)) && d.Chance(Balance.Seated.FriesChance))
            {
                SetActivity(g, SeatActivity.ShareFries, secs);
                SetActivity(mate, SeatActivity.ShareFries, secs);
                return;
            }
            if (mate != null && !mate.ReadingPaper && lingering && mate.State == GuestState.Lingering && d.Chance(Balance.Seated.CardsChance))
            {
                SetActivity(g, SeatActivity.PlayCards, secs);
                SetActivity(mate, SeatActivity.PlayCards, secs);
                return;
            }
            if (lingering && !raining && d.Chance(Balance.Seated.PigeonChance)) { SetActivity(g, SeatActivity.FeedPigeon, secs); return; }
            if (mate != null && d.Chance(Balance.Seated.ChatChance))
            {
                if (lingering && before == SeatActivity.Chat && d.Chance(Balance.Seated.LaughChance)) SetActivity(g, SeatActivity.Laugh, Balance.Seated.LaughSeconds);
                else SetActivity(g, SeatActivity.Chat, secs);
                return;
            }
            SetActivity(g, SeatActivity.Eat, secs);
        }

        private void TickSeatActivities(double dt)
        {
            Array.Clear(_seatMap, 0, _seatMap.Length);
            for (int i = 0; i < GuestList.Count; i++)
            {
                Guest s = GuestList[i];
                if (Seated(s) && s.SeatIndex < _seatMap.Length) _seatMap[s.SeatIndex] = s;
            }
            _seatMapOn = true;
            try { TickSeatActivitiesInner(dt); } finally { _seatMapOn = false; }
        }

        private void TickSeatActivitiesInner(double dt)
        {
            for (int i = 0; i < GuestList.Count; i++)
            {
                Guest g = GuestList[i];
                if (!Seated(g) || !SeatActivitiesOn)
                {
                    g.Activity = SeatActivity.Eat;
                    g.ActInit = false;   // a guest who sits down again is a new sit-down
                    g.ActState = GuestState.Walking;
                    continue;
                }
                g.SatFor += dt;
                if (SingAlongOn) { g.Activity = SeatActivity.Eat; g.ActState = g.State; g.ActInit = true; continue; }   // the song wins
                if (!g.ActInit) { g.ActInit = true; g.ActState = g.State; PickActivity(g, true); continue; }
                bool lingerStart = g.State != g.ActState;
                g.ActState = g.State;
                g.ActivityTimer -= dt;
                if (lingerStart) { PickActivity(g, false); continue; }
                if (g.ActivityTimer <= 0 || (g.Activity != SeatActivity.Eat && !ActivityStillValid(g))) PickActivity(g, false);
            }
        }
    }
}
