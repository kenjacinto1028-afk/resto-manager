using System;

namespace Cafe.Core
{
    /// <summary>
    /// The cash in the till. Money is a plain double in dollars (rounded to cents only when shown).
    /// It may go below zero: that is what the bank/bankruptcy rules (RULES §21) are about.
    /// </summary>
    public sealed class Wallet
    {
        public double Cash;

        /// <summary>Step 7.2 "unlimited money": spending always works and <see cref="Cash"/> stays put.</summary>
        public bool Unlimited { get; private set; }
        /// <summary>With unlimited money, what came in and went out since the day's books were opened.</summary>
        private double _flow;
        /// <summary>The cash the day's books see: profit is worked out from this.</summary>
        public double Book { get { return Cash + _flow; } }

        public void SetUnlimited(bool on)
        {
            Unlimited = on;
            _flow = 0;
            if (on) Cash = Balance.Modes.UnlimitedCash;
        }

        /// <summary>A new day's books.</summary>
        internal void OpenBooks() { _flow = 0; }

        public bool CanAfford(double amount) { return Unlimited || Cash >= amount - 1e-9; }
        public void Add(double amount) { if (Unlimited) _flow += amount; else Cash += amount; }
        public void Spend(double amount) { if (Unlimited) _flow -= amount; else Cash -= amount; }

        /// <summary>Dollars with a minus sign when negative, e.g. "$12.50" or "-$3.00".</summary>
        public static string Money(double v)
        {
            double r = Math.Round(v, 2, MidpointRounding.AwayFromZero);
            string s = Math.Abs(r).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
            return (r < 0 ? "-$" : "$") + s;
        }
    }
}
