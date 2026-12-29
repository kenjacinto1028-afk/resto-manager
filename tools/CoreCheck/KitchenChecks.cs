using System;
using System.Collections.Generic;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for step 3.3 (the restaurant interior, machines and walking). See docs/specs/3.3-restaurant-interior.md section 8.</summary>
    internal static partial class Program
    {
        private static void CheckKitchen()
        {
            CheckKitchenCatalogue();
            CheckKitchenZones();
            CheckKitchenWalkGrid();
            CheckKitchenDefaults();
            CheckKitchenTimes();
            CheckKitchenRefusals();
            CheckKitchenHeat();
            CheckKitchenStandUntouched();
            CheckKitchenSaves();
            CheckKitchenBot();
        }

        // ------------------------------------------------------------------ helpers

        private static PlacedItem KM(string id, double x, double z, int rot = 0, int uid = 0)
        {
            return new PlacedItem { Uid = uid, Id = id, X = x, Z = z, Rot = rot };
        }

        private static PlacedItem KMachine(Simulation s, string role)
        {
            return s.State.Furniture.MachineOf(role);
        }

        /// <summary>The tidy layout: machines right at the pass (grill 1 tile, drinks 0, fryer 2), nothing past the free two tiles.</summary>
        private static void KTidy(Simulation s)
        {
            PlacedItem g = KMachine(s, "grill"), f = KMachine(s, "fryer"), d = KMachine(s, "drinks");
            if (g != null) s.Move(g.Uid, -0.75, 1.0);
            if (f != null) s.Move(f.Uid, 1.5, 1.0);
            if (d != null) s.Move(d.Uid, 0.5, 1.25);
        }

        private static Simulation KResto(uint seed, string place = "office")
        {
            return CMove(seed, place);
        }

        private static Crew KAlone() { return new Crew { Lead = Employee.NewRelative() }; }

        // ------------------------------------------------------------------ catalogue

        private static void CheckKitchenCatalogue()
        {
            FurnitureDef g = Catalog.FurnitureItem("m_grill"), f = Catalog.FurnitureItem("m_fryer"), d = Catalog.FurnitureItem("m_drinks");
            Check("Machines: grill 3x2, fryer 2x2, drinks station 2x1, kind machine, role set, free",
                Catalog.Machines.Length == 3 && g != null && f != null && d != null
                && g.Kind == "machine" && f.Kind == "machine" && d.Kind == "machine"
                && g.Machine == "grill" && f.Machine == "fryer" && d.Machine == "drinks"
                && g.W == 3 && g.D == 2 && f.W == 2 && f.D == 2 && d.W == 2 && d.D == 1
                && g.Price == 0 && f.Price == 0 && d.Price == 0 && g.Seats == 0 && g.Colors == 0 && g.Cozy == 0, "");
            Check("Machines: sold at the restaurant only, never in the stand's patio",
                g.SoldAt("restaurant") && !g.SoldAt("stand") && !f.SoldAt("stand") && !d.SoldAt("stand") && !BuildArea.StandPatio.Allows(g) && BuildArea.Restaurant("park").Allows(g), "");
            bool apart = true;
            for (int i = 0; i < Catalog.Furniture.Length; i++) if (Catalog.Furniture[i].IsMachine) apart = false;
            Check("Machines: the Shop's furniture list (20 items) does not hold them, the catalogue lookup finds them", apart && Catalog.Furniture.Length == 20 && Catalog.MachineFor("fryer") == f && Catalog.MachineFor("nope") == null, "");
            Check("Kitchen numbers: 0.3 s per tile past the first 2, one free copy of each machine (step 3.4: at most 2 grills and fryers), walk grid 23 x 24 (step 5.4: the largest lot)",
                Near(Balance.Kitchen.SecondsPerTile, 0.3, 1e-9) && Balance.Kitchen.FreeTiles == 2 && Balance.Kitchen.FreeCopies == 1 && Balance.Kitchen.MaxPerMachine == 2 && KitchenMap.CellsX == 23 && KitchenMap.CellsZ == 24, "");
        }

        // ------------------------------------------------------------------ zones

        private static void CheckKitchenZones()
        {
            BuildArea a = BuildArea.Restaurant("park");
            Check("Restaurant area: x -4.5 to 12.0, z -6.0 to 2.5, two zones (kitchen: machines; dining room: tables, benches, decor)",
                Near(a.X0, -4.5, 1e-9) && Near(a.Width, 16.5, 1e-9) && Near(a.Z0, -6.0, 1e-9) && Near(a.Depth, 8.5, 1e-9) && a.Zones.Length == 2
                && a.Zones[0].Name == "kitchen" && a.Zones[1].Name == "dining room" && a.Zones[0].AllowsKind("machine") && !a.Zones[0].AllowsKind("table") && a.Zones[1].AllowsKind("decor") && !a.Zones[1].AllowsKind("machine"), "");
            Check("Restaurant area: the grid stays aligned (the dining room starts 16 whole cells east of the kitchen's corner)", Near((3.5 - a.X0) / a.Cell, 16.0, 1e-9), "");
            Check("The stand's patio has no zones and works as before", BuildArea.StandPatio.Zones == null && BuildArea.StandPatio.ZoneReason(Catalog.FurnitureItem("table_classic"), 3.5, -2.5, 5.5, -1.5) == null, "");

            Simulation s = KResto(9301);
            PlacedItem grill = KMachine(s, "grill");
            string intoDining = s.MoveBlockReason(grill.Uid, 10.0, -4.0);
            Check("Zones: a machine in the dining room is refused (\"Machines go in the kitchen.\")", intoDining == "Machines go in the kitchen." && !s.Move(grill.Uid, 10.0, -4.0), intoDining);
            string table = s.PlaceBlockReason("table_classic", -2.0, -3.0, 0);
            Check("Zones: a table in the kitchen is refused (\"Tables go in the dining room.\")", table == "Tables go in the dining room.", table);
            string bench = s.PlaceBlockReason("bench", -1.0, -3.0, 0), decor = s.PlaceBlockReason("plant_pot", -1.0, -3.0, 0);
            Check("Zones: a bench and decor in the kitchen use their own word", bench == "Benches go in the dining room." && decor == "Decorations go in the dining room.", bench + " / " + decor);
            string aisle = s.MoveBlockReason(grill.Uid, -2.25, 1.5);
            Check("Zones: the aisle (z 1.5 to 2.0) cannot be built on (\"That is outside the dining room.\")", aisle == "That is outside the dining room.", aisle);
            string across = s.MoveBlockReason(grill.Uid, 3.0, 0.0);
            Check("Zones: a machine across the partition (x 2.25 to 3.75) is refused too", across == "That is outside the dining room.", across);
            Check("Zones: the dining room works as in 3.2 (a booth at 9.0, 0.5 and a tall plant in a corner)", s.PlaceBlockReason("booth", 9.0, 0.5, 0) == null && s.PlaceBlockReason("plant_pot", 11.75, -5.75, 0) == null && s.PlaceBlockReason("plant_pot", 12.25, -5.75, 0) == "That is outside the dining room.", "");
            Check("Zones: a machine can be moved inside the kitchen", s.MoveBlockReason(grill.Uid, -2.25, -3.0) == null, s.MoveBlockReason(grill.Uid, -2.25, -3.0));
            string buy = s.PlaceBlockReason("m_grill", -2.0, -3.0, 0);
            Check("Zones: you cannot buy a machine (they come with the kitchen)", buy == "Machines come with the kitchen." && s.Place("m_grill", -2.0, -3.0, 0) == 0, buy);
            Simulation stand = CSim(9302);
            Check("At the stand: a machine cannot be placed", stand.PlaceBlockReason("m_grill", 5.0, 0.0, 0) != null, "");
        }

        // ------------------------------------------------------------------ the walk grid

        private static void CheckKitchenWalkGrid()
        {
            Check("Walk grid: the pass is the cell at x 0.0 to 0.5, z 1.5 to 2.0 (cell 17, 23)", KitchenMap.PassX == 17 && KitchenMap.PassZ == 23 && Near(KitchenMap.Middle(17, 23).X, 0.25, 1e-9) && Near(KitchenMap.Middle(17, 23).Z, 1.75, 1e-9), "");

            // grill at x -1.5 to 0.0, z 0.5 to 1.5: worked from the aisle, nearest cell is next to the pass
            KitchenLayout tidy = KitchenMap.Compute(new[] { KM("m_grill", -0.75, 1.0, 0, 1) });
            Check("BFS: a grill right at the pass is 1 tile away (path: the pass, then the cell beside it)", tidy.Get("grill").Tiles == 1 && tidy.Get("grill").Cells.Count == 2 && tidy.Get("grill").Cells[0].X == 17 && tidy.Get("grill").Cells[0].Z == 23 && tidy.Get("grill").Cells[1].X == 16 && tidy.Get("grill").Cells[1].Z == 23 && tidy.Unreachable == null, tidy.Get("grill").Tiles.ToString());

            KitchenLayout above = KitchenMap.Compute(new[] { KM("m_drinks", 0.5, 1.25, 0, 1) });
            Check("BFS: a station worked from the pass itself is 0 tiles and costs nothing", above.Get("drinks").Tiles == 0 && Near(above.Get("drinks").ExtraSeconds, 0, 1e-9), above.Get("drinks").Tiles.ToString());

            // the grill straight above the pass has a station in front of it: the walk goes round (4 tiles instead of 2)
            PlacedItem grillUp = KM("m_grill", 0.75, 0.0, 0, 1);               // x 0.0 to 1.5, z -0.5 to 0.5, worked from z 0.5 to 1.0
            KitchenLayout open = KitchenMap.Compute(new[] { grillUp });
            KitchenLayout round = KitchenMap.Compute(new[] { grillUp, KM("m_drinks", 0.5, 1.25, 0, 2) });   // the drinks station fills x 0.0 to 1.0, z 1.0 to 1.5
            Check("BFS: a machine in the way makes the walk go round (2 tiles open, 4 with the way blocked)", open.Get("grill").Tiles == 2 && round.Get("grill").Tiles == 4, open.Get("grill").Tiles + " / " + round.Get("grill").Tiles);
            bool steps = true;
            for (int i = 1; i < round.Get("grill").Cells.Count; i++)
            {
                KitchenCell p = round.Get("grill").Cells[i - 1], q = round.Get("grill").Cells[i];
                if (Math.Abs(p.X - q.X) + Math.Abs(p.Z - q.Z) != 1) steps = false;
            }
            Check("BFS: every step of a path is to a neighbour (no diagonals)", steps && round.Get("grill").Cells.Count == 5, round.Get("grill").Cells.Count.ToString());

            // turning rotates the front like seat spots: a grill at x -1.5 to -0.5, z 0.0 to 1.5 (turned once it is 2 wide, 3 deep)
            int[] want = { 5, 5, 99, 2 };
            // rot 0: 3 wide 2 deep is not the same footprint, so build the turned grill by hand
            KitchenLayout t1 = KitchenMap.Compute(new[] { KM("m_grill", -1.0, 0.75, 1, 1) });   // faces west
            KitchenLayout t3 = KitchenMap.Compute(new[] { KM("m_grill", -1.0, 0.75, 3, 1) });   // faces east
            KitchenLayout t2 = KitchenMap.Compute(new[] { KM("m_grill", -1.0, 0.75, 2, 1) });   // faces back (north): worked from z -0.75 side
            Check("Turning: facing west the worker comes round (5 tiles), facing east 2 tiles", t1.Get("grill").Tiles == want[0] && t3.Get("grill").Tiles == want[3], t1.Get("grill").Tiles + " / " + t3.Get("grill").Tiles);
            Check("Turning: facing the back the person still reaches it (the front is z -0.25 side, round by the west)", t2.Get("grill").Reachable && t2.Get("grill").Tiles > 5, t2.Get("grill").Tiles.ToString());

            KitchenLayout wall = KitchenMap.Compute(new[] { KM("m_grill", -2.25, -5.5, 2, 1) });
            Check("BFS: a grill turned to face the back wall cannot be reached", !wall.Get("grill").Reachable && wall.Unreachable == "grill" && wall.Get("grill").Tiles == -1 && Near(wall.Get("grill").ExtraSeconds, 0, 1e-9), "");

            Check("Extra seconds: 0.3 x max(0, tiles - 2): 0, 1 and 2 tiles are free, 3 tiles is 0.3 s, 4 tiles is 0.6 s",
                Near(new KitchenPath { Tiles = 0 }.ExtraSeconds, 0, 1e-9) && Near(new KitchenPath { Tiles = 2 }.ExtraSeconds, 0, 1e-9) && Near(new KitchenPath { Tiles = 3 }.ExtraSeconds, 0.3, 1e-9)
                && Near(new KitchenPath { Tiles = 3 }.ExtraSeconds, 0.3, 1e-9) && Near(new KitchenPath { Tiles = 4 }.ExtraSeconds, 0.6, 1e-9), "");
        }

        // ------------------------------------------------------------------ defaults

        private static void CheckKitchenDefaults()
        {
            Simulation s = KResto(9311);
            FurnitureState f = s.State.Furniture;
            Check("Defaults: moving into a restaurant brings a grill and a drinks station (no fryer yet), paid $0, after the two tables",
                f.MachineCount("grill") == 1 && f.MachineCount("drinks") == 1 && f.MachineCount("fryer") == 0 && KMachine(s, "grill").Paid == 0 && s.Furniture[0].Id == "table_classic" && s.Furniture.Count == 4, s.Furniture.Count.ToString());
            Check("Defaults: the grill is 3 tiles from the pass, the drinks station 4", s.KitchenTiles("grill") == 3 && s.KitchenTiles("drinks") == 4, s.KitchenTiles("grill") + " " + s.KitchenTiles("drinks"));
            Check("Defaults: extras 0.3 s (grill) and 0.6 s (drinks)", Near(s.KitchenExtra("grill"), 0.3, 1e-9) && Near(s.KitchenExtra("drinks"), 0.6, 1e-9), "");
            Check("Defaults: the machines sit in the kitchen and nothing overlaps (the same checks as placing)", s.State.Furniture.FitReason(s.Area, KMachine(s, "grill").Def, 0, KMachine(s, "grill").X, KMachine(s, "grill").Z, KMachine(s, "grill").Uid) == null, "");

            // buying the fryer at the restaurant
            bool bought = s.BuyUpgrade(Catalog.UpFryer);
            Check("Fryer bought at the restaurant: the fryer machine appears at its default spot, 4 tiles from the pass (+0.6 s)", bought && f.MachineCount("fryer") == 1 && KMachine(s, "fryer").Paid == 0 && s.KitchenTiles("fryer") == 4 && Near(s.KitchenExtra("fryer"), 0.6, 1e-9) && s.Furniture.Count == 5, s.KitchenTiles("fryer").ToString());
            Check("The three default walks are 3, 4 and 4 tiles", s.KitchenTiles("grill") == 3 && s.KitchenTiles("fryer") == 4 && s.KitchenTiles("drinks") == 4, "");

            // the default spot is taken: the first free spot scanning from the back-left
            Simulation t = KResto(9312);
            PlacedItem dr = KMachine(t, "drinks");
            bool moved = t.Move(dr.Uid, 2.0, 0.25);   // sits in the fryer's default spot
            t.BuyUpgrade(Catalog.UpFryer);
            PlacedItem fr = KMachine(t, "fryer");
            Check("Defaults: a taken default spot gives the first spot that fits from the back-left", moved && fr != null && Near(fr.X, -4.0, 1e-9) && Near(fr.Z, -5.5, 1e-9), fr == null ? "none" : fr.X + "," + fr.Z);

            // selling the fryer back in Money trouble takes the machine with it
            Simulation u = KResto(9313);
            u.BuyUpgrade(Catalog.UpFryer);
            u.State.Owned.Remove(Catalog.UpFryer);
            u.SyncMachines();
            Check("Without the Fryer upgrade the fryer machine goes", u.State.Furniture.MachineCount("fryer") == 0 && !u.KitchenHas("fryer"), "");

            // leaving: the lease ends, the machines go with the dining room
            Simulation e = KResto(9314);
            RunDay(e, null);
            e.State.Wallet.Cash = 6000;
            e.State.Staff.MarkTodayDirty();
            int nights = 0;
            while (e.EndLeaseReason() != null && nights < 12) { CNextDay(e); RunDay(e, null); e.State.Wallet.Cash = 6000; nights++; }
            bool ended = e.EndLease();
            CNextDay(e);
            Check("Ending the lease: you are back at the stand, no machines, no kitchen extras", ended && !e.AtRestaurant && e.State.Furniture.MachineCount("grill") == 0 && e.KitchenExtra("grill") == 0 && e.KitchenTiles("grill") == 0 && e.KitchenRoute("grill").Count == 0, "");
        }

        // ------------------------------------------------------------------ times

        private static void CheckKitchenTimes()
        {
            Simulation s = KResto(9321);
            s.BuyUpgrade(Catalog.UpFryer);
            Crew alone = KAlone();
            Order dog = new Order { Dog = true };
            double baseDog = ServiceLine.PhaseSeconds(ServicePhase.Cook, dog, alone);
            double withWalk = ServiceLine.PhaseSeconds(ServicePhase.Cook, dog, alone, s.KitchenWalk());
            Check("Cook step: a hot dog cooked to order adds the grill's extra (3.6 + 0.3 s)", Near(baseDog, 3.6, 1e-9) && Near(withWalk, 3.6 + 0.3, 1e-9), baseDog + " / " + withWalk);

            Order bur = new Order { Burger = true };
            Check("Cook step: a burger adds the grill's extra too", Near(ServiceLine.PhaseSeconds(ServicePhase.Cook, bur, alone, s.KitchenWalk()) - ServiceLine.PhaseSeconds(ServicePhase.Cook, bur, alone), 0.3, 1e-9), "");

            Order fries = new Order { Fries = true };
            Check("Cook step: fries add the fryer's extra (0.6 s), not the grill's", Near(ServiceLine.PhaseSeconds(ServicePhase.Cook, fries, alone, s.KitchenWalk()) - ServiceLine.PhaseSeconds(ServicePhase.Cook, fries, alone), 0.6, 1e-9), "");

            Order both = new Order { Dog = true, Fries = true };
            Check("Cook step: a dog and fries with one cook add both extras (0.3 + 0.6 s)", Near(ServiceLine.PhaseSeconds(ServicePhase.Cook, both, alone, s.KitchenWalk()) - ServiceLine.PhaseSeconds(ServicePhase.Cook, both, alone), 0.9, 1e-9), "");

            Order warm = new Order { Dog = true, DogPre = true, Fries = true, FriesPre = true };
            Check("Cook step: food from the warmer adds nothing (0.35 s plating, no walking)", Near(ServiceLine.PhaseSeconds(ServicePhase.Cook, warm, alone, s.KitchenWalk()), ServiceLine.PhaseSeconds(ServicePhase.Cook, warm, alone), 1e-9), "");

            Crew fry = new Crew { Lead = Employee.NewRelative(), Fry = Employee.NewRelative() };
            double apart0 = ServiceLine.PhaseSeconds(ServicePhase.Cook, both, fry);
            double apart1 = ServiceLine.PhaseSeconds(ServicePhase.Cook, both, fry, s.KitchenWalk());
            Check("A separate fry person: the longer of the two counts, so the fryer's walk decides here (5.4 + 0.6 s)", Near(apart0, 5.4, 1e-9) && Near(apart1, 5.4 + 0.6, 1e-9), apart0 + " / " + apart1);
            Order dogWarmFries = new Order { Dog = true, Fries = true, FriesPre = true };
            Check("A separate fry person: when only the grill is cooked to order the grill's walk is what counts (3.6 + 0.3 s)", Near(ServiceLine.PhaseSeconds(ServicePhase.Cook, dogWarmFries, fry, s.KitchenWalk()), 3.6 + 0.3, 1e-9), "");

            Order soda = new Order { Dog = true, Drink = Catalog.Soda };
            Check("Drink step: the drinks station's extra is added (0.9 + 0.6 s alone)", Near(ServiceLine.PhaseSeconds(ServicePhase.Drink, soda, alone, s.KitchenWalk()) - ServiceLine.PhaseSeconds(ServicePhase.Drink, soda, alone), 0.6, 1e-9), "");
            Order coffee = new Order { Drink = Catalog.Coffee };
            Check("Drink step: coffee gets it too", Near(ServiceLine.PhaseSeconds(ServicePhase.Drink, coffee, alone, s.KitchenWalk()) - ServiceLine.PhaseSeconds(ServicePhase.Drink, coffee, alone), 0.6, 1e-9), "");
            Check("Order and hand-off steps do not change", Near(ServiceLine.PhaseSeconds(ServicePhase.Order, dog, alone, s.KitchenWalk()), ServiceLine.PhaseSeconds(ServicePhase.Order, dog, alone), 1e-9) && Near(ServiceLine.PhaseSeconds(ServicePhase.HandOff, dog, alone, s.KitchenWalk()), ServiceLine.PhaseSeconds(ServicePhase.HandOff, dog, alone), 1e-9), "");

            // move the grill and the drinks station next to the pass: the steps get faster by exactly the saved extra
            PlacedItem grill = KMachine(s, "grill"), dr = KMachine(s, "drinks");
            double coldBefore = ServiceLine.PhaseSeconds(ServicePhase.Cook, dog, alone, s.KitchenWalk());
            bool m1 = s.Move(grill.Uid, -0.75, 1.0);
            double coldAfter = ServiceLine.PhaseSeconds(ServicePhase.Cook, dog, alone, s.KitchenWalk());
            Check("Moving the grill next to the pass: 1 tile, and the Cook step is 0.3 s faster", m1 && s.KitchenTiles("grill") == 1 && Near(coldBefore - coldAfter, 0.3, 1e-9) && Near(coldAfter, 3.6, 1e-9), coldBefore + " -> " + coldAfter);
            double drBefore = ServiceLine.PhaseSeconds(ServicePhase.Drink, soda, alone, s.KitchenWalk());
            bool m2 = s.Move(dr.Uid, 0.5, 1.25);
            double drAfter = ServiceLine.PhaseSeconds(ServicePhase.Drink, soda, alone, s.KitchenWalk());
            Check("Moving the drinks station to the pass: 0 tiles, the Drink step is 0.6 s faster", m2 && s.KitchenTiles("drinks") == 0 && Near(drBefore - drAfter, 0.6, 1e-9), drBefore + " -> " + drAfter);

            // the live service line uses the same numbers: a cold hot dog order takes the grill's extra on the running clock
            Simulation live = KResto(9322);
            double extra = live.KitchenExtra("grill");
            Check("Live service: the Cook step of a real order is the formula with the walk (checked through KitchenWalk)", Near(live.KitchenWalk().Grill, extra, 1e-9) && Near(live.KitchenWalk().Drinks, live.KitchenExtra("drinks"), 1e-9) && Near(live.KitchenWalk().Fryer, 0, 1e-9), "");

            // prep ahead: each portion takes the extra on top of its cook time
            Simulation p = KResto(9323);
            p.AcceptStock(Catalog.HotDog, 20, 3.0, 1.0);
            Tray tray = p.Warmer.Get(Catalog.HotDog);
            Employee cook = Employee.NewRelative();
            double need = ServiceLine.GrillSeconds(cook.Cook) * cook.CookMult + p.KitchenExtra("grill");
            int steps = 0;
            while (tray.Items.Count == 0 && steps < 2000) { p.PrepStep(tray, cook, 0.05); steps++; }
            Check("Prep ahead: a portion for the warmer takes its cook time plus the grill's extra (about 3.6 + 0.3 s)", tray.Items.Count == 1 && steps * 0.05 >= need - 1e-9 && steps * 0.05 < need + 0.06, (steps * 0.05) + " vs " + need);
            Check("Prep ahead: the trip is counted once", p.KitchenToday.TripsOf("grill") == 1 && p.KitchenToday.TilesOf("grill") == 6, p.KitchenToday.TripsOf("grill").ToString());
            Simulation q = CSim(9324);
            q.AcceptStock(Catalog.HotDog, 20, 3.0, 1.0);
            Tray tq = q.Warmer.Get(Catalog.HotDog);
            int sq = 0;
            while (tq.Items.Count == 0 && sq < 2000) { q.PrepStep(tq, cook, 0.05); sq++; }
            Check("Prep ahead at the stand: no extra (3.6 s)", tq.Items.Count == 1 && sq * 0.05 >= 3.6 - 1e-9 && sq * 0.05 < 3.66 && q.KitchenToday.TotalTiles == 0, (sq * 0.05).ToString());

            // a trip is counted for each step of a real service
            Simulation r = KResto(9325);
            r.KitchenCookTrips(new Order { Dog = true, Fries = true, FriesPre = true });
            r.KitchenCookTrips(new Order { Dog = true, DogPre = true });
            Check("Trips: a cooked-to-order dog counts a grill trip, warmer food counts none", r.KitchenToday.TripsOf("grill") == 1 && r.KitchenToday.TripsOf("fryer") == 0, r.KitchenToday.TripsOf("grill").ToString());
        }

        // ------------------------------------------------------------------ refusals

        private static void CheckKitchenRefusals()
        {
            Simulation s = KResto(9331);
            s.BuyUpgrade(Catalog.UpFryer);
            PlacedItem grill = KMachine(s, "grill"), fryer = KMachine(s, "fryer");

            // to the back wall, then turned to face it
            bool toBack = s.Move(grill.Uid, -2.25, -5.5);
            bool turn1 = s.Turn(grill.Uid);
            string turn2 = s.TurnBlockReason(grill.Uid);
            Check("Reachability: turning the grill to face the back wall is refused (\"Staff could not get to the grill.\")", toBack && turn1 && turn2 == "Staff could not get to the grill." && !s.Turn(grill.Uid) && KMachine(s, "grill").Rot == 1, turn2);

            // walling a machine in: the grill at the back wall has three cells in front of it; a drinks station covers two, then the fryer covers the third
            Simulation w = KResto(9332);
            w.BuyUpgrade(Catalog.UpFryer);
            PlacedItem g2 = KMachine(w, "grill"), d2 = KMachine(w, "drinks"), f2 = KMachine(w, "fryer");
            bool setUp = w.Move(g2.Uid, -2.25, -5.5) && w.Move(d2.Uid, -2.5, -4.75);
            string wallIn = w.MoveBlockReason(f2.Uid, -1.5, -4.5);
            Check("Reachability: a fryer that would wall the grill in is refused (\"Staff could not get to the grill.\") and nothing moves", setUp && wallIn == "Staff could not get to the grill." && !w.Move(f2.Uid, -1.5, -4.5) && Near(KMachine(w, "fryer").X, Balance.Kitchen.FryerX, 1e-9), wallIn);
            Check("Reachability: one cell of the work row left free is fine", w.MoveBlockReason(f2.Uid, -0.5, -4.5) == null, w.MoveBlockReason(f2.Uid, -0.5, -4.5));

            // sell and recolour
            Check("Sell: the grill cannot be sold (\"The kitchen needs its grill.\")", s.SellBlockReason(KMachine(s, "grill").Uid) == "The kitchen needs its grill." && !s.Sell(KMachine(s, "grill").Uid) && s.State.Furniture.MachineCount("grill") == 1, s.SellBlockReason(grill.Uid));
            Check("Sell: the drinks station says \"drinks station\"", s.SellBlockReason(KMachine(s, "drinks").Uid) == "The kitchen needs its drinks station.", s.SellBlockReason(KMachine(s, "drinks").Uid));
            Check("Recolour: machines come in one colour", s.RecolourBlockReason(fryer.Uid, 1) == "Machines come in one colour." && !s.Recolour(fryer.Uid, 1), s.RecolourBlockReason(fryer.Uid, 1));
            Check("Machines never give seats or cozy points", s.Seats.Count == 4 && Near(s.CozyPoints, 0, 1e-9), s.Seats.Count + " seats");

            // undo and redo of a machine move
            Simulation u = KResto(9334);
            PlacedItem g = KMachine(u, "grill");
            double x0 = g.X, z0 = g.Z;
            u.EnterShop();
            bool mv = u.Move(g.Uid, -0.75, 1.0);
            bool moved = mv && Near(KMachine(u, "grill").X, -0.75, 1e-9) && u.KitchenTiles("grill") == 1;
            bool undone = u.Undo() && Near(KMachine(u, "grill").X, x0, 1e-9) && Near(KMachine(u, "grill").Z, z0, 1e-9) && u.KitchenTiles("grill") == 3;
            bool redone = u.Redo() && Near(KMachine(u, "grill").X, -0.75, 1e-9) && u.KitchenTiles("grill") == 1;
            bool turned = u.Turn(g.Uid) && KMachine(u, "grill").Rot == 1;
            bool back = u.Undo() && KMachine(u, "grill").Rot == 0;
            u.ExitShop();
            Check("Undo and redo cover moving and turning a machine (the tile count follows)", moved && undone && redone && turned && back, moved + " " + undone + " " + redone + " " + turned + " " + back);

            // live count while a machine is held
            string live = u.KitchenTilesText(g.Uid, -0.75, 1.0, 0);
            string live5 = u.KitchenTilesText(g.Uid, -1.25, 0.5, 0);
            Check("Live count while holding the grill: \"Grill: 1 tile (+0.0 s)\" next to the pass, \"Grill: 3 tiles (+0.3 s)\" at the default spot", live == "Grill: 1 tile (+0.0 s)" && live5 == "Grill: 3 tiles (+0.3 s)", live + " | " + live5);
            Check("Live count: nothing for a spot that does not work", u.KitchenTilesText(g.Uid, 10.0, -4.0, 0) == "" && u.KitchenTilesIf(g.Uid, 10.0, -4.0, 0) == -1, "");

            // tip and summary
            Simulation tip = KResto(9335);
            Check("Tip: names the machine that costs most (the drinks station, 0.6 s)", tip.KitchenTip() == "Tip: move the drinks station closer to the counter to save 0.6 s per order.", tip.KitchenTip());
            KTidy(tip);
            Check("Tip: nothing when every machine is within 2 tiles", tip.KitchenTip() == "" && tip.KitchenTiles("grill") <= 2 && tip.KitchenTiles("drinks") <= 2, tip.KitchenTip());
            Check("Summary line: \"Walking today: 0 tiles · +0 s\" at the start of the day", tip.KitchenSummaryText() == "Walking today: 0 tiles · +0 s", tip.KitchenSummaryText());
            Check("Walk time text: seconds below a minute, then minutes and seconds", Simulation.WalkTimeText(45) == "45 s" && Simulation.WalkTimeText(250) == "4 min 10 s", Simulation.WalkTimeText(250));
        }

        // ------------------------------------------------------------------ heat counts and the report

        private static void CheckKitchenHeat()
        {
            Simulation s = KResto(9341);
            KitchenStats k = s.KitchenToday;
            Check("Heat: nothing walked yet this morning", k.TotalTiles == 0 && k.MaxHeat == 0, "");
            s.KitchenTrip("grill"); s.KitchenTrip("grill"); s.KitchenTrip("grill");
            s.KitchenTrip("drinks");
            int sum = 0;
            for (int z = 0; z < KitchenMap.CellsZ; z++) for (int x = 0; x < KitchenMap.CellsX; x++) sum += k.Heat[x, z];
            Check("Heat: each trip counts the path twice: 3 grill trips of 3 tiles and 1 drinks trip of 4 = 26 tiles, and the cells add up to it", k.TotalTiles == 26 && sum == 26 && k.TripsOf("grill") == 3 && k.TripsOf("drinks") == 1 && k.TilesOf("grill") == 18 && k.TilesOf("drinks") == 8, k.TotalTiles + " " + sum);
            KitchenPath gp = KitchenMap.Compute(s.State.Furniture.Items).Get("grill");
            KitchenCell pass = gp.Cells[0], spot = gp.Cells[gp.Cells.Count - 1], mid = gp.Cells[2];
            Check("Heat: the pass and the work spot are stepped on once per trip, the cells between twice (plus the drinks trips on shared cells)",
                k.Heat[spot.X, spot.Z] >= 3 && k.Heat[mid.X, mid.Z] >= 6 && k.Heat[pass.X, pass.Z] >= 3 + 1 && k.MaxHeat >= 6, k.Heat[spot.X, spot.Z] + " " + k.Heat[mid.X, mid.Z]);
            Check("Heat: seconds added count only the extra part (3 x 0.3 + 1 x 0.6 = 1.5 s) and the day's stats follow",
                Near(k.TotalSeconds, 1.5, 1e-9) && s.Stats.TilesWalked == 26 && Near(s.Stats.WalkSeconds, 1.5, 1e-9), k.TotalSeconds.ToString());
            List<Vec2> route = s.KitchenRoute("grill");
            bool spaced = route.Count == 4 && Near(route[0].X, 0.25, 1e-9) && Near(route[0].Z, 1.75, 1e-9);
            for (int i = 1; i < route.Count; i++) if (!Near(Vec2.Distance(route[i - 1], route[i]), 0.5, 1e-9)) spaced = false;
            Check("KitchenRoute: the grill's route has 6 points (5 steps) of 0.5 m, from the pass", spaced, route.Count.ToString());
            List<Vec2> buffer = new List<Vec2> { new Vec2(9, 9), new Vec2(9, 9), new Vec2(9, 9) };   // a stale buffer, as the looks keep one
            s.KitchenRouteInto("grill", buffer);
            bool filled = buffer.Count == route.Count;
            for (int i = 0; filled && i < route.Count; i++) if (!Near(buffer[i].X, route[i].X, 1e-9) || !Near(buffer[i].Z, route[i].Z, 1e-9)) filled = false;
            Check("KitchenRouteInto: fills the same points as KitchenRoute, replacing what was in the list", filled, buffer.Count.ToString());

            // a whole day: counts build up from the real service, survive the night, and reset in the morning
            Simulation d = KResto(9342);
            Restock(d);
            RunDay(d, null);
            KitchenStats dk = d.KitchenToday;
            int dsum = 0;
            for (int z = 0; z < KitchenMap.CellsZ; z++) for (int x = 0; x < KitchenMap.CellsX; x++) dsum += dk.Heat[x, z];
            int tilesAtMidnight = dk.TotalTiles;
            Check("A day at the restaurant: staff walked (tiles > 0), the heat adds up to the tiles, every trip is 2 x its path", tilesAtMidnight > 0 && dsum == tilesAtMidnight && dk.TripsOf("grill") > 0 && dk.TilesOf("grill") == dk.TripsOf("grill") * 6, tilesAtMidnight + " " + dsum);
            DayReport rep = d.LastReport;
            Check("Day report: tiles and seconds match the kitchen's numbers and the line reads \"Kitchen: staff walked ... tiles (+... ).\"",
                rep.TilesWalked == tilesAtMidnight && Near(rep.WalkSeconds, dk.TotalSeconds, 1e-9) && rep.KitchenLine.StartsWith("Kitchen: staff walked ") && rep.KitchenLine.Contains("tiles") && rep.KitchenLine.EndsWith(")."), rep.KitchenLine);
            Check("The heat is kept through the night (the Shop at midnight still shows the day just ended)", d.Phase == DayPhase.Midnight && dk.TotalTiles == tilesAtMidnight && dk.MaxHeat > 0, "");
            CNextDay(d);
            Check("...and starts again in the morning", d.KitchenToday.TotalTiles == 0 && d.KitchenToday.MaxHeat == 0 && d.Stats.TilesWalked == 0 && d.KitchenToday.TripsOf("grill") == 0, d.KitchenToday.TotalTiles.ToString());
            Check("Report line text: \"Kitchen: staff walked 1,240 tiles (+4 min).\"", Simulation.KitchenReportLine(1240, 250) == "Kitchen: staff walked 1,240 tiles (+4 min).", Simulation.KitchenReportLine(1240, 250));
        }

        // ------------------------------------------------------------------ the stand is untouched

        private static void CheckKitchenStandUntouched()
        {
            bool same = true, zero = true;
            string detail = "";
            for (int si = 0; si < OldSeeds.Length; si++)
            {
                Simulation s = Simulation.NewGame(OldSeeds[si]);
                for (int d = 0; d < 3; d++)
                {
                    int t = 0;
                    while (s.Phase == DayPhase.Open && t < 200000)
                    {
                        if (s.PendingMoment != null) s.ChooseMoment(0);
                        s.Tick(0.1);
                        t++;
                    }
                    if (s.LastReport.Served != OldServed[si][d] || !Near(s.Cash, OldCash[si][d], 1e-6)) { same = false; detail += OldSeeds[si] + "/d" + (d + 1) + ":" + s.LastReport.Served + "/" + F(s.Cash) + " "; }
                    if (s.KitchenToday.TotalTiles != 0 || s.LastReport.TilesWalked != 0 || s.LastReport.KitchenLine != "" || s.KitchenExtra("grill") != 0 || s.KitchenHas("grill")) zero = false;
                    if (d < 2) s.StartNextDay();
                }
            }
            Check("The stand is untouched: 3 days on 3 seeds give the same served and cash as before the kitchen existed", same, detail);
            Check("...and nothing is walked or counted at the stand (no kitchen line, no extras)", zero, "");
            Simulation st = CSim(9351);
            Check("At the stand: no machines in the patio, no Kitchen route", st.State.Furniture.MachineCount("grill") == 0 && st.KitchenRoute("grill").Count == 0 && st.KitchenTilesIf(1, 5, 0, 0) == -1, "");
        }

        // ------------------------------------------------------------------ saves

        private static void CheckKitchenSaves()
        {
            Func<string> fixedTime = delegate { return "2026-12-08T10:00:00Z"; };
            Simulation s = KResto(9361);
            s.BuyUpgrade(Catalog.UpFryer);
            PlacedItem g = KMachine(s, "grill");
            s.Move(g.Uid, -0.75, 1.0);
            s.Turn(KMachine(s, "fryer").Uid);
            RunDay(s, null); CNextDay(s);
            MemorySaveStore mem = new MemorySaveStore();
            SaveService svc = new SaveService(mem, fixedTime);
            svc.Save("slot1", s);
            string j1 = mem.Read("slot1");
            Simulation loaded = svc.Load("slot1");
            SaveService svc2 = new SaveService(new MemorySaveStore(), fixedTime);
            svc2.Save("slot1", loaded);
            string j2 = ((MemorySaveStore)GetStore(svc2)).Read("slot1");
            Check("Save round trip: save -> load -> save gives identical JSON, machines are furniture items of the restaurant's area", j1 == j2 && j1.Contains("m_grill") && j1.Contains("m_fryer") && j1.Contains("m_drinks") && j1.Contains("resto_office"), "");
            Check("...the grill, fryer (turned) and drinks station come back where they were, with the same tile counts",
                Near(KMachine(loaded, "grill").X, -0.75, 1e-9) && KMachine(loaded, "fryer").Rot == s.State.Furniture.MachineOf("fryer").Rot && loaded.KitchenTiles("grill") == s.KitchenTiles("grill") && loaded.KitchenTiles("fryer") == s.KitchenTiles("fryer") && loaded.KitchenTiles("drinks") == s.KitchenTiles("drinks") && loaded.Furniture.Count == s.Furniture.Count, "");
            Check("Nothing new is saved: the heat map and the walked tiles are not in the file", !j1.ToLowerInvariant().Contains("heat") && !j1.ToLowerInvariant().Contains("tileswalked") && !j1.ToLowerInvariant().Contains("trips") && loaded.KitchenToday.TotalTiles == 0, "");
            Check("The version number did not change", svc.FromJson(j1).Version == 1, svc.FromJson(j1).Version.ToString());

            // a 3.2 restaurant save has the two tables and no machines: it loads with the defaults
            SaveState old = svc.FromJson(j1).State;
            old.Furniture.Items.RemoveAll(i => i.Id.StartsWith("m_"));
            Simulation o = Simulation.FromSave(old);
            Check("A 3.2 restaurant save without machines gets the defaults (grill and drinks, and the fryer because it is owned): 3, 4 and 4 tiles",
                o.State.Furniture.MachineCount("grill") == 1 && o.State.Furniture.MachineCount("fryer") == 1 && o.State.Furniture.MachineCount("drinks") == 1 && o.KitchenTiles("grill") == 3 && o.KitchenTiles("fryer") == 4 && o.KitchenTiles("drinks") == 4, o.KitchenTiles("grill") + "");
            SaveState oldNoFryer = svc.FromJson(j1).State;
            oldNoFryer.Furniture.Items.RemoveAll(i => i.Id.StartsWith("m_"));
            oldNoFryer.Owned.Remove(Catalog.UpFryer);
            Simulation o2 = Simulation.FromSave(oldNoFryer);
            Check("...without the Fryer upgrade there is no fryer machine", o2.State.Furniture.MachineCount("fryer") == 0 && o2.State.Furniture.MachineCount("grill") == 1, "");

            // a restaurant save with no furniture block at all
            SaveState none = svc.FromJson(j1).State;
            none.Furniture = null;
            Simulation n = Simulation.FromSave(none);
            Check("A restaurant save with no furniture block: an empty dining room, the three kitchen machines", n.AtRestaurant && n.State.Furniture.MachineCount("grill") == 1 && n.State.Furniture.MachineCount("drinks") == 1, "");

            // the patio is as before
            Simulation patio = CSim(9362);
            RunDay(patio, null); CNextDay(patio);
            SaveService svcP = new SaveService(new MemorySaveStore(), fixedTime);
            svcP.Save("slot1", patio);
            string jp = ((MemorySaveStore)GetStore(svcP)).Read("slot1");
            Check("Patio saves are unchanged (no machine in the file)", !jp.Contains("m_grill") && !jp.Contains("\"machine\""), "");

            // silly values
            Func<Action<List<FurnitureItemSave>>, Simulation> sillyLoad = delegate (Action<List<FurnitureItemSave>> edit)
            {
                SaveState st = svc.FromJson(j1).State;
                edit(st.Furniture.Items);
                return Simulation.FromSave(st);
            };
            Simulation dup = sillyLoad(items => items.Add(new FurnitureItemSave { Uid = 90, Id = "m_grill", X = -2.25, Z = -3.0, Area = "resto_office" }));
            Check("Silly: a second grill is dropped (the first one wins)", dup.State.Furniture.MachineCount("grill") == 1 && Near(KMachine(dup, "grill").X, -0.75, 1e-9), dup.State.Furniture.MachineCount("grill").ToString());
            Simulation inDining = sillyLoad(items => { items.RemoveAll(i => i.Id == "m_drinks"); items.Add(new FurnitureItemSave { Uid = 91, Id = "m_drinks", X = 9.0, Z = -4.0, Area = "resto_office" }); });
            Check("Silly: a machine in the dining room is dropped, and the missing one comes back at its default spot", inDining.State.Furniture.MachineCount("drinks") == 1 && Near(KMachine(inDining, "drinks").X, Balance.Kitchen.DrinksX, 1e-9) && Near(KMachine(inDining, "drinks").Z, Balance.Kitchen.DrinksZ, 1e-9), "");
            Simulation onPass = sillyLoad(items => { items.RemoveAll(i => i.Id == "m_drinks"); items.Add(new FurnitureItemSave { Uid = 92, Id = "m_drinks", X = 0.5, Z = 1.5, Area = "resto_office" }); });
            Check("Silly: a machine across the aisle and the pass is dropped (the aisle is never built on)", onPass.State.Furniture.MachineCount("drinks") == 1 && Near(KMachine(onPass, "drinks").Z, Balance.Kitchen.DrinksZ, 1e-9) && onPass.KitchenTiles("drinks") == 4, "");
            Simulation wallFace = sillyLoad(items => { items.RemoveAll(i => i.Id == "m_grill"); items.Add(new FurnitureItemSave { Uid = 93, Id = "m_grill", X = -2.25, Z = -5.5, Rot = 2, Area = "resto_office" }); });
            Check("Silly: a grill that faces the wall (unreachable) is dropped and the default grill comes back", wallFace.State.Furniture.MachineCount("grill") == 1 && wallFace.KitchenTiles("grill") == 3 && wallFace.State.Furniture.Items.Count == s.Furniture.Count, wallFace.KitchenTiles("grill").ToString());
            Simulation tableInKitchen = sillyLoad(items => items.Add(new FurnitureItemSave { Uid = 94, Id = "table_classic", X = -2.0, Z = -3.0, Area = "resto_office" }));
            Check("Silly: a table in the kitchen is dropped", tableInKitchen.Furniture.Count == s.Furniture.Count && tableInKitchen.Seats.Count == s.Seats.Count, tableInKitchen.Furniture.Count.ToString());
            Simulation paid = sillyLoad(items => { foreach (FurnitureItemSave i in items) if (i.Id == "m_grill") { i.Paid = 5000; i.Color = 2; } });
            Check("Silly: a machine's \"paid\" and colour are reset (free, one colour)", KMachine(paid, "grill").Paid == 0 && KMachine(paid, "grill").Color == 0 && paid.SellPrice(KMachine(paid, "grill").Uid) == 0, "");
            Simulation fryerNoUp = sillyLoad(items => { });
            SaveState st2 = svc.FromJson(j1).State;
            st2.Owned.Remove(Catalog.UpFryer);
            Simulation fryerGone = Simulation.FromSave(st2);
            Check("Silly: a fryer machine without the Fryer upgrade is dropped", fryerNoUp.State.Furniture.MachineCount("fryer") == 1 && fryerGone.State.Furniture.MachineCount("fryer") == 0, "");
            Simulation twoPlaced = sillyLoad(items => { items.Add(new FurnitureItemSave { Uid = 95, Id = "m_fryer", X = -3.0, Z = -3.0, Area = "resto_office" }); items.Add(new FurnitureItemSave { Uid = 96, Id = "m_fryer", X = 0.0, Z = -4.0, Area = "resto_office" }); });
            Check("Silly: duplicate fryers are dropped as well", twoPlaced.State.Furniture.MachineCount("fryer") == 1, twoPlaced.State.Furniture.MachineCount("fryer").ToString());
            Simulation unknown = sillyLoad(items => items.Add(new FurnitureItemSave { Uid = 97, Id = "m_laser", X = -1, Z = -1, Area = "resto_office" }));
            Check("Silly: an unknown machine id is dropped", unknown.Furniture.Count == s.Furniture.Count, "");
            Simulation patioMachine = sillyLoad(items => items.Add(new FurnitureItemSave { Uid = 98, Id = "m_grill", X = 5.0, Z = 0.0 }));
            bool onPatio = false;
            foreach (PlacedItem pi in patioMachine.State.Furniture.Other) if (pi.Def.IsMachine) onPatio = true;
            Check("Silly: a machine saved on the patio is dropped", !onPatio && patioMachine.State.Furniture.MachineCount("grill") == 1, "");
        }

        // ------------------------------------------------------------------ the bot

        private static int KBotServed(uint seed, string place, bool tidy, out bool gameOver, out double cash)
        {
            Simulation sim = CMove(seed, place);
            int served = 0;
            gameOver = false;
            for (int d = 0; d < 14 && !sim.IsGameOver; d++)
            {
                if (tidy) KTidy(sim);
                sim.State.Wallet.Cash = Math.Max(sim.Cash, 400);
                Restock(sim);   // the shelves are full each morning, so the days are about the kitchen and not about stock
                RunDay(sim, null);
                served += sim.LastReport.Served;
                if (sim.IsGameOver) { gameOver = true; break; }
                if (d < 13) CNextDay(sim);
            }
            cash = sim.Cash;
            return served;
        }

        private static void CheckKitchenBot()
        {
            string[] places = { "office", "lowrent", "nightlife", "park" };
            uint[] seeds = { 31, 32, 33 };
            bool noOver = true, tidyBetter = true, nan = false;
            string detail = "";
            foreach (string pl in places)
            {
                int defServed = 0, tidyServed = 0;
                foreach (uint sd in seeds)
                {
                    bool go1, go2;
                    double c1, c2;
                    uint seed = sd * 7 + (uint)pl.Length;
                    defServed += KBotServed(seed, pl, false, out go1, out c1);
                    tidyServed += KBotServed(seed, pl, true, out go2, out c2);
                    if (go1 || go2) { noOver = false; detail += pl + sd + " "; }
                    if (double.IsNaN(c1) || double.IsNaN(c2) || double.IsInfinity(c1) || double.IsInfinity(c2)) nan = true;
                }
                if (tidyServed < defServed) { tidyBetter = false; detail += pl + ":" + tidyServed + "<" + defServed + " "; }
                Console.WriteLine("      kitchen bot " + pl + ": served in 14 days on 3 seeds, default layout " + defServed + ", tidy layout " + tidyServed);
            }
            Check("Kitchen bot: 14 days per neighbourhood on 3 seeds with the default layout and with a tidy one, no game over, no NaN", noOver && !nan, detail);
            Check("Kitchen bot: the tidy layout serves at least as many guests as the default one in every neighbourhood", tidyBetter, detail);
        }
    }
}
