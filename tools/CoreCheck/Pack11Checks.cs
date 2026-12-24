using System;
using System.Collections.Generic;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for menu pack 11 (Japanese home cooking). See docs/specs/packs-9-14-more-dishes.md.</summary>
    internal static partial class Program
    {
        private static readonly string[] Pack11 = { "udon", "katsu_curry", "okonomiyaki", "tempura", "takoyaki", "onigiri", "taiyaki" };
        private static readonly string[] Pack11Recipes = { "katsu_curry_recipe", "okonomiyaki_recipe", "tempura_recipe", "takoyaki_recipe", "onigiri_recipe", "taiyaki_recipe" };
        private static readonly string[] Pack11Packs = { "asian_udon", "asian_panko", "asian_takoyaki", "asian_taiyaki" };
        private static int _p11Guest;

        private static void CheckPack11()
        {
            CheckPack11Catalogue();
            CheckPack11Gates();
            CheckPack11Waiting();
            CheckPack11FirstDelivery();
            CheckPack11Broth();
            CheckPack11Orders();
            CheckPack11Onigiri();
            CheckPack11Cooking();
            CheckPack11OwnDish();
            CheckPack11Save();
        }

        private static void CheckPack11Catalogue()
        {
            string[] names = { "Udon soup", "Katsu curry", "Okonomiyaki", "Shrimp tempura", "Takoyaki", "Onigiri", "Taiyaki" };
            double[] price = { 10, 11, 9, 8, 6, 4, 4 }, lo = { 3.5, 3.5, 3, 2.5, 2, 1.5, 1.5 }, hi = { 25, 27.5, 22.5, 20, 15, 10, 10 }, recipe = { 0, 160, 150, 110, 100, 50, 70 };
            string[] kind = { "main", "main", "main", "side", "side", "side", "dessert" };
            string[] machine = { "noodle", "fryer", "grill", "fryer", "grill", null, "grill" };
            string[] uses = { "udon_noodles,broth,eggs,bok_choy", "chicken,panko,jasmine_rice,curry_spices", "takoyaki_mix,pork_belly,eggs", "shrimp,panko", "takoyaki_mix", "jasmine_rice,miso", "taiyaki_mix" };
            string bad = "";
            for (int i = 0; i < Pack11.Length; i++)
            {
                MenuItemDef d = Catalog.Item(Pack11[i]);
                if (d == null) { bad += Pack11[i] + " missing "; continue; }
                if (d.Name != names[i] || d.Cuisine != Catalog.Japanese || !d.RestaurantOnly || d.TableOnly || d.Spicy || d.Vegetarian || d.IsDrink || d.Kind != kind[i] || !Simulation.CanSwitchOff(d.Id)) bad += d.Id + " flags ";
                if (d.DefaultPrice != price[i] || d.MinPrice != lo[i] || d.MaxPrice != hi[i]) bad += d.Id + " price ";
                if (d.Machine != machine[i] || d.AlsoNeeds != (d.Id == "udon" ? "stockpot" : null)) bad += d.Id + " machine ";
                if (string.Join(",", d.Uses) != uses[i]) bad += d.Id + " uses ";
                UpgradeDef u = d.RequiresUpgrade == null ? null : Catalog.Upgrade(d.RequiresUpgrade);
                if (d.Id == "udon" ? d.RequiresUpgrade != null : u == null || u.Id != Pack11Recipes[i - 1] || !u.IsRecipe || u.Price != recipe[i] || u.NeedsSupplier != Catalog.SupAsian || !u.NeedsRestaurant) bad += d.Id + " recipe ";
                double cost = 0;
                foreach (string ing in d.Uses)
                {
                    double best = double.MaxValue;
                    foreach (ProductDef p in Catalog.Products) if (p.ItemId == (ing == Catalog.Broth ? Catalog.PorkBones : ing)) best = Math.Min(best, p.PackPrice / p.Portions);
                    if (best == double.MaxValue) bad += d.Id + " " + ing + " not sold ";
                    else cost += best;
                }
                if (cost < 0.10 * d.DefaultPrice || cost > 0.40 * d.DefaultPrice) bad += d.Id + " food cost " + F(cost) + " ";
            }
            Check("Menu pack 11: the 7 Japanese dishes with their names, prices, ingredients, machines and recipes at a fair food cost", bad == "", bad);

            int[] portions = { 20, 40, 20, 24 };
            double[] cash = { 10, 10, 22, 18 };
            string[] groups = { "C", "H", "G", "G" };
            string[] market = { "grain", "grain", "fish", "grain" };
            bad = "";
            for (int i = 0; i < Pack11Packs.Length; i++)
            {
                ProductDef p = Catalog.Product(Pack11Packs[i]);
                if (p == null || p.SupplierId != Catalog.SupAsian || p.Portions != portions[i] || p.PackPrice != cash[i] || p.Quality != 4
                    || Catalog.GroupOf(p.ItemId).Id != groups[i] || MarketCatalog.GroupOf(p.ItemId) != market[i]) bad += Pack11Packs[i] + " ";
            }
            Check("The four new packs: Asian grocer, portions, price, quality, keeping group and market group", bad == "", bad);
            Check("Diet flags: takoyaki batter is fish or meat, gluten and egg; udon and breadcrumbs gluten; taiyaki batter gluten and egg",
                Catalog.Ingredient("takoyaki_mix").Has == (FoodFlags.Meat | FoodFlags.Gluten | FoodFlags.Egg) && Catalog.Ingredient("udon_noodles").Has == FoodFlags.Gluten
                && Catalog.Ingredient("panko").Has == FoodFlags.Gluten && Catalog.Ingredient("taiyaki_mix").Has == (FoodFlags.Gluten | FoodFlags.Egg), "");
            bad = "";
            foreach (string id in Pack11) if (Simulation.Fits(id, "vegetarian") != (id == "taiyaki") || Simulation.Fits(id, "gluten")) bad += id + " ";
            Check("Only the taiyaki (red bean, no meat) suits a vegetarian; none suits a guest who cannot have gluten (onigiri through the miso)", bad == "", bad);
            int dishes = 0;
            foreach (MenuItemDef d in Catalog.Items) if (d.RestaurantOnly) dishes++;
            Check("152 restaurant items, 104 ingredients, still 19 suppliers and 13 restaurant cuisines",
                dishes == 152 && Catalog.Ingredients.Length == 104 && Catalog.Suppliers.Length == 19 && Catalog.DishCuisines.Length == 13,
                dishes + " " + Catalog.Ingredients.Length + " " + Catalog.Suppliers.Length);
            Check("Udon empties the broth too", Catalog.UsedByText("broth") == "Used by: Shoyu ramen, Spicy miso ramen, Ph\u1edf, Udon soup", Catalog.UsedByText("broth"));
        }

        /// <summary>A Japanese restaurant with the whole menu, pack 11 too, and full shelves.</summary>
        private static Simulation P11Resto(uint seed, bool all = true)
        {
            Simulation s = JResto(seed);
            if (all) foreach (string u in Pack11Recipes) if (!s.BuyUpgrade(u)) throw new Exception("refused " + u + " " + s.BuyBlockReason(u));
            foreach (string id in new[] { Catalog.HotDog, Catalog.Fries }) s.SetOnMenu(id, false);
            if (!s.SetOnMenu("udon", true)) throw new Exception("could not switch udon on");
            s.State.Day = 2;
            s.State.Clock.Minute = 12 * 60;
            return s;
        }

        /// <summary>A Japanese restaurant as it was before this pack: both machines and no udon noodles ever.</summary>
        private static Simulation P11Old(uint seed)
        {
            Simulation s = JBase(seed);
            IMachines(s, "stockpot", "noodle");
            s.SetOnMenu("pho", false);
            return s;
        }

        private static Guest P11Order(Simulation s, bool delivery = false)
        {
            Guest g = new Guest { Id = ++_p11Guest, Delivery = delivery };
            Employee e = s.State.Staff.People[0];
            return s.Service.RollOrder(g, e, e) ? g : null;
        }

        private static void P11Only(Simulation s, params string[] on)
        {
            foreach (MenuItemDef d in Catalog.Items)
                if (d.Cuisine == Catalog.Japanese && s.OwnsItem(d.Id) && Array.IndexOf(on, d.Id) < 0 && !s.SetOnMenu(d.Id, false)) throw new Exception("could not switch off " + d.Id);
        }

        private static void CheckPack11Gates()
        {
            Simulation stand = CSim(11100);
            stand.State.ChaptersCompleted = 3;
            string bad = "";
            foreach (string u in Pack11Recipes) if (stand.BuyBlockReason(u) != "Only at a restaurant.") bad += u + ": " + stand.BuyBlockReason(u) + " ";
            Check("At the stand all six new recipes are refused", bad == "", bad);

            Simulation s = IResto(11101);
            IMachines(s, "stockpot");
            Check("The stock pot alone does not bring udon", !s.OwnsItem("udon"), "");
            List<ProductDef> l = P7Samples(s);
            foreach (ProductDef p in l) if (Array.IndexOf(Pack11Packs, p.Id) >= 0) bad += p.Id + " ";
            Check("No Japanese food from this pack: no supplier rep hands out its goods", bad == "", bad);
            IMachines(s, "noodle");
            Check("With the noodle boiler and stock pot udon is yours, no recipe needed", s.OwnsItem("udon"), "");

            s.BuyUpgrade("takoyaki_recipe");
            l = P7Samples(s);
            Check("With the takoyaki recipe the rep may bring its batter, not breadcrumbs or taiyaki batter",
                l.Exists(p => p.Id == "asian_takoyaki") && !l.Exists(p => p.Id == "asian_panko" || p.Id == "asian_taiyaki" || p.Id == "asian_udon"), "");

            Simulation n = IResto(11102);
            Check("The fryer recipes need the fryer", !n.HasFryer && !n.BuyUpgrade("katsu_curry_recipe") && !n.BuyUpgrade("tempura_recipe"), "");
            n.BuyUpgrade("fryer");
            foreach (string u in Pack11Recipes) if (!n.BuyUpgrade(u)) bad += u + ": " + n.BuyBlockReason(u) + " ";
            string on = "";
            foreach (string id in Pack11) if (n.Sellable(id)) on += id + " ";
            Check("The six recipes put their dishes on the menu", bad == "" && on == "katsu_curry okonomiyaki tempura takoyaki onigiri taiyaki ", bad + on);
            Check("They can be switched off and on", n.SetOnMenu("taiyaki", false) && !n.Sellable("taiyaki") && n.SetOnMenu("taiyaki", true) && n.Sellable("taiyaki"), "");
        }

        private static void CheckPack11Waiting()
        {
            Simulation s = P11Old(11110);
            Simulation pot = P11Old(11110);
            pot.SetOnMenu("udon", false);
            Check("No udon noodles yet: udon is not on the menu and takes no place", s.OwnsItem("udon") && !s.Sellable("udon") && s.WaitsForNoodles("udon") && s.MenuCount == pot.MenuCount && !s.SwitchedOff("udon"), s.MenuCount + " " + pot.MenuCount);
            Check("...and nobody hands out udon noodles as a free sample", !P7Samples(s).Exists(p => p.ItemId == Catalog.UdonNoodles), "");
            s.SetOnMenu("shoyu_ramen", false);
            foreach (IngredientDef i in Catalog.Ingredients) s.State.Stock.Get(i.Id).Qty = 0;
            s.State.Stock.Receive(Catalog.PorkBones, 100, 4.0, 30);
            for (int i = 0; i < 50; i++) s.Tick(0.1);
            Check("Ramen off and no udon noodles: no pot starts by itself", !s.PotSimmering, "");

            // an old game next to the same one with udon switched off: nothing may differ
            Simulation a = P11Old(11111), b = P11Old(11111);
            b.SetOnMenu("udon", false);
            foreach (Simulation x in new[] { a, b }) { x.State.Stock.Receive(Catalog.RamenNoodles, 300, 4.0, 200); x.State.Stock.Receive(Catalog.PorkBones, 100, 4.0, 30); x.State.Stock.Receive(Catalog.Eggs, 100, 4.0, 30); x.State.Stock.Receive(Catalog.PorkBelly, 100, 4.0, 100); }
            double level = a.MyPriceLevel;
            a.State.Prices.Set("udon", a.State.Prices.Get("udon") * 2);
            Check("An udon price changes nothing while it waits", a.MyPriceLevel == level, F(a.MyPriceLevel));
            bool trend = false;
            for (int i = 0; i < 10; i++)
            {
                RunDay(a, null);
                if (a.State.Trends.Days[a.State.Trends.Days.Count - 1].Dishes.ContainsKey("udon")) trend = true;
                CNextDay(a); RunDay(b, null); CNextDay(b);
            }
            Check("An older Japanese game plays the same: same seed, 10 days, same money and dice", a.Cash == b.Cash && a.State.Rng.State == b.State.Rng.State, F(a.Cash) + " " + F(b.Cash));
            Check("...and udon is not in Trends", !trend, "");
        }

        private static void CheckPack11FirstDelivery()
        {
            Simulation s = P11Old(11120);
            s.State.Suppliers.Get(Catalog.SupAsian).Points = 400;
            RunDay(s, null);
            s.State.Wallet.Cash = 6000;
            s.ClearOrder();
            s.AddPacks("asian_udon", 1);
            if (!s.StartNextDay()) throw new Exception("could not start the next day");
            Check("The first udon noodles arrive: udon goes on the menu by itself", s.State.Stock.Qty(Catalog.UdonNoodles) > 0 && s.Sellable("udon") && !s.WaitsForNoodles("udon"), s.State.Stock.Qty(Catalog.UdonNoodles).ToString());
            s.State.Stock.Get(Catalog.UdonNoodles).Qty = 0;
            Check("Sold out later it stays on the menu, like any dish", s.Sellable("udon") && s.Avail("udon") == 0, "");
            Simulation back = P7Load(P3Save(s));
            Check("...also after saving and loading with an empty shelf", back.Sellable("udon"), "");

            Simulation full = IResto(11121);
            IMachines(full, "stockpot", "noodle");
            full.SetOnMenu("pho", false);
            foreach (string r in new[] { "pasta", "oven", "plancha", "steamer", "wok", "bamboo", "tandoor" }) if (full.MenuCount < full.MenuSlots) full.BuyMachineCopy(r);
            if (full.MenuCount < full.MenuSlots) full.BuyUpgrade("fryer");
            foreach (MenuItemDef d in Catalog.Items) if (d.Id != "udon" && d.Id != "pho" && full.MenuCount < full.MenuSlots) full.SetOnMenu(d.Id, true);
            Check("(a full menu)", full.MenuCount == full.MenuSlots && full.OwnsItem("udon"), full.MenuCount + "");
            List<string> notes = new List<string>();
            full.Events.Notice += delegate (string t) { notes.Add(t); };
            P11Receive(full, Catalog.UdonNoodles, 20);
            Check("A full menu: udon starts off the menu with a notice, nothing else changes", full.SwitchedOff("udon") && full.MenuCount == full.MenuSlots && notes.Exists(n => n.StartsWith("Menu is full: Udon soup")), full.MenuCount + "");
        }

        private static void P11Receive(Simulation s, string id, int n)
        {
            typeof(Simulation).GetMethod("AcceptStock", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(s, new object[] { id, n, 4.0, n * 0.5, 0 });
        }

        private static void CheckPack11Broth()
        {
            Simulation s = P11Resto(11130, false);
            P11Only(s, "shoyu_ramen", "udon");
            int bowls = s.State.Stock.Qty(Catalog.Broth), ramen = 0, udon = 0;
            for (int i = 0; i < 200; i++)
            {
                Guest g = P11Order(s);
                if (g == null) continue;
                if (g.Order.Dish == "udon") udon++; else if (g.Order.Dish == "shoyu_ramen") ramen++;
            }
            Check("Udon and ramen empty the same bowls", ramen > 0 && udon > 0 && bowls - s.State.Stock.Qty(Catalog.Broth) == ramen + udon, ramen + " " + udon);
            s.State.Stock.Get(Catalog.Broth).Qty = 0;
            Check("No broth, no udon", s.Avail("udon") == 0, "");

            Simulation a = P11Resto(11131, false);
            P11Only(a, "udon");
            List<string> notes = new List<string>();
            a.Events.Notice += delegate (string t) { notes.Add(t); };
            a.State.Stock.Get(Catalog.Broth).Qty = 0;
            a.State.Stock.Get(Catalog.PorkBones).Qty = 0;
            for (int i = 0; i < 50; i++) a.Tick(0.1);
            Check("No bones with only udon: the notice names udon", notes.Contains("No pork bones for broth. No broth means no udon: order some from the Local butcher."), string.Join(" | ", notes.ToArray()));
            a.State.Stock.Receive(Catalog.PorkBones, 100, 4.0, 30);
            a.Tick(0.1);
            Check("\"Keep the broth going\" starts a pot for udon alone", a.PotSimmering, "");
        }

        private static void CheckPack11Orders()
        {
            Simulation s = P11Resto(11140);
            var seen = new HashSet<string>();
            bool takes = true, bills = true, japanese = true;
            string detail = "";
            for (int i = 0; i < 1500; i++)
            {
                Dictionary<string, int> before = new Dictionary<string, int>();
                foreach (IngredientDef d in Catalog.Ingredients) before[d.Id] = s.State.Stock.Qty(d.Id);
                Guest g = P11Order(s);
                if (g == null || g.Order.Dish == null) { japanese = false; continue; }
                Order o = g.Order;
                seen.Add(o.Dish); if (o.Side != null) seen.Add(o.Side); if (o.Dessert != null) seen.Add(o.Dessert);
                Dictionary<string, int> want = new Dictionary<string, int>();
                double bill = s.Service.Charge(g), wantBill = 0;
                foreach (string id in new[] { o.Dish, o.Side, o.Dessert })
                {
                    if (id == null) continue;
                    japanese &= Catalog.Item(id).Cuisine == Catalog.Japanese;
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
            foreach (string id in Pack11) if (!seen.Contains(id)) missing += id + " ";
            Check("With everything on, guests order every one of the seven dishes", japanese && missing == "", missing);
            Check("Orders take every ingredient and bill price + side + dessert + drink", takes && bills, detail);

            s.SetOnMenu("katsu_curry", false);
            bool none = true;
            for (int i = 0; i < 300; i++) { Guest g = P11Order(s); none &= g != null && g.Order.Dish != "katsu_curry"; }
            Check("A switched off dish is not ordered", none, "");

            Simulation w = P11Resto(11141);
            P11Only(w, "katsu_curry", "taiyaki");
            w.State.Weather.On = false;
            double dry = w.CuisineWeight(Catalog.Japanese);
            w.State.Weather.On = true;
            double wet = w.CuisineWeight(Catalog.Japanese);
            Check("Rain still lifts the whole cuisine x1.4", w.Season != Season.Winter && dry > 0 && Near(wet / dry, 1.4, 1e-9), F(dry) + " " + F(wet));
        }

        private static void CheckPack11Onigiri()
        {
            // the only side: 30% of orders, 60% at breakfast and on a delivery
            Simulation s = P11Resto(11150);
            P11Only(s, "katsu_curry", "onigiri", "takoyaki");
            s.SetOnMenu("takoyaki", false);
            double[] want = { 0.30, 0.60, 0.60 };
            double[] hour = { 12, 8, 12 };
            string bad = "";
            for (int k = 0; k < 3; k++)
            {
                s.State.Clock.Minute = hour[k] * 60;
                ISupplies(s, 20000);   // katsu curry and onigiri both take rice
                int n = 0;
                for (int i = 0; i < 4000; i++) { Guest g = P11Order(s, k == 2); if (g != null && g.Order.Side == "onigiri") n++; }
                if (!Near(n / 4000.0, want[k], 0.025)) bad += k + ": " + n + " ";
            }
            Check("Onigiri as the only side: chosen twice as often at breakfast and on a delivery", bad == "", bad);

            // with a second side, that one is wanted as often as before
            s.SetOnMenu("takoyaki", true);
            bad = "";
            double[] onigiri = { 0.15, 0.30 };
            for (int k = 0; k < 2; k++)
            {
                s.State.Clock.Minute = hour[k] * 60;
                ISupplies(s, 20000);   // katsu curry and onigiri both take rice
                int n = 0, other = 0;
                for (int i = 0; i < 6000; i++) { Guest g = P11Order(s); if (g == null) continue; if (g.Order.Side == "onigiri") n++; else if (g.Order.Side == "takoyaki") other++; }
                if (!Near(n / 6000.0, onigiri[k], 0.02) || !Near(other / 6000.0, 0.15, 0.02)) bad += k + ": " + n + " " + other + " ";
            }
            Check("With takoyaki too, only onigiri's share doubles", bad == "", bad);

            // same dice: the counter order and the delivery order leave the Rng in the same place
            s.SetOnMenu("takoyaki", false);
            s.State.Clock.Minute = 12 * 60;
            ISupplies(s, 20000);   // katsu curry and onigiri both take rice
            s.State.Deals.StampOn = false;
            bool same = true;
            for (int i = 0; i < 200; i++)
            {
                uint state = s.State.Rng.State;
                P11Order(s);
                uint counter = s.State.Rng.State;
                s.State.Rng.State = state;
                P11Order(s, true);
                same &= s.State.Rng.State == counter;
            }
            Check("No new die for the double", same, "");
        }

        private static void CheckPack11Cooking()
        {
            Check("Cook factors: udon 1.1, katsu curry 1.6, okonomiyaki 1.4, tempura and takoyaki 0.9, taiyaki 0.7",
                ServiceLine.CookFactor("udon") == 1.1 && ServiceLine.CookFactor("katsu_curry") == 1.6 && ServiceLine.CookFactor("okonomiyaki") == 1.4
                && ServiceLine.CookFactor("tempura") == 0.9 && ServiceLine.CookFactor("takoyaki") == 0.9 && ServiceLine.CookFactor("taiyaki") == 0.7, "");
            Crew c = KAlone();
            double grill = ServiceLine.GrillSeconds(c.Lead.Cook) * c.Lead.CookMult;
            double a = ServiceLine.PhaseSeconds(ServicePhase.Cook, new Order { Dish = "okonomiyaki", Side = "onigiri" }, c, new WalkExtras());
            Check("Okonomiyaki 1.4 x grill; onigiri is 0.35 s of plating", Near(a, 1.4 * grill + 0.35, 1e-9), F(a));
        }

        private static void CheckPack11OwnDish()
        {
            Check("Your own dish can use udon noodles as a base and breadcrumbs as an extra",
                OwnDishCatalog.BasePart("udon_noodles") != null && OwnDishCatalog.ExtraPart("panko") != null && OwnDishCatalog.ExtraPart("panko").Tags == "", "");
            OwnDishDraft fried = OdR(Catalog.Japanese, Catalog.UdonNoodles, Catalog.Shrimp, "fried", Catalog.Panko),
                grilled = OdR(Catalog.Japanese, Catalog.UdonNoodles, Catalog.Shrimp, "grilled", Catalog.Panko);
            Simulation s = P11Resto(11160);
            List<OwnStyleOption> o = s.OwnStyleOptions(grilled);
            Check("Breadcrumbs only go on a fried dish", OwnDishCatalog.IsComplete(fried) && !OwnDishCatalog.IsComplete(grilled)
                && o.Find(x => x.Id == "fried").BlockReason == null && o.Find(x => x.Id == "grilled").BlockReason == Simulation.OwnCrumbsText, o.Find(x => x.Id == "grilled").BlockReason ?? "none");
        }

        private static void CheckPack11Save()
        {
            Simulation s = P11Resto(11170);
            s.SetOnMenu("takoyaki", false);
            Simulation back = P7Load(P3Save(s));
            string bad = "";
            foreach (string id in Pack11) if (back.Sellable(id) != (id != "takoyaki")) bad += id + " ";
            foreach (string u in Pack11Recipes) if (!back.Owns(u)) bad += u + " ";
            Check("Save round trip: the recipes, the switched off dish and the ingredients", bad == "" && back.State.Stock.Qty(Catalog.TakoyakiMix) == s.State.Stock.Qty(Catalog.TakoyakiMix), bad);

            Simulation old = P11Old(11171);
            int count = old.MenuCount;
            back = P7Load(P3Save(old));
            bool none = true;
            foreach (string id in Pack11) if (back.Sellable(id)) none = false;
            Check("A save from before this pack loads with the same menu and none of its dishes", none && back.MenuCount == count, back.MenuCount + " " + count);
        }
    }
}
