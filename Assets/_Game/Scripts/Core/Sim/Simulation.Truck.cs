using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>One line of the Events table: an event on a day you could book.</summary>
    public sealed class TruckDate
    {
        public int Day;
        public TruckEventDef Event;
    }

    /// <summary>
    /// Step 4.1 the food truck (docs/specs/4.1-food-truck.md): buying, booking, setup, the trip morning and midnight.
    /// The day at the event is in <see cref="TruckDay"/>. Every action has a reason text that says why it is refused
    /// (null = allowed). A game with no truck runs none of this and rolls no extra dice.
    /// </summary>
    public sealed partial class Simulation
    {
        public static readonly string TruckLockedText = "Unlocks with Chapter " + Balance.Truck.ChaptersNeeded;

        public TruckState Truck { get { return State.Truck; } }
        /// <summary>Today's trip (null on a day without one; after midnight it stays, marked Finished, until the next morning).</summary>
        public TruckDay TruckToday { get; private set; }
        /// <summary>The truck is away at an event right now.</summary>
        public bool TruckOut { get { return TruckToday != null && !TruckToday.Finished; } }
        public bool TruckUnlocked { get { return State.UnlockChapters >= Balance.Truck.ChaptersNeeded; } }

        private TruckBooking _truckPlan;
        private TruckReport _truckReport;

        // ---------- buying and selling ----------

        private static double TruckListPrice(string model) { return model == Balance.Truck.New ? Balance.Truck.PriceNew : Balance.Truck.PriceUsed; }

        /// <summary>What selling your truck gives back (0 without one).</summary>
        public double TruckResale { get { return Truck.Owned ? TruckListPrice(Truck.Model) * Balance.Truck.SellBackFactor : 0.0; } }

        /// <summary>What buying this model costs now: a new truck takes the used one in part exchange.</summary>
        public double TruckPrice(string model)
        {
            return TruckListPrice(model) - (model == Balance.Truck.New && Truck.Model == Balance.Truck.Used ? TruckResale : 0.0);
        }

        public string TruckPriceText(string model)
        {
            double price = TruckPrice(model), list = TruckListPrice(model);
            return price < list ? Dollars(price) + " (" + Dollars(list) + " \u2212 " + Dollars(list - price) + " for your used truck)" : Dollars(price);
        }

        public string TruckBuyReason(string model)
        {
            if (Phase == DayPhase.GameOver) return "The bank has closed the stand.";
            if (model != Balance.Truck.Used && model != Balance.Truck.New) return "Unknown truck.";
            if (!TruckUnlocked) return "Finish Chapter " + Balance.Truck.ChaptersNeeded + " first.";
            if (Truck.Model == model) return "You already have this truck.";
            if (Truck.IsNew) return "You already have the new truck.";
            if (TruckOut) return "The truck is out today.";
            if (CashNotCountingLoans < TruckPrice(model) - 1e-9) return "You need " + Dollars(TruckPrice(model)) + " not counting loans.";
            return null;
        }

        public bool TruckBuy(string model)
        {
            if (TruckBuyReason(model) != null) return false;
            double price = TruckPrice(model);
            State.Wallet.Spend(price);
            State.Ledger.Equipment += price;
            Truck.Model = model;
            Events.RaiseNotice("You bought the " + model + " food truck.");
            return true;
        }

        public string TruckSellReason()
        {
            if (Phase == DayPhase.GameOver) return "The bank has closed the stand.";
            if (!Truck.Owned) return "You have no truck.";
            if (TruckOut) return "The truck is out today.";
            return null;
        }

        public bool TruckSell()
        {
            if (TruckSellReason() != null) return false;
            double back = TruckResale;
            State.Wallet.Add(back);
            State.Ledger.TruckSold += back;
            Truck.Model = "";
            int dropped = Truck.Bookings.Count;
            Truck.Bookings.Clear();
            Events.RaiseNotice("You sold the food truck for " + Dollars(back) + "." + (dropped > 0 ? " Your " + dropped + (dropped == 1 ? " booking is" : " bookings are") + " dropped." : ""));
            return true;
        }

        // ---------- events and bookings ----------

        /// <summary>Every event date from tomorrow to two weeks ahead, soonest first.</summary>
        public List<TruckDate> TruckUpcoming()
        {
            List<TruckDate> l = new List<TruckDate>();
            for (int d = State.Day + 1; d <= State.Day + Balance.Truck.BookAheadMax; d++)
                for (int i = 0; i < TruckEvents.All.Length; i++)
                    if (TruckEvents.All[i].IsOn(d)) l.Add(new TruckDate { Day = d, Event = TruckEvents.All[i] });
            for (int d = State.Day + 1; d <= State.Day + Balance.Truck.BookAheadMax; d++)
                if (TruckDayOn(d)) l.Insert(l.FindLastIndex(x => x.Day <= d) + 1, new TruckDate { Day = d, Event = TruckEvents.TruckDay });   // step 8.4
            return l;
        }

        public string TruckBookReason(int day, string eventId)
        {
            if (Phase == DayPhase.GameOver) return "The bank has closed the stand.";
            if (!Truck.Owned) return "Buy a truck first.";
            if (CityHere != Balance.World.Home) return "The truck is at home. Go back there to book.";   // step 9.2
            TruckEventDef ev = TruckEvents.Get(eventId);
            if (ev == null || !ev.IsOn(day) || (ev == TruckEvents.TruckDay && !TruckDayOn(day))) return "That event is not on that day.";
            if (day <= State.Day) return "Book at least a day ahead.";
            if (day > State.Day + Balance.Truck.BookAheadMax) return "Only two weeks ahead.";
            TruckBooking b = Truck.BookingOn(day);
            if (b != null) return "You already go to " + TruckEvents.Get(b.EventId).Name + " that day.";
            return null;
        }

        public bool TruckBook(int day, string eventId)
        {
            if (TruckBookReason(day, eventId) != null) return false;
            Truck.Bookings.Add(new TruckBooking { Day = day, EventId = eventId });
            Truck.Bookings.Sort((a, b) => a.Day.CompareTo(b.Day));
            return true;
        }

        public string TruckCancelReason(int day)
        {
            if (Truck.BookingOn(day) == null) return "Nothing is booked that day.";
            if (day <= State.Day) return "It is too late to cancel.";
            return null;
        }

        public bool TruckCancel(int day)
        {
            if (TruckCancelReason(day) != null) return false;
            Truck.Bookings.Remove(Truck.BookingOn(day));
            return true;
        }

        /// <summary>Why the event's needs are not met right now (null = they are). Checked again the morning of the trip.</summary>
        public string TruckNeedProblem(TruckEventDef ev)
        {
            if (ev.NeedReputation > 0 && State.Reputation < ev.NeedReputation - 1e-9)
                return "Needs reputation " + ev.NeedReputation.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " (you have " + State.Reputation.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + ").";
            if (ev.NeedGradeA && HealthGrade.Length > 0 && HealthGrade != "A") return "Needs health grade A (you have " + HealthGrade + ").";
            return null;
        }

        // ---------- the setup ----------

        /// <summary>Why this item cannot go on the truck's menu now (null = it can, or it is on it).</summary>
        public string TruckMenuReason(string itemId)
        {
            if (Phase == DayPhase.GameOver) return "The bank has closed the stand.";
            if (!Truck.Owned) return "Buy a truck first.";
            MenuItemDef d = Catalog.Item(itemId);
            if (d == null || d.RestaurantOnly) return "Only stand food goes on the truck.";
            if (Truck.Menu.Contains(itemId)) return null;
            if (!Catalog.InSeason(d.OnlyIn, Season)) return "Not in season.";
            if (!OwnsItem(itemId)) return "Buy the recipe first.";
            bool drink = TruckState.IsDrinkItem(itemId);
            if (drink ? Truck.MenuDrinks >= Balance.Truck.DrinkMenu : Truck.MenuFood >= Truck.FoodSlots)
                return "The " + Truck.Model + " truck takes " + Truck.FoodSlots + " food and " + Balance.Truck.DrinkMenu + " drinks.";
            return null;
        }

        public bool TruckSetMenu(string itemId, bool on)
        {
            if (!on)
            {
                if (!Truck.Menu.Remove(itemId)) return false;
                Truck.Load.Remove(itemId);
                return true;
            }
            if (TruckMenuReason(itemId) != null) return false;
            if (!Truck.Menu.Contains(itemId)) Truck.Menu.Add(itemId);
            return true;
        }

        /// <summary>Set the portions to take of a menu item (kept within the truck's capacity).</summary>
        public void TruckSetLoad(string itemId, int portions)
        {
            if (!Truck.Menu.Contains(itemId)) return;
            int room = Truck.Capacity - (Truck.LoadTotal - Truck.LoadOf(itemId));
            int n = Math.Max(0, Math.Min(portions, room));
            if (n == 0) Truck.Load.Remove(itemId); else Truck.Load[itemId] = n;
        }

        /// <summary>Split the whole capacity over the menu; a food item gets twice a drink's share.</summary>
        public void TruckFillEvenly()
        {
            Truck.Load.Clear();
            if (Truck.Menu.Count == 0) return;
            int weights = Truck.MenuFood * Balance.Truck.FoodShare + Truck.MenuDrinks * Balance.Truck.DrinkShare;
            int used = 0;
            for (int i = 0; i < Truck.Menu.Count; i++)
            {
                int n = Truck.Capacity * (TruckState.IsDrinkItem(Truck.Menu[i]) ? Balance.Truck.DrinkShare : Balance.Truck.FoodShare) / weights;
                Truck.Load[Truck.Menu[i]] = n;
                used += n;
            }
            for (int i = 0; used < Truck.Capacity; i = (i + 1) % Truck.Menu.Count) { Truck.Load[Truck.Menu[i]]++; used++; }
        }

        public void TruckSetLevel(double level)
        {
            Truck.Level = Math.Round(Math.Max(Balance.Truck.LevelMin, Math.Min(Balance.Truck.LevelMax, level)), 1);
        }

        /// <summary>The truck's price of an item: your home price times the price level, on the $0.25 grid.</summary>
        public double TruckItemPrice(string itemId)
        {
            double p = Math.Floor(State.Prices.Get(itemId) * Truck.Level / Balance.Truck.PriceRound + 0.5) * Balance.Truck.PriceRound;
            return Rules.MaxPrice > 0 ? Math.Min(Rules.MaxPrice, p) : p;   // step 7.3
        }

        private bool RunsStand(Employee e)
        {
            return e.AtStand || (City.HasLease && City.StandMode == Balance.City.ModeStaff && City.StandStaff.Contains(e.Id));
        }

        /// <summary>Why this person cannot be in the truck's crew (null = they can, or they are in it).</summary>
        public string TruckCrewPersonReason(string empId)
        {
            if (TruckToday != null && Phase == DayPhase.Open) return "The truck is out today.";
            Employee e = State.Staff.Find(empId);
            if (e == null) return "Unknown person.";
            if (e.IsRelative) return "Your relative stays with you.";
            if (e.IsTemp) return TempOnlyText;   // step 5.2
            if (RunsStand(e)) return e.Name + " runs the stand.";
            if (e.Id == State.Trips.Who) return e.Name + " is booked for a trip.";   // step 11.3
            if (e.SiteId.Length > 0) return e.Name + " works at " + Catalog.PlaceName(e.SiteId) + ".";   // step 5.1
            if (e.MovesTo.Length > 0 && !Truck.Crew.Contains(empId)) return e.Name + " already moves tonight.";
            if (!Truck.Crew.Contains(empId) && TruckCrewPeople().Count >= Balance.Truck.CrewMax) return "Pick 2 or 3 people.";
            return null;
        }

        public bool TruckSetCrew(string empId, bool on)
        {
            if (TruckToday != null && Phase == DayPhase.Open) return false;   // review fix: the crew is fixed while the trip day runs
            if (!on) return Truck.Crew.Remove(empId);
            if (Phase == DayPhase.GameOver || TruckCrewPersonReason(empId) != null) return false;
            Truck.Crew.RemoveAll(id => State.Staff.Find(id) == null);
            if (!Truck.Crew.Contains(empId)) Truck.Crew.Add(empId);
            return true;
        }

        /// <summary>The crew people who are still in the team.</summary>
        public List<Employee> TruckCrewPeople()
        {
            List<Employee> l = new List<Employee>();
            for (int i = 0; i < Truck.Crew.Count; i++)
            {
                Employee e = State.Staff.Find(Truck.Crew[i]);
                if (e != null && !e.IsRelative && !l.Contains(e)) l.Add(e);
            }
            return l;
        }

        /// <summary>What is wrong with the chosen crew (null = nothing). Rest days are only known on the morning.</summary>
        public string TruckCrewReason()
        {
            List<Employee> crew = TruckCrewPeople();
            if (crew.Count < Balance.Truck.CrewMin || crew.Count > Balance.Truck.CrewMax) return "Pick 2 or 3 people.";
            for (int i = 0; i < crew.Count; i++) if (RunsStand(crew[i])) return crew[i].Name + " runs the stand.";
            for (int i = 0; i < crew.Count; i++) if (crew[i].SiteId.Length > 0) return crew[i].Name + " works at " + Catalog.PlaceName(crew[i].SiteId) + ".";   // step 5.1
            if (TruckLead(crew) == null) return "Someone in the crew must be a Shift lead or higher.";
            return null;
        }

        private static Employee TruckLead(List<Employee> crew)
        {
            for (int i = 0; i < crew.Count; i++) if (crew[i].Title.Length > 0) return crew[i];
            return null;
        }

        /// <summary>Crew pay for one trip to this event.</summary>
        public double TruckCrewPay(TruckEventDef ev)
        {
            double sum = 0;
            List<Employee> crew = TruckCrewPeople();
            for (int i = 0; i < crew.Count; i++) sum += crew[i].Wage * (ev.Hours + Balance.Truck.CrewSetupHours);
            return PayNow(sum);   // step 5B.1
        }

        // ---------- the trip morning ----------

        private bool TruckCanSell(string itemId)
        {
            MenuItemDef d = Catalog.Item(itemId);
            return d != null && !d.RestaurantOnly && OwnsItem(itemId) && Catalog.InSeason(d.OnlyIn, Season);
        }

        /// <summary>Portions of this item that would be loaded this morning.</summary>
        private int TruckLoadable(string itemId)
        {
            if (!TruckCanSell(itemId)) return 0;
            int n = Math.Min(Truck.LoadOf(itemId), State.Stock.Qty(itemId));
            if (itemId == Catalog.HerbFries) n = Math.Min(n, State.Stock.Qty(Catalog.Fries));
            return n;
        }

        private string TruckStaysHomeReason(TruckEventDef ev)
        {
            if (!Truck.Owned) return "you have no truck";
            if (CityHere != Balance.World.Home) return "you are in " + World.Name(CityHere);   // step 9.2
            if (!ev.IsOn(State.Day)) return "the event is not on today";
            List<Employee> crew = TruckCrewPeople();
            string r = null;
            for (int i = 0; i < crew.Count && r == null; i++) if (crew[i].Resting) r = crew[i].Name + (crew[i].RestToday == 6 ? " is away on a trip." : " is resting today.");
            r = r ?? TruckCrewReason() ?? TruckNeedProblem(ev);
            if (r != null) return r;
            if (State.Wallet.Cash < ev.Fee + Balance.Truck.Upkeep - 1e-9) return "you cannot pay the " + Dollars(ev.Fee + Balance.Truck.Upkeep) + " fee and fuel";
            for (int i = 0; i < Truck.Menu.Count; i++) if (TruckLoadable(Truck.Menu[i]) > 0) return null;
            return "there is nothing on the menu in stock to load";
        }

        /// <summary>Before the opening time is worked out: decide whether the truck goes, and take its crew off today's grid.</summary>
        private void TruckPlanMorning()
        {
            TruckToday = null;
            _truckPlan = null;
            _truckReport = null;
            ClearTruckCrewFlags();
            State.Truck.Buzz.RemoveAll(b => b.UntilDay < State.Day);
            State.Truck.Bookings.RemoveAll(b => b.Day < State.Day);
            TruckBooking booking = State.Truck.BookingOn(State.Day);
            if (booking == null) return;
            string why = TruckStaysHomeReason(TruckEvents.Get(booking.EventId));
            if (why != null)
            {
                State.Truck.Bookings.Remove(booking);
                Events.RaiseNotice("The truck stays home today: " + why.TrimEnd('.') + ".");
                return;
            }
            _truckPlan = booking;
            List<Employee> crew = TruckCrewPeople();
            for (int i = 0; i < crew.Count; i++) crew[i].OnTruck = true;
            State.Staff.MarkTodayDirty();
        }

        private void ClearTruckCrewFlags()
        {
            bool any = false;
            for (int i = 0; i < State.Staff.People.Count; i++)
                if (State.Staff.People[i].OnTruck) { State.Staff.People[i].OnTruck = false; any = true; }
            if (any) State.Staff.MarkTodayDirty();
        }

        /// <summary>After the save snapshot: pay the fee and fuel, move the food onto the truck and drive off.</summary>
        private void TruckLeaveMorning()
        {
            if (_truckPlan == null) return;
            TruckEventDef ev = TruckEvents.Get(_truckPlan.EventId);
            TruckDay t = new TruckDay
            {
                Event = ev, Day = State.Day, IsNew = Truck.IsNew, Fee = ev.Fee, Upkeep = Balance.Truck.Upkeep, CrewPay = TruckCrewPay(ev),
                Mood = !State.Staff.MoodOff, Reputation = State.Reputation, Rain = State.TodayEvent.Rain, Snow = State.TodayEvent.Snow, HeatWave = State.TodayEvent.HeatWave
            };
            unchecked { t.Rng = new Rng(_tasteSeed ^ ((uint)State.Day * 0x9E3779B1u) ^ 0x7C4A9F13u); }
            t.CrewList.AddRange(TruckCrewPeople());
            t.Lead = TruckLead(t.CrewList);

            State.Wallet.Spend(t.Fee + t.Upkeep);
            State.Ledger.TruckCosts += t.Fee + t.Upkeep;

            for (int i = 0; i < Truck.Menu.Count; i++)
            {
                string id = Truck.Menu[i];
                int n = TruckLoadable(id);
                if (n <= 0) continue;
                t.MenuList.Add(id);
                t.Prices[id] = TruckItemPrice(id);
                State.Stock.MoveTo(t.Stock, id, n);
                if (id == Catalog.HerbFries) State.Stock.MoveTo(t.Stock, Catalog.Fries, n);
                t.Loaded += n;
            }
            TruckToday = t;
            TruckRivals(t);   // step 4.4: does Tina turn up, does the festival critic visit
            Events.RaiseNotice("The food truck left for the " + ev.Name + " (" + ev.HoursText + ") with " + t.Loaded + " portions.");
        }

        /// <summary>Step 4.4: own dice (seed + day), so the truck's own dice are untouched.</summary>
        private void TruckRivals(TruckDay t)
        {
            unchecked
            {
                Rng rng = new Rng(_tasteSeed ^ ((uint)State.Day * 0x85EBCA77u) ^ 0x5BE0CD19u);
                t.TinaHere = rng.Chance(Balance.StreetRival.EventChance) && Rules.Rival;
                t.CriticToday = rng.Chance(Balance.StreetCritic.FestivalChance);
            }
            if (t.Event == TruckEvents.TruckDay) t.TinaHere = Rules.Rival;   // step 8.4: it is her day too
            if (!t.TinaHere) return;
            StreetRival tina = State.StreetRivals.Get(Catalog.RivalTina);
            tina.Known = true;
            t.TinaLevel = tina.Level;
            t.TinaAppeal = tina.Appeal;
            Events.RaiseNotice(tina.Def.Shop + " parked next to your truck today.");
        }

        // ---------- the day ----------

        private void TickTruck()
        {
            if (!TruckOut) return;
            RunTruck(State.Clock.Minute);
            if (State.Clock.Minute >= TruckToday.CloseMinute) PayTruckCrew();
        }

        /// <summary>Play the truck up to this minute; what it takes in goes to the till at once.</summary>
        private void RunTruck(double minute)
        {
            TruckDay t = TruckToday;
            double before = t.Sales;
            t.RunTo(minute);
            double paid = t.Sales - before;
            if (paid <= 0) return;
            State.Wallet.Add(paid);
            State.Ledger.TruckSales += paid;
        }

        private void PayTruckCrew()
        {
            TruckDay t = TruckToday;
            if (t.CrewPaid) return;
            t.CrewPaid = true;
            double hours = t.Event.Hours + Balance.Truck.CrewSetupHours;
            for (int i = 0; i < t.CrewList.Count; i++)
            {
                Employee e = t.CrewList[i];
                double pay = PayNow(e.Wage * hours);   // step 5B.1
                State.Wallet.Spend(pay);
                State.Ledger.TruckWages += pay;
                e.WorkedMinutes += hours * 60.0;
                GainXp(e, 0, hours * GrowthRules.PersonalityXp(e.Personality) * Balance.Growth.XpPerHour);
            }
        }

        // ---------- midnight ----------

        private void TruckMidnight()
        {
            _truckReport = null;
            if (!TruckOut) return;
            TruckDay t = TruckToday;
            RunTruck(Balance.Time.MidnightMinute);
            PayTruckCrew();
            t.SendEveryoneHome();

            TruckReport r = new TruckReport
            {
                EventName = t.Event.Name, Served = t.Served, Sales = t.Sales, Fee = t.Fee, Upkeep = t.Upkeep, CrewPay = t.CrewPay, FoodCost = t.FoodCost,
                Profit = t.Profit, Stars = t.Stars, LeftInLine = t.LeftInLine, LineTooLong = t.LineTooLong, SoldOut = t.SoldOut, Loaded = t.Loaded
            };
            BringLeftoversHome(t, r);
            if (t.Served >= Balance.Truck.BuzzGuests && t.Stars >= Balance.Truck.BuzzStars - 1e-9)
            {
                State.Truck.Buzz.Add(new TruckBuzz { UntilDay = State.Day + Balance.Truck.BuzzDays, Pct = Balance.Truck.BuzzPct });
                r.BuzzLine = "People are talking: +" + (int)Math.Round(100 * State.Truck.BuzzOn(State.Day + 1)) + "% guests at your place for " + Balance.Truck.BuzzDays + " days.";
            }
            State.Truck.History.Add(new TruckTrip { Day = State.Day, EventId = t.Event.Id, Served = t.Served, Sales = t.Sales, Profit = t.Profit, Stars = t.Stars });
            while (State.Truck.History.Count > Balance.Truck.HistoryMax) State.Truck.History.RemoveAt(0);
            State.Progress.TruckDayDone(t.Served, t.Stars);   // step 4.2 goals
            State.Truck.Bookings.RemoveAll(b => b.Day <= State.Day);
            r.Line = "Food truck at the " + t.Event.Name + ": " + t.Served + " served, " + Dollars(t.Sales) + " sales, " + Dollars(t.Profit) + " profit (fee " + Dollars(t.Fee)
                + ", fuel " + Dollars(t.Upkeep) + ", crew " + Dollars(t.CrewPay) + ", food " + Dollars(t.FoodCost) + "), "
                + (t.Served > 0 ? t.Stars.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " stars." : "no ratings.");
            t.Finished = true;
            State.Ledger.TruckFoodCost += t.FoodCost;
            _truckReport = r;
        }

        /// <summary>Put what did not sell back on the shelves. The used truck has no fridge: every batch loses a night.</summary>
        private void BringLeftoversHome(TruckDay t, TruckReport r)
        {
            List<string> ids = new List<string>(t.MenuList);
            if (ids.Contains(Catalog.HerbFries) && !ids.Contains(Catalog.Fries)) ids.Add(Catalog.Fries);
            List<string> back = new List<string>(), spoiled = new List<string>();
            for (int i = 0; i < ids.Count; i++)
            {
                List<Batch> batches = t.Stock.Batches(ids[i]);
                int kept = 0, lost = 0;
                for (int b = 0; b < batches.Count; b++)
                {
                    Batch x = batches[b];
                    int nights = x.Nights - (t.IsNew ? 0 : Balance.Truck.UsedSpoilNights);
                    if (nights <= 0) { lost += x.Qty; continue; }
                    State.Stock.PutBack(ids[i], new Batch { Qty = x.Qty, Quality = x.Quality, Cost = x.Cost, Nights = nights });
                    kept += x.Qty;
                }
                batches.Clear();
                if (kept > 0) back.Add(kept + " " + Catalog.PluralName(ids[i]));
                if (lost > 0) spoiled.Add(lost + " " + Catalog.PluralName(ids[i]));
                r.CameBack += kept;
                r.Spoiled += lost;
            }
            if (back.Count > 0) r.CameBackLine = "Came back: " + string.Join(", ", back.ToArray()) + ".";
            if (spoiled.Count > 0) r.SpoiledLine = string.Join(", ", spoiled.ToArray()) + " spoiled on the truck.";
        }
    }
}
