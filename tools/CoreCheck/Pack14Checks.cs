using System;
using System.Collections.Generic;
using System.Linq;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for menu pack 14 (Pub and Chef, part 2). See docs/specs/packs-9-14-more-dishes.md.</summary>
    internal static partial class Program
    {
        private static readonly string[] Pack14 = { "bangers_mash", "beef_pie", "loaded_wedges", "cocktail", "duck_confit", "beef_wellington", "chocolate_fondant" };
        private static readonly string[] Pack14Recipes = { "bangers_mash_recipe", "beef_pie_recipe", "loaded_wedges_recipe", "cocktail_recipe", "duck_confit_recipe", "beef_wellington_recipe", "chocolate_fondant_recipe" };
        private static readonly string[] Pack14Packs = { "butcher_sausages", "farm_mash", "import_cocktails", "import_wellington" };
        private static readonly string[] Pack14Pub = { "bangers_mash", "beef_pie", "loaded_wedges", "cocktail" };
        private static readonly string[] Pack14Chef = { "duck_confit", "beef_wellington", "chocolate_fondant" };

        private static void CheckPack14()
        {
            CheckPack14Catalogue();
            CheckPack14Gates();
            CheckPack14Machines();
            CheckPack14PubOrders();
            CheckPack14Cocktail();
            CheckPack14ChefOrders();
            CheckPack14Cooking();
            CheckPack14OwnDish();
            CheckPack14Save();
        }

        private static void CheckPack14Catalogue()
        {
            string[] names = { "Bangers and mash", "Beef and ale pie", "Loaded wedges", "Cocktail", "Duck confit", "Beef Wellington", "Chocolate fondant" };
            double[] price = { 11, 13, 6, 9, 24, 38, 9 }, lo = { 3.5, 4.5, 2, 3, 8, 12.5, 3 }, hi = { 27.5, 32.5, 15, 22.5, 60, 95, 22.5 }, recipe = { 130, 180, 90, 150, 280, 450, 150 };
            string[] kind = { "main", "main", "side", "drink", "main", "main", "dessert" };
            string[] machine = { "grill", "oven", "fryer", "bar", "range", "range", "range" };
            string[] also = { "bar", "bar", "bar", null, null, null, null };
            string[] uses = { "sausages,potatoes_mash", "stewing_beef,butter_pastry,vegetables", "potatoes_mash,pancetta,mozzarella", "", "duck,vegetables,cream", "puff_beef,vegetables", "cake_mix,eggs,cream" };
            string[] supplier = { "butcher", Catalog.SupAsian, "farm", Catalog.SupImport, Catalog.SupAsian, Catalog.SupImport, "bakery" };
            string[] needs = { null, null, Catalog.UpFryer, Catalog.UpLicence, null, null, null };
            string bad = "";
            for (int i = 0; i < Pack14.Length; i++)
            {
                MenuItemDef d = Catalog.Item(Pack14[i]);
                if (d == null) { bad += Pack14[i] + " missing "; continue; }
                bool chef = Array.IndexOf(Pack14Chef, d.Id) >= 0;
                if (d.Name != names[i] || d.Cuisine != (chef ? Catalog.Chef : Catalog.Pub) || !d.RestaurantOnly || d.TableOnly != chef || d.MinGroup != (chef ? 1 : 0) || d.Kind != kind[i] || d.Vegetarian || d.Spicy
                    || d.IsDrink != (d.Id == "cocktail") || d.Alcohol != (d.Id == "cocktail") || d.OnlyIn != null || !Simulation.CanSwitchOff(d.Id)) bad += d.Id + " flags ";
                if (d.DefaultPrice != price[i] || d.MinPrice != lo[i] || d.MaxPrice != hi[i]) bad += d.Id + " price ";
                if (d.Machine != machine[i] || d.AlsoNeeds != also[i]) bad += d.Id + " machine ";
                if (string.Join(",", d.Uses ?? new string[0]) != uses[i]) bad += d.Id + " uses ";
                UpgradeDef u = Catalog.Upgrade(d.RequiresUpgrade);
                if (u == null || u.Id != Pack14Recipes[i] || !u.IsRecipe || u.Price != recipe[i] || u.NeedsSupplier != supplier[i] || u.NeedsUpgrade != needs[i] || !u.NeedsRestaurant
                    || u.UnlockChapters != (chef ? 5 : 0) || u.NeedsSupplierLevel != 0) bad += d.Id + " recipe ";
                double cost = 0;
                foreach (string ing in d.Uses ?? new[] { d.Id })
                {
                    double best = double.MaxValue;
                    foreach (ProductDef p in Catalog.Products) if (p.ItemId == ing) best = Math.Min(best, p.PerPortion);
                    if (best == double.MaxValue) bad += d.Id + " " + ing + " not sold ";
                    else cost += best;
                }
                if (cost < 0.10 * d.DefaultPrice || cost > 0.40 * d.DefaultPrice) bad += d.Id + " food cost " + F(cost) + " ";
            }
            Check("Menu pack 14: the 7 Pub and Chef dishes with their names, prices, ingredients, machines and recipes at a fair food cost", bad == "", bad);

            int[] portions = { 20, 30, 24, 6 };
            double[] cash = { 24, 12, 54, 60 };
            int[] quality = { 4, 5, 5, 5 };
            string[] from = { "butcher", "farm", Catalog.SupImport, Catalog.SupImport };
            string[] groups = { "D", "F", "H", "D" };
            string[] market = { "meat", "veg", "steady", "meat" };
            bad = "";
            for (int i = 0; i < Pack14Packs.Length; i++)
            {
                ProductDef p = Catalog.Product(Pack14Packs[i]);
                if (p == null || p.SupplierId != from[i] || p.Portions != portions[i] || p.PackPrice != cash[i] || p.Quality != quality[i] || !p.RestaurantOnly || p.OnlyIn != null
                    || Catalog.GroupOf(p.ItemId).Id != groups[i] || MarketCatalog.GroupOf(p.ItemId) != market[i]) bad += Pack14Packs[i] + " " + (p == null ? "" : MarketCatalog.GroupOf(p.ItemId)) + " ";
            }
            Check("The four new packs: supplier, portions, price, quality, keeping group and market group", bad == "", bad);
            Check("Diet flags: sausages meat gluten, mashing potatoes none, beef fillet in pastry meat gluten milk",
                Catalog.Ingredient("sausages").Has == (FoodFlags.Meat | FoodFlags.Gluten) && Catalog.Ingredient("potatoes_mash").Has == FoodFlags.None
                && Catalog.Ingredient("puff_beef").Has == (FoodFlags.Meat | FoodFlags.Gluten | FoodFlags.Dairy), "");
            Check("None of the meat dishes suits a vegetarian; bangers and the pie do not suit no-gluten; duck confit does",
                !Simulation.Fits("bangers_mash", "vegetarian") && !Simulation.Fits("loaded_wedges", "vegetarian") && !Simulation.Fits("duck_confit", "vegetarian")
                && !Simulation.Fits("bangers_mash", "gluten") && !Simulation.Fits("beef_pie", "gluten") && !Simulation.Fits("beef_wellington", "dairy") && Simulation.Fits("duck_confit", "gluten"), "");
            int dishes = 0;
            foreach (MenuItemDef d in Catalog.Items) if (d.RestaurantOnly) dishes++;
            Check("152 restaurant items, 104 ingredients, still 19 suppliers and 13 restaurant cuisines; the weekly special's choices are the same five",
                dishes == 152 && Catalog.Ingredients.Length == 104 && Catalog.Suppliers.Length == 19 && Catalog.DishCuisines.Length == 13 && Catalog.ChefSpecials.Length == 5,
                dishes + " " + Catalog.Ingredients.Length + " " + Catalog.Suppliers.Length);
        }

        /// <summary>A Pub with Chapter 5 done, licence, bar, taps, fryer and oven, every pack 14 Pub recipe, full shelves and no classic food. 13:00.</summary>
        private static Simulation P14Pub(uint seed, bool recipes = true, bool draft = true)
        {
            Simulation s = PubResto(seed, false);
            s.State.ChaptersCompleted = 5;
            IMachines(s, "oven");
            foreach (string id in new[] { Catalog.Margherita, Catalog.PepperoniPizza, Catalog.GarlicBread }) s.SetOnMenu(id, false);
            if (recipes) for (int i = 0; i < 4; i++) PubBuy(s, Pack14Recipes[i]);
            ISupplies(s, 6000);
            s.State.Stock.Receive(Catalog.Soda, 6000, 4.0, 1000);
            if (recipes) s.State.Stock.Receive(Catalog.Cocktail, 6000, 5.0, 1000);
            if (draft) s.State.Stock.Receive(Catalog.DraftBeer, 6000, 4.0, 1000);
            INoClassicFood(s);
            s.State.Deals.StampOn = false;
            s.State.TodayEventId = Catalog.EventQuiet;
            s.State.Weather.On = false;
            return s;
        }

        private static void CheckPack14Gates()
        {
            Simulation stand = CSim(11400);
            stand.State.ChaptersCompleted = 5;
            string bad = "";
            foreach (string u in Pack14Recipes) if (stand.BuyBlockReason(u) != "Only at a restaurant.") bad += u + ": " + stand.BuyBlockReason(u) + " ";
            Check("At the stand all seven new recipes are refused", bad == "", bad);

            Simulation four = IResto(11401);
            four.State.ChaptersCompleted = 4;
            foreach (string u in new[] { "duck_confit_recipe", "beef_wellington_recipe", "chocolate_fondant_recipe" })
                if (four.BuyBlockReason(u) != "Opens after Chapter 5.") bad += u + ": " + four.BuyBlockReason(u) + " ";
            Check("With 4 chapters done the three Chef recipes stay closed", bad == "", bad);

            Simulation s = IResto(11402);
            s.State.ChaptersCompleted = 5;
            Check("The cocktail needs the alcohol licence; loaded wedges need the fryer", s.BuyBlockReason("cocktail_recipe") == "Needs the Alcohol licence first."
                && s.BuyBlockReason("loaded_wedges_recipe") == "Needs the Fryer first.", s.BuyBlockReason("cocktail_recipe") + " / " + s.BuyBlockReason("loaded_wedges_recipe"));
            PubBuy(s, Catalog.UpFryer); PubBuy(s, Catalog.UpLicence);
            IMachines(s, "bar", "oven", "range");
            foreach (string id in Pack14) if (s.Sellable(id) || s.OwnsItem(id)) bad += id + " ";
            Check("The machines and the licence alone bring none of the pack: all seven are recipes", bad == "", bad);
            string reps = "";
            foreach (ProductDef p in P7Samples(s)) if (Array.IndexOf(Pack14Packs, p.Id) >= 0 || p.Id == "asian_beef") reps += p.Id + " ";
            Check("Without the pack's dishes no supplier rep hands out its goods, nor stewing beef", reps == "", reps);
            System.Reflection.MethodInfo grocery = typeof(Simulation).GetMethod("IdleGrocery", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Func<string, bool> idle = p => (bool)grocery.Invoke(s, new object[] { Catalog.Product(p) });
            Check("Older goods the pack also uses are not made \"new\": mozzarella, pancetta, cream, pastry answer as before",
                !idle("deli_mozzarella") && !idle("deli_pancetta") && !idle("deli_cream") && idle("asian_beef") && idle("butcher_sausages") && idle("farm_mash") && idle("import_wellington"), "");
            PubBuy(s, "beef_pie_recipe");
            List<ProductDef> l = P7Samples(s);
            Check("With the pie recipe the rep may bring stewing beef, none of the new packs", l.Exists(p => p.Id == "asian_beef") && !l.Exists(p => Array.IndexOf(Pack14Packs, p.Id) >= 0), "");
            PubBuy(s, "bangers_mash_recipe");
            l = P7Samples(s);
            Check("With bangers and mash the rep may bring sausages and mashing potatoes", l.Exists(p => p.Id == "butcher_sausages") && l.Exists(p => p.Id == "farm_mash"), "");
            Check("Cocktail stock is only listed once the recipe is yours", !s.CanOrderProduct(Catalog.Product("import_cocktails")), "");
            PubBuy(s, "cocktail_recipe");
            Check("...and then it can be ordered", s.CanOrderProduct(Catalog.Product("import_cocktails")) && s.Sellable("cocktail"), "");

            Simulation n = IResto(11403);
            n.State.ChaptersCompleted = 5;
            PubBuy(n, Catalog.UpFryer); PubBuy(n, Catalog.UpLicence);
            foreach (string u in Pack14Recipes) if (!n.BuyUpgrade(u)) bad += u + ": " + n.BuyBlockReason(u) + " ";
            string on = "";
            foreach (string id in Pack14) if (n.Sellable(id)) on += id + " ";
            Check("Without the bar counter, oven and range none of them is on sale", bad == "" && on == "", bad + on);
            IMachines(n, "bar", "oven", "range");
            foreach (string id in new[] { Catalog.Margherita, Catalog.PepperoniPizza, Catalog.GarlicBread }) n.SetOnMenu(id, false);   // make room among the 16
            n.SetOnMenu(Catalog.Fondant, true);
            foreach (string id in Pack14) if (!n.Sellable(id)) bad += id + " ";
            Check("With the machines all seven are on the menu and can be switched off and on",
                bad == "" && n.SetOnMenu("cocktail", false) && !n.Sellable("cocktail") && n.SetOnMenu("cocktail", true) && n.Sellable("cocktail"), bad);
        }

        private static void CheckPack14Machines()
        {
            // bangers and mash, the pie and the wedges need two machines: either one gone takes them off
            Simulation s = P14Pub(11410);
            int grill = s.State.Furniture.MachineCount("grill");
            Func<string, bool> without = role =>
            {
                List<PlacedItem> gone = s.State.Furniture.Items.Where(i => i.Def.IsMachine && i.Def.Machine == role).ToList();
                foreach (PlacedItem p in gone) s.State.Furniture.Items.Remove(p);
                bool any = gone.Count > 0;
                _p14Left = string.Join(" ", new[] { "bangers_mash", "beef_pie", "loaded_wedges", "cocktail" }.Where(id => s.OwnsItem(id)).ToArray());
                s.State.Furniture.Items.AddRange(gone);
                return any;
            };
            Check("All four Pub dishes are on sale with their machines", grill > 0 && Pack14Pub.All(id => s.Sellable(id)), "");
            Check("No bar counter: none of the four", without("bar") && _p14Left == "", _p14Left);
            Check("No oven: the pie is gone, the rest stay", without("oven") && _p14Left == "bangers_mash loaded_wedges cocktail", _p14Left);
            Check("No fryer: the wedges are gone, the rest stay", without("fryer") && _p14Left == "bangers_mash beef_pie cocktail", _p14Left);
            Check("No grill: bangers and mash is gone, the rest stay", without("grill") && _p14Left == "beef_pie loaded_wedges cocktail", _p14Left);
        }

        private static string _p14Left = "";

        /// <summary>n orders: every order takes exactly its ingredients and is billed from its prices.</summary>
        private static void P14Orders(Simulation s, int n, Func<Guest> make, string cuisine, HashSet<string> seen, ref bool takes, ref bool bills, ref bool right, ref string detail)
        {
            for (int i = 0; i < n; i++)
            {
                Dictionary<string, int> before = new Dictionary<string, int>();
                foreach (IngredientDef d in Catalog.Ingredients) before[d.Id] = s.State.Stock.Qty(d.Id);
                Guest g = make();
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
                    foreach (string u in Catalog.Item(id).Uses) { int k; want.TryGetValue(u, out k); want[u] = k + 1; }
                }
                if (o.Drink != null) wantBill += s.State.Prices.Get(o.Drink);
                foreach (KeyValuePair<string, int> kv in before)
                {
                    int k; want.TryGetValue(kv.Key, out k);
                    if (kv.Value - s.State.Stock.Qty(kv.Key) != k) { takes = false; detail = o.Text + " " + kv.Key; }
                }
                if (!Near(bill, wantBill, 1e-9)) { bills = false; detail = o.Text; }
            }
        }

        private static void CheckPack14PubOrders()
        {
            Simulation s = P14Pub(11420);
            var seen = new HashSet<string>();
            bool takes = true, bills = true, right = true;
            string detail = "";
            P14Orders(s, 1000, () => IOrder(s), Catalog.Pub, seen, ref takes, ref bills, ref right, ref detail);
            string missing = string.Join(" ", Pack14Pub.Where(id => !seen.Contains(id)).ToArray());
            Check("Pub guests order every one of the pack's Pub dishes and drinks", right && missing == "", missing);
            Check("Pub orders take every ingredient and bill dish + side + drink", takes && bills, detail);
        }

        /// <summary>Of n guests' alcoholic drinks, the share that was a cocktail; and the share of guests who drank alcohol.</summary>
        private static double P14CocktailShare(Simulation s, double hour, out double alcohol, Func<Guest> make = null, int n = 8000)
        {
            int alc = 0, hit = 0;
            foreach (string id in new[] { Catalog.Cocktail, Catalog.Cider, Catalog.DraftBeer, Catalog.Soda })
                if (s.State.Stock.Qty(id) > 0) s.State.Stock.Receive(id, n, 4.0, n * 0.5);   // never run out on the way
            ISupplies(s, 2 * n);
            INoClassicFood(s);
            Employee e = s.State.Staff.People[0];
            for (int i = 0; i < n; i++)
            {
                s.State.Clock.Minute = hour * 60;
                Guest g = make != null ? make() : new Guest();
                if (!s.Service.RollOrder(g, e, e) || g.Order.Drink == null || !Catalog.Item(g.Order.Drink).Alcohol) continue;
                alc++;
                if (g.Order.Drink == Catalog.Cocktail) hit++;
            }
            alcohol = (double)alc / n;
            return alc == 0 ? 0 : (double)hit / alc;
        }

        private static void CheckPack14Cocktail()
        {
            Simulation s = P14Pub(11430);
            foreach (string id in new[] { Catalog.Cider, Catalog.HouseBrew }) s.SetOnMenu(id, false);
            double day, night, late11;
            double before = P14CocktailShare(s, 19, out day), after = P14CocktailShare(s, 20, out night), morning = P14CocktailShare(s, 11, out late11);
            Simulation c = P14Pub(11430);   // the same guests with cider where the cocktail was
            c.SetOnMenu(Catalog.Cocktail, false);
            c.SetOnMenu(Catalog.HouseBrew, false);
            c.State.Stock.Receive(Catalog.Cider, 6000, 4.0, 1000);
            double other;
            P14CocktailShare(c, 20, out other);
            Check("From 20:00 the cocktail weighs x1.5 against the other drinks (half to three fifths); no more guests drink for it",
                Near(before, 0.5, 0.025) && Near(after, 0.6, 0.025) && Near(other, night, 0.02), F(before) + " " + F(after) + " " + F(night) + " " + F(other));
            Check("No cocktail before 12:00", morning == 0 && late11 == 0, F(late11));
            double a;
            P14CocktailShare(s, 21, out a, () => new Guest { Delivery = true }, 1000);
            Check("Never on a delivery", a == 0, F(a));
            Regular reg = s.State.Regulars.All.Find(r => r.Def.Street == null);
            P14CocktailShare(s, 21, out a, () => new Guest { Regular = reg }, 1000);
            Check("Never for a named regular", a == 0, F(a));
            s.SetOnMenu(Catalog.DraftBeer, false);
            double share = P14CocktailShare(s, 13, out a);
            Check("With only the cocktail on hand it is the Pub's alcohol", share == 1.0 && a > 0.4, F(share) + " " + F(a));
        }

        private static void CheckPack14ChefOrders()
        {
            Simulation on = ChResto(11440), off = ChResto(11440);
            foreach (Simulation x in new[] { on, off })
                for (int i = 4; i < 7; i++) PubBuy(x, Pack14Recipes[i]);
            ChStock(on); ChStock(off);
            foreach (string id in Pack14Chef) off.SetOnMenu(id, false);
            string a = "", b = "";
            for (int i = 0; i < 600; i++) a += ChOrderText(ChOrder(on, 0));
            for (int i = 0; i < 600; i++) b += ChOrderText(ChOrder(off, 0));
            for (int i = 0; i < 200; i++) a += ChOrderText(ChOrder(on, 0, null, true));
            for (int i = 0; i < 200; i++) b += ChOrderText(ChOrder(off, 0, null, true));
            Check("At the counter and by delivery the new Chef dishes are never ordered and change no dice",
                a == b && on.State.Rng.State == off.State.Rng.State && !Pack14Chef.Any(x => a.Contains(x)), "");

            var seen = new HashSet<string>();
            int mains = 0, well = 0, duck = 0;
            bool wine = true;
            for (int i = 0; i < 6000; i++)
            {
                Guest g = ChOrder(on, 1 + i % 4);
                if (g == null || !ChIsChef(g.Order.Dish)) continue;
                mains++;
                seen.Add(g.Order.Dish); if (g.Order.Dessert != null) seen.Add(g.Order.Dessert);
                if (g.Order.Dish == Catalog.BeefWellington) well++;
                if (g.Order.Dish == Catalog.DuckConfit) duck++;
                wine &= g.Order.Drink != Catalog.Cocktail;
            }
            Check("Guests at a table order all three new Chef dishes", Pack14Chef.All(x => seen.Contains(x)), string.Join(" ", seen.ToArray()));
            // mains: roast chicken, steak frites, the special, duck confit (weight 1 each) and Wellington (0.5), all at their fair price
            Check("Beef Wellington weighs half in the pick between Chef mains (1 in 9 here)",
                Near((double)well / mains, 1.0 / 9.0, 0.015) && Near((double)duck / mains, 2.0 / 9.0, 0.02), F((double)well / mains) + " " + F((double)duck / mains));

            INoClassicFood(on);
            var all = new HashSet<string>();
            bool takes = true, bills = true, right = true;
            string detail = "";
            P14Orders(on, 800, () => ChOrder(on, 1), Catalog.Chef, all, ref takes, ref bills, ref right, ref detail);
            Check("Table orders take every ingredient and bill dish + side + dessert + wine", right && takes && bills, detail);

            INoClassicFood(on);
            foreach (string id in new[] { Catalog.RoastChicken, Catalog.SteakFrites, on.SpecialPick }) on.SetOnMenu(id, false);
            Check("A kitchen with only the new Chef mains still feeds a table", ChOrder(on, 2) != null && ChOrder(on, 0) == null, "");
        }

        private static void CheckPack14Cooking()
        {
            Check("Cook factors: bangers 1.1, pie 1.7, wedges 0.8, duck confit 1.7, Wellington 2.2, fondant 0.7",
                ServiceLine.CookFactor("bangers_mash") == 1.1 && ServiceLine.CookFactor("beef_pie") == 1.7 && ServiceLine.CookFactor("loaded_wedges") == 0.8
                && ServiceLine.CookFactor("duck_confit") == 1.7 && ServiceLine.CookFactor("beef_wellington") == 2.2 && ServiceLine.CookFactor("chocolate_fondant") == 0.7, "");
        }

        private static void CheckPack14OwnDish()
        {
            Check("Your own dish can use mashing potatoes as a base and sausages (rich, savoury) as a main",
                OwnDishCatalog.BasePart("potatoes_mash") != null && OwnDishCatalog.MainPart("sausages") != null && OwnDishCatalog.MainPart("sausages").Tags == "RU", "");
        }

        private static void CheckPack14Save()
        {
            Simulation s = P14Pub(11470);
            s.SetOnMenu("loaded_wedges", false);
            Simulation back = P7Load(P3Save(s));
            string bad = "";
            foreach (string id in Pack14Pub) if (back.Sellable(id) != (id != "loaded_wedges") || !back.Owns(id + "_recipe")) bad += id + " ";
            Check("Save round trip: the recipes, the switched off dish and the new stock", bad == "" && back.State.Stock.Qty(Catalog.Sausages) == s.State.Stock.Qty(Catalog.Sausages)
                && back.State.Stock.Qty(Catalog.Cocktail) == s.State.Stock.Qty(Catalog.Cocktail), bad);

            Simulation old = IResto(11471);
            old.State.ChaptersCompleted = 5;
            IMachines(old, "bar", "oven", "range");
            int count = old.MenuCount;
            back = P7Load(P3Save(old));
            Check("A save from before this pack loads with the same menu and none of its dishes", !Pack14.Any(id => back.Sellable(id)) && back.MenuCount == count, back.MenuCount + " " + count);

            // a Pub and Chef game without the pack: its goods lying around change nothing over 10 days
            string[] goods = { Catalog.Sausages, Catalog.MashPotatoes, Catalog.PuffBeef };
            Simulation a = ChResto(11472), b = ChResto(11472);
            foreach (Simulation x in new[] { a, b })
            {
                IMachines(x, "bar", "taps");
                WStaff(x, "w1", Stations.Waiter1, 9, 20);
                ISupplies(x, 500);
                x.State.Stock.Receive(Catalog.DraftBeer, 500, 4.0, 300);
                x.State.Clock.Minute = x.State.Clock.OpenMinute;
                foreach (string id in goods) x.State.Stock.Get(id).Qty = 0;
                x.State.Stock.Get(Catalog.Cocktail).Qty = 0;
            }
            foreach (string id in goods) b.State.Stock.Receive(id, 500, 4.0, 300);
            b.State.Stock.Receive(Catalog.Cocktail, 500, 5.0, 300);
            for (int i = 0; i < 10; i++) { RunDay(a, null); CNextDay(a); RunDay(b, null); CNextDay(b); }
            Check("A game that never uses the pack plays the same: same seed, 10 days, same money and dice", a.Cash == b.Cash && a.State.Rng.State == b.State.Rng.State, F(a.Cash) + " " + F(b.Cash));
        }
    }
}
