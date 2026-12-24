using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// Step 5B.3 Guest needs (spec docs/specs/5b.3-guest-needs.md, section 9 wins): who has a need, what fits them, how likely they stop,
    /// the kids' plate, the food lovers' buzz and the screens' numbers. All dice here are their own, so the main Rng is never touched.
    /// </summary>
    public sealed partial class Simulation
    {
        private const uint NeedSalt = 0x4E454544u, NeedSaySalt = 0x53415921u, AllergySalt = 0xA11E4659u;

        public const string NothingForMeText = "Nothing here for me";
        public const string RanOutText = "They've run out of what I can eat";
        public const string NeedsStandText = "Your stand keeps it simple. Needs start at a rented restaurant.";

        // ---------- who has a need ----------

        private Rng NeedDice(int guestId, uint salt)
        {
            uint seed;
            unchecked { seed = _tasteSeed ^ ((uint)State.Day * 0x9E3779B1u) ^ ((uint)guestId * 0x85EBCA6Bu) ^ salt; }
            Rng r = new Rng(seed);
            r.NextUInt();
            return r;
        }

        /// <summary>The share of walkers with this need on this street today.</summary>
        public double NeedShare(string needId)
        {
            NeedDef n = Needs.Of(needId);
            if (n == null || !AtRestaurant) return 0.0;
            double share = needId == Needs.Family && Demand.IsWeekend(State.Day) ? Balance.Needs.FamilyWeekendShare : n.Share;
            return share * Balance.Needs.StreetFactor(HerePlace.Id, needId);
        }

        /// <summary>One die for a stranger: a need id, or null. Never at the stand.</summary>
        internal string RollNeed(int guestId)
        {
            if (!AtRestaurant || State.Needs.Frozen) return null;
            double r = NeedDice(guestId, NeedSalt).NextDouble(), acc = 0;
            for (int i = 0; i < Needs.All.Length; i++)
            {
                acc += NeedShare(Needs.All[i].Id);
                if (r < acc) return Needs.All[i].Id;
            }
            return null;
        }

        // ---------- what is in the food ----------

        /// <summary>Everything the item holds: its ingredients' flags, its own and what the ingredients do not show.</summary>
        public static FoodFlags FlagsOf(string itemId)
        {
            MenuItemDef d = Catalog.Item(itemId);
            if (d == null) return FoodFlags.None;
            FoodFlags f = d.Has | d.Adds;
            for (int i = 0; d.Uses != null && i < d.Uses.Length; i++)
            {
                IngredientDef ing = Catalog.Ingredient(d.Uses[i]);
                ExtraDef ex = Catalog.Extra(d.Uses[i]);
                f |= ing != null ? ing.Has : ex != null ? ex.Has : FoodFlags.None;
            }
            return f;
        }

        /// <summary>Can a guest with this need eat it? Drinks are ignored; family and foodie eat anything.</summary>
        public static bool Fits(string itemId, string needId)
        {
            MenuItemDef d = Catalog.Item(itemId);
            NeedDef n = Needs.Of(needId);
            if (d == null) return false;
            if (n == null || !n.Food || d.IsDrink) return true;
            // the hand-set vegetarian flag wins for mains and sides (pub fries follow their ingredients)
            if ((needId == Needs.Vegetarian || needId == Needs.Vegan) && d.Uses != null && d.Kind != "dessert" && !d.Vegetarian && d.Id != Catalog.PubFries) return false;
            return (FlagsOf(itemId) & n.Avoid) == 0;
        }

        /// <summary>No dairy: the fries must be made plain from the shelf, because the warmer's may have cheese on them.</summary>
        internal static bool PlainFries(string needId) { NeedDef n = Needs.Of(needId); return n != null && (n.Avoid & FoodFlags.Dairy) != 0; }

        /// <summary>The stand's hot dog or fries can be served to this guest now.</summary>
        internal bool ClassicFits(string itemId, string needId)
        {
            if (!Fits(itemId, needId) || !Sellable(itemId)) return false;
            return (itemId == Catalog.Fries && PlainFries(needId) ? State.Stock.Qty(itemId) : Avail(itemId)) > 0;
        }

        /// <summary>The mains on sale and in stock that fit (the stand's hot dog and fries count; never the wagyu, specials or combos).</summary>
        public List<string> FittingMains(string needId, bool atTable)
        {
            List<string> l = new List<string>();
            if (ClassicFits(Catalog.HotDog, needId)) l.Add(Catalog.HotDog);
            if (ClassicFits(Catalog.Fries, needId)) l.Add(Catalog.Fries);
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef d = Catalog.Items[i];
                if (d.Uses == null || d.Kind != "main" || d.Id == Catalog.WagyuBurger || (d.TableOnly && !atTable)) continue;
                if (Fits(d.Id, needId) && Sellable(d.Id) && Avail(d.Id) > 0) l.Add(d.Id);
            }
            return l;
        }

        public int FitCount(string needId, bool atTable) { return FittingMains(needId, atTable).Count; }

        // ---------- deciding to stop ----------

        /// <summary>The stop chance of this guest is this many times the usual one (1 without a need).</summary>
        internal double NeedStopFactor(string needId)
        {
            if (needId == null) return 1.0;
            if (needId == Needs.Family) return State.Needs.KidsMenu ? Balance.Needs.KidsMenuStop : Balance.Needs.NoKidsMenuStop;
            if (needId == Needs.Foodie)
            {
                double q = MenuFoodQuality();
                return q <= 0 ? 1.0 : q >= Balance.Needs.FoodieGoodQuality - 1e-9 ? Balance.Needs.FoodieGoodStop : q < Balance.Needs.FoodiePoorQuality - 1e-9 ? Balance.Needs.FoodiePoorStop : 1.0;
            }
            int fits = FitCount(needId, TableServiceOn);
            if (fits == 0) return 1.0;   // they are turned away only if they would have stopped
            double f = fits >= Balance.Needs.CoveredFits ? Balance.Needs.CoveredStop : 1.0;
            return Needs.IsAllergy(needId) && Owns(Catalog.UpAllergy) ? f * Balance.Needs.CornerStop : f;
        }

        /// <summary>Food is left, but none of it fits this guest (a normal "Sold out" comes first).</summary>
        internal bool NothingFits(Guest g, bool atTable) { return Needs.IsFood(g.Need) && (FoodLeft() || (atTable && ChefMainLeft())) && FitCount(g.Need, atTable) == 0; }

        internal void NothingForMe(Guest g)
        {
            Count(Stats.NeedMissed, g.Need);
            if (NeedDice(g.Id, NeedSaySalt).Chance(Balance.Needs.NothingBubbleChance)) Say(g, NothingForMeText, 2.4);
        }

        /// <summary>Nothing could be ordered: the bubble and the count. A food need with other food still left did not "sell out".</summary>
        internal void CouldNotOrder(Guest g)
        {
            if (Needs.IsFood(g.Need) && (FoodLeft() || ChefMainLeft())) { Count(Stats.NeedMissed, g.Need); Say(g, RanOutText, 2.8); }
            else { Stats.SoldOut++; Say(g, "Sold out!", 2.6); }
        }

        internal static void Count(Dictionary<string, int> d, string key)
        {
            int n;
            d.TryGetValue(key, out n);
            d[key] = n + 1;
        }

        /// <summary>A gluten or milk allergy guest gets the wrong thing (their own die; never with the allergy-safe corner).</summary>
        internal bool RollAllergyMistake(Guest g)
        {
            return Needs.IsAllergy(g.Need) && !g.Delivery && !Owns(Catalog.UpAllergy) && NeedDice(g.Id, AllergySalt).Chance(Balance.Needs.MistakeChance);
        }

        internal static string MistakeText(string needId) { return "There was " + (needId == Needs.Gluten ? "gluten" : "milk") + " in my food!"; }

        // ---------- the kids' plate ----------

        public bool SetKidsMenu(bool on)
        {
            if (Phase == DayPhase.GameOver || !AtRestaurant) return false;
            State.Needs.KidsMenu = on;
            return true;
        }

        /// <summary>The cheapest (your price) hot dog, cheeseburger or counter main on the menu and in stock; null with the kids' menu off or none left.</summary>
        internal string KidsPlate()
        {
            if (!AtRestaurant || !State.Needs.KidsMenu) return null;
            string best = null;
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef d = Catalog.Items[i];
                bool food = d.Id == Catalog.HotDog || d.Id == Catalog.Burger || (d.Uses != null && d.Kind == "main" && !d.TableOnly && d.Id != Catalog.WagyuBurger);
                if (!food || !Sellable(d.Id) || Avail(d.Id) <= 0) continue;
                if (best == null || State.Prices.Get(d.Id) < State.Prices.Get(best) - 1e-9) best = d.Id;
            }
            return best;
        }

        /// <summary>For the Needs tab: the kids' menu is on and there is a dish for the plate.</summary>
        public bool KidsPlateReady { get { return KidsPlate() != null; } }

        // ---------- food lovers ----------

        /// <summary>The average quality of the ingredients of the food (no drinks) on your menu and in stock; 0 with none.</summary>
        public double MenuFoodQuality()
        {
            double sum = 0;
            int n = 0;
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef d = Catalog.Items[i];
                if (d.IsDrink || !Sellable(d.Id)) continue;
                double q = 0;
                if (d.Uses == null)
                {
                    if (State.Stock.Qty(d.Id) <= 0) continue;
                    q = State.Stock.AvgQuality(d.Id);
                }
                else
                {
                    if (Avail(d.Id) <= 0) continue;
                    for (int k = 0; k < d.Uses.Length; k++) q += State.Stock.AvgQuality(d.Uses[k]);
                    q /= d.Uses.Length;
                }
                sum += q;
                n++;
            }
            return n == 0 ? 0.0 : sum / n;
        }

        /// <summary>Yesterday's happy food lovers bring 1% more walkers each.</summary>
        internal double BuzzWalkerMultiplier()
        {
            return AtRestaurant && State.Needs.BuzzDay == State.Day ? 1.0 + Balance.Needs.BuzzPerFoodie * State.Needs.FoodieBuzz : 1.0;
        }

        // ---------- midnight and the screens ----------

        private void NeedsMidnight()
        {
            NeedsDay d = new NeedsDay();
            foreach (KeyValuePair<string, int> kv in Stats.NeedServed) d.Served[kv.Key] = kv.Value;
            foreach (KeyValuePair<string, int> kv in Stats.NeedMissed) d.Missed[kv.Key] = kv.Value;
            List<NeedsDay> week = State.Needs.Week;
            week.Add(d);
            while (week.Count > Balance.Needs.HistoryDays) week.RemoveAt(0);
            State.Needs.FoodieBuzz = Math.Min(Balance.Needs.BuzzMax, Stats.HappyFoodies);
            State.Needs.BuzzDay = State.Day + 1;
        }

        /// <summary>Guests with this need served in the last 7 days (today included).</summary>
        public int NeedServedWeek(string needId) { return WeekSum(needId, false); }
        /// <summary>Guests with this need who walked on in the last 7 days (today included).</summary>
        public int NeedMissedWeek(string needId) { return WeekSum(needId, true); }

        private int WeekSum(string needId, bool missed)
        {
            int total = 0, n;
            bool open = Phase == DayPhase.Open;   // at midnight today is already in the week
            List<NeedsDay> week = State.Needs.Week;
            for (int i = Math.Max(0, week.Count - Balance.Needs.HistoryDays + (open ? 1 : 0)); i < week.Count; i++)
            {
                (missed ? week[i].Missed : week[i].Served).TryGetValue(needId, out n);
                total += n;
            }
            if (open && (missed ? Stats.NeedMissed : Stats.NeedServed).TryGetValue(needId, out n)) total += n;
            return total;
        }

        /// <summary>"Vegans walked on 12 times this week. Try: Dal, Spring rolls." for the need missed most; "" when nobody was.</summary>
        public string NeedsHint()
        {
            NeedDef worst = null;
            int most = 0;
            for (int i = 0; i < Needs.All.Length; i++)
            {
                int n = NeedMissedWeek(Needs.All[i].Id);
                if (n > most) { most = n; worst = Needs.All[i]; }
            }
            if (worst == null) return "";
            string text = worst.Plural + " walked on " + most + (most == 1 ? " time" : " times") + " this week.";
            List<string> tries = NeedSuggestions(worst.Id);
            return tries.Count == 0 ? text : text + " Try: " + string.Join(", ", tries.ToArray()) + ".";
        }

        /// <summary>Up to 2 fitting mains you could sell now (owned) or buy as a recipe, cheapest first. Only mains: only they bring guests in.</summary>
        private List<string> NeedSuggestions(string needId)
        {
            List<KeyValuePair<double, string>> l = new List<KeyValuePair<double, string>>();
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef d = Catalog.Items[i];
                bool main = d.Id == Catalog.HotDog || d.Id == Catalog.Fries || (d.Uses != null && d.Kind == "main" && !d.TableOnly && d.Id != Catalog.WagyuBurger);
                if (!main || !Fits(d.Id, needId) || (Sellable(d.Id) && Avail(d.Id) > 0) || WaitsForNoodles(d.Id)) continue;
                double cost = 0;
                if (!OwnsItem(d.Id))
                {
                    UpgradeDef u = d.RequiresUpgrade == null ? null : Catalog.Upgrade(d.RequiresUpgrade);
                    if (u == null || u.Hidden || Owns(u.Id) || (u.NeedsSupplier != null && !SupplierUnlocked(u.NeedsSupplier))) continue;
                    if (d.Machine != null && State.Furniture.MachineCount(d.Machine) == 0) continue;
                    cost = u.Price;
                }
                l.Add(new KeyValuePair<double, string>(cost, d.Name));
            }
            l.Sort((a, b) => a.Key != b.Key ? a.Key.CompareTo(b.Key) : string.CompareOrdinal(a.Value, b.Value));
            List<string> names = new List<string>();
            for (int i = 0; i < l.Count && i < Balance.Needs.HintDishes; i++) names.Add(l[i].Value);
            return names;
        }

        /// <summary>"Needs: 9 served, 6 walked on (4 vegan, 2 milk allergy)." ("" when nobody with a need came).</summary>
        private string NeedsReportLine()
        {
            int served = 0, missed = 0, n;
            List<string> parts = new List<string>();
            for (int i = 0; i < Needs.All.Length; i++)
            {
                if (Stats.NeedServed.TryGetValue(Needs.All[i].Id, out n)) served += n;
                if (Stats.NeedMissed.TryGetValue(Needs.All[i].Id, out n)) { missed += n; parts.Add(n + " " + Needs.All[i].Short); }
            }
            if (served == 0 && missed == 0) return "";
            return "Needs: " + served + " served, " + missed + " walked on" + (parts.Count > 0 ? " (" + string.Join(", ", parts.ToArray()) + ")" : "") + ".";
        }

        /// <summary>Did you serve every one of the six needs today?</summary>
        internal bool ServedEveryNeed
        {
            get
            {
                for (int i = 0; i < Needs.All.Length; i++) if (!Stats.NeedServed.ContainsKey(Needs.All[i].Id)) return false;
                return true;
            }
        }
    }
}
