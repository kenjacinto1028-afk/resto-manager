using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>One kind of change a street can go through (step 4.6). The numbers multiply the street's own.</summary>
    public sealed class ChangeDef
    {
        public string Id, Name, Effect, Text;
        public bool Good;
        public string[] Streets;          // rented streets it fits
        public int Days;                  // fixed length, or 0 = 1 to 3 seasons
        public int MaxSeasons = Balance.StreetChange.MaxSeasons;
        public double Traffic = 1.0, Lunch = 1.0, Evening = 1.0, Late = 1.0, Night = 1.0, AfterBars = 1.0, Weekend = 1.0;

        public PlaceDef ApplyTo(PlaceDef p)
        {
            PlaceDef c = p.Copy();
            c.Traffic *= Traffic; c.Lunch *= Lunch; c.Evening *= Evening; c.Late *= Late; c.Night *= Night; c.AfterBars *= AfterBars; c.Weekend *= Weekend;
            return c;
        }
    }

    /// <summary>A change on one street, planned or running, from and until both included.</summary>
    public sealed class StreetChange
    {
        public ChangeDef Def { get; internal set; }
        public string Street { get; internal set; }
        public int From { get; internal set; }
        public int Until { get; internal set; }

        public bool Running(int day) { return day >= From && day <= Until; }

        private PlaceDef _place, _quietRoad;

        /// <summary>The street with this change on it. Worked out once: this is asked for every time somebody walks by.</summary>
        internal PlaceDef Place(bool roadEventToday)
        {
            if (_place == null)
            {
                PlaceDef p = Catalog.Place(Street);
                _place = Def.ApplyTo(p);
                _place.RentPerNight = Simulation.ChangedRent(p, Def);
            }
            if (!roadEventToday || Def.Id != StreetChangeBook.RoadDugUp) return _place;
            if (_quietRoad == null)   // the 4.5 road works event already digs up this street: the two never add up
            {
                _quietRoad = _place.Copy();
                _quietRoad.Traffic = Catalog.Place(Street).Traffic;
            }
            return _quietRoad;
        }
    }

    /// <summary>All street changes of a game, saved in the optional "streetChanges" block.</summary>
    public sealed class StreetChangeBook
    {
        public const string RoadDugUp = "road_dug_up";

        private static readonly string[] Rented = { "office", "lowrent", "nightlife", "park", "station", "theatre", "oldtown", "campus", "quay", "stadium", "suburbs" };   // step 9.1: new streets go to the end

        /// <summary>Good ones first; never reorder (the dice pick by position).</summary>
        public static readonly ChangeDef[] Defs =
        {
            new ChangeDef { Id = "new_office", Name = "New office", Good = true, Lunch = 1.3, Effect = "Lunch crowd x1.3", Text = "A new office is moving in and its people will want lunch.", Streets = new[] { "office", "lowrent", "station", "theatre" } },
            new ChangeDef { Id = "park_reopens", Name = "Park reopens", Good = true, Weekend = 1.2, Effect = "Weekends x1.2", Text = "The little park nearby is opening its gates again.", Streets = new[] { "park", "lowrent", "theatre", "suburbs" } },
            new ChangeDef { Id = "tram_stop", Name = "New tram stop", Good = true, Traffic = 1.1, Effect = "All walkers x1.1", Text = "Trams will stop right around the corner.", Streets = Rented },
            new ChangeDef { Id = "new_cinema", Name = "New cinema", Good = true, Evening = 1.25, Late = 1.25, Effect = "Evening and late x1.25", Text = "A cinema is opening its doors.", Streets = new[] { "nightlife", "park", "office", "theatre", "oldtown", "suburbs" } },
            new ChangeDef { Id = "bar_closes", Name = "Bar closes", Late = 0.7, Night = 0.7, AfterBars = 0.7, Effect = "Late night x0.7", Text = "A popular bar is shutting its doors for now.", Streets = new[] { "nightlife", "lowrent" } },
            new ChangeDef { Id = "office_moves", Name = "Office moves out", Lunch = 0.8, Effect = "Lunch crowd x0.8", Text = "A big office is moving across town.", Streets = new[] { "office", "station" } },
            new ChangeDef { Id = "playground_shut", Name = "Playground shut for repairs", Weekend = 0.85, MaxSeasons = 1, Effect = "Weekends x0.85", Text = "The playground is closed for repairs.", Streets = new[] { "park" } },
            new ChangeDef { Id = RoadDugUp, Name = "Main road dug up", Traffic = 0.7, Days = Balance.StreetChange.RoadDays, Effect = "All walkers x0.7", Text = "The main road will be dug up for a week.", Streets = Rented }
        };

        public static ChangeDef Def(string id)
        {
            for (int i = 0; i < Defs.Length; i++) if (Defs[i].Id == id) return Defs[i];
            return null;
        }

        public readonly List<StreetChange> All = new List<StreetChange>();

        /// <summary>The change running on a street on this day, or null.</summary>
        public StreetChange Running(string street, int day)
        {
            for (int i = 0; i < All.Count; i++) if (All[i].Street == street && All[i].Running(day)) return All[i];
            return null;
        }

        /// <summary>The change planned for a street after this day, or null.</summary>
        public StreetChange Coming(string street, int day)
        {
            for (int i = 0; i < All.Count; i++) if (All[i].Street == street && All[i].From > day) return All[i];
            return null;
        }

        /// <summary>Is there nothing on this street in these days (both included)?</summary>
        public bool Free(string street, int from, int until)
        {
            for (int i = 0; i < All.Count; i++) if (All[i].Street == street && All[i].From <= until && All[i].Until >= from) return false;
            return true;
        }

        internal void Save(SaveState s)
        {
            if (All.Count == 0) { s.StreetChanges = null; return; }
            List<StreetChangeSave> list = new List<StreetChangeSave>();
            for (int i = 0; i < All.Count; i++) list.Add(new StreetChangeSave { Id = All[i].Def.Id, Street = All[i].Street, From = All[i].From, Until = All[i].Until });
            s.StreetChanges = list;
        }

        /// <summary>Restore from a save: unknown, finished, ill-fitting and overlapping entries are dropped, long ones cut.</summary>
        internal void Load(SaveState s, int day)
        {
            All.Clear();
            if (s.StreetChanges == null) return;
            for (int i = 0; i < s.StreetChanges.Count; i++)
            {
                StreetChangeSave o = s.StreetChanges[i];
                ChangeDef d = o == null ? null : Def(o.Id);
                if (d == null || Array.IndexOf(d.Streets, o.Street) < 0 || o.Until < day || o.Until < o.From) continue;
                int from = Math.Max(1, o.From);
                int max = d.Days > 0 ? d.Days : d.MaxSeasons * Calendar.DaysPerSeason;
                int until = (int)Math.Min(o.Until, (long)from + max - 1);
                if (until < day || !Free(o.Street, from, until)) continue;
                All.Add(new StreetChange { Def = d, Street = o.Street, From = from, Until = until });
            }
        }
    }
}
