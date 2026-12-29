using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>The words shown next to the price in the top bar.</summary>
    public enum PriceLabel { Budget, Standard, Premium }

    /// <summary>
    /// The prices you charge. Each price is kept inside its limits and moves in $0.25 steps
    /// (RULES §3). The default price of an item is also its "fair" price, which all the demand and
    /// rating formulas compare against.
    /// </summary>
    public sealed class Pricing
    {
        private readonly Dictionary<string, double> _prices = new Dictionary<string, double>();

        public Pricing()
        {
            for (int i = 0; i < Catalog.BuiltInItems.Length; i++) _prices[Catalog.BuiltInItems[i].Id] = Catalog.BuiltInItems[i].DefaultPrice;   // step 6.14: never another game's own dishes
        }

        /// <summary>Step 7.3: nothing costs more than this (0 = no limit).</summary>
        internal double Cap;
        private double Capped(double p) { return Cap > 0 ? Math.Min(Cap, p) : p; }

        public double Get(string itemId)
        {
            double p;
            if (_prices.TryGetValue(itemId, out p)) return Capped(p);
            return Capped(Fair(itemId));
        }

        /// <summary>The "fair" price (= default price) of an item.</summary>
        public static double Fair(string itemId)
        {
            MenuItemDef d = Catalog.Item(itemId);
            return d == null ? 1.0 : d.DefaultPrice;
        }

        /// <summary>Keep a price inside the item's limits and on the $0.25 grid.</summary>
        public static double Clamp(string itemId, double value)
        {
            MenuItemDef d = Catalog.Item(itemId);
            if (d == null) return value;
            double stepped = Math.Floor(value / Balance.Menu.PriceStep + 0.5) * Balance.Menu.PriceStep;
            return Math.Max(d.MinPrice, Math.Min(d.MaxPrice, stepped));
        }

        public void Set(string itemId, double value) { _prices[itemId] = Capped(Clamp(itemId, value)); }

        /// <summary>Move a price up or down by a number of $0.25 steps.</summary>
        public void Step(string itemId, int steps) { Set(itemId, Get(itemId) + steps * Balance.Menu.PriceStep); }

        internal void Remove(string itemId) { _prices.Remove(itemId); }

        /// <summary>RULES §3 price label. Pass whether the fryer is owned (it changes the weights).</summary>
        public PriceLabel Label(bool hasFryer)
        {
            double ratio = LabelRatio(hasFryer);
            if (ratio < Balance.Menu.LabelBudgetBelow) return PriceLabel.Budget;
            if (ratio <= Balance.Menu.LabelPremiumAbove) return PriceLabel.Standard;
            return PriceLabel.Premium;
        }

        public double LabelRatio(bool hasFryer)
        {
            double dog = Get(Catalog.HotDog) / Fair(Catalog.HotDog);
            double soda = Get(Catalog.Soda) / Fair(Catalog.Soda);
            if (hasFryer)
            {
                double fries = Get(Catalog.Fries) / Fair(Catalog.Fries);
                return dog * Balance.Menu.LabelDogWeightFryer + fries * Balance.Menu.LabelFriesWeightFryer + soda * Balance.Menu.LabelSodaWeightFryer;
            }
            return dog * Balance.Menu.LabelDogWeight + soda * Balance.Menu.LabelSodaWeight;
        }

        public void Save(SaveState s)
        {
            s.Prices.Clear();
            foreach (KeyValuePair<string, double> kv in _prices) s.Prices[kv.Key] = kv.Value;
        }

        public void Load(SaveState s)
        {
            foreach (KeyValuePair<string, double> kv in s.Prices)
                if (!OwnDishState.IsOwnId(kv.Key) || Catalog.Item(kv.Key) != null) _prices[kv.Key] = Clamp(kv.Key, kv.Value);   // step 6.14: only dishes that exist
        }
    }
}
