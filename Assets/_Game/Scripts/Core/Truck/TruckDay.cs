using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    public enum TruckGuestState { Arrive, Queue, Order, Eat, Leave }

    /// <summary>Positions around the truck, in truck-area coordinates (metres, x along the truck, z out from the hatch).</summary>
    public static class TruckLayout
    {
        public static readonly Vec2 Hatch = new Vec2(0.0, 1.6);
        public static readonly Vec2 OrderSpot = new Vec2(0.0, 2.4);
        public const double LineX = 1.2, LineZ = 2.4, LineSpacing = 0.8;
        public const double EdgeX = 9.0, EdgeZMin = 4.5, EdgeZMax = 6.5;
        public const double RingMin = 4.0, RingMax = 6.0;

        /// <summary>Step 4.4: where Taco Tina's truck stands when she turns up.</summary>
        public static readonly Vec2 TinaSpot = new Vec2(7.0, 1.0);

        public static Vec2 LineSpot(int i) { return new Vec2(LineX + i * LineSpacing, LineZ); }
    }

    /// <summary>One person at the truck (for the view).</summary>
    public sealed class TruckGuest
    {
        public int Id { get; internal set; }
        public TruckGuestState State { get; internal set; }
        public Vec2 Pos { get; internal set; }
        public Vec2 Heading { get; internal set; }
        public string Bubble { get; internal set; }
        public double Look { get; internal set; }
        public bool Moving { get; internal set; }

        internal double BubbleTimer, Speed, Patience, Waited, Timer;
        internal Vec2 Target;
        internal string Food, Drink;
        internal bool SecondChoice;
        /// <summary>Step 4.4: the festival critic.</summary>
        public bool IsCritic { get; internal set; }
        /// <summary>Step 4.4: walking over to Taco Tina's.</summary>
        public bool ToTina { get; internal set; }
    }

    /// <summary>
    /// The truck's day at an event (step 4.1 spec section 6). Runtime only, never saved. It has its own dice and
    /// runs in fixed steps of 0.1 sim-seconds counted from the event's opening, so frame rate and fast-forward
    /// do not change what happens.
    /// </summary>
    public sealed class TruckDay
    {
        /// <summary>Step 7.2: false while "staff trouble" is off.</summary>
        public bool Mood = true;
        public TruckEventDef Event { get; internal set; }
        public int Day { get; internal set; }
        public int OpenMinute { get { return Event.OpenHour * 60; } }
        public int CloseMinute { get { return Event.CloseHour * 60; } }
        public bool IsNew { get; internal set; }
        public int Served { get; internal set; }
        public double Sales { get; internal set; }
        public double FoodCost { get; internal set; }
        public double Fee { get; internal set; }
        public double Upkeep { get; internal set; }
        /// <summary>What the crew are paid for this trip (event hours + 1 each).</summary>
        public double CrewPay { get; internal set; }
        public int LeftInLine { get; internal set; }
        public int LineTooLong { get; internal set; }
        public int SoldOut { get; internal set; }
        public int Loaded { get; internal set; }
        /// <summary>True after midnight: the truck is home again.</summary>
        public bool Finished { get; internal set; }

        // ---------- step 4.4: Taco Tina and the festival critic ----------

        public bool TinaHere { get; internal set; }
        public int LostToTina { get; internal set; }
        internal double TinaLevel, TinaAppeal;
        public bool CriticToday { get; internal set; }
        /// <summary>The critic's verdict: 0 until they are served (or if they never are).</summary>
        public int CriticStars { get; private set; }
        public string CriticWhy { get; private set; }
        private bool _criticCame;

        /// <summary>The average price of the truck's menu against the fair prices.</summary>
        public double PriceLevel
        {
            get
            {
                if (MenuList.Count == 0) return 1.0;
                double s = 0;
                for (int i = 0; i < MenuList.Count; i++) s += PriceOf(MenuList[i]) / Pricing.Fair(MenuList[i]);
                return s / MenuList.Count;
            }
        }

        /// <summary>Your appeal against Tina: today's stars (reputation before 5 are served) minus 1.2 x the difference in price level.</summary>
        public double AppealVsTina
        {
            get { return (Served >= Balance.Rival.MyTodayMinRatings ? Stars : Reputation) - Balance.Rival.PricePenalty * (PriceLevel - TinaLevel); }
        }

        /// <summary>The share of arrivals who go to Tina right now (0 when she is not there).</summary>
        public double TinaStealChance
        {
            get
            {
                if (!TinaHere) return 0.0;
                double p = Balance.Rival.StealBase + Balance.Rival.StealSlope * (TinaAppeal - AppealVsTina);
                return Math.Max(Balance.Rival.StealMin, Math.Min(Balance.Rival.StealMax, p));
            }
        }

        private void CriticMissed(string why)
        {
            if (CriticStars > 0 || !string.IsNullOrEmpty(CriticWhy)) return;
            CriticWhy = why;
        }

        public double Profit { get { return Sales - Fee - Upkeep - CrewPay - FoodCost; } }
        public double Stars
        {
            get
            {
                if (Ratings.Count == 0) return 0.0;
                double s = 0;
                for (int i = 0; i < Ratings.Count; i++) s += Ratings[i];
                return s / Ratings.Count;
            }
        }
        public int LineLength { get { return Line.Count; } }
        public IReadOnlyList<TruckGuest> Guests { get { return GuestList; } }
        public IReadOnlyList<Employee> Crew { get { return CrewList; } }
        public IReadOnlyList<string> Menu { get { return MenuList; } }
        public double PriceOf(string itemId) { double p; return Prices.TryGetValue(itemId, out p) ? p : 0.0; }
        /// <summary>Portions of a menu item left on the truck.</summary>
        public int Left(string itemId)
        {
            int n = Stock.Qty(itemId);
            if (itemId == Catalog.HerbFries) n = Math.Min(n, Stock.Qty(Catalog.Fries));   // herb fries are fries with herbs
            return n;
        }

        internal readonly List<int> Ratings = new List<int>();
        internal readonly List<TruckGuest> GuestList = new List<TruckGuest>();
        internal readonly List<TruckGuest> Line = new List<TruckGuest>();
        internal readonly List<Employee> CrewList = new List<Employee>();
        internal readonly List<string> MenuList = new List<string>();
        internal readonly Dictionary<string, double> Prices = new Dictionary<string, double>();
        internal readonly Inventory Stock = new Inventory();
        internal Employee Lead;
        internal Rng Rng;
        internal double Reputation;
        internal bool Rain, Snow, HeatWave;
        internal bool CrewPaid;

        private long _steps;
        private double _spawn = -1;
        private TruckGuest _ordering;
        private int _nextId = 1;

        private static double StepMinutes { get { return Balance.Truck.MaxStepSimSeconds * Balance.Time.GameMinutesPerSimSecond; } }

        /// <summary>The game minute the truck has been played up to.</summary>
        public double Minute { get { return OpenMinute + _steps * StepMinutes; } }

        /// <summary>Guests per game hour at this event today (spec section 6).</summary>
        public double GuestsPerHour
        {
            get
            {
                double weather = Rain ? Event.RainMultiplier : Snow ? Event.SnowMultiplier : 1.0;
                double rep = Math.Max(Balance.Truck.RepMin, Math.Min(Balance.Truck.RepMax, Balance.Truck.RepBase + Balance.Truck.RepPerStar * (Reputation - Balance.Truck.RepMiddle)));
                return Balance.Truck.BaseGuestsPerHour * Event.Crowd * weather * rep;
            }
        }

        /// <summary>Play every whole step up to this game minute (never past midnight).</summary>
        internal void RunTo(double minute)
        {
            minute = Math.Min(minute, Balance.Time.MidnightMinute);
            while (OpenMinute + (_steps + 1) * StepMinutes <= minute + 1e-6)
            {
                _steps++;
                Step(Balance.Truck.MaxStepSimSeconds);
            }
        }

        /// <summary>Midnight: everybody goes home (no rating for the line).</summary>
        internal void SendEveryoneHome()
        {
            // step 4.4: the critic never got served
            if (CriticToday) CriticMissed(_criticCame ? "never made it to the window" : "found the truck sold out");
            Line.Clear();
            GuestList.Clear();
            _ordering = null;
        }

        private double GapSeconds()
        {
            double perSimHour = 60.0 / Balance.Time.GameMinutesPerSimSecond;   // 37.5 sim-seconds in a game hour
            return Rng.Range(Balance.Truck.GapMin, Balance.Truck.GapMax) * perSimHour / Math.Max(0.05, GuestsPerHour);
        }

        private void Step(double dt)
        {
            if (Minute < CloseMinute)
            {
                if (_spawn < 0) _spawn = GapSeconds();
                _spawn -= dt;
                if (_spawn <= 0) { Arrive(); _spawn += GapSeconds(); }
            }

            for (int i = 0; i < GuestList.Count; i++) Move(GuestList[i], dt);
            Serve(dt);

            for (int i = GuestList.Count - 1; i >= 0; i--)
            {
                TruckGuest g = GuestList[i];
                if (g.BubbleTimer > 0) { g.BubbleTimer -= dt; if (g.BubbleTimer <= 0) g.Bubble = null; }
                switch (g.State)
                {
                    case TruckGuestState.Arrive:
                    case TruckGuestState.Queue:
                        if (g == _ordering) break;
                        g.Waited += dt;
                        g.Patience -= dt;
                        if (g.Patience <= 0) { LeftInLine++; if (g.IsCritic) CriticMissed("left the line after waiting too long"); Drop(g, "Too slow..."); }
                        break;
                    case TruckGuestState.Order:
                        g.Waited += dt;
                        break;
                    case TruckGuestState.Eat:
                        if (!g.Moving) { g.Timer -= dt; if (g.Timer <= 0) Leave(g); }
                        break;
                    case TruckGuestState.Leave:
                        if (!g.Moving) GuestList.RemoveAt(i);
                        break;
                }
            }
        }

        private static void Move(TruckGuest g, double dt)
        {
            double dx = g.Target.X - g.Pos.X, dz = g.Target.Z - g.Pos.Z;
            double d = Math.Sqrt(dx * dx + dz * dz);
            double step = g.Speed * dt;
            if (d <= step || d < 1e-9) { g.Pos = g.Target; g.Moving = false; }
            else
            {
                g.Pos = new Vec2(g.Pos.X + dx / d * step, g.Pos.Z + dz / d * step);
                g.Heading = new Vec2(dx / d, dz / d);
                g.Moving = true;
            }
        }

        private void Say(TruckGuest g, string text) { g.Bubble = text; g.BubbleTimer = 2.4; }

        private Vec2 Edge(bool left) { return new Vec2(left ? -TruckLayout.EdgeX : TruckLayout.EdgeX, Rng.Range(TruckLayout.EdgeZMin, TruckLayout.EdgeZMax)); }

        private void Leave(TruckGuest g)
        {
            g.State = TruckGuestState.Leave;
            g.Target = Edge(g.Pos.X < 0);
            g.Moving = true;
        }

        private void Drop(TruckGuest g, string bubble)
        {
            Line.Remove(g);
            Reflow();
            Say(g, bubble);
            Leave(g);
        }

        private void Reflow()
        {
            for (int i = 0; i < Line.Count; i++)
            {
                TruckGuest q = Line[i];
                if (q == _ordering) continue;
                q.Target = TruckLayout.LineSpot(i);
                q.Moving = true;
            }
        }

        private bool IsLiked(string id) { return Event.IsLiked(id, HeatWave); }

        private double PriceRatio(string id) { return PriceOf(id) / (Pricing.Fair(id) * Event.PriceUpTo); }

        private double PriceFactor(string id)
        {
            double f = Math.Pow(Math.Max(0.01, PriceRatio(id)), -Balance.Truck.PriceFactorExponent);
            return Math.Max(Balance.Truck.PriceFactorMin, Math.Min(Balance.Truck.PriceFactorMax, f));
        }

        private List<string> InStock(bool drinks)
        {
            List<string> l = new List<string>();
            for (int i = 0; i < MenuList.Count; i++)
                if (TruckState.IsDrinkItem(MenuList[i]) == drinks && Left(MenuList[i]) > 0) l.Add(MenuList[i]);
            return l;
        }

        /// <summary>Pick one of these, liked items twice as likely. Null for an empty list (no dice then).</summary>
        private string Pick(List<string> ids)
        {
            if (ids.Count == 0) return null;
            double total = 0;
            for (int i = 0; i < ids.Count; i++) total += IsLiked(ids[i]) ? Balance.Truck.LikedWeight : 1.0;
            double r = Rng.NextDouble() * total;
            for (int i = 0; i < ids.Count; i++)
            {
                r -= IsLiked(ids[i]) ? Balance.Truck.LikedWeight : 1.0;
                if (r < 0) return ids[i];
            }
            return ids[ids.Count - 1];
        }

        private void Arrive()
        {
            bool left = Rng.Chance(0.5);
            TruckGuest g = new TruckGuest { Id = _nextId++, Pos = Edge(left), State = TruckGuestState.Arrive, Moving = true };
            g.Speed = Rng.Range(Balance.Guests.WalkSpeedMin, Balance.Guests.WalkSpeedMax);
            g.Look = Rng.NextDouble();
            g.Patience = Rng.Range(Balance.Guests.PatienceMin, Balance.Guests.PatienceMax) * Event.Patience;
            g.Heading = new Vec2(left ? 1 : -1, 0);
            GuestList.Add(g);

            // step 4.4: the first arrival an hour after opening is the festival critic
            if (CriticToday && !_criticCame && Minute >= OpenMinute + Balance.StreetCritic.FestivalAfterMinutes)
            {
                _criticCame = true;
                g.IsCritic = true;
                g.Patience *= Balance.Critic.PatienceMultiplier;
            }
            // step 4.4: some go to Tina instead (dice only while she is here)
            if (TinaHere && !g.IsCritic && Rng.Chance(TinaStealChance))
            {
                LostToTina++;
                g.ToTina = true;
                g.State = TruckGuestState.Leave;
                g.Target = TruckLayout.TinaSpot;
                Say(g, "Taco Tina's!");
                return;
            }

            if (Line.Count >= Balance.Truck.LineMax) { LineTooLong++; if (g.IsCritic) CriticMissed("gave up on the long line"); Say(g, "Line too long"); WalkPast(g, left); return; }

            string food = Pick(InStock(false));
            if (food != null)
            {
                if (!g.IsCritic && !Rng.Chance(Math.Min(Balance.Truck.BuyMax, Balance.Truck.BuyBase * PriceFactor(food)))) { WalkPast(g, left); return; }
                g.Food = food;
                string drink = Pick(InStock(true));
                if (drink != null && Rng.Chance(Balance.Truck.DrinkAddOnChance * PriceFactor(drink) * (IsLiked(drink) ? Balance.Truck.DrinkLikedBoost : 1.0))) g.Drink = drink;
            }
            else
            {
                string drink = Pick(InStock(true));
                if (drink == null || (!g.IsCritic && !Rng.Chance(Balance.Truck.DrinkOnlyChance))) { SoldOut++; if (g.IsCritic) CriticMissed("found the truck sold out"); Say(g, "Sold out"); WalkPast(g, left); return; }
                g.Drink = drink;
            }
            Line.Add(g);
            g.Target = TruckLayout.LineSpot(Line.Count - 1);
        }

        private void WalkPast(TruckGuest g, bool fromLeft)
        {
            g.State = TruckGuestState.Leave;
            g.Target = Edge(!fromLeft);
        }

        private void Serve(double dt)
        {
            if (_ordering == null)
            {
                if (Line.Count == 0) return;
                TruckGuest head = Line[0];
                if (head.Moving && head.State == TruckGuestState.Arrive) return;   // still walking up
                StartOrder(head);
                return;
            }
            _ordering.Timer -= dt;
            if (_ordering.Timer > 0) return;
            HandOff(_ordering);
        }

        private void StartOrder(TruckGuest g)
        {
            // somebody bought the last one while this guest walked up: the next best thing
            if (g.Food != null && Left(g.Food) <= 0)
            {
                g.Food = Pick(InStock(false));
                g.SecondChoice = true;
            }
            if (g.Drink != null && Left(g.Drink) <= 0) g.Drink = Pick(InStock(true));
            if (g.Food == null && g.Drink == null) { SoldOut++; if (g.IsCritic) CriticMissed("found the truck sold out"); Drop(g, "Sold out"); return; }

            double secs = CrewList.Count >= Balance.Truck.CrewMax ? Balance.Truck.OrderSecondsThree : Balance.Truck.OrderSecondsTwo;
            if (IsNew) secs *= Balance.Truck.NewOrderFactor;
            double lead = 1.0 - Balance.Truck.LeadServiceStep * (Lead.Service - Balance.Truck.LeadServiceMiddle);
            secs *= Math.Max(Balance.Truck.LeadFactorMin, Math.Min(Balance.Truck.LeadFactorMax, lead));
            if (g.Food != null && g.Drink != null) secs += Balance.Truck.ExtraItemSeconds;

            _ordering = g;
            g.State = TruckGuestState.Order;
            g.Timer = secs;
            g.Target = TruckLayout.OrderSpot;
            g.Moving = true;
            g.Bubble = g.Food != null && g.Drink != null ? Catalog.Item(g.Food).Name + " + " + Catalog.Item(g.Drink).Name : Catalog.Item(g.Food ?? g.Drink).Name;
            g.BubbleTimer = secs;
        }

        private void HandOff(TruckGuest g)
        {
            _ordering = null;
            Line.Remove(g);
            Reflow();

            double quality = 0, ratio = 0, extra = 0;
            int items = 0;
            bool liked = false;
            string[] order = { g.Food, g.Drink };
            for (int i = 0; i < order.Length; i++)
            {
                string id = order[i];
                if (id == null) continue;
                double cost;
                double q = Stock.TakeOne(id, out cost);
                FoodCost += cost;
                if (id == Catalog.HerbFries)
                {
                    double friesCost;
                    q = Math.Min(Balance.Suppliers.QualityCap, Stock.TakeOne(Catalog.Fries, out friesCost) + Balance.Seasons.HerbQualityBonus);
                    FoodCost += friesCost;
                }
                Sales += PriceOf(id);
                quality += q;
                ratio += PriceRatio(id);
                items++;
                if (IsLiked(id)) liked = true;
            }
            quality /= items;
            ratio /= items;
            if (liked) extra += Balance.Truck.LikedRatingBonus;
            if (Event.GoodFood) extra += Balance.Truck.GoodFoodPerStar * (quality - Balance.Truck.GoodFoodBaseline);
            Served++;
            int stars = Rating.Stars(Rating.Raw(g.Waited, quality, ratio, Lead, g.SecondChoice, false, Rng, extra, Balance.Rating.PriceHighRatio, Mood));
            Ratings.Add(stars);
            if (g.IsCritic) CriticStars = stars;

            double a = Rng.Range(0.12, 0.88) * Math.PI;
            double r = Rng.Range(TruckLayout.RingMin, TruckLayout.RingMax);
            g.State = TruckGuestState.Eat;
            g.Target = new Vec2(TruckLayout.Hatch.X + Math.Cos(a) * r, TruckLayout.Hatch.Z + Math.Sin(a) * r);
            g.Moving = true;
            g.Timer = Rng.Range(Balance.Truck.EatMin, Balance.Truck.EatMax);
        }
    }
}
