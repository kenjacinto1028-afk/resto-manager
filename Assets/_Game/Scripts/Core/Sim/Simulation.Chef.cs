using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>One line of the "Known as" checklist (step 5.3).</summary>
    public sealed class LabelRule
    {
        public string Text;   // what is asked
        public bool Met;
        public string Now;    // where you stand
        public string Miss;   // the end of "You are no longer known for ...: "
    }

    /// <summary>
    /// Step 5.3 Chef's kitchen (spec docs/specs/5.3-chefs-kitchen.md): the weekly special, the two earned labels
    /// (Bistro and Fine dining) and the few things they change. The only dice are the special's own.
    /// </summary>
    public sealed partial class Simulation
    {
        private const uint SpecialSalt = 0xC4EF5EEDu;

        // ---------- ordering ----------

        /// <summary>Is there a Chef main to sell? Only a group at a table can order it.</summary>
        internal bool ChefMainLeft()
        {
            if (!AtRestaurant) return false;
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef d = Catalog.Items[i];
                if (d.Cuisine == Catalog.Chef && d.Kind == "main" && Sellable(d.Id) && Avail(d.Id) > 0) return true;
            }
            return false;
        }

        // ---------- the weekly special ----------

        /// <summary>You own the recipe and are at a restaurant.</summary>
        public bool SpecialUnlocked { get { return AtRestaurant && Owns(Catalog.UpSpecial); } }
        public IReadOnlyList<string> SpecialOffers { get { return State.MenuMix.Chef.Offers; } }
        public string SpecialPick { get { return State.MenuMix.Chef.Special; } }

        private static int WeekOf(int day) { return (day - 1) / Balance.Chef.DaysPerWeek; }

        /// <summary>The pick can change until the end of Monday (mid-week: until the end of the day after you bought the recipe).</summary>
        public bool CanChooseSpecial
        {
            get
            {
                ChefState c = State.MenuMix.Chef;
                if (!SpecialUnlocked || c.Offers.Count == 0 || Phase == DayPhase.GameOver) return false;
                return State.Day < c.Until || (State.Day == c.Until && Phase != DayPhase.Midnight);
            }
        }

        /// <summary>A choice is open and none was made: the amber chip.</summary>
        public bool SpecialNeedsPick { get { return CanChooseSpecial && !State.MenuMix.Chef.Picked; } }

        public string SpecialBlockReason(string itemId)
        {
            if (!SpecialUnlocked) return "Needs the Chef's weekly special recipe.";
            if (!State.MenuMix.Chef.Offers.Contains(itemId)) return "Not one of this week's choices.";
            return CanChooseSpecial ? null : "You can pick again for next week on Sunday night.";
        }

        public bool SetSpecial(string itemId)
        {
            if (SpecialBlockReason(itemId) != null) return false;
            State.MenuMix.Chef.Picked = true;
            UseSpecial(itemId);
            return true;
        }

        /// <summary>Put this dish in the special's place: it keeps the price and the on/off switch of the one before.</summary>
        private void UseSpecial(string itemId)
        {
            ChefState c = State.MenuMix.Chef;
            string old = c.Special;
            if (old == itemId) return;
            if (old.Length == 0)
            {
                HashSet<string> before = SellableSet();
                c.Special = itemId;
                FitNewItems(before);
                return;
            }
            c.Special = itemId;
            State.Prices.Set(itemId, State.Prices.Get(old));
            State.MenuMix.Off.Remove(itemId);
            if (State.MenuMix.Off.Remove(old)) State.MenuMix.Off.Add(itemId);
        }

        /// <summary>Is there an open supplier for everything this dish is made of?</summary>
        private bool CanSupply(string itemId)
        {
            string[] uses = Catalog.Item(itemId).Uses;
            for (int i = 0; i < uses.Length; i++)
            {
                bool open = false;
                for (int k = 0; k < Catalog.Products.Length && !open; k++) open = Catalog.Products[k].ItemId == uses[i] && SupplierUnlocked(Catalog.Products[k].SupplierId);
                if (!open) return false;
            }
            return true;
        }

        /// <summary>The choices for the week <paramref name="day"/> is in (own dice: the main one is only read). The first is set already.</summary>
        private void NewOffers(int day)
        {
            ChefState c = State.MenuMix.Chef;
            int week = WeekOf(day);
            Rng r;
            unchecked { r = new Rng(State.Rng.State ^ ((uint)(week + 1) * 0x9E3779B1u) ^ SpecialSalt); }
            r.NextUInt();
            List<string> can = new List<string>();
            for (int i = 0; i < Catalog.ChefSpecials.Length; i++) if (CanSupply(Catalog.ChefSpecials[i])) can.Add(Catalog.ChefSpecials[i]);
            c.Offers.Clear();
            while (can.Count > 0 && c.Offers.Count < Balance.Chef.Offers)
            {
                int at = Math.Min(can.Count - 1, (int)(r.NextDouble() * can.Count));
                c.Offers.Add(can[at]);
                can.RemoveAt(at);
            }
            c.Week = week;
            c.Until = day + (day == State.Day ? 1 : 0);   // bought mid-week: the end of tomorrow; Sunday night: the end of Monday
            c.Picked = false;
            if (c.Offers.Count > 0) UseSpecial(c.Offers[0]);
        }

        /// <summary>This restaurant has no offers for this week yet (just bought, or you just moved here).</summary>
        private void EnsureSpecial()
        {
            ChefState c = State.MenuMix.Chef;
            if (SpecialUnlocked && (c.Offers.Count == 0 || c.Week != WeekOf(State.Day))) NewOffers(State.Day);
        }

        /// <summary>Sunday's midnight: next week's choices, so Monday's food can be ordered.</summary>
        private void SpecialMidnight()
        {
            if (!SpecialUnlocked || State.Day % Balance.Chef.DaysPerWeek != 0) return;
            NewOffers(State.Day + 1);
            Events.RaiseNotice("Pick the chef's special for this week in Food, Prices.");
        }

        /// <summary>"New this week": a little extra on Monday and Tuesday for an order with the special.</summary>
        internal double NewSpecialBonus(Order o)
        {
            return o != null && o.Dish != null && Array.IndexOf(Catalog.ChefSpecials, o.Dish) >= 0
                && (State.Day - 1) % Balance.Chef.DaysPerWeek < Balance.Chef.NewDays ? Balance.Chef.NewRating : 0.0;
        }

        // ---------- what Fine dining changes ----------

        public bool FineDining { get { return AtRestaurant && State.MenuMix.Label == MenuMixState.FineDining; } }

        /// <summary>A price over fair as guests feel it: while Fine dining, up to 1.6x counts as fair.</summary>
        internal double FeltRatio(double ratio)
        {
            if (!FineDining || ratio <= 1.0) return ratio;
            return ratio <= Balance.Chef.FineFeltRatio ? 1.0 : ratio / Balance.Chef.FineFeltRatio;
        }

        /// <summary>The price guests judge when they choose (the bill is always the real price).</summary>
        internal double GuestPrice(string itemId)
        {
            double price = State.Prices.Get(itemId);
            if (!FineDining) return price;
            double fair = Pricing.Fair(itemId);
            return fair * FeltRatio(price / fair);
        }

        /// <summary>The price ratio above which a rating loses a star.</summary>
        internal double PriceHighRatio { get { return FineDining ? Balance.Chef.FineFeltRatio : Balance.Rating.PriceHighRatio; } }

        // ---------- the two earned labels ----------

        private static string OneDecimal(double v) { return (Math.Floor(v * 10.0 + 1e-6) / 10.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture); }
        private static string TwoDecimals(double v) { return (Math.Floor(v * 100.0 + 1e-6) / 100.0).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture); }

        /// <summary>Food quality of the served orders over the kept days (0 with none).</summary>
        public double SoldQuality
        {
            get
            {
                double sum = 0;
                int n = 0;
                foreach (ChefDaySave d in State.MenuMix.Chef.Days) { sum += d.Quality; n += d.Orders; }
                return n == 0 ? 0.0 : sum / n;
            }
        }

        public int WaiterDays { get { int n = 0; foreach (ChefDaySave d in State.MenuMix.Chef.Days) if (d.Waiter) n++; return n; } }

        /// <summary>Foods on sale (drinks not counted).</summary>
        public int FoodsOnMenu
        {
            get { int n = 0; for (int i = 0; i < Catalog.Items.Length; i++) if (!Catalog.Items[i].IsDrink && OnSale(Catalog.Items[i].Id)) n++; return n; }
        }

        private double FoodPriceRatio()
        {
            double sum = 0;
            int n = 0;
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef d = Catalog.Items[i];
                if (d.IsDrink || !OnSale(d.Id)) continue;
                sum += State.Prices.Get(d.Id) / Pricing.Fair(d.Id);
                n++;
            }
            return n == 0 ? 0.0 : sum / n;
        }

        private bool HasStarHeadCook()
        {
            foreach (Employee e in State.Staff.People)
                if (e.SiteId.Length == 0 && !e.IsTemp && e.Title == Balance.Growth.TitleHead && e.Cook >= Balance.Chef.HeadCookSkill) return true;
            return false;
        }

        private static LabelRule Rule(bool met, string text, string now, string miss) { return new LabelRule { Met = met, Text = text, Now = now, Miss = miss }; }

        /// <summary>The checklist of <see cref="MenuMixState.Bistro"/> or <see cref="MenuMixState.FineDining"/>.</summary>
        public List<LabelRule> LabelRules(string label)
        {
            bool fine = label == MenuMixState.FineDining;
            const double e = 1e-9;
            List<LabelRule> l = new List<LabelRule>();
            int sales = CountedSales;
            l.Add(Rule(sales >= Balance.Cuisine.MinSales, Balance.Cuisine.MinSales + " sales in the last " + Balance.Chef.LabelDays + " days", sales + " sales",
                "you sold fewer than " + Balance.Cuisine.MinSales + " in " + Balance.Chef.LabelDays + " days"));
            if (!fine)
            {
                int wide = 0;
                for (int i = 0; i < Catalog.Cuisines.Length; i++) if (CuisineShare(Catalog.Cuisines[i]) >= Balance.Chef.BistroShare - e) wide++;
                bool pair = CuisineShare(Catalog.Chef) >= Balance.Chef.BistroShare - e
                    && (CuisineShare(Catalog.Cafe) >= Balance.Chef.BistroShare - e || CuisineShare(Catalog.Italian) >= Balance.Chef.BistroShare - e);
                int share = Percent(Balance.Chef.BistroShare);
                l.Add(Rule(wide >= Balance.Chef.BistroCuisines || pair, Balance.Chef.BistroCuisines + " cuisines with " + share + "% of sales each, or Chef's kitchen with Caf\u00e9 or Italian",
                    wide + " at " + share + "% or more", "your sales were not mixed enough"));
            }
            else
            {
                double chef = CuisineShare(Catalog.Chef);
                bool top = chef > 0;
                for (int i = 0; i < Catalog.Cuisines.Length; i++) if (Catalog.Cuisines[i] != Catalog.Chef && CuisineShare(Catalog.Cuisines[i]) >= chef - e) top = false;
                l.Add(Rule(top, "Chef's kitchen is your biggest seller", Percent(chef) + "% of sales", "Chef's kitchen was not your biggest seller"));
                int foods = FoodsOnMenu;
                l.Add(Rule(foods <= Balance.Chef.FineMaxFoods, "At most " + Balance.Chef.FineMaxFoods + " foods on the menu (drinks do not count)", foods + " foods",
                    "there were " + foods + " foods on the menu"));
            }
            double need = fine ? Balance.Chef.FineQuality : Balance.Chef.BistroQuality, q = SoldQuality;
            l.Add(Rule(q >= need - e, "Food quality " + OneDecimal(need) + " or more (" + Balance.Chef.LabelDays + " day average)", OneDecimal(q), "the food averaged " + OneDecimal(q) + " stars"));
            int waiters = WaiterDays;
            l.Add(Rule(waiters >= Balance.Chef.WaiterDays, "A waiter on shift on " + Balance.Chef.WaiterDays + " of the last " + Balance.Chef.LabelDays + " days", waiters + " days",
                "a waiter was on shift on only " + waiters + " of " + Balance.Chef.LabelDays + " days"));
            if (fine)
            {
                bool head = HasStarHeadCook();
                l.Add(Rule(head, "A head cook with Cook " + Balance.Chef.HeadCookSkill, head ? "yes" : "none", "there was no head cook with Cook " + Balance.Chef.HeadCookSkill));
                double ratio = FoodPriceRatio();
                l.Add(Rule(ratio >= Balance.Chef.FinePriceRatio - e, "Food prices " + TwoDecimals(Balance.Chef.FinePriceRatio) + "x fair or more on average", TwoDecimals(ratio) + "x",
                    "food prices averaged only " + TwoDecimals(ratio) + "x fair"));
            }
            double cozy = Math.Min(Balance.Build.RatingMax, Balance.Build.RatingPerPoint * State.Furniture.CozyPointsFor(null)), want = Balance.Chef.CozyShare * Balance.Build.RatingMax;
            l.Add(Rule(cozy >= want - e, "A cozy room (decor gives +" + TwoDecimals(want) + " rating)", "+" + TwoDecimals(cozy), "the room was not cozy enough"));
            return l;
        }

        private static LabelRule FirstMissed(List<LabelRule> rules)
        {
            for (int i = 0; i < rules.Count; i++) if (!rules[i].Met) return rules[i];
            return null;
        }

        private static string EarnedName(string label) { return label == MenuMixState.FineDining ? "Fine dining" : label == MenuMixState.Bistro ? "Bistro" : ""; }
        private static string EarnedPhrase(string label) { return label == MenuMixState.FineDining ? "for Fine dining" : "as a Bistro"; }

        /// <summary>What an earned label does.</summary>
        public string EarnedEffectText(string label)
        {
            if (label == MenuMixState.Bistro) return "More passersby stop, ratings +" + Stars(Balance.Chef.BistroRating) + ".";
            return "Ratings +" + Stars(Balance.Chef.FineRating) + ", decor counts up to twice as much, guests accept prices up to " + TwoDecimals(Balance.Chef.FineFeltRatio)
                + "x fair and the critic comes weekly. Fewer passersby stop.";
        }

        /// <summary>
        /// Midnight, from Chapter 5 done at a restaurant: note the day, then work out Bistro and Fine dining. An earned label
        /// replaces the normal one and is only lost after two nights in a row of missing a rule.
        /// </summary>
        private void EarnedMidnight(ref string label, ref string name)
        {
            ChefState c = State.MenuMix.Chef;
            if (!AtRestaurant || State.UnlockChapters < Balance.Chef.UnlockChapters) { c.Missed = 0; c.Days.Clear(); return; }   // no lease any more: a new restaurant starts its own history
            // nothing is kept until a waiter has been on shift: without one neither label can be earned
            if (c.Days.Count > 0 || Stats.WaiterOnShift) c.Days.Add(new ChefDaySave { Quality = Stats.QualitySum, Orders = Stats.QualityCount, Waiter = Stats.WaiterOnShift });
            while (c.Days.Count > Balance.Chef.LabelDays) c.Days.RemoveAt(0);
            if (WaiterDays == 0) c.Days.Clear();

            string old = MenuMixState.IsEarned(State.MenuMix.Label) ? State.MenuMix.Label : "";
            bool fine = FirstMissed(LabelRules(MenuMixState.FineDining)) == null, bistro = FirstMissed(LabelRules(MenuMixState.Bistro)) == null;
            LabelRule missed = old.Length == 0 ? null : FirstMissed(LabelRules(old));
            string now = old;
            if (fine) now = MenuMixState.FineDining;
            else if (old.Length == 0) now = bistro ? MenuMixState.Bistro : "";
            else if (old == MenuMixState.Bistro && missed == null) now = old;
            else if (++c.Missed >= Balance.Chef.LoseAfterNights) now = old == MenuMixState.FineDining && bistro ? MenuMixState.Bistro : "";
            if (fine || missed == null || now != old) c.Missed = 0;

            if (now != old)
            {
                if (old.Length > 0 && now != MenuMixState.FineDining) Events.RaiseNotice("You are no longer known " + EarnedPhrase(old) + ": " + missed.Miss + ".");
                if (now.Length > 0) Events.RaiseNotice("You are now known " + EarnedPhrase(now) + ".");
                if (now == MenuMixState.FineDining) SoonerCritic();
            }
            if (now.Length == 0) return;
            label = now;
            name = EarnedName(now);
        }

        /// <summary>Fine dining: the street's critic is due within a week.</summary>
        private void SoonerCritic()
        {
            CriticDef d = Catalog.StreetCritic(City.Here);
            int day;
            if (d != null && State.Critics.Next.TryGetValue(d.Id, out day) && day > State.Day + Balance.Chef.FineCriticGap)
                State.Critics.Next[d.Id] = State.Day + Balance.Chef.FineCriticGap;
        }
    }
}
