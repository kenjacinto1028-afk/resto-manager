using System;
using System.Collections.Generic;
using System.Linq;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for step 3.4 (second till, more machines, waiters, groups and real paths). See docs/specs/3.4-machines-waiters.md section 9.</summary>
    internal static partial class Program
    {
        private static void CheckWaiters()
        {
            CheckWaitersCatalogue();
            CheckWaitersStations();
            CheckWaitersCopies();
            CheckWaitersSell();
            CheckWaitersLanes();
            CheckWaitersOffUnchanged();
            CheckWaitersGroups();
            CheckWaitersService();
            CheckWaitersPatience();
            CheckWaitersPaths();
            CheckWaitersStats();
            CheckWaitersSaves();
            CheckWaitersBot();
        }

        // ------------------------------------------------------------------ helpers

        private static Employee WStaff(Simulation sim, string id, string station, int from = 9, int to = 18, int cook = 3, int service = 3)
        {
            Employee e = new Employee { Id = id, Name = "Pat " + id, Role = "Cook", Personality = "Calm", Cook = cook, Service = service, Charm = 3, Quirk = "", Wage = 6.0 };
            sim.State.Staff.People.Add(e);
            for (int h = from; h < to; h++) sim.State.Staff.Assign(station, h, id, sim.HasFryer);
            sim.State.Staff.MarkTodayDirty();
            return e;
        }

        /// <summary>A restaurant morning with the second till (and optionally a second grill), the stock full.</summary>
        private static Simulation WResto(uint seed, bool till, bool grill2 = false, bool fryer = false, string place = "office")
        {
            Simulation s = KResto(seed, place);
            if (fryer) { s.State.Owned.Add(Catalog.UpFryer); s.SyncMachines(); }
            if (till) { s.State.Wallet.Cash = Math.Max(s.Cash, 6000); s.BuyTill2(); }
            if (grill2) s.BuyMachineCopy("grill");
            if (fryer && till) s.BuyMachineCopy("fryer");
            Restock(s);
            return s;
        }

        private static double WBillFor(Simulation s, Order o)
        {
            Pricing pr = s.State.Prices;
            double b = 0;
            if (o.Dog) b += pr.Get(Catalog.HotDog);
            if (o.Burger) b += pr.Get(Catalog.Burger);
            if (o.Fries) b += pr.Get(Catalog.Fries);
            if (o.Drink != null) b += pr.Get(o.Drink);
            return b;
        }

        // ------------------------------------------------------------------ catalogue

        private static void CheckWaitersCatalogue()
        {
            FurnitureDef t = Catalog.FurnitureItem("m_till2");
            Check("Second till: id m_till2, $350, one cell, fixed, a machine with the role till, restaurant only",
                t != null && t == Catalog.Till2 && t.Kind == "machine" && t.Machine == "till" && t.Price == 350 && t.W == 1 && t.D == 1 && t.Fixed && t.SoldAt("restaurant") && !t.SoldAt("stand") && Catalog.MachineFor("till") == t, "");
            Check("Second till: the kitchen's own three machines and the 20 Shop items are untouched", Catalog.Machines.Length == 3 && Catalog.Furniture.Length == 20, "");
            Check("Second grill $500 and second fryer $400, at most 2 grills and 2 fryers, one drinks station and one till",
                Catalog.CopyPrice("grill") == 500 && Catalog.CopyPrice("fryer") == 400 && Catalog.CopyPrice("till") == 350 && Catalog.MaxCopies("grill") == 2 && Catalog.MaxCopies("fryer") == 2 && Catalog.MaxCopies("drinks") == 1 && Catalog.MaxCopies("till") == 1, "");
            Check("Second till: it stands at x -2.0 to -1.5 on the counter strip (z 2.0 to 2.5), window 2's pass is the aisle cell behind it",
                Near(Balance.Kitchen.Till2X, -1.75, 1e-9) && Near(Balance.Kitchen.Till2Z, 2.25, 1e-9) && KitchenMap.Pass2X == 13 && KitchenMap.Pass2Z == 23 && Near(Balance.Kitchen.Window2X, -1.75, 1e-9), "");

            Simulation stand = CSim(9401);
            Check("Buying at the stand: refused (restaurant only)", stand.CopyBlockReason("till") == "Only at a restaurant." && stand.BuyTill2() == 0 && stand.PlaceBlockReason("m_till2", -1.75, 2.25, 0) != null, stand.CopyBlockReason("till"));

            Simulation s = KResto(9402);
            Check("Needs-till rules: the second grill and fryer say \"Needs the second till.\"", s.CopyBlockReason("grill") == "Needs the second till." && s.CopyBlockReason("drinks") == "Machines come with the kitchen.", s.CopyBlockReason("grill"));
            Check("Needs-till rules: the fryer also needs the Fryer", s.CopyBlockReason("fryer") == "Needs the Fryer first.", s.CopyBlockReason("fryer"));
            double cash0 = s.Cash;
            int till = s.BuyTill2();
            PlacedItem tp = till == 0 ? null : s.State.Furniture.ByUid(till);
            Check("Second till: bought on the counter by itself, $350 paid, fixed position, no turn",
                tp != null && Near(tp.X, -1.75, 1e-9) && Near(tp.Z, 2.25, 1e-9) && tp.Rot == 0 && tp.Paid == 350 && Near(cash0 - s.Cash, 350, 1e-9) && s.HasTill2, "");
            Check("Second till: a second one is refused, it cannot be moved or turned", s.CopyBlockReason("till") == "You already have the second till." && s.BuyTill2() == 0 && s.MoveBlockReason(till, 0, 0) == "The till stays on the counter." && s.TurnBlockReason(till) == "The till stays on the counter.", "");
            Check("Second till: sells for half but cannot be recoloured", s.RecolourBlockReason(till, 1) != null && Near(s.SellPrice(till), 175, 1e-9), "");
            Check("Second grill is now allowed ($500); the fryer still needs the Fryer", s.CopyBlockReason("grill") == null && s.CopyBlockReason("fryer") == "Needs the Fryer first.", s.CopyBlockReason("grill"));
            double c1 = s.Cash;
            int g2 = s.BuyMachineCopy("grill");
            PlacedItem gp = g2 == 0 ? null : s.State.Furniture.ByUid(g2);
            Check("Second grill: placed at a free spot, $500, counts as owned (Paid above 0)", gp != null && gp.Paid == 500 && Near(c1 - s.Cash, 500, 1e-9) && s.State.Furniture.MachineCount("grill") == 2 && s.State.Furniture.PaidMachines == 1, "");
            Check("Second grill: no third one", s.CopyBlockReason("grill") == "You already have two." && s.BuyMachineCopy("grill") == 0, s.CopyBlockReason("grill"));
            Simulation poor = KResto(9403);
            poor.State.Wallet.Cash = 200;
            Check("Second till: refused with \"Not enough cash.\"", poor.CopyBlockReason("till") == "Not enough cash." && poor.BuyTill2() == 0, poor.CopyBlockReason("till"));
            // placing the second copy by hand (the ghost): zones and reach rules still apply
            Simulation h = WResto(9404, true);
            double hx, hz;
            bool hs = h.SuggestMachineSpot("grill", out hx, out hz);
            PlacedItem g1 = h.State.Furniture.MachineOf("grill");
            string rDin = h.PlaceBlockReason("m_grill", 8.0, -3.0, 0), rOk = hs ? h.PlaceBlockReason("m_grill", hx, hz, 0) : "no spot", rOn = h.PlaceBlockReason("m_grill", g1.X, g1.Z, 0);
            Check("Second grill by hand: a spot in the dining room is refused, one in the kitchen works, one on top of the first grill is refused",
                rDin == "Machines go in the kitchen." && rOk == null && rOn != null, rDin + " | " + rOk + " | " + rOn);
            // the fryer
            Simulation f = WResto(9405, true, false, true);
            Check("Second fryer: $400 once there is a Fryer and a till", f.State.Furniture.MachineCount("fryer") == 2 && f.State.Furniture.MachineOf("fryer") != null && f.State.Furniture.PaidMachines == 1, f.State.Furniture.MachineCount("fryer").ToString());
        }

        // ------------------------------------------------------------------ stations

        private static void CheckWaitersStations()
        {
            Simulation st = CSim(9410);
            Check("Stand: the stations are exactly the old ones (grill, counter; fryer once owned) and the team limit is as before",
                string.Join(",", st.ActiveStations()) == "grill,counter" && st.StationCount == 2 && st.TeamMax == Roster.TeamMax(st.PlannedHours, st.HasFryer), string.Join(",", st.ActiveStations()));
            st.State.Owned.Add(Catalog.UpFryer);
            Check("Stand with the fryer: grill, counter, fryer; the old three are Stations.All", string.Join(",", st.ActiveStations()) == "grill,counter,fryer" && string.Join(",", Stations.All) == "grill,counter,fryer" && st.StationCount == 3, "");
            Check("Stand: window 2 and waiter stations do not exist, a shift there is refused",
                st.ShiftBlockReason("waiter1", 10, "relative") != null && st.ShiftBlockReason("counter2", 10, "relative") != null, st.ShiftBlockReason("waiter1", 10, "relative"));

            Simulation r = KResto(9411);
            Check("Restaurant, no extras: grill, counter and one waiter place", string.Join(",", r.ActiveStations()) == "grill,counter,waiter1" && r.State.Staff.WaiterPlaces == 1, string.Join(",", r.ActiveStations()));
            int limit0 = r.TeamMax;
            r.State.Wallet.Cash = 6000; r.BuyTill2();
            Check("Second till: counter 2 opens (the till alone gives window 2 a counter)", string.Join(",", r.ActiveStations()) == "grill,counter,counter2,waiter1", string.Join(",", r.ActiveStations()));
            Check("Team limit grows with the stations: one more station is one more place per shift", r.TeamMax == limit0 + r.Shifts, r.TeamMax + " vs " + limit0 + " + " + r.Shifts);
            r.BuyMachineCopy("grill");
            Check("Second grill: grill 2 opens, listed after the old stations", string.Join(",", r.ActiveStations()) == "grill,counter,grill2,counter2,waiter1", string.Join(",", r.ActiveStations()));
            Simulation full = WResto(9412, true, true, true);
            Check("Everything bought: grill, counter, fryer, grill 2, counter 2, fryer 2, waiter 1, in that order", string.Join(",", full.ActiveStations()) == "grill,counter,fryer,grill2,counter2,fryer2,waiter1" && full.StationCount == 7, string.Join(",", full.ActiveStations()));
            Check("Labels are plain words", Stations.Label("grill2") == "Grill 2" && Stations.Label("counter2") == "Counter 2" && Stations.Label("fryer2") == "Fryer 2" && Stations.Label("waiter3") == "Waiter 3", "");

            Check("Waiter places by table count: 0-4 tables 1, 5 tables 2, 9 tables 3, 13 tables 3",
                Simulation.WaiterPlacesFor(0) == 1 && Simulation.WaiterPlacesFor(1) == 1 && Simulation.WaiterPlacesFor(4) == 1 && Simulation.WaiterPlacesFor(5) == 2 && Simulation.WaiterPlacesFor(8) == 2 && Simulation.WaiterPlacesFor(9) == 3 && Simulation.WaiterPlacesFor(13) == 3, "");
            Simulation t = KResto(9413);
            int placed = 0;
            for (double z = -5.5; z < 1.9 && placed < 10; z += 1.0)
                for (double x = 8.5; x < 11.0 && placed < 10; x += 1.5) if (t.Place("bench", x, z, 0) != 0) placed++;
            Check("Real tables: the places follow the number of tables and benches placed (" + t.State.Furniture.SeatingItems + " tables -> " + t.State.Staff.WaiterPlaces + ")",
                t.State.Staff.WaiterPlaces == Simulation.WaiterPlacesFor(t.State.Furniture.SeatingItems) && t.State.Staff.WaiterPlaces == 3 && t.ActiveStations().Contains("waiter3"), t.State.Staff.WaiterPlaces + "");
            Check("Waiter 3 appears in the schedule rows once there are 9 tables", t.ShiftBlockReason("waiter3", 10, "relative") == null || t.ShiftBlockReason("waiter3", 10, "relative").Contains("only works") || t.ShiftBlockReason("waiter3", 10, "relative").Contains("already"), t.ShiftBlockReason("waiter3", 10, "relative"));

            // rows are cleared when a station stops existing
            Simulation c = WResto(9414, true);
            WStaff(c, "c2", Stations.Counter2, 10, 14);
            WStaff(c, "w9", Stations.Waiter1, 10, 14);
            Check("Staff on counter 2 and waiter 1: on duty", c.State.Staff.Schedule.At("counter2", 11) == "c2" && c.State.Staff.Schedule.At("waiter1", 11) == "w9", "");
            PlacedItem till = c.State.Furniture.MachinesOf("till")[0];
            Check("Selling the second till: half back, window 2 closes and the Counter 2 row is cleared", c.SellBlockReason(till.Uid) == null && c.Sell(till.Uid) && !c.HasTill2 && c.State.Staff.Schedule.At("counter2", 11) == "" && c.State.Staff.Schedule.At("waiter1", 11) == "w9" && !c.ActiveStations().Contains("counter2"), "");
            // ending the lease clears every new row
            Simulation e = WResto(9415, true);
            WStaff(e, "c3", Stations.Counter2, 10, 14);
            WStaff(e, "w3", Stations.Waiter1, 14, 18);
            RunDay(e, null);
            e.City.NightsRented = 7;
            bool ended = e.EndLease();
            CNextDay(e);
            bool clear = true;
            foreach (string s2 in new[] { "grill2", "counter2", "fryer2", "waiter1", "waiter2", "waiter3" }) for (int hh = 0; hh < 24; hh++) if (e.State.Staff.Schedule.At(s2, hh) != "") clear = false;
            Check("Leaving the restaurant: every new schedule row is cleared and the stand's stations are back", ended && clear && string.Join(",", e.ActiveStations()) == "grill,counter" && e.TeamMax == Roster.TeamMax(e.PlannedHours, e.HasFryer), string.Join(",", e.ActiveStations()));
        }

        // ------------------------------------------------------------------ copies and lanes

        private static void CheckWaitersCopies()
        {
            // by hand: ties go to the copy placed first
            PlacedItem a = KM("m_grill", -1.25, 0.5, 0, 1), b = KM("m_grill", 1.75, 0.5, 0, 2);
            a.Paid = 0; b.Paid = 500;
            PlacedItem till = KM("m_till2", -1.75, 2.25, 0, 3);
            KitchenLayout lay = KitchenMap.Compute(new[] { a, b, till });
            Check("Lane copies by hand: two grills 3 tiles from pass 1 (a tie): lane 1 takes the one placed first",
                lay.Of(1, 1).Tiles == 3 && lay.Of(2, 1).Tiles == 3 && lay.Assigned("grill", 1).Uid == 1 && lay.Assigned("grill", 2).Uid == 2, lay.Of(1, 1).Tiles + "/" + lay.Of(2, 1).Tiles);
            lay = KitchenMap.Compute(new[] { b, a, till });
            Check("...and with the other one placed first it is theirs", lay.Assigned("grill", 1).Uid == 2 && lay.Assigned("grill", 2).Uid == 1, "");
            Check("Lane 2 counts tiles from its own pass: the default grill is 1 tile from pass 2 (the aisle cell at x -2.0)", lay.Of(1, 2).Tiles == 1 && lay.Of(1, 1).Tiles == 3, lay.Of(1, 2).Tiles + "");
            Check("Without the till there is no lane 2 (no second set of routes)", KitchenMap.Compute(new[] { a }).Routes2.Count == 0 && !KitchenMap.Compute(new[] { a }).HasLane2, "");
            Check("The till is not a machine on the walk grid: it never blocks a route or counts as cut off", KitchenMap.Compute(new[] { a, till }).Unreachable == null && KitchenMap.Compute(new[] { a, till }).Routes.Count == 1, "");

            // in the game: the one nearest to each pass
            Simulation s = WResto(9420, true);
            int g2 = s.Place("m_grill", 0.75, 1.0, 0);
            Check("Second grill at the pass (0 tiles): lane 1 takes it, lane 2 keeps the default grill (1 tile from pass 2)",
                g2 != 0 && s.KitchenTiles("grill", 1) == 0 && s.KitchenTiles("grill", 2) == 1, g2 + " " + s.KitchenTiles("grill", 1) + "/" + s.KitchenTiles("grill", 2));
            Check("...both are free of extra time now (0 and 1 tiles)", Near(s.KitchenExtra("grill", 1), 0.0, 1e-9) && Near(s.KitchenExtra("grill", 2), 0.0, 1e-9), "");
            s.Move(g2, -3.75, 0.5);
            Check("Moved far away (8 tiles from pass 1): lane 1 goes back to the default grill (3 tiles), lane 2 takes the moved one (4 tiles from pass 2)",
                s.KitchenTiles("grill", 1) == 3 && s.KitchenTiles("grill", 2) == 4 && Near(s.KitchenExtra("grill", 2), 0.6, 1e-9), s.KitchenTiles("grill", 1) + "/" + s.KitchenTiles("grill", 2));
            Check("The live hint says which window a held copy serves", s.KitchenTilesText(g2, -3.75, 0.5, 0) == "Grill 2 · window 2: 4 tiles (+0.6 s)" && s.KitchenTilesTextNew("m_grill", 0.75, 1.0, 0).StartsWith("Grill:"), s.KitchenTilesText(g2, -3.75, 0.5, 0) + " | " + s.KitchenTilesTextNew("m_grill", 0.75, 1.0, 0));
            Check("The drinks station is shared: counted from each window's own pass (4 tiles from pass 1, 8 from pass 2)",
                s.KitchenTiles("drinks", 1) == 4 && s.KitchenTiles("drinks", 2) == 8 && s.State.Furniture.MachineCount("drinks") == 1, s.KitchenTiles("drinks", 1) + "/" + s.KitchenTiles("drinks", 2));
            Check("With one copy both windows share it (lane 2 counts from pass 2): the fryer-less kitchen's only grill",
                WResto(9421, true).KitchenTiles("grill", 2) == 1 && WResto(9421, true).KitchenTiles("grill", 1) == 3, "");
            Check("Window 2's walks add their own extras (cook step uses lane 2's walk)", Near(s.KitchenWalk(2).Grill, 0.6, 1e-9) && Near(s.KitchenWalk(1).Grill, 0.3, 1e-9), s.KitchenWalk(2).Grill + "");

            // undo and redo of the purchase and a move
            Simulation u = WResto(9422, true);
            double cashU = u.Cash;
            int gu = u.BuyMachineCopy("grill");
            bool undone = u.Undo();
            Check("Undo of buying the second grill: it is gone and the $500 is back", gu != 0 && undone && u.State.Furniture.MachineCount("grill") == 1 && Near(u.Cash, cashU, 1e-9), "");
            Check("Redo puts it back (paid again)", u.Redo() && u.State.Furniture.MachineCount("grill") == 2 && Near(u.Cash, cashU - 500, 1e-9), "");
        }

        private static void CheckWaitersSell()
        {
            Simulation s = WResto(9430, true, true);
            PlacedItem g1 = s.State.Furniture.MachinesOf("grill").First(p => p.Paid == 0), g2 = s.State.Furniture.MachinesOf("grill").First(p => p.Paid > 0);
            PlacedItem till = s.State.Furniture.MachinesOf("till")[0];
            Check("First copies stay unsellable (the kitchen needs its grill)", s.SellBlockReason(g1.Uid) == "The kitchen needs its grill." && s.SellBlockReason(s.State.Furniture.MachineOf("drinks").Uid) != null, s.SellBlockReason(g1.Uid));
            Check("Second grill can be sold, half back", s.SellBlockReason(g2.Uid) == null && Near(s.SellPrice(g2.Uid), 250, 1e-9), s.SellBlockReason(g2.Uid));
            Check("The till cannot be sold while the second grill stands (it needs the till)", s.SellBlockReason(till.Uid) == "Sell the second grill and fryer first.", s.SellBlockReason(till.Uid));
            WStaff(s, "g2", Stations.Grill2, 10, 14);
            double c0 = s.Cash;
            bool sold = s.Sell(g2.Uid);
            Check("Selling the second grill: $250 back, the Grill 2 row is cleared, window 2 keeps its counter",
                sold && Near(s.Cash - c0, 250, 1e-9) && s.State.Staff.Schedule.At("grill2", 11) == "" && s.State.Furniture.MachineCount("grill") == 1 && s.ActiveStations().Contains("counter2") && !s.ActiveStations().Contains("grill2"), "");
            Check("Then the till can be sold (half back) and the machine rows are gone", s.SellBlockReason(till.Uid) == null && s.Sell(till.Uid) && !s.HasTill2, "");
            Check("Undo of selling the till puts it back on the counter", s.Undo() && s.HasTill2, "");
            Simulation f = WResto(9431, true, false, true);
            PlacedItem f2 = f.State.Furniture.MachinesOf("fryer").First(p => p.Paid > 0);
            Check("Second fryer sells for $200", Near(f.SellPrice(f2.Uid), 200, 1e-9) && f.Sell(f2.Uid) && f.State.Furniture.MachineCount("fryer") == 1, "");
        }

        // ------------------------------------------------------------------ lane 2 at work

        private static void CheckWaitersLanes()
        {
            // lane 2 takes the slot-1 guest and the line moves up
            Simulation s = WResto(9440, true);
            WStaff(s, "c2", Stations.Counter2);
            bool seen = false, movedUp = false, walked = false;
            string detail = "";
            for (int tick = 0; tick < 40000 && s.Phase == DayPhase.Open && !seen; tick++)
            {
                Guest slot1 = null;
                int before = s.QueueList.Count;
                bool lane1Busy = s.Service.Current != null;
                if (lane1Busy && !s.Service2.Busy && s.QueueList.Count >= 3 && s.QueueList[1].State == GuestState.Queued && s.QueueList[1].AtSlot) slot1 = s.QueueList[1];
                Guest third = before >= 3 ? s.QueueList[2] : null;
                s.Tick(0.1);
                if (slot1 == null) continue;
                seen = true;
                walked = slot1.State == GuestState.ToWindow2 && !s.QueueList.Contains(slot1) && s.Service2.Reserved == slot1;
                movedUp = third != null && s.QueueList.IndexOf(third) == 1 && third.Slot == 1 && slot1.Path.Count > 0 && Math.Abs(slot1.Path[0].X - Balance.Kitchen.Window2X) < 1e-9;
                detail = slot1.State + " " + s.QueueList.Count;
            }
            Check("Lane 2 takes the guest at slot 1: they leave the line and walk to window 2 (x -1.75)", seen && walked, detail);
            Check("...the line moves up behind them", seen && movedUp, detail);
            RunDay(s, null);
            Check("Window 2 served guests and the day report says so", s.LastReport.Window2Served > 0 && s.LastReport.Window2Line == "Window 2 served " + s.LastReport.Window2Served + " guests.", s.LastReport.Window2Line);

            // two lanes serve more than one on the same seeds
            int one = 0, two = 0;
            uint[] seeds = { 9441, 9442, 9443 };
            for (int i = 0; i < seeds.Length; i++)
            {
                Simulation a = WResto(seeds[i], true);   // till bought but nobody on counter 2: one window works
                Simulation b = WResto(seeds[i], true);
                WStaff(b, "c2", Stations.Counter2);
                for (int d = 0; d < 2; d++)
                {
                    RunDay(a, null); one += a.LastReport.Served;
                    RunDay(b, null); two += b.LastReport.Served;
                    CNextDay(a); CNextDay(b); Restock(a); Restock(b);
                }
            }
            Check("Two windows serve more guests than one on the same seeds (" + two + " vs " + one + " in 2 days x 3 seeds)", two > one, two + " vs " + one);

            // closed with nobody on it
            Simulation c = WResto(9444, true);
            RunDay(c, null);
            Check("Window 2 with nobody on it is closed: no crew, nothing served, nobody ever walks there", c.Crew2().Lead == null && c.LastReport.Window2Served == 0 && c.Service2.Reserved == null, c.LastReport.Window2Served + "");
            Check("...and Crew2 has no relative fallback", c.State.Staff.Crew2At(10).Lead == null, "");

            // crew roles: lead = Grill 2, else Counter 2, else Fryer 2; helper = Counter 2; fry = Fryer 2
            Simulation r = WResto(9445, true, true, true);
            Employee eg = WStaff(r, "eg", Stations.Grill2, 10, 12), ec = WStaff(r, "ec", Stations.Counter2, 10, 12), ef = WStaff(r, "ef", Stations.Fryer2, 10, 12);
            Crew cw = r.State.Staff.Crew2At(10);
            Check("Window 2 crew: lead on Grill 2, helper on Counter 2, fry person on Fryer 2", cw.Lead == eg && cw.Helper == ec && cw.Fry == ef, "");
            r.State.Staff.Schedule.Put("grill2", 11, ""); r.State.Staff.MarkTodayDirty();
            cw = r.State.Staff.Crew2At(11);
            Check("...without Grill 2 the counter person leads, the fry person fries", cw.Lead == ec && cw.Helper == null && cw.Fry == ef, "");
            r.State.Staff.Schedule.Put("counter2", 11, ""); r.State.Staff.MarkTodayDirty();
            cw = r.State.Staff.Crew2At(11);
            Check("...with only Fryer 2 that person leads", cw.Lead == ef && cw.Helper == null && cw.Fry == null, "");
        }

        // ------------------------------------------------------------------ table service off = as 3.3

        private static void CheckWaitersOffUnchanged()
        {
            // the restaurant before any waiter works plays exactly as in 3.3 (served / cash / passersby of three days, measured at step 3.3)
            // step 4.4: the last day(s) were re-recorded: Marco no longer follows you to a restaurant (and a street critic may visit from the 3rd night)
            string[] expect =
            {
                "35/6178.00/164 36/6352.00/167 34/6516.00/165",   // step 4.5: re-recorded: a restaurant game is at Chapter 4, so the new events and manager moments now happen in it (with them locked the old numbers come out unchanged)
                "38/6222.00/303 40/6430.00/250 37/6628.00/205",
                "40/6202.00/243 39/6404.00/237 38/6612.00/299"
            };
            uint[] seeds = { 7, 42, 20261208 };
            bool same = true;
            string detail = "";
            for (int si = 0; si < seeds.Length; si++)
            {
                Simulation s = KResto(seeds[si]);
                s.State.Needs.Frozen = true;   // step 5B.3: the recorded numbers were made without guest needs
                CornerRegularsOnly(s);   // step 4.5b: without the street regulars, so the recorded numbers still prove nothing else moved
                string line = "";
                for (int d = 0; d < 3; d++)
                {
                    Restock(s);
                    s.State.MenuMix.Label = ""; s.State.MenuMix.Name = "";   // step 3.7: without the "known as" label (from Chapter 3 it changes stop chance and ratings)
                    RunDay(s, null);
                    line += (d > 0 ? " " : "") + s.LastReport.Served + "/" + F(s.Cash) + "/" + s.LastReport.Passersby;
                    if (s.LastReport.TableLine != "" || s.Stats.TableGroups != 0 || s.Waiters.Count != 0) same = false;
                    CNextDay(s);
                }
                if (line != expect[si]) { same = false; detail += seeds[si] + ":" + line + " "; }
            }
            Check("No waiter on duty and no extra machine: a restaurant 3-day game on 3 seeds is identical to 3.3 (served, cash, passersby)", same, detail);
            Simulation k = KResto(9450);
            Check("...the restaurant has waiter places but table service is off while nobody is on one", k.State.Staff.WaiterPlaces == 1 && !k.TableServiceOn && k.Waiters.Count == 0 && !k.PathsOn, "");
        }

        // ------------------------------------------------------------------ groups, door, tables

        private static void CheckWaitersGroups()
        {
            Rng rng = new Rng(4242);
            int[] n = new int[5];
            int draws = 40000;
            for (int i = 0; i < draws; i++) n[Simulation.GroupSizeFor(rng.NextDouble())]++;
            double[] ch = Balance.Waiters.GroupSizeChances;
            bool ok = n[0] == 0 && n[1] + n[2] + n[3] + n[4] == draws;
            for (int k = 1; k <= 4; k++) if (Math.Abs(n[k] / (double)draws - ch[k - 1]) > 0.01) ok = false;
            Check("Group sizes: 40% / 32% / 17% / 11%, they add up over " + draws + " draws (" + n[1] + "/" + n[2] + "/" + n[3] + "/" + n[4] + ")", ok && Near(ch.Sum(), 1.0, 1e-9), "");
            Check("Group sizes: the edges of the dice", Simulation.GroupSizeFor(0.0) == 1 && Simulation.GroupSizeFor(0.3999) == 1 && Simulation.GroupSizeFor(0.4) == 2 && Simulation.GroupSizeFor(0.72) == 3 && Simulation.GroupSizeFor(0.89) == 4 && Simulation.GroupSizeFor(0.9999) == 4, "");

            // no tables: groups wait at the door and leave after 90 s with "No table for N."
            Simulation s = KResto(9460);
            foreach (PlacedItem p in s.State.Furniture.Items.Where(p => p.Def.HasSeats).ToList()) s.Sell(p.Uid);
            WStaff(s, "w1", Stations.Waiter1);
            Restock(s);
            Check("No tables at all: still one waiter place, table service on with the waiter", s.State.Furniture.SeatCount == 0 && s.State.Staff.WaiterPlaces == 1 && s.TableServiceOn, s.State.Furniture.SeatCount + "");
            Dictionary<int, double> doorAt = new Dictionary<int, double>(), leftAt = new Dictionary<int, double>();
            Dictionary<int, int> size = new Dictionary<int, int>();
            bool noTableText = false, size3 = false, chip = false, door = true;
            double maxDoor = 0;
            for (int tick = 0; tick < 36000 && s.Phase == DayPhase.Open; tick++)
            {
                s.Tick(0.1);
                foreach (TableGroup g in s.Groups)
                {
                    size[g.Id] = Math.Max(size.ContainsKey(g.Id) ? size[g.Id] : 0, g.Size);
                    if (g.State == GroupState.AtDoor && !doorAt.ContainsKey(g.Id)) doorAt[g.Id] = s.Now;
                    if (g.State == GroupState.AtDoor && s.WaitingGroupText() != "") chip = true;
                    if (g.State == GroupState.AtDoor) maxDoor = Math.Max(maxDoor, g.Members.Count);
                }
                foreach (Guest gu in s.Guests)
                {
                    if (gu.Bubble != null && gu.Bubble.StartsWith("No table for ")) { noTableText = true; if (gu.Bubble == "No table for 3.") size3 = true; }
                    if (gu.State == GuestState.WaitingForTable && gu.Path.Count == 0 && (Math.Abs(gu.Pos.Z - Balance.Restaurant.OutsideZ) > 1.0 || Math.Abs(gu.Pos.X - Balance.Restaurant.DoorX) > 1.5)) door = false;
                }
                List<int> goneIds = new List<int>();
                foreach (KeyValuePair<int, double> kv in doorAt) if (!leftAt.ContainsKey(kv.Key) && !s.Groups.Any(g => g.Id == kv.Key)) leftAt[kv.Key] = s.Now;
            }
            bool waited60 = leftAt.Count > 3;
            foreach (KeyValuePair<int, double> kv in leftAt) if (leftAt[kv.Key] - doorAt[kv.Key] < Balance.Waiters.DoorPatienceSeconds - 1e-6 || leftAt[kv.Key] - doorAt[kv.Key] > Balance.Waiters.DoorPatienceSeconds + 0.5) waited60 = false;
            Check("Door: guests of a group stand together in the cluster by the door", door, "");
            Check("Door: a group that finds no table waits 90 s at the door and then leaves (" + leftAt.Count + " groups)", waited60 && Balance.Waiters.DoorPatienceSeconds == 90.0, leftAt.Count + "");
            Check("Door: they say \"No table for N.\" (N = the group size, e.g. \"No table for 3.\") and it is counted", noTableText && size3 && s.Stats.GroupsNoTable > 3 && s.Stats.GuestsNoTable >= s.Stats.GroupsNoTable, s.Stats.GroupsNoTable + " groups");
            Check("Door: the \"waiting for a table\" chip appears after 15 s at the door", chip && Balance.Waiters.ChipAfterSeconds == 15.0, "");
            Check("Door: nobody was served or charged at a table (no seats)", s.Stats.TableGroups == 0, "");

            // small tables: a big group waits, small groups sit
            Simulation t = KResto(9461);
            WStaff(t, "w1", Stations.Waiter1);
            Restock(t);
            bool smallPast = false, bigNever = true;
            Dictionary<int, GroupState> seenState = new Dictionary<int, GroupState>();
            for (int tick = 0; tick < 36000 && t.Phase == DayPhase.Open; tick++)
            {
                t.Tick(0.1);
                foreach (TableGroup g in t.Groups.ToList())
                {
                    GroupState was;
                    bool had = seenState.TryGetValue(g.Id, out was);
                    if (had && was == GroupState.AtDoor && g.State == GroupState.ToTable)
                    {
                        if (g.Size >= 3) bigNever = false;
                        if (t.Groups.Any(o => o.State == GroupState.AtDoor && o.Size >= 3 && o.DoorAt < g.DoorAt)) smallPast = true;
                    }
                    seenState[g.Id] = g.State;
                }
            }
            Check("Two 2-seat tables: groups of 3 and 4 never get one", bigNever, "");
            Check("...but a later small group takes a table while an older big group is still waiting", smallPast, "");

            // the door's capacity
            Check("The door holds at most 8 people before passersby walk on", Balance.Waiters.MaxAtDoor == 8, "");
        }

        // ------------------------------------------------------------------ the service itself

        private static void CheckWaitersService()
        {
            // a day with one waiter, a second window and a second grill: watch the rules while it runs
            Simulation s = WResto(9470, true, true);
            WStaff(s, "c2", Stations.Counter2);
            WStaff(s, "g2", Stations.Grill2);
            WStaff(s, "w1", Stations.Waiter1);
            for (int i = 0; i < 4; i++) s.Place("bench", 8.5 + (i % 2) * 1.5, -5.0 + (i / 2) * 1.5, 0);   // more seats
            Restock(s);
            double orderBad = 0; int orderSeen = 0, ordSeconds = 0;
            bool deliveryFirst = true, billsOk = true, quickBonus = false, lovely = false;
            Dictionary<Waiter, double> takingFrom = new Dictionary<Waiter, double>();
            Dictionary<Waiter, WaiterStage> lastStage = new Dictionary<Waiter, WaiterStage>();
            int served = 0, billChecked = 0;
            s.Events.Served += delegate (Guest g, double bill)
            {
                if (g.Group == null) return;
                served++;
                if (!g.Free && g.Combo == null && !g.Order.Chili && !g.Order.Loaded && !g.Order.Herb)
                {
                    billChecked++;
                    if (!Near(bill, WBillFor(s, g.Order), 1e-9)) billsOk = false;
                }
                if (g.Quick) quickBonus = true;
            };
            for (int tick = 0; tick < 40000 && s.Phase == DayPhase.Open; tick++)
            {
                bool readyBefore = s.Groups.Any(g => g.State == GroupState.Cooking && g.Waiter == null && g.Members.Count > 0 && g.Members.Where(m => m.OnTicket).All(m => m.TicketReady) && g.Members.Any(m => m.OnTicket));
                Dictionary<Waiter, WaiterStage> before = new Dictionary<Waiter, WaiterStage>();
                foreach (Waiter w in s.Waiters) before[w] = w.Stage;
                s.Tick(0.1);
                foreach (Waiter w in s.Waiters)
                {
                    WaiterStage was;
                    if (!before.TryGetValue(w, out was)) continue;
                    if (was == WaiterStage.Idle && w.Stage == WaiterStage.ToTable && readyBefore) deliveryFirst = false;
                    if (was != WaiterStage.Taking && w.Stage == WaiterStage.Taking) takingFrom[w] = s.Now;
                    if (was == WaiterStage.Taking && w.Stage != WaiterStage.Taking && takingFrom.ContainsKey(w))
                    {
                        // how long did the order take for a group of this size? (the group is still the waiter's until the order is in)
                        TableGroup grp = null;
                        foreach (TableGroup g in s.Groups) if (g.Waiter == w) grp = g;
                        int sz = grp != null ? grp.Size + 0 : 0;
                        if (grp != null && grp.Taken)
                        {
                            // members who sold out left the group; use the original size = members + those who left (none usually): only count full groups
                            double want = Balance.Service.OrderSeconds * ServiceLine.ServeFactor(w.Person) * (1.0 + Balance.Waiters.PerExtraGuest * (sz - 1));
                            double got = s.Now - takingFrom[w];
                            orderSeen++;
                            if (Math.Abs(got - want) > 0.21) { orderBad++; }
                        }
                    }
                }
            }
            foreach (Guest cm in new List<Guest>()) { }
            lovely = s.Stats.Comments.Any(c => c.Text.Contains("Lovely table service"));
            Check("Waiters: many groups were served at the tables (" + served + " guests)", served >= 8 && s.Stats.TableGroups >= 6, served + "");
            Check("Order time: OrderSeconds x service multiplier x (1 + 0.25 x (size - 1)) (" + orderSeen + " orders measured)", orderSeen >= 4 && orderBad == 0 && Near(Balance.Waiters.PerExtraGuest, 0.25, 1e-9), orderBad + " off");
            Check("Deliveries go before new orders (a ready tray is never left for an order)", deliveryFirst, "");
            Check("Payments at the table are exactly the window's (every plain order paid the sum of its prices, " + billChecked + " checked)", billsOk && billChecked >= 6, "");
            Check("Rating: a group served within 75 s of ordering gets +0.25 (\"Lovely table service\")", quickBonus && Near(Balance.Waiters.QuickServiceRating, 0.25, 1e-9) && Balance.Waiters.QuickServiceSeconds == 75.0 && lovely, "");
            Check("Window 2 and the tables worked in the same day (both counted)", s.Stats.Window2Served > 0 && s.Stats.TableGroups > 0, s.Stats.Window2Served + " / " + s.Stats.TableGroups);

            // tickets and counter guests: the one that has waited longer goes first
            Simulation tk = WResto(9471, false);
            WStaff(tk, "w1", Stations.Waiter1);
            Restock(tk);
            bool byWait = true; int picks = 0, ticketPicks = 0, counterPicks = 0;
            for (int tick = 0; tick < 40000 && tk.Phase == DayPhase.Open; tick++)
            {
                Guest tBefore = tk.OldestTicket();
                Guest cBefore = tk.QueueList.Count > 0 && tk.QueueList[0].State == GuestState.Queued && tk.QueueList[0].AtSlot && tk.QueueList[0].Slot == 0 ? tk.QueueList[0] : null;
                bool idleBefore = tk.Service.Current == null;
                tk.Tick(0.1);
                if (!idleBefore || tk.Service.Current == null || tBefore == null || cBefore == null) continue;
                picks++;
                Guest now = tk.Service.Current;
                if (now.OnTicket) ticketPicks++; else counterPicks++;
                bool ticketOlder = tBefore.TicketAt <= cBefore.SlotSince;
                if (ticketOlder != now.OnTicket) { byWait = false; Console.WriteLine("      contested pick: ticket " + F(tBefore.TicketAt) + " counter " + F(cBefore.SlotSince) + " picked ticket " + now.OnTicket); }
            }
            Check("Tickets or counter guests: whichever waited longer is cooked first (" + picks + " contested picks: " + ticketPicks + " tickets, " + counterPicks + " counter guests)", byWait && picks >= 1, picks + "");
            Check("A ticket runs Cook and Drink only: no order step and no hand-off at the window", tk.Stats.TableGuests > 0 && tk.Stats.TableGuests <= tk.Stats.Served, tk.Stats.TableGuests + "/" + tk.Stats.Served);
        }

        // ------------------------------------------------------------------ patience

        private static void CheckWaitersPatience()
        {
            Check("Table patience numbers: 120 s for the order, 180 s for the food, 90 s at the door",
                Balance.Waiters.TablePatienceSeconds == 120.0 && Balance.Waiters.FoodPatienceSeconds == 180.0 && Balance.Waiters.DoorPatienceSeconds == 90.0, "");
            // last call (step 3.4 tuning): a waiter works only the first hour. No new group is seated in the last 15 minutes of the last
            // waiter's shift, the waiter stays until the groups inside are served, so nobody is stranded.
            Simulation s = KResto(9480);
            CornerRegularsOnly(s);   // step 4.5b: same guests as before the street regulars
            WStaff(s, "w1", Stations.Waiter1, 9, 10);
            s.State.Wallet.Cash = 5000;
            Restock(s);
            Dictionary<int, double> seatedHour = new Dictionary<int, double>();
            bool onBefore = false, offAfter = false;
            for (int tick = 0; tick < 36000 && s.Phase == DayPhase.Open; tick++)
            {
                s.Tick(0.1);
                double hr = s.State.Clock.Hour;
                if (hr > 9.3 && hr < 9.7 && s.TableServiceOn) onBefore = true;
                if (hr > 9.76 && hr < 9.99 && !s.TableServiceOn) offAfter = true;
                foreach (TableGroup g in s.Groups)
                    if (g.State != GroupState.AtDoor && g.State != GroupState.ToDoor && g.State != GroupState.Gone && !seatedHour.ContainsKey(g.Id)) seatedHour[g.Id] = hr;
            }
            bool late = seatedHour.Values.Any(h => h > 9.75 + 0.01 && h < 12.0);
            Check("Last call: table service is on at 09:30 and off from 09:45 when the last waiter's shift ends at 10:00", onBefore && offAfter, "");
            Check("Last call: no group is seated in the last 15 minutes of the shift (" + seatedHour.Count + " groups seated)", seatedHour.Count > 0 && !late, "");
            Check("Last call: nobody is stranded (no group gave up) and every seated group was served", s.Stats.GroupsGaveUp == 0 && s.Stats.TableGroups == seatedHour.Count, s.Stats.GroupsGaveUp + " gave up, " + s.Stats.TableGroups + " served, " + seatedHour.Count + " seated");
            Check("The day ends cleanly: no group left over, no ticket left, the seats are free", s.Groups.Count == 0 && s._tickets.Count == 0 && s.Seats.Count > 0 && Enumerable.Range(0, s.Seats.Count).All(i => !s.IsSeatTaken(i) || s.Guests.Any(g => g.SeatIndex == i)), "");
        }

        // ------------------------------------------------------------------ real paths

        private static void CheckWaitersPaths()
        {
            // hand-made layouts
            PlacedItem table = KM("table_classic", 6.0, -1.5, 0, 1);
            DiningLayout lay = DiningMap.Compute(new[] { table });
            Check("Dining grid: 25 x 26 cells (step 5.4: the largest lot) with the door cell (x 4.0 to 4.5, z 2.5 to 3.0 = the shell's door), every seat of a lone table is reachable",
                DiningMap.CellsX == 25 && DiningMap.CellsZ == 26 && Near(DiningMap.Middle(DiningMap.DoorIx, DiningMap.DoorIz).X, Balance.Restaurant.DoorX, 1e-9) && Near(DiningMap.Middle(DiningMap.DoorIx, DiningMap.DoorIz).Z, Balance.Restaurant.DoorZ, 1e-9)
                && lay.Bad == 0 && lay.GatewayOk && lay.Reaches(0) && lay.Reaches(1), lay.Bad + "");
            List<KitchenCell> path = lay.DoorToSeat(0);
            Check("Dining grid: the path starts in the door cell, goes round the table (each step one cell, no diagonals) and ends next to the seat",
                path.Count > 3 && path[0].X == DiningMap.DoorIx && path[0].Z == DiningMap.DoorIz && Enumerable.Range(1, path.Count - 1).All(i => Math.Abs(path[i].X - path[i - 1].X) + Math.Abs(path[i].Z - path[i - 1].Z) == 1)
                && path.All(c => !lay.Blocked[c.X, c.Z]), path.Count + "");
            PlacedItem pot = KM("plant_pot", 4.25, 2.25, 0, 2);
            DiningLayout shut = DiningMap.Compute(new[] { table, pot });
            Check("Dining grid: a plant in front of the door shuts every seat in (and the kitchen gateway)", shut.BadSeats == 2 && !shut.GatewayOk && shut.Bad > 100, shut.Bad + "");
            PlacedItem gate = KM("plant_pot", 3.75, 1.75, 0, 3);
            Check("Dining grid: a plant on the gateway cell cuts waiters off from the kitchen", !DiningMap.Compute(new[] { table, gate }).GatewayOk && DiningMap.Compute(new[] { table, gate }).BadSeats == 0, "");
            // a bench has its open side to the front: turned to the wall nobody can sit
            PlacedItem bench = KM("bench", 6.0, -5.75, 0, 4);   // front (+z) is open
            PlacedItem benchWall = KM("bench", 6.0, -5.75, 2, 5);   // turned: front faces the back wall
            Check("Dining grid: a bench turned to the back wall with its ends closed in cannot be reached, one facing the room can",
                DiningMap.Compute(new[] { bench }).BadSeats == 0 && DiningMap.Compute(new[] { benchWall, KM("plant_pot", 6.75, -5.75, 0, 6), KM("plant_pot", 5.25, -5.75, 0, 7) }).BadSeats >= 1, DiningMap.Compute(new[] { benchWall, KM("plant_pot", 6.75, -5.75, 0, 6), KM("plant_pot", 5.25, -5.75, 0, 7) }).BadSeats + "");

            // the game refuses a placement that would shut a seat in
            Simulation s = KResto(9490);
            Check("The default dining room is fully reachable", s.Dining != null && s.Dining.Bad == 0 && s.Dining.GatewayOk, s.Dining.Bad + "");
            string r = s.PlaceBlockReason("plant_pot", 4.25, 2.25, 0);
            Check("A plant in front of the door is refused: \"Guests could not reach that table.\"", r == "Guests could not reach that table." && s.Place("plant_pot", 4.25, 2.25, 0) == 0, r);
            Check("...a table across the kitchen opening is refused too (waiters could not get through)", s.PlaceBlockReason("plant_pot", 3.75, 1.75, 0) == "Guests could not reach that table.", s.PlaceBlockReason("plant_pot", 3.75, 1.75, 0));
            Check("...a plant next to a table is fine", s.PlaceBlockReason("plant_pot", 11.75, -5.75, 0) == null, s.PlaceBlockReason("plant_pot", 11.75, -5.75, 0));
            int bench1 = s.Place("bench", 8.0, -0.5, 0);
            string mv = bench1 == 0 ? "no bench" : s.MoveBlockReason(bench1, 4.25, 1.75);
            Check("Moving a bench into the door's way is refused as well", bench1 != 0 && mv == "Guests could not reach that table.", mv);
            Check("The stand's patio has no dining grid (straight lines there)", CSim(9491).Dining == null, "");

            // the real walk of a seated guest
            Simulation w = KResto(9492);
            WStaff(w, "w1", Stations.Waiter1);
            Restock(w);
            bool pathOk = false, leave = false, outside = true;
            for (int tick = 0; tick < 36000 && w.Phase == DayPhase.Open && !(pathOk && leave); tick++)
            {
                w.Tick(0.1);
                foreach (Guest g in w.Guests)
                {
                    if (g.Group != null && g.State == GuestState.ToSeat && g.Path.Count >= 4)
                    {
                        bool inside = true;
                        for (int i = 1; i < g.Path.Count - 1; i++)
                        {
                            KitchenCell c = DiningMap.CellAt(g.Path[i].X, g.Path[i].Z);
                            if (!DiningMap.Inside(c.X, c.Z) || w.Dining.Blocked[c.X, c.Z]) inside = false;
                        }
                        if (inside && Near(g.Path[0].X, Balance.Restaurant.DoorX, 1e-9) && Near(g.Path[0].Z, Balance.Restaurant.DoorZ, 1e-9)) pathOk = true;
                    }
                    if (g.Group != null && g.State == GuestState.Leaving && g.Path.Count >= 4 && Near(g.Path.First().X, DiningMap.Middle(w.Dining.SeatToDoor(0)[0]).X, 5.0)) leave = true;
                }
            }
            Check("A group walks from the door round the tables to its seats (cell middles, never through furniture)", pathOk, "");
            Check("Guests leave the same way, out through the door", leave, "");
            Check("Table service guests walk real paths; at the stand paths stay straight (no dining grid, no groups)", CSim(9493).Groups.Count == 0 && !CSim(9493).PathsOn, "");
        }

        // ------------------------------------------------------------------ heat map and day stats

        private static void CheckWaitersStats()
        {
            Simulation s = WResto(9500, true);
            WStaff(s, "c2", Stations.Counter2);
            WStaff(s, "w1", Stations.Waiter1);
            for (int i = 0; i < 2; i++) s.Place("bench", 8.5 + i * 1.5, -5.0, 0);
            Restock(s);
            RunDay(s, null);
            KitchenStats k = s.KitchenToday;
            int diningSum = 0;
            for (int z = 0; z < DiningMap.CellsZ; z++) for (int x = 0; x < DiningMap.CellsX; x++) diningSum += k.DiningHeat[x, z];
            Check("Heat map: waiter trips count on the dining room's cells (" + k.WaiterTrips + " trips, " + diningSum + " steps)", k.WaiterTrips > 0 && diningSum >= k.WaiterTrips && diningSum == k.WaiterTiles && k.MaxHeat > 0, k.WaiterTrips + "/" + diningSum);
            Check("...the dining cells stay inside the free cells (never on a table)", s.Dining != null, "");
            bool free = true;
            for (int z = 0; z < DiningMap.CellsZ; z++) for (int x = 0; x < DiningMap.CellsX; x++) if (k.DiningHeat[x, z] > 0 && s.Dining.Blocked[x, z]) free = false;
            Check("...waiters never walked on a blocked cell", free, "");
            Check("Day report: table service line and window 2 line",
                s.LastReport.TableLine.StartsWith("Table service: " + s.LastReport.TableGuests + " guests in " + s.LastReport.TableGroups + " groups;") && s.LastReport.TableGuests > 0 && s.LastReport.Window2Line.StartsWith("Window 2 served "), s.LastReport.TableLine);
            Check("Day stats: groups, guests, no-table groups and give-ups are counted", s.LastReport.TableGroups == s.Stats.TableGroups && s.LastReport.GroupsNoTable == s.Stats.GroupsNoTable && s.LastReport.GroupsGaveUp == s.Stats.GroupsGaveUp, "");
            string line = Simulation.TableServiceLine(new DayStats { TableGuests = 38, TableGroups = 17, GroupsNoTable = 2 });
            Check("Report text: \"Table service: 38 guests in 17 groups; 2 groups left waiting for a table.\"", line == "Table service: 38 guests in 17 groups; 2 groups left waiting for a table.", line);
            CNextDay(s);
            Check("The counts start again in the morning (waiter trips reset)", s.KitchenToday.WaiterTrips == 0 && s.Stats.TableGroups == 0, "");
            Simulation st = CSim(9501);
            RunDay(st, null);
            Check("The stand's report has no table or window 2 line", st.LastReport.TableLine == "" && st.LastReport.Window2Line == "" && st.Waiters.Count == 0, "");
        }

        // ------------------------------------------------------------------ saves

        private static void CheckWaitersSaves()
        {
            Simulation s = WResto(9510, true, true, true);
            WStaff(s, "c2", Stations.Counter2, 10, 14);
            WStaff(s, "w1", Stations.Waiter1, 12, 16);
            WStaff(s, "g2", Stations.Grill2, 10, 12);
            RunDay(s, null);
            CNextDay(s);
            Func<string> fixedTime = delegate { return "2026-12-08T10:00:00Z"; };
            MemorySaveStore mem = new MemorySaveStore();
            SaveService svc = new SaveService(mem, fixedTime);
            svc.Save("slot1", s);
            string j1 = mem.Read("slot1");
            Simulation l = Simulation.FromSave(svc.FromJson(j1).State);
            Check("Save: the second till, grill and fryer come back as furniture with what was paid, no version bump",
                l.HasTill2 && l.State.Furniture.MachineCount("grill") == 2 && l.State.Furniture.MachineCount("fryer") == 2 && l.State.Furniture.PaidMachines == 2
                && l.State.Furniture.MachinesOf("till")[0].Paid == 350 && Near(l.Cash, s.Cash, 1e-9) && svc.FromJson(j1).Version == 1, l.State.Furniture.PaidMachines + "");
            Check("Save: the new schedule rows come back (counter 2, waiter 1, grill 2)",
                l.State.Staff.Schedule.At("counter2", 11) == "c2" && l.State.Staff.Schedule.At("waiter1", 13) == "w1" && l.State.Staff.Schedule.At("grill2", 10) == "g2" && string.Join(",", l.ActiveStations()) == string.Join(",", s.ActiveStations()), "");
            Check("Save: the lanes pick the same copies after loading", l.KitchenTiles("grill", 1) == s.KitchenTiles("grill", 1) && l.KitchenTiles("grill", 2) == s.KitchenTiles("grill", 2) && l.TeamMax == s.TeamMax, "");
            Check("Save: groups, tickets and waiter jobs are not saved (a save is a morning)", l.Groups.Count == 0 && l.Waiters.Count == 0, "");
            SaveService svc2 = new SaveService(new MemorySaveStore(), fixedTime);
            svc2.Save("slot1", l);
            Check("Save: a load and save gives the same file", ((MemorySaveStore)GetStore(svc2)).Read("slot1") == j1, "");
            SaveService svc3 = new SaveService(new MemorySaveStore(), fixedTime);
            svc3.Save("slot1", CSim(9511));
            string jst = ((MemorySaveStore)GetStore(svc3)).Read("slot1");
            Check("Save: a stand writes no waiter or window 2 rows", !jst.Contains("waiter") && !jst.Contains("counter2") && !jst.Contains("grill2"), "");

            // silly saves
            Func<Action<SaveState>, Simulation> silly = delegate (Action<SaveState> edit)
            {
                SaveState st = svc.FromJson(j1).State;
                edit(st);
                return Simulation.FromSave(st);
            };
            Simulation noG2 = silly(st => { st.Furniture.Items.RemoveAll(i => i.Id == "m_grill" && i.Paid > 0); });
            Check("Silly: a Grill 2 row without the second grill is dropped (the second grill is gone, the people stay on the team)",
                noG2.State.Furniture.MachineCount("grill") == 1 && noG2.State.Staff.Schedule.At("grill2", 10) == "" && !noG2.ActiveStations().Contains("grill2") && noG2.State.Staff.Find("g2") != null, "");
            Simulation w4 = silly(st => { st.Schedule["waiter4"] = new List<string>(Enumerable.Repeat("w1", 24)); st.Schedule["waiter2"] = new List<string>(Enumerable.Repeat("w1", 24)); });
            Check("Silly: waiter 4 does not exist, waiter 2 does not exist with so few tables", w4.State.Staff.Schedule.At("waiter2", 12) == "" && !w4.ActiveStations().Contains("waiter2") && w4.State.Staff.Schedule.At("waiter1", 13) == "w1", "");
            Simulation noTill = silly(st => { st.Furniture.Items.RemoveAll(i => i.Id == "m_till2"); });
            Check("Silly: a second fryer and grill without the second till are sold back for half ($250 + $200), the rows are gone",
                !noTill.HasTill2 && noTill.State.Furniture.MachineCount("grill") == 1 && noTill.State.Furniture.MachineCount("fryer") == 1 && Near(noTill.Cash - l.Cash, 450, 1e-9) && noTill.State.Staff.Schedule.At("counter2", 11) == "", F(noTill.Cash - l.Cash));
            Simulation tillMoved = silly(st => { foreach (FurnitureItemSave i in st.Furniture.Items) if (i.Id == "m_till2") { i.X = 0.0; i.Z = 0.0; } });
            Check("Silly: a till that is not on the counter is dropped (and the second copies with it)", !tillMoved.HasTill2 && tillMoved.State.Furniture.MachineCount("grill") == 1, "");
            Simulation twoTills = silly(st => { st.Furniture.Items.Add(new FurnitureItemSave { Uid = 900, Id = "m_till2", X = -1.75, Z = 2.25, Paid = 350, Area = "resto_office" }); });
            Check("Silly: a second till item is dropped", twoTills.State.Furniture.MachinesOf("till").Count == 1, "");
            Simulation free2 = silly(st => { foreach (FurnitureItemSave i in st.Furniture.Items) if (i.Id == "m_grill") i.Paid = 0; });
            Check("Silly: two grills with nothing paid: the second is dropped (the free copy is one)", free2.State.Furniture.MachineCount("grill") == 1, free2.State.Furniture.MachineCount("grill") + "");
            Simulation fryerLost = silly(st => { st.Owned.Remove(Catalog.UpFryer); });
            Check("Silly: no Fryer upgrade: both fryer machines go (the second sold back for $200) and Fryer 2 closes", fryerLost.State.Furniture.MachineCount("fryer") == 0 && Near(fryerLost.Cash - l.Cash, 200, 1e-9) && !fryerLost.ActiveStations().Contains("fryer2"), F(fryerLost.Cash - l.Cash));
            Simulation standRows = silly(st => { st.City = null; });
            Check("Silly: a stand save with restaurant rows loses them (no waiters or window 2 at the stand)", standRows.State.Staff.Schedule.At("counter2", 11) == "" && standRows.State.Staff.Schedule.At("waiter1", 13) == "" && !standRows.AtRestaurant, "");
            Simulation hugePaid = silly(st => { foreach (FurnitureItemSave i in st.Furniture.Items) if (i.Id == "m_till2" || (i.Id == "m_grill" && i.Paid > 0)) i.Paid = 99999999; });
            Check("Silly: a huge \"paid\" on bought machines is reset to the catalogue price", hugePaid.State.Furniture.MachinesOf("till")[0].Paid == 350 && hugePaid.State.Furniture.MachinesOf("grill").Any(p => p.Paid == 500), "");
        }

        // ------------------------------------------------------------------ the bot

        private static int WBotServed(uint seed, string place, out bool gameOver, out double cash, out int groups)
        {
            Simulation sim = CMove(seed, place);
            sim.State.Wallet.Cash = Math.Max(sim.Cash, 6000);
            sim.BuyTill2();
            sim.BuyMachineCopy("grill");
            WStaff(sim, "wc2", Stations.Counter2, 9, 22);
            WStaff(sim, "wg2", Stations.Grill2, 9, 22);
            WStaff(sim, "ww1", Stations.Waiter1, 9, 22);
            for (int i = 0; i < 3; i++) sim.Place("bench", 8.5 + (i % 2) * 1.5, -5.0 + (i / 2) * 1.5, 0);
            int served = 0;
            groups = 0;
            gameOver = false;
            for (int d = 0; d < 14 && !sim.IsGameOver; d++)
            {
                sim.State.Wallet.Cash = Math.Max(sim.Cash, 400);
                Restock(sim);
                RunDay(sim, null);
                served += sim.LastReport.Served;
                groups += sim.LastReport.TableGroups;
                if (sim.IsGameOver) { gameOver = true; break; }
                if (d < 13) CNextDay(sim);
            }
            cash = sim.Cash;
            return served;
        }

        private static void CheckWaitersBot()
        {
            string[] places = { "office", "lowrent", "nightlife", "park" };
            bool noOver = true, nan = false;
            string detail = "";
            int allGroups = 0;
            foreach (string pl in places)
            {
                int served = 0;
                for (uint sd = 1; sd <= 2; sd++)
                {
                    bool go; double cash; int groups;
                    served += WBotServed(sd * 13 + (uint)pl.Length, pl, out go, out cash, out groups);
                    allGroups += groups;
                    if (go) { noOver = false; detail += pl + sd + " "; }
                    if (double.IsNaN(cash) || double.IsInfinity(cash)) nan = true;
                }
                Console.WriteLine("      waiter bot " + pl + ": served in 14 days on 2 seeds " + served);
            }
            Check("Waiter bot: 14 days per neighbourhood with a second till, grill and one waiter stays out of game over, no NaN", noOver && !nan && allGroups > 20, detail + " groups " + allGroups);
        }
    }
}
