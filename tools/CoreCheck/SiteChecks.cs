using System;
using System.Collections.Generic;
using System.Linq;
using Cafe.Core;
using Newtonsoft.Json.Linq;

namespace CoreCheck
{
    /// <summary>Checks for step 5.1 (second location, Manager, Chapter 6). See docs/specs/5.1-second-location.md section 10 and U1-U8.</summary>
    internal static partial class Program
    {
        private static void CheckSites51()
        {
            CheckSitesUnchanged();
            CheckSitesRefusals();
            CheckSitesManagerTitle();
            CheckSitesParkUnpark();
            CheckSitesRoundTrip();
            CheckSitesEstimate();
            CheckSitesPeople();
            CheckSitesPlans();
            CheckSitesEndLease();
            CheckSitesMoney();
            CheckSitesChapter();
            CheckSitesSilly();
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>Play to midnight, answering any question with the first choice.</summary>
        private static void SiRun(Simulation sim) { RunDay(sim, x => { if (x.PendingMoment != null) x.ChooseMoment(0); }); }

        /// <summary>Enough hot dogs and sodas for one day.</summary>
        private static void SiStock(Simulation sim)
        {
            sim.State.Stock.Receive(Catalog.HotDog, 40, 3, 40);
            sim.State.Stock.Receive(Catalog.Soda, 40, 3, 10);
        }

        private static string SiJson(SaveState s)
        {
            SaveService svc = new SaveService(new MemorySaveStore(), () => "x");
            return svc.ToJson(svc.CreateFile(s));
        }

        private static string SiNow(Simulation sim) { SaveState s = new SaveState(); sim.State.Save(s); return SiJson(s); }

        private static Simulation SiLoad(string json)
        {
            SaveService svc = new SaveService(new MemorySaveStore(), () => "x");
            return Simulation.FromSave(svc.FromJson(json).State);
        }

        /// <summary>A restaurant at the park side with Chapter 5 done, on its first morning.</summary>
        private static Simulation SiMove(uint seed, string id = "park")
        {
            Simulation sim = CMidnight(seed);
            sim.State.ChaptersCompleted = 5;
            if (!sim.RentRestaurant(id, false)) throw new Exception("rent refused: " + sim.CityRentReason(id));
            CNextDay(sim);
            return sim;
        }

        private static void SiHistory(Simulation sim, int days = 3, double sales = 400, double cost = 120, double hours = 24, double rating = 4)
        {
            sim.State.Sites.Active.Clear();
            for (int i = 0; i < days; i++) sim.State.Sites.Active.Add(new SiteDay { Sales = sales, Cost = cost, Hours = hours, Rating = rating, Factor = 1 });
        }

        private static Employee SiPerson(Simulation sim, string id, double wage = 6.0, bool onGrid = false, string title = "")
        {
            Employee e = CPerson(sim, id, wage, onGrid);
            e.Title = title;
            if (title == "manager") { e.Service = 4; e.Charm = 4; }
            return e;
        }

        /// <summary>Make it midnight without playing the day.</summary>
        private static void SiMidnight(Simulation sim)
        {
            typeof(Simulation).GetProperty("Phase").GetSetMethod(true).Invoke(sim, new object[] { DayPhase.Midnight });
            sim.State.Clock.Midnight = true;
            sim.State.Sites.MovedTonight = false;
        }

        private static void SiDaytime(Simulation sim)
        {
            typeof(Simulation).GetProperty("Phase").GetSetMethod(true).Invoke(sim, new object[] { DayPhase.Open });
            sim.State.Clock.Midnight = false;
        }

        /// <summary>
        /// Park side left behind (history of 3 days: $400 sales, $120 food, 24 hours, 4 stars) with a manager and three cooks, and you in
        /// the office restaurant, at midnight. 4 Ann (the manager, $10) and b1-b3 ($6).
        /// </summary>
        private static Simulation SiTwo(uint seed, bool manager = true, int cooks = 3)
        {
            Simulation s = SiMove(seed);
            if (manager) SiPerson(s, "m1", 10, false, "manager");
            for (int i = 1; i <= cooks; i++) SiPerson(s, "b" + i);
            SiHistory(s);
            SiMidnight(s);
            s.State.Stock = new Inventory();
            s.State.Wallet.Cash = 6000;
            if (!s.RentRestaurant("office", false)) throw new Exception("second rent refused: " + s.CityRentReason("office"));
            s.State.Wallet.Cash = 6000;
            return s;
        }

        /// <summary>A dry, quiet weekday.</summary>
        private static void SiQuiet(Simulation s, int day = 16)
        {
            s.State.Day = day;
            CQuietSky(s);
        }

        private static SiteRow SiNight(Simulation s)
        {
            s.Stats.SiteRows.Clear();
            s.SitesMidnight();
            return s.Stats.SiteRows[0];
        }

        // ------------------------------------------------------------------ old games

        private static void CheckSitesUnchanged()
        {
            Simulation fresh = Simulation.NewGame(5101);
            string j = SiNow(fresh);
            Check("5.1: a new game writes no sites block, no siteId and no Chapter 6 fields",
                !j.Contains("\"sites\"") && !j.Contains("\"siteId\"") && !j.Contains("secondNights") && !j.Contains("managerRan") && !j.Contains("bothProfit"), "");

            Simulation early = CMove(5102, "park");
            SiRun(early);
            Check("5.1: a restaurant before Chapter 5 is done records no days and writes no sites block", early.State.Sites.Active.Count == 0 && !SiNow(early).Contains("\"sites\""), "");

            Simulation a = SiMove(5103);
            SiPerson(a, "p1", 6, true);
            for (int d = 0; d < 3; d++) { SiStock(a); SiRun(a); CNextDay(a); }
            Check("5.1: from Chapter 5 done your days are written down (3 played)", a.State.Sites.Active.Count == 3 && SiNow(a).Contains("\"sites\""), a.State.Sites.Active.Count.ToString());

            // an "old" Chapter 5 save: the same morning without anything this step added
            JObject root = JObject.Parse(SiJson(a.MorningSnapshot));
            ((JObject)root["state"]).Remove("sites");
            JObject prog = root["state"]["progress"] as JObject;
            if (prog != null) { prog.Remove("secondNights"); prog.Remove("managerRan"); prog.Remove("bothProfit"); }
            Simulation old = SiLoad(root.ToString());
            Simulation same = SiLoad(SiJson(a.MorningSnapshot));
            string diff = "";
            for (int d = 0; d < 10; d++)
            {
                SiStock(old); SiStock(same);
                SiRun(old); SiRun(same);
                if (old.Cash != same.Cash || old.State.Rng.State != same.State.Rng.State || old.LastReport.Served != same.LastReport.Served) diff += " d" + d + " " + F(old.Cash) + "/" + F(same.Cash);
                CNextDay(old); CNextDay(same);
            }
            Check("5.1: an old Chapter 5 restaurant save loads and plays 10 days with the same money, guests and dice", diff == "" && old.State.Sites.Parked.Count == 0, diff);
            Check("5.1: ...its history starts empty at the load and fills again (7 kept)", old.State.Sites.Active.Count == 7, old.State.Sites.Active.Count.ToString());
        }

        // ------------------------------------------------------------------ refusals and limits

        private static void CheckSitesRefusals()
        {
            Simulation s = SiMove(5110);
            SiMidnight(s);
            s.State.Wallet.Cash = 6000;
            s.State.ChaptersCompleted = 3;
            Check("5.1: at Chapter 3 the old text stays", s.CityRentReason("office") == "You already rent a restaurant.", s.CityRentReason("office"));
            s.State.ChaptersCompleted = 4;
            Check("5.1: while Chapter 5 is open: finish it first", s.CityRentReason("office") == "Finish Chapter 5 to run a second restaurant." && !s.RentRestaurant("office", false), s.CityRentReason("office"));
            s.State.ChaptersCompleted = 5;
            Check("5.1: the same street", s.CityRentReason("park") == "You already have a restaurant on this street.", s.CityRentReason("park"));
            Check("5.1: no days known", s.CityRentReason("office") == "Run your restaurant here for 3 more days first, so your team knows how.", s.CityRentReason("office"));
            SiHistory(s, 2);
            Check("5.1: two days known, one more needed", s.CityRentReason("office") == "Run your restaurant here for 1 more day first, so your team knows how.", s.CityRentReason("office"));
            SiHistory(s);
            s.State.Wallet.Cash = 1999;
            Check("5.1: the usual money text", s.CityRentReason("office") == "You need $2,000 not counting loans.", s.CityRentReason("office"));
            s.State.Wallet.Cash = 9000;
            Check("5.1: then it is allowed, and only two restaurants at Chapter 5", s.CityRentReason("office") == null && s.MaxSites == 2 && s.SiteCount == 1, s.CityRentReason("office"));

            SiDaytime(s);
            s.State.Wallet.Cash = 9000;
            bool rented = s.RentRestaurant("office", false);
            Check("5.1: signed during the day: paid, planned, you are still where you were", rented && Near(s.Cash, 7000, 1e-9) && s.City.Here == "park" && s.PlannedText == "Tonight you move to Office block." , s.PlannedText + " " + F(s.Cash));
            Check("5.1: one move at a time", s.CityRentReason("lowrent") == "You are already moving tonight.", s.CityRentReason("lowrent"));

            Simulation two = SiTwo(5111);
            Check("5.1: at midnight the move happens at once: office, park parked, stock and furniture new",
                two.City.Here == "office" && two.City.Rented == "office" && two.ParkedSites.Count == 1 && two.ParkedSites[0].Place == "park" && two.Area.Id == "resto_office" && two.City.NightsRented == 0, two.City.Here);
            Simulation from = SiTwo(5111);
            from.State.Sites.MovedTonight = false;
            from.State.Clock.PlannedOpenMinute = 480;
            from.State.Specials.On = false;
            from.State.ChaptersCompleted = 6;
            SiHistory(from);
            from.State.Wallet.Cash = 9000;
            bool third = from.RentRestaurant("lowrent", false);
            Check("5.1: a new place copies the opening hour and the specials switch of the place you left", third && from.City.Here == "lowrent" && from.Clock.PlannedOpenMinute == 480 && !from.State.Specials.On, from.City.Here + " " + from.Clock.PlannedOpenMinute);
            SiHistory(two);
            Check("5.1: two is the limit at Chapter 5", two.CityRentReason("lowrent") == "You can run 2 restaurants. Finish Chapter 6 for a third.", two.CityRentReason("lowrent"));
            two.State.ChaptersCompleted = 6;
            two.State.Sites.MovedTonight = true;
            Check("5.1: one move a night", two.CityRentReason("lowrent") == "You already moved tonight." && two.SwitchReason("park") == "You already moved tonight.", two.CityRentReason("lowrent"));
            two.State.Sites.MovedTonight = false;
            Check("5.1: a street you have parked is taken", two.CityRentReason("park") == "You already have a restaurant on this street.", two.CityRentReason("park"));
            Check("5.1: three at Chapter 6", two.MaxSites == 3 && two.RentRestaurant("lowrent", false) && two.SiteCount == 3, two.CityRentReason("lowrent"));
            SiHistory(two);
            two.State.Sites.MovedTonight = false;
            two.State.Wallet.Cash = 9000;
            Check("5.1: never a fourth", two.CityRentReason("nightlife") == "You can run 3 restaurants.", two.CityRentReason("nightlife"));
            Check("5.1: parked places are kept in the order they were signed", two.ParkedSites.Select(x => x.Place).SequenceEqual(new[] { "park", "office" }) && two.SitePlaces().SequenceEqual(new[] { "park", "office", "lowrent" }), string.Join(",", two.SitePlaces()));

            // the hours a place needs are its team's: not your relative's (he comes with you) and not a manager's (who runs the floor)
            Simulation hrs = SiTwo(5114);
            hrs.State.Sites.Active.Clear();
            SiPerson(hrs, "x1"); SiPerson(hrs, "x2"); SiPerson(hrs, "xm", 8, false, "manager");
            SiDaytime(hrs);
            hrs.Stats.Served = 10;
            foreach (string id in new[] { "relative", "x1", "x2", "xm" }) hrs.State.Staff.Find(id).WorkedMinutes = 480;
            hrs.RecordSiteDay();
            Check("5.1: relative, manager and two others work 8 hours each: the place needs 2 people", hrs.State.Sites.Active.Count == 1 && Near(hrs.State.Sites.Active[0].Hours, 16, 1e-6) && hrs.CrewNeed("") == 2, hrs.State.Sites.Active.Count == 1 ? F(hrs.State.Sites.Active[0].Hours) : "none");

            Simulation w = SiTwo(5112);
            Check("5.1: swap refusals", w.SwitchReason("office") == "You are already there." && w.SwitchReason("lowrent") == "You do not rent a restaurant there." && !w.SwitchTo("office"), w.SwitchReason("office"));
            w.State.Sites.MovedTonight = false;
            SiDaytime(w);
            Check("5.1: swap planned during the day", w.SwitchReason("park") == null && w.SwitchTo("park") && w.City.Here == "office" && w.PlannedText == "Tonight you move to Park side.", w.PlannedText);
            Check("5.1: ...only once", w.SwitchReason("park") == "You are already moving tonight." && !w.SwitchTo("park"), w.SwitchReason("park"));

            Simulation m = SiTwo(5113);
            Employee here = SiPerson(m, "h1");
            SiPerson(m, "h2");
            m.State.City.StandMode = Balance.City.ModeStaff;
            m.State.City.StandStaff.Add("h2");
            Check("5.1: move refusals (relative, stand, truck, already there, nowhere)",
                m.MoveReason("relative", "park") == "Your relative comes with you." && m.MoveReason("h2", "park") == "Pat h2 runs the stand." && m.MoveReason("zz", "park") == "Unknown person."
                && m.MoveReason("h1", "") == "Pat h1 is already there." && m.MoveReason("h1", "lowrent") == "You do not rent a restaurant there.", "");
            here.OnTruck = true;
            Check("5.1: ...on the truck", m.MoveReason("h1", "park") == "Pat h1 is on the truck today." && !m.MoveStaff("h1", "park"), m.MoveReason("h1", "park"));
            here.OnTruck = false;
            SiDaytime(m);
            Check("5.1: a planned staff move", m.MoveStaff("h1", "park") && here.SiteId == "" && here.MovesTo == "park" && m.MoveReason("h1", "park") == "Pat h1 already moves tonight." && m.PlannedText == "Tonight Pat h1 moves to Park side.", m.PlannedText);
            Check("5.1: whoever moves tonight cannot be put on the stand", m.StandReason("staff", Ids("h1")) == "Pat h1 already moves tonight.", m.StandReason("staff", Ids("h1")));
            Check("5.1: a second manager cannot move in", SiPerson(m, "m2", 8, false, "manager") != null && m.MoveReason("m2", "park") == "Pat m1 is already the manager here." && m.SwitchReason("park", Ids("m2")) == "Pat m1 is already the manager here.", m.MoveReason("m2", "park"));
            Check("5.1: whoever works elsewhere cannot run the stand, come along or be scheduled",
                m.StandReason("staff", Ids("b1")) == "Pat b1 works at Park side." && m.SwitchReason("park", Ids("b1")) == "Pat b1 works at Park side."
                && m.ShiftBlockReason(Stations.Counter, 12, "b1") == "Pat b1 works at Park side." && m.TruckCrewPersonReason("b1") == "Pat b1 works at Park side.", m.StandReason("staff", Ids("b1")));

            Simulation e = SiTwo(5114);
            SiDaytime(e);
            Check("5.1: end a parked lease: only at midnight", e.EndSiteLeaseReason("park") == "You can only end the lease at midnight." && e.EndSiteLeaseReason("lowrent") == "You do not rent a restaurant there.", e.EndSiteLeaseReason("park"));
            SiMidnight(e);
            e.ParkedSite("park").NightsRented = 6;
            Check("5.1: ...and not in the first week", e.EndSiteLeaseReason("park") == "The first week is already paid: you can leave after night 7." && !e.EndSiteLease("park"), e.EndSiteLeaseReason("park"));
            Check("5.1: open / closed refusals", e.SiteModeReason("office", "closed") == "You are there yourself." && e.SiteModeReason("lowrent", "run") == "You do not rent a restaurant there." && e.SiteModeReason("park", "half") == "Choose Open or Closed." && e.SetSiteMode("park", "closed") && e.ParkedSite("park").Closed, "");
        }

        private static void CheckSitesManagerTitle()
        {
            Simulation s = CSim(5120);
            s.State.ChaptersCompleted = 5;
            Employee e = SiPerson(s, "a1");
            Check("5.1: Manager needs a lease", s.PromoteBlockReason("a1", "manager") == "Needs a restaurant", s.PromoteBlockReason("a1", "manager"));
            s.City.Rented = "park";
            Check("5.1: ...then Service 4 and Charm 4", s.PromoteBlockReason("a1", "manager") == "Needs Service 4 and Charm 4.", s.PromoteBlockReason("a1", "manager"));
            e.Service = 4; e.Charm = 4; e.TotalHours = 92;
            Check("5.1: ...then 150 hours", s.PromoteBlockReason("a1", "manager") == "Needs 150 hours worked (has 92).", s.PromoteBlockReason("a1", "manager"));
            e.TotalHours = 150;
            double wage = e.Wage;
            Check("5.1: Manager +$6/h", s.Promote("a1", "manager") && Near(e.Wage, wage + 6, 1e-9) && e.Title == "manager", F(e.Wage));   // 5.6: was +4
            Employee f = SiPerson(s, "a2");
            f.Service = 4; f.Charm = 4; f.TotalHours = 200;
            Check("5.1: one manager per place", s.PromoteBlockReason("a2", "manager") == "Pat a1 is already the manager here.", s.PromoteBlockReason("a2", "manager"));
            f.SiteId = "office";
            Check("5.1: ...another place may have its own", s.PromoteBlockReason("a2", "manager") == null, s.PromoteBlockReason("a2", "manager"));
        }

        // ------------------------------------------------------------------ parking

        private static void CheckSitesParkUnpark()
        {
            Simulation s = SiMove(5130);
            SiPerson(s, "p1", 6, true);
            s.State.Wallet.Cash = 9000;
            s.Place("booth", 9.0, 0.5, 0);
            s.State.RepHistory.Add(4.2);
            s.State.RepHistory.Add(3.9);
            s.State.Known["night"] = 0.55;
            s.State.TriviaDay = 3;
            s.State.LingeredYesterday = 4;
            s.State.Clock.PlannedOpenMinute = 600;
            s.State.Clock.WantedCloseMinute = 1320;
            s.State.Clean.Score = 71;
            s.State.Delivery.On = true;
            s.State.Delivery.AddReview(4.5);
            s.State.Standing.Lines.Add(new StandingLine { Product = Catalog.Products[0].Id, Packs = 2 });
            s.State.LastOrder[Catalog.Products[0].Id] = 3;
            SiHistory(s);
            // only dry goods on the shelves: fresh food would be handed over
            s.State.Stock = new Inventory();
            s.State.Stock.Receive(Catalog.Soda, 24, 3.5, 12);
            string before = SiNow(s);

            Site box = new Site { Place = "park" };
            s.State.ParkActive(box);
            s.State.Unpark(box);
            string after = SiNow(s);
            Check("5.1: park and unpark with nothing in between: identical save (stock, furniture, rating, menu, schedule)", before == after, FirstDiff(before, after));
        }

        private static string FirstDiff(string a, string b)
        {
            int i = 0;
            while (i < a.Length && i < b.Length && a[i] == b[i]) i++;
            return a == b ? "" : "at " + i + ": " + a.Substring(Math.Max(0, i - 40), Math.Min(80, a.Length - Math.Max(0, i - 40))) + " | " + b.Substring(Math.Max(0, i - 40), Math.Min(80, b.Length - Math.Max(0, i - 40)));
        }

        private static void CheckSitesRoundTrip()
        {
            // morning 1 at the park side, then A -> B at midnight, B -> A the next one
            Simulation s = SiMove(5140);
            SiPerson(s, "s1", 6, true);
            SiPerson(s, "c1");
            s.State.Wallet.Cash = 9000;
            int booth = s.Place("booth", 9.0, 0.5, 0);
            SiHistory(s);
            s.State.RepHistory.Add(4.4);
            var parkItems = s.Furniture.Select(p => p.Uid + ":" + p.Id + ":" + p.X + ":" + p.Z).ToList();
            SiRun(s);
            SiHistory(s);
            s.State.Stock.Receive(Catalog.Soda, 10, 3.0, 5);
            int sodas = s.State.Stock.Qty(Catalog.Soda);
            double buns = 0;
            s.State.Stock.Receive(Catalog.HotDog, 10, 3.0, 12.0, 4);
            buns = s.State.Stock.Batches(Catalog.HotDog).Where(b => b.Nights > 1).Sum(b => b.Qty * b.Cost);
            s.State.Wallet.Cash = 9000;
            bool ok = s.RentRestaurant("office", false, null, Ids("c1"));
            Site park = s.ParkedSite("park");
            Check("5.1: A -> B: s1 stays, c1 comes, the soda stays behind, fresh food is credit at cost",
                ok && s.State.Staff.Find("s1").SiteId == "park" && s.State.Staff.Find("c1").SiteId == "" && s.State.Stock.Qty(Catalog.Soda) == 0 && buns > 0 && Near(park.FoodCredit, buns, 1e-9)
                && s.State.Staff.Schedule.HoursOf("c1") == 0 && s.State.Staff.Schedule.HoursOf("relative") == 8, F(park == null ? -1 : park.FoodCredit) + " " + F(buns));
            Check("5.1: the new place has its own free tables and no history", s.State.Sites.Active.Count == 0 && s.State.RepHistory.Count == 0 && s.Furniture.All(p => p.Uid != booth), "");
            CNextDay(s);
            string m1 = SiJson(s.MorningSnapshot);
            Simulation l1 = SiLoad(m1);
            Check("5.1: save and load on the morning at B: identical, with the parked place and the siteId", SiJson(l1.MorningSnapshot) == m1 && m1.Contains("\"sites\"") && m1.Contains("\"siteId\": \"park\"") && !m1.Contains("movesTo"), FirstDiff(m1, SiJson(l1.MorningSnapshot)));
            Check("5.1: the schedule and TeamCount count only the people here", l1.TeamCount == 2 && l1.PeopleAt("park").Count == 1, l1.TeamCount.ToString());

            SiRun(l1);
            double credit = l1.ParkedSite("park").FoodCredit;
            double cash = l1.Cash;
            l1.State.Sites.MovedTonight = false;
            bool back = l1.SwitchTo("park", Ids());
            Check("5.1: B -> A: your tables, booth, soda and people are back; unused food comes back as cash",
                back && l1.City.Here == "park" && l1.Furniture.Select(p => p.Uid + ":" + p.Id + ":" + p.X + ":" + p.Z).SequenceEqual(parkItems) && l1.State.Stock.Qty(Catalog.Soda) == sodas
                && Near(l1.Cash, cash + credit, 1e-9) && l1.State.Staff.Find("s1").SiteId == "" && l1.State.Staff.Find("c1").SiteId == "office"
                && l1.State.Staff.Schedule.HoursOf("s1") == 8 && l1.State.Sites.Active.Count == 3, l1.State.Stock.Qty(Catalog.Soda) + " " + F(l1.Cash - cash) + " " + F(credit));
            CNextDay(l1);
            string m2 = SiJson(l1.MorningSnapshot);
            Simulation l2 = SiLoad(m2);
            Check("5.1: save and load on the morning back at A: identical", SiJson(l2.MorningSnapshot) == m2, FirstDiff(m2, SiJson(l2.MorningSnapshot)));
            SiRun(l2);
            Check("5.1: the office then has its own line in the report", l2.LastReport.SiteLines.Count == 1 && l2.LastReport.SiteLines[0].StartsWith("Office block"), string.Join("|", l2.LastReport.SiteLines));
        }

        // ------------------------------------------------------------------ the estimate

        private static void CheckSitesEstimate()
        {
            Simulation s = SiTwo(5150);
            SiQuiet(s);
            SiteEstimate f = s.SiteForecast("park");
            // base $400; full crew, manager: 400 x 0.80 = 320; food 30% = 96; wages (10 + 3 x 6) x 8 = 224; rent 70
            Check("5.1: forecast, full crew and manager: $320 sales, $96 food, $224 wages, $70 rent = -$70, 4 stars",
                f.Known && f.CrewNeed == 3 && Near(f.Crew, 3, 1e-9) && f.HasManager && Near(f.Sales, 320, 1e-9) && Near(f.Food, 96, 1e-9) && Near(f.Wages, 224, 1e-9) && Near(f.Net, -70, 1e-9) && Near(f.Rating, 4, 1e-9),
                F(f.Sales) + " " + F(f.Food) + " " + F(f.Wages) + " " + F(f.Net));
            SiteEstimate nm = s.SiteForecast("park", Ids("b1", "b2", "b3"));
            Check("5.1: no manager: exactly x0.9 ($288) and -0.3 stars", Near(nm.Sales, 288, 1e-9) && Near(nm.Rating, 3.7, 1e-9) && !nm.HasManager && Near(nm.Wages, 144, 1e-9), F(nm.Sales) + " " + F(nm.Rating));
            Check("5.1: one cook of three: a third of the sales ($106.67)", Near(s.SiteForecast("park", Ids("m1", "b1")).Sales, 106.67, 1e-9), F(s.SiteForecast("park", Ids("m1", "b1")).Sales));
            Check("5.1: more people than needed earn no more", Near(s.SiteForecast("park", Ids("m1", "b1", "b2", "b3")).Sales, 320, 1e-9), "");

            double swing = s.SiteSwing("park");
            Check("5.1: the swing is between 0.95 and 1.05 and the same when asked again", swing >= 0.95 && swing <= 1.05 && swing == s.SiteSwing("park"), F(swing));
            Site park = s.ParkedSite("park");
            park.NightsRented = 20;
            park.Room.Clean = new CleanSave { Score = 98 };
            double cash = s.Cash;
            SiteRow r = SiNight(s);
            double sales = Math.Round(320 * swing, 2), food = Math.Round(sales * 0.3, 2);
            Check("5.1: the night itself: sales x swing, food, wages, rent and the cash",
                Near(r.Sales, sales, 1e-9) && Near(r.Food, food, 1e-9) && Near(r.Wages, 224, 1e-9) && Near(r.Rent, 70, 1e-9) && Near(s.Cash - cash, sales - food - 294, 1e-9) && Near(r.Net, s.Cash - cash, 1e-9)
                && Near(s.State.Ledger.SiteSales, sales, 1e-9) && Near(s.State.Ledger.SiteWages, 224, 1e-9), F(r.Sales) + " " + F(r.Net));
            Check("5.1: the report line", r.Line.StartsWith("Park side (Pat m1): +$") && r.Line.Contains(" sales, ") && r.Line.Contains("$224 wages, $70 rent = ") && r.Line.EndsWith("4.0 stars"), r.Line);
            Check("5.1: the rating joins that place's history and cleanliness moves toward 88", Near(park.Room.RepHistory.Last(), 4, 1e-9) && Balance.Sites.CleanManaged == 88.0 && park.Room.Clean.Score == 93, F(park.Room.Clean == null ? -1 : park.Room.Clean.Score));   // 5.6: was toward 80

            s.State.Weather.Start = 600; s.State.Weather.End = 700;
            r = SiNight(s);
            Check("5.1: rain: x0.8 people, so x0.89 sales (320 -> 286)", Near(r.Sales, Math.Round(320 * Math.Sqrt(0.8) * s.SiteSwing("park"), 2), 1e-9), F(r.Sales));
            SiQuiet(s, 20);   // day 20 is a Saturday
            r = SiNight(s);
            Check("5.1: weekend: x1.25 people, so x1.12 sales (320 -> 358)", Demand.IsWeekend(20) && Near(r.Sales, Math.Round(320 * Math.Sqrt(1.25) * s.SiteSwing("park"), 2), 1e-9), F(r.Sales));
            SiQuiet(s);
            s.State.TodayEventId = Catalog.EventRoadWorks;
            r = SiNight(s);
            Check("5.1: road works only dig up your own street", Near(r.Sales, Math.Round(320 * s.SiteSwing("park"), 2), 1e-9), F(r.Sales));
            SiQuiet(s);

            s.State.Staff.Find("m1").RestToday = 1;
            r = SiNight(s);
            Check("5.1: a manager resting today counts as none: x0.9, -0.3, not paid", Near(r.Sales, Math.Round(288 * s.SiteSwing("park"), 2), 1e-9) && r.Manager == "" && Near(r.Rating, 3.7, 1e-9) && Near(r.Wages, 144, 1e-9), F(r.Sales));
            s.State.Staff.Find("m1").RestToday = 0;
            s.State.Staff.Find("b1").RestToday = 1;
            s.State.Staff.Find("b2").Contract = Contracts.Part;
            r = SiNight(s);
            // b2 half a person (4 h), b3 one: 1.5 of 3 = half
            Check("5.1: half a crew (one resting, one part-time): half the sales; the part-timer is paid 4 hours", Near(r.Sales, Math.Round(160 * s.SiteSwing("park"), 2), 1e-9) && Near(r.Wages, 80 + 24 + 48, 1e-9), F(r.Sales) + " " + F(r.Wages));
            s.State.Staff.Find("b1").RestToday = 0;
            s.State.Staff.Find("b2").Contract = Contracts.Full;

            s.SetSiteMode("park", "closed");
            cash = s.Cash;
            r = SiNight(s);
            Check("5.1: closed: no sales, no wages, rent still paid", r.Sales == 0 && r.Wages == 0 && Near(cash - s.Cash, 70, 1e-9) && r.Line == "Park side (Pat m1): closed, $70 rent = -$70", r.Line);
            s.SetSiteMode("park", "run");
            foreach (string id in new[] { "m1", "b1", "b2", "b3" }) s.State.Staff.Find(id).SiteId = "";
            r = SiNight(s);
            Check("5.1: nobody there: closed", r.Sales == 0 && !r.Open && r.Line.StartsWith("Park side: closed"), r.Line);
            SiPerson(s, "n1").SiteId = "park";
            park.History.RemoveRange(0, 1);
            r = SiNight(s);
            Check("5.1: fewer than 3 days known: closed", r.Sales == 0 && !r.Open && r.Wages == 0, r.Line);
        }

        // ------------------------------------------------------------------ people

        private static void CheckSitesPeople()
        {
            Simulation s = SiTwo(5160);
            SiQuiet(s);
            Employee b = s.State.Staff.Find("b1");
            Check("5.1: the people left behind are off your grid, team and wages", b.OffGrid && !s.State.Staff.OnDuty(12, s.HasFryer).Contains(b) && s.TeamCount == 1, s.TeamCount.ToString());
            double xc = b.XpCook, xs = b.XpService;
            double cash = s.Cash;
            SiNight(s);
            Check("5.1: a day there: 480 minutes worked, XP half Cook half Service", Near(b.WorkedMinutes, 480, 1e-9) && b.XpCook > xc && Near(b.XpCook - xc, b.XpService - xs, 1e-9), F(b.XpCook - xc) + " " + F(b.XpService - xs));

            // a whole evening: paid once, streak counts, raises and contracts go on
            Simulation day = SiTwo(5161);
            CNextDay(day);
            Employee m = day.State.Staff.Find("m1");
            m.RestSetting = "manual";
            SiRun(day);
            Check("5.1: paid once and only as site wages", Near(day.LastReport.Wages, 0, 1e-9) && Near(day.LastReport.SiteWages, day.LastReport.Sites[0].Wages, 1e-9) && day.LastReport.SiteWages > 0 && m.Streak == 1 && Near(m.TotalHours, 8, 1e-9), F(day.LastReport.Wages) + " " + F(day.LastReport.SiteWages));

            // rest days: only people at the same place push each other back
            Simulation r = SiTwo(5162);
            Employee away = r.State.Staff.Find("b1");
            Employee here = SiPerson(r, "h1", 6, true);
            away.Streak = 5; here.Streak = 5;
            r.State.Staff.Find("b2").Streak = 0;
            CNextDay(r);
            Check("5.1: one rests there and one here on the same morning", away.Resting && here.Resting, away.RestToday + " " + here.RestToday);

            Simulation mv = SiTwo(5163);
            Employee h = SiPerson(mv, "h1", 6, true);
            Check("5.1: a move at midnight is at once and clears the hours", mv.MoveStaff("h1", "park") && h.SiteId == "park" && mv.State.Staff.Schedule.HoursOf("h1") == 0 && mv.TeamCount == 1, "");
            Check("5.1: ...and back", mv.MoveStaff("h1", "") && h.SiteId == "", "");
        }

        // ------------------------------------------------------------------ plans made during the day

        private static void CheckSitesPlans()
        {
            Simulation s = SiMove(5170);
            SiPerson(s, "s1", 6, true);
            SiHistory(s);
            s.State.Wallet.Cash = 9000;
            CQuietSky(s);
            string morning = SiJson(s.MorningSnapshot);
            double open = s.Cash;
            s.RentRestaurant("office", false);
            s.MoveStaff("s1", "office");
            Simulation undo = SiLoad(morning);
            Check("5.1: plans are never saved: loading the morning undoes them and the payment", undo.PlannedText == "" && undo.City.Here == "park" && !SiNow(s).Contains("\"office\""), undo.PlannedText);
            s.State.Standing.Lines.Add(new StandingLine { Product = Catalog.Products[0].Id, Packs = 1 });
            SiRun(s);
            Check("5.1: the planned lease and staff move happen at the end of that midnight; the order is for the new place",
                s.City.Here == "office" && s.ParkedSite("park") != null && s.State.Staff.Find("s1").SiteId == "park" && s.State.Staff.Find("s1").MovesTo == "" && s.PlannedText == "" && s.State.PendingOrder.Count == 0
                && s.LastReport.PlaceName == "Park side" && s.State.Sites.MovedTonight, s.City.Here + " " + s.State.Staff.Find("s1").SiteId);
            // s1 was moved to the office first, then stayed behind nowhere: the move to a place not yet rented is refused
            CNextDay(s);
            Check("5.1: the new night counts from the next midnight", s.City.NightsRented == 0 && !s.State.Sites.MovedTonight, s.City.NightsRented.ToString());

            Simulation w = SiTwo(5171);
            CNextDay(w);
            SiPerson(w, "h1");
            w.State.ChaptersCompleted = 5;
            bool planned = w.SwitchTo("park", Ids("h1"));
            string text = w.PlannedText;
            SiRun(w);
            Check("5.1: planned swap with a person coming along", planned && text == "Tonight you move to Park side, with Pat h1." && w.City.Here == "park" && w.State.Staff.Find("h1").SiteId == "" && w.State.Staff.Find("b1").SiteId == "" && w.ParkedSite("office") != null, text + " " + w.City.Here);

            Simulation k = SiTwo(5175);
            CNextDay(k);
            SiPerson(k, "h2");
            bool nothing = k.CancelPlanReason() == "Nothing is planned for tonight." && !k.CancelPlan();
            k.SwitchTo("park", Ids("h2"));
            k.MoveStaff("h2", "park");
            bool off = k.CancelPlan();
            Check("5.1: change my mind clears the planned swap and staff moves", nothing && off && k.PlannedText == "" && k.State.Sites.Coming.Count == 0 && k.State.Staff.Find("h2").MovesTo == "", k.PlannedText);
            Simulation paid = SiMove(5176);
            SiPerson(paid, "s2", 6, true);
            SiHistory(paid);
            paid.State.Wallet.Cash = 9000;
            paid.RentRestaurant("office", false);
            Check("5.1: change my mind never undoes a signed lease",
                paid.CancelPlanReason() == "The lease is signed and paid: you move tonight." && !paid.CancelPlan() && paid.State.Sites.NewLease == "office", paid.PlannedText);

            Simulation t = SiTwo(5172);
            List<string> todo = t.SiteToDoLines();
            Check("5.1: to-do is quiet with a manager and a full crew", todo.Count == 0, string.Join("|", todo));
            t.State.Staff.Find("m1").Title = "";
            t.State.Staff.Find("m1").SiteId = "";
            t.State.Staff.Find("b1").SiteId = "";
            todo = t.SiteToDoLines();
            Check("5.1: to-do lines", todo.Count == 2 && todo[0] == "Nobody manages Park side" && todo[1] == "Park side is short of 1 person", string.Join("|", todo));
            Simulation lw = SiMove(5173);
            SiPerson(lw, "p1"); SiPerson(lw, "p2");
            SiHistory(lw);
            lw.State.Stock = new Inventory();
            lw.State.Broth.Bowls = 5;
            lw.State.Stock.Receive(Catalog.HotDog, 10, 3, 10, 3);
            List<string> warn = lw.LeaveWarnings(Ids("p1"));
            Check("5.1: leaving warnings: no manager, short, broth, fresh food",
                warn.Count == 4 && warn[0].StartsWith("Nobody will manage Park side") && warn[1] == "Park side will be short of 2 people." && warn[2] == "The broth pot will be poured away." && warn[3].Contains("$10.00"), string.Join("|", warn));
        }

        // ------------------------------------------------------------------ ending leases

        private static void CheckSitesEndLease()
        {
            Simulation s = SiTwo(5180);
            Site park = s.ParkedSite("park");
            park.NightsRented = 7;
            park.FoodCredit = 33;
            park.Room.Furniture.Add(new FurnitureItemSave { Uid = 999, Id = "booth", X = 9, Z = 0.5, Paid = 100, Area = "resto_park" });
            park.Room.Stock[Catalog.Soda] = new StockSave { Qty = 12, AvgQuality = 3, AvgCost = 0.5, Batches = new List<BatchSave> { new BatchSave { Qty = 12, Quality = 3, Cost = 0.5, Nights = 20 } } };
            double deposit = park.Deposit, cash = s.Cash;
            Check("5.1: what ending a parked lease pays: deposit + half the furniture + the food not used", Near(s.EndSiteLeaseMoney("park"), deposit + 50 + 33, 1e-9), F(s.EndSiteLeaseMoney("park")));
            bool ended = s.EndSiteLease("park");
            Check("5.1: end a parked lease: the money, the dry goods and the people come to you; nobody is fired",
                ended && Near(s.Cash - cash, deposit + 83, 1e-9) && s.State.Stock.Qty(Catalog.Soda) == 12 && s.ParkedSites.Count == 0 && s.State.Staff.People.All(p => p.SiteId == "") && s.State.Staff.People.Count == 5 && s.City.Here == "office", F(s.Cash - cash));

            Simulation a = SiTwo(5181);
            SiPerson(a, "h1");
            a.City.NightsRented = 7;
            a.State.Sites.MovedTonight = true;
            Check("5.1: the lease you are in cannot end on the night you moved", a.EndLeaseReason() == "You already moved tonight.", a.EndLeaseReason());
            a.State.Sites.MovedTonight = false;
            a.State.Stock.Receive(Catalog.Soda, 6, 3, 3);
            a.State.Stock.Receive(Catalog.HotDog, 10, 3, 10, 3);
            cash = a.Cash;
            double dep = a.City.Deposit, credit = a.ParkedSite("park").FoodCredit;
            Check("5.1: end the lease you are in: at once to the parked place, not the stand, with people and dry goods",
                a.EndLeaseReason() == null && a.EndLease() && a.City.Here == "park" && a.City.Rented == "park" && a.ParkedSites.Count == 0 && a.State.Stock.Qty(Catalog.Soda) == 6 && a.State.Stock.Qty(Catalog.HotDog) == 0
                && a.State.Staff.People.All(p => p.SiteId == "") && Near(a.Cash - cash, dep + credit, 1e-9) && a.State.Sites.Active.Count == 3 && a.EndLeaseReason() != null, a.City.Here + " " + F(a.Cash - cash));
            CNextDay(a);
            Check("5.1: ...and the next morning you are still there", a.City.Here == "park" && a.AtRestaurant, a.City.Here);
        }

        // ------------------------------------------------------------------ money trouble

        private static void CheckSitesMoney()
        {
            Simulation s = SiTwo(5190);
            CNextDay(s);
            RunUntilMinute(s, 1300);
            s.State.Wallet.Cash = -2000;
            SiRun(s);
            Check("5.1: money trouble with two places: the first red night offers rescue", s.RescueOpen && !s.IsGameOver && s.LastReport.SiteLines.Count == 1, "");
            s.DeclineRescue();
            s.ClearOrder();
            s.StartNextDay();
            RunUntilMinute(s, 1300);
            s.State.Wallet.Cash = -5000;
            SiRun(s);
            Check("5.1: two red nights: game over; no more moving", s.IsGameOver && s.SwitchReason("park") == "The game is over." && s.EndSiteLeaseReason("park") == "The game is over." && s.MoveReason("b1", "") == "The game is over." && s.SiteModeReason("park", "run") == "The game is over.", s.SwitchReason("park"));
        }

        // ------------------------------------------------------------------ Chapter 6

        private static void CheckSitesChapter()
        {
            ChapterDef c = ProgressCatalog.Chapters[5];
            Check("5.1: Chapter 6 \"Two addresses\": $3,000 and the four goals", c.Name == "Two addresses" && c.Cash == 3000 && c.Goals.Select(g => g.Id).SequenceEqual(new[] { "second14", "manager1", "bothprofit", "cash15000" })
                && c.Goals[0].Target == 21       // 5.6: was 14
                && c.Goals[3].Target == 20000,   // 5.6: was 15,000
                c.Name);
            Check("5.6: a managed parked place's cleanliness is grade A, so it does not block franchising",
                InspectionResult.GradeFor((int)Math.Round(Balance.Sites.CleanManaged)) == "A", F(Balance.Sites.CleanManaged));

            Simulation n = SiTwo(5200, false);
            CNextDay(n);
            SiRun(n);
            Check("5.1: without a manager a night counts, but no manager goal", n.Progress.SecondNights == 1 && !n.Progress.ManagerRan, n.Progress.SecondNights.ToString());

            Simulation s = SiTwo(5201);
            s.State.ChaptersCompleted = 5;
            s.State.Stock.Receive(Catalog.HotDog, 60, 4, 30);
            s.State.Stock.Receive(Catalog.Soda, 60, 4, 15);
            CNextDay(s);
            s.ParkedSite("park").History.ForEach(d => { d.Sales = 2000; d.Cost = 100; });
            SiRun(s);
            Check("5.1: a profitable parked place with a manager: night counted, manager goal and both-profit",
                s.Progress.SecondNights == 1 && s.Progress.ManagerRan && s.LastReport.Sites[0].Net > 0 && s.ProfitToday - s.LastReport.Sites[0].Net > 1 && s.Progress.BothProfit, F(s.LastReport.Sites[0].Net) + " own " + F(s.ProfitToday - s.LastReport.Sites[0].Net));
            Check("5.1: ...the progress fields are saved", SiNow(s).Contains("secondNights") && SiNow(s).Contains("managerRan"), "");

            Simulation g = SiTwo(5202);
            g.State.ChaptersCompleted = 5;
            foreach (int nights in new[] { Balance.Sites.GoalNights - 1 })
            {
                SiProgress(g, nights, true, true);
                g.State.Wallet.Cash = Balance.Sites.GoalCash;
                g.CheckProgressNow();
            }
            Check("5.1: " + (Balance.Sites.GoalNights - 1) + " nights are not enough", g.State.ChaptersCompleted == 5 && !g.Progress.GoalDone("second14") && g.Progress.GoalDone("manager1") && g.Progress.GoalDone("bothprofit") && g.Progress.GoalDone("cash15000"), "");
            SiProgress(g, Balance.Sites.GoalNights, true, true);
            double cash = g.Cash;
            g.CheckProgressNow();
            Check("5.1: night " + Balance.Sites.GoalNights + " finishes Chapter 6: +$3,000 and a third location", g.State.ChaptersCompleted == 6 && Near(g.Cash - cash, 3000, 1e-9) && g.MaxSites == 3, F(g.Cash - cash));
            g.CheckProgressNow();
            Check("5.1: the reward comes once", Near(g.Cash - cash, 3000, 1e-9), "");
            Simulation h = SiTwo(5203);
            h.State.ChaptersCompleted = 5;
            SiProgress(h, Balance.Sites.GoalNights, false, false);
            h.State.Wallet.Cash = Balance.Sites.GoalCash - 1;
            h.CheckProgressNow();
            Check("5.1: each goal is needed: no manager, no both-profit, " + Simulation.Dollars(Balance.Sites.GoalCash - 1), h.State.ChaptersCompleted == 5 && h.Progress.GoalDone("second14") && !h.Progress.GoalDone("manager1") && !h.Progress.GoalDone("bothprofit") && !h.Progress.GoalDone("cash15000"), "");
        }

        private static void SiProgress(Simulation sim, int nights, bool manager, bool both)
        {
            typeof(Progress).GetProperty("SecondNights").GetSetMethod(true).Invoke(sim.Progress, new object[] { nights });
            typeof(Progress).GetProperty("ManagerRan").GetSetMethod(true).Invoke(sim.Progress, new object[] { manager });
            typeof(Progress).GetProperty("BothProfit").GetSetMethod(true).Invoke(sim.Progress, new object[] { both });
        }

        // ------------------------------------------------------------------ silly saves

        private static void CheckSitesSilly()
        {
            Simulation s = SiTwo(5210);
            CNextDay(s);
            string good = SiJson(s.MorningSnapshot);
            JObject root = JObject.Parse(good);
            JArray parked = (JArray)root["state"]["sites"]["parked"];
            JObject park = (JObject)parked[0];
            JObject unknown = (JObject)park.DeepClone(); unknown["place"] = "moon";
            JObject own = (JObject)park.DeepClone(); own["place"] = "office";
            JObject twice = (JObject)park.DeepClone();
            JObject low = (JObject)park.DeepClone(); low["place"] = "lowrent"; low["room"] = null; low["history"] = null; low["nightsRented"] = -5; low["deposit"] = 1e12; low["mode"] = "banana"; low["foodCredit"] = -3;
            JObject third = (JObject)park.DeepClone(); third["place"] = "nightlife";
            park["room"]["repHistory"] = null; park["room"]["known"] = null; park["room"]["prep"] = null; park["room"]["stock"] = null;
            park["history"][0]["factor"] = 0; park["history"][0]["sales"] = -100;
            parked.Insert(0, unknown); parked.Add(own); parked.Add(twice); parked.Add(low); parked.Add(third); parked.Add(JValue.CreateNull());
            foreach (JObject p in (JArray)root["state"]["staff"]) if ((string)p["id"] == "b1") p["siteId"] = "moon"; else if ((string)p["id"] == "relative") p["siteId"] = "park";
            Simulation l = SiLoad(root.ToString());
            Check("5.1: silly sites: unknown, repeated and own street dropped, two parked at most", l.ParkedSites.Select(x => x.Place).OrderBy(x => x).SequenceEqual(new[] { "lowrent", "park" }), string.Join(",", l.ParkedSites.Select(x => x.Place)));
            Site lw = l.ParkedSite("lowrent");
            Check("5.1: ...numbers clamped, odd mode is run", lw.NightsRented == 0 && lw.Deposit == 2000 && lw.Mode == "run" && lw.FoodCredit == 0 && l.ParkedSite("park").History[0].Factor == 1 && l.ParkedSite("park").History[0].Sales == 0, F(lw.Deposit));
            Check("5.1: ...a person whose place is gone comes back, the relative is never away", l.State.Staff.Find("b1").SiteId == "" && l.State.Staff.Find("relative").SiteId == "", "");
            SiMidnight(l);
            bool a = l.SwitchTo("lowrent");
            l.State.Sites.MovedTonight = false;
            bool b = l.SwitchTo("park");
            Check("5.1: ...and both silly places can still be visited", a && b && l.City.Here == "park" && l.Furniture.Count > 0, l.City.Here);

            JObject noLease = JObject.Parse(good);
            ((JObject)noLease["state"]).Remove("city");
            Simulation n = SiLoad(noLease.ToString());
            Check("5.1: without a restaurant of your own nothing is parked and everybody is with you", n.ParkedSites.Count == 0 && n.State.Staff.People.All(p => p.SiteId == ""), "");
            JObject nul = JObject.Parse(good);
            nul["state"]["sites"]["parked"] = null; nul["state"]["sites"]["active"] = null;
            Check("5.1: null lists are empty", SiLoad(nul.ToString()).ParkedSites.Count == 0, "");
        }
    }
}
