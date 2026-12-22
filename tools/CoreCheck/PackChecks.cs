using System;
using System.Collections.Generic;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for menu pack 1 (Italian and Mexican extras). See docs/specs/pack-1-italian-mexican-extras.md section 6.</summary>
    internal static partial class Program
    {
        private static readonly string[] Pack1 = { "carbonara", "minestrone", "bruschetta", "panna_cotta", "enchiladas", "tamales", "elote", "guacamole", "tres_leches" };

        private static void CheckPack1()
        {
            CheckPack1Catalogue();
            CheckPack1Recipes();
            CheckPack1Orders();
            CheckPack1Cooking();
        }

        private static void CheckPack1Catalogue()
        {
            string bad = "";
            foreach (string id in Pack1)
            {
                MenuItemDef d = Catalog.Item(id);
                if (d == null) { bad += id + " missing "; continue; }
                UpgradeDef u = Catalog.Upgrade(d.RequiresUpgrade ?? "");
                if (u == null || !u.IsRecipe) { bad += id + " recipe "; continue; }
                string sup = d.Cuisine == Catalog.Italian ? Catalog.SupDeli : d.Cuisine == Catalog.Mexican ? Catalog.SupMercado : null;
                if (sup == null || u.NeedsSupplier != sup) bad += id + " supplier ";
                if (!d.RestaurantOnly || d.Uses == null || d.Uses.Length == 0) bad += id + " uses ";
                if (d.Kind != "main" && d.Kind != "side" && d.Kind != "dessert") bad += id + " kind ";
                if (d.Machine == null && d.Kind == "main") bad += id + " main needs a machine ";
                if (Pricing.Fair(id) <= 0 || d.MinPrice >= d.DefaultPrice || d.MaxPrice <= d.DefaultPrice) bad += id + " price ";
                if (d.Machine != null && ServiceLine.CookFactor(id) <= 0) bad += id + " cook factor ";
            }
            Check("Menu pack 1: 9 dishes, each with a recipe from the deli or the Mercado, a kind, ingredients, prices and a cook factor", bad == "", bad);
            int family = 0;
            foreach (UpgradeDef u in Catalog.Upgrades) if (u.NeedsSupplierLevel > 0 && (u.NeedsSupplier == Catalog.SupDeli || u.NeedsSupplier == Catalog.SupMercado)) family++;
            Check("Two family recipes (carbonara, enchiladas) need the supplier at Regular", family == 2 && Catalog.Upgrade("carbonara_recipe").NeedsSupplierLevel == 1 && Catalog.Upgrade("enchiladas_recipe").NeedsSupplierLevel == 1, family.ToString());
        }

        private static void CheckPack1Recipes()
        {
            Simulation stand = CSim(9900);
            Check("At the stand the pack recipes are refused", stand.BuyBlockReason("minestrone_recipe") == "Only at a restaurant." && stand.BuyBlockReason("guacamole_recipe") == "Only at a restaurant.", stand.BuyBlockReason("minestrone_recipe"));

            Simulation s = IResto(9901);
            s.State.Suppliers.Get("deli").Points = 0;
            string why = s.BuyBlockReason("carbonara_recipe");
            Check("Carbonara before the deli counts you as Regular: refused with the points", why == "Needs the Italian deli to count you as Regular (0 / 400 points).", why);
            s.State.Suppliers.Get("deli").Points = 400;
            Check("...and allowed at 400 points", s.BuyBlockReason("carbonara_recipe") == null && s.BuyUpgrade("carbonara_recipe"), s.BuyBlockReason("carbonara_recipe"));
            Check("A recipe without its machine puts nothing on the menu (carbonara needs the pasta cooker)", !s.Sellable("carbonara"), "");
            IMachines(s, "pasta");
            Check("...with the pasta cooker it is on", s.Sellable("carbonara"), "");
            Check("Panna cotta, guacamole and tres leches need no machine",
                s.BuyUpgrade("panna_cotta_recipe") && s.Sellable("panna_cotta") && s.BuyUpgrade("guacamole_recipe") && s.Sellable("guacamole") && s.BuyUpgrade("tres_leches_recipe") && s.Sellable("tres_leches"), "");
            Check("Pack dishes can be switched off", Simulation.CanSwitchOff("carbonara") && s.SetOnMenu("carbonara", false) && !s.Sellable("carbonara") && s.SetOnMenu("carbonara", true), "");
        }

        private static void CheckPack1Orders()
        {
            Simulation s = IResto(9902);
            IMachines(s, "oven", "pasta");
            s.State.Suppliers.Get("deli").Points = 400;
            foreach (string u in new[] { "tiramisu_recipe", "carbonara_recipe", "minestrone_recipe", "bruschetta_recipe", "panna_cotta_recipe" })
                if (!s.BuyUpgrade(u)) throw new Exception("refused " + u + " " + s.BuyBlockReason(u));
            ISupplies(s, 2000);
            INoClassicFood(s);
            s.State.Deals.StampOn = false;
            var seen = new HashSet<string>();
            bool ok = true, takes = true, bills = true;
            string detail = "";
            for (int i = 0; i < 400; i++)
            {
                Dictionary<string, int> before = new Dictionary<string, int>();
                foreach (IngredientDef d in Catalog.Ingredients) before[d.Id] = s.State.Stock.Qty(d.Id);
                Guest g = IOrder(s);
                if (g == null || g.Order.Dish == null || Catalog.Item(g.Order.Dish).Cuisine != Catalog.Italian) { ok = false; break; }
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
            Check("Italian with the pack: carbonara and minestrone are ordered, both sides (garlic bread, bruschetta) and both desserts (tiramisu, panna cotta) come up",
                ok && seen.Contains("carbonara") && seen.Contains("minestrone") && seen.Contains("garlic_bread") && seen.Contains("bruschetta") && seen.Contains("tiramisu") && seen.Contains("panna_cotta"), string.Join(",", seen));
            Check("Pack dishes take every ingredient (carbonara takes cream, like panna cotta) and bill price x count + side + dessert + drink", takes && bills, detail);

            Simulation m = IResto(9903);
            IMachines(m, "plancha", "steamer");
            m.BuyUpgrade("fryer");
            m.State.Suppliers.Get("mercado").Points = 400;
            foreach (string u in new[] { "churros_recipe", "enchiladas_recipe", "tamales_recipe", "elote_recipe", "guacamole_recipe", "tres_leches_recipe" })
                if (!m.BuyUpgrade(u)) throw new Exception("refused " + u + " " + m.BuyBlockReason(u));
            ISupplies(m, 2000);
            INoClassicFood(m);
            m.State.Deals.StampOn = false;
            var ms = new HashSet<string>();
            bool mok = true; string sample = "";
            for (int i = 0; i < 400; i++)
            {
                Guest g = IOrder(m);
                if (g == null || g.Order.Dish == null || Catalog.Item(g.Order.Dish).Cuisine != Catalog.Mexican) { mok = false; break; }
                Order o = g.Order;
                ms.Add(o.Dish); if (o.Side != null) ms.Add(o.Side); if (o.Dessert != null) ms.Add(o.Dessert);
                if (o.Dish == "tamales" && o.Side == "elote" && sample == "") sample = o.Text;
            }
            Check("Mexican with the pack: enchiladas and tamales; nachos, elote and guacamole; churros and tres leches all come up",
                mok && ms.Contains("enchiladas") && ms.Contains("tamales") && ms.Contains("nachos") && ms.Contains("elote") && ms.Contains("guacamole") && ms.Contains("churros") && ms.Contains("tres_leches"), string.Join(",", ms));
            Check("Order text reads like \"Tamales + elote ...\"", sample.StartsWith("Tamales + elote"), sample);

            m.State.Stock.Get(Catalog.Corn).Qty = 0;
            bool noElote = true;
            for (int i = 0; i < 100; i++) { Guest g = IOrder(m); if (g != null && g.Order.Side == "elote") noElote = false; }
            Check("Out of corn: no elote is sold", noElote, "");
        }

        private static void CheckPack1Cooking()
        {
            Crew c = KAlone();
            double grill = ServiceLine.GrillSeconds(c.Lead.Cook) * c.Lead.CookMult;
            WalkExtras w = new WalkExtras();
            w.Big["pasta"] = 0.4; w.Big["steamer"] = 0.2; w.Big["plancha"] = 0.3;
            double carb = ServiceLine.PhaseSeconds(ServicePhase.Cook, new Order { Dish = "carbonara", Dessert = "panna_cotta" }, c, w);
            Check("Carbonara: 1.6 x grill time + the walk to the pasta cooker; panna cotta is 0.35 s of plating", Near(carb, 1.6 * grill + 0.4 + 0.35, 1e-9), F(carb));
            double tam = ServiceLine.PhaseSeconds(ServicePhase.Cook, new Order { Dish = "tamales", Side = "guacamole", Dessert = "tres_leches" }, c, w);
            Check("Tamales 1.4 x grill + steamer walk; guacamole and tres leches only plated", Near(tam, 1.4 * grill + 0.2 + 0.35 + 0.35, 1e-9), F(tam));
            double en = ServiceLine.PhaseSeconds(ServicePhase.Cook, new Order { Dish = "enchiladas", Side = "elote" }, c, w);
            Check("Enchiladas 1.3 and elote 0.6 x grill, plancha walk each", Near(en, 1.3 * grill + 0.3 + 0.6 * grill + 0.3, 1e-9), F(en));
        }
    }
}
