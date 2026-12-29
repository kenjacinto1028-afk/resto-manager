using System;
using System.Collections.Generic;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for step 2.4 (storage and spoilage). See docs/specs/2.4-storage-spoilage.md section 7.</summary>
    internal static partial class Program
    {
        private static void CheckStorage()
        {
            CheckStorageGroups();
            CheckStorageBatches();
            CheckStorageNights();
            CheckStorageReport();
            CheckStorageCooler();
            CheckStorageOrderAndRush();
            CheckStorageFreebies();
            CheckStorageHalfLife();
            CheckStorageSaves();
            CheckStorageBot();
        }

        private static string GroupLine(string id) { SpoilGroup g = Catalog.GroupOf(id); return g.Id + g.Nights; }

        // ------------------------------------------------------------------ groups

        private static void CheckStorageGroups()
        {
            bool all = true; string missing = "";
            for (int i = 0; i < Catalog.Items.Length; i++) if (Catalog.Items[i].Uses == null && !Catalog.HasGroup(Catalog.Items[i].Id)) { all = false; missing += Catalog.Items[i].Id + " "; }
            for (int i = 0; i < Catalog.Extras.Length; i++) if (!Catalog.HasGroup(Catalog.Extras[i].Id)) { all = false; missing += Catalog.Extras[i].Id + " "; }
            Check("Every menu item and every extra has a spoilage group", all, missing);
            bool prods = true;
            for (int i = 0; i < Catalog.Products.Length; i++) if (!Catalog.HasGroup(Catalog.Products[i].ItemId)) prods = false;
            Check("...and so does the item of every product", prods, "");
            Check("Groups: buns, herbs, berries = C (3 nights)", GroupLine(Catalog.Buns) == "C3" && GroupLine(Catalog.HerbFries) == "C3" && GroupLine(Catalog.BerryTea) == "C3", "");
            Check("Groups: hot dogs, burgers, fries = D (5 nights)", GroupLine(Catalog.HotDog) == "D5" && GroupLine(Catalog.Burger) == "D5" && GroupLine(Catalog.Fries) == "D5", "");
            Check("Groups: cheese, cocoa, peppermint cocoa = E (6 nights)", GroupLine(Catalog.Cheese) == "E6" && GroupLine(Catalog.Cocoa) == "E6" && GroupLine(Catalog.PeppermintCocoa) == "E6", "");
            Check("Groups: lemonade, cold brew, pumpkin lemonade = F (7 nights)", GroupLine(Catalog.Lemonade) == "F7" && GroupLine(Catalog.IcedCoffee) == "F7" && GroupLine(Catalog.PumpkinLemonade) == "F7", "");
            Check("Groups: coffee beans = G (30 nights), soda = H (60 nights)", GroupLine(Catalog.Coffee) == "G30" && GroupLine(Catalog.Soda) == "H60", "");
            Check("A-F use the cooler, G and H do not", Simulation.UsesCooler(Catalog.HotDog) && Simulation.UsesCooler(Catalog.Lemonade) && Simulation.UsesCooler(Catalog.Buns) && !Simulation.UsesCooler(Catalog.Coffee) && !Simulation.UsesCooler(Catalog.Soda), "");
            Check("The cooler holds 160 portions and group nights are 1 / 2 / 3 / 5 / 6 / 7 / 30 / 60",
                Balance.Storage.CoolerPortions == 160 && Catalog.GroupById("A").Nights == 1 && Catalog.GroupById("B").Nights == 2 && Catalog.GroupById("C").Nights == 3 && Catalog.GroupById("D").Nights == 5
                && Catalog.GroupById("E").Nights == 6 && Catalog.GroupById("F").Nights == 7 && Catalog.GroupById("G").Nights == 30 && Catalog.GroupById("H").Nights == 60, "");
        }

        // ------------------------------------------------------------------ batches

        private static void CheckStorageBatches()
        {
            Inventory inv = new Inventory();
            inv.Receive(Catalog.HotDog, 10, 3.0, 10.0);   // $1.00 each
            inv.Receive(Catalog.HotDog, 10, 5.0, 20.0);   // $2.00 each
            Check("Two deliveries are two batches, the oldest first", inv.Batches(Catalog.HotDog).Count == 2 && inv.Batches(Catalog.HotDog)[0].Quality == 3.0, "");
            Check("Qty, AvgQuality and AvgCost are the totals and averages (20, 4.0, $1.50)", inv.Qty(Catalog.HotDog) == 20 && Near(inv.AvgQuality(Catalog.HotDog), 4.0, 1e-9) && Near(inv.AvgCost(Catalog.HotDog), 1.5, 1e-9), "");
            bool fifo = true;
            for (int i = 0; i < 10; i++) { double c; double q = inv.TakeOne(Catalog.HotDog, out c); if (!Near(q, 3.0, 1e-9) || !Near(c, 1.0, 1e-9)) fifo = false; }
            Check("First in, first out: the first 10 portions are the old batch (quality 3, $1.00 each)", fifo && inv.Qty(Catalog.HotDog) == 10, "");
            double c2; double q2 = inv.TakeOne(Catalog.HotDog, out c2);
            Check("The 11th portion comes from the new batch (quality 5, $2.00), and the averages follow", Near(q2, 5.0, 1e-9) && Near(c2, 2.0, 1e-9) && Near(inv.AvgQuality(Catalog.HotDog), 5.0, 1e-9), "");

            Inventory one = new Inventory();
            one.Receive(Catalog.Fries, 12, 4.0, 15.0);
            double c3; double q3 = one.TakeOne(Catalog.Fries, out c3);
            Check("With one batch the portion is the average (quality 4, $1.25), as before", Near(q3, 4.0, 1e-9) && Near(c3, 1.25, 1e-9) && Near(one.AvgCost(Catalog.Fries), 1.25, 1e-9), "");
            Check("TakeOne(item) without cost still returns the quality", Near(one.TakeOne(Catalog.Fries), 4.0, 1e-9) && one.Qty(Catalog.Fries) == 10, "");

            Inventory same = new Inventory();
            same.Receive(Catalog.Soda, 6, 4.0, 3.0); same.Receive(Catalog.Soda, 6, 4.0, 3.0);
            Check("The same delivery twice in one morning is one batch of 12", same.Batches(Catalog.Soda).Count == 1 && same.Qty(Catalog.Soda) == 12, "");

            Inventory empty = new Inventory();
            empty.Receive(Catalog.Soda, 2, 4.0, 1.0);
            empty.TakeOne(Catalog.Soda); empty.TakeOne(Catalog.Soda);
            Check("An empty item remembers its last quality and cost (menu cost column)", empty.Qty(Catalog.Soda) == 0 && Near(empty.AvgCost(Catalog.Soda), 0.5, 1e-9) && Near(empty.AvgQuality(Catalog.Soda), 4.0, 1e-9), "");

            Simulation sim = FreshSim(25001);
            Check("New game: the starter hot dogs and sodas are one batch each, with the full nights", sim.State.Stock.Batches(Catalog.HotDog).Count == 1 && sim.State.Stock.Batches(Catalog.HotDog)[0].Nights == 5
                && sim.State.Stock.Batches(Catalog.Soda)[0].Nights == 60 && sim.State.Stock.Qty(Catalog.HotDog) == 15, "");
        }

        // ------------------------------------------------------------------ nights

        private static void CheckStorageNights()
        {
            Inventory inv = new Inventory();
            inv.Receive(Catalog.HotDog, 10, 3.0, 12.5);
            inv.Receive(Catalog.Soda, 10, 3.0, 5.0);
            List<SpoilLine> none = null;
            for (int n = 0; n < 4; n++) none = inv.Age();
            Check("Four nights later hot dogs have 1 night left ('use today') and nothing was thrown out",
                inv.Batches(Catalog.HotDog)[0].Nights == 1 && inv.Qty(Catalog.HotDog) == 10 && none.Count == 0 && inv.Get(Catalog.HotDog).QtyWithNights(1) == 10, "");
            List<SpoilLine> tonight = inv.SpoilTonight();
            Check("The batch with 1 night left is what spoils tonight (10 hot dogs, $12.50)", tonight.Count == 1 && tonight[0].ItemId == Catalog.HotDog && tonight[0].Qty == 10 && Near(tonight[0].Cost, 12.5, 1e-9), "");
            List<SpoilLine> gone = inv.Age();
            Check("The next midnight throws it out and returns what was lost (10 hot dogs, $12.50)", inv.Qty(Catalog.HotDog) == 0 && gone.Count == 1 && gone[0].Qty == 10 && Near(gone[0].Cost, 12.5, 1e-9), "");
            for (int n = 0; n < 54; n++) inv.Age();   // 59 nights in all
            bool still = inv.Qty(Catalog.Soda) == 10;
            inv.Age();
            Check("Soda keeps 59 nights and goes on the 60th", still && inv.Qty(Catalog.Soda) == 0, "");

            // the older batch goes first, a newer one stays
            Inventory two = new Inventory();
            two.Receive(Catalog.Buns, 5, 5.0, 1.5);
            two.Age();
            two.Receive(Catalog.Buns, 7, 5.0, 2.1);
            two.Age(); two.Age();   // old batch: 3 -> 2 -> 1 -> gone? it had 3: after 3 nights it is out
            Check("Only the batch that ran out is thrown away: 5 old buns gone, 7 newer buns left with 1 night", two.Qty(Catalog.Buns) == 7 && two.Batches(Catalog.Buns)[0].Nights == 1, two.Qty(Catalog.Buns) + "");

            // in the game: the order of events at midnight
            Simulation sim = LoySim(25101, 2, 3);
            sim.State.Stock.Receive(Catalog.HotDog, 30, 3.0, 30.0, 1);   // last night
            sim.State.Stock.Receive(Catalog.HotDog, 20, 3.0, 20.0, 4);
            Check("At the end-of-day screen the stock is still there; the order is placed against what survives tonight",
                sim.State.Stock.Qty(Catalog.HotDog) == 50 && sim.State.Stock.CoolerUsed(2) == 20, "");
            sim.StartNextDay();
            Check("StartNextDay ages the stock: the last-night batch is gone, the other has 3 nights left", sim.State.Stock.Qty(Catalog.HotDog) == 20 && sim.State.Stock.Batches(Catalog.HotDog)[0].Nights == 3, sim.State.Stock.Qty(Catalog.HotDog) + "");
            Simulation d = LoySim(25102, 2, 3);
            d.State.Stock.Receive(Catalog.HotDog, 10, 3.0, 10.0, 2);
            d.SetPacks("bulk_hotdog", 1);
            d.StartNextDay();
            List<Batch> bs = d.State.Stock.Batches(Catalog.HotDog);
            Check("...the old batch (2 -> 1 night) is first, the delivery (24 portions, 5 nights) behind it", bs.Count == 2 && bs[0].Qty == 10 && bs[0].Nights == 1 && bs[1].Qty == 24 && bs[1].Nights == 5, bs.Count + "");
            Check("'Use today' text for the morning: \"Use today: 10 hot dogs\"", d.UseTodayText() == "Use today: 10 hot dogs", d.UseTodayText());
            Check("Nothing on its last night: no use-today text", FreshSim(25103).UseTodayText() == "", "");
        }

        // ------------------------------------------------------------------ report

        private static void CheckStorageReport()
        {
            Simulation sim = FreshSim(25201);
            sim.State.Tutorial.On = false;
            sim.State.Stock.Get(Catalog.HotDog).Qty = 0;
            sim.State.Stock.Receive(Catalog.HotDog, 150, 3.0, 150.0, 1);   // all on their last night, $1.00 each
            sim.State.Stock.Receive(Catalog.HotDog, 10, 3.0, 10.0, 2);     // use today tomorrow
            RunDay(sim, null);
            DayReport r = sim.LastReport;
            int left = sim.State.Stock.Get(Catalog.HotDog).QtyWithNights(1);
            int sold;
            r.SoldByItem.TryGetValue(Catalog.HotDog, out sold);
            Check("The report counts what spoils tonight: all unsold last-night hot dogs (" + left + ") at their cost",
                left > 0 && r.SpoiledByItem.ContainsKey(Catalog.HotDog) && r.SpoiledByItem[Catalog.HotDog] == left && Near(r.SpoiledCostByItem[Catalog.HotDog], left * 1.0, 1e-9) && r.SpoiledPortions == left && Near(r.SpoiledCost, left * 1.0, 1e-9), r.SpoiledPortions + " vs " + left);
            Check("...and 'use today tomorrow' counts batches with 2 nights left (10 hot dogs)", r.UseTomorrow == 10, r.UseTomorrow + "");
            Check("The Day summary line: \"Spoiled overnight: N hot dogs ($N.00).\"", r.SpoiledLine == "Spoiled overnight: " + left + " hot dogs (" + Wallet.Money(left) + ").", r.SpoiledLine);
            double cash = sim.Cash;
            sim.StartNextDay();
            Check("Next morning they are gone, the others are on their last night, and no money moved", sim.State.Stock.Qty(Catalog.HotDog) == 10 && Near(sim.Cash, cash, 1e-9) && sim.State.Stock.Batches(Catalog.HotDog)[0].Nights == 1, sim.State.Stock.Qty(Catalog.HotDog) + "");

            Simulation calm = FreshSim(25202);
            calm.State.Tutorial.On = false;
            RunDay(calm, null);
            Check("A normal first night spoils nothing: no line, zero numbers", calm.LastReport.SpoiledLine == "" && calm.LastReport.SpoiledPortions == 0 && calm.LastReport.SpoiledByItem.Count == 0, calm.LastReport.SpoiledLine);

            List<SpoilLine> two = new List<SpoilLine> { new SpoilLine { ItemId = Catalog.HotDog, Qty = 6, Cost = 4.8 }, new SpoilLine { ItemId = Catalog.Buns, Qty = 4, Cost = 3.0 } };
            Check("Text with two items: \"Spoiled overnight: 6 hot dogs, 4 brioche buns ($7.80).\"", Simulation.SpoiledText(two) == "Spoiled overnight: 6 hot dogs, 4 brioche buns ($7.80).", Simulation.SpoiledText(two));
        }

        // ------------------------------------------------------------------ cooler

        private static void CheckStorageCooler()
        {
            Inventory inv = new Inventory();
            inv.Receive(Catalog.HotDog, 50, 3.0, 50.0);
            inv.Receive(Catalog.Buns, 20, 5.0, 6.0);
            inv.Receive(Catalog.Soda, 200, 3.0, 100.0);
            inv.Receive(Catalog.Coffee, 100, 4.0, 60.0);
            Check("Cooler counts groups A-F only: 50 hot dogs + 20 buns = 70 (200 sodas and 100 coffee beans are on the shelf)", inv.CoolerUsed() == 70, inv.CoolerUsed() + "");
            Inventory e = new Inventory();
            e.Receive(Catalog.HotDog, 40, 3.0, 40.0, 1);
            e.Receive(Catalog.Lemonade, 30, 4.0, 10.0);
            Check("What spoils tonight does not count against tomorrow's cooler (40 on their last night, 30 lemonade stay)", e.CoolerUsed() == 70 && e.CoolerUsed(2) == 30, e.CoolerUsed(2) + "");

            Simulation sim = LoySim(25301, 2, 3);
            sim.State.Stock.Receive(Catalog.HotDog, 40, 3.0, 40.0, 1);
            sim.State.Stock.Receive(Catalog.Fries, 10, 3.0, 5.0);
            sim.SetPacks("bulk_hotdog", 1);
            Check("Restock line: fridge 10 now + what survives tonight, plus the order = 10 + 24 = 34 / 160", sim.CoolerAfterDelivery() == 34 && sim.OrderBlockReason() == null, sim.CoolerAfterDelivery() + "");
        }

        // ------------------------------------------------------------------ orders and rush

        private static void CheckStorageOrderAndRush()
        {
            Simulation o = LoySim(25401, 2, 3);
            o.SetPacks("bulk_hotdog", 6);
            Check("6 packs of hot dogs = 144 of 160: the order is allowed", o.PacksOrdered("bulk_hotdog") == 6 && o.CoolerAfterDelivery() == 144 && o.OrderBlockReason() == null && o.CanStartNextDay, o.CoolerAfterDelivery() + "");
            string why = o.PackBlockReason("bulk_hotdog");
            Check("A 7th pack is refused with the reason \"Not enough cooler space (168 / 160). Order less or sell some first.\"", why == "Not enough cooler space (168 / 160). Order less or sell some first.", why);
            o.AddPacks("bulk_hotdog", 1);
            Check("...and the + does nothing (still 6 packs)", o.PacksOrdered("bulk_hotdog") == 6, o.PacksOrdered("bulk_hotdog") + "");
            Simulation jump = LoySim(25403, 2, 3);
            jump.SetPacks("bulk_hotdog", 10);   // a jump past the cooler (Reorder last does this): only the 5 packs that fit
            Check("Setting 10 packs at once keeps only the 6 that fit (144 / 160), so the order can still be placed", jump.PacksOrdered("bulk_hotdog") == 6 && jump.OrderBlockReason() == null, jump.PacksOrdered("bulk_hotdog") + "");
            o.SetPacks("bulk_soda", 10);
            Check("Soda goes on the shelf: 10 packs of soda (240) are fine next to a full cooler", o.PacksOrdered("bulk_soda") == 10 && o.OrderBlockReason() == null && o.PackBlockReason("bulk_soda") == null, "");

            o.State.PendingOrder["bulk_hotdog"] = 7;   // forced past the limit (old data or a bot)
            Check("An order over 160 cannot be placed: reason text, Open tomorrow is off, StartNextDay says no",
                o.OrderBlockReason() == "Not enough cooler space (168 / 160). Order less or sell some first." && !o.CanStartNextDay && !o.StartNextDay() && o.Phase == DayPhase.Midnight, o.OrderBlockReason());

            Simulation f = LoySim(25402, 2, 3);
            f.State.Stock.Receive(Catalog.HotDog, 140, 3.0, 140.0);
            f.SetPacks("bulk_hotdog", 1);
            Check("140 hot dogs in the fridge: even one pack (140 + 24) does not fit", f.PacksOrdered("bulk_hotdog") == 0 && f.PackBlockReason("bulk_hotdog") != null, "");
            Simulation g = LoySim(25403, 2, 3);
            g.State.Stock.Receive(Catalog.HotDog, 140, 3.0, 140.0, 1);   // spoils tonight
            g.SetPacks("bulk_hotdog", 6);
            Check("...but 140 that spoil tonight make room: 6 packs fit", g.PacksOrdered("bulk_hotdog") == 6, g.PacksOrdered("bulk_hotdog") + "");

            // rush
            Simulation r = FreshSim(25404);
            r.State.Tutorial.On = false;
            r.State.Wallet.Cash = 500;
            r.State.Stock.Get(Catalog.HotDog).Qty = 0;
            r.State.Stock.Receive(Catalog.HotDog, 145, 3.0, 140.0);
            string rr = r.RushBlockReason(Catalog.HotDog);
            Check("Rush hot dogs (12) with 145 in the fridge: 157 fits, allowed", rr == null, rr);
            r.State.Stock.Receive(Catalog.HotDog, 10, 3.0, 10.0);
            rr = r.RushBlockReason(Catalog.HotDog);
            Check("Rush with 155 in the fridge: refused (167 / 160)", rr != null && rr.StartsWith("Not enough cooler space (167 / 160)"), rr);
            Check("...and RushBuy does nothing (no money spent)", !r.RushBuy(Catalog.HotDog) && Near(r.Cash, 500, 1e-9), "");
            Check("Rush sodas still work with a full cooler (shelf)", r.RushBlockReason(Catalog.Soda) == null && r.RushBuy(Catalog.Soda), "");

            // second fridge (2.6)
            Simulation fr = FreshSim(25405);
            fr.State.Tutorial.On = false;
            fr.State.Wallet.Cash = 1000;
            UpgradeDef fd = Catalog.Upgrade(Catalog.UpFridge2);
            Check("Second fridge: id 'fridge2', $250, in the Shop, not a recipe", fd != null && fd.Id == "fridge2" && fd.Price == 250 && fd.Where == "Shop" && !fd.IsRecipe && fd.Name == "Second fridge" && fd.Description == "Room for 120 more portions of fresh food.", "");
            Check("Without it the cooler is 160", fr.CoolerSize == 160, fr.CoolerSize + "");
            bool boughtFridge = fr.BuyUpgrade(Catalog.UpFridge2);
            Check("Buying the fridge raises the cooler to 280 and costs $250", boughtFridge && fr.CoolerSize == 280 && Near(fr.Cash, 750, 1e-9), fr.CoolerSize + "");
            fr.State.Stock.Receive(Catalog.HotDog, 150, 3.0, 150.0);
            Check("...the space check and the Restock text use 280 (150 in the fridge + a 24 pack = 174 fits, text says / 280)", fr.PackBlockReason("bulk_hotdog") == null && fr.CoolerFullText(300) == "Not enough cooler space (300 / 280). Order less or sell some first.", "");
            fr.State.Stock.Get(Catalog.HotDog).Qty = 0;
            fr.State.Stock.Receive(Catalog.HotDog, 270, 3.0, 270.0);
            string frr = fr.RushBlockReason(Catalog.HotDog);
            Check("Rush with 270 in the fridge: refused (282 / 280)", frr != null && frr.StartsWith("Not enough cooler space (282 / 280)"), frr);
            Check("The fridge is on the sell-back list at half price ($125)", Array.IndexOf(Balance.Rescue.Sellable, "fridge2") >= 0 && fr.SellableEquipment().Exists(u => u.Id == "fridge2") && Near(fr.SellBackPrice("fridge2"), 125, 1e-9), "");
            Simulation sb = Simulation.NewGame(25406);
            sb.State.Owned.Add("fridge2");
            sb.State.Stock.Get(Catalog.HotDog).Qty = 0;
            sb.State.Stock.Receive(Catalog.HotDog, 250, 3.0, 250.0);
            RescueNight(sb, -30);
            double cashSb = sb.Cash;
            bool sold = sb.SellBack("fridge2");
            Check("Sold back in Money trouble: cooler back to 160, nothing thrown out (250 stay), new orders blocked until it fits",
                sold && !sb.Owns("fridge2") && sb.CoolerSize == 160 && Near(sb.Cash, cashSb + 125, 1e-9) && sb.State.Stock.Qty(Catalog.HotDog) > 160 && sb.PackBlockReason("bulk_hotdog") != null, sb.CoolerSize + " / " + sb.State.Stock.Qty(Catalog.HotDog));
        }

        // ------------------------------------------------------------------ freebies

        private static void CheckStorageFreebies()
        {
            Simulation f = FreshSim(25501);
            f.State.Tutorial.On = false;
            f.State.Wallet.Cash = 5000;
            f.State.Stock.Get(Catalog.HotDog).Qty = 0;
            f.State.Stock.Receive(Catalog.HotDog, 158, 3.0, 158.0);
            List<string> notes = new List<string>();
            f.Events.Notice += delegate (string t) { notes.Add(t); };
            bool bought = f.BuyUpgrade(Catalog.UpBurger);
            Check("A recipe is always bought, even with a full cooler (158 / 160)", bought && f.Owns(Catalog.UpBurger), "");
            Check("...the 8 free patties: 2 fit, 6 are thrown out", f.State.Stock.Qty(Catalog.Burger) == 2 && f.Stats.SpoiledOver.Count == 1 && f.Stats.SpoiledOver[0].ItemId == Catalog.Burger && f.Stats.SpoiledOver[0].Qty == 6, f.State.Stock.Qty(Catalog.Burger) + "");
            Check("...the thrown-out cost is the share of the bundle ($12 x 6/8 = $9.00)", Near(f.Stats.SpoiledOver[0].Cost, 9.0, 1e-9), F(f.Stats.SpoiledOver[0].Cost));
            Check("...and a notice says so", notes.Exists(n => n.Contains("cooler is full") && n.Contains("6")), string.Join(" | ", notes.ToArray()));
            RunDay(f, null);
            Check("The day report counts the thrown-out patties as spoiled", f.LastReport.SpoiledByItem.ContainsKey(Catalog.Burger) && f.LastReport.SpoiledByItem[Catalog.Burger] >= 6 && f.LastReport.SpoiledLine.StartsWith("Spoiled overnight: "), f.LastReport.SpoiledLine);

            Simulation e = FreshSim(25502);
            e.State.Tutorial.On = false;
            e.State.Wallet.Cash = 5000;
            e.State.Stock.Get(Catalog.HotDog).Qty = 0;
            e.BuyUpgrade(Catalog.UpBurger);
            Check("With room, the whole bundle arrives (8 patties, nothing spoiled)", e.State.Stock.Qty(Catalog.Burger) == 8 && e.Stats.SpoiledOver.Count == 0, "");
            Simulation s = FreshSim(25503);
            s.State.Tutorial.On = false;
            s.State.Wallet.Cash = 5000;
            s.State.ChaptersCompleted = 3;
            s.State.Stock.Get(Catalog.HotDog).Qty = 0;
            s.State.Stock.Receive(Catalog.HotDog, 160, 3.0, 160.0);
            s.BuyUpgrade(Catalog.UpEspresso);
            Check("Coffee beans go on the shelf: a full cooler does not touch them (10 coffees kept)", s.State.Stock.Qty(Catalog.Coffee) == 10 && s.Stats.SpoiledOver.Count == 0, s.State.Stock.Qty(Catalog.Coffee) + "");
        }

        // ------------------------------------------------------------------ bad batches

        private static void CheckStorageHalfLife()
        {
            List<string> notes;
            Simulation a = BadMorning(25601, out notes);
            a.StartNextDay();
            a.ChooseMoment(1);
            Check("Use it anyway: the hot dogs arrive with half the nights, rounded up (5 -> 3)", a.State.Stock.Qty(Catalog.HotDog) == 48 && a.State.Stock.Batches(Catalog.HotDog)[0].Nights == 3, a.State.Stock.Batches(Catalog.HotDog).Count == 0 ? "none" : a.State.Stock.Batches(Catalog.HotDog)[0].Nights + "");
            Simulation b = BadMorning(25602, out notes);
            b.StartNextDay();
            b.ChooseMoment(2);
            Check("Ask for a discount: the rest arrives with 3 nights too (36 portions)", b.State.Stock.Qty(Catalog.HotDog) == 36 && b.State.Stock.Batches(Catalog.HotDog)[0].Nights == 3, b.State.Stock.Qty(Catalog.HotDog) + "");
            Simulation c = LoySim(25603, 2, 9);
            c.State.Owned.Add(Catalog.UpLemonade);
            c.State.Stock.Get(Catalog.Lemonade).Qty = 0;
            c.SetPacks("farm_lemons", 1);
            ForceBad(c, "farm_lemons");
            c.StartNextDay();
            c.ChooseMoment(1);
            Check("A 7-night item (lemonade) kept after a bad batch gets 4 nights (7 / 2 rounded up)", c.State.Stock.Qty(Catalog.Lemonade) == 24 && c.State.Stock.Batches(Catalog.Lemonade)[0].Nights == 4, c.State.Stock.Qty(Catalog.Lemonade) + "");
            Simulation d = BadMorning(25604, out notes);
            d.StartNextDay();
            d.ChooseMoment(0);
            Check("Sent back: nothing arrives, no batch", d.State.Stock.Qty(Catalog.HotDog) == 0 && d.State.Stock.Batches(Catalog.HotDog).Count == 0, "");
        }

        // ------------------------------------------------------------------ saves

        private static void CheckStorageSaves()
        {
            Func<string> fixedTime = delegate { return "2026-12-08T10:00:00Z"; };
            SaveService svc = new SaveService(new MemorySaveStore(), fixedTime);
            Simulation sim = FreshSim(25701);
            sim.State.Stock.Get(Catalog.HotDog).Qty = 0;
            sim.State.Stock.Receive(Catalog.HotDog, 10, 3.0, 12.5, 2);
            sim.State.Stock.Receive(Catalog.HotDog, 20, 4.0, 30.0);
            sim.State.Stock.Receive(Catalog.Buns, 8, 5.0, 2.4, 1);
            SaveState snap = new SaveState();
            sim.State.Save(snap);
            string json = svc.ToJson(new SaveFile { State = snap });
            Check("The save has a batches list per item, and still the old qty / avgQuality / avgCost totals", json.Contains("\"batches\"") && json.Contains("\"nights\"") && json.Contains("\"avgQuality\"") && snap.Stock[Catalog.HotDog].Qty == 30, "");
            Simulation loaded = Simulation.FromSave(svc.FromJson(json).State);
            List<Batch> hb = loaded.State.Stock.Batches(Catalog.HotDog);
            Check("Round trip keeps every batch (10 at 2 nights, 20 at 5 nights; quality and cost per portion)",
                hb.Count == 2 && hb[0].Qty == 10 && hb[0].Nights == 2 && Near(hb[0].Quality, 3.0, 1e-9) && Near(hb[0].Cost, 1.25, 1e-9) && hb[1].Qty == 20 && hb[1].Nights == 5 && Near(hb[1].Cost, 1.5, 1e-9)
                && loaded.State.Stock.Batches(Catalog.Buns).Count == 1 && loaded.State.Stock.Batches(Catalog.Buns)[0].Nights == 1, hb.Count + "");
            SaveState snap2 = new SaveState();
            loaded.State.Save(snap2);
            Check("Save -> load -> save gives identical JSON", svc.ToJson(new SaveFile { State = snap2 }) == json, "");
            Check("No version bump", Balance.Save.Version == 1, "");

            string old = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":5,\"stock\":{\"hotdog\":{\"qty\":14,\"avgQuality\":3.5,\"avgCost\":1.1},\"soda\":{\"qty\":0,\"avgQuality\":3,\"avgCost\":0.5}}}}";
            Simulation o = Simulation.FromSave(svc.FromJson(old).State);
            List<Batch> ob = o.State.Stock.Batches(Catalog.HotDog);
            Check("Old save (no batches): the pile becomes one batch with the full 5 nights, quality 3.5, $1.10", ob.Count == 1 && ob[0].Qty == 14 && ob[0].Nights == 5 && Near(ob[0].Quality, 3.5, 1e-9) && Near(ob[0].Cost, 1.1, 1e-9), "");
            Check("...an empty pile stays empty and remembers its cost", o.State.Stock.Qty(Catalog.Soda) == 0 && o.State.Stock.Batches(Catalog.Soda).Count == 0 && Near(o.State.Stock.AvgCost(Catalog.Soda), 0.5, 1e-9), "");

            string silly = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":5,\"stock\":{\"hotdog\":{\"qty\":99,\"avgQuality\":3,\"avgCost\":1,\"batches\":["
                + "{\"qty\":-4,\"quality\":3,\"cost\":1,\"nights\":2},{\"qty\":0,\"quality\":3,\"cost\":1,\"nights\":2},{\"qty\":5,\"quality\":9,\"cost\":-3,\"nights\":99},{\"qty\":6,\"quality\":0,\"cost\":1,\"nights\":-2}]}}}}";
            Simulation sl = Simulation.FromSave(svc.FromJson(silly).State);
            List<Batch> sb = sl.State.Stock.Batches(Catalog.HotDog);
            Check("Silly values: negative and zero batches dropped (2 left)", sb.Count == 2 && sl.State.Stock.Qty(Catalog.HotDog) == 11, sb.Count + "");
            Check("...nights clamped to 1 .. 8 (the walk-in nights, step 3.6), quality to 1-5, cost not below 0", sb[0].Nights == 8 && sb[1].Nights == 1 && Near(sb[0].Quality, 5.0, 1e-9) && Near(sb[1].Quality, 1.0, 1e-9) && sb[0].Cost >= 0, sb[0].Nights + "/" + sb[1].Nights);
        }

        // ------------------------------------------------------------------ bot

        private static void CheckStorageBot()
        {
            int received = 0, spoiled = 0, over = 0, nanDays = 0; double lowest = 1e9;
            for (uint seed = 1; seed <= 3; seed++)
            {
                Simulation sim = Simulation.NewGame(seed * 4177);
                sim.State.Tutorial.On = false;
                received += sim.State.Stock.Qty(Catalog.HotDog) + sim.State.Stock.Qty(Catalog.Soda);
                for (int d = 1; d <= 20; d++)
                {
                    BotBuy(sim);
                    RunDay(sim, BotBuy);
                    DayReport r = sim.LastReport;
                    spoiled += r.SpoiledPortions;
                    if (double.IsNaN(r.CloseCash)) nanDays++;
                    lowest = Math.Min(lowest, sim.Cash);
                    if (sim.IsGameOver) { over++; break; }
                    // "what sold yesterday + 20%", and never more than the cooler holds
                    for (double mult = 1.2; mult >= 0.4; mult -= 0.1)
                    {
                        sim.ClearOrder();
                        for (int i = 0; i < OrderProducts.Length; i++)
                        {
                            ProductDef p = Catalog.Product(OrderProducts[i]);
                            if (!sim.OwnsItem(p.ItemId)) continue;
                            int sold;
                            r.SoldByItem.TryGetValue(p.ItemId, out sold);
                            int want = (int)Math.Ceiling(sold * mult) - sim.State.Stock.Qty(p.ItemId);
                            if (want > 0) sim.SetPacks(p.Id, (want + p.Portions - 1) / p.Portions);
                        }
                        if (sim.OrderTotal() <= sim.Cash) break;
                    }
                    int ordered = 0;
                    for (int i = 0; i < OrderProducts.Length; i++) { ProductDef p = Catalog.Product(OrderProducts[i]); ordered += sim.PacksOrdered(p.Id) * p.Portions; }
                    received += ordered;
                    if (!sim.StartNextDay()) { received -= ordered; sim.ClearOrder(); sim.StartNextDay(); }
                }
            }
            double share = spoiled / (double)Math.Max(1, received);
            Console.WriteLine("  Storage bot (sold yesterday + 20%, 3 seeds x 20 days): received " + received + " portions, " + spoiled + " spoiled (" + F(share * 100) + "%), lowest cash " + F(lowest));
            Check("20-day bot that orders 'what sold yesterday + 20%' spoils less than 10% of its stock (" + F(share * 100) + "%)", share < 0.10, F(share * 100));
            Check("...and never goes bankrupt or shows NaN", over == 0 && nanDays == 0, over + " game overs, " + nanDays + " NaN days");
        }
    }
}
