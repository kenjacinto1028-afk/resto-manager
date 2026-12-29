using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for step 5.3 (Chef's kitchen, Bistro and Fine dining). See docs/specs/5.3-chefs-kitchen.md sections 6 and 8.</summary>
    internal static partial class Program
    {
        private static void CheckChef()
        {
            CheckChefCatalogue();
            CheckChefGates();
            CheckChefOrders();
            CheckChefWine();
            CheckChefSpecial();
            CheckChefLabelRules();
            CheckChefHysteresis();
            CheckChefEffects();
            CheckChefSaves();
            CheckChefUnused();
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>A restaurant with Chapter 5 done, the range, fryer, licence, wine fridge, every Chef recipe and full shelves. 13:00.</summary>
        private static Simulation ChResto(uint seed, bool recipes = true)
        {
            Simulation s = IResto(seed);
            s.State.ChaptersCompleted = 5;
            s.BuyUpgrade("fryer"); s.BuyUpgrade(Catalog.UpLicence);
            IMachines(s, FurnitureDef.MachineRange, FurnitureDef.MachineWineFridge);
            if (recipes) foreach (string r in new[] { Catalog.UpSteak, Catalog.UpSpecial, Catalog.UpBrulee }) if (!s.BuyUpgrade(r)) throw new Exception("recipe refused: " + r + " " + s.BuyBlockReason(r));
            ChStock(s);
            s.State.Clock.Minute = 13 * 60;
            return s;
        }

        private static void ChStock(Simulation s)
        {
            ISupplies(s, 100000);
            foreach (string id in new[] { Catalog.HotDog, Catalog.Fries, Catalog.Soda, Catalog.HouseWine })
            {
                s.State.Stock.Get(id).Qty = 0;
                s.State.Stock.Receive(id, 100000, 5, 100);
            }
        }

        private static int _chGuest;

        /// <summary>One order. <paramref name="party"/> 0 = at the counter; else a seated party of that size.</summary>
        private static Guest ChOrder(Simulation s, int party = 1, Regular reg = null, bool delivery = false)
        {
            Guest g = new Guest { Id = ++_chGuest, Regular = reg, Delivery = delivery };
            if (party > 0)
            {
                TableGroup grp = new TableGroup();
                grp.Members.Add(g);
                for (int i = 1; i < party; i++) grp.Members.Add(new Guest());
                g.Group = grp;
            }
            Employee e = s.State.Staff.People[0];
            return s.Service.RollOrder(g, e, e) ? g : null;
        }

        private static bool ChIsChef(string id) { return id != null && Catalog.Item(id).Cuisine == Catalog.Chef; }
        private static bool ChHasChef(Guest g) { return g != null && (ChIsChef(g.Order.Dish) || ChIsChef(g.Order.Side) || ChIsChef(g.Order.Dessert) || ChIsChef(g.Order.Drink)); }

        private static string ChOrderText(Guest g) { return g == null ? "-;" : (g.Order.Dog ? "d" : "") + (g.Order.Fries ? "f" : "") + g.Order.Dish + g.Order.Side + g.Order.Dessert + ":" + g.Order.Drink + ";"; }

        private static object ChCall(Simulation s, string method, params object[] args)
        {
            return typeof(Simulation).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(s, args);
        }

        /// <summary>One midnight of the labels: what was sold (chef, café, Italian, American), its quality and whether a waiter was on.</summary>
        private static string ChNight(Simulation s, int chef, int cafe = 0, int italian = 0, int american = 0, double quality = 4.8, bool waiter = true)
        {
            DayStats st = s.Stats;
            st.CuisineSold.Clear();
            string[] ids = { Catalog.Chef, Catalog.Cafe, Catalog.Italian, Catalog.American };
            int[] n = { chef, cafe, italian, american };
            for (int i = 0; i < ids.Length; i++) if (n[i] > 0) st.CuisineSold[ids[i]] = n[i];
            st.QualityCount = chef + cafe + italian + american;
            st.QualitySum = quality * st.QualityCount;
            st.WaiterOnShift = waiter;
            ChCall(s, "CuisineMidnight");
            return s.State.MenuMix.Label;
        }

        private static void ChWeek(Simulation s, int chef, int cafe = 0, int italian = 0, int american = 0, double quality = 4.8, int waiterDays = 7)
        {
            s.State.MenuMix.Days.Clear(); s.State.MenuMix.Chef.Days.Clear(); s.State.MenuMix.Label = ""; s.State.MenuMix.Name = ""; s.State.MenuMix.Chef.Missed = 0;
            for (int d = 0; d < 7; d++) ChNight(s, chef, cafe, italian, american, quality, d >= 7 - waiterDays);
        }

        private static Employee ChHeadCook(Simulation s, int cook = 5)
        {
            Employee e = CPerson(s, "head", 9.0, false);
            e.Title = Balance.Growth.TitleHead;
            e.Cook = cook;
            return e;
        }

        private static void ChPrices(Simulation s, double ratio)
        {
            foreach (MenuItemDef d in Catalog.Items) if (!d.IsDrink) s.State.Prices.Set(d.Id, Math.Ceiling(d.DefaultPrice * ratio * 4 - 1e-9) / 4);
        }

        private static List<PlacedItem> ChDecor(Simulation s, int sets)
        {
            List<PlacedItem> added = new List<PlacedItem>();
            for (int i = 0; i < sets; i++)
            {
                PlacedItem p = new PlacedItem { Uid = s.State.Furniture.NextUid++, Id = Catalog.FurnFineSet, X = 0, Z = -3 };
                s.State.Furniture.Items.Add(p);
                added.Add(p);
            }
            return added;
        }

        /// <summary>Everything Fine dining asks for, a week of it already done.</summary>
        private static Simulation ChFine(uint seed)
        {
            Simulation s = ChResto(seed);
            ChHeadCook(s);
            ChPrices(s, 1.15);
            ChDecor(s, 3);
            ChWeek(s, 40);
            return s;
        }

        private static string ChUnmet(Simulation s, string label) { return string.Join("|", s.LabelRules(label).Where(r => !r.Met).Select(r => r.Miss).ToArray()); }

        private static List<string> ChNotices(Simulation s)
        {
            List<string> l = new List<string>();
            s.Events.Notice += t => l.Add(t);
            return l;
        }

        // ------------------------------------------------------------------ catalogue

        private static void CheckChefCatalogue()
        {
            Func<string, double> price = id => Catalog.Item(id).DefaultPrice;
            Check("Chef dishes and prices: soup 8 (3-18), chicken 18 (7-40), steak 24 (9-52), wine 9 (3-20), specials 26 (10-56), brulee 8 (3-18)",
                price(Catalog.SoupDay) == 8 && Catalog.Item(Catalog.SoupDay).MinPrice == 3 && Catalog.Item(Catalog.SoupDay).MaxPrice == 18
                && price(Catalog.RoastChicken) == 18 && price(Catalog.SteakFrites) == 24 && price(Catalog.HouseWine) == 9 && price(Catalog.CremeBrulee) == 8
                && Catalog.ChefSpecials.Length == 5 && Catalog.ChefSpecials.All(x => price(x) == 26 && Catalog.Item(x).MinPrice == 10 && Catalog.Item(x).MaxPrice == 56), "");
            Check("Chef is followed only by Middle Eastern, Caf\u00e9 and Local (menu packs 8 and 9, step 9.3); its food is for tables only with a party of 1 (Korean BBQ 2); the fine set is $320, cozy 3, 2 seats",
                Catalog.Cuisines[Catalog.Cuisines.Length - 3] == Catalog.Chef && Catalog.DishCuisines[Catalog.DishCuisines.Length - 4] == Catalog.Chef
                && Catalog.Items.Where(d => d.Cuisine == Catalog.Chef && !d.IsDrink).All(d => d.TableOnly && d.MinGroup == 1 && d.RestaurantOnly && d.Machine == "range")
                && Catalog.Item(Catalog.KoreanBbq).MinGroup == 2
                && Catalog.FurnitureItem("fine_set").Price == 320 && Catalog.FurnitureItem("fine_set").Cozy == 3 && Catalog.FurnitureItem("fine_set").Seats == 2 && !Catalog.FurnitureItem("fine_set").SoldAt("stand"), "");
            Check("Machines: range $2,000 3x2, wine fridge $800 1x1",
                Catalog.CopyPrice("range") == 2000 && Catalog.MachineFor("range").W == 3 && Catalog.MachineFor("range").D == 2
                && Catalog.CopyPrice("winefridge") == 800 && Catalog.MachineFor("winefridge").W == 1 && Catalog.MachineFor("winefridge").D == 1, "");
            Func<string, int, double, int, bool> pack = (id, portions, cost, quality) => { ProductDef p = Catalog.Product(id); return p != null && p.Portions == portions && p.PackPrice == cost && p.Quality == quality && p.RestaurantOnly; };
            Check("Products: steak 10/$58 and 8/$56, whole chicken 10/$36, vegetables 30/$15, wine 30 glasses/$66",
                pack("butcher_steak", 10, 58, 4) && pack("import_steak", 8, 56, 5) && pack("butcher_whole_chicken", 10, 36, 4) && pack("farm_vegetables", 30, 15, 5) && pack("import_wine", 30, 66, 5), "");
            Func<string, double> cheap = ing => Catalog.Products.Where(p => p.ItemId == ing).Min(p => p.PerPortion);
            Func<string, double> cost2 = id => (Catalog.Item(id).Uses ?? new[] { id }).Sum(cheap) / price(id);
            string costs = string.Join(" ", new[] { Catalog.SoupDay, Catalog.RoastChicken, Catalog.SteakFrites, Catalog.HouseWine, Catalog.CremeBrulee }.Select(x => F(cost2(x))).ToArray());
            Check("Food cost: soup 14%, chicken 23%, steak 26-31%, wine 24%, creme brulee 11%",
                Near(cost2(Catalog.SoupDay), 0.14, 0.006) && Near(cost2(Catalog.RoastChicken), 0.23, 0.006) && Near(cost2(Catalog.HouseWine), 0.24, 0.006) && Near(cost2(Catalog.CremeBrulee), 0.11, 0.006)
                && Near(cost2(Catalog.SteakFrites), 0.26, 0.006) && Near((Catalog.Product("import_steak").PerPortion + cheap(Catalog.Vegetables)) / 24.0, 0.31, 0.006), costs);
            string specials = string.Join(" ", Catalog.ChefSpecials.Select(x => F(cost2(x))).ToArray());
            Check("Every special: all its ingredients have a product, food cost 5-35%", Catalog.ChefSpecials.All(x => cost2(x) > 0.05 && cost2(x) < 0.35), specials);
        }

        // ------------------------------------------------------------------ gates

        private static void CheckChefGates()
        {
            Simulation s = IResto(7300);
            s.State.ChaptersCompleted = 4;
            s.BuyUpgrade("fryer"); s.BuyUpgrade(Catalog.UpLicence);
            Check("4 chapters: no range, wine fridge, fine set or Chef recipes",
                s.CopyBlockReason("range") == "Opens after Chapter 5." && s.CopyBlockReason("winefridge") == "Opens after Chapter 5." && s.BuyMachineCopy("range") == 0
                && !s.BuyUpgrade(Catalog.UpSteak) && !s.BuyUpgrade(Catalog.UpSpecial) && !s.BuyUpgrade(Catalog.UpBrulee) && s.FurnitureLockedReason(Catalog.FurnitureItem("fine_set")) != null, s.CopyBlockReason("range"));
            s.State.ChaptersCompleted = 5;
            Check("5 chapters: they open, one range and one fridge each",
                s.BuyMachineCopy("range") != 0 && s.BuyMachineCopy("winefridge") != 0 && s.CopyBlockReason("range") == "You already have one." && s.FurnitureLockedReason(Catalog.FurnitureItem("fine_set")) == null, s.CopyBlockReason("range"));
            Check("The range brings soup and roast chicken; steak, the special and creme brulee need their recipes",
                s.OwnsItem(Catalog.SoupDay) && s.OwnsItem(Catalog.RoastChicken) && !s.OwnsItem(Catalog.SteakFrites) && !s.OwnsItem(Catalog.CremeBrulee) && Catalog.ChefSpecials.All(x => !s.OwnsItem(x)), "");
            s.BuyUpgrade(Catalog.UpSteak);
            bool withBoth = s.OwnsItem(Catalog.SteakFrites);
            s.State.Owned.Remove(Catalog.UpFryer);
            bool noFryer = s.OwnsItem(Catalog.SteakFrites);
            s.State.Owned.Add(Catalog.UpFryer);
            s.State.Furniture.Items.RemoveAll(i => i.Id == Catalog.FurnRange);
            Check("Steak frites needs the range and the fryer", withBoth && !noFryer && !s.OwnsItem(Catalog.SteakFrites), withBoth + " " + noFryer);

            Simulation w = IResto(7301);
            w.State.ChaptersCompleted = 5;
            IMachines(w, "winefridge");
            bool noLicence = w.OwnsItem(Catalog.HouseWine);
            w.BuyUpgrade(Catalog.UpLicence);
            bool both = w.OwnsItem(Catalog.HouseWine);
            w.State.Furniture.Items.RemoveAll(i => i.Id == Catalog.FurnWineFridge);
            Check("House wine needs the licence and the wine fridge", !noLicence && both && !w.OwnsItem(Catalog.HouseWine), noLicence + " " + both);

            Simulation stand = CSim(7302);
            stand.State.ChaptersCompleted = 5;
            Check("Nothing of it at the stand", stand.CopyBlockReason("range") == "Only at a restaurant." && stand.BuyBlockReason(Catalog.UpSpecial) == "Only at a restaurant." && !stand.OwnsItem(Catalog.SoupDay), "");

            Simulation idle = IResto(7303);
            idle.State.ChaptersCompleted = 5;
            MethodInfo grocery = typeof(Simulation).GetMethod("IdleGrocery", BindingFlags.NonPublic | BindingFlags.Instance);
            Func<string, bool> isIdle = p => (bool)grocery.Invoke(idle, new object[] { Catalog.Product(p) });
            bool before = isIdle("butcher_steak") && isIdle("farm_vegetables") && isIdle("butcher_whole_chicken") && isIdle("import_wine") && isIdle("import_steak");
            IMachines(idle, "range");
            Check("No free samples of the new goods until you own a dish that uses them", before && !isIdle("farm_vegetables") && !isIdle("butcher_whole_chicken") && isIdle("butcher_steak") && isIdle("import_wine"), "");
        }

        // ------------------------------------------------------------------ ordering

        private static void CheckChefOrders()
        {
            // counter guests: the same orders and dice with the Chef food on sale or switched off
            Simulation on = ChResto(7310), off = ChResto(7310);
            foreach (MenuItemDef d in Catalog.Items) if (d.Cuisine == Catalog.Chef) off.SetOnMenu(d.Id, false);
            string a = "", b = "";
            for (int i = 0; i < 600; i++) a += ChOrderText(ChOrder(on, 0));
            for (int i = 0; i < 600; i++) b += ChOrderText(ChOrder(off, 0));
            Check("At the counter nothing Chef is ordered (no wine either), and the dice are exactly those without it", a == b && on.State.Rng.State == off.State.Rng.State && !a.Contains("soup") && !a.Contains("special") && !a.Contains("house_wine"), on.State.Rng.State + " " + off.State.Rng.State);
            bool clean = true;
            for (int i = 0; i < 300; i++) clean &= !ChHasChef(ChOrder(on, 0, null, true));
            Check("...nor by delivery", clean, "");

            int chef = 0, soup = 0, brulee = 0, steak = 0, special = 0;
            for (int i = 0; i < 2000; i++)
            {
                Guest g = ChOrder(on, 1 + i % 4);
                if (g == null || !ChIsChef(g.Order.Dish)) continue;
                chef++;
                if (g.Order.Side == Catalog.SoupDay) soup++;
                if (g.Order.Dessert == Catalog.CremeBrulee) brulee++;
                if (g.Order.Dish == Catalog.SteakFrites) steak++;
                if (g.Order.Dish == on.SpecialPick) special++;
            }
            Check("Guests at a table order Chef food: mains, soup, creme brulee and only this week's special", chef > 200 && soup > 0 && brulee > 0 && steak > 0 && special > 0, chef + " chef, " + soup + " soup, " + special + " special");

            // only Chef food left
            INoClassicFood(on);
            int ate = 0;
            for (int i = 0; i < 200; i++) if (ChOrder(on, 1) != null) ate++;
            Regular reg = on.State.Regulars.All.Find(r => r.Def.Street == null);
            Check("Only Chef food left: every table guest still eats, a named regular leaves, the counter has nothing", ate == 200 && ChOrder(on, 1, reg) == null && !on.FoodLeft(), ate.ToString());

            // Korean BBQ still needs two
            Simulation k = IResto(7311);
            k.State.ChaptersCompleted = 5;
            k.State.Owned.Add(Catalog.UpVentilation); k.State.Owned.Add(Catalog.UpKoreanBbq);
            IMachines(k, FurnitureDef.MachineKoreanGrill);
            ChStock(k);
            int one = 0, two = 0, other = 0;
            for (int i = 0; i < 400; i++)
            {
                Guest g1 = ChOrder(k, 1), g2 = ChOrder(k, 2);
                if (g1 != null && g1.Order.Dish == Catalog.KoreanBbq) one++;
                if (g2 != null && g2.Order.Dish == Catalog.KoreanBbq) two++;
                if (g1 != null && g1.Order.Dish != null) other++;
            }
            Check("Korean BBQ still needs a group of two", one == 0 && two > 20 && other > 0, one + " / " + two);

            // a whole day: with and without a waiter
            string without = ChDay(7312, false), with = ChDay(7312, true);
            Check("A day without a waiter sells no Chef food; with a waiter it does", without == "0" && int.Parse(with) > 0, without + " / " + with);
        }

        private static string ChDay(uint seed, bool waiter)
        {
            Simulation s = ChResto(seed);
            if (waiter) WStaff(s, "w1", Stations.Waiter1, 9, 20);
            s.State.Clock.Minute = s.State.Clock.OpenMinute;
            int sold = 0;
            s.Events.Served += (g, bill) => { if (ChIsChef(g.Order.Dish)) sold++; };
            IRun(s);
            return sold.ToString();
        }

        // ------------------------------------------------------------------ wine

        private static void CheckChefWine()
        {
            Simulation s = ChResto(7320);
            IMachines(s, FurnitureDef.MachineBar, FurnitureDef.MachineTaps);
            s.State.Stock.Receive(Catalog.DraftBeer, 100000, 4, 100);
            INoClassicFood(s);
            Func<int[]> count = () =>
            {
                int drinks = 0, wine = 0, beer = 0;
                for (int i = 0; i < 4000; i++)
                {
                    Guest g = ChOrder(s, 1);
                    if (g == null || !ChIsChef(g.Order.Dish) || g.Order.Drink == null) continue;
                    drinks++;
                    if (g.Order.Drink == Catalog.HouseWine) wine++;
                    if (g.Order.Drink == Catalog.DraftBeer || g.Order.Drink == Catalog.Cider) beer++;
                }
                return new[] { drinks, wine, beer };
            };
            int[] c = count();
            double share = c[1] / (double)Math.Max(1, c[0]);
            Check("A Chef order with a drink takes wine half the time and never beer", c[0] > 500 && share > 0.46 && share < 0.54 && c[2] == 0, F(share) + " of " + c[0] + ", beer " + c[2]);
            s.State.Clock.Minute = 11 * 60;
            c = count();
            Check("No wine before 12:00", c[0] > 500 && c[1] == 0, c[1] + " of " + c[0]);
            s.State.Clock.Minute = 13 * 60;
            int counter = 0;
            for (int i = 0; i < 1000; i++) { Guest g = ChOrder(s, 0); if (g != null && g.Order.Drink == Catalog.HouseWine) counter++; }
            Check("Never for a counter guest", counter == 0, counter.ToString());
        }

        // ------------------------------------------------------------------ the weekly special

        private static void CheckChefSpecial()
        {
            Simulation s = ChResto(7330, false), t = ChResto(7330, false);
            uint rng = s.State.Rng.State;
            s.BuyUpgrade(Catalog.UpSpecial); t.BuyUpgrade(Catalog.UpSpecial);
            Check("Buying the recipe gives three different offers at once, the first one set; same seed and week, same offers; the main dice do not move",
                s.SpecialOffers.Count == 3 && s.SpecialOffers.Distinct().Count() == 3 && s.SpecialPick == s.SpecialOffers[0] && s.SpecialOffers.SequenceEqual(t.SpecialOffers) && s.State.Rng.State == rng
                && s.OwnsItem(s.SpecialPick) && Catalog.ChefSpecials.Count(x => s.OwnsItem(x)) == 1, string.Join(",", s.SpecialOffers.ToArray()));
            int day = s.State.Day;
            string second = s.SpecialOffers[1], first = s.SpecialOffers[0];
            Check("Bought mid-week: an amber chip, and you can pick until the end of the next day", s.SpecialNeedsPick && s.State.MenuMix.Chef.Until == day + 1, s.State.MenuMix.Chef.Until + " from day " + day);
            s.State.Prices.Set(first, 31);
            s.SetOnMenu(first, false);
            int menu = s.MenuCount;
            bool ok = s.SetSpecial(second);
            Check("Another pick keeps the price and the on/off switch; same number of items", ok && !s.SpecialNeedsPick && s.SpecialPick == second && s.State.Prices.Get(second) == 31 && s.SwitchedOff(second) && !s.SwitchedOff(first) && s.MenuCount == menu, s.MenuCount + " " + menu);
            s.State.Day = day + 1;
            bool next = s.CanChooseSpecial;
            s.State.Day = day + 2;
            Check("...and not after that", next && !s.CanChooseSpecial && !s.SetSpecial(first) && s.SpecialBlockReason(first) != null && !s.SetSpecial("special_nothing"), "");
            s.State.Day = day;

            List<string> notes = ChNotices(s);
            s.State.Day = 7;
            ChCall(s, "SpecialMidnight");
            ChefState c = s.State.MenuMix.Chef;
            Check("Sunday midnight brings next week's offers, the first set, open until the end of Monday, with a notice",
                c.Week == 1 && c.Until == 8 && s.SpecialPick == s.SpecialOffers[0] && s.SpecialNeedsPick && notes.Contains("Pick the chef's special for this week in Food, Prices."), c.Week + " " + c.Until);
            s.State.Day = 8;
            bool monday = s.CanChooseSpecial;
            s.State.Day = 9;
            Check("Monday: still open; Tuesday: closed", monday && !s.CanChooseSpecial, "");
            Order o = new Order { Dish = s.SpecialPick };
            Func<int, double> bonus = d => { s.State.Day = d; return s.NewSpecialBonus(o); };
            Check("New this week: +0.1 on Monday and Tuesday for the special only", bonus(8) == 0.1 && bonus(9) == 0.1 && bonus(10) == 0 && bonus(14) == 0 && bonus(15) == 0.1 && s.NewSpecialBonus(new Order { Dish = Catalog.RoastChicken }) == 0, "");

            // only dishes whose suppliers are open: the fishmonger opens with 4 chapters
            bool never = true, offered = false;
            Simulation u = ChResto(7331);
            for (uint i = 1; i < 80; i++)
            {
                u.State.Rng.State = i * 977u;
                u.State.ChaptersCompleted = 3;
                ChCall(u, "NewOffers", 1);
                never &= u.SpecialOffers.Count == 3 && !u.SpecialOffers.Contains(Catalog.SpecialFish);
                u.State.ChaptersCompleted = 5;
                ChCall(u, "NewOffers", 1);
                offered |= u.SpecialOffers.Contains(Catalog.SpecialFish);
            }
            Check("Only dishes with open suppliers are offered", never && offered, never + " " + offered);
        }

        // ------------------------------------------------------------------ labels

        private static void CheckChefLabelRules()
        {
            Simulation s = ChFine(7340);
            Check("All rules met for a week: Fine dining", s.State.MenuMix.Label == MenuMixState.FineDining && s.KnownAsName == "Fine dining" && ChUnmet(s, MenuMixState.FineDining) == "", ChUnmet(s, MenuMixState.FineDining));

            Action<string, Action<Simulation>, string> miss = (name, breakIt, word) =>
            {
                Simulation x = ChFine(7340);
                breakIt(x);
                string unmet = ChUnmet(x, MenuMixState.FineDining);
                Check("Fine dining, " + name + ": only that rule is missed", unmet.Contains(word) && !unmet.Contains("|"), unmet);
            };
            miss("under 30 sales", x => ChWeek(x, 4), "fewer than 30");
            miss("Italian is the biggest seller", x => ChWeek(x, 20, 0, 25), "biggest seller");
            miss("food at 4.5", x => ChWeek(x, 40, 0, 0, 0, 4.5), "averaged 4.5 stars");
            miss("a waiter on 4 of 7 days", x => ChWeek(x, 40, 0, 0, 0, 4.8, 4), "only 4 of 7");
            miss("the head cook has Cook 4", x => x.State.Staff.People.Find(e => e.Id == "head").Cook = 4, "head cook");
            miss("prices at fair", x => ChPrices(x, 1.0), "prices averaged");
            miss("too little decor", x => x.State.Furniture.Items.RemoveAll(i => i.Id == Catalog.FurnFineSet), "cozy");

            Simulation f = ChFine(7341);
            IMachines(f, "oven");
            ChPrices(f, 1.15);
            int ten = f.FoodsOnMenu;
            bool at10 = ten == 10 && ChUnmet(f, MenuMixState.FineDining) == "";
            f.BuyUpgrade(Catalog.Item(Catalog.Calzone).RequiresUpgrade);
            Check("10 foods are allowed, 11 are not (drinks do not count)", at10 && f.FoodsOnMenu == 11 && ChUnmet(f, MenuMixState.FineDining).Contains("11 foods"), ten + " then " + f.FoodsOnMenu + ": " + ChUnmet(f, MenuMixState.FineDining));

            Simulation b = ChResto(7342);
            ChDecor(b, 3);
            ChWeek(b, 20, 20, 0, 0, 4.0);
            Check("Bistro: Chef with Café, 4.0 food, a waiter, cozy", b.State.MenuMix.Label == MenuMixState.Bistro && b.KnownAsName == "Bistro", b.State.MenuMix.Label + " " + ChUnmet(b, MenuMixState.Bistro));
            ChWeek(b, 0, 15, 15, 15, 4.0);
            bool three = b.State.MenuMix.Label == MenuMixState.Bistro;
            ChWeek(b, 0, 0, 25, 25, 4.0);
            Check("...or three cuisines at 15% each, not two", three && b.State.MenuMix.Label != MenuMixState.Bistro, b.State.MenuMix.Label);
            ChWeek(b, 20, 20, 0, 0, 3.9);
            bool low = b.State.MenuMix.Label != MenuMixState.Bistro;
            ChWeek(b, 20, 20, 0, 0, 4.0, 4);
            bool noWaiter = b.State.MenuMix.Label != MenuMixState.Bistro;
            b.State.Furniture.Items.RemoveAll(i => i.Id == Catalog.FurnFineSet);
            ChWeek(b, 20, 20, 0, 0, 4.0);
            Check("Bistro is missed on quality, waiter days or coziness alone", low && noWaiter && b.State.MenuMix.Label != MenuMixState.Bistro, low + " " + noWaiter + " " + b.State.MenuMix.Label);
            Check("Café and Chef without the Bistro rule: the good pair Café Bistro", b.State.MenuMix.Label == MenuMixState.CafeBistro && b.KnownAsName == "Café Bistro" && b.State.MenuMix.KnownForSomething, b.KnownAsName);

            Simulation both = ChFine(7343);
            ChWeek(both, 40, 10);
            Check("Both rules met: Fine dining wins over Bistro", ChUnmet(both, MenuMixState.Bistro) == "" && both.State.MenuMix.Label == MenuMixState.FineDining, both.State.MenuMix.Label);
            Check("Both count as known for something", both.State.MenuMix.KnownForSomething, "");

            Simulation early = ChResto(7344);
            early.State.ChaptersCompleted = 4;
            ChDecor(early, 3);
            ChWeek(early, 20, 20);
            Check("Before Chapter 5 is done: no earned label and nothing kept", !MenuMixState.IsEarned(early.State.MenuMix.Label) && early.State.MenuMix.Chef.Days.Count == 0, early.State.MenuMix.Label);
        }

        private static void CheckChefHysteresis()
        {
            Simulation s = ChFine(7350);
            List<string> notes = ChNotices(s);
            ChPrices(s, 1.0);
            string one = ChNight(s, 40);
            ChPrices(s, 1.15);
            string back = ChNight(s, 40);
            ChPrices(s, 1.0);
            string again = ChNight(s, 40);
            Check("One night of missing a rule keeps the label; a good night resets the count", one == MenuMixState.FineDining && back == MenuMixState.FineDining && again == MenuMixState.FineDining && s.State.MenuMix.Chef.Missed == 1 && notes.Count == 0, one + " " + again + " " + s.State.MenuMix.Chef.Missed);
            string two = ChNight(s, 40);
            Check("The second night in a row loses it, with a notice naming the rule", !MenuMixState.IsEarned(two) && notes.Any(n => n.StartsWith("You are no longer known for Fine dining: food prices averaged only")), two + " / " + string.Join(" / ", notes.ToArray()));

            Simulation g = ChResto(7351);
            ChHeadCook(g); ChPrices(g, 1.15); ChDecor(g, 3);
            List<string> gain = ChNotices(g);
            for (int d = 0; d < 7; d++) ChNight(g, 40);
            Check("Earning it says so, once", gain.Count(n => n == "You are now known for Fine dining.") == 1, string.Join(" / ", gain.ToArray()));

            Simulation q = ChFine(7352);
            List<string> qn = ChNotices(q);
            ChNight(q, 40, 0, 0, 0, 3.0); ChNight(q, 40, 0, 0, 0, 3.0);
            Check("The quality notice names the stars", qn.Any(n => n.Contains("the food averaged 4.") && n.EndsWith("stars.")), string.Join(" / ", qn.ToArray()));

            Simulation d2 = ChFine(7353);
            ChWeek(d2, 40, 10);
            ChPrices(d2, 1.0);
            ChNight(d2, 40, 10);
            string down = ChNight(d2, 40, 10);
            Check("Fine dining lost while the Bistro rules are met becomes Bistro", down == MenuMixState.Bistro, down);
        }

        // ------------------------------------------------------------------ what the labels do

        private static double ChStop(Simulation s, string label)
        {
            s.State.MenuMix.Label = label;
            return s.StopChance();
        }

        private static void CheckChefEffects()
        {
            Simulation s = ChFine(7360);
            s.State.Prices.Set(Catalog.HotDog, Pricing.Fair(Catalog.HotDog));   // at fair, so price sense does not come into it
            double plain = ChStop(s, ""), fine = ChStop(s, MenuMixState.FineDining), bistro = ChStop(s, MenuMixState.Bistro);
            Check("Passersby: Fine dining x0.8, Bistro x1.1", Near(fine / plain, 0.8, 1e-9) && Near(bistro / plain, 1.1, 1e-9), F(fine / plain) + " " + F(bistro / plain));
            Check("Rating bonus +0.3 / +0.2", ChBonus(s, MenuMixState.FineDining) == 0.3 && ChBonus(s, MenuMixState.Bistro) == 0.2, "");
            ChDecor(s, 3);
            s.State.MenuMix.Label = "";
            double cozy = s.CozyRatingPlain;
            s.State.MenuMix.Label = MenuMixState.FineDining;
            Check("The cozy bonus can reach twice the usual maximum while Fine dining", Near(cozy, 0.4, 1e-9) && s.CozyRatingPlain > 0.4 + 1e-9 && s.CozyRatingPlain <= 0.8 + 1e-9, F(cozy) + " -> " + F(s.CozyRatingPlain));

            // price sense: rating
            int[] fineStars = ChStarSum(s, MenuMixState.FineDining, 1.5), fineFair = ChStarSum(s, MenuMixState.FineDining, 1.0), fineHigh = ChStarSum(s, MenuMixState.FineDining, 1.65);
            int[] plainStars = ChStarSum(s, "", 1.5), plainFair = ChStarSum(s, "", 1.0);
            Check("Fine dining: 1.5x fair costs no star, above 1.6x it does; without it 1.5x does",
                fineStars[0] == fineFair[0] && fineHigh[0] < fineFair[0] && plainStars[0] < plainFair[0], fineStars[0] + " " + fineFair[0] + " " + fineHigh[0] + " / " + plainStars[0] + " " + plainFair[0]);

            // price sense: choices
            MenuItemDef d = Catalog.Item(Catalog.RoastChicken);
            MethodInfo factor = typeof(Simulation).GetMethod("DishPriceFactor", BindingFlags.NonPublic | BindingFlags.Instance);
            Func<string, double, double> pick = (label, ratio) => { s.State.MenuMix.Label = label; s.State.Prices.Set(d.Id, d.DefaultPrice * ratio); return (double)factor.Invoke(s, new object[] { d }); };
            Check("Guests choosing: 1.5x counts as fair while Fine dining, above 1.6x as price / 1.6, below fair nothing changes",
                pick(MenuMixState.FineDining, 1.5) == 1.0 && pick("", 1.5) < 0.9 && Near(pick(MenuMixState.FineDining, 2.0), pick("", 1.25), 1e-9) && pick(MenuMixState.FineDining, 0.75) == pick("", 0.75), "");
            s.State.Prices.Set(Catalog.HotDog, Pricing.Fair(Catalog.HotDog));
            double atFair = ChStop(s, MenuMixState.FineDining);
            s.State.Prices.Set(Catalog.HotDog, Pricing.Fair(Catalog.HotDog) * 1.5);
            double atHigh = ChStop(s, MenuMixState.FineDining);
            Check("...passersby too", Near(atFair, atHigh, 1e-9), F(atFair) + " " + F(atHigh));

            // the price is felt once, not twice (2x fair is 1.25x, never fair again)
            Func<string, double, double> want = (label, ratio) => { s.State.MenuMix.Label = label; s.State.Prices.Set(Catalog.HotDog, Pricing.Fair(Catalog.HotDog) * ratio); return s.CuisineWeight(Catalog.American); };
            double fineTwice = want(MenuMixState.FineDining, 2.0), plainQuarter = want("", 1.25), atFairWeight = want("", 1.0);
            Check("...and the classic food: 2x fair weighs like 1.25x", Near(fineTwice, plainQuarter, 1e-9) && fineTwice < atFairWeight, F(fineTwice) + " " + F(plainQuarter) + " " + F(atFairWeight));

            // the critic
            Simulation c = ChFine(7361);
            CriticDef cd = Catalog.StreetCritic("office");
            c.State.Critics.Next[cd.Id] = c.State.Day + 15;
            ChCall(c, "SoonerCritic");
            bool sooner = c.State.Critics.Next[cd.Id] == c.State.Day + 7;
            c.Critic.Visit(cd);
            c.Critic.State = CriticState.Done;
            c.Critic.Rating = 5;
            ChCall(c, "CriticsMidnight");
            Check("Fine dining: the street's critic comes once a week", sooner && c.State.Critics.Next[cd.Id] == c.State.Day + 7, (c.State.Critics.Next[cd.Id] - c.State.Day) + " days");
        }

        private static double ChBonus(Simulation s, string label)
        {
            s.State.MenuMix.Label = label;
            return (double)typeof(Simulation).GetProperty("LabelRatingBonus", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(s);
        }

        /// <summary>The stars of 1,000 identical visits at this price ratio (same dice every call).</summary>
        private static int[] ChStarSum(Simulation s, string label, double ratio)
        {
            s.State.MenuMix.Label = label;
            uint keep = s.State.Rng.State;
            s.State.Rng.State = 12345u;
            int sum = 0;
            for (int i = 0; i < 1000; i++)
            {
                Guest g = new Guest { Id = 1 };
                g.Order = new Order { Dish = Catalog.RoastChicken };
                g.Quality = 2.6; g.FoodFair = 10; g.FoodPaid = 10 * ratio;
                s.Ai.Rate(g);
                sum += g.RatingGiven;
            }
            s.State.Rng.State = keep;
            return new[] { sum };
        }

        // ------------------------------------------------------------------ saves

        private static void CheckChefSaves()
        {
            Simulation plain = IResto(7370);
            plain.State.ChaptersCompleted = 5;
            ChCall(plain, "CuisineMidnight");
            Check("Unused: no \"chef\" in the save", !SiNow(plain).Contains("\"chef\""), "");

            Simulation s = ChFine(7371);
            s.SetSpecial(s.SpecialOffers[2]);
            s.State.MenuMix.Chef.Missed = 1;
            string json = SiNow(s);
            Simulation l = SiLoad(json);
            ChefState a = s.State.MenuMix.Chef, b = l.State.MenuMix.Chef;
            Check("Round trip: special, offers, pick window, week of days, missed nights and the label",
                json.Contains("\"chef\"") && b.Special == a.Special && b.Offers.SequenceEqual(a.Offers) && b.Week == a.Week && b.Until == a.Until && b.Picked && b.Missed == 1 && b.Days.Count == 7
                && b.Days.All(x => x.Waiter && x.Orders == 40) && l.State.MenuMix.Label == MenuMixState.FineDining && l.OwnsItem(a.Special), b.Special + " " + b.Days.Count + " " + l.State.MenuMix.Label);

            ChefSave silly = new ChefSave
            {
                Special = "special_pizza", Offers = new List<string> { "nope", Catalog.SpecialFish, Catalog.SpecialFish, null, Catalog.SpecialRisotto }, Week = -3, Until = -1, Missed = 99,
                Days = new List<ChefDaySave>()
            };
            silly.Days.Add(null);
            for (int i = 0; i < 12; i++) silly.Days.Add(new ChefDaySave { Quality = i % 2 == 0 ? double.NaN : -5, Orders = i % 3 == 0 ? -4 : 10, Waiter = true });
            ChefState c = new ChefState();
            c.Load(silly);
            Check("Silly values: unknown and repeated offers dropped, unknown special = first offer, NaN and negatives to 0, 7 days at most",
                c.Offers.SequenceEqual(new[] { Catalog.SpecialFish, Catalog.SpecialRisotto }) && c.Special == Catalog.SpecialFish && c.Week == 0 && c.Until == 0 && c.Missed == 1 && c.Days.Count == 7
                && c.Days.All(x => x.Quality >= 0 && !double.IsNaN(x.Quality) && x.Orders >= 0), c.Special + " " + c.Days.Count);
            c.Load(new ChefSave { Special = "x", Offers = new List<string> { "y" } });
            Check("No good offer left: nothing picked", c.Offers.Count == 0 && c.Special == "", "");
            s.State.MenuMix.Chef.Offers.Clear();
            Simulation re = SiLoad(SiNow(s));
            Check("...and the offers are rolled again on load", re.SpecialOffers.Count == 3 && re.SpecialPick == re.SpecialOffers[0], re.SpecialOffers.Count.ToString());

            Simulation r = ChFine(7372);
            string home = r.City.Here, pick = r.SpecialOffers[1];
            r.SetSpecial(pick);
            SiRun(r);
            r.State.Wallet.Cash = 30000;
            SiHistory(r);
            bool rented = r.RentRestaurant("park", false);
            r.ClearOrder();
            r.StartNextDay();
            ChefState there = r.State.MenuMix.Chef;
            bool fresh = there.Days.Count == 0 && there.Missed == 0 && r.State.MenuMix.Label == "" && r.SpecialOffers.Count == 3;
            ParkedCheck(r, home, pick, rented && fresh);
        }

        private static void ParkedCheck(Simulation r, string home, string pick, bool newPlaceOk)
        {
            Simulation l = SiLoad(SiNow(r));
            Site site = l.State.Sites.Find(home);
            ChefSave kept = site == null || site.Room.MenuMix == null ? null : site.Room.MenuMix.Chef;
            Check("Each restaurant has its own special and history: a new one starts fresh, the parked one keeps them",
                newPlaceOk && kept != null && kept.Special == pick && kept.Days != null && kept.Days.Count > 0, newPlaceOk + " " + (kept == null ? "nothing kept" : kept.Special));
        }

        // ------------------------------------------------------------------ unused: as before

        private static void CheckChefUnused()
        {
            // recorded by running ChOldDays on the code before step 5.3
            uint[] seeds = { 11, 22, 33 };
            string[] want =
            {
                "29/15873.98 29/16120.47 28/16363.45 28/16593.44 26/16798.42 26/17012.92 25/17260.40 30/17429.89 30/17599.87 29/17692.36 groups 98 label Neighbourhood Eatery rng 1950233506",
                "23/15827.48 21/15968.47 33/16213.95 22/16392.44 25/16602.92 24/16780.92 34/17053.90 31/17219.89 24/17297.87 31/17449.86 groups 85 label Sports Bar rng 2114934543",
                "32/15874.48 24/16037.47 27/16245.95 28/16467.44 24/16659.42 25/16879.42 27/17135.90 29/17263.89 34/17417.37 31/17556.86 groups 92 label Neighbourhood Eatery rng 3066496195"
            };
            for (int i = 0; i < seeds.Length; i++)
            {
                string got = ChOldDays(seeds[i]);
                Check("A busy Chapter 5 restaurant with a waiter and none of step 5.3: same seed, 10 days, same money and dice (seed " + seeds[i] + ")", got == want[i], got);
            }
        }
    }
}
