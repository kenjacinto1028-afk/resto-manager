using System;
using System.Collections.Generic;
using System.Linq;
using Cafe.Core;

namespace CoreCheck
{
    internal static partial class Program
    {
        private static void CheckDelivery43()
        {
            CheckDeliveryLock();
            CheckDeliveryOffUnchanged();
            CheckDeliveryHours();
            CheckDeliveryMoney();
            CheckDeliverySoldOut();
            CheckDeliveryReviews();
            CheckDeliveryMidnight();
            CheckDeliverySaves();
        }

        /// <summary>A restaurant morning with Chapter 3 done, full shelves and the app on.</summary>
        private static Simulation DSim(uint seed, bool on = true)
        {
            Simulation s = KResto(seed);
            s.State.ChaptersCompleted = 3;
            CQuietSky(s);
            Restock(s);
            if (on && !s.SetDeliveryOn(true)) throw new Exception("delivery refused");
            return s;
        }

        /// <summary>No walk-ins can queue any more; app orders are placed by hand.</summary>
        private static void DShutDoor(Simulation s)
        {
            s.State.Clock.Closed = true;
        }

        private static void DUntilDone(Simulation s)
        {
            for (int i = 0; i < 5000 && s.Phase == DayPhase.Open && s.OpenDeliveries > 0; i++) s.Tick(0.1);
        }

        private static void CheckDeliveryLock()
        {
            Simulation stand = CSim(9900);
            Check("Delivery: locked at the stand, switching refused", !stand.DeliveryUnlocked && !stand.SetDeliveryOn(true) && !stand.DeliveryOn, "");
            Simulation s = KResto(9901);
            s.State.ChaptersCompleted = 2;
            Check("Delivery: locked before Chapter 3 is done", s.AtRestaurant && !s.DeliveryUnlocked && !s.SetDeliveryOn(true) && !s.DeliveryOn, "");
            s.State.ChaptersCompleted = 3;
            Check("Delivery: opens at a restaurant with Chapter 3 done", s.DeliveryUnlocked && s.SetDeliveryOn(true) && s.DeliveryOn && s.AppRatingText == "New" && Near(s.AppRating, 4.0, 1e-9), s.AppRatingText);
        }

        private static void CheckDeliveryOffUnchanged()
        {
            // served / cash / main dice of three restaurant days with a waiter and window 2, recorded on the code before step 4.3
            // step 4.4: the last day(s) were re-recorded: Marco no longer follows you to a restaurant (and a street critic may visit from the 3rd night)
            uint[] seeds = { 7, 42, 20261208 };
            string[] expect =
            {
                // step 4.5: re-recorded: seed 7 only: a restaurant game is at Chapter 4, so the new events and manager moments now happen in it (with them locked the old numbers come out unchanged)
                "34/5723.97/3689177563 47/6143.97/1770481825 45/6275.94/569837071",
                "50/5817.97/922937910 25/6043.97/1981208415 49/6205.94/3346724229",
                "47/5803.97/3298633089 56/6191.97/2403287087 30/6255.94/3429785321"
            };
            for (int i = 0; i < seeds.Length; i++)
            {
                string line = DOffRun(seeds[i]);
                Check("Delivery off: three restaurant days are identical to the code before (seed " + seeds[i] + ")", line == expect[i], line);
            }
        }

        private static void CheckDeliveryHours()
        {
            double[] rates = Balance.Delivery.OrdersPerHour;
            double[] keep = (double[])rates.Clone();
            for (int h = 0; h < rates.Length; h++) rates[h] = 60;   // flood the app
            try
            {
                Simulation s = DSim(9902);
                int most = 0;
                bool inHours = true, noFast = true, couriers = false;
                int open = s.State.Clock.OpenMinute, close = s.State.Clock.CloseMinute, seen = 0;
                for (int i = 0; i < 200000 && s.Phase == DayPhase.Open; i++)
                {
                    s.Tick(0.1);
                    most = Math.Max(most, s.OpenDeliveries);
                    if (s.Phase != DayPhase.Open) break;
                    if (s.OpenDeliveries > 0 && s.State.Clock.FastForward) noFast = false;
                    if (s.Couriers.Any(c => c.Carrying)) couriers = true;
                    for (; seen < s.DeliveryOrdersToday.Count; seen++)
                    {
                        double m = s.DeliveryOrdersToday[seen].InMinute;
                        if (m < open || m >= close - Balance.Delivery.LastOrderMinutes) inHours = false;
                    }
                }
                Check("Delivery: orders only while open, never in the last 15 minutes", seen > 0 && inHours, seen + " orders, " + open + "-" + close);
                Check("Delivery: never more than 6 open", most == Balance.Delivery.MaxOpen, most.ToString());
                Check("Delivery: the day does not fast-forward with an order open; couriers take the bags", noFast && couriers, "");
                DayReport r = s.LastReport;
                Check("Delivery: the report line", r.DeliveryLine.StartsWith("Delivery (Hungry Hop): ") && r.DeliveryLine.Contains(" app fee, "), r.DeliveryLine);
            }
            finally { for (int h = 0; h < rates.Length; h++) rates[h] = keep[h]; }

            Simulation late = DSim(9903);
            foreach (Employee e in late.State.Staff.People) e.LateUntil = 1440;
            for (int h = 0; h < Schedule.Hours; h++) late.State.Staff.Assign(Stations.Counter, h, late.State.Staff.People[0].Id, late.HasFryer);
            late.State.Staff.MarkTodayDirty();
            late.Tick(0.1);
            Check("Delivery: no order without a lead on duty", late.CurrentCrew().Lead == null && !late.TakeDeliveryOrder() && late.OpenDeliveries == 0, "");
        }

        private static void CheckDeliveryMoney()
        {
            Simulation s = DSim(9904);
            s.State.Deals.StampOn = true;
            DShutDoor(s);
            int lifetime = s.State.LifetimeServed, served = 0;
            bool noStamp = true;
            double bills = 0;
            s.Events.Served += delegate (Guest g, double bill) { served++; bills += bill; if (g.OnCard || g.Free) noStamp = false; };
            for (int i = 0; i < 12; i++)
            {
                s.TakeDeliveryOrder();
                if (i % 3 == 2) DUntilDone(s);
            }
            DUntilDone(s);
            Ledger l = s.State.Ledger;
            Check("Delivery: picked-up orders count as served guests", served == 12 && s.Stats.Served == 12 && s.State.LifetimeServed == lifetime + 12 && s.Stats.DeliveryOrders == 12 && s.State.Delivery.Total == 12, served.ToString());
            Check("Delivery: the app keeps 25%, out of the cash and into the ledger", bills > 0 && Near(l.Sales, bills, 1e-9) && Near(l.AppFees, bills * 0.25, 1e-9) && Near(s.Cash, l.OpenCash + l.Sales - l.Wages - l.AppFees, 1e-6), F(bills) + " " + F(l.AppFees));
            Check("Delivery: no star rating for the restaurant, a review on the app", s.Stats.Ratings.Count == 0 && s.AppReviews == 12, s.Stats.Ratings.Count + " " + s.AppReviews);
            Check("Delivery: the stamp card is never used", s.StampActive && noStamp && s.Stats.FreeMeals == 0, "");
            Check("Delivery: an app order never appears in the guest list", !s.Guests.Any(g => g.Delivery), "");
        }

        private static void CheckDeliverySoldOut()
        {
            Simulation s = DSim(9905);
            s.State.Owned.Add(Catalog.UpBurger);
            s.State.Owned.Remove(Catalog.UpFryer);
            s.SyncMachines();
            DShutDoor(s);
            s.State.Stock.Get(Catalog.HotDog).Qty = 0;
            s.State.Stock.Receive(Catalog.Burger, 100, 3, 100);
            int missed = 0;
            for (int i = 0; i < 40; i++)
            {
                int open = s.OpenDeliveries;
                if (!s.TakeDeliveryOrder()) { missed++; if (s.OpenDeliveries != open) missed = -999; }
            }
            Check("Delivery: sold out means missed, no order and no review", missed > 0 && s.Stats.DeliveryMissed == missed && s.AppReviews == 0, missed.ToString());
        }

        private static void CheckDeliveryReviews()
        {
            Check("Delivery review: on time 5, late 3.5, very late 2, stale or wrong -1",
                Simulation.DeliveryStars(4, false, Balance.Delivery.LateMinutes) == 5 && Simulation.DeliveryStars(4, false, Balance.Delivery.LateMinutes + 0.5) == 3.5 && Simulation.DeliveryStars(4, false, 41) == 2 && Simulation.DeliveryStars(4, true, 10) == 4, "");
            Check("Delivery review: weak food 4 or 3, never under 1",
                Simulation.DeliveryStars(3.4, false, 10) == 4 && Simulation.DeliveryStars(2.4, false, 10) == 3 && Simulation.DeliveryStars(1, true, 60) == 1, "");
            Simulation s = DSim(9906);
            for (int i = 0; i < 10; i++) s.State.Delivery.AddReview(1);
            double low = s.DeliveryRate();
            for (int i = 0; i < 30; i++) s.State.Delivery.AddReview(4);
            double normal = s.DeliveryRate();
            Check("Delivery: the rating is the average of the last 30 reviews", s.AppReviews == 30 && Near(s.AppRating, 4.0, 1e-9), F(s.AppRating));
            Check("Delivery: under 3.5 the app shows you half as much", Near(low, normal * 0.5, 1e-9), F(low) + " " + F(normal));
            for (int i = 0; i < 30; i++) s.State.Delivery.AddReview(5);
            Check("Delivery: 4.5 or more gives 1.2", Near(s.DeliveryRate(), normal * 1.2, 1e-9), "");
        }

        private static void CheckDeliveryMidnight()
        {
            DeliveryOrder unused;
            Simulation t = DSim(9907);
            t.State.Delivery.AddReview(3.5);
            List<string> notices = new List<string>();
            t.Events.Notice += delegate (string n) { notices.Add(n); };
            DShutDoor(t);
            t.TakeDeliveryOrder();
            unused = t.DeliveryOrdersToday[0];
            t.State.Clock.Minute = Balance.Time.MidnightMinute - 0.05;
            t.Tick(0.1);
            DayReport r = t.LastReport;
            Check("Delivery: not picked up by midnight is cancelled: 1 star, no money",
                t.Phase == DayPhase.Midnight && unused.Status == DeliveryStatus.Cancelled && unused.Stars == 1 && r.DeliveryCancelled == 1 && r.AppFees == 0 && t.Stats.Served == 0 && t.OpenDeliveries == 0 && t.Couriers.Count == 0 && t.AppReviews == 2, r.DeliveryLine);
            Check("Delivery: the report names the cancelled order", r.DeliveryLine.Contains("1 cancelled at midnight"), r.DeliveryLine);
            Check("Delivery: a notice when the rating falls under 3.5", notices.Any(n => n.Contains("fell under 3.5")), string.Join("|", notices.ToArray()));
        }

        private static void CheckDeliverySaves()
        {
            SaveService svc = new SaveService(new MemorySaveStore(), () => "2026-12-22T10:00:00Z");
            Simulation off = DSim(9908, false);
            string j = TJson(svc, off);
            Check("Delivery save: no block while never switched on", !j.Contains("\"delivery\""), "");
            Simulation old = Simulation.FromSave(svc.FromJson(j).State);
            Check("Delivery save: a save without the block loads off and new", !old.DeliveryOn && old.AppReviews == 0 && old.State.Delivery.Total == 0, "");
            off.SetDeliveryOn(true);
            off.State.Delivery.AddReview(3.5); off.State.Delivery.AddReview(5);
            off.State.Delivery.Total = 7;
            Simulation back = Simulation.FromSave(svc.FromJson(TJson(svc, off)).State);
            Check("Delivery save: round trip", back.DeliveryOn && back.AppReviews == 2 && Near(back.AppRating, 4.25, 1e-9) && back.State.Delivery.Total == 7, F(back.AppRating));
            SaveState st = new SaveState();
            off.State.Save(st);
            st.Delivery.Total = -4;
            st.Delivery.Reviews.Clear();
            for (int i = 0; i < 40; i++) st.Delivery.Reviews.Add(i % 2 == 0 ? 99 : -3);
            Simulation silly = Simulation.FromSave(st);
            Check("Delivery save: silly values are clamped", silly.State.Delivery.Total == 0 && silly.AppReviews == 30 && silly.State.Delivery.Reviews.All(v => v >= 1 && v <= 5), "");
        }

        /// <summary>Three restaurant days with a waiter and window 2: served, cash and dice state per day.</summary>
        private static string DOffRun(uint seed)
        {
            Simulation s = WResto(seed, true);
            s.State.Needs.Frozen = true;   // step 5B.3: the recorded numbers were made without guest needs
            CornerRegularsOnly(s);   // step 4.5b: without the street regulars, so the recorded numbers still prove nothing else moved
            WStaff(s, "c2", Stations.Counter2);
            WStaff(s, "w1", Stations.Waiter1);
            string line = "";
            for (int d = 0; d < 3; d++)
            {
                Restock(s);
                s.State.MenuMix.Label = ""; s.State.MenuMix.Name = "";
                RunDay(s, null);
                line += (d > 0 ? " " : "") + s.LastReport.Served + "/" + F(s.Cash) + "/" + s.State.Rng.State;
                CNextDay(s);
            }
            return line;
        }
    }
}
