using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>What one supplier thinks of you (step 2.3).</summary>
    public sealed class SupplierRel
    {
        public int Points;
        /// <summary>The day number of the last night you ordered from them (0 = never).</summary>
        public int LastOrderDay;
        /// <summary>The morning of the last bad batch (0 = never).</summary>
        public int LastBadDay;
        /// <summary>The level last announced (0-3), to notice level-ups.</summary>
        public int Level;
    }

    /// <summary>A bad delivery line held back until the player answers the morning moment.</summary>
    public sealed class PendingBad
    {
        public string Product = "";
        public int Packs;
        public int Tier;
        public double Paid;
    }

    /// <summary>
    /// Loyalty points per supplier, the tiers of the last order and a bad batch waiting in the morning
    /// (step 2.3, spec docs/specs/2.3-supplier-relationships.md). Saved in the optional "suppliers" block.
    /// The rules that need the game live in Simulation.Loyalty.cs.
    /// </summary>
    public sealed class SupplierBook
    {
        public readonly Dictionary<string, SupplierRel> By = new Dictionary<string, SupplierRel>();
        public readonly Dictionary<string, int> LastTiers = new Dictionary<string, int>();
        public PendingBad Pending;
        /// <summary>Level-ups and free samples from the overnight delivery, shown in this morning's day report (saved with the morning).</summary>
        public readonly List<string> MorningLines = new List<string>();
        /// <summary>The last day you used a bad batch (0 = never). For the inspector in a later step.</summary>
        public int UsedBadBatchDay;

        public SupplierRel Get(string supplierId)
        {
            SupplierRel r;
            if (!By.TryGetValue(supplierId, out r)) { r = new SupplierRel(); By[supplierId] = r; }
            return r;
        }

        public int Points(string supplierId)
        {
            SupplierRel r;
            return By.TryGetValue(supplierId, out r) ? r.Points : 0;
        }

        /// <summary>The level 0-3 that these points reach (before the Chapter 2 gate).</summary>
        public static int LevelForPoints(int points)
        {
            int l = 0;
            for (int i = 1; i < Balance.Loyalty.LevelPoints.Length; i++) if (points >= Balance.Loyalty.LevelPoints[i]) l = i;
            return l;
        }

        public bool IsDefault
        {
            get
            {
                if (Pending != null || UsedBadBatchDay > 0 || LastTiers.Count > 0 || MorningLines.Count > 0) return false;
                foreach (KeyValuePair<string, SupplierRel> kv in By)
                {
                    SupplierRel r = kv.Value;
                    if (r.Points > 0 || r.LastOrderDay > 0 || r.LastBadDay > 0 || r.Level > 0) return false;
                }
                return true;
            }
        }

        internal void Save(SaveState s)
        {
            if (IsDefault) { s.Suppliers = null; return; }
            SuppliersSave o = new SuppliersSave { UsedBadBatchDay = UsedBadBatchDay };
            foreach (KeyValuePair<string, SupplierRel> kv in By)
            {
                SupplierRel r = kv.Value;
                if (r.Points <= 0 && r.LastOrderDay <= 0 && r.LastBadDay <= 0 && r.Level <= 0) continue;
                o.BySupplier[kv.Key] = new SupplierRelSave { Points = r.Points, LastOrderDay = r.LastOrderDay, LastBadDay = r.LastBadDay, Level = r.Level };
            }
            foreach (KeyValuePair<string, int> kv in LastTiers) if (kv.Value > 0) o.LastTiers[kv.Key] = kv.Value;
            if (MorningLines.Count > 0) o.MorningLines = new List<string>(MorningLines);
            if (Pending != null) o.PendingBad = new PendingBadSave { Product = Pending.Product, Packs = Pending.Packs, Tier = Pending.Tier, Paid = Pending.Paid };
            s.Suppliers = o;
        }

        /// <summary>Restore from a save. Silly values are fixed: points 0+, unknown suppliers, products and tiers dropped.</summary>
        internal void Load(SaveState s)
        {
            By.Clear(); LastTiers.Clear(); MorningLines.Clear(); Pending = null; UsedBadBatchDay = 0;
            SuppliersSave o = s.Suppliers;
            if (o == null) return;
            UsedBadBatchDay = Math.Max(0, o.UsedBadBatchDay);
            if (o.BySupplier != null)
            {
                foreach (KeyValuePair<string, SupplierRelSave> kv in o.BySupplier)
                {
                    if (kv.Value == null || Catalog.Supplier(kv.Key) == null) continue;
                    SupplierRel r = Get(kv.Key);
                    r.Points = Math.Max(0, kv.Value.Points);
                    r.LastOrderDay = Math.Max(0, kv.Value.LastOrderDay);
                    r.LastBadDay = Math.Max(0, kv.Value.LastBadDay);
                    r.Level = Math.Max(0, Math.Min(LevelForPoints(r.Points), kv.Value.Level));
                }
            }
            if (o.LastTiers != null)
            {
                foreach (KeyValuePair<string, int> kv in o.LastTiers)
                {
                    if (Catalog.Product(kv.Key) == null || kv.Value < 1 || kv.Value >= Balance.Loyalty.TierPrice.Length) continue;
                    LastTiers[kv.Key] = kv.Value;
                }
            }
            if (o.MorningLines != null)
            {
                foreach (string line in o.MorningLines) if (!string.IsNullOrEmpty(line)) MorningLines.Add(line);
            }
            PendingBadSave pb = o.PendingBad;
            if (pb != null && Catalog.Product(pb.Product) != null && pb.Packs >= 1 && pb.Tier >= 0 && pb.Tier < Balance.Loyalty.TierPrice.Length
                && !double.IsNaN(pb.Paid) && !double.IsInfinity(pb.Paid) && pb.Paid >= 0)
            {
                Pending = new PendingBad { Product = pb.Product, Packs = Math.Min(pb.Packs, Balance.Stock.MaxPacksPerProduct), Tier = pb.Tier, Paid = pb.Paid };
            }
        }
    }
}
