using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>One delivery of one item (step 2.4): portions, quality and cost per portion, and how many nights it still keeps.</summary>
    public sealed class Batch
    {
        public int Qty;
        public double Quality;
        public double Cost;      // per portion
        public int Nights;       // nights left; 1 = "use today", the batch is thrown out when it reaches 0
    }

    /// <summary>What was thrown out: how many portions of an item and what they cost.</summary>
    public sealed class SpoilLine
    {
        public string ItemId;
        public int Qty;
        public double Cost;      // all of it together
    }

    /// <summary>
    /// The stock of one item: a list of batches, the oldest first. <see cref="Qty"/>, <see cref="AvgQuality"/> and
    /// <see cref="AvgCost"/> are totals and averages over the batches, so code that only wants "how much and how good" keeps working.
    /// </summary>
    public sealed class StockEntry
    {
        public readonly List<Batch> Batches = new List<Batch>();
        // what the shelf looked like when it was last full: shown for an empty item (menu cost column), as before step 2.4
        internal double LastQuality = 3.0;
        internal double LastCost = 0.0;
        internal bool Had;   // it has been on this shelf, a free sample too (which leaves no cost behind)

        public int Qty
        {
            get { int n = 0; for (int i = 0; i < Batches.Count; i++) n += Batches[i].Qty; return n; }
            set
            {
                int want = Math.Max(0, value);
                int have = Qty;
                if (want == have) return;
                if (want > have)   // more than there is: the oldest batch grows (a test helper, the game never does this)
                {
                    if (Batches.Count == 0) Batches.Add(new Batch { Qty = want, Quality = LastQuality, Cost = LastCost, Nights = 1 });
                    else Batches[0].Qty += want - have;
                    return;
                }
                RememberLast();
                int drop = have - want;   // fewer: the newest go first, so the oldest keep their place
                for (int i = Batches.Count - 1; i >= 0 && drop > 0; i--)
                {
                    int d = Math.Min(drop, Batches[i].Qty);
                    Batches[i].Qty -= d; drop -= d;
                    if (Batches[i].Qty <= 0) Batches.RemoveAt(i);
                }
            }
        }

        public double AvgQuality
        {
            get
            {
                double n = 0, s = 0;
                for (int i = 0; i < Batches.Count; i++) { n += Batches[i].Qty; s += Batches[i].Quality * Batches[i].Qty; }
                return n > 0 ? s / n : LastQuality;
            }
            set { for (int i = 0; i < Batches.Count; i++) Batches[i].Quality = value; LastQuality = value; }
        }

        public double AvgCost
        {
            get
            {
                double n = 0, s = 0;
                for (int i = 0; i < Batches.Count; i++) { n += Batches[i].Qty; s += Batches[i].Cost * Batches[i].Qty; }
                return n > 0 ? s / n : LastCost;
            }
            set { for (int i = 0; i < Batches.Count; i++) Batches[i].Cost = value; LastCost = value; }
        }

        /// <summary>Portions with this many nights left.</summary>
        public int QtyWithNights(int nights)
        {
            int n = 0;
            for (int i = 0; i < Batches.Count; i++) if (Batches[i].Nights == nights) n += Batches[i].Qty;
            return n;
        }

        internal void RememberLast()
        {
            if (Batches.Count == 0) return;
            LastQuality = AvgQuality;
            LastCost = AvgCost;
        }
    }

    /// <summary>
    /// What is on the shelves. Each item is a list of batches (step 2.4): food is always taken from the oldest batch first, and
    /// every midnight each batch loses a night; a batch that reaches 0 is thrown out. <see cref="Qty"/> and the averages still
    /// give the totals the rest of the game reads.
    /// </summary>
    public sealed class Inventory
    {
        private readonly Dictionary<string, StockEntry> _items = new Dictionary<string, StockEntry>();

        public Inventory()
        {
            for (int i = 0; i < Catalog.BuiltInItems.Length; i++) if (Catalog.BuiltInItems[i].Uses == null) _items[Catalog.BuiltInItems[i].Id] = new StockEntry();   // step 3.7: dishes have no stock of their own
            for (int i = 0; i < Catalog.Ingredients.Length; i++) _items[Catalog.Ingredients[i].Id] = new StockEntry();
            for (int i = 0; i < Catalog.Extras.Length; i++) _items[Catalog.Extras[i].Id] = new StockEntry();   // buns, cheese (step 1.1)
        }

        public StockEntry Get(string itemId)
        {
            StockEntry e;
            if (!_items.TryGetValue(itemId, out e)) { e = new StockEntry(); _items[itemId] = e; }
            return e;
        }

        internal void Remove(string itemId) { _items.Remove(itemId); }

        public int Qty(string itemId) { return Get(itemId).Qty; }
        public double AvgQuality(string itemId) { return Get(itemId).AvgQuality; }
        public double AvgCost(string itemId) { return Get(itemId).AvgCost; }

        /// <summary>The batches of one item, oldest first.</summary>
        public List<Batch> Batches(string itemId) { return Get(itemId).Batches; }

        /// <summary>Quality of the next portion to be taken (the oldest batch), or the average when there is none.</summary>
        public double NextQuality(string itemId) { StockEntry e = Get(itemId); return e.Batches.Count > 0 ? e.Batches[0].Quality : e.AvgQuality; }

        /// <summary>Cost of the next portion to be taken (the oldest batch), or the last average when there is none.</summary>
        public double NextCost(string itemId) { StockEntry e = Get(itemId); return e.Batches.Count > 0 ? e.Batches[0].Cost : e.AvgCost; }

        /// <summary>The most nights a batch can have: the walk-in's, one more for cooler food (step 5B.1; "Nothing wasted", or a batch bought before a skill reset).</summary>
        private static int MaxNights(SpoilGroup g) { return g.WalkInNights + (g.Cooler ? Balance.Owner.ExtraNights : 0); }

        /// <summary>Put a new batch on the shelf.</summary>
        /// <param name="totalCost">What all of these portions cost together (the pack price x packs).</param>
        /// <param name="nights">Nights it keeps; 0 or less means the full shelf life of its group (at most the walk-in nights, step 3.6).</param>
        public void Receive(string itemId, int portions, double quality, double totalCost, int nights = 0)
        {
            if (portions <= 0) return;
            StockEntry e = Get(itemId);
            e.Had = true;
            SpoilGroup group = Catalog.GroupOf(itemId);
            int n = nights <= 0 ? group.Nights : Math.Min(nights, MaxNights(group));
            double per = totalCost / portions;
            // the same delivery twice in one morning is one batch (same quality, cost and nights)
            for (int i = 0; i < e.Batches.Count; i++)
            {
                Batch b = e.Batches[i];
                if (b.Nights == n && Math.Abs(b.Quality - quality) < 1e-9 && Math.Abs(b.Cost - per) < 1e-9) { b.Qty += portions; e.LastQuality = quality; e.LastCost = per; return; }
            }
            e.Batches.Add(new Batch { Qty = portions, Quality = quality, Cost = per, Nights = n });
            e.LastQuality = quality;
            e.LastCost = per;
        }

        /// <summary>Take one portion from the oldest batch. Returns its quality.</summary>
        public double TakeOne(string itemId) { double cost; return TakeOne(itemId, out cost); }

        /// <summary>Take one portion from the oldest batch. Returns its quality, and its cost per portion in <paramref name="cost"/>.</summary>
        public double TakeOne(string itemId, out double cost)
        {
            StockEntry e = Get(itemId);
            if (e.Batches.Count == 0) { cost = e.LastCost; return e.LastQuality; }
            Batch b = e.Batches[0];
            double q = b.Quality;
            cost = b.Cost;
            b.Qty--;
            if (b.Qty <= 0)
            {
                e.LastQuality = q; e.LastCost = cost;
                e.Batches.RemoveAt(0);
            }
            return q;
        }

        /// <summary>Take one portion from the oldest batch and return what it cost (the quality is not needed).</summary>
        public double TakeOneCost(string itemId) { double cost; TakeOne(itemId, out cost); return cost; }

        /// <summary>Move portions to another inventory batch by batch, oldest first, keeping quality, cost and nights.</summary>
        public int MoveTo(Inventory other, string itemId, int portions)
        {
            StockEntry e = Get(itemId);
            int moved = 0;
            while (moved < portions && e.Batches.Count > 0)
            {
                Batch b = e.Batches[0];
                int n = Math.Min(b.Qty, portions - moved);
                other.PutBack(itemId, new Batch { Qty = n, Quality = b.Quality, Cost = b.Cost, Nights = b.Nights });
                e.LastQuality = b.Quality; e.LastCost = b.Cost;
                b.Qty -= n;
                if (b.Qty <= 0) e.Batches.RemoveAt(0);
                moved += n;
            }
            return moved;
        }

        /// <summary>Put a batch on the shelf in its place by age (fewest nights first), merged with an equal one.</summary>
        public void PutBack(string itemId, Batch batch)
        {
            if (batch.Qty <= 0) return;
            StockEntry e = Get(itemId);
            for (int i = 0; i < e.Batches.Count; i++)
            {
                Batch b = e.Batches[i];
                if (b.Nights == batch.Nights && Math.Abs(b.Quality - batch.Quality) < 1e-9 && Math.Abs(b.Cost - batch.Cost) < 1e-9) { b.Qty += batch.Qty; return; }
            }
            int at = 0;
            while (at < e.Batches.Count && e.Batches[at].Nights <= batch.Nights) at++;
            e.Batches.Insert(at, batch);
        }

        // ---------- cooler and spoilage ----------

        /// <summary>Portions in the cooler (groups A-F) now.</summary>
        public int CoolerUsed() { return CoolerUsed(1); }

        /// <summary>Portions in the cooler that are still there after <c>minNights - 1</c> midnights: with 2, what survives tonight.</summary>
        public int CoolerUsed(int minNights)
        {
            int n = 0;
            foreach (KeyValuePair<string, StockEntry> kv in _items)
            {
                if (!Catalog.GroupOf(kv.Key).Cooler) continue;
                List<Batch> l = kv.Value.Batches;
                for (int i = 0; i < l.Count; i++) if (l[i].Nights >= minNights) n += l[i].Qty;
            }
            return n;
        }

        /// <summary>What would be thrown out at the coming midnight (batches with 1 night left), by item name order.</summary>
        public List<SpoilLine> SpoilTonight()
        {
            List<SpoilLine> res = new List<SpoilLine>();
            foreach (string id in SortedIds())
            {
                SpoilLine line = null;
                List<Batch> l = _items[id].Batches;
                for (int i = 0; i < l.Count; i++)
                {
                    if (l[i].Nights > 1) continue;
                    if (line == null) { line = new SpoilLine { ItemId = id }; res.Add(line); }
                    line.Qty += l[i].Qty; line.Cost += l[i].Qty * l[i].Cost;
                }
            }
            return res;
        }

        /// <summary>Midnight: every batch loses a night and the ones that reach 0 are thrown out. Returns what was thrown out.</summary>
        public List<SpoilLine> Age()
        {
            List<SpoilLine> res = SpoilTonight();
            foreach (string id in SortedIds())
            {
                StockEntry e = _items[id];
                e.RememberLast();
                for (int i = e.Batches.Count - 1; i >= 0; i--)
                {
                    e.Batches[i].Nights--;
                    if (e.Batches[i].Nights <= 0) e.Batches.RemoveAt(i);
                }
            }
            return res;
        }

        internal List<string> SortedIds()
        {
            List<string> ids = new List<string>(_items.Keys);
            ids.Sort(StringComparer.Ordinal);
            return ids;
        }

        // ---------- saving ----------

        public void Save(SaveState s)
        {
            s.Stock.Clear();
            foreach (KeyValuePair<string, StockEntry> kv in _items)
            {
                StockSave ss = new StockSave { Qty = kv.Value.Qty, AvgQuality = kv.Value.AvgQuality, AvgCost = kv.Value.AvgCost, Batches = new List<BatchSave>() };
                ss.Had = kv.Value.Had && ss.Qty == 0 && ss.AvgCost <= 0;   // else the numbers say so
                for (int i = 0; i < kv.Value.Batches.Count; i++)
                {
                    Batch b = kv.Value.Batches[i];
                    ss.Batches.Add(new BatchSave { Qty = b.Qty, Quality = b.Quality, Cost = b.Cost, Nights = b.Nights });
                }
                s.Stock[kv.Key] = ss;
            }
        }

        public void Load(SaveState s)
        {
            bool skills = s.Owner != null;   // step 5B.1: only a game that has used owner skills can hold a batch a night older
            foreach (KeyValuePair<string, StockSave> kv in s.Stock)
            {
                StockEntry e = Get(kv.Key);
                StockSave ss = kv.Value;
                if (ss == null) continue;
                int full = Catalog.GroupOf(kv.Key).Nights;
                e.Batches.Clear();
                e.LastQuality = ss.AvgQuality;
                e.LastCost = ss.AvgCost;
                e.Had = ss.Had || ss.Qty > 0 || ss.AvgCost > 0;
                if (ss.Batches == null)
                {
                    // an old save: the whole pile is one batch with the full nights
                    if (ss.Qty > 0) e.Batches.Add(new Batch { Qty = ss.Qty, Quality = ss.AvgQuality, Cost = ss.AvgCost, Nights = full });
                    continue;
                }
                for (int i = 0; i < ss.Batches.Count; i++)
                {
                    BatchSave b = ss.Batches[i];
                    if (b == null || b.Qty <= 0) continue;
                    double q = double.IsNaN(b.Quality) ? 3.0 : Math.Max(1.0, Math.Min(5.0, b.Quality));
                    double c = double.IsNaN(b.Cost) ? 0.0 : Math.Max(0.0, b.Cost);
                    e.Batches.Add(new Batch { Qty = b.Qty, Quality = q, Cost = c, Nights = Math.Max(1, Math.Min(skills ? MaxNights(Catalog.GroupOf(kv.Key)) : Catalog.GroupOf(kv.Key).WalkInNights, b.Nights)) });
                }
            }
        }

        public static Inventory NewGame()
        {
            Inventory inv = new Inventory();
            inv.Receive(Catalog.HotDog, Balance.Start.HotDogs, Balance.Start.HotDogQuality, Balance.Start.HotDogs * Balance.Start.HotDogCost);
            inv.Receive(Catalog.Soda, Balance.Start.Sodas, Balance.Start.SodaQuality, Balance.Start.Sodas * Balance.Start.SodaCost);
            return inv;
        }
    }
}
