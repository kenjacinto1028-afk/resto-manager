using System;
using System.Collections.Generic;
using System.Linq;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for step 4.6 (changing neighbourhoods and two new streets). See docs/specs/4.6-changing-neighbourhoods.md section 6.</summary>
    internal static partial class Program
    {
        private static void CheckStreetChanges()
        {
            CheckNewStreets();
            CheckChangePlanning();
            CheckChangeEffects();
            CheckChangePaper();
            CheckChangeSaves();
        }

        private static void CheckNewStreets()
        {
            Simulation s = CMidnight(4600, 6000);
            Check("4.6: Station square and Theatre row stay shut until Chapter 4 is done", s.CityRentReason("station") == "Finish Chapter 4 first." && s.CityRentReason("theatre") == "Finish Chapter 4 first." && s.CityRentReason("office") == null, s.CityRentReason("station"));
            s.State.ChaptersCompleted = 4;
            Check("4.6: with Chapter 4 done both can be rented", s.CityRentReason("station") == null && s.CityRentReason("theatre") == null, "");
            Check("4.6: splits $490 + $1,510 and $630 + $1,370", Simulation.RentSplitText(Catalog.Place("station")) == "$490 first week + $1,510 deposit" && Simulation.RentSplitText(Catalog.Place("theatre")) == "$630 first week + $1,370 deposit", "");
            foreach (string id in new[] { "station", "theatre" })
            {
                Simulation m = CMidnight(4601, 6000);
                m.State.ChaptersCompleted = 4;
                m.RentRestaurant(id, false);
                CNextDay(m);
                Check("4.6: you move into " + id + ", its critic gets a day, and a full day plays", m.AtRestaurant && m.HerePlace.Id == id && m.State.Critics.Next.ContainsKey("crit_" + id), "");
                SEnd(m);
                Check("4.6: " + id + " day ends at midnight", m.Phase == DayPhase.Midnight, m.Phase.ToString());
            }
            Check("4.6: 7 streets on a 4 x 2 map, 5 rivals, 7 critics, 35 regulars",
                Catalog.Neighbourhoods.Length == 7 && Catalog.Neighbourhoods.Select(p => p.MapX + "," + p.MapY).Distinct().Count() == 7 && Catalog.StreetRivals.Length == 5 && Catalog.Critics.Length == 7 && RegularCatalog.All.Length == 35, "");
        }

        /// <summary>A midnight on day 7 of a season with Chapter 4 done, about to plan.</summary>
        private static Simulation ChangeNight(uint seed, int chapters = 4, int day = 7)
        {
            Simulation s = CSim(seed);
            s.State.ChaptersCompleted = chapters;
            s.State.Day = day;
            SEnd(s);
            return s;
        }

        private static void CheckChangePlanning()
        {
            Check("4.6: nothing changes before Chapter 5", Enumerable.Range(0, 30).All(i => ChangeNight((uint)(4610 + i), 3).StreetChanges.All.Count == 0), "");
            Check("4.6: nothing is planned on another day of the season", ChangeNight(4611, 4, 6).StreetChanges.All.Count == 0 && ChangeNight(4611, 4, 8).StreetChanges.All.Count == 0, "");
            bool ok = true; string detail = "";
            int ones = 0, twos = 0;
            HashSet<string> kinds = new HashSet<string>();
            for (int i = 0; i < 300; i++)
            {
                List<StreetChange> all = ChangeNight((uint)(5000 + i)).StreetChanges.All;
                if (all.Count == 1) ones++; else if (all.Count == 2) twos++; else { ok = false; detail = "count " + all.Count; }
                if (all.Count == 2 && (all[0].Street == all[1].Street || all[0].Def == all[1].Def || (!all[0].Def.Good && !all[1].Def.Good))) { ok = false; detail = "pair"; }
                foreach (StreetChange c in all)
                {
                    int days = c.Until - c.From + 1;
                    kinds.Add(c.Def.Id);
                    if (c.From != 15 || c.Street == "corner" || Array.IndexOf(c.Def.Streets, c.Street) < 0) { ok = false; detail = c.Def.Id + " " + c.Street + " " + c.From; }
                    if (c.Def.Days > 0 ? days != 7 : (days % 14 != 0 || days < 14 || days > 14 * c.Def.MaxSeasons)) { ok = false; detail = c.Def.Id + " " + days; }
                }
            }
            Check("4.6: over 300 games: 1 or 2 changes from day 15, never two bad or two on one street, only fitting kinds, right lengths", ok && ones > 90 && twos > 90, detail + " ones " + ones + " twos " + twos);
            CheckChangeYears();
            Check("4.6: every kind of change turns up", kinds.Count == StreetChangeBook.Defs.Length, kinds.Count.ToString());
        }

        /// <summary>Two years of planning per game (only the planning nights are played): nothing overlaps and nothing is cut short.</summary>
        private static void CheckChangeYears()
        {
            bool overlap = false, cut = false, tooMany = false;
            int planned = 0, backToBack = 0;
            for (uint seed = 1; seed <= 12; seed++)
            {
                Simulation s = CSim(5400 + seed);
                s.State.ChaptersCompleted = 4;
                List<StreetChange> seen = new List<StreetChange>();
                for (int season = 0; season < 8; season++)
                {
                    s.State.Day = season * 14 + 7;
                    int before = seen.Count;
                    SEnd(s);
                    foreach (StreetChange c in seen) if (c.Until >= s.Day && !s.StreetChanges.All.Contains(c)) cut = true;
                    foreach (StreetChange c in s.StreetChanges.All) if (!seen.Contains(c)) seen.Add(c);
                    if (seen.Count - before > 2) tooMany = true;
                    s.State.Wallet.Cash = 6000;
                    s.ClearOrder();
                    s.StartNextDay();
                }
                planned += seen.Count;
                foreach (StreetChange a in seen)
                    foreach (StreetChange b in seen)
                    {
                        if (a == b || a.Street != b.Street) continue;
                        if (a.From <= b.Until && b.From <= a.Until) overlap = true;
                        if (a.Until + 1 == b.From) backToBack++;
                    }
            }
            Check("4.6: over 12 games of 2 years no street has two changes at once, and a running one is never cut short by the next plan", !overlap && !cut && !tooMany && backToBack > 0, planned + " planned, " + backToBack + " back to back");
        }

        private static StreetChange Put(Simulation s, string id, string street, int from, int days)
        {
            StreetChange c = new StreetChange { Def = StreetChangeBook.Def(id), Street = street, From = from, Until = from + days - 1 };
            s.State.StreetChanges.All.Add(c);
            return c;
        }

        private static void CheckChangeEffects()
        {
            Simulation s = CSim(4620);
            PlaceDef office = Catalog.Place("office");
            Put(s, "new_office", "office", s.Day + 1, 14);
            Check("4.6: a planned change does nothing yet", s.PlaceNow("office") == office, "");
            s.State.Day++;
            PlaceDef now = s.PlaceNow("office");
            Check("4.6: a new office raises lunch x1.3, not the catalogue row", Math.Abs(now.Lunch - office.Lunch * 1.3) < 1e-9 && now.Evening == office.Evening && office.Lunch == 1.8, "");
            Check("4.6: lunch walkers go up, midnight walkers do not", Simulation.TrafficAt(now, 12.5, false) > Simulation.TrafficAt(office, 12.5, false) && Math.Abs(Simulation.TrafficAt(now, 2, false) - Simulation.TrafficAt(office, 2, false)) < 1e-6, "");
            bool rents = true; string bad = "";
            foreach (ChangeDef d in StreetChangeBook.Defs)
                foreach (string street in d.Streets)
                {
                    PlaceDef p = Catalog.Place(street);
                    double r = Simulation.ChangedRent(p, d);
                    if (r < p.RentPerNight * 0.85 - 1e-9 || r > p.RentPerNight * 1.15 + 1e-9 || r % 5 != 0 || (d.Good ? r < p.RentPerNight : r > p.RentPerNight)) { rents = false; bad = d.Id + " " + street + " " + r; }
                }
            Check("4.6: rent follows traffic, within 15%, in $5 steps, up for good news and down for bad", rents, bad);

            Simulation m = CMidnight(4621);
            m.RentRestaurant("office", false);
            CNextDay(m);
            m.City.NightsRented = 10;
            Put(m, "road_dug_up", "office", m.Day, 7);
            double want = Simulation.ChangedRent(office, StreetChangeBook.Def("road_dug_up"));
            Check("4.6: the changed rent is taken at midnight", want < 90 && Math.Abs(m.RentTonight - want) < 1e-9, m.RentTonight + " / " + want);
            SEnd(m);
            Check("4.6: ...and booked", Math.Abs(m.LastReport.Rent - want) < 1e-9, m.LastReport.Rent.ToString());
            m.State.Day += 7;
            Check("4.6: afterwards the street is as before", m.HerePlace == office, "");
            Simulation tw = CSim(4622);
            Put(tw, "tram_stop", "park", 1, 14);
            Put(tw, "playground_shut", "park", 15, 14);
            Check("4.6: a street can have one change now and the next one planned", tw.StreetChangeText("park") == "New tram stop \u00b7 14 days left. Soon: Playground shut for repairs (in 14 days)" && tw.PlaceNow("park").Weekend == Catalog.Place("park").Weekend, tw.StreetChangeText("park"));
            Check("4.6: the corner is never changed", StreetChangeBook.Defs.All(d => Array.IndexOf(d.Streets, "corner") < 0), "");

            m.State.Day -= 7;
            m.State.TodayEventId = Catalog.EventRoadWorks;
            Check("4.6: with road works on the same street only the event counts", Math.Abs(m.HerePlace.Traffic - office.Traffic) < 1e-9, "");
        }

        private static void CheckChangePaper()
        {
            Simulation s = ChangeNight(4630);
            StreetChange c = s.StreetChanges.All[0];
            Check("4.6: the paper announces each change a week ahead", s.LastReport.News.Count(n => n.Headline == c.Def.Name + ": " + Catalog.Place(c.Street).Name) == 1, "");
            Check("4.6: the city card says Soon", s.StreetChangeText(c.Street).StartsWith("Soon: " + c.Def.Name), s.StreetChangeText(c.Street));
            Simulation t = CSim(4631);
            t.State.ChaptersCompleted = 4;
            t.State.Day = 14;
            Put(t, "tram_stop", "park", 15, 14);
            SEnd(t);
            Check("4.6: the night before, the paper says it starts tomorrow", t.LastReport.News.Any(n => n.Headline == "Park side: New tram stop starts tomorrow"), "");
            Simulation u = CSim(4632);
            u.State.Day = 20;
            Put(u, "tram_stop", "park", 7, 14);
            SEnd(u);
            Check("4.6: on the last night, it says the street is back to normal", u.LastReport.News.Any(n => n.Headline == "Park side is back to normal"), "");
            u.ClearOrder(); u.StartNextDay();
            Check("4.6: a finished change is forgotten", u.StreetChanges.All.Count == 0, "");
        }

        private static void CheckChangeSaves()
        {
            Simulation s = ChangeNight(4640);
            s.ClearOrder();
            s.StartNextDay();
            SaveState st = s.MorningSnapshot;
            Simulation back = Simulation.FromSave(st);
            Check("4.6: a save keeps the changes", st.StreetChanges != null && back.StreetChanges.All.Count == s.StreetChanges.All.Count
                && back.StreetChanges.All.Select(c => c.Def.Id + c.Street + c.From + c.Until).SequenceEqual(s.StreetChanges.All.Select(c => c.Def.Id + c.Street + c.From + c.Until)), "");
            Simulation none = CSim(4641);
            SaveState empty = new SaveState();
            none.State.Save(empty);
            Check("4.6: no changes writes nothing", empty.StreetChanges == null, "");
            empty.StreetChanges = new List<StreetChangeSave>
            {
                new StreetChangeSave { Id = "nope", Street = "office", From = 1, Until = 20 },
                new StreetChangeSave { Id = "bar_closes", Street = "park", From = 1, Until = 20 },
                new StreetChangeSave { Id = "tram_stop", Street = "corner", From = 1, Until = 20 },
                new StreetChangeSave { Id = "new_office", Street = "office", From = 1, Until = 100000 },
                new StreetChangeSave { Id = "tram_stop", Street = "office", From = 1, Until = 20 },
                new StreetChangeSave { Id = "office_moves", Street = "office", From = 43, Until = 56 },
                new StreetChangeSave { Id = "tram_stop", Street = "park", From = -5, Until = -1 }
            };
            Simulation fixedUp = Simulation.FromSave(empty);
            Check("4.6: silly entries are dropped, long ones cut to 3 seasons, and a change planned for afterwards is kept", fixedUp.StreetChanges.All.Count == 2 && fixedUp.StreetChanges.All[0].Until == 42, fixedUp.StreetChanges.All.Count.ToString());
        }
    }
}
