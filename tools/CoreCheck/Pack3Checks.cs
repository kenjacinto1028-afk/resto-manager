using System;
using System.Collections.Generic;
using System.Reflection;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for menu pack 3 (Chinese). See docs/specs/pack-3-chinese.md section 9.</summary>
    internal static partial class Program
    {
        private static readonly string[] Pack3 = { "dumplings", "fried_rice", "chow_mein", "spring_rolls", "mapo_tofu", "peking_duck", "char_siu_bao", "dim_sum", "egg_tarts", "jasmine_tea" };
        private static readonly string[] Pack3Recipes = { "fried_rice_recipe", "chow_mein_recipe", "spring_rolls_recipe", "mapo_tofu_recipe", "peking_duck_recipe", "char_siu_bao_recipe", "dim_sum_recipe", "egg_tarts_recipe", "jasmine_tea_recipe" };

        private static void CheckPack3()
        {
            CheckPack3Catalogue();
            CheckPack3Machine();
            CheckPack3Orders();
            CheckPack3DimSum();
            CheckPack3Cooking();
            CheckPack3Label();
        }

        private static void CheckPack3Catalogue()
        {
            string bad = "";
            foreach (string id in Pack3)
            {
                MenuItemDef d = Catalog.Item(id);
                if (d == null) { bad += id + " missing "; continue; }
                if (d.Cuisine != Catalog.Chinese || !d.RestaurantOnly) bad += id + " cuisine ";
                bool starter = id == "dumplings";
                if (starter != (d.RequiresUpgrade == null)) bad += id + " starter/recipe ";
                if (!starter)
                {
                    UpgradeDef u = Catalog.Upgrade(d.RequiresUpgrade);
                    if (u == null || !u.IsRecipe || u.NeedsSupplier != Catalog.SupAsian) bad += id + " recipe ";
                }
                if (d.Kind == "drink") { if (!d.IsDrink || d.Uses != null || !Catalog.HasGroup(id)) bad += id + " drink "; }
                else
                {
                    if (d.Uses == null || d.Uses.Length == 0) bad += id + " uses ";
                    if (d.Kind == "main" && d.Machine != FurnitureDef.MachineWok && d.Machine != FurnitureDef.MachineBamboo) bad += id + " main machine ";
                    if (d.Machine != null && ServiceLine.CookFactor(id) <= 0) bad += id + " cook factor ";
                    foreach (string u in d.Uses ?? new string[0])
                    {
                        bool asian = false;
                        foreach (ProductDef p in Catalog.Products) if (p.ItemId == u && p.SupplierId == Catalog.SupAsian) asian = true;
                        if (!asian) bad += id + " " + u + " not at the Asian grocer ";
                    }
                }
                if (Pricing.Fair(id) <= 0 || d.MinPrice >= d.DefaultPrice || d.MaxPrice <= d.DefaultPrice) bad += id + " price ";
            }
            Check("Menu pack 3: 10 Chinese items; dumplings come with the bamboo steamer, the rest are Asian grocer recipes, every ingredient is sold there", bad == "", bad);
            SupplierDef sup = Catalog.Supplier(Catalog.SupAsian);
            Check("The Asian grocer opens with Chapter 3 and only for a restaurant", sup != null && sup.UnlockChapters == 3 && sup.NeedsRestaurant, "");
            FurnitureDef bam = Catalog.MachineFor(FurnitureDef.MachineBamboo);
            Check("The bamboo steamer: $600, 2 x 1 cells, a big machine, needs the Asian grocer", bam != null && bam.Price == 600 && bam.W == 2 && bam.D == 1 && bam.Big && Catalog.SupplierForMachine(FurnitureDef.MachineBamboo) == Catalog.SupAsian, "");
            Check("Fried rice, chow mein, spring rolls, mapo tofu and Peking duck cook on the wok burner", Catalog.Item("fried_rice").Machine == "wok" && Catalog.Item("chow_mein").Machine == "wok" && Catalog.Item("spring_rolls").Machine == "wok" && Catalog.Item("mapo_tofu").Machine == "wok" && Catalog.Item("peking_duck").Machine == "wok", "");
            Check("Dim sum basket is the grocer's family recipe (Regular)", Catalog.Upgrade("dim_sum_recipe").NeedsSupplierLevel == 1 && Catalog.Upgrade("peking_duck_recipe").NeedsSupplierLevel == 0, "");
            Check("Chinese is a cuisine with its name and can be switched off", Catalog.CuisineName(Catalog.Chinese) == "Chinese" && Simulation.CanSwitchOff("dumplings") && Simulation.CanSwitchOff("jasmine_tea"), "");
            Check("Office block lists Chinese as a fan cuisine (lunch takeaway)", Array.IndexOf(Catalog.Place("office").Fans, Catalog.Chinese) >= 0, "");
            Check("Jasmine tea is dry goods (group H)", Catalog.GroupOf("jasmine_tea").Id == "H", Catalog.GroupOf("jasmine_tea").Id);
        }

        private static void CheckPack3Machine()
        {
            Simulation stand = CSim(9920);
            stand.State.ChaptersCompleted = 3;
            Check("At the stand the Chinese recipes are refused", stand.BuyBlockReason("mapo_tofu_recipe") == "Only at a restaurant.", stand.BuyBlockReason("mapo_tofu_recipe"));

            Simulation s = IResto(9921);
            Check("Before the bamboo steamer no Chinese dish is on sale", !s.Sellable("dumplings"), "");
            IMachines(s, "bamboo");
            Check("Buying the bamboo steamer puts dumplings on the menu", s.Sellable("dumplings") && s.KitchenHas("bamboo"), "");
            Check("Without the wok burner, chow mein can be bought but is not on sale", s.BuyUpgrade("chow_mein_recipe") && !s.Sellable("chow_mein"), "");
            IMachines(s, "wok");
            Check("The wok burner then puts chow mein on (Filipino starters too)", s.Sellable("chow_mein") && s.Sellable("adobo"), "");
            Check("Dim sum basket without the supplier level is refused with the points", s.BuyBlockReason("dim_sum_recipe") == "Needs the Asian grocer to count you as Regular (0 / 400 points).", s.BuyBlockReason("dim_sum_recipe"));
            s.State.Suppliers.Get(Catalog.SupAsian).Points = 400;
            bool bought = true;
            foreach (string u in Pack3Recipes) if (!s.Owns(u) && !s.BuyUpgrade(u)) { bought = false; Console.WriteLine("  refused " + u + ": " + s.BuyBlockReason(u)); }
            Check("All nine recipes can be bought", bought, "");
            foreach (string id in new[] { "adobo", "pancit", "lumpia", "garlic_rice" }) s.SetOnMenu(id, false);
            bool sell = true; string off = "";
            foreach (string id in Pack3) if (!s.Sellable(id)) { sell = false; off += id + " "; }
            Check("With the Filipino starters switched off, every Chinese item is on sale", sell, off);
            Check("Egg tarts and jasmine tea need no machine", Catalog.Item("egg_tarts").Machine == null && Catalog.Item("jasmine_tea").Machine == null, "");
            Check("Chinese dishes can be switched off", s.SetOnMenu("mapo_tofu", false) && !s.Sellable("mapo_tofu") && s.SetOnMenu("mapo_tofu", true), "");
        }

        private static Simulation P3Resto(uint seed)
        {
            Simulation s = IResto(seed);
            IMachines(s, "bamboo", "wok");
            s.State.Suppliers.Get(Catalog.SupAsian).Points = 400;
            foreach (string u in Pack3Recipes) if (!s.BuyUpgrade(u)) throw new Exception("refused " + u + " " + s.BuyBlockReason(u));
            foreach (string id in new[] { "adobo", "pancit", "lumpia", "garlic_rice" }) s.SetOnMenu(id, false);
            ISupplies(s, 2000);
            s.State.Stock.Receive(Catalog.JasmineTea, 2000, 4.0, 1000);
            s.State.Stock.Receive(Catalog.Soda, 2000, 4.0, 1000);
            INoClassicFood(s);
            s.State.Deals.StampOn = false;
            return s;
        }

        private static void CheckPack3Orders()
        {
            Simulation s = P3Resto(9922);
            var seen = new HashSet<string>();
            bool ok = true, takes = true, bills = true;
            int drinks = 0, tea = 0;
            string detail = "", sample = "";
            for (int i = 0; i < 600; i++)
            {
                Dictionary<string, int> before = new Dictionary<string, int>();
                foreach (IngredientDef d in Catalog.Ingredients) before[d.Id] = s.State.Stock.Qty(d.Id);
                Guest g = IOrder(s);
                if (g == null || g.Order.Dish == null || Catalog.Item(g.Order.Dish).Cuisine != Catalog.Chinese) { ok = false; detail = g == null ? "no order" : g.Order.Text; break; }
                Order o = g.Order;
                seen.Add(o.Dish); if (o.Side != null) seen.Add(o.Side); if (o.Dessert != null) seen.Add(o.Dessert);
                if (o.Drink != null) { drinks++; if (o.Drink == "jasmine_tea") tea++; }
                if (o.Dish == "chow_mein" && o.Side == "spring_rolls" && sample == "") sample = o.Text;
                Dictionary<string, int> want = new Dictionary<string, int>();
                foreach (string id in new[] { o.Dish, o.Side, o.Dessert })
                    if (id != null) foreach (string u in Catalog.Item(id).Uses) { int n; want.TryGetValue(u, out n); want[u] = n + 1; }
                foreach (IngredientDef d in Catalog.Ingredients)
                {
                    int n; want.TryGetValue(d.Id, out n);
                    if (before[d.Id] - s.State.Stock.Qty(d.Id) != n) { takes = false; detail = o.Text + " " + d.Id; }
                }
                double bill = s.Service.Charge(g);
                double wantBill = s.State.Prices.Get(o.Dish) * o.DishCount + (o.Side != null ? s.State.Prices.Get(o.Side) : 0) + (o.Dessert != null ? s.State.Prices.Get(o.Dessert) : 0) + (o.Drink != null ? s.State.Prices.Get(o.Drink) : 0);
                if (!Near(bill, wantBill, 1e-9)) { bills = false; detail = o.Text; }
            }
            bool every = true; string missing = "";
            foreach (string id in Pack3) if (id != "jasmine_tea" && !seen.Contains(id)) { every = false; missing += id + " "; }
            Check("With only Chinese food, guests order every Chinese main, all three sides and egg tarts", ok && every, missing + detail);
            Check("Chinese orders take every ingredient and bill price + side + dessert + drink", takes && bills, detail);
            Check("About 40% of Chinese drinkers take jasmine tea (40% die, then the other drinks)", drinks > 50 && tea > drinks * 0.25 && tea < drinks * 0.65, tea + " / " + drinks);
            Check("Order text reads like \"Chow mein + spring rolls ...\"", sample.StartsWith("Chow mein + spring rolls"), sample);

            s.State.Stock.Get(Catalog.WontonWrappers).Qty = 0;
            bool noWrap = true;
            for (int i = 0; i < 150; i++)
            {
                Guest g = IOrder(s);
                if (g == null) continue;
                foreach (string id in new[] { g.Order.Dish, g.Order.Side })
                    if (id == "dumplings" || id == "spring_rolls" || id == "dim_sum") noWrap = false;
            }
            Check("Out of wonton wrappers: no dumplings, spring rolls or dim sum; the rest still sells", noWrap, "");
        }

        private static void CheckPack3DimSum()
        {
            Simulation s = P3Resto(9923);
            while (!Demand.IsWeekend(s.State.Day)) s.State.Day++;
            s.State.Clock.Minute = 12 * 60;
            Check("Weekend lunch without a waiter on shift: no dim sum carts", !s.DimSumCartsNow, "");
            double w0 = s.CuisineWeight(Catalog.Chinese);
            WStaff(s, "w1", Stations.Waiter1, 9, 18);
            Check("Weekend lunch with a waiter and the dim sum basket on sale: the carts go round", s.DimSumCartsNow, s.State.Staff.AnyWaiterAt(12) + "");
            double w1 = s.CuisineWeight(Catalog.Chinese);
            Check("Dim sum carts lift the Chinese weight x1.3", Near(w1, w0 * 1.3, 1e-9), F(w0) + " -> " + F(w1));
            s.State.Clock.Minute = 19 * 60;
            Check("Not at dinner", !s.DimSumCartsNow, "");
            s.State.Clock.Minute = 12 * 60;
            s.SetOnMenu("dim_sum", false);
            Check("Not with the dim sum basket off the menu", !s.DimSumCartsNow, "");
            s.SetOnMenu("dim_sum", true);
            while (Demand.IsWeekend(s.State.Day)) s.State.Day++;
            Check("Not on a weekday", !s.DimSumCartsNow, "");
        }

        private static void CheckPack3Cooking()
        {
            Crew c = KAlone();
            double grill = ServiceLine.GrillSeconds(c.Lead.Cook) * c.Lead.CookMult;
            WalkExtras w = new WalkExtras();
            w.Big["wok"] = 0.4;
            w.Big["bamboo"] = 0.3;
            double a = ServiceLine.PhaseSeconds(ServicePhase.Cook, new Order { Dish = "chow_mein", Side = "fried_rice", Dessert = "egg_tarts" }, c, w);
            Check("Chow mein 1.2 and fried rice 0.6 x grill, a wok walk each; egg tarts are 0.35 s of plating", Near(a, 1.2 * grill + 0.4 + 0.6 * grill + 0.4 + 0.35, 1e-9), F(a));
            double d = ServiceLine.PhaseSeconds(ServicePhase.Cook, new Order { Dish = "dim_sum", Side = "char_siu_bao" }, c, w);
            Check("Dim sum 1.5 and char siu bao 0.9 x grill, a steamer walk each", Near(d, 1.5 * grill + 0.3 + 0.9 * grill + 0.3, 1e-9), F(d));
            double p = ServiceLine.PhaseSeconds(ServicePhase.Cook, new Order { Dish = "peking_duck" }, c, w);
            Check("Peking duck is the slowest dish (2.0 x grill)", Near(p, 2.0 * grill + 0.4, 1e-9), F(p));
        }

        private static void CheckPack3Label()
        {
            Simulation s = IResto(9924);
            s.State.ChaptersCompleted = 3;
            Check("Cafe + Chinese at 80% is a good pair: Tea House", P3Label(s, 0, 25, 0, 0, 0, 20) == "Tea House" && s.State.MenuMix.KnownForSomething, s.KnownAsName);
            Check("Chinese alone: Chinese Specialist", P3Label(s, 0, 0, 0, 0, 0, 40) == "Chinese Specialist", s.KnownAsName);
            Check("Six cuisines, 10%+ each: Food Court", P3Label(s, 10, 10, 10, 10, 10, 10) == "Food Court", s.KnownAsName);
            Check("Filipino + Chinese is not a poor pair (no clash)", P3Label(s, 0, 0, 0, 0, 25, 20) == "Neighbourhood Eatery" && s.State.MenuMix.Label == MenuMixState.Mixed, s.State.MenuMix.Label);
            P3Label(s, 0, 25, 0, 0, 0, 20);
            SaveService svc = new SaveService(new MemorySaveStore(), delegate { return "2026-12-22T10:00:00Z"; });
            Simulation back = Simulation.FromSave(svc.FromJson(svc.ToJson(new SaveFile { State = P3Save(s) })).State);
            Check("Tea House survives save and load", back.State.MenuMix.Label == MenuMixState.TeaHouse, back.State.MenuMix.Label);
        }

        private static SaveState P3Save(Simulation s) { SaveState ss = new SaveState(); s.State.Save(ss); return ss; }

        private static string P3Label(Simulation s, int american, int cafe, int italian, int mexican, int filipino, int chinese)
        {
            s.State.MenuMix.Days.Clear();
            s.Stats.CuisineSold.Clear();
            int[] n = { american, cafe, italian, mexican, filipino, chinese };
            for (int i = 0; i < n.Length; i++) if (n[i] > 0) s.Stats.CuisineSold[Catalog.Cuisines[i]] = n[i];
            typeof(Simulation).GetMethod("CuisineMidnight", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(s, null);
            return s.KnownAsName;
        }
    }
}
