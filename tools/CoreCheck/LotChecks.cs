using System;
using System.Collections.Generic;
using System.Linq;
using Cafe.Core;
using Newtonsoft.Json.Linq;

namespace CoreCheck
{
    /// <summary>Checks for step 5.4a (your own building). See docs/specs/5.4-own-building.md, "Checks" and D1-D8.</summary>
    internal static partial class Program
    {
        private static void CheckLot54()
        {
            CheckLotSameRooms();
            CheckLotStarter();
            CheckLotBuyRented();
            CheckLotBuyRoads();
            CheckLotRefusals();
            CheckLotSell();
            CheckLotFloor();
            CheckLotFloorReach();
            CheckLotUndo();
            CheckLotWhen();
            CheckLotMoney();
            CheckLotSites();
            CheckLotSaves();
            CheckLotBigger();
            CheckLotReserve();
            CheckLotChapter();
            CheckLotOutline();
            CheckLotBusy();
            CheckLotSpeed();
            CheckLotBestDay();
        }

        // ------------------------------------------------------------------ D1: rented rooms are what they were

        private static ulong LoH = 14695981039346656037UL;
        private static void LoHash(string s)
        {
            unchecked { for (int i = 0; i < s.Length; i++) { LoH ^= s[i]; LoH *= 1099511628211UL; } }
        }

        private static string LoP(Vec2 v) { return v.X.ToString("0.000") + "," + v.Z.ToString("0.000") + ";"; }

        /// <summary>A rented room filled at random (machines, tables, benches, decor, the till, the walk-in), by the placing rules alone.</summary>
        private static FurnitureState LoRandomRoom(uint seed)
        {
            Rng rng = new Rng(seed);
            FurnitureState f = new FurnitureState { AreaId = Balance.City.AreaPrefix + "office" };
            BuildArea area = BuildArea.ById(f.AreaId);
            List<FurnitureDef> defs = new List<FurnitureDef>(Catalog.Furniture.Where(d => d.SoldAt(area.Venue)));
            List<FurnitureDef> machines = new List<FurnitureDef>(Catalog.Machines);
            machines.AddRange(Catalog.BigMachines.Where(m => m.Id != Catalog.FurnRotisserie));   // menu pack 8 came after the hash: the same rooms as before
            machines.Add(Catalog.Till2);
            machines.Add(Catalog.WalkIn);
            int tries = rng.Int(10, 160);
            for (int t = 0; t < tries; t++)
            {
                FurnitureDef d = rng.Chance(0.4) ? rng.Pick(machines) : rng.Pick(defs);
                int rot = d.Fixed ? 0 : rng.Int(0, 3);
                Vec2 c = d.Fixed ? FurnitureState.FixedSpot(d) : area.Snap(d, rot, rng.Range(area.X0, area.X0 + area.Width), rng.Range(area.Z0, area.Z0 + area.Depth));
                if (f.FitReason(area, d, rot, c.X, c.Z, -1) != null) continue;
                f.Items.Add(new PlacedItem { Uid = f.NextUid++, Id = d.Id, X = c.X, Z = c.Z, Rot = rot });
            }
            return f;
        }

        /// <summary>Everything the walk grids say about one room, in metres.</summary>
        private static void LoHashRoom(FurnitureState f, FloorPlan plan = null)
        {
            KitchenLayout k = KitchenMap.Compute(f.Items, plan);
            foreach (List<KitchenPath> list in new[] { k.Routes, k.Routes2 })
                foreach (KitchenPath r in list)
                {
                    LoHash(r.Role + " " + r.Uid + " " + r.Lane + " " + r.Tiles + ":");
                    foreach (Vec2 v in KitchenMap.Points(r)) LoHash(LoP(v));
                }
            LoHash("U " + k.Unreachable);
            DiningLayout d = DiningMap.Compute(f.Items, plan);
            for (double z = -5.75; z < 3.0; z += 0.5)
                for (double x = 3.75; x < 12.0; x += 0.5)
                {
                    KitchenCell c = DiningMap.CellAt(x, z);
                    LoHash(d.Blocked[c.X, c.Z] ? "#" : d.Dist[c.X, c.Z].ToString());
                }
            for (int i = 0; i < d.ApproachX.Length; i++)
            {
                LoHash(d.ApproachX[i] < 0 ? "-" : LoP(DiningMap.Middle(d.ApproachX[i], d.ApproachZ[i])));
                foreach (Vec2 v in DiningMap.Points(d.DoorToSeat(i))) LoHash(LoP(v));
            }
            LoHash("B " + d.Bad);
            // the first free spot the default machines take in this room
            FurnitureState bare = new FurnitureState { AreaId = f.AreaId, NextUid = f.NextUid };
            bare.Items.AddRange(f.Items.Where(p => !p.Def.IsMachine || p.Def.Fixed));
            bare.EnsureMachines(new HashSet<string> { Catalog.UpFryer });
            foreach (PlacedItem p in bare.Items.Where(p => p.Def.IsMachine)) LoHash(p.Id + LoP(new Vec2(p.X, p.Z)));
        }

        // worked out on the code as it was before step 5.4 (commit b8b27b1)
        private const ulong LoRoomsHash = 10313103493847805968UL;
        private static readonly string LoTenDays = "6191.00/39/1390251874 6399.00/39/2672587542 6589.00/39/2846446771 6811.00/42/3309117646 6967.00/28/1801227583 7179.00/35/2294468788 7411.00/48/199222648 7561.00/47/2036397506 7669.00/40/2918117609 7776.00/40/427350959";

        /// <summary>Ten days in a rented restaurant: money, guests and dice.</summary>
        private static string LoRentedDays()
        {
            Simulation s = CMove(5401, "office");
            s.State.Needs.Frozen = true;   // step 5B.3: recorded before guests had needs
            string l = "";
            for (int d = 0; d < 10; d++)
            {
                SiStock(s);
                SiRun(s);
                l += F(s.Cash) + "/" + s.LastReport.Served + "/" + s.State.Rng.State + " ";
                CNextDay(s);
            }
            return l.Trim();
        }

        private static void CheckLotSameRooms()
        {
            LoH = 14695981039346656037UL;
            int items = 0;
            for (int r = 0; r < 200; r++)
            {
                FurnitureState f = LoRandomRoom((uint)(54000 + r));
                items += f.Items.Count;
                LoHashRoom(f);
            }
            Check("5.4a: 200 random furnished rented rooms have the same routes, floor, approach points and first spots as before", LoH == LoRoomsHash && items > 3000, LoH + "UL, " + items + " items");
            string days = LoRentedDays();
            Check("5.4a: ten days in a rented restaurant give the same money, guests and dice as before", days == LoTenDays, days);
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>A rented restaurant on its first morning, Chapter 5 done, plenty of cash.</summary>
        private static Simulation LoRented(uint seed, string place = "park")
        {
            Simulation s = SiMove(seed, place);
            s.State.Wallet.Cash = 100000;
            return s;
        }

        /// <summary>The same, and the building is yours.</summary>
        private static Simulation LoOwn(uint seed, string place = "park")
        {
            Simulation s = LoRented(seed, place);
            if (!s.BuyLot(place)) throw new Exception("lot refused: " + s.BuyLotReason(place));
            return s;
        }

        private static bool LoPaint(Simulation s, FloorTool t, double x0, double z0, double x1, double z1) { return s.PaintFloor(t, x0, z0, x1, z1); }

        private static string LoRows(FloorPlan p) { return p == null ? "none" : string.Join("/", p.KitchenRows()) + "|" + string.Join("/", p.DiningRows()); }

        private static int LoCells(FloorPlan p)
        {
            return string.Join("", p.KitchenRows()).Count(c => c == '1') + string.Join("", p.DiningRows()).Count(c => c == '1');
        }

        private static PlacedItem LoItem(Simulation s, string id) { return s.Furniture.FirstOrDefault(p => p.Id == id); }

        /// <summary>The whole lot as floor.</summary>
        private static void LoAll(Simulation s)
        {
            s.State.Wallet.Cash = 100000;
            if (!LoPaint(s, FloorTool.Kitchen, -8.25, -9.75, 2.75, 1.75)) throw new Exception("kitchen: " + s.PaintFloorReason(FloorTool.Kitchen, -8.25, -9.75, 2.75, 1.75));
            if (!LoPaint(s, FloorTool.Dining, 3.75, -9.75, 15.75, 2.25)) throw new Exception("dining: " + s.PaintFloorReason(FloorTool.Dining, 3.75, -9.75, 15.75, 2.25));
        }

        /// <summary>Square tables in rows (then two-seat tables in the gaps) until at least this many seats.</summary>
        private static void LoSeat(Simulation s, int seats)
        {
            s.State.Wallet.Cash = 100000;
            for (double z = -9.0; z <= 1.01 && s.State.Furniture.SeatCount < seats; z += 2.5)
                for (double x = 5.0; x <= 15.01 && s.State.Furniture.SeatCount < seats; x += 2.5)
                    s.Place(Catalog.FurnTableSquare, x, z, 0);
            foreach (string id in new[] { Catalog.FurnBooth, Catalog.FurnTableSquare, Catalog.FurnTableClassic, Catalog.FurnBench })
                for (double z = -9.5; z <= 2.01 && s.State.Furniture.SeatCount < seats; z += 0.5)
                    for (double x = 4.0; x <= 15.51 && s.State.Furniture.SeatCount < seats; x += 0.5)
                        s.Place(id, x, z, 0);
            for (int rot = 1; rot < 4; rot += 2)
                for (double z = -9.5; z <= 2.01 && s.State.Furniture.SeatCount < seats; z += 0.5)
                    for (double x = 4.0; x <= 15.51 && s.State.Furniture.SeatCount < seats; x += 0.5)
                        s.Place(Catalog.FurnBench, x, z, rot);
        }

        // ------------------------------------------------------------------ the starter lot

        private static void CheckLotStarter()
        {
            FloorPlan p = FloorPlan.Starter();
            ulong before, after;
            LoH = 14695981039346656037UL;
            for (int r = 0; r < 200; r++) LoHashRoom(LoRandomRoom((uint)(54000 + r)));
            before = LoH;
            LoH = 14695981039346656037UL;
            for (int r = 0; r < 200; r++) LoHashRoom(LoRandomRoom((uint)(54000 + r)), p);
            after = LoH;
            Check("5.4a: the starter building's floor gives the same kitchen and dining layouts as a rented shell", before == after, before + " " + after);
            Check("5.4a: the starter building is free floor, connected, 15 x 16 kitchen and 17 x 17 dining cells", p.PaidFloor() == 0 && p.Connected() && LoCells(p) == 15 * 16 + 17 * 17, LoCells(p) + "");
            Vec2 w = FurnitureState.FixedSpot(Catalog.WalkIn, p), old = FurnitureState.FixedSpot(Catalog.WalkIn);
            Check("5.4a: the walk-in of the starter building stands where a rented one does", Near(w.X, old.X, 1e-9) && Near(w.Z, old.Z, 1e-9), w.X + "," + w.Z);

            Simulation rented = LoRented(5402, "office"), own = LoRented(5402, "office");
            own.BuyLot("office");
            string a = "", b = "";
            for (int d = 0; d < 10; d++)
            {
                SiStock(rented); SiStock(own);
                SiRun(rented); SiRun(own);
                a += rented.LastReport.Served + "/" + rented.State.Rng.State + " ";
                b += own.LastReport.Served + "/" + own.State.Rng.State + " ";
                CNextDay(rented); CNextDay(own);
            }
            Check("5.4a: ten days in the starter building have the same guests and dice as ten rented days", a == b, a + "| " + b);
            Check("5.4a: an own building is still the restaurant area resto_<street>: 120 seats at most, the largest lot's zones",
                own.Area.Id == "resto_office" && own.Area.IsRestaurant && own.SeatCap == 120 && rented.SeatCap == 60 && own.Area.X0 == -8.5 && own.Area.Zones[1].X1 == 16.0 && rented.Area.Plan == null && rented.Floor == null, own.Area.Id + " " + own.SeatCap);
        }

        // ------------------------------------------------------------------ buying

        private static void CheckLotBuyRented()
        {
            Check("5.4a: lot prices per street", Simulation.LotPrice("office") == 27000 && Simulation.LotPrice("lowrent") == 22000 && Simulation.LotPrice("nightlife") == 30000
                && Simulation.LotPrice("park") == 24000 && Simulation.LotPrice("station") == 26000 && Simulation.LotPrice("theatre") == 29000, "");   // 5.6: was 24, 18, 30, 21, 23, 27 thousand (nightlife unchanged)
            Simulation s = LoRented(5403);
            s.State.City.NightsRented = 9;
            double cash = s.Cash, profit = s.ProfitToday, deposit = s.State.City.Deposit;
            string furniture = string.Join(" ", s.Furniture.Select(p => p.Id + p.X + "," + p.Z));
            bool ok = s.BuyLot("park");
            Check("5.4a: buying where you rent: the price is paid, the deposit comes back, it is yours at once",
                ok && Near(s.Cash, cash - Balance.Lot.Price("park") + deposit, 1e-9) && s.State.City.Deposit == 0 && s.State.City.LotPaid == Balance.Lot.Price("park") && s.OwnsHere && s.OwnsPlace("park") && s.OwnsBuilding && s.City.Here == "park" && s.City.NightsRented == 9, F(s.Cash - cash));
            Check("5.4a: everything keeps its place", furniture == string.Join(" ", s.Furniture.Select(p => p.Id + p.X + "," + p.Z)), "");
            Check("5.4a: property money is not part of the day's profit; the ledger's Building line holds it",
                Near(s.ProfitToday, profit, 1e-9) && Near(s.State.Ledger.Property, Balance.Lot.Price("park") - deposit, 1e-9) && s.State.Ledger.Equipment == 0, F(s.ProfitToday) + " " + F(s.State.Ledger.Property));
            Check("5.4a: no rent, upkeep tonight", s.RentTonight == 0 && s.UpkeepTonight == 15 && s.RentRuleText(s.HerePlace) == Simulation.OwnedRuleText, s.RentRuleText(s.HerePlace));
            SiRun(s);
            Check("5.4a: at midnight $15 upkeep is taken and no rent; it is part of the profit",
                Near(s.LastReport.Upkeep, 15, 1e-9) && s.LastReport.Rent == 0 && Near(s.LastReport.Property, Balance.Lot.Price("park") - deposit, 1e-9), F(s.LastReport.Upkeep) + " " + F(s.LastReport.Rent));
        }

        private static void CheckLotBuyRoads()
        {
            Simulation s = CMidnight(5404);
            s.State.ChaptersCompleted = 5;
            s.State.Wallet.Cash = 40000;
            bool ok = s.BuyLot("park");
            Check("5.4a: buying with no restaurant: signed, move in next morning, no deposit", ok && Near(s.Cash, 40000 - Balance.Lot.Price("park"), 1e-9) && s.City.Rented == "park" && !s.AtRestaurant && s.OwnsPlace("park") && !s.OwnsHere && s.City.Deposit == 0, F(s.Cash));
            Check("5.4a: a lot you have not moved into cannot be bought twice", s.BuyLotReason("park") == Simulation.AlreadyOwnText, s.BuyLotReason("park"));
            SaveState night = new SaveState();
            s.State.Save(night);
            Check("5.4a: ...the save holds the price and no floor yet", night.City.Lot != null && night.City.Lot.Paid == Balance.Lot.Price("park") && night.City.Lot.Kitchen == null, "");
            CNextDay(s);
            Check("5.4a: the next morning you are in your own starter building", s.OwnsHere && LoRows(s.Floor) == LoRows(FloorPlan.Starter()) && s.Furniture.Count == 4, s.Furniture.Count + "");

            // a rented lease signed and not moved into yet
            Simulation w = CMidnight(5405);
            w.State.ChaptersCompleted = 5;
            w.State.Wallet.Cash = 60000;
            w.RentRestaurant("park", false);
            Check("5.4a: a signed lease you have not moved into cannot be turned into a lot", w.BuyLotReason("park") == "You are already moving tomorrow.", w.BuyLotReason("park"));

            // a restaurant elsewhere: the second-lease road
            Simulation t = SiMove(5406);
            SiHistory(t);
            SiMidnight(t);
            t.State.Wallet.Cash = 40000;
            double profit = t.ProfitToday;
            ok = t.BuyLot("office");
            Check("5.4a: with a restaurant elsewhere, at midnight you move to the lot at once", ok && t.City.Here == "office" && t.OwnsHere && t.ParkedSites.Count == 1 && t.ParkedSites[0].Place == "park" && !t.OwnsPlace("park") && Near(t.Cash, 40000 - Balance.Lot.Price("office"), 1e-9) && t.City.Deposit == 0 && t.City.NightsRented == 0, t.City.Here);
            Check("5.4a: ...and the profit did not move", Near(t.ProfitToday, profit, 1e-9), F(t.ProfitToday - profit));
            Simulation day = SiMove(5407);
            SiHistory(day);
            day.State.Wallet.Cash = 40000;
            ok = day.BuyLot("office");
            Check("5.4a: during the day the move is planned for tonight", ok && !day.OwnsHere && day.BuyLotReason("office") == Simulation.AlreadyOwnText && day.PlannedText == "Tonight you move to Office block.", day.PlannedText);
            SiRun(day);
            Check("5.4a: ...and tonight you are there, in your own building", day.City.Here == "office" && day.State.City.LotPaid == Balance.Lot.Price("office") && day.OwnsBuilding, day.City.Here);
            CNextDay(day);
            Check("5.4a: ...the floor is there in the morning", day.OwnsHere && LoRows(day.Floor) == LoRows(FloorPlan.Starter()), "");
        }

        private static void CheckLotRefusals()
        {
            Simulation s = LoRented(5408);
            s.State.ChaptersCompleted = 4;
            Check("5.4a: refused before Chapter 5 is done", s.BuyLotReason("park") == "Finish Chapter 5 first." && !s.BuyLot("park"), s.BuyLotReason("park"));
            s.State.ChaptersCompleted = 5;
            s.State.Wallet.Cash = Balance.Lot.Price("park") - 1;
            Check("5.4a: refused without the money", s.BuyLotReason("park") == "You need " + Simulation.Dollars(Balance.Lot.Price("park")) + " not counting loans.", s.BuyLotReason("park"));
            s.State.Wallet.Cash = 100000;
            Check("5.4a: unknown street and the corner", s.BuyLotReason("nope") != null && s.BuyLotReason("corner") != null, "");
            SiHistory(s, 1);
            Check("5.4a: a second place needs the days of history, like a lease", s.BuyLotReason("office") == s.CityRentReason("office") && s.BuyLotReason("office") != null, s.BuyLotReason("office"));
            SiHistory(s);
            s.BuyLot("office");
            SiRun(s);
            CNextDay(s);
            SiHistory(s);
            Check("5.4a: a lot counts in the site limit", s.BuyLotReason("lowrent") == s.CityRentReason("lowrent") && s.BuyLotReason("lowrent").Contains("You can run 2 restaurants"), s.BuyLotReason("lowrent"));
            Check("5.4a: owned already (here)", s.BuyLotReason("office") == "You already own this lot.", s.BuyLotReason("office"));
            Check("5.4a: the parked rented place can be bought without the site limit", s.BuyLotReason("park") == null, s.BuyLotReason("park"));
            s.State.Wallet.Cash = 100000;
            double deposit = s.ParkedSites[0].Deposit, cash = s.Cash;
            bool ok = s.BuyLot("park");
            Check("5.4a: buying a parked place: deposit back, site owned, you stay where you are", ok && s.OwnsPlace("park") && s.City.Here == "office" && s.ParkedSites[0].Deposit == 0 && Near(s.Cash, cash - Balance.Lot.Price("park") + deposit, 1e-9) && LoRows(s.ParkedSites[0].Plan) == LoRows(FloorPlan.Starter()), "");
            Check("5.4a: owned already (parked)", s.BuyLotReason("park") == "You already own this lot.", s.BuyLotReason("park"));
        }

        // ------------------------------------------------------------------ selling

        private static void CheckLotSell()
        {
            Simulation s = LoOwn(5410);
            LoPaint(s, FloorTool.Dining, 12.25, -5.75, 13.75, 2.25);   // 4 x 17 cells = $1,020
            Check("5.4a: selling is for midnight", s.SellLotReason("park") == "You can only sell at midnight.", s.SellLotReason("park"));
            SiRun(s);
            double half = 0;
            foreach (PlacedItem p in s.Furniture) half += p.Paid * 0.5;
            double want = Balance.Lot.Price("park") * 0.8 + 1020 * 0.5 + half;
            Check("5.4a: no minimum nights; 80% of the lot, 50% of the floor and of the furniture", s.SellLotReason("park") == null && Near(s.SellLotMoney("park"), want, 1e-9), F(s.SellLotMoney("park")) + " " + s.SellLotReason("park"));
            s.State.Bank.LoanId = Catalog.LoanSmall; s.State.Bank.NightsLeft = 5;
            Check("5.4a: not your only restaurant while you owe the bank", s.SellLotReason("park") == "Pay back your loan first." && !s.SellLot("park"), s.SellLotReason("park"));
            s.State.Bank.NightsLeft = 0;
            s.State.Rescue.FamilyLoanLeft = 50;
            Check("5.4a: ...nor the family", s.SellLotReason("park") == "Pay back your loan first.", s.SellLotReason("park"));
            s.State.Rescue.FamilyLoanLeft = 0;
            double cash = s.Cash, profit = s.ProfitToday;
            bool ok = s.SellLot("park");
            Check("5.4a: sold: the money comes back, the lease data is cleared", ok && Near(s.Cash, cash + want, 1e-9) && !s.City.HasLease && !s.OwnsBuilding && s.State.City.LotPaid == 0 && s.Floor == null, F(s.Cash - cash));
            Check("5.4a: the lot and floor money is not profit (furniture money is, as with a lease)", Near(s.ProfitToday, profit + half, 1e-9), F(s.ProfitToday - profit) + " " + F(half));
            CNextDay(s);
            Check("5.4a: next morning you are back at the stand", !s.AtRestaurant && s.State.Furniture.Plan == null, "");
            Check("5.4a: a lot you do not own cannot be sold", s.SellLotReason("park") == "You do not own that lot.", s.SellLotReason("park"));

            // sold and bought again at the same midnight: you still move in
            Simulation again = LoOwn(5411);
            SiRun(again);
            again.SellLot("park");
            again.State.Wallet.Cash = 40000;
            bool bought = again.BuyLot("park");
            CNextDay(again);
            Check("5.4a: sold and bought again the same night: you move into the new starter building", bought && again.OwnsHere && again.State.Furniture.MachineCount("grill") == 1, again.State.Furniture.MachineCount("grill") + "");

            // sold, then a rented place the same night: its menu has a size again
            Simulation menu = LoOwn(5413);
            menu.State.Wallet.Cash = 100000;
            foreach (UpgradeDef u in Catalog.Upgrades) menu.State.Owned.Add(u.Id);
            SiRun(menu);
            menu.State.Progress.OwnNights = 1;
            menu.SellLot("park");
            menu.State.Wallet.Cash = 40000;
            bool rents = menu.RentRestaurant("office", false);
            CNextDay(menu);
            Check("5.4a: a rented place after your own building opens with a menu that fits", rents && !menu.OwnsHere && menu.MenuCount > 0 && menu.MenuCount <= Balance.Cuisine.RestaurantSlots, menu.MenuCount + " on, " + menu.State.MenuMix.Off.Count + " off");

            // two places: selling the one you are in moves you to the other
            Simulation two = LoRented(5412);
            two.State.Needs.Frozen = true;   // step 5B.3: the other restaurant has no food credit left over, as recorded
            SiHistory(two);
            two.BuyLot("office");
            SiRun(two);
            CNextDay(two);
            SiRun(two);
            two.State.Sites.MovedTonight = false;
            double money = two.SellLotMoney("office");
            cash = two.Cash;
            two.State.Bank.LoanId = Catalog.LoanSmall; two.State.Bank.NightsLeft = 5;
            ok = two.SellLot("office");
            Check("5.4a: with another restaurant the lot you are in can be sold even with a loan, and you go there", ok && two.City.Here == "park" && !two.OwnsBuilding && Near(two.Cash, cash + money, 1e-9) && two.Floor == null, two.City.Here + " " + F(two.Cash - cash - money));
        }

        // ------------------------------------------------------------------ building

        private static void CheckLotFloor()
        {
            Simulation s = LoRented(5420);
            Check("5.4a: at a rented place the floor tools are locked", s.BuildBlockReason() == "Buy a lot to change walls and floors." && s.PaintFloorReason(FloorTool.Dining, 12.25, 0, 12.25, 0) == s.BuildBlockReason(), s.BuildBlockReason());
            s.BuyLot("park");
            FloorPreview v = s.PreviewFloor(FloorTool.Dining, 12.25, -5.75, 13.75, 2.25);
            Check("5.4a: preview: 68 new dining cells, $1,020", v.Reason == null && v.Count == 68 && Near(v.Cost, 1020, 1e-9) && v.PriceText == "68 cells, $1,020" && v.Refused.Count == 0 && v.X0 == 12.0 && v.X1 == 14.0, v.Count + " " + v.PriceText + " " + v.Reason);
            v = s.PreviewFloor(FloorTool.Kitchen, -4.75, 1.75, -5.75, -5.75);   // dragged the other way round
            Check("5.4a: preview: 48 new kitchen cells, $960", v.Reason == null && v.Count == 48 && Near(v.Cost, 960, 1e-9), v.Count + " " + v.Cost);
            double cash = s.Cash, profit = s.ProfitToday, property = s.State.Ledger.Property;
            bool ok = LoPaint(s, FloorTool.Kitchen, -5.75, -5.75, -4.75, 1.75);
            Check("5.4a: built: paid, booked as property, not as the day's cost", ok && Near(s.Cash, cash - 960, 1e-9) && Near(s.ProfitToday, profit, 1e-9) && Near(s.State.Ledger.Property, property + 960, 1e-9) && s.State.Furniture.Plan.PaidFloor() == 960, F(s.Cash - cash));
            Check("5.4a: a machine can stand on the new floor, not beyond it", s.MoveBlockReason(LoItem(s, "m_grill").Uid, -5.25, -3.0) == null || s.MoveBlockReason(LoItem(s, "m_grill").Uid, -5.25, -3.0) == "Staff could not get to the grill.", s.MoveBlockReason(LoItem(s, "m_grill").Uid, -5.25, -3.0));
            string off = s.PlaceBlockReason("plant_pot", 12.25, -5.75, 0);
            Check("5.4a: furniture needs floor under every cell", off == "That is outside the dining room.", off);
            string outside = s.PaintFloorReason(FloorTool.Kitchen, -9.0, 0, -9.0, 0), side = s.PaintFloorReason(FloorTool.Kitchen, 5, -8, 5, -8), side2 = s.PaintFloorReason(FloorTool.Dining, -6, -8, -6, -8);
            Check("5.4a: outside the lot and the wrong side", outside == "Outside your lot." && side == "The kitchen goes on the left, the dining room on the right." && side2 == side && s.PaintFloorReason(FloorTool.Dining, 16.25, 0, 16.25, 0) == "Outside your lot.", outside + " / " + side);
            string before = LoRows(s.Floor);
            v = s.PreviewFloor(FloorTool.Dining, 12.25, -5.75, 16.25, -5.75);
            Check("5.4a: one refused cell and nothing is built", v.Reason == "Outside your lot." && v.Refused.Count == 1 && v.Count == 8 && !LoPaint(s, FloorTool.Dining, 12.25, -5.75, 16.25, -5.75) && before == LoRows(s.Floor), v.Refused.Count + " " + v.Count);
            string fixedAisle = s.PaintFloorReason(FloorTool.Remove, 0, 1.75, 0, 1.75), fixedFront = s.PaintFloorReason(FloorTool.Remove, -4.25, 1.25, -4.25, 1.25), fixedDoor = s.PaintFloorReason(FloorTool.Remove, 5.25, 2.25, 5.25, 2.25), gate = s.PaintFloorReason(FloorTool.Remove, 3.75, 1.75, 3.75, 1.75);
            Check("5.4a: the aisle, the row before it, the cells inside the door and the gateway stay", fixedAisle == "This part has to stay." && fixedFront == fixedAisle && fixedDoor == fixedAisle && gate == fixedAisle, fixedAisle + " " + fixedDoor);
            v = s.PreviewFloor(FloorTool.Remove, 5.75, -1.75, 5.75, -1.75);
            Check("5.4a: a cell under furniture cannot go", v.Reason == "Something is standing there." && v.Refused.Count == 1, v.Reason);
            string island = s.PaintFloorReason(FloorTool.Kitchen, -8.25, -9.75, -8.25, -9.75);
            Check("5.4a: a loose floor is refused", island == "Every floor has to connect.", island);
            string cut = s.PaintFloorReason(FloorTool.Remove, -5.75, -3.75, 2.75, -3.75);
            Check("5.4a: cutting the kitchen in two is refused", cut == "Every floor has to connect.", cut);
            s.State.Wallet.Cash = 359;
            string money = s.PaintFloorReason(FloorTool.Dining, 12.25, -5.75, 12.25, 5.75 - 8.0);
            Check("5.4a: not enough cash says how much", s.PaintFloorReason(FloorTool.Dining, 12.25, -5.75, 13.75, -3.25) == "You need $360.", s.PaintFloorReason(FloorTool.Dining, 12.25, -5.75, 13.75, -3.25));
            s.State.Wallet.Cash = 100000;

            // an L shape
            bool l1 = LoPaint(s, FloorTool.Dining, 3.75, -7.75, 6.75, -6.25), l2 = LoPaint(s, FloorTool.Dining, 3.75, -9.75, 4.75, -8.25);
            Check("5.4a: an L-shaped room can be built, and furniture stands in it", l1 && l2 && s.PlaceBlockReason("plant_pot", 4.25, -9.25, 0) == null && s.PlaceBlockReason("plant_pot", 6.25, -9.25, 0) != null, s.PlaceBlockReason("plant_pot", 4.25, -9.25, 0));

            // prices and refunds
            cash = s.Cash;
            v = s.PreviewFloor(FloorTool.Remove, 3.75, -9.75, 4.75, -8.25);
            ok = LoPaint(s, FloorTool.Remove, 3.75, -9.75, 4.75, -8.25);   // 3 x 4 = 12 paid cells
            Check("5.4a: removing paid floor gives back half", ok && v.Count == 12 && Near(v.Cost, -90, 1e-9) && v.PriceText == "12 cells, $90 back" && Near(s.Cash, cash + 90, 1e-9), v.PriceText);
            cash = s.Cash;
            ok = LoPaint(s, FloorTool.Remove, -4.25, -5.75, -3.75, -5.75);
            v = s.PreviewFloor(FloorTool.Kitchen, -4.25, -5.75, -3.75, -5.75);
            Check("5.4a: starter floor goes and comes back for free", ok && s.Cash == cash && v.Cost == 0 && v.Count == 2 && v.PriceText == "2 cells, free", v.PriceText);
        }

        private static void CheckLotFloorReach()
        {
            Simulation s = LoOwn(5421);
            int grill = LoItem(s, "m_grill").Uid;
            bool moved = s.Move(grill, -1.25, -2.5);
            string staff = s.PaintFloorReason(FloorTool.Remove, -1.75, -1.75, -0.75, -1.75);
            Check("5.4a: floor a machine is worked from cannot go: staff could not get to it", moved && staff == "Staff could not get to the grill.", moved + " " + staff);

            Simulation g = LoOwn(5422);
            bool placed = true;
            string found = "";
            // look for a removal around the first table that shuts a seat in while the floor stays connected
            for (double z = -3.25; z <= 0.3 && found == ""; z += 0.5)
                for (double x = 4.25; x <= 8.0 && found == ""; x += 0.5)
                    foreach (double w in new[] { 0.0, 0.5, 1.0, 1.5, 2.0 })
                        foreach (double d in new[] { 0.0, 0.5, 1.0, 1.5, 2.0 })
                            if (found == "" && g.PaintFloorReason(FloorTool.Remove, x, z, x + w, z + d) == "Guests could not get to a table.") found = x + "," + z + " " + w + "x" + d;
            Check("5.4a: floor a seat is reached by cannot go: guests could not get to a table", placed && found != "", found);

            // the walk-in moves with the back wall
            s.State.Wallet.Cash = 100000;
            s.State.Suppliers.ToString();
            int walkin = s.BuyWalkIn();
            PlacedItem w1 = s.State.Furniture.ByUid(walkin);
            double z0 = w1 == null ? 0 : w1.Z;
            bool built = LoPaint(s, FloorTool.Kitchen, -3.75, -9.75, -3.75, -6.25);
            Check("5.4a: the walk-in stands right behind the rearmost floor of its columns and moves along", walkin != 0 && Near(z0, -6.75, 1e-9) && built && Near(s.State.Furniture.ByUid(walkin).Z, -10.75, 1e-9), z0 + " " + (w1 == null ? 0 : w1.Z));
        }

        private static void CheckLotUndo()
        {
            Simulation s = LoOwn(5423);
            s.EnterShop();
            double cash = s.Cash, property = s.State.Ledger.Property;
            string rows = LoRows(s.Floor);
            LoPaint(s, FloorTool.Dining, 12.25, -5.75, 13.75, 2.25);
            Check("5.4a: undo and redo share the furniture's history", s.CanUndo && s.UndoText == "building 68 floor cells", s.UndoText);
            bool ok = s.Undo();
            Check("5.4a: undo gives the whole price back and puts the floor and the ledger right", ok && Near(s.Cash, cash, 1e-9) && LoRows(s.Floor) == rows && Near(s.State.Ledger.Property, property, 1e-9), F(s.Cash - cash));
            ok = s.Redo();
            Check("5.4a: redo builds it again", ok && Near(s.Cash, cash - 1020, 1e-9) && LoCells(s.Floor) == 240 + 289 + 68, F(s.Cash - cash));
            int pot = s.Place("plant_pot", 12.75, -5.25, 0);
            Check("5.4a: something on the new floor", pot != 0, s.PlaceBlockReason("plant_pot", 12.75, -5.25, 0));
            s.Undo();
            LoPaint(s, FloorTool.Remove, 13.25, -5.75, 13.75, -5.75);
            Check("5.4a: removing then undoing takes the half back again", s.UndoText == "removing 2 floor cells" && s.Undo() && Near(s.Cash, cash - 1020, 1e-9), s.UndoText);
            Check("5.4a: an undo that would leave furniture on no floor is refused", s.Place("plant_pot", 12.75, -5.25, 0) != 0, "");
            s.ExitShop();
            s.EnterShop();
            LoPaint(s, FloorTool.Kitchen, -5.75, -5.75, -4.75, 1.75);
            int bought = s.Place("plant_pot", 13.25, -5.25, 0);
            bool undone = s.Undo() && s.Undo();
            s.State.Wallet.Cash = 0;
            Check("5.4a: redo and undo keep the checks of a new action (money)", bought != 0 && undone && s.RedoBlockReason() == "You need $960.", bought + " " + undone + " " + s.RedoBlockReason());
        }

        private static void CheckLotWhen()
        {
            Simulation s = LoOwn(5424);
            Check("5.4a: right after opening, with nobody there, you can build", s.BuildBlockReason() == null, s.BuildBlockReason());
            s.State.Clock.Minute = s.State.Clock.OpenMinute + 31;
            Check("5.4a: after the first 30 minutes: only while closed", s.BuildBlockReason() == "You can only build while closed." && !LoPaint(s, FloorTool.Dining, 12.25, -5.75, 13.75, 2.25), s.BuildBlockReason());
            Simulation busy = LoOwn(5425);
            SiStock(busy);
            int ticks = 0;
            while (ticks++ < 3000 && !busy.Guests.Any(g => g.State == GuestState.Queued || g.State == GuestState.ToQueue || g.State == GuestState.SeatedWaiting || g.State == GuestState.Ordering)) busy.Tick(0.1);
            busy.State.Clock.Minute = busy.State.Clock.OpenMinute + 5;
            Check("5.4a: not while a guest is there", busy.BuildBlockReason() == "You can only build while closed.", busy.BuildBlockReason() + " " + busy.Guests.Count);
            SiRun(s);
            Check("5.4a: at midnight the Shop opens in your own building and you can build", s.Phase == DayPhase.Midnight && s.ShopBlockReason() == null && s.BuildBlockReason() == null && s.EnterShop() && LoPaint(s, FloorTool.Dining, 12.25, -5.75, 13.75, 2.25), s.ShopBlockReason() + " " + s.BuildBlockReason());
            Check("5.4a: ...buying furniture is still refused there", s.PlaceBlockReason("plant_pot", 12.75, -5.25, 0) == "You can only buy during the day.", s.PlaceBlockReason("plant_pot", 12.75, -5.25, 0));
            s.ExitShop();
            CNextDay(s);
            Check("5.4a: the floor built at midnight is in the morning's save", LoRows(SiLoad(SiJson(s.MorningSnapshot)).Floor) == LoRows(s.Floor) && LoCells(s.Floor) == 240 + 289 + 68, "");
            Simulation rented = LoRented(5426);
            SiRun(rented);
            Check("5.4a: a rented restaurant's Shop stays shut at midnight", rented.ShopBlockReason() == "You can only shop during the day.", rented.ShopBlockReason());
        }

        // ------------------------------------------------------------------ money

        private static void CheckLotMoney()
        {
            Simulation s = LoRented(5427);
            double start = s.Cash + s.State.City.Deposit;
            s.BuyLot("park");
            LoPaint(s, FloorTool.Dining, 12.25, -5.75, 13.75, 2.25);
            LoPaint(s, FloorTool.Remove, 12.25, -5.75, 13.75, 2.25);
            LoPaint(s, FloorTool.Remove, -4.25, -5.75, 2.75, -5.75);
            LoPaint(s, FloorTool.Dining, 12.25, -5.75, 13.75, 2.25);
            SiRun(s);
            double half = 0;
            foreach (PlacedItem p in s.Furniture) half += p.Paid * 0.5;
            s.SellLot("park");
            Check("5.4a: buying, building, removing and selling never makes money", s.Cash < start - 4000 + s.LastReport.Sales && half == 0, F(s.Cash - start));
        }

        // ------------------------------------------------------------------ parked

        private static void CheckLotSites()
        {
            Simulation s = LoRented(5430);
            s.BuyLot("park");
            LoPaint(s, FloorTool.Dining, 12.25, -5.75, 13.75, 2.25);
            s.Place("plant_pot", 12.75, -5.25, 0);
            string rows = LoRows(s.Floor), items = string.Join(" ", s.Furniture.Select(p => p.Id + p.X + "," + p.Z));
            SiPerson(s, "p1", 6, true);
            SiHistory(s);
            SiRun(s);
            s.State.Wallet.Cash = 100000;
            bool ok = s.RentRestaurant("office", false);
            Check("5.4a: parking an own building keeps its price and floor", ok && s.City.Here == "office" && !s.OwnsHere && s.OwnsBuilding && s.OwnsPlace("park") && LoRows(s.ParkedSites[0].Plan) == rows && s.Floor == null && s.SeatCap == 60, "");
            CNextDay(s);
            double cash = s.Cash;
            SiRun(s);
            SiteRow row = s.Stats.SiteRows[0];
            Check("5.4a: the parked building costs upkeep, not rent", row.Owned && Near(row.Rent, 15, 1e-9) && Near(s.LastReport.Upkeep, 15, 1e-9) && s.LastReport.SiteRent == 0 && row.Line.Contains("$15 upkeep"), row.Line);
            Check("5.4a: the forecast says upkeep too", s.SiteForecast("park").Owned && s.SiteForecast("park").Rent == 15, F(s.SiteForecast("park").Rent));
            CNextDay(s);
            Simulation back = SiLoad(SiJson(s.MorningSnapshot));
            Check("5.4a: a parked building survives a save", back.OwnsPlace("park") && LoRows(back.ParkedSites[0].Plan) == rows && back.ParkedSites[0].LotPaid == Balance.Lot.Price("park"), "");
            SiRun(back);
            back.State.Sites.MovedTonight = false;
            ok = back.SwitchTo("park");
            Check("5.4a: going back finds the floor and the furniture", ok && back.OwnsHere && LoRows(back.Floor) == rows && string.Join(" ", back.Furniture.Select(p => p.Id + p.X + "," + p.Z)) == items, "");

            // selling a parked lot
            SiRun(s);
            double want = s.SellLotMoney("park");
            s.ParkedSites[0].FoodCredit = 0;
            want = s.SellLotMoney("park");
            cash = s.Cash;
            double profit = s.ProfitToday;
            double half = s.ParkedSites[0].Room.Furniture.Sum(f => f.Paid * 0.5);
            ok = s.SellLot("park");
            Check("5.4a: selling a parked lot: 80%, half the floor, half the furniture", ok && Near(want, Balance.Lot.Price("park") * 0.8 + 510 + half, 1e-9) && Near(s.Cash, cash + want, 1e-9) && !s.OwnsBuilding && s.ParkedSites.Count == 0 && Near(s.ProfitToday, profit + half, 1e-9), F(want) + " " + F(s.ProfitToday - profit));
        }

        // ------------------------------------------------------------------ saves

        private static void CheckLotSaves()
        {
            Simulation fresh = Simulation.NewGame(5440);
            Check("5.4a: a new game writes no lot block and no Chapter 7 fields", !SiNow(fresh).Contains("\"lot\"") && !SiNow(fresh).Contains("ownNights") && !SiNow(LoRented(5441)).Contains("\"lot\""), "");
            Simulation s = LoOwn(5442);
            LoPaint(s, FloorTool.Kitchen, -5.75, -5.75, -4.75, 1.75);
            int pot = s.Place("plant_pot", 5.25, -5.25, 0);
            s.State.Wallet.Cash = 100000;
            LoPaint(s, FloorTool.Dining, 12.25, -5.75, 13.75, 2.25);
            int far = s.Place("plant_pot", 12.75, -5.25, 0);
            s.State.Furniture.ByUid(far).Paid = 80;
            SaveState a = new SaveState();
            s.State.Save(a);
            string json = SiJson(a);
            Simulation l = SiLoad(json);
            Check("5.4a: save round trip keeps the price, the floor and the furniture", l.OwnsHere && l.State.City.LotPaid == Balance.Lot.Price("park") && LoRows(l.Floor) == LoRows(s.Floor) && l.Furniture.Count == s.Furniture.Count && SiNow(l).Contains("\"lot\""), l.Furniture.Count + " " + s.Furniture.Count);

            Func<Action<JObject>, Simulation> broken = change =>
            {
                JObject root = JObject.Parse(json);
                change((JObject)root["state"]["city"]["lot"]);
                return SiLoad(root.ToString());
            };
            Simulation shortRows = broken(o => ((JArray)o["kitchen"]).RemoveAt(0));
            Simulation badChar = broken(o => o["dining"][0] = new string('x', 25));
            Simulation noFixed = broken(o => o["kitchen"][23] = new string('0', 23));
            string starter = LoRows(FloorPlan.Starter());
            Check("5.4a: wrong size, silly rows or a missing fixed cell give the starter building", LoRows(shortRows.Floor) == starter && LoRows(badChar.Floor) == starter && LoRows(noFixed.Floor) == starter, "");
            double cash = s.Cash;
            Check("5.4a: furniture on no floor is sold back at the full price", shortRows.Furniture.All(p => p.X < 12) && Near(shortRows.Cash, cash + 80, 1e-9), F(shortRows.Cash - cash));
            List<string> notices = new List<string>();
            shortRows.Events.Notice += n => notices.Add(n);
            shortRows.Tick(0.1);
            Check("5.4a: ...with a notice", notices.Any(n => n.Contains("stood on no floor") && n.Contains("$80")), string.Join(" | ", notices));
            Simulation loose = broken(o => o["kitchen"][0] = "1" + new string('0', 22));
            Check("5.4a: a floor that is not connected loses the loose part", LoRows(loose.Floor) == LoRows(s.Floor), "");
            Simulation dear = broken(o => o["paid"] = 1e12), none = broken(o => o["paid"] = -5);
            Check("5.4a: a silly price is cut to the street's price; none means rented", dear.State.City.LotPaid == Balance.Lot.Price("park") && none.State.City.LotPaid == 0 && !none.OwnsHere && none.AtRestaurant, dear.State.City.LotPaid + "");
        }

        // ------------------------------------------------------------------ bigger numbers

        private static void CheckLotBigger()
        {
            Simulation s = LoOwn(5450);
            LoAll(s);
            LoSeat(s, 52);
            Check("5.4a: 50 seats and more, every one reachable", s.State.Furniture.SeatCount >= 50 && s.Dining.Bad == 0 && s.OwnSeats == s.State.Furniture.SeatCount, s.State.Furniture.SeatCount + " seats, bad " + s.Dining.Bad);
            LoSeat(s, 80);
            int max = Math.Min(5, (s.TableCount + 3) / 4);
            Check("5.4a: up to 5 waiter places in your own building", s.State.Staff.WaiterPlaces == 5 && max == 5 && s.ActiveStations().Contains("waiter5") && Stations.Label("waiter5") == "Waiter 5", s.State.Staff.WaiterPlaces + " " + s.TableCount);
            Check("5.4a: ...3 when rented", Simulation.WaiterPlacesFor(30) == 3 && Simulation.WaiterPlacesFor(30, 5) == 5, "");
            LoSeat(s, 200);
            // table-mates are found past seat 64 (chatting, sharing fries)
            int hi = -1;
            for (int i = 65; i + 1 < s.SeatPositions.Count && hi < 0; i++) if (s.SeatGroup(i) == s.SeatGroup(i + 1)) hi = i;
            Guest ga = new Guest { SeatIndex = hi, State = GuestState.EatingAtSeat }, gb = new Guest { SeatIndex = hi + 1, State = GuestState.EatingAtSeat };
            s.GuestList.Add(ga); s.GuestList.Add(gb);
            s.TickSeatActivities(0.1);   // they sit down
            ga.Activity = SeatActivity.Chat; ga.ActivityTimer = 50;
            s.TickSeatActivities(0.1);
            Check("5.4a: people at seats past 64 still find their table-mate", hi > 64 && ga.Activity == SeatActivity.Chat, hi + " " + ga.Activity);
            s.GuestList.Clear();
            Check("5.4a: the seat cap is 120", s.SeatCap == 120 && s.State.Furniture.SeatCount <= 120, s.State.Furniture.SeatCount + "");

            s.State.Wallet.Cash = 100000;
            s.State.Owned.Add(Catalog.UpFryer); s.SyncMachines();
            bool till = s.BuyTill2() != 0;
            int g2 = s.BuyMachineCopy("grill"), g3 = s.BuyMachineCopy("grill"), f2 = s.BuyMachineCopy("fryer"), f3 = s.BuyMachineCopy("fryer");
            Check("5.4a: three grills and three fryers, not four", till && g2 != 0 && g3 != 0 && f2 != 0 && f3 != 0 && s.CopyBlockReason("grill") == "You already have three.", s.CopyBlockReason("grill"));
            KitchenLayout lay = KitchenMap.Compute(s.State.Furniture.Items, s.Floor);
            KitchenPath one = lay.Assigned("grill", 1), two = lay.Assigned("grill", 2);
            int bestOther = lay.Copies("grill", 2).Where(p => p.Uid != one.Uid).Min(p => p.Tiles);
            Check("5.4a: window 2 takes the nearest other grill to its own pass", one.Uid != two.Uid && two.Tiles == bestOther, two.Tiles + " " + bestOther);
            SiRun(s);
            CNextDay(s);
            Check("5.4a: the third copies and the big room survive a save", SiLoad(SiJson(s.MorningSnapshot)).State.Furniture.MachineCount("grill") == 3 && SiLoad(SiJson(s.MorningSnapshot)).Furniture.Count == s.Furniture.Count, "");
            Check("5.4a: no menu slot limit in your own building", s.MenuSlots == int.MaxValue && LoRented(5451).MenuSlots == Balance.Cuisine.RestaurantSlots, "");

            Simulation r = LoRented(5452);
            r.State.Wallet.Cash = 100000;
            r.BuyTill2();
            Check("5.4a: a rented kitchen keeps two", r.BuyMachineCopy("grill") != 0 && r.CopyBlockReason("grill") == "You already have two.", r.CopyBlockReason("grill"));
        }

        private static void CheckLotReserve()
        {
            Simulation s = LoRented(5460);
            ProductDef p = Catalog.Product("bulk_hotdog");
            foreach (ProductDef q in Catalog.Products) if (q.SupplierId != Balance.CashCarry.Supplier && q.Quality < 5 && s.SupplierUnlocked(q.SupplierId)) { p = q; break; }
            string before = s.TierBlockReason(p, 2);
            Check("5.4a: without a building Reserve needs Partner level", before == "Partners only" && s.ReserveOpenText == "", before);
            s.BuyLot("park");
            Check("5.4a: with a building Select and Reserve are open at any level", s.TierBlockReason(p, 1) == null && s.TierBlockReason(p, 2) == null && s.ReserveOpenText == "Reserve: open because you own a building.", s.TierBlockReason(p, 2));
            ProductDef cc = Catalog.Products.FirstOrDefault(q => q.SupplierId == Balance.CashCarry.Supplier);
            Check("5.4a: Cash & Carry stays Standard", cc == null || s.TierBlockReason(cc, 2) == "Standard only", "");
        }

        private static void CheckLotChapter()
        {
            ChapterDef c = ProgressCatalog.Chapters[6];
            Check("5.4a: Chapter 7 Builder: +$5,000 (and franchising) and its four goals", c.Name == "Builder" && c.Cash == 5000 && c.RewardText == "+$5,000 and franchising" && string.Join(",", c.Goals.Select(g => g.Id)) == "own14,seats50,day180,profit1000"
                && c.Goals[0].Target == 25      // 5.6: 40 (first 14); whole-story check: 25
                && c.Goals[3].Target == 1500,   // 5.6: 2,500 (first 1,000); whole-story check: 1,500
                "");
            Simulation s = LoOwn(5470);
            s.State.ChaptersCompleted = 6;
            SiStock(s);
            SiRun(s);
            Check("5.4a: a night in your own building with sales counts once", s.State.Progress.OwnNights == 1 && s.LastReport.Served > 0 && s.State.Progress.BestTotalProfit >= 0, s.State.Progress.OwnNights + "");
            CNextDay(s);
            Check("5.4a: ...and is saved", SiLoad(SiJson(s.MorningSnapshot)).State.Progress.OwnNights == 1, "");
            Simulation r = LoRented(5471);
            SiStock(r);
            SiRun(r);
            Check("5.4a: a rented restaurant does not count", r.State.Progress.OwnNights == 0 && r.OwnSeats == 0, "");
            s.State.Ledger.TruckSales = 500; s.State.Ledger.TruckCosts = 100; s.State.Ledger.TruckWages = 50;
            Check("5.4a: the all-places profit takes in the truck's trip", Near(s.TotalProfitToday - s.ProfitToday, 350, 1e-9), "");

            s.State.Progress.OwnNights = Balance.Lot.GoalNights;
            s.State.BestDayServed = Balance.Lot.GoalServed;
            s.State.Progress.BestTotalProfit = Balance.Lot.GoalProfit;
            LoAll(s);
            LoSeat(s, 52);
            foreach (GoalDef g in c.Goals) Check("5.4a: goal " + g.Id + " reads its number", g.Value(s) >= g.Target, F(g.Value(s)));
            double cash = s.Cash;
            s.State.Progress.Check(s);
            Check("5.4a: Chapter 7 pays $5,000", s.State.ChaptersCompleted == 7 && Near(s.Cash, cash + 5000, 1e-9), F(s.Cash - cash));
        }

        // ------------------------------------------------------------------ the outline

        private static void CheckLotOutline()
        {
            FloorPlan p = FloorPlan.Starter();
            List<WallRun> runs = p.WallRuns();
            string text = string.Join(" ", runs.Select(r => r.Side + ":" + r.X0 + "," + r.Z0 + "-" + r.X1 + "," + r.Z1 + (r.Street ? "S" : "")));
            Check("5.4a: the starter building is one rectangle: four straight runs, x -4.5 to 12, z -6 to 3, the front on the street",
                runs.Count == 4 && text == "Back:-4.5,-6-12,-6 Front:-4.5,3-12,3S West:-4.5,-6--4.5,3 East:12,-6-12,3", text);
            double area = p.FloorRects().Sum(r => (r.X1 - r.X0) * (r.Z1 - r.Z0));
            Check("5.4a: the floor rectangles cover it once", Near(area, 16.5 * 9.0, 1e-9) && p.FloorRects().Count < 12, F(area) + " " + p.FloorRects().Count);
            List<FloorRect> part = p.PartitionRuns();
            Check("5.4a: the partition stands behind the aisle opening", part.Count == 1 && part[0].X0 == 3.0 && part[0].X1 == 3.5 && part[0].Z0 == -6 && part[0].Z1 == 1.5, "");
            Simulation s = LoOwn(5480);
            LoPaint(s, FloorTool.Dining, 12.25, -5.75, 13.75, -4.25);
            List<WallRun> more = s.Floor.WallRuns();
            Check("5.4a: an L-shape gives more runs, merged", more.Count == 6 && Near(more.Where(r => r.Side == WallSide.East).Sum(r => r.Z1 - r.Z0), 9.0, 1e-9), more.Count + "");
        }

        // ------------------------------------------------------------------ a full day

        private static void CheckLotBusy()
        {
            Simulation s = LoOwn(5490);
            LoAll(s);
            LoSeat(s, 80);
            s.State.Wallet.Cash = 100000;
            s.BuyTill2();
            s.State.Staff.Schedule.ClearAll();
            for (int i = 1; i <= 5; i++) WStaff(s, "v" + i, "waiter" + i, 9, 18);
            int k = 0;
            foreach (string st in new[] { Stations.Grill, Stations.Counter, Stations.Counter2 }) WStaff(s, "c" + k++, st, 9, 18, 5, 5);
            Restock(s);
            Dictionary<int, double> idle = new Dictionary<int, double>();
            Dictionary<int, string> last = new Dictionary<int, string>();
            double worst = 0;
            int most = 0;
            RunDay(s, x =>
            {
                if (x.PendingMoment != null) x.ChooseMoment(0);
                most = Math.Max(most, x.Waiters.Count);
                foreach (Waiter w in x.Waiters)
                {
                    string now = w.Stage + " " + w.Pos.X.ToString("0.00") + " " + w.Pos.Z.ToString("0.00");
                    double t;
                    idle.TryGetValue(w.Place, out t);
                    string was;
                    last.TryGetValue(w.Place, out was);
                    // standing still with a walk to do (not waiting for the kitchen or taking an order)
                    t = was == now && w.Path.Count > 0 ? t + 1 : 0;
                    idle[w.Place] = t; last[w.Place] = now;
                    worst = Math.Max(worst, t);
                }
            });
            Check("5.4a: five waiters work a full day in the big room and nobody gets stuck", most == 5 && worst < 30 && s.Stats.TableGroups > 5 && s.Stats.GroupsGaveUp <= s.Stats.TableGroups / 4 && s.Phase == DayPhase.Midnight,
                "waiters " + most + ", longest still " + worst + " s, groups " + s.Stats.TableGroups + ", gave up " + s.Stats.GroupsGaveUp + ", served " + s.LastReport.Served);
        }

        // ------------------------------------------------------------------ speed

        private static void CheckLotSpeed()
        {
            Simulation s = LoOwn(5495);
            LoAll(s);
            // benches in rows are the densest way to reach the cap
            for (double z = -9.25; z <= 1.0 && s.State.Furniture.SeatCount < 120; z += 1.0)
                for (double x = 5.25; x <= 15.3 && s.State.Furniture.SeatCount < 120; x += 1.5)
                    s.Place(Catalog.FurnBench, x, z, 0);
            LoSeat(s, 120);
            s.State.Wallet.Cash = 100000;
            s.State.Owned.Add(Catalog.UpFryer); s.SyncMachines();
            s.BuyTill2();
            for (int i = 0; i < 2; i++) { s.BuyMachineCopy("grill"); s.BuyMachineCopy("fryer"); }
            double best = double.MaxValue;
            int seats = s.State.Furniture.SeatCount;
            for (int n = 0; n < 8; n++)
            {
                System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew();
                KitchenMap.Compute(s.State.Furniture.Items, s.Floor);
                DiningLayout d = DiningMap.Compute(s.State.Furniture.Items, s.Floor);
                for (int i = 0; i < d.ApproachX.Length; i++) d.DoorToSeat(i);
                best = Math.Min(best, w.Elapsed.TotalMilliseconds);
            }
            Check("5.4a: the paths of the largest lot with " + seats + " seats take under 20 ms", seats == 120 && best < 20.0, F(best) + " ms");
        }

        // ------------------------------------------------------------------ 180 guests (D7)

        /// <summary>A full day in your own building with 60+ seats, 5 waiters, both windows, on a busy Saturday.</summary>
        private static int LoBestDay(uint seed, string place, double priceShare, int wantSeats, out int seats)
        {
            Simulation s = LoOwn(seed, place);
            s.State.Needs.Frozen = true;   // step 5B.3: the goal was set before guests had needs
            LoAll(s);
            LoSeat(s, wantSeats);
            s.State.Wallet.Cash = 100000;
            s.State.Owned.Add(Catalog.UpFryer); s.State.Owned.Add(Catalog.UpBurger); s.State.Owned.Add(Catalog.UpLemonade); s.State.Owned.Add(Catalog.UpSign);
            s.SyncMachines();
            s.BuyTill2(); s.BuyWalkIn();
            s.BuyMachineCopy("grill"); s.BuyMachineCopy("fryer");
            seats = s.State.Furniture.SeatCount;
            string[] stations = { Stations.Grill, Stations.Counter, Stations.Fryer, Stations.Grill2, Stations.Counter2, Stations.Fryer2, "waiter1", "waiter2", "waiter3", "waiter4", "waiter5" };
            s.State.Staff.Schedule.ClearAll();
            for (int i = 0; i < stations.Length; i++) WStaff(s, "z" + i, stations[i], 7, 24, 5, 5);
            s.State.Clock.PlannedOpenMinute = 7 * 60;
            s.State.Clock.WantedCloseMinute = Balance.Time.MidnightMinute;
            s.State.RepHistory.Clear();
            for (int i = 0; i < 3; i++) s.State.RepHistory.Add(5);
            SiRun(s);
            while (!Demand.IsWeekend(s.State.Day + 1)) { CNextDay(s); SiRun(s); }
            s.State.RepHistory.Clear();
            for (int i = 0; i < 3; i++) s.State.RepHistory.Add(5);
            for (int i = 0; i < Catalog.Bands.Length; i++) s.State.Known[Catalog.Bands[i].Id] = Balance.Known.Max;
            foreach (string id in new[] { Catalog.HotDog, Catalog.Soda, Catalog.Burger, Catalog.Fries }) s.State.Stock.Receive(id, 600, 4, 600);
            foreach (string id in new[] { Catalog.HotDog, Catalog.Soda, Catalog.Burger, Catalog.Fries }) s.State.Prices.Set(id, Pricing.Fair(id) * priceShare);
            CNextDay(s);
            SiRun(s);
            return s.LastReport.Served;
        }

        private static void CheckLotBestDay()
        {
            // the best set-ups found when the goal was set (step 5.4, D7): 180 could not be reached, so it is 90% of the best day
            string[] places = { "theatre", "park", "nightlife" };
            uint[] seeds = { 5501, 5502, 5504 };
            int[] want = { 88, 64, 64 };
            int best = 0;
            string line = "";
            for (int i = 0; i < places.Length; i++)
            {
                int seats, n = LoBestDay(seeds[i], places[i], 1.0, want[i], out seats);
                best = Math.Max(best, n);
                line += places[i] + " " + n + " (" + seats + " seats) ";
            }
            Check("5.4a: a full day with 60+ seats and 5 waiters reaches the goal of " + Balance.Lot.GoalServed + " guests (90% of the best)", best >= Balance.Lot.GoalServed && Balance.Lot.GoalServed == (int)(best * 0.9 / 10) * 10, "best " + best + ": " + line);
        }
    }

    /// <summary>Checks for step 5.4b (walls, rooms, windows, paint). See docs/specs/5.4-own-building.md, E1-E8.</summary>
    internal static partial class Program
    {
        private static void CheckLot54b()
        {
            CheckWallsBlock();
            CheckWallsSealed();
            CheckWallsDoors();
            CheckWallsMoney();
            CheckWallsFurniture();
            CheckWallsWindows();
            CheckWallsRooms();
            CheckWallsLooks();
            CheckWallsPaint();
            CheckWallsPieces();
            CheckWallsSaves();
            CheckWallsSites();
            CheckWallsBusy();
            CheckWallsSpeed();
        }

        // ------------------------------------------------------------------ helpers (the starter's dining room is x 3.5 to 12, z -6 to 2.5)

        private static bool WaLine(Simulation s, WallTool t, double x0, double z0, double x1, double z1) { return s.PaintWall(t, x0, z0, x1, z1); }
        /// <summary>A door or window at a point.</summary>
        private static bool WaAt(Simulation s, WallTool t, double x, double z) { return s.PaintWall(t, x, z, x, z); }

        /// <summary>A door and then a wall all the way across the starter's dining room at z = -4.</summary>
        private static void WaBackRoom(Simulation s)
        {
            if (!WaAt(s, WallTool.Door, 8.05, -4.0) || !WaLine(s, WallTool.Wall, 3.5, -4.0, 12.0, -4.0))
                throw new Exception("back room: " + s.WallReason(WallTool.Wall, 3.5, -4.0, 12.0, -4.0));
        }

        /// <summary>The largest lot with three rooms of 4 m along the back, each with a door (the rest of the floor is the main room).</summary>
        private static void WaThreeRooms(Simulation s)
        {
            LoAll(s);
            foreach (double x in new[] { 5.55, 9.55, 13.55 }) if (!WaAt(s, WallTool.Door, x, -6.0)) throw new Exception("door " + x);
            if (!WaLine(s, WallTool.Wall, 3.5, -6.0, 16.0, -6.0)) throw new Exception("wall");
            foreach (double x in new[] { 7.5, 11.5 }) if (!WaLine(s, WallTool.Wall, x, -10.0, x, -6.0)) throw new Exception("divider " + x);
        }

        /// <summary>Put an item straight into the room (exact seat counts).</summary>
        private static PlacedItem WaPut(Simulation s, string id, double x, double z)
        {
            PlacedItem p = new PlacedItem { Uid = s.State.Furniture.NextUid++, Id = id, X = x, Z = z };
            s.State.Furniture.Items.Add(p);
            return p;
        }

        /// <summary>Does a small step from one point to another cross a blocked edge of the dining floor?</summary>
        private static bool WaCrosses(DiningLayout d, Vec2 a, Vec2 b)
        {
            if (d == null || d.Down == null) return false;
            KitchenCell p = DiningMap.CellAt(a.X, a.Z), q = DiningMap.CellAt(b.X, b.Z);
            if (!DiningMap.Inside(p.X, p.Z) || !DiningMap.Inside(q.X, q.Z) || Math.Abs(p.X - q.X) > 1 || Math.Abs(p.Z - q.Z) > 1) return false;
            bool alongX = p.X != q.X && d.Down[Math.Max(p.X, q.X), p.Z], alongZ = p.Z != q.Z && d.Across[p.X, Math.Max(p.Z, q.Z)];
            return alongX || alongZ;
        }

        /// <summary>Does the walk that is left (from here along the points) cross a blocked edge anywhere?</summary>
        private static bool WaWalkCrosses(DiningLayout d, Vec2 from, IList<Vec2> path)
        {
            for (int i = 0; i < path.Count; i++)
            {
                Vec2 a = from, to = path[i];
                for (int k = 1; k <= 40; k++)
                {
                    Vec2 b = new Vec2(from.X + (to.X - from.X) * k / 40.0, from.Z + (to.Z - from.Z) * k / 40.0);
                    if (WaCrosses(d, a, b)) return true;
                    a = b;
                }
                from = to;
            }
            return false;
        }

        private static bool WaPathsClean(DiningLayout d)
        {
            for (int i = 0; i < d.ApproachX.Length; i++)
            {
                List<Vec2> pts = DiningMap.Points(d.DoorToSeat(i));
                for (int k = 1; k < pts.Count; k++) if (WaCrosses(d, pts[k - 1], pts[k])) return false;
            }
            return true;
        }

        // ------------------------------------------------------------------ walking

        private static void CheckWallsBlock()
        {
            Simulation s = LoOwn(5600);
            int pot = s.Place("plant_pot", 10.25, -5.25, 0);
            int bench = s.Place(Catalog.FurnBench, 9.25, -5.25, 0);
            KitchenCell back = DiningMap.CellAt(3.75, -5.75);
            int straight = s.Dining.Dist[back.X, back.Z];
            WaBackRoom(s);
            DiningLayout d = s.Dining;
            int round = d.Dist[back.X, back.Z];
            List<KitchenCell> path = GridSearch.PathTo(d.Dist, d.From, back.X, back.Z);
            bool door = path.Any(c => Math.Abs(DiningMap.Middle(c).Z + 3.75) < 0.01 && Math.Abs(DiningMap.Middle(c).X - 8.0) < 0.3);
            Check("5.4b: a wall blocks and the door opens: the way to the back goes through the door", pot > 0 && bench > 0 && round > straight && door && WaPathsClean(d) && d.Bad == 0, straight + " -> " + round);
            Check("5.4b: walls, a half wall or a door alone switch real paths on", s.Floor.HasBarriers && s.PathsOn && !LoOwn(5601).PathsOn, "");

            Simulation b = LoOwn(5602);
            b.State.Wallet.Cash = 100000;
            int front = b.Place(Catalog.FurnBench, 10.25, -4.25, 0);   // its front edge is the line the wall goes on
            Check("5.4b: a seat is approached from its own side of the wall: a wall right in front of a bench is refused",
                front > 0 && WaAt(b, WallTool.Door, 8.05, -4.0) && b.WallReason(WallTool.Wall, 3.5, -4.0, 12.0, -4.0) == FloorPlan.GuestText && !WaLine(b, WallTool.Wall, 3.5, -4.0, 12.0, -4.0), b.WallReason(WallTool.Wall, 3.5, -4.0, 12.0, -4.0));
        }

        private static void CheckWallsSealed()
        {
            Simulation s = LoOwn(5603);
            double cash = s.Cash;
            string why = s.WallReason(WallTool.Wall, 3.5, -4.0, 12.0, -4.0);
            Check("5.4b: a sealed room is refused", why == "That closes off a room. Put a door in first." && !WaLine(s, WallTool.Wall, 3.5, -4.0, 12.0, -4.0) && s.Cash == cash && !s.Floor.HasBarriers, why);
            Check("5.4b: ...also with half walls", s.WallReason(WallTool.Half, 3.5, -4.0, 12.0, -4.0) == FloorPlan.ClosedOffText, "");

            // an annex to the east with a wall in front of it: only its near end is open
            LoPaint(s, FloorTool.Dining, 12.25, -5.75, 12.75, -2.25);
            WaLine(s, WallTool.Wall, 12.0, -6.0, 12.0, -3.0);
            FloorPreview cut = s.PreviewFloor(FloorTool.Remove, 12.25, -2.25, 12.75, -2.25);
            string shut = s.PaintFloorReason(FloorTool.Remove, 12.25, -2.75, 12.75, -2.25);
            Check("5.4b: a floor change cannot close a room off either", cut.Reason == null && cut.Dropped == 0 && shut == FloorPlan.ClosedOffText, cut.Reason + " / " + shut);
            WaLine(s, WallTool.Wall, 12.0, -3.0, 12.0, -2.5);
            string last = s.PaintFloorReason(FloorTool.Remove, 12.25, -2.25, 12.75, -2.25);
            Check("5.4b: ...the last way in can be neither walled nor taken away", s.WallReason(WallTool.Wall, 12.0, -2.5, 12.0, -2.0) == FloorPlan.ClosedOffText && last == FloorPlan.ClosedOffText, last);
            s.PaintFloor(FloorTool.Dining, 12.25, -1.75, 12.75, -1.75);
            Check("5.4b: ...a second way in by new floor lets the first be walled", WaLine(s, WallTool.Wall, 12.0, -2.5, 12.0, -2.0), s.WallReason(WallTool.Wall, 12.0, -2.5, 12.0, -2.0));
            string gone = s.PaintFloorReason(FloorTool.Remove, 12.25, -1.75, 12.75, -1.75);
            Check("5.4b: ...and then taking that floor away is refused", gone == FloorPlan.ClosedOffText, gone);
            FloorPreview all = s.PreviewFloor(FloorTool.Remove, 12.25, -5.75, 12.75, -1.75);
            Check("5.4b: taking the whole annex away takes its walls, half back", all.Reason == null && all.Dropped == 8 && all.PriceText.EndsWith("(8 wall pieces go)") && Near(all.Cost, -40 - all.Cells.Sum(c => c.Refund), 1e-9), all.Reason + " " + all.PriceText);
        }

        // ------------------------------------------------------------------ doors and tools

        private static void CheckWallsDoors()
        {
            Simulation s = LoOwn(5604);
            double cash = s.Cash;
            bool ok = WaAt(s, WallTool.Door, 8.05, -4.0);
            Check("5.4b: a door may stand in a gap: two edges, $60", ok && Near(cash - s.Cash, 60, 1e-9) && s.Floor.Across[8, 12] == EdgeKind.Door && s.Floor.Across[9, 12] == EdgeKind.Door2, "");
            WallPreview same = s.PreviewWall(WallTool.Door, 8.05, -4.0, 8.05, -4.0);
            Check("5.4b: a door where one stands changes nothing", same.Count == 0 && same.Reason == null && !WaAt(s, WallTool.Door, 8.05, -4.0), same.Reason);
            WallPreview wall = s.PreviewWall(WallTool.Wall, 3.5, -4.0, 12.0, -4.0);
            Check("5.4b: a wall drag leaves the door alone", wall.Count == 15 && wall.Cost == 150 && wall.PriceText == "15 edges, $150", wall.PriceText);
            WaLine(s, WallTool.Wall, 3.5, -4.0, 12.0, -4.0);
            WallPreview prefer = s.PreviewWall(WallTool.Door, 10.3, -3.7, 10.3, -3.7);
            Check("5.4b: a door prefers a pair that is wall, and replaces it", prefer.Count == 2 && prefer.Cost == 50 && prefer.Edges.All(e => e.Z0 == -4.0 && e.Z1 == -4.0) && prefer.PriceText == "Door, $50", prefer.PriceText);
            double before = s.Cash;
            WallPreview half = s.PreviewWall(WallTool.Remove, 7.75, -4.0, 7.75, -4.0);
            Check("5.4b: taking one half of a door takes both, $30 back", half.Count == 2 && WaLine(s, WallTool.Remove, 7.75, -4.0, 7.75, -4.0) && Near(s.Cash - before, 30, 1e-9) && s.Floor.Across[8, 12] == EdgeKind.None && s.Floor.Across[9, 12] == EdgeKind.None, half.Count + " " + F(s.Cash - before));

            Check("5.4b: inside walls go on the dining floor", s.WallReason(WallTool.Wall, -2.0, -4.0, 0.0, -4.0) == "Inside walls go on the dining floor.", "");
            Check("5.4b: the entrance stays free", s.WallReason(WallTool.Wall, 4.5, 2.0, 4.5, 2.5) == "Keep the entrance free." && s.WallReason(WallTool.Half, 3.5, 1.5, 5.5, 1.5) == null, s.WallReason(WallTool.Wall, 4.5, 2.0, 4.5, 2.5));
            WallPreview outside = s.PreviewWall(WallTool.Wall, 6.0, -6.0, 10.0, -6.0);
            Check("5.4b: an outside edge is skipped", outside.Count == 0 && outside.Reason == null, outside.Reason);
            Check("5.4b: a door needs two dining cells", s.WallReason(WallTool.Door, 0.0, -4.0, 0.0, -4.0) == "A door goes between two dining cells.", "");
        }

        private static void CheckWallsMoney()
        {
            Simulation s = LoOwn(5605);
            double cash = s.Cash, prop = s.State.Ledger.Property, profit = s.ProfitToday, sale = s.SellLotMoney("park");
            WaLine(s, WallTool.Wall, 8.0, -5.0, 10.0, -5.0);
            Check("5.4b: 4 edges of wall are $40, property and not profit", Near(cash - s.Cash, 40, 1e-9) && Near(s.State.Ledger.Property - prop, 40, 1e-9) && Near(s.ProfitToday, profit, 1e-9), F(cash - s.Cash));
            WaLine(s, WallTool.Half, 8.0, -5.0, 10.0, -5.0);
            Check("5.4b: half wall over wall: $8 less half of $10 an edge", Near(cash - s.Cash, 52, 1e-9) && s.Floor.Across[9, 10] == EdgeKind.Half && s.Floor.PaidWalls() == 32, F(cash - s.Cash));
            WallPreview again = s.PreviewWall(WallTool.Half, 8.0, -5.0, 10.0, -5.0);
            Check("5.4b: the same kind again is free and nothing", again.Count == 0 && again.Cost == 0 && again.Reason == null, "");
            WaLine(s, WallTool.Wall, 8.0, -5.0, 10.0, -5.0);
            Check("5.4b: wall over half wall: $10 less half of $8", Near(cash - s.Cash, 76, 1e-9), F(cash - s.Cash));
            Check("5.4b: selling the lot gives half the walls back", Near(s.SellLotMoney("park") - sale, 20, 1e-9), F(s.SellLotMoney("park") - sale));
            WaLine(s, WallTool.Remove, 8.0, -5.0, 9.0, -5.0);
            Check("5.4b: removing gives half back", Near(cash - s.Cash, 66, 1e-9), F(cash - s.Cash));
            double now = s.Cash;
            bool undo = s.Undo() && s.Undo() && s.Undo() && s.Undo();
            Check("5.4b: undo takes walls back and the money", undo && !s.Floor.HasBarriers && Near(s.Cash, cash, 1e-9) && Near(s.State.Ledger.Property, prop, 1e-9), F(s.Cash - cash));
            bool redo = s.Redo() && s.Redo() && s.Redo() && s.Redo();
            Check("5.4b: redo builds them again", redo && Near(s.Cash, now, 1e-9) && s.Floor.PaidWalls() == 20, F(s.Cash - now));
            s.State.Wallet.Cash = 15;
            Check("5.4b: not enough cash", s.WallReason(WallTool.Wall, 4.0, -5.0, 6.0, -5.0) == "You need $40.", s.WallReason(WallTool.Wall, 4.0, -5.0, 6.0, -5.0));
            Simulation r = LoRented(5606);
            Check("5.4b: no walls in a rented place", r.WallReason(WallTool.Wall, 8.0, -5.0, 10.0, -5.0) == Simulation.BuildLockedText && r.Rooms.Count == 0 && !r.SetPaint(""), "");
        }

        private static void CheckWallsFurniture()
        {
            Simulation s = LoOwn(5607);
            double cash = s.Cash;
            WallPreview through = s.PreviewWall(WallTool.Wall, 3.5, -1.5, 12.0, -1.5);
            Check("5.4b: a wall cannot go through furniture (shown red)", through.Reason == FloorPlan.StandingText && through.Refused.Count > 0 && !WaLine(s, WallTool.Wall, 3.5, -1.5, 12.0, -1.5) && s.Cash == cash, through.Reason + " " + through.Refused.Count);
            WaLine(s, WallTool.Wall, 8.0, -5.0, 10.0, -5.0);
            string why = s.PlaceBlockReason(Catalog.FurnTableSquare, 9.0, -5.0, 0);
            Check("5.4b: furniture cannot be put across a wall", why == "A wall is in the way." && s.Place(Catalog.FurnTableSquare, 9.0, -5.0, 0) == 0, why);
            int table = s.Place(Catalog.FurnTableSquare, 9.0, -3.5, 0);
            string move = s.MoveBlockReason(table, 9.0, -5.0);
            Check("5.4b: ...beside it is fine, and it cannot be moved across", table > 0 && move == FloorPlan.WallInWayText, table + " " + move + " " + s.PlaceBlockReason(Catalog.FurnTableSquare, 9.0, -3.5, 0));
        }

        // ------------------------------------------------------------------ windows

        private static void CheckWallsWindows()
        {
            Simulation s = LoOwn(5608);
            double cozy = s.CozyPoints, cash = s.Cash;
            Check("5.4b: windows go in outside walls only", s.WallReason(WallTool.Window, 8.0, -2.0, 8.0, -2.0) == "A window goes in an outside wall of the dining room."
                && s.WallReason(WallTool.Window, 3.5, -3.0, 3.5, -3.0) == FloorPlan.WindowPlaceText, s.WallReason(WallTool.Window, 3.5, -3.0, 3.5, -3.0));
            Check("5.4b: not in the front", s.WallReason(WallTool.Window, 8.0, 2.5, 8.0, 2.5) == "The front is already all windows.", s.WallReason(WallTool.Window, 8.0, 2.5, 8.0, 2.5));
            Check("5.4b: a window is $40 and half a cozy point", WaAt(s, WallTool.Window, 12.0, -3.0) && Near(cash - s.Cash, 40, 1e-9) && Near(s.CozyPoints - cozy, 0.5, 1e-9) && !s.Floor.HasBarriers, F(s.CozyPoints - cozy));
            FloorPreview grow = s.PreviewFloor(FloorTool.Dining, 12.25, -3.75, 12.75, -2.25);
            Check("5.4b: floor that grows past a window takes it, half back", grow.Reason == null && grow.Dropped == 1 && Near(grow.Cost, grow.Cells.Count * 15 - 20, 1e-9) && grow.PriceText.EndsWith("(1 wall piece goes)"), grow.PriceText);
            cash = s.Cash;
            s.PaintFloor(FloorTool.Dining, 12.25, -3.75, 12.75, -2.25);
            Check("5.4b: ...and undo brings it back", s.Floor.Windows == 0 && s.Undo() && s.Floor.Windows == 1 && Near(s.Cash, cash, 1e-9), s.Floor.Windows + "");
            for (int i = 0; i < 7; i++) WaAt(s, WallTool.Window, 4.0 + i, -6.0);
            Check("5.4b: more windows may be placed, only 6 count for cozy", s.Floor.Windows == 8 && Near(s.CozyPoints - cozy, 3.0, 1e-9) && Near(s.State.Furniture.CozyPointsFor(null) - cozy, 3.0, 1e-9), s.Floor.Windows + " " + F(s.CozyPoints - cozy));
            double before = s.Cash;
            Check("5.4b: removing a window removes both halves, $20 back", WaLine(s, WallTool.Remove, 4.25, -6.0, 4.25, -6.0) && s.Floor.Windows == 7 && Near(s.Cash - before, 20, 1e-9), F(s.Cash - before));
        }

        // ------------------------------------------------------------------ rooms

        private static void CheckWallsRooms()
        {
            Simulation h = LoOwn(5609);
            WaLine(h, WallTool.Half, 3.5, -4.0, 10.0, -4.0);
            KitchenCell behind = DiningMap.CellAt(3.75, -4.25), beside = DiningMap.CellAt(3.75, -3.75);
            Check("5.4b: a half wall blocks the way but does not make a room", h.Floor.HasBarriers && h.Rooms.Count == 1 && h.Dining.Dist[behind.X, behind.Z] > h.Dining.Dist[beside.X, beside.Z] + 10, h.Rooms.Count + " " + h.Dining.Dist[behind.X, behind.Z]);

            Simulation s = LoOwn(5610);
            WaThreeRooms(s);
            IReadOnlyList<DiningRoom> r = s.Rooms;
            Check("5.4b: the rooms are found, the main room first, then by z and x", r.Count == 4 && r[0].Name == "Dining room" && r[1].Name == "Room 2" && r[3].Name == "Room 4"
                && r[1].Cells.Count == 64 && r[2].Cells.Count == 64 && r[3].Cells.Count == 72 && r.All(x => x.HasDoor)
                && s.Floor.RoomAt(5, -8).Index == 1 && s.Floor.RoomAt(9, -8).Index == 2 && s.Floor.RoomAt(14, -8).Index == 3 && s.Floor.RoomAt(8, 0).Index == 0 && s.Floor.RoomAt(0, 0) == null,
                r.Count + " " + string.Join(",", r.Select(x => x.Cells.Count)));

            // exact seat counts: a ramen bar is 3, a bench 2
            WaPut(s, Catalog.FurnRamenBar, 5.0, -8.5);
            s.RefreshSeats();
            Check("5.4b: 3 seats are not a private room", !s.RoomIsPrivate(1) && s.RoomPrivateText(1) == "Needs 4 to 20 seats" && s.RoomPrivateText(0) == "", s.RoomSeats(1) + "");
            for (int i = 0; i < 2; i++) WaPut(s, Catalog.FurnBench, 8.25 + i * 1.5, -9.25);
            for (int i = 0; i < 10; i++) WaPut(s, Catalog.FurnBench, 12.25 + (i % 2) * 1.5, -9.75 + (i / 2) * 0.5);
            s.RefreshSeats();
            Check("5.4b: 4 and 20 seats are private rooms", s.RoomSeats(2) == 4 && s.RoomIsPrivate(2) && s.RoomSeats(3) == 20 && s.RoomIsPrivate(3) && s.RoomPrivateText(3) == "Private +0.1", s.RoomSeats(2) + " " + s.RoomSeats(3));
            PlacedItem extra = WaPut(s, Catalog.FurnRamenBar, 13.0, -7.0);
            s.State.Furniture.Items.Remove(s.State.Furniture.Items.First(p => p.Id == Catalog.FurnBench && p.X > 11.5));
            s.RefreshSeats();
            Check("5.4b: 21 seats are not", s.RoomSeats(3) == 21 && !s.RoomIsPrivate(3), s.RoomSeats(3) + "");
            s.State.Furniture.Items.Remove(extra);
            WaPut(s, Catalog.FurnBench, 5.25, -7.25);
            s.RefreshSeats();
            Check("5.4b: at most two private rooms count: most seats first, then list order",
                s.RoomSeats(1) == 5 && s.RoomIsPrivate(3) && s.RoomIsPrivate(1) && !s.RoomIsPrivate(2) && s.RoomPrivateText(2) == "Only 2 private rooms count",
                s.RoomSeats(1) + " " + s.RoomSeats(2) + " " + s.RoomSeats(3));
            int seats = s.State.Furniture.SeatCount, private_ = Enumerable.Range(0, seats).Count(i => s.SeatIsPrivate(i));
            Check("5.4b: the seats of those two rooms are marked", private_ == s.RoomSeats(1) + s.RoomSeats(3), private_ + "");
        }

        private static void CheckWallsLooks()
        {
            Simulation s = LoOwn(5611);
            s.State.Style.Owned.Add("r_wood");
            double cash = s.Cash;
            Check("5.4b: a name is trimmed, without control characters, at most 20 long", s.RenameRoom(0, "  Garden\n room and very much more ") && s.Rooms[0].Name == "Garden room and very" && s.RenameRoom(0, "Garden room"), s.Rooms[0].Name);
            WaBackRoom(s);
            Check("5.4b: a new room has the default name", s.Rooms.Count == 2 && s.Rooms[0].Name == "Garden room" && s.Rooms[1].Name == "Room 2", "");
            string locked = s.RoomStyleReason(1, "r_moody");
            Check("5.4b: a room takes a dining room style you own, free and with no undo step", locked == "Buy it in Build, Style first." && !s.SetRoomStyle(1, "r_moody") && !s.SetRoomStyle(1, "a_fresh")
                && s.SetRoomStyle(1, "r_wood", 1) && s.Rooms[1].StyleId == "r_wood" && s.Rooms[1].StyleColor == 1 && s.Rooms[0].StyleId == "" && s.UndoText == "building walls", locked);
            s.RenameRoom(1, "Snug");
            Check("5.4b: looks cost nothing but the walls", Near(cash - s.Cash, 210, 1e-9), F(cash - s.Cash));
            Check("5.4b: floor names follow the rooms", s.Floor.FloorRects().Where(f => f.Part == FloorPart.Dining).Select(f => f.Room).Distinct().OrderBy(x => x).SequenceEqual(new[] { 0, 1 }), "");
            // merge: take the walls and the door away
            WaLine(s, WallTool.Remove, 3.5, -4.0, 12.0, -4.0);
            Check("5.4b: merged rooms keep the main room's look", s.Rooms.Count == 1 && s.Rooms[0].Name == "Garden room" && s.Rooms[0].StyleId == "", s.Rooms.Count + " " + s.Rooms[0].Name);
            s.RenameRoom(0, "Hall");
            Check("5.4b: undo keeps the looks of now and gives the split room its old one", s.Undo() && s.Rooms.Count == 2 && s.Rooms[0].Name == "Hall" && s.Rooms[1].Name == "Snug" && s.Rooms[1].StyleId == "r_wood", string.Join(",", s.Rooms.Select(x => x.Name)));
            Check("5.4b: redo merges again", s.Redo() && s.Rooms.Count == 1 && s.Rooms[0].Name == "Hall", "");
            Check("5.4b: an empty name is the default again", s.RenameRoom(0, "  ") && s.Rooms[0].Name == "Dining room" && !s.RenameRoom(1, "x"), s.Rooms[0].Name);

            // the look follows its room when its first cell loses the floor
            Simulation a = LoOwn(5612);
            WaBackRoom(a);
            a.RenameRoom(1, "Snug");
            Check("5.4b: a room that loses its anchor cell keeps its look", a.PaintFloor(FloorTool.Remove, 3.75, -5.75, 4.75, -5.75) && a.Rooms.Count == 2 && a.Rooms[1].Name == "Snug", a.Rooms.Count + " " + a.Rooms[a.Rooms.Count - 1].Name);
        }

        private static void CheckWallsPaint()
        {
            Simulation r = LoRented(5613);
            Check("5.4b: paint needs a building you own", r.StyleBlockReason("p_brick") == "Needs a building you own." && !r.BuyStyle("p_brick"), r.StyleBlockReason("p_brick"));
            Simulation s = LoOwn(5614);
            double cash = s.Cash;
            Check("5.4b: six outside paints at $150", StyleCatalog.All.Count(i => i.Kind == StyleKinds.Paint && i.Price == 150) == 6, "");
            Check("5.4b: paint is bought once and picked per building", !s.SetPaint("p_sage") && s.BuyStyle("p_sage") && Near(cash - s.Cash, 150, 1e-9) && s.Floor.PaintId == ""
                && s.SetStyle("p_sage", 0) && s.Floor.PaintId == "p_sage" && !s.SetPaint("r_street") && s.SetPaint("") && s.Floor.PaintId == "" && s.SetPaint("p_sage"), s.Floor.PaintId);
            WaLine(s, WallTool.Wall, 8.0, -5.0, 10.0, -5.0);
            s.SetPaint("");
            Check("5.4b: undo leaves the paint as it is now", s.Undo() && s.Floor.PaintId == "", s.Floor.PaintId);
        }

        // ------------------------------------------------------------------ drawing

        private static string WaRuns(IEnumerable<WallPiece> l)
        {
            // glue the pieces that touch on one side back together
            List<string> o = new List<string>();
            foreach (IGrouping<string, WallPiece> g in l.GroupBy(p => p.Side + " " + (p.Side == WallSide.West || p.Side == WallSide.East ? p.X0 : p.Z0)))
            {
                double from = double.NaN, to = 0;
                foreach (WallPiece p in g)
                {
                    bool down = p.Side == WallSide.West || p.Side == WallSide.East;
                    double a = down ? p.Z0 : p.X0, b = down ? p.Z1 : p.X1;
                    if (!double.IsNaN(from) && Math.Abs(a - to) > 1e-9) { o.Add(g.Key + ":" + from + "-" + to); from = double.NaN; }
                    if (double.IsNaN(from)) from = a;
                    to = b;
                }
                o.Add(g.Key + ":" + from + "-" + to);
            }
            o.Sort(StringComparer.Ordinal);
            return string.Join(" ", o);
        }

        private static void CheckWallsPieces()
        {
            Simulation s = LoOwn(5615);
            LoPaint(s, FloorTool.Dining, 12.25, -5.75, 13.75, -4.25);
            LoPaint(s, FloorTool.Kitchen, -5.75, -5.75, -4.75, 1.75);
            string runs = string.Join(" ", s.Floor.WallRuns().Select(p => { bool down = p.Side == WallSide.West || p.Side == WallSide.East; return p.Side + " " + (down ? p.X0 : p.Z0) + ":" + (down ? p.Z0 : p.X0) + "-" + (down ? p.Z1 : p.X1); }).OrderBy(x => x, StringComparer.Ordinal));
            List<WallPiece> l = s.Floor.WallPieces();
            Check("5.4b: without walls the pieces are the outside runs, cut only between rooms and other floor", l.All(p => !p.Inside && p.Kind == EdgeKind.Wall) && WaRuns(l) == runs, WaRuns(l) + " / " + runs);
            WaBackRoom(s);
            WaAt(s, WallTool.Window, 7.0, -6.0);
            WaAt(s, WallTool.Window, 8.0, -6.0);
            l = s.Floor.WallPieces();
            List<WallPiece> inside = l.Where(p => p.Inside).ToList();
            Check("5.4b: inside pieces: two walls and one door, with a room on each side", inside.Count == 3 && inside.Count(p => p.Kind == EdgeKind.Door && p.X1 - p.X0 == 1.0) == 1 && inside.Count(p => p.Kind == EdgeKind.Wall) == 2 && inside.All(p => p.Z0 == -4.0 && p.RoomA == 1 && p.RoomB == 0), string.Join(" ", inside.Select(p => p.Kind + " " + p.X0 + "-" + p.X1 + " " + p.RoomA + p.RoomB)));
            Check("5.4b: two windows side by side are two pieces of the outside wall", l.Count(p => p.Kind == EdgeKind.Window && p.Side == WallSide.Back && p.X1 - p.X0 == 1.0 && p.RoomA == 1 && p.RoomB == -1) == 2 && WaRuns(l.Where(p => !p.Inside)) == runs, "");
        }

        // ------------------------------------------------------------------ save

        private static void CheckWallsSaves()
        {
            Simulation s = LoOwn(5616);
            string plain = SiNow(s);
            Check("5.4b: an own building without walls, names or paint saves as before", !plain.Contains("\"down\"") && !plain.Contains("\"across\"") && !plain.Contains("\"rooms\"") && !plain.Contains("\"paint\""), "");
            s.State.Style.Owned.Add("r_wood"); s.State.Style.Owned.Add("p_sky");
            WaBackRoom(s);
            WaAt(s, WallTool.Window, 12.0, -3.0);
            WaLine(s, WallTool.Half, 8.0, -1.0, 10.0, -1.0);
            s.RenameRoom(1, "Snug"); s.SetRoomStyle(1, "r_wood", 2); s.SetPaint("p_sky");
            string json = SiNow(s);
            Simulation l = SiLoad(json);
            Check("5.4b: save round trip keeps walls, windows, rooms and paint", l.Floor.PaidWalls() == s.Floor.PaidWalls() && l.Floor.Windows == 1 && l.Rooms.Count == 2 && l.Rooms[1].Name == "Snug" && l.Rooms[1].StyleId == "r_wood" && l.Rooms[1].StyleColor == 2 && l.Floor.PaintId == "p_sky" && SiNow(l) == json, l.Floor.PaidWalls() + " " + s.Floor.PaidWalls());

            Func<Action<JObject>, Simulation> broken = change =>
            {
                JObject root = JObject.Parse(json);
                change(root);
                return SiLoad(root.ToString());
            };
            Func<JObject, JObject> lot = root => (JObject)root["state"]["city"]["lot"];
            Action<JObject, int, int, char> digit = null;
            digit = (root, row, col, c) => { char[] a = ((string)lot(root)["across"][row]).ToCharArray(); a[col] = c; lot(root)["across"][row] = new string(a); };
            Simulation shortRows = broken(o => ((JArray)lot(o)["down"]).RemoveAt(0)), silly = broken(o => digit(o, 3, 3, '9'));
            Check("5.4b: rows of the wrong size or an unknown digit drop every piece, no money", shortRows.Floor.PaidWalls() == 0 && silly.Floor.PaidWalls() == 0 && silly.Floor.Windows == 0 && Near(silly.Cash, l.Cash, 1e-9) && silly.Floor.PaintId == "p_sky", "");
            Simulation lone = broken(o => digit(o, 12, 9, '0'));   // the second half of the door
            Check("5.4b: half a door is dropped", lone.Floor.PaidWalls() == l.Floor.PaidWalls() - 60 && lone.Floor.Open(), lone.Floor.PaidWalls() + "");
            Simulation sealed_ = broken(o => { digit(o, 12, 8, '1'); digit(o, 12, 9, '1'); });
            Check("5.4b: a closed off room drops all inside pieces (windows stay)", !sealed_.Floor.HasBarriers && sealed_.Floor.Windows == 1 && sealed_.Rooms.Count == 1, sealed_.Floor.PaidWalls() + "");
            Simulation stray = broken(o => digit(o, 2, 20, '1'));   // a wall with no floor on either side
            Check("5.4b: a stray wall is dropped", stray.Floor.PaidWalls() == l.Floor.PaidWalls(), stray.Floor.PaidWalls() + "");
            Simulation names = broken(o => { lot(o)["rooms"][0]["style"] = "r_moody"; lot(o)["paint"] = "p_cream"; ((JArray)lot(o)["rooms"]).Add(JObject.FromObject(new { x = 20, z = 1, name = "Nowhere" })); });
            Check("5.4b: a style or paint you do not own is the default; a name off the floor goes", names.Rooms[1].StyleId == "" && names.Rooms[1].Name == "Snug" && names.Floor.PaintId == "" && !SiNow(names).Contains("Nowhere"), names.Rooms[1].StyleId);
            Simulation across = broken(o => ((JArray)o["state"]["furniture"]["items"]).Add(JObject.FromObject(new { uid = 9000, id = Catalog.FurnTableSquare, x = 7.0, z = -4.0, paid = 90.0, area = "resto_park" })));
            List<string> notices = new List<string>();
            across.Events.Notice += n => notices.Add(n);
            across.Tick(0.1);
            Check("5.4b: furniture across a wall is paid back on load", across.State.Furniture.ByUid(9000) == null && Near(across.Cash, l.Cash + 90, 1e-9) && notices.Any(n => n.Contains("$90")), F(across.Cash - l.Cash) + " " + string.Join(" | ", notices));
        }

        private static void CheckWallsSites()
        {
            Simulation s = LoOwn(5617);
            s.State.Style.Owned.Add("p_sky");
            WaBackRoom(s);
            s.RenameRoom(1, "Snug"); s.SetPaint("p_sky");
            double walls = s.Floor.PaidWalls();
            SiPerson(s, "p1", 6, true);
            SiHistory(s);
            SiRun(s);
            s.State.Wallet.Cash = 100000;
            bool away = s.RentRestaurant("office", false);
            Site park = s.State.Sites.Find("park");
            Check("5.4b: parking keeps walls, names and paint", away && park != null && park.Plan.PaidWalls() == walls && park.Plan.PaintId == "p_sky" && park.Plan.Rooms()[1].Name == "Snug", s.City.Here);
            CNextDay(s);
            Simulation back = SiLoad(SiJson(s.MorningSnapshot));
            Site saved = back.State.Sites.Find("park");
            Check("5.4b: ...through a save too", saved != null && saved.Plan.PaidWalls() == walls && saved.Plan.PaintId == "p_sky" && saved.Plan.Rooms()[1].Name == "Snug", "");
            SiRun(back);
            back.State.Sites.MovedTonight = false;
            bool ok = back.SwitchTo("park");
            Check("5.4b: ...and they are there when you come back", ok && back.City.Here == "park" && back.Floor.PaidWalls() == walls && back.Rooms.Count == 2 && back.Rooms[1].Name == "Snug" && back.Dining.Down != null, back.City.Here);
        }

        // ------------------------------------------------------------------ a full day

        private static void CheckWallsBusy()
        {
            Simulation s = LoOwn(5618);
            WaThreeRooms(s);
            s.State.Wallet.Cash = 100000;
            // two tables in each back room, the rest in the main room
            foreach (double x in new[] { 5.5, 9.5, 14.0 }) if (s.Place(Catalog.FurnTableSquare, x, -8.5, 0) == 0) throw new Exception("table " + x);
            for (double z = -4.0; z <= 1.01; z += 2.5)
                for (double x = 5.0; x <= 15.01; x += 2.5) s.Place(Catalog.FurnTableSquare, x, z, 0);
            LoSeat(s, 76);
            s.State.Wallet.Cash = 100000;
            s.BuyTill2();
            s.State.Staff.Schedule.ClearAll();
            for (int i = 1; i <= 5; i++) WStaff(s, "v" + i, "waiter" + i, 9, 18);
            int k = 0;
            foreach (string st in new[] { Stations.Grill, Stations.Counter, Stations.Counter2 }) WStaff(s, "c" + k++, st, 9, 18, 5, 5);
            Restock(s);
            int privateSeats = Enumerable.Range(0, s.State.Furniture.SeatCount).Count(i => s.SeatIsPrivate(i));
            Dictionary<object, Vec2> was = new Dictionary<object, Vec2>();
            Dictionary<int, double> idle = new Dictionary<int, double>();
            HashSet<Guest> inPrivate = new HashSet<Guest>();
            int crossed = 0, most = 0, backServed = 0;
            double worst = 0;
            Guest rated = null;
            RunDay(s, x =>
            {
                if (x.PendingMoment != null) x.ChooseMoment(0);
                most = Math.Max(most, x.Waiters.Count);
                foreach (Waiter w in x.Waiters)
                {
                    Vec2 p;
                    bool still = was.TryGetValue(w, out p) && Math.Abs(p.X - w.Pos.X) + Math.Abs(p.Z - w.Pos.Z) < 1e-6;
                    if (WaWalkCrosses(x.Dining, w.Pos, w.Path)) crossed++;
                    double t;
                    idle.TryGetValue(w.Place, out t);
                    t = still && w.Path.Count > 0 ? t + 1 : 0;
                    idle[w.Place] = t; worst = Math.Max(worst, t);
                    if (w.Pos.Z < -6.0 && w.Pos.X > 3.5) backServed++;
                    was[w] = w.Pos;
                }
                foreach (Guest g in x.GuestList)
                {
                    if (WaWalkCrosses(x.Dining, g.Pos, g.Path)) crossed++;
                    if (g.PrivateSeat) { inPrivate.Add(g); if (rated == null && g.Order != null && g.Regular == null && !g.IsCritic) rated = g; }
                }
            });
            Check("5.4b: walls, three rooms and five waiters: a full day, nobody stuck, the back rooms are served", most == 5 && worst < 30 && backServed > 0 && s.Stats.TableGroups > 5 && s.Stats.GroupsGaveUp <= s.Stats.TableGroups / 4 && s.Phase == DayPhase.Midnight,
                "waiters " + most + ", longest still " + worst + ", back " + backServed + ", groups " + s.Stats.TableGroups + ", gave up " + s.Stats.GroupsGaveUp + ", served " + s.LastReport.Served);
            Check("5.4b: no guest or waiter step crosses a blocked edge", crossed == 0 && WaPathsClean(s.Dining), crossed + "");
            Check("5.4b: guests sit in the private rooms", privateSeats > 0 && inPrivate.Count > 0, privateSeats + " seats, " + inPrivate.Count + " guests");
            // the rating bonus: the same visit and the same dice, with and without the private seat
            int better = 0, worse = 0;
            for (int i = 0; rated != null && i < 400; i++)
            {
                uint dice = s.State.Rng.State;
                rated.Waited = 0; rated.Quality = i * 0.01; rated.PrivateSeat = false; rated.Rated = false; s.Ai.Rate(rated);
                int without = rated.RatingGiven;
                s.State.Rng.State = dice;
                rated.PrivateSeat = true; rated.Rated = false; s.Ai.Rate(rated);
                if (rated.RatingGiven > without) better++;
                if (rated.RatingGiven < without) worse++;
            }
            Check("5.4b: the +0.1 of a private room reaches the guest's rating", better > 0 && worse == 0, better + " better, " + worse + " worse, " + (rated == null ? "no guest" : rated.RatingGiven + " stars"));
        }

        // ------------------------------------------------------------------ speed

        private static void CheckWallsSpeed()
        {
            Simulation s = LoOwn(5619);
            WaThreeRooms(s);
            s.State.Wallet.Cash = 100000;
            for (double z = -9.25; z <= 1.0 && s.State.Furniture.SeatCount < 120; z += 1.0)
                for (double x = 5.25; x <= 15.3 && s.State.Furniture.SeatCount < 120; x += 1.5)
                    s.Place(Catalog.FurnBench, x, z, 0);
            LoSeat(s, 120);
            s.State.Wallet.Cash = 100000;
            s.State.Owned.Add(Catalog.UpFryer); s.SyncMachines();
            s.BuyTill2();
            for (int i = 0; i < 2; i++) { s.BuyMachineCopy("grill"); s.BuyMachineCopy("fryer"); }
            double best = double.MaxValue;
            int seats = s.State.Furniture.SeatCount;
            for (int n = 0; n < 8; n++)
            {
                FloorPlan plan = s.Floor.Copy();   // nothing cached
                System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew();
                KitchenMap.Compute(s.State.Furniture.Items, plan);
                DiningLayout d = DiningMap.Compute(s.State.Furniture.Items, plan);
                for (int i = 0; i < d.ApproachX.Length; i++) d.DoorToSeat(i);
                plan.Open(); plan.Rooms();
                best = Math.Min(best, w.Elapsed.TotalMilliseconds);
            }
            Check("5.4b: the paths of the largest lot with " + seats + " seats and walls take under 20 ms", seats == 120 && s.Floor.HasBarriers && best < 20.0, seats + " seats, " + F(best) + " ms");
        }
    }
}
