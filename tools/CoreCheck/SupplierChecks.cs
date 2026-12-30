using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Cafe.Core;
using Newtonsoft.Json.Linq;

namespace CoreCheck
{
    /// <summary>Checks for step 1.1 (new suppliers, extras, coffee / iced coffee / hot cocoa). See docs/specs/1.1-new-suppliers.md section 6.</summary>
    internal static partial class Program
    {
        /// <summary>What one served guest looked like at the moment they paid.</summary>
        private sealed class Served1
        {
            public double Quality, Bill;
            public string Drink;
            public bool Dog, Burger, Fries, Chili, Loaded, DogPre, BurgerPre, FriesPre, DrinkSub;
            public int Foods;
        }

        private static FieldInfo _fQuality, _fOrder, _fDrinkSub;

        /// <summary>Record every guest who is served (reads the internal order of the guest by reflection, like GetStore does).</summary>
        private static List<Served1> WatchServed(Simulation sim)
        {
            if (_fQuality == null)
            {
                BindingFlags f = BindingFlags.NonPublic | BindingFlags.Instance;
                _fQuality = typeof(Guest).GetField("Quality", f);
                _fOrder = typeof(Guest).GetField("Order", f);
                _fDrinkSub = typeof(Guest).GetField("DrinkSub", f);
            }
            List<Served1> list = new List<Served1>();
            sim.Events.Served += delegate (Guest g, double bill)
            {
                Order o = (Order)_fOrder.GetValue(g);
                list.Add(new Served1
                {
                    Quality = (double)_fQuality.GetValue(g), Bill = bill, Drink = o.Drink,
                    Dog = o.Dog, Burger = o.Burger, Fries = o.Fries, Chili = o.Chili, Loaded = o.Loaded,
                    DogPre = o.DogPre, BurgerPre = o.BurgerPre, FriesPre = o.FriesPre,
                    DrinkSub = (bool)_fDrinkSub.GetValue(g), Foods = o.FoodCount
                });
            };
            return list;
        }

        private static int ExtrasUsedToday(Simulation sim, string id)
        {
            int n;
            sim.Stats.ExtrasUsed.TryGetValue(id, out n);
            return n;
        }

        private static int SoldToday(Simulation sim, string id)
        {
            int n;
            sim.Stats.SoldByItem.TryGetValue(id, out n);
            return n;
        }

        private static void CheckSuppliers()
        {
            CheckSupplierUnlocks();
            CheckSupplierOrdering();
            CheckSupplierUpgrades();
            CheckExtrasQuality();
            CheckNewDrinkRules();
            CheckNewDrinkFlow();
            CheckSupplierNews();
            CheckSupplierSaves();
            CheckSupplierBot();
        }

        // ------------------------------------------------------------------ unlocks and ordering

        private static void CheckSupplierUnlocks()
        {
            Check("Twenty-four suppliers (five of them in the cities, step 9.2): four open at the start, then bakery (ch 1), dairy (ch 2), roaster (ch 3), seasonal market (ch 4, step 1.2), Cash & Carry (step 3.6), Italian deli and Mercado (step 3.7), Sari-sari grocer (menu pack 2), Asian grocer (menu pack 3), Korean market (menu pack 4), Spice merchant (menu pack 5), Brewery and Fishmonger (step 4.8), Specialty importer (step 5.2), Mediterranean importer (menu pack 8)",
                Catalog.Suppliers.Length == 24 && Catalog.Supplier("medit").UnlockChapters == 3 && Catalog.Supplier("import").UnlockChapters == 5 && Catalog.Supplier("brewery").UnlockChapters == 4 && Catalog.Supplier("fish").UnlockChapters == 4 && Catalog.Supplier("spice").UnlockChapters == 3 && Catalog.Supplier("korean").UnlockChapters == 3 && Catalog.Supplier("asian").UnlockChapters == 3 && Catalog.Supplier("sarisari").UnlockChapters == 3 && Catalog.Supplier("deli").UnlockChapters == 3 && Catalog.Supplier("mercado").UnlockChapters == 3 && Catalog.Supplier("market").UnlockChapters == 4 && Catalog.Supplier("bulk").UnlockChapters == 0 && Catalog.Supplier("butcher").UnlockChapters == 0
                && Catalog.Supplier("corner").UnlockChapters == 0 && Catalog.Supplier("farm").UnlockChapters == 0
                && Catalog.Supplier("bakery").UnlockChapters == 1 && Catalog.Supplier("dairy").UnlockChapters == 2 && Catalog.Supplier("roaster").UnlockChapters == 3, "");

            bool allOk = true;
            StringBuilder sb = new StringBuilder();
            string[] ids = { "bulk", "butcher", "corner", "farm", "bakery", "dairy", "roaster" };
            for (int ch = 0; ch <= 3; ch++)
            {
                Simulation sim = FreshSim(5100 + (uint)ch);
                sim.State.ChaptersCompleted = ch;
                for (int i = 0; i < ids.Length; i++)
                {
                    bool want = i < 4 || (i - 3) <= ch;
                    if (sim.SupplierUnlocked(ids[i]) != want) { allOk = false; sb.Append("ch" + ch + " " + ids[i] + " "); }
                    if ((sim.SupplierLockedReason(ids[i]) == null) != want) { allOk = false; sb.Append("reason ch" + ch + " " + ids[i] + " "); }
                }
            }
            Check("Suppliers open by chapters completed (0, 1, 2, 3)", allOk, sb.ToString());

            Simulation s0 = FreshSim(5104);
            Check("Locked supplier text reads 'Unlocks at: Chapter 2 done'", s0.SupplierLockedReason("dairy") == "Unlocks at: Chapter 2 done" && s0.SupplierLockedReason("bakery") == "Unlocks at: Chapter 1 done", s0.SupplierLockedReason("dairy"));

            bool every = true;
            for (int i = 0; i < Catalog.Products.Length; i++) if (Catalog.Supplier(Catalog.Products[i].SupplierId) == null || Catalog.Supplier(Catalog.Products[i].SupplierId).Name != Catalog.Products[i].Supplier) every = false;
            Check("Every product has a supplier id that matches its display name", every, "");

            ProductDef buns = Catalog.Product("bakery_buns"), cheese = Catalog.Product("dairy_cheese"), cocoa = Catalog.Product("dairy_cocoa"), beans = Catalog.Product("roaster_beans"), cold = Catalog.Product("roaster_coldbrew");
            Check("New products: buns 20/$6 q5, cheese 30/$15 q4, cocoa 20/$12 q4, beans 30/$18 q4, cold brew 20/$20 q5",
                buns.Portions == 20 && buns.PackPrice == 6 && buns.Quality == 5 && cheese.Portions == 30 && cheese.PackPrice == 15 && cheese.Quality == 4
                && cocoa.Portions == 20 && cocoa.PackPrice == 12 && cocoa.Quality == 4 && beans.Portions == 30 && beans.PackPrice == 18 && beans.Quality == 4
                && cold.Portions == 20 && cold.PackPrice == 20 && cold.Quality == 5, "");
            Check("New items: hot cocoa $3.00, coffee $3.00, iced coffee $4.00, all drinks, with their upgrades",
                Near(Pricing.Fair(Catalog.Cocoa), 3.0, 1e-9) && Near(Pricing.Fair(Catalog.Coffee), 3.0, 1e-9) && Near(Pricing.Fair(Catalog.IcedCoffee), 4.0, 1e-9)
                && Catalog.Item(Catalog.Cocoa).IsDrink && Catalog.Item(Catalog.Coffee).IsDrink && Catalog.Item(Catalog.IcedCoffee).IsDrink
                && Catalog.Item(Catalog.Cocoa).RequiresUpgrade == Catalog.UpCocoaPot && Catalog.Item(Catalog.Coffee).RequiresUpgrade == Catalog.UpEspresso && Catalog.Item(Catalog.IcedCoffee).RequiresUpgrade == Catalog.UpEspresso, "");
            Check("Extras are not menu items and have no rush delivery",
                Catalog.IsExtra(Catalog.Buns) && Catalog.IsExtra(Catalog.Cheese) && Catalog.Item(Catalog.Buns) == null && Catalog.RushFor(Catalog.Buns) == null && Catalog.RushFor(Catalog.Cheese) == null
                && Catalog.RushFor(Catalog.Cocoa).Portions == 10 && Catalog.RushFor(Catalog.Coffee).Portions == 12 && Catalog.RushFor(Catalog.IcedCoffee).Price == 14, "");
        }

        private static void CheckSupplierOrdering()
        {
            Simulation sim = FreshSim(5110);
            RunDay(sim, null);   // midnight
            sim.SetPacks("bakery_buns", 2);
            sim.SetPacks("dairy_cheese", 2);
            bool inList = false;
            List<ProductDef> orderable = sim.OrderableProducts();
            for (int i = 0; i < orderable.Count; i++) if (orderable[i].SupplierId == "bakery" || orderable[i].SupplierId == "dairy" || orderable[i].SupplierId == "roaster") inList = true;
            Check("Chapter 0: SetPacks refuses buns and cheese, and they are not orderable", sim.PacksOrdered("bakery_buns") == 0 && sim.PacksOrdered("dairy_cheese") == 0 && !inList, "");
            List<RestockRow> rows = sim.AllProductsForRestock();
            RestockRow bunsRow = null, cheeseRow = null, cocoaRow = null;
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i].Product.Id == "bakery_buns") bunsRow = rows[i];
                if (rows[i].Product.Id == "dairy_cheese") cheeseRow = rows[i];
                if (rows[i].Product.Id == "dairy_cocoa") cocoaRow = rows[i];
            }
            Check("Restock list shows locked extras with a reason, and hides products for items you do not have",
                bunsRow != null && bunsRow.Locked == "Unlocks at: Chapter 1 done" && cheeseRow != null && cheeseRow.Locked == "Unlocks at: Chapter 2 done" && cocoaRow == null, "");
            bool openRowsFree = true;
            for (int i = 0; i < rows.Count; i++) if (rows[i].Product.SupplierId == "bulk" && rows[i].Locked != null) openRowsFree = false;
            Check("Open suppliers' rows have no lock reason", openRowsFree, "");

            sim.State.ChaptersCompleted = 1;
            sim.SetPacks("bakery_buns", 2);
            sim.SetPacks("dairy_cheese", 2);
            Check("Chapter 1: buns can be ordered, cheese still cannot", sim.PacksOrdered("bakery_buns") == 2 && sim.PacksOrdered("dairy_cheese") == 0 && sim.OrderableProducts().Contains(Catalog.Product("bakery_buns")), "");
            double cash = sim.Cash;
            double total = sim.OrderTotal();
            sim.StartNextDay();
            Check("Ordered buns arrive next morning: 40 portions at quality 5, paid", sim.State.Stock.Qty(Catalog.Buns) == 40 && Near(sim.State.Stock.AvgQuality(Catalog.Buns), 5.0, 1e-9)
                && Near(sim.State.Stock.AvgCost(Catalog.Buns), 0.30, 1e-9) && Near(cash - sim.Cash, total, 1e-9), sim.State.Stock.Qty(Catalog.Buns) + " buns");

            // cocoa and beans: need the item too
            Simulation s2 = FreshSim(5111);
            RunDay(s2, null);
            s2.State.ChaptersCompleted = 3;
            s2.SetPacks("dairy_cocoa", 1);
            s2.SetPacks("roaster_beans", 1);
            Check("Cocoa and beans cannot be ordered before you own the cocoa pot / espresso machine, even when the supplier is open", s2.PacksOrdered("dairy_cocoa") == 0 && s2.PacksOrdered("roaster_beans") == 0, "");
            s2.State.Owned.Add(Catalog.UpCocoaPot);
            s2.SetPacks("dairy_cocoa", 1);
            s2.State.Owned.Add(Catalog.UpEspresso);
            s2.SetPacks("roaster_beans", 1);
            s2.SetPacks("roaster_coldbrew", 1);
            Check("Once owned and unlocked they can", s2.PacksOrdered("dairy_cocoa") == 1 && s2.PacksOrdered("roaster_beans") == 1 && s2.PacksOrdered("roaster_coldbrew") == 1, "");

            // reorder last cannot sneak a locked product back in
            Simulation s3 = FreshSim(5112);
            RunDay(s3, null);
            s3.State.LastOrder["bakery_buns"] = 3;
            s3.ReorderLast();
            Check("Reorder last skips a product whose supplier is closed", s3.PacksOrdered("bakery_buns") == 0, "");

            // pending order on load: locked supplier dropped
            SaveService svc = new SaveService(new MemorySaveStore(), delegate { return "2026-12-07T10:00:00Z"; });
            string json = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":3,\"cash\":300,\"chaptersCompleted\":1,\"pendingOrder\":{\"roaster_beans\":2,\"bakery_buns\":1,\"bulk_hotdog\":1},\"lastOrder\":{\"dairy_cheese\":1}}}";
            Simulation loaded = Simulation.FromSave(svc.FromJson(json).State);
            Check("Load drops pending order lines from a supplier that is still closed (and keeps the open ones)",
                loaded.PacksOrdered("roaster_beans") == 0 && loaded.PacksOrdered("bakery_buns") == 1 && loaded.PacksOrdered("bulk_hotdog") == 1 && !loaded.State.LastOrder.ContainsKey("dairy_cheese"), "");
        }

        // ------------------------------------------------------------------ cocoa pot and espresso machine

        private static void CheckSupplierUpgrades()
        {
            Simulation sim = FreshSim(5120);
            sim.State.Wallet.Cash = 5000;
            string r1 = sim.BuyBlockReason(Catalog.UpCocoaPot);
            string r2 = sim.BuyBlockReason(Catalog.UpEspresso);
            Check("Cocoa pot is blocked before Chapter 2 with a clear reason", r1 == "Needs the Dairy co-op (Chapter 2 done)." && !sim.BuyUpgrade(Catalog.UpCocoaPot) && !sim.Owns(Catalog.UpCocoaPot), r1);
            Check("Espresso machine is blocked before Chapter 3 with a clear reason", r2 == "Needs the Coffee roaster (Chapter 3 done)." && !sim.BuyUpgrade(Catalog.UpEspresso) && !sim.Owns(Catalog.UpEspresso), r2);

            sim.State.ChaptersCompleted = 2;
            Check("Chapter 2 opens the cocoa pot but not the espresso machine", sim.BuyBlockReason(Catalog.UpCocoaPot) == null && sim.BuyBlockReason(Catalog.UpEspresso) != null, "");
            double cash = sim.Cash;
            Check("Buying the cocoa pot costs $120 and puts 10 cups (q4, worth $6) on the shelf",
                sim.BuyUpgrade(Catalog.UpCocoaPot) && Near(cash - sim.Cash, 120, 1e-9) && sim.State.Stock.Qty(Catalog.Cocoa) == 10 && Near(sim.State.Stock.AvgQuality(Catalog.Cocoa), 4.0, 1e-9) && Near(sim.State.Stock.AvgCost(Catalog.Cocoa) * 10, 6.0, 1e-9)
                && sim.OwnsItem(Catalog.Cocoa) && !sim.OwnsItem(Catalog.Coffee), "");
            sim.State.ChaptersCompleted = 3;
            cash = sim.Cash;
            Check("Buying the espresso machine costs $900 and puts 10 coffees (q4, worth $6) on the shelf, and opens coffee and iced coffee",
                sim.BuyUpgrade(Catalog.UpEspresso) && Near(cash - sim.Cash, 900, 1e-9) && sim.State.Stock.Qty(Catalog.Coffee) == 10 && Near(sim.State.Stock.AvgQuality(Catalog.Coffee), 4.0, 1e-9)
                && Near(sim.State.Stock.AvgCost(Catalog.Coffee) * 10, 6.0, 1e-9) && sim.OwnsItem(Catalog.Coffee) && sim.OwnsItem(Catalog.IcedCoffee) && sim.State.Stock.Qty(Catalog.IcedCoffee) == 0, "");
            Check("New drinks get prices that can be set, and rush deliveries open for them",
                sim.RushBlockReason(Catalog.Coffee) == null && sim.RushBlockReason(Catalog.Cocoa) == null && sim.RushBlockReason(Catalog.IcedCoffee) == null
                && sim.RushBuy(Catalog.Coffee) && sim.RushSecondsLeft(Catalog.Coffee) > 0, "");
            sim.SetPrice(Catalog.Coffee, 3.5);
            Check("Coffee price changes in $0.25 steps", Near(sim.State.Prices.Get(Catalog.Coffee), 3.5, 1e-9), "");
            Simulation none = FreshSim(5121);
            none.SetPrice(Catalog.Coffee, 6);
            Check("Cannot price a drink you do not have", Near(none.State.Prices.Get(Catalog.Coffee), 3.0, 1e-9) && none.RushBlockReason(Catalog.Coffee) != null, "");

            // "Fully equipped" keeps its meaning; variety counts the new items
            Simulation ach = FreshSim(5122);
            ach.State.Owned.Add(Catalog.UpSign); ach.State.Owned.Add(Catalog.UpTable); ach.State.Owned.Add(Catalog.UpFryer); ach.State.Owned.Add(Catalog.UpBurger);
            ach.CheckProgressNow();
            bool before = ach.State.Progress.Earned("spender");
            ach.State.Owned.Add(Catalog.UpLemonade);
            ach.CheckProgressNow();
            Check("'Fully equipped' still needs exactly sign, table, fryer, burger and lemonade", !before && ach.State.Progress.Earned("spender"), "");
            Simulation vs = FreshSim(5123);
            double a0 = vs.MyAppeal(true);
            vs.State.Owned.Add(Catalog.UpCocoaPot);
            double a1 = vs.MyAppeal(true);
            vs.State.Owned.Add(Catalog.UpEspresso);
            double a2 = vs.MyAppeal(true);
            Check("Cocoa pot and espresso each add one item to the rival-appeal variety count", Near(a1 - a0, Balance.Rival.ExtraItemBonus, 1e-9) && Near(a2 - a1, Balance.Rival.ExtraItemBonus, 1e-9), F(a1 - a0) + " " + F(a2 - a1));
        }

        // ------------------------------------------------------------------ buns and cheese

        private static void CheckExtrasQuality()
        {
            // buns, cooked to order, hot dogs only
            Simulation a = FreshSim(5130);
            a.State.Stock.Receive(Catalog.HotDog, 100, 3.0, 125);
            a.State.Stock.Receive(Catalog.Buns, 200, 5.0, 60);
            int bunsBefore = a.State.Stock.Qty(Catalog.Buns);
            List<Served1> sa = WatchServed(a);
            RunDay(a, null);
            bool allQ = sa.Count > 5;
            int dogs = 0;
            for (int i = 0; i < sa.Count; i++) { if (!sa[i].Dog || sa[i].Chili) continue; dogs++; if (!Near(sa[i].Quality, 3.5, 1e-9)) allQ = false; }
            int used = ExtrasUsedToday(a, Catalog.Buns);
            Check("Buns: every cooked-to-order hot dog is +0.5 quality (3.0 -> 3.5)", allQ && dogs == sa.Count, sa.Count + " served");
            Check("Buns are used up one per hot dog and counted for the report", used == dogs && bunsBefore - a.State.Stock.Qty(Catalog.Buns) == used && a.LastReport.ExtrasUsed[Catalog.Buns] == used, used + " used");

            // burgers too
            Simulation b = FreshSim(5131);
            b.State.Owned.Add(Catalog.UpBurger);
            b.State.Stock.Receive(Catalog.Burger, 60, 3.0, 36);
            b.State.Stock.Receive(Catalog.HotDog, 60, 3.0, 75);
            b.State.Stock.Receive(Catalog.Buns, 200, 5.0, 60);
            List<Served1> sb2 = WatchServed(b);
            RunDay(b, null);
            int burgers = 0; bool burgerQ = true, dogQ = true, any = false;
            for (int i = 0; i < sb2.Count; i++)
            {
                any = true;
                if (sb2[i].Burger) { burgers++; if (!Near(sb2[i].Quality, 3.5, 1e-9)) burgerQ = false; }
                else if (sb2[i].Dog && !Near(sb2[i].Quality, 3.5, 1e-9)) dogQ = false;
            }
            Check("Buns: burgers get +0.5 too (and hot dogs in the same day)", any && burgers > 2 && burgerQ && dogQ && ExtrasUsedToday(b, Catalog.Buns) == sb2.Count, burgers + " burgers of " + sb2.Count);

            // cap at 5
            Simulation cap = FreshSim(5132);
            cap.State.Stock.Receive(Catalog.HotDog, 100, 4.8, 125);
            cap.State.Stock.Get(Catalog.HotDog).AvgQuality = 4.8;
            cap.State.Stock.Receive(Catalog.Buns, 200, 5.0, 60);
            List<Served1> sc = WatchServed(cap);
            RunDay(cap, null);
            bool capOk = sc.Count > 5;
            for (int i = 0; i < sc.Count; i++) if (!Near(sc[i].Quality, 5.0, 1e-9)) capOk = false;
            Check("Buns: quality never goes above 5 (4.8 + 0.5 = 5.0)", capOk, sc.Count > 0 ? F(sc[0].Quality) : "no guests");

            // no buns: same as before
            Simulation nb = FreshSim(5133);
            nb.State.Stock.Receive(Catalog.HotDog, 100, 3.0, 125);
            List<Served1> sn = WatchServed(nb);
            RunDay(nb, null);
            bool plain = sn.Count > 5;
            for (int i = 0; i < sn.Count; i++) if (!Near(sn[i].Quality, 3.0, 1e-9)) plain = false;
            Check("No buns in stock: quality is exactly what it was, nothing counted as used", plain && nb.Stats.ExtrasUsed.Count == 0 && nb.LastReport.ExtrasUsed.Count == 0, "");

            // buns run out part way: the rest are plain
            Simulation few = FreshSim(5134);
            few.State.Stock.Receive(Catalog.HotDog, 100, 3.0, 125);
            few.State.Stock.Receive(Catalog.Buns, 4, 5.0, 1.2);
            List<Served1> sf = WatchServed(few);
            RunDay(few, null);
            int plus = 0, minus = 0;
            for (int i = 0; i < sf.Count; i++) { if (Near(sf[i].Quality, 3.5, 1e-9)) plus++; else if (Near(sf[i].Quality, 3.0, 1e-9)) minus++; }
            Check("Only as many portions as there are buns get the bonus", plus == 4 && minus == sf.Count - 4 && few.State.Stock.Qty(Catalog.Buns) == 0, plus + " with buns, " + minus + " without");

            // prepped into the warmer
            Simulation p = FreshSim(5135);
            p.SetPrepAhead(Catalog.HotDog, true);
            p.SetPrepTarget(Catalog.HotDog, 3);
            p.State.Stock.Receive(Catalog.Buns, 20, 5.0, 6);
            double avgBunCost = p.State.Stock.AvgCost(Catalog.Buns);
            double costBefore = p.State.Ledger.StockUsedCost;
            int guard = 0;
            while (p.Warmer.Get(Catalog.HotDog).Count < 2 && guard++ < 3000) p.Tick(0.1);
            Tray tray = p.Warmer.Get(Catalog.HotDog);
            bool prepQ = tray.Count >= 2;
            double dogCost = p.State.Stock.AvgCost(Catalog.HotDog);
            for (int i = 0; i < tray.Count; i++) if (!Near(tray.Items[i].Quality, 3.5, 1e-9) || !Near(tray.Items[i].Cost, dogCost + avgBunCost, 1e-9)) prepQ = false;
            Check("Buns: hot dogs prepped into the warmer are 3.5 quality and carry the bun's cost", prepQ, tray.Count + " in the warmer");
            int prepUsed = ExtrasUsedToday(p, Catalog.Buns);
            Check("Buns: prepping used one bun per portion made", prepUsed >= tray.Count && 20 - p.State.Stock.Qty(Catalog.Buns) == prepUsed, prepUsed + " used, " + tray.Count + " in the warmer");
            Check("Buns: the bun's cost is in 'stock used' together with the hot dog's", p.State.Ledger.StockUsedCost - costBefore >= prepUsed * (dogCost + avgBunCost) - 1e-6, F(p.State.Ledger.StockUsedCost - costBefore));

            // cheese on fries, cooked to order (only fries in stock)
            Simulation f = FreshSim(5136);
            f.State.Owned.Add(Catalog.UpFryer);
            f.State.Stock.Get(Catalog.HotDog).Qty = 0;
            f.State.Stock.Receive(Catalog.Fries, 60, 3.0, 30);
            f.State.Stock.Receive(Catalog.Cheese, 100, 4.0, 30);
            List<Served1> sfr = WatchServed(f);
            RunDay(f, null);
            bool friesQ = sfr.Count > 5;
            for (int i = 0; i < sfr.Count; i++) if (!sfr[i].Fries || sfr[i].Foods != 1 || !Near(sfr[i].Quality, 3.5, 1e-9)) friesQ = false;
            Check("Cheese: fries are +0.5 quality and one slice is used per portion", friesQ && ExtrasUsedToday(f, Catalog.Cheese) == sfr.Count && 100 - f.State.Stock.Qty(Catalog.Cheese) == sfr.Count, sfr.Count + " fries");

            // cheese does not touch hot dogs, buns do not touch fries
            Simulation x = FreshSim(5137);
            x.State.Stock.Receive(Catalog.Cheese, 50, 4.0, 15);
            List<Served1> sx = WatchServed(x);
            RunDay(x, null);
            bool untouched = sx.Count > 5;
            for (int i = 0; i < sx.Count; i++) if (!Near(sx[i].Quality, 3.0, 1e-9)) untouched = false;
            Check("Cheese does not improve hot dogs", untouched && ExtrasUsedToday(x, Catalog.Cheese) == 0 && x.State.Stock.Qty(Catalog.Cheese) == 50, "");

            // cheese on prepped fries
            Simulation pf = FreshSim(5138);
            pf.State.Owned.Add(Catalog.UpFryer);
            pf.State.Stock.Receive(Catalog.Fries, 20, 3.0, 10);
            pf.State.Stock.Receive(Catalog.Cheese, 20, 4.0, 6);
            pf.SetPrepAhead(Catalog.Fries, true);
            pf.SetPrepAhead(Catalog.HotDog, false);
            guard = 0;
            while (pf.Warmer.Get(Catalog.Fries).Count < 2 && guard++ < 3000) pf.Tick(0.1);
            Tray ft = pf.Warmer.Get(Catalog.Fries);
            bool pfOk = ft.Count >= 2;
            for (int i = 0; i < ft.Count; i++) if (!Near(ft.Items[i].Quality, 3.5, 1e-9)) pfOk = false;
            Check("Cheese: prepped fries are 3.5 quality too", pfOk && ExtrasUsedToday(pf, Catalog.Cheese) >= ft.Count, ft.Count + " in the warmer");

            // day-old specials: +0.5 on the 3.8 with cheese
            Simulation sp = FreshSim(5139);
            sp.State.Stock.Receive(Catalog.HotDog, 60, 3.0, 75);
            sp.State.Stock.Receive(Catalog.Cheese, 100, 4.0, 30);
            sp.Specials.Dog = 20;
            sp.Specials.DogCost = 1.0;
            List<Served1> ss = WatchServed(sp);
            RunDay(sp, null);
            int chili = 0; bool chiliQ = true;
            for (int i = 0; i < ss.Count; i++) if (ss[i].Chili) { chili++; if (!Near(ss[i].Quality, 4.3, 1e-9)) chiliQ = false; }
            Check("Cheese: each chili dog special is 4.3 instead of 3.8, one slice each", chili >= 2 && chiliQ && ExtrasUsedToday(sp, Catalog.Cheese) == chili && chili == sp.Stats.SpecialsSold, chili + " chili dogs");

            Simulation sp2 = FreshSim(5140);
            sp2.State.Stock.Receive(Catalog.HotDog, 60, 3.0, 75);
            sp2.Specials.Dog = 20;
            List<Served1> ss2 = WatchServed(sp2);
            RunDay(sp2, null);
            bool chili38 = true; int c2 = 0;
            for (int i = 0; i < ss2.Count; i++) if (ss2[i].Chili) { c2++; if (!Near(ss2[i].Quality, Balance.Specials.Quality, 1e-9)) chili38 = false; }
            Check("No cheese: specials stay at 3.8", c2 >= 2 && chili38 && sp2.Stats.ExtrasUsed.Count == 0, c2 + " chili dogs");

            Simulation lf = FreshSim(5145);
            lf.State.Owned.Add(Catalog.UpFryer);
            lf.State.Stock.Receive(Catalog.HotDog, 60, 3.0, 75);
            lf.State.Stock.Receive(Catalog.Fries, 60, 3.0, 30);
            lf.State.Stock.Receive(Catalog.Cheese, 200, 4.0, 60);
            lf.Specials.Fries = 30;
            lf.Specials.FriesCost = 0.5;
            List<Served1> sl = WatchServed(lf);
            RunDay(lf, null);
            int loadedOnly = 0; bool loadedQ = true;
            for (int i = 0; i < sl.Count; i++) if (sl[i].Loaded && !sl[i].Dog && !sl[i].Burger) { loadedOnly++; if (!Near(sl[i].Quality, 4.3, 1e-9)) loadedQ = false; }
            Check("Cheese: loaded fries specials are 4.3 too", loadedOnly >= 1 && loadedQ, loadedOnly + " loaded fries on their own");
        }

        // ------------------------------------------------------------------ the new drinks

        private static void CheckNewDrinkRules()
        {
            Check("Drink numbers: coffee, iced coffee and hot cocoa shares by band are the spec's",
                Balance.Drinks.CoffeeShare[0] == 0.40 && Balance.Drinks.CoffeeShare[1] == 0.15 && Balance.Drinks.CoffeeShare[2] == 0.20 && Balance.Drinks.CoffeeShare[3] == 0.10 && Balance.Drinks.CoffeeShare[4] == 0.15
                && Balance.Drinks.IcedCoffeeShare[0] == 0.05 && Balance.Drinks.IcedCoffeeShare[1] == 0.12 && Balance.Drinks.IcedCoffeeShare[2] == 0.15 && Balance.Drinks.IcedCoffeeShare[3] == 0.06 && Balance.Drinks.IcedCoffeeShare[4] == 0.03
                && Balance.Drinks.CocoaShare[0] == 0.15 && Balance.Drinks.CocoaShare[1] == 0.08 && Balance.Drinks.CocoaShare[2] == 0.10 && Balance.Drinks.CocoaShare[3] == 0.20 && Balance.Drinks.CocoaShare[4] == 0.18, "");

            // chance by band at fair prices on a quiet day
            EventDef quiet = Catalog.Event("quiet"), heat = Catalog.Event("heat_wave"), rain = Catalog.Event("rain");
            double[] hours = { 7, 12, 16, 20, 23 };
            bool bandsOk = true;
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < hours.Length; i++)
            {
                double c = Demand.NewDrinkChance(Catalog.Coffee, hours[i], 3.0, quiet, false);
                double ic = Demand.NewDrinkChance(Catalog.IcedCoffee, hours[i], 4.0, quiet, false);
                double co = Demand.NewDrinkChance(Catalog.Cocoa, hours[i], 3.0, quiet, false);
                if (!Near(c, Balance.Drinks.CoffeeShare[i], 1e-9) || !Near(ic, Balance.Drinks.IcedCoffeeShare[i], 1e-9) || !Near(co, Balance.Drinks.CocoaShare[i], 1e-9)) { bandsOk = false; sb.Append("hour " + hours[i] + " "); }
            }
            Check("Chance by band at fair prices equals the table (breakfast .40, lunch .15, afternoon .20, dinner .10, late .15 for coffee ...)", bandsOk, sb.ToString());
            Check("Band edges: 09:59 is breakfast, 10:00 is lunch, 22:00 and 03:00 are late",
                Near(Demand.NewDrinkChance(Catalog.Coffee, 9.99, 3, quiet, false), 0.40, 1e-9) && Near(Demand.NewDrinkChance(Catalog.Coffee, 10.0, 3, quiet, false), 0.15, 1e-9)
                && Near(Demand.NewDrinkChance(Catalog.Coffee, 22.0, 3, quiet, false), 0.15, 1e-9) && Near(Demand.NewDrinkChance(Catalog.Coffee, 3.0, 3, quiet, false), 0.15, 1e-9), "");

            // over 20k rolls with the real random generator
            Rng rng = new Rng(777);
            bool rollsOk = true;
            StringBuilder rs = new StringBuilder();
            for (int i = 0; i < hours.Length; i++)
            {
                int hitC = 0, hitI = 0, hitK = 0;
                double pc = Demand.NewDrinkChance(Catalog.Coffee, hours[i], 3.0, quiet, false);
                double pi = Demand.NewDrinkChance(Catalog.IcedCoffee, hours[i], 4.0, quiet, false);
                double pk = Demand.NewDrinkChance(Catalog.Cocoa, hours[i], 3.0, quiet, false);
                for (int n = 0; n < 20000; n++)
                {
                    if (rng.Chance(pc)) hitC++;
                    else if (rng.Chance(pi)) hitI++;
                    else if (rng.Chance(pk)) hitK++;
                }
                double ec = pc, ei = (1 - pc) * pi, ek = (1 - pc) * (1 - pi) * pk;
                if (Math.Abs(hitC / 20000.0 - ec) > 0.015 || Math.Abs(hitI / 20000.0 - ei) > 0.015 || Math.Abs(hitK / 20000.0 - ek) > 0.015) rollsOk = false;
                rs.Append("h" + hours[i] + ": " + F(hitC / 20000.0) + "/" + F(hitI / 20000.0) + "/" + F(hitK / 20000.0) + " ");
            }
            Check("20,000 rolls per band: coffee first, then iced coffee, then cocoa; first hit wins (shares match)", rollsOk, rs.ToString());

            // weather
            Check("Heat wave: iced coffee x1.6, cocoa x0.3, coffee unchanged",
                Near(Demand.NewDrinkChance(Catalog.IcedCoffee, 16, 4, heat, false), 0.15 * 1.6, 1e-9) && Near(Demand.NewDrinkChance(Catalog.Cocoa, 16, 3, heat, false), 0.10 * 0.3, 1e-9)
                && Near(Demand.NewDrinkChance(Catalog.Coffee, 16, 3, heat, false), 0.20, 1e-9), "");
            Check("Rain: cocoa x2.0 while raining and on a rain-forecast day, iced coffee unchanged",
                Near(Demand.NewDrinkChance(Catalog.Cocoa, 20, 3, quiet, true), 0.20 * 2.0, 1e-9) && Near(Demand.NewDrinkChance(Catalog.Cocoa, 20, 3, rain, false), 0.20 * 2.0, 1e-9)
                && Near(Demand.NewDrinkChance(Catalog.IcedCoffee, 20, 4, rain, true), 0.06, 1e-9), "");
            // price factor: fair / price clamped 0.6-1.4
            Check("Price factor: half price = x1.4 (clamped), double price = x0.6 (clamped), $3.75 coffee = x0.8",
                Near(Demand.NewDrinkChance(Catalog.Coffee, 7, 1.5, quiet, false), 0.40 * 1.4, 1e-9) && Near(Demand.NewDrinkChance(Catalog.Coffee, 7, 6.0, quiet, false), 0.40 * 0.6, 1e-9)
                && Near(Demand.NewDrinkChance(Catalog.Coffee, 7, 3.75, quiet, false), 0.40 * 0.8, 1e-9), "");
            double maxCocoa = Demand.NewDrinkChance(Catalog.Cocoa, 20, 1.0, rain, true);
            Check("Best case for a new drink (cocoa, rain, dinner, cheap) is 0.20 x 2.0 x 1.4 = 0.56, never above the 60% cap", Near(maxCocoa, 0.56, 1e-9) && maxCocoa <= Balance.Drinks.ChanceCap + 1e-12 && Near(Balance.Drinks.ChanceCap, 0.6, 1e-12), F(maxCocoa));
            Check("Not a new drink: soda and lemonade give 0 here", Demand.NewDrinkChance(Catalog.Soda, 12, 2, quiet, false) == 0.0, "");

            // morning boost
            double baseC = Demand.DrinkChance(2.0, quiet);
            Check("Espresso owned: +0.20 drink chance before 10:00 (cap 0.95), nothing after, nothing without it",
                Near(Demand.DrinkChanceWithBoost(2.0, quiet, 8.0, true), baseC + 0.20, 1e-9) && Near(Demand.DrinkChanceWithBoost(2.0, quiet, 10.0, true), baseC, 1e-9)
                && Near(Demand.DrinkChanceWithBoost(2.0, quiet, 8.0, false), baseC, 1e-9) && Near(Demand.DrinkChanceWithBoost(0.5, heat, 8.0, true), 0.95, 1e-9) && Near(Demand.DrinkChanceWithBoost(0.5, heat, 12.0, true), Demand.DrinkChance(0.5, heat), 1e-9), F(baseC));

            // order text and old bool switches
            Order o = new Order { Dog = true, Soda = true };
            Order oc = new Order { Dog = true, Fries = true, Drink = Catalog.Coffee };
            Order oi = new Order { Burger = true, Drink = Catalog.IcedCoffee };
            Order ok = new Order { Fries = true, Drink = Catalog.Cocoa };
            o.Lemon = true;
            Check("Order: Soda / Lemon bool switches map onto Drink, text names the new drinks",
                o.Drink == Catalog.Lemonade && !o.Soda && o.Lemon && oc.Coffee && !oc.Soda && oi.IcedCoffee && ok.Cocoa
                && oc.Text == "Hot dog + fries + coffee" && oi.Text == "Cheeseburger + iced coffee" && ok.Text == "Fries + hot cocoa", oc.Text + " | " + oi.Text + " | " + ok.Text);
            Order none = new Order { Dog = true };
            none.Soda = false;
            Check("Order: no drink = null", none.Drink == null && none.Text == "Hot dog", "");

            // drink times
            Crew alone = new Crew { Lead = new Employee { Cook = 3, Service = 3 } };
            Crew helped = new Crew { Lead = new Employee { Cook = 3, Service = 3 }, Helper = new Employee { Cook = 3, Service = 3, Quirk = "none" } };
            Crew multi = new Crew { Lead = new Employee { Cook = 3, Service = 3 }, Helper = new Employee { Cook = 3, Service = 3, Quirk = "multi" } };
            Order dc = new Order { Drink = Catalog.Coffee }, dk = new Order { Drink = Catalog.Cocoa }, di = new Order { Drink = Catalog.IcedCoffee }, dl = new Order { Drink = Catalog.Lemonade }, ds = new Order { Drink = Catalog.Soda };
            Check("Drink times: coffee 1.6 / 0.9 / 0.4, cocoa = lemonade, iced coffee = soda",
                Near(ServiceLine.PhaseSeconds(ServicePhase.Drink, dc, alone), 1.6, 1e-9) && Near(ServiceLine.PhaseSeconds(ServicePhase.Drink, dc, helped), 0.9, 1e-9) && Near(ServiceLine.PhaseSeconds(ServicePhase.Drink, dc, multi), 0.4, 1e-9)
                && Near(ServiceLine.PhaseSeconds(ServicePhase.Drink, dk, alone), ServiceLine.PhaseSeconds(ServicePhase.Drink, dl, alone), 1e-9) && Near(ServiceLine.PhaseSeconds(ServicePhase.Drink, dk, helped), 0.75, 1e-9) && Near(ServiceLine.PhaseSeconds(ServicePhase.Drink, dk, multi), 0.3, 1e-9)
                && Near(ServiceLine.PhaseSeconds(ServicePhase.Drink, di, alone), ServiceLine.PhaseSeconds(ServicePhase.Drink, ds, alone), 1e-9) && Near(ServiceLine.PhaseSeconds(ServicePhase.Drink, di, helped), 0.45, 1e-9) && Near(ServiceLine.PhaseSeconds(ServicePhase.Drink, di, multi), 0.05, 1e-9), "");

            // espresso stop boost only in its bands
            bool stopOk = true;
            StringBuilder ss = new StringBuilder();
            double[] stopHours = { 3, 6, 7, 9.5, 10, 12, 16, 20, 21.9, 22, 23 };
            double[] wantRatio = { 1.10, 1.10, 1.10, 1.10, 1.0, 1.0, 1.0, 1.0, 1.0, 1.10, 1.10 };
            for (int i = 0; i < stopHours.Length; i++)
            {
                Simulation plain = FreshSim(5150), esp = FreshSim(5150);
                esp.State.Owned.Add(Catalog.UpEspresso);
                plain.Clock.Minute = stopHours[i] * 60;
                esp.Clock.Minute = stopHours[i] * 60;
                double ratio = esp.StopChance() / plain.StopChance();
                if (!Near(ratio, wantRatio[i], 1e-9)) { stopOk = false; ss.Append("h" + stopHours[i] + "=" + F(ratio) + " "); }
            }
            Check("Espresso machine: stop chance x1.10 in the breakfast (06-10) and late (22-06) bands only", stopOk, ss.ToString());
            Simulation cocoaOnly = FreshSim(5150), baseSim = FreshSim(5150);
            cocoaOnly.State.Owned.Add(Catalog.UpCocoaPot);
            cocoaOnly.Clock.Minute = 7 * 60; baseSim.Clock.Minute = 7 * 60;
            Check("The cocoa pot does not change the stop chance", Near(cocoaOnly.StopChance(), baseSim.StopChance(), 1e-12), "");

            // old behaviour: the same results as step 1.0 when no new drink is owned (re-baselined in step 1.3: the spill roll for every seated meal uses the main dice, so the random sequence moved)
            string[] golden =
            {
                "42 1 15 192 2940098959 4.133333333333334", "42 2 14 236 1999184753 4.5", "42 3 29 322 2602283320 4",
                "77 1 15 198 1116720069 3.7333333333333334", "77 2 24 276 3839050819 3.8333333333333335", "77 3 24 342 2906380166 4.041666666666667",
                "2024 1 15 194 1208145715 4", "2024 2 24 276 2228346953 3.8333333333333335", "2024 3 24 342 368100702 3.75"
            };
            uint[] seeds = { 42, 77, 2024 };
            List<string> got = new List<string>();
            for (int si = 0; si < seeds.Length; si++)
            {
                Simulation g = Simulation.NewGame(seeds[si]);
                for (int d = 1; d <= 3; d++)
                {
                    RunDay(g, null);
                    got.Add(seeds[si] + " " + d + " " + g.LastReport.Served + " " + g.Cash.ToString("R") + " " + g.State.Rng.State + " " + g.LastReport.AverageRating.ToString("R"));
                    g.SetPacks("bulk_hotdog", 1);
                    g.StartNextDay();
                }
            }
            bool same = got.Count == golden.Length;
            for (int i = 0; same && i < golden.Length; i++) if (got[i] != golden[i]) same = false;
            Check("Step 1.0 behaviour is unchanged without a new drink: 3 seeds x 3 days give the same guests, cash, ratings and random sequence", same, same ? "" : string.Join(" | ", got.ToArray()));
        }

        private static void CheckNewDrinkFlow()
        {
            // a day with everything: coffee, iced coffee and cocoa are sold, billed and counted
            int cof = 0, ice = 0, coc = 0, sod = 0;
            bool billOk = true, countOk = true, stockOk = true;
            for (uint seed = 0; seed < 6; seed++)
            {
                Simulation sim = FreshSim(5160 + seed);
                sim.State.ChaptersCompleted = 3;
                sim.State.Owned.Add(Catalog.UpCocoaPot); sim.State.Owned.Add(Catalog.UpEspresso);
                sim.State.Stock.Receive(Catalog.HotDog, 200, 3.0, 250);
                sim.State.Stock.Receive(Catalog.Soda, 200, 3.0, 100);
                sim.State.Stock.Receive(Catalog.Coffee, 300, 4.0, 90);
                sim.State.Stock.Receive(Catalog.IcedCoffee, 300, 5.0, 120);
                sim.State.Stock.Receive(Catalog.Cocoa, 300, 4.0, 90);
                List<Served1> sv = WatchServed(sim);
                RunDay(sim, null);
                int c1 = 0, i1 = 0, k1 = 0;
                for (int i = 0; i < sv.Count; i++)
                {
                    Served1 s1 = sv[i];
                    double want = (s1.Dog && !s1.Chili ? 4.0 : 0.0);
                    if (s1.Drink == Catalog.Coffee) { c1++; want += 3.0; }
                    else if (s1.Drink == Catalog.IcedCoffee) { i1++; want += 4.0; }
                    else if (s1.Drink == Catalog.Cocoa) { k1++; want += 3.0; }
                    else if (s1.Drink == Catalog.Soda) { sod++; want += 2.0; }
                    if (!Near(s1.Bill, want, 1e-9)) billOk = false;
                }
                cof += c1; ice += i1; coc += k1;
                if (SoldToday(sim, Catalog.Coffee) != c1 || SoldToday(sim, Catalog.IcedCoffee) != i1 || SoldToday(sim, Catalog.Cocoa) != k1 || sim.LastReport.SoldByItem.ContainsKey(Catalog.Coffee) != (c1 > 0)) countOk = false;
                if (sim.State.Stock.Qty(Catalog.Coffee) != 300 - c1 || sim.LastReport.StockLeft[Catalog.Coffee] != 300 - c1 || !sim.LastReport.StockLeft.ContainsKey(Catalog.Buns)) stockOk = false;
            }
            Check("Over 6 days coffee, iced coffee, cocoa and soda all get sold", cof > 0 && ice > 0 && coc > 0 && sod > 0, "coffee " + cof + ", iced " + ice + ", cocoa " + coc + ", soda " + sod);
            Check("Bills: hot dog $4 + the drink at its own price ($3 coffee, $4 iced coffee, $3 cocoa, $2 soda)", billOk, "");
            Check("CountItem counts the new drinks and the report lists them", countOk, "");
            Check("Coffee is the favourite over normal days (more than iced coffee and than cocoa)", cof > ice && cof > coc, cof + " / " + ice + " / " + coc);
            Check("Each drink uses up one portion of its own stock and the report shows what is left", stockOk, "");

            // a morning with the espresso machine sells more drinks than without
            int withDrinks = 0, withoutDrinks = 0;
            for (uint seed = 0; seed < 4; seed++)
            {
                Simulation e = FreshSim(5170 + seed), n = FreshSim(5170 + seed);
                e.State.Owned.Add(Catalog.UpEspresso);
                e.State.Stock.Receive(Catalog.Coffee, 300, 4.0, 90);
                e.State.Stock.Receive(Catalog.HotDog, 100, 3.0, 125); n.State.Stock.Receive(Catalog.HotDog, 100, 3.0, 125);
                e.State.Stock.Receive(Catalog.Soda, 100, 3.0, 50); n.State.Stock.Receive(Catalog.Soda, 100, 3.0, 50);
                e.Clock.StartDay(6 * 60, 10 * 60); n.Clock.StartDay(6 * 60, 10 * 60);
                RunDay(e, null); RunDay(n, null);
                withDrinks += SoldToday(e, Catalog.Coffee) + SoldToday(e, Catalog.Soda);
                withoutDrinks += SoldToday(n, Catalog.Soda);
            }
            Check("Morning shift with an espresso machine sells more drinks than without it", withDrinks > withoutDrinks, withDrinks + " vs " + withoutDrinks);

            // fallback: coffee out of stock -> soda
            Simulation fb = FreshSim(5180);
            fb.State.Owned.Add(Catalog.UpEspresso);
            fb.State.Stock.Receive(Catalog.HotDog, 100, 3.0, 125);
            fb.State.Stock.Receive(Catalog.Soda, 100, 3.0, 50);
            List<Served1> sf = WatchServed(fb);
            RunDay(fb, null);
            int subs = 0, sodaN = 0;
            for (int i = 0; i < sf.Count; i++) { if (sf[i].Drink == Catalog.Soda) sodaN++; if (sf[i].DrinkSub) { subs++; if (sf[i].Drink != Catalog.Soda) subs += 1000; } }
            Check("Coffee out of stock: the guest takes a soda instead and it counts as a substitution", SoldToday(fb, Catalog.Coffee) == 0 && subs > 0 && subs < 1000 && sodaN >= subs, subs + " swapped to soda");

            // fallback: no coffee, no soda -> lemonade
            Simulation fl = FreshSim(5181);
            fl.State.Owned.Add(Catalog.UpEspresso); fl.State.Owned.Add(Catalog.UpLemonade);
            fl.State.Stock.Get(Catalog.Soda).Qty = 0;
            fl.State.Stock.Receive(Catalog.HotDog, 100, 3.0, 125);
            fl.State.Stock.Receive(Catalog.Lemonade, 100, 4.0, 40);
            List<Served1> sl = WatchServed(fl);
            RunDay(fl, null);
            int toLemon = 0;
            for (int i = 0; i < sl.Count; i++) if (sl[i].DrinkSub && sl[i].Drink == Catalog.Lemonade) toLemon++;
            Check("No coffee and no soda: the new-drink guest falls back to lemonade", SoldToday(fl, Catalog.Coffee) == 0 && SoldToday(fl, Catalog.Soda) == 0 && toLemon > 0, toLemon + " lemonades by fallback");

            // a drinker who was going to have soda (not coffee) never falls back to a new drink: with the coffee price at the cap the coffee chance
            // stays below the soda share, and everything coffee-related is counted separately; soda out of stock + coffee in stock must not turn soda drinkers into coffee drinkers
            Simulation ns = FreshSim(5182);
            ns.State.Owned.Add(Catalog.UpEspresso);
            ns.State.Stock.Get(Catalog.Soda).Qty = 0;
            ns.State.Stock.Receive(Catalog.HotDog, 100, 3.0, 125);
            ns.State.Stock.Receive(Catalog.Coffee, 500, 4.0, 150);
            Simulation ref0 = FreshSim(5182);
            ref0.State.Owned.Add(Catalog.UpEspresso);
            ref0.State.Stock.Get(Catalog.Soda).Qty = 0;
            ref0.State.Stock.Receive(Catalog.HotDog, 100, 3.0, 125);
            ref0.State.Stock.Receive(Catalog.Coffee, 500, 4.0, 150);
            ns.SetPrice(Catalog.Coffee, 9.0);
            RunDay(ns, null); RunDay(ref0, null);
            int drinkers = 0;
            foreach (KeyValuePair<string, int> kv in ns.Stats.SoldByItem) if (Catalog.Item(kv.Key) != null && Catalog.Item(kv.Key).IsDrink) drinkers += kv.Value;
            Check("With soda sold out, only guests who rolled for coffee get one: no soda drinker is turned into a coffee drinker", SoldToday(ns, Catalog.Soda) == 0 && drinkers == SoldToday(ns, Catalog.Coffee) && SoldToday(ns, Catalog.Coffee) < ns.Stats.Served, SoldToday(ns, Catalog.Coffee) + " coffees of " + ns.Stats.Served + " served");

            // regulars: comments the first time they see the new things
            Simulation rg = FreshSim(5190);
            Regular r0 = rg.State.Regulars.All[0];
            r0.Seen = RegularRules.Snapshot(rg);
            RegularSeenSave seenBefore = r0.Seen.Copy();
            rg.State.Owned.Add(Catalog.UpCocoaPot);
            RegularSeenSave nowCocoa = RegularRules.Snapshot(rg);
            rg.State.Owned.Add(Catalog.UpEspresso);
            RegularSeenSave nowEsp = RegularRules.Snapshot(rg);
            rg.State.Stock.Receive(Catalog.Buns, 10, 5.0, 3);
            RegularSeenSave nowBuns = RegularRules.Snapshot(rg);
            Check("Regulars comment on the cocoa pot, the espresso machine and the first buns",
                RegularRules.NoticeChange(seenBefore, nowCocoa, r0.Def.Cares) == "Hot cocoa? You'll see me on rainy days."
                && RegularRules.NoticeChange(nowCocoa, nowEsp, r0.Def.Cares) == "Real coffee! I can stop by before work now."
                && RegularRules.NoticeChange(nowEsp, nowBuns, r0.Def.Cares) == "Is that a brioche bun? Fancy!"
                && RegularRules.NoticeChange(nowBuns, nowBuns.Copy(), r0.Def.Cares) == null, "");
        }

        // ------------------------------------------------------------------ the paper and the toast

        private static void CheckSupplierNews()
        {
            Simulation sim = FreshSim(5200);
            GameState st = sim.State;
            List<string> notes = new List<string>();
            sim.Events.Notice += delegate (string t) { notes.Add(t); };
            // reach chapter 1 in the middle of day 1
            st.Wallet.Cash = 700;
            st.BestDayServed = 40;
            st.Progress.MidStreak = 3;
            sim.Stats.FullCrewMinutes = 12 * 60;
            sim.CheckProgressNow();
            Check("Chapter 1 done: toast says Rosa's Bakery now delivers brioche buns", st.ChaptersCompleted == 1 && notes.Contains("Rosa's Bakery now delivers: brioche buns."), string.Join(" / ", notes.ToArray()));
            int delivers = 0;
            for (int i = 0; i < notes.Count; i++) if (notes[i].Contains("now delivers")) delivers++;
            Check("Exactly one supplier toast for chapter 1", delivers == 1, delivers.ToString());
            RunDay(sim, null);
            DayReport r = sim.LastReport;
            int stories = 0; NewsStory bakery = null;
            for (int i = 0; i < r.News.Count; i++) if (r.News[i].Headline.Contains("starts delivering")) { stories++; bakery = r.News[i]; }
            Check("That night's paper has one story: 'Rosa's Bakery starts delivering to the corner'", stories == 1 && bakery.Headline == "Rosa's Bakery starts delivering to the corner" && bakery.Text.Contains("brioche buns"), stories + " stories");

            // next day: nothing new unless a chapter is completed
            sim.ClearOrder();
            sim.StartNextDay();
            notes.Clear();
            RunDay(sim, null);
            bool again = false;
            for (int i = 0; i < sim.LastReport.News.Count; i++) if (sim.LastReport.News[i].Headline.Contains("starts delivering")) again = true;
            Check("The next day has no supplier story and no supplier toast", !again && !notes.Exists(n => n.Contains("now delivers")), "");

            // chapter 2 tells the dairy story only
            sim.ClearOrder();
            sim.StartNextDay();
            notes.Clear();
            st.Regulars.All[0].Hearts = 5;
            st.Progress.Star45 = true; st.Progress.BestProfit = 150;
            st.Owned.Add(Catalog.UpFryer); st.Owned.Add(Catalog.UpBurger); st.Owned.Add(Catalog.UpLemonade);
            sim.CheckProgressNow();
            Check("Chapter 2 done: toast says the Dairy co-op now delivers", st.ChaptersCompleted == 2 && notes.Exists(n => n.StartsWith("Dairy co-op now delivers")), st.ChaptersCompleted.ToString());
            RunDay(sim, null);
            List<string> heads = new List<string>();
            for (int i = 0; i < sim.LastReport.News.Count; i++) if (sim.LastReport.News[i].Headline.Contains("starts delivering")) heads.Add(sim.LastReport.News[i].Headline);
            Check("That night: only the Dairy co-op story (not the bakery again)", heads.Count == 1 && heads[0] == "Dairy co-op starts delivering to the corner", string.Join(" / ", heads.ToArray()));

            // a game that never completes a chapter never prints one
            Simulation plain = FreshSim(5201);
            RunDay(plain, null);
            bool any = false;
            for (int i = 0; i < plain.LastReport.News.Count; i++) if (plain.LastReport.News[i].Headline.Contains("starts delivering")) any = true;
            Check("No chapter, no supplier story", !any, "");
        }

        // ------------------------------------------------------------------ saves

        private static void CheckSupplierSaves()
        {
            Func<string> fixedTime = delegate { return "2026-12-07T10:00:00Z"; };
            Simulation sim = FreshSim(5210);
            sim.State.ChaptersCompleted = 3;
            sim.State.Wallet.Cash = 3000;
            sim.State.Owned.Add(Catalog.UpCocoaPot); sim.State.Owned.Add(Catalog.UpEspresso);
            sim.State.Stock.Receive(Catalog.Buns, 20, 5.0, 6);
            sim.State.Stock.Receive(Catalog.Cheese, 30, 4.0, 15);
            sim.State.Stock.Receive(Catalog.Coffee, 30, 4.0, 18);
            sim.SetPrice(Catalog.Coffee, 3.5);
            RunDay(sim, null);
            sim.SetPacks("bakery_buns", 2);
            sim.SetPacks("dairy_cheese", 1);
            sim.SetPacks("roaster_beans", 1);
            sim.StartNextDay();
            MemorySaveStore mem = new MemorySaveStore();
            SaveService svc = new SaveService(mem, fixedTime);
            svc.Save("slot1", sim);
            string json1 = mem.Read("slot1");
            Simulation loaded = svc.Load("slot1");
            SaveService svc2 = new SaveService(new MemorySaveStore(), fixedTime);
            svc2.Save("slot1", loaded);
            string json2 = ((MemorySaveStore)GetStore(svc2)).Read("slot1");
            Check("New stock, prices and upgrades: save -> load -> save gives identical JSON", json1 == json2 && json1.Contains("\"buns\"") && json1.Contains("\"espresso\""), json1.Length + " chars");
            Check("Load keeps buns, cheese, coffee stock, the coffee price and the owned machines",
                loaded.State.Stock.Qty(Catalog.Buns) == sim.State.Stock.Qty(Catalog.Buns) && loaded.State.Stock.Qty(Catalog.Cheese) == sim.State.Stock.Qty(Catalog.Cheese)
                && loaded.State.Stock.Qty(Catalog.Coffee) == sim.State.Stock.Qty(Catalog.Coffee) && Near(loaded.State.Prices.Get(Catalog.Coffee), 3.5, 1e-9)
                && loaded.Owns(Catalog.UpEspresso) && loaded.Owns(Catalog.UpCocoaPot) && loaded.State.ChaptersCompleted == 3, "");

            // an old save with none of the new fields
            JObject root = JObject.Parse(json1);
            JObject state = (JObject)root["state"];
            JObject stock = (JObject)state["stock"];
            foreach (string id in new[] { "buns", "cheese", "cocoa", "coffee", "iced_coffee" }) stock.Remove(id);
            JObject prices = (JObject)state["prices"];
            foreach (string id in new[] { "cocoa", "coffee", "iced_coffee" }) prices.Remove(id);
            JArray owned = (JArray)state["owned"];
            for (int i = owned.Count - 1; i >= 0; i--) if ((string)owned[i] == Catalog.UpEspresso || (string)owned[i] == Catalog.UpCocoaPot) owned.RemoveAt(i);
            Simulation old = Simulation.FromSave(svc.FromJson(root.ToString()).State);
            old.State.Stock.Receive(Catalog.HotDog, 40, 3.0, 50);
            Check("An old save without the new stock, prices and upgrades loads: nothing new owned, shelves empty, default prices",
                !old.Owns(Catalog.UpEspresso) && old.State.Stock.Qty(Catalog.Buns) == 0 && old.State.Stock.Qty(Catalog.Coffee) == 0 && Near(old.State.Prices.Get(Catalog.Coffee), 3.0, 1e-9) && old.Day == sim.Day, "");
            RunDay(old, null);
            Check("...and plays a day without trouble", old.Phase == DayPhase.Midnight && old.LastReport.Served > 0, "");

            // old save that had finished chapters: suppliers are simply open
            string json = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":9,\"cash\":500,\"chaptersCompleted\":3}}";
            Simulation done = Simulation.FromSave(svc.FromJson(json).State);
            Check("An old save with Chapter 3 done has all suppliers open", done.SupplierUnlocked("bakery") && done.SupplierUnlocked("dairy") && done.SupplierUnlocked("roaster"), "");
        }

        // ------------------------------------------------------------------ a month with the new things

        private static void CheckSupplierBot()
        {
            Simulation sim = Simulation.NewGame(5300);
            sim.State.ChaptersCompleted = 3;      // all suppliers open from the start
            sim.State.Wallet.Cash = 1500;
            bool nan = false, over = false;
            int served = 0, coffee = 0, cocoa = 0, iced = 0, extras = 0, days = 0;
            string error = "";
            try
            {
                for (int d = 1; d <= 30; d++)
                {
                    // buy the espresso machine and cocoa pot as soon as the cash allows (and keep a cushion), then the usual upgrades
                    if (!sim.Owns(Catalog.UpEspresso) && sim.Cash >= 900 + 150) sim.BuyUpgrade(Catalog.UpEspresso);
                    else if (!sim.Owns(Catalog.UpCocoaPot) && sim.Cash >= 120 + 150) sim.BuyUpgrade(Catalog.UpCocoaPot);
                    else BotBuy(sim);
                    RunDay(sim, delegate (Simulation s2) { if (!s2.Owns(Catalog.UpEspresso) && s2.Cash >= 1100) s2.BuyUpgrade(Catalog.UpEspresso); });
                    days = d;
                    DayReport r = sim.LastReport;
                    served += r.Served;
                    coffee += SoldOf(r, Catalog.Coffee); cocoa += SoldOf(r, Catalog.Cocoa); iced += SoldOf(r, Catalog.IcedCoffee);
                    foreach (KeyValuePair<string, int> kv in r.ExtrasUsed) extras += kv.Value;
                    if (double.IsNaN(r.CloseCash) || double.IsNaN(r.AverageRating) || double.IsInfinity(r.CloseCash)) nan = true;
                    if (sim.IsGameOver) { over = true; break; }
                    BotRestock(sim, new BotState());
                    string[] extra = { "bakery_buns", "dairy_cheese", "dairy_cocoa", "roaster_beans", "roaster_coldbrew" };
                    for (int i = 0; i < extra.Length; i++)
                    {
                        ProductDef p = Catalog.Product(extra[i]);
                        if (sim.CanOrderProduct(p) && sim.State.Stock.Qty(p.ItemId) < 25 && sim.OrderTotal() + p.PackPrice <= sim.Cash - 20) sim.AddPacks(p.Id, 1);
                    }
                    if (!sim.StartNextDay()) { sim.ClearOrder(); sim.StartNextDay(); }
                }
            }
            catch (Exception ex) { error = ex.GetType().Name + ": " + ex.Message; }
            Check("30-day bot that buys the espresso machine and orders the new products: no exception", error == "" && days == 30, error + " days " + days);
            Check("30-day bot: no NaN, no game over, guests served every day on average", !nan && !over && served / 30.0 >= 15, "served " + served);
            Check("30-day bot: owns the espresso machine and cocoa pot, sold coffee, and used buns or cheese", sim.Owns(Catalog.UpEspresso) && sim.Owns(Catalog.UpCocoaPot) && coffee > 0 && extras > 0,
                "coffee " + coffee + ", iced " + iced + ", cocoa " + cocoa + ", extras " + extras);
        }

        private static int SoldOf(DayReport r, string id)
        {
            int n;
            r.SoldByItem.TryGetValue(id, out n);
            return n;
        }
    }
}
