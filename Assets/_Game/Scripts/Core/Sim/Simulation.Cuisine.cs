using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// Step 3.7 Italian and Mexican food (spec docs/specs/3.7-italian-mexican.md): which dishes can be sold, the 16-slot restaurant menu,
    /// how guests weigh the cuisines, and the "known as" label. The order itself is rolled in ServiceLine.
    /// </summary>
    public sealed partial class Simulation
    {
        // ---------- the menu ----------

        /// <summary>Italian and Mexican items can be switched off the menu, and (step 4.2) the stand's hot dog, burger and fries at a restaurant.</summary>
        public static bool CanSwitchOff(string itemId)
        {
            MenuItemDef d = Catalog.Item(itemId);
            return d != null && ((Array.IndexOf(Catalog.DishCuisines, d.Cuisine) >= 0 && !IsCafeClassic(d)) || IsClassic(itemId) || IsDinerItem(d)
                || itemId == Catalog.WagyuBurger || itemId == Catalog.CraftSoda)
                && (!OwnDishState.IsOwnId(itemId) || Array.Exists(Catalog.Items, x => x.Id == itemId));   // step 6.14: not a dish removed today   // menu pack 2: Filipino too; step 5.2: the imports
        }

        /// <summary>Menu pack 9: coffee, iced coffee and the cocoas are Caf\u00e9 drinks from before Caf\u00e9 food. They stay always on the menu.</summary>
        private static bool IsCafeClassic(MenuItemDef d) { return d.Cuisine == Catalog.Cafe && !d.RestaurantOnly; }

        /// <summary>Menu pack 10: American diner food and the float: American, restaurant only, and not the imported wagyu burger.</summary>
        internal static bool IsDinerItem(MenuItemDef d) { return d.Cuisine == Catalog.American && d.RestaurantOnly && d.Id != Catalog.WagyuBurger && d.Id != Catalog.CraftSoda; }

        /// <summary>Step 4.2: the stand's own food (hot dog, burger, fries). The stand always sells it; at a restaurant it can be switched off.</summary>
        public static bool IsClassic(string itemId) { return itemId == Catalog.HotDog || itemId == Catalog.Burger || itemId == Catalog.Fries; }

        /// <summary>Off the menu right now. A classic item switched off at a restaurant is on again at the stand (the choice is kept for the restaurant).</summary>
        public bool SwitchedOff(string itemId) { return State.MenuMix.Off.Contains(itemId) && (AtRestaurant || !IsClassic(itemId) || Rules.MaxMenu > 0); }

        /// <summary>Step 4.2: is some other food (a classic item or an Italian or Mexican main) still on the menu?</summary>
        private bool OtherFoodOnMenu(string exceptId)
        {
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef d = Catalog.Items[i];
                if (d.Id == exceptId || !(IsClassic(d.Id) || (d.Uses != null && d.Kind == "main" && !d.TableOnly))) continue;   // menu pack 4: Korean BBQ alone cannot feed the line
                if (OnSale(d.Id)) return true;
            }
            return false;
        }

        /// <summary>Items on sale right now (food and drinks).</summary>
        public int MenuCount
        {
            get { int n = 0; for (int i = 0; i < Catalog.Items.Length; i++) if (OnSale(Catalog.Items[i].Id)) n++; return n; }
        }

        /// <summary>The restaurant menu's size (the stand has no limit in this step).</summary>
        public int MenuSlots { get { return OwnsHere ? Balance.Lot.MenuSlots : Balance.Cuisine.RestaurantSlots + (OwnerHas(OwnerCatalog.Chef4) ? Balance.Owner.ExtraSlots : 0); } }   // step 5.4: no limit in your own building; step 5B.1

        /// <summary>Why this item cannot be switched on or off (null = it can).</summary>
        public string OnMenuBlockReason(string itemId, bool on)
        {
            if (Phase == DayPhase.GameOver) return "The game is over.";
            if (!CanSwitchOff(itemId)) return "This item is always on the menu.";
            if (on && Rules.MaxMenu > 0 && SwitchedOff(itemId) && !Catalog.Item(itemId).IsDrink && FoodsOnMenu >= Rules.MaxMenu)   // step 7.3
                return RulesSay + " " + Rules.MaxMenu + (Rules.MaxMenu == 1 ? " food" : " foods") + " on the menu. Take one off first.";
            if (IsClassic(itemId) && !AtRestaurant && Rules.MaxMenu == 0) return "Only at a restaurant. The stand always sells its hot dogs, burgers and fries.";   // step 4.2
            MenuItemDef fd = Catalog.Item(itemId);
            bool food = IsClassic(itemId) || (fd.Uses != null && fd.Kind == "main" && !fd.TableOnly);
            if (!on && food && OnSale(itemId) && !OtherFoodOnMenu(itemId)) return "Keep at least one food on the menu.";
            if (on && SwitchedOff(itemId) && AtRestaurant && OwnsItem(itemId) && MenuCount >= MenuSlots)
                return "Menu is full (" + MenuCount + " / " + MenuSlots + "). Take something off first.";
            return null;
        }

        public bool SetOnMenu(string itemId, bool on)
        {
            if (OnMenuBlockReason(itemId, on) != null) return false;
            if (on) State.MenuMix.Off.Remove(itemId);
            else if (!SwitchedOff(itemId)) State.MenuMix.Off.Add(itemId);
            return true;
        }

        /// <summary>
        /// menu pack 7: a stock pot bought before Vietnamese food now holds phở too. If that makes the menu fuller than it can be
        /// (after a load or a move), phở starts off; the player's own dishes are never switched off.
        /// With brisket in stock the player already cooks phở (a seasonal drink can also overfill the menu), so it stays.
        /// </summary>
        private void FitOldPot() { if (AtRestaurant && MenuCount > MenuSlots && OnSale(Catalog.Pho) && State.Stock.Qty(Catalog.BeefBrisket) == 0) State.MenuMix.Off.Add(Catalog.Pho); }

        /// <summary>
        /// menu pack 11: udon comes with machines a Japanese kitchen may already have. It is not on the menu until udon noodles have
        /// been on the shelf once (an empty shelf remembers what they cost), so an older game plays as before.
        /// </summary>
        public bool WaitsForNoodles(string itemId)
        {
            if (itemId != Catalog.Udon) return WaitsForCityGoods(Catalog.Item(itemId));   // step 9.3
            StockEntry e = State.Stock.Get(Catalog.UdonNoodles);
            return e.Qty == 0 && e.AvgCost <= 0;
        }

        /// <summary>menu pack 11: the first udon noodles have arrived. If udon does not fit on the menu it starts off.</summary>
        private void FitUdon()
        {
            if (!AtRestaurant || !OnSale(Catalog.Udon)) return;
            if (MenuCount <= MenuSlots && (Rules.MaxMenu == 0 || FoodsOnMenu <= Rules.MaxMenu)) return;   // step 7.3: a challenge's food limit too
            State.MenuMix.Off.Add(Catalog.Udon);
            Events.RaiseNotice("Menu is full: " + Catalog.Item(Catalog.Udon).Name + " starts off the menu. Switch it on in Food, Prices.");
        }

        private HashSet<string> SellableSet()
        {
            HashSet<string> s = new HashSet<string>();
            for (int i = 0; i < Catalog.Items.Length; i++) if (OnSale(Catalog.Items[i].Id)) s.Add(Catalog.Items[i].Id);
            return s;
        }

        /// <summary>A machine or recipe added dishes: the ones that do not fit on a full menu start off (the last in table order first).</summary>
        private void FitNewItems(HashSet<string> before)
        {
            if (!AtRestaurant) return;
            List<string> names = new List<string>();
            int count = MenuCount;
            for (int i = Catalog.Items.Length - 1; i >= 0 && count > MenuSlots; i--)
            {
                string id = Catalog.Items[i].Id;
                if (before.Contains(id) || !CanSwitchOff(id) || IsClassic(id) || !OnSale(id)) continue;   // step 4.2: never auto-switch the classic food off
                State.MenuMix.Off.Add(id);
                names.Insert(0, Catalog.Items[i].Name);
                count--;
            }
            if (names.Count > 0)
                Events.RaiseNotice("Menu is full: " + string.Join(", ", names.ToArray()) + (names.Count == 1 ? " starts" : " start") + " off the menu. Switch " + (names.Count == 1 ? "it" : "them") + " on in Food, Prices.");
        }

        // ---------- what guests choose between ----------

        /// <summary>Italian or Mexican mains that are on the menu and whose ingredients are all in stock.</summary>
        internal List<MenuItemDef> AvailableMains(string cuisine)
        {
            List<MenuItemDef> l = AvailableDishes(cuisine, "main");
            if (cuisine == Catalog.American) l.RemoveAll(d => !IsDinerItem(d));   // menu pack 10: the wagyu burger has its own path (step 5.2)
            return l;
        }

        // ---------- the diner (menu pack 10) ----------

        private const uint DinerSalt = 0x44494E45u;

        /// <summary>How often an American guest orders from the diner menu: 0.2 a diner main on sale (at most 0.45), less when they are dear.</summary>
        public double DinerChance()
        {
            List<MenuItemDef> mains = AvailableMains(Catalog.American);
            if (mains.Count == 0) return 0.0;
            double factor = 0;
            for (int i = 0; i < mains.Count; i++) factor += DishPriceFactor(mains[i]);
            return Math.Min(Balance.Cuisine.DinerChanceCap, Balance.Cuisine.DinerChancePerMain * mains.Count) * Math.Min(1.0, factor / mains.Count);
        }

        /// <summary>
        /// Does this American guest order from the diner menu? Never without a diner main (and no die). Always when there is no classic
        /// food for them. Otherwise the guest's own die, so the main Rng is not touched.
        /// </summary>
        internal bool DinerTurn(int guestId, bool wagyu)
        {
            if (AvailableMains(Catalog.American).Count == 0) return false;
            if (!ClassicFoodLeft() && !wagyu) return true;
            uint seed;
            unchecked { seed = _tasteSeed ^ ((uint)State.Day * 0x9E3779B1u) ^ ((uint)guestId * 0x85EBCA6Bu) ^ DinerSalt; }
            Rng r = new Rng(seed);
            r.NextUInt();
            return r.Chance(DinerChance());
        }

        /// <summary>Menu pack 10: pancakes are breakfast food: wanted more than the other diner mains until 11:00.</summary>
        internal double PancakeWeight(string itemId)
        {
            return itemId == Catalog.Pancakes && State.Clock.Hour < Balance.Cuisine.PancakeUntilHour ? Balance.Cuisine.PancakeMorningWeight : 1.0;
        }

        /// <summary>Menu pack 1: dishes of this cuisine and kind ("main", "side", "dessert") that are on the menu and whose ingredients are all in stock, in table order.</summary>
        internal List<MenuItemDef> AvailableDishes(string cuisine, string kind) { return DishesLeft(cuisine, kind, false); }

        /// <summary>Menu pack 4: mains that only a group sitting at a table can order (Korean BBQ), on the menu and in stock. They come on top of <see cref="AvailableMains"/>.</summary>
        internal List<MenuItemDef> AvailableTableMains(string cuisine) { return DishesLeft(cuisine, "main", true); }

        private List<MenuItemDef> DishesLeft(string cuisine, string kind, bool tableOnly)
        {
            List<MenuItemDef> l = new List<MenuItemDef>();
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef d = Catalog.Items[i];
                bool here = d.Cuisine == Catalog.Chef ? !tableOnly : d.TableOnly == tableOnly;   // step 5.3: every Chef dish is for tables: listed once, with the rest
                if (d.Uses != null && d.Kind == kind && here && d.Cuisine == cuisine && Sellable(d.Id) && Avail(d.Id) > 0) l.Add(d);
            }
            return l;
        }

        /// <summary>Is there an Italian or Mexican main to sell right now? (Never at the stand.)</summary>
        public bool NewMainLeft()
        {
            if (!AtRestaurant) return false;
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef d = Catalog.Items[i];
                if (d.Uses != null && d.Kind == "main" && !d.TableOnly && d.Id != Catalog.WagyuBurger   // step 5.2: a burger, not a new main
                    && Sellable(d.Id) && Avail(d.Id) > 0) return true;
            }
            return false;
        }

        private double CuisinePriceFactor(double fair, double price)
        {
            double f = Math.Pow(fair / price, Balance.Cuisine.PriceExponent * HerePlace.PriceSense);
            return Math.Max(Balance.Cuisine.PriceFactorMin, Math.Min(Balance.Cuisine.PriceFactorMax, f));
        }

        internal double DishPriceFactor(MenuItemDef d) { return CuisinePriceFactor(Pricing.Fair(d.Id), GuestPrice(d.Id)); }   // step 5.3: as guests feel it

        public bool IsFanCuisine(string cuisine) { return Array.IndexOf(HerePlace.Fans, cuisine) >= 0; }

        /// <summary>Your price for this item compared with its fair price (1 = fair).</summary>
        private double PriceRatio(string itemId) { return FeltRatio(State.Prices.Get(itemId) / Pricing.Fair(itemId)); }   // step 5.3: as guests feel it

        /// <summary>Step 4.9: the hot dog price guests judge the classic food by. With the hot dog off the menu it is the burger's price level (or the fries'), written as a hot dog price.</summary>
        private double ClassicPrice()
        {
            if (!SwitchedOff(Catalog.HotDog)) return GuestPrice(Catalog.HotDog);   // step 5.3
            string stand = OnSale(Catalog.Burger) ? Catalog.Burger : OnSale(Catalog.Fries) ? Catalog.Fries : null;
            return stand == null ? Pricing.Fair(Catalog.HotDog) : Pricing.Fair(Catalog.HotDog) * PriceRatio(stand);
        }

        /// <summary>Step 4.9: the hot dog price passersby judge the whole place by. With the hot dog off the menu it is the average price level of the mains you do sell (burger and restaurant mains; fries if there is no main), written as a hot dog price.</summary>
        internal double PriceSenseDog()
        {
            if (!SwitchedOff(Catalog.HotDog)) return GuestPrice(Catalog.HotDog);   // step 5.3
            double sum = 0;
            int n = 0;
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef d = Catalog.Items[i];
                if (d.Id != Catalog.Burger && (d.Uses == null || d.Kind != "main")) continue;
                if (!OnSale(d.Id)) continue;
                sum += PriceRatio(d.Id);
                n++;
            }
            return n == 0 ? ClassicPrice() : Pricing.Fair(Catalog.HotDog) * sum / n;
        }

        /// <summary>How likely a guest is to want this cuisine now (0 when it has no main to sell).</summary>
        public double CuisineWeight(string cuisine)
        {
            int band = Demand.CraveIndex(State.Clock.Hour);
            double w;
            if (cuisine == Catalog.American && ClassicFoodLeft())
            {
                w = Balance.Cuisine.AppealAmerican * CuisinePriceFactor(Pricing.Fair(Catalog.HotDog), ClassicPrice());   // step 4.9: the hot dog only while it is on the menu
            }
            else
            {
                List<MenuItemDef> mains = AvailableMains(cuisine);
                if (mains.Count == 0) return 0.0;   // menu pack 10: American without classic food lives on its diner mains
                double fair = 0, price = 0;
                for (int i = 0; i < mains.Count; i++) { fair += Pricing.Fair(mains[i].Id); price += GuestPrice(mains[i].Id); }
                w = (cuisine == Catalog.American ? Balance.Cuisine.AppealAmerican : AppealHere(cuisine, mains) * Crave(cuisine)[band]) * CuisinePriceFactor(fair / mains.Count, price / mains.Count);
                if (cuisine == Catalog.Filipino) { double silog = 0; for (int i = 0; i < mains.Count; i++) silog += SilogWeight(mains[i].Id); w *= silog / mains.Count; }   // menu pack 2: more in the early morning, a little less later
                if (cuisine == Catalog.Filipino && Season == Season.Winter) w *= Balance.Cuisine.FilipinoWinterWeight;   // menu pack 2: Christmas season
                if (cuisine == Catalog.Chinese && DimSumCartsNow) w *= Balance.Cuisine.DimSumWeekendWeight;           // menu pack 3: weekend dim sum carts
                if (cuisine == Catalog.Japanese && (Raining || Season == Season.Winter)) w *= Balance.Cuisine.JapaneseWetWinterWeight;   // step 4.7: ramen weather
                if (cuisine == Catalog.Thai && Season == Season.Summer) w *= Balance.Cuisine.ThaiSummerWeight;       // menu pack 6: cold tea weather
                if (cuisine == Catalog.Thai && SpiceRangeOn) w *= Balance.Spice.RangeWeight;                        // menu pack 6: something for everyone
                if (cuisine == Catalog.Cafe && BrunchNow) w *= Balance.Cuisine.BrunchWeight;                        // menu pack 9: weekend brunch
            }
            if (State.TodayEvent.CuisineBoostId == cuisine) w *= State.TodayEvent.CuisineBoost;   // step 4.5: Lunar New Year
            return IsFanCuisine(cuisine) ? w * Balance.Cuisine.FanWeight : w;
        }

        /// <summary>Menu pack 2: silog is breakfast food: tapsilog (and longsilog, menu pack 13) is wanted much more from 06 to 10 and less after that. 1 for every other dish.</summary>
        internal double SilogWeight(string itemId)
        {
            if (itemId != Catalog.Tapsilog && itemId != Catalog.Longsilog) return 1.0;
            return Demand.CraveIndex(State.Clock.Hour) == 0 ? Balance.Cuisine.SilogMorningWeight : Balance.Cuisine.SilogLaterWeight;
        }

        /// <summary>Menu pack 2: extra passersby from 06 to 10 while a silog is on the menu and in stock. Two silogs bring no more than one.</summary>
        private double SilogWalkerMultiplier()
        {
            return Demand.CraveIndex(State.Clock.Hour) == 0 && AtRestaurant && (SilogReady(Catalog.Tapsilog) || SilogReady(Catalog.Longsilog)) ? Balance.Cuisine.SilogMorningWalkers : 1.0;
        }

        private bool SilogReady(string id) { return Sellable(id) && Avail(id) > 0; }

        /// <summary>
        /// Menu pack 13: bibingka leaves the menu count outside winter. When winter comes back and the menu has no place for it, it starts off.
        /// The same when you move into a restaurant you left before winter.
        /// </summary>
        private void FitWinterDishes(bool movedIn = false)
        {
            if (!AtRestaurant || (DayOfSeason != 1 && !movedIn) || Season != Season.Winter || !OnSale(Catalog.Bibingka)) return;
            if (MenuCount <= MenuSlots && (Rules.MaxMenu == 0 || FoodsOnMenu <= Rules.MaxMenu)) return;
            State.MenuMix.Off.Add(Catalog.Bibingka);
            Events.RaiseNotice("Menu is full: " + Catalog.Item(Catalog.Bibingka).Name + " starts off the menu. Switch it on in Food, Prices.");
        }

        private static double Appeal(string cuisine)
        {
            if (cuisine == Catalog.Italian) return Balance.Cuisine.AppealItalian;
            if (cuisine == Catalog.Mexican) return Balance.Cuisine.AppealMexican;
            if (cuisine == Catalog.Filipino) return Balance.Cuisine.AppealFilipino;
            if (cuisine == Catalog.Chinese) return Balance.Cuisine.AppealChinese;
            if (cuisine == Catalog.Korean) return Balance.Cuisine.AppealKorean;
            if (cuisine == Catalog.Japanese) return Balance.Cuisine.AppealJapanese;   // step 4.7
            if (cuisine == Catalog.Pub) return Balance.Cuisine.AppealPub;   // step 4.8
            if (cuisine == Catalog.Thai) return Balance.Cuisine.AppealThai;   // menu pack 6
            if (cuisine == Catalog.Vietnamese) return Balance.Cuisine.AppealVietnamese;   // menu pack 7
            if (cuisine == Catalog.Mideast) return Balance.Cuisine.AppealMideast;   // menu pack 8
            if (cuisine == Catalog.Chef) return Balance.Chef.Appeal;   // step 5.3
            if (cuisine == Catalog.Cafe) return Balance.Cuisine.AppealCafe;   // menu pack 9
            if (cuisine == Catalog.Local) return Balance.World.LocalAway;   // step 9.3: see AppealHere
            return Balance.Cuisine.AppealIndian;
        }

        private static double[] Crave(string cuisine)
        {
            if (cuisine == Catalog.Italian) return Balance.Cuisine.CraveItalian;
            if (cuisine == Catalog.Mexican) return Balance.Cuisine.CraveMexican;
            if (cuisine == Catalog.Filipino) return Balance.Cuisine.CraveFilipino;
            if (cuisine == Catalog.Chinese) return Balance.Cuisine.CraveChinese;
            if (cuisine == Catalog.Korean) return Balance.Cuisine.CraveKorean;
            if (cuisine == Catalog.Japanese) return Balance.Cuisine.CraveJapanese;   // step 4.7
            if (cuisine == Catalog.Pub) return Balance.Cuisine.CravePub;   // step 4.8
            if (cuisine == Catalog.Thai) return Balance.Cuisine.CraveThai;   // menu pack 6
            if (cuisine == Catalog.Vietnamese) return Balance.Cuisine.CraveVietnamese;   // menu pack 7
            if (cuisine == Catalog.Mideast) return Balance.Cuisine.CraveMideast;   // menu pack 8
            if (cuisine == Catalog.Chef) return Balance.Chef.Crave;   // step 5.3
            if (cuisine == Catalog.Cafe) return Balance.Cuisine.CraveCafe;   // menu pack 9
            if (cuisine == Catalog.Local) return LocalCrave;
            return Balance.Cuisine.CraveIndian;
        }

        /// <summary>Menu pack 3: weekend dim sum. On a weekend lunch or afternoon, with the dim sum basket on sale and a waiter on shift to push the carts, Chinese is wanted more.</summary>
        public bool DimSumCartsNow
        {
            get
            {
                if (!AtRestaurant || !Demand.IsWeekend(State.Day)) return false;
                int band = Demand.CraveIndex(State.Clock.Hour);
                if (band != 1 && band != 2) return false;
                return Sellable(Catalog.DimSum) && State.Staff.AnyWaiterAt((int)State.Clock.Hour);
            }
        }

        /// <summary>Menu pack 9: weekend brunch. A weekend morning or lunch with 2 or more Caf\u00e9 mains or Pancakes (menu pack 10) on sale.</summary>
        public bool BrunchNow
        {
            get
            {
                if (!AtRestaurant || !Demand.IsWeekend(State.Day) || Demand.CraveIndex(State.Clock.Hour) > 1) return false;
                int n = 0;
                for (int i = 0; i < Catalog.Items.Length; i++)
                {
                    MenuItemDef d = Catalog.Items[i];
                    if (((d.Cuisine == Catalog.Cafe && d.Uses != null && d.Kind == "main") || d.Id == Catalog.Pancakes) && Sellable(d.Id)) n++;
                }
                return n >= Balance.Cuisine.BrunchDishes;
            }
        }

        // ---------- known as ----------

        public string KnownAsLabel { get { return State.MenuMix.Label; } }
        /// <summary>"Tex-Mex Grill", or "" while you are not known for anything.</summary>
        public string KnownAsName { get { return State.MenuMix.Name; } }

        /// <summary>Share (0-1) of the last 7 days' counted sales that were this cuisine.</summary>
        public double CuisineShare(string cuisine)
        {
            int[] t = State.MenuMix.Totals();
            int total = 0;
            for (int i = 0; i < t.Length; i++) total += t[i];
            int c = Catalog.CuisineIndex(cuisine);
            return total == 0 || c < 0 ? 0.0 : (double)t[c] / total;
        }

        public int CountedSales { get { int n = 0; foreach (int x in State.MenuMix.Totals()) n += x; return n; } }

        /// <summary>Cuisine indexes, the best seller first (ties keep the table order).</summary>
        private static List<int> Ranked(int[] totals)
        {
            List<int> order = new List<int>();
            for (int i = 0; i < totals.Length; i++)
            {
                int at = 0;
                while (at < order.Count && totals[order[at]] >= totals[i]) at++;
                order.Insert(at, i);
            }
            return order;
        }

        private static string PairLabel(string a, string b, out string name)
        {
            Func<string, string, bool> is2 = (x, y) => (a == x && b == y) || (a == y && b == x);
            if (is2(Catalog.American, Catalog.Cafe)) { name = "Diner"; return MenuMixState.Diner; }
            if (is2(Catalog.American, Catalog.Mexican)) { name = "Tex-Mex Grill"; return MenuMixState.TexMex; }
            if (is2(Catalog.Cafe, Catalog.Italian)) { name = "Italian Caf\u00e9"; return MenuMixState.ItalianCafe; }
            if (is2(Catalog.American, Catalog.Filipino)) { name = "Pinoy Diner"; return MenuMixState.PinoyDiner; }   // menu pack 2
            if (is2(Catalog.Cafe, Catalog.Chinese)) { name = "Tea House"; return MenuMixState.TeaHouse; }           // menu pack 3
            if (is2(Catalog.American, Catalog.Korean)) { name = "K-Town Grill"; return MenuMixState.KTown; }        // menu pack 4
            if (is2(Catalog.Cafe, Catalog.Indian)) { name = "Chai House"; return MenuMixState.ChaiHouse; }          // menu pack 5
            if (is2(Catalog.American, Catalog.Pub)) { name = "Sports Bar"; return MenuMixState.SportsBar; }          // step 4.8
            if (is2(Catalog.Italian, Catalog.Pub)) { name = "Pizza Pub"; return MenuMixState.PizzaPub; }
            if (is2(Catalog.Mexican, Catalog.Pub)) { name = "Cantina"; return MenuMixState.Cantina; }
            if (is2(Catalog.Korean, Catalog.Pub)) { name = "Chimaek Bar"; return MenuMixState.ChimaekBar; }
            if (is2(Catalog.Chinese, Catalog.Thai)) { name = "Wok House"; return MenuMixState.WokHouse; }            // menu pack 6
            if (is2(Catalog.Cafe, Catalog.Vietnamese)) { name = "Saigon Caf\u00e9"; return MenuMixState.SaigonCafe; }   // menu pack 7
            if (is2(Catalog.Cafe, Catalog.Chef)) { name = "Caf\u00e9 Bistro"; return MenuMixState.CafeBistro; }   // step 5.3
            if (is2(Catalog.American, Catalog.Mideast)) { name = "Late-Night Grill"; return MenuMixState.LateNight; }   // menu pack 8
            name = "";
            return null;
        }

        /// <summary>Two cuisines that do not go together: Italian and Mexican, (step 4.7) Japanese with American, Italian or Mexican, and (step 4.8) Café with Pub.</summary>
        private static bool Clashes(string a, string b)
        {
            Func<string, string, bool> is2 = (x, y) => (a == x && b == y) || (a == y && b == x);
            return is2(Catalog.Italian, Catalog.Mexican) || is2(Catalog.Japanese, Catalog.American) || is2(Catalog.Japanese, Catalog.Italian) || is2(Catalog.Japanese, Catalog.Mexican) || is2(Catalog.Cafe, Catalog.Pub);
        }

        /// <summary>"Italian and Mexican", or any other clashing pair by name (the top two by share).</summary>
        private string ClashingNames()
        {
            List<int> order = Ranked(State.MenuMix.Totals());
            string first = Catalog.Cuisines[order[0]], second = Catalog.Cuisines[order[1]];
            bool italMex = (first == Catalog.Italian && second == Catalog.Mexican) || (first == Catalog.Mexican && second == Catalog.Italian);
            return Clashes(first, second) && !italMex ? Catalog.CuisineName(first) + " and " + Catalog.CuisineName(second) : "Italian and Mexican";   // step 4.8
        }

        /// <summary>The label these 7-day totals give ("" with fewer than 30 sales).</summary>
        private static string LabelFor(int[] t, out string name)
        {
            name = "";
            int total = 0;
            for (int i = 0; i < t.Length; i++) total += t[i];
            if (total < Balance.Cuisine.MinSales) return "";
            List<int> order = Ranked(t);
            string first = Catalog.Cuisines[order[0]], second = Catalog.Cuisines[order[1]];
            double a = (double)t[order[0]] / total, b = (double)t[order[1]] / total;
            const double e = 1e-9;
            if (a >= Balance.Cuisine.SpecialistShare - e) { name = Catalog.CuisineName(first) + " Specialist"; return MenuMixState.SpecialistPrefix + first; }
            if (a + b >= Balance.Cuisine.PairShare - e)
            {
                string pair = PairLabel(first, second, out name);
                if (pair != null) return pair;
            }
            int counting = 0;
            for (int i = 0; i < t.Length; i++) if ((double)t[i] / total >= Balance.Cuisine.CountShare - e) counting++;
            if (counting >= Balance.Cuisine.FoodCourtCuisines) { name = "Food Court"; return MenuMixState.FoodCourt; }
            name = "Neighbourhood Eatery";
            bool poor = b >= Balance.Cuisine.CountShare - e && Clashes(first, second);
            return poor ? MenuMixState.MixedPoor : MenuMixState.Mixed;
        }

        /// <summary>Midnight: today's counts join the 7-day ring and the label is worked out. Returns the new name when it changed, else "".</summary>
        private string CuisineMidnight()
        {
            MenuMixState m = State.MenuMix;
            m.Days.Add(new Dictionary<string, int>(Stats.CuisineSold));
            while (m.Days.Count > Balance.Cuisine.MixDays) m.Days.RemoveAt(0);
            string old = m.Name, name = "", label = "";
            if (State.UnlockChapters >= Balance.Cuisine.LabelChapter) label = LabelFor(m.Totals(), out name);
            EarnedMidnight(ref label, ref name);   // step 5.3: Bistro and Fine dining replace the normal label
            SpecialMidnight();                     // step 5.3: Sunday night brings new offers
            m.Label = label;
            m.Name = name;
            return name != old ? name : "";
        }

        private bool IsSpecialist { get { return State.MenuMix.Label.StartsWith(MenuMixState.SpecialistPrefix, StringComparison.Ordinal); } }
        private bool IsGoodPair { get { return MenuMixState.IsGoodPair(State.MenuMix.Label); } }

        internal double LabelStopMultiplier()
        {
            if (State.MenuMix.Label == MenuMixState.Bistro) return Balance.Chef.BistroStop;   // step 5.3
            if (State.MenuMix.Label == MenuMixState.FineDining) return Balance.Chef.FineStop;
            if (IsSpecialist)
                return Balance.Cuisine.SpecialistStop * (IsFanCuisine(State.MenuMix.Label.Substring(MenuMixState.SpecialistPrefix.Length)) ? Balance.Cuisine.SpecialistFanStop : 1.0);
            if (IsGoodPair) return Balance.Cuisine.PairStop;
            return State.MenuMix.Label == MenuMixState.FoodCourt ? Balance.Cuisine.FoodCourtStop : 1.0;
        }

        internal double LabelWalkerMultiplier() { return IsSpecialist ? Balance.Cuisine.SpecialistWalkers : 1.0; }

        internal double LabelRatingBonus
        {
            get
            {
                if (State.MenuMix.Label == MenuMixState.Bistro) return Balance.Chef.BistroRating;   // step 5.3
                if (State.MenuMix.Label == MenuMixState.FineDining) return Balance.Chef.FineRating;
                if (IsSpecialist) return Balance.Cuisine.SpecialistRating;
                if (IsGoodPair) return Balance.Cuisine.PairRating;
                if (State.MenuMix.Label == MenuMixState.MixedPoor) return Balance.Cuisine.PoorPairRating;
                return State.MenuMix.Label == MenuMixState.FoodCourt ? Balance.Cuisine.FoodCourtRating : 0.0;
            }
        }

        /// <summary>The cook step is this many times longer while you are a "Food Court" (1 otherwise).</summary>
        public double FoodCourtPenalty
        {
            get
            {
                if (State.MenuMix.Label != MenuMixState.FoodCourt) return 1.0;
                int n = 0;
                for (int i = 0; i < Catalog.Cuisines.Length; i++) if (CuisineShare(Catalog.Cuisines[i]) >= Balance.Cuisine.CountShare - 1e-9) n++;
                return 1.0 + Balance.Cuisine.FoodCourtCookPenalty * Math.Max(0, n - 2);
            }
        }

        // ---------- texts ----------

        /// <summary>"American 52%, Mexican 41%, Café 7%", the best seller first; "" with no sales.</summary>
        public string CuisineShareText()
        {
            int[] t = State.MenuMix.Totals();
            List<string> parts = new List<string>();
            foreach (int i in Ranked(t)) if (t[i] > 0) parts.Add(Catalog.CuisineNames[i] + " " + Percent(CuisineShare(Catalog.Cuisines[i])) + "%");
            return string.Join(", ", parts.ToArray());
        }

        private static int Percent(double share) { return (int)Math.Round(share * 100.0, MidpointRounding.AwayFromZero); }

        /// <summary>What the current label does, for the top bar tooltip and the Menu window.</summary>
        public string KnownAsEffectText()
        {
            if (MenuMixState.IsEarned(State.MenuMix.Label)) return EarnedEffectText(State.MenuMix.Label);   // step 5.3
            if (IsSpecialist) return "More passersby stop and walk by, ratings +" + Stars(Balance.Cuisine.SpecialistRating) + ".";
            if (IsGoodPair) return "More passersby stop, ratings +" + Stars(Balance.Cuisine.PairRating) + ".";
            if (State.MenuMix.Label == MenuMixState.FoodCourt) return "Fewer passersby stop, ratings " + Stars(Balance.Cuisine.FoodCourtRating) + ", cooking is slower.";
            if (State.MenuMix.Label == MenuMixState.MixedPoor) return ClashingNames() + " clash: ratings " + Stars(Balance.Cuisine.PoorPairRating) + ".";
            return State.MenuMix.Label == MenuMixState.Mixed ? "No bonus and no penalty." : "";
        }

        private static string Stars(double v) { return v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture); }

        /// <summary>One line on what would change the label.</summary>
        public string KnownAsHint()
        {
            if (State.UnlockChapters < Balance.Cuisine.LabelChapter) return "Labels start once Chapter " + Balance.Cuisine.LabelChapter + " is done.";
            int total = CountedSales;
            if (total < Balance.Cuisine.MinSales) return "Too new to be known for anything (" + total + " / " + Balance.Cuisine.MinSales + " sales).";
            if (State.MenuMix.Label.Length == 0) return "Your label is worked out at midnight.";
            if (MenuMixState.IsEarned(State.MenuMix.Label)) return "Keep every rule to stay " + MenuMixState.WithArticle(State.MenuMix.Name) + ". See Food, Known as.";   // step 5.3
            List<int> order = Ranked(State.MenuMix.Totals());
            string first = Catalog.Cuisines[order[0]];
            if (IsSpecialist) return "Keep " + Catalog.CuisineName(first) + " at " + Percent(Balance.Cuisine.SpecialistShare) + "% of sales or more to stay a specialist.";
            // the good pair that is closest to 80%
            string bestName = null, lag = null;
            double best = 0;
            for (int i = 0; i < Catalog.Cuisines.Length; i++)
                for (int k = i + 1; k < Catalog.Cuisines.Length; k++)
                {
                    string name, a = Catalog.Cuisines[i], b = Catalog.Cuisines[k];
                    double sa = CuisineShare(a), sb = CuisineShare(b);
                    if (PairLabel(a, b, out name) == null || sa + sb <= best) continue;
                    best = sa + sb; bestName = name; lag = sa <= sb ? a : b;
                }
            if (!IsGoodPair && bestName != null && best < Balance.Cuisine.PairShare)
                return "Sell " + Math.Max(1, (int)Math.Ceiling((Balance.Cuisine.PairShare - best) * 100.0 - 1e-6)) + "% more " + Catalog.CuisineName(lag) + " to become " + MenuMixState.WithArticle(bestName) + ".";
            return "Sell " + Math.Max(1, (int)Math.Ceiling((Balance.Cuisine.SpecialistShare - CuisineShare(first)) * 100.0 - 1e-6)) + "% more " + Catalog.CuisineName(first) + " to become " + MenuMixState.WithArticle(Catalog.CuisineName(first) + " Specialist") + ".";
        }

        private string KnownAsReportLine()
        {
            return State.MenuMix.Name.Length == 0 ? "" : "Known as: " + State.MenuMix.Name + " (" + CuisineShareText() + ").";
        }

        private int CafeFoodSold()
        {
            int n = 0;
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef d = Catalog.Items[i];
                int sold;
                if (d.Cuisine == Catalog.Cafe && d.RestaurantOnly && Stats.SoldByItem.TryGetValue(d.Id, out sold)) n += sold;
            }
            return n;
        }

        private int DinerSold()
        {
            int n = 0;
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef d = Catalog.Items[i];
                int sold;
                if (IsDinerItem(d) && Stats.SoldByItem.TryGetValue(d.Id, out sold)) n += sold;
            }
            return n;
        }

        private string CuisineSoldLine()
        {
            string[] ids = Catalog.DishCuisines;
            List<string> parts = new List<string>();
            int diner = DinerSold();   // menu pack 10: classic food never made this line
            if (diner > 0) parts.Add(Catalog.CuisineName(Catalog.American) + ": " + diner + " sold.");
            for (int i = 0; i < ids.Length; i++)
            {
                int n;
                if (ids[i] == Catalog.Cafe) n = CafeFoodSold();   // menu pack 9: coffee and cocoa never made this line
                else Stats.CuisineSold.TryGetValue(ids[i], out n);
                if (n > 0) parts.Add(Catalog.CuisineName(ids[i]) + ": " + n + " sold.");
            }
            return string.Join(" ", parts.ToArray());
        }
    }
}
