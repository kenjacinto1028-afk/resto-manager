using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// Stamp card and combos (step 2.2, spec docs/specs/2.2-loyalty-combos.md). Both open with Chapter 2. The stamp card gives
    /// every 10th meal free; combos bundle a main with fries and/or a drink at a lower price. The dice only roll while the
    /// card is on or an active combo matches, so a stand with neither plays exactly as before.
    /// </summary>
    public sealed partial class Simulation
    {
        public DealsState Deals { get { return State.Deals; } }

        public bool DealsUnlocked { get { return State.UnlockChapters >= Balance.Deals.UnlockChapter; } }
        public string DealsLockedText { get { return "Unlocks with Chapter " + Balance.Deals.UnlockChapter; } }

        /// <summary>The card is on and unlocked: it counts stamps and the multipliers apply.</summary>
        public bool StampActive { get { return State.Deals.StampOn && DealsUnlocked; } }

        /// <summary>Why the deals cannot be changed right now (null = they can).</summary>
        public string DealsBlockReason()
        {
            if (Phase == DayPhase.GameOver) return "The bank has closed the stand.";
            if (!DealsUnlocked) return DealsLockedText;
            return null;
        }

        public bool SetStampCard(bool on)
        {
            if (DealsBlockReason() != null) return false;
            State.Deals.StampOn = on;
            return true;
        }

        /// <summary>Stamps on a regular's card (0-9).</summary>
        public int StampsOf(string regularId) { return State.Deals.StampsOf(regularId); }

        // ---------- combos ----------

        /// <summary>Why this set of parts cannot be a combo (null = it can).</summary>
        public string ComboPartsReason(string main, bool fries, bool drink)
        {
            if (main != Catalog.HotDog && main != Catalog.Burger) return "Pick a hot dog or a burger.";
            if (main == Catalog.Burger && !HasBurger) return "You need the burger recipe first.";
            if (fries && !HasFryer) return "You need the fryer first.";
            if (!fries && !drink) return "A combo needs at least two parts.";
            return null;
        }

        public string AddComboBlockReason(string main, bool fries, bool drink)
        {
            string r = DealsBlockReason();
            if (r != null) return r;
            if (State.Deals.Combos.Count >= Balance.Deals.MaxCombosStand) return "Only " + Balance.Deals.MaxCombosStand + " combos at the stand.";
            return ComboPartsReason(main, fries, drink);
        }

        public bool AddCombo(string main, bool fries, bool drink)
        {
            if (AddComboBlockReason(main, fries, drink) != null) return false;
            Combo c = new Combo { Main = main, Fries = fries, Drink = drink, On = true };
            c.Price = DealsState.ClampPrice(ComboTotal(c), ComboTotal(c) * Balance.Deals.DefaultPriceFactor);
            State.Deals.Combos.Add(c);
            return true;
        }

        public bool SetComboParts(int index, string main, bool fries, bool drink)
        {
            if (DealsBlockReason() != null || index < 0 || index >= State.Deals.Combos.Count) return false;
            if (ComboPartsReason(main, fries, drink) != null) return false;
            Combo c = State.Deals.Combos[index];
            c.Main = main; c.Fries = fries; c.Drink = drink;
            c.Price = DealsState.ClampPrice(ComboTotal(c), c.Price);
            return true;
        }

        public bool SetComboPrice(int index, double price)
        {
            if (DealsBlockReason() != null || index < 0 || index >= State.Deals.Combos.Count) return false;
            Combo c = State.Deals.Combos[index];
            c.Price = DealsState.ClampPrice(ComboTotal(c), price);
            return true;
        }

        public bool StepComboPrice(int index, int steps)
        {
            if (index < 0 || index >= State.Deals.Combos.Count) return false;
            return SetComboPrice(index, State.Deals.Combos[index].Price + steps * Balance.Menu.PriceStep);
        }

        public bool SetComboOn(int index, bool on)
        {
            if (DealsBlockReason() != null || index < 0 || index >= State.Deals.Combos.Count) return false;
            State.Deals.Combos[index].On = on;
            return true;
        }

        public bool RemoveCombo(int index)
        {
            if (DealsBlockReason() != null || index < 0 || index >= State.Deals.Combos.Count) return false;
            State.Deals.Combos.RemoveAt(index);
            return true;
        }

        public double ComboTotal(Combo c) { return DealsState.UsualTotal(State.Prices, c); }
        public double ComboMinPrice(Combo c) { return DealsState.MinPrice(ComboTotal(c)); }
        public double ComboMaxPrice(Combo c) { return DealsState.MaxPrice(ComboTotal(c)); }

        /// <summary>The price a guest pays now (the saved price kept inside today's limits, which move with the menu prices).</summary>
        public double ComboPriceNow(Combo c) { double p = DealsState.ClampPrice(ComboTotal(c), c.Price); return Rules.MaxPrice > 0 ? Math.Min(Rules.MaxPrice, p) : p; }

        public double ComboSaving(Combo c) { return DealsState.Saving(ComboTotal(c), ComboPriceNow(c)); }

        /// <summary>The chance a matching guest takes this combo.</summary>
        public double ComboTakeChance(Combo c) { return DealsState.TakeChance(ComboSaving(c)); }

        /// <summary>On, unlocked and the stand owns what it needs.</summary>
        public bool ComboActive(Combo c)
        {
            if (!c.On || !DealsUnlocked) return false;
            if (c.Fries && !HasFryer) return false;
            if (c.Main == Catalog.Burger && !HasBurger) return false;
            if (SwitchedOff(c.Main) || (c.Fries && SwitchedOff(Catalog.Fries))) return false;
            if (c.Fries && PowerOff(Catalog.Fries)) return false;   // step 4.5   // step 4.2: part of it is off the menu
            return true;
        }

        /// <summary>At least one combo is on and can be offered (the "COMBO" chalkboard shows at the stand).</summary>
        public bool AnyComboActive
        {
            get
            {
                for (int i = 0; i < State.Deals.Combos.Count; i++) if (ComboActive(State.Deals.Combos[i])) return true;
                return false;
            }
        }

        /// <summary>Some drink can be poured right now.</summary>
        internal bool AnyDrinkInStock()
        {
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef d = Catalog.Items[i];
                if (d.IsDrink && !d.Alcohol && d.Id != Catalog.CraftSoda && Sellable(d.Id) && State.Stock.Qty(d.Id) > 0) return true;   // step 4.8: never alcohol in a combo
            }
            return false;
        }

        /// <summary>Active combos for this main whose parts can be served now, the bigger saving first. Empty means: no dice are rolled.</summary>
        internal List<Combo> MatchingCombos(string main)
        {
            List<Combo> l = new List<Combo>();
            for (int i = 0; i < State.Deals.Combos.Count; i++)
            {
                Combo c = State.Deals.Combos[i];
                if (c.Main != main || !ComboActive(c)) continue;
                if (c.Fries && Avail(Catalog.Fries) <= 0) continue;
                if (c.Drink && !AnyDrinkInStock()) continue;
                l.Add(c);
            }
            if (l.Count == 2 && ComboSaving(l[1]) > ComboSaving(l[0]) + 1e-12) { Combo t = l[0]; l[0] = l[1]; l[1] = t; }
            return l;
        }

        /// <summary>A regular's order that exactly matches an active combo (no dice): the one with the bigger saving, or null.</summary>
        internal Combo RegularCombo(Order o)
        {
            Combo best = null;
            for (int i = 0; i < State.Deals.Combos.Count; i++)
            {
                Combo c = State.Deals.Combos[i];
                if (!ComboActive(c)) continue;
                bool mainOk = c.Main == Catalog.HotDog ? (o.Dog && !o.Burger && !o.Chili) : (o.Burger && !o.Dog);
                if (!mainOk || c.Fries != o.Fries || c.Drink != (o.Drink != null)) continue;
                if (best == null || ComboSaving(c) > ComboSaving(best) + 1e-12) best = c;
            }
            return best;
        }

        /// <summary>"3 free meals on stamp cards, $14.25 given away", or null.</summary>
        internal static string FreeMealsText(int meals, double worth)
        {
            if (meals <= 0) return null;
            return meals + (meals == 1 ? " free meal" : " free meals") + " on stamp cards, " + Wallet.Money(worth) + " given away";
        }

        /// <summary>The Day summary line: "Deals: 12 combos, 3 free meals ($14.25 given away)." Empty when nothing happened.</summary>
        internal static string DealsLine(int combos, int meals, double worth)
        {
            List<string> bits = new List<string>();
            if (combos > 0) bits.Add(combos + (combos == 1 ? " combo" : " combos"));
            if (meals > 0) bits.Add(meals + (meals == 1 ? " free meal" : " free meals") + " (" + Wallet.Money(worth) + " given away)");
            return bits.Count == 0 ? "" : "Deals: " + string.Join(", ", bits.ToArray()) + ".";
        }
    }
}
