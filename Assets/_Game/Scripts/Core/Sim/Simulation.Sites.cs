using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>Step 5.1: what a place should earn on a normal weekday without you (no dice).</summary>
    public sealed class SiteEstimate
    {
        public string Place = "";
        /// <summary>You ran it for enough days; false = it stays closed without you.</summary>
        public bool Known;
        public int DaysKnown;
        public double Sales, Food, Wages, Rent, Net;
        /// <summary>People without the manager (part-timers count half) and how many it needs.</summary>
        public double Crew;
        public int CrewNeed;
        public bool HasManager;
        /// <summary>Step 5.4: the building is yours, so <see cref="Rent"/> is the upkeep.</summary>
        public bool Owned;
        public string ManagerName = "";
        public double Rating;
    }

    /// <summary>
    /// Step 5.1 second location (spec docs/specs/5.1-second-location.md): you are always in exactly one place; the other restaurants are
    /// parked (<see cref="SiteBook"/>) and earn by an estimate at midnight. This file holds the moving, the staff moves, ending leases, the
    /// midnight estimate and what the screens ask. Every action has a reason text (null = allowed). Numbers: <see cref="Balance.Sites"/>.
    /// A game with one restaurant or none never gets here except to write down its days from Chapter 5 done.
    /// </summary>
    public sealed partial class Simulation
    {
        public const string MovedTonightText = "You already moved tonight.";
        public const string MovingTomorrowText = "You are already moving tomorrow.";
        public const string MovingTonightText = "You are already moving tonight.";
        private const string NoSiteText = "You do not rent a restaurant there.";

        // ---------- what the screens ask ----------

        /// <summary>How many restaurants you may rent at once.</summary>
        public int MaxSites
        {
            get { return (State.UnlockChapters >= Balance.Sites.ThirdChapters ? Balance.Sites.MaxThird : State.UnlockChapters >= Balance.Sites.UnlockChapters ? Balance.Sites.MaxSecond : 1) + CitiesOpen; }
        }

        /// <summary>The restaurants you rent but are not in, in the order their leases were signed.</summary>
        public IReadOnlyList<Site> ParkedSites { get { return State.Sites.Parked; } }
        public Site ParkedSite(string place) { return State.Sites.Find(place); }
        /// <summary>How many restaurants you rent now.</summary>
        public int SiteCount { get { return (City.HasLease ? 1 : 0) + State.Sites.Parked.Count; } }

        /// <summary>The places you rent, in the order the leases were signed (the one you are in among them).</summary>
        public List<string> SitePlaces()
        {
            List<string> l = new List<string>();
            bool mine = !City.HasLease;
            for (int i = 0; i < State.Sites.Parked.Count; i++)
            {
                Site s = State.Sites.Parked[i];
                if (!mine && State.Sites.ActiveSigned < s.Signed) { l.Add(City.Rented); mine = true; }
                l.Add(s.Place);
            }
            if (!mine) l.Add(City.Rented);
            return l;
        }

        /// <summary>"" or the current restaurant's id mean "where you are".</summary>
        private bool IsHere(string place) { return string.IsNullOrEmpty(place) || place == City.Rented; }
        private string SiteIdOf(string place) { return IsHere(place) ? "" : place; }

        /// <summary>The people working at a place.</summary>
        public List<Employee> PeopleAt(string place)
        {
            string id = SiteIdOf(place);
            List<Employee> l = new List<Employee>();
            for (int i = 0; i < State.Staff.People.Count; i++)
            {
                Employee e = State.Staff.People[i];
                if (e.SiteId == id && !e.Travelling && (id.Length > 0 || !(e.AtStand || e.OnTruck))) l.Add(e);
            }
            return l;
        }

        /// <summary>The manager there (the first with the title), or null.</summary>
        public Employee ManagerOf(string place)
        {
            string id = SiteIdOf(place);
            for (int i = 0; i < State.Staff.People.Count; i++)
                if (State.Staff.People[i].SiteId == id && !State.Staff.People[i].Travelling && State.Staff.People[i].Title == Balance.Growth.TitleManager) return State.Staff.People[i];
            return null;
        }

        private List<SiteDay> HistoryOf(string place)
        {
            if (IsHere(place)) return State.Sites.Active;
            Site s = State.Sites.Find(place);
            return s == null ? new List<SiteDay>() : s.History;
        }

        /// <summary>How many days you have run a place yourself (at most 7 are kept).</summary>
        public int SiteDaysKnown(string place) { return HistoryOf(place).Count; }

        /// <summary>People a place needs besides the manager, from the hours worked there.</summary>
        public int CrewNeed(string place)
        {
            List<SiteDay> h = HistoryOf(place);
            double sum = 0;
            for (int i = 0; i < h.Count; i++) sum += h[i].Hours;
            int need = h.Count == 0 ? 0 : (int)Math.Round(sum / h.Count / Balance.Sites.Hours, MidpointRounding.AwayFromZero);
            return Math.Max(Balance.Sites.MinCrew, need);
        }

        private static double ShareOfADay(Employee e) { return Math.Min(Balance.Sites.Hours, Contracts.MaxHours(e)) / Balance.Sites.Hours; }

        /// <summary>The team there without the manager, resting or not (part-timers count half).</summary>
        public double CrewCount(string place)
        {
            List<Employee> l = PeopleAt(place);
            Employee m = ManagerOf(place);
            double n = 0;
            for (int i = 0; i < l.Count; i++) if (l[i] != m && !l[i].IsTemp) n += ShareOfADay(l[i]);   // step 5.2
            return n;
        }

        /// <summary>The people on the road to it, counted like <see cref="CrewCount"/> (step 9.2: hired twice, they cost a wage for nothing).</summary>
        public double CrewOnTheWay(string place)
        {
            string id = SiteIdOf(place);
            double n = 0;
            foreach (Employee e in State.Staff.People) if (e.Travelling && e.SiteId == id && e.Title != Balance.Growth.TitleManager) n += ShareOfADay(e);
            return n;
        }

        private double AverageRatingOf(List<SiteDay> h)
        {
            double sum = 0;
            int n = 0;
            for (int i = 0; i < h.Count; i++) if (h[i].Rating > 0) { sum += h[i].Rating; n++; }
            return n == 0 ? Balance.Start.StartReputation : sum / n;
        }

        /// <summary>
        /// What a street with this many times the usual people sells: less than that many times more, because the kitchen is busy already
        /// (economy pass: straight times gave a place without you up to twice what it ever sold with you there).
        /// </summary>
        private static double CrowdSales(double factor) { return Math.Pow(factor, Balance.Sites.CrowdPower); }

        /// <summary>Sales and food of a day without you: the average day, times today's factor, the crew, the manager and the away share.</summary>
        private void EstimateDay(List<SiteDay> h, double factor, double crew, int need, bool manager, double swing, double share, out double sales, out double food)
        {
            double bases = 0, total = 0, cost = 0;
            for (int i = 0; i < h.Count; i++) { bases += h[i].Sales / CrowdSales(h[i].Factor); total += h[i].Sales; cost += h[i].Cost; }
            double b = h.Count == 0 ? 0 : bases / h.Count;
            double staffing = crew <= 0 ? 0.0 : Math.Min(1.0, crew / need);
            sales = Math.Round(b * CrowdSales(factor) * staffing * (manager ? 1.0 : Balance.Sites.NoManagerFactor) * share * swing, 2);
            food = total <= 0 ? 0.0 : Math.Round(sales * cost / total, 2);
        }

        /// <summary>
        /// What a place should earn on a normal weekday without you (no dice, nobody resting). <paramref name="staffIds"/> is who would work
        /// there; null = the people there now (where you are: everyone who would stay, so not your relative, the stand or the truck).
        /// </summary>
        public SiteEstimate SiteForecast(string place, IList<string> staffIds = null)
        {
            string id = IsHere(place) ? City.Rented : place;
            List<Employee> crew = new List<Employee>();
            if (staffIds != null)
            {
                for (int i = 0; i < staffIds.Count; i++)
                {
                    Employee e = State.Staff.Find(staffIds[i]);
                    if (e != null && !e.IsRelative && !e.IsTemp && !crew.Contains(e)) crew.Add(e);
                }
            }
            else
            {
                crew = PeopleAt(place);
                crew.RemoveAll(e => e.IsTemp);   // step 5.2
                if (IsHere(place)) crew.RemoveAll(GoesWithYou);
            }
            Employee m = null;
            for (int i = 0; i < crew.Count && m == null; i++) if (crew[i].Title == Balance.Growth.TitleManager) m = crew[i];
            List<SiteDay> h = HistoryOf(place);
            SiteEstimate r = new SiteEstimate { Place = id, DaysKnown = h.Count, Known = h.Count >= Balance.Sites.MinHistoryDays, CrewNeed = CrewNeed(place), HasManager = m != null, ManagerName = m != null ? m.Name : "" };
            for (int i = 0; i < crew.Count; i++)
            {
                if (crew[i] != m) r.Crew += ShareOfADay(crew[i]);
                r.Wages += crew[i].Wage * Math.Min(Balance.Sites.Hours, Contracts.MaxHours(crew[i]));
            }
            PlaceDef p = PlaceNow(id);
            r.Owned = OwnsPlace(id);   // step 5.4
            r.Rent = r.Owned ? Balance.Lot.Upkeep : p == null ? 0 : RentNow(p.RentPerNight);   // step 5B.1
            r.Wages = PayNow(r.Wages);   // step 5B.1
            if (!r.Known || crew.Count == 0) r.Wages = 0;
            else
            {
                EstimateDay(h, StreetDayFactor(id, false), r.Crew, r.CrewNeed, m != null, 1.0, AwayShareOf(id), out r.Sales, out r.Food);
                r.Rating = Math.Max(1.0, AverageRatingOf(h) - (m != null ? 0.0 : Balance.Sites.NoManagerStars));
            }
            r.Net = r.Sales - r.Food - r.Wages - r.Rent;
            return r;
        }

        /// <summary>Your relative, the people at the stand and the truck crew are always where you are.</summary>
        public bool GoesWithYou(Employee e)
        {
            return e.IsRelative || e.AtStand || e.OnTruck || e.Id == State.Trips.Who   // step 11.3: a traveller comes home to you
                || (City.StandMode == Balance.City.ModeStaff && City.StandStaff.Contains(e.Id)) || (Truck.Owned && Truck.Crew.Contains(e.Id));
        }

        /// <summary>What the leaving window warns about, for the place you are in, with these people coming along.</summary>
        public List<string> LeaveWarnings(IList<string> coming = null)
        {
            List<string> l = new List<string>();
            if (!City.HasLease) return l;
            string name = Catalog.PlaceName(City.Rented);
            List<string> staying = new List<string>();
            foreach (Employee e in PeopleAt(""))
                if (!e.IsTemp && !GoesWithYou(e) && (coming == null || !coming.Contains(e.Id))) staying.Add(e.Id);
            SiteEstimate est = SiteForecast("", staying);
            if (staying.Count == 0) l.Add("Nobody stays: " + name + " will be closed.");
            else
            {
                if (!est.HasManager) l.Add("Nobody will manage " + name + ": it sells less and loses a little reputation.");
                if (est.Crew < est.CrewNeed - 1e-9) l.Add(name + " will be short of " + People((int)Math.Ceiling(est.CrewNeed - est.Crew - 1e-9)) + ".");
            }
            if (!est.Known) l.Add("Run " + name + " for " + (Balance.Sites.MinHistoryDays - est.DaysKnown) + (Balance.Sites.MinHistoryDays - est.DaysKnown == 1 ? " more day" : " more days") + " first, or it stays closed without you.");
            if (State.Broth.Bowls > 0) l.Add("The broth pot will be poured away.");
            double fresh = FreshFoodValue();
            if (fresh > 0) l.Add("The fresh food (" + Wallet.Money(fresh) + ") stays with the team there.");
            return l;
        }

        private static string People(int n) { return n + (n == 1 ? " person" : " people"); }

        /// <summary>"Nobody manages Park side", "Park side is short of 1 person".</summary>
        public List<string> SiteToDoLines()
        {
            List<string> l = new List<string>();
            for (int i = 0; i < State.Sites.Parked.Count; i++)
            {
                Site s = State.Sites.Parked[i];
                if (s.Closed) continue;
                if (ManagerOf(s.Place) == null) l.Add("Nobody manages " + Catalog.PlaceName(s.Place));
                double shortBy = CrewNeed(s.Place) - CrewCount(s.Place) - CrewOnTheWay(s.Place);
                if (shortBy > 1e-9) l.Add(Catalog.PlaceName(s.Place) + " is short of " + People((int)Math.Ceiling(shortBy - 1e-9)));
            }
            AddFranchiseToDo(l);   // step 5.5
            return l;
        }

        /// <summary>What happens at the end of tonight ("Tonight you move to Park side.", "Tonight Mia moves to Park side."), empty when nothing is planned.</summary>
        public List<string> PlannedLines()
        {
            List<string> l = new List<string>();
            SiteBook b = State.Sites;
            for (int i = 0; i < State.Staff.People.Count; i++)
                if (State.Staff.People[i].MovesTo.Length > 0) l.Add("Tonight " + State.Staff.People[i].Name + " moves to " + Catalog.PlaceName(State.Staff.People[i].MovesTo) + ".");
            if (b.Moving)
            {
                List<string> names = new List<string>();
                for (int i = 0; i < b.Coming.Count; i++) { Employee e = State.Staff.Find(b.Coming[i]); if (e != null) names.Add(e.Name); }
                l.Add("Tonight you move to " + Catalog.PlaceName(b.SwitchTo.Length > 0 ? b.SwitchTo : b.NewLease) + (names.Count > 0 ? ", with " + string.Join(" and ", names.ToArray()) : "") + ".");
            }
            return l;
        }

        public string PlannedText { get { return string.Join(" ", PlannedLines().ToArray()); } }

        /// <summary>Why tonight's plan cannot be called off (null = it can). A signed lease is paid, so that move stays.</summary>
        public string CancelPlanReason()
        {
            if (Phase == DayPhase.GameOver) return "The game is over.";
            if (State.Sites.SwitchTo.Length > 0) return null;
            for (int i = 0; i < State.Staff.People.Count; i++) if (State.Staff.People[i].MovesTo.Length > 0) return null;
            return State.Sites.NewLease.Length > 0 ? "The lease is signed and paid: you move tonight." : "Nothing is planned for tonight.";
        }

        /// <summary>"Change my mind": call off a planned swap of places and planned staff moves (never a signed lease).</summary>
        public bool CancelPlan()
        {
            if (CancelPlanReason() != null) return false;
            for (int i = 0; i < State.Staff.People.Count; i++) State.Staff.People[i].MovesTo = "";
            RefundTrips();   // step 9.2
            SiteBook b = State.Sites;
            if (b.SwitchTo.Length > 0) { b.SwitchTo = ""; b.Coming.Clear(); }   // the people coming along belong to the swap
            Events.RaiseNotice("Plan called off.");
            return true;
        }

        // ---------- the second lease and swapping places ----------

        /// <summary>Why a restaurant cannot be rented while you have one (null = the usual money and chapter checks decide).</summary>
        private string SecondLeaseReason(PlaceDef p, IList<string> coming)
        {
            // below Chapter 4 done the game reads exactly as before
            if (State.UnlockChapters < Balance.Sites.UnlockChapters - 1) return "You already rent a restaurant.";
            if (State.UnlockChapters < Balance.Sites.UnlockChapters) return "Finish Chapter " + Balance.Sites.UnlockChapters + " to run a second restaurant.";
            if (p.Id == City.Rented || State.Sites.Find(p.Id) != null || p.Id == State.Sites.NewLease) return "You already have a restaurant on this street.";
            if (SiteCount >= MaxSites)
                return MaxSites < Balance.Sites.MaxThird ? "You can run " + MaxSites + " restaurants. Finish Chapter " + Balance.Sites.ThirdChapters + " for a third." : "You can run " + MaxSites + " restaurants.";
            string closed = ClosedCityReason(p);   // step 9.2
            if (closed != null) return closed;
            int more = Balance.Sites.MinHistoryDays - State.Sites.Active.Count;
            if (more > 0) return "Run your restaurant here for " + more + (more == 1 ? " more day" : " more days") + " first, so your team knows how.";
            if (State.Sites.Moving) return MovingTonightText;
            if (!City.AtRestaurant) return MovingTomorrowText;
            if (State.Sites.MovedTonight) return MovedTonightText;
            return ComingReason(coming, "") ?? TripReason(TripCost(p.Id, coming));
        }

        /// <summary>Why these people cannot come along to a place ("" = a new restaurant).</summary>
        private string ComingReason(IList<string> coming, string target)
        {
            for (int i = 0; coming != null && i < coming.Count; i++)
            {
                Employee e = State.Staff.Find(coming[i]);
                if (e == null) return "Unknown person.";
                if (e.IsTemp) return TempOnlyText;   // step 5.2
                if (e.Travelling) return e.Name + " is on the road.";   // step 9.2
                if (GoesWithYou(e)) continue;
                if (e.SiteId.Length > 0) return e.Name + " works at " + Catalog.PlaceName(e.SiteId) + ".";
                if (e.Title != Balance.Growth.TitleManager || target.Length == 0) continue;
                Employee there = ManagerOf(target);
                if (there != null) return there.Name + " is already the manager here.";
            }
            return null;
        }

        /// <summary>Paid already: move tonight (planned), or at once when it is midnight.</summary>
        private void SignSecondLease(PlaceDef p, IList<string> coming, double lotPaid = 0)
        {
            SiteBook b = State.Sites;
            Spend(TripCost(p.Id, coming));   // step 9.2: with the lease, so it cannot be called off
            b.NewLotPaid = lotPaid;   // step 5.4
            b.NewLease = p.Id;
            b.NewLeaseDay = State.Day;
            SetComing(coming);
            if (Phase == DayPhase.Midnight) { ApplyPlannedMove(); RefillOrder(); }
            else Events.RaiseNotice((lotPaid > 0 ? "You bought a building in " : "You rented a second restaurant in ") + p.TheName + ". You move there tonight.");
        }

        private void SetComing(IList<string> coming)
        {
            State.Sites.Coming.Clear();
            for (int i = 0; coming != null && i < coming.Count; i++)
            {
                Employee e = State.Staff.Find(coming[i]);
                if (e != null && !e.IsTemp && !e.Travelling && !GoesWithYou(e) && !State.Sites.Coming.Contains(e.Id)) State.Sites.Coming.Add(e.Id);
            }
        }

        /// <summary>Why you cannot go to this parked place (null = you can).</summary>
        public string SwitchReason(string place, IList<string> coming = null)
        {
            if (Phase == DayPhase.GameOver) return "The game is over.";
            if (City.HasLease && place == City.Rented) return "You are already there.";
            if (State.Sites.Find(place) == null) return NoSiteText;
            if (State.Sites.Moving) return MovingTonightText;
            if (Phase == DayPhase.Midnight && State.Sites.MovedTonight) return MovedTonightText;
            return ComingReason(coming, place) ?? TripReason(TripCost(place, coming));
        }

        /// <summary>Go to a parked place: at midnight at once, during the day at the end of tonight.</summary>
        public bool SwitchTo(string place, IList<string> coming = null)
        {
            if (SwitchReason(place, coming) != null) return false;
            PayTrip(TripCost(place, coming));   // step 9.2
            State.Sites.SwitchTo = place;
            SetComing(coming);
            if (Phase == DayPhase.Midnight) { ApplyPlannedMove(); RefillOrder(); }
            else Events.RaiseNotice("You go to " + Catalog.PlaceName(place) + " tonight.");
            return true;
        }

        /// <summary>Called at the end of the midnight: planned staff moves first, then your own.</summary>
        private void SitesEndOfNight()
        {
            for (int i = 0; i < State.Staff.People.Count; i++)
            {
                Employee e = State.Staff.People[i];
                string to = e.MovesTo;
                e.MovesTo = "";
                if (to.Length > 0 && !GoesWithYou(e) && (IsHere(to) || State.Sites.Find(to) != null)) MoveNow(e, to);
            }
            ApplyPlannedMove();
        }

        private void ApplyPlannedMove()
        {
            SiteBook b = State.Sites;
            if (!b.Moving) return;
            string to = b.SwitchTo, lease = b.NewLease;
            int signed = b.NewLeaseDay;
            double lotPaid = b.NewLotPaid;   // step 5.4
            List<string> coming = new List<string>(b.Coming);
            b.ClearPlan();
            LeaveTruckBehind(lease.Length > 0 ? lease : to);   // step 9.2
            Site target = to.Length > 0 ? b.Find(to) : null;
            if (lease.Length > 0)
            {
                ParkHere(coming);
                EnterNewRestaurant(Catalog.Place(lease), signed, lotPaid);
            }
            else if (target != null)
            {
                ParkHere(coming);
                EnterParked(target);
            }
            else return;
            b.MovedTonight = true;
            CityWeather(false);   // step 9.2: another sky tomorrow
        }

        /// <summary>The order was for the old place: start it again with the new place's standing lines.</summary>
        private void RefillOrder()
        {
            State.PendingOrder.Clear();
            State.PendingTiers.Clear();
            FillStandingOrders();
        }

        /// <summary>Fresh food (a group that needs the cooler, or a tapped keg).</summary>
        private static bool IsFresh(string itemId) { SpoilGroup g = Catalog.GroupOf(itemId); return g.Cooler || g.Id == "I"; }

        /// <summary>The cost of the fresh food that would be handed over (batches on their last night are not: they spoil tonight).</summary>
        private double FreshFoodValue()
        {
            double sum = 0;
            foreach (string id in State.Stock.SortedIds())
            {
                if (!IsFresh(id)) continue;
                List<Batch> l = State.Stock.Batches(id);
                for (int i = 0; i < l.Count; i++) if (l[i].Nights > Balance.Storage.UseTodayNights) sum += l[i].Qty * l[i].Cost;
            }
            return sum;
        }

        /// <summary>Put the restaurant you are in away. The people who do not come along stay with it.</summary>
        private void ParkHere(IList<string> coming)
        {
            SiteBook b = State.Sites;
            Site s = new Site { Place = City.Rented, NightsRented = City.NightsRented, Deposit = City.Deposit, LotPaid = City.LotPaid, Plan = State.Furniture.Plan, Signed = b.ActiveSigned, FoodCredit = FreshFoodValue() };
            foreach (string id in State.Stock.SortedIds()) if (IsFresh(id)) State.Stock.Get(id).Qty = 0;
            State.Broth.Empty();   // the pot is poured away
            s.History.AddRange(b.Active);
            b.Active.Clear();
            for (int i = 0; coming != null && i < coming.Count; i++) State.Staff.Schedule.Remove(coming[i]);
            State.ParkActive(s);
            foreach (Employee e in PeopleAt(""))
                if (!e.IsTemp && !GoesWithYou(e) && (coming == null || !coming.Contains(e.Id))) e.SiteId = s.Place;
            foreach (Employee e in State.Staff.People) if (e.Travelling && e.SiteId.Length == 0) e.SiteId = s.Place;   // step 9.2: they arrive where they were sent
            b.Add(s);
        }

        private void SetActiveLease(string place, int nights, double deposit, double lotPaid)
        {
            City.LotPaid = lotPaid;
            City.Rented = place;
            City.Here = place;
            City.MovesInDay = 0;
            City.NightsRented = nights;
            City.Deposit = deposit;
        }

        private void EnterNewRestaurant(PlaceDef p, int signed, double lotPaid)
        {
            bool leftOwn = State.Furniture.Plan != null;   // step 5.4
            SetActiveLease(p.Id, 0, lotPaid > 0 ? 0.0 : p.DepositAmount, lotPaid);
            State.Sites.ActiveSigned = signed;
            State.Sites.Active.Clear();
            SaveState t = new SaveState();
            State.Save(t);
            // the menu switches, opening hours, prep-ahead settings and specials prices are copied from the place you left
            SiteRoomSave fresh = new SiteRoomSave { MenuOff = t.MenuOff, Prep = t.Prep, OpenMin = t.OpenMin, CloseWantMin = t.CloseWantMin };
            if (t.Specials != null) { fresh.Specials.On = t.Specials.On; fresh.Specials.DogPrice = t.Specials.DogPrice; fresh.Specials.FriesPrice = t.Specials.FriesPrice; }
            for (int i = 0; i < Catalog.Bands.Length; i++) fresh.Known[Catalog.Bands[i].Id] = Balance.Known.Start;
            if (p.City != Balance.World.Home) fresh.RepHistory.Add(CityStartRating);   // step 9.2
            State.LoadRoom(fresh);
            State.Furniture.EnterRestaurant(Balance.City.AreaPrefix + p.Id, State.Owned, lotPaid > 0 ? FloorPlan.Starter() : null);
            if ((leftOwn && lotPaid <= 0) || State.Owner.LastResetDay > 0) FitNewItems(new HashSet<string>());   // step 5B.1: a menu from before "Start again" must fit too   // step 5.4: the menu copied from your own building must fit
            _undo.Clear(); _redo.Clear();
            State.Staff.Schedule.ClearAll();
            FurnitureChanged();
            State.Staff.DefaultSchedule();
            SyncStand();
            Events.RaiseNotice("You moved into your new restaurant in " + p.TheName + ".");
            NoticeNoHours();
        }

        private void EnterParked(Site s)
        {
            State.Sites.Parked.Remove(s);
            SetActiveLease(s.Place, s.NightsRented, s.Deposit, s.LotPaid);
            State.Sites.ActiveSigned = s.Signed;
            State.Sites.Active.Clear();
            State.Sites.Active.AddRange(s.History);
            for (int i = 0; i < State.Staff.People.Count; i++) if (State.Staff.People[i].SiteId == s.Place) State.Staff.People[i].SiteId = "";
            State.Staff.Schedule.ClearAll();   // the old place's rows are stored with it
            State.Unpark(s);
            NoteLotDropped(); if (_loadNotice != null) { Events.RaiseNotice(_loadNotice); _loadNotice = null; }   // step 5.4
            _undo.Clear(); _redo.Clear();
            FurnitureChanged();   // stations first, then the schedule of the people who are here
            FitOldPot();   // menu pack 7
            FitWinterDishes(true);   // menu pack 13
            List<string> ids = new List<string>();
            foreach (Employee e in State.Staff.People) if (e.SiteId.Length == 0) ids.Add(e.Id);
            State.Staff.Schedule.Load(new SaveState { Schedule = s.Room.Schedule }, ids);
            foreach (Employee e in State.Staff.People) if (e.Contract == Contracts.Part) State.Staff.TrimHours(e);
            SyncStand();
            Events.RaiseNotice("You are now at " + Catalog.PlaceName(s.Place) + ".");
            NoticeNoHours();
            PayBackCredit(s);
        }

        /// <summary>Someone who came from another place has no hours here yet: say so, or they stand around unpaid.</summary>
        private void NoticeNoHours()
        {
            List<string> names = new List<string>();
            foreach (Employee e in State.Staff.People)
                if (!e.IsRelative && !e.IsTemp && !e.OffGrid && !GoesWithYou(e) && State.Staff.Schedule.HoursOf(e.Id) == 0) names.Add(e.Name);
            if (names.Count > 0) Events.RaiseNotice(string.Join(", ", names.ToArray()) + (names.Count == 1 ? " has" : " have") + " no hours here yet. See Team, Hours.");
        }

        private void PayBackCredit(Site s)
        {
            if (s.FoodCredit <= 0.005) { s.FoodCredit = 0; return; }
            State.Wallet.Add(s.FoodCredit);
            Events.RaiseNotice("The manager gives back " + Wallet.Money(s.FoodCredit) + " for food not used.");
            s.FoodCredit = 0;
        }

        // ---------- ending leases ----------

        /// <summary>Why a parked place's lease cannot be ended now (null = it can). The one you are in: <see cref="EndLeaseReason"/>.</summary>
        public string EndSiteLeaseReason(string place)
        {
            if (Phase == DayPhase.GameOver) return "The game is over.";
            Site s = State.Sites.Find(place);
            if (s == null) return NoSiteText;
            if (Phase != DayPhase.Midnight) return s.LotPaid > 0 ? SellAtMidnightText : "You can only end the lease at midnight.";   // step 5.4
            if (s.LotPaid <= 0 && s.NightsRented < Balance.City.MinNightsToLeave) return "The first week is already paid: you can leave after night " + Balance.City.MinNightsToLeave + ".";
            return null;
        }

        /// <summary>What ending a parked lease pays: deposit, half of its furniture and the food not used.</summary>
        public double EndSiteLeaseMoney(string place)
        {
            Site s = State.Sites.Find(place);
            if (s == null) return 0;
            double sum = s.Deposit + s.FoodCredit + LotMoneyBack(s.LotPaid, s.Plan);   // step 5.4
            for (int i = 0; i < s.Room.Furniture.Count; i++)
            {
                double paid = s.Room.Furniture[i].Paid;
                if (paid > 0 && !double.IsInfinity(paid)) sum += BuildCost(paid * Balance.Build.SellBackFactor);
            }
            return sum;
        }

        /// <summary>Give up a parked place: the money comes back, its dry goods and its people come to where you are.</summary>
        public bool EndSiteLease(string place)
        {
            if (EndSiteLeaseReason(place) != null) return false;
            Site s = State.Sites.Find(place);
            double money = EndSiteLeaseMoney(place) - s.FoodCredit;
            State.Wallet.Add(money);
            State.Ledger.Property -= LotMoneyBack(s.LotPaid, s.Plan);   // step 5.4: not profit
            PayBackCredit(s);
            SaveState t = new SaveState { Stock = s.Room.Copy().Stock };
            Inventory there = new Inventory();
            there.Load(t);
            MoveDryGoods(there, State.Stock);
            State.Sites.Parked.Remove(s);
            for (int i = 0; i < State.Staff.People.Count; i++)
                if (State.Staff.People[i].SiteId == place)
                {
                    State.Staff.People[i].SiteId = "";
                    if (World.CityOf(place) != CityHere) State.Staff.People[i].TravelUntil = State.Day + 1 + Balance.World.StaffDays;   // step 9.2
                }
            SyncStand();
            Events.RaiseNotice((s.LotPaid > 0 ? "You sold your building in " + PlaceNow(place).TheName : "The lease in " + PlaceNow(place).TheName + " is over") + ". You get " + Dollars(money) + " back.");
            NoticeNoHours();
            return true;
        }

        private static void MoveDryGoods(Inventory from, Inventory to)
        {
            foreach (string id in from.SortedIds()) if (!IsFresh(id)) from.MoveTo(to, id, from.Qty(id));
        }

        /// <summary>The lease you are in ends while you rent another place: you go there at once, with your people and dry goods.</summary>
        private bool EndActiveLease()
        {
            double deposit = City.Deposit, furniture = 0;
            double lot = LotMoneyBack(City.LotPaid, State.Furniture.Plan);   // step 5.4
            bool owned = City.LotPaid > 0;
            for (int i = 0; i < State.Furniture.Items.Count; i++) furniture += BuildCost(State.Furniture.Items[i].Paid * Balance.Build.SellBackFactor);
            Inventory dry = new Inventory();
            MoveDryGoods(State.Stock, dry);
            string old = HerePlace.TheName;
            State.Sites.ClearPlan();
            EnterParked(State.Sites.Parked[0]);
            MoveDryGoods(dry, State.Stock);
            State.Wallet.Add(deposit + furniture + lot);
            State.Ledger.Property -= lot;
            State.Sites.MovedTonight = true;
            CityWeather(false);   // step 9.2 (shortcut: this trip is free, or you could be stuck in a place you gave up)
            RefillOrder();
            Events.RaiseNotice((owned ? "You sold your building in " + old + ". You get " + Dollars(lot) + " back" : "The lease in " + old + " is over. You get " + Dollars(deposit) + " back") + (furniture > 0 ? " and " + Dollars(furniture) + " for the furniture" : "") + ".");
            return true;
        }

        // ---------- staff moves and open / closed ----------

        /// <summary>Why this person cannot be moved to a place ("" or the current restaurant = here); null = they can.</summary>
        public string MoveReason(string empId, string place)
        {
            Employee e = State.Staff.Find(empId);
            if (e == null) return "Unknown person.";
            if (Phase == DayPhase.GameOver) return "The game is over.";
            if (e.IsRelative) return "Your relative comes with you.";
            if (e.IsTemp) return TempOnlyText;   // step 5.2
            if (!IsHere(place) && State.Sites.Find(place) == null) return NoSiteText;
            if (e.AtStand || (City.StandMode == Balance.City.ModeStaff && City.StandStaff.Contains(e.Id))) return e.Name + " runs the stand.";
            if (e.OnTruck) return e.Name + " is on the truck today.";
            if (Truck.Owned && Truck.Crew.Contains(e.Id)) return e.Name + " is in the truck crew.";
            if (e.MovesTo.Length > 0) return e.Name + " already moves tonight.";
            if (e.Travelling) return e.Name + " is on the road.";   // step 9.2
            if (e.Id == State.Trips.Who) return e.Name + " is booked for a trip.";   // step 11.3
            string id = SiteIdOf(place);
            if (e.SiteId == id) return e.Name + " is already there.";
            if (e.Title == Balance.Growth.TitleManager)
                for (int i = 0; i < State.Staff.People.Count; i++)
                {
                    Employee o = State.Staff.People[i];
                    if (o == e || o.Title != Balance.Growth.TitleManager || (id.Length == 0 && GoesWithYou(o))) continue;   // one who runs the stand is not in the way
                    if ((o.MovesTo.Length > 0 ? SiteIdOf(o.MovesTo) : o.SiteId) == id) return o.Name + " is already the manager here.";
                }
            return TripReason(StaffTripCost(e, place));   // step 9.2
        }

        /// <summary>Move a person: at midnight at once, during the day at the end of tonight.</summary>
        public bool MoveStaff(string empId, string place)
        {
            if (MoveReason(empId, place) != null) return false;
            Employee e = State.Staff.Find(empId);
            string to = IsHere(place) ? City.Rented : place;
            double trip = StaffTripCost(e, place);   // step 9.2
            if (Phase == DayPhase.Midnight) { Spend(trip); MoveNow(e, to); }
            else
            {
                PayTrip(trip);
                e.MovesTo = to;
                Events.RaiseNotice(e.Name + " moves to " + Catalog.PlaceName(to) + " tonight.");
            }
            return true;
        }

        private void MoveNow(Employee e, string place)
        {
            string id = SiteIdOf(place);
            if (e.SiteId == id) return;
            if (World.CityOf(place) != World.CityOf(e.SiteId.Length > 0 ? e.SiteId : City.Rented)) e.TravelUntil = State.Day + 1 + Balance.World.StaffDays;   // step 9.2
            if (e.SiteId.Length == 0) State.Staff.Schedule.Remove(e.Id);
            e.SiteId = id;
            SyncStand();
        }

        /// <summary>Why a parked place cannot be set to "run" or "closed" (null = it can).</summary>
        public string SiteModeReason(string place, string mode)
        {
            if (Phase == DayPhase.GameOver) return "The game is over.";
            if (City.HasLease && place == City.Rented) return "You are there yourself.";
            if (State.Sites.Find(place) == null) return NoSiteText;
            return mode == Balance.Sites.ModeRun || mode == Balance.Sites.ModeClosed ? null : "Choose Open or Closed.";
        }

        public bool SetSiteMode(string place, string mode)
        {
            if (SiteModeReason(place, mode) != null) return false;
            State.Sites.Find(place).Mode = mode;
            return true;
        }

        // ---------- midnight ----------

        /// <summary>A day you ran the restaurant yourself goes into its history (from Chapter 5 done, days with guests).</summary>
        internal void RecordSiteDay()
        {
            if (State.UnlockChapters < Balance.Sites.UnlockChapters || !City.HasLease || City.Here != City.Rented || Stats.Served <= 0) return;
            double minutes = 0;
            // the same people the estimate counts: not your relative (the away share stands for you two) and not a manager (who runs the floor when you are away)
            for (int i = 0; i < State.Staff.People.Count; i++)
            {
                Employee e = State.Staff.People[i];
                if (!e.OffGrid && !e.IsRelative && e.Title != Balance.Growth.TitleManager) minutes += e.WorkedMinutes;
            }
            State.Sites.Record(new SiteDay
            {
                Sales = Math.Max(0.0, State.Ledger.Sales - State.Ledger.AppFees), Cost = Math.Max(0.0, State.Ledger.StockUsedCost), Hours = minutes / 60.0,
                Rating = Stats.Ratings.Count > 0 ? Stats.AverageRating : 0.0, Factor = DayFactor(State.TodayEvent.GuestMultiplier) * StreetDayFactor(City.Rented, true)   // step 9.1
            });
        }

        /// <summary>Weekend x event x rain or snow.</summary>
        private double DayFactor(double eventMultiplier)
        {
            bool bad = State.TodayEvent.City == null && (State.TodayEvent.Rain || State.TodayEvent.Snow || State.Weather.AnyRainToday);   // step 9.2: a city event says it all in its multiplier
            double f = (Demand.IsWeekend(State.Day) ? Balance.Sites.WeekendFactor : 1.0) * eventMultiplier * (bad ? Balance.Sites.RainFactor : 1.0);
            return f > 0 ? f : 1.0;
        }

        /// <summary>The swing of a place's day: its own dice from the morning's seed, the day and the street.</summary>
        internal double SiteSwing(string place)
        {
            uint h = 2166136261u;
            unchecked
            {
                for (int i = 0; i < place.Length; i++) h = (h ^ place[i]) * 16777619u;
                Rng rng = new Rng(_tasteSeed ^ h ^ ((uint)State.Day * 0x9E3779B1u) ^ 0x51735E51u);
                return 1.0 + rng.Range(-Balance.Sites.Swing, Balance.Sites.Swing);
            }
        }

        internal void SitesMidnight()
        {
            for (int i = 0; i < State.Sites.Parked.Count; i++) SiteMidnight(State.Sites.Parked[i]);
        }

        private void SiteMidnight(Site s)
        {
            Ledger l = State.Ledger;
            string name = Catalog.PlaceName(s.Place);
            List<Employee> working = PeopleAt(s.Place);
            working.RemoveAll(e => e.Resting);
            Employee manager = null;
            for (int i = 0; i < working.Count && manager == null; i++) if (working[i].Title == Balance.Growth.TitleManager) manager = working[i];
            Employee onTeam = ManagerOf(s.Place);
            SiteRow row = new SiteRow { Place = s.Place, Name = name, Manager = manager != null ? manager.Name : "" };
            row.Note = s.Closed ? "" : s.History.Count < Balance.Sites.MinHistoryDays ? "your team does not know this place yet" : working.Count == 0 ? "nobody there" : "";
            row.Open = !s.Closed && row.Note.Length == 0;
            if (row.Open)
            {
                double crew = 0;
                for (int i = 0; i < working.Count; i++) if (working[i] != onTeam) crew += ShareOfADay(working[i]);
                double factor = SiteDayFactor(s.Place);   // step 9.2 (road works only dig up the street you are on)
                double sales, food;
                EstimateDay(s.History, factor, crew, CrewNeed(s.Place), manager != null, SiteSwing(s.Place), AwayShareOf(s.Place), out sales, out food);
                row.Sales = sales;
                row.FromCredit = Math.Min(food, s.FoodCredit);
                s.FoodCredit -= row.FromCredit;
                if (s.FoodCredit < 0.005) s.FoodCredit = 0;
                row.Food = food - row.FromCredit;
                State.Wallet.Add(sales);
                State.Wallet.Spend(row.Food);
                l.SiteSales += sales;
                l.SiteFood += row.Food;
                double plain = Math.Max(1.0, AverageRatingOf(s.History) - (manager != null ? 0.0 : Balance.Sites.NoManagerStars));
                row.Rating = Math.Max(1.0, plain + State.Franchise.DeltaOn(State.Day));   // step 5.5: a bad patch counts here too
                if (sales > 0) s.Room.RepHistory.Add(plain);   // ...but not in the history, or it would count twice when you go back
                MoveClean(s.Room, manager != null ? Balance.Sites.CleanManaged : Balance.Sites.CleanUnmanaged);
                for (int i = 0; i < working.Count; i++)
                {
                    // a day's work like the stand crew's: pay, XP (half Cook, half Service) and stress (through the minutes)
                    Employee e = working[i];
                    double hours = Math.Min(Balance.Sites.Hours, Contracts.MaxHours(e));
                    double pay = PayNow(e.Wage * hours);   // step 5B.1
                    State.Wallet.Spend(pay);
                    row.Wages += pay;
                    l.SiteWages += pay;
                    e.WorkedMinutes += hours * 60.0;
                    e.SiteRating = row.Rating;
                    double xp = hours * GrowthRules.PersonalityXp(e.Personality) * Balance.Growth.XpPerHour;
                    GainXp(e, 0, xp * Balance.Sites.CookXpShare);
                    GainXp(e, 1, xp * (1.0 - Balance.Sites.CookXpShare));
                }
            }
            s.NightsRented++;
            if (s.LotPaid > 0)   // step 5.4: upkeep instead of rent
            {
                row.Owned = true;
                row.Rent = Balance.Lot.Upkeep;
                State.Wallet.Spend(row.Rent);
                l.Upkeep += row.Rent;
            }
            else if (s.NightsRented >= Balance.City.RentFromNight)
            {
                row.Rent = RentNow(PlaceNow(s.Place).RentPerNight) * CityRentFactor(s);   // step 5B.1
                State.Wallet.Spend(row.Rent);
                l.SiteRent += row.Rent;
            }
            row.Net = row.Sales - row.Food - row.Wages - row.Rent;
            row.Line = SiteLine(row);
            s.Last = row;
            Stats.SiteRows.Add(row);
        }

        private static void MoveClean(SiteRoomSave room, double target)
        {
            CleanSave c = room.Clean ?? new CleanSave();
            c.Score = c.Score < target ? Math.Min(target, c.Score + Balance.Sites.CleanStep) : Math.Max(target, c.Score - Balance.Sites.CleanStep);
            room.Clean = c;
        }

        private static string SiteLine(SiteRow r)
        {
            string who = r.Name + (r.Manager.Length > 0 ? " (" + r.Manager + ")" : "") + ": ";
            string net = (r.Net >= 0 ? "+" : "") + Dollars(r.Net);
            string rent = r.Owned ? " upkeep" : " rent";   // step 5.4
            if (!r.Open) return who + "closed" + (r.Note.Length > 0 ? " (" + r.Note + ")" : "") + (r.Rent > 0 ? ", " + Dollars(r.Rent) + rent + " = " + net : "");
            return who + "+" + Dollars(r.Sales) + " sales, " + Dollars(r.Food) + " food" + (r.FromCredit > 0 ? " (and " + Dollars(r.FromCredit) + " of yours)" : "") + ", "
                + Dollars(r.Wages) + " wages, " + Dollars(r.Rent) + rent + " = " + net + ", " + r.Rating.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " stars";
        }
    }
}
