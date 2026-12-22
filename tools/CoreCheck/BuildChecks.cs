using System;
using System.Collections.Generic;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for step 3.1 (the Shop at the stand). See docs/specs/3.1-build-mode.md section 9.</summary>
    internal static partial class Program
    {
        private static void CheckBuild()
        {
            CheckBuildCatalogue();
            CheckBuildDefaultLayout();
            CheckBuildUnchangedGame();
            CheckBuildPlace();
            CheckBuildMoveTurnRecolourSell();
            CheckBuildGuestsBlock();
            CheckBuildUndoRedo();
            CheckBuildSeatsFollowFurniture();
            CheckBuildOriginalTable();
            CheckBuildRegularNotices();
            CheckBuildTaste();
            CheckBuildCozy();
            CheckBuildSaves();
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>A quiet new game (tutorial off) with this much cash, ready to build.</summary>
        private static Simulation BSim(uint seed, double cash = 5000)
        {
            Simulation sim = FreshSim(seed);
            sim.State.Tutorial.On = false;
            sim.State.Wallet.Cash = cash;
            return sim;
        }

        private static int PlaceOk(Simulation sim, string id, double x, double z, int rot = 0)
        {
            return sim.Place(id, x, z, rot);
        }

        // known scene positions (see StandView / CleanView / scene_dressing.json): the patio must stay clear of them
        private const double BinX = 2.9, BinZ = 2.3, BinRadius = 0.25;

        // ------------------------------------------------------------------ catalogue

        private static void CheckBuildCatalogue()
        {
            bool ok = true;
            string bad = "";
            HashSet<string> ids = new HashSet<string>();
            for (int i = 0; i < Catalog.Furniture.Length; i++)
            {
                FurnitureDef d = Catalog.Furniture[i];
                bool good = !string.IsNullOrEmpty(d.Id) && ids.Add(d.Id) && !string.IsNullOrEmpty(d.Name)
                    && (d.Kind == "table" || d.Kind == "seating" || d.Kind == "decor")
                    && (d.Style == "modern" || d.Style == "rustic" || d.Style == "cute")
                    && d.Price > 0 && d.W >= 1 && d.D >= 1 && d.Colors <= Balance.Build.MaxColors
                    && (d.SoldAt("stand") || d.SoldAt("restaurant")) && d.Seats == d.SeatSpots.Length
                    && (d.Kind == "decor" ? d.Seats == 0 : d.Seats > 0);
                // every seat spot is on the item (inside its footprint)
                for (int k = 0; k < d.SeatSpots.Length; k++)
                    if (Math.Abs(d.SeatSpots[k].Dx) > d.W * Balance.Build.CellSize / 2.0 + 1e-9 || Math.Abs(d.SeatSpots[k].Dz) > d.D * Balance.Build.CellSize / 2.0 + 1e-9) good = false;
                if (!good) { ok = false; bad += d.Id + " "; }
            }
            Check("Catalogue: every item has a kind, style, positive price, footprint and seats that match its seat spots", ok && Catalog.Furniture.Length == 20, bad);   // step 3.2: four restaurant items were added to the ten of 3.1; step 4.5: four upgrades; step 4.7: the ramen bar; step 5.3: the fine table set

            object[][] spec =
            {
                new object[] { "table_classic", "table", "rustic", 150.0, 4, 2, 2, 0.0 },
                new object[] { "table_bistro", "table", "modern", 180.0, 4, 2, 2, 0.5 },
                new object[] { "table_picnic", "table", "cute", 260.0, 4, 4, 4, 1.0 },
                new object[] { "bench", "seating", "rustic", 90.0, 3, 1, 2, 0.0 },
                new object[] { "plant_pot", "decor", "cute", 20.0, 1, 1, 0, 1.0 },
                new object[] { "planter_box", "decor", "rustic", 35.0, 2, 1, 0, 1.0 },
                new object[] { "big_planter", "decor", "rustic", 45.0, 2, 2, 0, 2.0 },
                new object[] { "string_lights", "decor", "cute", 60.0, 4, 1, 0, 2.0 },
                new object[] { "parasol", "decor", "modern", 80.0, 2, 2, 0, 2.0 },
                new object[] { "street_lamp", "decor", "modern", 120.0, 1, 1, 0, 2.0 }
            };
            bool same = true;
            string diff = "";
            for (int i = 0; i < spec.Length; i++)
            {
                FurnitureDef d = Catalog.FurnitureItem((string)spec[i][0]);
                bool m = d != null && d.Kind == (string)spec[i][1] && d.Style == (string)spec[i][2] && Near(d.Price, (double)spec[i][3], 1e-9)
                    && d.W == (int)spec[i][4] && d.D == (int)spec[i][5] && d.Seats == (int)spec[i][6] && Near(d.Cozy, (double)spec[i][7], 1e-9);
                if (!m) { same = false; diff += spec[i][0] + " "; }
            }
            Check("Catalogue: kinds, styles, prices, footprints, seats and cozy points are the spec's ten items of 3.1", same, diff);
            Check("Catalogue: unknown id is null; the Extra table upgrade is hidden but its id still exists", Catalog.FurnitureItem("nope") == null && Catalog.Upgrade(Catalog.UpTable) != null && Catalog.Upgrade(Catalog.UpTable).Hidden, "");

            BuildArea a = BuildArea.StandPatio;
            Check("Patio: id stand_patio, 0.5 m cells, whole cells, a safety limit, three kinds",
                a.Id == "stand_patio" && Near(a.Cell, 0.5, 1e-9) && Near(a.Width / a.Cell, Math.Round(a.Width / a.Cell), 1e-9) && Near(a.Depth / a.Cell, Math.Round(a.Depth / a.Cell), 1e-9) && a.SeatCap == Balance.Build.StandSeatCap && a.Kinds.Length == 3 && BuildArea.ById("stand_patio") == a, "");

            // the patio against the scene: line, standing spot, boards, bin, second fridge, sidewalk
            bool clear = a.Z0 + a.Depth < Balance.Layout.QueueZ - 0.5 && a.Z0 + a.Depth < Balance.Layout.StandSpotZ - 0.5 && a.Z0 + a.Depth < Balance.Layout.SidewalkZ0
                && a.X0 >= BinX + BinRadius && a.X0 > -2.9;
            for (int i = 0; i < 8; i++) if (Layout.QueueSpot(i).X >= a.X0 - 0.5 && Layout.QueueSpot(i).Z < a.Z0 + a.Depth + 0.5) clear = false;
            Check("Patio stays clear of the line, standing spot, boards, bin, second fridge and sidewalk", clear, "z1=" + F(a.Z0 + a.Depth) + " x0=" + F(a.X0));
            Check("Patio holds the original table and the old second table", a.Contains(4.0, 1.5, 6.0, 2.5) && a.Contains(4.0, -0.8, 6.0, 0.2), "");
        }

        // ------------------------------------------------------------------ default layout

        private static void CheckBuildDefaultLayout()
        {
            Simulation sim = Simulation.NewGame(8100);
            PlacedItem o = sim.State.Furniture.Original;
            Check("New game: one classic table, flagged original, at table 1, nothing paid", sim.Furniture.Count == 1 && o != null && o.Id == "table_classic" && Near(o.X, 5.0, 1e-9) && Near(o.Z, 2.0, 1e-9) && o.Rot == 0 && Near(o.Paid, 0, 1e-9), "");
            Check("New game: the same 2 seats as before, left and right of table 1", sim.Seats.Count == 2 && Near(sim.Seats[0].X, 4.15, 1e-9) && Near(sim.Seats[0].Z, 2.0, 1e-9) && Near(sim.Seats[1].X, 5.85, 1e-9) && Near(sim.Seats[1].Z, 2.0, 1e-9), "");
            Check("New game: both seats belong to one group; HasSecondTable is false", sim.SeatGroup(0) == sim.SeatGroup(1) && sim.SeatGroup(0) == o.Uid && !sim.HasSecondTable && !sim.Owns(Catalog.UpTable), "");
            Check("Seats face the middle of their table", Near(sim.SeatFacing(0).X, 1, 1e-9) && Near(sim.SeatFacing(1).X, -1, 1e-9), "");

            Simulation two = Simulation.NewGame(8101);
            two.State.Wallet.Cash = 1000;
            bool bought = two.BuyUpgrade(Catalog.UpTable);
            Check("Old Extra table upgrade (id extra_table): a second classic table where table 2 stood, 4 seats as before",
                bought && two.Seats.Count == 4 && Near(two.Seats[2].X, 4.15, 1e-9) && Near(two.Seats[2].Z, -0.3, 1e-9) && Near(two.Seats[3].X, 5.85, 1e-9) && two.HasSecondTable && two.Owns(Catalog.UpTable) && Near(two.Cash, 850, 1e-9), two.Seats.Count.ToString());
            Check("...the two tables are two groups: seats 0-1 and 2-3", two.SeatGroup(0) == two.SeatGroup(1) && two.SeatGroup(2) == two.SeatGroup(3) && two.SeatGroup(0) != two.SeatGroup(2), "");
            Check("Cannot buy the Extra table twice", two.BuyBlockReason(Catalog.UpTable) != null && !two.BuyUpgrade(Catalog.UpTable), "");
        }

        // ------------------------------------------------------------------ a new game plays exactly as before

        // served and cash at the end of days 1-3 of the game before the Shop existed (recorded from the 2.6 code)
        private static readonly uint[] OldSeeds = { 7, 42, 20261208 };
        private static readonly int[][] OldServed = { new[] { 16, 7, 8 }, new[] { 23, 2, 6 }, new[] { 15, 8, 0 } };
        private static readonly double[][] OldCash = { new[] { 183.0, 216.0, 244.0 }, new[] { 222.0, 219.0, 245.0 }, new[] { 189.0, 227.0, 224.0 } };
        private static readonly int[][] OldServedTable = { new[] { 15, 8, 4 }, new[] { 23, 2, 6 }, new[] { 16, 7, 0 } };
        private static readonly double[][] OldCashTable = { new[] { 4807.0, 4833.0, 4839.0 }, new[] { 4836.0, 4831.0, 4852.0 }, new[] { 4792.0, 4821.0, 4818.0 } };

        private static void CheckBuildUnchangedGame()
        {
            for (int scenario = 0; scenario < 2; scenario++)
            {
                bool same = true;
                string detail = "";
                for (int si = 0; si < OldSeeds.Length; si++)
                {
                    Simulation s = Simulation.NewGame(OldSeeds[si]);
                    if (scenario == 1) { s.State.Wallet.Cash = 5000; s.BuyUpgrade(Catalog.UpTable); s.BuyUpgrade(Catalog.UpSign); }
                    for (int d = 0; d < 3; d++)
                    {
                        int t = 0;
                        while (s.Phase == DayPhase.Open && t < 200000)
                        {
                            if (s.PendingMoment != null) s.ChooseMoment(0);
                            s.Tick(0.1);
                            t++;
                        }
                        int served = scenario == 0 ? OldServed[si][d] : OldServedTable[si][d];
                        double cash = scenario == 0 ? OldCash[si][d] : OldCashTable[si][d];
                        if (s.LastReport.Served != served || !Near(s.Cash, cash, 1e-6)) { same = false; detail += OldSeeds[si] + "/d" + (d + 1) + ":" + s.LastReport.Served + "/" + F(s.Cash) + " "; }
                        if (d < 2) s.StartNextDay();
                    }
                }
                Check(scenario == 0 ? "Default layout plays exactly as before: same served and cash over 3 days on 3 seeds" : "With the old Extra table bought, 3 days on 3 seeds also play exactly as before", same, detail);
            }

            // guest taste and the patio use their own dice: the main random number does not move
            Simulation a = Simulation.NewGame(8110), b = Simulation.NewGame(8110);
            uint before = a.State.Rng.State;
            for (int i = 1; i <= 50; i++) a.RollTaste(i);
            Check("Rolling guest tastes does not touch the main Rng", a.State.Rng.State == before && a.State.Rng.State == b.State.Rng.State, "");
        }

        // ------------------------------------------------------------------ place

        private static void CheckBuildPlace()
        {
            Simulation sim = BSim(8120);
            double c0 = sim.Cash;
            int bench = sim.Place("bench", 7.75, 2.25, 0);
            PlacedItem b = sim.State.Furniture.ByUid(bench);
            Check("Place a bench: pays $90, 4 seats, placed after the table", bench > 0 && b != null && Near(c0 - sim.Cash, 90, 1e-9) && sim.Seats.Count == 4 && sim.Furniture[1].Uid == bench && Near(b.Paid, 90, 1e-9) && !b.Original, F(c0 - sim.Cash));
            Check("...the bench's seats are one group, 2 seats; HasSecondTable and extra_table owned", sim.SeatGroup(2) == bench && sim.SeatGroup(3) == bench && sim.HasSecondTable && sim.Owns(Catalog.UpTable), "");
            Check("...Ledger counts it as equipment", Near(sim.State.Ledger.Equipment, 90, 1e-9), "");

            // snapping: a wanted middle snaps to the grid
            Simulation sn = BSim(8121);
            int plant = sn.Place("plant_pot", 8.1, 0.9, 0);
            PlacedItem p = sn.State.Furniture.ByUid(plant);
            double cx = (p.X - 0.25 - BuildArea.StandPatio.X0) / 0.5, cz = (p.Z - 0.25 - BuildArea.StandPatio.Z0) / 0.5;
            Check("Placing snaps to the 0.5 m grid", Near(cx, Math.Round(cx), 1e-9) && Near(cz, Math.Round(cz), 1e-9), F(p.X) + "," + F(p.Z));

            // refusals, each with its reason
            Simulation r = BSim(8122);
            Check("Refused: unknown item", r.PlaceBlockReason("sofa", 8, 0, 0) == "Unknown item." && r.Place("sofa", 8, 0, 0) == 0, "");
            Check("Refused: outside the patio", r.PlaceBlockReason("plant_pot", 2.0, 0, 0) == "That is outside the patio." && r.PlaceBlockReason("plant_pot", 8.9, 5.0, 0) == "That is outside the patio.", "");
            Check("Refused: on top of the table", r.PlaceBlockReason("plant_pot", 5.0, 2.0, 0) == "Something is already there." && r.Place("plant_pot", 5.0, 2.0, 0) == 0, "");
            Check("Nothing is bought when refused", Near(r.Cash, 5000, 1e-9) && r.Furniture.Count == 1, "");
            Simulation poor = BSim(8123, 100);
            Check("Refused: not enough cash", poor.PlaceBlockReason("table_bistro", 8, 0, 0) == "Not enough cash." && poor.Place("table_bistro", 8, 0, 0) == 0 && Near(poor.Cash, 100, 1e-9), poor.PlaceBlockReason("table_bistro", 8, 0, 0));
            Check("A free spot with no cash says so (the red reason the build hold shows)", poor.PlaceBlockReason("street_lamp", 8.0, 0.0, 0) == "Not enough cash." && poor.Place("street_lamp", 8.0, 0.0, 0) == 0, poor.PlaceBlockReason("street_lamp", 8.0, 0.0, 0));
            Simulation neg = BSim(8124, -5);
            Check("Refused: cash below $0", neg.PlaceBlockReason("plant_pot", 8, 0, 0) != null && neg.PlaceBlockReason("plant_pot", 8, 0, 0).Contains("below $0"), "");
            Simulation night = BSim(8125);
            RunDay(night, null);
            Check("Refused: only during the day", night.Phase == DayPhase.Midnight && night.PlaceBlockReason("plant_pot", 8, 0, 0) == "You can only buy during the day.", "");

            // no fixed cap at the stand: space decides. 12 seats fit on the patio (3 picnic tables + the starting table = 14)
            Simulation twelve = BSim(8126);
            int p1 = twelve.Place("table_picnic", 4.5, -1.5, 0), p2 = twelve.Place("table_picnic", 6.5, -1.5, 0), p3 = twelve.Place("table_picnic", 4.5, 0.5, 0);
            Check("12 seats can be placed on the patio when they fit (no cap of 8)", p1 > 0 && p2 > 0 && p3 > 0 && twelve.Seats.Count == 14, twelve.Seats.Count.ToString());
            Check("...decor still fits next to them and the seat count stays", twelve.Place("plant_pot", 8.0, -1.5, 0) > 0 && twelve.Seats.Count == 14, "");

            // the safety limit (Balance.Build.StandSeatCap): benches can reach it, and the next bench is refused with a reason
            Simulation cap = BSim(8128, 50000);
            int limit = Balance.Build.StandSeatCap;
            for (int zi = 0; zi < 10 && cap.Seats.Count < limit; zi++)
                for (int xi = 0; xi < 3 && cap.Seats.Count < limit; xi++) cap.Place("bench", 4.25 + 1.5 * xi, -2.25 + 0.5 * zi, 0);
            string reason = null;
            for (int zi = 9; zi >= 0 && reason == null; zi--)
                for (int xi = 0; xi < 3 && reason == null; xi++)
                {
                    string rr = cap.PlaceBlockReason("bench", 4.25 + 1.5 * xi, -2.25 + 0.5 * zi, 0);
                    if (rr != null && rr.Contains("at most")) reason = rr;
                }
            Check("Safety limit: seats stop at Balance.Build.StandSeatCap and the next bench is refused with a reason", limit >= 16 && cap.Seats.Count == limit && reason != null && reason.Contains(limit.ToString()) && cap.SeatCap == limit && BuildArea.StandPatio.SeatCap == limit, cap.Seats.Count + " " + reason);
            Check("Decor does not use seats: a plant still fits at the limit", cap.Place("plant_pot", 8.75, 2.25, 0) > 0 && cap.Seats.Count == limit, "");
            RunDay(cap, null);
            Check("A day with a full patio of seats runs without trouble", cap.LastReport != null, "");

            // edges: touching is fine, one cell over is not
            Simulation ed = BSim(8127);
            BuildArea a = BuildArea.StandPatio;
            Check("Overlap: items may touch (a plant right next to the table), not overlap",
                ed.Place("plant_pot", 6.25, 2.25, 0) > 0 && ed.PlaceBlockReason("plant_pot", 5.75, 2.25, 0) == "Something is already there.", "");
            Check("Area edge: the last cell in the corner is fine, one cell past it is outside",
                ed.PlaceBlockReason("plant_pot", a.X0 + a.Width - 0.25, a.Z0 + 0.25, 0) == null && ed.PlaceBlockReason("plant_pot", a.X0 + a.Width + 0.25, a.Z0 + 0.25, 0) == "That is outside the patio.", "");
            Check("A turned item uses the turned footprint (a flat bench turned would stick out the bottom edge)",
                ed.PlaceBlockReason("bench", 8.25, 2.25, 0) == null && ed.PlaceBlockReason("bench", 8.25, 2.25, 1) == "That is outside the patio.", ed.PlaceBlockReason("bench", 8.25, 2.25, 1));
        }

        // ------------------------------------------------------------------ move, turn, recolour, sell

        private static void CheckBuildMoveTurnRecolourSell()
        {
            Simulation sim = BSim(8130);
            int bench = sim.Place("bench", 7.75, 2.25, 0);
            double c = sim.Cash;
            string why = sim.MoveBlockReason(bench, 7.75, -0.9);
            bool moved = sim.Move(bench, 7.75, -0.9);
            PlacedItem b = sim.State.Furniture.ByUid(bench);
            Check("Move is free and snaps", why == null && moved && Near(sim.Cash, c, 1e-9) && Near(b.Z, -0.75, 1e-9) && sim.Seats[2].Z < 0, F(b.Z));
            Check("Refused move: onto the table", sim.MoveBlockReason(bench, 5.0, 2.0) == "Something is already there." && !sim.Move(bench, 5.0, 2.0) && Near(b.Z, -0.75, 1e-9), "");
            Check("Refused move: outside the patio", sim.MoveBlockReason(bench, 0, 0) == "That is outside the patio.", "");

            // turn: 90 degrees, footprint swaps, seats turn with it
            Vec2 s0 = sim.Seats[2], s1 = sim.Seats[3];
            bool turned = sim.Turn(bench);
            Check("Turn: a quarter turn, free, the footprint swaps and the seats line up along z", turned && b.Rot == 1 && Near(sim.Cash, c, 1e-9) && Near(sim.Seats[2].X, sim.Seats[3].X, 1e-9) && Math.Abs(sim.Seats[2].Z - sim.Seats[3].Z) > 0.5 && (s0.X != sim.Seats[2].X || s0.Z != sim.Seats[2].Z), b.Rot.ToString());
            sim.Turn(bench); sim.Turn(bench); sim.Turn(bench);
            Check("Four turns are a full circle", b.Rot == 0, "");
            // no room to turn: a bench at the bottom edge cannot stand up there
            Simulation tight = BSim(8131);
            int tb = tight.Place("bench", 7.75, 2.25, 0);
            Check("Refused turn: no room (against the patio edge)", tight.TurnBlockReason(tb) == "No room to turn it here." && !tight.Turn(tb) && tight.State.Furniture.ByUid(tb).Rot == 0, tight.TurnBlockReason(tb));

            // recolour
            double c1 = sim.Cash;
            Check("Recolour costs $10", sim.RecolourBlockReason(bench, 1) == null && sim.Recolour(bench, 1) && Near(c1 - sim.Cash, 10, 1e-9) && b.Color == 1, F(c1 - sim.Cash));
            Check("Refused recolour: same colour, no such colour, one-colour item",
                sim.RecolourBlockReason(bench, 1) != null && sim.RecolourBlockReason(bench, 7) == "No such colour." && sim.RecolourBlockReason(bench, -1) != null, "");
            int lamp = sim.Place("street_lamp", 8.75, -2.25, 0);
            Check("...street lamp has one colour only", sim.RecolourBlockReason(lamp, 1) == "This item only comes in one colour.", "");
            Simulation poor = BSim(8132, 95);
            int pb = poor.Place("bench", 7.75, 2.25, 0);
            Check("Refused recolour: not enough cash", pb > 0 && poor.RecolourBlockReason(pb, 1) == "Not enough cash." && !poor.Recolour(pb, 1), "");

            // sell: 50% of what was paid, recolours not refunded
            double c2 = sim.Cash;
            double price = sim.SellPrice(bench);
            Check("Sell price is 50% of the $90 paid (the $10 recolour is not refunded)", Near(price, 45, 1e-9), F(price));
            bool sold = sim.Sell(bench);
            Check("Sell gives it back: +$45, the bench and its seats are gone", sold && Near(sim.Cash - c2, 45, 1e-9) && sim.State.Furniture.ByUid(bench) == null && sim.Seats.Count == 2 && !sim.HasSecondTable && !sim.Owns(Catalog.UpTable), F(sim.Cash - c2));
            Check("Refused: moving, turning or selling something that is gone", sim.MoveBlockReason(bench, 6, 0) != null && sim.TurnBlockReason(bench) != null && sim.SellBlockReason(bench) != null && !sim.Sell(bench), "");
            Simulation t = BSim(8133);
            double t0 = t.Cash;
            int cl = t.Place("table_classic", 8.0, -1.5, 0);
            t.Sell(cl);
            Check("Selling a $150 table gives $75 back", Near(t0 - t.Cash, 75, 1e-9), F(t0 - t.Cash));
        }

        // ------------------------------------------------------------------ guests and messes

        private static void CheckBuildGuestsBlock()
        {
            Simulation sim = BSim(8140);
            int bench = sim.Place("bench", 7.75, 2.25, 0);
            Guest g = SeatedGuest(sim, 2);   // a guest on the bench
            Check("Sitting guest blocks move, turn and sell of their bench", sim.MoveBlockReason(bench, 7.75, -0.9) == "Someone is sitting there." && sim.TurnBlockReason(bench) == "Someone is sitting there." && sim.SellBlockReason(bench) == "Someone is sitting there." && !sim.Move(bench, 7.75, -0.9) && !sim.Sell(bench), sim.SellBlockReason(bench));
            Check("...but other items can still be changed", sim.MoveBlockReason(sim.State.Furniture.Original.Uid, 5.0, 2.0) == null, "");
            sim.FreeSeat(2); sim.GuestList.Remove(g); g.SeatIndex = -1;
            Check("Once the guest has left, the bench can be moved", sim.MoveBlockReason(bench, 7.75, -0.9) == null, "");

            sim.State.Clean.MessSeats.Add(3);
            Check("A mess on the bench blocks move, turn and sell: wipe the table first", sim.MoveBlockReason(bench, 7.75, -0.9) == "Wipe the table first." && sim.TurnBlockReason(bench) == "Wipe the table first." && sim.SellBlockReason(bench) == "Wipe the table first.", sim.SellBlockReason(bench));
            sim.State.Clean.MessSeats.Clear();

            // messes follow their table when others are placed or sold, guests keep their seat
            Simulation f = BSim(8141);
            int bn = f.Place("bench", 7.75, 2.25, 0);                 // seats 2, 3
            f.State.Clean.MessSeats.Add(2);                            // a mess on the bench
            int orig = f.State.Furniture.Original.Uid;
            Check("A mess on the bench does not stop the original table from being sold (only its own seats count)", f.SellBlockReason(orig) == null, f.SellBlockReason(orig));
            f.Sell(orig);
            Check("Selling an earlier table: the bench's seats move up to 0 and 1, the mess goes with the bench", f.Seats.Count == 2 && f.SeatGroup(0) == bn && f.SeatMessy(0) && f.MessCount == 1, f.SeatGroup(0).ToString());
            f.State.Clean.MessSeats.Clear();
            int tb = f.Place("table_bistro", 5.0, 0.0, 0);              // list: bench, bistro; the bistro's seats are 2 and 3
            Guest on = SeatedGuest(f, 3);
            bool soldBench = f.Sell(bn);                                // the bench is empty: it goes, the bistro's seats move up
            Check("A guest keeps their seat when an earlier item is sold (remapped to seat 1 of the bistro table, not lost)", soldBench && on.SeatIndex == 1 && f.IsSeatTaken(1) && !f.IsSeatTaken(0) && f.SeatGroup(1) == tb, on.SeatIndex.ToString());
            Check("...and the guest's table cannot be sold while they sit there", f.SellBlockReason(tb) == "Someone is sitting there." && f.State.Furniture.ByUid(tb) != null, "");

            // table-mates come from the same table or bench, not "seat / 2"
            Simulation m = BSim(8142);
            int pic = m.Place("table_picnic", 8.0, -1.5, 0);          // seats 2-5
            Guest a = SeatedGuest(m, 3), b = SeatedGuest(m, 5), other = SeatedGuest(m, 0);
            Check("Table-mates: two guests at the picnic table are mates, a guest at another table is not",
                m.TableMate(a) == b && m.TableMate(b) == a && m.TableMate(other) == null, "");
            Guest c2 = SeatedGuest(m, 1);
            Check("...the other seat of the original table is a mate of seat 0", m.TableMate(other) == c2 && m.TableMate(c2) == other, "");

            // the Shop stops the clock
            Simulation w = BSim(8143);
            double min = w.Clock.Minute;
            w.EnterShop();
            w.Advance(5.0);
            Check("The game is paused while the Shop is open", w.InShop && Near(w.Clock.Minute, min, 1e-9), "");
            w.ExitShop();
            w.Advance(1.0);
            Check("...and runs again when it is left", !w.InShop && w.Clock.Minute > min, "");
        }

        // ------------------------------------------------------------------ undo / redo

        private static void CheckBuildUndoRedo()
        {
            Simulation sim = BSim(8150);
            sim.EnterShop();
            Check("Nothing to undo or redo at first", sim.UndoBlockReason() == "Nothing to undo." && sim.RedoBlockReason() == "Nothing to redo." && !sim.Undo() && !sim.Redo(), "");
            double c0 = sim.Cash;
            int uid = sim.Place("table_bistro", 8.0, 0.0, 0);
            Check("Undo a purchase gives back exactly what it cost", sim.CanUndo && sim.Undo() && Near(sim.Cash, c0, 1e-9) && sim.State.Furniture.ByUid(uid) == null && sim.Seats.Count == 2 && Near(sim.State.Ledger.Equipment, 0, 1e-9), F(sim.Cash));
            Check("Redo buys it again at the same price, same number", sim.CanRedo && sim.Redo() && Near(c0 - sim.Cash, 180, 1e-9) && sim.State.Furniture.ByUid(uid) != null && sim.Seats.Count == 4, F(c0 - sim.Cash));
            Check("A new action clears redo", sim.Undo() && sim.CanRedo && sim.Place("plant_pot", 8.0, 0.0, 0) > 0 && !sim.CanRedo, "");
            sim.Undo();

            // move, turn, recolour round trips
            Simulation r = BSim(8151);
            r.EnterShop();
            int b = r.Place("bench", 7.75, 2.25, 0);
            PlacedItem p = r.State.Furniture.ByUid(b);
            double x = p.X, z = p.Z;
            r.Move(b, 7.75, -0.9);
            r.Turn(b);
            double afterRecolourCash = r.Cash;
            r.Recolour(b, 2);
            Check("Undo recolour gives the $10 back and the colour", r.Undo() && Near(r.Cash, afterRecolourCash, 1e-9) && p.Color == 0, F(r.Cash));
            Check("Undo turn and move put it back", r.Undo() && p.Rot == 0 && r.Undo() && Near(p.X, x, 1e-9) && Near(p.Z, z, 1e-9), "");
            Check("Redo move, turn and recolour in order", r.Redo() && Near(p.Z, -0.75, 1e-9) && r.Redo() && p.Rot == 1 && r.Redo() && p.Color == 2 && Near(r.Cash, afterRecolourCash - 10, 1e-9), "");
            Check("Redo is empty at the end", !r.CanRedo && r.RedoBlockReason() != null, "");

            // sell undone: the item comes back in the same place of the list, the refund is taken away
            Simulation s = BSim(8152);
            s.EnterShop();
            int t = s.Place("table_bistro", 8.0, 0.0, 0);
            int pot = s.Place("plant_pot", 5.0, -1.5, 0);
            int seatsBefore = s.Seats.Count;
            double cb = s.Cash;
            s.Sell(t);
            double refund = s.Cash - cb;
            Check("Sell: refund is 50%", Near(refund, 90, 1e-9) && s.Seats.Count == seatsBefore - 2, F(refund));
            Check("Undo a sell takes the refund away and puts the item back where it was in the order",
                s.Undo() && Near(s.Cash, cb, 1e-9) && s.Seats.Count == seatsBefore && s.Furniture[1].Uid == t && s.Furniture[2].Uid == pot && Near(s.State.Furniture.ByUid(t).Paid, 180, 1e-9), F(s.Cash));
            s.Redo();
            s.State.Wallet.Cash = 20;   // the refund was spent: undoing the sell is no longer possible
            Check("Undo of a sell is refused when the cash is no longer there", s.UndoBlockReason() == "Not enough cash." && !s.Undo() && s.State.Furniture.ByUid(t) == null, s.UndoBlockReason());
            Check("...and nothing changed", Near(s.Cash, 20, 1e-9) && s.CanUndo, "");

            // blocked by a guest
            Simulation g = BSim(8153);
            g.EnterShop();
            int bn = g.Place("bench", 7.75, 2.25, 0);
            SeatedGuest(g, 2);
            Check("Undo of a purchase is refused while someone sits on it", g.UndoBlockReason() == "Someone is sitting there." && !g.Undo() && g.State.Furniture.ByUid(bn) != null, g.UndoBlockReason());

            // leaving the Shop clears the history
            Simulation e = BSim(8154);
            e.EnterShop();
            e.Place("bench", 7.75, 2.25, 0);
            e.Undo();
            e.ExitShop();
            Check("Leaving the Shop clears undo and redo", !e.CanUndo && !e.CanRedo && !e.InShop, "");
            e.EnterShop();
            Check("...and a new visit starts empty", !e.CanUndo && !e.CanRedo, "");
            Simulation night = BSim(8155);
            RunDay(night, null);
            Check("The Shop cannot be opened at midnight or after game over", night.ShopBlockReason() != null && !night.EnterShop(), "");
        }

        // ------------------------------------------------------------------ seats follow the furniture

        private static void CheckBuildSeatsFollowFurniture()
        {
            Simulation sim = BSim(8160);
            int pic = sim.Place("table_picnic", 8.0, -1.5, 0);
            Check("A picnic table adds 4 seats, all in one group, facing the table", sim.Seats.Count == 6 && sim.SeatGroup(2) == pic && sim.SeatGroup(5) == pic && Near(sim.SeatFacing(2).X, 1, 1e-9) && Near(sim.SeatFacing(4).Z, 1, 1e-9), sim.Seats.Count.ToString());
            Vec2 sBefore = sim.Seats[2];
            sim.Turn(pic);
            Check("Turning a table turns its seats around its middle (a 4-seat table stays in place)", sim.Seats.Count == 6 && Near(Math.Abs(sim.Seats[2].X - 8.0) + Math.Abs(sim.Seats[2].Z + 1.5), 0.8, 1e-9) && (sBefore.X != sim.Seats[2].X || sBefore.Z != sim.Seats[2].Z), F(sim.Seats[2].X) + "," + F(sim.Seats[2].Z));
            Check("No seats at all is allowed (sell everything)", sim.Sell(pic) && sim.Sell(sim.State.Furniture.Original.Uid) && sim.Seats.Count == 0 && sim.PickFreeSeat() == -1, sim.Seats.Count.ToString());

            // guests really sit on the new seats: run a day with 8 seats and look at who sat where
            Simulation day = BSim(8161);
            day.Place("table_picnic", 8.0, -1.5, 0);
            day.Place("bench", 7.75, 2.25, 0);
            int maxSeat = -1;
            bool inRange = true;
            int guard = 0;
            while (day.Phase == DayPhase.Open && guard++ < 200000)
            {
                if (day.PendingMoment != null) day.ChooseMoment(0);
                day.Tick(0.1);
                for (int i = 0; i < day.GuestList.Count; i++)
                {
                    int si = day.GuestList[i].SeatIndex;
                    if (si >= 0) { maxSeat = Math.Max(maxSeat, si); if (si >= day.Seats.Count) inRange = false; }
                }
            }
            Check("A day with 8 seats runs, guests only sit on seats that exist", inRange && day.LastReport != null, "max seat " + maxSeat);
        }

        // ------------------------------------------------------------------ the original table and the regulars

        private static void CheckBuildOriginalTable()
        {
            Simulation sim = BSim(8170);
            Regular okafor = sim.State.Regulars.All.Find(r => r.Def.Id == "okafor");   // favourite seat 0
            Regular pip = sim.State.Regulars.All.Find(r => r.Def.Id == "pip");         // favourite seat 1
            Check("Favourite seats are the two seats of the original table", sim.FavouriteSeatIndex(0) == 0 && sim.FavouriteSeatIndex(1) == 1 && sim.FavSeatText(okafor.Def) == "Front table, left" && sim.FavSeatText(pip.Def) == "Front table, right", "");

            // a regular sits in their favourite seat
            Guest g = sim.Ai.Spawn(pip);
            g.Order = new Order { Dog = true };
            sim.Ai.AfterOrder(g);
            Check("A regular goes to their favourite seat of the original table (seat 1)", g.SeatIndex == 1 && g.OwnSeat && g.State == GuestState.ToSeat, g.SeatIndex.ToString());

            // other furniture earlier in the list does not matter: the original table is found by its flag, not its place in the list
            Simulation moved = BSim(8171);
            int tb = moved.Place("table_picnic", 8.0, -1.5, 0);
            int origUid = moved.State.Furniture.Original.Uid;
            moved.Move(origUid, 5.0, 0.0);
            Check("Moving the original table: its seats move with it and are still seats 0 and 1", moved.FavouriteSeatIndex(0) == 0 && moved.SeatGroup(0) == origUid && Near(moved.Seats[0].Z, 0.0, 1e-9) && moved.FavSeatText(okafor.Def) == "Front table, left", "");

            // sell the original table
            Simulation gone = BSim(8172);
            int bench = gone.Place("bench", 7.75, 2.25, 0);
            gone.Sell(gone.State.Furniture.Original.Uid);
            Check("Original table sold: no favourite seats, the text says Any seat", gone.State.Furniture.Original == null && gone.FavouriteSeatIndex(0) == -1 && gone.FavouriteSeatIndex(1) == -1 && gone.FavSeatText(okafor.Def) == "Any seat" && gone.FavSeatText(sim.State.Regulars.All.Find(r => r.Def.Id == "dev").Def) == "Takes it to go", "");
            Guest g2 = gone.Ai.Spawn(gone.State.Regulars.All.Find(r => r.Def.Id == "pip"));
            g2.Order = new Order { Dog = true };
            gone.Ai.AfterOrder(g2);
            Check("...and the regular still takes any free seat (the bench) or stands or goes", g2.SeatIndex >= 0 ? (gone.SeatGroup(g2.SeatIndex) == bench && !g2.OwnSeat) : (!g2.OwnSeat), g2.SeatIndex.ToString());

            // the favourite seat is taken: any other free seat
            Simulation taken = BSim(8173);
            SeatedGuest(taken, 1);
            Guest g3 = taken.Ai.Spawn(taken.State.Regulars.All.Find(r => r.Def.Id == "pip"));
            g3.Order = new Order { Dog = true };
            taken.Ai.AfterOrder(g3);
            Check("A taken favourite seat: they sit elsewhere (or not) but not in the taken seat", g3.SeatIndex != 1 && !g3.OwnSeat, g3.SeatIndex.ToString());

            // HasSecondTable / extra_table
            Simulation h = BSim(8174);
            h.State.Owned.Add(Catalog.UpSign); h.State.Owned.Add(Catalog.UpFryer); h.State.Owned.Add(Catalog.UpBurger); h.State.Owned.Add(Catalog.UpLemonade);
            h.CheckProgressNow();
            bool noYet = !h.State.Progress.Earned("spender");
            h.Place("bench", 7.75, 2.25, 0);
            h.CheckProgressNow();
            Check("HasSecondTable: two or more tables or benches; the 2nd one adds extra_table so 'Fully equipped' still works", noYet && h.HasSecondTable && h.Owns(Catalog.UpTable) && h.State.Progress.Earned("spender"), "");
            Simulation two = BSim(8175);
            two.Place("plant_pot", 8.0, 0.0, 0); two.Place("parasol", 8.0, -1.5, 0);
            Check("Decor does not make a second table", !two.HasSecondTable && !two.Owns(Catalog.UpTable), "");
            Simulation sold = BSim(8176);
            int bb = sold.Place("bench", 7.75, 2.25, 0);
            sold.Sell(bb);
            Check("Selling the second one: HasSecondTable and the owned id go away again", !sold.HasSecondTable && !sold.Owns(Catalog.UpTable), "");
        }

        // ------------------------------------------------------------------ regulars notice

        private static void CheckBuildRegularNotices()
        {
            Simulation sim = BSim(8180);
            int bench = sim.Place("bench", 7.75, 2.25, 0);
            RegularSeenSave seen = RegularRules.Snapshot(sim);
            Check("A regular who saw nothing change says nothing", RegularRules.NoticeChange(seen, RegularRules.Snapshot(sim), Cares.Chat) == null, "");
            int orig = sim.State.Furniture.Original.Uid;

            sim.Move(orig, 5.0, 0.0);
            string moved = RegularRules.NoticeChange(seen, RegularRules.Snapshot(sim), Cares.Chat);
            Check("Original table moved: \"They moved my table!\"", moved == "They moved my table!", moved);
            seen = RegularRules.Snapshot(sim);
            Check("...said once: the next visit has nothing new to say", RegularRules.NoticeChange(seen, RegularRules.Snapshot(sim), Cares.Chat) == null, "");

            sim.Turn(orig);
            Check("Original table turned counts as moved", RegularRules.NoticeChange(seen, RegularRules.Snapshot(sim), Cares.Chat) == "They moved my table!", "");
            seen = RegularRules.Snapshot(sim);

            sim.Recolour(orig, 2);
            string colour = RegularRules.NoticeChange(seen, RegularRules.Snapshot(sim), Cares.Chat);
            Check("Original table recoloured: \"New colour on my table. Nice.\"", colour == "New colour on my table. Nice.", colour);
            seen = RegularRules.Snapshot(sim);

            sim.Recolour(bench, 1);
            sim.Place("plant_pot", 8.0, 0.0, 0);
            Check("Changing other furniture is not noticed by the regulars", RegularRules.NoticeChange(seen, RegularRules.Snapshot(sim), Cares.Chat) == null, "");

            sim.Sell(orig);
            string gone = RegularRules.NoticeChange(seen, RegularRules.Snapshot(sim), Cares.Chat);
            Check("Original table sold: \"Where did my table go?\"", gone == "Where did my table go?", gone);
            seen = RegularRules.Snapshot(sim);
            Check("...said once", RegularRules.NoticeChange(seen, RegularRules.Snapshot(sim), Cares.Chat) == null, "");

            // an old "seen" (saved before 3.1) means "as it always was": no comment on a default table
            Simulation fresh = BSim(8181);
            RegularSeenSave oldSeen = RegularRules.Snapshot(fresh);
            oldSeen.OrigGone = false; oldSeen.OrigX = Balance.Build.OriginalX; oldSeen.OrigZ = Balance.Build.OriginalZ; oldSeen.OrigRot = 0; oldSeen.OrigColor = 0;
            Check("A regular from an old save does not comment on the untouched table", RegularRules.NoticeChange(oldSeen, RegularRules.Snapshot(fresh), Cares.Chat) == null, "");
        }

        // ------------------------------------------------------------------ taste

        private static void CheckBuildTaste()
        {
            Simulation a = BSim(8190), b = BSim(8190), c = BSim(8191);
            bool same = true, seen3 = true;
            HashSet<string> kinds = new HashSet<string>();
            for (int i = 1; i <= 90; i++)
            {
                string t = a.RollTaste(i);
                kinds.Add(t);
                if (t != b.RollTaste(i)) same = false;
                if (t != "modern" && t != "rustic" && t != "cute") seen3 = false;
            }
            Check("Taste is one of modern / rustic / cute and is the same for the same seed and guest number", same && seen3, "");
            Check("...all three tastes turn up among 90 guests", kinds.Count == 3, kinds.Count.ToString());
            int different = 0;
            for (int i = 1; i <= 60; i++) if (a.RollTaste(i) != c.RollTaste(i)) different++;
            Check("...another seed gives other tastes", different > 10, different.ToString());
            Guest g = a.Ai.Spawn();
            Check("Every guest has a taste from spawning (shown on the guest card)", g.Taste == a.RollTaste(g.Id), g.Taste);
            uint rng = a.State.Rng.State;
            for (int i = 0; i < 100; i++) a.RollTaste(i);
            Check("Rolling tastes never moves the main Rng", a.State.Rng.State == rng, "");
        }

        // ------------------------------------------------------------------ cozy

        private static double RateWithQuality(Simulation sim, string taste)
        {
            Guest g = sim.Ai.Spawn();
            g.Taste = taste;
            g.Order = new Order { Dog = true };
            g.Waited = Balance.Rating.SecondsPerStarLost + 0.5;                       // -1 star
            g.Quality = Balance.Rating.QualityBaseline + 0.2 / Balance.Rating.QualityWeight;   // +0.2: raw 4.2 plus luck
            g.FoodPaid = 1; g.FoodFair = 1;
            sim.Ai.Rate(g);
            return g.RatingGiven;
        }

        private static void CheckBuildCozy()
        {
            Simulation none = BSim(8200);
            Check("No decor: cozy 0, no rating bonus, linger x1", Near(none.CozyPoints, 0, 1e-9) && Near(none.CozyRatingFor("cute"), 0, 1e-9) && Near(none.LingerMultiplier, 1.0, 1e-12) && none.CozyText().StartsWith("Cozy 0"), none.CozyText());

            Simulation sim = BSim(8201);
            sim.Place("plant_pot", 8.0, 0.0, 0);        // cute 1
            sim.Place("planter_box", 8.0, -1.0, 0);     // rustic 1
            sim.Place("big_planter", 8.0, -2.0, 0);     // rustic 2
            sim.Place("parasol", 4.5, -2.0, 0);         // modern 2
            Check("Cozy points are the sum of the items", Near(sim.CozyPoints, 6.0, 1e-9), F(sim.CozyPoints));
            Check("Rating bonus = 0.04 per point: 6 points is +0.24", Near(sim.CozyRatingPlain, 0.24, 1e-9), F(sim.CozyRatingPlain));
            Check("Matching taste counts x1.5: rustic guest 3x1.5 + 3 = 7.5 points = +0.30", Near(sim.CozyRatingFor("rustic"), 0.30, 1e-9), F(sim.CozyRatingFor("rustic")));
            Check("...cute guest 1.5 + 5 = 6.5 points = +0.26, modern guest 3 + 4 = 7 points = +0.28", Near(sim.CozyRatingFor("cute"), 0.26, 1e-9) && Near(sim.CozyRatingFor("modern"), 0.28, 1e-9), F(sim.CozyRatingFor("cute")));
            Check("Linger multiplier: 6 points is x1.06 and the text says so", Near(sim.LingerMultiplier, 1.06, 1e-9) && sim.CozyText() == "Cozy 6 (up to +0.24 rating, +6% lingering)", sim.CozyText());

            // caps: rating at +0.4, linger at x1.10
            Simulation big = BSim(8202, 100000);
            big.Place("street_lamp", 8.0, 0.0, 0); big.Place("street_lamp", 8.5, 0.0, 0); big.Place("parasol", 8.0, -1.5, 0); big.Place("parasol", 4.5, -2.0, 0);
            big.Place("string_lights", 4.5, -0.5, 0); big.Place("big_planter", 6.5, -2.0, 0); big.Place("big_planter", 6.5, -0.5, 0);
            Check("Cozy 14: rating bonus capped at +0.4 (also with taste), linger capped at x1.10",
                Near(big.CozyPoints, 14.0, 1e-9) && Near(big.CozyRatingPlain, 0.4, 1e-9) && Near(big.CozyRatingFor("modern"), 0.4, 1e-9) && Near(big.LingerMultiplier, 1.10, 1e-9) && big.CozyText().Contains("+10% lingering"), big.CozyText());
            Check("Decor beyond the cap adds nothing", Near(big.CozyRatingPlain, 0.4, 1e-9), "");

            // the bonus really reaches the guest's stars (raw 4.2 rounds to 4; with +0.4 it rounds to 5)
            Simulation s1 = BSim(8203), s2 = BSim(8203);
            s2.State.Furniture.Items.Add(new PlacedItem { Uid = 50, Id = "big_planter", X = 8.0, Z = -2.0, Paid = 45 });
            s2.State.Furniture.Items.Add(new PlacedItem { Uid = 51, Id = "street_lamp", X = 8.75, Z = 0.25, Paid = 120 });
            s2.State.Furniture.Items.Add(new PlacedItem { Uid = 52, Id = "parasol", X = 7.5, Z = 0.0, Paid = 80 });
            s2.State.Furniture.Items.Add(new PlacedItem { Uid = 53, Id = "string_lights", X = 6.5, Z = -2.0, Paid = 60 });
            s2.State.Furniture.Items.Add(new PlacedItem { Uid = 54, Id = "parasol", X = 4.5, Z = -2.0, Paid = 80 });
            double stars1 = RateWithQuality(s1, "cute"), stars2 = RateWithQuality(s2, "cute");
            Check("The cozy bonus adds to every guest's rating (a 4.2 becomes a 5)", Near(stars2 - stars1, 1.0, 1e-9) || stars2 > stars1, F(stars1) + " vs " + F(stars2));

            // the linger chance: find a draw between 25% and 27.5%, then only a cozy patio gets the guest to stay
            uint pick = 0;
            for (uint s = 1; s < 5000; s++) { double r = new Rng(s).NextDouble(); if (r > 0.255 && r < 0.27) { pick = s; break; } }
            Simulation plain = BSim(8204), cosy = BSim(8204);
            plain.Clock.Minute = 13 * 60; cosy.Clock.Minute = 13 * 60;
            cosy.State.Furniture.Items.Add(new PlacedItem { Uid = 50, Id = "parasol", X = 8.0, Z = -2.0, Paid = 80 });
            cosy.State.Furniture.Items.Add(new PlacedItem { Uid = 51, Id = "street_lamp", X = 8.75, Z = 0.25, Paid = 120 });
            cosy.State.Furniture.Items.Add(new PlacedItem { Uid = 52, Id = "big_planter", X = 7.5, Z = 0.0, Paid = 45 });
            cosy.State.Furniture.Items.Add(new PlacedItem { Uid = 53, Id = "string_lights", X = 6.5, Z = -2.0, Paid = 60 });
            cosy.State.Furniture.Items.Add(new PlacedItem { Uid = 54, Id = "parasol", X = 4.5, Z = -2.0, Paid = 80 });
            Guest gp = SeatedGuest(plain, 0), gc = SeatedGuest(cosy, 0);
            plain.State.Rng.State = pick; cosy.State.Rng.State = pick;   // the next draw is the one found above
            bool stayPlain = plain.TryLinger(gp, 3), stayCosy = cosy.TryLinger(gc, 3);
            Check("A cozy patio makes the guest linger where a plain one does not (x1.10 on the chance)", pick != 0 && !stayPlain && stayCosy, "pick " + pick + " " + stayPlain + "/" + stayCosy);

            // the day report
            Simulation day = BSim(8205);
            day.Place("plant_pot", 8.0, 0.0, 0); day.Place("parasol", 8.0, -1.5, 0);
            RunDay(day, null);
            Check("Day report: a Cozy line for the patio when there is decor", day.LastReport.PatioLine == "Cozy 3 (up to +0.12 rating, +3% lingering)" && Near(day.LastReport.PatioCozy, 3.0, 1e-9), day.LastReport.PatioLine);
            Check("...the end-of-day screen shows that same sentence (review 3.1: it was never drawn)", day.LastReport.PatioLine == day.CozyText() && day.LastReport.PatioLine.Length > 0, day.LastReport.PatioLine);
            Simulation dayNone = BSim(8206);
            RunDay(dayNone, null);
            Check("...and no extra line without decor", dayNone.LastReport.PatioLine == "", dayNone.LastReport.PatioLine);
        }

        // ------------------------------------------------------------------ save

        private static void CheckBuildSaves()
        {
            Func<string> fixedTime = delegate { return "2026-12-08T10:00:00Z"; };
            Simulation sim = BSim(8210);
            RunDay(sim, null);
            sim.State.Wallet.Cash = 5000;
            sim.StartNextDay();
            sim.Place("bench", 7.75, 2.25, 0);
            int pic = sim.Place("table_picnic", 8.0, -1.5, 0);
            sim.Recolour(pic, 2);
            sim.Turn(pic);
            sim.Place("plant_pot", 5.0, 0.0, 0);
            sim.Sell(sim.Furniture[1].Uid);
            RunDay(sim, null);
            sim.StartNextDay();
            MemorySaveStore mem = new MemorySaveStore();
            SaveService svc = new SaveService(mem, fixedTime);
            svc.Save("slot1", sim);
            string json1 = mem.Read("slot1");
            Simulation loaded = svc.Load("slot1");
            SaveService svc2 = new SaveService(new MemorySaveStore(), fixedTime);
            svc2.Save("slot1", loaded);
            string json2 = ((MemorySaveStore)GetStore(svc2)).Read("slot1");
            Check("Furniture save: save -> load -> save gives identical JSON, with a furniture block", json1 == json2 && json1.Contains("\"furniture\"") && json1.Contains("\"nextUid\""), "");
            bool same = loaded.Furniture.Count == sim.Furniture.Count && loaded.Seats.Count == sim.Seats.Count;
            for (int i = 0; same && i < sim.Furniture.Count; i++)
            {
                PlacedItem p = sim.Furniture[i], q = loaded.Furniture[i];
                same = p.Uid == q.Uid && p.Id == q.Id && Near(p.X, q.X, 1e-9) && Near(p.Z, q.Z, 1e-9) && p.Rot == q.Rot && p.Color == q.Color && Near(p.Paid, q.Paid, 1e-9) && p.Original == q.Original;
            }
            Check("Load keeps every item: place in the list, turn, colour, paid, the original flag, the seats", same && loaded.State.Furniture.NextUid == sim.State.Furniture.NextUid && loaded.HasSecondTable == sim.HasSecondTable, "");
            Check("...a new item after loading gets a fresh number", loaded.Place("plant_pot", 8.5, 0.0, 0) >= sim.State.Furniture.NextUid, "");

            // a brand new game also writes the block (so an old Extra table flag can never add a table twice)
            Simulation fresh = BSim(8211);
            SaveService svc3 = new SaveService(new MemorySaveStore(), fixedTime);
            svc3.Save("slot1", fresh);
            string j3 = ((MemorySaveStore)GetStore(svc3)).Read("slot1");
            Check("A new game writes the furniture block", j3.Contains("\"furniture\""), "");

            // old saves
            string old1 = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":5,\"cash\":80}}";
            Simulation o1 = Simulation.FromSave(svc.FromJson(old1).State);
            Check("Old save without a furniture block: the default layout, 2 seats, the original table", o1.Furniture.Count == 1 && o1.Seats.Count == 2 && o1.State.Furniture.Original != null && !o1.HasSecondTable, "");
            string old2 = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":5,\"cash\":80,\"owned\":[\"extra_table\",\"street_sign\"]}}";
            Simulation o2 = Simulation.FromSave(svc.FromJson(old2).State);
            Check("Old save that owns extra_table: a second classic table where table 2 was, 4 seats, still owned",
                o2.Furniture.Count == 2 && o2.Seats.Count == 4 && Near(o2.Seats[2].Z, -0.3, 1e-9) && o2.HasSecondTable && o2.Owns(Catalog.UpTable) && !o2.Furniture[1].Original, o2.Seats.Count.ToString());

            // silly values
            string silly = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":5,\"cash\":80,\"owned\":[\"extra_table\"],\"furniture\":{\"nextUid\":1,\"items\":["
                + "{\"uid\":1,\"id\":\"table_classic\",\"x\":5.0,\"z\":2.0,\"rot\":0,\"color\":0,\"paid\":0,\"original\":true},"
                + "{\"uid\":2,\"id\":\"sofa\",\"x\":8.0,\"z\":0.0,\"rot\":0,\"color\":0,\"paid\":50,\"original\":false},"        // unknown id
                + "{\"uid\":3,\"id\":\"bench\",\"x\":40.0,\"z\":0.0,\"rot\":0,\"color\":0,\"paid\":90,\"original\":false},"      // outside
                + "{\"uid\":4,\"id\":\"bench\",\"x\":5.0,\"z\":2.0,\"rot\":0,\"color\":0,\"paid\":90,\"original\":false},"       // overlaps the first
                + "{\"uid\":5,\"id\":\"bench\",\"x\":7.75,\"z\":-0.75,\"rot\":9,\"color\":9,\"paid\":-20,\"original\":false}]}}}"; // clamped
            Simulation sl = Simulation.FromSave(svc.FromJson(silly).State);
            PlacedItem last = sl.Furniture.Count > 0 ? sl.Furniture[sl.Furniture.Count - 1] : null;
            Check("Silly furniture: unknown id, outside and overlapping items dropped; turn and colour clamped; negative paid is 0",
                sl.Furniture.Count == 2 && sl.Furniture[0].Uid == 1 && last != null && last.Uid == 5 && last.Rot == 3 && last.Color == 2 && Near(last.Paid, 0, 1e-9), sl.Furniture.Count.ToString());
            Check("...a furniture block wins over the old extra_table flag (no second table is added, the flag follows the furniture)", sl.Seats.Count == 4 && sl.HasSecondTable && sl.Owns(Catalog.UpTable), "");

            string over = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"furniture\":{\"nextUid\":9,\"items\":["
                + "{\"uid\":1,\"id\":\"table_classic\",\"x\":5.0,\"z\":2.0,\"original\":true},"
                + "{\"uid\":2,\"id\":\"table_picnic\",\"x\":8.0,\"z\":-1.5},"
                + "{\"uid\":3,\"id\":\"bench\",\"x\":7.75,\"z\":2.25},"
                + "{\"uid\":4,\"id\":\"bench\",\"x\":5.0,\"z\":-1.0},"
                + "{\"uid\":3,\"id\":\"plant_pot\",\"x\":5.0,\"z\":0.0}]}}}";
            Simulation ov = Simulation.FromSave(svc.FromJson(over).State);
            Check("Silly furniture: 10 seats are fine (no cap of 8 any more), a repeated number gets a new one", ov.Seats.Count == 10 && ov.Furniture.Count == 5 && ov.Furniture[4].Uid >= 9, ov.Seats.Count + " seats, " + ov.Furniture.Count + " items");

            string empty = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":3,\"furniture\":{\"nextUid\":4,\"items\":[]}}}";
            Simulation em = Simulation.FromSave(svc.FromJson(empty).State);
            Check("An empty furniture block is allowed: no seats at all, no default table brought back", em.Furniture.Count == 0 && em.Seats.Count == 0 && em.State.Furniture.Original == null, "");
            Simulation emDay = Simulation.FromSave(svc.FromJson(empty).State);
            RunDay(emDay, null);
            Check("...and the day still runs (everyone stands or takes it to go)", emDay.LastReport != null, "");

            // hand-edited nulls and an infinite price do not crash the load or make money out of thin air (review 3.1)
            string nullItems = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":3,\"furniture\":{\"nextUid\":4,\"items\":null}}}";
            Simulation ni = Simulation.FromSave(svc.FromJson(nullItems).State);
            Check("Silly furniture: \"items\": null is an empty patio (no crash)", ni.Furniture.Count == 0 && ni.Seats.Count == 0, "");
            string nullEntry = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":3,\"furniture\":{\"nextUid\":3,\"items\":[null,"
                + "{\"uid\":2,\"id\":\"table_classic\",\"x\":5.0,\"z\":2.0,\"original\":true}]}}}";
            Simulation ne = Simulation.FromSave(svc.FromJson(nullEntry).State);
            Check("Silly furniture: a null entry is skipped, the rest loads", ne.Furniture.Count == 1 && ne.Furniture[0].Uid == 2 && ne.Seats.Count == 2, ne.Furniture.Count.ToString());
            string infPaid = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":3,\"cash\":100,\"furniture\":{\"nextUid\":3,\"items\":["
                + "{\"uid\":1,\"id\":\"table_classic\",\"x\":5.0,\"z\":2.0,\"original\":true},"
                + "{\"uid\":2,\"id\":\"bench\",\"x\":7.75,\"z\":-0.75,\"rot\":0,\"color\":0,\"paid\":1e999,\"original\":false}]}}}";
            Simulation ip = Simulation.FromSave(svc.FromJson(infPaid).State);
            Check("Silly furniture: an infinite paid is 0, so selling it refunds nothing extra", ip.Furniture.Count == 2 && Near(ip.Furniture[1].Paid, 0, 1e-9) && Near(ip.SellPrice(2), 0, 1e-9), ip.Furniture.Count.ToString());
        }
    }
}
