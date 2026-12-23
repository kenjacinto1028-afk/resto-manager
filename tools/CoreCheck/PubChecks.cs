using System;
using System.Collections.Generic;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for step 4.8 (pub food, the alcohol licence, kegs, trivia night). See docs/specs/4.8-pub.md section 11.</summary>
    internal static partial class Program
    {
        private static readonly string[] PubItems = { "wings", "fish_chips", "pub_fries", "draft_beer", "cider", "house_brew" };

        private static void CheckPub()
        {
            CheckPubCatalogue();
            CheckPubMachines();
            CheckPubLicence();
            CheckPubKegs();
            CheckPubOrders();
            CheckPubAlcoholRules();
            CheckPubNoise();
            CheckPubTrivia();
            CheckPubLabel();
            CheckPubSaves();
        }

        private static void CheckPubCatalogue()
        {
            string bad = "";
            foreach (string id in PubItems)
            {
                MenuItemDef d = Catalog.Item(id);
                if (d == null) { bad += id + " missing "; continue; }
                if (d.Cuisine != Catalog.Pub || !d.RestaurantOnly || d.TableOnly || d.Vegetarian || d.AlsoNeeds != "bar") bad += id + " flags ";
                if (d.Alcohol != (d.Kind == "drink")) bad += id + " alcohol ";
                if (d.MinPrice >= d.DefaultPrice || d.MaxPrice <= d.DefaultPrice) bad += id + " price ";
                if (d.Uses == null) continue;
                if (ServiceLine.CookFactor(id) <= 0) bad += id + " cook factor ";
                double cost = 0;
                foreach (string u in d.Uses)
                {
                    double best = double.MaxValue;
                    foreach (ProductDef p in Catalog.Products) if (p.ItemId == u) best = Math.Min(best, p.PerPortion);
                    if (best == double.MaxValue) bad += id + " " + u + " no product ";
                    cost += best;
                }
                if (cost < 0.08 * d.DefaultPrice || cost > 0.40 * d.DefaultPrice) bad += id + " food cost " + F(cost) + " ";
            }
            Check("Pub: six items, restaurant only, need the bar counter, only the drinks are alcohol, fair food cost", bad == "", bad);
            Check("Pub is the tenth cuisine, after the earlier ones; the Nightlife street likes it",
                Catalog.Cuisines.Length == 14 && Catalog.Cuisines[9] == Catalog.Pub && Catalog.DishCuisines[Catalog.DishCuisines.Length - 5] == Catalog.Pub   // menu packs 6 and 7 and step 5.3: Thai, Vietnamese and Chef came after it
                && Catalog.CuisineName("pub") == "Pub" && Array.IndexOf(Catalog.Place("nightlife").Fans, Catalog.Pub) >= 0, "");
            Check("Spoil groups: wings D, fish D, sealed kegs H, cider H, tapped kegs I (no cooler space, a week, 10 with the walk-in)",
                Catalog.GroupOf("chicken_wings").Id + Catalog.GroupOf("white_fish").Id + Catalog.GroupOf("beer_keg").Id + Catalog.GroupOf("house_keg").Id + Catalog.GroupOf("cider").Id + Catalog.GroupOf("draft_beer").Id + Catalog.GroupOf("house_brew").Id == "DDHHHII"
                && !Simulation.UsesCooler("draft_beer") && Catalog.GroupById("I").Nights == 7 && Catalog.GroupById("I").WalkInNights == 10, "");
            SupplierDef b = Catalog.Supplier("brewery"), f = Catalog.Supplier("fish");
            Check("Brewery and Fishmonger: restaurant only, from Chapter 5; the Brewery needs the licence",
                b.UnlockChapters == 4 && b.NeedsRestaurant && b.NeedsUpgrade == "alcohol_licence" && f.UnlockChapters == 4 && f.NeedsRestaurant && f.NeedsUpgrade == null, "");
            ProductDef w = Catalog.Product("butcher_wings");
            Check("Packs: wings 24 for $48, fish 20 for $56, keg 40 for $50, house keg 40 for $64, cider 24 for $34",
                w.Portions == 24 && w.PackPrice == 48 && w.RestaurantOnly && Catalog.Product("fish_white").PackPrice == 56 && Catalog.Product("brew_beer").PackPrice == 50
                && Catalog.Product("brew_beer").Portions == 40 && Catalog.Product("brew_house").PackPrice == 64 && Catalog.Product("brew_cider").PackPrice == 34 && Catalog.Product("brew_cider").Portions == 24, "");
            FurnitureDef bar = Catalog.MachineFor("bar"), taps = Catalog.MachineFor("taps");
            Check("Bar counter $500 3 x 1; beer taps $1,200 2 x 1 and need the Brewery",
                bar.Id == "m_bar" && bar.Price == 500 && bar.W == 3 && bar.D == 1 && bar.Big && Catalog.SupplierForMachine("bar") == null
                && taps.Id == "m_taps" && taps.Price == 1200 && taps.W == 2 && taps.D == 1 && taps.Big && Catalog.SupplierForMachine("taps") == "brewery", "");
            UpgradeDef fc = Catalog.Upgrade("fish_chips_recipe"), hb = Catalog.Upgrade("house_brew_recipe");
            Check("Recipes and Shop: fish & chips $180, house brew $200 (Regular), licence $500, trivia kit $150",
                fc.Price == 180 && fc.NeedsUpgrade == "fryer" && fc.NeedsSupplier == "fish" && hb.Price == 200 && hb.NeedsSupplierLevel == 1
                && Catalog.Upgrade("alcohol_licence").Price == 500 && !Catalog.Upgrade("alcohol_licence").IsRecipe && Catalog.Upgrade("trivia_night").Price == 150, "");
            Check("Kegs say what they are for", Catalog.UsedByText("beer_keg") == "Used for: Draft beer" && Catalog.UsedByText("house_keg") == "Used for: House brew", "");
        }

        /// <summary>An office restaurant with Chapter 5 open and the fryer; no pub things yet.</summary>
        private static Simulation PubBase(uint seed)
        {
            Simulation s = IResto(seed);
            s.State.ChaptersCompleted = 4;
            if (!s.HasFryer) s.BuyUpgrade("fryer");
            s.State.Deals.StampOn = false;
            return s;
        }

        /// <summary>Licence, both machines, every recipe, plenty of food and drinks, no stand food, 13:00.</summary>
        private static Simulation PubResto(uint seed, bool drinks = true)
        {
            Simulation s = PubBase(seed);
            s.State.Suppliers.Get(Catalog.SupBrewery).Points = 400;
            PubBuy(s, Catalog.UpLicence);
            IMachines(s, "bar", "taps");
            PubBuy(s, Catalog.UpFishChips);
            PubBuy(s, Catalog.UpHouseBrew);
            ISupplies(s, 3000);
            s.State.Stock.Receive(Catalog.Soda, 3000, 4.0, 1000);
            if (drinks) foreach (string id in new[] { Catalog.DraftBeer, Catalog.Cider, Catalog.HouseBrew }) s.State.Stock.Receive(id, 3000, 4.0, 1000);
            else foreach (string id in new[] { Catalog.BeerKeg, Catalog.HouseKeg }) s.State.Stock.Get(id).Qty = 0;
            INoClassicFood(s);
            s.State.Clock.Minute = 13 * 60;
            return s;
        }

        private static void PubBuy(Simulation s, string id)
        {
            if (!s.BuyUpgrade(id)) throw new Exception("refused " + id + " " + s.BuyBlockReason(id));
        }

        private static void CheckPubMachines()
        {
            Simulation stand = CSim(9800);
            stand.State.ChaptersCompleted = 4;
            Check("At the stand: licence and recipes only at a restaurant",
                stand.BuyBlockReason("alcohol_licence") == "Only at a restaurant." && stand.BuyBlockReason("fish_chips_recipe") == "Only at a restaurant."
                && stand.BuyBlockReason("house_brew_recipe") == "Only at a restaurant." && !stand.OwnsItem("wings") && !stand.SupplierUnlocked("fish"), stand.BuyBlockReason("alcohol_licence"));

            Simulation a = PubBase(9801);
            ISupplies(a, 200);
            Check("The fryer alone sells no wings", !a.OwnsItem("wings") && !a.Sellable("pub_fries"), "");
            Check("Trivia kit: needs the Bar counter first", a.BuyBlockReason("trivia_night") == "Needs the Bar counter first.", a.BuyBlockReason("trivia_night"));
            IMachines(a, "bar");
            Check("Fryer and bar counter: wings and pub fries; fish & chips waits for its recipe",
                a.Sellable("wings") && a.Sellable("pub_fries") && !a.Sellable("fish_chips") && !a.Sellable("draft_beer") && a.BuyBlockReason("trivia_night") == null, "");
            Simulation b = IResto(9802);
            b.State.ChaptersCompleted = 4;
            Check("A bar counter with no fryer sells no wings", !b.HasFryer && b.BuyMachineCopy("bar") != 0 && !b.OwnsItem("wings") && !b.OwnsItem("pub_fries"), "");

            Simulation r = PubResto(9803);
            string off = "";
            foreach (string id in PubItems) if (!r.Sellable(id)) off += id + " ";
            Check("With everything all six are on sale and can be switched off", off == "" && Simulation.CanSwitchOff("draft_beer") && r.SetOnMenu("cider", false) && !r.Sellable("cider"), off);
        }

        private static void CheckPubLicence()
        {
            Simulation s = PubBase(9804);
            s.State.ChaptersCompleted = 3;
            Check("Licence before Chapter 5 is refused", s.BuyBlockReason("alcohol_licence") == "Opens after Chapter 4.", s.BuyBlockReason("alcohol_licence"));
            s.State.ChaptersCompleted = 4;
            IMachines(s, "bar");
            Check("Without the licence the Brewery is closed and the taps are refused",
                !s.SupplierUnlocked("brewery") && s.SupplierLockedReason("brewery") == "Needs the alcohol licence" && s.CopyBlockReason("taps") == "Needs the alcohol licence."
                && s.BuyBlockReason("house_brew_recipe") == "Needs the alcohol licence." && s.SupplierUnlocked("fish") && !s.CanOrderProduct(Catalog.Product("brew_beer")), s.CopyBlockReason("taps"));
            PubBuy(s, "alcohol_licence");
            Check("The licence opens the Brewery", s.SupplierUnlocked("brewery") && s.SupplierLockedReason("brewery") == null && s.CopyBlockReason("taps") == null && s.CanOrderProduct(Catalog.Product("brew_beer")), s.CopyBlockReason("taps") ?? "");
            Simulation noBar = PubBase(9813);
            noBar.State.Owned.Add(Catalog.UpLicence);
            Check("Taps are refused without the bar counter", noBar.CopyBlockReason("taps") == "Needs the Bar counter first.", noBar.CopyBlockReason("taps") ?? "");
            Check("House brew needs the Brewery to count you as a Regular", s.BuyBlockReason("house_brew_recipe") != null && s.BuyBlockReason("house_brew_recipe").Contains("Regular"), s.BuyBlockReason("house_brew_recipe"));

            var samples = typeof(Simulation).GetMethod("SampleProducts", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Simulation plain = PubBase(9805);
            List<ProductDef> l = (List<ProductDef>)samples.Invoke(plain, null);
            Check("Without the bar counter wings and fish are never a free sample", !l.Exists(p => p.ItemId == Catalog.ChickenWings || p.ItemId == Catalog.WhiteFish), "");
            l = (List<ProductDef>)samples.Invoke(PubResto(9806), null);
            Check("With it they can be", l.Exists(p => p.ItemId == Catalog.ChickenWings) && l.Exists(p => p.ItemId == Catalog.WhiteFish), "");

            Simulation c = PubResto(9807);
            foreach (IngredientDef i in Catalog.Ingredients) c.State.Stock.Get(i.Id).Qty = 0;
            c.State.Stock.Receive(Catalog.BeerKeg, 40, 4, 1);
            c.State.Stock.Receive(Catalog.HouseKeg, 40, 4, 1);
            object food = typeof(Simulation).GetMethod("CheapestFood", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(c, null);
            Check("Sealed kegs are not food you can hand out", (string)food != "beer_keg" && (string)food != "house_keg", (string)food ?? "none");
        }

        private static void CheckPubKegs()
        {
            Simulation s = PubResto(9808, false);
            List<string> notes = new List<string>();
            s.Events.Notice += delegate (string t) { notes.Add(t); };
            s.SetOnMenu("house_brew", false);
            const string empty = "The beer keg is empty: order another from the Brewery.";
            for (int i = 0; i < 30; i++) s.Tick(0.1);
            Check("No sealed keg: one notice a day, none for a drink off the menu",
                notes.FindAll(n => n == empty).Count == 1 && !notes.Exists(n => n.Contains("house brew keg")), notes.FindAll(n => n == empty).Count.ToString());
            s.State.Stock.Receive(Catalog.BeerKeg, 40, 3.0, 40.0);
            s.State.Stock.Receive(Catalog.BeerKeg, 40, 5.0, 80.0, 30);
            int cooler = s.CoolerNow();
            double used = s.State.Ledger.StockUsedCost;
            s.Tick(0.1);
            // oldest first: the first delivery's 40 glasses move
            Check("A keg taps itself: 40 glasses with their quality and cost, nothing booked, no cooler space",
                s.State.Stock.Qty("draft_beer") == 40 && s.State.Stock.Qty("beer_keg") == 40 && Near(s.State.Stock.AvgQuality("draft_beer"), 3.0, 1e-9)
                && Near(s.State.Stock.AvgCost("draft_beer") * 40, 40.0, 1e-9) && s.State.Ledger.StockUsedCost == used && s.CoolerNow() == cooler, s.State.Stock.Qty("draft_beer") + " " + F(s.State.Stock.AvgQuality("draft_beer")));
            Check("The tap notice says how long", notes.Contains("Tapped a new keg of beer: 40 glasses, good for a week."), "");
            s.Tick(0.1);
            Check("One keg at a time", s.State.Stock.Qty("draft_beer") == 40 && s.State.Stock.Qty("beer_keg") == 40, "");
            s.SetOnMenu("house_brew", true);
            s.State.Stock.Receive(Catalog.HouseKeg, 25, 4.0, 40.0);
            s.Tick(0.1);
            Check("A part keg: all 25 glasses of house brew", s.State.Stock.Qty("house_brew") == 25 && s.State.Stock.Qty("house_keg") == 0, "");
            for (int i = 0; i < 7; i++) s.State.Stock.Age();
            Check("A tapped keg spoils after a week, a sealed one does not", s.State.Stock.Qty("draft_beer") == 0 && s.State.Stock.Qty("house_brew") == 0 && s.State.Stock.Qty("beer_keg") == 40, s.State.Stock.Qty("draft_beer") + " " + s.State.Stock.Qty("beer_keg"));
        }

        /// <summary>Roll many orders at a given time; returns how many were alcohol and how many drinks there were.</summary>
        private static void PubCount(Simulation s, int n, double minute, out int drinks, out int alcohol, Func<Guest> make = null)
        {
            drinks = 0; alcohol = 0;
            Employee e = s.State.Staff.People[0];
            for (int i = 0; i < n; i++)
            {
                s.State.Clock.Minute = minute;
                Guest g = make != null ? make() : new Guest();
                if (!s.Service.RollOrder(g, e, e) || g.Order.Drink == null) continue;
                drinks++;
                if (Catalog.Item(g.Order.Drink).Alcohol) alcohol++;
            }
        }

        private static void CheckPubOrders()
        {
            Simulation s = PubResto(9809);
            s.SetOnMenu("fries", false);   // the frozen fries are for Pub fries here, not the stand's
            var seen = new HashSet<string>();
            bool ok = true, takes = true;
            string detail = "";
            int drinks = 0, alc = 0;
            for (int i = 0; i < 800; i++)
            {
                int wings = s.State.Stock.Qty("chicken_wings"), fish = s.State.Stock.Qty("white_fish"), fries = s.State.Stock.Qty("fries");
                s.State.Stock.Receive(Catalog.Fries, 3, 4.0, 1);
                fries += 3;
                Guest g = IOrder(s);
                if (g == null || g.Order.Dish == null || Catalog.Item(g.Order.Dish).Cuisine != Catalog.Pub) { ok = false; detail = g == null ? "no order" : g.Order.Text; break; }
                Order o = g.Order;
                seen.Add(o.Dish); if (o.Side != null) seen.Add(o.Side);
                if (o.Drink != null) { drinks++; if (Catalog.Item(o.Drink).Alcohol) { alc++; seen.Add(o.Drink); } }
                int w = o.Dish == "wings" ? 1 : 0, f = o.Dish == "fish_chips" ? 1 : 0, fr = f + (o.Side == "pub_fries" ? 1 : 0);
                if (wings - s.State.Stock.Qty("chicken_wings") != w || fish - s.State.Stock.Qty("white_fish") != f || fries - s.State.Stock.Qty("fries") != fr) { takes = false; detail = o.Text; }
            }
            Check("With only pub food on sale guests order wings, fish & chips, pub fries and all three drinks", ok && seen.Count == 6, seen.Count + " " + detail);
            Check("Pub orders take their ingredients", takes, detail);
            Check("About 70% of Pub drinks are alcohol", drinks > 100 && alc > drinks * 0.6 && alc < drinks * 0.8, alc + " / " + drinks);

            Simulation dear = PubResto(9810);
            foreach (string id in new[] { "draft_beer", "cider", "house_brew" }) dear.State.Prices.Set(id, Catalog.Item(id).MaxPrice);
            int d2, a2;
            PubCount(dear, 800, 13 * 60, out d2, out a2);
            Check("Overpriced beer sells less", d2 > 100 && a2 < d2 * 0.45, a2 + " / " + d2);

            Simulation o2 = PubResto(9811);
            foreach (IngredientDef i in Catalog.Ingredients) o2.State.Stock.Get(i.Id).Qty = 0;
            o2.State.Stock.Receive(Catalog.HotDog, 9000, 4.0, 1000);
            int day, dayA, eve, eveA;
            PubCount(o2, 1500, 13 * 60, out day, out dayA);
            PubCount(o2, 1500, 18 * 60, out eve, out eveA);
            Check("Other orders: about 4% alcohol by day, 10% from 17:00", day > 300 && dayA > 0 && dayA < day * 0.08 && eve > 300 && eveA > eve * 0.06 && eveA < eve * 0.15, dayA + "/" + day + " " + eveA + "/" + eve);

            Simulation k = PubResto(9812);
            k.State.Suppliers.Get(Catalog.SupKorean).Points = 400;
            IMachines(k, "kgrill");
            PubBuy(k, Catalog.UpKoreanChicken);
            foreach (string id in PubItems) if (Catalog.Item(id).Kind != "drink") k.SetOnMenu(id, false);
            ISupplies(k, 3000);
            INoClassicFood(k);
            Employee e = k.State.Staff.People[0];
            int chicken = 0, chickenBeer = 0, chickenDrinks = 0;
            for (int i = 0; i < 1200; i++)
            {
                k.State.Clock.Minute = 13 * 60;
                Guest g = new Guest();
                if (!k.Service.RollOrder(g, e, e) || g.Order.Dish != "korean_chicken") continue;
                chicken++;
                if (g.Order.Drink == null) continue;
                chickenDrinks++;
                if (Catalog.Item(g.Order.Drink).Alcohol) chickenBeer++;
            }
            Check("Korean fried chicken: about 40% of its drinks are beer or cider", chickenDrinks > 60 && chickenBeer > chickenDrinks * 0.3 && chickenBeer < chickenDrinks * 0.52, chickenBeer + "/" + chickenDrinks + " of " + chicken);
        }

        private static string PubRolls(Simulation s, double minute, Func<Guest> make)
        {
            Employee e = s.State.Staff.People[0];
            string line = "";
            for (int i = 0; i < 100; i++)
            {
                s.State.Clock.Minute = minute;
                Guest g = make != null ? make() : new Guest();
                if (s.Service.RollOrder(g, e, e)) line += g.Order.Text + ";";
            }
            return line + s.State.Rng.State;
        }

        private static void CheckPubAlcoholRules()
        {
            int drinks, alc;
            PubCount(PubResto(9813), 300, 11 * 60 + 59, out drinks, out alc);
            Check("No alcohol before 12:00", drinks > 30 && alc == 0, alc + " / " + drinks);
            PubCount(PubResto(9814), 300, 13 * 60, out drinks, out alc, () => new Guest { Delivery = true });
            Check("No alcohol on a delivery order", drinks > 30 && alc == 0, alc + " / " + drinks);
            Simulation s = PubResto(9815);
            Regular reg = s.State.Regulars.All.Find(x => x.Def.Street == null);
            PubCount(s, 300, 13 * 60, out drinks, out alc, () => new Guest { Regular = reg });
            Check("No alcohol for a named regular", reg != null && alc == 0, alc + " / " + drinks);

            // the dice: with a Pub kitchen but no alcohol to pour, everything rolls as it did without the taps' drinks
            Simulation a = PubResto(9816), b = PubResto(9816, false);
            foreach (string id in new[] { "draft_beer", "cider", "house_brew" }) a.SetOnMenu(id, false);
            string off = PubRolls(a, 13 * 60, null), none = PubRolls(b, 13 * 60, null);
            Check("Beer off the menu and beer out of stock roll the same dice", off == none, "");
            Simulation c = PubResto(9817), d = PubResto(9817, false);
            Check("Before 12:00 the dice are those of a bar with nothing on hand", PubRolls(c, 10 * 60, null) == PubRolls(d, 10 * 60, null), "");

            Simulation f = PubResto(9818);
            foreach (IngredientDef i in Catalog.Ingredients) f.State.Stock.Get(i.Id).Qty = 0;
            f.State.Stock.Get(Catalog.Soda).Qty = 0;
            f.State.Stock.Receive(Catalog.HotDog, 3000, 4.0, 1000);
            f.State.ChaptersCompleted = 4;
            f.AddCombo(Catalog.HotDog, false, true);
            Employee e = f.State.Staff.People[0];
            int combos = 0;
            alc = 0;
            for (int i = 0; i < 300; i++)
            {
                f.State.Clock.Minute = 10 * 60;
                Guest g = new Guest();
                if (!f.Service.RollOrder(g, e, e)) continue;
                if (g.Combo != null) combos++;
                if (g.Order.Drink != null) alc++;
            }
            Check("Only beer in stock: no drink combo, and no combo pours it", f.State.Deals.Combos.Count == 1 && combos == 0 && alc == 0, combos + " " + alc);
        }

        private static void CheckPubNoise()
        {
            Check("The neighbour's late slot is twice as likely with alcohol (0.5)", Balance.Moments2.NoiseSlotChance * Balance.Moments2.NoiseAlcoholFactor == 0.5, "");
            Simulation s = PubResto(9819);
            Check("Alcohol to sell while it is on hand", s.AlcoholToSell, "");
            foreach (string id in new[] { "draft_beer", "cider", "house_brew", "beer_keg", "house_keg" }) s.State.Stock.Get(id).Qty = 0;
            Check("Nothing left: not selling alcohol", !s.AlcoholToSell, "");
            s.State.Stock.Receive(Catalog.BeerKeg, 40, 4, 50);
            Check("A sealed keg behind a tap counts", s.AlcoholToSell, "");
        }

        private static void CheckPubTrivia()
        {
            Simulation s = PubResto(9820);
            Check("Trivia without the kit is greyed", s.TriviaBlockReason() == "Needs the Trivia night kit from the Shop" && !s.SetTriviaDay(2), s.TriviaBlockReason());
            PubBuy(s, "trivia_night");
            int weekday = (s.State.Day - 1) % 7 + 1;
            List<string> notes = new List<string>();
            s.Events.Notice += delegate (string t) { notes.Add(t); };
            Check("With kit and bar a day can be picked; 0 is off; 8 is refused", s.TriviaBlockReason() == null && s.SetTriviaDay(weekday) && !s.SetTriviaDay(8) && !s.SetTriviaDay(-1) && s.TriviaDay == weekday, "");
            s.State.Clock.CloseMinute = 24 * 60;
            s.State.Clock.Minute = 18 * 60 - 1;
            s.State.Owned.Remove(Catalog.UpTrivia);
            Check("Off always works, a new day does not", !s.SetTriviaDay(weekday) && s.SetTriviaDay(0) && s.TriviaDay == 0, "");
            s.State.Owned.Add(Catalog.UpTrivia);
            s.SetTriviaDay(weekday);
            Check("Not before 18:00", !s.TriviaOn, "");
            double w0 = s.WalkerFactor();
            s.State.Clock.Minute = 18 * 60;
            double on = s.WalkerFactor();
            s.SetTriviaDay(0);
            double off = s.WalkerFactor();
            s.SetTriviaDay(weekday);
            Check("From 18:00 walkers x1.3", s.TriviaOn && Near(on / off, 1.3, 1e-9) && w0 > 0, F(on / off));
            s.State.Clock.Minute = 22 * 60;
            Check("Over at 22:00", !s.TriviaOn, "");
            s.State.Clock.Minute = 19 * 60;
            s.SetTriviaDay(weekday % 7 + 1);
            Check("Only on its own day", !s.TriviaOn, "");
            s.SetTriviaDay(weekday);
            foreach (string id in PubItems) s.SetOnMenu(id, false);
            Check("Needs pub food on sale", !s.TriviaOn, "");
            foreach (string id in PubItems) s.SetOnMenu(id, true);
            for (int i = 0; i < 20; i++) s.Tick(0.1);
            Check("One notice for the night", notes.FindAll(n => n == "Trivia night! More people are out for it until 22:00.").Count == 1, "");
            RunDay(s, null);
            Check("The day report counts trivia guests", s.LastReport.TriviaLine.StartsWith("Trivia night: ") && s.LastReport.TriviaLine.Contains("served from 18:00 to 22:00."), s.LastReport.TriviaLine);
        }

        private static void CheckPubLabel()
        {
            Simulation s = IResto(9821);
            s.State.ChaptersCompleted = 4;
            Check("Pub alone: Pub Specialist", JLabel(s, Catalog.Pub, 40, Catalog.American, 0) == MenuMixState.SpecialistPrefix + "pub" && s.KnownAsName == "Pub Specialist", s.KnownAsName);
            string[][] pairs = { new[] { Catalog.American, "Sports Bar" }, new[] { Catalog.Italian, "Pizza Pub" }, new[] { Catalog.Mexican, "Cantina" }, new[] { Catalog.Korean, "Chimaek Bar" } };
            foreach (string[] p in pairs)
            {
                string label = JLabel(s, p[0], 25, Catalog.Pub, 20);
                Check(Catalog.CuisineName(p[0]) + " and Pub: " + p[1], s.KnownAsName == p[1] && MenuMixState.IsGoodPair(label), s.KnownAsName);
            }
            Check("Café and Pub clash and are named",
                JLabel(s, Catalog.Cafe, 25, Catalog.Pub, 20) == MenuMixState.MixedPoor && s.KnownAsEffectText() == "Café and Pub clash: ratings -0.1.", s.KnownAsEffectText());
            Check("Italian and Mexican keep their wording with Pub in the game", JLabel(s, Catalog.Mexican, 25, Catalog.Italian, 20) == MenuMixState.MixedPoor && s.KnownAsEffectText() == "Italian and Mexican clash: ratings -0.1.", s.KnownAsEffectText());
            Check("Japanese and Pub is plain Mixed", JLabel(s, Catalog.Japanese, 25, Catalog.Pub, 20) == MenuMixState.Mixed, s.State.MenuMix.Label);
        }

        private static void CheckPubSaves()
        {
            SaveService svc = new SaveService(new MemorySaveStore(), delegate { return "2026-12-22T10:00:00Z"; });
            Simulation s = PubResto(9822);
            PubBuy(s, "trivia_night");
            SaveState off = P3Save(s);
            string plain = svc.ToJson(new SaveFile { State = off });
            Check("Trivia off is not written", !plain.Contains("\"triviaDay\""), "");
            Check("A save without it loads with trivia off", Simulation.FromSave(svc.FromJson(plain).State).TriviaDay == 0, "");
            s.SetTriviaDay(5);
            Simulation b = Simulation.FromSave(svc.FromJson(svc.ToJson(new SaveFile { State = P3Save(s) })).State);
            Check("Save round trip: trivia day, licence, machines, kegs and drinks",
                b.TriviaDay == 5 && b.Owns("alcohol_licence") && b.HasBar && b.HasTaps && b.SupplierUnlocked("brewery")
                && b.State.Stock.Qty("draft_beer") == s.State.Stock.Qty("draft_beer") && b.State.Stock.Qty("beer_keg") == s.State.Stock.Qty("beer_keg"), b.TriviaDay.ToString());
            off.TriviaDay = 99;
            int high = Simulation.FromSave(off).TriviaDay;
            off.TriviaDay = -4;
            Check("Silly trivia values are clamped", high == 7 && Simulation.FromSave(off).TriviaDay == 0, high.ToString());
        }
    }
}
