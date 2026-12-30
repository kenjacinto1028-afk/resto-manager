using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Cafe.Core;

namespace BalanceSim
{
    /// <summary>
    /// The whole story, Chapters 1 to 8, closer to how a person meets it: the player of Empire.cs, but the food truck really drives, rush hours
    /// are played, and every goal is timed. One seed per process (games in one process wait for each other's memory clean-up).
    /// Run: dotnet run -c Release --project tools/BalanceSim -- story seed [days]
    /// RUSH=good|perfect plays Jump in (default good, RUSH=none ignores it), STORIES=on answers story cards, CASUAL=1 is a player who closes at 22:00,
    /// never raises prices and only uses the cheap ads, UNTIL=n stops when chapter n is done (9 = never).
    /// WORLD=1 also opens the five cities. The money table at the end shows each stretch of the game: earned, spent on things, left over.
    /// </summary>
    internal static partial class Program
    {
        private static bool _storyBot;
        private static readonly string RushStyle = Environment.GetEnvironmentVariable("RUSH") ?? "good";
        private static readonly bool Casual = Environment.GetEnvironmentVariable("CASUAL") == "1";
        private static readonly bool Specialist = Environment.GetEnvironmentVariable("SPEC") == "1";   // economy pass: takes hot dogs, burgers and fries off the menu in every restaurant
        private static readonly int Until = int.Parse(Environment.GetEnvironmentVariable("UNTIL") ?? "8", CultureInfo.InvariantCulture);

        private static readonly int[] SaveDays = (Environment.GetEnvironmentVariable("SAVEDAYS") ?? "").Split(',').Where(d => d != "").Select(int.Parse).ToArray();   // writes these mornings as save files

        private static int StoryMain(int seed, int days)
        {
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            Full = true; Tidy = true; WalkIn = true;
            if (Environment.GetEnvironmentVariable("CITYMENU") == null) Menu = "indian";
            _storyBot = true;
            _worldBot = Environment.GetEnvironmentVariable("WORLD") == "1";
            EmpireGame g = new EmpireGame(seed, days, Environment.GetEnvironmentVariable("DAYTRACE") != null);
            g.Play();
            Console.Write(g.Out.ToString());
            g.StoryReport();
            return 0;
        }

        private sealed partial class EmpireGame
        {
            // the first day each goal's number was high enough, whatever chapter was open
            private readonly Dictionary<string, int> _firstMet = new Dictionary<string, int>(), _ticked = new Dictionary<string, int>();
            private int _tripsOut, _stayedHome, _booked, _quiet, _longestQuiet, _quietFrom;
            private readonly Dictionary<string, int> _home = new Dictionary<string, int>();
            private readonly List<string> _trips = new List<string>();
            private double _tips, _sales;
            private int _rushes, _dinner, _lowDay;
            private double _low = double.MaxValue;
            private bool _until;

            private void StoryDay()
            {
                int arm = RushStyle == "perfect" ? 2 : 1;
                for (int ticks = 0; _sim.Phase == DayPhase.Open && ticks < 300000; ticks++)
                {
                    if (_sim.PendingMoment != null) _sim.ChooseMoment(0);
                    AnswerStory(_sim);
                    if (_sim.CookOffNow != null) AnswerCookOff(_sim);
                    _sim.Tick(0.1);
                    if (RushStyle == "none") continue;
                    bool before = _sim.JumpInRunning;
                    RushHands(_sim, arm == 2, arm);
                    if (!before && _sim.JumpInRunning) { _rushes++; if (_sim.State.Clock.Hour >= 17) _dinner++; }
                }
            }

            private void StoryRecord(DayReport r)
            {
                _tips += r.Tips; _sales += r.Sales;
                bool news = false;
                for (int c = 0; c < ProgressCatalog.Chapters.Length; c++)
                    foreach (GoalDef g in ProgressCatalog.Chapters[c].Goals)
                    {
                        if (!_firstMet.ContainsKey(g.Id) && g.Value(_sim) >= g.Target - 1e-9) _firstMet[g.Id] = _day;
                        if (!_ticked.ContainsKey(g.Id) && _sim.State.Progress.GoalDone(g.Id)) { _ticked[g.Id] = _day; news = true; Say("goal " + (c + 1) + " " + g.Id + (_firstMet.TryGetValue(g.Id, out int met) && met < _day ? " (was met on day " + _firstMet[g.Id] + ")" : "") + ", cash " + Num(Cash)); }
                    }
                if (news) { if (_quiet > _longestQuiet) { _longestQuiet = _quiet; _quietFrom = _day - _quiet; } _quiet = 0; } else _quiet++;
                if (Cash < _low) { _low = Cash; _lowDay = _day; }
                if (_sim.State.Truck.BookingOn(_day) == null && _booked == _day)
                {
                    if (r.Truck != null) { _tripsOut++; _trips.Add("d" + _day + " " + r.Truck.EventName + " served " + r.Truck.Served + " $" + Num(r.Truck.Profit) + " " + r.Truck.Stars.ToString("0.0") + "*"); }
                }
                if (Chapters >= Until && !_until) { _until = true; Say("stop: chapter " + Until + " done"); }
            }

            private void StoryTruckBuy()
            {
                if (Chapters < Balance.Truck.ChaptersNeeded || _sim.Truck.Owned || Cash < Balance.Truck.PriceUsed + Cushion) return;
                if (_sim.TruckBuy(Balance.Truck.Used)) Say("bought a used truck (cash after " + Num(Cash) + ")");
            }

            /// <summary>After the order: a shift lead, the crew, the next event on the calendar, and its food on top of the order.</summary>
            private void StoryNight()
            {
                if (Chapters >= Balance.Growth.PromotionChapter && !_sim.State.Staff.People.Any(e => e.Title == Balance.Growth.TitleLead))
                    foreach (Employee e in Possible().Where(e => e.Title == "" && e != Candidate()).OrderBy(e => e.Wage).ToList())
                        if (_sim.Promote(e.Id, Balance.Growth.TitleLead)) { Say(e.Name + " is Shift lead"); break; }
                if (!_sim.Truck.Owned || Chapters >= 5) return;
                foreach (TruckDate d in _sim.TruckUpcoming())
                {
                    if (_sim.Truck.Bookings.Count > 0) break;
                    if (_sim.TruckNeedProblem(d.Event) == null) _sim.TruckBook(d.Day, d.Event.Id);
                }
                TruckBooking next = _sim.Truck.BookingOn(_sim.Day + 1);
                if (next == null) return;
                _booked = _day + 1;
                foreach (string id in _sim.Truck.Crew.ToList()) _sim.TruckSetCrew(id, false);
                Employee lead = Possible().FirstOrDefault(e => e.Title == Balance.Growth.TitleLead);
                if (lead != null) _sim.TruckSetCrew(lead.Id, true);
                foreach (Employee e in Possible().Where(e => e != lead && e != Candidate()).OrderByDescending(e => e.Service))
                    if (_sim.TruckCrewPeople().Count < 2) _sim.TruckSetCrew(e.Id, true);
                foreach (string id in new[] { Catalog.HotDog, Catalog.Fries, Catalog.Burger, Catalog.Soda, Catalog.Lemonade }) _sim.TruckSetMenu(id, true);
                _sim.TruckFillEvenly();
                foreach (string id in _sim.Truck.Menu.ToList())
                {
                    ProductDef p = Catalog.Product(ProductFor(id));
                    _sim.AddPacks(p.Id, (int)Math.Ceiling(_sim.Truck.LoadOf(id) / (double)p.Portions));
                    while (_sim.OrderTotal() > Cash && _sim.PacksOrdered(p.Id) > 0) _sim.AddPacks(p.Id, -1);
                }
                _nextEvent = TruckEvents.Get(next.EventId).Name;
                _checkTruck = _day + 1;
            }

            private string _nextEvent;
            private int _checkTruck;

            /// <summary>Called when the day has started: did the truck really leave?</summary>
            private void StoryMorning()
            {
                if (SaveDays.Contains(_day))
                {
                    SaveService saves = new SaveService(new MemorySaveStore());
                    System.IO.File.WriteAllText("story-" + _seed + "-day" + _day + ".json", saves.ToJson(saves.CreateFile(_sim.MorningSnapshot)));
                }
                if (_checkTruck != _day || _sim.TruckOut) return;
                _stayedHome++;
                string who = string.Join(", ", _sim.TruckCrewPeople().Where(e => e.Resting).Select(e => e.Name + " rests (" + new[] { "", "day off", "sick", "burned out", "training", "weekends", "trip" }[e.RestToday] + ")"));
                Say("the truck stayed home from " + _nextEvent + ": " + (who == "" ? "other reason: " + (_sim.TruckCrewReason() ?? "stock, needs or money") : who));
            }

            public void StoryReport()
            {
                Console.WriteLine("STORY seed " + _seed + " casual " + (Casual ? 1 : 0) + " rush " + RushStyle + " chapters " + string.Join(" ", ChapterDay.Skip(1)));
                Console.WriteLine("  lowest cash " + Num(_low) + " on day " + _lowDay + "; longest stretch without a finished goal " + Math.Max(_longestQuiet, _quiet) + " days from day " + _quietFrom);
                Console.WriteLine("  rushes " + _rushes + " (dinner " + _dinner + "), tips " + Num(_tips) + " = " + (100 * _tips / Math.Max(1, _sales)).ToString("0.0") + "% of sales; truck trips " + _tripsOut + ", stayed home " + _stayedHome);
                foreach (string t in _trips) Console.WriteLine("  trip " + t);
                MoneyTable();
                for (int c = 0; c < ProgressCatalog.Chapters.Length; c++)
                    Console.WriteLine("  ch" + (c + 1) + ": " + string.Join(", ", ProgressCatalog.Chapters[c].Goals.Select(g => g.Id + " " + At(_ticked, g.Id) + (At(_firstMet, g.Id) != At(_ticked, g.Id) ? " (could be " + At(_firstMet, g.Id) + ")" : ""))));
            }

            /// <summary>Economy pass 2026-12-30: per chapter, and per 30 days after the last one, what a day earns and where the money goes.</summary>
            private void MoneyTable()
            {
                Console.WriteLine("  MONEY days | profit a day: you, staff-run, franchises | sales a day, wages %, | bought in all, cash at the end, cash in days of profit");
                int from = 1;
                for (int c = 1; from <= Rows.Count; c++)
                {
                    int to = c <= 8 && ChapterDay[c] > 0 ? ChapterDay[c] : c <= 8 ? Rows.Count : Math.Min(Rows.Count, from + 29);
                    if (to < from) continue;
                    List<EmpireRow> b = Rows.Skip(from - 1).Take(to - from + 1).ToList();
                    double start = from == 1 ? 0 : Rows[from - 2].Cash, end = b[b.Count - 1].Cash, day = b.Average(r => r.Operating);
                    Console.WriteLine("  MONEY " + (c <= 8 ? "ch" + c : "after") + " " + from + "-" + to + " | " + Num(b.Average(r => r.Active)) + ", " + Num(b.Average(r => r.Parked)) + ", " + Num(b.Average(r => r.Fees - r.Visits)) + " | "
                        + Num(b.Average(r => r.Sales)) + ", " + Num(100 * b.Sum(r => r.Wages) / Math.Max(1, b.Sum(r => r.Sales))) + "% | " + Num(b.Sum(r => r.OneTime)) + ", " + Num(end) + ", " + (day > 0 ? (end / day).ToString("0.0") : "-") + " | cash change " + Num(end - start) + " of profit " + Num(b.Sum(r => r.Operating)));
                    from = to + 1;
                    if (c <= 8 && to == Rows.Count) break;
                }
            }

            private static string At(Dictionary<string, int> d, string id) { int v; return d.TryGetValue(id, out v) ? v.ToString() : "-"; }
        }
    }
}
