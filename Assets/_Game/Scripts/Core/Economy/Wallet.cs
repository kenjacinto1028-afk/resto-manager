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

        public bool CanAfford(double amount) { return Cash >= amount - 1e-9; }
        public void Add(double amount) { Cash += amount; }
        public void Spend(double amount) { Cash -= amount; }

        /// <summary>Dollars with a minus sign when negative, e.g. "$12.50" or "-$3.00".</summary>
        public static string Money(double v)
        {
            double r = Math.Round(v, 2, MidpointRounding.AwayFromZero);
            string s = Math.Abs(r).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
            return (r < 0 ? "-$" : "$") + s;
        }
    }
}
