using System;
using System.Collections.Generic;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for step 4.7 (Japanese: ramen, small plates, the broth). See docs/specs/4.7-japanese.md section 9.</summary>
    internal static partial class Program
    {
        private static readonly string[] Japan = { "shoyu_ramen", "miso_ramen", "karaage", "gyoza", "mochi", "green_tea" };

        private static void CheckJapanese()
        {
            CheckJapaneseCatalogue();
            CheckJapaneseMachines();
            CheckBrothRefusals();
            CheckBrothPot();
            CheckBrothClosing();
            CheckBrothAuto();
            CheckJapaneseOrders();
            CheckJapaneseWeather();
            CheckBrothSelling();
            CheckJapaneseLabel();
            CheckRamenBar();
            CheckBrothSaves();
            CheckJapaneseSamples();
        }

        private static void CheckJapaneseCatalogue()
        {
            string bad = "";
            foreach (string id in Japan)
            {
                MenuItemDef d = Catalog.Item(id);
                if (d == null) { bad += id + " missing "; continue; }
                if (d.Cuisine != Catalog.Japanese || !d.RestaurantOnly || d.TableOnly || d.Vegetarian) bad += id + " flags ";
                if (d.Kind == "drink") { if (!d.IsDrink || d.Uses != null || Catalog.GroupOf(id).Id != "H") bad += id + " drink "; continue; }
                if (d.Uses == null || d.Uses.Length == 0) { bad += id + " uses "; continue; }
                if (d.Machine != null && ServiceLine.CookFactor(id) <= 0) bad += id + " cook factor ";
                double cost = 0;
                foreach (string u in d.Uses)
                {
                    // broth has no product: it costs what a bone costs
                    ProductDef p = Array.Find(Catalog.Products, x => x.ItemId == (u == Catalog.Broth ? Catalog.PorkBones : u));
                    if (p == null) bad += id + " " + u + " no product ";
                    else cost += p.PerPortion;
                }
                if (cost < 0.08 * d.DefaultPrice || cost > 0.40 * d.DefaultPrice) bad += id + " food cost " + F(cost) + " ";
                if (Pricing.Fair(id) <= 0 || d.MinPrice >= d.DefaultPrice || d.MaxPrice <= d.DefaultPrice) bad += id + " price ";
            }
            Check("Japanese: six items, restaurant only, not vegetarian, fair food cost (broth costs what a bone costs)", bad == "", bad);
            Check("Broth is never ordered; bones and eggs are restaurant-only packs of the butcher and the farm",
                !Array.Exists(Catalog.Products, p => p.ItemId == Catalog.Broth) && Catalog.Product("butcher_bones").RestaurantOnly && Catalog.Product("butcher_bones").SupplierId == "butcher"
                && Catalog.Product("farm_eggs").RestaurantOnly && Catalog.Product("farm_eggs").SupplierId == "farm", "");
            Check("Spoil groups: noodles C, bones D, broth B, eggs F, miso G, gyoza D, mochi G",
                Catalog.GroupOf("ramen_noodles").Id + Catalog.GroupOf("pork_bones").Id + Catalog.GroupOf("broth").Id + Catalog.GroupOf("eggs").Id + Catalog.GroupOf("miso").Id + Catalog.GroupOf("gyoza_box").Id + Catalog.GroupOf("mochi_box").Id == "CDBFGDG", "");
            FurnitureDef pot = Catalog.MachineFor("stockpot"), boiler = Catalog.MachineFor("noodle");
            Check("Stock pot $800, 2 x 2; noodle boiler $700, 2 x 1; both big, both need the Asian grocer",
                pot != null && pot.Id == "m_stockpot" && pot.Price == 800 && pot.W == 2 && pot.D == 2 && pot.Big && boiler != null && boiler.Id == "m_noodle" && boiler.Price == 700 && boiler.W == 2 && boiler.D == 1 && boiler.Big
                && Catalog.SupplierForMachine("stockpot") == Catalog.SupAsian && Catalog.SupplierForMachine("noodle") == Catalog.SupAsian, "");
            UpgradeDef miso = Catalog.Upgrade("miso_ramen_recipe"), kara = Catalog.Upgrade("karaage_recipe"), mochi = Catalog.Upgrade("mochi_recipe");
            Check("Recipes: miso $180 (Regular), karaage $100 (needs the fryer), mochi $80",
                miso.Price == 180 && miso.NeedsSupplierLevel == 1 && kara.Price == 100 && kara.NeedsUpgrade == "fryer" && mochi.Price == 80, "");
            Check("Japanese is the ninth cuisine, after the earlier dish cuisines; the Office block likes it",
                Catalog.Cuisines.Length == 15 && Catalog.Cuisines[8] == Catalog.Japanese && Catalog.DishCuisines[Catalog.DishCuisines.Length - 8] == Catalog.Japanese   // step 4.8, menu packs 6 and 7 and step 5.3: Pub, Thai, Vietnamese and Chef came after it
                && Catalog.CuisineName(Catalog.Japanese) == "Japanese" && Array.IndexOf(Catalog.Place("office").Fans, Catalog.Japanese) >= 0, "");
            Check("Pork bones say what they are for", Catalog.UsedByText("pork_bones") == "Used for: broth" && Catalog.UsedByText("broth") == "Used by: Shoyu ramen, Spicy miso ramen, Ph\u1edf, Udon soup", Catalog.UsedByText("broth"));
            Check("The Asian grocer delivers Japanese food too", Catalog.Supplier(Catalog.SupAsian).Delivers.Contains("Japanese"), "");
            Check("Cook factors: shoyu 1.4, miso 1.5, karaage 1.7, gyoza 0.8 (slower since step 4.9)",
                ServiceLine.CookFactor("shoyu_ramen") == 1.4 && ServiceLine.CookFactor("miso_ramen") == 1.5 && ServiceLine.CookFactor("karaage") == 1.7 && ServiceLine.CookFactor("gyoza") == 0.8, "");
            Check("Speech bubbles never show a raw drink id",
                Order.DrinkWord("jasmine_tea") == "jasmine tea" && Order.DrinkWord("mango_lassi") == "mango lassi" && Order.DrinkWord("green_tea") == "iced green tea"
                && Order.DrinkWord("soda") == "soda" && Order.DrinkWord("lemonade") == "lemonade" && Order.DrinkWord("coffee") == "coffee", Order.DrinkWord("mango_lassi"));
        }

        /// <summary>An office restaurant that is a Regular of the Asian grocer and has the fryer; no machines yet.</summary>
        private static Simulation JBase(uint seed)
        {
            Simulation s = IResto(seed);
            s.State.Suppliers.Get(Catalog.SupAsian).Points = 400;
            if (!s.HasFryer) s.BuyUpgrade("fryer");
            s.State.Deals.StampOn = false;
            return s;
        }

        /// <summary>Both machines, every recipe, plenty of everything (broth too), no stand food.</summary>
        private static Simulation JResto(uint seed)
        {
            Simulation s = JBase(seed);
            IMachines(s, "stockpot", "noodle");
            foreach (string u in new[] { Catalog.UpMisoRamen, Catalog.UpKaraage, Catalog.UpMochi })
                if (!s.BuyUpgrade(u)) throw new Exception("refused " + u + " " + s.BuyBlockReason(u));
            ISupplies(s, 3000);
            s.State.Stock.Receive(Catalog.GreenTea, 3000, 4.0, 1000);
            s.State.Stock.Receive(Catalog.Soda, 3000, 4.0, 1000);
            INoClassicFood(s);
            s.SetOnMenu("pho", false);   // menu pack 7: the stock pot holds ph\u1edf too; these checks are about Japanese food
            s.SetOnMenu("udon", false);   // menu pack 11: and about the dishes of step 4.7; udon is in Pack11Checks
            return s;
        }

        private static void CheckJapaneseMachines()
        {
            Simulation stand = CSim(9970);
            stand.State.ChaptersCompleted = 3;
            Check("At the stand the Japanese recipes are refused", stand.BuyBlockReason("mochi_recipe") == "Only at a restaurant.", stand.BuyBlockReason("mochi_recipe"));

            Simulation a = JBase(9971);
            ISupplies(a, 200);
            IMachines(a, "stockpot");
            Check("The stock pot alone sells no ramen (and no gyoza)", !a.OwnsItem("shoyu_ramen") && !a.Sellable("shoyu_ramen") && !a.Sellable("gyoza"), "");
            Simulation b = JBase(9972);
            ISupplies(b, 200);
            IMachines(b, "noodle");
            Check("The noodle boiler alone sells gyoza and green tea, no ramen", !b.OwnsItem("shoyu_ramen") && b.Sellable("gyoza") && b.OwnsItem("green_tea"), "");
            IMachines(b, "stockpot");
            Check("Both machines put shoyu ramen on the menu; the others wait for their recipes",
                b.Sellable("shoyu_ramen") && !b.Sellable("miso_ramen") && !b.Sellable("karaage") && !b.Sellable("mochi"), "");
            Simulation r = JResto(9973);
            string off = "";
            foreach (string id in Japan) if (!r.Sellable(id)) off += id + " ";
            Check("With machines and recipes all six are on sale and can be switched off", off == "" && Simulation.CanSwitchOff("shoyu_ramen") && r.SetOnMenu("mochi", false) && !r.Sellable("mochi"), off);
        }

        private static void CheckBrothRefusals()
        {
            Simulation stand = CSim(9974);
            Check("Broth at the stand: only at a restaurant", stand.BrothBlockReason() == "Only at a restaurant.", stand.BrothBlockReason());
            Simulation s = JBase(9975);
            Check("No stock pot: needs the Stock pot", s.BrothBlockReason() == "Needs the Stock pot.", s.BrothBlockReason());
            IMachines(s, "stockpot");
            s.State.Stock.Get(Catalog.PorkBones).Qty = 0;
            s.State.Stock.Receive(Catalog.PorkBones, 4, 4, 2);
            Check("Too few bones: the refusal counts them", s.BrothBlockReason() == "Needs at least 10 pork bones (you have 4).", s.BrothBlockReason());
            s.State.Stock.Receive(Catalog.PorkBones, 200, 4, 100);
            Check("With bones on the shelf a pot can start", s.BrothBlockReason() == null, s.BrothBlockReason() ?? "");
            bool open = s.State.Clock.Closed;
            s.State.Clock.Closed = true;
            Check("After closing: only while you are open", s.BrothBlockReason() == "Only while you are open." && !s.StartBroth(), s.BrothBlockReason());
            s.State.Clock.Closed = open;
            List<Employee> team = new List<Employee>(s.State.Staff.People);
            s.State.Staff.People.Clear();
            Check("Nobody on shift: somebody has to start it", s.BrothBlockReason() == "Somebody has to be on shift to start it.", s.BrothBlockReason());
            s.State.Staff.People.AddRange(team);
            Check("Starting works once, then a pot is already simmering", s.StartBroth() && s.BrothBlockReason() == "A pot is already simmering." && !s.StartBroth(), s.BrothBlockReason());
        }

        /// <summary>A restaurant with a stock pot, "keep it going" off and no ramen noodles (so nothing takes the broth).</summary>
        private static Simulation JPot(uint seed, List<string> notes)
        {
            Simulation s = JResto(seed);
            s.SetBrothAuto(false);
            foreach (IngredientDef i in Catalog.Ingredients) s.State.Stock.Get(i.Id).Qty = 0;   // room in the cooler, and nothing to make ramen with
            s.State.Stock.Get(Catalog.Cheese).Qty = 0;
            s.Events.Notice += delegate (string t) { notes.Add(t); };
            s.State.Clock.CloseMinute = 22 * 60;
            return s;
        }

        /// <summary>Tick while the day runs and the pot is on; moments are waved through.</summary>
        private static double JSimmer(Simulation s, double untilMinute)
        {
            for (int i = 0; i < 20000 && s.Phase == DayPhase.Open && s.PotSimmering && s.State.Clock.Minute < untilMinute - 1e-6; i++) s.Tick(0.1);
            return s.State.Clock.Minute;
        }

        private static void CheckBrothPot()
        {
            List<string> notes = new List<string>();
            Simulation s = JPot(9976, notes);
            s.State.Stock.Receive(Catalog.PorkBones, 40, 3.0, 12.0);
            s.State.Stock.Receive(Catalog.PorkBones, 40, 5.0, 20.0, 1);
            double used = s.State.Ledger.StockUsedCost, start = s.State.Clock.Minute;
            bool began = s.StartBroth();
            // oldest batch first: 40 of the first delivery (3 stars, $0.30) and 20 of the second (5 stars, $0.50)
            Check("A pot takes 60 bones with their quality and cost; nothing is booked as used",
                began && s.PotBowls == 60 && s.State.Stock.Qty(Catalog.PorkBones) == 20 && Near(s.State.Broth.Quality, (40 * 3.0 + 20 * 5.0) / 60, 1e-9) && Near(s.State.Broth.Cost, 22.0, 1e-9) && s.State.Ledger.StockUsedCost == used,
                F(s.State.Broth.Quality) + " " + F(s.State.Broth.Cost));
            string ready = "ready at " + GameClock.Format(start + 360);
            Check("The start notice says when", notes.Contains("Broth started: 60 bowls, " + ready + ".") && s.BrothReadyText == ready, s.BrothReadyText);
            JSimmer(s, start + 355);
            Check("Not ready before 360 minutes", s.PotSimmering && s.State.Stock.Qty(Catalog.Broth) == 0 && s.BrothProgress > 0.9 && s.BrothProgress < 1, F(s.BrothProgress));
            double at = JSimmer(s, start + 400);
            Check("Ready after 360 open minutes: 60 bowls on the shelf, with their quality and cost",
                !s.PotSimmering && at - start >= 360 - 1e-6 && at - start < 361 && s.State.Stock.Qty(Catalog.Broth) == 60
                && Near(s.State.Stock.AvgQuality(Catalog.Broth), (40 * 3.0 + 20 * 5.0) / 60, 1e-9) && Near(s.State.Stock.AvgCost(Catalog.Broth) * 60, 22.0, 1e-9)
                && notes.Contains("The broth is ready: 60 bowls."), F(at - start) + " " + s.State.Stock.Qty(Catalog.Broth));
            Check("Broth keeps its group's nights", s.State.Stock.Batches(Catalog.Broth)[0].Nights == s.FreshNights(Catalog.Broth) && Catalog.GroupOf("broth").Nights == 2, "");
            Simulation t = JPot(9977, new List<string>());
            t.State.Stock.Receive(Catalog.PorkBones, 25, 4.0, 7.5);
            Check("A small pot: all 25 bones, 25 bowls", t.StartBroth() && t.PotBowls == 25 && t.State.Stock.Qty(Catalog.PorkBones) == 0, "");
            int after = t.CoolerAfterDelivery(), shelf = t.State.Stock.CoolerUsed(2);
            Check("Simmering bowls count for the cooler after the delivery", after - shelf - t.OrderCoolerPortions() == 25, after + " " + shelf);
        }

        private static void CheckBrothClosing()
        {
            List<string> notes = new List<string>();
            Simulation s = JPot(9978, notes);
            s.State.Stock.Receive(Catalog.PorkBones, 60, 4.0, 18.0);
            double start = s.State.Clock.Minute;
            s.State.Clock.CloseMinute = (int)start + 120;
            s.StartBroth();
            Check("A pot that will not be done before closing is ready tomorrow", notes.Contains("Broth started: 60 bowls, ready tomorrow.") && s.BrothReadyText == "ready tomorrow", s.BrothReadyText);
            RunDay(s, null);
            double left = s.State.Broth.MinutesLeft;
            Check("Closing switches the pot off: about 240 minutes are left at midnight", s.Phase == DayPhase.Midnight && s.PotBowls == 60 && left > 239 && left < 242, F(left));
            CNextDay(s);
            Check("Next morning it carries on where it stopped, still 60 bowls", s.PotBowls == 60 && Near(s.State.Broth.MinutesLeft, left, 1e-9) && Near(s.State.Broth.Cost, 18.0, 1e-9), F(s.State.Broth.MinutesLeft));
            s.State.Stock.Get(Catalog.RamenNoodles).Qty = 0;
            s.State.Clock.CloseMinute = 22 * 60;
            double morning = s.State.Clock.Minute;
            double at = JSimmer(s, morning + left + 30);
            Check("...and is ready after the rest of the time", !s.PotSimmering && at - morning >= left - 1e-6 && at - morning < left + 1 && s.State.Stock.Qty(Catalog.Broth) == 60, F(at - morning));
        }

        private static void CheckBrothAuto()
        {
            const string noBones = "No pork bones for broth. No broth means no ramen: order some from the Local butcher.";
            Simulation s = JResto(9979);
            List<string> notes = new List<string>();
            s.Events.Notice += delegate (string t) { notes.Add(t); };
            Check("\"Keep the broth going\" is on by default", s.BrothAuto, "");
            s.State.Stock.Get(Catalog.Broth).Qty = 0;
            s.State.Stock.Get(Catalog.RamenNoodles).Qty = 0;
            s.State.Stock.Get(Catalog.PorkBones).Qty = 0;
            for (int i = 0; i < 50; i++) s.Tick(0.1);
            Check("No bones: one notice a day, no pot", !s.PotSimmering && notes.FindAll(n => n == noBones).Count == 1, notes.FindAll(n => n == noBones).Count.ToString());
            s.State.Stock.Receive(Catalog.Broth, 30, 4.0, 10);
            s.State.Stock.Receive(Catalog.PorkBones, 100, 4.0, 30);
            s.Tick(0.1);
            Check("30 bowls on the shelf are enough: no new pot", !s.PotSimmering, "");
            s.State.Stock.Get(Catalog.Broth).Qty = 29;
            s.SetOnMenu("shoyu_ramen", false); s.SetOnMenu("miso_ramen", false);
            s.Tick(0.1);
            Check("No ramen on the menu: no new pot", !s.PotSimmering, "");
            s.SetOnMenu("miso_ramen", true);
            s.SetBrothAuto(false);
            s.Tick(0.1);
            Check("Switched off: no new pot", !s.PotSimmering, "");
            s.SetBrothAuto(true);
            s.Tick(0.1);
            Check("Under 30 bowls with ramen on the menu a pot starts by itself", s.PotSimmering && s.PotBowls == 60 && notes.Exists(n => n.StartsWith("Broth started: 60 bowls, ready")), "");
            RunDay(s, null);
            CNextDay(s);
            s.State.Broth.Empty();
            s.State.Stock.Get(Catalog.PorkBones).Qty = 0;
            s.State.Stock.Get(Catalog.Broth).Qty = 0;
            notes.Clear();
            for (int i = 0; i < 50; i++) s.Tick(0.1);
            Check("The next day the notice can come again, once", notes.FindAll(n => n == noBones).Count == 1, notes.FindAll(n => n == noBones).Count.ToString());
        }

        private static void CheckJapaneseOrders()
        {
            Simulation s = JResto(9980);
            var seen = new HashSet<string>();
            bool ok = true, takes = true, bills = true;
            string detail = "";
            int drinks = 0, tea = 0;
            for (int i = 0; i < 800; i++)
            {
                Dictionary<string, int> before = new Dictionary<string, int>();
                foreach (IngredientDef d in Catalog.Ingredients) before[d.Id] = s.State.Stock.Qty(d.Id);
                Guest g = IOrder(s);
                if (g == null || g.Order.Dish == null || Catalog.Item(g.Order.Dish).Cuisine != Catalog.Japanese) { ok = false; detail = g == null ? "no order" : g.Order.Text; break; }
                Order o = g.Order;
                seen.Add(o.Dish); if (o.Side != null) seen.Add(o.Side); if (o.Dessert != null) seen.Add(o.Dessert);
                if (o.Drink != null) { drinks++; if (o.Drink == "green_tea") tea++; }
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
            Check("With only Japanese food, guests order every main, gyoza and mochi", ok && seen.Count == 5, seen.Count + " " + detail);
            Check("Japanese orders take every ingredient (broth too) and bill price + side + dessert + drink", takes && bills, detail);
            Check("About 40% of Japanese drinkers take iced green tea", drinks > 50 && tea > drinks * 0.3 && tea < drinks * 0.55, tea + " / " + drinks);

            s.State.Stock.Get(Catalog.Broth).Qty = 0;
            bool noRamen = true, karaage = false, gyoza = false;
            for (int i = 0; i < 300; i++)
            {
                Guest g = IOrder(s);
                if (g == null) { noRamen = false; continue; }
                if (g.Order.Dish == "shoyu_ramen" || g.Order.Dish == "miso_ramen") noRamen = false;
                if (g.Order.Dish == "karaage") karaage = true;
                if (g.Order.Side == "gyoza") gyoza = true;
            }
            Check("No broth: no ramen, but karaage and gyoza still sell", noRamen && karaage && gyoza && s.FoodLeft(), "");

            Simulation t = JResto(9981);
            foreach (IngredientDef i in Catalog.Ingredients) t.State.Stock.Get(i.Id).Qty = 0;
            t.State.Stock.Receive(Catalog.HotDog, 3000, 4.0, 1000);
            drinks = 0; tea = 0;
            for (int i = 0; i < 800; i++)
            {
                Guest g = IOrder(t);
                if (g == null || g.Order.Drink == null) continue;
                drinks++; if (g.Order.Drink == "green_tea") tea++;
            }
            Check("Other orders sometimes take green tea (about 5%)", drinks > 50 && tea > 0 && tea < drinks * 0.12, tea + " / " + drinks);
        }

        private static void CheckJapaneseWeather()
        {
            Simulation s = JResto(9982);
            s.State.Weather.On = false;
            s.State.Day = 2;
            double dry = s.CuisineWeight(Catalog.Japanese);
            // the weight itself: appeal x crave x fans x price factor (all prices are the fair ones)
            double want = 0.9 * Balance.Cuisine.CraveJapanese[Demand.CraveIndex(s.State.Clock.Hour)] * Balance.Cuisine.FanWeight;
            Check("Japanese weight on a dry spring day: appeal 0.9 x crave x fans", dry > 0 && Near(dry, want, 1e-9), F(dry) + " " + F(want));
            s.State.Weather.On = true;
            Check("Wanted x1.4 while it rains", Near(s.CuisineWeight(Catalog.Japanese), dry * 1.4, 1e-9), F(s.CuisineWeight(Catalog.Japanese) / dry));
            s.State.Day = 44;
            Check("Rain in winter is still x1.4, not x1.96", s.Season == Season.Winter && Near(s.CuisineWeight(Catalog.Japanese), dry * 1.4, 1e-9), F(s.CuisineWeight(Catalog.Japanese) / dry));
            s.State.Weather.On = false;
            Check("All winter x1.4", Near(s.CuisineWeight(Catalog.Japanese), dry * 1.4, 1e-9), F(s.CuisineWeight(Catalog.Japanese) / dry));
        }

        private static void CheckBrothSelling()
        {
            Simulation s = JResto(9983);
            s.SetBrothAuto(false);
            int uid = 0;
            foreach (PlacedItem p in s.State.Furniture.Items) if (p.Id == "m_stockpot") uid = p.Uid;
            Check("An idle stock pot can be sold", s.SellBlockReason(uid) == null, s.SellBlockReason(uid) ?? "");
            s.StartBroth();
            Check("Not while a pot simmers", s.SellBlockReason(uid) == "Wait until the broth is ready." && !s.Sell(uid), s.SellBlockReason(uid));
            // the noodle boiler was bought last: take that back first, then the pot's own purchase is next
            s.State.Broth.Empty();
            bool undone = s.Undo();
            s.StartBroth();
            Check("Undo of the stock pot purchase waits for the broth too", undone && s.UndoBlockReason() == "Wait until the broth is ready.", s.UndoBlockReason() ?? "");

            Simulation l = JResto(9984);
            l.SetBrothAuto(false);
            l.StartBroth();
            int notices = 0;
            l.Events.Notice += delegate (string t) { if (t.Contains("roth")) notices++; };
            l.State.Clock.CloseMinute = (int)l.State.Clock.Minute + 60;
            RunDay(l, null);
            bool on = l.Phase == DayPhase.Midnight && l.PotBowls == 60;
            notices = 0;
            l.State.City.NightsRented = 7;   // the paid first week is over
            bool ended = l.EndLease();
            Check("A lease that ends with a pot on empties it, without a broth notice", on && ended && l.PotBowls == 0 && l.State.Broth.Cost == 0 && notices == 0, ended ? l.PotBowls + " " + notices : l.EndLeaseReason());
            CNextDay(l);
            Check("Back at the stand there is no pot and no broth card", !l.HasStockPot && !l.PotSimmering && l.BrothBlockReason() == "Only at a restaurant.", l.BrothBlockReason());
        }

        private static string JLabel(Simulation s, string a, int na, string b, int nb)
        {
            s.State.MenuMix.Days.Clear();
            s.Stats.CuisineSold.Clear();
            if (na > 0) s.Stats.CuisineSold[a] = na;
            if (nb > 0) s.Stats.CuisineSold[b] = nb;
            typeof(Simulation).GetMethod("CuisineMidnight", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(s, null);
            return s.State.MenuMix.Label;
        }

        private static void CheckJapaneseLabel()
        {
            Simulation s = IResto(9985);
            s.State.ChaptersCompleted = 3;
            Check("Japanese alone: Japanese Specialist", JLabel(s, Catalog.Japanese, 40, Catalog.American, 0) == MenuMixState.SpecialistPrefix + "japanese" && s.KnownAsName == "Japanese Specialist", s.KnownAsName);
            string[] with = { Catalog.American, Catalog.Italian, Catalog.Mexican };
            foreach (string c in with)
            {
                string label = JLabel(s, c, 25, Catalog.Japanese, 20);
                Check("Japanese with " + Catalog.CuisineName(c) + " is a clash that names both",
                    label == MenuMixState.MixedPoor && s.LabelRatingBonus == -0.1 && s.KnownAsEffectText() == Catalog.CuisineName(c) + " and Japanese clash: ratings -0.1.", s.KnownAsEffectText());
            }
            Check("Japanese with Chinese is plain Mixed", JLabel(s, Catalog.Chinese, 25, Catalog.Japanese, 20) == MenuMixState.Mixed, s.State.MenuMix.Label);
            Check("Italian and Mexican keep their wording", JLabel(s, Catalog.Mexican, 25, Catalog.Italian, 20) == MenuMixState.MixedPoor && s.KnownAsEffectText() == "Italian and Mexican clash: ratings -0.1.", s.KnownAsEffectText());
        }

        private static void CheckRamenBar()
        {
            FurnitureDef d = Catalog.FurnitureItem("ramen_bar");
            Check("Ramen bar: a rustic table, $260, 4 x 2, 3 stools in a row, cozy 1, restaurant only",
                d != null && d.Kind == FurnitureDef.KindTable && d.Style == FurnitureDef.StyleRustic && d.Price == 260 && d.W == 4 && d.D == 2 && d.Seats == 3 && d.Cozy == 1
                && d.SoldAt("restaurant") && !d.SoldAt("stand") && d.SeatSpots[0].Dx == -0.65 && d.SeatSpots[1].Dx == 0 && d.SeatSpots[2].Dx == 0.65 && d.SeatSpots[0].Dz == 0.25, "");
            Simulation s = IResto(9986);
            int seats = s.State.Furniture.SeatCount;
            bool placed = false;
            s.EnterShop();
            for (double x = -6; x <= 6 && !placed; x += 0.5)
                for (double z = -6; z <= 6 && !placed; z += 0.5)
                    placed = s.Place("ramen_bar", x, z, 0) != 0;
            s.ExitShop();
            Check("Placed in a restaurant it adds three seats", placed && s.State.Furniture.SeatCount == seats + 3, placed ? (s.State.Furniture.SeatCount - seats).ToString() : "not placed");
        }

        private static void CheckBrothSaves()
        {
            SaveService svc = new SaveService(new MemorySaveStore(), delegate { return "2026-12-22T10:00:00Z"; });
            Simulation s = JResto(9987);
            SaveState a = P3Save(s);
            string plain = svc.ToJson(new SaveFile { State = a });
            Check("An empty pot with \"keep it going\" on writes no broth", a.Broth == null && !plain.Contains("\"bowls\""), "");
            s.SetBrothAuto(false);
            s.StartBroth();
            s.State.Broth.MinutesLeft = 123;
            Simulation b = Simulation.FromSave(svc.FromJson(svc.ToJson(new SaveFile { State = P3Save(s) })).State);
            Check("Save round trip: bowls, minutes, quality, cost and the switch",
                b.PotBowls == 60 && b.State.Broth.MinutesLeft == 123 && Near(b.State.Broth.Quality, s.State.Broth.Quality, 1e-9) && Near(b.State.Broth.Cost, s.State.Broth.Cost, 1e-9) && !b.BrothAuto && b.HasStockPot, b.PotBowls.ToString());
            a.Broth = new BrothSave { Bowls = 999, Minutes = 9999, Quality = 42, Cost = -5, Auto = false };
            BrothState c = Simulation.FromSave(a).State.Broth;
            Check("Silly values are clamped", c.Bowls == 60 && c.MinutesLeft == 360 && c.Quality == 5 && c.Cost == 0 && !c.Auto, c.Bowls + " " + c.MinutesLeft + " " + c.Quality + " " + c.Cost);
            a.Broth = new BrothSave { Bowls = 12, Minutes = double.NaN, Quality = double.NaN, Cost = double.NaN };
            c = Simulation.FromSave(a).State.Broth;
            Check("NaN counts as 0 (then the range)", c.Bowls == 12 && c.MinutesLeft == 0 && c.Quality == 1 && c.Cost == 0, c.MinutesLeft + " " + c.Quality + " " + c.Cost);
            a.Broth = new BrothSave { Bowls = -3 };
            c = Simulation.FromSave(a).State.Broth;
            Check("A negative pot is an empty pot", c.Bowls == 0 && c.IsDefault, c.Bowls.ToString());
        }

        private static void CheckJapaneseSamples()
        {
            var samples = typeof(Simulation).GetMethod("SampleProducts", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Simulation plain = IResto(9988);
            List<ProductDef> l = (List<ProductDef>)samples.Invoke(plain, null);
            Check("Without ramen nobody hands out pork bones or eggs as a free sample", !l.Exists(p => p.ItemId == Catalog.PorkBones || p.ItemId == Catalog.Eggs), "");
            l = (List<ProductDef>)samples.Invoke(JResto(9989), null);
            Check("With the machines both can be samples", l.Exists(p => p.ItemId == Catalog.PorkBones) && l.Exists(p => p.ItemId == Catalog.Eggs), "");
        }
    }
}
