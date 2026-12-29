using System;
using System.Collections.Generic;
using System.Reflection;
using Cafe.Core;
using Newtonsoft.Json;

namespace CoreCheck
{
    /// <summary>Checks for step 3.7 (Italian and Mexican food, the big machines, "known as" labels). See docs/specs/3.7-italian-mexican.md section 11.</summary>
    internal static partial class Program
    {
        private static void CheckCuisine37()
        {
            CheckCuisineCatalogue();
            CheckCuisineUnchanged();
            CheckCuisineSellable();
            CheckCuisineSlots();
            CheckCuisineOrders();
            CheckCuisineCooking();
            CheckCuisineLabels();
            CheckCuisineSaves();
            CheckCuisineLease();
            CheckCuisineDays();
            CheckCuisineBalance38();
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>At the restaurant, day 2, open, plenty of cash, no label yet.</summary>
        private static Simulation IResto(uint seed, string place = "office")
        {
            Simulation s = CMove(seed, place);
            s.State.MenuMix.Label = ""; s.State.MenuMix.Name = ""; s.State.MenuMix.Days.Clear();
            s.State.Wallet.Cash = 20000;
            return s;
        }

        private static void IMachines(Simulation s, params string[] roles)
        {
            foreach (string r in roles)
                if (s.BuyMachineCopy(r) == 0) throw new Exception("machine refused: " + r + " " + s.CopyBlockReason(r));
        }

        private static void ISupplies(Simulation s, int n = 400)
        {
            foreach (IngredientDef i in Catalog.Ingredients) { s.State.Stock.Get(i.Id).Qty = 0; s.State.Stock.Receive(i.Id, n, 4.0, n * 0.5); }
            s.State.Stock.Receive(Catalog.Cheese, n, 4.0, n * 0.5);
        }

        private static void INoClassicFood(Simulation s)
        {
            s.State.Stock.Get(Catalog.HotDog).Qty = 0;
            s.State.Stock.Get(Catalog.Fries).Qty = 0;
            s.State.Stock.Get(Catalog.Burger).Qty = 0;
            s.State.Warmer.ClearFood();
        }

        private static Guest IOrder(Simulation s)
        {
            Guest g = new Guest();
            Employee e = s.State.Staff.People[0];
            return s.Service.RollOrder(g, e, e) ? g : null;
        }

        private static void IMidnightMix(Simulation s, int american, int cafe, int italian, int mexican)
        {
            s.Stats.CuisineSold.Clear();
            int[] n = { american, cafe, italian, mexican };
            for (int i = 0; i < n.Length; i++) if (n[i] > 0) s.Stats.CuisineSold[Catalog.Cuisines[i]] = n[i];
            typeof(Simulation).GetMethod("CuisineMidnight", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(s, null);
        }

        private static string ILabel(Simulation s, int american, int cafe, int italian, int mexican)
        {
            s.State.MenuMix.Days.Clear();
            IMidnightMix(s, american, cafe, italian, mexican);
            return s.KnownAsName;
        }

        // ------------------------------------------------------------------ catalogue

        private static void CheckCuisineCatalogue()
        {
            string bad = "";
            int added = 0;
            foreach (MenuItemDef d in Catalog.Items)
            {
                if (!d.RestaurantOnly) continue;
                added++;
                if (Array.IndexOf(Catalog.DishCuisines, d.Cuisine) < 0 && !(d.Cuisine == Catalog.American && (d.Id == Catalog.WagyuBurger || d.Id == Catalog.CraftSoda || Array.IndexOf(Pack10, d.Id) >= 0 || d.Id == Catalog.NanaStew))) bad += d.Id + " cuisine ";
                if (d.Machine != null && Catalog.MachineFor(d.Machine) == null) bad += d.Id + " machine ";
                foreach (string u in d.Uses ?? new[] { KegOf(d.Id) })   // step 4.8: the drafts come out of the sealed kegs
                {
                    if (!Catalog.HasGroup(u)) bad += u + " group ";
                    if (u != Catalog.Broth && !Array.Exists(Catalog.Products, p => p.ItemId == u)) bad += u + " product ";   // step 4.7: broth is made in the stock pot, never ordered
                }
            }
            foreach (ProductDef p in Catalog.Products) if (Catalog.Supplier(p.SupplierId) == null) bad += p.Id + " supplier ";
            foreach (UpgradeDef u in Catalog.Upgrades) if (u.NeedsSupplier != null && Catalog.Supplier(u.NeedsSupplier) == null) bad += u.Id + " supplier ";
            Check("3.7 and menu packs 1-14 and steps 4.7, 4.8, 5.2, 5.3 and 8.5 and 9.3 and 11.3 dishes (183): cuisine, known machine or none, every ingredient has a group and a product, every supplier exists", added == 183 && bad == "" && Catalog.Ingredients.Length == 117, added + " " + bad);
        }

        /// <summary>Step 4.8: what is ordered for a drink: the sealed keg for draft beer and house brew, else the item itself.</summary>
        private static string KegOf(string id) { return id == Catalog.DraftBeer ? Catalog.BeerKeg : id == Catalog.HouseBrew ? Catalog.HouseKeg : id; }

        // ------------------------------------------------------------------ plays as before

        /// <summary>Eight days at the stand (before Chapter 3), with the fryer, burger and lemonade from day 3: served/cash per day.</summary>
        private static string IStandRun(uint seed)
        {
            Simulation s = Simulation.NewGame(seed);
            s.State.Tutorial.On = false;
            string line = "";
            for (int d = 0; d < 8; d++)
            {
                if (d == 2) { s.State.Wallet.Cash = 3000; s.BuyUpgrade("fryer"); s.BuyUpgrade("burger"); s.BuyUpgrade("lemonade"); }
                line += IDay(s, false);
            }
            return line.Trim();
        }

        /// <summary>Four days at a restaurant with none of the new machines. The "known as" label is wiped each morning (it did not exist before).</summary>
        private static string IRestoRun(uint seed)
        {
            Simulation s = Simulation.NewGame(seed);
            s.State.Tutorial.On = false;
            s.State.ChaptersCompleted = 3;
            s.State.Market.Frozen = true;   // step 5B.2: the recorded numbers were made at fixed supplier prices
            s.State.Needs.Frozen = true;   // step 5B.3: the recorded numbers were made without guest needs
            s.State.Wallet.Cash = 8000;
            s.BuyUpgrade("fryer"); s.BuyUpgrade("burger"); s.BuyUpgrade("lemonade"); s.BuyUpgrade("cocoa_pot");
            IRun(s);
            if (!s.RentRestaurant(seed == 22 ? "park" : "office", false, null)) throw new Exception("rent refused");
            CornerRegularsOnly(s);   // step 4.5b: without the street regulars, so the recorded numbers still prove nothing else moved
            s.StartNextDay();
            string line = "";
            for (int d = 0; d < 4; d++)
            {
                s.State.MenuMix.Label = ""; s.State.MenuMix.Name = "";
                s.State.Wallet.Cash = Math.Max(s.Cash, 3000);
                line += IDay(s, true);
            }
            return line.Trim();
        }

        private static void IRun(Simulation s)
        {
            int n = 0;
            while (s.Phase == DayPhase.Open && n < 200000) { if (s.PendingMoment != null) s.ChooseMoment(0); s.Tick(0.1); n++; }
        }

        private static string IDay(Simulation s, bool resto)
        {
            IRun(s);
            string line = s.LastReport.Served + "/" + F(s.Cash) + " ";
            s.State.Wallet.Cash = Math.Max(s.Cash, 3000);
            foreach (string p in new[] { "bulk_hotdog", "bulk_soda", "bulk_fries", "butcher_burger", "farm_lemons", "dairy_cocoa", "roaster_beans" }) s.SetPacks(p, p.StartsWith("bulk") ? 5 : 2);
            s.StartNextDay();
            return line;
        }

        private static void CheckCuisineUnchanged()
        {
            // recorded by running the same game on the step 3.6 code
            uint[] seeds = { 11, 22, 33 };
            string[] stand =
            {
                "19/200.00 19/2880.00 17/2423.00 22/3038.00 28/3088.00 32/3174.00 33/3187.00 30/3217.00",
                "17/185.00 25/2914.00 24/2474.00 33/3057.00 31/3121.00 38/3209.00 27/3237.00 32/3286.00",
                "15/193.00 15/2849.00 31/2502.00 33/3071.00 21/3089.00 31/3136.00 21/3144.00 27/3147.00"
            };
            // step 4.4: the last day(s) were re-recorded: Marco no longer follows you to a restaurant (and a street critic may visit from the 3rd night)
            string[] resto =
            {
                // step 4.5: re-recorded: a restaurant game is at Chapter 4, so the new events and manager moments now happen in it (with them locked the old numbers come out unchanged)
                // step 4.9: last day re-recorded: the street rival (open from day 4) got new numbers; with the old ones the old values come out
                "9/5405.00 39/5387.00 40/5473.00 38/5551.00",
                "9/5456.50 34/5402.00 38/5507.00 38/5608.00",
                "8/5393.00 39/5368.50 39/5468.00 39/5548.00"
            };
            for (int i = 0; i < seeds.Length; i++)
            {
                string a = IStandRun(seeds[i]), b = IRestoRun(seeds[i]);
                Check("The stand before Chapter 3 plays as in step 3.6 (seed " + seeds[i] + ")", a == stand[i], a);
                Check("A restaurant with none of the new machines plays as in step 3.6, label aside (seed " + seeds[i] + ")", b == resto[i], b);
            }
        }

        // ------------------------------------------------------------------ sellable, slots

        private static void CheckCuisineSellable()
        {
            Simulation stand = CSim(9800);
            Check("At the stand: no new dish is sellable, deli and Mercado are locked, the oven and the recipes are refused",
                !stand.Sellable("margherita") && !stand.Sellable("horchata") && stand.SupplierLockedReason("deli") == "Unlocks with a rented restaurant"
                && stand.CopyBlockReason("oven") == "Only at a restaurant." && stand.BuyBlockReason("tiramisu_recipe") == "Only at a restaurant."
                && !stand.CanOrderProduct(Catalog.Product("dairy_mozzarella")) && !stand.CanOrderProduct(Catalog.Product("butcher_taco_beef")), stand.CopyBlockReason("oven"));

            Simulation s = IResto(9801);
            double cash = s.Cash;
            Check("Restaurant without the oven: margherita is not sellable", !s.Sellable("margherita") && s.CopyBlockReason("oven") == null, s.CopyBlockReason("oven"));
            IMachines(s, "oven");
            Check("Buying the pizza oven ($1,500) puts Margherita, Pepperoni and Garlic bread on; Calzone needs its recipe",
                Near(cash - s.Cash, 1500, 1e-9) && s.Sellable("margherita") && s.Sellable("pepperoni_pizza") && s.Sellable("garlic_bread") && !s.Sellable("calzone") && !s.Sellable("spaghetti"), F(cash - s.Cash));
            bool bought = s.BuyUpgrade("calzone_recipe");
            Check("The calzone recipe adds calzone", bought && s.Sellable("calzone"), s.BuyBlockReason("calzone_recipe"));
            Check("Only one oven", s.BuyMachineCopy("oven") == 0 && s.CopyBlockReason("oven") == "You already have one.", s.CopyBlockReason("oven"));
            Check("Switched off: not sellable; drinks cannot be switched off (step 4.2: the hot dog now can, at a restaurant)",
                s.SetOnMenu("margherita", false) && !s.Sellable("margherita") && !s.SetOnMenu(Catalog.Soda, false) && s.SetOnMenu("margherita", true) && s.Sellable("margherita"), "");
            int uid = s.State.Furniture.MachineOf("oven").Uid;
            double before = s.Cash;
            Check("Selling the oven gives half back and takes the pizzas off", s.Sell(uid) && Near(s.Cash - before, 750, 1e-9) && !s.Sellable("margherita") && !s.Sellable("calzone"), F(s.Cash - before));
            Check("Churros need the Fryer", s.BuyBlockReason("churros_recipe") == "Needs the Fryer first.", s.BuyBlockReason("churros_recipe"));
            Check("A new ingredient is marked New until bought", s.NeverBought("dough") && s.CanOrderProduct(Catalog.Product("deli_dough")), "");
        }

        private static void CheckCuisineSlots()
        {
            Simulation s = IResto(9802);
            foreach (string up in new[] { "fryer", "burger", "lemonade", "cocoa_pot", "espresso" }) s.BuyUpgrade(up);
            IMachines(s, "oven", "pasta", "plancha");
            int before = s.MenuCount;
            var notices = new List<string>();
            s.Events.Notice += t => notices.Add(t);
            IMachines(s, "steamer");
            foreach (string up in new[] { "calzone_recipe", "tiramisu_recipe", "quesadilla_recipe", "churros_recipe", "horchata_recipe" }) s.BuyUpgrade(up);
            Check("The restaurant menu holds 16: extra new dishes start off, with a notice",
                s.MenuSlots == 16 && s.MenuCount == 16 && s.State.MenuMix.Off.Count > 0 && notices.Exists(t => t.StartsWith("Menu is full:")), before + " -> " + s.MenuCount + ", off " + s.State.MenuMix.Off.Count);
            string off = s.State.MenuMix.Off[0];
            Check("Switching on is refused when the menu is full", s.OnMenuBlockReason(off, true) == "Menu is full (16 / 16). Take something off first." && !s.SetOnMenu(off, true), s.OnMenuBlockReason(off, true));
            s.SetOnMenu("margherita", false);
            Check("...and allowed again after taking something off", s.SetOnMenu(off, true) && s.MenuCount == 16, s.MenuCount.ToString());
        }

        // ------------------------------------------------------------------ orders

        private static void CheckCuisineOrders()
        {
            Simulation s = IResto(9803);
            IMachines(s, "oven");
            s.BuyUpgrade("tiramisu_recipe");
            ISupplies(s);
            INoClassicFood(s);
            s.State.Deals.StampOn = false;
            Check("With only Italian mains left there is still food", s.FoodLeft() && s.NewMainLeft(), "");
            bool allItalian = true, sides = false, desserts = false, bills = true, takes = true, horchata = false;
            string detail = "";
            for (int i = 0; i < 60; i++)
            {
                int total = 0;
                foreach (IngredientDef d in Catalog.Ingredients) total += s.State.Stock.Qty(d.Id);
                Guest g = IOrder(s);
                if (g == null || g.Order.Dish == null || Catalog.Item(g.Order.Dish).Cuisine != Catalog.Italian) { allItalian = false; break; }
                Order o = g.Order;
                sides |= o.Side == "garlic_bread"; desserts |= o.Dessert == "tiramisu"; horchata |= o.Drink == "horchata";
                int used = Catalog.Item(o.Dish).Uses.Length * o.DishCount + (o.Side != null ? 1 : 0) + (o.Dessert != null ? 1 : 0);
                int left = 0;
                foreach (IngredientDef d in Catalog.Ingredients) left += s.State.Stock.Qty(d.Id);
                if (total - left != used) takes = false;
                double want = s.State.Prices.Get(o.Dish) * o.DishCount + (o.Side != null ? s.State.Prices.Get(o.Side) : 0) + (o.Dessert != null ? s.State.Prices.Get(o.Dessert) : 0)
                    + (o.Drink != null ? s.State.Prices.Get(o.Drink) : 0);
                double bill = s.Service.Charge(g);
                if (!Near(bill, want, 1e-9)) { bills = false; detail = o.Text + " " + F(bill) + " / " + F(want); }
            }
            Check("Only Italian mains: Italian orders, with garlic bread and tiramisu now and then", allItalian && sides && desserts, "");
            Check("Every ingredient is taken, and the bill is price x count + side + dessert + drink", takes && bills, detail);
            Check("No horchata without the recipe", !horchata, "");

            IMachines(s, "plancha");
            s.BuyUpgrade("horchata_recipe");
            s.State.Stock.Receive(Catalog.Horchata, 300, 4.0, 100);
            foreach (string id in new[] { "margherita", "pepperoni_pizza" }) s.SetOnMenu(id, false);
            bool two = false, three = false, onlyTacos = true, drank = false; string text = "";
            for (int i = 0; i < 80; i++)
            {
                Guest g = IOrder(s);
                if (g == null || g.Order.Dish != "tacos") { onlyTacos = false; break; }
                two |= g.Order.DishCount == 2; three |= g.Order.DishCount == 3; drank |= g.Order.Drink == "horchata";
                if (g.Order.DishCount == 3 && g.Order.Side == "nachos" && g.Order.Drink == "horchata") text = g.Order.Text;
                if (g.Order.DishCount < 2 || g.Order.DishCount > 3) onlyTacos = false;
            }
            Check("Only tacos: 2 or 3 per order, horchata is drunk", onlyTacos && two && three && drank, text);
            Check("Order text reads \"3 tacos + nachos + horchata\"", text == "3 tacos + nachos + horchata", text);

            s.State.Stock.Get(Catalog.Tortillas).Qty = 0;
            Check("Tortillas gone and no classic food: no main left, so the line sends everyone off \"Sold out!\"", !s.NewMainLeft() && !s.FoodLeft(), "");
            s.State.Stock.Receive(Catalog.HotDog, 50, 3, 50);
            Guest back = IOrder(s);
            Check("...with hot dogs back the guest takes the American order", back != null && back.Order.Dish == null && back.Order.Dog, "");

            Simulation r = IResto(9804);
            IMachines(r, "oven");
            ISupplies(r);
            r.State.Stock.Receive(Catalog.HotDog, 100, 3, 100);
            Guest reg = new Guest { Regular = r.State.Regulars.All[0] };
            bool regularAmerican = true;
            for (int i = 0; i < 20; i++) { Employee e = r.State.Staff.People[0]; if (!r.Service.RollOrder(reg, e, e) || reg.Order.Dish != null) regularAmerican = false; }
            Check("Regulars always take their American usual", regularAmerican, "");
            r.BuyUpgrade("horchata_recipe");
            r.State.Stock.Receive(Catalog.Horchata, 100, 4, 40);
            bool anyOrder = false;
            for (int i = 0; i < 200 && !anyOrder; i++) { Guest g = IOrder(r); anyOrder = g != null && g.Order.Drink == "horchata"; }
            Check("Horchata is also picked by guests who did not order Mexican", anyOrder, "");
            Check("Office block: no Italian fans, park side: Italian, caf\u00e9, Indian and (step 5.3) Chef", !r.IsFanCuisine("italian") && Catalog.Place("park").Fans.Length == 4 && Array.IndexOf(Catalog.Place("park").Fans, "italian") >= 0 && Array.IndexOf(Catalog.Place("park").Fans, "cafe") >= 0 && Array.IndexOf(Catalog.Place("park").Fans, "indian") >= 0, "");
        }

        // ------------------------------------------------------------------ cooking

        private static void CheckCuisineCooking()
        {
            Crew c = KAlone();
            double grill = ServiceLine.GrillSeconds(c.Lead.Cook) * c.Lead.CookMult;
            WalkExtras w = new WalkExtras();
            w.Big["oven"] = 0.6; w.Big["plancha"] = 0.3;
            double pizza = ServiceLine.PhaseSeconds(ServicePhase.Cook, new Order { Dish = "margherita", Side = "garlic_bread" }, c, w);
            Check("Cook time: factor x grill time + the walk to the oven", Near(pizza, 1.8 * grill + 0.6 + 0.8 * grill + 0.6, 1e-9), F(pizza));
            double tacos = ServiceLine.PhaseSeconds(ServicePhase.Cook, new Order { Dish = "tacos", DishCount = 3, Dessert = "tiramisu" }, c, w);
            Check("Tacos are 0.5 per taco, tiramisu is 0.35 s of plating", Near(tacos, 1.5 * grill + 0.3 + 0.35, 1e-9), F(tacos));
            w.CookPenalty = 1.16;
            double slow = ServiceLine.PhaseSeconds(ServicePhase.Cook, new Order { Dish = "margherita" }, c, w);
            Check("Food court: the cook step takes longer", Near(slow, (1.8 * grill + 0.6) * 1.16, 1e-9), F(slow));

            Simulation s = IResto(9805);
            IMachines(s, "oven", "pasta", "plancha", "steamer");
            Check("Kitchen words for the new machines", KitchenMap.RoleWord("oven") == "pizza oven" && KitchenMap.RoleWord("pasta") == "pasta cooker" && KitchenMap.RoleWord("plancha") == "plancha" && KitchenMap.RoleWord("steamer") == "steamer", "");
            if (!s.Move(s.State.Furniture.MachineOf("oven").Uid, -3.75, -5.5)) throw new Exception("oven could not be moved");
            int walked = s.Stats.TilesWalked;
            s.KitchenCookTrips(new Order { Dish = "margherita", Side = "garlic_bread" });
            Check("One trip per machine used", s.Stats.TilesWalked - walked == 2 * s.KitchenTiles("oven") && s.KitchenTiles("oven") > 0, (s.Stats.TilesWalked - walked) + " / " + s.KitchenTiles("oven"));
        }

        // ------------------------------------------------------------------ known as

        private static void CheckCuisineLabels()
        {
            Simulation s = IResto(9806);
            Check("Specialist at 75%", ILabel(s, 10, 0, 0, 30) == "Mexican Specialist", s.KnownAsName);
            Check("Good pair: Diner, Tex-Mex Grill, Italian Caf\u00e9", ILabel(s, 25, 15, 0, 0) == "Diner" && ILabel(s, 25, 0, 0, 20) == "Tex-Mex Grill" && ILabel(s, 0, 20, 25, 0) == "Italian Caf\u00e9", s.KnownAsName);
            Check("Food court with four cuisines", ILabel(s, 10, 10, 10, 10) == "Food Court" && Near(s.FoodCourtPenalty, 1.16, 1e-9) && Near(s.LabelRatingBonus, -0.2, 1e-9), s.KnownAsName + " " + F(s.FoodCourtPenalty));
            Check("Mixed, and the poor pair Italian + Mexican",
                ILabel(s, 20, 0, 18, 0) == "Neighbourhood Eatery" && s.KnownAsLabel == "mixed" && Near(s.LabelRatingBonus, 0, 1e-9)
                && ILabel(s, 0, 0, 20, 20) == "Neighbourhood Eatery" && s.KnownAsLabel == "mixed_poor" && Near(s.LabelRatingBonus, -0.1, 1e-9), s.KnownAsLabel);
            Check("Under 30 sales: no label", ILabel(s, 29, 0, 0, 0) == "" && s.KnownAsHint().StartsWith("Too new"), s.KnownAsHint());
            ILabel(s, 25, 0, 0, 14);
            double plain = 0, special = 0;
            s.State.MenuMix.Label = ""; plain = s.StopChance(); double walkers = s.WalkerFactor();
            s.State.MenuMix.Label = "specialist_american"; special = s.StopChance();
            Check("Specialist: more stop (x1.15, x1.05 more for a fan cuisine) and walkers x1.05", Near(special / plain, 1.15 * 1.05, 1e-9) && Near(s.WalkerFactor() / walkers, 1.05, 1e-9), F(special / plain));
            s.State.ChaptersCompleted = 2;
            Check("Nothing before Chapter 3", ILabel(s, 100, 0, 0, 0) == "", s.KnownAsName);
            s.State.ChaptersCompleted = 3;
            s.State.MenuMix.Days.Clear();
            IMidnightMix(s, 0, 0, 0, 100);
            for (int d = 0; d < 6; d++) IMidnightMix(s, 6, 0, 0, 0);
            bool seven = s.CountedSales == 136;
            IMidnightMix(s, 6, 0, 0, 0);
            Check("The 7-day ring drops day 8", seven && s.State.MenuMix.Days.Count == 7 && s.CountedSales == 42 && s.KnownAsName == "American Specialist", s.CountedSales + " " + s.KnownAsName);

            Simulation n = IResto(9807);
            n.State.Stock.Receive(Catalog.HotDog, 300, 3, 300);
            n.State.Stock.Receive(Catalog.Soda, 300, 3, 100);
            n.State.MenuMix.Days.Add(new Dictionary<string, int> { { "american", 40 } });
            RunDay(n, null);
            Check("A new label goes in the paper and the report", n.LastReport.KnownAsLine.StartsWith("Known as: American Specialist (American 100%")
                && n.LastReport.News.Exists(x => x.Text == "Around town they now call you an American Specialist."), n.LastReport.KnownAsLine);
        }

        // ------------------------------------------------------------------ saves and the lease

        private static void CheckCuisineSaves()
        {
            Simulation s = IResto(9808);
            IMachines(s, "oven");
            s.SetOnMenu("margherita", false);
            s.State.MenuMix.Days.Add(new Dictionary<string, int> { { "italian", 40 } });
            IMidnightMix(s, 0, 0, 5, 0);
            s.State.Stock.Receive(Catalog.Dough, 7, 4, 7);
            SaveState a = new SaveState();
            s.State.Save(a);
            string json = JsonConvert.SerializeObject(a);
            Simulation b = Simulation.FromSave(JsonConvert.DeserializeObject<SaveState>(json));
            Check("Save round trip: switched off dishes, the mix, the label, the oven and the dough",
                b.SwitchedOff("margherita") && b.KnownAsName == "Italian Specialist" && b.CountedSales == 45 && b.State.MenuMix.Days.Count == 2 && b.KitchenHas("oven") && b.State.Stock.Qty(Catalog.Dough) == 7, json.Length.ToString());
            a.MenuOff = new List<string> { "margherita", "nonsense", Catalog.Soda };   // step 4.2: the hot dog can be switched off now, so the fixed id is the soda
            Simulation c = Simulation.FromSave(a);
            Check("Unknown and fixed ids in menuOff are dropped", c.State.MenuMix.Off.Count == 1 && c.SwitchedOff("margherita"), c.State.MenuMix.Off.Count.ToString());
            a.MenuOff = null; a.MenuMix = null;
            Simulation old = Simulation.FromSave(a);
            Check("An old save without them loads: nothing off, no label", old.State.MenuMix.Off.Count == 0 && old.KnownAsName == "" && old.State.MenuMix.Days.Count == 0, "");
        }

        private static void CheckCuisineLease()
        {
            Simulation s = IResto(9809);
            IMachines(s, "oven", "steamer");
            RunDay(s, null);
            s.State.City.NightsRented = 7;
            s.SetPacks("deli_dough", 1);
            double deposit = s.State.City.Deposit, cash = s.Cash;
            bool ended = s.EndLease();
            Check("Lease end sells the new machines at half (with the deposit back) and takes the groceries out of the order",
                ended && Near(s.Cash - cash, deposit + 900, 1e-9) && s.PacksOrdered("deli_dough") == 0, F(s.Cash - cash - deposit));
            s.StartNextDay();
            Check("...and their dishes stop", !s.Sellable("margherita") && !s.Sellable("burrito") && !s.NewMainLeft(), "");
        }

        private static void CheckCuisineDays()
        {
            Simulation s = IResto(9810, "park");
            foreach (string up in new[] { "fryer", "burger" }) s.BuyUpgrade(up);
            IMachines(s, "oven", "pasta", "plancha", "steamer");
            foreach (string up in new[] { "calzone_recipe", "tiramisu_recipe", "quesadilla_recipe", "churros_recipe", "horchata_recipe" }) s.BuyUpgrade(up);
            int served = 0, italian = 0, mexican = 0;
            for (int d = 0; d < 4; d++)
            {
                ISupplies(s, 600);
                s.State.Stock.Receive(Catalog.Horchata, 100, 4, 40);
                Restock(s);
                RunDay(s, null);
                served += s.LastReport.Served;
                int n;
                if (s.Stats.CuisineSold.TryGetValue("italian", out n)) italian += n;
                if (s.Stats.CuisineSold.TryGetValue("mexican", out n)) mexican += n;
                CNextDay(s);
            }
            Check("Four full days with every machine: guests are served, Italian and Mexican sell, a label appears",
                served > 40 && italian > 0 && mexican > 0 && s.KnownAsName != "" && s.Cash > 0, served + " served, " + italian + " Italian, " + mexican + " Mexican, " + s.KnownAsName);
        }

        /// <summary>Step 3.8 balance pass: food cost of every Italian and Mexican dish (cheapest pack per ingredient, at the usual price) stays between 10% and 40%, and tortillas keep out of the cooler.</summary>
        private static void CheckCuisineBalance38()
        {
            Check("3.8: tortillas are pantry food (they do not use the cooler)", !Simulation.UsesCooler(Catalog.Tortillas), Catalog.GroupOf(Catalog.Tortillas).Id);
            Check("3.8: spaghetti is $10, not above the Margherita", Catalog.Item(Catalog.Spaghetti).DefaultPrice == 10.0 && Catalog.Item(Catalog.Spaghetti).DefaultPrice <= Catalog.Item(Catalog.Margherita).DefaultPrice, Catalog.Item(Catalog.Spaghetti).DefaultPrice.ToString());
            foreach (MenuItemDef m in Catalog.Items)
            {
                if (Array.IndexOf(Catalog.DishCuisines, m.Cuisine) < 0) continue;   // menu pack 2: Filipino too
                double cost = 0;
                foreach (string ing in m.Uses ?? new[] { KegOf(m.Id) })
                {
                    double best = double.MaxValue;
                    foreach (ProductDef p in Catalog.Products) if (p.ItemId == (ing == Catalog.Broth ? Catalog.PorkBones : ing)) best = Math.Min(best, p.PackPrice / p.Portions);   // step 4.7: a bowl of broth costs a bone
                    cost += best;
                }
                double share = cost / m.DefaultPrice;
                double low = Array.IndexOf(Catalog.ChefSpecials, m.Id) >= 0 ? 0.05 : 0.10;   // step 5.3: every special is $26, some are cheap to make
                // menu pack 8: the tolerance is for mint tea, exactly 10% and a hair under in floating point
                Check("3.8: " + m.Name + " food cost is 10-40% of its price", share >= low - 1e-9 && share <= 0.40, (share * 100).ToString("0") + "%");
            }
        }
    }
}
