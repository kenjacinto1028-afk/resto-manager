using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>Where a delivery order is (step 4.3).</summary>
    public enum DeliveryStatus { Cooking, Packed, PickedUp, Cancelled }

    /// <summary>One app order of today, for the Delivery tab.</summary>
    public sealed class DeliveryOrder
    {
        internal Guest Guest;
        internal Courier Courier;
        /// <summary>Clock minute the order came in.</summary>
        public double InMinute { get; internal set; }
        public string Text { get; internal set; }
        /// <summary>Game minutes from the order coming in to the bag being packed (-1 = not packed yet).</summary>
        public double PackedIn { get; internal set; }
        /// <summary>The app review (0 until picked up or cancelled).</summary>
        public double Stars { get; internal set; }
        public DeliveryStatus Status { get; internal set; }
    }

    public enum CourierStage { ToDoor, Waiting, Leaving }

    /// <summary>The courier of one order. The view reads Pos, Heading, Moving, Carrying, Stage and Id.</summary>
    public sealed class Courier
    {
        public int Id { get; internal set; }
        public Vec2 Pos { get; internal set; }
        public Vec2 Heading { get; internal set; }
        public bool Moving { get { return Path.Count > 0; } }
        /// <summary>The bag is in the courier's hands.</summary>
        public bool Carrying { get; internal set; }
        public CourierStage Stage { get; internal set; }
        /// <summary>False until it is time to set off (not drawn before that).</summary>
        public bool Visible { get; internal set; }
        internal readonly List<Vec2> Path = new List<Vec2>();
        internal int Side;          // +1 comes from the east, -1 from the west
    }

    /// <summary>Step 4.3 delivery apps (docs/specs/4.3-delivery-apps.md). With the app off nothing here rolls a die or changes anything.</summary>
    public sealed partial class Simulation
    {
        public static readonly string DeliveryLockedText = "Unlocks with Chapter " + Balance.Delivery.ChaptersNeeded + " done and a rented restaurant";

        private readonly List<DeliveryOrder> _deliveries = new List<DeliveryOrder>();   // open: not picked up yet
        private readonly List<Courier> _couriers = new List<Courier>();
        private Rng _deliveryRng;                 // own dice: arrivals and couriers
        private double _ratingThisMorning;

        public bool DeliveryUnlocked { get { return AtRestaurant && State.ChaptersCompleted >= Balance.Delivery.ChaptersNeeded; } }
        public bool DeliveryOn { get { return State.Delivery.On; } }
        public double AppRating { get { return State.Delivery.Rating; } }
        public int AppReviews { get { return State.Delivery.Reviews.Count; } }
        public IReadOnlyList<DeliveryOrder> DeliveryOrdersToday { get { return Stats.DeliveryList; } }
        public IReadOnlyList<Courier> Couriers { get { return _couriers; } }
        public int OpenDeliveries { get { return _deliveries.Count; } }

        /// <summary>Switch the app on or off. Off stops new orders; open ones are still finished.</summary>
        public bool SetDeliveryOn(bool on)
        {
            if (!DeliveryUnlocked || Phase == DayPhase.GameOver) return false;
            State.Delivery.On = on;
            return true;
        }

        private static string RatingText(double v) { return v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "\u2605"; }

        /// <summary>"4.3★ from 30 reviews", or "New".</summary>
        public string AppRatingText { get { int n = AppReviews; return n == 0 ? "New" : RatingText(AppRating) + " from " + n + (n == 1 ? " review" : " reviews"); } }

        /// <summary>Menu pack 6: a Thai main is on the menu and in stock, so the app brings more orders.</summary>
        public bool ThaiOnTheApp { get { return AtRestaurant && AvailableMains(Catalog.Thai).Count > 0; } }

        /// <summary>Orders per hour right now: the hour, the weather, your reputation and your app rating.</summary>
        public double DeliveryRate()
        {
            double rate = Balance.Delivery.OrdersPerHour[Math.Max(0, Math.Min(23, (int)Math.Floor(State.Clock.Hour)))];
            if (Raining || Snowing) rate *= Balance.Delivery.WetMultiplier;
            rate *= Math.Max(Balance.Delivery.RepMin, Math.Min(Balance.Delivery.RepMax, 1.0 + Balance.Delivery.RepStep * (Reputation - 3.0)));
            double app = AppRating;
            if (app < Balance.Delivery.LowRating - 1e-9) rate *= Balance.Delivery.LowMultiplier;
            else if (app >= Balance.Delivery.TopRating - 1e-9) rate *= Balance.Delivery.TopMultiplier;
            if (ThaiOnTheApp) rate *= Balance.Cuisine.ThaiDeliveryRate;   // menu pack 6
            return rate;
        }

        private void DeliveryMorning()
        {
            _deliveries.Clear();
            _couriers.Clear();
            unchecked { _deliveryRng = new Rng(_tasteSeed ^ ((uint)State.Day * 0x85EBCA77u) ^ 0x51D3A7C9u); }
            _ratingThisMorning = AppRating;
        }

        private bool CanTakeDeliveries()
        {
            GameClock c = State.Clock;
            return State.Delivery.On && DeliveryUnlocked && !c.Closed && !c.FastForward && c.Minute < c.CloseMinute - Balance.Delivery.LastOrderMinutes
                && _deliveries.Count < Balance.Delivery.MaxOpen && CurrentCrew().Lead != null && FoodLeft();
        }

        private void TickDelivery(double dt, double minutesAdded)
        {
            if (CanTakeDeliveries() && _deliveryRng.NextDouble() < DeliveryRate() * minutesAdded / 60.0) TakeDeliveryOrder();
            for (int i = _couriers.Count - 1; i >= 0; i--) StepCourier(_couriers[i], dt);
        }

        /// <summary>A new app order comes in now: rolled like a counter order, then it is a ticket in the kitchen. False when it was sold out.</summary>
        internal bool TakeDeliveryOrder()
        {
            Crew crew = CurrentCrew();
            if (crew.Lead == null) return false;
            Guest g = new Guest { Delivery = true, Id = NextGuestId() };
            if (!Service.RollOrder(g, crew.Helper != null ? crew.Helper : crew.Lead, crew.Lead))
            {
                Stats.DeliveryMissed++;
                return false;
            }
            double minute = State.Clock.Minute;
            g.DeliveryInMinute = minute;
            g.CourierAt = minute + _deliveryRng.Range(Balance.Delivery.CourierMinMinutes, Balance.Delivery.CourierMaxMinutes);
            g.OnTicket = true;
            g.TicketAt = _now;
            _tickets.Add(g);
            Courier c = new Courier { Id = g.Id, Side = _deliveryRng.Chance(0.5) ? 1 : -1, Stage = CourierStage.ToDoor };
            c.Pos = new Vec2(c.Side * Balance.Layout.ExitX, Balance.Layout.LeaveZ);
            c.Heading = new Vec2(-c.Side, 0);
            _couriers.Add(c);
            DeliveryOrder o = new DeliveryOrder { Guest = g, Courier = c, InMinute = minute, Text = g.Order.Text, PackedIn = -1, Status = DeliveryStatus.Cooking };
            _deliveries.Add(o);
            Stats.DeliveryList.Add(o);
            return true;
        }

        /// <summary>The bag is ready by the door.</summary>
        internal void DeliveryPacked(Guest g)
        {
            g.PackedAtMinute = State.Clock.Minute;
            for (int i = 0; i < _deliveries.Count; i++)
                if (_deliveries[i].Guest == g) { _deliveries[i].PackedIn = g.PackedAtMinute - g.DeliveryInMinute; _deliveries[i].Status = DeliveryStatus.Packed; }
        }

        private static double CourierSpeed { get { return (Balance.Guests.WalkSpeedMin + Balance.Guests.WalkSpeedMax) * 0.5; } }   // metres per sim second

        private static Vec2 CourierDoor { get { return new Vec2(Balance.Restaurant.DoorX, Balance.Restaurant.OutsideZ); } }

        /// <summary>Sidewalk to the door, or back.</summary>
        private static double CourierWalk(Courier c)
        {
            return Math.Abs(c.Side * Balance.Layout.ExitX - Balance.Restaurant.DoorX) + (Balance.Layout.LeaveZ - Balance.Restaurant.OutsideZ);
        }

        private void StepCourier(Courier c, double dt)
        {
            DeliveryOrder o = null;
            for (int i = 0; i < _deliveries.Count; i++) if (_deliveries[i].Courier == c) o = _deliveries[i];
            if (c.Stage == CourierStage.ToDoor && !c.Visible)
            {
                if (o == null) return;
                // set off so as to reach the door at CourierAt; with less time than the whole walk, start closer in
                double left = (o.Guest.CourierAt - State.Clock.Minute) / Balance.Time.GameMinutesPerSimSecond * CourierSpeed;
                if (left > CourierWalk(c)) return;
                c.Visible = true;
                Vec2 corner = new Vec2(Balance.Restaurant.DoorX, Balance.Layout.LeaveZ);
                double down = Balance.Layout.LeaveZ - Balance.Restaurant.OutsideZ;
                if (left > down) { c.Pos = new Vec2(Balance.Restaurant.DoorX + c.Side * (left - down), Balance.Layout.LeaveZ); c.Path.Add(corner); }
                else c.Pos = new Vec2(Balance.Restaurant.DoorX, Balance.Restaurant.OutsideZ + Math.Max(0.0, left));
                c.Path.Add(CourierDoor);
            }
            double step = CourierSpeed * dt;
            while (step > 1e-9 && c.Path.Count > 0)
            {
                Vec2 t = c.Path[0];
                double dx = t.X - c.Pos.X, dz = t.Z - c.Pos.Z, d = Math.Sqrt(dx * dx + dz * dz);
                if (d > 1e-9) c.Heading = new Vec2(dx / d, dz / d);
                if (d <= step + 1e-9) { c.Pos = t; c.Path.RemoveAt(0); step -= d; }
                else { c.Pos = new Vec2(c.Pos.X + dx / d * step, c.Pos.Z + dz / d * step); step = 0; }
            }
            if (c.Path.Count > 0) return;
            if (c.Stage == CourierStage.Leaving) { _couriers.Remove(c); return; }
            if (c.Stage == CourierStage.ToDoor) { c.Stage = CourierStage.Waiting; c.Heading = new Vec2(0, -1); }
            if (o == null || o.Status != DeliveryStatus.Packed) return;
            PickUp(o);
            c.Carrying = true;
            c.Stage = CourierStage.Leaving;
            c.Path.Add(new Vec2(Balance.Restaurant.DoorX, Balance.Layout.LeaveZ));
            c.Path.Add(new Vec2(c.Side * Balance.Layout.ExitX, Balance.Layout.LeaveZ));
        }

        /// <summary>The courier takes the bag: the money, the app's fee and the review.</summary>
        private void PickUp(DeliveryOrder o)
        {
            Guest g = o.Guest;
            g.Pos = o.Courier.Pos;
            g.OnTicket = false;
            double bill = Service.Charge(g);
            double fee = bill * AppFeeShare;   // step 5B.1
            State.Wallet.Spend(fee);
            State.Ledger.AppFees += fee;
            Stats.DeliveryOrders++;
            Stats.DeliverySales += bill;
            Stats.DeliveryFees += fee;
            if (o.PackedIn > Balance.Delivery.LateMinutes) Stats.DeliveryLate++;
            o.Stars = DeliveryStars(g.Quality, g.Stale || g.WrongOrder, o.PackedIn);
            if (g.TooHot) o.Stars = Math.Round(Math.Max(1.0, o.Stars - Balance.Spice.TooHotStars), 1);   // menu pack 6: no bonus for loving it
            o.Status = DeliveryStatus.PickedUp;
            State.Delivery.AddReview(o.Stars);
            State.Delivery.Total++;
            _deliveries.Remove(o);
            Events.RaiseServed(g, bill);
        }

        /// <summary>The review of a picked-up order, 1 to 5 with one decimal.</summary>
        public static double DeliveryStars(double quality, bool staleOrWrong, double packedInMinutes)
        {
            double s = quality < Balance.Delivery.OkFood ? 3.0 : (quality < Balance.Delivery.GoodFood ? 4.0 : 5.0);
            if (staleOrWrong) s -= Balance.Delivery.StalePenalty;
            if (packedInMinutes > Balance.Delivery.VeryLateMinutes) s -= Balance.Delivery.VeryLatePenalty;
            else if (packedInMinutes > Balance.Delivery.LateMinutes) s -= Balance.Delivery.LatePenalty;
            return Math.Round(Math.Max(1.0, Math.Min(5.0, s)), 1);
        }

        /// <summary>Midnight: whatever was not picked up is cancelled (nothing charged, 1 star each) and the couriers go home.</summary>
        private void DeliveryMidnight()
        {
            for (int i = 0; i < _deliveries.Count; i++)
            {
                DeliveryOrder o = _deliveries[i];
                _tickets.Remove(o.Guest);
                Service.Drop(o.Guest);
                Service2.Drop(o.Guest);
                o.Guest.OnTicket = false;
                o.Status = DeliveryStatus.Cancelled;
                o.Stars = 1;
                State.Delivery.AddReview(1);
                Stats.DeliveryCancelled++;
            }
            _deliveries.Clear();
            _couriers.Clear();
            bool wasLow = _ratingThisMorning < Balance.Delivery.LowRating - 1e-9, low = AppRating < Balance.Delivery.LowRating - 1e-9;
            if (low && !wasLow) Events.RaiseNotice(Balance.Delivery.AppName + ": your rating fell under " + RatingText(Balance.Delivery.LowRating) + ". The app now shows you to fewer people.");
            else if (!low && wasLow) Events.RaiseNotice(Balance.Delivery.AppName + ": your rating is back over " + RatingText(Balance.Delivery.LowRating) + ".");
        }

        private void FillDeliveryReport(DayReport r)
        {
            r.DeliveryOrders = Stats.DeliveryOrders; r.DeliveryLate = Stats.DeliveryLate; r.DeliveryMissed = Stats.DeliveryMissed; r.DeliveryCancelled = Stats.DeliveryCancelled;
            r.DeliverySales = Stats.DeliverySales; r.AppFees = State.Ledger.AppFees; r.AppRating = AppRating;
            if (r.DeliveryOrders + r.DeliveryMissed + r.DeliveryCancelled == 0) return;
            string t = "Delivery (" + Balance.Delivery.AppName + "): " + r.DeliveryOrders + (r.DeliveryOrders == 1 ? " order, " : " orders, ") + Wallet.Money(r.DeliverySales) + " sales, "
                + Wallet.Money(r.AppFees) + " app fee, " + r.DeliveryLate + " late. App rating " + (AppReviews == 0 ? "New" : RatingText(r.AppRating)) + ".";
            List<string> more = new List<string>();
            if (r.DeliveryMissed > 0) more.Add(r.DeliveryMissed + " missed (sold out)");
            if (r.DeliveryCancelled > 0) more.Add(r.DeliveryCancelled + " cancelled at midnight");
            if (more.Count > 0) t += " " + string.Join(", ", more.ToArray()) + ".";
            r.DeliveryLine = t;
        }
    }
}
