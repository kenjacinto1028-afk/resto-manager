using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>One combo at the stand (step 2.2): a main, fries yes/no, a drink yes/no, a price and a switch.</summary>
    public sealed class Combo
    {
        /// <summary>Catalog.HotDog or Catalog.Burger.</summary>
        public string Main = Catalog.HotDog;
        public bool Fries;
        public bool Drink;
        public double Price;
        public bool On = true;

        public int Parts { get { return 1 + (Fries ? 1 : 0) + (Drink ? 1 : 0); } }

        /// <summary>"Dog + fries + drink".</summary>
        public string Name
        {
            get
            {
                string s = Main == Catalog.Burger ? "Burger" : "Dog";
                if (Fries) s += " + fries";
                if (Drink) s += " + drink";
                return s;
            }
        }
    }

    /// <summary>
    /// The stamp card and the combos (step 2.2, spec docs/specs/2.2-loyalty-combos.md). Saved in the optional "deals" block.
    /// The rules that need the menu live in Simulation.Deals.cs.
    /// </summary>
    public sealed class DealsState
    {
        public bool StampOn;
        /// <summary>Regular id to stamps on their card (0-9).</summary>
        public readonly Dictionary<string, int> Stamps = new Dictionary<string, int>();
        public int FreeMealsTotal;
        public readonly List<Combo> Combos = new List<Combo>();

        public int StampsOf(string regularId)
        {
            int n;
            return Stamps.TryGetValue(regularId, out n) ? n : 0;
        }

        public bool IsDefault
        {
            get
            {
                if (StampOn || FreeMealsTotal > 0 || Combos.Count > 0) return false;
                foreach (KeyValuePair<string, int> kv in Stamps) if (kv.Value > 0) return false;
                return true;
            }
        }

        internal void Save(SaveState s)
        {
            if (IsDefault) { s.Deals = null; return; }
            DealsSave d = new DealsSave { StampOn = StampOn, FreeMealsTotal = FreeMealsTotal };
            foreach (KeyValuePair<string, int> kv in Stamps) if (kv.Value > 0) d.Stamps[kv.Key] = kv.Value;
            for (int i = 0; i < Combos.Count; i++)
            {
                Combo c = Combos[i];
                d.Combos.Add(new ComboSave { Main = c.Main, Fries = c.Fries, Drink = c.Drink, Price = c.Price, On = c.On });
            }
            s.Deals = d;
        }

        /// <summary>Restore from a save. Needs the prices and owned upgrades already loaded (fixes silly values).</summary>
        internal void Load(SaveState s, GameState g)
        {
            StampOn = false; FreeMealsTotal = 0; Stamps.Clear(); Combos.Clear();
            DealsSave d = s.Deals;
            if (d == null) return;
            StampOn = d.StampOn;
            FreeMealsTotal = Math.Max(0, d.FreeMealsTotal);
            if (d.Stamps != null)
            {
                foreach (KeyValuePair<string, int> kv in d.Stamps)
                {
                    if (RegularCatalog.ById(kv.Key) == null) continue;   // unknown regular: dropped
                    int n = Math.Max(0, Math.Min(Balance.Deals.StampsNeeded - 1, kv.Value));
                    if (n > 0) Stamps[kv.Key] = n;
                }
            }
            if (d.Combos == null) return;
            for (int i = 0; i < d.Combos.Count && Combos.Count < Balance.Deals.MaxCombosStand; i++)
            {
                ComboSave cs = d.Combos[i];
                if (cs == null || (cs.Main != Catalog.HotDog && cs.Main != Catalog.Burger)) continue;   // unknown main: dropped
                Combo c = new Combo { Main = cs.Main, Fries = cs.Fries, Drink = cs.Drink, On = cs.On };
                if (c.Parts < 2) continue;                                                              // a combo needs two parts
                bool noBurger = c.Main == Catalog.Burger && !g.Owned.Contains(Catalog.UpBurger);
                bool noFryer = c.Fries && !g.Owned.Contains(Catalog.UpFryer);
                if (noBurger || noFryer) c.On = false;                                                   // switched off, not deleted
                double total = UsualTotal(g.Prices, c);
                c.Price = ClampPrice(total, double.IsNaN(cs.Price) ? total * Balance.Deals.DefaultPriceFactor : cs.Price);
                Combos.Add(c);
            }
        }

        // ---------- numbers shared with the simulation ----------

        /// <summary>The usual total: the current menu prices of the parts (the drink at the soda price).</summary>
        public static double UsualTotal(Pricing pr, Combo c)
        {
            double t = pr.Get(c.Main);
            if (c.Fries) t += pr.Get(Catalog.Fries);
            if (c.Drink) t += pr.Get(Catalog.Soda);
            return t;
        }

        public static double MinPrice(double total) { return Math.Ceiling(total * Balance.Deals.PriceMinFactor / Balance.Menu.PriceStep - 1e-9) * Balance.Menu.PriceStep; }
        public static double MaxPrice(double total) { return Math.Floor(total * Balance.Deals.PriceMaxFactor / Balance.Menu.PriceStep + 1e-9) * Balance.Menu.PriceStep; }

        /// <summary>A price on the $0.25 grid inside 50%-110% of the usual total.</summary>
        public static double ClampPrice(double total, double price)
        {
            double stepped = Math.Floor(price / Balance.Menu.PriceStep + 0.5) * Balance.Menu.PriceStep;
            return Math.Max(MinPrice(total), Math.Min(MaxPrice(total), stepped));
        }

        /// <summary>Saving as a share of the usual total (negative when dearer).</summary>
        public static double Saving(double total, double price) { return total <= 0 ? 0.0 : 1.0 - price / total; }

        /// <summary>The chance a matching guest takes the combo: clamp(0.35 + 2.0 x saving, 0.10, 0.90).</summary>
        public static double TakeChance(double saving)
        {
            return Math.Max(Balance.Deals.TakeMin, Math.Min(Balance.Deals.TakeMax, Balance.Deals.TakeBase + Balance.Deals.TakePerSaving * saving));
        }
    }
}
