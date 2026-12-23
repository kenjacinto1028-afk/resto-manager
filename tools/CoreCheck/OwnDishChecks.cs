using System;
using System.Collections.Generic;
using System.Linq;
using Cafe.Core;
using Newtonsoft.Json.Linq;

namespace CoreCheck
{
    /// <summary>Checks for step 6.14 (create your own dish). See docs/specs/6.14-own-dish.md, section 10.</summary>
    internal static partial class Program
    {
        // ------------------------------------------------------------------ helpers

        private static OwnDishDraft OdR(string cuisine, string bas, string main, string style, params string[] extras)
        {
            return new OwnDishDraft { Cuisine = cuisine, Base = bas, Main = main, Style = style, Extras = extras.ToList() };
        }

        private static OwnDishDraft OdBowl() { return OdR(Catalog.Italian, Catalog.JasmineRice, Catalog.Lamb, "grilled", Catalog.Mango); }

        /// <summary>A restaurant with every machine, every ingredient, no recipes and Chapter 8 done.</summary>
        private static Simulation OdResto(uint seed, string place = "office", bool machines = true)
        {
            Simulation s = IResto(seed, place);
            s.State.ChaptersCompleted = 8;
            if (machines && s.State.Furniture.MachineCount("fryer") == 0 && !s.BuyUpgrade(Catalog.UpFryer)) throw new Exception("fryer: " + s.BuyBlockReason(Catalog.UpFryer));
            if (machines)
                foreach (OwnStyle st in OwnDishCatalog.Styles)
                    if (s.State.Furniture.MachineCount(st.Machine) == 0) IMachines(s, st.Machine);
            ISupplies(s);
            s.State.Wallet.Cash = 20000;
            return s;
        }

        private static OwnDish OdMake(Simulation s, OwnDishDraft r, string name)
        {
            if (!s.TestCook(r)) throw new Exception("test cook refused: " + s.TestCookBlockReason(r));
            OwnDish d = s.AddOwnDish(r, name);
            if (d == null) throw new Exception("dish refused: " + s.AddOwnDishBlockReason(r, name));
            return d;
        }

        /// <summary>One order when the only food left is your own dish.</summary>
        private static Guest OdOrder(Simulation s)
        {
            INoClassicFood(s);
            foreach (MenuItemDef m in Catalog.BuiltInItems)   // the machines bring some dishes of their own: off
                if (m.Uses != null && !s.State.MenuMix.Off.Contains(m.Id)) s.State.MenuMix.Off.Add(m.Id);
            s.State.Stock.Get(Catalog.Soda).Qty = 0;
            s.State.Stock.Get(Catalog.Soda).Batches.Clear();
            Guest g = IOrder(s);
            if (g == null || g.Order.Dish == null) throw new Exception("no own order");
            return g;
        }

        private static void OdDay(Simulation s) { ISupplies(s); SiStock(s); SiRun(s); }

        // ------------------------------------------------------------------ a game without own dishes

        private static void CheckOwnDishNone()
        {
            Simulation alone = OdResto(61401), with = OdResto(61402);
            OdMake(with, OdBowl(), "Golden Bowl");
            Simulation plain = OdResto(61401);
            string diff = "";
            for (int day = 0; day < 10; day++)
            {
                OdDay(alone);
                // the second run is interleaved with a game that has a dish
                ISupplies(plain); SiStock(plain); ISupplies(with); SiStock(with);
                for (int t = 0; t < 200000 && (plain.Phase == DayPhase.Open || with.Phase == DayPhase.Open); t++)
                {
                    if (plain.PendingMoment != null) plain.ChooseMoment(0);
                    if (with.PendingMoment != null) with.ChooseMoment(0);
                    with.Tick(0.1);
                    plain.Tick(0.1);
                }
                if (alone.Cash != plain.Cash || alone.State.Rng.State != plain.State.Rng.State) diff += " d" + day + " " + F(alone.Cash) + "/" + F(plain.Cash);
                if (plain.LastReport.SoldByItem.Keys.Any(OwnDishState.IsOwnId) || plain.State.Trends.Days.Any(x => x.Dishes.Keys.Any(OwnDishState.IsOwnId))) diff += " own dish sold";
                CNextDay(alone); CNextDay(plain); CNextDay(with);
            }
            Check("6.14: a game without own dishes plays 10 days the same next to a game with one, and never sells it", diff == "" && with.OwnDishSold(with.OwnDishes[0]) > 0, diff + " / " + with.OwnDishSold(with.OwnDishes[0]));

            plain.Tick(0.01);
            Check("6.14: with no own dish the catalogue is the built-in array itself", ReferenceEquals(Catalog.Items, Catalog.BuiltInItems) && Catalog.Item("own_1") == null, "");
            string json = SiNow(plain);
            Check("6.14: nothing new in the save without own dishes", !json.Contains("ownDishes") && !json.Contains("own_"), "");
            with.Tick(0.01);
            Check("6.14: the game with a dish lists it", Catalog.Items.Length == Catalog.BuiltInItems.Length + 1 && Catalog.Item("own_1").Name == "Golden Bowl", "");
            string fresh = SiNow(Simulation.NewGame(61403));
            Check("6.14: a new game after it has no own prices", !fresh.Contains("own_"), "");
        }

        // ------------------------------------------------------------------ taste

        private static void CheckOwnDishScore()
        {
            OwnDishDraft[] r =
            {
                OdR(Catalog.Italian, Catalog.Flatbread, Catalog.Chicken, "grilled"),                                            // 45 + 6 style
                OdR(Catalog.Italian, Catalog.Flatbread, Catalog.PorkBelly, "grilled", Catalog.Vegetables),                      // + 7 rich and fresh
                OdR(Catalog.Italian, Catalog.Flatbread, Catalog.WhiteFish, "fried", Catalog.Cream, Catalog.TomatoSauce),        // - 9 creamy and sour
                OdR(Catalog.Italian, Catalog.Flatbread, Catalog.TacoMeat, "stirfried", Catalog.Gochujang, Catalog.Mango),       // three pairs
                OdR(Catalog.Italian, Catalog.Flatbread, Catalog.Steak, "grilled", Catalog.Eggs, Catalog.Pancetta),              // three rich things
                OdR(Catalog.Italian, Catalog.Flatbread, Catalog.Shrimp, "steamed", Catalog.ThaiHerbs, Catalog.PeanutSauce, Catalog.Gochujang)   // six pairs count as five, two clashes
            };
            int[] want = { 51, 58, 42, 72, 45, 56 };
            string got = string.Join(" ", r.Select(x => OwnDishCatalog.TasteScore(x).ToString()).ToArray());
            Check("6.14: six recipes scored by hand", got == string.Join(" ", want.Select(x => x.ToString()).ToArray()), got);
            string s2 = OwnDishCatalog.Sentence(r[1]), s3 = OwnDishCatalog.Sentence(r[2]), s5 = OwnDishCatalog.Sentence(r[4]);
            Check("6.14: the sentence: clash, too much of one, best pair, plain", s2 == "Rich and fresh work well together." && s3 == "Creamy and sour fight each other."
                && s5 == "Three rich things: a bit heavy." && OwnDishCatalog.Sentence(r[0]) == "Plain. It needs something to stand out.", s2 + " | " + s3 + " | " + s5);
            OwnDishDraft home = OdR(Catalog.Italian, Catalog.Dough, Catalog.Mozzarella, "baked"), away = OdR(Catalog.Japanese, Catalog.Dough, Catalog.Mozzarella, "baked");
            Check("6.14: the home bonus is 5 for two parts of that cuisine's dishes", OwnDishCatalog.Guess(home) - OwnDishCatalog.TasteScore(home) == 5 && OwnDishCatalog.Guess(away) == OwnDishCatalog.TasteScore(away), "");
            Check("6.14: words for the score", OwnDishCatalog.Word(39) == "Odd" && OwnDishCatalog.Word(40) == "Plain" && OwnDishCatalog.Word(55) == "Good" && OwnDishCatalog.Word(70) == "Very good" && OwnDishCatalog.Word(80) == "Outstanding", "");

            // every mix of main, up to 3 extras and style (spec section 1)
            int count = 0, low = 1000, high = -1000;
            string[] ids = OwnDishCatalog.Extras.Select(x => x.Id).ToArray();
            List<List<string>> sets = new List<List<string>> { new List<string>() };
            for (int i = 0; i < ids.Length; i++)
            {
                sets.Add(new List<string> { ids[i] });
                for (int k = i + 1; k < ids.Length; k++)
                {
                    sets.Add(new List<string> { ids[i], ids[k] });
                    for (int m = k + 1; m < ids.Length; m++) sets.Add(new List<string> { ids[i], ids[k], ids[m] });
                }
            }
            OwnDishDraft d = new OwnDishDraft { Cuisine = Catalog.Italian, Base = Catalog.Flatbread };
            foreach (OwnPart main in OwnDishCatalog.Mains)
                foreach (OwnStyle style in OwnDishCatalog.Styles)
                    foreach (List<string> set in sets)
                    {
                        d.Main = main.Id; d.Style = style.Id; d.Extras = set;
                        int v = OwnDishCatalog.TasteScore(d);
                        count++; low = Math.Min(low, v); high = Math.Max(high, v);
                    }
            Check("6.14: over every mix the score runs from 24 to 79", low == 24 && high == 79 && count == 184320, low + " to " + high + " over " + count);

            bool inside = true;
            int differ = 0;
            foreach (OwnDishDraft x in r)
                for (uint salt = 1; salt <= 50; salt++)
                {
                    int sec = OwnDishCatalog.Secret(salt, x);
                    inside &= sec >= -6 && sec <= 6;
                    if (sec != OwnDishCatalog.Secret(salt + 1000, x)) differ++;
                }
            Check("6.14: the secret part stays within 6 and another salt gives other numbers", inside && differ > 200, differ.ToString());
            OwnDishDraft turned = r[5].Copy(); turned.Extras.Reverse();
            Check("6.14: the order of the extras does not matter", OwnDishCatalog.Secret(7, turned) == OwnDishCatalog.Secret(7, r[5]) && turned.Key() == r[5].Key(), "");

            Simulation s = OdResto(61411);
            OwnDishPreview before = s.PreviewOwnDish(r[1]);
            uint dice = s.State.Rng.State;
            double cash = s.Cash;
            s.TestCook(r[1]);
            OwnDishPreview after = s.PreviewOwnDish(r[1]);
            Check("6.14: before a test cook a range, after it the number and a sentence", !before.Tested && before.High - before.Low == 12 && before.Sentence == ""
                && before.TasteText == "Taste: about " + before.Score + ", between " + before.Low + " and " + before.High
                && after.Tested && after.Low == after.Score && after.Sentence.Length > 0 && after.Score >= before.Low && after.Score <= before.High, before.TasteText + " / " + after.TasteText);
            Check("6.14: a test cook costs $40 and leaves the main dice alone", Near(cash - s.Cash, 40, 1e-9) && s.State.Rng.State == dice && s.State.OwnDishes.Salt != 0, F(cash - s.Cash));
            Simulation again = SiLoad(SiNow(s));
            Check("6.14: the tested recipe and its number survive a save", again.PreviewOwnDish(r[1]).Tested && again.PreviewOwnDish(r[1]).Score == after.Score, "");
            for (int i = 0; i < 20; i++) s.TestCook(OdR(Catalog.Italian, OwnDishCatalog.Bases[i % 4].Id, OwnDishCatalog.Mains[i % 15].Id, "grilled", OwnDishCatalog.Extras[i].Id));
            Check("6.14: the last 20 recipes are remembered", s.State.OwnDishes.Tested.Count == 20 && !s.PreviewOwnDish(r[1]).Tested, s.State.OwnDishes.Tested.Count.ToString());
        }

        // ------------------------------------------------------------------ refusals and places

        private static void CheckOwnDishRules()
        {
            Simulation s = OdResto(61421, "office", false);
            OwnDishDraft r = OdBowl();
            Func<string> add = () => s.AddOwnDishBlockReason(r, "Golden Bowl");
            s.State.ChaptersCompleted = 2;
            Check("6.14: finish Chapter 3 first", add() == "Finish Chapter 3 first." && s.OwnDishSlots == 0, add());
            string slots = "";
            foreach (int c in new[] { 3, 5, 6, 8 }) { s.State.ChaptersCompleted = c; slots += s.OwnDishSlots; }
            Check("6.14: 1, 2, 3 and 4 places at chapters 3, 5, 6 and 8", slots == "1234" && s.OwnDishSlotChapter(1) == 5 && s.OwnDishPlaces == 4, slots);
            s.State.ChaptersCompleted = 3;
            r.Base = null; Check("6.14: pick a base", add() == "Pick a base.", add());
            r = OdBowl(); r.Main = null; Check("6.14: pick a main", add() == "Pick a main ingredient.", add());
            r = OdBowl(); r.Extras = new List<string> { Catalog.Mango, Catalog.Mango };
            Check("6.14: extras must be different", add() == Simulation.OwnExtrasText, add());
            r = OdBowl(); r.Style = "stirfried";
            Check("6.14: you need the machine", add() == "You need a wok here." && s.OwnStyleOptions(r).First(x => x.Id == "stirfried").BlockReason == "You need a wok here.", add());
            Check("6.14: the hint when no wok, oven or tandoor", s.OwnDishMachineHint == "Buy a wok, oven or tandoor to cook more ways.", s.OwnDishMachineHint);
            IMachines(s, "oven");
            r = OdBowl(); r.Base = Catalog.Dough;
            Check("6.14: pizza dough has to be baked", add() == "Pizza dough has to be baked." && s.OwnDishMachineHint == null, add());
            r = OdBowl();
            s.State.ChaptersCompleted = 3;
            Simulation early = OdResto(61422);
            early.State.ChaptersCompleted = 0;
            OwnPartOption first = early.OwnMainOptions().Concat(early.OwnExtraOptions()).FirstOrDefault(x => x.BlockReason != null);
            Check("6.14: with no chapter done some parts have no supplier", first != null && first.BlockReason == "Nobody delivers " + first.Name.ToLowerInvariant() + " yet.", "");
            Check("6.14: test-cook it first", add() == "Test-cook it first.", add());
            double cash = s.State.Wallet.Cash;
            s.State.Wallet.Cash = 10;
            Check("6.14: a test cook needs $40", s.TestCookBlockReason(r) == "You need $40." && !s.TestCook(r), s.TestCookBlockReason(r));
            s.State.Wallet.Cash = cash;
            s.TestCook(r);
            foreach (string bad in new[] { "<b>", "Abcdefghijklmnopqrstuvwxy", "     ", "A", "Bowl!" })
                Check("6.14: the name '" + bad + "' is refused", s.AddOwnDishBlockReason(r, bad) == "Give it a name (2 to 24 letters).", s.AddOwnDishBlockReason(r, bad));
            Check("6.14: a built-in dish's name is taken", s.AddOwnDishBlockReason(r, "hot dog") == "Another dish has that name.", s.AddOwnDishBlockReason(r, "hot dog"));
            s.State.Wallet.Cash = 100;
            Check("6.14: adding needs $150", add() == "You need $150." && s.AddOwnDish(r, "Golden Bowl") == null, add());
            s.State.Wallet.Cash = cash;
            double eq = s.State.Ledger.Equipment;
            cash = s.Cash;
            OwnDish d = s.AddOwnDish(r, "  Tom's  Bowl & Co.  ");
            Check("6.14: adding costs $150 under Equipment; the name is trimmed", d != null && Near(cash - s.Cash, 150, 1e-9) && Near(s.State.Ledger.Equipment - eq, 150, 1e-9) && d.Name == "Tom's  Bowl & Co." && d.Id == "own_1", d == null ? add() : d.Name);
            Check("6.14: the places are used, with the next chapter", add() == "All your places for own dishes are used. The next one comes with Chapter 5.", add());
            s.State.ChaptersCompleted = 5;
            Check("6.14: the same name twice", s.AddOwnDishBlockReason(r, "tom's  bowl & co.") == "Another dish has that name.", s.AddOwnDishBlockReason(r, "tom's  bowl & co."));
            Check("6.14: rename is free and keeps the other names apart", s.RenameOwnDishBlockReason("own_1", "Hot dog") == "Another dish has that name." && s.RenameOwnDish("own_1", "Golden Bowl") && Catalog.Item("own_1").Name == "Golden Bowl", "");
            Check("6.14: the suggestion is style, main and base, and free", s.SuggestOwnDishName(OdR(Catalog.Italian, Catalog.Flatbread, Catalog.Lamb, "grilled")) == "Grilled lamb flatbread"
                && s.SuggestOwnDishName(OdR(Catalog.Italian, Catalog.GlassNoodles, Catalog.BulgogiBeef, "stirfried")).Length <= 24, s.SuggestOwnDishName(OdR(Catalog.Italian, Catalog.GlassNoodles, Catalog.BulgogiBeef, "stirfried")));
            s.State.ChaptersCompleted = 8;
            for (int i = 2; i <= 4; i++) OdMake(s, r, "Bowl " + i);
            Check("6.14: at four places no next chapter is named", add() == "All your places for own dishes are used.", add());
            Check("6.14: removing asks first", s.RemoveOwnDishQuestion("own_1") == "Remove Golden Bowl from your dishes?" && s.RemoveOwnDishBlockReason("own_9") == Simulation.OwnGoneText, s.RemoveOwnDishQuestion("own_1"));

            // change the recipe
            OwnDishDraft other = OdR(Catalog.Mexican, Catalog.Tortillas, Catalog.Chicken, "baked", Catalog.Corn);
            Check("6.14: a changed recipe needs its test cook", s.ChangeOwnDishBlockReason("own_1", other) == "Test-cook it first." && s.ChangeOwnDishBlockReason("own_1", r) == Simulation.OwnSameText, s.ChangeOwnDishBlockReason("own_1", other));
            s.TestCook(other);
            OwnDish one = s.FindOwnDish("own_1");
            one.Sold = 7; one.StarsSum = 8; one.StarsCount = 2;
            int made = one.MadeDay;
            s.SetPrice("own_1", 1000);
            cash = s.Cash;
            bool changed = s.ChangeOwnDish("own_1", other);
            MenuItemDef def = Catalog.Item("own_1");
            Check("6.14: changing costs $75, keeps name, sales, reviews and age, and takes the new fair price", changed && Near(cash - s.Cash, 75, 1e-9) && one.Name == "Golden Bowl" && one.Sold == 7 && one.StarsCount == 2 && one.MadeDay == made
                && def.Cuisine == Catalog.Mexican && def.Machine == "oven" && Near(s.State.Prices.Get("own_1"), def.DefaultPrice, 1e-9), F(s.State.Prices.Get("own_1")));
            double cost = new[] { Catalog.Tortillas, Catalog.Chicken, Catalog.Corn }.Sum(id => Catalog.Products.Where(p => p.ItemId == id).Min(p => p.PackPrice / p.Portions));
            double fair = Math.Floor((3.5 + 2.9 * cost) * (0.9 + one.Score / 500.0) * 4 + 0.5) / 4;
            Check("6.14: fair price from the cheapest packs and the score, limits a third and 2.5 times", Near(def.DefaultPrice, fair, 1e-9) && def.MinPrice >= fair / 3 - 1e-9 && def.MinPrice < fair / 3 + 0.25 && def.MaxPrice <= fair * 2.5 + 1e-9 && def.MaxPrice > fair * 2.5 - 0.25, F(def.DefaultPrice) + " want " + F(fair));

            Simulation box = Simulation.NewGame(61423, Modes.Sandbox, new ModeRules { AllUnlocked = true });
            Check("6.14: sandbox with everything unlocked has 4 places, and still only at a restaurant", box.OwnDishSlots == 4 && box.AddOwnDishBlockReason(r, "X Bowl") == "Only at a restaurant.", box.AddOwnDishBlockReason(r, "X Bowl"));
            Simulation ch = Ch(ChallengeCatalog.All[0].Id);
            Check("6.14: not in a challenge", ch.AddOwnDishBlockReason(r, "X Bowl") == "Not in a challenge." && ch.TestCookBlockReason(r) == "Not in a challenge.", ch.AddOwnDishBlockReason(r, "X Bowl"));

            // a full menu
            Simulation full = OdResto(61424);
            foreach (UpgradeDef u in Catalog.Upgrades) full.State.Owned.Add(u.Id);
            for (int i = 0; i < Catalog.Items.Length; i++) if (full.MenuCount > full.MenuSlots && Simulation.CanSwitchOff(Catalog.Items[i].Id)) full.SetOnMenu(Catalog.Items[i].Id, false);
            foreach (MenuItemDef m in Catalog.Items) if (full.MenuCount < full.MenuSlots && full.OwnsItem(m.Id) && full.SwitchedOff(m.Id)) full.SetOnMenu(m.Id, true);
            int count = full.MenuCount;
            OdMake(full, OdBowl(), "Golden Bowl");
            Check("6.14: on a full menu the dish starts off", count >= full.MenuSlots && full.SwitchedOff("own_1") && full.MenuCount == count, count + " / " + full.MenuSlots);
        }

        // ------------------------------------------------------------------ cooking and selling

        private static void CheckOwnDishOrders()
        {
            Simulation s = OdResto(61431);
            OwnDishDraft r = OdR(Catalog.Italian, Catalog.JasmineRice, Catalog.Lamb, "grilled", Catalog.Mango, Catalog.Vegetables);
            OwnDish d = OdMake(s, r, "Golden Bowl");
            ISupplies(s);
            Dictionary<string, int> before = Catalog.Ingredients.ToDictionary(i => i.Id, i => s.State.Stock.Qty(i.Id));
            Check("6.14: it is on sale and counts for its cuisine", s.Sellable("own_1") && s.Avail("own_1") == 400 && Catalog.CuisineOf("own_1") == Catalog.Italian && s.AvailableMains(Catalog.Italian).Any(x => x.Id == "own_1"), "");
            s.State.Ledger.StockUsedCost = 0;
            Guest g = OdOrder(s);
            bool once = Catalog.Ingredients.All(i => before[i.Id] - s.State.Stock.Qty(i.Id) == (r.Base == i.Id || r.Main == i.Id || r.Extras.Contains(i.Id) ? 1 : 0));
            Check("6.14: an order takes every part once and books its cost", g.Order.Dish == "own_1" && once && Near(s.State.Ledger.StockUsedCost, 4 * 0.5, 1e-9), F(s.State.Ledger.StockUsedCost));
            double bonus = Math.Max(-0.5, Math.Min(0.4, (d.Score - 60) / 70.0));
            Check("6.14: the dish's quality is the ingredients' plus its score bonus", Near(g.Quality, Math.Min(5, 4 + bonus), 1e-9), F(g.Quality) + " score " + d.Score);
            d.Score = 100;
            Check("6.14: the bonus is kept within -0.5 and +0.4, quality within 1 and 5", Near(s.OwnQuality("own_1", 4), 4.4, 1e-9) && Near(s.OwnQuality("own_1", 4.9), 5, 1e-9), "");
            d.Score = 0;
            Check("6.14: a bad recipe takes half a star, never under 1", Near(s.OwnQuality("own_1", 4), 3.5, 1e-9) && Near(s.OwnQuality("own_1", 1.2), 1, 1e-9) && Near(s.OwnQuality(Catalog.HotDog, 4), 4, 1e-9), "");

            d.MadeDay = s.Day - 20;
            double w0 = s.OwnWeight("own_1"); d.Score = 100; double w100 = s.OwnWeight("own_1");
            d.MadeDay = s.Day - 6; double fresh = s.OwnWeight("own_1"); d.MadeDay = s.Day - 7; double week = s.OwnWeight("own_1");
            Check("6.14: picked 0.7 to 1.4 times, 1.3 times more in its first 7 days", Near(w0, 0.7, 1e-9) && Near(w100, 1.4, 1e-9) && Near(fresh, 1.4 * 1.3, 1e-9) && Near(week, 1.4, 1e-9) && s.OwnWeight(Catalog.HotDog) == 1.0, F(w0) + " " + F(w100) + " " + F(fresh));

            double price = s.State.Prices.Get("own_1"), cash = s.Cash;
            double bill = s.Service.Charge(g);
            Check("6.14: the bill is your price", Near(bill, price, 1e-9) && Near(s.Cash - cash, price, 1e-9) && s.Stats.SoldByItem["own_1"] == 1 && s.Stats.CuisineSold[Catalog.Italian] == 1, F(bill) + " / " + F(price));
            g.Waited = 15;
            Check("6.14: the bubble and the comment use the name", g.Order.Text.Contains("Golden Bowl") && Feedback.Build(g, 5, 1.0).ToLowerInvariant().Contains("golden bowl"), g.Order.Text);

            Crew crew = s.CurrentCrew();
            string bad = "";
            foreach (OwnStyle st in OwnDishCatalog.Styles)
            {
                OwnDishDraft x = OdR(Catalog.Italian, Catalog.JasmineRice, Catalog.Lamb, st.Id, Catalog.Mango, Catalog.Vegetables);
                if (st.Id != r.Style) { s.TestCook(x); if (!s.ChangeOwnDish("own_1", x)) throw new Exception(s.ChangeOwnDishBlockReason("own_1", x)); }
                double factor = new Dictionary<string, double> { { "grilled", 1.1 }, { "fried", 1.0 }, { "stirfried", 1.0 }, { "baked", 1.8 }, { "steamed", 1.2 }, { "clayoven", 1.4 } }[st.Id] + 0.2;
                Employee who = st.Id == "fried" && crew.Fry != null ? crew.Fry : crew.Lead;
                double got = ServiceLine.PhaseSeconds(ServicePhase.Cook, new Order { Dish = "own_1" }, crew);
                double want = Math.Max(Balance.Service.MinCookSeconds, factor * ServiceLine.GrillSeconds(who.Cook) * who.CookMult);
                if (!Near(got, want, 1e-9) || Catalog.Item("own_1").Machine != st.Machine) bad += " " + st.Id + " " + F(got) + "/" + F(want);
                if (!Near(s.PreviewOwnDish(x).CookSeconds, factor * ServiceLine.GrillSeconds(crew.Lead.Cook) * crew.Lead.CookMult, 1e-9)) bad += " preview " + st.Id;
            }
            Check("6.14: cook time for each style, each extra 0.1 more", bad == "", bad);

            Simulation v = OdResto(61432);
            OdMake(v, OdR(Catalog.Indian, Catalog.JasmineRice, Catalog.Lentils, "grilled", Catalog.CoconutMilk), "Lentil Bowl");
            OdMake(v, OdR(Catalog.Italian, Catalog.Flatbread, Catalog.Mozzarella, "baked"), "White Flat");
            Check("6.14: lentils, rice and coconut milk is vegan and free of gluten", Simulation.FlagsOf("own_1") == FoodFlags.None && Simulation.Fits("own_1", Needs.Vegan) && Simulation.Fits("own_1", Needs.Gluten) && Catalog.Item("own_1").Vegetarian, Simulation.FlagsOf("own_1").ToString());
            Check("6.14: mozzarella is not for a milk allergy", !Simulation.Fits("own_2", Needs.Dairy) && Simulation.Fits("own_1", Needs.Dairy), "");
            OwnDishPreview p = v.PreviewOwnDish(OdR(Catalog.Indian, Catalog.JasmineRice, Catalog.Lentils, "grilled", Catalog.CoconutMilk));
            Check("6.14: the bench shows the diet words", string.Join(",", p.DietWords.ToArray()) == "Vegan,Gluten-free,Milk-free", string.Join(",", p.DietWords.ToArray()));
            OdMake(v, OdR(Catalog.Mexican, Catalog.Tortillas, Catalog.TacoMeat, "grilled"), "Hot Roll");
            Check("6.14: a spicy part makes a spicy dish", Catalog.Item("own_3").Spicy && !Catalog.Item("own_1").Spicy && v.SetSpice("own_3", SpiceLevel.Hot), "");

            Simulation m = OdResto(61433);
            OwnDishDraft mango = OdR(Catalog.Italian, Catalog.Flatbread, Catalog.Chicken, "grilled", Catalog.Mango);
            OdMake(m, mango, "Sunny Flat");
            ProductDef pack = Catalog.Products.First(x => x.ItemId == Catalog.Mango);
            Check("6.14: an ingredient only your dish uses can be ordered and says so", m.CanOrderProduct(pack) && Catalog.UsedByText(Catalog.Mango).Contains("Sunny Flat"), Catalog.UsedByText(Catalog.Mango));
            m.State.Truck.Model = Balance.Truck.Used;
            Check("6.14: never on the truck; it can go on the brand menu", m.TruckMenuReason("own_1") == "Only stand food goes on the truck." && !m.TruckSetMenu("own_1", true) && m.BrandDishes().Contains("own_1"), m.TruckMenuReason("own_1"));
        }

        // ------------------------------------------------------------------ a clean place

        private static void CheckOwnDishClean()
        {
            Simulation s = OdResto(61441);
            s.State.ChaptersCompleted = 3;
            OwnDish d = OdMake(s, OdBowl(), "Golden Bowl");
            OdDay(s);
            Check("6.14: a day sells it; report, totals and trends know it", s.LastReport.OwnDishes.Count == 1 && s.LastReport.OwnDishes[0].Sold == d.Sold && d.Sold > 0 && d.StarsCount > 0 && s.OwnDishSold(d) == d.Sold
                && s.LastReport.OwnDishes[0].Line == "Golden Bowl: " + d.Sold + " sold, " + s.LastReport.OwnDishes[0].Stars.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " stars."
                && s.State.Trends.Days.Last().Dishes["own_1"].Sold == d.Sold, s.LastReport.OwnDishes.Count == 0 ? "" : s.LastReport.OwnDishes[0].Line);

            s.SetPrice("own_1", 4);
            s.SetOnMenu("own_1", false);
            s.State.Owner.Skills.Add(OwnerCatalog.Chef5);
            s.State.Owner.Signature = "own_1";
            s.State.Franchise.Items.AddRange(new[] { Catalog.HotDog, "own_1" });
            s.State.Spice.Set("own_1", SpiceLevel.Hot);
            Site parked = new Site { Place = "park" };
            parked.Room.MenuOff = new List<string> { "own_1" };
            s.State.Sites.Parked.Add(parked);
            Check("6.14: (set up: price, switch, signature, franchise)", s.SwitchedOff("own_1") && Near(s.State.Prices.Get("own_1"), 4, 1e-9), "");
            s.RemoveOwnDish("own_1");
            Check("6.14: a removed dish is off the list and cannot be sold", s.OwnDishes.Count == 0 && !Catalog.Items.Any(x => x.Id == "own_1") && !s.OwnsItem("own_1") && !s.SetOnMenu("own_1", false), "");
            OwnDish next = OdMake(s, OdR(Catalog.Mexican, Catalog.Tortillas, Catalog.Chicken, "grilled"), "Second Try");
            Check("6.14: the next dish in that place starts clean", next.Id == "own_1" && !s.SwitchedOff("own_1") && Near(s.State.Prices.Get("own_1"), Pricing.Fair("own_1"), 1e-9) && s.State.Owner.Signature == ""
                && !s.State.Franchise.Items.Contains("own_1") && next.Sold == 0 && next.StarsCount == 0 && s.OwnDishSold(next) == 0 && s.SpiceOf("own_1") == SpiceLevel.Medium
                && parked.Room.MenuOff == null && s.State.Trends.Days.All(x => !x.Dishes.ContainsKey("own_1")),
                s.SwitchedOff("own_1") + " " + F(s.State.Prices.Get("own_1")) + "/" + F(Pricing.Fair("own_1")) + " '" + s.State.Owner.Signature + "' " + s.State.Franchise.Items.Count + " " + s.SpiceOf("own_1") + " " + (parked.Room.MenuOff == null));

            // a guest who already ordered
            Simulation g2 = OdResto(61442);
            g2.State.ChaptersCompleted = 3;
            OwnDish old = OdMake(g2, OdBowl(), "Golden Bowl");
            ISupplies(g2);
            Guest a = OdOrder(g2), b = OdOrder(g2);
            double price = g2.State.Prices.Get("own_1");
            g2.RemoveOwnDish("own_1");
            bool ok = a.Order.Text.Contains("Golden Bowl") && ServiceLine.PhaseSeconds(ServicePhase.Cook, a.Order, g2.CurrentCrew()) > 0.5 && a.Order.DishMachines().Count == 1;
            double bill = g2.Service.Charge(a);
            g2.Ai.Rate(a);
            Check("6.14: an order for a removed dish still cooks, pays and rates", ok && Near(bill, price, 1e-9) && !g2.Stats.SoldByItem.ContainsKey("own_1") && a.RatingGiven > 0, F(bill) + " / " + F(price));
            OwnDish newer = OdMake(g2, OdR(Catalog.Mexican, Catalog.Tortillas, Catalog.Chicken, "baked"), "Second Try");
            bill = g2.Service.Charge(b);
            g2.Ai.Rate(b);
            Check("6.14: the old order is not credited to the new dish", Near(bill, price, 1e-9) && !g2.Stats.SoldByItem.ContainsKey("own_1") && newer.StarsCount == 0 && b.Order.Text.Contains("Golden Bowl"), F(bill));

            Simulation live = OdResto(61443);
            live.State.ChaptersCompleted = 3;
            OdMake(live, OdBowl(), "Golden Bowl");
            ISupplies(live); SiStock(live);
            int seconds = 0;
            RunDay(live, x =>
            {
                if (x.PendingMoment != null) x.ChooseMoment(0);
                seconds++;
                if (seconds % 40 == 0 && x.OwnDishes.Count > 0) x.RemoveOwnDish("own_1");
                else if (seconds % 40 == 20 && x.OwnDishes.Count == 0) x.AddOwnDish(OdBowl(), "Golden Bowl");
            });
            Check("6.14: a day with the dish removed and made again finishes", live.Phase == DayPhase.Midnight && seconds > 80, seconds.ToString());
        }

        // ------------------------------------------------------------------ places

        private static void CheckOwnDishPlaces()
        {
            Simulation s = OdResto(61451);
            OwnDishDraft wok = OdR(Catalog.Italian, Catalog.EggNoodles, Catalog.Chicken, "stirfried");
            OdMake(s, wok, "Wok Noodles");
            SiStock(s); SiRun(s);
            for (int night = 0; s.EndLeaseReason() != null && night < 12; night++) { CNextDay(s); SiStock(s); SiRun(s); }
            s.State.Wallet.Cash = 20000;
            if (!s.EndLease()) throw new Exception("end lease: " + s.EndLeaseReason());
            CNextDay(s);
            Check("6.14: the dish stays yours at the stand but is not sold there", !s.AtRestaurant && s.OwnDishes.Count == 1 && !s.OwnsItem("own_1") && !s.Sellable("own_1"), "");
            SiStock(s); SiRun(s);
            s.State.Wallet.Cash = 20000;
            if (!s.RentRestaurant("park", false)) throw new Exception("rent: " + s.CityRentReason("park"));
            CNextDay(s);
            bool none = s.State.Furniture.MachineCount("wok") == 0;
            Check("6.14: a place without the machine cannot sell it", s.AtRestaurant && none && !s.OwnsItem("own_1"), "wok " + s.State.Furniture.MachineCount("wok"));
            if (none) IMachines(s, "wok");
            ISupplies(s);
            Check("6.14: with the machine it can again", s.OwnsItem("own_1") && s.Sellable("own_1"), "");
        }

        // ------------------------------------------------------------------ being talked about

        private static void CheckOwnDishTalk()
        {
            Simulation s = OdResto(61461);
            OwnDish d = OdMake(s, OdBowl(), "Golden Bowl");
            string got = "";
            foreach (int score in new[] { 44, 45, 69, 70, 80 }) { d.Score = score; got += score + ":" + s.OwnReviewLine() + " " + F(s.OwnCriticBonus()) + "|"; }
            const string never = "Whoever invented the Golden Bowl should apologise.", idea = "The Golden Bowl is an idea still looking for its shape.", go = "Do not miss the Golden Bowl, made nowhere else.";
            Check("6.14: the critic's sentence and score at 44, 45, 69, 70 and 80", got == "44:" + never + " -0.25|45:" + idea + " 0.00|69:" + idea + " 0.00|70:" + go + " 0.00|80:" + go + " 0.25|", got);
            s.SetOnMenu("own_1", false);
            Check("6.14: nothing about a dish that is not on sale", s.OwnReviewLine() == null && s.OwnCriticBonus() == 0, "");
            s.SetOnMenu("own_1", true);

            d.Score = 60;
            OdDay(s);
            int first = d.FirstSaleDay;
            Check("6.14: no story on the day of the first sale", first == s.LastReport.Day && !s.LastReport.News.Any(n => n.Headline.Contains("Golden Bowl")), "");
            CNextDay(s);
            d.Sold = 99;
            OdDay(s);
            Check("6.14: the paper names it the day after the first sale", s.LastReport.News.Any(n => n.Headline == "New on " + TrendBook.PlaceName("office") + ": Golden Bowl"), string.Join("|", s.LastReport.News.Select(n => n.Headline).ToArray()));
            Check("6.14: 100 sold gives Inventor", s.Progress.EarnedCount > 0 && s.LastReport.Achievements.Contains("inventor"), string.Join(",", s.LastReport.Achievements.ToArray()));
            CNextDay(s);
            d.Sold = 499;
            OdDay(s);
            bool story = s.LastReport.News.Any(n => n.Headline == "Golden Bowl: 500 sold and counting");
            Check("6.14: 500 sold is in the paper and the scrapbook", story && s.State.Scrapbook.Clips.Any(c => c.Headline == "Golden Bowl: 500 sold and counting"), "");
            CNextDay(s);
            OdDay(s);
            Check("6.14: ...once", !s.LastReport.News.Any(n => n.Headline.Contains("500 sold")), "");

            Regular reg = s.State.Regulars.All[0];
            CNextDay(s);
            int said = 0, orders = 120;
            ISupplies(s);
            for (int i = 0; i < orders; i++)
            {
                Guest g = OdOrder(s);
                g.Id = 1000 + i;
                g.Regular = reg;
                s.OwnRated(g, 5);
                if (g.Bubble == "That Golden Bowl? You made that up yourself? Wow.") said++;
            }
            Check("6.14: a regular says a line about one time in four", said > 15 && said < 50, said + " / " + orders);
        }

        // ------------------------------------------------------------------ saves

        private static void CheckOwnDishSaves()
        {
            Simulation s = OdResto(61471);
            OwnDish d = OdMake(s, OdBowl(), "Golden Bowl");
            OdDay(s);
            s.SetPrice("own_1", 9);
            CNextDay(s);
            string json = SiNow(s);
            Simulation b = SiLoad(json);
            OwnDish e = b.FindOwnDish("own_1");
            Check("6.14: a save round trip keeps the dish, its price and its numbers", e != null && e.Name == "Golden Bowl" && e.Score == d.Score && e.Sold == d.Sold && e.StarsCount == d.StarsCount && Near(e.StarsSum, d.StarsSum, 1e-9)
                && e.MadeDay == d.MadeDay && Near(b.State.Prices.Get("own_1"), 9, 1e-9) && b.State.Trends.Days.Last().Dishes.ContainsKey("own_1") && SiNow(b) == json, e == null ? "gone" : "");

            JObject root = JObject.Parse(json);
            JObject st = (JObject)root["state"];
            JArray dishes = (JArray)st["ownDishes"]["dishes"];
            JObject good = (JObject)dishes[0];
            Action<string, Action<JObject>, int> twin = (name, change, slot) => { JObject x = (JObject)good.DeepClone(); x["slot"] = slot; x["name"] = name; change(x); dishes.Add(x); };
            twin("No such part", x => x["main"] = "unobtainium", 2);
            twin("Same place", x => { }, 1);
            twin("<b>Golden Bowl</b> and much more besides", x => { x["sold"] = -5; x["starsSum"] = double.NaN; x["starsCount"] = 3; x["score"] = 999; }, 3);
            twin("golden bowl", x => { }, 4);
            dishes.Add("rubbish");
            Simulation c = SiLoad(root.ToString());
            OwnDish three = c.FindOwnDish("own_3"), four = c.FindOwnDish("own_4");
            Check("6.14: broken dishes are dropped, names and numbers fixed", c.OwnDishes.Count == 3 && c.FindOwnDish("own_2") == null && c.FindOwnDish("own_1").Name == "Golden Bowl"
                && three.Name.Length <= 24 && !three.Name.Contains("<") && three.Sold == 0 && three.StarsSum == 0 && three.Score == d.Score && four.Name != "golden bowl" && four.Name.Length > 1,
                c.OwnDishes.Count + " " + (three == null ? "" : three.Name) + " / " + (four == null ? "" : four.Name));

            // the block is gone (or nonsense) but prices, switches and the signature still name the dish
            foreach (JToken block in new JToken[] { null, "nonsense" })
            {
                JObject r2 = JObject.Parse(json);
                JObject s2 = (JObject)r2["state"];
                if (block == null) s2.Remove("ownDishes"); else s2["ownDishes"] = block;
                s2["menuOff"] = new JArray("own_1");
                Simulation n = SiLoad(r2.ToString());
                string after = SiNow(n);
                SiRun(n);
                Check("6.14: leftovers of a missing dish are ignored (" + (block == null ? "no block" : "broken block") + ")", n.OwnDishes.Count == 0 && !after.Contains("own_1") && n.Phase == DayPhase.Midnight, "");
            }
        }
    }
}
