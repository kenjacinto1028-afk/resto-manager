using System;
using System.Collections.Generic;
using System.Reflection;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for menu pack 6 (Thai). See docs/specs/pack-6-thai.md section 9.</summary>
    internal static partial class Program
    {
        private static readonly string[] Pack6 = { "pad_thai", "green_curry", "tom_yum", "massaman", "satay", "som_tam", "mango_sticky_rice", "thai_iced_tea" };
        private static readonly string[] Pack6Recipes = { "pad_thai_recipe", "green_curry_recipe", "tom_yum_recipe", "massaman_recipe", "satay_recipe", "som_tam_recipe", "mango_sticky_rice_recipe", "thai_iced_tea_recipe" };
        private static readonly string[] Pack6Spicy = { "pad_thai", "green_curry", "tom_yum", "massaman", "som_tam" };

        private static void CheckPack6()
        {
            CheckPack6Catalogue();
            CheckPack6Gates();
            CheckPack6Orders();
            CheckPack6Drinks();
            CheckPack6Cooking();
            CheckPack6Spice();
            CheckPack6TooHot();
            CheckPack6Weights();
            CheckPack6Delivery();
            CheckPack6Label();
            CheckPack6Save();
        }

        private static void CheckPack6Catalogue()
        {
            double[] price = { 9, 10, 9, 12, 5, 5, 5, 4 }, lo = { 3, 3, 3, 3, 1.5, 1.5, 1.5, 1 }, hi = { 22, 26, 22, 28, 12, 12, 12, 10 }, recipe = { 80, 120, 120, 200, 60, 60, 80, 50 };
            string[] kind = { "main", "main", "main", "main", "side", "side", "dessert", "drink" };
            string[] wok = { "pad_thai", "green_curry", "tom_yum", "massaman", "satay" };
            string[] uses = { "rice_noodles,shrimp", "thai_curry_paste,coconut_milk,chicken,jasmine_rice", "shrimp,thai_herbs", "thai_curry_paste,coconut_milk,stewing_beef,jasmine_rice", "chicken,peanut_sauce", "green_papaya,thai_herbs", "mango,coconut_milk", "" };
            string bad = "";
            for (int i = 0; i < Pack6.Length; i++)
            {
                MenuItemDef d = Catalog.Item(Pack6[i]);
                if (d == null) { bad += Pack6[i] + " missing "; continue; }
                if (d.Cuisine != Catalog.Thai || !d.RestaurantOnly || d.TableOnly || d.Vegetarian || d.Kind != kind[i]) bad += d.Id + " flags ";
                if (d.DefaultPrice != price[i] || d.MinPrice != lo[i] || d.MaxPrice != hi[i]) bad += d.Id + " price ";
                if (d.Machine != (Array.IndexOf(wok, d.Id) >= 0 ? FurnitureDef.MachineWok : null)) bad += d.Id + " machine ";
                if (d.Spicy != (Array.IndexOf(Pack6Spicy, d.Id) >= 0)) bad += d.Id + " spicy ";
                if (string.Join(",", d.Uses ?? new string[0]) != uses[i]) bad += d.Id + " uses ";
                UpgradeDef u = Catalog.Upgrade(Pack6Recipes[i]);
                if (d.RequiresUpgrade != Pack6Recipes[i] || u == null || !u.IsRecipe || u.Price != recipe[i] || u.NeedsSupplier != Catalog.SupAsian || u.NeedsSupplierLevel != (d.Id == "massaman" ? 1 : 0)) bad += d.Id + " recipe ";
                double cost = 0;
                foreach (string ing in d.Uses ?? new[] { d.Id })
                {
                    ProductDef p = Array.Find(Catalog.Products, x => x.ItemId == ing && x.SupplierId == Catalog.SupAsian);
                    if (p == null || p.Quality != 4) bad += d.Id + " " + ing + " not at the Asian grocer ";
                    else cost += (double)p.PackPrice / p.Portions;
                }
                if (cost < 0.10 * d.DefaultPrice || cost > 0.40 * d.DefaultPrice) bad += d.Id + " food cost " + F(cost) + " ";
            }
            foreach (MenuItemDef d in Catalog.Items) if (d.Spicy && d.Cuisine != Catalog.Thai) bad += d.Id + " spicy ";
            Check("Menu pack 6: the 8 Thai items with their prices, ingredients and recipes, all sold at the Asian grocer at a fair food cost", bad == "", bad);

            string[] ids = { "asian_rice_noodles", "asian_shrimp", "asian_curry_paste", "asian_coconut_milk", "asian_beef", "asian_peanut_sauce", "asian_thai_herbs", "asian_papaya", "asian_mango", "asian_thai_tea" };
            int[] portions = { 30, 20, 40, 24, 20, 30, 20, 20, 20, 20 };
            double[] cash = { 10, 24, 12, 14, 34, 10, 10, 12, 16, 12 };
            string[] groups = { "H", "G", "H", "H", "D", "H", "F", "F", "F", "H" };
            bad = "";
            for (int i = 0; i < ids.Length; i++)
            {
                ProductDef p = Catalog.Product(ids[i]);
                if (p == null || p.Portions != portions[i] || p.PackPrice != cash[i] || Catalog.GroupOf(p.ItemId).Id != groups[i]) bad += ids[i] + " ";
            }
            Check("The ten Thai packs: portions, price and keeping group", bad == "", bad);
            Check("Thai is a cuisine with its name, can be switched off, Station square likes it and the grocer says so",
                Catalog.CuisineName(Catalog.Thai) == "Thai" && Simulation.CanSwitchOff("pad_thai") && Simulation.CanSwitchOff("thai_iced_tea") && Array.IndexOf(Catalog.Place("station").Fans, Catalog.Thai) >= 0
                && Catalog.Supplier(Catalog.SupAsian).Delivers.Contains("Thai") && Catalog.Supplier(Catalog.SupAsian).Blurb.Contains("Thai"), "");
        }

        private static void CheckPack6Gates()
        {
            Simulation stand = CSim(10100);
            Check("At the stand the Thai recipes are refused", stand.BuyBlockReason("pad_thai_recipe") == "Only at a restaurant.", stand.BuyBlockReason("pad_thai_recipe"));
            Simulation s = IResto(10101);
            IMachines(s, "wok");
            string on = "";
            foreach (string id in Pack6) if (s.Sellable(id)) on += id + " ";
            Check("The wok burner alone puts no Thai on the menu", on == "", on);
            Check("Massaman without the supplier level is refused with the points", s.BuyBlockReason("massaman_recipe") == "Needs the Asian grocer to count you as Regular (0 / 400 points).", s.BuyBlockReason("massaman_recipe"));
            List<ProductDef> samples = (List<ProductDef>)typeof(Simulation).GetMethod("SampleProducts", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(s, null);
            Check("Without Thai dishes a rep hands out no Thai packs", !samples.Exists(p => p.Id == "asian_rice_noodles" || p.Id == "asian_shrimp" || p.Id == "asian_mango" || p.Id == "asian_thai_tea"), "");
            Simulation t = P6Resto(10102);
            string off = "";
            foreach (string id in Pack6) if (!t.Sellable(id)) off += id + " ";
            Check("With the wok burner and all eight recipes every Thai item is on sale", off == "", off + t.MenuCount);
            samples = (List<ProductDef>)typeof(Simulation).GetMethod("SampleProducts", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(t, null);
            Check("...and then a rep can hand out Thai packs", samples.Exists(p => p.Id == "asian_rice_noodles") && samples.Exists(p => p.Id == "asian_mango"), "");
        }

        /// <summary>A restaurant with the whole Thai menu, full shelves and no classic food.</summary>
        private static Simulation P6Resto(uint seed, string place = "office", int stock = 3000)
        {
            Simulation s;
            if (place == "station")
            {
                // Station square opens with Chapter 4
                s = CMove(seed, place, false, null, x => x.State.ChaptersCompleted = 4);
                s.State.MenuMix.Label = ""; s.State.MenuMix.Name = ""; s.State.MenuMix.Days.Clear();
                s.State.Wallet.Cash = 20000;
            }
            else s = IResto(seed, place);
            s.State.Suppliers.Get(Catalog.SupAsian).Points = 400;
            IMachines(s, "wok");
            foreach (string id in new[] { Catalog.Adobo, Catalog.Pancit, Catalog.Lumpia, Catalog.GarlicRice }) s.SetOnMenu(id, false);
            foreach (string u in Pack6Recipes) if (!s.BuyUpgrade(u)) throw new Exception("refused " + u + " " + s.BuyBlockReason(u));
            ISupplies(s, stock);
            s.State.Stock.Receive(Catalog.ThaiIcedTea, stock, 4.0, 1000);
            s.State.Stock.Receive(Catalog.Soda, stock, 4.0, 1000);
            INoClassicFood(s);
            s.State.Deals.StampOn = false;
            return s;
        }

        private static void CheckPack6Orders()
        {
            Simulation s = P6Resto(10103);
            var seen = new HashSet<string>();
            bool ok = true, takes = true, bills = true;
            string detail = "";
            for (int i = 0; i < 800; i++)
            {
                Dictionary<string, int> before = new Dictionary<string, int>();
                foreach (IngredientDef d in Catalog.Ingredients) before[d.Id] = s.State.Stock.Qty(d.Id);
                Guest g = IOrder(s);
                if (g == null || g.Order.Dish == null || Catalog.Item(g.Order.Dish).Cuisine != Catalog.Thai) { ok = false; detail = g == null ? "no order" : g.Order.Text; break; }
                Order o = g.Order;
                seen.Add(o.Dish); if (o.Side != null) seen.Add(o.Side); if (o.Dessert != null) seen.Add(o.Dessert);
                Dictionary<string, int> want = new Dictionary<string, int>();
                foreach (string id in new[] { o.Dish, o.Side, o.Dessert })
                    if (id != null) foreach (string u in Catalog.Item(id).Uses) { int n; want.TryGetValue(u, out n); want[u] = n + 1; }
                foreach (IngredientDef d in Catalog.Ingredients)
                {
                    int n; want.TryGetValue(d.Id, out n);
                    if (before[d.Id] - s.State.Stock.Qty(d.Id) != n) { takes = false; detail = o.Text + " " + d.Id; }
                }
                double bill = s.Service.Charge(g);
                double wantBill = s.State.Prices.Get(o.Dish) + (o.Side != null ? s.State.Prices.Get(o.Side) : 0) + (o.Dessert != null ? s.State.Prices.Get(o.Dessert) : 0) + (o.Drink != null ? s.State.Prices.Get(o.Drink) : 0);
                if (!Near(bill, wantBill, 1e-9)) { bills = false; detail = o.Text; }
            }
            string missing = "";
            foreach (string id in Pack6) if (Catalog.Item(id).Kind != "drink" && !seen.Contains(id)) missing += id + " ";
            Check("With only Thai food, guests order every Thai main, both sides and mango sticky rice", ok && missing == "", missing + detail);
            Check("Thai orders take every ingredient and bill price + side + dessert + drink", takes && bills, detail);
        }

        /// <summary>Orders: how many, how many with a drink and how many with Thai iced tea.</summary>
        private static void P6Count(Simulation s, int n, out int drinks, out int tea)
        {
            drinks = 0; tea = 0;
            for (int i = 0; i < n; i++)
            {
                Guest g = IOrder(s);
                if (g == null || g.Order.Drink == null) continue;
                drinks++;
                if (g.Order.Drink == "thai_iced_tea") tea++;
            }
        }

        private static void CheckPack6Drinks()
        {
            int d, t;
            Simulation s = P6Resto(10104);
            P6Count(s, 2000, out d, out t);
            // 45% straight away, then 5% of the rest
            Check("A Thai drinker takes Thai iced tea about 48% of the time", d > 300 && t > d * 0.43 && t < d * 0.53, t + " / " + d);
            s = P6Resto(10105);
            s.State.Stock.Get(Catalog.ThaiIcedTea).Qty = 0;
            bool soda = true;
            for (int i = 0; i < 400; i++) { Guest g = IOrder(s); if (g == null || g.Order.Drink == "thai_iced_tea") soda = false; }
            P6Count(s, 400, out d, out t);
            Check("Out of Thai tea: they take soda instead", soda && d > 50 && t == 0, t + " / " + d);
            s = P6Resto(10106);
            foreach (IngredientDef i in Catalog.Ingredients) s.State.Stock.Get(i.Id).Qty = 0;
            s.State.Stock.Receive(Catalog.HotDog, 3000, 4.0, 1000);
            P6Count(s, 3000, out d, out t);
            Check("Other orders sometimes take Thai iced tea (about 5%)", d > 300 && t > d * 0.02 && t < d * 0.09, t + " / " + d);
        }

        private static void CheckPack6Cooking()
        {
            Crew c = KAlone();
            double grill = ServiceLine.GrillSeconds(c.Lead.Cook) * c.Lead.CookMult;
            WalkExtras w = new WalkExtras();
            w.Big["wok"] = 0.3;
            double a = ServiceLine.PhaseSeconds(ServicePhase.Cook, new Order { Dish = "pad_thai", Side = "som_tam", Dessert = "mango_sticky_rice" }, c, w);
            Check("Pad thai 1.2 x grill and a wok walk; som tam and mango sticky rice 0.35 s of plating each", Near(a, 1.2 * grill + 0.3 + 0.35 + 0.35, 1e-9), F(a));
            string[] ids = { "pad_thai", "green_curry", "tom_yum", "massaman", "satay" };
            double[] f = { 1.2, 1.4, 1.2, 1.7, 0.8 };
            string bad = "";
            for (int i = 0; i < ids.Length; i++) if (!Near(ServiceLine.CookFactor(ids[i]), f[i], 1e-9)) bad += ids[i] + " ";
            Check("Cook factors: pad thai 1.2, green curry 1.4, tom yum 1.2, massaman 1.7, satay 0.8", bad == "", bad);
        }

        private static void CheckPack6Spice()
        {
            Simulation s = P6Resto(10107);
            string bad = "";
            foreach (string id in Pack6Spicy) if (s.SpiceOf(id) != SpiceLevel.Medium) bad += id + " ";
            Check("Every dish starts at Medium", bad == "", bad);
            double cash = s.Cash;
            Check("A spicy dish you own can be set, free, and set back", s.SetSpice("pad_thai", SpiceLevel.Hot) && s.SpiceOf("pad_thai") == SpiceLevel.Hot && s.Cash == cash
                && s.SetSpice("pad_thai", SpiceLevel.Medium) && s.State.Spice.Levels.Count == 0, "");
            Simulation none = IResto(10108);
            Check("Refused for a dish you do not own, one that is not spicy, and an unknown item",
                !none.SetSpice("pad_thai", SpiceLevel.Hot) && !s.SetSpice("satay", SpiceLevel.Hot) && !s.SetSpice("nope", SpiceLevel.Mild) && s.State.Spice.Levels.Count == 0, "");

            double plain = s.CuisineWeight(Catalog.Thai);
            s.SetSpice("pad_thai", SpiceLevel.Mild);
            Check("Only a mild main: no range", !s.SpiceRangeOn && Near(s.CuisineWeight(Catalog.Thai), plain, 1e-9), "");
            s.SetSpice("som_tam", SpiceLevel.Hot);
            Check("A hot side does not make a range", !s.SpiceRangeOn, "");
            s.SetSpice("green_curry", SpiceLevel.Hot);
            Check("A mild and a hot Thai main: Thai is wanted x1.1", s.SpiceRangeOn && Near(s.CuisineWeight(Catalog.Thai), plain * 1.1, 1e-9), F(s.CuisineWeight(Catalog.Thai) / plain));
            s.SetOnMenu("green_curry", false);
            bool offMenu = !s.SpiceRangeOn;
            s.SetOnMenu("green_curry", true);
            s.State.Stock.Get(Catalog.ThaiCurryPaste).Qty = 0;
            Check("...gone when the hot main is off the menu or out of stock", offMenu && !s.SpiceRangeOn && Near(s.CuisineWeight(Catalog.Thai), plain, 1e-9), "");

            // Mild among mains and among sides: 0.9 / (0.9 + 1)
            Simulation m = P6Resto(10109, "office", 60000);
            foreach (string id in new[] { "green_curry", "massaman" }) m.SetOnMenu(id, false);
            m.SetSpice("pad_thai", SpiceLevel.Mild);
            m.SetSpice("som_tam", SpiceLevel.Mild);
            int pad = 0, tom = 0, som = 0, satay = 0;
            for (int i = 0; i < 30000; i++)
            {
                Guest g = IOrder(m);
                if (g.Order.Dish == "pad_thai") pad++; else tom++;
                if (g.Order.Side == "som_tam") som++; else if (g.Order.Side == "satay") satay++;
            }
            double pm = (double)pad / (pad + tom), ps = (double)som / (som + satay), want = 0.9 / 1.9;
            Check("A mild main and a mild side are picked a little less (x0.9)", Near(pm, want, 0.011) && Near(ps, want, 0.012), F(pm) + " " + F(ps));
        }

        private static void CheckPack6TooHot()
        {
            // the drink bonus
            int d0, d1, t;
            Simulation a = P6Resto(10110), b = P6Resto(10110);
            foreach (string id in Pack6Spicy) b.SetSpice(id, SpiceLevel.Hot);
            a.SetOnMenu("thai_iced_tea", false); b.SetOnMenu("thai_iced_tea", false);
            a.SetOnMenu("som_tam", false); b.SetOnMenu("som_tam", false);
            P6Count(a, 3000, out d0, out t);
            P6Count(b, 3000, out d1, out t);
            double up = (d1 - d0) / 3000.0;
            Check("Hot food: a drink more often (+0.15)", up > 0.11 && up < 0.19, d0 + " -> " + d1);

            // one die per order with a Hot dish, none otherwise
            Simulation c = P6Resto(10111);
            c.SetOnMenu("thai_iced_tea", false);
            c.SetOnMenu("satay", false);
            c.SetOnMenu("mango_sticky_rice", false);
            foreach (string id in new[] { "green_curry", "tom_yum", "massaman" }) c.SetOnMenu(id, false);
            bool one = true, zero = true;
            for (uint seed = 1; seed <= 200; seed++)
            {
                c.State.Rng.State = seed; IOrder(c); uint medium = c.State.Rng.State;
                c.SetSpice("pad_thai", SpiceLevel.Mild); c.State.Rng.State = seed; IOrder(c); uint mild = c.State.Rng.State;
                c.SetSpice("pad_thai", SpiceLevel.Hot); c.SetSpice("som_tam", SpiceLevel.Hot); c.State.Rng.State = seed; Guest g = IOrder(c); uint hot = c.State.Rng.State;
                c.SetSpice("pad_thai", SpiceLevel.Medium); c.SetSpice("som_tam", SpiceLevel.Medium);
                if (mild != medium) zero = false;
                Rng r = new Rng(medium); r.NextUInt();
                if (hot != r.State || !g.HotFood) one = false;
            }
            Check("No die for Mild or Medium; exactly one for an order with Hot dishes (two of them too)", zero && one, "");

            Simulation h = P6Resto(10112);
            foreach (string id in Pack6Spicy) h.SetSpice(id, SpiceLevel.Hot);
            int hotN = 0, tooN = 0, teaN = 0, teaToo = 0;
            for (int i = 0; i < 2500; i++)
            {
                Guest g = IOrder(h);
                if (g.Order.Drink == "thai_iced_tea") { teaN++; if (g.TooHot) teaToo++; continue; }
                hotN++; if (g.TooHot) tooN++;
            }
            Check("About 1 in 5 find Hot food too hot", hotN > 800 && Near((double)tooN / hotN, 0.2, 0.03), tooN + " / " + hotN);
            Check("A Thai iced tea saves them", teaN > 300 && teaToo == 0, teaToo + " / " + teaN);

            // rating: -0.5 too hot, +0.1 loved
            Guest x = IOrder(h);
            int sumPlain = 0, sumLove = 0, sumToo = 0;
            for (uint seed = 1; seed <= 600; seed++)
                for (int k = 0; k < 3; k++)
                {
                    x.HotFood = k > 0; x.TooHot = k == 2; x.Rated = false;
                    h.State.Rng.State = seed;
                    h.Ai.Rate(x);
                    if (k == 0) sumPlain += x.RatingGiven; else if (k == 1) sumLove += x.RatingGiven; else sumToo += x.RatingGiven;
                }
            x.HotFood = true; x.TooHot = true;
            double tooBonus = h.SpiceRatingBonus(x);
            x.TooHot = false;
            double loveBonus = h.SpiceRatingBonus(x);
            x.HotFood = false;
            Check("Rating: -0.5 when too hot, +0.1 when loved, nothing without Hot food", tooBonus == -0.5 && loveBonus == 0.1 && h.SpiceRatingBonus(x) == 0.0 && sumToo < sumPlain && sumLove >= sumPlain, sumToo + " " + sumPlain + " " + sumLove);

            x.HotFood = true; x.TooHot = true;
            typeof(ServiceLine).GetMethod("HandOff", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(h.Service, new object[] { x });
            Check("A guest who finds it too hot says so when they get their food", x.Bubble == "Whew, too hot!", x.Bubble);

            // the report line
            MethodInfo line = typeof(Simulation).GetMethod("SpiceReportLine", BindingFlags.NonPublic | BindingFlags.Instance);
            Simulation r2 = P6Resto(10113);
            string empty = (string)line.Invoke(r2, null);
            r2.Stats.HotGuests = 24; r2.Stats.TooHotGuests = 4;
            Check("Report: \"Hot dishes: 24 guests, 4 found it too hot.\", nothing without Hot food", empty == "" && (string)line.Invoke(r2, null) == "Hot dishes: 24 guests, 4 found it too hot.", "");
            int hg = h.Stats.HotGuests, tg = h.Stats.TooHotGuests;
            x = IOrder(h); x.TooHot = true; h.Service.Charge(x);
            Check("Selling Hot food counts the guest, and the too hot", h.Stats.HotGuests == hg + 1 && h.Stats.TooHotGuests == tg + 1, "");
        }

        private static void CheckPack6Weights()
        {
            Simulation s = P6Resto(10114);
            int band = Demand.CraveIndex(s.State.Clock.Hour);
            double[] crave = { 0.2, 1.2, 0.7, 1.3, 1.1 };
            Check("Thai weight: appeal 0.9 x craving at fair prices", s.State.Day == 2 && Near(s.CuisineWeight(Catalog.Thai), 0.9 * crave[band], 1e-9), F(s.CuisineWeight(Catalog.Thai)));
            double spring = s.CuisineWeight(Catalog.Thai);
            s.State.Day = 16;
            Check("Summer: Thai is wanted x1.15", s.Season == Season.Summer && Near(s.CuisineWeight(Catalog.Thai), spring * 1.15, 1e-9), "");
            Simulation st = P6Resto(10115, "station");
            Check("Station square: the fans weigh Thai x1.3", Near(st.CuisineWeight(Catalog.Thai), 0.9 * crave[Demand.CraveIndex(st.State.Clock.Hour)] * 1.3, 1e-9), F(st.CuisineWeight(Catalog.Thai)));
        }

        private static void CheckPack6Delivery()
        {
            Simulation s = P6Resto(10116);
            IMachines(s, "oven");
            Check("Thai main in stock: the app brings x1.15 orders", s.ThaiOnTheApp, "");
            double with = s.DeliveryRate();
            foreach (string id in new[] { "pad_thai", "green_curry", "tom_yum", "massaman" }) s.SetOnMenu(id, false);
            double without = s.DeliveryRate();
            Check("...and not without a Thai main (a side alone is not enough)", !s.ThaiOnTheApp && without > 0 && Near(with / without, 1.15, 1e-9), F(with / without));
            foreach (string id in new[] { "pad_thai", "green_curry", "tom_yum", "massaman" }) s.SetOnMenu(id, true);

            MethodInfo pick = typeof(ServiceLine).GetMethod("PickCuisine", BindingFlags.NonPublic | BindingFlags.Instance);
            double th = s.CuisineWeight(Catalog.Thai), other = s.CuisineWeight(Catalog.Italian) + s.CuisineWeight(Catalog.American) + s.CuisineWeight(Catalog.Filipino);
            string shares = "";
            bool ok = other > 0;
            foreach (bool delivery in new[] { false, true })
            {
                int n = 0;
                for (int i = 0; i < 20000; i++) if ((string)pick.Invoke(s.Service, new object[] { new Guest { Delivery = delivery } }) == Catalog.Thai) n++;
                double w = delivery ? th * 1.5 : th;
                if (!Near(n / 20000.0, w / (w + other), 0.012)) ok = false;
                shares += F(n / 20000.0) + " (" + F(w / (w + other)) + ") ";
            }
            Check("A delivery order weighs Thai x1.5", ok, shares);

            // app review: -0.5 when too hot, nothing for loving it
            Simulation d = P6Resto(10117);
            foreach (string id in Pack6Spicy) d.SetSpice(id, SpiceLevel.Hot);
            d.SetOnMenu("thai_iced_tea", false);
            Check("The app can be switched on", d.SetDeliveryOn(true), "");
            MethodInfo pickUp = typeof(Simulation).GetMethod("PickUp", BindingFlags.NonPublic | BindingFlags.Instance);
            int too = 0, loved = 0;
            bool stars = true;
            for (int i = 0; i < 60; i++)
            {
                if (!d.TakeDeliveryOrder()) { stars = false; break; }
                DeliveryOrder o = d.DeliveryOrdersToday[d.DeliveryOrdersToday.Count - 1];
                Guest g = o.Guest;
                d.DeliveryPacked(g);
                pickUp.Invoke(d, new object[] { o });
                double plain = Simulation.DeliveryStars(g.Quality, g.Stale || g.WrongOrder, o.PackedIn);
                if (g.TooHot) { too++; if (!Near(o.Stars, plain - 0.5, 1e-9)) stars = false; }
                else { loved++; if (!Near(o.Stars, plain, 1e-9)) stars = false; }
            }
            Check("A too hot app order loses half a star; a loved one gains nothing", stars && too > 0 && loved > 0, too + " " + loved);
        }

        private static void CheckPack6Label()
        {
            Simulation s = IResto(10118);
            s.State.ChaptersCompleted = 3;
            Check("Chinese + Thai at 80% is a good pair: Wok House", P4Label(s, 0, 0, 0, 0, 0, 25, 0, 0, 0, 0, 20) == "Wok House" && s.State.MenuMix.KnownForSomething, s.KnownAsName);
            Check("Thai alone: Thai Specialist", P4Label(s, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 40) == "Thai Specialist", s.KnownAsName);
            Check("Italian + Thai is just Mixed (no clash)", P4Label(s, 0, 0, 25, 0, 0, 0, 0, 0, 0, 0, 20) == "Neighbourhood Eatery" && s.State.MenuMix.Label == MenuMixState.Mixed, s.State.MenuMix.Label);
            P4Label(s, 0, 0, 0, 0, 0, 25, 0, 0, 0, 0, 20);
            SaveService svc = new SaveService(new MemorySaveStore(), delegate { return "2026-12-22T10:00:00Z"; });
            Simulation back = Simulation.FromSave(svc.FromJson(svc.ToJson(new SaveFile { State = P3Save(s) })).State);
            Check("Wok House survives save and load", back.State.MenuMix.Label == MenuMixState.WokHouse, back.State.MenuMix.Label);
        }

        private static void CheckPack6Save()
        {
            SaveService svc = new SaveService(new MemorySaveStore(), delegate { return "2026-12-22T10:00:00Z"; });
            Simulation s = P6Resto(10119);
            string json = svc.ToJson(new SaveFile { State = P3Save(s) });
            Check("All Medium: no spice block in the save", !json.Contains("\"spice\":"), "");
            s.SetSpice("pad_thai", SpiceLevel.Mild);
            s.SetSpice("green_curry", SpiceLevel.Hot);
            Simulation back = Simulation.FromSave(svc.FromJson(svc.ToJson(new SaveFile { State = P3Save(s) })).State);
            Check("Spice levels survive save and load", back.SpiceOf("pad_thai") == SpiceLevel.Mild && back.SpiceOf("green_curry") == SpiceLevel.Hot && back.State.Spice.Levels.Count == 2, "");
            SaveState ss = P3Save(s);
            ss.Spice["satay"] = "hot";
            ss.Spice["nope"] = "hot";
            ss.Spice["tom_yum"] = "volcanic";
            ss.Spice["massaman"] = "medium";
            ss.Spice["som_tam"] = null;
            back = Simulation.FromSave(svc.FromJson(svc.ToJson(new SaveFile { State = ss })).State);
            Check("Unknown items, dishes that are not spicy and unknown levels are dropped on load", back.State.Spice.Levels.Count == 2 && back.SpiceOf("tom_yum") == SpiceLevel.Medium, back.State.Spice.Levels.Count.ToString());
        }
    }
}
