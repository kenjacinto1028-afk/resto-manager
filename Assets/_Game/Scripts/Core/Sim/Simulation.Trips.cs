using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// Step 11.3 (spec docs/specs/11.3-food-trips.md): sending somebody to a city for a few days. Booked at midnight, away as
    /// <see cref="Employee.RestToday"/> 6, home with a rare recipe or a spice crate. The postcard uses its own dice, never the main one.
    /// </summary>
    public sealed partial class Simulation
    {
        public TripState Trips { get { return State.Trips; } }
        public bool TripsOn { get { return !State.Mode.IsChallenge && State.UnlockChapters >= Balance.Trips.UnlockChapters; } }

        /// <summary>The postcard waiting for an answer, or null.</summary>
        public TripCard PostcardNow { get; private set; }
        /// <summary>The postcard is on screen (the game waits). After "Later" it waits in Team, Trips until closing.</summary>
        public bool PostcardAsking { get { return PostcardNow != null && !_postcardLater; } }
        private bool _postcardLater;

        /// <summary>Somebody came home this morning and you have not looked yet, or null.</summary>
        public TripHome TripHomeNow { get { TripHome h = State.Trips.Home; return h != null && !h.Seen && h.Day == State.Day && Phase == DayPhase.Open ? h : null; } }

        public Employee Traveller { get { return State.Trips.On ? State.Staff.Find(State.Trips.Who) : null; } }

        /// <summary>Is this person on their trip on this day?</summary>
        public bool OnTrip(Employee e, int day) { return State.Trips.Away(e.Id, day); }

        /// <summary>The days a trip booked tonight would cover: "Away day 34 to 36. Back on day 37."</summary>
        public string TripDaysText(string city)
        {
            TripDef t = TripCatalog.Trip(city);
            int from = State.Day + 1;
            return t == null ? "" : "Away day " + from + " to " + (from + t.Days - 1) + ". Back on day " + (from + t.Days) + ".";
        }

        /// <summary>"In Port Sol, back day 37", "Leaves for Port Sol in the morning" or "".</summary>
        public string TripText(Employee e)
        {
            TripState s = State.Trips;
            if (!s.On || e.Id != s.Who) return "";
            return State.Day < s.LeaveDay ? "Leaves for " + World.Name(s.City) + " in the morning" : "In " + World.Name(s.City) + ", back day " + s.BackDay;
        }

        public int RecipesFound(string city)
        {
            TripDef t = TripCatalog.Trip(city);
            int n = 0;
            for (int i = 0; t != null && i < t.Dishes.Length; i++) if (State.Trips.Found.Contains(t.Dishes[i])) n++;
            return n;
        }

        /// <summary>The cuisines a spice crate can be for: those you have food of.</summary>
        public List<string> CrateCuisines()
        {
            List<string> l = new List<string>();
            for (int i = 0; i < Catalog.Cuisines.Length; i++)
                if (Array.Exists(Catalog.Items, d => d.Cuisine == Catalog.Cuisines[i] && !d.IsDrink && OwnsItem(d.Id))) l.Add(Catalog.Cuisines[i]);
            return l;
        }

        // ---------- booking ----------

        /// <summary>Why no trip can be booked at all right now (null = it can).</summary>
        public string TripsReason()
        {
            if (Phase == DayPhase.GameOver) return "The game is over.";
            if (State.Mode.IsChallenge) return "No trips in a challenge.";
            if (State.UnlockChapters < Balance.Trips.UnlockChapters) return "Finish Chapter " + Balance.Trips.UnlockChapters + " first.";
            if (!City.HasLease) return "Rent a restaurant first.";
            if (State.Trips.On) { Employee e = Traveller; return (e == null ? "Somebody" : e.Name) + (State.Day < State.Trips.LeaveDay ? " is booked already." : " is away already. One trip at a time."); }
            return Phase == DayPhase.Midnight ? null : "You can book a trip at midnight, under Shifts.";
        }

        /// <summary>Why this person cannot go to this city (null = they can). Does not look at money or the goal.</summary>
        public string TripPersonReason(string city, string empId)
        {
            TripDef t = TripCatalog.Trip(city);
            Employee e = State.Staff.Find(empId);
            if (t == null || e == null) return "Pick a person.";
            int from = State.Day + 1;
            if (e.IsRelative) return "Your relative stays with you.";
            if (e.IsTemp) return TempOnlyText;
            if (e.Title == Balance.Growth.TitleManager) return e.Name + " is a manager and stays.";
            if (e.WeekendsOnly) return e.Name + " only works weekends.";
            if (e.OffGrid || e.MovesTo.Length > 0) return e.Name + " works somewhere else.";
            if (City.StandMode == Balance.City.ModeStaff && City.StandStaff.Contains(e.Id)) return e.Name + " runs the stand.";
            if (Truck.Owned && Truck.Crew.Contains(e.Id)) return e.Name + " is in the truck crew.";
            if (e.Cook < Balance.Trips.MinCook) return e.Name + " needs Cooking " + Balance.Trips.MinCook + " or higher.";
            if (e.TrainSkill != "" && !e.InTraining) return e.Name + " has training booked.";
            if (e.NoticeDays > 0) return e.Name + " has handed in their notice.";
            if (e.ForcedRest > 0) return e.Name + " is resting (burned out).";
            if (!e.Renew && HrUnlocked && e.ContractDays <= t.Days) return e.Name + "'s contract ends before they would be back.";
            if (State.CookOff.Entered && State.CookOff.Cook == e.Id && State.CookOff.Day >= from && State.CookOff.Day < from + t.Days) return e.Name + " cooks at the cook-off on day " + State.CookOff.Day + ".";
            return NobodyCooksWhileAway(e, from, t.Days) ? CookAloneText : null;
        }

        /// <summary>The cook-off's check, for every day of the trip: an hour where only the traveller is planned leaves the kitchen empty.</summary>
        private bool NobodyCooksWhileAway(Employee gone, int from, int days)
        {
            Schedule grid = State.Staff.Schedule;
            for (int day = from; day < from + days; day++)
                for (int h = 0; h < Schedule.Hours; h++)
                {
                    bool there = false, other = false;
                    foreach (string station in Stations.All)
                    {
                        string id = grid.At(station, h);
                        if (id == gone.Id) there = true;
                        else if (id != "")
                        {
                            Employee e = State.Staff.Find(id);
                            if (e != null && !e.OffGrid && !(e.WeekendsOnly && !Demand.IsWeekend(day)) && e.ForcedRest <= day - from
                                && !(day == from && e.TrainSkill != "" && !e.InTraining)) other = true;
                        }
                    }
                    if (there && !other) return true;
                }
            return false;
        }

        /// <summary>Why this trip cannot be booked (null = it can). <paramref name="pick"/> is a dish id or a cuisine id.</summary>
        public string BookTripReason(string city, string empId, string goal, string pick)
        {
            string r = TripsReason() ?? TripPersonReason(city, empId);
            if (r != null) return r;
            TripDef t = TripCatalog.Trip(city);
            if (goal == TripCatalog.Recipe)
            {
                if (RecipesFound(city) >= t.Dishes.Length) return "You have both recipes from " + World.Name(city) + ".";
                if (Array.IndexOf(t.Dishes, pick) < 0 || State.Trips.Found.Contains(pick)) return "Pick a recipe.";
            }
            else if (goal != TripCatalog.Spice || !CrateCuisines().Contains(pick)) return "Pick a cuisine for the crate.";
            return State.Wallet.CanAfford(t.Price) ? null : "You need " + Dollars(t.Price) + ".";
        }

        public bool BookTrip(string city, string empId, string goal, string pick)
        {
            if (BookTripReason(city, empId, goal, pick) != null) return false;
            TripDef t = TripCatalog.Trip(city);
            TripState s = State.Trips;
            s.ClearTrip();
            s.Who = empId; s.City = city; s.Goal = goal; s.Pick = pick;
            s.LeaveDay = State.Day + 1;
            s.Paid = t.Price;
            // own dice from the game's number and the day of leaving; never the same card twice in a row
            Rng dice;
            unchecked { dice = new Rng(State.Rng.State ^ ((uint)s.LeaveDay * 0x9E3779B1u) ^ 0x54524950u); }
            dice.NextUInt();
            List<TripCard> cards = new List<TripCard>(TripCatalog.Cards);
            cards.RemoveAll(c => c.Id == s.LastCard);
            s.Card = dice.Pick(cards).Id;
            Spend(t.Price);
            Events.RaiseNotice(State.Staff.Find(empId).Name + " leaves for " + World.Name(city) + " in the morning.");
            return true;
        }

        /// <summary>A booking can be taken back until the day starts.</summary>
        public bool CanTakeBackTrip { get { return Phase != DayPhase.GameOver && State.Trips.On && State.Day < State.Trips.LeaveDay; } }

        public bool TakeBackTrip()
        {
            if (!CanTakeBackTrip) return false;
            Receive(State.Trips.Paid);
            State.Trips.ClearTrip();
            return true;
        }

        // ---------- the morning ----------

        /// <summary>Before the rests are decided: the traveller comes home, or leaves.</summary>
        private void TripMorning()
        {
            TripState s = State.Trips;
            PostcardNow = null;
            s.Home = null;
            foreach (string id in new List<string>(s.Calm.Keys)) if (s.Calm[id] <= State.Day) s.Calm.Remove(id);
            if (s.CrateCuisine != "" && State.Day >= s.CrateUntil) { s.CrateCuisine = ""; s.CrateUntil = 0; }
            if (!s.On) return;
            Employee e = Traveller;
            if (e == null) { Receive(s.Paid); s.ClearTrip(); Events.RaiseNotice("The trip is off: your traveller has left. You get the money back."); return; }
            if (State.Day >= s.BackDay) ComeHome(e);
            else if (State.Day == s.LeaveDay) Events.RaiseNotice(e.Name + " leaves for " + World.Name(s.City) + ". Back on day " + s.BackDay + ".");
        }

        private void ComeHome(Employee e)
        {
            TripState s = State.Trips;
            string got;
            if (s.Goal == TripCatalog.Recipe)
            {
                if (!s.Found.Contains(s.Pick)) s.Found.Add(s.Pick);
                if (!State.MenuMix.Off.Contains(s.Pick)) State.MenuMix.Off.Add(s.Pick);   // it waits until you put it on the menu
                s.Calm[e.Id] = State.Day + Balance.Trips.CalmDays;
                got = "the recipe for " + Catalog.Item(s.Pick).Name;
            }
            else
            {
                s.CrateCuisine = s.Pick;
                s.CrateUntil = State.Day + Balance.Trips.CrateDays;
                got = "a crate of " + Catalog.CuisineName(s.Pick) + " spices";
            }
            s.Home = new TripHome { Day = State.Day, Who = e.Id, Name = e.Name, City = s.City, Goal = s.Goal, Pick = s.Pick };
            Events.RaiseNotice(e.Name + " is back from " + World.Name(s.City) + " with " + got + ".");
            GainXp(e, 0, Balance.Trips.CookHours);
            ChangeMorale(e, Balance.Trips.HomeMorale);
            e.Streak = 0;   // days in a row start again, so nobody rests on the morning they are back
            s.ClearTrip();
        }

        /// <summary>Close the card of the morning somebody came home.</summary>
        public void CloseTripHome() { if (State.Trips.Home != null) State.Trips.Home.Seen = true; }

        // ---------- the postcard ----------

        private bool PostcardDue { get { TripState s = State.Trips; return s.On && !s.CardDone && s.Card != "" && State.Day == s.LeaveDay + 1; } }

        /// <summary>The second morning, at a quiet moment. Not answered by closing: the free answer is taken.</summary>
        internal void TickTrips()
        {
            if (!PostcardDue) return;
            if (State.Clock.Closed) { AnswerPostcard(false); return; }
            if (PostcardNow != null || PendingMoment != null || CookOffNow != null || StoryCardNow != null || PetNaming || StoryHold || TripHomeNow != null || !QuietNow()) return;
            PostcardNow = TripCatalog.Card(State.Trips.Card);
            _postcardLater = false;
        }

        public void PostcardLater() { _postcardLater = true; }
        /// <summary>Show the waiting postcard again.</summary>
        public void PostcardRead() { _postcardLater = false; }

        public string PostcardAnswerReason(bool first)
        {
            if (PostcardNow == null) return "No postcard is waiting.";
            TripAnswer a = first ? PostcardNow.First : PostcardNow.Second;
            return a.Cost > 0 && !State.Wallet.CanAfford(a.Cost) ? "You need " + Dollars(a.Cost) + "." : null;
        }

        public bool AnswerPostcard(bool first)
        {
            TripState s = State.Trips;
            Employee e = Traveller;
            TripCard c = TripCatalog.Card(s.Card);
            if (!PostcardDue || e == null || c == null) return false;
            TripAnswer a = first ? c.First : c.Second;
            if (a.Cost > 0 && !State.Wallet.CanAfford(a.Cost)) return false;
            if (a.Cost > 0) Spend(a.Cost);
            if (a.Hours > 0) GainXp(e, 0, a.Hours);
            if (a.Morale != 0) ChangeMorale(e, a.Morale);
            if (a.TeamMorale != 0) foreach (Employee other in State.Staff.People) ChangeMorale(other, a.TeamMorale);
            s.CardDone = true;
            s.LastCard = c.Id;
            s.Postcards.Add(new TripPostcard { Day = State.Day, City = s.City, Name = e.Name, Card = c.Id, First = first });
            while (s.Postcards.Count > Balance.Trips.PostcardsKept) s.Postcards.RemoveAt(0);
            PostcardNow = null;
            return true;
        }

        private void TripMidnight()
        {
            if (PostcardDue) AnswerPostcard(false);
            PostcardNow = null;
        }

        // ---------- the spice crate ----------

        private bool IsCrateFood(string itemId)
        {
            MenuItemDef d = itemId == null ? null : Catalog.Item(itemId);
            return d != null && d.Cuisine == State.Trips.CrateCuisine;
        }

        /// <summary>Days the crate still lasts, today included (0 = no crate).</summary>
        public int CrateDaysLeft { get { return State.Trips.CrateCuisine == "" ? 0 : Math.Max(0, State.Trips.CrateUntil - State.Day); } }

        /// <summary>The spice crate lifts an order that holds food of its cuisine, never above the cap.</summary>
        internal double TripQuality(Order od, double quality)
        {
            if (CrateDaysLeft == 0) return quality;
            bool holds = IsCrateFood(od.Dish) || IsCrateFood(od.Side) || IsCrateFood(od.Dessert) || IsCrateFood(od.Kids)
                || (od.Dog && IsCrateFood(Catalog.HotDog)) || (od.Burger && IsCrateFood(Catalog.Burger)) || (od.Fries && IsCrateFood(Catalog.Fries));
            return holds ? Math.Min(Balance.Suppliers.QualityCap, quality + Balance.Trips.CrateQuality) : quality;
        }
    }
}
