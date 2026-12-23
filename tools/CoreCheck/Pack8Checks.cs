using System;
using System.Collections.Generic;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for menu pack 8 (Middle Eastern). See docs/specs/pack-8-middle-eastern.md sections 6 and 8.</summary>
    internal static partial class Program
    {
        private static readonly string[] Pack8 = { "shawarma", "falafel_wrap", "hummus", "manakish", "mixed_grill", "baklava", "knafeh", "mint_tea" };
        private static readonly string[] Pack8Recipes = { "falafel_wrap_recipe", "hummus_recipe", "manakish_recipe", "mixed_grill_recipe", "baklava_recipe", "knafeh_recipe", "mint_tea_recipe" };

        private static void CheckPack8()
        {
            CheckPack8Catalogue();
            CheckPack8Machine();
            CheckPack8Samples();
            CheckPack8Orders();
            CheckPack8Drinks();
            CheckPack8Cooking();
            CheckPack8Weights();
            CheckPack8Save();
        }

        private static void CheckPack8Catalogue()
        {
            string[] names = { "Shawarma", "Falafel wrap", "Hummus plate", "Manakish", "Mixed grill", "Baklava", "Knafeh", "Mint tea" };
            double[] price = { 9, 7, 5, 7, 13, 4, 5, 3 }, lo = { 3, 2, 1.5, 2, 5, 1, 2, 0.5 }, hi = { 22, 18, 12, 18, 34, 10, 14, 8 }, recipe = { 0, 80, 50, 100, 200, 70, 110, 40 };
            string[] kind = { "main", "main", "side", "main", "main", "dessert", "dessert", "drink" };   // 5.6: mixed grill was 15, knafeh was 6
            string[] machine = { "rotisserie", "fryer", null, "grill", "grill", null, "grill", null };
            string[] uses = { "chicken,flatbread,tahini", "chickpea_mix,flatbread,tahini", "chickpea_mix,tahini,flatbread", "flatbread,zaatar_cheese", "lamb,chicken,flatbread", "baklava_box", "knafeh_mix", "" };
            string bad = "";
            for (int i = 0; i < Pack8.Length; i++)
            {
                MenuItemDef d = Catalog.Item(Pack8[i]);
                if (d == null) { bad += Pack8[i] + " missing "; continue; }
                bool veg = d.Id == "falafel_wrap" || d.Id == "manakish" || d.Id == "hummus";
                if (d.Name != names[i] || d.Cuisine != Catalog.Mideast || !d.RestaurantOnly || d.TableOnly || d.Spicy || d.Kind != kind[i] || d.Vegetarian != veg || d.IsDrink != (kind[i] == "drink") || !Simulation.CanSwitchOff(d.Id)) bad += d.Id + " flags ";
                if (d.DefaultPrice != price[i] || d.MinPrice != lo[i] || d.MaxPrice != hi[i]) bad += d.Id + " price ";
                if (d.Machine != machine[i] || d.AlsoNeeds != null) bad += d.Id + " machine ";
                if (string.Join(",", d.Uses ?? new string[0]) != uses[i]) bad += d.Id + " uses ";
                UpgradeDef u = d.RequiresUpgrade == null ? null : Catalog.Upgrade(d.RequiresUpgrade);
                if (d.Id == "shawarma" ? d.RequiresUpgrade != null : u == null || u.Id != Pack8Recipes[i - 1] || !u.IsRecipe || u.Price != recipe[i] || u.NeedsSupplier != Catalog.SupMedit || u.NeedsSupplierLevel != (d.Id == "mixed_grill" ? 1 : 0) || u.NeedsUpgrade != (d.Id == "falafel_wrap" ? "fryer" : null)) bad += d.Id + " recipe ";
                double cost = 0;
                foreach (string ing in d.Uses ?? new[] { d.Id })
                {
                    ProductDef p = Array.Find(Catalog.Products, x => x.ItemId == ing && x.SupplierId == Catalog.SupMedit);
                    if (p == null) bad += d.Id + " " + ing + " not sold ";
                    else cost += (double)p.PackPrice / p.Portions;
                }
                if (cost < 0.10 * d.DefaultPrice - 1e-9 || cost > 0.25 * d.DefaultPrice) bad += d.Id + " food cost " + F(cost) + " ";
            }
            Check("Menu pack 8: the 8 Middle Eastern items with their names, prices, ingredients, recipes and vegetarian flags at a fair food cost", bad == "", bad);

            string[] ids = { "medit_flatbread", "medit_chickpeas", "medit_tahini", "medit_lamb", "medit_zaatar", "medit_baklava", "medit_knafeh", "medit_chicken", "medit_mint_tea" };
            int[] portions = { 30, 30, 40, 16, 20, 20, 12, 20, 30 };
            double[] cash = { 9, 12, 12, 28, 14, 16, 14, 16, 9 };
            string[] groups = { "G", "H", "H", "D", "E", "G", "E", "D", "H" };
            bad = "";
            for (int i = 0; i < ids.Length; i++)
            {
                ProductDef p = Catalog.Product(ids[i]);
                if (p == null || p.SupplierId != Catalog.SupMedit || p.Supplier != "Mediterranean importer" || p.Portions != portions[i] || p.PackPrice != cash[i] || p.Quality != 4 || Catalog.GroupOf(p.ItemId).Id != groups[i]) bad += ids[i] + " ";
            }
            Check("The Mediterranean packs: portions, price, quality 4 and keeping group; lamb, za'atar cheese and knafeh mix go in the cooler, flatbread does not",
                bad == "" && Simulation.UsesCooler(Catalog.Lamb) && Simulation.UsesCooler(Catalog.ZaatarCheese) && Simulation.UsesCooler(Catalog.KnafehMix) && !Simulation.UsesCooler(Catalog.Flatbread) && !Simulation.UsesCooler(Catalog.MintTea), bad);

            SupplierDef sup = Catalog.Supplier(Catalog.SupMedit);
            FurnitureDef r = Catalog.MachineFor(FurnitureDef.MachineRotisserie);
            Check("The importer opens with Chapter 3, restaurant only; the vertical rotisserie is $750, 2 x 1, big and needs it",
                sup != null && sup.UnlockChapters == 3 && sup.NeedsRestaurant && r != null && r.Id == "m_rotisserie" && r.Name == "Vertical rotisserie" && r.Price == 750 && r.W == 2 && r.D == 1 && r.Big && Catalog.SupplierForMachine(FurnitureDef.MachineRotisserie) == Catalog.SupMedit, "");

            int dishes = 0;
            foreach (MenuItemDef d in Catalog.Items) if (d.RestaurantOnly) dishes++;
            Check("108 restaurant items, 82 ingredients, 19 suppliers", dishes == 108 && Catalog.Ingredients.Length == 82 && Catalog.Suppliers.Length == 19, dishes + " " + Catalog.Ingredients.Length + " " + Catalog.Suppliers.Length);
            Check("Middle Eastern is the last cuisine, after Chef; Nightlife street and Station square like it",
                Catalog.Cuisines.Length == 14 && Catalog.Cuisines[13] == Catalog.Mideast && Catalog.DishCuisines[Catalog.DishCuisines.Length - 1] == Catalog.Mideast && Catalog.CuisineName(Catalog.Mideast) == "Middle Eastern"
                && Array.IndexOf(Catalog.Place("nightlife").Fans, Catalog.Mideast) >= 0 && Array.IndexOf(Catalog.Place("station").Fans, Catalog.Mideast) >= 0, "");
        }

        private static void CheckPack8Machine()
        {
            Simulation stand = CSim(10800);
            Check("At the stand the Middle Eastern recipes are refused", stand.BuyBlockReason("hummus_recipe") == "Only at a restaurant.", stand.BuyBlockReason("hummus_recipe"));
            Simulation s = IResto(10801);
            Check("Without the rotisserie shawarma is not on sale", !s.Sellable("shawarma") && s.CuisineWeight(Catalog.Mideast) == 0, "");
            IMachines(s, "rotisserie");
            string on = "";
            foreach (string id in Pack8) if (s.Sellable(id)) on += id + " ";
            Check("The rotisserie alone puts shawarma on the menu", on == "shawarma " && s.KitchenHas("rotisserie"), on);
            Check("Mixed grill without the supplier level is refused with the points", s.BuyBlockReason("mixed_grill_recipe") == "Needs the Mediterranean importer to count you as Regular (0 / 400 points).", s.BuyBlockReason("mixed_grill_recipe"));
            s.State.Suppliers.Get(Catalog.SupMedit).Points = 400;
            if (!s.HasFryer)
            {
                Check("Falafel without a fryer is refused", s.BuyBlockReason("falafel_wrap_recipe") == "Needs the Fryer first.", s.BuyBlockReason("falafel_wrap_recipe"));
                s.BuyUpgrade("fryer");
            }
            bool bought = true;
            foreach (string u in Pack8Recipes) if (!s.BuyUpgrade(u)) { bought = false; Console.WriteLine("  refused " + u + ": " + s.BuyBlockReason(u)); }
            string off = "";
            foreach (string id in Pack8) if (!s.Sellable(id)) off += id + " ";
            Check("All seven recipes can be bought and every item is on sale", bought && off == "", off + s.MenuCount);
            Check("Middle Eastern dishes can be switched off", s.SetOnMenu("shawarma", false) && !s.Sellable("shawarma") && s.SetOnMenu("shawarma", true), "");
        }

        /// <summary>The "supplier rep drops by" moment: the importer's rep stays away until you own a dish that needs their goods.</summary>
        private static void CheckPack8Samples()
        {
            Simulation s = IResto(10802);
            Check("No Middle Eastern food: the importer's rep brings nothing", P8Rep(s) == "", P8Rep(s));
            IMachines(s, "rotisserie");
            Check("With the rotisserie the rep brings what shawarma needs", P8Rep(s) == "medit_flatbread medit_tahini medit_chicken ", P8Rep(s));
        }

        private static string P8Rep(Simulation s)
        {
            string l = "";
            foreach (ProductDef p in P7Samples(s)) if (p.SupplierId == Catalog.SupMedit) l += p.Id + " ";
            return l;
        }

        /// <summary>A restaurant with the whole Middle Eastern menu, full shelves and no classic food.</summary>
        private static Simulation P8Resto(uint seed, string place = "park")
        {
            Simulation s = IResto(seed, place);
            s.State.Suppliers.Get(Catalog.SupMedit).Points = 400;
            if (!s.HasFryer) s.BuyUpgrade("fryer");
            IMachines(s, "rotisserie");
            foreach (string u in Pack8Recipes) if (!s.BuyUpgrade(u)) throw new Exception("refused " + u + " " + s.BuyBlockReason(u));
            ISupplies(s, 3000);
            s.State.Stock.Receive(Catalog.MintTea, 3000, 4.0, 1000);
            s.State.Stock.Receive(Catalog.Soda, 3000, 4.0, 1000);
            INoClassicFood(s);
            s.State.Deals.StampOn = false;
            return s;
        }

        private static void CheckPack8Orders()
        {
            Simulation s = P8Resto(10803);
            var seen = new HashSet<string>();
            bool ok = true, takes = true, bills = true;
            string detail = "";
            for (int i = 0; i < 800; i++)
            {
                Dictionary<string, int> before = new Dictionary<string, int>();
                foreach (IngredientDef d in Catalog.Ingredients) before[d.Id] = s.State.Stock.Qty(d.Id);
                Guest g = IOrder(s);
                if (g == null || g.Order.Dish == null || Catalog.Item(g.Order.Dish).Cuisine != Catalog.Mideast) { ok = false; detail = g == null ? "no order" : g.Order.Text; break; }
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
            foreach (string id in Pack8) if (Catalog.Item(id).Kind != "drink" && !seen.Contains(id)) missing += id + " ";
            Check("With only Middle Eastern food, guests order every main, the hummus and both desserts", ok && missing == "", missing + detail);
            Check("Middle Eastern orders take every ingredient and bill price + side + dessert + drink", takes && bills, detail);

            s.State.Stock.Get(Catalog.Flatbread).Qty = 0;
            Check("Out of flatbread: no Middle Eastern main is left", s.CuisineWeight(Catalog.Mideast) == 0, F(s.CuisineWeight(Catalog.Mideast)));
        }

        private static void P8Count(Simulation s, int n, out int drinks, out int tea)
        {
            drinks = 0; tea = 0;
            for (int i = 0; i < n; i++)
            {
                Guest g = IOrder(s);
                if (g == null || g.Order.Drink == null) continue;
                drinks++;
                if (g.Order.Drink == "mint_tea") tea++;
            }
        }

        private static void CheckPack8Drinks()
        {
            int d, t;
            Simulation s = P8Resto(10804);
            P8Count(s, 2000, out d, out t);
            // 40% straight away, then 5% of the rest
            Check("A Middle Eastern drinker takes mint tea about 43% of the time", d > 300 && t > d * 0.38 && t < d * 0.48, t + " / " + d);
            s = P8Resto(10805);
            s.State.Stock.Get(Catalog.MintTea).Qty = 0;
            P8Count(s, 400, out d, out t);
            Check("Out of mint tea: they take soda instead", d > 50 && t == 0, t + " / " + d);
            s = P8Resto(10806);
            foreach (IngredientDef i in Catalog.Ingredients) s.State.Stock.Get(i.Id).Qty = 0;
            s.State.Stock.Receive(Catalog.HotDog, 3000, 4.0, 1000);
            P8Count(s, 3000, out d, out t);
            Check("Other orders sometimes take mint tea (about 5%)", d > 300 && t > d * 0.02 && t < d * 0.09, t + " / " + d);

            // the drink off the menu rolls no die: the same orders as without its stock
            Simulation a = IResto(10807), b = IResto(10807);
            a.State.Stock.Receive(Catalog.MintTea, 100, 4.0, 10);
            b.State.Stock.Receive(Catalog.Soda, 100, 4.0, 10); a.State.Stock.Receive(Catalog.Soda, 100, 4.0, 10);
            bool same = true;
            for (int i = 0; i < 300; i++)
            {
                Guest x = IOrder(a), y = IOrder(b);
                if ((x == null) != (y == null) || a.State.Rng.State != b.State.Rng.State) same = false;
            }
            Check("Without the recipe the mint tea rolls no die", same, "");
        }

        private static void CheckPack8Cooking()
        {
            Crew c = KAlone();
            double grill = ServiceLine.GrillSeconds(c.Lead.Cook) * c.Lead.CookMult;
            WalkExtras w = new WalkExtras();
            w.Big["rotisserie"] = 0.3;
            double a = ServiceLine.PhaseSeconds(ServicePhase.Cook, new Order { Dish = "shawarma", Side = "hummus", Dessert = "baklava" }, c, w);
            Check("Shawarma 0.48 x grill and a rotisserie walk; hummus and baklava 0.35 s of plating each", Near(a, 0.48 * grill + 0.3 + 0.35 + 0.35, 1e-9), F(a));   // 5.6: was 0.4
            Check("Cook factors: falafel 1.2, manakish 1.3, mixed grill 2.0, knafeh 1.0; shawarma is faster than a hot dog",
                ServiceLine.CookFactor("falafel_wrap") == 1.2 && ServiceLine.CookFactor("manakish") == 1.3 && ServiceLine.CookFactor("mixed_grill") == 2.0 && ServiceLine.CookFactor("knafeh") == 1.0   // 5.6: was 0.8, 0.9, 1.7, 0.8
               
                && ServiceLine.CookFactor("shawarma") < 1.0 && ServiceLine.PhaseSeconds(ServicePhase.Cook, new Order { Dish = "shawarma" }, c) < ServiceLine.PhaseSeconds(ServicePhase.Cook, new Order { Dog = true }, c), "");

            Simulation s = P8Resto(10808);
            IMachines(s, "tandoor");
            s.State.Suppliers.Get(Catalog.SupSpice).Points = 400;
            foreach (MenuItemDef d in Catalog.Items) if (d.Cuisine == Catalog.Indian) s.SetOnMenu(d.Id, false);
            Check("Falafel wrap and manakish are two vegetarian mains: not enough", s.VegetarianMains == 2 && s.VegetarianStopMultiplier() == 1.0, s.VegetarianMains.ToString());
            bool dal = s.BuyUpgrade("dal_recipe") && s.SetOnMenu("dal", true);
            Check("...and with one Indian dish (dal) passersby stop x1.06", dal && s.VegetarianMains == 3 && Near(s.VegetarianStopMultiplier(), 1.06, 1e-9), s.VegetarianMains.ToString());
        }

        private static void CheckPack8Weights()
        {
            Simulation s = P8Resto(10810);
            double[] crave = { 0.2, 0.7, 0.5, 0.9, 2.8 };   // 5.6: was 0.3, 0.9, 0.6, 1.0, 2.4
            Check("Middle Eastern weight: appeal 0.9 x craving at fair prices", Near(s.CuisineWeight(Catalog.Mideast), 0.9 * crave[Demand.CraveIndex(s.State.Clock.Hour)], 1e-9), F(s.CuisineWeight(Catalog.Mideast)));
            Simulation n = P8Resto(10811, "nightlife");
            n.State.Clock.Minute = 23 * 60;
            Check("Nightlife street late at night: craving 2.8, fans x1.3", Demand.CraveIndex(n.State.Clock.Hour) == 4 && Near(n.CuisineWeight(Catalog.Mideast), 0.9 * 2.8 * 1.3, 1e-9), F(n.CuisineWeight(Catalog.Mideast)));

            Simulation l = IResto(10812);
            l.State.ChaptersCompleted = 3;
            Check("American + Middle Eastern at 80% is a good pair: Late-Night Grill", P4Label(l, 25, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 20) == "Late-Night Grill" && l.State.MenuMix.KnownForSomething && MenuMixState.WithArticle(l.KnownAsName) == "a Late-Night Grill", l.KnownAsName);
            Check("Middle Eastern alone: Middle Eastern Specialist", P4Label(l, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 40) == "Middle Eastern Specialist", l.KnownAsName);
            Check("Italian + Middle Eastern is just Mixed (no clash)", P4Label(l, 0, 0, 25, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 20) == "Neighbourhood Eatery" && l.State.MenuMix.Label == MenuMixState.Mixed, l.State.MenuMix.Label);
            P4Label(l, 25, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 20);
            Simulation back = P7Load(P3Save(l));
            Check("Late-Night Grill survives save and load", back.State.MenuMix.Label == MenuMixState.LateNight && back.KnownAsName == "Late-Night Grill", back.State.MenuMix.Label);
        }

        private static void CheckPack8Save()
        {
            Simulation s = P8Resto(10813);
            s.SetOnMenu("knafeh", false);
            Simulation back = P7Load(P3Save(s));
            string bad = "";
            foreach (string id in Pack8) if (back.Sellable(id) != (id != "knafeh")) bad += id + " ";
            foreach (string u in Pack8Recipes) if (!back.Owns(u)) bad += u + " ";
            Check("Save round trip: the rotisserie, recipes, switched off dish, supplier points and ingredients", bad == "" && back.KitchenHas("rotisserie") && back.State.Suppliers.Get(Catalog.SupMedit).Points == 400 && back.State.Stock.Qty(Catalog.Lamb) == s.State.Stock.Qty(Catalog.Lamb), bad);

            Simulation old = IResto(10814);
            int count = old.MenuCount;
            back = P7Load(P3Save(old));
            bool none = true;
            foreach (string id in Pack8) if (back.Sellable(id)) none = false;
            Check("An old save without this pack loads with the same menu and nothing Middle Eastern", none && back.MenuCount == count && back.State.Furniture.MachineCount("rotisserie") == 0, back.MenuCount + " " + count);

            // nothing bought: medit goods lying around change nothing over 10 days
            Simulation a = IResto(10815), b = IResto(10815);
            foreach (string ing in new[] { Catalog.Flatbread, Catalog.ChickpeaMix, Catalog.Tahini, Catalog.MintTea }) b.State.Stock.Receive(ing, 500, 4.0, 1000);
            for (int i = 0; i < 10; i++) { RunDay(a, null); CNextDay(a); RunDay(b, null); CNextDay(b); }
            Check("A game that never uses the pack plays the same: same seed, 10 days, same money and dice", a.Cash == b.Cash && a.State.Rng.State == b.State.Rng.State, F(a.Cash) + " " + F(b.Cash));
        }
    }
}
