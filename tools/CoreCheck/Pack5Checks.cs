using System;
using System.Collections.Generic;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for menu pack 5 (Indian). See docs/specs/pack-5-indian.md section 9.</summary>
    internal static partial class Program
    {
        private static readonly string[] Pack5 = { "butter_chicken", "dal", "naan", "samosas", "biryani", "paneer_tikka", "thali", "gulab_jamun", "mango_lassi", "masala_chai" };
        private static readonly string[] Pack5Recipes = { "dal_recipe", "naan_recipe", "samosas_recipe", "biryani_recipe", "paneer_tikka_recipe", "thali_recipe", "gulab_jamun_recipe", "mango_lassi_recipe", "masala_chai_recipe" };

        private static void CheckPack5()
        {
            CheckPack5Catalogue();
            CheckPack5Machine();
            CheckPack5Orders();
            CheckPack5Drinks();
            CheckPack5Vegetarian();
            CheckPack5Cooking();
            CheckPack5Diwali();
            CheckPack5Label();
        }

        private static void CheckPack5Catalogue()
        {
            string bad = "";
            foreach (string id in Pack5)
            {
                MenuItemDef d = Catalog.Item(id);
                if (d == null) { bad += id + " missing "; continue; }
                if (d.Cuisine != Catalog.Indian || !d.RestaurantOnly || d.TableOnly) bad += id + " cuisine ";
                bool starter = id == "butter_chicken";
                if (starter != (d.RequiresUpgrade == null)) bad += id + " starter/recipe ";
                if (!starter)
                {
                    UpgradeDef u = Catalog.Upgrade(d.RequiresUpgrade);
                    if (u == null || !u.IsRecipe || u.NeedsSupplier != Catalog.SupSpice) bad += id + " recipe ";
                }
                if (d.Kind == "drink")
                {
                    if (!d.IsDrink || d.Uses != null || !Catalog.HasGroup(id)) bad += id + " drink ";
                    if (!Array.Exists(Catalog.Products, p => p.ItemId == id && p.SupplierId == Catalog.SupSpice)) bad += id + " not at the Spice merchant ";
                }
                else
                {
                    if (d.Uses == null || d.Uses.Length == 0) bad += id + " uses ";
                    if (d.Kind == "main" && d.Machine == null) bad += id + " main machine ";
                    if (d.Machine != null && ServiceLine.CookFactor(id) <= 0) bad += id + " cook factor ";
                    double cost = 0;
                    foreach (string u in d.Uses ?? new string[0])
                    {
                        ProductDef p = Array.Find(Catalog.Products, x => x.ItemId == u && x.SupplierId == Catalog.SupSpice);
                        if (p == null) bad += id + " " + u + " not at the Spice merchant ";
                        else cost += (double)p.PackPrice / p.Portions;
                    }
                    if (cost < 0.10 * d.DefaultPrice || cost > 0.40 * d.DefaultPrice) bad += id + " food cost " + F(cost) + " ";
                }
                if (Pricing.Fair(id) <= 0 || d.MinPrice >= d.DefaultPrice || d.MaxPrice <= d.DefaultPrice) bad += id + " price ";
            }
            Check("Menu pack 5: 10 Indian items; butter chicken comes with the tandoor, the rest are Spice merchant recipes, everything is sold there at a fair food cost", bad == "", bad);
            SupplierDef sup = Catalog.Supplier(Catalog.SupSpice);
            Check("The Spice merchant opens with Chapter 3 and only for a restaurant", sup != null && sup.UnlockChapters == 3 && sup.NeedsRestaurant, "");
            FurnitureDef t = Catalog.MachineFor(FurnitureDef.MachineTandoor);
            Check("The tandoor: m_tandoor, $800, 2 x 2 cells, a big machine, needs the Spice merchant", t != null && t.Id == "m_tandoor" && t.Price == 800 && t.W == 2 && t.D == 2 && t.Big && Catalog.SupplierForMachine(FurnitureDef.MachineTandoor) == Catalog.SupSpice, "");
            Check("Samosas go in the fryer and need it; biryani is the family recipe (Regular)", Catalog.IsFryerItem("samosas") && Catalog.Upgrade("samosas_recipe").NeedsUpgrade == "fryer" && Catalog.Upgrade("biryani_recipe").NeedsSupplierLevel == 1, "");
            Check("Indian is a cuisine with its name, can be switched off, and Park side likes it", Catalog.CuisineName(Catalog.Indian) == "Indian" && Simulation.CanSwitchOff("butter_chicken") && Simulation.CanSwitchOff("masala_chai") && Array.IndexOf(Catalog.Place("park").Fans, Catalog.Indian) >= 0, "");
            Check("Mango lassi is chilled (group E), masala chai dry goods (group H)", Catalog.GroupOf("mango_lassi").Id == "E" && Catalog.GroupOf("masala_chai").Id == "H", "");

            string[] veg = { "dal", "naan", "samosas", "paneer_tikka", "thali", "margherita", Catalog.Spaghetti, Catalog.GarlicBread, Catalog.Quesadilla, Catalog.Minestrone, Catalog.Bruschetta, Catalog.Elote,
                Catalog.Guacamole, Catalog.Nachos, Catalog.GarlicRice, Catalog.SpringRolls, Catalog.FriedRice, Catalog.Japchae, "summer_rolls", Catalog.SoupDay, Catalog.SpecialRisotto, "falafel_wrap", "hummus", "manakish" };   // step 5.3
            string[] meat = { Catalog.Chicken, Catalog.Pepperoni, Catalog.Pancetta, Catalog.TacoMeat, Catalog.PorkBelly, Catalog.Tapa, Catalog.Duck, Catalog.BulgogiBeef, Catalog.BeefBrisket, Catalog.Steak, Catalog.WholeChicken, Catalog.Lamb };
            string wrong = "";
            foreach (MenuItemDef d in Catalog.Items)
            {
                if (d.Vegetarian != (Array.IndexOf(veg, d.Id) >= 0)) wrong += d.Id + " flag ";
                if (d.Vegetarian) foreach (string u in d.Uses ?? new string[0]) if (Array.IndexOf(meat, u) >= 0) wrong += d.Id + " uses " + u + " ";
            }
            Check("The vegetarian flags are exactly the listed dishes and none of them uses meat", wrong == "", wrong);
        }

        private static void CheckPack5Machine()
        {
            Simulation stand = CSim(9950);
            stand.State.ChaptersCompleted = 3;
            Check("At the stand the Indian recipes are refused", stand.BuyBlockReason("dal_recipe") == "Only at a restaurant.", stand.BuyBlockReason("dal_recipe"));

            Simulation s = IResto(9951);
            Check("Before the tandoor no Indian dish is on sale", !s.Sellable("butter_chicken"), "");
            Check("Without the tandoor, dal can be bought but is not on sale", s.BuyUpgrade("dal_recipe") && !s.Sellable("dal"), "");
            IMachines(s, "tandoor");
            Check("Buying the tandoor puts butter chicken (and dal) on the menu", s.Sellable("butter_chicken") && s.Sellable("dal") && s.KitchenHas("tandoor"), "");
            Check("Biryani without the supplier level is refused with the points", s.BuyBlockReason("biryani_recipe") == "Needs the Spice merchant to count you as Regular (0 / 400 points).", s.BuyBlockReason("biryani_recipe"));
            s.State.Suppliers.Get(Catalog.SupSpice).Points = 400;
            if (!s.HasFryer)
            {
                Check("Samosas without a fryer are refused", s.BuyBlockReason("samosas_recipe") == "Needs the Fryer first.", s.BuyBlockReason("samosas_recipe"));
                s.BuyUpgrade("fryer");
            }
            bool bought = true;
            foreach (string u in Pack5Recipes) if (!s.Owns(u) && !s.BuyUpgrade(u)) { bought = false; Console.WriteLine("  refused " + u + ": " + s.BuyBlockReason(u)); }
            Check("All nine recipes can be bought", bought, "");
            string off = "";
            foreach (string id in Pack5) if (!s.Sellable(id)) off += id + " ";
            Check("Every Indian item is on sale", off == "", off + s.MenuCount);
            Check("Indian dishes can be switched off", s.SetOnMenu("thali", false) && !s.Sellable("thali") && s.SetOnMenu("thali", true), "");
        }

        private static Simulation P5Resto(uint seed)
        {
            Simulation s = IResto(seed);
            s.State.Suppliers.Get(Catalog.SupSpice).Points = 400;
            if (!s.HasFryer) s.BuyUpgrade("fryer");
            IMachines(s, "tandoor");
            foreach (string u in Pack5Recipes) if (!s.BuyUpgrade(u)) throw new Exception("refused " + u + " " + s.BuyBlockReason(u));
            ISupplies(s, 3000);
            s.State.Stock.Receive(Catalog.MangoLassi, 3000, 4.0, 1000);
            s.State.Stock.Receive(Catalog.MasalaChai, 3000, 4.0, 1000);
            s.State.Stock.Receive(Catalog.Soda, 3000, 4.0, 1000);
            INoClassicFood(s);
            s.State.Deals.StampOn = false;
            return s;
        }

        private static void CheckPack5Orders()
        {
            Simulation s = P5Resto(9952);
            var seen = new HashSet<string>();
            bool ok = true, takes = true, bills = true;
            string detail = "";
            for (int i = 0; i < 800; i++)
            {
                Dictionary<string, int> before = new Dictionary<string, int>();
                foreach (IngredientDef d in Catalog.Ingredients) before[d.Id] = s.State.Stock.Qty(d.Id);
                Guest g = IOrder(s);
                if (g == null || g.Order.Dish == null || Catalog.Item(g.Order.Dish).Cuisine != Catalog.Indian) { ok = false; detail = g == null ? "no order" : g.Order.Text; break; }
                Order o = g.Order;
                seen.Add(o.Dish); if (o.Side != null) seen.Add(o.Side); if (o.Dessert != null) seen.Add(o.Dessert);
                Dictionary<string, int> want = new Dictionary<string, int>();
                foreach (string id in new[] { o.Dish, o.Side, o.Dessert })
                    if (id != null) foreach (string u in Catalog.Item(id).Uses) { int n; want.TryGetValue(u, out n); want[u] = n + (id == o.Dish ? o.DishCount : 1); }
                foreach (IngredientDef d in Catalog.Ingredients)
                {
                    int n; want.TryGetValue(d.Id, out n);
                    if (before[d.Id] - s.State.Stock.Qty(d.Id) != n) { takes = false; detail = o.Text + " " + d.Id; }
                }
                double bill = s.Service.Charge(g);
                double wantBill = s.State.Prices.Get(o.Dish) * o.DishCount + (o.Side != null ? s.State.Prices.Get(o.Side) : 0) + (o.Dessert != null ? s.State.Prices.Get(o.Dessert) : 0) + (o.Drink != null ? s.State.Prices.Get(o.Drink) : 0);
                if (!Near(bill, wantBill, 1e-9)) { bills = false; detail = o.Text; }
            }
            string missing = "";
            foreach (string id in Pack5) if (Catalog.Item(id).Kind != "drink" && !seen.Contains(id)) missing += id + " ";
            Check("With only Indian food, guests order every Indian main, both sides and gulab jamun", ok && missing == "", missing + detail);
            Check("Indian orders take every ingredient and bill price + side + dessert + drink", takes && bills, detail);

            s.State.Stock.Get(Catalog.CurrySpices).Qty = 0;
            bool none = true;
            for (int i = 0; i < 150; i++)
            {
                Guest g = IOrder(s);
                if (g == null) { none = false; continue; }
                foreach (string id in new[] { g.Order.Dish, g.Order.Side })
                    if (id != null && Array.IndexOf(Catalog.Item(id).Uses ?? new string[0], Catalog.CurrySpices) >= 0) none = false;
            }
            Check("Out of curry spices: none of the spiced dishes; thali and naan still sell", none && s.FoodLeft(), "");
        }

        /// <summary>600 orders on this day: how many drinks, and how many of them lassi and chai.</summary>
        private static void P5Count(Simulation s, int day, out int drinks, out int lassi, out int chai)
        {
            s.State.Day = day;
            drinks = 0; lassi = 0; chai = 0;
            for (int i = 0; i < 600; i++)
            {
                Guest g = IOrder(s);
                if (g == null || g.Order.Drink == null) continue;
                drinks++;
                if (g.Order.Drink == "mango_lassi") lassi++;
                if (g.Order.Drink == "masala_chai") chai++;
            }
        }

        private static void CheckPack5Drinks()
        {
            int d, l, c;
            int[] days = { 2, 16, 30, 44 };
            string bad = "";
            for (int k = 0; k < days.Length; k++)
            {
                Simulation s = P5Resto((uint)(9953 + k));
                P5Count(s, days[k], out d, out l, out c);
                int mine = k < 2 ? l : c, other = k < 2 ? c : l;
                if (!(d > 50 && mine > d * 0.3 && mine < d * 0.7 && other == 0)) bad += "day " + days[k] + ": " + l + " lassi, " + c + " chai of " + d + " ";
            }
            Check("Indian drinkers take lassi in spring and summer, chai in autumn and winter (about 40%)", bad == "", bad);

            Simulation t = P5Resto(9958);
            t.State.Stock.Get(Catalog.MangoLassi).Qty = 0;
            P5Count(t, 2, out d, out l, out c);
            Check("Out of lassi in spring: Indian guests take chai instead", c > d * 0.3 && l == 0, l + " " + c + " / " + d);
            t = P5Resto(9959);
            t.SetOnMenu("masala_chai", false);
            P5Count(t, 30, out d, out l, out c);
            Check("Chai switched off in autumn: Indian guests take lassi instead", l > d * 0.3 && c == 0, l + " " + c + " / " + d);

            t = P5Resto(9960);
            foreach (IngredientDef i in Catalog.Ingredients) t.State.Stock.Get(i.Id).Qty = 0;
            t.State.Stock.Receive(Catalog.HotDog, 3000, 4.0, 1000);
            P5Count(t, 2, out d, out l, out c);
            Check("Other orders sometimes take the season's drink (about 5%), never the other one", d > 50 && l > 0 && l < d * 0.15 && c == 0, l + " " + c + " / " + d);
        }

        private static void CheckPack5Vegetarian()
        {
            Simulation s = P5Resto(9961);
            Check("Dal, paneer tikka and thali are three vegetarian mains: passersby stop x1.06", s.VegetarianMains == 3 && Near(s.VegetarianStopMultiplier(), 1.06, 1e-9), s.VegetarianMains.ToString());
            double with = s.StopChance();
            s.SetOnMenu("thali", false);
            Check("Two are not enough (x1); the stop chance drops by the same 6%", s.VegetarianMains == 2 && s.VegetarianStopMultiplier() == 1.0 && Near(with / s.StopChance(), 1.06, 1e-9), F(with / s.StopChance()));
            IMachines(s, "oven");
            Check("Another cuisine's vegetarian main counts (margherita)", s.Sellable("margherita") && s.VegetarianMains == 3, s.VegetarianMains.ToString());
            s.State.Stock.Get(Catalog.Paneer).Qty = 0;
            Check("Out of paneer: paneer tikka drops out of the count", s.VegetarianMains == 2 && s.VegetarianStopMultiplier() == 1.0, s.VegetarianMains.ToString());
            Simulation stand = CSim(9962);
            Check("The stand never gets the draw", stand.VegetarianMains == 0 && stand.VegetarianStopMultiplier() == 1.0, "");
        }

        private static void CheckPack5Cooking()
        {
            Crew c = KAlone();
            double grill = ServiceLine.GrillSeconds(c.Lead.Cook) * c.Lead.CookMult;
            WalkExtras w = new WalkExtras();
            w.Big["tandoor"] = 0.3;
            double a = ServiceLine.PhaseSeconds(ServicePhase.Cook, new Order { Dish = "butter_chicken", Side = "naan", Dessert = "gulab_jamun" }, c, w);
            Check("Butter chicken 1.6 and naan 0.6 x grill, a tandoor walk each; gulab jamun is 0.35 s of plating", Near(a, 1.6 * grill + 0.3 + 0.6 * grill + 0.3 + 0.35, 1e-9), F(a));
            string bad = "";
            string[] ids = { "dal", "samosas", "biryani", "paneer_tikka", "thali" };
            double[] f = { 1.1, 0.9, 1.7, 1.3, 1.8 };
            for (int i = 0; i < ids.Length; i++) if (!Near(ServiceLine.CookFactor(ids[i]), f[i], 1e-9)) bad += ids[i] + " ";
            Check("Cook factors: dal 1.1, samosas 0.9, biryani 1.7, paneer tikka 1.3, thali 1.8", bad == "", bad);
        }

        private static void CheckPack5Diwali()
        {
            EventDef h = Calendar.HolidayOn(33);
            Check("Diwali: day 33 (and 89), guests x1.2, late x1.3, Indian wanted x1.5", h != null && h.Id == Catalog.HolDiwali && Calendar.HolidayOn(89) == h && Catalog.Event(Catalog.HolDiwali) == h
                && h.GuestMultiplier == 1.2 && h.LateMultiplier == 1.3 && h.CuisineBoost == 1.5 && h.CuisineBoostId == Catalog.Indian, "");
            int n = 0;
            for (int d = 1; d <= 120; d++) if (Calendar.HolidayOn(d) != null) n++;
            bool order = true;
            for (int i = 1; i < Catalog.Holidays.Length; i++) if (Catalog.Holidays[i].HolidayDay <= Catalog.Holidays[i - 1].HolidayDay) order = false;
            Check("Seven holidays a year in day order (14 in 120 days)", Catalog.Holidays.Length == 7 && n == 14 && order, n.ToString());
            Simulation s = P5Resto(9963);
            double before = s.CuisineWeight(Catalog.Indian);
            s.State.TodayEventId = Catalog.HolDiwali;
            Check("On Diwali guests want Indian food x1.5", before > 0 && Near(s.CuisineWeight(Catalog.Indian), before * 1.5, 1e-9), F(before));
        }

        private static void CheckPack5Label()
        {
            Simulation s = IResto(9964);
            s.State.ChaptersCompleted = 3;
            Check("Caf\u00e9 + Indian at 80% is a good pair: Chai House", P4Label(s, 0, 25, 0, 0, 0, 0, 0, 20) == "Chai House" && s.State.MenuMix.KnownForSomething, s.KnownAsName);
            Check("Indian alone: Indian Specialist", P4Label(s, 0, 0, 0, 0, 0, 0, 0, 40) == "Indian Specialist", s.KnownAsName);
            Check("American + Indian is just Mixed (no clash)", P4Label(s, 25, 0, 0, 0, 0, 0, 0, 20) == "Neighbourhood Eatery" && s.State.MenuMix.Label == MenuMixState.Mixed, s.State.MenuMix.Label);
            P4Label(s, 0, 25, 0, 0, 0, 0, 0, 20);
            s.State.Owned.Add(Catalog.UpDal);
            SaveService svc = new SaveService(new MemorySaveStore(), delegate { return "2026-12-22T10:00:00Z"; });
            Simulation back = Simulation.FromSave(svc.FromJson(svc.ToJson(new SaveFile { State = P3Save(s) })).State);
            Check("Chai House and the Indian recipes survive save and load", back.State.MenuMix.Label == MenuMixState.ChaiHouse && back.Owns(Catalog.UpDal), back.State.MenuMix.Label);
        }
    }
}
