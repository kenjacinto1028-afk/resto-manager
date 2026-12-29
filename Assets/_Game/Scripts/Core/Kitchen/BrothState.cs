using System;

namespace Cafe.Core
{
    /// <summary>
    /// Step 4.7: what is in the stock pot (spec docs/specs/4.7-japanese.md §4). Ready broth is ordinary stock ("broth"); this is
    /// only the pot that is still simmering, and whether a new one starts by itself.
    /// </summary>
    public sealed class BrothState
    {
        /// <summary>Bowls in the pot; 0 = the pot is empty.</summary>
        public int Bowls;
        /// <summary>Open game minutes still to simmer.</summary>
        public double MinutesLeft;
        /// <summary>The bones' average quality.</summary>
        public double Quality;
        /// <summary>What the bones in the pot cost, all together.</summary>
        public double Cost;
        /// <summary>"Keep the broth going".</summary>
        public bool Auto = true;

        public bool IsDefault { get { return Bowls == 0 && Auto; } }

        internal void Empty() { Bowls = 0; MinutesLeft = 0; Quality = 0; Cost = 0; }

        internal void Save(SaveState s)
        {
            s.Broth = IsDefault ? null : new BrothSave { Bowls = Bowls, Minutes = MinutesLeft, Quality = Quality, Cost = Cost, Auto = Auto };
        }

        internal void Load(BrothSave s)
        {
            Empty();
            Auto = true;
            if (s == null) return;
            Auto = s.Auto;
            Bowls = Math.Max(0, Math.Min(Balance.Broth.BowlsPerPot, s.Bowls));
            if (Bowls == 0) return;
            MinutesLeft = Clamp(s.Minutes, 0, Balance.Broth.SimmerMinutes);
            Quality = Clamp(s.Quality, 1, 5);
            Cost = Clamp(s.Cost, 0, double.MaxValue);
        }

        /// <summary>NaN and infinity count as 0, then the value is kept inside the range.</summary>
        private static double Clamp(double v, double min, double max)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) v = 0;
            return Math.Max(min, Math.Min(max, v));
        }
    }
}
