using System;
using System.Collections.Generic;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for menu pack 9 (Café and bakery). See docs/specs/packs-9-14-more-dishes.md.</summary>
    internal static partial class Program
    {
        private static readonly string[] Pack9 = { "quiche", "club_sandwich", "cheese_bagel", "croissant", "cheesecake", "brownie", "banana_bread", "matcha_latte" };
        private static readonly string[] Pack9Recipes = { "quiche_recipe", "club_sandwich_recipe", "cheese_bagel_recipe", "croissant_recipe", "cheesecake_recipe", "brownie_recipe", "banana_bread_recipe", "matcha_latte_recipe" };
        private static readonly string[] Pack9Packs = { "bakery_pastry", "bakery_bagels", "bakery_cake_mix", "dairy_cream_cheese", "roaster_matcha" };
        private static readonly string[] CafeClassics = { "coffee", "iced_coffee", "cocoa", "peppermint_cocoa" };

        private static void CheckPack9()
        {
            CheckPack9Catalogue();
            CheckPack9Gates();
            CheckPack9Orders();
            CheckPack9Drinks();
            CheckPack9Weights();
            CheckPack9Cooking();
            CheckPack9Own();
            CheckPack9Save();
        }

        private static void CheckPack9Catalogue()
        {
            string[] names = { "Quiche", "Club sandwich", "Cream cheese bagel", "Croissant", "Cheesecake", "Brownie", "Banana bread", "Matcha latte" };
            double[] price = { 9, 9, 6, 4, 6, 4, 4, 5 }, lo = { 3, 3, 2, 1.5, 2, 1.5, 1.5, 1.5 }, hi = { 22.5, 22.5, 15, 10, 15, 10, 10, 12.5 }, recipe = { 120, 100, 60, 60, 90, 60, 60, 60 };
            string[] kind = { "main", "main", "main", "side", "dessert", "dessert", "dessert", "drink" };
            string[] machine = { "oven", "grill", null, "oven", null, "oven", "oven", null };
            string[] uses = { "butter_pastry,eggs,cream,vegetables", "baguette,chicken,pancetta", "bagel_dough,cream_cheese", "butter_pastry", "cream_cheese,cake_mix,eggs", "cake_mix,eggs", "cake_mix", "" };
            string[] sup = { "bakery", "bakery", "bakery", "bakery", "dairy", "bakery", "bakery", "roaster" };
            string bad = "";
            for (int i = 0; i < Pack9.Length; i++)
            {
                MenuItemDef d = Catalog.Item(Pack9[i]);
                if (d == null) { bad += Pack9[i] + " missing "; continue; }
                bool veg = d.Id == "quiche" || d.Id == "cheese_bagel" || d.Id == "croissant";
                if (d.Name != names[i] || d.Cuisine != Catalog.Cafe || !d.RestaurantOnly || d.TableOnly || d.Kind != kind[i] || d.Vegetarian != veg || d.IsDrink != (kind[i] == "drink") || !Simulation.CanSwitchOff(d.Id)) bad += d.Id + " flags ";
                if (d.DefaultPrice != price[i] || d.MinPrice != lo[i] || d.MaxPrice != hi[i]) bad += d.Id + " price ";
                if (d.Machine != machine[i] || d.AlsoNeeds != null) bad += d.Id + " machine ";
                if (string.Join(",", d.Uses ?? new string[0]) != uses[i]) bad += d.Id + " uses ";
                UpgradeDef u = Catalog.Upgrade(d.RequiresUpgrade);
                if (u == null || u.Id != Pack9Recipes[i] || !u.IsRecipe || u.Price != recipe[i] || u.NeedsSupplier != sup[i] || !u.NeedsRestaurant) bad += d.Id + " recipe ";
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
            Check("Menu pack 9: the 8 Caf\u00e9 items with their names, prices, ingredients, recipes and vegetarian flags at a fair food cost", bad == "", bad);

            int[] portions = { 30, 24, 30, 24, 25 };
            double[] cash = { 15, 12, 18, 14, 18 };
            string[] from = { "bakery", "bakery", "bakery", "dairy", "roaster" };
            int[] quality = { 5, 5, 5, 5, 4 };
            string[] groups = { "G", "C", "H", "E", "H" };
            string[] market = { "grain", "grain", "grain", "dairy", "coffee" };
            bad = "";
            for (int i = 0; i < Pack9Packs.Length; i++)
            {
                ProductDef p = Catalog.Product(Pack9Packs[i]);
                if (p == null || p.SupplierId != from[i] || p.Portions != portions[i] || p.PackPrice != cash[i] || p.Quality != quality[i] || !p.RestaurantOnly
                    || Catalog.GroupOf(p.ItemId).Id != groups[i] || MarketCatalog.GroupOf(p.ItemId) != market[i]) bad += Pack9Packs[i] + " ";
            }
            Check("The five new packs: supplier, portions, price, quality, keeping group and market group; bagels and cream cheese go in the cooler",
                bad == "" && Simulation.UsesCooler(Catalog.BagelDough) && Simulation.UsesCooler(Catalog.CreamCheese) && !Simulation.UsesCooler(Catalog.ButterPastry) && !Simulation.UsesCooler(Catalog.CakeMix) && !Simulation.UsesCooler(Catalog.MatchaLatte), bad);

            Check("Diet flags: pastry gluten and milk, bagels gluten, cake mix gluten, egg and milk, cream cheese milk",
                Catalog.Ingredient("butter_pastry").Has == (FoodFlags.Gluten | FoodFlags.Dairy) && Catalog.Ingredient("bagel_dough").Has == FoodFlags.Gluten
                && Catalog.Ingredient("cake_mix").Has == (FoodFlags.Gluten | FoodFlags.Egg | FoodFlags.Dairy) && Catalog.Ingredient("cream_cheese").Has == FoodFlags.Dairy, "");
            Check("Quiche, bagel and croissant suit a vegetarian, the club sandwich does not; none suits no-gluten",
                Simulation.Fits("quiche", "vegetarian") && Simulation.Fits("cheese_bagel", "vegetarian") && Simulation.Fits("croissant", "vegetarian") && !Simulation.Fits("club_sandwich", "vegetarian")
                && !Array.Exists(Pack9, id => id != "matcha_latte" && Simulation.Fits(id, "gluten")) && !Simulation.Fits("brownie", "dairy") && !Simulation.Fits("cheesecake", "vegan"), "");

            int dishes = 0;
            foreach (MenuItemDef d in Catalog.Items) if (d.RestaurantOnly) dishes++;
            Check("173 restaurant items, 117 ingredients, still 24 suppliers", dishes == 173 && Catalog.Ingredients.Length == 117 && Catalog.Suppliers.Length == 24, dishes + " " + Catalog.Ingredients.Length + " " + Catalog.Suppliers.Length);
            Check("Caf\u00e9 is last in the restaurant cuisines, but for Local (step 9.3); Office block, Park side and Station square like it",
                Catalog.Cuisines.Length == 15 && Catalog.Cuisines[1] == Catalog.Cafe && Catalog.DishCuisines[Catalog.DishCuisines.Length - 2] == Catalog.Cafe && Catalog.CuisineName(Catalog.Cafe) == "Caf\u00e9"
                && Array.IndexOf(Catalog.Place("office").Fans, Catalog.Cafe) >= 0 && Array.IndexOf(Catalog.Place("park").Fans, Catalog.Cafe) >= 0 && Array.IndexOf(Catalog.Place("station").Fans, Catalog.Cafe) >= 0, "");
            bad = "";
            foreach (string id in CafeClassics) if (Simulation.CanSwitchOff(id)) bad += id + " ";
            Check("Coffee, iced coffee and the cocoas still cannot be switched off", bad == "", bad);
        }

        private static void CheckPack9Gates()
        {
            Simulation stand = CSim(10900);
            stand.State.ChaptersCompleted = 3;
            string bad = "";
            foreach (string u in Pack9Recipes) if (stand.BuyBlockReason(u) != "Only at a restaurant.") bad += u + ": " + stand.BuyBlockReason(u) + " ";
            Check("At the stand all eight Caf\u00e9 recipes are refused", bad == "", bad);

            Simulation s = IResto(10901);
            Check("Without food, coffee is no Caf\u00e9 dish: no Caf\u00e9 weight and no new main", s.BuyUpgrade(Catalog.UpEspresso) && s.CuisineWeight(Catalog.Cafe) == 0 && !s.NewMainLeft(), F(s.CuisineWeight(Catalog.Cafe)));
            Check("Coffee is always on the menu", s.OnMenuBlockReason(Catalog.Coffee, false) == "This item is always on the menu.", s.OnMenuBlockReason(Catalog.Coffee, false));
            foreach (string u in Pack9Recipes) if (!s.BuyUpgrade(u)) bad += u + ": " + s.BuyBlockReason(u) + " ";
            string on = "";
            foreach (string id in Pack9) if (s.Sellable(id)) on += id + " ";
            Check("Without the pizza oven only the club sandwich, bagel, cheesecake and matcha are on sale", bad == "" && on == "club_sandwich cheese_bagel cheesecake matcha_latte ", bad + on);
            IMachines(s, "oven");
            on = "";
            foreach (string id in Pack9) if (!s.Sellable(id)) on += id + " ";
            Check("The pizza oven adds quiche, croissant, brownie and banana bread", on == "", on);
            Check("Caf\u00e9 dishes and matcha can be switched off", s.SetOnMenu("quiche", false) && !s.Sellable("quiche") && s.SetOnMenu("quiche", true) && s.SetOnMenu("matcha_latte", false) && s.SetOnMenu("matcha_latte", true), "");

            Simulation n = IResto(10902);
            foreach (string id in Pack9) if (n.Sellable(id)) bad += id + " ";
            string reps = "";
            foreach (ProductDef p in P7Samples(n)) if (Array.IndexOf(Pack9Packs, p.Id) >= 0 || p.Id == "bakery_baguette" || p.Id == "farm_vegetables") reps += p.Id + " ";
            Check("No Caf\u00e9 food: no supplier rep hands out its goods (nor baguettes or vegetables)", reps == "", reps);
            n.BuyUpgrade("cheese_bagel_recipe");
            List<ProductDef> l = P7Samples(n);
            Check("With the bagel recipe the rep may bring bagels and cream cheese", l.Exists(p => p.Id == "bakery_bagels") && l.Exists(p => p.Id == "dairy_cream_cheese") && !l.Exists(p => p.Id == "bakery_pastry"), "");
        }

        /// <summary>A restaurant with the whole Café menu, full shelves and no classic food.</summary>
        private static Simulation P9Resto(uint seed, string place = "park")
        {
            Simulation s = IResto(seed, place);
            IMachines(s, "oven");
            foreach (string u in new[] { Catalog.UpEspresso, Catalog.UpCocoaPot }) if (!s.Owns(u) && !s.BuyUpgrade(u)) throw new Exception("refused " + u + " " + s.BuyBlockReason(u));
            foreach (string id in new[] { "margherita", "pepperoni_pizza", "garlic_bread" }) s.SetOnMenu(id, false);
            foreach (string u in Pack9Recipes) if (!s.BuyUpgrade(u)) throw new Exception("refused " + u + " " + s.BuyBlockReason(u));
            ISupplies(s, 3000);
            foreach (string id in new[] { Catalog.Coffee, Catalog.IcedCoffee, Catalog.Cocoa, Catalog.MatchaLatte, Catalog.Soda }) s.State.Stock.Receive(id, 3000, 4.0, 1000);
            INoClassicFood(s);
            s.State.Deals.StampOn = false;
            return s;
        }

        private static void CheckPack9Orders()
        {
            Simulation s = P9Resto(10903);
            var seen = new HashSet<string>();
            bool ok = true, takes = true, bills = true;
            string detail = "";
            for (int i = 0; i < 800; i++)
            {
                Dictionary<string, int> before = new Dictionary<string, int>();
                foreach (IngredientDef d in Catalog.Ingredients) before[d.Id] = s.State.Stock.Qty(d.Id);
                Guest g = IOrder(s);
                if (g == null || g.Order.Dish == null || Catalog.Item(g.Order.Dish).Cuisine != Catalog.Cafe) { ok = false; detail = g == null ? "no order" : g.Order.Text; break; }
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
            foreach (string id in Pack9) if (Catalog.Item(id).Kind != "drink" && !seen.Contains(id)) missing += id + " ";
            Check("With only Caf\u00e9 food, guests order every main, the croissant and all three desserts", ok && missing == "", missing + detail);
            Check("Caf\u00e9 orders take every ingredient and bill price + side + dessert + drink", takes && bills, detail);
        }

        /// <summary>n orders: how many drinks, and how many of each asked-about drink.</summary>
        private static void P9Count(Simulation s, int n, out int drinks, out int coffee, out int matcha)
        {
            drinks = 0; coffee = 0; matcha = 0;
            for (int i = 0; i < n; i++)
            {
                Guest g = IOrder(s);
                if (g == null || g.Order.Drink == null) continue;
                drinks++;
                if (g.Order.Drink == Catalog.Coffee) coffee++;
                if (g.Order.Drink == Catalog.MatchaLatte) matcha++;
            }
        }

        private static void CheckPack9Drinks()
        {
            int d, c, m;
            Simulation s = P9Resto(10904);
            P9Count(s, 3000, out d, out c, out m);
            // 25% straight away, then 4% of the rest
            Check("A Caf\u00e9 drinker takes a matcha latte about 28% of the time", d > 500 && m > d * 0.24 && m < d * 0.32, m + " / " + d);

            // coffee: the usual chance at this hour and price, doubled and never above 90% (matcha off the menu, so coffee rolls first)
            double[] hours = { 8, 13 };
            double[] priceFactor = { 1.0, 0.5 };   // the usual price; half price (the chance cap)
            string bad = "";
            for (int k = 0; k < hours.Length; k++)
            {
                s = P9Resto((uint)(10905 + k));
                s.SetOnMenu(Catalog.MatchaLatte, false);
                s.State.Clock.Minute = hours[k] * 60;
                s.State.Prices.Set(Catalog.Coffee, 3.0 * priceFactor[k]);
                double usual = Demand.NewDrinkChance(Catalog.Coffee, s.State.Clock.Hour, s.GuestPrice(Catalog.Coffee), s.TodayEvent, s.Raining, s.Season);
                double want = Math.Min(0.9, 2 * usual);
                P9Count(s, 4000, out d, out c, out m);
                if (!(d > 500 && Near((double)c / d, want, 0.04) && m == 0)) bad += "hour " + hours[k] + ": " + c + " / " + d + " want " + F(want) + " ";
            }
            Check("A Caf\u00e9 drinker takes coffee twice as often as usual, at most 90%", bad == "", bad);

            s = P9Resto(10907);
            s.State.Stock.Get(Catalog.MatchaLatte).Qty = 0;
            P9Count(s, 400, out d, out c, out m);
            Check("Out of matcha: nobody gets one", d > 50 && m == 0, m + " / " + d);
            s = P9Resto(10908);
            foreach (IngredientDef i in Catalog.Ingredients) s.State.Stock.Get(i.Id).Qty = 0;
            s.State.Stock.Receive(Catalog.HotDog, 3000, 4.0, 1000);
            P9Count(s, 3000, out d, out c, out m);
            Check("Other orders sometimes take a matcha latte (about 4%)", d > 300 && m > d * 0.02 && m < d * 0.06, m + " / " + d);
        }

        private static void CheckPack9Weights()
        {
            Simulation s = P9Resto(10910, "lowrent");
            double[] crave = { 1.6, 1.0, 1.1, 0.3, 0.2 };
            double[] hours = { 8, 12, 16, 20, 23 };
            string bad = "";
            s.State.Day = 2;
            for (int i = 0; i < hours.Length; i++)
            {
                s.State.Clock.Minute = hours[i] * 60;
                if (!Near(s.CuisineWeight(Catalog.Cafe), 0.9 * crave[i], 1e-9)) bad += hours[i] + "h " + F(s.CuisineWeight(Catalog.Cafe)) + " ";
            }
            Check("Caf\u00e9 weight on a weekday: appeal 0.9 x craving 1.6, 1.0, 1.1, 0.3, 0.2", bad == "", bad);
            bad = "";
            foreach (int day in new[] { 6, 7 })
                for (int i = 0; i < hours.Length; i++)
                {
                    s.State.Day = day;
                    s.State.Clock.Minute = hours[i] * 60;
                    if (s.TodayEvent.CuisineBoostId == Catalog.Cafe) continue;
                    if (!Near(s.CuisineWeight(Catalog.Cafe), 0.9 * crave[i] * (i < 2 ? 1.3 : 1.0), 1e-9)) bad += "day " + day + " " + hours[i] + "h " + F(s.CuisineWeight(Catalog.Cafe)) + " ";
                }
            Check("Brunch: weekend mornings and lunch x1.3, not the rest of the day", bad == "", bad);
            s.State.Day = 6;
            s.State.Clock.Minute = 8 * 60;
            s.SetOnMenu("quiche", false); s.SetOnMenu("club_sandwich", false);
            Check("Brunch needs 2 Caf\u00e9 mains on sale", !s.BrunchNow && Near(s.CuisineWeight(Catalog.Cafe), 0.9 * 1.6, 1e-9), F(s.CuisineWeight(Catalog.Cafe)));
            Simulation p = P9Resto(10911, "park");
            p.State.Day = 2; p.State.Clock.Minute = 8 * 60;
            Check("Park side is a Caf\u00e9 street: x1.3", Near(p.CuisineWeight(Catalog.Cafe), 0.9 * 1.6 * 1.3, 1e-9), F(p.CuisineWeight(Catalog.Cafe)));

            Simulation l = IResto(10912);
            l.State.ChaptersCompleted = 3;
            Check("Caf\u00e9 alone: Caf\u00e9 Specialist", P4Label(l, 0, 40) == "Caf\u00e9 Specialist", l.KnownAsName);
            Check("Caf\u00e9 + American is still a Diner, Caf\u00e9 + Italian an Italian Caf\u00e9", P4Label(l, 25, 20) == "Diner" && P4Label(l, 0, 25, 20) == "Italian Caf\u00e9", l.KnownAsName);
        }

        private static void CheckPack9Cooking()
        {
            Crew c = KAlone();
            double grill = ServiceLine.GrillSeconds(c.Lead.Cook) * c.Lead.CookMult;
            WalkExtras w = new WalkExtras();
            w.Big["oven"] = 0.3;
            double a = ServiceLine.PhaseSeconds(ServicePhase.Cook, new Order { Dish = "quiche", Side = "croissant", Dessert = "cheesecake" }, c, w);
            Check("Quiche 1.4 and croissant 0.6 x grill with an oven walk each; cheesecake is 0.35 s of plating", Near(a, 1.4 * grill + 0.3 + 0.6 * grill + 0.3 + 0.35, 1e-9), F(a));
            double b = ServiceLine.PhaseSeconds(ServicePhase.Cook, new Order { Dish = "cheese_bagel", Dessert = "brownie" }, c, w);
            Check("A bagel is only plated; brownie 0.7 x grill", Near(b, 0.35 + 0.7 * grill + 0.3, 1e-9), F(b));
            Check("Cook factors: club sandwich 0.8, banana bread 0.8", ServiceLine.CookFactor("club_sandwich") == 0.8 && ServiceLine.CookFactor("banana_bread") == 0.8, "");
        }

        private static void CheckPack9Own()
        {
            Check("Your own dish can be Caf\u00e9 food, with bagels or butter pastry as a base and cream cheese on top",
                Array.IndexOf(OwnDishCatalog.Cuisines, Catalog.Cafe) == OwnDishCatalog.Cuisines.Length - 1 && OwnDishCatalog.BasePart("bagel_dough") != null && OwnDishCatalog.BasePart("butter_pastry") != null
                && OwnDishCatalog.ExtraPart("cream_cheese") != null && OwnDishCatalog.ExtraPart("cream_cheese").Tags == "C", "");
            OwnDishDraft r = new OwnDishDraft { Cuisine = Catalog.Cafe, Base = "butter_pastry", Main = Catalog.Chicken, Style = "grilled" };
            bool grilled = OwnDishCatalog.IsComplete(r);
            r.Style = "baked";
            Check("Butter pastry has to be baked", !grilled && OwnDishCatalog.IsComplete(r), "");
        }

        private static void CheckPack9Save()
        {
            Simulation s = P9Resto(10913);
            s.SetOnMenu("brownie", false);
            Simulation back = P7Load(P3Save(s));
            string bad = "";
            foreach (string id in Pack9) if (back.Sellable(id) != (id != "brownie")) bad += id + " ";
            foreach (string u in Pack9Recipes) if (!back.Owns(u)) bad += u + " ";
            Check("Save round trip: the recipes, the switched off dish, matcha and ingredients", bad == "" && back.State.Stock.Qty(Catalog.CreamCheese) == s.State.Stock.Qty(Catalog.CreamCheese) && back.State.Stock.Qty(Catalog.MatchaLatte) == s.State.Stock.Qty(Catalog.MatchaLatte), bad);

            Simulation old = IResto(10914);
            int count = old.MenuCount;
            back = P7Load(P3Save(old));
            bool none = true;
            foreach (string id in Pack9) if (back.Sellable(id)) none = false;
            Check("A save without this pack loads with the same menu and none of its dishes", none && back.MenuCount == count, back.MenuCount + " " + count);

            // coffee and cocoa owned, no Café food: the pack's goods lying around change nothing over 10 days
            Simulation a = IResto(10915), b = IResto(10915);
            foreach (Simulation x in new[] { a, b })
            {
                x.BuyUpgrade(Catalog.UpEspresso); x.BuyUpgrade(Catalog.UpCocoaPot);
                x.State.Stock.Receive(Catalog.Coffee, 500, 4.0, 300);
            }
            foreach (string ing in new[] { Catalog.ButterPastry, Catalog.BagelDough, Catalog.CakeMix, Catalog.CreamCheese, Catalog.MatchaLatte }) b.State.Stock.Receive(ing, 500, 4.0, 300);
            bool cafeLine = false;
            for (int i = 0; i < 10; i++)
            {
                RunDay(a, null);
                if (a.LastReport.CuisineLine.Contains("Caf\u00e9")) cafeLine = true;
                CNextDay(a); RunDay(b, null); CNextDay(b);
            }
            Check("A game that never uses the pack plays the same: same seed, 10 days, same money and dice", a.Cash == b.Cash && a.State.Rng.State == b.State.Rng.State, F(a.Cash) + " " + F(b.Cash));
            Check("Coffee and cocoa sales still add no Caf\u00e9 line to the day report", !cafeLine, "");
        }
    }
}
