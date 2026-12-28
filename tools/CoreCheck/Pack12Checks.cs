using System;
using System.Collections.Generic;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for menu pack 12 (Italian and Mexican, part 2). See docs/specs/packs-9-14-more-dishes.md.</summary>
    internal static partial class Program
    {
        private static readonly string[] Pack12 = { "risotto", "lasagna", "arancini", "focaccia", "affogato", "pozole", "tortas", "agua_fresca" };
        private static readonly string[] Pack12Recipes = { "risotto_recipe", "lasagna_recipe", "arancini_recipe", "focaccia_recipe", "affogato_recipe", "pozole_recipe", "tortas_recipe", "agua_fresca_recipe" };
        private static readonly string[] Pack12Packs = { "deli_lasagna", "deli_arborio", "deli_gelato", "mercado_hominy", "mercado_agua" };
        private static readonly string[] Pack12Italian = { "risotto", "lasagna", "arancini", "focaccia", "affogato" };

        private static void CheckPack12()
        {
            CheckPack12Catalogue();
            CheckPack12Gates();
            CheckPack12Orders();
            CheckPack12Affogato();
            CheckPack12Drinks();
            CheckPack12Cooking();
            CheckPack12OwnDish();
            CheckPack12Save();
        }

        private static void CheckPack12Catalogue()
        {
            string[] names = { "Mushroom risotto", "Lasagna", "Arancini", "Focaccia", "Affogato", "Pozole", "Torta", "Agua fresca" };
            double[] price = { 11, 13, 6, 4, 5, 10, 9, 3 }, lo = { 3.5, 4.5, 2, 1.5, 1.5, 3.5, 3, 1 }, hi = { 27.5, 32.5, 15, 10, 12.5, 25, 22.5, 7.5 }, recipe = { 160, 200, 110, 60, 70, 150, 120, 50 };
            string[] kind = { "main", "main", "side", "side", "dessert", "main", "main", "drink" };
            string[] machine = { "pasta", "oven", "fryer", "oven", null, "steamer", "plancha", null };
            string[] uses = { "arborio,cream,vegetables", "lasagna_sheets,taco_meat,tomato_sauce,mozzarella", "arborio,mozzarella", "dough", "gelato", "hominy,pork_belly,tortillas", "baguette,taco_meat,avocados", "" };
            string bad = "";
            for (int i = 0; i < Pack12.Length; i++)
            {
                MenuItemDef d = Catalog.Item(Pack12[i]);
                if (d == null) { bad += Pack12[i] + " missing "; continue; }
                bool italian = Array.IndexOf(Pack12Italian, d.Id) >= 0, veg = d.Id == "risotto" || d.Id == "arancini" || d.Id == "focaccia";
                if (d.Name != names[i] || d.Cuisine != (italian ? Catalog.Italian : Catalog.Mexican) || !d.RestaurantOnly || d.TableOnly || d.Spicy || d.Kind != kind[i] || d.Vegetarian != veg || d.IsDrink != (kind[i] == "drink") || !Simulation.CanSwitchOff(d.Id)) bad += d.Id + " flags ";
                if (d.DefaultPrice != price[i] || d.MinPrice != lo[i] || d.MaxPrice != hi[i]) bad += d.Id + " price ";
                if (d.Machine != machine[i] || d.AlsoNeeds != null) bad += d.Id + " machine ";
                if (string.Join(",", d.Uses ?? new string[0]) != uses[i]) bad += d.Id + " uses ";
                UpgradeDef u = Catalog.Upgrade(d.RequiresUpgrade);
                if (u == null || u.Id != Pack12Recipes[i] || !u.IsRecipe || u.Price != recipe[i] || u.NeedsSupplier != (italian ? Catalog.SupDeli : Catalog.SupMercado) || !u.NeedsRestaurant || u.NeedsSupplierLevel != 0) bad += d.Id + " recipe ";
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
            Check("Menu pack 12: the 8 Italian and Mexican items with their names, prices, ingredients, machines and recipes at a fair food cost", bad == "", bad);

            int[] portions = { 30, 30, 24, 30, 24 };
            double[] cash = { 18, 18, 20, 12, 12 };
            string[] from = { Catalog.SupDeli, Catalog.SupDeli, Catalog.SupDeli, Catalog.SupMercado, Catalog.SupMercado };
            string[] groups = { "H", "H", "G", "H", "F" };
            string[] market = { "grain", "grain", "dairy", "grain", "veg" };
            bad = "";
            for (int i = 0; i < Pack12Packs.Length; i++)
            {
                ProductDef p = Catalog.Product(Pack12Packs[i]);
                if (p == null || p.SupplierId != from[i] || p.Portions != portions[i] || p.PackPrice != cash[i] || p.Quality != 4
                    || Catalog.GroupOf(p.ItemId).Id != groups[i] || MarketCatalog.GroupOf(p.ItemId) != market[i]) bad += Pack12Packs[i] + " ";
            }
            Check("The five new packs: supplier, portions, price, quality, keeping group and market group", bad == "", bad);
            Check("Diet flags: gelato milk and egg, lasagna sheets gluten and egg, risotto rice and hominy none",
                Catalog.Ingredient("gelato").Has == (FoodFlags.Dairy | FoodFlags.Egg) && Catalog.Ingredient("lasagna_sheets").Has == (FoodFlags.Gluten | FoodFlags.Egg)
                && Catalog.Ingredient("arborio").Has == FoodFlags.None && Catalog.Ingredient("hominy").Has == FoodFlags.None, "");
            Check("Risotto, arancini and focaccia suit a vegetarian, lasagna, pozole and torta do not; risotto and agua fresca suit no-gluten, focaccia and lasagna do not",
                Simulation.Fits("risotto", "vegetarian") && Simulation.Fits("arancini", "vegetarian") && Simulation.Fits("focaccia", "vegetarian")
                && !Simulation.Fits("lasagna", "vegetarian") && !Simulation.Fits("pozole", "vegetarian") && !Simulation.Fits("tortas", "vegetarian")
                && Simulation.Fits("risotto", "gluten") && Simulation.Fits("agua_fresca", "gluten") && !Simulation.Fits("focaccia", "gluten") && !Simulation.Fits("lasagna", "gluten")
                && !Simulation.Fits("affogato", "dairy") && !Simulation.Fits("affogato", "vegan"), "");
            int dishes = 0;
            foreach (MenuItemDef d in Catalog.Items) if (d.RestaurantOnly) dishes++;
            Check("173 restaurant items, 117 ingredients, still 24 suppliers and 14 restaurant cuisines",
                dishes == 173 && Catalog.Ingredients.Length == 117 && Catalog.Suppliers.Length == 24 && Catalog.DishCuisines.Length == 14,
                dishes + " " + Catalog.Ingredients.Length + " " + Catalog.Suppliers.Length);
            Check("Focaccia shares the pizza dough", Catalog.UsedByText("dough").Contains("Focaccia"), Catalog.UsedByText("dough"));
        }

        /// <summary>A restaurant with the pack's Italian or Mexican half, full shelves and no classic food.</summary>
        private static Simulation P12Resto(uint seed, bool italian)
        {
            Simulation s = IResto(seed, "park");
            if (italian) { IMachines(s, "oven", "pasta"); if (!s.HasFryer && !s.BuyUpgrade(Catalog.UpFryer)) throw new Exception("no fryer"); }
            else { IMachines(s, "plancha", "steamer"); if (!s.BuyUpgrade(Catalog.UpHorchata)) throw new Exception("no horchata"); }
            for (int i = 0; i < Pack12.Length; i++)
                if ((Array.IndexOf(Pack12Italian, Pack12[i]) >= 0) == italian && !s.BuyUpgrade(Pack12Recipes[i])) throw new Exception("refused " + Pack12Recipes[i] + " " + s.BuyBlockReason(Pack12Recipes[i]));
            ISupplies(s, 3000);
            foreach (string id in new[] { Catalog.Soda, Catalog.Horchata, Catalog.AguaFresca }) s.State.Stock.Receive(id, 3000, 4.0, 1000);
            INoClassicFood(s);
            s.State.Deals.StampOn = false;
            s.State.Day = 2;
            s.State.Clock.Minute = 12 * 60;
            return s;
        }

        private static void CheckPack12Gates()
        {
            Simulation stand = CSim(11200);
            stand.State.ChaptersCompleted = 3;
            string bad = "";
            foreach (string u in Pack12Recipes) if (stand.BuyBlockReason(u) != "Only at a restaurant.") bad += u + ": " + stand.BuyBlockReason(u) + " ";
            Check("At the stand all eight new recipes are refused", bad == "", bad);

            Simulation s = IResto(11201);
            IMachines(s, "oven", "pasta", "plancha", "steamer");
            foreach (string id in Pack12) if (s.Sellable(id) || s.OwnsItem(id)) bad += id + " ";
            Check("The machines alone bring none of the pack: all eight are recipes", bad == "", bad);
            string reps = "";
            foreach (ProductDef p in P7Samples(s)) if (Array.IndexOf(Pack12Packs, p.Id) >= 0 || p.Id == "bakery_baguette" || p.Id == "farm_vegetables") reps += p.Id + " ";
            Check("Without the pack's dishes no supplier rep hands out its goods (nor baguettes or vegetables)", reps == "", reps);
            Check("Arancini needs the fryer", !s.HasFryer && !s.BuyUpgrade("arancini_recipe"), "");
            s.BuyUpgrade("tortas_recipe");
            List<ProductDef> l = P7Samples(s);
            Check("With the torta recipe the rep may bring baguettes, nothing else of the pack",
                l.Exists(p => p.Id == "bakery_baguette") && !l.Exists(p => Array.IndexOf(Pack12Packs, p.Id) >= 0 || p.Id == "farm_vegetables"), "");
            s.BuyUpgrade("risotto_recipe");
            l = P7Samples(s);
            Check("With the risotto recipe the rep may bring risotto rice and vegetables", l.Exists(p => p.Id == "deli_arborio") && l.Exists(p => p.Id == "farm_vegetables") && !l.Exists(p => p.Id == "deli_gelato"), "");

            Simulation n = IResto(11202);
            n.BuyUpgrade("fryer");
            foreach (string u in Pack12Recipes) if (!n.BuyUpgrade(u)) bad += u + ": " + n.BuyBlockReason(u) + " ";
            string on = "";
            foreach (string id in Pack12) if (n.Sellable(id)) on += id + " ";
            Check("Without the four machines only arancini, affogato and agua fresca are on sale", bad == "" && on == "arancini affogato agua_fresca ", bad + on);
            IMachines(n, "oven", "pasta", "plancha", "steamer");
            foreach (string id in Pack12) if (!n.OwnsItem(id)) bad += id + " ";
            Check("They can be switched off and on", bad == "" && n.SetOnMenu("affogato", false) && !n.Sellable("affogato") && n.SetOnMenu("affogato", true) && n.Sellable("affogato"), bad);
        }

        private static void CheckPack12Orders()
        {
            foreach (bool italian in new[] { true, false })
            {
                Simulation s = P12Resto(italian ? 11210u : 11211u, italian);
                var seen = new HashSet<string>();
                bool takes = true, bills = true, right = true;
                string detail = "", cuisine = italian ? Catalog.Italian : Catalog.Mexican;
                for (int i = 0; i < 1000; i++)
                {
                    Dictionary<string, int> before = new Dictionary<string, int>();
                    foreach (IngredientDef d in Catalog.Ingredients) before[d.Id] = s.State.Stock.Qty(d.Id);
                    Guest g = IOrder(s);
                    if (g == null || g.Order.Dish == null) { right = false; continue; }
                    Order o = g.Order;
                    seen.Add(o.Dish); if (o.Side != null) seen.Add(o.Side); if (o.Dessert != null) seen.Add(o.Dessert); if (o.Drink != null) seen.Add(o.Drink);
                    Dictionary<string, int> want = new Dictionary<string, int>();
                    double bill = s.Service.Charge(g), wantBill = 0;
                    foreach (string id in new[] { o.Dish, o.Side, o.Dessert })
                    {
                        if (id == null) continue;
                        right &= Catalog.Item(id).Cuisine == cuisine;
                        wantBill += s.State.Prices.Get(id);
                        int count = id == o.Dish ? o.DishCount : 1;
                        foreach (string u in Catalog.Item(id).Uses) { int n; want.TryGetValue(u, out n); want[u] = n + count; }
                    }
                    if (o.Dish == Catalog.Tacos) wantBill += (o.DishCount - 1) * s.State.Prices.Get(o.Dish);
                    if (o.Drink != null) wantBill += s.State.Prices.Get(o.Drink);
                    foreach (KeyValuePair<string, int> kv in before)
                    {
                        int n; want.TryGetValue(kv.Key, out n);
                        if (kv.Value - s.State.Stock.Qty(kv.Key) != n) { takes = false; detail = o.Text + " " + kv.Key; }
                    }
                    if (!Near(bill, wantBill, 1e-9)) { bills = false; detail = o.Text; }
                }
                string missing = "";
                foreach (string id in Pack12) if ((Array.IndexOf(Pack12Italian, id) >= 0) == italian && !seen.Contains(id)) missing += id + " ";
                string who = italian ? "Italian" : "Mexican";
                Check(who + " guests order every one of the pack's " + who + " items", right && missing == "", missing);
                Check(who + " orders take every ingredient and bill dish + side + dessert + drink", takes && bills, detail);
            }
        }

        private static void CheckPack12Affogato()
        {
            // tiramisu and affogato: half each, outside 11:00-16:00; affogato 1.5 to 1 inside, and dessert itself stays 20%
            Simulation s = P12Resto(11220, true);
            if (!s.BuyUpgrade("tiramisu_recipe")) throw new Exception("no tiramisu");
            double[] hours = { 10.5, 11, 13, 15.9, 16, 18 };
            double[] share = { 0.5, 0.6, 0.6, 0.6, 0.5, 0.5 };
            string bad = "";
            for (int k = 0; k < hours.Length; k++)
            {
                s.State.Clock.Minute = hours[k] * 60;
                ISupplies(s, 20000);
                int aff = 0, any = 0;
                for (int i = 0; i < 12000; i++) { Guest g = IOrder(s); if (g == null || g.Order.Dessert == null) continue; any++; if (g.Order.Dessert == "affogato") aff++; }
                if (!Near((double)aff / any, share[k], 0.03) || !Near(any / 12000.0, 0.20, 0.015)) bad += hours[k] + "h " + aff + "/" + any + " ";
            }
            Check("Affogato counts x1.5 in the dessert pick from 11:00 to 16:00, desserts are no more common", bad == "", bad);
        }

        /// <summary>n orders: how many drinks, and how many of them agua fresca.</summary>
        private static double P12Agua(Simulation s, int n)
        {
            // full shelves again, except for what the check emptied
            bool food = s.State.Stock.Qty(Catalog.Tortillas) > 0, hasAgua = s.State.Stock.Qty(Catalog.AguaFresca) > 0;
            if (food) ISupplies(s, 40000);
            foreach (string id in new[] { Catalog.Soda, Catalog.Horchata, Catalog.HotDog }) if (food ? id != Catalog.HotDog : true) s.State.Stock.Receive(id, 40000, 4.0, 1000);
            if (hasAgua) s.State.Stock.Receive(Catalog.AguaFresca, 40000, 4.0, 1000);
            int drinks = 0, agua = 0;
            for (int i = 0; i < n; i++)
            {
                Guest g = IOrder(s);
                if (g == null || g.Order.Drink == null) continue;
                drinks++;
                if (g.Order.Drink == Catalog.AguaFresca) agua++;
            }
            return drinks < n / 5 ? -1 : (double)agua / drinks;
        }

        private static void CheckPack12Drinks()
        {
            Simulation s = P12Resto(11230, false);
            s.SetOnMenu(Catalog.Horchata, false);
            double spring = P12Agua(s, 6000);
            Check("A Mexican drinker: agua fresca 35% straight away, 4% of the rest", Near(spring, 0.35 + 0.65 * 0.04, 0.025), F(spring));
            s.State.Day = 16;
            double summer = P12Agua(s, 6000);
            Check("...both x1.5 in summer", s.Season == Season.Summer && Near(summer, 0.525 + 0.475 * 0.06, 0.025), F(summer));
            s.State.Day = 2;
            s.SetOnMenu(Catalog.Horchata, true);
            double both = P12Agua(s, 8000), want = 0.65 * 0.35 + 0.65 * 0.65 * 0.92 * 0.04;
            Check("With horchata too, agua fresca only rolls when horchata missed", Near(both, want, 0.02), F(both) + " want " + F(want));
            s.State.Stock.Get(Catalog.AguaFresca).Qty = 0;
            Check("Out of agua fresca: nobody gets one", P12Agua(s, 400) == 0, "");

            Simulation o = P12Resto(11231, false);
            o.SetOnMenu(Catalog.Horchata, false);
            foreach (IngredientDef i in Catalog.Ingredients) o.State.Stock.Get(i.Id).Qty = 0;
            o.State.Stock.Receive(Catalog.HotDog, 9000, 4.0, 1000);
            o.State.Stock.Receive(Catalog.Soda, 9000, 4.0, 1000);
            o.State.Stock.Receive(Catalog.AguaFresca, 9000, 4.0, 1000);
            double any = P12Agua(o, 8000);
            o.State.Day = 16;
            double anySummer = P12Agua(o, 8000);
            Check("Other orders: agua fresca about 4%, 6% in summer", Near(any, 0.04, 0.012) && Near(anySummer, 0.06, 0.012), F(any) + " " + F(anySummer));
        }

        private static void CheckPack12Cooking()
        {
            Check("Cook factors: risotto 1.9, lasagna 2.0, arancini and focaccia 0.9, pozole 1.6, torta 1.0",
                ServiceLine.CookFactor("risotto") == 1.9 && ServiceLine.CookFactor("lasagna") == 2.0 && ServiceLine.CookFactor("arancini") == 0.9
                && ServiceLine.CookFactor("focaccia") == 0.9 && ServiceLine.CookFactor("pozole") == 1.6 && ServiceLine.CookFactor("tortas") == 1.0, "");
            Crew c = KAlone();
            double grill = ServiceLine.GrillSeconds(c.Lead.Cook) * c.Lead.CookMult;
            double a = ServiceLine.PhaseSeconds(ServicePhase.Cook, new Order { Dish = "lasagna", Dessert = "affogato" }, c, new WalkExtras());
            Check("Lasagna 2.0 x grill; affogato is 0.35 s of plating", Near(a, 2.0 * grill + 0.35, 1e-9), F(a));
            Check("Arancini go in the fryer (a power cut stops them)", Catalog.IsFryerItem("arancini") && !Catalog.IsFryerItem("focaccia"), "");
        }

        private static void CheckPack12OwnDish()
        {
            Check("Your own dish can use risotto rice as a base and hominy as an extra",
                OwnDishCatalog.BasePart("arborio") != null && OwnDishCatalog.ExtraPart("hominy") != null && OwnDishCatalog.ExtraPart("hominy").Tags == "W", "");
        }

        private static void CheckPack12Save()
        {
            Simulation s = P12Resto(11270, true);
            s.SetOnMenu("focaccia", false);
            Simulation back = P7Load(P3Save(s));
            string bad = "";
            foreach (string id in Pack12Italian) if (back.Sellable(id) != (id != "focaccia")) bad += id + " ";
            for (int i = 0; i < 5; i++) if (!back.Owns(Pack12Recipes[i])) bad += Pack12Recipes[i] + " ";
            Check("Save round trip: the recipes, the switched off dish and the ingredients", bad == "" && back.State.Stock.Qty(Catalog.Gelato) == s.State.Stock.Qty(Catalog.Gelato), bad);

            Simulation old = IResto(11271);
            IMachines(old, "oven", "pasta", "plancha", "steamer");
            int count = old.MenuCount;
            back = P7Load(P3Save(old));
            bool none = true;
            foreach (string id in Pack12) if (back.Sellable(id)) none = false;
            Check("A save from before this pack loads with the same menu and none of its dishes", none && back.MenuCount == count, back.MenuCount + " " + count);

            // an Italian and Mexican game without the pack: its goods lying around change nothing over 10 days
            Simulation a = IResto(11272), b = IResto(11272);
            foreach (Simulation x in new[] { a, b })
            {
                IMachines(x, "oven", "pasta", "plancha", "steamer");
                x.BuyUpgrade(Catalog.UpHorchata);
                ISupplies(x, 500);
                foreach (string id in new[] { Catalog.LasagnaSheets, Catalog.Arborio, Catalog.Gelato, Catalog.Hominy }) x.State.Stock.Get(id).Qty = 0;
                x.State.Stock.Receive(Catalog.Horchata, 500, 4.0, 300);
            }
            foreach (string id in new[] { Catalog.LasagnaSheets, Catalog.Arborio, Catalog.Gelato, Catalog.Hominy, Catalog.AguaFresca }) b.State.Stock.Receive(id, 500, 4.0, 300);
            for (int i = 0; i < 10; i++) { RunDay(a, null); CNextDay(a); RunDay(b, null); CNextDay(b); }
            Check("A game that never uses the pack plays the same: same seed, 10 days, same money and dice", a.Cash == b.Cash && a.State.Rng.State == b.State.Rng.State, F(a.Cash) + " " + F(b.Cash));
        }
    }
}
