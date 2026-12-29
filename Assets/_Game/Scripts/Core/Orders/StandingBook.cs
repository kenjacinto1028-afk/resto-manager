using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>One standing order (step 3.6): a product, packs, a tier and the delivery days.</summary>
    public sealed class StandingLine
    {
        public string Product = "";
        public int Packs = 1;
        public int Tier;
        public int Days = Balance.Standing.AllDays;   // bit 0 Monday ... bit 6 Sunday: the morning the food arrives
    }

    /// <summary>
    /// The standing orders (step 3.6, spec docs/specs/3.6-cooler-standing-orders.md): at most one line per product and a
    /// "pause all" switch. Saved in the optional "standing" block. The rules live in Simulation.Standing.cs.
    /// </summary>
    public sealed class StandingBook
    {
        public bool Paused;
        public readonly List<StandingLine> Lines = new List<StandingLine>();
        /// <summary>The last overnight delivery: standing lines in it and what their packs cost.</summary>
        public int DeliveredLines;
        public double DeliveredCost;

        public StandingLine Find(string productId)
        {
            for (int i = 0; i < Lines.Count; i++) if (Lines[i].Product == productId) return Lines[i];
            return null;
        }

        internal void Save(SaveState s)
        {
            if (!Paused && Lines.Count == 0 && DeliveredLines == 0) { s.Standing = null; return; }
            StandingSave o = new StandingSave { Paused = Paused, DeliveredLines = DeliveredLines, DeliveredCost = DeliveredCost };
            for (int i = 0; i < Lines.Count; i++)
                o.Lines.Add(new StandingLineSave { Product = Lines[i].Product, Packs = Lines[i].Packs, Tier = Lines[i].Tier, Days = Lines[i].Days });
            s.Standing = o;
        }

        /// <summary>Restore from a save. Silly values are fixed: unknown products dropped, the first of duplicates kept, numbers clamped.</summary>
        internal void Load(SaveState s)
        {
            Paused = false; Lines.Clear(); DeliveredLines = 0; DeliveredCost = 0;
            StandingSave o = s.Standing;
            if (o == null) return;
            Paused = o.Paused;
            DeliveredLines = Math.Max(0, o.DeliveredLines);
            DeliveredCost = double.IsNaN(o.DeliveredCost) || double.IsInfinity(o.DeliveredCost) ? 0.0 : Math.Max(0.0, o.DeliveredCost);
            for (int i = 0; o.Lines != null && i < o.Lines.Count; i++)
            {
                StandingLineSave l = o.Lines[i];
                if (l == null || Catalog.Product(l.Product) == null || Find(l.Product) != null) continue;
                Lines.Add(new StandingLine
                {
                    Product = l.Product,
                    Packs = Math.Max(Balance.Standing.MinPacks, Math.Min(Balance.Standing.MaxPacks, l.Packs)),
                    Tier = Math.Max(0, Math.Min(Balance.Loyalty.TierPrice.Length - 1, l.Tier)),
                    Days = l.Days < 1 || l.Days > Balance.Standing.AllDays ? Balance.Standing.AllDays : l.Days
                });
            }
        }
    }
}
