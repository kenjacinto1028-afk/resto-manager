using System;

namespace Cafe.Core
{
    /// <summary>
    /// The only way the brain "talks" to the outside: simple C# events. The Unity side subscribes to
    /// the ones it cares about (to show a toast, play a sound, ...). Core never calls Unity code.
    /// </summary>
    public sealed class GameEvents
    {
        /// <summary>A new passerby appeared on the street.</summary>
        public event Action<Guest> GuestSpawned;
        /// <summary>A guest left the street for good (the capsule can be recycled).</summary>
        public event Action<Guest> GuestRemoved;
        /// <summary>A guest was served and paid. Second argument = the bill.</summary>
        public event Action<Guest, double> Served;
        /// <summary>A guest left a tip. Second argument = the tip.</summary>
        public event Action<Guest, double> Tipped;
        /// <summary>Closing time just passed.</summary>
        public event Action ClosingTime;
        /// <summary>Midnight: the day report is ready.</summary>
        public event Action<DayReport> DayEnded;
        /// <summary>A new morning started (number = day).</summary>
        public event Action<int> DayStarted;
        /// <summary>The bank closed the stand (second night in the red).</summary>
        public event Action GameOver;
        /// <summary>A short message for a toast on screen.</summary>
        public event Action<string> Notice;
        /// <summary>The tutorial's last step was done: $50 paid, open the Goals window (RULES §16).</summary>
        public event Action TutorialFinished;

        internal void RaiseGuestSpawned(Guest g) { if (GuestSpawned != null) GuestSpawned(g); }
        internal void RaiseGuestRemoved(Guest g) { if (GuestRemoved != null) GuestRemoved(g); }
        internal void RaiseServed(Guest g, double bill) { if (Served != null) Served(g, bill); }
        internal void RaiseTipped(Guest g, double tip) { if (Tipped != null) Tipped(g, tip); }
        internal void RaiseClosingTime() { if (ClosingTime != null) ClosingTime(); }
        internal void RaiseDayEnded(DayReport r) { if (DayEnded != null) DayEnded(r); }
        internal void RaiseDayStarted(int day) { if (DayStarted != null) DayStarted(day); }
        internal void RaiseGameOver() { if (GameOver != null) GameOver(); }
        internal void RaiseNotice(string text) { if (Notice != null) Notice(text); }
        internal void RaiseTutorialFinished() { if (TutorialFinished != null) TutorialFinished(); }
    }
}
