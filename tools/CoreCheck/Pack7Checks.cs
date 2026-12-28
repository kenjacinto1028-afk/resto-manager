using System;
using System.Collections.Generic;
using System.Reflection;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for menu pack 7 (Vietnamese). See docs/specs/pack-7-vietnamese.md sections 6 and 8.</summary>
    internal static partial class Program
    {
        private static readonly string[] Pack7 = { "pho", "banh_mi", "summer_rolls", "bun_cha", "banh_xeo", "che", "viet_coffee" };
        private static readonly string[] Pack7Recipes = { "banh_mi_recipe", "summer_rolls_recipe", "bun_cha_recipe", "banh_xeo_recipe", "che_recipe", "viet_coffee_recipe" };

        private static void CheckPack7()
        {
            CheckPack7Catalogue();
            CheckPack7Gates();
            CheckPack7Orders();
            CheckPack7Drinks();
            CheckPack7Cooking();
            CheckPack7Broth();
            CheckPack7Weights();
            CheckPack7Save();
        }

        private static void CheckPack7Catalogue()
        {
            string[] names = { "Ph\u1edf", "B\u00e1nh m\u00ec", "Fresh spring rolls", "B\u00fan ch\u1ea3", "B\u00e1nh x\u00e8o", "Ch\u00e8", "Vietnamese iced coffee" };
            double[] price = { 11, 6, 5, 10, 10, 4, 4 }, lo = { 4, 2, 1.5, 3, 3, 1, 1 }, hi = { 28, 16, 12, 26, 24, 10, 10 }, recipe = { 0, 80, 50, 160, 140, 70, 50 };
            string[] kind = { "main", "main", "side", "main", "main", "dessert", "drink" };   // 5.6: ph\u1edf was 12, b\u00fan ch\u1ea3 was 11
            string[] machine = { "stockpot", "grill", null, "grill", "grill", null, null };
            string[] uses = { "rice_noodles,broth,beef_brisket,viet_herbs", "baguette,pork_belly,viet_herbs", "rice_paper,tofu,viet_herbs", "rice_noodles,pork_belly,viet_herbs", "banh_xeo_batter,pork_belly,viet_herbs", "che_mix", "" };
            string bad = "";
            for (int i = 0; i < Pack7.Length; i++)
            {
                MenuItemDef d = Catalog.Item(Pack7[i]);
                if (d == null) { bad += Pack7[i] + " missing "; continue; }
                if (d.Name != names[i] || d.Cuisine != Catalog.Vietnamese || !d.RestaurantOnly || d.TableOnly || d.Spicy || d.Kind != kind[i] || d.Vegetarian != (d.Id == "summer_rolls") || !Simulation.CanSwitchOff(d.Id)) bad += d.Id + " flags ";
                if (d.DefaultPrice != price[i] || d.MinPrice != lo[i] || d.MaxPrice != hi[i]) bad += d.Id + " price ";
                if (d.Machine != machine[i] || d.AlsoNeeds != null) bad += d.Id + " machine ";
                if (string.Join(",", d.Uses ?? new string[0]) != uses[i]) bad += d.Id + " uses ";
                UpgradeDef u = d.RequiresUpgrade == null ? null : Catalog.Upgrade(d.RequiresUpgrade);
                if (d.Id == "pho" ? d.RequiresUpgrade != null : u == null || u.Id != Pack7Recipes[i - 1] || !u.IsRecipe || u.Price != recipe[i] || u.NeedsSupplier != Catalog.SupAsian || u.NeedsSupplierLevel != (d.Id == "bun_cha" ? 1 : 0)) bad += d.Id + " recipe ";
                double cost = 0;
                foreach (string ing in d.Uses ?? new[] { d.Id })
                {
                    ProductDef p = Array.Find(Catalog.Products, x => x.ItemId == (ing == Catalog.Broth ? Catalog.PorkBones : ing) && (x.SupplierId == Catalog.SupAsian || x.SupplierId == "butcher" || x.SupplierId == "bakery"));
                    if (p == null) bad += d.Id + " " + ing + " not sold ";
                    else cost += (double)p.PackPrice / p.Portions;
                }
                if (cost < 0.10 * d.DefaultPrice || cost > 0.40 * d.DefaultPrice) bad += d.Id + " food cost " + F(cost) + " ";
            }
            Check("Menu pack 7: the 7 Vietnamese items with their names, prices, ingredients and recipes at a fair food cost", bad == "", bad);

            string[] ids = { "asian_rice_noodles", "asian_rice_paper", "asian_herbs", "asian_batter", "asian_che", "butcher_brisket", "bakery_baguette", "asian_viet_coffee" };
            string[] sup = { "asian", "asian", "asian", "asian", "asian", "butcher", "bakery", "asian" };
            int[] portions = { 30, 40, 24, 30, 15, 20, 20, 30 }, quality = { 4, 4, 4, 4, 4, 4, 5, 4 };
            double[] cash = { 10, 10, 10, 9, 13, 24, 10, 15 };
            string[] groups = { "H", "H", "F", "H", "E", "D", "C", "H" };
            bad = "";
            for (int i = 0; i < ids.Length; i++)
            {
                ProductDef p = Catalog.Product(ids[i]);
                if (p == null || p.SupplierId != sup[i] || p.Portions != portions[i] || p.PackPrice != cash[i] || p.Quality != quality[i] || Catalog.GroupOf(p.ItemId).Id != groups[i]) bad += ids[i] + " ";
            }
            Check("The Vietnamese packs: supplier, portions, price, quality and keeping group; brisket and baguettes only to a restaurant",
                bad == "" && Catalog.Product("butcher_brisket").RestaurantOnly && Catalog.Product("bakery_baguette").RestaurantOnly, bad);
            Check("Vietnamese is the twelfth cuisine; Office block and Station square like it and the grocer says so; the broth is just \"Broth\"",
                Catalog.Cuisines.Length == 15 && Catalog.Cuisines[11] == Catalog.Vietnamese && Catalog.DishCuisines[Catalog.DishCuisines.Length - 5] == Catalog.Vietnamese &&   // step 5.3 and menu pack 8: Chef, Middle Eastern and Café came after it
                Catalog.CuisineName(Catalog.Vietnamese) == "Vietnamese"
                && Array.IndexOf(Catalog.Place("office").Fans, Catalog.Vietnamese) >= 0 && Array.IndexOf(Catalog.Place("station").Fans, Catalog.Vietnamese) >= 0
                && Catalog.Supplier(Catalog.SupAsian).Delivers.Contains("Vietnamese") && Catalog.Supplier(Catalog.SupAsian).Blurb.Contains("Vietnamese") && Catalog.Ingredient(Catalog.Broth).Name == "Broth", "");
        }

        private static List<ProductDef> P7Samples(Simulation s) { return (List<ProductDef>)typeof(Simulation).GetMethod("SampleProducts", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(s, null); }

        private static readonly string[] Pack7Samples = { "asian_rice_noodles", "asian_rice_paper", "asian_herbs", "asian_batter", "asian_che", "butcher_brisket", "bakery_baguette", "asian_viet_coffee" };

        private static void CheckPack7Gates()
        {
            Simulation stand = CSim(10700);
            Check("At the stand the Vietnamese recipes are refused", stand.BuyBlockReason("banh_mi_recipe") == "Only at a restaurant.", stand.BuyBlockReason("banh_mi_recipe"));
            Simulation s = IResto(10701);
            string on = "";
            foreach (string id in Pack7) if (s.Sellable(id)) on += id + " ";
            Check("Without a stock pot or a recipe nothing Vietnamese is on the menu", on == "" && s.CuisineWeight(Catalog.Vietnamese) == 0, on);
            Check("Bun cha without the supplier level is refused with the points", s.BuyBlockReason("bun_cha_recipe") == "Needs the Asian grocer to count you as Regular (0 / 400 points).", s.BuyBlockReason("bun_cha_recipe"));
            Check("Without Vietnamese dishes a rep hands out none of the new packs", !P7Samples(s).Exists(p => Array.IndexOf(Pack7Samples, p.Id) >= 0), "");
            IMachines(s, "stockpot");
            on = "";
            foreach (string id in Pack7) if (s.Sellable(id)) on += id + " ";
            Check("The stock pot alone puts ph\u1edf on the menu, without a noodle boiler", on == "pho ", on);
            List<ProductDef> l = P7Samples(s);
            Check("...then a rep can hand out its herbs and brisket, but nothing only other dishes use", l.Exists(p => p.Id == "asian_herbs") && l.Exists(p => p.Id == "butcher_brisket")
                && !l.Exists(p => p.Id == "asian_batter" || p.Id == "asian_rice_paper" || p.Id == "bakery_baguette" || p.Id == "asian_viet_coffee"), "");
            Simulation t = P7Resto(10702);
            string off = "";
            foreach (string id in Pack7) if (!t.Sellable(id)) off += id + " ";
            Check("With the stock pot and all six recipes every Vietnamese item is on sale", off == "", off + t.MenuCount);
        }

        /// <summary>A restaurant with the whole Vietnamese menu, full shelves and no classic food.</summary>
        private static Simulation P7Resto(uint seed, string place = "park", int stock = 3000)
        {
            Simulation s = IResto(seed, place);
            s.State.Suppliers.Get(Catalog.SupAsian).Points = 400;
            IMachines(s, "stockpot");
            foreach (string u in Pack7Recipes) if (!s.BuyUpgrade(u)) throw new Exception("refused " + u + " " + s.BuyBlockReason(u));
            ISupplies(s, stock);
            s.State.Stock.Receive(Catalog.VietCoffee, stock, 4.0, 1000);
            s.State.Stock.Receive(Catalog.Soda, stock, 4.0, 1000);
            INoClassicFood(s);
            s.State.Deals.StampOn = false;
            return s;
        }

        private static void CheckPack7Orders()
        {
            Simulation s = P7Resto(10703);
            var seen = new HashSet<string>();
            bool ok = true, takes = true, bills = true;
            string detail = "";
            for (int i = 0; i < 800; i++)
            {
                Dictionary<string, int> before = new Dictionary<string, int>();
                foreach (IngredientDef d in Catalog.Ingredients) before[d.Id] = s.State.Stock.Qty(d.Id);
                Guest g = IOrder(s);
                if (g == null || g.Order.Dish == null || Catalog.Item(g.Order.Dish).Cuisine != Catalog.Vietnamese) { ok = false; detail = g == null ? "no order" : g.Order.Text; break; }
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
            foreach (string id in Pack7) if (Catalog.Item(id).Kind != "drink" && !seen.Contains(id)) missing += id + " ";
            Check("With only Vietnamese food, guests order every main, the rolls and ch\u00e8", ok && missing == "", missing + detail);
            Check("Vietnamese orders take every ingredient and bill price + side + dessert + drink", takes && bills, detail);
        }

        private static void P7Count(Simulation s, int n, out int drinks, out int coffee)
        {
            drinks = 0; coffee = 0;
            for (int i = 0; i < n; i++)
            {
                Guest g = IOrder(s);
                if (g == null || g.Order.Drink == null) continue;
                drinks++;
                if (g.Order.Drink == "viet_coffee") coffee++;
            }
        }

        private static void CheckPack7Drinks()
        {
            int d, c;
            Simulation s = P7Resto(10704);
            P7Count(s, 2000, out d, out c);
            // 40% straight away, then 5% of the rest
            Check("A Vietnamese drinker takes the iced coffee about 43% of the time", d > 300 && c > d * 0.38 && c < d * 0.48, c + " / " + d);
            s = P7Resto(10705);
            s.State.Stock.Get(Catalog.VietCoffee).Qty = 0;
            P7Count(s, 400, out d, out c);
            Check("Out of coffee: they take soda instead", d > 50 && c == 0, c + " / " + d);
            s = P7Resto(10706);
            foreach (IngredientDef i in Catalog.Ingredients) s.State.Stock.Get(i.Id).Qty = 0;
            s.State.Stock.Receive(Catalog.HotDog, 3000, 4.0, 1000);
            P7Count(s, 3000, out d, out c);
            Check("Other orders sometimes take the iced coffee (about 5%)", d > 300 && c > d * 0.02 && c < d * 0.09, c + " / " + d);

            // the drink off the menu rolls no die: the same orders as without its stock
            Simulation a = IResto(10707), b = IResto(10707);
            a.State.Stock.Receive(Catalog.VietCoffee, 100, 4.0, 10);
            b.State.Stock.Receive(Catalog.Soda, 100, 4.0, 10); a.State.Stock.Receive(Catalog.Soda, 100, 4.0, 10);
            bool same = true;
            for (int i = 0; i < 300; i++)
            {
                Guest x = IOrder(a), y = IOrder(b);
                if ((x == null) != (y == null) || a.State.Rng.State != b.State.Rng.State) same = false;
            }
            Check("Without the recipe the iced coffee rolls no die", same, "");
        }

        private static void CheckPack7Cooking()
        {
            Crew c = KAlone();
            double grill = ServiceLine.GrillSeconds(c.Lead.Cook) * c.Lead.CookMult;
            WalkExtras w = new WalkExtras { Grill = 0.3 };
            double a = ServiceLine.PhaseSeconds(ServicePhase.Cook, new Order { Dish = "banh_mi", Side = "summer_rolls", Dessert = "che" }, c, w);
            Check("Banh mi half the grill time and a grill walk; rolls and ch\u00e8 0.35 s of plating each", Near(a, 0.5 * grill + 0.3 + 0.35 + 0.35, 1e-9), F(a));
            Check("Cook factors: ph\u1edf 1.2, b\u00e1nh m\u00ec 0.5, b\u00fan ch\u1ea3 1.6, b\u00e1nh x\u00e8o 1.5",
                ServiceLine.CookFactor("pho") == 1.2 && ServiceLine.CookFactor("banh_mi") == 0.5 && ServiceLine.CookFactor("bun_cha") == 1.6 && ServiceLine.CookFactor("banh_xeo") == 1.5, "");   // 5.6: was 0.9, 0.5, 1.3, 1.2
        }

        private static void CheckPack7Broth()
        {
            Simulation s = JResto(10708);
            s.SetOnMenu("pho", true);
            foreach (string id in new[] { "miso_ramen", "gyoza", "karaage", "mochi" }) s.SetOnMenu(id, false);
            int bowls = s.State.Stock.Qty(Catalog.Broth), ramen = 0, pho = 0;
            for (int i = 0; i < 200; i++)
            {
                Guest g = IOrder(s);
                if (g.Order.Dish == "pho") pho++; else if (g.Order.Dish == "shoyu_ramen") ramen++;
            }
            Check("Ph\u1edf and ramen empty the same bowls", ramen > 0 && pho > 0 && bowls - s.State.Stock.Qty(Catalog.Broth) == ramen + pho, ramen + " " + pho);
            Check("Broth says who uses it", Catalog.UsedByText("broth") == "Used by: Shoyu ramen, Spicy miso ramen, Ph\u1edf, Udon soup", Catalog.UsedByText("broth"));

            const string noPho = "No pork bones for broth. No broth means no ph\u1edf: order some from the Local butcher.";
            Simulation p = IResto(10709);
            IMachines(p, "stockpot");
            List<string> notes = new List<string>();
            p.Events.Notice += delegate (string t) { notes.Add(t); };
            p.State.Stock.Get(Catalog.PorkBones).Qty = 0;
            for (int i = 0; i < 20; i++) p.Tick(0.1);
            Check("Ph\u1edf alone, no bones: the notice says ph\u1edf, once", notes.FindAll(n => n == noPho).Count == 1, string.Join("|", notes.ToArray()));
            p.State.Stock.Receive(Catalog.PorkBones, 100, 4.0, 30);
            p.Tick(0.1);
            Check("Auto starts a pot for ph\u1edf alone", p.PotSimmering && p.PotBowls == 60, p.BrothBlockReason());
        }

        private static void CheckPack7Weights()
        {
            Simulation s = P7Resto(10710);
            double[] crave = { 0.5, 1.5, 0.8, 1.1, 0.7 };
            int band = Demand.CraveIndex(s.State.Clock.Hour);
            Check("Vietnamese weight: appeal 0.9 x craving at fair prices", Near(s.CuisineWeight(Catalog.Vietnamese), 0.9 * crave[band], 1e-9), F(s.CuisineWeight(Catalog.Vietnamese)));
            Simulation o = P7Resto(10711, "office");
            Check("Office block: the fans weigh it x1.3", Near(o.CuisineWeight(Catalog.Vietnamese), 0.9 * crave[Demand.CraveIndex(o.State.Clock.Hour)] * 1.3, 1e-9), F(o.CuisineWeight(Catalog.Vietnamese)));

            Simulation l = IResto(10712);
            l.State.ChaptersCompleted = 3;
            Check("Caf\u00e9 + Vietnamese at 80% is a good pair: Saigon Caf\u00e9", P4Label(l, 0, 25, 0, 0, 0, 0, 0, 0, 0, 0, 0, 20) == "Saigon Caf\u00e9" && l.State.MenuMix.KnownForSomething, l.KnownAsName);
            Check("Vietnamese alone: Vietnamese Specialist", P4Label(l, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 40) == "Vietnamese Specialist", l.KnownAsName);
            Check("Japanese + Vietnamese is just Mixed (no clash)", P4Label(l, 0, 0, 0, 0, 0, 0, 0, 0, 25, 0, 0, 20) == "Neighbourhood Eatery" && l.State.MenuMix.Label == MenuMixState.Mixed, l.State.MenuMix.Label);
            P4Label(l, 0, 25, 0, 0, 0, 0, 0, 0, 0, 0, 0, 20);
            Simulation back = P7Load(P3Save(l));
            Check("Saigon Caf\u00e9 survives save and load", back.State.MenuMix.Label == MenuMixState.SaigonCafe, back.State.MenuMix.Label);
        }

        private static Simulation P7Load(SaveState s)
        {
            SaveService svc = new SaveService(new MemorySaveStore(), delegate { return "2026-12-22T10:00:00Z"; });
            return Simulation.FromSave(svc.FromJson(svc.ToJson(new SaveFile { State = s })).State);
        }

        private static string P7Off(Simulation s) { List<string> l = new List<string>(s.State.MenuMix.Off); l.Sort(StringComparer.Ordinal); return string.Join(",", l.ToArray()); }

        /// <summary>A save from before this pack: a stock pot, and the player's own dishes already filling all 16 slots.</summary>
        private static Simulation P7FullKitchen(uint seed)
        {
            Simulation s = JResto(seed);
            IMachines(s, "oven", "pasta", "wok");
            s.State.Stock.Get(Catalog.BeefBrisket).Qty = 0;   // brisket did not exist yet
            s.SetOnMenu("pho", false);
            foreach (MenuItemDef d in Catalog.Items) if (s.MenuCount < s.MenuSlots && d.Id != "pho") s.SetOnMenu(d.Id, true);
            return s;
        }

        private static void CheckPack7Save()
        {
            Simulation s = P7FullKitchen(10713);
            string mine = P7Off(s);
            Check("(a full menu of the player's own dishes)", s.MenuCount == s.MenuSlots && s.SwitchedOff("pho"), s.MenuCount + "");
            s.State.MenuMix.Off.Remove("pho");   // as an old save has it: nobody ever switched ph\u1edf off
            Simulation back = P7Load(P3Save(s));
            Check("Loading an old save with a stock pot and a full menu: ph\u1edf starts off, nothing else changes", back.OwnsItem("pho") && back.SwitchedOff("pho") && back.MenuCount == back.MenuSlots && P7Off(back) == mine, back.MenuCount + " " + P7Off(back));

            s.State.Stock.Receive(Catalog.BeefBrisket, 20, 4.0, 24);
            back = P7Load(P3Save(s));
            Check("...but a player who already stocks brisket keeps ph\u1edf on", !back.SwitchedOff("pho") && back.MenuCount == back.MenuSlots + 1, back.MenuCount + "");

            Simulation room = JResto(10714);
            room.SetOnMenu("pho", true);
            Check("(room on the menu)", room.MenuCount <= room.MenuSlots, room.MenuCount + "");
            back = P7Load(P3Save(room));
            Check("With room on the menu, an old stock pot brings ph\u1edf switched on", back.Sellable("pho") && !back.SwitchedOff("pho") && back.MenuCount == room.MenuCount, "");

            // moving back to a parked place whose menu is full
            s.State.Stock = new Inventory();
            Site box = new Site { Place = "office" };
            s.State.ParkActive(box);
            typeof(Simulation).GetMethod("EnterParked", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(s, new object[] { box });
            Check("Moving back to a restaurant with a full menu: ph\u1edf starts off, nothing else changes", s.OwnsItem("pho") && s.SwitchedOff("pho") && s.MenuCount == s.MenuSlots && P7Off(s) == mine, s.MenuCount + " " + P7Off(s));
        }
    }
}
