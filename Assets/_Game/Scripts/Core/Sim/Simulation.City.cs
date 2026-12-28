using System;
using System.Collections.Generic;
using System.Globalization;

namespace Cafe.Core
{
    /// <summary>
    /// Step 3.2 city map and renting (spec docs/specs/3.2-city-renting.md): the neighbourhoods, renting a finished restaurant, rent each midnight,
    /// ending the lease, and the stand while you work at the restaurant (closed, or run by one or two of your team). Every action has a reason
    /// text that says why it is refused (null = allowed). The numbers live in <see cref="Balance.City"/> and <see cref="Catalog.Neighbourhoods"/>.
    /// </summary>
    public sealed partial class Simulation
    {
        public CityState City { get { return State.City; } }
        /// <summary>The neighbourhood you work in now (the corner street at the stand).</summary>
        public PlaceDef HerePlace { get { return PlaceNow(State.City.Here) ?? Catalog.CornerStreet; } }   // step 4.6: with any street change
        public bool AtRestaurant { get { return State.City.AtRestaurant; } }
        /// <summary>People who may wait in the line: 4 at the stand, 6 at a restaurant.</summary>
        public int MaxQueue { get { return AtRestaurant ? Balance.City.RestaurantMaxQueue : Balance.Guests.MaxQueue; } }

        /// <summary>Whole dollars with a thousands comma ("$2,000"), for the City texts.</summary>
        public static string Dollars(double v)
        {
            double r = Math.Round(v, 0, MidpointRounding.AwayFromZero);
            return (r < 0 ? "-$" : "$") + Math.Abs(r).ToString("#,##0", CultureInfo.InvariantCulture);
        }

        /// <summary>"$630 first week + $1,370 deposit" for a neighbourhood.</summary>
        public static string RentSplitText(PlaceDef p)
        {
            return Dollars(p.FirstWeek) + " first week + " + Dollars(p.DepositAmount) + " deposit";
        }

        // ---------- renting ----------

        /// <summary>Why you cannot rent this neighbourhood now (null = you can). Staff is only looked at when <paramref name="keepStand"/> is true.</summary>
        public string CityRentReason(string id, bool keepStand = false, IList<string> staff = null)
        {
            return CityRentReason(id, keepStand, staff, null);
        }

        /// <summary>Step 5.1: the same, with the people who would come along to a second restaurant.</summary>
        public string CityRentReason(string id, bool keepStand, IList<string> staff, IList<string> coming)
        {
            PlaceDef p = Catalog.Place(id);
            if (p == null) return "Unknown neighbourhood.";
            if (p.IsCorner) return "That is your own stand.";
            if (Phase == DayPhase.GameOver) return "The game is over.";
            if (City.HasLease)
            {
                string second = SecondLeaseReason(p, coming);   // step 5.1
                if (second != null) return second;
                keepStand = false;                              // the stand stays as it is
            }
            if (!City.HasLease && ClosedCityReason(p) != null) return ClosedCityReason(p);   // step 9.2
            if (RescueOpen) return "Sort out the money trouble first.";
            if (State.UnlockChapters < p.UnlockChapters) return "Finish Chapter " + p.UnlockChapters + " first.";
            if (DaysPlayed <= 1 && Phase == DayPhase.Open) return "Finish your first day first.";
            if (CashNotCountingLoans < Balance.City.SignCost - 1e-9) return "You need " + Dollars(Balance.City.SignCost) + " not counting loans.";
            if (keepStand) return StandStaffReason(staff);
            return null;
        }

        /// <summary>Rent a restaurant: pay the $2,000 (first week + deposit) and move in next morning. <paramref name="keepStand"/> false closes the stand; true lets the chosen people run it.</summary>
        public bool RentRestaurant(string id, bool keepStand, IList<string> staff = null)
        {
            return RentRestaurant(id, keepStand, staff, null);
        }

        /// <summary>
        /// Step 5.1: the same, with the people who come along. For a second restaurant you move at the end of tonight (at midnight: at once),
        /// and <paramref name="keepStand"/> and <paramref name="staff"/> are ignored: the stand stays as it is.
        /// </summary>
        public bool RentRestaurant(string id, bool keepStand, IList<string> staff, IList<string> coming)
        {
            if (CityRentReason(id, keepStand, staff, coming) != null) return false;
            PlaceDef p = PlaceNow(id);
            State.Wallet.Spend(Balance.City.SignCost);
            State.Ledger.Equipment += Balance.City.SignCost;   // "Ads and equipment": the rent and deposit are not a loss of profit twice
            if (City.HasLease) { SignSecondLease(p, coming); return true; }   // step 5.1
            SignFirstLease(p, keepStand, staff, p.DepositAmount);
            return true;
        }

        /// <summary>Write the lease of your first restaurant (the money and the checks are the caller's). You move in tomorrow.</summary>
        private void SignFirstLease(PlaceDef p, bool keepStand, IList<string> staff, double deposit)
        {
            CityState c = City;
            State.Sites.Active.Clear();
            State.Sites.ActiveSigned = 0;
            c.Rented = p.Id;
            c.MovesInDay = State.Day + 1;
            c.NightsRented = 0;
            c.Deposit = deposit;
            c.StandMode = keepStand ? Balance.City.ModeStaff : Balance.City.ModeClosed;
            c.StandStaff.Clear();
            if (keepStand) AddStaffIds(staff);
            Events.RaiseNotice("You rented a restaurant in " + p.TheName + ". You move in tomorrow morning.");
        }

        private void AddStaffIds(IList<string> staff)
        {
            for (int i = 0; staff != null && i < staff.Count && City.StandStaff.Count < Balance.City.StandStaffMax; i++)
                if (!City.StandStaff.Contains(staff[i])) City.StandStaff.Add(staff[i]);
        }

        /// <summary>"Moving in tomorrow" while the move is planned, "" otherwise.</summary>
        public string MovingText { get { return City.HasLease && !City.AtRestaurant ? "Moving in tomorrow" : ""; } }

        // ---------- ending the lease ----------

        /// <summary>Why you cannot end the lease now (null = you can).</summary>
        public string EndLeaseReason()
        {
            if (Phase == DayPhase.GameOver) return "The game is over.";
            if (!City.HasLease) return "You do not rent a restaurant.";
            if (Phase != DayPhase.Midnight) return City.LotPaid > 0 ? SellAtMidnightText : "You can only end the lease at midnight.";   // step 5.4
            if (City.LotPaid <= 0 && City.NightsRented < Balance.City.MinNightsToLeave) return "The first week is already paid: you can leave after night " + Balance.City.MinNightsToLeave + ".";
            if (State.Sites.Parked.Count > 0 && State.Sites.MovedTonight) return MovedTonightText;   // step 5.1: you would have to move again
            if (City.LotPaid > 0 && State.Sites.Parked.Count == 0 && OwesMoney) return PayLoanFirstText;   // step 5.4
            return null;
        }

        /// <summary>
        /// End the lease at midnight: the deposit comes back, the restaurant's furniture is sold at the usual 50%, and you move back to the
        /// stand next morning (a closed stand reopens with you).
        /// </summary>
        public bool EndLease()
        {
            if (EndLeaseReason() != null) return false;
            if (State.Sites.Parked.Count > 0) return EndActiveLease();   // step 5.1: you go to the other restaurant, not to the stand
            double back = City.Deposit;
            double lot = LotMoneyBack(City.LotPaid, State.Furniture.Plan);   // step 5.4
            bool owned = City.LotPaid > 0;
            double furniture = 0;
            FurnitureState f = State.Furniture;
            if (f.AtRestaurant)
            {
                for (int i = 0; i < f.Items.Count; i++) furniture += BuildCost(f.Items[i].Paid * Balance.Build.SellBackFactor);
                f.Items.Clear();
                _undo.Clear(); _redo.Clear();
                State.Furniture.Plan = null;   // step 5.4
                FurnitureChanged();
            }
            DropRestaurantPacks();   // step 3.7
            State.Broth.Empty();   // step 4.7: the pot goes with the kitchen
            State.Wallet.Add(back + furniture + lot);
            State.Ledger.Property -= lot;   // step 5.4: not profit
            string place = HerePlace.TheName;
            City.ClearLease();
            State.Sites.Active.Clear();   // step 5.1
            SyncStand();
            Events.RaiseNotice((owned ? "You sold your building in " + place + ". You get " + Dollars(lot) + " back" : "The lease in " + place + " is over. You get " + Dollars(back) + " back") + (furniture > 0 ? " and " + Dollars(furniture) + " for the furniture" : "") + ". You move back to the stand tomorrow.");
            return true;
        }

        // ---------- the stand while you are away ----------

        /// <summary>Why this choice for the stand is refused (null = fine). Mode is "closed" or "staff"; "you" only happens at the stand itself.</summary>
        public string StandReason(string mode, IList<string> staff)
        {
            if (Phase == DayPhase.GameOver) return "The game is over.";
            if (!City.HasLease) return "Rent a restaurant first.";
            if (mode == Balance.City.ModeClosed) return null;
            if (mode == Balance.City.ModeStaff) return StandStaffReason(staff);
            return "Choose Closed or Run by staff.";
        }

        private string StandStaffReason(IList<string> staff)
        {
            int n = 0;
            List<string> seen = new List<string>();
            for (int i = 0; staff != null && i < staff.Count; i++)
            {
                if (seen.Contains(staff[i])) continue;
                seen.Add(staff[i]);
                Employee e = State.Staff.Find(staff[i]);
                if (e == null) return "Unknown person.";
                if (e.IsRelative) return "Your relative comes with you.";
                if (e.IsTemp) return TempOnlyText;   // step 5.2
                if (e.OnTruck) return e.Name + " is on the truck today.";   // step 4.1
                if (e.Id == State.Trips.Who) return e.Name + " is booked for a trip.";   // step 11.3
                if (e.SiteId.Length > 0) return e.Name + " works at " + Catalog.PlaceName(e.SiteId) + ".";   // step 5.1
                if (e.MovesTo.Length > 0) return e.Name + " already moves tonight.";
                if (e.Contract == Contracts.Part) return e.Name + " is part-time: the stand needs full days.";   // step 3.5
                n++;
            }
            if (n == 0) return "Pick one or two people to run the stand.";
            if (n > Balance.City.StandStaffMax) return "At most " + Balance.City.StandStaffMax + " people can run the stand.";
            return null;
        }

        /// <summary>Close the stand, or let one or two of your team run it. Allowed any time once you rent.</summary>
        public bool SetStand(string mode, IList<string> staff)
        {
            if (StandReason(mode, staff) != null) return false;
            City.StandMode = mode;
            City.StandStaff.Clear();
            if (mode == Balance.City.ModeStaff) AddStaffIds(staff);
            SyncStand();
            return true;
        }

        /// <summary>The stand earns by itself tonight: you are at the restaurant and the mode is staff with someone left to run it.</summary>
        public bool StandRunByStaff { get { return City.AtRestaurant && City.StandMode == Balance.City.ModeStaff && StandStaffPeople().Count > 0; } }

        /// <summary>The people running the stand who are still in the team (at most 2).</summary>
        public List<Employee> StandStaffPeople()
        {
            List<Employee> l = new List<Employee>();
            if (City.StandMode != Balance.City.ModeStaff) return l;
            for (int i = 0; i < City.StandStaff.Count; i++)
            {
                Employee e = State.Staff.Find(City.StandStaff[i]);
                if (e != null && !e.IsRelative && !l.Contains(e)) l.Add(e);
            }
            return l;
        }

        /// <summary>People who count towards the team limit on top of the restaurant's own (the stand staff, at most 2).</summary>
        public int StandStaffCount { get { return City.HasLease && City.StandMode == Balance.City.ModeStaff ? Math.Min(Balance.City.StandStaffMax, StandStaffPeople().Count) : 0; } }

        /// <summary>
        /// Keep the roster in step with the city block: who is at the stand (off the hour grid), and a stand whose people are all gone counts as closed.
        /// Called after every change and every morning and midnight.
        /// </summary>
        internal void SyncStand()
        {
            Roster st = State.Staff;
            if (City.HasLease && City.StandMode == Balance.City.ModeStaff)
            {
                List<Employee> people = StandStaffPeople();
                if (people.Count == 0)
                {
                    City.StandMode = Balance.City.ModeClosed;
                    City.StandStaff.Clear();
                    Events.RaiseNotice("Nobody is left to run the stand, so it is closed.");
                }
                else
                {
                    City.StandStaff.Clear();
                    for (int i = 0; i < people.Count; i++) City.StandStaff.Add(people[i].Id);
                }
            }
            for (int i = 0; i < st.People.Count; i++) st.People[i].AtStand = false;
            if (City.AtRestaurant && City.StandMode == Balance.City.ModeStaff)
            {
                List<Employee> people = StandStaffPeople();
                for (int i = 0; i < people.Count; i++) people[i].AtStand = true;
            }
            st.MarkTodayDirty();
            AfterScheduleChange();
        }

        // ---------- moving ----------

        /// <summary>Called when a new day starts, before the morning is set up: move in on the planned morning, or back to the stand after the lease.</summary>
        private void CityMorning()
        {
            CityState c = City;
            // MovesInDay is only set while you have not moved in (so a lease or lot signed where one ended the same midnight moves you in too, step 5.4)
            if (c.HasLease && c.MovesInDay > 0 && State.Day >= c.MovesInDay)
            {
                PlaceDef p = Catalog.Place(c.Rented);
                c.Here = p.Id;
                c.MovesInDay = 0;
                c.NightsRented = 0;
                State.Sites.Active.Clear();   // step 5.1: a new kitchen has no history
                ResetKnown();
                State.Broth.Empty();   // step 4.7: the old kitchen (and its pot) is left behind
                State.Furniture.EnterRestaurant(Balance.City.AreaPrefix + p.Id, State.Owned, c.LotPaid > 0 ? FloorPlan.Starter() : null);
                if (c.LotPaid <= 0 && State.Progress.OwnNights > 0) { FurnitureChanged(); FitNewItems(new HashSet<string>()); }   // step 5.4: a menu from your own building must fit
                Events.RaiseNotice("You moved into your restaurant in " + p.TheName + ".");
            }
            else if (!c.HasLease && c.AtRestaurant)
            {
                c.Here = Balance.City.CornerId;
                ResetKnown();
                State.Broth.Empty();   // step 4.7: the lease is over, the pot is poured away
                State.Furniture.LeaveRestaurant();
                Events.RaiseNotice("You are back at the stand.");
            }
            _undo.Clear(); _redo.Clear();
            SyncStand();
        }

        /// <summary>A new street does not know your hours: the night and morning bands start again.</summary>
        private void ResetKnown()
        {
            for (int i = 0; i < Catalog.Bands.Length; i++) State.Known[Catalog.Bands[i].Id] = Balance.Known.Start;
        }

        // ---------- midnight ----------

        /// <summary>
        /// Midnight, after the loan payment and before the staff growth: the stand's day goes into its history (when you ran it yourself),
        /// the stand earns by itself when staff run it, and rent is taken from the 8th night in the restaurant.
        /// </summary>
        private void CityMidnight()
        {
            CityState c = City;
            Ledger l = State.Ledger;
            Stats.StandLine = "";
            if (!c.AtRestaurant)
            {
                if (Stats.Served > 0) c.RecordStandDay(l.Sales - l.StockUsedCost);   // days with nobody served are skipped
                return;
            }
            RecordSiteDay();   // step 5.1: before the stand and the other restaurants add their money
            SyncStand();
            if (c.StandMode == Balance.City.ModeStaff)
            {
                List<Employee> staff = StandStaffPeople();
                if (staff.Count > 0)
                {
                    double share = staff.Count >= 2 ? Balance.City.StandTwoPeople : Balance.City.StandOnePerson;
                    bool bad = State.TodayEvent.Rain || State.TodayEvent.Snow || State.Weather.AnyRainToday;
                    double sales = Math.Max(0.0, Math.Round(c.Baseline * share * (bad ? Balance.City.StandBadWeather : 1.0) * (State.TodayEventId == Catalog.EventRoadWorks ? 1.0 : State.TodayEvent.GuestMultiplier), 2));   // step 4.5: road works only dig up your own street
                    State.Wallet.Add(sales);
                    l.StandIncome += sales;
                    Stats.StandSales = sales;
                    Stats.StandLine = "Stand (run by staff): +" + Dollars(sales) + " sales";
                    for (int i = 0; i < staff.Count; i++)
                    {
                        // 8 hours at the stand like a normal day: pay, XP and stress (they are off the restaurant's grid, so nothing else pays them)
                        Employee e = staff[i];
                        double pay = PayNow(e.Wage * Balance.City.StandHours);   // step 5B.1
                        State.Wallet.Spend(pay);
                        l.Wages += pay;
                        Stats.StandPay += pay;   // step 6.13
                        e.WorkedMinutes += Balance.City.StandHours * 60.0;
                        GainXp(e, 0, Balance.City.StandHours * GrowthRules.PersonalityXp(e.Personality) * Balance.Growth.XpPerHour);
                    }
                }
            }
            else Stats.StandLine = "Stand closed";
            SitesMidnight();   // step 5.1: the restaurants you are not in, in the order their leases were signed
            c.NightsRented++;
            if (c.LotPaid > 0)   // step 5.4: your own building costs upkeep, not rent, from the first night
            {
                State.Wallet.Spend(Balance.Lot.Upkeep);
                l.Upkeep += Balance.Lot.Upkeep;
            }
            else if (c.NightsRented >= Balance.City.RentFromNight)
            {
                double rent = RentNow(HerePlace.RentPerNight);   // step 5B.1
                State.Wallet.Spend(rent);
                l.Rent += rent;
            }
        }

        /// <summary>What the rent will be tonight (0 before the 8th night).</summary>
        public double RentTonight { get { return City.AtRestaurant && City.LotPaid <= 0 && City.NightsRented + 1 >= Balance.City.RentFromNight ? RentNow(HerePlace.RentPerNight) : 0.0; } }

        /// <summary>"Rent is taken every midnight from night 8" and the lease facts for the Your places card.</summary>
        public string RentRuleText(PlaceDef p)
        {
            if (OwnsPlace(p.Id)) return OwnedRuleText;   // step 5.4
            return "Rent " + Dollars(RentNow(p.RentPerNight)) + " every midnight from night " + Balance.City.RentFromNight + ".";
        }

        // ---------- the City window's numbers ----------

        /// <summary>Walkers at an hour in this neighbourhood, with the known bands at their start value, a quiet day and a weekday (the little chart on the map).</summary>
        public static double TrafficAt(PlaceDef p, double hour, bool weekend)
        {
            Dictionary<string, double> known = new Dictionary<string, double>();
            for (int i = 0; i < Catalog.Bands.Length; i++) known[Catalog.Bands[i].Id] = Balance.Known.Start;
            return Demand.Walkers(hour, p, known, Catalog.Event(Catalog.EventQuiet), weekend ? Balance.City.WeekendFirstDay + 1 : 1);
        }
    }
}
