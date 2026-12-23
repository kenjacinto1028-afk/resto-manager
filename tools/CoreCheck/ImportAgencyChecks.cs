using System;
using System.Collections.Generic;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for step 5.2 (specialty importer, hiring agency, one-day temps). See docs/specs/5.2-importer-agency.md sections 5 and 7.</summary>
    internal static partial class Program
    {
        private static void CheckImportAgency()
        {
            CheckImportUnlock();
            CheckImportOrders();
            CheckImportCraftSoda();
            CheckImportRating();
            CheckAgencyApplicants();
            CheckTempBooking();
            CheckTempDay();
            CheckTempCover();
            CheckTempBlocked();
            CheckTempSaves();
            CheckImportUnused();
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>A restaurant with Chapter 5 done, both import recipes owned and every shelf full.</summary>
        private static Simulation IaResto(uint seed, bool recipes = true)
        {
            Simulation s = IResto(seed);
            s.State.ChaptersCompleted = 5;
            s.BuyUpgrade("burger");
            if (recipes) { s.BuyUpgrade(Catalog.UpWagyu); s.BuyUpgrade(Catalog.UpCraftSoda); }
            IaStock(s);
            return s;
        }

        private static void IaStock(Simulation s)
        {
            ISupplies(s, 100000);
            s.State.Stock.Receive(Catalog.Burger, 100000, 3, 100);
            s.State.Stock.Receive(Catalog.HotDog, 100000, 3, 100);
            s.State.Stock.Receive(Catalog.Fries, 100000, 3, 100);
            s.State.Stock.Receive(Catalog.Soda, 100000, 3, 100);
            s.State.Stock.Receive(Catalog.CraftSoda, 100000, 5, 100);
        }

        private static int _iaGuest;

        private static Guest IaOrder(Simulation s, Regular reg = null)
        {
            Guest g = new Guest { Id = ++_iaGuest, Regular = reg };
            Employee e = s.State.Staff.People[0];
            return s.Service.RollOrder(g, e, e) ? g : null;
        }

        private static void IaCount(Simulation s, int n, out int wagyu, out int burger, out int dog, out int soda, out int craft, out int lost, out int combos)
        {
            wagyu = burger = dog = soda = craft = lost = combos = 0;
            for (int i = 0; i < n; i++)
            {
                Guest g = IaOrder(s);
                if (g == null) { lost++; continue; }
                if (g.Order.Dish == Catalog.WagyuBurger) { wagyu++; if (g.Combo != null) combos += 1000000; }
                if (g.Order.Burger) burger++;
                if (g.Order.Dog) dog++;
                if (g.Order.Drink == Catalog.Soda) soda++;
                if (g.Order.Drink == Catalog.CraftSoda) craft++;
                if (g.Combo != null) combos++;
            }
        }

        /// <summary>Nobody painted anywhere (the new game has your relative on the grill all day).</summary>
        private static void IaClearGrid(Simulation s)
        {
            foreach (string st in Stations.All) for (int h = 0; h < Schedule.Hours; h++) s.State.Staff.Schedule.Put(st, h, "");
        }

        private static Employee IaTemp(Simulation s) { return s.State.Staff.People.Find(e => e.IsTemp); }

        private static int IaGrid(Schedule g, string id) { return g.HoursOf(id); }

        /// <summary>Book one temp during day 2 and start day 3.</summary>
        private static Simulation IaWithTemp(uint seed, string role = "cook", Action<Simulation> before = null)
        {
            Simulation s = IaResto(seed, false);
            if (before != null) before(s);
            if (!s.BookTemp(role)) throw new Exception("temp refused: " + s.TempBlockReason(role));
            SiRun(s);
            s.State.Wallet.Cash = 5000;
            s.ClearOrder();
            if (!s.StartNextDay()) throw new Exception("could not start the next day");
            return s;
        }

        // ------------------------------------------------------------------ unlock and catalogue

        private static void CheckImportUnlock()
        {
            Simulation s = IResto(7100);
            s.State.ChaptersCompleted = 4;
            s.BuyUpgrade("burger");
            Check("4 chapters: the importer, the agency ad and temps are locked",
                s.SupplierLockedReason(Catalog.SupImport) != null && !s.CanOrderProduct(Catalog.Product("import_wagyu")) && !s.BuyUpgrade(Catalog.UpWagyu) && !s.BuyUpgrade(Catalog.UpCraftSoda)
                && !s.AgencyUnlocked && s.AdBlockReason(StaffCatalog.AdAgency) == "Unlocks with Chapter 5" && s.TempBlockReason("cook") == "Unlocks with Chapter 5" && !s.BookTemp("cook") && s.TempsBookedTotal == 0,
                s.SupplierLockedReason(Catalog.SupImport) + " / " + s.AdBlockReason(StaffCatalog.AdAgency));
            s.State.ChaptersCompleted = 5;
            Check("5 chapters: all of them open",
                s.SupplierLockedReason(Catalog.SupImport) == null && s.AgencyUnlocked && s.AdBlockReason(StaffCatalog.AdAgency) == null && s.TempBlockReason("cook") == null
                && s.BuyUpgrade(Catalog.UpWagyu) && s.BuyUpgrade(Catalog.UpCraftSoda) && s.Sellable(Catalog.WagyuBurger) && s.Sellable(Catalog.CraftSoda)
                && s.CanOrderProduct(Catalog.Product("import_wagyu")) && s.CanOrderProduct(Catalog.Product("import_craft_soda")), s.BuyBlockReason(Catalog.UpWagyu));
            Simulation stand = CSim(7101);
            stand.State.ChaptersCompleted = 5;
            Check("At the stand: no import products and no import recipes",
                stand.SupplierLockedReason(Catalog.SupImport) != null && !stand.CanOrderProduct(Catalog.Product("import_wagyu")) && stand.BuyBlockReason(Catalog.UpWagyu) == "Only at a restaurant."
                && !stand.Sellable(Catalog.WagyuBurger) && !stand.Sellable(Catalog.CraftSoda), stand.BuyBlockReason(Catalog.UpWagyu));
            ProductDef w = Catalog.Product("import_wagyu"), c = Catalog.Product("import_craft_soda");
            MenuItemDef wb = Catalog.Item(Catalog.WagyuBurger), cs = Catalog.Item(Catalog.CraftSoda);
            Check("Prices: wagyu 8 for $40, craft soda 12 for $18, quality 5; burger $16 (31% food cost), soda $5 (30%)",
                w.Portions == 8 && w.PackPrice == 40 && w.Quality == 5 && c.Portions == 12 && c.PackPrice == 18 && c.Quality == 5
                && wb.DefaultPrice == 16 && wb.MinPrice == 6 && wb.MaxPrice == 36 && cs.DefaultPrice == 5 && cs.MinPrice == 1.5 && cs.MaxPrice == 12
                && Near(40.0 / 8 / 16, 0.31, 0.005) && Near(18.0 / 12 / 5, 0.30, 0.005), "");
        }

        // ------------------------------------------------------------------ wagyu

        private static void CheckImportOrders()
        {
            int w, b, d, so, cr, lost, combos;
            Simulation s = IaResto(7102);
            IaCount(s, 6000, out w, out b, out d, out so, out cr, out lost, out combos);
            double share = w / (double)Math.Max(1, w + b);
            Check("Of the guests who want a burger about 35% take the wagyu", share > 0.32 && share < 0.38 && lost == 0, F(share) + " (" + w + " of " + (w + b) + ")");
            Simulation fry = IaResto(7105);
            fry.State.Owned.Add(Catalog.UpFryer);
            int withFries = 0, all = 0;
            for (int i = 0; i < 3000; i++) { Guest g = IaOrder(fry); if (g != null && g.Order.Dish == Catalog.WagyuBurger) { all++; if (g.Order.Fries) withFries++; } }
            Check("Wagyu guests still take fries, like burger guests", !fry.HasFryer || (all > 100 && withFries > all / 5 && withFries < all), withFries + " of " + all + ", fryer " + fry.HasFryer);
            s.State.Prices.Set(Catalog.WagyuBurger, 24);
            IaCount(s, 6000, out w, out b, out d, out so, out cr, out lost, out combos);
            double dear = w / (double)Math.Max(1, w + b);
            Check("A dearer wagyu burger is picked less often", dear < share - 0.04, F(dear));
            s.State.Prices.Set(Catalog.WagyuBurger, 16);
            Check("The wagyu is not a new main and does not make the game pick a cuisine", !s.NewMainLeft(), "");

            s.State.Stock.Get(Catalog.Wagyu).Qty = 1;
            int sold = 0;
            for (int i = 0; i < 300; i++) { Guest g = IaOrder(s); if (g != null && g.Order.Dish == Catalog.WagyuBurger) sold++; }
            Check("One patty, one wagyu burger", sold == 1 && s.State.Stock.Qty(Catalog.Wagyu) == 0, sold.ToString());

            // no patties, or switched off: exactly the dice of a game without the recipe
            Simulation plain = IaResto(7103, false), dry = IaResto(7103), off = IaResto(7103);
            dry.State.Stock.Get(Catalog.Wagyu).Qty = 0;
            dry.State.Stock.Get(Catalog.CraftSoda).Qty = 0;
            off.SetOnMenu(Catalog.WagyuBurger, false);
            off.SetOnMenu(Catalog.CraftSoda, false);
            string a = IaRun(plain), x = IaRun(dry), y = IaRun(off);
            Check("No patties and no craft soda, or both switched off: the same orders and dice as without the recipes",
                a == x && a == y && plain.State.Rng.State == dry.State.Rng.State && plain.State.Rng.State == off.State.Rng.State, plain.State.Rng.State + " " + dry.State.Rng.State + " " + off.State.Rng.State);

            Simulation noB = IaResto(7104);
            noB.SetOnMenu(Catalog.Burger, false);
            IaCount(noB, 6000, out w, out b, out d, out so, out cr, out lost, out combos);
            Check("Normal burger off: the wagyu still sells, the others take a hot dog", w > 300 && b == 0 && d > w && lost == 0, w + " wagyu, " + d + " dogs, " + lost + " lost");

            Simulation only = IaResto(7105);
            only.SetOnMenu(Catalog.Burger, false);
            only.State.Stock.Get(Catalog.HotDog).Qty = 0;
            only.State.Stock.Get(Catalog.Fries).Qty = 0;
            only.State.Warmer.ClearFood();
            IaCount(only, 200, out w, out b, out d, out so, out cr, out lost, out combos);
            Check("Only the wagyu is left: every stranger takes it", w == 200 && lost == 0, w + " / " + lost);
            Regular named = only.State.Regulars.All.Find(r => r.Def.Street == null);
            Guest ng = IaOrder(only, named);
            Check("...a named regular does not: they leave", named != null && ng == null, "");

            Simulation combo = IaResto(7106);
            if (!combo.AddCombo(Catalog.Burger, false, true)) throw new Exception("combo refused: " + combo.AddComboBlockReason(Catalog.Burger, false, true));
            combo.SetComboPrice(combo.State.Deals.Combos.Count - 1, 6);
            IaCount(combo, 3000, out w, out b, out d, out so, out cr, out lost, out combos);
            Check("A wagyu order is never a combo (burger combos still sell)", w > 100 && combos > 100 && combos < 1000000, w + " wagyu, " + combos + " combos");
        }

        private static string IaRun(Simulation s)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            _iaGuest = 0;
            for (int i = 0; i < 400; i++)
            {
                Guest g = IaOrder(s);
                sb.Append(g == null ? "-" : (g.Order.Dog ? "d" : "") + (g.Order.Burger ? "b" : "") + (g.Order.Fries ? "f" : "") + g.Order.Dish + ":" + g.Order.Drink + ";");
            }
            return sb.ToString();
        }

        private static void CheckImportCraftSoda()
        {
            int w, b, d, so, cr, lost, combos;
            Simulation s = IaResto(7107);
            IaCount(s, 6000, out w, out b, out d, out so, out cr, out lost, out combos);
            double share = cr / (double)Math.Max(1, cr + so);
            Check("About 30% of soda drinkers take the craft one", share > 0.27 && share < 0.33, F(share) + " (" + cr + " of " + (cr + so) + ")");
            s.State.Prices.Set(Catalog.CraftSoda, 12);
            IaCount(s, 6000, out w, out b, out d, out so, out cr, out lost, out combos);
            Check("At $12 far fewer do", cr / (double)Math.Max(1, cr + so) < 0.15, cr + " of " + (cr + so));
            s.State.Prices.Set(Catalog.CraftSoda, 5);
            s.State.Stock.Get(Catalog.Soda).Qty = 0;
            int swaps = 0, craft = 0, drinks = 0;
            for (int i = 0; i < 500; i++)
            {
                Guest g = IaOrder(s);
                if (g == null || g.Order.Drink == null) continue;
                drinks++;
                if (g.Order.Drink == Catalog.CraftSoda) craft++;
                if (g.DrinkSub) swaps++;
            }
            Check("Soda out: they all take the craft one, and it is not a second choice", drinks > 100 && craft == drinks && swaps == 0, craft + " of " + drinks + ", swaps " + swaps);
            Regular named = s.State.Regulars.All.Find(r => r.Def.Street == null);
            Guest ng = IaOrder(s, named);
            Check("A named regular's usual soda is never the craft one", ng == null || ng.Order.Drink != Catalog.CraftSoda, "");
        }

        private static void CheckImportRating()
        {
            Simulation s = IaResto(7108);
            int more = 0, fewer = 0, n = 0;
            uint state = s.State.Rng.State;
            for (double q = 0; q <= 5.0001; q += 0.005, n++)
            {
                int a = IaStars(s, state, Catalog.WagyuBurger, q), c = IaStars(s, state, "margherita", q);
                if (a > c) more++;
                if (a < c) fewer++;
            }
            Check("Wagyu gives +0.1 on the rating, other food does not", Balance.Import.WagyuRating == 0.1 && more > 0 && fewer == 0 && more < n / 2, more + " of " + n + " qualities round up");
        }

        private static int IaStars(Simulation s, uint rng, string dish, double quality)
        {
            s.State.Rng.State = rng;
            Guest g = new Guest { Id = 1 };
            g.Order = new Order { Dish = dish };
            g.Quality = quality;
            s.Ai.Rate(g);
            return g.RatingGiven;
        }

        // ------------------------------------------------------------------ agency applicants

        private static void CheckAgencyApplicants()
        {
            AdDef ad = Array.Find(StaffCatalog.Ads, a => a.Id == StaffCatalog.AdAgency);
            Check("The agency ad: $150, 3 applicants", ad != null && ad.Cost == 150 && ad.Min == 3 && ad.Max == 3 && ad.UnlockChapters == 5, "");
            bool count = true, star = true, wage = true;
            int fives = 0, people = 0;
            for (uint seed = 0; seed < 200; seed++)
            {
                Roster r = new Roster();
                r.PendingAdId = StaffCatalog.AdAgency;
                r.NewMorning(new Rng(seed + 1), 3.0);
                count &= r.Applicants.Count == 3;
                foreach (Employee e in r.Applicants)
                {
                    people++;
                    int top = Math.Max(e.Cook, Math.Max(e.Service, e.Charm));
                    if (top == 5) fives++;
                    star &= top >= 4;
                    double usual = Balance.Staff.WageBase + Balance.Staff.WagePerSkillPoint * (e.Cook + e.Service + e.Charm);
                    wage &= e.Wage >= usual - Balance.Staff.WageSpread - 0.26 && e.Wage <= usual + Balance.Staff.WageSpread + 0.26;
                }
            }
            Check("200 seeds: 3 applicants each, everyone has a skill of 4 or more, and the wage matches the skills", count && star && wage && fives > 0 && fives < people, count + " " + star + " " + wage + " " + fives + "/" + people);
            Simulation s = IaResto(7109, false);
            double cash = s.Cash;
            bool ran = s.RunAd(StaffCatalog.AdAgency);
            Check("Placing it costs $150", ran && Near(cash - s.Cash, 150, 1e-9), F(cash - s.Cash));
        }

        // ------------------------------------------------------------------ temps

        private static void CheckTempBooking()
        {
            Simulation s = IaResto(7110, false);
            double cash = s.Cash;
            bool a = s.BookTemp("cook"), b = s.BookTemp("server");
            Check("Two temps at most, and booking costs nothing yet", a && b && !s.BookTemp("cook") && s.TempBlockReason("server") == "Two temps are booked already." && Near(cash, s.Cash, 1e-9) && s.TempsBooked("cook") == 1 && s.TempsBooked("server") == 1, "");
            Check("Cancelling is free", s.CancelTemp("server") && !s.CancelTemp("server") && s.TempsBookedTotal == 1 && Near(cash, s.Cash, 1e-9), "");
            Check("Temp wage: 2 x (2 + 0.5 x 8) = $12, $96 for 8 hours", s.TempWage("cook") == 12 && s.TempWage("server") == 12 && s.TempPrice("cook") == 96, F(s.TempWage("cook")));
            SiRun(s);
            Check("Booking works on the midnight screen too", s.Phase == DayPhase.Midnight && s.BookTemp("server") && s.CancelTemp("server"), s.Phase.ToString());
        }

        private static void CheckTempDay()
        {
            
            Simulation s = IaResto(7111, false);
            int next = s.State.Staff.NextNumber;
            double team = s.TeamCount;
            IaClearGrid(s);
            s.BookTemp("cook"); s.BookTemp("server");
            SiRun(s);
            s.State.Wallet.Cash = 5000;
            s.ClearOrder();
            s.StartNextDay();
            List<Employee> temps = s.State.Staff.People.FindAll(e => e.IsTemp);
            Employee cook = temps.Find(e => e.Cook == 4), srv = temps.Find(e => e.Service == 4);
            Check("In the morning they join: skill 4 and 2, calm, no quirk, \"(temp)\", bookings used up",
                temps.Count == 2 && cook != null && srv != null && cook.Service == 2 && cook.Charm == 2 && srv.Cook == 2 && srv.Charm == 2 && cook.Personality == "Calm" && cook.Quirk == ""
                && cook.Name.EndsWith(" (temp)") && cook.Name != srv.Name && s.TempsBookedTotal == 0 && s.State.Staff.NextNumber == next, temps.Count.ToString());
            Schedule g = s.State.Staff.Schedule;
            bool stations = true;
            for (int h = 0; h < Schedule.Hours; h++)
                foreach (string st in s.State.Staff.ActiveStations(s.HasFryer))
                {
                    if (g.At(st, h) == cook.Id) stations &= !Stations.IsServiceStation(st);
                    if (g.At(st, h) == srv.Id) stations &= Stations.IsServiceStation(st);
                }
            Check("Each gets up to 8 hours on a station of their kind", stations && IaGrid(g, cook.Id) == 8 && IaGrid(g, srv.Id) == 8, IaGrid(g, cook.Id) + " / " + IaGrid(g, srv.Id));
            Check("Not in the team limit, not in the hourly wages", Near(s.TeamCount, team, 1e-9) && s.State.Staff.WagesPerHour(s.State.Clock.PlannedOpenMinute / 60, s.HasFryer) == 0, F(s.TeamCount));
            int hc = s.State.Staff.Today.HoursOf(cook.Id), hs = s.State.Staff.Today.HoursOf(srv.Id);
            SiRun(s);
            Check("No XP and no morale change for a temp", cook.XpCook == 0 && cook.XpService == 0 && srv.XpService == 0 && srv.XpCharm == 0, F(cook.XpCook) + " " + F(srv.XpService));
            double want = 12 * (hc + hs);
            Check("Midnight: $12 an hour in Wages (a few minutes past closing are not another hour), with a report line each", want == 192 && Near(s.LastReport.Wages, want, 1e-6) && s.Stats.StaffLines.FindAll(t => t.StartsWith("Temp: ") && t.Contains(" h, $") && !t.Contains("(temp)")).Count == 2, F(s.LastReport.Wages) + " vs " + F(want));
            Check("...and they are gone from the team and the grid", IaTemp(s) == null && g.HoursOf(cook.Id) == 0 && g.HoursOf(srv.Id) == 0, "");

            Simulation c = IaWithTemp(7112, "server", IaClearGrid);
            Employee t = IaTemp(c);
            int guard = 0;
            while (c.Phase == DayPhase.Open && c.Clock.Hour < 14 && guard++ < 100000) { if (c.PendingMoment != null) c.ChooseMoment(0); c.Tick(0.1); }
            double worked = t.WorkedMinutes;
            for (int h = 0; h < Schedule.Hours; h++) foreach (string st in Stations.All) if (c.State.Staff.Schedule.At(st, h) == t.Id) c.SetShift(st, h, "");
            SiRun(c);
            double paid = c.LastReport.Wages;
            Check("Clearing the grid late in the day does not make the temp free", worked > 60 && paid >= 12 * Math.Ceiling(worked / 60.0 - 1e-6) - 1e-6, F(worked / 60) + " h, " + F(paid));
        }

        private static void CheckTempCover()
        {
            Employee pat = null;
            string before = "";
            Simulation s = IaWithTemp(7113, "cook", x =>
            {
                pat = CPerson(x, "p1", 6.0, false);
                for (int h = 10; h < 18; h++) x.SetShift(Stations.Grill, h, pat.Id);
                pat.OffTomorrow = true;
                before = IaRow(x, Stations.Grill);
            });
            Employee t = IaTemp(s);
            int covered = 0;
            for (int h = 10; h < 18; h++) if (s.State.Staff.Today.At(Stations.Grill, h) == t.Id) covered++;
            Check("A resting cook: the temp gets no hours of their own and covers", pat.Resting && covered == 8 && s.State.Staff.Schedule.HoursOf(t.Id) == 0, covered + " covered, base " + s.State.Staff.Schedule.HoursOf(t.Id));
            Check("...and nobody's own hours are overwritten", IaRow(s, Stations.Grill) == before, IaRow(s, Stations.Grill));

            Simulation full = IaWithTemp(7114, "server", x =>
            {
                int n = 0;
                foreach (string st in x.State.Staff.ActiveStations(x.HasFryer))
                {
                    if (!Stations.IsServiceStation(st)) continue;
                    pat = CPerson(x, "full" + n++, 6.0, false);
                    for (int h = 0; h < 24; h++) x.State.Staff.Schedule.Put(st, h, pat.Id);
                }
            });
            Employee u = IaTemp(full);
            Check("No empty hours: the temp has none and costs nothing", u != null && full.State.Staff.Today.HoursOf(u.Id) == 0, "");
            SiRun(full);
            Check("...nothing for them in the wages", full.Stats.StaffLines.Exists(x => x.StartsWith("Temp: ") && x.Contains("0 h")), "");

            Simulation sug = IaResto(7115, false);
            Employee sam = CPerson(sug, "p3", 6.0, false);
            for (int h = 10; h < 18; h++) sug.SetShift(Stations.Grill, h, sam.Id);
            foreach (Employee e in sug.State.Staff.People) if (e != sam) e.OffTomorrow = !e.IsRelative;
            sam.OffTomorrow = true;
            for (int h = 10; h < 18; h++) sug.State.Staff.Schedule.Put(Stations.Counter, h, sug.State.Staff.People[0].Id);
            string line = sug.TempSuggestion();
            sug.BookTemp("cook");
            string after = sug.TempSuggestion();
            Check("To-do: someone away with nobody to cover says \"Book a temp?\", until one is booked", line.EndsWith("Book a temp?") && line.StartsWith(sam.Name) && after == "", line);
        }

        private static string IaRow(Simulation s, string station)
        {
            string r = "";
            for (int h = 0; h < Schedule.Hours; h++) r += s.State.Staff.Schedule.At(station, h) + ",";
            return r;
        }

        private static void CheckTempBlocked()
        {
            Simulation s = IaWithTemp(7116);
            Employee t = IaTemp(s);
            string no = "Temps work for one day only.";
            string[] got =
            {
                s.SetContractBlockReason(t.Id, Contracts.Part), s.TrainBlockReason(t.Id, "cook"), s.GrowthBlockReason(t.Id), s.PromoteBlockReason(t.Id, "lead"),
                s.LetGoBlockReason(t.Id), s.StandReason(Balance.City.ModeStaff, Ids(t.Id)), s.TruckCrewPersonReason(t.Id), s.MoveReason(t.Id, "office")
            };
            Check("Contract, training, rest, title, let go, stand, truck and moves are all refused for a temp", Array.TrueForAll(got, x => x == no), string.Join(" | ", got));
            Check("No let-go fee", s.LetGoFee(t.Id) == 0 && !s.LetGo(t.Id) && IaTemp(s) != null, "");
        }

        private static void CheckTempSaves()
        {
            Simulation s = IaResto(7117, false);
            string none = SiNow(s);
            Check("Nothing about the agency in an unused save", !none.Contains("\"agency\"") && !none.Contains("\"temp\""), "");
            s.BookTemp("cook"); s.BookTemp("server");
            string booked = SiNow(s);
            Simulation l = SiLoad(booked);
            Check("Booked temps are saved the day before", booked.Contains("\"agency\"") && l.TempsBooked("cook") == 1 && l.TempsBooked("server") == 1, "");
            Simulation silly = SiLoad(booked.Replace("\"cooks\": 1", "\"cooks\": 99").Replace("\"cooks\":1", "\"cooks\":99"));
            Check("Silly counts are clamped on load", silly.TempsBookedTotal <= Balance.Agency.TempMax && silly.TempsBooked("cook") >= 0, silly.TempsBooked("cook") + " + " + silly.TempsBooked("server"));
            SiRun(s);
            s.ClearOrder();
            s.StartNextDay();
            string day = SiJson(s.MorningSnapshot);
            Simulation d = SiLoad(day);
            Check("The morning save holds the temps as temps", day.Contains("\"temp\"") && !day.Contains("\"agency\"") && d.State.Staff.People.FindAll(e => e.IsTemp).Count == 2 && d.TempsBookedTotal == 0, "");
            SiRun(d);
            Check("...and after loading they are still paid and gone at midnight", IaTemp(d) == null && d.LastReport.Wages > 0, F(d.LastReport.Wages));

            Simulation old = SiLoad(none);
            Check("A save without the new fields loads with no temps and no bookings", old.TempsBookedTotal == 0 && IaTemp(old) == null, "");

            Simulation m = CSim(7118);
            m.State.ChaptersCompleted = 5;
            SiRun(m);
            m.State.Wallet.Cash = 8000;
            IaClearGrid(m);
            m.BookTemp("cook");
            bool rented = m.RentRestaurant("office", false);
            m.ClearOrder();
            m.StartNextDay();
            Check("Moving with a booking: the temp turns up at the new place", rented && m.AtRestaurant && IaTemp(m) != null && m.State.Staff.Today.HoursOf(IaTemp(m).Id) == 8, m.City.Here + " " + (IaTemp(m) == null ? "no temp" : m.State.Staff.Today.HoursOf(IaTemp(m).Id) + " h"));

            Simulation r = IaResto(7119, false);
            SiRun(r);
            r.State.Wallet.Cash = 20000;
            IaClearGrid(r);
            r.BookTemp("cook");
            SiHistory(r);
            string why = r.CityRentReason("park");
            bool second = r.RentRestaurant("park", false);
            r.ClearOrder();
            r.StartNextDay();
            Check("...and from one restaurant to another", second && IaTemp(r) != null, why);
        }

        // ------------------------------------------------------------------ unused: as before

        /// <summary>Ten restaurant days with Chapter 5 done and nothing of step 5.2 used (only calls that existed before it).</summary>
        private static string IaTenDays(uint seed)
        {
            Simulation s = Simulation.NewGame(seed);
            s.State.Tutorial.On = false;
            s.State.ChaptersCompleted = 5;
            s.State.Market.Frozen = true;   // step 5B.2: the recorded numbers were made at fixed supplier prices
            s.State.Needs.Frozen = true;   // step 5B.3: and before guests had needs
            s.State.Wallet.Cash = 8000;
            s.BuyUpgrade("fryer"); s.BuyUpgrade("burger"); s.BuyUpgrade("lemonade");
            IRun(s);
            if (!s.RentRestaurant("office", false, null)) throw new Exception("rent refused");
            s.StartNextDay();
            string line = "";
            for (int d = 0; d < 10; d++)
            {
                s.State.Wallet.Cash = Math.Max(s.Cash, 3000);
                line += IDay(s, true);
            }
            return line.Trim() + " rng " + s.State.Rng.State;
        }

        private static void CheckImportUnused()
        {
            // recorded by running the same game on the code before step 5.2
            uint[] seeds = { 11, 22, 33 };
            string[] want =
            {
                "2/5486.00 29/5428.50 34/5491.00 41/5561.00 36/5644.00 40/5767.00 39/5874.00 43/5919.00 46/5938.90 43/5958.80 rng 3214422802",
                "0/5552.50 29/5513.50 31/5571.00 37/5671.00 36/5774.00 29/5828.00 40/5935.00 44/5968.90 45/6021.90 39/6023.80 rng 509781110",
                "2/5554.50 29/5503.50 32/5603.00 43/5689.00 38/5739.90 40/5856.90 43/5995.90 44/6040.90 42/6050.80 45/6083.80 rng 3073995132"
            };
            for (int i = 0; i < seeds.Length; i++)
            {
                string got = IaTenDays(seeds[i]);
                Check("A Chapter 5 game that uses none of it: same seed, 10 days, same money as before step 5.2 (seed " + seeds[i] + ")", got == want[i], got);
            }
        }
    }
}
