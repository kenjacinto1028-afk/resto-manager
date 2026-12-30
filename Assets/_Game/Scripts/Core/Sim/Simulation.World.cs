using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// Steps 9.2 to 9.4 (spec docs/specs/9.2-9.5-cities.md): opening cities, travelling between them, the city's own weather and festival,
    /// its goals, and the one rule each city has. A game that never opens a city gets a neutral answer from everything in this file.
    /// Numbers: <see cref="Balance.World"/>.
    /// </summary>
    public sealed partial class Simulation
    {
        private string _rawEvent;   // tomorrow's event as it was rolled, before the city changed it (only between midnight and the morning)
        private readonly Weather _rawWeather = new Weather();
        private string _cityDone = "";   // the city whose goals were finished tonight

        // ---------- what the screens ask ----------

        /// <summary>"home" or the city you are in.</summary>
        public string CityHere { get { return World.CityOf(City.Here); } }
        public bool InCity(string city) { return CityHere == city; }
        public bool CityOpen(string city) { return State.CityOpen(city); }
        public CityProgress CityProgress(string city) { return State.World.Of(city); }
        public int CityTickets { get { return State.World.Tickets; } }

        public int CitiesOpen { get { int n = 0; for (int i = 0; i < World.Cities.Length; i++) if (CityOpen(World.Cities[i].Id)) n++; return n; } }

        /// <summary>The restaurants you have in this city ("home" too), in the order their leases were signed.</summary>
        public List<string> PlacesIn(string city)
        {
            List<string> l = SitePlaces();
            l.RemoveAll(p => World.CityOf(p) != city);
            return l;
        }

        /// <summary>What opening the next city costs.</summary>
        public double CityPrice { get { return Balance.World.Prices[Math.Min(State.World.Open.Count, Balance.World.Prices.Length - 1)]; } }

        /// <summary>What the cities you have open cost you together (sandbox's "All cities open" cost nothing). For Chapter 8's money goal.</summary>
        public double PaidForCities
        {
            get
            {
                double sum = 0;
                for (int i = 0; i < State.World.Open.Count; i++) sum += Balance.World.Prices[Math.Min(i, Balance.World.Prices.Length - 1)];
                return sum;
            }
        }

        /// <summary>Why this city cannot be opened now (null = it can).</summary>
        public string OpenCityReason(string id)
        {
            CityDef c = World.City(id);
            if (c == null) return "Unknown city.";
            if (Phase == DayPhase.GameOver) return "The game is over.";
            if (CityOpen(id)) return c.Name + " is open already.";
            if (State.UnlockChapters < Balance.World.UnlockChapters) return "Finish Chapter " + Balance.World.UnlockChapters + " first.";
            if (State.World.Open.Count == 0 && id != World.PortSol) return "Port Sol comes first.";
            if (State.World.Open.Count > 0 && State.World.Tickets < 1) return "You need a city ticket: finish the goals of a city, or sign a franchise.";
            if (CashNotCountingLoans < CityPrice - 1e-9) return "You need " + Dollars(CityPrice) + " not counting loans.";
            return null;
        }

        /// <summary>Open a city: its streets can be rented, its supplier delivers and its dishes are yours. The money is property, not the day's cost.</summary>
        public bool OpenCity(string id)
        {
            if (OpenCityReason(id) != null) return false;
            CityDef c = World.City(id);
            HashSet<string> before = SellableSet();
            double price = CityPrice;
            State.Wallet.Spend(price);
            State.Ledger.Property += price;
            if (State.World.Open.Count > 0) State.World.Tickets--;
            State.World.Open.Add(id);
            FitNewItems(before);
            Events.RaiseNotice(c.Name + " is open. Rent a restaurant there on the world map. Its supplier delivers from tonight.");
            return true;
        }

        private string ClosedCityReason(PlaceDef p)
        {
            if (p.City == Balance.World.Home) return null;
            if (!CityOpen(p.City)) return "Open " + World.Name(p.City) + " on the world map first.";
            return City.HasLease ? null : "Rent a restaurant at home first.";
        }

        // ---------- travelling ----------

        /// <summary>What it costs to go to this street yourself with these people: nothing inside a city.</summary>
        public double TripCost(string place, IList<string> coming = null)
        {
            if (!City.HasLease || World.CityOf(place) == CityHere) return 0.0;
            int n = 0;
            for (int i = 0; coming != null && i < coming.Count; i++)
            {
                Employee e = State.Staff.Find(coming[i]);
                if (e != null && !e.IsTemp && !GoesWithYou(e)) n++;
            }
            return Balance.World.YourTrip + n * Balance.World.StaffTrip;
        }

        /// <summary>What it costs to send this person to a street, and whether that takes days.</summary>
        public double StaffTripCost(Employee e, string place) { return World.CityOf(IsHere(place) ? City.Rented : place) == World.CityOf(e.SiteId.Length > 0 ? e.SiteId : City.Rented) ? 0.0 : Balance.World.StaffTrip; }

        private string TripReason(double cost) { return cost > 0 && !State.Wallet.CanAfford(cost) ? "You need " + Dollars(cost) + " for the trip." : null; }

        private void PayTrip(double cost)
        {
            if (cost <= 0) return;
            Spend(cost);
            State.Sites.TripPaid += cost;
        }

        private void RefundTrips()
        {
            if (State.Sites.TripPaid <= 0) return;
            State.Wallet.Add(State.Sites.TripPaid);
            State.Ledger.Other -= State.Sites.TripPaid;
            State.Sites.TripPaid = 0;
        }

        /// <summary>The truck cannot leave home with you: its crew stays with the restaurant there.</summary>
        private void LeaveTruckBehind(string to)
        {
            if (World.CityOf(to) == Balance.World.Home || CityHere != Balance.World.Home || !Truck.Owned || Truck.Crew.Count == 0) return;
            Truck.Crew.Clear();
            Events.RaiseNotice("The truck stays at home while you are in " + World.Name(World.CityOf(to)) + ". Its crew works at your restaurant there.");
        }

        /// <summary>"On the way to Port Sol, 2 days left", or "".</summary>
        public string TravelText(Employee e)
        {
            if (!e.Travelling) return "";
            int d = Math.Max(1, e.TravelUntil - State.Day - (Phase == DayPhase.Midnight ? 1 : 0));
            return "On the way to " + World.Name(World.CityOf(e.SiteId.Length > 0 ? e.SiteId : City.Rented)) + ", " + d + (d == 1 ? " day left" : " days left");
        }

        /// <summary>Half pay for everybody on the road.</summary>
        private void TravelMidnight()
        {
            for (int i = 0; i < State.Staff.People.Count; i++)
            {
                Employee e = State.Staff.People[i];
                if (!e.Travelling || State.Day >= e.TravelUntil) continue;
                double pay = Math.Round(PayNow(e.Wage * Math.Min(Balance.Sites.Hours, Contracts.MaxHours(e))) * Balance.World.TravelPay, 2);
                Spend(pay);
                Stats.StaffLines.Add(e.Name + ": on the way, " + Wallet.Money(pay) + " half pay.");
            }
        }

        private void TravelMorning()
        {
            for (int i = 0; i < State.Staff.People.Count; i++)
            {
                Employee e = State.Staff.People[i];
                if (!e.Travelling || State.Day < e.TravelUntil) continue;
                e.TravelUntil = 0;
                Events.RaiseNotice(e.Name + " arrived in " + World.Name(World.CityOf(e.SiteId.Length > 0 ? e.SiteId : City.Rented)) + "." + (e.SiteId.Length == 0 ? " Give them hours in Team, Hours." : ""));
                State.Staff.MarkTodayDirty();
            }
        }

        // ---------- the city's days ----------

        /// <summary>Midnight: tomorrow's event becomes what it is in the city you will be in. Called again when you move tonight.</summary>
        private void CityWeather(bool rolled)
        {
            if (rolled) { _rawEvent = State.NextEventId; _rawWeather.CopyPlan(State.NextWeather); }
            else if (_rawEvent == null) return;   // a loaded or made-up midnight: nothing was rolled
            int day = State.Day + 1;
            string city = CityHere;
            if (city == Balance.World.Home && State.NextEventId == _rawEvent) return;
            State.NextEventId = _rawEvent;
            State.NextWeather.CopyPlan(_rawWeather);
            if (city == Balance.World.Home) return;
            Rng own;
            unchecked { own = new Rng(_tasteSeed ^ ((uint)day * 0x9E3779B1u) ^ (0x43495459u + (uint)Array.IndexOf(World.Cities, World.City(city)))); }
            string id = World.Swap(city, day, _rawEvent, own.NextDouble());
            if (id == _rawEvent) return;
            State.NextEventId = id;
            if (Catalog.Event(id).Rain) State.NextWeather.Plan(Catalog.Event(id), own, 0.0);
            else State.NextWeather.Clear();
        }

        /// <summary>How a street's day compares with a normal weekday there, for a place without you. Another city than yours has a sky of its own.</summary>
        private double SiteDayFactor(string place)
        {
            string city = World.CityOf(place);
            double f = StreetDayFactor(place, true);
            if (city == CityHere || State.TodayEvent.IsHoliday) return f * DayFactor(State.TodayEventId == Catalog.EventRoadWorks ? 1.0 : State.TodayEvent.GuestMultiplier);
            if (Demand.IsWeekend(State.Day)) f *= Balance.Sites.WeekendFactor;
            if (city == World.Kirabashi && World.TyphoonOn(State.Day)) return f * Balance.World.TyphoonWalkers;
            CityDef c = World.City(city);
            return c != null && c.FestivalOn(State.Day) ? f * c.FestivalFactor : f;
        }

        /// <summary>What is going on in a city now or soon ("Typhoon in 2 days", "Boardwalk week, 3 days left"), or "".</summary>
        public string CityDayText(string city)
        {
            CityDef c = World.City(city);
            if (c == null) return "";
            int day = State.Day;
            if (city == World.Kirabashi)
                for (int i = 0; i <= Balance.World.TyphoonAhead; i++) if (World.TyphoonOn(day + i)) return i == 0 ? "Typhoon today" : i == 1 ? "Typhoon tomorrow" : "Typhoon in " + i + " days";
            if (city == World.Alpenhof)
            {
                if (World.PassClosed(day)) return "The pass is closed today";
                if (World.PassClosed(day + 1)) return "The pass closes tomorrow";
            }
            if (c.FestivalOn(day)) return c.Festival + " today";
            for (int i = 1; i <= Balance.World.FestivalAhead; i++) if (c.FestivalOn(day + i)) return c.Festival + (i == 1 ? " tomorrow" : " in " + i + " days");
            return "";
        }

        /// <summary>The rule of the city you are in, on the days it matters: the chip in the top bar ("" = nothing special).</summary>
        public string CityChip
        {
            get
            {
                string text = CityDayText(CityHere);
                if (text.Length > 0) return text;
                switch (State.TodayEventId)
                {
                    case World.PortHeat: return "Hot: cold drinks and ices sell twice as well";
                    case World.AlpSnow: return "Fresh snow: hot drinks sell well";
                    case World.RiverRain: return "Rain: guests stay longer";
                }
                return InCity(World.Bellacosta) && PauseNow ? "The long pause, until 17:30" : "";
            }
        }

        // ---------- the pass (Alpenhof) ----------

        /// <summary>Tonight's order would have to cross a closed pass.</summary>
        public bool PassClosedTonight { get { return InCity(World.Alpenhof) && World.PassClosed(State.Day + (Phase == DayPhase.Midnight ? 1 : 0)); } }

        private string PassReason(string supplierId) { return PassClosedTonight && supplierId != World.City(World.Alpenhof).Supplier ? "The pass is closed: only the Alpine dairy delivers." : null; }

        // ---------- service ----------

        private static readonly string[] LocalHotDrinks = { CityGoods.FlatWhite, CityGoods.AlpineChocolate };

        /// <summary>The city's own hot drink you can pour now, the one that belongs here first, or null.</summary>
        internal string CityDrink()
        {
            string any = null;
            for (int i = 0; i < LocalHotDrinks.Length; i++)
            {
                string id = LocalHotDrinks[i];
                if (!Sellable(id) || State.Stock.Qty(id) <= 0) continue;
                if (InCity(Catalog.Item(id).City)) return id;
                any = any ?? id;
            }
            return any;
        }

        internal double CityDrinkFactor(string id)
        {
            if (State.TodayEventId == World.PortHeat && (id == Catalog.Lemonade || id == Catalog.IcedCoffee)) return Balance.World.HeatCold;
            if (State.TodayEventId == World.AlpSnow && (id == Catalog.Coffee || id == CityGoods.AlpineChocolate || id == CityGoods.FlatWhite)) return Balance.World.HotDrinks;
            if (InCity(World.Rivermouth) && (id == Catalog.Coffee || id == Catalog.IcedCoffee || id == CityGoods.FlatWhite)) return Balance.World.Coffee;
            return 1.0;
        }

        internal double CityDessertChance(double chance) { return InCity(World.Bellacosta) ? Math.Min(1.0, chance * Balance.World.Dessert) : chance; }

        /// <summary>Frozen desserts on a hot day in Port Sol. A heavier dessert also makes dessert more likely.</summary>
        internal double CityFrozenWeight(string id) { return State.TodayEventId == World.PortHeat && IsFrozen(Catalog.Item(id)) ? Balance.World.HeatFrozen : 1.0; }

        private static bool IsFrozen(MenuItemDef d)
        {
            if (d.Kind != "dessert" || d.Uses == null) return false;
            if (d.Id == CityGoods.ShavedIce) return true;
            for (int i = 0; i < d.Uses.Length; i++) if (Catalog.GroupOf(d.Uses[i]).Id == "G") return true;
            return false;
        }

        /// <summary>The sides and desserts of the city you are in that belong to no cuisine: anybody there may add one.</summary>
        internal List<MenuItemDef> CityExtras(string kind, string need)
        {
            List<MenuItemDef> l = new List<MenuItemDef>();
            if (InCity(Balance.World.Home)) return l;
            foreach (MenuItemDef d in AvailableDishes(Catalog.Local, kind)) if (InCity(d.City) && (!Needs.IsFood(need) || Fits(d.Id, need))) l.Add(d);
            return l;
        }

        /// <summary>Local specialities are wanted where they come from, and are a curiosity elsewhere.</summary>
        private double AppealHere(string cuisine, List<MenuItemDef> mains)
        {
            if (cuisine != Catalog.Local) return Appeal(cuisine);
            double sum = 0;
            for (int i = 0; i < mains.Count; i++) sum += InCity(mains[i].City ?? mains[i].FoundIn) ? Balance.World.LocalHere : Balance.World.LocalAway;
            return mains.Count == 0 ? Balance.World.LocalAway : sum / mains.Count;
        }

        private static readonly double[] LocalCrave = { Balance.World.LocalCrave, Balance.World.LocalCrave, Balance.World.LocalCrave, Balance.World.LocalCrave, Balance.World.LocalCrave };

        /// <summary>Raw fish needs somebody who knows how: a cook with Cook 3 or more on duty.</summary>
        public string SushiReason(string itemId)
        {
            MenuItemDef d = Catalog.Item(itemId);
            if (d == null || d.City != World.Kirabashi || d.Uses == null || Array.IndexOf(d.Uses, CityGoods.SushiRice) < 0 || Phase != DayPhase.Open || State.Clock.Hour >= 24) return null;
            foreach (Employee e in State.Staff.OnDuty((int)Math.Floor(State.Clock.Hour), HasFryer)) if (e.Cook >= Balance.World.SushiCook) return null;
            return "No sushi cook today";
        }

        /// <summary>Guests in Kirabashi wait less.</summary>
        internal double CityPatience { get { return InCity(World.Kirabashi) ? Balance.World.Patience : 1.0; } }

        internal double CityFastRating(Guest g) { return InCity(World.Kirabashi) && g.Waited * Balance.Time.GameMinutesPerSimSecond < Balance.World.FastMinutes ? Balance.World.FastRating : 0.0; }

        private double CityStay { get { return InCity(World.Bellacosta) ? Balance.World.Stay : State.TodayEventId == World.RiverRain ? Balance.World.RainStay : 1.0; } }

        private bool PauseNow { get { return State.Clock.Hour >= Balance.World.PauseFrom && State.Clock.Hour < Balance.World.PauseUntil; } }

        private double CityWalkers { get { return InCity(World.Bellacosta) && PauseNow ? Balance.World.PauseWalkers : 1.0; } }

        /// <summary>Closed in the pause or in a typhoon: nobody forgets you for that.</summary>
        private bool CityForgives(BandDef b)
        {
            return State.TodayEventId == World.Typhoon || (InCity(World.Bellacosta) && b.FromHour < Balance.World.PauseUntil && b.ToHour > Balance.World.PauseFrom && b.ToHour - b.FromHour < 12);
        }

        /// <summary>The health grade's effect on the street: strict in Bellacosta.</summary>
        private double GradeFactor(string grade)
        {
            if (!InCity(World.Bellacosta)) return InspectionResult.StopMultiplier(grade);
            return InspectionResult.StopMultiplier(grade == "B" ? "C" : grade) * (grade == "A" ? Balance.World.GradeA : 1.0);
        }

        // ---------- places without you ----------

        /// <summary>A closed place in Port Sol pays half in the second half of winter.</summary>
        private double CityRentFactor(Site s)
        {
            int d = Calendar.DayOfYear(State.Day);
            return s.Closed && World.CityOf(s.Place) == World.PortSol && d >= Balance.World.QuietFrom && d <= Balance.World.QuietUntil ? Balance.World.QuietRent : 1.0;
        }

        private static double AwayShareOf(string place) { return World.CityOf(place) == Balance.World.Home ? Balance.Sites.AwayShare : Balance.World.AwayShare; }

        /// <summary>The rating a new place in a city starts with: your name got there before you.</summary>
        public double CityStartRating
        {
            get { return Math.Min(Balance.World.StartMax, Balance.World.StartRating + (State.Franchise.List.Count > 0 ? Balance.World.StartFranchise : 0.0) + Balance.World.StartPerCity * State.World.Finished); }
        }

        // ---------- groceries ----------

        /// <summary>10% more outside home, and for a city's supplier outside its own city.</summary>
        private double DeliveryFactor(string supplierId)
        {
            SupplierDef d = Catalog.Supplier(supplierId);
            string from = d == null || d.City == null ? Balance.World.Home : d.City, here = CityHere;
            return from == here ? 1.0 : Balance.World.AwayDelivery;
        }

        /// <summary>A dish of a city waits off the menu until its own groceries have been on the shelf here once.</summary>
        private bool WaitsForCityGoods(MenuItemDef d)
        {
            if (d == null || d.City == null) return false;
            if (d.Uses == null) return NeverHad(d.Id);
            for (int i = 0; i < d.Uses.Length; i++) if (CityGoods.IsCityGood(d.Uses[i]) && NeverHad(d.Uses[i])) return true;
            return false;
        }

        private bool NeverHad(string id) { StockEntry e = State.Stock.Get(id); return e.Qty == 0 && e.AvgCost <= 0 && !e.Had; }

        // ---------- goals ----------

        /// <summary>Midnight: today counts for the goals of the city you were in.</summary>
        private void WorldMidnight()
        {
            _cityDone = "";
            TravelMidnight();
            CityDef c = World.City(CityHere);
            if (c == null) return;
            CityProgress p = State.World.Of(c.Id);
            p.Served += Stats.Served;
            foreach (KeyValuePair<string, int> kv in Stats.SoldByItem) { MenuItemDef d = Catalog.Item(kv.Key); if (d != null && d.City == c.Id) p.Local += kv.Value; }
            if (Stats.Ratings.Count > 0) p.Ratings.Add(Stats.AverageRating);
            while (p.Ratings.Count > Balance.World.GoalDays) p.Ratings.RemoveAt(0);
            if (p.Done || !p.ServedDone || !p.RatingDone || !p.LocalDone) return;
            p.Done = true;
            _cityDone = c.Id;
            State.World.Tickets++;
            State.Wallet.Add(Balance.World.GoalCash);
            State.Ledger.Rewards += Balance.World.GoalCash;
            State.Scrapbook.Clips.Add(new Clipping { Day = State.Day, Section = "City stamp", Headline = c.Name + " loves you", Text = c.Feel + ". You served " + p.Served + " guests here and " + p.Local + " local dishes." });
            Events.RaiseNotice(c.Name + " is done: " + Dollars(Balance.World.GoalCash) + ", a city ticket and a stamp in your scrapbook.");
        }

        /// <summary>What the paper has to say about the cities.</summary>
        internal void CityNews(List<NewsStory> paper)
        {
            int day = State.Day;
            CityDef done = World.City(_cityDone);
            if (done != null) paper.Add(new NewsStory { Section = "World", Headline = done.Name + " takes you in", Text = "All three goals there are done: " + Dollars(Balance.World.GoalCash) + " and a ticket for another city." });
            if (PlacesIn(World.Kirabashi).Count > 0)
                for (int i = 1; i <= Balance.World.TyphoonAhead; i++)
                    if (World.TyphoonOn(day + i)) paper.Add(new NewsStory { Section = "World", Headline = "Typhoon heading for Kirabashi", Text = (i == 1 ? "It lands tomorrow" : "It lands in " + i + " days, on day " + (day + i)) + ". Almost nobody will be out. Closing that day costs you nothing but the rent." });
            if (InCity(World.Alpenhof) && World.PassClosed(day + 1)) paper.Add(new NewsStory { Section = "World", Headline = "The pass is closed", Text = "No deliveries tomorrow morning, except from the Alpine dairy." });
            else if (InCity(World.Alpenhof) && World.PassClosed(day + 2)) paper.Add(new NewsStory { Section = "World", Headline = "Snow on the pass", Text = "The day after tomorrow only the Alpine dairy gets through. Order for two days." });
            for (int i = 0; i < World.Cities.Length; i++)
            {
                CityDef c = World.Cities[i];
                if (PlacesIn(c.Id).Count > 0 && c.FestivalOn(day + 1) && !c.FestivalOn(day)) paper.Add(new NewsStory { Section = "World", Headline = c.Festival + " starts tomorrow in " + c.Name, Text = c.FestivalText });
            }
        }
    }

    public sealed partial class GameState
    {
        /// <summary>Step 9.2: the cities.</summary>
        public readonly WorldState World = new WorldState();

        /// <summary>Home is always open; a city once you paid for it (or by the sandbox switch).</summary>
        public bool CityOpen(string city) { return city == null || city == Balance.World.Home || World.Open.Contains(city) || (Mode.Rules.AllCities && Cafe.Core.World.City(city) != null); }

        /// <summary>The chapters are done and, for a city's own supplier, the city is open.</summary>
        internal bool SupplierOpen(string supplierId)
        {
            SupplierDef d = Catalog.Supplier(supplierId);
            return Catalog.SupplierUnlocked(supplierId, UnlockChapters) && (d == null || CityOpen(d.City));
        }
    }
}
