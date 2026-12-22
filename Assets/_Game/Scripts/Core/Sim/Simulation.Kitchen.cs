using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// The kitchen side of <see cref="Simulation"/> (Phase 0.2b): the warmer ("prep ahead", RULES §8)
    /// and the day-old specials board (RULES §15). Plain words: when the cook has a free moment they
    /// make food ahead of time and keep it in the warmer, so a guest gets it at once. Warmer food
    /// slowly gets old: first it is still "fresh", then "stale" (tastes worse), then it is thrown
    /// out. At closing, hot dogs and fries still in the warmer are kept and sold next day as cheap
    /// specials. Everything the player can do here is at the bottom of this file.
    /// </summary>
    public sealed partial class Simulation
    {
        private bool _drained;

        public Warmer Warmer { get { return State.Warmer; } }
        public Specials Specials { get { return State.Specials; } }

        // ---------- who cooks, how fresh ----------

        /// <summary>The person who makes this item (fries: the fryer person, otherwise the grill cook).</summary>
        public Employee CookOf(string itemId)
        {
            Crew c = CurrentCrew();
            if (itemId == Catalog.Fries && c.Fry != null) return c.Fry;
            return c.Lead;
        }

        private double TidyBonus(string itemId)
        {
            Employee e = CookOf(itemId);
            return e != null && e.Quirk == StaffCatalog.QuirkTidy ? Tray.TidyMinutes(itemId) : 0.0;
        }

        /// <summary>Game minutes this item stays fresh in the warmer right now (a Tidy cook adds some).</summary>
        public double FreshLimit(string itemId) { return Tray.FreshMinutes(itemId) + TidyBonus(itemId); }

        /// <summary>Game minutes after which it is thrown out right now.</summary>
        public double TossLimit(string itemId) { return Tray.TossMinutes(itemId) + TidyBonus(itemId); }

        // ---------- making one portion (cooked to order or prepped) ----------

        /// <summary>
        /// Take one portion of a menu food off the shelf and return its quality. If the matching extra is in stock
        /// (buns for hot dogs and burgers, cheese for fries) one is used up too: quality +0.5 (cap 5) and its cost joins
        /// the portion's cost. <paramref name="cost"/> is the whole cost of the portion (food + extra).
        /// </summary>
        internal double MakePortion(string itemId, out double cost)
        {
            Inventory stock = State.Stock;
            double quality = stock.TakeOne(itemId, out cost);
            return AddExtra(itemId, quality, ref cost);
        }

        /// <summary>Put the matching extra (if any is in stock) on a portion: +0.5 quality (cap 5), its cost added to <paramref name="cost"/>.</summary>
        internal double AddExtra(string foodId, double quality, ref double cost)
        {
            ExtraDef ex = Catalog.ExtraFor(foodId);
            Inventory stock = State.Stock;
            if (ex == null || stock.Qty(ex.Id) <= 0) return quality;
            cost += stock.TakeOneCost(ex.Id);
            int n;
            Stats.ExtrasUsed.TryGetValue(ex.Id, out n);
            Stats.ExtrasUsed[ex.Id] = n + 1;
            return Math.Min(Balance.Suppliers.QualityCap, quality + ex.QualityBonus);
        }

        // ---------- making food ahead ----------

        /// <summary>
        /// Should the cook make one more of this right now? (RULES §8.) "Batch" mode starts a batch
        /// when the tray is empty and keeps going until the target; "top up" keeps it full at all times.
        /// Prepping stops 30 minutes before closing, and needs stock.
        /// </summary>
        internal bool PrepWanted(Tray t)
        {
            if (t.Count == 0) t.Filling = true;
            else if (t.Count >= t.Target) t.Filling = false;
            GameClock c = State.Clock;
            return t.PrepAhead
                && OwnsItem(t.ItemId)
                && !PowerOff(t.ItemId)      // step 4.5: the fryer has no power
                && !SwitchedOff(t.ItemId)   // step 4.2: nothing is made for a dish that is off the menu
                && !c.Closed
                && c.Minute < c.CloseMinute - Balance.Warmer.StopBeforeCloseMinutes
                && t.Count < t.Target
                && State.Stock.Qty(t.ItemId) > 0
                && (t.Refill == Tray.RefillTopUp || t.Filling);
        }

        /// <summary>Work on one portion for dt seconds; when the cook time has passed it lands in the warmer.</summary>
        internal void PrepStep(Tray t, Employee cook, double dt)
        {
            t.Busy = true;
            t.CookTimer += dt;
            double need;
            if (t.ItemId == Catalog.Fries) need = ServiceLine.FrySeconds(cook.Cook);
            else if (t.ItemId == Catalog.Burger) need = ServiceLine.BurgerSeconds(cook.Cook);
            else need = ServiceLine.GrillSeconds(cook.Cook);
            need *= cook.CookMult;
            string machine = MachineOfFood(t.ItemId);
            need += KitchenExtra(machine);   // step 3.3: the walk to the machine and back is part of making a portion
            if (t.CookTimer < need) return;
            t.CookTimer = 0;
            Inventory stock = State.Stock;
            if (stock.Qty(t.ItemId) <= 0) return;   // service used the last one meanwhile
            KitchenTrip(machine);
            double cost;
            double quality = MakePortion(t.ItemId, out cost);
            State.Ledger.StockUsedCost += cost;
            t.Items.Add(new WarmerItem { Age = 0, Quality = quality, Cost = cost });
        }

        /// <summary>The cook's free moments: dog first, then burger, then fries (the lead does fries only when nobody is on the fryer).</summary>
        internal void RunPrep(Crew crew, double dt)
        {
            Tray dog = State.Warmer.Get(Catalog.HotDog), bur = State.Warmer.Get(Catalog.Burger), fr = State.Warmer.Get(Catalog.Fries);
            bool wantD = PrepWanted(dog), wantB = PrepWanted(bur), wantF = PrepWanted(fr);
            dog.Busy = false; bur.Busy = false; fr.Busy = false;
            bool serving = Service.Current != null;
            Employee lead = crew.Lead, fry = crew.Fry;
            if (!serving)
            {
                if (wantD) PrepStep(dog, lead, dt);
                else if (wantB) PrepStep(bur, lead, dt);
                else if (wantF && fry == null) PrepStep(fr, lead, dt);
                else
                {
                    dog.CookTimer = 0; bur.CookTimer = 0;
                    if (fry == null) fr.CookTimer = 0;
                }
            }
            if (fry != null)
            {
                Order o = serving ? Service.Current.Order : null;
                bool fryingOrder = serving && Service.Phase == ServicePhase.Cook && o != null && ((o.Fries && !o.FriesPre) || o.Dessert == Catalog.Churros);
                if (wantF && !fryingOrder) PrepStep(fr, fry, dt);
                else if (!wantF) fr.CookTimer = 0;
            }
        }

        // ---------- getting old, being thrown out ----------

        /// <summary>Everything in the warmer gets older; what is too old goes in the bin.</summary>
        internal void TickWarmer(double gameMinutes)
        {
            for (int i = 0; i < Warmer.ItemIds.Length; i++)
            {
                Tray t = State.Warmer.Get(Warmer.ItemIds[i]);
                if (t.Count == 0) continue;
                for (int k = 0; k < t.Items.Count; k++) t.Items[k].Age += gameMinutes;
                double limit = TossLimit(t.ItemId);
                int tossed = 0;
                for (int k = t.Items.Count - 1; k >= 0; k--)
                {
                    if (t.Items[k].Age < limit) continue;
                    Stats.TossedCost += t.Items[k].Cost;
                    t.Items.RemoveAt(k);
                    tossed++;
                }
                if (tossed > 0)
                {
                    Stats.Tossed += tossed;
                    Events.RaiseNotice("Thrown out. " + tossed + " " + Tray.ItemWord(t.ItemId, tossed > 1) + " sat in the warmer too long.");
                }
            }
        }

        /// <summary>
        /// The stand is closed and empty (RULES §8, §15): old specials go in the bin, hot dogs and
        /// fries left in the warmer become TOMORROW's specials (if specials are on), burgers are thrown out.
        /// Happens once per day.
        /// </summary>
        internal void CloseDrain()
        {
            if (_drained) return;
            _drained = true;
            Specials sp = State.Specials;
            // unsold specials from today
            int oldDog = sp.Dog, oldFries = sp.Fries;
            if (oldDog > 0) { Stats.Tossed += oldDog; Stats.TossedCost += sp.DogCost * oldDog; sp.Dog = 0; }
            if (oldFries > 0) { Stats.Tossed += oldFries; Stats.TossedCost += sp.FriesCost * oldFries; sp.Fries = 0; }

            Tray burger = State.Warmer.Get(Catalog.Burger);
            for (int i = 0; i < burger.Items.Count; i++) { Stats.Tossed++; Stats.TossedCost += burger.Items[i].Cost; }
            burger.Items.Clear();

            string[] keep = { Catalog.HotDog, Catalog.Fries };
            for (int i = 0; i < keep.Length; i++)
            {
                Tray t = State.Warmer.Get(keep[i]);
                if (t.Count == 0) continue;
                double cost = 0;
                for (int k = 0; k < t.Items.Count; k++) cost += t.Items[k].Cost;
                if (sp.On)
                {
                    sp.SaveForTomorrow(keep[i], t.Count, cost / t.Count);
                    Stats.SavedForTomorrow += t.Count;
                }
                else
                {
                    Stats.Tossed += t.Count;
                    Stats.TossedCost += cost;
                }
                t.Items.Clear();
            }
            State.Warmer.ClearFood();
        }

        // ---------- what the player can do (RULES §8, §15) ----------

        /// <summary>Why this item cannot be changed (not owned yet), or null when fine.</summary>
        public string PrepBlockReason(string itemId)
        {
            if (Phase == DayPhase.GameOver) return "The game is over.";
            if (!Warmer.IsWarmerItem(itemId)) return "That item does not use the warmer.";
            if (!OwnsItem(itemId)) return "You do not have this on the menu yet.";
            return null;
        }

        /// <summary>"Cook to order" (false) or "Prep ahead" (true).</summary>
        public void SetPrepAhead(string itemId, bool prepAhead)
        {
            if (PrepBlockReason(itemId) != null) return;
            Tray t = State.Warmer.Get(itemId);
            t.PrepAhead = prepAhead;
            if (!prepAhead) t.CookTimer = 0;
        }

        /// <summary>How many to keep in the warmer (1-8).</summary>
        public void SetPrepTarget(string itemId, int target)
        {
            if (PrepBlockReason(itemId) != null) return;
            State.Warmer.Get(itemId).Target = Math.Max(Balance.Warmer.TargetMin, Math.Min(Balance.Warmer.TargetMax, target));
        }

        public void StepPrepTarget(string itemId, int delta)
        {
            if (PrepBlockReason(itemId) != null) return;
            SetPrepTarget(itemId, State.Warmer.Get(itemId).Target + delta);
        }

        /// <summary>"empty" (batch when empty) or "top" (keep topped up).</summary>
        public void SetPrepRefill(string itemId, string refill)
        {
            if (PrepBlockReason(itemId) != null) return;
            State.Warmer.Get(itemId).Refill = refill == Tray.RefillTopUp ? Tray.RefillTopUp : Tray.RefillWhenEmpty;
        }

        /// <summary>"Turn leftovers into specials" (true) or "Throw leftovers out" (false). Applies at the next closing.</summary>
        public void SetSpecialsOn(bool on)
        {
            if (Phase == DayPhase.GameOver) return;
            State.Specials.On = on;
        }

        public void SetSpecialPrice(string specialId, double price)
        {
            if (Phase == DayPhase.GameOver) return;
            State.Specials.SetPrice(specialId, price);
        }

        public void StepSpecialPrice(string specialId, int steps)
        {
            if (Phase == DayPhase.GameOver) return;
            State.Specials.SetPrice(specialId, State.Specials.PriceOf(specialId) + 0.25 * steps);
        }
    }
}
