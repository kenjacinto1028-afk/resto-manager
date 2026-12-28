using System;
using System.Collections.Generic;
using System.Reflection;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for menu pack 4 (Korean). See docs/specs/pack-4-korean.md section 9.</summary>
    internal static partial class Program
    {
        private static readonly string[] Pack4 = { "bibimbap", "kimchi_fried_rice", "tteokbokki", "kimchi_plate", "korean_chicken", "bulgogi", "japchae", "korean_bbq", "bingsu", "barley_tea" };
        private static readonly string[] Pack4Recipes = { "kimchi_fried_rice_recipe", "tteokbokki_recipe", "kimchi_plate_recipe", "korean_chicken_recipe", "bulgogi_recipe", "japchae_recipe", "korean_bbq_recipe", "bingsu_recipe", "barley_tea_recipe" };

        private static void CheckPack4()
        {
            CheckPack4Catalogue();
            CheckPack4Machine();
            CheckPack4Orders();
            CheckPack4Bbq();
            CheckPack4Cooking();
            CheckPack4Label();
        }

        private static void CheckPack4Catalogue()
        {
            string bad = "";
            foreach (string id in Pack4)
            {
                MenuItemDef d = Catalog.Item(id);
                if (d == null) { bad += id + " missing "; continue; }
                if (d.Cuisine != Catalog.Korean || !d.RestaurantOnly) bad += id + " cuisine ";
                bool starter = id == "bibimbap";
                if (starter != (d.RequiresUpgrade == null)) bad += id + " starter/recipe ";
                if (!starter)
                {
                    UpgradeDef u = Catalog.Upgrade(d.RequiresUpgrade);
                    if (u == null || !u.IsRecipe || u.NeedsSupplier != Catalog.SupKorean) bad += id + " recipe ";
                }
                if (d.TableOnly != (id == "korean_bbq")) bad += id + " table only ";
                if (d.Kind == "drink") { if (!d.IsDrink || d.Uses != null || !Catalog.HasGroup(id)) bad += id + " drink "; }
                else
                {
                    if (d.Uses == null || d.Uses.Length == 0) bad += id + " uses ";
                    if (d.Kind == "main" && d.Machine == null) bad += id + " main machine ";
                    if (d.Machine != null && ServiceLine.CookFactor(id) <= 0) bad += id + " cook factor ";
                    foreach (string u in d.Uses ?? new string[0])
                        if (!Array.Exists(Catalog.Products, p => p.ItemId == u && p.SupplierId == Catalog.SupKorean)) bad += id + " " + u + " not at the Korean market ";
                }
                if (Pricing.Fair(id) <= 0 || d.MinPrice >= d.DefaultPrice || d.MaxPrice <= d.DefaultPrice) bad += id + " price ";
            }
            Check("Menu pack 4: 10 Korean items; bibimbap comes with the Korean grill, the rest are Korean market recipes, every ingredient is sold there", bad == "", bad);
            SupplierDef sup = Catalog.Supplier(Catalog.SupKorean);
            Check("The Korean market opens with Chapter 3 and only for a restaurant", sup != null && sup.UnlockChapters == 3 && sup.NeedsRestaurant, "");
            FurnitureDef kg = Catalog.MachineFor(FurnitureDef.MachineKoreanGrill);
            Check("The Korean grill: $750, 2 x 1 cells, a big machine, needs the Korean market", kg != null && kg.Price == 750 && kg.W == 2 && kg.D == 1 && kg.Big && Catalog.SupplierForMachine(FurnitureDef.MachineKoreanGrill) == Catalog.SupKorean, "");
            Check("Kimchi fried rice and japchae share the wok burner; the chicken goes in the fryer", Catalog.Item("kimchi_fried_rice").Machine == "wok" && Catalog.Item("japchae").Machine == "wok" && Catalog.Item("korean_chicken").Machine == FurnitureDef.MachineFryer && Catalog.IsFryerItem("korean_chicken"), "");
            Check("Korean fried chicken is the market's family recipe (Regular) and needs the fryer", Catalog.Upgrade("korean_chicken_recipe").NeedsSupplierLevel == 1 && Catalog.Upgrade("korean_chicken_recipe").NeedsUpgrade == "fryer", "");
            UpgradeDef v = Catalog.Upgrade("table_ventilation");
            Check("Table ventilation: $450, sold in the Shop (not a recipe), and Korean BBQ needs it", v != null && v.Price == 450 && !v.IsRecipe && !v.Hidden && Catalog.Upgrade("korean_bbq_recipe").NeedsUpgrade == "table_ventilation", "");
            Check("Korean is a cuisine with its name and can be switched off", Catalog.CuisineName(Catalog.Korean) == "Korean" && Simulation.CanSwitchOff("bibimbap") && Simulation.CanSwitchOff("barley_tea"), "");
            Check("Nightlife street lists Korean as a fan cuisine (late dinners)", Array.IndexOf(Catalog.Place("nightlife").Fans, Catalog.Korean) >= 0, "");
            Check("Barley tea is dry goods (group H)", Catalog.GroupOf("barley_tea").Id == "H", Catalog.GroupOf("barley_tea").Id);
        }

        private static void CheckPack4Machine()
        {
            Simulation stand = CSim(9930);
            stand.State.ChaptersCompleted = 3;
            Check("At the stand the Korean recipes and the ventilation are refused", stand.BuyBlockReason("bulgogi_recipe") == "Only at a restaurant." && stand.BuyBlockReason("table_ventilation") == "Only at a restaurant.", stand.BuyBlockReason("table_ventilation"));

            Simulation s = IResto(9931);
            Check("Before the Korean grill no Korean dish is on sale", !s.Sellable("bibimbap"), "");
            IMachines(s, "kgrill");
            Check("Buying the Korean grill puts bibimbap on the menu", s.Sellable("bibimbap") && s.KitchenHas("kgrill"), "");
            Check("Without the wok burner, japchae can be bought but is not on sale", s.BuyUpgrade("japchae_recipe") && !s.Sellable("japchae"), "");
            IMachines(s, "wok");
            Check("The wok burner then puts japchae on", s.Sellable("japchae"), "");
            Check("Korean BBQ without ventilation is refused in plain words", s.BuyBlockReason("korean_bbq_recipe") == "Needs the Table ventilation first.", s.BuyBlockReason("korean_bbq_recipe"));
            Check("Korean fried chicken without the supplier level is refused with the points", s.BuyBlockReason("korean_chicken_recipe") == "Needs the Korean market to count you as Regular (0 / 400 points).", s.BuyBlockReason("korean_chicken_recipe"));
            s.State.Suppliers.Get(Catalog.SupKorean).Points = 400;
            if (!s.HasFryer)
            {
                Check("Korean fried chicken without a fryer is refused", s.BuyBlockReason("korean_chicken_recipe") == "Needs the Fryer first.", s.BuyBlockReason("korean_chicken_recipe"));
                s.BuyUpgrade("fryer");
            }
            foreach (string id in new[] { "adobo", "pancit", "lumpia", "garlic_rice" }) s.SetOnMenu(id, false);
            bool bought = s.BuyUpgrade("table_ventilation");
            foreach (string u in Pack4Recipes) if (!s.Owns(u) && !s.BuyUpgrade(u)) { bought = false; Console.WriteLine("  refused " + u + ": " + s.BuyBlockReason(u)); }
            Check("The ventilation and all nine recipes can be bought", bought, "");
            bool sell = true; string off = "";
            foreach (string id in Pack4) if (!s.Sellable(id)) { sell = false; off += id + " "; }
            Check("With the Filipino starters switched off, every Korean item is on sale", sell, off + s.MenuCount);
            Check("Korean dishes can be switched off", s.SetOnMenu("bulgogi", false) && !s.Sellable("bulgogi") && s.SetOnMenu("bulgogi", true), "");
        }

        private static Simulation P4Resto(uint seed)
        {
            Simulation s = IResto(seed);
            s.State.Suppliers.Get(Catalog.SupKorean).Points = 400;
            if (!s.HasFryer) s.BuyUpgrade("fryer");
            IMachines(s, "kgrill", "wok");
            foreach (string id in new[] { "adobo", "pancit", "lumpia", "garlic_rice" }) s.SetOnMenu(id, false);
            if (!s.BuyUpgrade("table_ventilation")) throw new Exception("refused ventilation " + s.BuyBlockReason("table_ventilation"));
            foreach (string u in Pack4Recipes) if (!s.BuyUpgrade(u)) throw new Exception("refused " + u + " " + s.BuyBlockReason(u));
            ISupplies(s, 3000);
            s.State.Stock.Receive(Catalog.BarleyTea, 3000, 4.0, 1000);
            s.State.Stock.Receive(Catalog.Soda, 3000, 4.0, 1000);
            INoClassicFood(s);
            s.State.Deals.StampOn = false;
            return s;
        }

        /// <summary>An order by a guest in a table group of this size (1 = nobody at a table: the window).</summary>
        private static Guest P4Order(Simulation s, int size, bool delivery = false)
        {
            Guest g = new Guest { Delivery = delivery };
            if (size > 0)
            {
                TableGroup tg = new TableGroup();
                tg.Members.Add(g);
                for (int k = 1; k < size; k++) tg.Members.Add(new Guest());
                if (!delivery) g.Group = tg;
            }
            Employee e = s.State.Staff.People[0];
            return s.Service.RollOrder(g, e, e) ? g : null;
        }

        private static void CheckPack4Orders()
        {
            Simulation s = P4Resto(9932);
            var seen = new HashSet<string>();
            bool ok = true, takes = true, bills = true;
            int drinks = 0, tea = 0;
            string detail = "", sample = "";
            for (int i = 0; i < 800; i++)
            {
                Dictionary<string, int> before = new Dictionary<string, int>();
                foreach (IngredientDef d in Catalog.Ingredients) before[d.Id] = s.State.Stock.Qty(d.Id);
                Guest g = P4Order(s, 2);
                if (g == null || g.Order.Dish == null || Catalog.Item(g.Order.Dish).Cuisine != Catalog.Korean) { ok = false; detail = g == null ? "no order" : g.Order.Text; break; }
                Order o = g.Order;
                seen.Add(o.Dish); if (o.Side != null) seen.Add(o.Side); if (o.Dessert != null) seen.Add(o.Dessert);
                if (o.Drink != null) { drinks++; if (o.Drink == "barley_tea") tea++; }
                if (o.Dish == "korean_bbq" && o.Side == "tteokbokki" && sample == "") sample = o.Text;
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
            foreach (string id in Pack4) if (id != "barley_tea" && !seen.Contains(id)) { every = false; missing += id + " "; }
            Check("With only Korean food, table groups order every Korean main, both sides and bingsu", ok && every, missing + detail);
            Check("Korean orders take every ingredient and bill price + side + dessert + drink", takes && bills, detail);
            Check("About 40% of Korean drinkers take barley tea (40% die, then the other drinks)", drinks > 50 && tea > drinks * 0.25 && tea < drinks * 0.65, tea + " / " + drinks);
            Check("Order text reads like \"Korean BBQ + tteokbokki ...\"", sample.StartsWith("Korean BBQ + tteokbokki"), sample);

            s.State.Stock.Get(Catalog.Gochujang).Qty = 0;
            bool none = true;
            for (int i = 0; i < 150; i++)
            {
                Guest g = P4Order(s, 2);
                if (g != null && (g.Order.Dish == "korean_chicken" || g.Order.Side == "tteokbokki")) none = false;
            }
            Check("Out of gochujang: no Korean fried chicken or tteokbokki; the rest still sells", none && s.FoodLeft(), "");
        }

        private static void CheckPack4Bbq()
        {
            Simulation s = P4Resto(9933);
            int window = 0, alone = 0, app = 0, pair = 0;
            for (int i = 0; i < 300; i++)
            {
                Guest a = P4Order(s, 0), b = P4Order(s, 1), c = P4Order(s, 0, true), d = P4Order(s, 2);
                if (a != null && a.Order.Dish == "korean_bbq") window++;
                if (b != null && b.Order.Dish == "korean_bbq") alone++;
                if (c != null && c.Order.Dish == "korean_bbq") app++;
                if (d != null && d.Order.Dish == "korean_bbq") pair++;
            }
            Check("Korean BBQ is only ordered by groups of 2+ at a table: never at the window, alone or in the app; pairs take it about a third of the time (weight 2.5 of 7.5)", window == 0 && alone == 0 && app == 0 && pair > 70 && pair < 130, window + " " + alone + " " + app + " " + pair);

            double lo = double.MaxValue, hi = 0, lo2 = double.MaxValue, hi2 = 0;
            for (int i = 0; i < 400; i++)
            {
                Guest bbq = new Guest { SeatIndex = -1, Order = new Order { Dish = "korean_bbq" } }, bul = new Guest { SeatIndex = -1, Order = new Order { Dish = "bulgogi" } };
                s.Ai.StartEating(bbq); s.Ai.StartEating(bul);
                lo = Math.Min(lo, bbq.EatTimer); hi = Math.Max(hi, bbq.EatTimer);
                lo2 = Math.Min(lo2, bul.EatTimer); hi2 = Math.Max(hi2, bul.EatTimer);
            }
            double min = Balance.Guests.EatSeatMin * s.StayFactor, max = Balance.Guests.EatSeatMax * s.StayFactor;
            Check("Korean BBQ guests eat twice as long, other Korean food as usual", lo >= 2 * min && hi <= 2 * max && hi > 1.8 * max && lo2 >= min && hi2 <= max, F(lo) + "-" + F(hi) + " vs " + F(lo2) + "-" + F(hi2));

            foreach (string id in new[] { "bibimbap", "kimchi_fried_rice", "korean_chicken", "bulgogi", "japchae" }) s.SetOnMenu(id, false);
            foreach (string id in new[] { "hotdog", "burger", "fries" }) if (s.Sellable(id)) s.SetOnMenu(id, false);
            int others = 0;
            foreach (MenuItemDef d in Catalog.Items) if (s.Sellable(d.Id) && ((d.Uses != null && d.Kind == "main" && !d.TableOnly) || Simulation.IsClassic(d.Id))) others++;
            Check("Korean BBQ does not count as the last food on the menu: one other food always stays on", s.Sellable("korean_bbq") && others == 1, others.ToString());

            Simulation t = P4Resto(9935);
            foreach (string ing in new[] { Catalog.JasmineRice, Catalog.Namul, Catalog.Chicken }) t.State.Stock.Get(ing).Qty = 0;
            Check("Rice, vegetables and chicken gone: Korean BBQ alone does not keep the line waiting", t.Sellable("korean_bbq") && t.Avail("korean_bbq") > 0 && !t.NewMainLeft() && !t.FoodLeft(), "");
        }

        private static void CheckPack4Cooking()
        {
            Crew c = KAlone();
            double grill = ServiceLine.GrillSeconds(c.Lead.Cook) * c.Lead.CookMult;
            WalkExtras w = new WalkExtras();
            w.Big["wok"] = 0.4;
            w.Big["kgrill"] = 0.3;
            double a = ServiceLine.PhaseSeconds(ServicePhase.Cook, new Order { Dish = "bibimbap", Side = "tteokbokki", Dessert = "bingsu" }, c, w);
            Check("Bibimbap 1.6 and tteokbokki 0.9 x grill, a Korean grill walk each; bingsu is 0.35 s of plating", Near(a, 1.6 * grill + 0.3 + 0.9 * grill + 0.3 + 0.35, 1e-9), F(a));
            double j = ServiceLine.PhaseSeconds(ServicePhase.Cook, new Order { Dish = "japchae", Side = "kimchi_plate" }, c, w);
            Check("Japchae 1.5 x grill on the wok; a kimchi plate is only plated", Near(j, 1.5 * grill + 0.4 + 0.35, 1e-9), F(j));
            double b = ServiceLine.PhaseSeconds(ServicePhase.Cook, new Order { Dish = "korean_bbq" }, c, w);
            Check("Korean BBQ is quick for the kitchen (0.6 x grill): the guests cook it", Near(b, 0.6 * grill + 0.3, 1e-9), F(b));
            double f = ServiceLine.PhaseSeconds(ServicePhase.Cook, new Order { Dish = "korean_chicken" }, c, new WalkExtras());
            Check("Korean fried chicken 1.8 x grill", Near(f, 1.8 * grill, 1e-9), F(f));
        }

        private static void CheckPack4Label()
        {
            Simulation s = IResto(9934);
            s.State.ChaptersCompleted = 3;
            Check("American + Korean at 80% is a good pair: K-Town Grill", P4Label(s, 25, 0, 0, 0, 0, 0, 20) == "K-Town Grill" && s.State.MenuMix.KnownForSomething, s.KnownAsName);
            Check("Korean alone: Korean Specialist", P4Label(s, 0, 0, 0, 0, 0, 0, 40) == "Korean Specialist", s.KnownAsName);
            Check("Chinese + Korean is not a poor pair (no clash)", P4Label(s, 0, 0, 0, 0, 0, 25, 20) == "Neighbourhood Eatery" && s.State.MenuMix.Label == MenuMixState.Mixed, s.State.MenuMix.Label);
            P4Label(s, 25, 0, 0, 0, 0, 0, 20);
            s.State.Owned.Add(Catalog.UpVentilation);
            SaveService svc = new SaveService(new MemorySaveStore(), delegate { return "2026-12-22T10:00:00Z"; });
            Simulation back = Simulation.FromSave(svc.FromJson(svc.ToJson(new SaveFile { State = P3Save(s) })).State);
            Check("K-Town Grill and the ventilation survive save and load", back.State.MenuMix.Label == MenuMixState.KTown && back.Owns(Catalog.UpVentilation), back.State.MenuMix.Label);
        }

        private static string P4Label(Simulation s, params int[] n)
        {
            s.State.MenuMix.Days.Clear();
            s.Stats.CuisineSold.Clear();
            for (int i = 0; i < n.Length; i++) if (n[i] > 0) s.Stats.CuisineSold[Catalog.Cuisines[i]] = n[i];
            typeof(Simulation).GetMethod("CuisineMidnight", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(s, null);
            return s.KnownAsName;
        }
    }
}
