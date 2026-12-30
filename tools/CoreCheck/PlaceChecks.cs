using System;
using System.Collections.Generic;
using System.Linq;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for step 9.1 (five more home streets). See docs/specs/9.1-home-neighbourhoods.md section 6.</summary>
    internal static partial class Program
    {
        private static readonly string[] HomeNew = { "oldtown", "campus", "quay", "stadium", "suburbs" };

        /// <summary>A place parked on a street, with a known day, on this day at this hour. All dice are the game's own.</summary>
        private static Simulation PlSim(uint seed, string street, int day)
        {
            Simulation s = SiMove(seed);
            s.State.ChaptersCompleted = Math.Max(6, Catalog.Place(street).UnlockChapters);
            s.State.City.Rented = s.State.City.Here = street;
            s.State.Day = day;
            return s;
        }

        private static void CheckHomeStreets()
        {
            PlaceDef[] home = Catalog.Neighbourhoods.Where(p => p.City == "home").ToArray();
            Check("9.1: 12 home streets fill a 4 x 3 map, each new one with a rival, a critic, five regulars and a lot",
                home.Length == 12 && home.Select(p => p.MapX + "," + p.MapY).Distinct().Count() == 12 && home.All(p => p.MapX < 4 && p.MapY < 3)
                && HomeNew.All(id => Catalog.StreetRivals.Count(r => r.Spots.Any(x => x.Street == id)) == 1 && Catalog.Critics.Count(c => c.Street == id) == 1 && RegularCatalog.All.Count(r => r.Street == id) == 5 && Simulation.LotPrice(id) > 20000), home.Length.ToString());
            Simulation s = CMidnight(9100, 6000);
            s.State.ChaptersCompleted = 4;
            Check("9.1: shut until Chapter 5 and 6 are done", HomeNew.All(id => s.CityRentReason(id) == "Finish Chapter " + (id == "oldtown" || id == "campus" ? 5 : 6) + " first."), s.CityRentReason("oldtown"));
            s.State.ChaptersCompleted = 6;
            Check("9.1: then they can be rented", HomeNew.All(id => s.CityRentReason(id) == null), s.CityRentReason("quay"));
            foreach (string id in HomeNew)
            {
                Simulation m = CMidnight(9101, 6000);
                m.State.ChaptersCompleted = 6;
                m.RentRestaurant(id, false);
                CNextDay(m);
                SiStock(m);
                SiRun(m);
                Check("9.1: a full day in " + id, m.HerePlace.Id == id && m.Phase == DayPhase.Midnight && m.Stats.Served > 0, m.Stats.Served.ToString());
            }

            // changes: an older game rolls among the old six only
            bool old = true;
            for (int i = 0; i < 60; i++) old &= ChangeNight((uint)(9200 + i)).StreetChanges.All.All(c => Array.IndexOf(HomeNew, c.Street) < 0);
            Check("9.1: with Chapter 4 done no change lands on a street that is still shut", old, "");
            bool some = Enumerable.Range(0, 60).Any(i => ChangeNight((uint)(9300 + i), 6).StreetChanges.All.Any(c => Array.IndexOf(HomeNew, c.Street) >= 0));
            Check("9.1: with Chapter 6 done they change too, never a street in another city", some, "");
        }

        private static void CheckStreetRhythm()
        {
            // the university
            double term = PlSim(9110, "campus", 3).HerePlace.Traffic, away = PlSim(9110, "campus", 15).HerePlace.Traffic;
            Check("9.1: the university is x0.55 all summer and the last 7 days of winter",
                Math.Abs(away / term - 0.55) < 1e-9 && Enumerable.Range(1, 56).Count(Simulation.CampusHolidays) == 21 && !Simulation.CampusHolidays(49) && Simulation.CampusHolidays(50) && Simulation.CampusHolidays(56) && !Simulation.CampusHolidays(57), away + " " + term);
            Simulation c = PlSim(9110, "campus", 15);
            Check("9.1: rent does not follow the holidays, and the City text says until when", c.HerePlace.RentPerNight == 55 && c.StreetRhythmText("campus") == "Holidays until day 28" && PlSim(9110, "campus", 3).StreetRhythmText("campus") == "Term time, holidays from day 15", c.StreetRhythmText("campus"));

            // the harbour
            PlaceDef plain = Catalog.Place("quay"), market = PlSim(9111, "quay", 10).HerePlace;
            Check("9.1: market days are days 3 and 6 of the week: walkers x1.5, early crowd x1.3",
                Enumerable.Range(1, 14).Where(d => Simulation.IsMarketDay("quay", d)).SequenceEqual(new[] { 3, 6, 10, 13 }) && Math.Abs(market.Traffic / plain.Traffic - 1.5) < 1e-9 && Math.Abs(market.Commute / plain.Commute - 1.3) < 1e-9, "");
            Check("9.1: the street's row itself is never changed", plain.Traffic == 1.7 && PlSim(9111, "quay", 11).HerePlace == plain, "");

            // the stadium
            bool one = true;
            HashSet<int> days = new HashSet<int>();
            for (int w = 0; w < 60; w++)
            {
                int[] m = Enumerable.Range(w * 7 + 1, 7).Where(d => Simulation.IsMatchDay("stadium", d)).ToArray();
                one &= m.Length == 1 && Simulation.DayOfWeek(m[0]) >= 4;
                foreach (int d in m) days.Add(Simulation.DayOfWeek(d));
            }
            Check("9.1: exactly one match a week, on day 4 to 7, all four turn up", one && days.Count == 4, days.Count.ToString());
            int match = Simulation.NextMatchDay(8);
            Simulation st = PlSim(9112, "stadium", match);
            st.State.Clock.Minute = 10 * 60;
            double before = st.WalkerFactor(), die = st.GroupDie(0.4);
            st.State.Clock.Minute = 11 * 60;
            double after = st.WalkerFactor();
            Simulation dull = PlSim(9112, "stadium", match + 1);
            dull.State.TodayEventId = st.State.TodayEventId;
            dull.State.Clock.Minute = 11 * 60;
            Check("9.1: match day brings four times the walkers from 11:00, not before", after / before > 3.5 && before > 0 && die == 0.4, after / before + "");
            int groups = 0, usual = 0;
            for (int i = 0; i < 1000; i++) { if (Simulation.GroupSizeFor(st.GroupDie((i + 0.5) / 1000)) > 1) groups++; if (Simulation.GroupSizeFor(dull.GroupDie((i + 0.5) / 1000)) > 1) usual++; }
            Check("9.1: and groups come 1.5 times as often", Math.Abs((double)groups / usual - 1.5) < 0.01, groups + " " + usual);
            Simulation week = PlSim(9112, "stadium", match - 7);
            Check("9.1: known a week before and the evening before", week.MatchStory().StartsWith("Match a week from today") && PlSim(9112, "stadium", match - 1).MatchStory() == "Match day tomorrow" && PlSim(9112, "park", match - 1).MatchStory() == null
                && week.StreetRhythmText("stadium").Contains("(day "), week.StreetRhythmText("stadium"));
        }

        /// <summary>Places without you feel the same days, and their history is measured against them.</summary>
        private static void CheckRhythmEstimate()
        {
            Func<string, int, double> night = (street, day) =>
            {
                Simulation s = SiMove(9120);
                s.State.ChaptersCompleted = 6;
                SiHistory(s);
                Site site = new Site { Place = street, Signed = 1, NightsRented = 20 };
                site.History.AddRange(s.State.Sites.Active);
                s.State.Sites.Add(site);
                for (int i = 0; i < 3; i++) SiPerson(s, "crew" + i, 6, false).SiteId = street;
                s.State.Day = day;
                s.State.TodayEventId = Catalog.EventQuiet;
                s.State.Weather.Clear();
                s.SitesMidnight();
                return Math.Pow(s.Stats.SiteRows[0].Sales / s.SiteSwing(street), 1.0 / Balance.Sites.CrowdPower) / (Demand.IsWeekend(day) ? 1.25 : 1.0);   // economy pass: back from sales to people
            };
            double plain = night("office", 3);
            int match = Simulation.NextMatchDay(8);
            Check("9.1: a parked place gets the day factor: holidays x0.55, market x1.5, match day at most x2",
                Math.Abs(night("campus", 15) / plain - 0.55) < 0.01 && Math.Abs(night("quay", 3) / plain - 1.5) < 0.01 && Math.Abs(night("stadium", match) / plain - 2.0) < 0.01 && Math.Abs(night("quay", 4) / plain - 1.0) < 0.01,
                night("campus", 15) / plain + " " + night("quay", 3) / plain + " " + night("stadium", match) / plain);
            Simulation r = PlSim(9121, "quay", 3);
            r.State.Sites.Active.Clear();
            r.Stats.Served = 10;
            r.State.Ledger.Sales = 300;
            r.State.TodayEventId = Catalog.EventQuiet;
            r.State.Weather.Clear();
            r.RecordSiteDay();
            Check("9.1: your own market day goes into the history as a x1.5 day", Math.Abs(r.State.Sites.Active[0].Factor - 1.5) < 1e-9, r.State.Sites.Active[0].Factor.ToString());
        }
    }
}
