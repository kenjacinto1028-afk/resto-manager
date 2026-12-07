using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>How many portions of one item are on hand, and their average quality and cost per portion.</summary>
    public sealed class StockEntry
    {
        public int Qty;
        public double AvgQuality = 3.0;
        public double AvgCost = 0.0;
    }

    /// <summary>
    /// What is on the shelves. For each menu item it keeps a quantity plus a RUNNING AVERAGE of quality
    /// and cost per portion, so mixing a cheap wholesale pack with a pricey butcher's pack gives an
    /// in-between quality and cost (RULES §4). Stock does not spoil overnight.
    /// </summary>
    public sealed class Inventory
    {
        private readonly Dictionary<string, StockEntry> _items = new Dictionary<string, StockEntry>();

        public Inventory()
        {
            for (int i = 0; i < Catalog.Items.Length; i++) _items[Catalog.Items[i].Id] = new StockEntry();
            for (int i = 0; i < Catalog.Extras.Length; i++) _items[Catalog.Extras[i].Id] = new StockEntry();   // buns, cheese (step 1.1)
        }

        public StockEntry Get(string itemId)
        {
            StockEntry e;
            if (!_items.TryGetValue(itemId, out e)) { e = new StockEntry(); _items[itemId] = e; }
            return e;
        }

        public int Qty(string itemId) { return Get(itemId).Qty; }
        public double AvgQuality(string itemId) { return Get(itemId).AvgQuality; }
        public double AvgCost(string itemId) { return Get(itemId).AvgCost; }

        /// <summary>Put new portions on the shelf and update the running averages.</summary>
        /// <param name="totalCost">What all of these portions cost together (the pack price x packs).</param>
        public void Receive(string itemId, int portions, double quality, double totalCost)
        {
            if (portions <= 0) return;
            StockEntry e = Get(itemId);
            double oldQ = e.Qty;
            double total = oldQ + portions;
            e.AvgQuality = (e.AvgQuality * oldQ + quality * portions) / total;
            e.AvgCost = (e.AvgCost * oldQ + totalCost) / total;
            e.Qty += portions;
        }

        /// <summary>Take one portion off the shelf. Returns the quality of the portion (the average).</summary>
        public double TakeOne(string itemId)
        {
            StockEntry e = Get(itemId);
            if (e.Qty > 0) e.Qty--;
            return e.AvgQuality;
        }

        public void Save(SaveState s)
        {
            s.Stock.Clear();
            foreach (KeyValuePair<string, StockEntry> kv in _items)
            {
                s.Stock[kv.Key] = new StockSave { Qty = kv.Value.Qty, AvgQuality = kv.Value.AvgQuality, AvgCost = kv.Value.AvgCost };
            }
        }

        public void Load(SaveState s)
        {
            foreach (KeyValuePair<string, StockSave> kv in s.Stock)
            {
                StockEntry e = Get(kv.Key);
                e.Qty = kv.Value.Qty;
                e.AvgQuality = kv.Value.AvgQuality;
                e.AvgCost = kv.Value.AvgCost;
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
