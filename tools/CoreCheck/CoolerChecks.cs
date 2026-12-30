using System;
using System.Collections.Generic;
using System.Reflection;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for step 3.6 (walk-in cooler, Cash &amp; Carry, standing orders). See docs/specs/3.6-cooler-standing-orders.md section 7.</summary>
    internal static partial class Program
    {
        private static void CheckCooler36()
        {
            CheckWalkInBuy();
            CheckWalkInNights();
            CheckWalkInSellAndLease();
            CheckWalkInSaveAndLayout();
            CheckCashCarry();
            CheckStandingUnlock();
            CheckStandingDays();
            CheckStandingCuts();
            CheckStandingPartner();
            CheckStandingSaves();
            CheckCoolerBot();
            CheckCoolerStandUnchanged();
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>At the restaurant, day 2, open, plenty of cash.</summary>
        private static Simulation QResto(uint seed, bool walkIn = false, double cash = 8000)
        {
            Simulation s = CMove(seed, "office");
            s.State.Wallet.Cash = cash;
            if (walkIn && s.BuyWalkIn() == 0) throw new Exception("walk-in refused: " + s.CopyBlockReason("walkin"));
            return s;
        }

        private static void QMidnight(Simulation s)
        {
            RunDay(s, null);
            s.State.Wallet.Cash = Math.Max(s.Cash, 8000);
        }

        private static void QEmptyCooler(Simulation s)
        {
            foreach (MenuItemDef d in Catalog.Items) if (Simulation.UsesCooler(d.Id)) s.State.Stock.Get(d.Id).Qty = 0;
        }

        /// <summary>Clear tonight's order and fill the standing lines again (as the end-of-day screen does).</summary>
        private static void QFill(Simulation s)
        {
            s.ClearOrder();
            typeof(Simulation).GetMethod("FillStandingOrders", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(s, null);
        }

        private static void QPartner(Simulation s, string supplier)
        {
            SupplierRel r = s.State.Suppliers.Get(supplier);
            r.Points = 4000; r.Level = 3; r.LastBadDay = s.State.Day;
        }

        private static double QValue(Simulation s, string item)
        {
            double t = 0;
            foreach (Batch b in s.State.Stock.Batches(item)) t += b.Qty * b.Cost;
            return t;
        }

        // ------------------------------------------------------------------ walk-in

        private static void CheckWalkInBuy()
        {
            Simulation stand = CSim(9700);
            Check("Walk-in: refused at the stand (\"Only in a rented restaurant.\")",
                stand.CopyBlockReason("walkin") == "Only in a rented restaurant." && stand.BuyWalkIn() == 0 && !stand.HasWalkIn, stand.CopyBlockReason("walkin"));
            Simulation s = QResto(9701);
            s.State.Wallet.Cash = 1100;
            Check("Walk-in: refused without $1,200", s.CopyBlockReason("walkin") == "Not enough cash." && s.BuyWalkIn() == 0 && Near(s.Cash, 1100, 1e-9), s.CopyBlockReason("walkin"));
            s.State.Wallet.Cash = 5000;
            int size = s.CoolerSize;
            int uid = s.BuyWalkIn();
            Check("Walk-in: buying costs $1,200 and adds 500 to the cooler", uid != 0 && Near(s.Cash, 3800, 1e-9) && s.HasWalkIn && s.CoolerSize == size + 500, size + " -> " + s.CoolerSize);
            Check("Walk-in: only one", s.BuyWalkIn() == 0 && s.CopyBlockReason("walkin") == "You already have the walk-in cooler.", s.CopyBlockReason("walkin"));
            PlacedItem p = s.State.Furniture.ByUid(uid);
            Check("Walk-in: stands at x -4.0 to -2.0, z -7.5 to -6.0, fixed (no move, turn or colour), no kitchen route",
                Near(p.X, -3.0, 1e-9) && Near(p.Z, -6.75, 1e-9) && p.Def.Width(0) == 2.0 && p.Def.Depth(0) == 1.5 && s.MoveBlockReason(uid, -1, 0) != null && s.TurnBlockReason(uid) != null
                && s.RecolourBlockReason(uid, 1) != null && s.KitchenTilesText(uid, -3, -6.75, 0) == "", s.MoveBlockReason(uid, -1, 0));
            s.Undo();
            bool undone = !s.HasWalkIn && s.CoolerSize == size && Near(s.Cash, 5000, 1e-9);
            s.Redo();
            Check("Walk-in: undo and redo of buying it work", undone && s.HasWalkIn && Near(s.Cash, 3800, 1e-9), "");
        }

        private static void CheckWalkInNights()
        {
            int[] want = { 2, 3, 5, 8, 9, 10, 30, 60 };
            string got = "";
            bool nums = true;
            for (int i = 0; i < want.Length; i++) { SpoilGroup g = Catalog.SpoilGroups[i]; got += g.WalkInNights + " "; if (g.WalkInNights != want[i]) nums = false; }
            Check("Walk-in nights by group: A 2, B 3, C 5, D 8, E 9, F 10, G 30, H 60", nums, got);

            Simulation s = QResto(9702);
            s.State.Stock.Get(Catalog.HotDog).Qty = 0;
            s.AcceptStock(Catalog.HotDog, 5, 3.0, 5.0);
            bool before = s.State.Stock.Batches(Catalog.HotDog)[0].Nights == 5 && s.FreshNights(Catalog.HotDog) == 5;
            s.BuyWalkIn();
            Check("Walk-in: food already in stock keeps its nights", before && s.State.Stock.Batches(Catalog.HotDog)[0].Nights == 5, "");
            string[] items = { Catalog.Buns, Catalog.Burger, Catalog.Cheese, Catalog.Lemonade, Catalog.Coffee, Catalog.Soda };
            int[] nights = { 5, 8, 9, 10, 30, 60 };
            string seen = "";
            bool all = true;
            for (int i = 0; i < items.Length; i++)
            {
                s.State.Stock.Get(items[i]).Qty = 0;
                s.AcceptStock(items[i], 3, 3.0, 3.0);
                int n = s.State.Stock.Batches(items[i])[0].Nights;
                seen += n + " ";
                if (n != nights[i] || s.FreshNights(items[i]) != nights[i]) all = false;
            }
            Check("Walk-in: new batches get the walk-in nights (C to F), shelf food (G, H) is unchanged", all, seen);

            s.State.Stock.Get(Catalog.HotDog).Qty = 0;
            s.State.Suppliers.Pending = new PendingBad { Product = "bulk_hotdog", Packs = 1, Tier = 0, Paid = 30 };
            typeof(Simulation).GetMethod("ApplyBadBatch", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(s, new object[] { 1 });
            Check("Walk-in: a bad batch you keep has half the walk-in nights (4 for hot dogs)", s.State.Stock.Batches(Catalog.HotDog)[0].Nights == 4, s.State.Stock.Batches(Catalog.HotDog)[0].Nights.ToString());

            // the overnight delivery too
            QMidnight(s); QEmptyCooler(s);
            s.State.Suppliers.Get("bulk").LastBadDay = s.State.Day;
            s.SetPacks("bulk_hotdog", 1);
            s.StartNextDay();
            bool delivered = false;
            foreach (Batch b in s.State.Stock.Batches(Catalog.HotDog)) if (b.Nights == 8) delivered = true;
            Check("Walk-in: the overnight delivery arrives with walk-in nights", delivered, "");
        }

        private static void CheckWalkInSellAndLease()
        {
            Simulation s = QResto(9703, true);
            s.State.Owned.Add(Catalog.UpFridge2);
            QEmptyCooler(s);
            s.AcceptStock(Catalog.HotDog, 540, 3.0, 540.0);
            int uid = s.State.Furniture.MachineOf("walkin").Uid;
            Check("Walk-in: selling is refused when the fresh food would not fit",
                s.SellBlockReason(uid) == "Use or sell some fresh food first: 540 / 280 would not fit." && !s.Sell(uid) && s.HasWalkIn, s.SellBlockReason(uid));
            s.State.Stock.Get(Catalog.HotDog).Qty = 280;
            double cash = s.Cash;
            Check("Walk-in: sold for half ($600) when the food fits", s.Sell(uid) && Near(s.Cash - cash, 600, 1e-9) && !s.HasWalkIn && s.CoolerSize == 280, F(s.Cash - cash));

            Simulation l = QResto(9704, true);
            l.State.City.NightsRented = 10;
            QEmptyCooler(l);
            l.AcceptStock(Catalog.HotDog, 400, 3.0, 400.0);
            l.State.Stock.Get(Catalog.HotDog).Qty = 400;
            QMidnight(l);
            l.SetPacks("cc_hotdog", 1);
            int had = l.PacksOrdered("cc_hotdog"), stock = l.State.Stock.Qty(Catalog.HotDog);
            double paid = 0;
            foreach (PlacedItem it in l.State.Furniture.Items) paid += it.Paid;
            double deposit = l.State.City.Deposit, c0 = l.Cash;
            bool ended = l.EndLease();
            Check("Walk-in: ending the lease sells it with the furniture, the cooler shrinks, nothing is thrown out, its packs leave the order",
                ended && had == 1 && Near(l.Cash - c0, deposit + paid * 0.5, 1e-9) && paid >= 1200 && l.CoolerSize == 160 && l.State.Stock.Qty(Catalog.HotDog) == stock && l.PacksOrdered("cc_hotdog") == 0,
                F(l.Cash - c0) + " stock " + stock + " cooler " + l.CoolerSize);
            l.ClearOrder();
            l.StartNextDay();
            QMidnight(l); l.ClearOrder();
            l.State.Stock.Get(Catalog.HotDog).Qty = 400;
            l.SetPacks("bulk_hotdog", 1);
            Check("Walk-in: back at the stand, cooler food cannot be ordered until it fits", !l.AtRestaurant && l.PacksOrdered("bulk_hotdog") == 0 && l.PackBlockReason("bulk_hotdog") != null, l.PackBlockReason("bulk_hotdog"));
        }

        private static void CheckWalkInSaveAndLayout()
        {
            Simulation s = QResto(9705);
            List<int> uids = s.KitchenMachineUids();
            string tiles = s.KitchenTiles("grill") + "/" + s.KitchenTiles("drinks") + "/" + s.KitchenTilesOfUid(uids[0]);
            s.BuyWalkIn();
            string after = s.KitchenTiles("grill") + "/" + s.KitchenTiles("drinks") + "/" + s.KitchenTilesOfUid(uids[0]);
            Check("Walk-in: the kitchen's machines and tiles are the same after buying it, no second window", tiles == after && s.KitchenMachineUids().Count == uids.Count && !s.HasTill2, tiles + " " + after);

            QMidnight(s); s.ClearOrder();
            QEmptyCooler(s);
            s.AcceptStock(Catalog.HotDog, 7, 3.0, 7.0);
            s.StartNextDay();
            SaveState snap = s.MorningSnapshot;
            SaveService svc = new SaveService(new MemorySaveStore(), delegate { return "2026-12-21T10:00:00Z"; });
            Simulation o = Simulation.FromSave(svc.FromJson(svc.ToJson(new SaveFile { State = snap })).State);
            int max = 0;
            foreach (Batch b in o.State.Stock.Batches(Catalog.HotDog)) max = Math.Max(max, b.Nights);
            Check("Walk-in: kept by a save and load", o.HasWalkIn && o.CoolerSize == s.CoolerSize && Near(o.State.Furniture.MachineOf("walkin").Paid, 1200, 1e-9), "");
            Check("Walk-in: batch nights above the fridge nights survive a load", max == 7, max.ToString());
        }

        // ------------------------------------------------------------------ Cash & Carry

        private static void CheckCashCarry()
        {
            Simulation st = CSim(9710);
            RunDay(st, null);
            st.State.Wallet.Cash = 500;
            st.SetPacks("cc_soda", 1);
            Check("Cash & Carry: locked at the stand (\"Unlocks with a rented restaurant\")",
                !st.SupplierUnlocked("cashcarry") && st.SupplierLockedReason("cashcarry") == "Unlocks with a rented restaurant" && st.PacksOrdered("cc_soda") == 0, st.SupplierLockedReason("cashcarry"));

            Simulation s = QResto(9711);
            QMidnight(s); QEmptyCooler(s);
            s.SetPacks("cc_hotdog", 1); s.SetPacks("cc_soda", 1);
            string row = "";
            foreach (RestockRow r in s.AllProductsForRestock()) if (r.Product.Id == "cc_hotdog") row = r.Locked;
            Check("Cash & Carry: open at the restaurant; cooler packs need the walk-in, soda does not",
                s.SupplierUnlocked("cashcarry") && s.PacksOrdered("cc_hotdog") == 0 && s.PacksOrdered("cc_soda") == 1 && row == "Needs the walk-in cooler.", row);

            string[] ids = { "cc_hotdog", "cc_burger", "cc_fries", "cc_soda" };
            int[] portions = { 48, 48, 60, 48 };
            double[] price = { 51.00, 61.20, 25.50, 23.80 };
            string[] refs = { "bulk_hotdog", "butcher_burger", "bulk_fries", "bulk_soda" };
            bool table = true, cheap = true;
            for (int i = 0; i < ids.Length; i++)
            {
                ProductDef p = Catalog.Product(ids[i]);
                if (p == null || p.Portions != portions[i] || !Near(p.PackPrice, price[i], 1e-9) || p.Quality != 3 || p.SupplierId != "cashcarry") table = false;
                else if (p.PerPortion > Catalog.Product(refs[i]).PerPortion * 0.85 + 1e-9) cheap = false;
            }
            Check("Cash & Carry: packs and prices as the spec's table, 3 stars", table, "");
            Check("Cash & Carry: each portion at least 15% below the cheapest wholesale price", cheap, "");
            s.State.Suppliers.Get("cashcarry").Points = 4000;
            ProductDef soda = Catalog.Product("cc_soda");
            s.SetTier("cc_soda", 1);
            Check("Cash & Carry: no tier choice (Standard only), the level discount applies",
                !s.HasTierChoice(soda) && s.TierBlockReason(soda, 1) == "Standard only" && s.TierOf("cc_soda") == 0 && Near(s.PackPriceNow(soda), 21.42, 1e-9), F(s.PackPriceNow(soda)));
            s.State.Suppliers.Get("cashcarry").Points = 0;
            s.State.Suppliers.Get("cashcarry").Level = 0;
            s.SetPacks("cc_soda", 4);
            s.StartNextDay();
            Check("Cash & Carry: 1 loyalty point per dollar", s.SupplierPoints("cashcarry") == 95, s.SupplierPoints("cashcarry").ToString());
            Check("Cash & Carry: the wholesale bad-batch chance, like Bulk Foods", Balance.Loyalty.IsWholesale("cashcarry") && Balance.Loyalty.IsWholesale("bulk") && !Balance.Loyalty.IsWholesale("butcher")
                && Near(s.BadBatchChance("cashcarry"), Balance.Loyalty.BadBulk, 1e-9) && Near(s.BadBatchChance("bulk"), Balance.Loyalty.BadBulk, 1e-9), F(s.BadBatchChance("cashcarry")));
        }

        // ------------------------------------------------------------------ standing orders

        private static void CheckStandingUnlock()
        {
            Simulation st = CSim(9720);
            Check("Standing: at the stand a supplier below Partner is refused", !st.StandingUnlocked && !st.AddStanding("bulk_hotdog")
                && st.StandingSupplierReason("bulk") == "Standing orders unlock with a rented restaurant, or at Partner level with this supplier.", st.StandingSupplierReason("bulk"));
            QPartner(st, "bulk");
            Check("Standing: at the stand a Partner supplier is allowed, others still refused",
                st.StandingUnlocked && st.AddStanding("bulk_hotdog") && !st.AddStanding("bulk_hotdog") && !st.AddStanding("butcher_hotdog") && st.StandingStatus("bulk_hotdog") == "Active", st.StandingStatus("bulk_hotdog"));
            st.State.Suppliers.Get("bulk").Points = 100;
            QMidnight(st);
            Check("Standing: when the level drops the line is kept but skipped with the reason",
                st.State.Standing.Find("bulk_hotdog") != null && st.PacksOrdered("bulk_hotdog") == 0 && st.StandingStatus("bulk_hotdog") == Simulation.StandingLockedText && st.StandingSkippedLines.Count == 1,
                string.Join(" ", st.StandingSkippedLines.ToArray()));
            Simulation s = QResto(9721);
            Check("Standing: at a restaurant every open supplier is allowed", s.AddStanding("bulk_hotdog") && s.AddStanding("butcher_hotdog") && s.AddStanding("cc_soda") && s.StandingStatus("cc_soda") == "Active", "");
            Check("Standing: a new line is 1 pack, every day; packs stay 1-10; the last day cannot be switched off", DayMaskCheck(s), "");
        }

        private static bool DayMaskCheck(Simulation s)
        {
            StandingLine l = s.State.Standing.Find("cc_soda");
            bool ok = l.Packs == 1 && l.Days == 127;
            s.SetStandingPacks("cc_soda", 25); ok &= l.Packs == 10;
            s.SetStandingPacks("cc_soda", 0); ok &= l.Packs == 1;
            for (int d = 0; d < 7; d++) s.SetStandingDay("cc_soda", d, false);
            return ok && l.Days == 64;
        }

        private static void CheckStandingDays()
        {
            Simulation s = QResto(9722);
            s.AddStanding("cc_soda", 1);
            for (int d = 1; d < 7; d++) s.SetStandingDay("cc_soda", d, false);
            s.AddStanding("bulk_soda", 1);
            int fills = 0, wrong = 0;
            for (int n = 0; n < 14; n++)
            {
                QMidnight(s);
                bool monday = Simulation.Weekday(s.State.Day + 1) == 0;
                if ((s.PacksOrdered("cc_soda") > 0) != monday) wrong++;
                if (s.PacksOrdered("cc_soda") > 0) fills++;
                if (s.PacksOrdered("bulk_soda") != 1) wrong++;
                if (!s.StartNextDay()) throw new Exception("no next day");
            }
            Check("Standing: a Monday-only line fills twice in 14 days, on the night before a Monday; a daily line fills every night", fills == 2 && wrong == 0 && Simulation.Weekday(1) == 0 && Simulation.Weekday(7) == 6, fills + " fills, " + wrong + " wrong");

            QMidnight(s);
            Check("Standing: the fill says what it added", s.StandingFilledLines.Count == 1 && s.StandingFilledLines[0].StartsWith("Standing orders added: ") && s.StandingFilledLines[0].Contains("1 case of soda"), string.Join(" ", s.StandingFilledLines.ToArray()));
            s.SetPacks("bulk_soda", 3); s.SetPacks("corner_soda", 2);
            Check("Standing: changes to the order after the fill are kept", s.PacksOrdered("bulk_soda") == 3 && s.PacksOrdered("corner_soda") == 2, "");
            s.StartNextDay();
            QMidnight(s);
            s.ReorderLast();
            Check("Standing: Reorder last still replaces the order", s.PacksOrdered("bulk_soda") == 3 && s.PacksOrdered("corner_soda") == 2, s.PacksOrdered("bulk_soda") + " " + s.PacksOrdered("corner_soda"));
            s.ClearOrder();
            s.SetStandingPaused(true);
            s.StartNextDay();
            QMidnight(s);
            Check("Standing: Pause all fills nothing", s.OrderTotal() == 0 && s.StandingFilledLines.Count == 0 && s.StandingStatus("bulk_soda") == "Paused.", "");
        }

        private static void CheckStandingCuts()
        {
            Simulation s = QResto(9723, true);
            s.State.Owned.Add(Catalog.UpFryer);
            s.State.Owned.Add(Catalog.UpHerbFries);   // so the herbs are only out of season
            s.AddStanding("cc_hotdog", 1);
            s.State.Standing.Lines.Add(new StandingLine { Product = "farm_herbs" });
            s.State.Standing.Lines.Add(new StandingLine { Product = "roaster_beans" });
            QMidnight(s);
            s.State.Day = 30;   // the delivery is not in spring
            s.Sell(s.State.Furniture.MachineOf("walkin").Uid);
            s.State.Furniture.Items.RemoveAll(p => p.Def.Machine == "walkin");
            QFill(s);
            string skipped = string.Join(" | ", s.StandingSkippedLines.ToArray());
            Check("Standing: skips a line that needs the walk-in, is not on the menu or is out of season, with a reason each",
                s.OrderTotal() == 0 && s.StandingSkippedLines.Count == 3 && skipped.Contains("needs the walk-in cooler") && skipped.Contains("not on your menu") && skipped.Contains("out of season"), skipped);

            Simulation c = CSim(9724);
            QPartner(c, "bulk");
            c.AddStanding("bulk_hotdog", 3);
            RunDay(c, null);
            c.State.Wallet.Cash = 1000;
            QEmptyCooler(c);
            c.AcceptStock(Catalog.HotDog, 130, 3.0, 130.0, 5);
            QFill(c);
            Check("Standing: the cooler cuts a line (\"Hot dogs: 1 of 3 packs added (cooler full).\")",
                c.PacksOrdered("bulk_hotdog") == 1 && c.StandingSkippedLines.Count == 1 && c.StandingSkippedLines[0] == "Hot dogs: 1 of 3 packs added (cooler full).", string.Join(" ", c.StandingSkippedLines.ToArray()));
            QEmptyCooler(c);
            c.State.Wallet.Cash = 60;   // two packs at $26.40 = $52.80
            QFill(c);
            Check("Standing: cash cuts a line to what it covers", c.PacksOrdered("bulk_hotdog") == 2 && c.OrderTotal() <= 60 && c.StandingSkippedLines[0] == "Hot dogs: 2 of 3 packs added (not enough cash).", string.Join(" ", c.StandingSkippedLines.ToArray()));
            c.State.Wallet.Cash = -5;
            QFill(c);
            Check("Standing: with no money nothing is added", c.PacksOrdered("bulk_hotdog") == 0 && c.OrderTotal() == 0, "");

            Simulation t = QResto(9725);
            QPartner(t, "butcher");
            t.AddStanding("butcher_burger", 1);
            t.State.Owned.Add(Catalog.UpBurger);
            if (t.State.Standing.Find("butcher_burger") == null) t.AddStanding("butcher_burger", 1);
            t.SetStandingTier("butcher_burger", 2);
            QMidnight(t); QEmptyCooler(t); QPartner(t, "butcher");
            QFill(t);
            bool reserve = t.TierOf("butcher_burger") == 2 && t.PacksOrdered("butcher_burger") == 1;
            t.State.Suppliers.Get("butcher").Points = 0;
            QFill(t);
            Check("Standing: the line's tier is used, and drops to Standard when the level no longer allows it", reserve && t.TierOf("butcher_burger") == 0 && t.PacksOrdered("butcher_burger") == 1, "");
        }

        private static void CheckStandingPartner()
        {
            Simulation s = CSim(9730);
            QPartner(s, "butcher");
            s.AddStanding("butcher_hotdog", 2);
            RunDay(s, null);
            s.State.Wallet.Cash = 1000;
            QEmptyCooler(s);
            QPartner(s, "butcher");
            QFill(s);
            ProductDef p = Catalog.Product("butcher_hotdog");
            Check("Partner standing: 2% more off on top of 10% ($18.00 -> $15.84)", Near(s.PackPriceNow(p), 16.20, 1e-9) && Near(s.OrderTotal(), 31.68, 1e-9) && s.StandingBonusApplies("butcher_hotdog"), F(s.OrderTotal()));
            s.SetPacks("butcher_hotdog", 3);
            double total = 2 * 15.84 + 16.20;
            Check("Partner standing: only the standing packs get it", Near(s.OrderTotal(), total, 1e-9) && Near(s.OrderLineCost("butcher_hotdog", 1), 15.84, 1e-9), F(s.OrderTotal()));
            double cash = s.Cash, value = QValue(s, Catalog.HotDog);
            int points = s.SupplierPoints("butcher");
            s.State.Suppliers.Get("butcher").LastBadDay = s.State.Day;
            s.StartNextDay();
            Check("Partner standing: payment, stock cost and points use the same number",
                Near(cash - s.Cash, total, 1e-9) && Near(QValue(s, Catalog.HotDog) - value, total, 1e-6) && s.SupplierPoints("butcher") - points == (int)Math.Floor(total * 2),
                F(cash - s.Cash) + " " + F(QValue(s, Catalog.HotDog) - value) + " " + (s.SupplierPoints("butcher") - points));
            RunDay(s, null);
            Check("Day report: \"Standing orders: 1 line delivered ($31.68).\"", s.LastReport.StandingLine == "Standing orders: 1 line delivered ($31.68).", s.LastReport.StandingLine);

            Simulation r = QResto(9731);
            r.AddStanding("bulk_soda", 1);
            QMidnight(r);
            Check("Standing: no extra discount below Partner", Near(r.OrderTotal(), 14.0, 1e-9) && !r.StandingBonusApplies("bulk_soda"), F(r.OrderTotal()));
        }

        private static void CheckStandingSaves()
        {
            SaveService svc = new SaveService(new MemorySaveStore(), delegate { return "2026-12-21T10:00:00Z"; });
            Simulation s = QResto(9740);
            s.AddStanding("bulk_soda", 4);
            s.SetStandingDay("bulk_soda", 6, false);
            s.AddStanding("bulk_hotdog", 2);
            s.SetStandingPaused(true);
            QMidnight(s); s.StartNextDay();
            string json = svc.ToJson(new SaveFile { State = s.MorningSnapshot });
            Simulation o = Simulation.FromSave(svc.FromJson(json).State);
            StandingLine l = o.State.Standing.Find("bulk_soda");
            SaveState again = new SaveState();
            o.State.Save(again);
            // (a second load: the first one after moving in also tidies the old "extra_table" flag, as before this step)
            string json2 = svc.ToJson(new SaveFile { State = again });
            SaveState third = new SaveState();
            Simulation.FromSave(svc.FromJson(json2).State).State.Save(third);
            Check("Standing: save round trip (lines, days, pause)", o.State.Standing.Paused && o.State.Standing.Lines.Count == 2 && l != null && l.Packs == 4 && l.Days == 63 && svc.ToJson(new SaveFile { State = third }) == json2 && json.Contains("\"standing\""), "");

            Simulation old = Simulation.FromSave(svc.FromJson("{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":5}}").State);
            SaveState fresh = new SaveState();
            old.State.Save(fresh);
            Check("Standing: an old save has none, and none is written", old.State.Standing.Lines.Count == 0 && !old.State.Standing.Paused && fresh.Standing == null, "");

            string silly = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":5,\"standing\":{\"paused\":false,\"lines\":["
                + "{\"product\":\"nope\",\"packs\":2},null,{\"product\":\"bulk_soda\",\"packs\":99,\"tier\":7,\"days\":0},{\"product\":\"bulk_soda\",\"packs\":3},{\"product\":\"bulk_hotdog\",\"packs\":-4,\"tier\":-1,\"days\":300}]}}}";
            Simulation x = Simulation.FromSave(svc.FromJson(silly).State);
            List<StandingLine> xl = x.State.Standing.Lines;
            Check("Standing: silly saves are fixed (unknown and duplicate dropped, packs 1-10, tier 0-2, bad days = every day)",
                xl.Count == 2 && xl[0].Product == "bulk_soda" && xl[0].Packs == 10 && xl[0].Tier == 2 && xl[0].Days == 127 && xl[1].Packs == 1 && xl[1].Tier == 0 && xl[1].Days == 127, xl.Count.ToString());
        }

        // ------------------------------------------------------------------ the bot and the stand

        private static void CheckCoolerBot()
        {
            Simulation s = QResto(9750, true, 4000);
            s.AddStanding("cc_hotdog", 1);
            foreach (int d in new[] { 1, 3, 5, 6 }) s.SetStandingDay("cc_hotdog", d, false);   // Mon, Wed, Fri
            s.AddStanding("cc_soda", 1);
            foreach (int d in new[] { 1, 2, 4, 5, 6 }) s.SetStandingDay("cc_soda", d, false);  // Mon, Thu
            int days = 0, received = s.State.Stock.CoolerUsed(), spoiled = 0, served = 0, deliveries = 0;
            for (int n = 0; n < 28 && s.Phase != DayPhase.GameOver; n++)
            {
                RunDay(s, null);
                days++;
                served += s.LastReport.Served;
                foreach (KeyValuePair<string, int> kv in s.LastReport.SpoiledByItem) if (Simulation.UsesCooler(kv.Key)) spoiled += kv.Value;
                if (s.Phase == DayPhase.GameOver) break;
                if (s.PacksOrdered("cc_hotdog") > 0) { received += 48 * s.PacksOrdered("cc_hotdog"); deliveries++; }
                if (!s.StartNextDay()) { s.ClearOrder(); s.StartNextDay(); }
            }
            double share = received > 0 ? spoiled / (double)received : 0;
            Check("28-day restaurant bot with the walk-in, Cash & Carry and two standing orders: no game over, under 10% of cooler stock spoils",
                days == 28 && s.Phase != DayPhase.GameOver && deliveries >= 11 && share < 0.10, days + " days, served " + served + ", cooler in " + received + ", spoiled " + spoiled + ", cash " + F(s.Cash));
        }

        private static void CheckCoolerStandUnchanged()
        {
            // recorded by running HStandRun on the step 3.5 code; the first one again after the whole-story check (Chapter 1 ends sooner there, so its reward and brioche buns come sooner)
            string[] before = { "507 served, cash 474.01, team 5", "414 served, cash 214.50, team 5", "399 served, cash 166.00, team 5" };
            for (int i = 0; i < before.Length; i++)
            {
                int ch;
                string now = HStandRun((uint)(9761 + i), out ch);
                Check("The stand before Chapter 3 plays as in step 3.5 (seed " + (9761 + i) + ")", now == before[i] && ch < 3, now);
            }
        }
    }
}
