using System;
using System.Collections.Generic;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for menu pack 10 (American diner). See docs/specs/packs-9-14-more-dishes.md.</summary>
    internal static partial class Program
    {
        private static readonly string[] Pack10 = { "fried_chicken", "bbq_ribs", "cheesesteak", "pancakes", "corn_dog", "mac_cheese", "root_beer_float" };
        private static readonly string[] Pack10Mains = { "fried_chicken", "bbq_ribs", "cheesesteak", "pancakes" };
        private static readonly string[] Pack10Recipes = { "fried_chicken_recipe", "bbq_ribs_recipe", "cheesesteak_recipe", "pancakes_recipe", "corn_dog_recipe", "mac_cheese_recipe", "root_beer_float_recipe" };
        private static readonly string[] Pack10Packs = { "butcher_ribs", "bulk_macaroni", "bulk_batter", "corner_root_beer" };
        private static int _p10Guest;

        private static void CheckPack10()
        {
            CheckPack10Catalogue();
            CheckPack10Gates();
            CheckPack10Chance();
            CheckPack10Orders();
            CheckPack10CornDog();
            CheckPack10Drinks();
            CheckPack10People();
            CheckPack10Cooking();
            CheckPack10Save();
        }

        private static void CheckPack10Catalogue()
        {
            string[] names = { "Fried chicken", "BBQ ribs", "Philly cheesesteak", "Pancakes", "Corn dog", "Mac and cheese", "Root beer float" };
            double[] price = { 9, 14, 10, 7, 5, 5, 5 }, lo = { 3, 4.5, 3.5, 2.5, 1.5, 1.5, 1.5 }, hi = { 22.5, 35, 25, 17.5, 12.5, 12.5, 12.5 }, recipe = { 120, 220, 150, 100, 80, 80, 60 };
            string[] kind = { "main", "main", "main", "main", "side", "side", "drink" };
            string[] machine = { "fryer", "grill", "grill", "grill", "fryer", null, null };
            string[] uses = { "chicken,batter_mix,vegetables", "ribs,corn,tomato_sauce", "taco_meat,mozzarella,baguette", "batter_mix,eggs,cream", "hotdog,batter_mix", "macaroni,cream,mozzarella", "" };
            string[] sup = { "butcher", "mercado", "dairy", "dairy", "bulk", "dairy", "corner" };
            string bad = "";
            for (int i = 0; i < Pack10.Length; i++)
            {
                MenuItemDef d = Catalog.Item(Pack10[i]);
                if (d == null) { bad += Pack10[i] + " missing "; continue; }
                bool veg = d.Id == "pancakes" || d.Id == "mac_cheese";
                if (d.Name != names[i] || d.Cuisine != Catalog.American || !d.RestaurantOnly || d.TableOnly || d.Spicy || d.Kind != kind[i] || d.Vegetarian != veg || d.IsDrink != (kind[i] == "drink") || !Simulation.CanSwitchOff(d.Id)) bad += d.Id + " flags ";
                if (d.DefaultPrice != price[i] || d.MinPrice != lo[i] || d.MaxPrice != hi[i]) bad += d.Id + " price ";
                if (d.Machine != machine[i] || d.AlsoNeeds != null) bad += d.Id + " machine ";
                if (string.Join(",", d.Uses ?? new string[0]) != uses[i]) bad += d.Id + " uses ";
                UpgradeDef u = Catalog.Upgrade(d.RequiresUpgrade);
                if (u == null || u.Id != Pack10Recipes[i] || !u.IsRecipe || u.Price != recipe[i] || u.NeedsSupplier != sup[i] || !u.NeedsRestaurant) bad += d.Id + " recipe ";
                double cost = 0;
                foreach (string ing in d.Uses ?? new[] { d.Id })
                {
                    double best = double.MaxValue;
                    foreach (ProductDef p in Catalog.Products) if (p.ItemId == ing) best = Math.Min(best, p.PackPrice / p.Portions);
                    if (best == double.MaxValue) bad += d.Id + " " + ing + " not sold ";
                    else cost += best;
                }
                if (cost < 0.10 * d.DefaultPrice || cost > 0.40 * d.DefaultPrice) bad += d.Id + " food cost " + F(cost) + " ";
            }
            Check("Menu pack 10: the 7 diner items with their names, prices, ingredients, recipes and vegetarian flags at a fair food cost", bad == "", bad);

            string[] from = { "butcher", "bulk", "bulk", "corner" };
            int[] portions = { 16, 40, 40, 20 }, quality = { 4, 3, 3, 4 };
            double[] cash = { 34, 12, 10, 18 };
            string[] groups = { "D", "H", "H", "G" };
            string[] market = { "meat", "grain", "grain", "steady" };
            bad = "";
            for (int i = 0; i < Pack10Packs.Length; i++)
            {
                ProductDef p = Catalog.Product(Pack10Packs[i]);
                if (p == null || p.SupplierId != from[i] || p.Portions != portions[i] || p.PackPrice != cash[i] || p.Quality != quality[i] || !p.RestaurantOnly
                    || Catalog.GroupOf(p.ItemId).Id != groups[i] || MarketCatalog.GroupOf(p.ItemId) != market[i]) bad += Pack10Packs[i] + " ";
            }
            Check("The four new packs: supplier, portions, price, quality, keeping group and market group; ribs go in the cooler",
                bad == "" && Simulation.UsesCooler(Catalog.Ribs) && !Simulation.UsesCooler(Catalog.Macaroni) && !Simulation.UsesCooler(Catalog.BatterMix) && !Simulation.UsesCooler(Catalog.RootBeerFloat), bad);
            Check("Diet flags: ribs meat, macaroni gluten, batter gluten, egg and milk; a corn dog is meat and gluten",
                Catalog.Ingredient("ribs").Has == FoodFlags.Meat && Catalog.Ingredient("macaroni").Has == FoodFlags.Gluten && Catalog.Ingredient("batter_mix").Has == (FoodFlags.Gluten | FoodFlags.Egg | FoodFlags.Dairy)
                && (Simulation.FlagsOf("corn_dog") & (FoodFlags.Meat | FoodFlags.Gluten)) == (FoodFlags.Meat | FoodFlags.Gluten), Simulation.FlagsOf("corn_dog").ToString());
            Check("Pancakes and mac and cheese suit a vegetarian, the corn dog and fried chicken do not",
                Simulation.Fits("pancakes", "vegetarian") && Simulation.Fits("mac_cheese", "vegetarian") && !Simulation.Fits("corn_dog", "vegetarian") && !Simulation.Fits("fried_chicken", "vegetarian") && !Simulation.Fits("corn_dog", "gluten"), "");
            Check("The hot dog is listed as used by the corn dog", Catalog.UsedByText(Catalog.HotDog) == "Used by: Corn dog", Catalog.UsedByText(Catalog.HotDog));

            int dishes = 0;
            foreach (MenuItemDef d in Catalog.Items) if (d.RestaurantOnly) dishes++;
            Check("145 restaurant items, 101 ingredients, still 19 suppliers; the restaurant cuisines are as before",
                dishes == 145 && Catalog.Ingredients.Length == 101 && Catalog.Suppliers.Length == 19 && Array.IndexOf(Catalog.DishCuisines, Catalog.American) < 0 && Catalog.DishCuisines.Length == 13,
                dishes + " " + Catalog.Ingredients.Length + " " + Catalog.Suppliers.Length);
            Check("Your own dish can use macaroni as a base and ribs on top",
                OwnDishCatalog.BasePart("macaroni") != null && OwnDishCatalog.MainPart("ribs") != null && OwnDishCatalog.MainPart("ribs").Tags == "R", "");
        }

        /// <summary>A restaurant with the whole diner menu and full shelves. The classic food is stocked too.</summary>
        private static Simulation P10Resto(uint seed, string place = "lowrent", bool all = true)
        {
            Simulation s = IResto(seed, place);
            foreach (string u in new[] { Catalog.UpFryer, Catalog.UpBurger }) if (!s.Owns(u) && !s.BuyUpgrade(u)) throw new Exception("refused " + u + " " + s.BuyBlockReason(u));
            if (all) foreach (string u in Pack10Recipes) if (!s.BuyUpgrade(u)) throw new Exception("refused " + u + " " + s.BuyBlockReason(u));
            ISupplies(s, 3000);
            foreach (string id in new[] { Catalog.HotDog, Catalog.Burger, Catalog.Fries, Catalog.Soda, Catalog.RootBeerFloat }) s.State.Stock.Receive(id, 3000, 4.0, 1000);
            s.State.Deals.StampOn = false;
            s.State.Day = 2;
            s.State.Clock.Minute = 12 * 60;
            return s;
        }

        private static void P10ClassicsOff(Simulation s)
        {
            foreach (string id in new[] { Catalog.HotDog, Catalog.Burger, Catalog.Fries }) if (!s.SetOnMenu(id, false)) throw new Exception("could not switch off " + id);
        }

        private static Guest P10Order(Simulation s, Regular reg = null, bool critic = false, string need = null)
        {
            Guest g = new Guest { Id = ++_p10Guest, Regular = reg, IsCritic = critic, Need = need };
            Employee e = s.State.Staff.People[0];
            return s.Service.RollOrder(g, e, e) ? g : null;
        }

        private static bool P10Diner(Guest g) { return g != null && g.Order.Dish != null && Array.IndexOf(Pack10Mains, g.Order.Dish) >= 0; }

        private static void CheckPack10Gates()
        {
            Simulation stand = CSim(11000);
            stand.State.ChaptersCompleted = 3;
            string bad = "";
            foreach (string u in Pack10Recipes) if (stand.BuyBlockReason(u) != "Only at a restaurant.") bad += u + ": " + stand.BuyBlockReason(u) + " ";
            Check("At the stand all seven diner recipes are refused", bad == "", bad);

            Simulation s = IResto(11001);
            if (!s.HasFryer) foreach (string u in new[] { "fried_chicken_recipe", "corn_dog_recipe" }) s.BuyUpgrade(u);
            foreach (string u in Pack10Recipes) if (!s.Owns(u) && !s.BuyUpgrade(u)) bad += u + ": " + s.BuyBlockReason(u) + " ";
            string on = "";
            foreach (string id in Pack10) if (s.Sellable(id)) on += id + " ";
            Check("Without a fryer no fried chicken or corn dog", bad == "" && on == "bbq_ribs cheesesteak pancakes mac_cheese root_beer_float ", bad + on);
            int before = s.MenuCount;
            s.BuyUpgrade(Catalog.UpFryer);
            Check("The fryer adds them (and the fries): every diner dish takes a place on the menu",
                s.Sellable("fried_chicken") && s.Sellable("corn_dog") && s.MenuCount == before + 3, before + " " + s.MenuCount);
            Check("Diner dishes and the float can be switched off and on", s.SetOnMenu("pancakes", false) && !s.Sellable("pancakes") && s.SetOnMenu("pancakes", true) && s.SetOnMenu("root_beer_float", false) && s.SetOnMenu("root_beer_float", true), "");

            Simulation n = IResto(11002);
            n.BuyUpgrade(Catalog.UpFryer);
            List<ProductDef> l = P7Samples(n);
            foreach (ProductDef p in l) if (Array.IndexOf(Pack10Packs, p.Id) >= 0) bad += p.Id + " ";
            Check("No diner food: no supplier rep hands out its goods; hot dogs as before", bad == "" && l.Exists(p => p.ItemId == Catalog.HotDog), bad);
            n.BuyUpgrade("mac_cheese_recipe");
            l = P7Samples(n);
            Check("With the mac and cheese recipe the rep may bring macaroni, not ribs", l.Exists(p => p.Id == "bulk_macaroni") && !l.Exists(p => p.Id == "butcher_ribs"), "");
        }

        private static void CheckPack10Chance()
        {
            Simulation s = P10Resto(11003, "lowrent", false);
            string bad = "";
            if (s.DinerChance() != 0) bad += "none " + F(s.DinerChance()) + " ";
            double[] want = { 0.2, 0.4, 0.45, 0.45 };
            for (int i = 0; i < Pack10Mains.Length; i++)
            {
                if (!s.BuyUpgrade(Pack10Recipes[i])) throw new Exception("refused " + Pack10Recipes[i]);
                if (!Near(s.DinerChance(), want[i], 1e-9)) bad += (i + 1) + " mains " + F(s.DinerChance()) + " ";
            }
            Check("Diner chance: 0.2 a diner main on sale, at most 0.45, 0 with none", bad == "", bad);
            foreach (string id in Pack10Mains) s.State.Prices.Set(id, Pricing.Fair(id) * 0.6);
            Check("Cheap diner food does not raise it above the cap", Near(s.DinerChance(), 0.45, 1e-9), F(s.DinerChance()));
            double factor = 0;
            foreach (string id in Pack10Mains) { s.State.Prices.Set(id, Pricing.Fair(id) * 1.5); factor += s.DishPriceFactorOf(id); }
            Check("Dear diner food lowers it by the average price factor", factor / 4 < 1 && Near(s.DinerChance(), 0.45 * factor / 4, 1e-9), F(s.DinerChance()) + " " + F(factor / 4));
            foreach (string id in Pack10Mains) s.State.Prices.Set(id, Pricing.Fair(id));

            int diner = 0;
            for (int i = 0; i < 4000; i++) if (P10Diner(P10Order(s))) diner++;
            Check("With the classic food on sale about 45% of American guests order from the diner menu", Near(diner / 4000.0, 0.45, 0.03), diner.ToString());
        }

        private static void CheckPack10Orders()
        {
            // a miss is the old classic order: the same dice after the cuisine pick's one draw
            Simulation a = P10Resto(11004), b = P10Resto(11004, "lowrent", false);
            a.SetOnMenu(Catalog.RootBeerFloat, false);
            int misses = 0;
            string bad = "";
            for (int i = 0; i < 300; i++)
            {
                uint state = a.State.Rng.State;
                Guest g = P10Order(a);
                if (g == null || P10Diner(g)) continue;
                misses++;
                b.State.Rng.State = state;
                b.State.Rng.Range(0.0, 1.0);
                Guest h = P10Order(b);
                if (h == null || h.Order.Text != g.Order.Text || b.State.Rng.State != a.State.Rng.State) bad = g.Order.Text + " / " + (h == null ? "none" : h.Order.Text);
            }
            Check("When the diner die misses, the classic order is exactly the old one", misses > 60 && bad == "", misses + " " + bad);

            Simulation s = P10Resto(11005);
            P10ClassicsOff(s);
            Check("All classics off: American is still wanted, by the diner prices", s.FoodLeft() && s.NewMainLeft() && Near(s.CuisineWeight(Catalog.American), Balance.Cuisine.AppealAmerican * Balance.Cuisine.FanWeight, 1e-9), F(s.CuisineWeight(Catalog.American)));
            var seen = new HashSet<string>();
            bool ok = true, takes = true, bills = true;
            string detail = "";
            for (int i = 0; i < 800; i++)
            {
                Dictionary<string, int> before = new Dictionary<string, int>();
                foreach (IngredientDef d in Catalog.Ingredients) before[d.Id] = s.State.Stock.Qty(d.Id);
                before[Catalog.HotDog] = s.State.Stock.Qty(Catalog.HotDog);
                Guest g = P10Order(s);
                if (!P10Diner(g)) { ok = false; detail = g == null ? "no order" : g.Order.Text; break; }
                Order o = g.Order;
                seen.Add(o.Dish); if (o.Side != null) seen.Add(o.Side);
                Dictionary<string, int> want = new Dictionary<string, int>();
                foreach (string id in new[] { o.Dish, o.Side })
                    if (id != null) foreach (string u in Catalog.Item(id).Uses) { int n; want.TryGetValue(u, out n); want[u] = n + 1; }
                foreach (KeyValuePair<string, int> kv in before)
                {
                    int n; want.TryGetValue(kv.Key, out n);
                    if (kv.Value - s.State.Stock.Qty(kv.Key) != n) { takes = false; detail = o.Text + " " + kv.Key; }
                }
                double bill = s.Service.Charge(g);
                double wantBill = s.State.Prices.Get(o.Dish) + (o.Side != null ? s.State.Prices.Get(o.Side) : 0) + (o.Drink != null ? s.State.Prices.Get(o.Drink) : 0);
                if (!Near(bill, wantBill, 1e-9) || o.Dessert != null) { bills = false; detail = o.Text; }
            }
            string missing = "";
            foreach (string id in Pack10) if (Catalog.Item(id).Kind != "drink" && !seen.Contains(id)) missing += id + " ";
            Check("All classics off: every American guest orders a diner main, with corn dog and mac and cheese as sides", ok && missing == "", missing + detail);
            Check("Diner orders take every ingredient (the hot dog too) and bill price + side + drink", takes && bills, detail);
            Check("They count as American for the menu mix and the day report", s.Stats.CuisineSold.ContainsKey(Catalog.American) && s.Stats.CuisineSold.Count == 1 && P10SoldLine(s).StartsWith("American: "), P10SoldLine(s));

            // switched off one at a time: never ordered; out of stock: the old rules
            s.SetOnMenu("bbq_ribs", false);
            bool none = true;
            for (int i = 0; i < 200; i++) { Guest g = P10Order(s); none &= g != null && g.Order.Dish != "bbq_ribs"; }
            Check("A switched off diner dish is not ordered", none, "");
            foreach (IngredientDef d in Catalog.Ingredients) s.State.Stock.Get(d.Id).Qty = 0;
            Check("Diner ingredients gone: no American weight, no diner chance, sold out", s.CuisineWeight(Catalog.American) == 0 && s.DinerChance() == 0 && !s.FoodLeft(), "");

            // the imported wagyu burger never comes from the diner die
            Simulation w = P10Resto(11006);
            w.State.ChaptersCompleted = 5;
            if (!w.BuyUpgrade(Catalog.UpWagyu)) throw new Exception("wagyu refused " + w.BuyBlockReason(Catalog.UpWagyu));
            w.State.Stock.Receive(Catalog.Wagyu, 3000, 5.0, 1000);
            Check("The wagyu burger is no diner main", w.Sellable(Catalog.WagyuBurger) && w.P10Mains().Count == 4 && !w.P10Mains().Contains(Catalog.WagyuBurger) && Near(w.DinerChance(), 0.45, 1e-9), string.Join(",", w.P10Mains().ToArray()));
            P10ClassicsOff(w);
            int diner = 0, wagyu = 0;
            for (int i = 0; i < 1000; i++) { Guest g = P10Order(w); if (P10Diner(g)) diner++; else if (g != null && g.Order.Dish == Catalog.WagyuBurger) wagyu++; }
            Check("Classics off with the wagyu on sale: guests take a diner dish or the wagyu, nobody leaves", diner + wagyu == 1000 && diner > 350 && wagyu > 450, diner + " " + wagyu);

            // pancakes x1.5 before 11:00
            double[] hours = { 9, 12 };
            double[] share = { 1.5 / 4.5, 0.25 };
            bad = "";
            for (int k = 0; k < 2; k++)
            {
                Simulation p = P10Resto((uint)(11007 + k));
                P10ClassicsOff(p);
                p.State.Clock.Minute = hours[k] * 60;
                int pancakes = 0;
                for (int i = 0; i < 4000; i++) { Guest g = P10Order(p); if (g != null && g.Order.Dish == "pancakes") pancakes++; }
                if (!Near(pancakes / 4000.0, share[k], 0.025)) bad += hours[k] + "h " + pancakes + " ";
            }
            Check("Pancakes are wanted x1.5 until 11:00", bad == "", bad);
        }

        private static string P10SoldLine(Simulation s) { return (string)typeof(Simulation).GetMethod("CuisineSoldLine", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(s, null); }

        private static void CheckPack10CornDog()
        {
            Simulation s = P10Resto(11010);
            P10ClassicsOff(s);
            s.SetOnMenu("mac_cheese", false);
            s.State.Stock.Get(Catalog.HotDog).Qty = 0;
            Check("No hot dogs, no corn dog", s.Avail(Catalog.CornDog) == 0, s.Avail(Catalog.CornDog).ToString());
            s.State.Stock.Receive(Catalog.HotDog, 1, 4.0, 1);
            int corn = 0;
            bool billed = true;
            for (int i = 0; i < 300; i++)
            {
                Guest g = P10Order(s);
                if (g == null) { billed = false; continue; }
                if (g.Order.Side != Catalog.CornDog) continue;
                corn++;
                double bill = s.Service.Charge(g);
                billed &= Near(bill, s.State.Prices.Get(g.Order.Dish) + s.State.Prices.Get(Catalog.CornDog) + (g.Order.Drink != null ? s.State.Prices.Get(g.Order.Drink) : 0), 1e-9);
            }
            Check("The last hot dog sells as one corn dog, billed right; the stock stays at 0", corn == 1 && billed && s.State.Stock.Qty(Catalog.HotDog) == 0 && s.Avail(Catalog.CornDog) == 0 && s.Avail(Catalog.HotDog) == 0, corn + " " + s.State.Stock.Qty(Catalog.HotDog));
            s.State.Warmer.Get(Catalog.HotDog).Items.Add(new WarmerItem { Quality = 4 });
            Check("A hot dog already in the warmer is not a corn dog", s.Avail(Catalog.HotDog) == 1 && s.Avail(Catalog.CornDog) == 0, "");
            MenuItemDef cd = Catalog.Item(Catalog.CornDog);
            Simulation c = P10Resto(11011);
            Check("A corn dog costs a hot dog plus batter", Near(c.PortionCost(cd), c.State.Stock.AvgCost(Catalog.HotDog) + c.State.Stock.AvgCost(Catalog.BatterMix), 1e-9), F(c.PortionCost(cd)));
        }

        private static void CheckPack10Drinks()
        {
            Simulation s = P10Resto(11012);
            P10ClassicsOff(s);
            int drinks = 0, floats = 0;
            for (int i = 0; i < 4000; i++) { Guest g = P10Order(s); if (g == null || g.Order.Drink == null) continue; drinks++; if (g.Order.Drink == Catalog.RootBeerFloat) floats++; }
            // 20% straight away, then 3% of the rest
            Check("A diner drinker takes a root beer float about 22% of the time", drinks > 800 && Near((double)floats / drinks, 0.224, 0.03), floats + " / " + drinks);
            Simulation o = P10Resto(11013);
            foreach (IngredientDef i in Catalog.Ingredients) o.State.Stock.Get(i.Id).Qty = 0;
            drinks = 0; floats = 0;
            for (int i = 0; i < 4000; i++) { Guest g = P10Order(o); if (g == null || g.Order.Drink == null) continue; drinks++; if (g.Order.Drink == Catalog.RootBeerFloat) floats++; }
            Check("Other orders take a float about 3% of the time", drinks > 800 && Near((double)floats / drinks, 0.03, 0.015), floats + " / " + drinks);
            o.State.Stock.Get(Catalog.RootBeerFloat).Qty = 0;
            floats = 0;
            for (int i = 0; i < 300; i++) { Guest g = P10Order(o); if (g != null && g.Order.Drink == Catalog.RootBeerFloat) floats++; }
            Check("Out of root beer: nobody gets one", floats == 0, floats.ToString());
        }

        private static void CheckPack10People()
        {
            Simulation s = P10Resto(11014);
            Regular reg = s.State.Regulars.All.Find(x => x.Def.Street == null);
            bool classic = true;
            for (int i = 0; i < 100; i++)
            {
                Guest r = P10Order(s, reg), c = P10Order(s, null, true);
                classic &= r != null && c != null && r.Order.Dish == null && c.Order.Dish == null && r.Order.Side == null && c.Order.Side == null;
            }
            Check("Regulars and critics keep their classic orders", reg != null && classic, "");
            P10ClassicsOff(s);
            Check("With every classic off they leave, as with any other menu", P10Order(s, reg) == null && P10Order(s, null, true) == null, "");

            bool veg = true;
            for (int i = 0; i < 100; i++)
            {
                Guest g = P10Order(s, null, false, "vegetarian");
                veg &= g != null && g.Order.Dish == "pancakes" && (g.Order.Side == null || g.Order.Side == "mac_cheese");
            }
            Check("Classics off: a vegetarian gets pancakes, maybe with mac and cheese", veg, "");
            Check("The kids' plate can be a diner main", s.SetKidsMenu(true) && s.KidsPlateReady, "");

            Simulation b = P10Resto(11015, "park");
            IMachines(b, "oven");
            b.BuyUpgrade("cheese_bagel_recipe");
            foreach (string id in new[] { "margherita", "pepperoni_pizza", "garlic_bread" }) b.SetOnMenu(id, false);
            b.State.Day = 6; b.State.Clock.Minute = 8 * 60;
            bool brunch = b.BrunchNow;
            b.SetOnMenu("pancakes", false);
            Check("Pancakes and a Caf\u00e9 main make a weekend brunch", brunch && !b.BrunchNow, "");
        }

        private static void CheckPack10Cooking()
        {
            Crew c = KAlone();
            double grill = ServiceLine.GrillSeconds(c.Lead.Cook) * c.Lead.CookMult;
            WalkExtras w = new WalkExtras();
            double a = ServiceLine.PhaseSeconds(ServicePhase.Cook, new Order { Dish = "bbq_ribs", Side = "mac_cheese" }, c, w);
            Check("BBQ ribs 2.0 x grill; mac and cheese is 0.35 s of plating", Near(a, 2.0 * grill + 0.35, 1e-9), F(a));
            Check("Cook factors: fried chicken 1.6, cheesesteak 1.2, pancakes 1.0, corn dog 0.8",
                ServiceLine.CookFactor("fried_chicken") == 1.6 && ServiceLine.CookFactor("cheesesteak") == 1.2 && ServiceLine.CookFactor("pancakes") == 1.0 && ServiceLine.CookFactor("corn_dog") == 0.8, "");
        }

        private static void CheckPack10Save()
        {
            Simulation s = P10Resto(11016);
            s.SetOnMenu("cheesesteak", false);
            Simulation back = P7Load(P3Save(s));
            string bad = "";
            foreach (string id in Pack10) if (back.Sellable(id) != (id != "cheesesteak")) bad += id + " ";
            foreach (string u in Pack10Recipes) if (!back.Owns(u)) bad += u + " ";
            Check("Save round trip: the recipes, the switched off dish, root beer and ingredients", bad == "" && back.State.Stock.Qty(Catalog.Ribs) == s.State.Stock.Qty(Catalog.Ribs) && back.State.Stock.Qty(Catalog.RootBeerFloat) == s.State.Stock.Qty(Catalog.RootBeerFloat), bad);

            Simulation old = IResto(11017);
            int count = old.MenuCount;
            back = P7Load(P3Save(old));
            bool none = true;
            foreach (string id in Pack10) if (back.Sellable(id)) none = false;
            Check("A save without this pack loads with the same menu and none of its dishes", none && back.MenuCount == count, back.MenuCount + " " + count);

            // the pack's goods lying around, no diner recipe: same game, with the wagyu and classic food as before
            Simulation a = IResto(11018), b = IResto(11018);
            foreach (Simulation x in new[] { a, b }) { x.BuyUpgrade(Catalog.UpFryer); x.BuyUpgrade(Catalog.UpBurger); }
            foreach (string ing in new[] { Catalog.Ribs, Catalog.Macaroni, Catalog.BatterMix, Catalog.RootBeerFloat }) b.State.Stock.Receive(ing, 500, 4.0, 300);
            bool line = false;
            for (int i = 0; i < 10; i++)
            {
                RunDay(a, null);
                if (a.LastReport.CuisineLine.Contains("American")) line = true;
                CNextDay(a); RunDay(b, null); CNextDay(b);
            }
            Check("A game that never uses the pack plays the same: same seed, 10 days, same money and dice", a.Cash == b.Cash && a.State.Rng.State == b.State.Rng.State, F(a.Cash) + " " + F(b.Cash));
            Check("Classic sales still add no American line to the day report", !line, "");
            Check("The step 5.2 imports (wagyu burger, craft soda) do not count as diner food", !Simulation.IsDinerItem(Catalog.Item(Catalog.WagyuBurger)) && !Simulation.IsDinerItem(Catalog.Item(Catalog.CraftSoda)) && Simulation.IsDinerItem(Catalog.Item("corn_dog")), "");
        }
    }
}

namespace CoreCheck
{
    internal static class Pack10Access
    {
        private const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;

        public static System.Collections.Generic.List<string> P10Mains(this Cafe.Core.Simulation s)
        {
            var l = (System.Collections.Generic.List<Cafe.Core.MenuItemDef>)typeof(Cafe.Core.Simulation).GetMethod("AvailableMains", Hidden).Invoke(s, new object[] { Cafe.Core.Catalog.American });
            return l.ConvertAll(d => d.Id);
        }

        public static double DishPriceFactorOf(this Cafe.Core.Simulation s, string id)
        {
            return (double)typeof(Cafe.Core.Simulation).GetMethod("DishPriceFactor", Hidden).Invoke(s, new object[] { Cafe.Core.Catalog.Item(id) });
        }
    }
}
