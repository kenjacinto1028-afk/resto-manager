using System;
using System.Collections.Generic;
using System.Reflection;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for menu pack 13 (Filipino and Chinese, part 2). See docs/specs/packs-9-14-more-dishes.md.</summary>
    internal static partial class Program
    {
        private static readonly string[] Pack13 = { "longsilog", "kare_kare", "ube_cake", "bibingka", "sweet_sour_pork", "wonton_soup", "congee" };
        private static readonly string[] Pack13Recipes = { "longsilog_recipe", "kare_kare_recipe", "ube_cake_recipe", "bibingka_recipe", "sweet_sour_pork_recipe", "wonton_soup_recipe", "congee_recipe" };
        private static readonly string[] Pack13Packs = { "sarisari_longganisa", "sarisari_bibingka", "sarisari_ube_cake", "asian_sweet_sour" };
        private static readonly string[] Pack13Filipino = { "longsilog", "kare_kare", "ube_cake", "bibingka" };
        private const int P13Spring = 2, P13LastAutumn = 42, P13Winter = 44, P13Holiday = 52;

        private static void CheckPack13()
        {
            CheckPack13Catalogue();
            CheckPack13Gates();
            CheckPack13Orders();
            CheckPack13Silog();
            CheckPack13Bibingka();
            CheckPack13Congee();
            CheckPack13Cooking();
            CheckPack13OwnDish();
            CheckPack13Save();
        }

        private static void CheckPack13Catalogue()
        {
            string[] names = { "Longsilog", "Kare-kare", "Ube cake", "Bibingka", "Sweet and sour pork", "Wonton soup", "Congee" };
            double[] price = { 8, 12, 5, 4, 10, 9, 4 }, lo = { 2.5, 4, 1.5, 1.5, 3.5, 3, 1.5 }, hi = { 20, 30, 12.5, 10, 25, 22.5, 10 }, recipe = { 120, 180, 80, 80, 130, 120, 60 };
            string[] kind = { "main", "main", "dessert", "dessert", "main", "main", "side" };
            string[] machine = { "wok", "wok", null, "oven", "wok", "bamboo", null };
            string[] uses = { "longganisa,jasmine_rice,eggs", "stewing_beef,peanut_sauce,bok_choy,jasmine_rice", "ube_cake_box", "bibingka_mix,coconut_milk", "pork_belly,sweet_sour,jasmine_rice", "wonton_wrappers,pork_belly,bok_choy", "jasmine_rice,eggs" };
            string bad = "";
            for (int i = 0; i < Pack13.Length; i++)
            {
                MenuItemDef d = Catalog.Item(Pack13[i]);
                if (d == null) { bad += Pack13[i] + " missing "; continue; }
                bool filipino = Array.IndexOf(Pack13Filipino, d.Id) >= 0;
                if (d.Name != names[i] || d.Cuisine != (filipino ? Catalog.Filipino : Catalog.Chinese) || !d.RestaurantOnly || d.TableOnly || d.Spicy || d.Kind != kind[i] || d.Vegetarian || d.IsDrink || !Simulation.CanSwitchOff(d.Id)) bad += d.Id + " flags ";
                if (d.DefaultPrice != price[i] || d.MinPrice != lo[i] || d.MaxPrice != hi[i]) bad += d.Id + " price ";
                if (d.Machine != machine[i] || d.AlsoNeeds != null || d.OnlyIn != (d.Id == "bibingka" ? Season.Winter : (Season?)null)) bad += d.Id + " machine or season ";
                if (string.Join(",", d.Uses ?? new string[0]) != uses[i]) bad += d.Id + " uses ";
                UpgradeDef u = Catalog.Upgrade(d.RequiresUpgrade);
                if (u == null || u.Id != Pack13Recipes[i] || !u.IsRecipe || u.Price != recipe[i] || u.NeedsSupplier != (filipino ? Catalog.SupSariSari : Catalog.SupAsian) || !u.NeedsRestaurant || u.NeedsSupplierLevel != 0) bad += d.Id + " recipe ";
                double cost = 0;
                foreach (string ing in d.Uses ?? new string[0])
                {
                    double best = double.MaxValue;
                    foreach (ProductDef p in Catalog.Products) if (p.ItemId == ing) best = Math.Min(best, p.PackPrice / p.Portions);
                    if (best == double.MaxValue) bad += d.Id + " " + ing + " not sold ";
                    else cost += best;
                }
                if (cost < 0.10 * d.DefaultPrice || cost > 0.40 * d.DefaultPrice) bad += d.Id + " food cost " + F(cost) + " ";
            }
            Check("Menu pack 13: the 7 Filipino and Chinese dishes with their names, prices, ingredients, machines and recipes at a fair food cost", bad == "", bad);

            int[] portions = { 20, 24, 12, 30 };
            double[] cash = { 20, 16, 16, 10 };
            string[] from = { Catalog.SupSariSari, Catalog.SupSariSari, Catalog.SupSariSari, Catalog.SupAsian };
            string[] groups = { "D", "H", "E", "G" };
            string[] market = { "meat", "grain", "dairy", "steady" };
            bad = "";
            for (int i = 0; i < Pack13Packs.Length; i++)
            {
                ProductDef p = Catalog.Product(Pack13Packs[i]);
                if (p == null || p.SupplierId != from[i] || p.Portions != portions[i] || p.PackPrice != cash[i] || p.Quality != 4
                    || p.OnlyIn != (i == 1 ? Season.Winter : (Season?)null)
                    || Catalog.GroupOf(p.ItemId).Id != groups[i] || MarketCatalog.GroupOf(p.ItemId) != market[i]) bad += Pack13Packs[i] + " " + (p == null ? "" : MarketCatalog.GroupOf(p.ItemId)) + " ";
            }
            Check("The four new packs: supplier, portions, price, quality, keeping group and market group (the bibingka mix is a winter delivery)", bad == "", bad);
            Check("Diet flags: longganisa meat, ube cake gluten milk egg, bibingka mix milk egg, sweet and sour sauce none",
                Catalog.Ingredient("longganisa").Has == FoodFlags.Meat && Catalog.Ingredient("ube_cake_box").Has == (FoodFlags.Gluten | FoodFlags.Dairy | FoodFlags.Egg)
                && Catalog.Ingredient("bibingka_mix").Has == (FoodFlags.Dairy | FoodFlags.Egg) && Catalog.Ingredient("sweet_sour").Has == FoodFlags.None, "");
            Check("No pack dish suits a vegetarian main or side; bibingka suits no-gluten, ube cake does not",
                !Simulation.Fits("longsilog", "vegetarian") && !Simulation.Fits("congee", "vegetarian") && !Simulation.Fits("wonton_soup", "vegetarian")
                && Simulation.Fits("bibingka", "gluten") && !Simulation.Fits("ube_cake", "gluten") && !Simulation.Fits("wonton_soup", "gluten") && !Simulation.Fits("bibingka", "dairy"), "");
            int dishes = 0;
            foreach (MenuItemDef d in Catalog.Items) if (d.RestaurantOnly) dishes++;
            Check("153 restaurant items, 104 ingredients, still 19 suppliers and 13 restaurant cuisines",
                dishes == 153 && Catalog.Ingredients.Length == 104 && Catalog.Suppliers.Length == 19 && Catalog.DishCuisines.Length == 13,
                dishes + " " + Catalog.Ingredients.Length + " " + Catalog.Suppliers.Length);
        }

        /// <summary>A restaurant with the pack's Filipino or Chinese half (bamboo, wok, oven), full shelves and no classic food.</summary>
        private static Simulation P13Resto(uint seed, bool filipino, int day = P13Winter)
        {
            Simulation s = IResto(seed, "park");
            if (filipino)
            {
                IMachines(s, "wok", "oven");
                foreach (string id in new[] { Catalog.Margherita, Catalog.PepperoniPizza, Catalog.GarlicBread }) s.SetOnMenu(id, false);
            }
            else
            {
                IMachines(s, "wok", "bamboo");
                foreach (string id in new[] { Catalog.Adobo, Catalog.Pancit, Catalog.Lumpia, Catalog.GarlicRice }) s.SetOnMenu(id, false);
            }
            for (int i = 0; i < Pack13.Length; i++)
                if ((Array.IndexOf(Pack13Filipino, Pack13[i]) >= 0) == filipino && !s.BuyUpgrade(Pack13Recipes[i])) throw new Exception("refused " + Pack13Recipes[i] + " " + s.BuyBlockReason(Pack13Recipes[i]));
            ISupplies(s, 3000);
            foreach (string id in new[] { Catalog.Soda }) s.State.Stock.Receive(id, 3000, 4.0, 1000);
            INoClassicFood(s);
            s.State.Deals.StampOn = false;
            s.State.Day = day;
            s.State.TodayEventId = Catalog.EventQuiet;
            s.State.Weather.On = false;
            s.State.Clock.Minute = 12 * 60;
            return s;
        }

        private static void CheckPack13Gates()
        {
            Simulation stand = CSim(11300);
            stand.State.ChaptersCompleted = 3;
            string bad = "";
            foreach (string u in Pack13Recipes) if (stand.BuyBlockReason(u) != "Only at a restaurant.") bad += u + ": " + stand.BuyBlockReason(u) + " ";
            Check("At the stand all seven new recipes are refused", bad == "", bad);

            Simulation s = IResto(11301);
            IMachines(s, "wok", "oven", "bamboo");
            foreach (string id in Pack13) if (s.Sellable(id) || s.OwnsItem(id)) bad += id + " ";
            Check("The machines alone bring none of the pack: all seven are recipes", bad == "", bad);
            string[] old = { "asian_beef", "asian_peanut_sauce", "asian_coconut_milk" };
            string reps = "";
            foreach (ProductDef p in P7Samples(s)) if (Array.IndexOf(Pack13Packs, p.Id) >= 0 || Array.IndexOf(old, p.Id) >= 0) reps += p.Id + " ";
            Check("Without the pack's dishes no supplier rep hands out its goods (nor stewing beef, peanut sauce or coconut milk)", reps == "", reps);
            s.State.Day = P13Winter;
            reps = "";
            foreach (ProductDef p in P7Samples(s)) if (Array.IndexOf(Pack13Packs, p.Id) >= 0) reps += p.Id + " ";
            Check("...not in winter either", reps == "", reps);
            s.BuyUpgrade("kare_kare_recipe");
            List<ProductDef> l = P7Samples(s);
            Check("With the kare-kare recipe the rep may bring stewing beef and peanut sauce, none of the new packs",
                l.Exists(p => p.Id == "asian_beef") && l.Exists(p => p.Id == "asian_peanut_sauce") && !l.Exists(p => Array.IndexOf(Pack13Packs, p.Id) >= 0 || p.Id == "asian_coconut_milk"), "");
            s.BuyUpgrade("longsilog_recipe");
            l = P7Samples(s);
            Check("With the longsilog recipe the rep may bring longganisa", l.Exists(p => p.Id == "sarisari_longganisa") && !l.Exists(p => p.Id == "sarisari_ube_cake"), "");

            Simulation n = IResto(11302);
            foreach (string u in Pack13Recipes) if (!n.BuyUpgrade(u)) bad += u + ": " + n.BuyBlockReason(u) + " ";
            n.State.Day = P13Winter;
            string on = "";
            foreach (string id in Pack13) if (n.Sellable(id)) on += id + " ";
            Check("Without the machines only ube cake and congee are on sale", bad == "" && on == "ube_cake congee ", bad + on);
            IMachines(n, "wok", "oven", "bamboo");
            foreach (string id in Pack13) if (!n.OwnsItem(id)) bad += id + " ";
            Check("They can be switched off and on", bad == "" && n.SetOnMenu("congee", false) && !n.Sellable("congee") && n.SetOnMenu("congee", true) && n.Sellable("congee"), bad);
        }

        private static void CheckPack13Orders()
        {
            foreach (bool filipino in new[] { true, false })
            {
                Simulation s = P13Resto(filipino ? 11310u : 11311u, filipino);
                var seen = new HashSet<string>();
                bool takes = true, bills = true, right = true;
                string detail = "", cuisine = filipino ? Catalog.Filipino : Catalog.Chinese;
                for (int i = 0; i < 1000; i++)
                {
                    Dictionary<string, int> before = new Dictionary<string, int>();
                    foreach (IngredientDef d in Catalog.Ingredients) before[d.Id] = s.State.Stock.Qty(d.Id);
                    Guest g = IOrder(s);
                    if (g == null || g.Order.Dish == null) { right = false; continue; }
                    Order o = g.Order;
                    seen.Add(o.Dish); if (o.Side != null) seen.Add(o.Side); if (o.Dessert != null) seen.Add(o.Dessert);
                    Dictionary<string, int> want = new Dictionary<string, int>();
                    double bill = s.Service.Charge(g), wantBill = 0;
                    foreach (string id in new[] { o.Dish, o.Side, o.Dessert })
                    {
                        if (id == null) continue;
                        right &= Catalog.Item(id).Cuisine == cuisine;
                        wantBill += s.State.Prices.Get(id);
                        foreach (string u in Catalog.Item(id).Uses) { int n; want.TryGetValue(u, out n); want[u] = n + 1; }
                    }
                    if (o.Drink != null) wantBill += s.State.Prices.Get(o.Drink);
                    foreach (KeyValuePair<string, int> kv in before)
                    {
                        int n; want.TryGetValue(kv.Key, out n);
                        if (kv.Value - s.State.Stock.Qty(kv.Key) != n) { takes = false; detail = o.Text + " " + kv.Key; }
                    }
                    if (!Near(bill, wantBill, 1e-9)) { bills = false; detail = o.Text; }
                }
                string missing = "";
                foreach (string id in Pack13) if ((Array.IndexOf(Pack13Filipino, id) >= 0) == filipino && !seen.Contains(id)) missing += id + " ";
                string who = filipino ? "Filipino" : "Chinese";
                Check(who + " guests order every one of the pack's " + who + " dishes", right && missing == "", missing);
                Check(who + " orders take every ingredient and bill dish + side + dessert + drink", takes && bills, detail);
            }
        }

        private static double P13Share(Simulation s, int n, string dish)
        {
            int hit = 0, all = 0;
            for (int i = 0; i < n; i++)
            {
                Guest g = IOrder(s);
                if (g == null || g.Order.Dish == null) continue;
                all++;
                if (g.Order.Dish == dish) hit++;
            }
            return all == 0 ? 0 : (double)hit / all;
        }

        private static void CheckPack13Silog()
        {
            Simulation s = P13Resto(11320, true);
            s.SetOnMenu("kare_kare", true);
            if (!s.BuyUpgrade("tapsilog_recipe")) throw new Exception("no tapsilog");
            ISupplies(s, 3000);
            double[][] walk = new double[4][], weight = new double[4][];   // none, longsilog, tapsilog, both
            for (int pass = 0; pass < 4; pass++)
            {
                s.SetOnMenu("longsilog", pass == 1 || pass == 3);
                s.SetOnMenu("tapsilog", pass >= 2);
                walk[pass] = new double[24]; weight[pass] = new double[24];
                for (int h = 0; h < 24; h++)
                {
                    s.State.Clock.Minute = h * 60;
                    walk[pass][h] = s.WalkerFactor();
                    weight[pass][h] = s.CuisineWeight(Catalog.Filipino);
                }
            }
            string bad = "";
            for (int h = 0; h < 24; h++)
            {
                bool early = h >= 6 && h < 10;
                for (int p = 1; p < 4; p++) if (!Near(walk[p][h], walk[0][h] * (early ? 1.25 : 1.0), 1e-9)) bad += h + "h/" + p + " ";
                if (!Near(weight[1][h], weight[2][h], 1e-9)) bad += h + "h long/tap ";
                if (early ? weight[1][h] <= weight[0][h] : weight[1][h] >= weight[0][h]) bad += h + "h weight ";
            }
            Check("Longsilog does what tapsilog does (x1.25 passersby 06 to 10, wanted more then and less later); both together still x1.25", bad == "", bad);
            s.SetOnMenu("tapsilog", false);
            s.SetOnMenu("longsilog", true);
            s.State.Clock.Minute = 7 * 60;
            double am = P13Share(s, 1000, "longsilog");
            s.State.Clock.Minute = 13 * 60;
            double pm = P13Share(s, 1000, "longsilog");
            Check("Longsilog is a big part of early Filipino orders and a small one at lunch (still sold)", am > 0.4 && pm > 0.02 && pm < 0.2, am.ToString("0.000") + " vs " + pm.ToString("0.000"));
            s.State.Clock.Minute = 7 * 60;
            s.State.Stock.Get(Catalog.Longganisa).Qty = 0;
            Check("Out of longganisa: no extra early guests", Near(s.WalkerFactor(), walk[0][7], 1e-9), "");
        }

        /// <summary>n orders: the share of orders with a side or dessert, and of those the share that is this one.</summary>
        private static void P13Extra(Simulation s, string id, bool side, out double any, out double share)
        {
            ISupplies(s, 40000);
            s.State.Stock.Receive(Catalog.Soda, 40000, 4.0, 1000);
            INoClassicFood(s);
            const int n = 12000;
            int all = 0, hit = 0;
            for (int i = 0; i < n; i++)
            {
                Guest g = IOrder(s);
                if (g == null) continue;
                string x = side ? g.Order.Side : g.Order.Dessert;
                if (x == null) continue;
                all++;
                if (x == id) hit++;
            }
            any = (double)all / n;
            share = all == 0 ? 0 : (double)hit / all;
        }

        private static void CheckPack13Bibingka()
        {
            Simulation s = P13Resto(11330, true, P13Spring);
            UpgradeDef u = Catalog.Upgrade("bibingka_recipe");
            Check("Bought in spring, bibingka waits for winter: not sold, not one of the menu's 16, 'Back in Winter'",
                s.Season == Season.Spring && s.Owns(u.Id) && !s.Sellable("bibingka") && s.OutOfSeasonText("bibingka") == "Back in Winter", s.OutOfSeasonText("bibingka"));
            int spring = s.MenuCount;
            RestockRow row = s.AllProductsForRestock().Find(r => r.Product.Id == "sarisari_bibingka");
            Check("In spring the mix cannot be ordered: the Restock row says why", !s.CanOrderProduct(Catalog.Product("sarisari_bibingka")) && row != null && row.Locked == "Only for winter deliveries", row == null ? "no row" : row.Locked);
            double any, share;
            P13Extra(s, "bibingka", false, out any, out share);
            Check("Nobody orders it in spring", share == 0 && any > 0.1, F(any) + " " + F(share));
            s.State.Day = P13LastAutumn;
            Check("On the last autumn night the mix can be ordered for the first winter morning", s.CanOrderProduct(Catalog.Product("sarisari_bibingka")), "");
            s.State.Day = P13Winter;
            Check("In winter it is on the menu and counts as one of the 16", s.Season == Season.Winter && s.Sellable("bibingka") && s.MenuCount == spring + 1, s.MenuCount + " " + spring);

            double dayAny, dayShare, holAny, holShare;
            P13Extra(s, "bibingka", false, out dayAny, out dayShare);
            s.State.Day = P13Holiday;
            s.State.TodayEventId = Catalog.HolWinter;
            P13Extra(s, "bibingka", false, out holAny, out holShare);
            Check("On the winter holidays bibingka counts double in the dessert pick (half to two thirds); desserts are no more common",
                Calendar.HolidayOn(P13Holiday).Id == Catalog.HolWinter && Near(dayShare, 0.5, 0.03) && Near(holShare, 2.0 / 3.0, 0.03) && Near(holAny, dayAny, 0.015), F(dayShare) + " " + F(holShare) + " " + F(dayAny) + " " + F(holAny));

            // a full menu when winter comes back
            foreach (bool full in new[] { true, false })
            {
                Simulation m = P13Resto(full ? 11331u : 11332u, true, P13LastAutumn);
                if (full)
                {
                    foreach (string id in new[] { Catalog.Margherita, Catalog.PepperoniPizza, Catalog.GarlicBread, Catalog.Fries, Catalog.HotDog, Catalog.Soda, Catalog.Lemonade })
                        if (m.MenuCount < m.MenuSlots && m.SwitchedOff(id)) m.SetOnMenu(id, true);
                    foreach (string up in new[] { "lechon_kawali_recipe", "sisig_recipe", "sinigang_recipe", "tapsilog_recipe", "halo_halo_recipe", "calamansi_recipe" })
                        if (m.MenuCount < m.MenuSlots) m.BuyUpgrade(up);
                    if (m.MenuCount != m.MenuSlots) throw new Exception("menu not full " + m.MenuCount);
                }
                m.State.Day = 43;
                typeof(Simulation).GetMethod("SeasonMorning", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(m, null);
                Check(full ? "Winter comes to a full menu: bibingka starts off, the menu stays at its size" : "Winter comes to a menu with room: bibingka is on",
                    full ? !m.Sellable("bibingka") && m.MenuCount == m.MenuSlots && m.SwitchedOff("bibingka") : m.Sellable("bibingka"), m.MenuCount + " / " + m.MenuSlots);
                if (!full) continue;
                // the same place, left before winter and moved into on winter day 5
                m.State.MenuMix.Off.Remove("bibingka");
                m.State.Day = 47;
                m.State.Stock = new Inventory();
                Site box = new Site { Place = "office" };
                m.State.ParkActive(box);
                typeof(Simulation).GetMethod("EnterParked", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(m, new object[] { box });
                Check("Moving into a restaurant with a full menu later in winter: bibingka starts off too", m.SwitchedOff("bibingka") && m.MenuCount == m.MenuSlots, m.MenuCount + " / " + m.MenuSlots);
            }

            // a save made in winter, played on in spring
            Simulation w = P13Resto(11333, true);
            Simulation back = P7Load(P3Save(w));
            back.State.Day = 2;
            bool gone = back.Owns("bibingka_recipe") && !back.Sellable("bibingka") && back.Sellable("ube_cake");
            back = P7Load(P3Save(back));
            back.State.Day = P13Winter;
            Check("A save keeps the bibingka recipe through the other seasons: gone in spring, back in winter", gone && back.Sellable("bibingka") && back.State.Stock.Qty(Catalog.BibingkaMix) == w.State.Stock.Qty(Catalog.BibingkaMix), "");
        }

        private static void CheckPack13Congee()
        {
            Simulation s = P13Resto(11340, false);
            if (!s.BuyUpgrade("fried_rice_recipe")) throw new Exception("no fried rice");
            double[] hour = { 13, 7, 13, 7 };
            bool[] rain = { false, false, true, true };
            double[] want = { 0.5, 0.6, 0.6, 0.6 };
            string bad = "";
            double first = 0;
            for (int i = 0; i < 4; i++)
            {
                s.State.Clock.Minute = hour[i] * 60;
                s.State.Weather.On = rain[i];
                double any, share;
                P13Extra(s, "congee", true, out any, out share);
                if (i == 0) first = any;
                if (!Near(share, want[i], 0.03) || !Near(any, first, 0.015)) bad += hour[i] + "h rain " + rain[i] + ": " + F(share) + " " + F(any) + " ";
            }
            Check("Congee counts x1.5 in the side pick at breakfast or in rain (once even when both); sides are no more common", bad == "", bad);

            Simulation l = P13Resto(11341, false);
            l.SetOnMenu("sweet_sour_pork", false);
            double quiet = l.CuisineWeight(Catalog.Chinese);
            l.State.TodayEventId = Catalog.HolLunar;
            Check("Lunar New Year: wonton soup is wanted x1.5, like the other Chinese mains", Near(l.CuisineWeight(Catalog.Chinese), quiet * 1.5, 1e-9), F(quiet) + " " + F(l.CuisineWeight(Catalog.Chinese)));
        }

        private static void CheckPack13Cooking()
        {
            Check("Cook factors: longsilog 1.0, kare-kare 1.8, bibingka 0.8, sweet and sour pork 1.2, wonton soup 1.1",
                ServiceLine.CookFactor("longsilog") == 1.0 && ServiceLine.CookFactor("kare_kare") == 1.8 && ServiceLine.CookFactor("bibingka") == 0.8
                && ServiceLine.CookFactor("sweet_sour_pork") == 1.2 && ServiceLine.CookFactor("wonton_soup") == 1.1, "");
            Crew c = KAlone();
            double grill = ServiceLine.GrillSeconds(c.Lead.Cook) * c.Lead.CookMult;
            double a = ServiceLine.PhaseSeconds(ServicePhase.Cook, new Order { Dish = "kare_kare", Side = "congee", Dessert = "ube_cake" }, c, new WalkExtras());
            Check("Kare-kare 1.8 x grill; congee and ube cake are 0.35 s of plating each", Near(a, 1.8 * grill + 0.7, 1e-9), F(a));
        }

        private static void CheckPack13OwnDish()
        {
            Check("Your own dish can use longganisa as a main (stir-fried or grilled) and sweet and sour sauce (savoury) as an extra",
                OwnDishCatalog.MainPart("longganisa") != null && OwnDishCatalog.MainPart("longganisa").Tags == "WR"
                && OwnDishCatalog.ExtraPart("sweet_sour") != null && OwnDishCatalog.ExtraPart("sweet_sour").Tags == "U", "");
        }

        private static void CheckPack13Save()
        {
            Simulation s = P13Resto(11370, false);
            s.SetOnMenu("congee", false);
            Simulation back = P7Load(P3Save(s));
            string bad = "";
            foreach (string id in new[] { "sweet_sour_pork", "wonton_soup", "congee" }) if (back.Sellable(id) != (id != "congee") || !back.Owns(id + "_recipe")) bad += id + " ";
            Check("Save round trip: the recipes, the switched off dish and the ingredients", bad == "" && back.State.Stock.Qty(Catalog.SweetSourSauce) == s.State.Stock.Qty(Catalog.SweetSourSauce), bad);

            Simulation old = IResto(11371);
            IMachines(old, "wok", "bamboo", "oven");
            int count = old.MenuCount;
            old.State.Day = P13Winter;
            back = P7Load(P3Save(old));
            bool none = true;
            foreach (string id in Pack13) if (back.Sellable(id)) none = false;
            Check("A save from before this pack loads with the same menu and none of its dishes", none && back.MenuCount == count, back.MenuCount + " " + count);

            // a Filipino and Chinese game without the pack, over the winter holidays: its goods lying around change nothing over 10 days
            string[] goods = { Catalog.Longganisa, Catalog.BibingkaMix, Catalog.UbeCakeBox, Catalog.SweetSourSauce };
            Simulation a = IResto(11372), b = IResto(11372);
            foreach (Simulation x in new[] { a, b })
            {
                IMachines(x, "wok", "bamboo", "oven");
                foreach (string up in new[] { "tapsilog_recipe", "halo_halo_recipe", "fried_rice_recipe", "egg_tarts_recipe" }) x.BuyUpgrade(up);
                x.State.Day = 46;
                ISupplies(x, 500);
                foreach (string id in goods) x.State.Stock.Get(id).Qty = 0;
            }
            foreach (string id in goods) b.State.Stock.Receive(id, 500, 4.0, 300);
            for (int i = 0; i < 10; i++) { RunDay(a, null); CNextDay(a); RunDay(b, null); CNextDay(b); }
            Check("A game that never uses the pack plays the same: same seed, 10 days, same money and dice", a.Cash == b.Cash && a.State.Rng.State == b.State.Rng.State, F(a.Cash) + " " + F(b.Cash));
        }
    }
}
