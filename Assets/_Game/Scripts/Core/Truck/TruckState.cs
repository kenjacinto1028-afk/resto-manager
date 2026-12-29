using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>One booked event day.</summary>
    public sealed class TruckBooking
    {
        public int Day;
        public string EventId;
    }

    /// <summary>Word of mouth from a good trip: +pct guests at your venue up to and including UntilDay.</summary>
    public sealed class TruckBuzz
    {
        public int UntilDay;
        public double Pct;
    }

    /// <summary>One finished trip, for the Trips table.</summary>
    public sealed class TruckTrip
    {
        public int Day;
        public string EventId;
        public int Served;
        public double Sales;
        public double Profit;
        public double Stars;
    }

    /// <summary>The food truck you own and how it is set up (step 4.1). The truck's day itself is never saved.</summary>
    public sealed class TruckState
    {
        public string Model = "";                  // "", "used" or "new"
        public readonly List<string> Menu = new List<string>();
        public readonly Dictionary<string, int> Load = new Dictionary<string, int>();
        public readonly List<string> Crew = new List<string>();
        public double Level = Balance.Truck.LevelDefault;
        public readonly List<TruckBooking> Bookings = new List<TruckBooking>();
        public readonly List<TruckBuzz> Buzz = new List<TruckBuzz>();
        public readonly List<TruckTrip> History = new List<TruckTrip>();   // oldest first

        public bool Owned { get { return Model.Length > 0; } }
        public bool IsNew { get { return Model == Balance.Truck.New; } }
        public int Capacity { get { return IsNew ? Balance.Truck.CarryNew : Balance.Truck.CarryUsed; } }
        public int FoodSlots { get { return IsNew ? Balance.Truck.FoodMenuNew : Balance.Truck.FoodMenuUsed; } }

        public static bool IsDrinkItem(string id)
        {
            MenuItemDef d = Catalog.Item(id);
            return d != null && d.Kind == "drink";
        }

        public int MenuFood { get { int n = 0; for (int i = 0; i < Menu.Count; i++) if (!IsDrinkItem(Menu[i])) n++; return n; } }
        public int MenuDrinks { get { return Menu.Count - MenuFood; } }

        public int LoadOf(string itemId) { int n; return Load.TryGetValue(itemId, out n) ? n : 0; }
        public int LoadTotal { get { int n = 0; foreach (KeyValuePair<string, int> kv in Load) n += kv.Value; return n; } }

        public TruckBooking BookingOn(int day)
        {
            for (int i = 0; i < Bookings.Count; i++) if (Bookings[i].Day == day) return Bookings[i];
            return null;
        }

        /// <summary>The extra share of guests at your venue today from earlier good trips (0 to the cap).</summary>
        public double BuzzOn(int day)
        {
            double p = 0;
            for (int i = 0; i < Buzz.Count; i++) if (day <= Buzz[i].UntilDay) p += Buzz[i].Pct;
            return Math.Min(Balance.Truck.BuzzCap, p);
        }

        internal void Save(SaveState s)
        {
            if (!Owned && Bookings.Count == 0 && Buzz.Count == 0 && History.Count == 0) { s.Truck = null; return; }
            TruckSave o = new TruckSave { Model = Model, Level = Level };
            o.Menu.AddRange(Menu);
            foreach (KeyValuePair<string, int> kv in Load) o.Load[kv.Key] = kv.Value;
            o.Crew.AddRange(Crew);
            for (int i = 0; i < Bookings.Count; i++) o.Bookings.Add(new TruckBookingSave { Day = Bookings[i].Day, Event = Bookings[i].EventId });
            for (int i = 0; i < Buzz.Count; i++) o.Buzz.Add(new TruckBuzzSave { UntilDay = Buzz[i].UntilDay, Pct = Buzz[i].Pct });
            for (int i = 0; i < History.Count; i++)
            {
                TruckTrip t = History[i];
                o.History.Add(new TruckTripSave { Day = t.Day, Event = t.EventId, Served = t.Served, Sales = t.Sales, Profit = t.Profit, Stars = t.Stars });
            }
            s.Truck = o;
        }

        private static double Number(double v) { return double.IsNaN(v) || double.IsInfinity(v) ? 0.0 : v; }

        /// <summary>Restore from a save (call after the staff are loaded). Silly values are clamped or dropped.</summary>
        internal void Restore(SaveState s, Roster staff, int day)
        {
            Model = ""; Menu.Clear(); Load.Clear(); Crew.Clear(); Level = Balance.Truck.LevelDefault;
            Bookings.Clear(); Buzz.Clear(); History.Clear();
            TruckSave o = s.Truck;
            if (o == null) return;
            Model = o.Model == Balance.Truck.Used || o.Model == Balance.Truck.New ? o.Model : "";
            for (int i = 0; o.Menu != null && i < o.Menu.Count; i++)
            {
                MenuItemDef d = Catalog.Item(o.Menu[i]);
                if (d == null || d.RestaurantOnly || Menu.Contains(d.Id)) continue;
                if (IsDrinkItem(d.Id) ? MenuDrinks >= Balance.Truck.DrinkMenu : MenuFood >= FoodSlots) continue;
                Menu.Add(d.Id);
            }
            if (o.Load != null)
                for (int i = 0; i < Menu.Count; i++)
                {
                    int n;
                    if (o.Load.TryGetValue(Menu[i], out n) && n > 0) Load[Menu[i]] = Math.Min(n, Balance.Truck.CarryNew * 10);
                }
            int total = LoadTotal;
            if (total > Capacity)   // scale the whole load down
                for (int i = 0; i < Menu.Count; i++)
                    if (Load.ContainsKey(Menu[i])) Load[Menu[i]] = (int)((long)Load[Menu[i]] * Capacity / total);
            for (int i = 0; o.Crew != null && i < o.Crew.Count && Crew.Count < Balance.Truck.CrewMax; i++)
            {
                Employee e = staff.Find(o.Crew[i]);
                if (e != null && !e.IsRelative && !Crew.Contains(e.Id)) Crew.Add(e.Id);
            }
            double lv = double.IsNaN(o.Level) ? Balance.Truck.LevelDefault : o.Level;
            Level = Math.Round(Math.Max(Balance.Truck.LevelMin, Math.Min(Balance.Truck.LevelMax, lv)), 1);
            for (int i = 0; Owned && o.Bookings != null && i < o.Bookings.Count; i++)
            {
                TruckBookingSave b = o.Bookings[i];
                if (b == null) continue;
                TruckEventDef ev = TruckEvents.Get(b.Event);
                if (ev == null || b.Day < day || b.Day > day + Balance.Truck.BookAheadMax || !ev.IsOn(b.Day) || BookingOn(b.Day) != null) continue;
                Bookings.Add(new TruckBooking { Day = b.Day, EventId = ev.Id });
            }
            Bookings.Sort((a, b) => a.Day.CompareTo(b.Day));
            for (int i = 0; o.Buzz != null && i < o.Buzz.Count; i++)
            {
                TruckBuzzSave b = o.Buzz[i];
                if (b == null || b.UntilDay < day || b.UntilDay > day + Balance.Truck.BuzzDays) continue;
                double p = Math.Max(0.0, Math.Min(Balance.Truck.BuzzCap, Number(b.Pct)));
                if (p > 0) Buzz.Add(new TruckBuzz { UntilDay = b.UntilDay, Pct = p });
            }
            for (int i = 0; o.History != null && i < o.History.Count; i++)
            {
                TruckTripSave t = o.History[i];
                if (t == null || TruckEvents.Get(t.Event) == null) continue;
                History.Add(new TruckTrip { Day = t.Day, EventId = t.Event, Served = Math.Max(0, t.Served), Sales = Number(t.Sales), Profit = Number(t.Profit), Stars = Number(t.Stars) });
            }
            while (History.Count > Balance.Truck.HistoryMax) History.RemoveAt(0);
        }
    }
}
