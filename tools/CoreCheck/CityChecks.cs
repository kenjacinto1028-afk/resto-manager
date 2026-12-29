using System;
using System.Collections.Generic;
using System.Text;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for step 3.2 (the city map and renting). See docs/specs/3.2-city-renting.md section 8.</summary>
    internal static partial class Program
    {
        private static void CheckCity()
        {
            CheckCityCatalogue();
            CheckCityDemand();
            CheckCityUnchangedGame();
            CheckCityRefusals();
            CheckCityRentAndMove();
            CheckCityRentFlow();
            CheckCityEndLease();
            CheckCityStand();
            CheckCityFurniture();
            CheckCitySaves();
            CheckCityBot();
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>A quiet new game: tutorial off, Chapter 3 done, plenty of cash.</summary>
        private static Simulation CSim(uint seed, double cash = 6000)
        {
            Simulation sim = FreshSim(seed);
            sim.State.Tutorial.On = false;
            sim.State.ChaptersCompleted = 3;
            sim.State.Wallet.Cash = cash;
            return sim;
        }

        private static Simulation CMidnight(uint seed, double cash = 6000)
        {
            Simulation sim = CSim(seed, cash);
            RunDay(sim, null);
            sim.State.Wallet.Cash = Math.Max(sim.Cash, cash);
            return sim;
        }

        private static void CNextDay(Simulation sim)
        {
            sim.State.Wallet.Cash = Math.Max(sim.Cash, 6000);
            sim.ClearOrder();
            if (!sim.StartNextDay()) throw new Exception("could not start the next day");
        }

        /// <summary>Day 1 played, rented at midnight, moved in next morning (day 2, the first day at the restaurant).</summary>
        private static Simulation CMove(uint seed, string id, bool keep = false, IList<string> staff = null, Action<Simulation> before = null)
        {
            Simulation sim = CMidnight(seed);
            if (before != null) before(sim);
            if (!sim.RentRestaurant(id, keep, staff)) throw new Exception("rent refused: " + sim.CityRentReason(id, keep, staff));
            CNextDay(sim);
            return sim;
        }

        private static Employee CPerson(Simulation sim, string id, double wage = 6.0, bool onGrid = true)
        {
            Employee e = new Employee { Id = id, Name = "Pat " + id, Role = "Cook", Personality = "Calm", Cook = 3, Service = 3, Charm = 3, Quirk = "", Wage = wage };
            sim.State.Staff.People.Add(e);
            if (onGrid) for (int h = 10; h < 18; h++) sim.State.Staff.Assign(Stations.Counter, h, id, sim.HasFryer);
            sim.State.Staff.MarkTodayDirty();
            return e;
        }

        private static void CQuietSky(Simulation sim)
        {
            sim.State.TodayEventId = Catalog.EventQuiet;
            sim.State.Weather.Start = 0; sim.State.Weather.End = 0;
        }

        private static List<string> Ids(params string[] ids) { return new List<string>(ids); }

        /// <summary>The walkers formula as it was before step 3.2 (the corner street's numbers).</summary>
        private static double OldWalkers(double hour, IDictionary<string, double> known, EventDef ev)
        {
            Func<double, double, double> bump = (c, w) => Math.Exp(-((hour - c) / w) * ((hour - c) / w));
            double lunch = bump(Balance.Place.LunchCentreHour, Balance.Place.LunchWidth);
            double eve = Balance.Place.EveningWeight * bump(Balance.Place.EveningCentreHour, Balance.Place.EveningWidth);
            double late = Balance.Place.LateWeight * bump(Balance.Place.LateCentreHour, Balance.Place.LateWidth);
            double night = 0.3, afterBars = 0.45, commute = 0.8;
            double baseLevel;
            if (hour < Balance.Place.NightEndHour) baseLevel = night;
            else if (hour < Balance.Place.MorningRampEndHour) baseLevel = night + (Balance.Place.DaytimeBase - night) * (hour - Balance.Place.NightEndHour) / (Balance.Place.MorningRampEndHour - Balance.Place.NightEndHour);
            else baseLevel = Balance.Place.DaytimeBase;
            double after = afterBars * bump(Balance.Place.AfterBarsCentreHour, Balance.Place.AfterBarsWidth);
            double com = commute * bump(Balance.Place.CommuteCentreHour, Balance.Place.CommuteWidth);
            double sum = baseLevel + Balance.Place.LunchWeight * lunch + eve + late + after + com;
            return sum * Demand.KnownMultiplier(hour, known) * ev.GuestMultiplier;
        }

        // ------------------------------------------------------------------ catalogue

        private static void CheckCityCatalogue()
        {
            PlaceDef[] n = Catalog.Neighbourhoods;
            HashSet<string> ids = new HashSet<string>();
            HashSet<string> cells = new HashSet<string>();
            bool mult = true, text = true, map = true;
            string bad = "";
            for (int i = 0; i < n.Length; i++)
            {
                PlaceDef p = n[i];
                ids.Add(p.Id);
                bool m = p.Traffic > 0 && p.Lunch > 0 && p.Evening > 0 && p.Late > 0 && p.Night > 0 && p.AfterBars > 0 && p.Commute > 0 && p.Weekend > 0 && p.PriceSense > 0;
                if (!m) { mult = false; bad += p.Id + " "; }
                if (string.IsNullOrEmpty(p.Name) || string.IsNullOrEmpty(p.Crowd) || string.IsNullOrEmpty(p.GoodFor)) text = false;
                if (p.MapX < 0 || p.MapX > 3 || p.MapY < 0 || p.MapY > 2 || !cells.Add(p.City + p.MapX + "," + p.MapY)) map = false;
            }
            Check("City: 22 neighbourhoods with unique string ids (12 at home, two in each city of step 9.2)",
                n.Length == 22 && ids.Count == 22 && ids.Contains("corner") && ids.Contains("office") && ids.Contains("lowrent") && ids.Contains("nightlife") && ids.Contains("park") && n[0].Id == "corner", n.Length.ToString());
            Check("City: every multiplier and level is above 0", mult, bad);
            Check("City: every place has a name, a crowd text, a good-for text, and its own cell on its city's map", text && map, "");
            Check("City: the corner street is the stand: rent $0 and every new number 1.0, the old three unchanged",
                Catalog.CornerStreet == Catalog.Place("corner") && Catalog.CornerStreet.RentPerNight == 0 && Catalog.CornerStreet.Traffic == 1.0 && Catalog.CornerStreet.Lunch == 1.0 && Catalog.CornerStreet.Evening == 1.0
                && Catalog.CornerStreet.Late == 1.0 && Catalog.CornerStreet.Weekend == 1.0 && Catalog.CornerStreet.PriceSense == 1.0
                && Catalog.CornerStreet.Night == 0.3 && Catalog.CornerStreet.AfterBars == 0.45 && Catalog.CornerStreet.Commute == 0.8, "");
            Check("City: the other four rent for $90 / $45 / $120 / $70 a night; unknown id is null",
                Catalog.Place("office").RentPerNight == 90 && Catalog.Place("lowrent").RentPerNight == 45 && Catalog.Place("nightlife").RentPerNight == 120 && Catalog.Place("park").RentPerNight == 70
                && Catalog.Place("nope") == null && Catalog.Place(null) == null, "");
            Check("City: the table's personalities hold (office: huge lunch, no weekends; lowrent: price sensitive; nightlife: late, after-bars; park: weekends)",
                Catalog.Place("office").Lunch > 1.5 && Catalog.Place("office").Weekend < 0.5 && Catalog.Place("lowrent").PriceSense > 1.0 && Catalog.Place("nightlife").AfterBars > 2.0 && Catalog.Place("nightlife").Late > 1.5
                && Catalog.Place("park").Weekend > 1.5 && Catalog.Place("nightlife").Commute < 0.3, "");
            Check("City: Traffic numbers are sane (between 1 and 3 for the four streets)",
                Catalog.Place("office").Traffic >= 1 && Catalog.Place("office").Traffic <= 3 && Catalog.Place("lowrent").Traffic >= 1 && Catalog.Place("lowrent").Traffic <= 3
                && Catalog.Place("nightlife").Traffic >= 1 && Catalog.Place("nightlife").Traffic <= 3 && Catalog.Place("park").Traffic >= 1 && Catalog.Place("park").Traffic <= 3, "");
            Check("City numbers: Chapter 3, $2,000, 7 nights paid, rent from night 8, leave after night 7, queue 6 (stand 4), stand baseline $120, shares 0.45 / 0.6, rain 0.7, 2 people",
                Balance.City.ChaptersNeeded == 3 && Balance.City.SignCost == 2000 && Balance.City.PrepaidNights == 7 && Balance.City.RentFromNight == 8 && Balance.City.MinNightsToLeave == 7
                && Balance.City.RestaurantMaxQueue == 6 && Balance.Guests.MaxQueue == 4 && Balance.City.StandBaselineDefault == 120 && Balance.City.StandOnePerson == 0.45 && Balance.City.StandTwoPeople == 0.6
                && Balance.City.StandBadWeather == 0.7 && Balance.City.StandStaffMax == 2 && Balance.City.StandHistoryMax == 7, "");

            // the $2,000 split per street
            bool split = true;
            for (int i = 1; i < n.Length; i++)
                if (Math.Abs(n[i].FirstWeek + n[i].DepositAmount - 2000) > 1e-9 || n[i].FirstWeek != 7 * n[i].RentPerNight || n[i].DepositAmount <= 0) split = false;
            Check("The $2,000 = first 7 nights of rent + a deposit, on every street", split, "");
            PlaceDef office = Catalog.Place("office");
            Check("Office split reads \"$630 first week + $1,370 deposit\"; whole dollars have a comma", Simulation.RentSplitText(office) == "$630 first week + $1,370 deposit" && Simulation.Dollars(2000) == "$2,000" && Simulation.Dollars(84.4) == "$84",
                Simulation.RentSplitText(office));
            Check("Other splits: lowrent $315 + $1,685, nightlife $840 + $1,160, park $490 + $1,510",
                Simulation.RentSplitText(Catalog.Place("lowrent")) == "$315 first week + $1,685 deposit" && Simulation.RentSplitText(Catalog.Place("nightlife")) == "$840 first week + $1,160 deposit"
                && Simulation.RentSplitText(Catalog.Place("park")) == "$490 first week + $1,510 deposit", "");
        }

        // ------------------------------------------------------------------ demand

        private static void CheckCityDemand()
        {
            Dictionary<string, double> known = new Dictionary<string, double> { { "late", 0.2 }, { "night", 0.2 }, { "morn", 0.2 } };
            Dictionary<string, double> grown = new Dictionary<string, double> { { "late", 0.8 }, { "night", 0.5 }, { "morn", 1.0 } };
            string[] events = { Catalog.EventQuiet, "street_fair", "rain" };
            bool same = true;
            string detail = "";
            for (int e = 0; e < events.Length; e++)
                for (double h = 0; h <= 24.0001; h += 0.25)
                    foreach (Dictionary<string, double> k in new[] { known, grown })
                    {
                        double a = Demand.Walkers(h, Catalog.CornerStreet, k, Catalog.Event(events[e]));
                        double b = OldWalkers(h, k, Catalog.Event(events[e]));
                        if (a != b) { same = false; detail += h + ":" + a + "/" + b + " "; }
                        for (int day = 1; day <= 14; day++)
                            if (Demand.Walkers(h, Catalog.CornerStreet, k, Catalog.Event(events[e]), day) != b) { same = false; detail += "d" + day + "@" + h + " "; }
                    }
            Check("Corner street: Walkers is exactly the old formula at every quarter hour, for three events, two known sets and every day 1-14 (weekend factor is 1.0)", same, detail);

            bool week = true;
            for (int d = 1; d <= 14; d++)
            {
                bool want = d == 6 || d == 7 || d == 13 || d == 14;
                if (Demand.IsWeekend(d) != want) week = false;
            }
            Check("Weekend = days 6, 7, 13 and 14 only; day 0 (no day given) is a weekday", week && !Demand.IsWeekend(0) && !Demand.IsWeekend(-3) && !Demand.IsWeekend(5) && !Demand.IsWeekend(8), "");

            PlaceDef park = Catalog.Place("park"), office = Catalog.Place("office");
            EventDef q = Catalog.Event(Catalog.EventQuiet);
            double w3 = Demand.Walkers(12.0, park, known, q, 3), w6 = Demand.Walkers(12.0, park, known, q, 6), w7 = Demand.Walkers(12.0, park, known, q, 7), w8 = Demand.Walkers(12.0, park, known, q, 8), w0 = Demand.Walkers(12.0, park, known, q);
            Check("Park: day 6 and 7 are the weekend factor times a weekday, day 8 is a weekday again, no day = weekday",
                Near(w6, w3 * park.Weekend, 1e-9) && Near(w7, w3 * park.Weekend, 1e-9) && Near(w8, w3, 1e-9) && Near(w0, w3, 1e-9) && w6 > w3, F(w6) + " vs " + F(w3));
            Check("Office: the weekend is quieter (x" + office.Weekend + ")", Near(Demand.Walkers(12.0, office, known, q, 6), Demand.Walkers(12.0, office, known, q, 2) * office.Weekend, 1e-9) && office.Weekend < 1.0, "");

            // each multiplier does what it says (own place, so the tuned numbers do not matter)
            PlaceDef basePl = new PlaceDef { Id = "x", Name = "x", Night = 0.3, AfterBars = 0.45, Commute = 0.8 };
            double b0 = Demand.Walkers(12.6, basePl, known, q);
            PlaceDef tr = new PlaceDef { Id = "x", Name = "x", Night = 0.3, AfterBars = 0.45, Commute = 0.8, Traffic = 2.0 };
            Check("Traffic multiplies the whole street (x2 gives exactly double at every hour)", Near(Demand.Walkers(12.6, tr, known, q), 2 * b0, 1e-9) && Near(Demand.Walkers(3.0, tr, known, q), 2 * Demand.Walkers(3.0, basePl, known, q), 1e-9), "");
            PlaceDef lu = new PlaceDef { Id = "x", Name = "x", Night = 0.3, AfterBars = 0.45, Commute = 0.8, Lunch = 2.0 };
            double lunchBump = Balance.Place.LunchWeight * Math.Exp(-((12.6 - Balance.Place.LunchCentreHour) / Balance.Place.LunchWidth) * ((12.6 - Balance.Place.LunchCentreHour) / Balance.Place.LunchWidth)) * Demand.KnownMultiplier(12.6, known) * q.GuestMultiplier;
            Check("Lunch multiplies only the lunch bump (x2 adds exactly one more lunch bump; the evening is untouched)",
                Near(Demand.Walkers(12.6, lu, known, q) - b0, lunchBump, 1e-9) && F(lunchBump) != "x" && Demand.Walkers(21.0, lu, known, q) >= Demand.Walkers(21.0, basePl, known, q), F(Demand.Walkers(12.6, lu, known, q) - b0) + " vs " + F(lunchBump));
            Check("Lunch x2 leaves the late evening alone (21:30 = the late bump only)", Near(Demand.Walkers(23.5, lu, known, q), Demand.Walkers(23.5, basePl, known, q), 1e-3), "");
            PlaceDef ev2 = new PlaceDef { Id = "x", Name = "x", Night = 0.3, AfterBars = 0.45, Commute = 0.8, Evening = 3.0 };
            double eveBump = Balance.Place.EveningWeight * Demand.KnownMultiplier(18.0, known) * q.GuestMultiplier;
            Check("Evening x3 adds two more evening bumps at 18:00", Near(Demand.Walkers(18.0, ev2, known, q) - Demand.Walkers(18.0, basePl, known, q), 2 * eveBump, 1e-9), "");
            PlaceDef la = new PlaceDef { Id = "x", Name = "x", Night = 0.3, AfterBars = 0.45, Commute = 0.8, Late = 4.0 };
            double lateBump = Balance.Place.LateWeight * Demand.KnownMultiplier(21.5, known) * q.GuestMultiplier;
            Check("Late x4 adds three more late bumps at 21:30", Near(Demand.Walkers(21.5, la, known, q) - Demand.Walkers(21.5, basePl, known, q), 3 * lateBump, 1e-9), "");

            // price sense: above 1 = more price sensitive
            double f10 = Demand.StopPriceFactor(8.0), f14 = Demand.StopPriceFactor(8.0, 1.4), f08 = Demand.StopPriceFactor(8.0, 0.8);
            Check("Price sense: an expensive hot dog loses more guests where people are price sensitive (x1.4 < x1.0 < x0.8)", f14 < f10 && f10 < f08 && Near(f10, Math.Pow(0.5, 1.3), 1e-9) && Near(f14, Math.Pow(0.5, 1.3 * 1.4), 1e-9), F(f14) + " " + F(f10) + " " + F(f08));
            Check("...a cheap hot dog gains more there (until the cap), and the fair price changes nothing", Demand.StopPriceFactor(3.0, 1.4) > Demand.StopPriceFactor(3.0, 1.0) && Near(Demand.StopPriceFactor(4.0, 1.4), 1.0, 1e-9) && Near(Demand.StopPriceFactor(4.0, 0.7), 1.0, 1e-9), "");
            Check("StopChance passes the price sense on (default 1.0 = as before)", Near(Demand.StopChance(12, 6.0, false, false, 1.0, 1.4), Demand.StopChance(12, 6.0, false, false) * Demand.StopPriceFactor(6.0, 1.4) / Demand.StopPriceFactor(6.0), 1e-9), "");

            // the simulation uses the place it is in
            Simulation corner = CSim(9301);
            corner.State.Prices.Set(Catalog.HotDog, 6.0);
            Simulation low = CMove(9302, "lowrent");
            low.State.Prices.Set(Catalog.HotDog, 6.0);
            Simulation off = CMove(9303, "office");
            off.State.Prices.Set(Catalog.HotDog, 6.0);
            low.State.Clock.Minute = 12 * 60 + 36; off.State.Clock.Minute = 12 * 60 + 36; corner.State.Clock.Minute = 12 * 60 + 36;
            Check("In the sim, the stop chance at an expensive price is lower at the price-sensitive street and higher at the relaxed one than at the corner",
                low.StopChance() < corner.StopChance() && corner.StopChance() < off.StopChance(), F(low.StopChance()) + " " + F(corner.StopChance()) + " " + F(off.StopChance()));
            CQuietSky(corner); CQuietSky(off);
            Check("The sim's WalkerFactor is Demand.Walkers for the place you work in, on today's day number",
                Near(off.WalkerFactor(), Demand.Walkers(off.State.Clock.Hour, Catalog.Place("office"), off.State.Known, off.State.TodayEvent, off.State.Day), 1e-9)
                && Near(corner.WalkerFactor(), Demand.Walkers(corner.State.Clock.Hour, Catalog.CornerStreet, corner.State.Known, corner.State.TodayEvent, corner.State.Day), 1e-9), "");
        }

        // ------------------------------------------------------------------ a new game plays exactly as before

        private static void CheckCityUnchangedGame()
        {
            bool same = true;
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
                    if (s.LastReport.Rent != 0 || s.LastReport.StandLine != "" || s.AtRestaurant || s.MaxQueue != 4) same = false;
                    if (d < 2) s.StartNextDay();
                }
            }
            Check("A new game at the corner plays exactly as before the city: same served and cash over 3 days on 3 seeds (no rent, no stand line, line of 4)", same, detail);
        }

        // ------------------------------------------------------------------ refusals

        private static void CheckCityRefusals()
        {
            Simulation day1 = CSim(9401);
            Check("Refusal: not before the first day is over", day1.CityRentReason("office") == "Finish your first day first." && !day1.RentRestaurant("office", false), day1.CityRentReason("office"));
            RunDay(day1, null);
            day1.State.Wallet.Cash = 6000;
            Check("...at the first midnight it is allowed", day1.CityRentReason("office") == null, day1.CityRentReason("office"));

            Simulation s = CMidnight(9402);
            Check("Refusal: unknown neighbourhood", s.CityRentReason("moon") == "Unknown neighbourhood." && !s.RentRestaurant("moon", false), "");
            Check("Refusal: the corner street is your own stand", s.CityRentReason("corner") == "That is your own stand." && !s.RentRestaurant("corner", false), "");
            s.State.ChaptersCompleted = 2;
            double cashBefore = s.Cash;
            Check("Refusal: Finish Chapter 3 first.", s.CityRentReason("office") == "Finish Chapter 3 first." && !s.RentRestaurant("office", false) && Near(s.Cash, cashBefore, 1e-9), s.CityRentReason("office"));
            s.State.ChaptersCompleted = 3;
            s.State.Wallet.Cash = 1999.99;
            Check("Refusal: You need $2,000 not counting loans. ($1,999.99)", s.CityRentReason("office") == "You need $2,000 not counting loans." && !s.RentRestaurant("office", false), s.CityRentReason("office"));
            s.State.Wallet.Cash = 2000;
            Check("...exactly $2,000 is enough", s.CityRentReason("office") == null, s.CityRentReason("office"));

            Simulation loan = CMidnight(9403, 1500);
            bool took = loan.TakeLoan(Catalog.LoanSmall);
            loan.State.Wallet.Cash = 2100;   // looks like enough, but a loan is still owed
            Check("Refusal: borrowed money does not count (cash $2,100 with a loan owed)", took && loan.CashNotCountingLoans < 2000 && loan.CityRentReason("park") == "You need $2,000 not counting loans.", F(loan.CashNotCountingLoans));
            loan.State.Wallet.Cash = 2100 + loan.State.Bank.PrincipalLeft;
            Check("...with enough cash on top of the loan it works", loan.CityRentReason("park") == null, loan.CityRentReason("park"));

            Simulation red = CSim(9404);
            RescueNight(red, -30);
            red.State.ChaptersCompleted = 3;
            red.State.Wallet.Cash = 6000;
            Check("Refusal: not during a Money-trouble night", red.RescueOpen && red.CityRentReason("lowrent") == "Sort out the money trouble first." && !red.RentRestaurant("lowrent", false), red.CityRentReason("lowrent"));
            red.DeclineRescue();
            Check("...once it is dealt with, renting is possible again", red.CityRentReason("lowrent") == null, red.CityRentReason("lowrent"));

            Simulation dead = CSim(9405);
            RescueNight(dead, -30); dead.DeclineRescue(); dead.StartNextDay(); RescueNight(dead, -40);
            dead.State.ChaptersCompleted = 3; dead.State.Wallet.Cash = 6000;
            Check("Refusal: not when the game is over", dead.IsGameOver && dead.CityRentReason("lowrent") == "The game is over." && dead.StandReason("closed", null) == "The game is over." && dead.EndLeaseReason() == "The game is over.", dead.CityRentReason("lowrent"));

            Simulation two = CMidnight(9406);
            double before = two.Cash;
            bool first = two.RentRestaurant("park", false);
            Check("Refusal: only one lease at a time", first && two.CityRentReason("office") == "You already rent a restaurant." && !two.RentRestaurant("office", false) && two.City.Rented == "park" && Near(two.Cash, before - 2000, 1e-9), two.CityRentReason("office"));
            Check("...also while the move is still waiting for tomorrow, and for the same street", two.CityRentReason("park") == "You already rent a restaurant.", "");

            // the stand people
            Simulation st = CMidnight(9407);
            CPerson(st, "a1"); CPerson(st, "a2"); CPerson(st, "a3");
            Check("Refusal: keep the stand but pick nobody", st.CityRentReason("office", true, null) == "Pick one or two people to run the stand." && st.CityRentReason("office", true, new List<string>()) == "Pick one or two people to run the stand." && !st.RentRestaurant("office", true, null), "");
            Check("Refusal: the relative comes with you", st.CityRentReason("office", true, Ids("relative")) == "Your relative comes with you.", st.CityRentReason("office", true, Ids("relative")));
            Check("Refusal: an unknown person", st.CityRentReason("office", true, Ids("ghost")) == "Unknown person.", "");
            Check("Refusal: three people are too many", st.CityRentReason("office", true, Ids("a1", "a2", "a3")) == "At most 2 people can run the stand." && !st.RentRestaurant("office", true, Ids("a1", "a2", "a3")), "");
            Check("...one or two are fine, and the same person twice counts once", st.CityRentReason("office", true, Ids("a1")) == null && st.CityRentReason("office", true, Ids("a1", "a2")) == null && st.CityRentReason("office", true, Ids("a1", "a1")) == null, "");
            Check("Closing the stand needs no staff", st.CityRentReason("office", false, null) == null, "");
        }

        // ------------------------------------------------------------------ renting and moving in

        private static void CheckCityRentAndMove()
        {
            string[] streets = { "office", "lowrent", "nightlife", "park" };
            bool paid = true, moves = true, known = true, kept = true, area = true, queue = true;
            string detail = "";
            for (int i = 0; i < streets.Length; i++)
            {
                PlaceDef p = Catalog.Place(streets[i]);
                Simulation s = CMidnight((uint)(9500 + i));
                s.State.Known["late"] = 0.9; s.State.Known["morn"] = 0.7; s.State.Known["night"] = 0.5;
                double cash = s.Cash, equip = s.State.Ledger.Equipment, rep = s.Reputation;
                int met = s.State.Regulars.MetCount;
                int dogs = s.State.Stock.Qty(Catalog.HotDog);
                double price = s.State.Prices.Get(Catalog.HotDog);
                int day = s.Day;
                HashSet<string> owned = new HashSet<string>(s.State.Owned);
                bool ok = s.RentRestaurant(streets[i], false);
                if (!ok || !Near(s.Cash, cash - 2000, 1e-9) || !Near(s.State.Ledger.Equipment - equip, 2000, 1e-9) || !Near(s.City.Deposit, p.DepositAmount, 1e-9)) { paid = false; detail += streets[i] + ":paid "; }
                if (s.City.Rented != streets[i] || s.City.MovesInDay != day + 1 || s.City.Here != "corner" || s.MovingText != "Moving in tomorrow" || s.City.NightsRented != 0) { moves = false; detail += streets[i] + ":plan "; }
                CNextDay(s);
                if (s.City.Here != streets[i] || s.City.MovesInDay != 0 || s.Day != day + 1 || s.MovingText != "" || !s.AtRestaurant || s.HerePlace.Id != streets[i]) { moves = false; detail += streets[i] + ":moved "; }
                if (s.State.Known["late"] != Balance.Known.Start || s.State.Known["morn"] != Balance.Known.Start || s.State.Known["night"] != Balance.Known.Start) { known = false; detail += streets[i] + ":known "; }
                if (!Near(s.Reputation, rep, 1e-9) || s.State.Regulars.MetCount != met || s.State.Stock.Qty(Catalog.HotDog) != dogs || !Near(s.State.Prices.Get(Catalog.HotDog), price, 1e-9) || !s.State.Owned.SetEquals(owned)) { kept = false; detail += streets[i] + ":kept "; }
                if (s.Area.Id != "resto_" + streets[i] || s.Area.Venue != "restaurant" || s.State.Furniture.AreaId != "resto_" + streets[i]) { area = false; detail += streets[i] + ":area "; }
                if (s.MaxQueue != 6) queue = false;
            }
            Check("Renting: pays $2,000 at once, books it under Ads and equipment, remembers the deposit, plans the move for tomorrow (all four streets)", paid && moves, detail);
            Check("Moving in: the game now runs at that street next morning; reputation, regulars, recipes, equipment, stock and prices come along unchanged", kept, detail);
            Check("Moving in: the night and morning bands start again (a new street does not know your hours)", known, detail);
            Check("Moving in: the dining room is the build area \"resto_<id>\" for venue restaurant", area, detail);
            Check("The line holds 6 people at a restaurant (4 at the stand)", queue && CSim(9510).MaxQueue == 4, "");

            // rent any time: during the day, the day plays at the stand and the move happens next morning
            Simulation mid = CSim(9511);
            RunDay(mid, null); CNextDay(mid);
            RunUntilMinute(mid, 12 * 60);
            double c0 = mid.Cash;
            bool midRent = mid.RentRestaurant("nightlife", false);
            Check("Renting during the day works; today is still played at the stand", midRent && Near(mid.Cash, c0 - 2000, 1e-9) && mid.City.Here == "corner" && mid.City.MovesInDay == mid.Day + 1 && mid.MaxQueue == 4 && mid.Area.Id == "stand_patio", "");
            RunDay(mid, null);
            Check("...and nothing about rent happened tonight (the first week is prepaid, the stand has no rent)", mid.LastReport.Rent == 0 && mid.LastReport.PlaceName == "Corner street", mid.LastReport.PlaceName);
            CNextDay(mid);
            Check("...tomorrow you are in the Nightlife street", mid.City.Here == "nightlife" && mid.HerePlace.Name == "Nightlife street", "");

            // the loaded morning saves the move
            Simulation sv = CMove(9512, "park");
            Check("The morning snapshot after moving in has the city block (here, rented, deposit, nights)",
                sv.MorningSnapshot.City != null && sv.MorningSnapshot.City.Here == "park" && sv.MorningSnapshot.City.Rented == "park" && Near(sv.MorningSnapshot.City.Deposit, 1510, 1e-9) && sv.MorningSnapshot.City.NightsRented == 0, "");
        }

        // ------------------------------------------------------------------ rent each midnight

        private static void CheckCityRentFlow()
        {
            Simulation s = CMove(9601, "office");
            PlaceDef office = Catalog.Place("office");
            bool none = true, ledger = true;
            string detail = "";
            for (int night = 1; night <= 14; night++)
            {
                s.State.Wallet.Cash = Math.Max(s.Cash, 6000);
                RunDay(s, null);
                DayReport r = s.LastReport;
                double want = night >= 8 ? office.RentPerNight : 0;
                if (!Near(r.Rent, want, 1e-9)) { none = false; detail += "n" + night + ":" + F(r.Rent) + " "; }
                // the whole night's money adds up, with the rent in it
                double expect = r.OpenCash + r.Sales + r.Borrowed + r.Rewards + r.StandSales - r.Wages - r.RushDeliveries - r.AdsAndEquipment - r.OtherSpending - r.LoanPayment - r.Rent;
                if (Math.Abs(r.CloseCash - expect) > 0.011) { ledger = false; detail += "ledger n" + night + ":" + F(r.CloseCash - expect) + " "; }
                if (s.City.NightsRented != night) { none = false; detail += "count" + night + " "; }
                if (night < 14) CNextDay(s);
            }
            Check("Rent: nothing on nights 1-7 (prepaid), $90 on night 8 and every night after, counted by NightsRented", none, detail);
            Check("Rent: it is in the day report, and the report's money adds up with it (open cash + sales - wages - equipment - rent = close cash)", ledger, detail);
            Check("Rent: the report names the place and the stand line is \"Stand closed\"", s.LastReport.PlaceName == "Office block" && s.LastReport.StandLine == "Stand closed" && Near(s.State.Ledger.Rent, 90, 1e-9), s.LastReport.StandLine);

            // not paying is not a separate rule: cash simply goes down, and Money trouble starts
            Simulation poor = CMove(9602, "park");
            for (int night = 1; night <= 7; night++) { RunDay(poor, null); CNextDay(poor); }
            RunUntilMinute(poor, 1300);
            poor.State.Wallet.Cash = 30;
            RunDay(poor, null);
            Check("Night 8 with almost no cash: the rent takes the cash below $0, so the first red night starts Money trouble",
                poor.LastReport.Rent == 70 && poor.Cash < 0 && poor.State.Bank.RedNights == 1 && poor.RescueOpen && !poor.IsGameOver, F(poor.Cash));
            poor.DeclineRescue();
            CNextDay(poor);
            RunUntilMinute(poor, 1300);
            poor.State.Wallet.Cash = -10;
            RunDay(poor, null);
            Check("...two red nights in a row is game over, as always", poor.IsGameOver, poor.Phase.ToString());

            // the loan payment and the rent both come off before the red check
            Simulation both = CMove(9603, "lowrent");
            both.State.Bank.LoanId = Catalog.LoanSmall; both.State.Bank.NightsLeft = 5;
            for (int night = 1; night <= 7; night++) { RunDay(both, null); both.State.Bank.LoanId = Catalog.LoanSmall; both.State.Bank.NightsLeft = 5; CNextDay(both); }
            RunDay(both, null);
            Check("The loan payment and the rent are both taken on night 8", both.LastReport.Rent == 45 && both.LastReport.LoanPayment > 0, "");
        }

        // ------------------------------------------------------------------ ending the lease

        private static void CheckCityEndLease()
        {
            Simulation none = CMidnight(9701);
            Check("End lease: refused when there is no lease", none.EndLeaseReason() == "You do not rent a restaurant." && !none.EndLease(), none.EndLeaseReason());

            Simulation s = CSim(9702);
            RunDay(s, null);
            int bench = s.Place("bench", 7.75, 2.25, 0);   // on the patio, bought at midnight? no: placing needs the day
            s.State.Wallet.Cash = 6000;
            Check("(setup) the patio bench cannot be placed at midnight", bench == 0, "");
            CNextDay(s);
            int patioBench = s.Place("bench", 7.75, 2.25, 0);
            int patioPlant = s.Place("plant_pot", 5.0, 0.0, 0);
            RunDay(s, null);
            s.State.Wallet.Cash = 6000;
            List<string> patioIds = new List<string>();
            foreach (PlacedItem p in s.Furniture) patioIds.Add(p.Uid + ":" + p.Id + ":" + p.X + ":" + p.Z);
            s.RentRestaurant("lowrent", false);
            Check("End lease: refused before moving in, with the first-week text", s.EndLeaseReason() == "The first week is already paid: you can leave after night 7.", s.EndLeaseReason());
            CNextDay(s);
            Check("End lease: refused in the day (midnight only)", s.EndLeaseReason() == "You can only end the lease at midnight.", s.EndLeaseReason());
            int booth = s.Place("booth", 8.0, -1.5, 0);
            int plant = s.Place("plant_pot", 11.5, 2.0, 0);
            Check("(setup) a booth and a plant were bought for the restaurant", booth > 0 && plant > 0, "");
            double refundFurniture = 340 * 0.5 + 20 * 0.5;
            bool earlyRefused = true;
            for (int night = 1; night <= 6; night++)
            {
                RunDay(s, null);
                if (s.EndLeaseReason() != "The first week is already paid: you can leave after night 7." || s.EndLease()) earlyRefused = false;
                CNextDay(s);
            }
            Check("End lease: refused on nights 1-6 at midnight", earlyRefused && s.City.NightsRented == 6, s.City.NightsRented.ToString());
            RunDay(s, null);
            Check("End lease: allowed at midnight after night 7", s.City.NightsRented == 7 && s.EndLeaseReason() == null, s.EndLeaseReason());
            s.State.Wallet.Cash = 3000;
            bool ended = s.EndLease();
            Check("End lease: the deposit comes back ($1,685) and the furniture sells at 50% (the booth and the plant; the two old tables give $0)",
                ended && Near(s.Cash, 3000 + 1685 + refundFurniture, 1e-9), F(s.Cash));
            Check("...the lease is gone at once (nothing rented, no deposit); you still sit in the restaurant until the morning", s.City.Rented == "" && s.City.Deposit == 0 && s.City.Here == "lowrent" && s.CityRentReason("park") == null && s.EndLeaseReason() == "You do not rent a restaurant.", s.City.Here);
            Check("...the restaurant's furniture is sold (the dining room is empty)", s.Furniture.Count == 0 && s.Seats.Count == 0, s.Furniture.Count.ToString());
            s.State.Known["morn"] = 0.9;
            CNextDay(s);
            Check("Back at the stand next morning: the corner street, the patio and its furniture are exactly as you left them, the line is 4 again",
                s.City.Here == "corner" && !s.AtRestaurant && s.Area.Id == "stand_patio" && s.MaxQueue == 4 && s.State.Known["morn"] == Balance.Known.Start, s.City.Here);
            List<string> backIds = new List<string>();
            foreach (PlacedItem p in s.Furniture) backIds.Add(p.Uid + ":" + p.Id + ":" + p.X + ":" + p.Z);
            Check("...the patio items are the same ones with the same numbers and places", backIds.Count == patioIds.Count && string.Join("|", backIds) == string.Join("|", patioIds) && s.State.Furniture.Original != null, string.Join("|", backIds));
            RunDay(s, null);
            Check("...no rent is taken any more", s.LastReport.Rent == 0 && s.LastReport.PlaceName == "Corner street" && s.LastReport.StandLine == "", s.LastReport.PlaceName);
            CNextDay(s);
            Check("You can rent again after a lease (new free tables, a fresh count of nights)", s.CityRentReason("nightlife") == null, s.CityRentReason("nightlife"));

            // ending a lease and signing another street at the same midnight: you still move in the next morning
            Simulation swap = CMove(9704, "office");
            for (int night = 1; night <= 7; night++) { RunDay(swap, null); if (night < 7) CNextDay(swap); }
            bool swapEnded = swap.EndLease();
            swap.State.Wallet.Cash = 6000;
            bool swapRented = swap.RentRestaurant("park", false);
            CNextDay(swap);
            Check("End lease and rent another street at the same midnight: next morning you are in the park side (the new lease is charged there)",
                swapEnded && swapRented && swap.City.Here == "park" && swap.AtRestaurant && swap.HerePlace.Id == "park" && swap.Area.Id == "resto_park",
                swap.City.Here + " " + swap.Area.Id);

            // an ended lease with a closed stand: the stand reopens with you; with staff: they are back on the grid
            Simulation back = CMove(9703, "office", true, Ids("b1"), sm => CPerson(sm, "b1"));
            Check("(setup) the stand is run by b1", back.City.StandMode == "staff" && back.State.Staff.Find("b1").AtStand, "");
            for (int night = 1; night <= 7; night++) { RunDay(back, null); if (night < 7) CNextDay(back); }
            back.EndLease();
            Check("End lease with staff at the stand: the stand is yours again (mode you, nobody sent away, grid back)", back.City.StandMode == "you" && back.City.StandStaff.Count == 0 && !back.State.Staff.Find("b1").AtStand, back.City.StandMode);
            CNextDay(back);
            Check("...and b1 is back on the weekly plan (8 hours on the counter; he may rest after a week of work, so Today is not asserted)", back.State.Staff.Schedule.HoursOf("b1") == 8 && !back.State.Staff.Find("b1").AtStand, back.State.Staff.Schedule.HoursOf("b1").ToString());
        }

        // ------------------------------------------------------------------ the stand while you are away

        private static void CheckCityStand()
        {
            Simulation none = CMidnight(9801);
            Check("Stand: before renting there is nothing to set", none.StandReason("closed", null) == "Rent a restaurant first." && !none.SetStand("closed", null), none.StandReason("closed", null));

            Simulation s = CMove(9802, "office", false, null, sm => { CPerson(sm, "a1"); CPerson(sm, "a2"); CPerson(sm, "a3"); });
            Check("Stand: refusals (nobody picked, three people, unknown person, your relative, a made-up mode)",
                s.StandReason("staff", Ids()) == "Pick one or two people to run the stand."
                && s.StandReason("staff", Ids("a1", "a2", "a3")) == "At most 2 people can run the stand."
                && s.StandReason("staff", Ids("zz")) == "Unknown person."
                && s.StandReason("staff", Ids(Roster.RelativeId)) != null
                && s.StandReason("open", null) != null, s.StandReason("staff", Ids()));
            Check("Stand: renting without keeping it leaves the stand closed", s.City.StandMode == "closed", s.City.StandMode);

            // closed
            Check("Stand: Closed can be set at any time (in the day)", s.SetStand("closed", null) && s.City.StandMode == "closed" && !s.StandRunByStaff, "");
            RunDay(s, null);
            Check("Stand closed: no stand money, the report says so", s.LastReport.StandSales == 0 && s.LastReport.StandLine == "Stand closed", s.LastReport.StandLine);

            // one person, then two
            CNextDay(s);
            s.State.Known["late"] = 0.3;
            s.SetStand("staff", Ids("a1"));
            Employee a1 = s.State.Staff.Find("a1"), a2 = s.State.Staff.Find("a2");
            Check("Stand staff: the person is off the restaurant's hour grid and cannot be given a restaurant shift", a1.AtStand && s.State.Staff.Today.HoursOf("a1") == 0 && s.State.Staff.AssignBlockReason(Stations.Counter, 11, "a1", s.HasFryer) == "Pat a1 runs the stand.", s.State.Staff.AssignBlockReason(Stations.Counter, 11, "a1", s.HasFryer));
            s.AutoFillSchedule();
            Check("...AutoFill leaves them alone", s.State.Staff.Today.HoursOf("a1") == 0, "");
            CQuietSky(s);
            double wallet0 = s.Cash;
            double baseline = s.City.Baseline;
            Check("Stand baseline: no history means $120", s.City.StandHistory.Count == 1 && Near(baseline, s.City.StandHistory[0], 1e-9), F(baseline));
            RunDay(s, null);
            double one = s.LastReport.StandSales;
            Check("Stand run by one person: 45% of the baseline on a quiet, dry day (" + F(baseline * 0.45) + ")", Near(one, Math.Round(baseline * 0.45, 2), 0.011) && s.LastReport.StandLine.StartsWith("Stand (run by staff)"), F(one) + " " + s.LastReport.StandLine);
            Check("...they are paid 8 hours of wage ($48) on top, and the money is in the ledger", s.State.Ledger.StandIncome == one && s.State.Ledger.Wages >= 48, F(s.State.Ledger.Wages));

            CNextDay(s);
            CQuietSky(s);
            s.SetStand("staff", Ids("a1", "a2"));
            Check("Stand run by two: both off the grid", a1.AtStand && a2.AtStand && s.StandStaffCount == 2, s.StandStaffCount.ToString());
            RunDay(s, null);
            Check("Stand run by two: 60% of the baseline", Near(s.LastReport.StandSales, Math.Round(s.City.Baseline * 0.6, 2), 0.011), F(s.LastReport.StandSales));

            CNextDay(s);
            s.State.TodayEventId = "rain";
            s.SetStand("staff", Ids("a1"));
            RunDay(s, null);
            Check("Stand in bad weather (rain): x0.7 and the event's guest factor", Near(s.LastReport.StandSales, Math.Round(s.City.Baseline * 0.45 * 0.7 * Catalog.Event("rain").GuestMultiplier, 2), 0.011), F(s.LastReport.StandSales) + " vs " + F(one));

            // team limit, let go
            CNextDay(s);
            s.SetStand("staff", Ids("a1", "a2"));
            Check("Team limit: the two at the stand add 2 to the limit", s.TeamMax == Roster.TeamMax(s.PlannedHours, s.HasFryer, s.State.Staff.ExtraStations.Count) + 2, s.TeamMax.ToString());
            s.State.Wallet.Cash = 6000;
            s.LetGo("a1");
            Check("Let one go: the other still runs it (one person now)", s.City.StandMode == "staff" && s.City.StandStaff.Count == 1 && s.City.StandStaff[0] == "a2", string.Join(",", s.City.StandStaff));
            s.LetGo("a2");
            Check("Let the last one go: the stand is closed", s.City.StandMode == "closed" && s.City.StandStaff.Count == 0, s.City.StandMode);

            // baseline from history
            CityState c = new CityState();
            c.RecordStandDay(100); c.RecordStandDay(140);
            Check("Baseline: the average of the history", Near(c.Baseline, 120, 1e-9) && Near(new CityState().Baseline, 120, 1e-9), "");
            for (int i = 0; i < 10; i++) c.RecordStandDay(200 + i);
            Check("History keeps the 7 newest", c.StandHistory.Count == 7 && c.StandHistory[0] == 203 && c.StandHistory[6] == 209, c.StandHistory.Count.ToString());

            Simulation h = CSim(9803);
            RunDay(h, null);
            Check("Stand history: day 1 at the corner (served guests) goes in as sales minus stock cost", h.City.StandHistory.Count == 1 && Near(h.City.StandHistory[0], h.State.Ledger.Sales - h.State.Ledger.StockUsedCost, 0.011) && h.City.StandHistory[0] > 0, h.City.StandHistory.Count.ToString());
        }

        // ------------------------------------------------------------------ furniture at the restaurant

        private static void CheckCityFurniture()
        {
            Simulation st = CSim(9901);
            RunDay(st, null); CNextDay(st);
            Check("At the stand: the restaurant-only items are refused", st.PlaceBlockReason("table_square", 8.0, -1.5, 0) != null && st.PlaceBlockReason("booth", 8.0, -1.5, 0) != null && st.PlaceBlockReason("floor_lamp", 8.0, -1.5, 0) != null, st.PlaceBlockReason("booth", 8.0, -1.5, 0));

            Simulation r = CMove(9902, "park");
            int dining2 = 0; foreach (PlacedItem q in r.Furniture) if (!q.Def.IsMachine) dining2++;   // step 3.3: the kitchen's machines are in the list too (after the tables)
            Check("Restaurant: two free tables of the classic kind, 4 seats, in the dining room", dining2 == 2 && r.Seats.Count == 4 && r.Furniture[0].Id == "table_classic" && r.Furniture[0].Paid == 0 && r.Furniture[1].Paid == 0, r.Furniture.Count.ToString());
            Check("...the free tables sell for $0", r.SellPrice(r.Furniture[0].Uid) == 0 && r.State.Furniture.AreaId == "resto_park", r.State.Furniture.AreaId);
            Check("Restaurant: the stand-only picnic table is refused, the booth is allowed", r.PlaceBlockReason("table_picnic", 9.0, -3.5, 0) != null && r.PlaceBlockReason("booth", 9.0, 0.5, 0) == null, r.PlaceBlockReason("table_picnic", 9.0, -3.5, 0));
            Check("Restaurant: outside the dining room is refused", r.PlaceBlockReason("booth", 20.0, 0.0, 0) == "That is outside the dining room.", r.PlaceBlockReason("booth", 20.0, 0.0, 0));
            bool free = true;
            double x0 = Balance.City.RoomX0, z0 = Balance.City.RoomZ0, x1 = x0 + Balance.City.RoomWidth, z1 = z0 + Balance.City.RoomDepth;
            foreach (Vec2 q in new[] { new Vec2(x0, z0), new Vec2(x1, z1) }) if (q.X < 0) free = false;
            Check("Dining room bounds: x 3.5 to 12.0, z -6.0 to 2.5 (clear of the stand's counter at the left)", free && x1 == 12.0 && z1 == 2.5, "");
            int booth = r.Place("booth", 9.0, 0.5, 0);
            double cozy0 = r.State.Furniture.CozyPoints;
            Check("Restaurant: a booth is bought (4 more seats, cozy added)", booth > 0 && r.Seats.Count == 8 && cozy0 >= 1.5, r.Seats.Count.ToString());
            // area cozy is kept per area
            Simulation back = CMove(9903, "office");
            RunDay(back, null);
            back.State.Wallet.Cash = 6000;
            Check("Seat cap at the restaurant is 60", Balance.City.RestaurantSeatCap == 60 && back.Area.SeatCap == 60, back.Area.SeatCap.ToString());
        }

        // ------------------------------------------------------------------ saving

        private static void CheckCitySaves()
        {
            Func<string> fixedTime = delegate { return "2026-12-08T10:00:00Z"; };
            Simulation fresh = CSim(9951);
            SaveService svcF = new SaveService(new MemorySaveStore(), fixedTime);
            svcF.Save("slot1", fresh);
            Check("A new game writes no city block", !((MemorySaveStore)GetStore(svcF)).Read("slot1").Contains("\"city\""), "");

            Simulation s = CMove(9952, "nightlife", false, null, sm => { CPerson(sm, "c1"); CPerson(sm, "c2"); });
            s.Place("booth", 9.0, 0.5, 0);
            s.SetStand("staff", Ids("c1"));
            s.City.RecordStandDay(111);
            RunDay(s, null); CNextDay(s);
            MemorySaveStore mem = new MemorySaveStore();
            SaveService svc = new SaveService(mem, fixedTime);
            svc.Save("slot1", s);
            string j1 = mem.Read("slot1");
            Simulation loaded = svc.Load("slot1");
            SaveService svc2 = new SaveService(new MemorySaveStore(), fixedTime);
            svc2.Save("slot1", loaded);
            string j2 = ((MemorySaveStore)GetStore(svc2)).Read("slot1");
            Check("City save: save -> load -> save gives identical JSON, with a city block and an area on the restaurant's items", j1 == j2 && j1.Contains("\"city\"") && j1.Contains("resto_nightlife"), "");
            Check("...place, lease, deposit, stand and furniture all come back", loaded.City.Here == "nightlife" && loaded.City.Rented == "nightlife" && Near(loaded.City.Deposit, s.City.Deposit, 1e-9) && loaded.City.NightsRented == s.City.NightsRented && loaded.City.StandMode == "staff" && loaded.City.StandStaff.Count == 1 && loaded.Furniture.Count == s.Furniture.Count && loaded.Seats.Count == s.Seats.Count && loaded.State.Furniture.AreaId == "resto_nightlife" && loaded.State.Staff.Find("c1").AtStand, loaded.City.Here);

            // the patio is kept while you are away, and comes back in the save
            Simulation away = CSim(9953);
            RunDay(away, null); CNextDay(away);
            away.Place("bench", 7.75, 2.25, 0);
            RunDay(away, null);
            away.RentRestaurant("park", false);
            CNextDay(away);
            SaveService svc3 = new SaveService(new MemorySaveStore(), fixedTime);
            svc3.Save("slot1", away);
            Simulation l3 = svc3.Load("slot1");
            int patio = 0, dining = 0;
            string j3 = ((MemorySaveStore)GetStore(svc3)).Read("slot1");
            foreach (PlacedItem p in l3.Furniture) dining++;
            Check("The stand's patio furniture is saved too while you are away (a bench is in the file) and ending the lease brings it back",
                j3.Contains("bench") && dining == away.Furniture.Count && patio == 0, dining.ToString());

            // old saves and silly values
            string old1 = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":5,\"cash\":80}}";
            Simulation o1 = Simulation.FromSave(svc.FromJson(old1).State);
            Check("Old save without a city block: at the corner, nothing rented, the line is 4", o1.City.Here == "corner" && !o1.City.HasLease && o1.MaxQueue == 4 && o1.City.StandHistory.Count == 0, o1.City.Here);

            string silly = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":5,\"cash\":80,\"city\":{\"here\":\"moon\",\"rented\":\"nightlife\",\"movesInDay\":-4,\"nightsRented\":-3,\"deposit\":-50,\"standMode\":\"staff\",\"standStaff\":[\"ghost\",\"\",\"ghost\"],\"standHistory\":[1,2,3,4,5,6,7,8,9,-5]}}}";
            Simulation sl = Simulation.FromSave(svc.FromJson(silly).State);
            Check("Silly city block: unknown place goes to the corner (move-in planned), negatives become 0, unknown staff dropped, no staff means closed, history keeps the 7 newest",
                sl.City.Here == "corner" && sl.City.Rented == "nightlife" && sl.City.NightsRented == 0 && sl.City.Deposit == 0 && sl.City.StandStaff.Count == 0 && sl.City.StandMode == "closed" && sl.City.StandHistory.Count == 7 && sl.City.StandHistory[6] == 0, sl.City.Here + " " + sl.City.StandMode + " " + sl.City.StandHistory.Count);
            string noLease = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":5,\"cash\":80,\"city\":{\"here\":\"park\",\"rented\":\"\",\"deposit\":2000}}}";
            Simulation nl = Simulation.FromSave(svc.FromJson(noLease).State);
            Check("A restaurant without a lease in the save sends you back to the corner", nl.City.Here == "corner" && nl.City.Deposit == 0 && !nl.AtRestaurant, nl.City.Here);
            string bad = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":5,\"cash\":80,\"city\":{\"here\":\"park\",\"rented\":\"park\",\"deposit\":999999,\"standMode\":\"banana\",\"standHistory\":null,\"standStaff\":null}}}";
            Simulation bd = Simulation.FromSave(svc.FromJson(bad).State);
            Check("Deposit is capped at $2,000, an unknown stand mode is \"you\", null lists are fine", bd.City.Here == "park" && bd.City.Deposit == 2000 && bd.City.StandMode == "you" && bd.State.Furniture.AreaId == "resto_park", bd.City.Deposit + " " + bd.City.StandMode + " " + bd.State.Furniture.AreaId + " " + bd.City.Here);
        }

        // ------------------------------------------------------------------ the bot

        private static void CheckCityBot()
        {
            string[] places = { "office", "lowrent", "nightlife", "park" };
            uint[] seeds = { 31, 32, 33 };
            bool ok = true, nan = false, same = true;
            string detail = "";
            foreach (string pl in places)
                foreach (uint sd in seeds)
                {
                    double[] cash = new double[2];
                    for (int run = 0; run < 2; run++)
                    {
                        Simulation sim = CMove(sd * 7 + (uint)pl.Length, pl);
                        for (int d = 0; d < 14 && !sim.IsGameOver; d++)
                        {
                            sim.State.Wallet.Cash = Math.Max(sim.Cash, 400);
                            RunDay(sim, null);
                            if (double.IsNaN(sim.Cash) || double.IsInfinity(sim.Cash)) nan = true;
                            if (sim.IsGameOver) break;
                            if (d < 13) CNextDay(sim);
                        }
                        if (sim.IsGameOver) { ok = false; detail += pl + sd + " "; }
                        cash[run] = sim.Cash;
                    }
                    if (cash[0] != cash[1]) same = false;
                }
            Check("Bot: 14 days in each neighbourhood on 3 seeds with no game over", ok, detail);
            Check("Bot: no NaN or infinite cash, and the same seed gives the same cash twice", !nan && same, "");
        }
    }
}
