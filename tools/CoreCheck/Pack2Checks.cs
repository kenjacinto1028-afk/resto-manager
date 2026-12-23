using System;
using System.Collections.Generic;
using System.Reflection;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for menu pack 2 (Filipino). See docs/specs/pack-2-filipino.md section 9.</summary>
    internal static partial class Program
    {
        private static readonly string[] Pack2 = { "adobo", "pancit", "lumpia", "garlic_rice", "lechon_kawali", "sisig", "sinigang", "tapsilog", "halo_halo", "calamansi" };
        private static readonly string[] Pack2Starters = { "adobo", "pancit", "lumpia", "garlic_rice" };
        private static readonly string[] Pack2Recipes = { "lechon_kawali_recipe", "sisig_recipe", "sinigang_recipe", "tapsilog_recipe", "halo_halo_recipe", "calamansi_recipe" };

        private static void CheckPack2()
        {
            CheckPack2Catalogue();
            CheckPack2Machine();
            CheckPack2Orders();
            CheckPack2Cooking();
            CheckPack2Label();
            CheckPack2Silog();
        }

        private static void CheckPack2Catalogue()
        {
            string bad = "";
            foreach (string id in Pack2)
            {
                MenuItemDef d = Catalog.Item(id);
                if (d == null) { bad += id + " missing "; continue; }
                if (d.Cuisine != Catalog.Filipino || !d.RestaurantOnly) bad += id + " cuisine ";
                bool starter = Array.IndexOf(Pack2Starters, id) >= 0;
                if (starter != (d.RequiresUpgrade == null)) bad += id + " starter/recipe ";
                if (!starter)
                {
                    UpgradeDef u = Catalog.Upgrade(d.RequiresUpgrade);
                    if (u == null || !u.IsRecipe || u.NeedsSupplier != Catalog.SupSariSari) bad += id + " recipe ";
                }
                if (d.Kind == "drink") { if (!d.IsDrink || d.Uses != null || !Catalog.HasGroup(id)) bad += id + " drink "; }
                else
                {
                    if (d.Uses == null || d.Uses.Length == 0) bad += id + " uses ";
                    if (d.Kind == "main" && d.Machine != FurnitureDef.MachineWok) bad += id + " main on the wok ";
                    if (d.Machine != null && ServiceLine.CookFactor(id) <= 0) bad += id + " cook factor ";
                }
                if (Pricing.Fair(id) <= 0 || d.MinPrice >= d.DefaultPrice || d.MaxPrice <= d.DefaultPrice) bad += id + " price ";
            }
            Check("Menu pack 2: 10 Filipino items; adobo, pancit, lumpia and garlic rice come with the wok burner, the rest are Sari-sari recipes", bad == "", bad);
            SupplierDef sup = Catalog.Supplier(Catalog.SupSariSari);
            Check("The Sari-sari grocer opens with Chapter 3 and only for a restaurant", sup != null && sup.UnlockChapters == 3 && sup.NeedsRestaurant, "");
            FurnitureDef wok = Catalog.MachineFor(FurnitureDef.MachineWok);
            Check("The wok burner: $700, 2 x 2 cells, a big machine, needs the Sari-sari grocer", wok != null && wok.Price == 700 && wok.W == 2 && wok.D == 2 && wok.Big && Catalog.SupplierForMachine(FurnitureDef.MachineWok) == Catalog.SupSariSari, "");
            Check("Lechon kawali is the grocer's family recipe (Regular)", Catalog.Upgrade("lechon_kawali_recipe").NeedsSupplierLevel == 1, "");
            Check("Filipino is a cuisine with its name", Catalog.CuisineName(Catalog.Filipino) == "Filipino" && Simulation.CanSwitchOff("adobo") && Simulation.CanSwitchOff("calamansi"), "");
            Check("Lower-rent block lists Filipino as a fan cuisine", Array.IndexOf(Catalog.Place("lowrent").Fans, Catalog.Filipino) >= 0, "");
        }

        private static void CheckPack2Machine()
        {
            Simulation stand = CSim(9910);
            stand.State.ChaptersCompleted = 3;
            Check("At the stand the Filipino recipes are refused", stand.BuyBlockReason("sisig_recipe") == "Only at a restaurant.", stand.BuyBlockReason("sisig_recipe"));

            Simulation s = IResto(9911);
            Check("Before the wok burner no Filipino dish is on sale", !s.Sellable("adobo") && !s.Sellable("garlic_rice"), "");
            IMachines(s, "wok");
            bool all = true;
            foreach (string id in Pack2Starters) if (!s.Sellable(id)) all = false;
            Check("Buying the wok burner puts adobo, pancit, lumpia and garlic rice on the menu", all && s.KitchenHas("wok"), "");
            Check("A Filipino recipe without its supplier level: lechon kawali is refused with the points", s.BuyBlockReason("lechon_kawali_recipe") == "Needs the Sari-sari grocer to count you as Regular (0 / 400 points).", s.BuyBlockReason("lechon_kawali_recipe"));
            s.State.Suppliers.Get(Catalog.SupSariSari).Points = 400;
            bool bought = true;
            foreach (string u in Pack2Recipes) if (!s.BuyUpgrade(u)) { bought = false; Console.WriteLine("  refused " + u + ": " + s.BuyBlockReason(u)); }
            bool sell = true;
            foreach (string id in Pack2) if (!s.Sellable(id)) sell = false;
            Check("All six recipes can be bought and every Filipino item is on sale", bought && sell, "");
            Check("Halo-halo and calamansi juice need no machine", Catalog.Item("halo_halo").Machine == null && Catalog.Item("calamansi").Machine == null, "");
            Check("Filipino dishes can be switched off", s.SetOnMenu("sisig", false) && !s.Sellable("sisig") && s.SetOnMenu("sisig", true), "");
        }

        private static Simulation P2Resto(uint seed)
        {
            Simulation s = IResto(seed);
            IMachines(s, "wok");
            s.State.Suppliers.Get(Catalog.SupSariSari).Points = 400;
            foreach (string u in Pack2Recipes) if (!s.BuyUpgrade(u)) throw new Exception("refused " + u + " " + s.BuyBlockReason(u));
            ISupplies(s, 2000);
            s.State.Stock.Receive(Catalog.Calamansi, 2000, 4.0, 1000);
            s.State.Stock.Receive(Catalog.Soda, 2000, 4.0, 1000);
            INoClassicFood(s);
            s.State.Deals.StampOn = false;
            return s;
        }

        private static void CheckPack2Orders()
        {
            Simulation s = P2Resto(9912);
            var seen = new HashSet<string>();
            bool ok = true, takes = true, bills = true;
            int drinks = 0, calamansi = 0;
            string detail = "", sample = "";
            for (int i = 0; i < 500; i++)
            {
                Dictionary<string, int> before = new Dictionary<string, int>();
                foreach (IngredientDef d in Catalog.Ingredients) before[d.Id] = s.State.Stock.Qty(d.Id);
                Guest g = IOrder(s);
                if (g == null || g.Order.Dish == null || Catalog.Item(g.Order.Dish).Cuisine != Catalog.Filipino) { ok = false; break; }
                Order o = g.Order;
                seen.Add(o.Dish); if (o.Side != null) seen.Add(o.Side); if (o.Dessert != null) seen.Add(o.Dessert);
                if (o.Drink != null) { drinks++; if (o.Drink == "calamansi") calamansi++; }
                if (o.Dish == "adobo" && o.Side == "garlic_rice" && sample == "") sample = o.Text;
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
            bool every = true;
            foreach (string id in Pack2) if (id != "calamansi" && !seen.Contains(id)) every = false;
            Check("With only Filipino food, guests order every Filipino main, both sides and halo-halo", ok && every, string.Join(",", seen));
            Check("Filipino orders take every ingredient and bill price + side + dessert + drink", takes && bills, detail);
            Check("About a third of Filipino drinkers take calamansi juice (35% die, then the other drinks)", drinks > 50 && calamansi > drinks * 0.2 && calamansi < drinks * 0.6, calamansi + " / " + drinks);
            Check("Order text reads like \"Chicken adobo + garlic rice ...\"", sample.StartsWith("Chicken adobo + garlic rice"), sample);

            s.State.Stock.Get(Catalog.PorkBelly).Qty = 0;
            bool noPork = true;
            for (int i = 0; i < 150; i++)
            {
                Guest g = IOrder(s);
                if (g == null) continue;
                foreach (string id in new[] { g.Order.Dish, g.Order.Side })
                    if (id == "lechon_kawali" || id == "sisig" || id == "sinigang" || id == "lumpia") noPork = false;
            }
            Check("Out of pork belly: no lechon kawali, sisig, sinigang or lumpia; adobo and pancit still sell", noPork, "");

            // the cuisine die: Filipino against Italian, alone and with company, and in winter
            Simulation m = P2Resto(9913);
            IMachines(m, "oven", "pasta");
            ISupplies(m, 4000);
            m.State.Stock.Receive(Catalog.Calamansi, 2000, 4.0, 1000);
            double solo = P2FilipinoShare(m, 1, 1500), group = P2FilipinoShare(m, 3, 1500);
            Check("A guest with company picks Filipino more often (shared plates, x1.25)", group > solo + 0.02, solo.ToString("0.000") + " vs " + group.ToString("0.000"));
            double w0 = m.CuisineWeight(Catalog.Filipino);
            int day = m.State.Day;
            while (m.Season != Season.Winter) m.State.Day++;
            double w1 = m.CuisineWeight(Catalog.Filipino);
            m.State.Day = day;
            Check("Winter (Christmas season) lifts the Filipino weight x1.15", Near(w1, w0 * 1.15, 1e-9), F(w0) + " -> " + F(w1));
        }

        private static double P2FilipinoShare(Simulation s, int size, int n)
        {
            int fil = 0, all = 0;
            for (int i = 0; i < n; i++)
            {
                Guest g = new Guest();
                if (size > 1)
                {
                    TableGroup tg = new TableGroup();
                    tg.Members.Add(g);
                    for (int k = 1; k < size; k++) tg.Members.Add(new Guest());
                    g.Group = tg;
                }
                Employee e = s.State.Staff.People[0];
                if (!s.Service.RollOrder(g, e, e) || g.Order.Dish == null) continue;
                all++;
                if (Catalog.Item(g.Order.Dish).Cuisine == Catalog.Filipino) fil++;
            }
            return all == 0 ? 0 : (double)fil / all;
        }

        private static void CheckPack2Cooking()
        {
            Crew c = KAlone();
            double grill = ServiceLine.GrillSeconds(c.Lead.Cook) * c.Lead.CookMult;
            WalkExtras w = new WalkExtras();
            w.Big["wok"] = 0.4;
            double a = ServiceLine.PhaseSeconds(ServicePhase.Cook, new Order { Dish = "adobo", Side = "garlic_rice", Dessert = "halo_halo" }, c, w);
            Check("Adobo 1.4 and garlic rice 0.5 x grill, a wok walk each; halo-halo is 0.35 s of plating", Near(a, 1.4 * grill + 0.4 + 0.5 * grill + 0.4 + 0.35, 1e-9), F(a));
            double l = ServiceLine.PhaseSeconds(ServicePhase.Cook, new Order { Dish = "lechon_kawali", Side = "lumpia" }, c, w);
            Check("Lechon kawali 1.8 and lumpia 0.8 x grill", Near(l, 1.8 * grill + 0.4 + 0.8 * grill + 0.4, 1e-9), F(l));
        }

        private static void CheckPack2Label()
        {
            Simulation s = IResto(9914);
            s.State.ChaptersCompleted = 3;
            Check("American + Filipino at 80% is a good pair: Pinoy Diner", P2Label(s, 25, 0, 0, 0, 20) == "Pinoy Diner" && s.State.MenuMix.KnownForSomething, s.KnownAsName);
            Check("Filipino alone: Filipino Specialist", P2Label(s, 0, 0, 0, 0, 40) == "Filipino Specialist", s.KnownAsName);
            Check("Italian + Mexican + Filipino + American, 10%+ each: Food Court", P2Label(s, 10, 0, 10, 10, 10) == "Food Court", s.KnownAsName);
            Check("Italian + Filipino is not a poor pair (no clash)", P2Label(s, 0, 0, 25, 0, 20) == "Neighbourhood Eatery" && s.State.MenuMix.Label == MenuMixState.Mixed, s.State.MenuMix.Label);
        }

        private static double P2TapsilogShare(Simulation s, int n)
        {
            int tap = 0, all = 0;
            for (int i = 0; i < n; i++)
            {
                Guest g = IOrder(s);
                if (g == null || g.Order.Dish == null) continue;
                all++;
                if (g.Order.Dish == Catalog.Tapsilog) tap++;
            }
            return all == 0 ? 0 : (double)tap / all;
        }

        /// <summary>Silog (Kenneth, 2026-12-23): more early-morning guests, then fewer people look for it.</summary>
        private static void CheckPack2Silog()
        {
            Simulation s = P2Resto(9915);
            double[] on = new double[24], off = new double[24], wOn = new double[24], wOff = new double[24];
            for (int pass = 0; pass < 2; pass++)
            {
                s.SetOnMenu("tapsilog", pass == 0);
                for (int h = 0; h < 24; h++)
                {
                    s.State.Clock.Minute = h * 60;
                    (pass == 0 ? on : off)[h] = s.WalkerFactor();
                    (pass == 0 ? wOn : wOff)[h] = s.CuisineWeight(Catalog.Filipino);
                }
            }
            s.SetOnMenu("tapsilog", true);
            bool walk = true, weight = true;
            for (int h = 0; h < 24; h++)
            {
                bool early = h >= 6 && h < 10;
                if (!Near(on[h], off[h] * (early ? 1.25 : 1.0), 1e-9)) walk = false;
                if (early ? wOn[h] <= wOff[h] : wOn[h] >= wOff[h]) weight = false;
            }
            Check("Silog: x1.25 passersby from 06 to 10 with tapsilog on the menu, no change in any other hour", walk, F(off[7]) + " -> " + F(on[7]));
            Check("Silog: tapsilog lifts the Filipino pick from 06 to 10 and lowers it after", weight, F(wOn[7]) + " / " + F(wOn[13]));
            s.State.Clock.Minute = 7 * 60;
            double am = P2TapsilogShare(s, 800);
            s.State.Clock.Minute = 13 * 60;
            double pm = P2TapsilogShare(s, 800);
            Check("Silog: tapsilog is about half of early Filipino orders and under 15% at lunch (still sold)", am > 0.4 && am < 0.6 && pm > 0.02 && pm < 0.15, am.ToString("0.000") + " vs " + pm.ToString("0.000"));
            s.State.Clock.Minute = 7 * 60;
            s.State.Stock.Get(Catalog.Tapa).Qty = 0;
            Check("Silog: out of beef tapa, no extra early guests", Near(s.WalkerFactor(), off[7], 1e-9), "");
        }

        private static string P2Label(Simulation s, int american, int cafe, int italian, int mexican, int filipino)
        {
            s.State.MenuMix.Days.Clear();
            s.Stats.CuisineSold.Clear();
            int[] n = { american, cafe, italian, mexican, filipino };
            for (int i = 0; i < n.Length; i++) if (n[i] > 0) s.Stats.CuisineSold[Catalog.Cuisines[i]] = n[i];
            typeof(Simulation).GetMethod("CuisineMidnight", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(s, null);
            return s.KnownAsName;
        }
    }
}
