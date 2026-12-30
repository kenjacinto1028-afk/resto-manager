using System;
using System.Collections.Generic;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for step 4.1 (food truck and events). See docs/specs/4.1-food-truck.md section 10.</summary>
    internal static partial class Program
    {
        private static void CheckTruck41()
        {
            CheckTruckBuy();
            CheckTruckBooking();
            CheckTruckDates();
            CheckTruckMenuAndLoad();
            CheckTruckCrew();
            CheckTruckStaysHome();
            CheckTruckTripDay();
            CheckTruckLeftovers();
            CheckTruckBuzz();
            CheckTruckSaves();
            CheckTruckReplay();
            CheckTruckUnusedGame();
            CheckTruckMoney();
        }

        // ------------------------------------------------------------------ helpers

        private static Simulation TSim(uint seed, bool truck = true)
        {
            Simulation s = FreshSim(seed);
            s.State.Tutorial.On = false;
            s.State.ChaptersCompleted = Balance.Truck.ChaptersNeeded;
            s.State.Wallet.Cash = 20000;
            s.State.Owned.Add(Catalog.UpFryer);
            s.State.Owned.Add(Catalog.UpLemonade);
            if (truck) s.TruckBuy(Balance.Truck.Used);
            return s;
        }

        private static Employee TPerson(Simulation s, string id, bool lead, bool onGrid = false)
        {
            Employee e = CPerson(s, id, lead ? 8.0 : 6.5, onGrid);
            if (lead) e.Title = Balance.Growth.TitleLead;
            return e;
        }

        private static void TStock(Simulation s, string id, int qty, double quality = 3.0, double each = 1.0, int nights = 0)
        {
            s.State.Stock.Get(id).Qty = 0;
            s.State.Stock.Receive(id, qty, quality, qty * each, nights);
        }

        private static void TFillShelves(Simulation s)
        {
            TStock(s, Catalog.HotDog, 250, 3.0, 1.25);
            TStock(s, Catalog.Fries, 250, 3.0, 0.5);
            TStock(s, Catalog.Soda, 250, 3.0, 0.58);
            TStock(s, Catalog.Lemonade, 250, 4.0, 0.38);
        }

        private static void TSetup(Simulation s, bool lead = true)
        {
            TPerson(s, "t1", lead);
            TPerson(s, "t2", false);
            s.TruckSetCrew("t1", true);
            s.TruckSetCrew("t2", true);
            foreach (string id in new[] { Catalog.HotDog, Catalog.Fries, Catalog.Soda, Catalog.Lemonade }) s.TruckSetMenu(id, true);
            s.TruckFillEvenly();
        }

        /// <summary>A sim with a set-up truck, taken to the morning of a booked event day with the given town weather.</summary>
        private static Simulation TMorning(uint seed, int day, string eventId, string weather = "quiet", Action<Simulation> before = null, double rep = 0)
        {
            Simulation s = TSim(seed);
            TSetup(s);
            s.State.Day = day - 1;
            RunDay(s, null);
            s.State.Wallet.Cash = 20000;
            s.ClearOrder();
            TFillShelves(s);
            s.State.RepHistory.Clear();
            if (rep > 0) s.State.RepHistory.Add(rep);
            s.State.NextEventId = weather;
            if (!s.TruckBook(day, eventId)) throw new Exception("booking refused: " + s.TruckBookReason(day, eventId));
            if (before != null) before(s);
            if (!s.StartNextDay()) throw new Exception("next day refused");
            return s;
        }

        private static int TFirstDay(string eventId, int after = 1)
        {
            TruckEventDef ev = TruckEvents.Get(eventId);
            for (int d = after + 1; ; d++) if (ev.IsOn(d)) return d;
        }

        // ------------------------------------------------------------------ buying

        private static void CheckTruckBuy()
        {
            Simulation s = TSim(9801, false);
            s.State.ChaptersCompleted = Balance.Truck.ChaptersNeeded - 1;   // step 4.2: Chapter 4 now (was 3)
            Check("Truck: locked until Chapter 4", s.TruckBuyReason("used") == "Finish Chapter 4 first." && !s.TruckBuy("used"), s.TruckBuyReason("used"));
            s.State.ChaptersCompleted = Balance.Truck.ChaptersNeeded;
            s.State.Wallet.Cash = 4000;
            Check("Truck: money reason", s.TruckBuyReason("used") == "You need $4,500 not counting loans.", s.TruckBuyReason("used"));
            s.State.Wallet.Cash = 20000;
            Check("Truck: used costs $4,500, goes to equipment", s.TruckBuy("used") && Near(s.Cash, 15500, 1e-9) && Near(s.State.Ledger.Equipment, 4500, 1e-9) && s.Truck.Capacity == 150, F(s.Cash));
            Check("Truck: cannot buy the same one twice", s.TruckBuyReason("used") == "You already have this truck.", s.TruckBuyReason("used"));
            Check("Truck: upgrade price shown with the part exchange", s.TruckPriceText("new") == "$6,750 ($9,000 \u2212 $2,250 for your used truck)", s.TruckPriceText("new"));
            Check("Truck: new takes the used one for half", s.TruckBuy("new") && Near(s.Cash, 15500 - 6750, 1e-9) && s.Truck.Capacity == 200 && s.Truck.FoodSlots == 4, F(s.Cash));
            Check("Truck: no used one once you have the new", s.TruckBuyReason("used") == "You already have the new truck.", s.TruckBuyReason("used"));
            TruckDate d = s.TruckUpcoming()[0];
            s.TruckBook(d.Day, d.Event.Id);
            double cash = s.Cash;
            Check("Truck: selling gives half back and drops bookings", s.TruckSell() && Near(s.Cash, cash + 4500, 1e-9) && !s.Truck.Owned && s.Truck.Bookings.Count == 0 && Near(s.State.Ledger.TruckSold, 4500, 1e-9), F(s.Cash - cash));
            Check("Truck: nothing to sell", s.TruckSellReason() == "You have no truck.", s.TruckSellReason());
            Simulation trip = TMorning(9802, 6, "farmers");
            Check("Truck: no buying or selling while it is out", trip.TruckOut && trip.TruckSellReason() == "The truck is out today." && trip.TruckBuyReason("new") == "The truck is out today.", trip.TruckSellReason() + " / " + trip.TruckBuyReason("new"));
            RunDay(trip, null);
            Check("...and it can be sold at midnight", trip.TruckSellReason() == null && !trip.TruckOut, trip.TruckSellReason());
        }

        // ------------------------------------------------------------------ booking

        private static void CheckTruckBooking()
        {
            Simulation s = TSim(9803, false);
            Check("Book: needs a truck", s.TruckBookReason(6, "farmers") == "Buy a truck first.", "");
            s.TruckBuy("used");
            Check("Book: not that day", s.TruckBookReason(7, "farmers") == "That event is not on that day.", s.TruckBookReason(7, "farmers"));
            s.State.Day = 6;
            Check("Book: a day ahead", s.TruckBookReason(6, "farmers") == "Book at least a day ahead.", s.TruckBookReason(6, "farmers"));
            s.State.Day = 5;
            Check("Book: tomorrow is fine", s.TruckBookReason(6, "farmers") == null, s.TruckBookReason(6, "farmers"));
            s.State.Day = 1;
            int inside = TFirstDay("stadium", 10), outside = TFirstDay("stadium", 15);
            Check("Book: two weeks ahead at most (day+14 yes, day+15 no)", s.TruckBookReason(14, "stadium") == null && s.TruckBookReason(outside, "stadium") == "Only two weeks ahead.", inside + " " + outside);
            s.TruckBook(5, "night");
            Check("Book: one a day", s.TruckBookReason(5, "night") == "You already go to Night market that day.", s.TruckBookReason(5, "night"));
            Check("Book: no fee when booking, cancel is free", Near(s.Cash, 20000 - 4500, 1e-9) && s.TruckCancel(5) && s.Truck.Bookings.Count == 0, F(s.Cash));
            bool window = true;
            List<TruckDate> up = s.TruckUpcoming();
            foreach (TruckDate d in up) if (d.Day < 2 || d.Day > 15 || !d.Event.IsOn(d.Day)) window = false;
            Check("Events table: only the next 14 days", window && up.Count > 0, up.Count.ToString());
        }

        private static void CheckTruckDates()
        {
            string got = "";
            bool ok = true;
            foreach (TruckEventDef ev in TruckEvents.All)
            {
                int n = 0;
                for (int d = 1; d <= 56; d++)
                {
                    if (!ev.IsOn(d)) continue;
                    n++;
                    int wd = Simulation.Weekday(d);
                    if (ev.Id == "farmers" && (wd != 5 || Calendar.SeasonOf(d) == Season.Winter)) ok = false;
                    if (ev.Id == "night" && wd != 4) ok = false;
                    if (ev.Id == "festival" && (wd < 4 || Calendar.SeasonOf(d) != Season.Summer)) ok = false;
                    if (ev.Id == "pumpkin" && Calendar.SeasonOf(d) != Season.Autumn) ok = false;
                    if (ev.Id == "lights" && Calendar.SeasonOf(d) != Season.Winter) ok = false;
                }
                got += ev.Id + " " + n + ", ";
                int want = ev.Id == "farmers" ? 6 : ev.Id == "night" ? 8 : ev.Id == "festival" ? 3 : ev.Id == "stadium" ? 16 : ev.Id == "pumpkin" ? 2 : 7;
                if (n != want) ok = false;
            }
            Check("Event dates per season and weekday over a year", ok, got);
        }

        // ------------------------------------------------------------------ menu, load, crew

        private static void CheckTruckMenuAndLoad()
        {
            Simulation s = TSim(9804);
            Check("Menu: restaurant food refused", s.TruckMenuReason(Catalog.Margherita) == "Only stand food goes on the truck.", "");
            Check("Menu: out of season refused", s.TruckMenuReason(Catalog.BerryTea) == "Not in season.", s.TruckMenuReason(Catalog.BerryTea));
            Check("Menu: recipe needed", s.TruckMenuReason(Catalog.Burger) == "Buy the recipe first.", s.TruckMenuReason(Catalog.Burger));
            s.State.Owned.Add(Catalog.UpBurger);
            s.State.Owned.Add(Catalog.UpCocoaPot);
            s.State.Owned.Add(Catalog.UpEspresso);
            foreach (string id in new[] { Catalog.HotDog, Catalog.Fries, Catalog.Burger, Catalog.Soda, Catalog.Lemonade }) s.TruckSetMenu(id, true);
            Check("Menu: used takes 3 food and 2 drinks", s.Truck.Menu.Count == 5 && s.TruckMenuReason(Catalog.Cocoa) == "The used truck takes 3 food and 2 drinks." && !s.TruckSetMenu(Catalog.Cocoa, true), s.TruckMenuReason(Catalog.Cocoa));
            s.TruckFillEvenly();
            Check("Fill evenly: all 150, food about twice a drink", s.Truck.LoadTotal == 150 && s.Truck.LoadOf(Catalog.HotDog) >= 37 && s.Truck.LoadOf(Catalog.Soda) <= 19, s.Truck.LoadOf(Catalog.HotDog) + " / " + s.Truck.LoadOf(Catalog.Soda));
            s.TruckSetLoad(Catalog.HotDog, 500);
            Check("Load cannot pass the capacity", s.Truck.LoadTotal == 150, s.Truck.LoadTotal.ToString());
            s.TruckSetMenu(Catalog.HotDog, false);
            Check("Removing a menu item drops its load", s.Truck.LoadOf(Catalog.HotDog) == 0 && !s.Truck.Load.ContainsKey(Catalog.HotDog), "");
            s.TruckBuy("new");
            s.TruckSetMenu(Catalog.HotDog, true);
            Check("Menu: new takes 4 food", s.Truck.FoodSlots == 4 && s.TruckMenuReason(Catalog.Fries) == null && s.TruckSetMenu(Catalog.Fries, true) && s.TruckSetMenu(Catalog.Burger, true) && s.Truck.MenuFood == 3, s.Truck.MenuFood.ToString());
            s.TruckSetLevel(3);
            bool hi = Near(s.Truck.Level, 1.6, 1e-9);
            s.TruckSetLevel(0.2);
            Check("Price level stays 100% to 160%", hi && Near(s.Truck.Level, 1.0, 1e-9), "");
            s.TruckSetLevel(1.2);
            Check("Truck price = home price x level on $0.25 steps (hot dog $4 x 120% = $4.75)", Near(s.TruckItemPrice(Catalog.HotDog), 4.75, 1e-9), F(s.TruckItemPrice(Catalog.HotDog)));
        }

        private static void CheckTruckCrew()
        {
            Simulation s = TSim(9805);
            Check("Crew: empty", s.TruckCrewReason() == "Pick 2 or 3 people.", s.TruckCrewReason());
            Check("Crew: the relative stays", s.TruckCrewPersonReason("relative") == "Your relative stays with you." && !s.TruckSetCrew("relative", true), "");
            Employee a = TPerson(s, "c1", false), b = TPerson(s, "c2", false), c = TPerson(s, "c3", false), d = TPerson(s, "c4", false);
            b.Contract = Contracts.Part;
            s.TruckSetCrew("c1", true); s.TruckSetCrew("c2", true);
            Check("Crew: part-timers are fine, a Shift lead is needed", s.TruckCrewPersonReason("c2") == null && s.TruckCrewReason() == "Someone in the crew must be a Shift lead or higher.", s.TruckCrewReason());
            a.Title = Balance.Growth.TitleHead;
            Check("Crew: a title above Shift lead counts", s.TruckCrewReason() == null, s.TruckCrewReason());
            s.TruckSetCrew("c3", true);
            Check("Crew: at most 3", s.TruckCrewPersonReason("c4") == "Pick 2 or 3 people." && !s.TruckSetCrew("c4", true) && s.Truck.Crew.Count == 3, "");
            s.State.City.Rented = "office"; s.State.City.StandMode = Balance.City.ModeStaff; s.State.City.StandStaff.Add("c4");
            Check("Crew: not the people who run the stand", s.TruckCrewPersonReason("c4") == d.Name + " runs the stand.", s.TruckCrewPersonReason("c4"));
        }

        // ------------------------------------------------------------------ the morning

        private static void CheckTruckStaysHome()
        {
            Dictionary<string, Action<Simulation>> breaks = new Dictionary<string, Action<Simulation>>();
            breaks["Pick 2 or 3 people"] = s => s.TruckSetCrew("t2", false);
            breaks["Pat t2 is resting today"] = s => s.State.Staff.Find("t2").OffTomorrow = true;
            breaks["Pat t2 runs the stand"] = s => { s.State.City.Rented = "office"; s.State.City.StandMode = Balance.City.ModeStaff; s.State.City.StandStaff.Clear(); s.State.City.StandStaff.Add("t2"); };
            breaks["Shift lead or higher"] = s => s.State.Staff.Find("t1").Title = "";
            breaks["you cannot pay the $55 fee and fuel"] = s => s.State.Wallet.Cash = 50;
            breaks["nothing on the menu in stock"] = s => { foreach (string id in s.Truck.Menu) s.State.Stock.Get(id).Qty = 0; };
            breaks["the event is not on today"] = s => s.State.Truck.Bookings[0].EventId = "lights";
            breaks["you have no truck"] = s => s.State.Truck.Model = "";
            foreach (KeyValuePair<string, Action<Simulation>> kv in breaks)
            {
                List<string> notes = new List<string>();
                double paid = -1;
                Simulation s = TMorning(9806, 6, "farmers", "quiet", x => { x.Events.Notice += notes.Add; kv.Value(x); paid = x.Cash; });
                bool noticed = notes.Exists(n => n.StartsWith("The truck stays home today: ") && n.Contains(kv.Key));
                bool clean = s.TruckToday == null && s.State.Truck.BookingOn(6) == null && Near(s.Cash, paid, 1e-9) && s.State.Ledger.TruckCosts == 0
                    && !s.State.Staff.People.Exists(p => p.OnTruck);
                Check("Stays home, no fee: " + kv.Key, noticed && clean, string.Join(" | ", notes.ToArray()));
            }
            Simulation rep = TMorning(9807, TFirstDay("festival"), "festival");
            Check("Stays home: festival needs reputation 3.8", rep.TruckToday == null && rep.TruckNeedProblem(TruckEvents.Get("festival")).StartsWith("Needs reputation 3.8"), rep.TruckNeedProblem(TruckEvents.Get("festival")));
            Simulation grade = TMorning(9808, 10, "stadium", "quiet", x => x.State.Inspector.Grade = "B");
            Check("Stays home: stadium needs grade A", grade.TruckToday == null && grade.TruckNeedProblem(TruckEvents.Get("stadium")) == "Needs health grade A (you have B).", grade.TruckNeedProblem(TruckEvents.Get("stadium")));
            // the whole-story check: an automatic day off waits when the truck is booked, and comes the morning after
            Simulation due = TMorning(9811, 10, "stadium", "quiet", x => { Employee t = x.State.Staff.Find("t2"); t.RestSetting = Balance.Growth.RestFive; t.Streak = Balance.Growth.RestAfterFive; });
            Employee tired = due.State.Staff.Find("t2");
            Check("An automatic day off does not keep the truck at home", due.TruckOut && !tired.Resting, "");
            RunDay(due, null);
            due.ClearOrder();
            due.StartNextDay();
            Check("...and is taken the day after the event", tired.Resting && tired.RestToday == 1, "rest " + tired.RestToday + ", streak " + tired.Streak);
            Simulation ok = TMorning(9809, 10, "stadium");
            Check("No health sticker yet is fine for the stadium", ok.TruckOut, "");
        }

        private static void CheckTruckTripDay()
        {
            Simulation s = TSim(9810);
            TPerson(s, "t1", true, true);
            TPerson(s, "t2", false, false);
            s.TruckSetCrew("t1", true); s.TruckSetCrew("t2", true);
            foreach (string id in new[] { Catalog.HotDog, Catalog.Soda }) s.TruckSetMenu(id, true);
            s.TruckFillEvenly();
            for (int h = 9; h < 12; h++) s.State.Staff.ClearHour(Stations.Grill, h);   // only t1 covers the morning (10-18, counter)
            s.State.Day = 5;
            RunDay(s, null);
            s.ClearOrder();
            TFillShelves(s);
            s.TruckBook(6, "farmers");
            double cashBefore = s.Cash;
            s.StartNextDay();
            Employee t1 = s.State.Staff.Find("t1");
            Check("Crew are off today's grid and marked on the truck", t1.OnTruck && s.State.Staff.Today.HoursOf("t1") == 0 && s.State.Staff.Schedule.HoursOf("t1") == 8, "");
            Check("The venue opens late when only the crew were scheduled early", s.Clock.PlannedOpenMinute == 9 * 60 && s.Clock.OpenMinute == 12 * 60, GameClock.Format(s.Clock.OpenMinute));
            Check("Actions say \"is on the truck today\"", s.State.Staff.AssignBlockReason(Stations.Counter, 12, "t1", true) == "Pat t1 is on the truck today."
                && s.LetGoBlockReason("t1") == "Pat t1 is on the truck today." && s.TrainBlockReason("t1", "cook") == "Pat t1 is on the truck today.", s.TrainBlockReason("t1", "cook"));
            Check("Fee and fuel are paid once, after the save snapshot", Near(s.Cash, cashBefore - 55, 1e-9) && Near(s.State.Ledger.TruckCosts, 55, 1e-9) && Near(s.MorningSnapshot.Cash, cashBefore, 1e-9), F(cashBefore - s.Cash));
            Check("The load moved off the shelves", s.TruckToday.Loaded == 150 && s.State.Stock.Qty(Catalog.HotDog) == 250 - 100 && s.TruckToday.Left(Catalog.HotDog) == 100, s.TruckToday.Loaded + " " + s.State.Stock.Qty(Catalog.HotDog));
            RunDay(s, null);
            DayReport r = s.LastReport;
            double crew = (8.0 + 6.5) * 7;
            Check("Crew paid wage x (event hours + 1), once, and not by the venue", Near(r.TruckWages, crew, 1e-6) && r.Wages < 1e-9, F(r.TruckWages) + " / venue " + F(r.Wages));
            Check("The truck served and the report has the block", r.Truck != null && r.Truck.Served > 20 && r.TruckLine.StartsWith("Food truck at the Farmers' market: " + r.Truck.Served + " served, ") && Near(r.TruckSales, r.Truck.Sales, 1e-6), r.TruckLine);
            double sum = r.OpenCash + r.Sales + r.StandSales - r.Wages - r.Rent - r.RushDeliveries - r.OtherSpending + r.Rewards - r.AdsAndEquipment + r.Borrowed - r.LoanPayment + r.TruckSales - r.TruckCosts - r.TruckWages + r.TruckSold;
            Check("Money adds up from opening to closing cash", Near(sum, r.CloseCash, 1e-6), F(sum) + " / " + F(r.CloseCash));
            Check("Profit today leaves the truck out", Near(s.ProfitToday, r.CloseCash - r.OpenCash - (r.TruckSales - r.TruckCosts - r.TruckWages), 1e-6), F(s.ProfitToday));
            Check("Trip history and booking", s.Truck.History.Count == 1 && s.Truck.History[0].Served == r.Truck.Served && s.Truck.Bookings.Count == 0, "");
            Check("After midnight the crew are free again", !t1.OnTruck && s.State.Staff.Today.HoursOf("t1") == 8, "");
            Check("Crew got the hours and XP", t1.TotalHours > 6.9, F(t1.TotalHours));
        }

        private static void CheckTruckLeftovers()
        {
            foreach (bool isNew in new[] { false, true })
            {
                Simulation s = TMorning(9811, 6, "farmers", "rain", x =>
                {
                    if (isNew) x.TruckBuy("new");
                    foreach (string id in new[] { Catalog.Fries, Catalog.Soda, Catalog.Lemonade }) x.TruckSetMenu(id, false);
                    x.TruckSetLoad(Catalog.HotDog, 100);
                    x.State.Stock.Get(Catalog.HotDog).Qty = 0;
                    x.State.Stock.Receive(Catalog.HotDog, 60, 3.0, 60, 2);   // loses one night in the delivery step: 1
                    x.State.Stock.Receive(Catalog.HotDog, 40, 3.0, 40, 5);   // 4: exactly the load, so the venue has none to sell
                });
                RunDay(s, null);
                TruckReport r = s.LastReport.Truck;
                int sold = r.Served;
                int old = 0, fresh = 0;
                foreach (Batch b in s.State.Stock.Batches(Catalog.HotDog)) { if (b.Nights == (isNew ? 1 : 0)) old += b.Qty; if (b.Nights == (isNew ? 4 : 3)) fresh += b.Qty; }
                int leftOld = Math.Max(0, 60 - sold), leftFresh = 40 - Math.Max(0, sold - 60);
                bool good = isNew
                    ? r.Spoiled == 0 && r.CameBack == 100 - sold && old == leftOld && fresh == leftFresh
                    : r.Spoiled == leftOld && r.CameBack == leftFresh && fresh == leftFresh && old == 0;
                Check(isNew ? "New truck: leftovers come back with their nights" : "Used truck: leftovers lose a night, those at 0 are thrown out", good && sold > 0 && sold < 60,
                    "sold " + sold + ", back " + r.CameBack + ", spoiled " + r.Spoiled + ", on the shelf " + old + " old + " + fresh + " fresh");
            }
        }

        private static void CheckTruckBuzz()
        {
            Simulation s = TMorning(9812, 6, "farmers");
            RunDay(s, null);
            TruckReport r = s.LastReport.Truck;
            bool earned = r.Served >= 20 && r.Stars >= 3.0;
            Check("A good trip starts word of mouth", earned && r.BuzzLine.Length > 0 && s.Truck.Buzz.Count == 1 && s.Truck.Buzz[0].UntilDay == 9, r.Served + " / " + F(r.Stars));
            Check("+2% on days 7, 8 and 9, gone on day 10", Near(s.Truck.BuzzOn(7), 0.02, 1e-9) && Near(s.Truck.BuzzOn(9), 0.02, 1e-9) && s.Truck.BuzzOn(10) == 0, "");
            s.ClearOrder(); s.StartNextDay();
            double with = s.WalkerFactor();
            List<TruckBuzz> keep = new List<TruckBuzz>(s.Truck.Buzz);
            s.Truck.Buzz.Clear();
            double without = s.WalkerFactor();
            Check("The venue's walkers get +2%", Near(with / without, 1.02, 1e-9), F(with / without));
            for (int i = 0; i < 4; i++) s.Truck.Buzz.Add(new TruckBuzz { UntilDay = s.Day + 1, Pct = 0.02 });
            Check("Word of mouth is capped at +6%", Near(s.WalkerFactor() / without, 1.06, 1e-9), F(s.WalkerFactor() / without));
        }

        // ------------------------------------------------------------------ saves

        private static string TJson(SaveService svc, Simulation s)
        {
            SaveState st = new SaveState();
            s.State.Save(st);
            return svc.ToJson(new SaveFile { State = st });
        }

        private static void CheckTruckSaves()
        {
            SaveService svc = new SaveService(new MemorySaveStore(), () => "2026-12-22T10:00:00Z");
            Simulation s = TMorning(9813, 6, "farmers");
            s.State.Truck.Buzz.Add(new TruckBuzz { UntilDay = 7, Pct = 0.02 });
            s.State.Truck.History.Add(new TruckTrip { Day = 5, EventId = "night", Served = 30, Sales = 100, Profit = -5, Stars = 3.5 });
            s.TruckBook(TFirstDay("night", 6), "night");
            string j0 = TJson(svc, s);
            // step 4.2: the trip above was put straight into the history, like a save from step 4.1; loading counts it for the Chapter 5 goals
            Simulation l0 = Simulation.FromSave(svc.FromJson(j0).State);
            Check("Truck save from 4.1: trips in the history count for the goals on load", l0.State.Progress.TruckTrips == 1 && !l0.State.Progress.TruckStar, l0.State.Progress.TruckTrips.ToString());
            string j1 = svc.ToJson(new SaveFile { State = l0.MorningSnapshot });
            Simulation l = Simulation.FromSave(svc.FromJson(j1).State);
            string j2 = svc.ToJson(new SaveFile { State = l.MorningSnapshot });
            Check("Truck save: save -> load -> save gives identical JSON", j1.Contains("\"truck\"") && j1 == j2, j1.Length + " / " + j2.Length);
            Simulation none = TSim(9814, false);
            Check("No truck, no truck block", !TJson(svc, none).Contains("\"truck\""), "");

            SaveFile f = svc.FromJson(j1);
            TruckSave t = f.State.Truck;
            t.Menu.Add("nonsense"); t.Menu.Add(Catalog.Margherita);
            t.Load[Catalog.HotDog] = 100000;
            t.Crew.Add("nobody"); t.Crew.Add("relative");
            t.Level = 9;
            t.Bookings.Add(new TruckBookingSave { Day = 1, Event = "night" });
            t.Bookings.Add(new TruckBookingSave { Day = 9, Event = "moon" });
            Simulation c = Simulation.FromSave(f.State);
            TruckState ts = c.Truck;
            Check("Truck save: silly values are clamped", ts.Menu.Count == 4 && ts.LoadTotal <= 150 && ts.Crew.Count == 2 && Near(ts.Level, 1.6, 1e-9)
                && ts.BookingOn(1) == null && ts.BookingOn(9) == null && ts.Bookings.Count == 2, ts.Menu.Count + " " + ts.LoadTotal + " " + ts.Crew.Count + " " + ts.Level + " " + ts.Bookings.Count);
            SaveFile old = svc.FromJson(j1);
            old.State.Truck = null;
            Check("Old saves load with no truck", !Simulation.FromSave(old.State).Truck.Owned, "");
        }

        private static void CheckTruckReplay()
        {
            SaveService svc = new SaveService(new MemorySaveStore(), () => "2026-12-22T10:00:00Z");
            foreach (uint seed in new uint[] { 7, 42, 20261208 })
            {
                Simulation a = TMorning(seed, 6, "farmers");
                Simulation b = Simulation.FromSave(svc.FromJson(svc.ToJson(new SaveFile { State = a.MorningSnapshot })).State);
                Simulation c = Simulation.FromSave(svc.FromJson(svc.ToJson(new SaveFile { State = a.MorningSnapshot })).State);
                RunDay(a, null);
                RunDay(b, null);
                Rng steps = new Rng(seed);
                while (c.Phase == DayPhase.Open) c.Tick(steps.Range(0.01, 0.1));
                TruckReport x = a.LastReport.Truck, y = b.LastReport.Truck, z = c.LastReport.Truck;
                Check("Loading the morning gives the same truck day (seed " + seed + ")", y != null && x.Served == y.Served && Near(x.Sales, y.Sales, 1e-9) && Near(x.Stars, y.Stars, 1e-9), x.Served + " " + F(x.Sales) + " / " + (y == null ? "none" : y.Served + " " + F(y.Sales)));
                Check("...and uneven frame times do not change it (seed " + seed + ")", z != null && x.Served == z.Served && Near(x.Sales, z.Sales, 1e-9), z == null ? "none" : z.Served + " " + F(z.Sales));
            }
        }

        // ------------------------------------------------------------------ a game without a truck day plays as before

        private static void CheckTruckUnusedGame()
        {
            bool same = true;
            string detail = "";
            foreach (uint seed in new uint[] { 7, 42, 20261208 })
            {
                Simulation a = Simulation.NewGame(seed), b = Simulation.NewGame(seed);
                b.State.Truck.Model = Balance.Truck.Used;
                b.State.Truck.Menu.Add(Catalog.HotDog);
                b.State.Truck.Load[Catalog.HotDog] = 150;
                for (int d = 0; d < 4; d++)
                {
                    RunDay(a, null);
                    RunDay(b, null);
                    if (a.LastReport.Served != b.LastReport.Served || !Near(a.LastReport.Sales, b.LastReport.Sales, 1e-9) || !Near(a.Cash, b.Cash, 1e-9) || a.State.Rng.State != b.State.Rng.State || b.TruckToday != null)
                    { same = false; detail += seed + "/d" + (d + 1) + " "; }
                    a.StartNextDay(); b.StartNextDay();
                }
            }
            Check("A truck with nothing booked plays exactly like no truck: same served, sales, cash and dice over 4 days on 3 seeds", same, detail);
        }

        // ------------------------------------------------------------------ money

        private static void CheckTruckMoney()
        {
            Console.WriteLine("Truck money: used truck, 2 crew (lead $8 + $6.50), hot dog + fries + soda + lemonade, 120%, full load, 20 seeds each (venue events: quiet = dry, rain = rain)");
            Console.WriteLine("  event      day | dry: served  sales  profit stars | rain: served  sales  profit stars");
            double farmDry = 0, farmRain = 0;
            foreach (TruckEventDef ev in TruckEvents.All)
            {
                int day = TFirstDay(ev.Id);
                double rep = ev.NeedReputation > 0 ? 4.0 : 0.0;
                string line = "  " + ev.Id.PadRight(9) + day.ToString().PadLeft(5) + " |";
                foreach (string weather in new[] { "quiet", "rain" })
                {
                    double served = 0, sales = 0, profit = 0, stars = 0;
                    for (uint i = 0; i < 20; i++)
                    {
                        Simulation s = TMorning(5000 + i * 17, day, ev.Id, weather, null, rep);
                        if (!s.TruckOut) throw new Exception("truck did not go to " + ev.Id);
                        RunDay(s, null);
                        TruckReport r = s.LastReport.Truck;
                        served += r.Served; sales += r.Sales; profit += r.Profit; stars += r.Stars;
                    }
                    served /= 20; sales /= 20; profit /= 20; stars /= 20;
                    line += " " + F(served).PadLeft(8) + " " + F(sales).PadLeft(8) + " " + F(profit).PadLeft(8) + " " + F(stars).PadLeft(5) + " |";
                    if (ev.Id == "farmers") { if (weather == "quiet") farmDry = profit; else farmRain = profit; }
                }
                Console.WriteLine(line);
            }
            Check("Money rule: the farmers' market pays on a dry day and loses on a rain day (20-seed average)", farmDry > 0 && farmRain < 0, "dry " + F(farmDry) + ", rain " + F(farmRain));
        }
    }
}
