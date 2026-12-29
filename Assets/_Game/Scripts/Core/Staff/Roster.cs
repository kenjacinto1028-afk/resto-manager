using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// Everything about your team: the people on the payroll, the applicants waiting to be hired, the
    /// job ad that is running, and the hour grid (<see cref="Schedule"/>). It knows the rules (team
    /// limit, who may work when, tired and night slowdowns, wages) but never touches the clock or
    /// the cash itself: <see cref="Simulation"/> asks it questions and does the paying.
    /// </summary>
    public sealed class Roster
    {
        public const string RelativeId = "relative";

        public readonly List<Employee> People = new List<Employee>();
        public readonly List<Employee> Applicants = new List<Employee>();
        public readonly Schedule Schedule = new Schedule();
        /// <summary>Id of the job ad that is running (applicants arrive tomorrow morning), or "".</summary>
        public string PendingAdId = "";
        /// <summary>Counter used to give every new person a unique id.</summary>
        public int NextNumber = 1;

        public static Roster NewGame()
        {
            Roster r = new Roster();
            r.People.Add(Employee.NewRelative());
            r.DefaultSchedule();
            return r;
        }

        /// <summary>RULES §2: the relative works the grill 09:00-17:00.</summary>
        internal void DefaultSchedule()
        {
            Schedule.ClearAll();
            for (int h = Balance.Staff.FamilyFromHour; h < Balance.Staff.FamilyToHour; h++) Schedule.Put(Stations.Grill, h, RelativeId);
        }

        public Employee Find(string id)
        {
            for (int i = 0; i < People.Count; i++) if (People[i].Id == id) return People[i];
            return null;
        }

        public Employee FindApplicant(string id)
        {
            for (int i = 0; i < Applicants.Count; i++) if (Applicants[i].Id == id) return Applicants[i];
            return null;
        }

        // ---------- the team limit (RULES §10) ----------

        /// <summary>Shifts = planned open hours / 8, rounded up, 1 to 3.</summary>
        public static int ShiftsNeeded(double plannedHours)
        {
            int n = (int)Math.Ceiling(plannedHours / Balance.Staff.ShiftHours - 1e-9);
            return Math.Max(1, Math.Min(Balance.Staff.MaxShifts, n));
        }

        /// <summary>Number of work stations you have (grill and counter, plus the fryer once bought).</summary>
        public static int StationCount(bool hasFryer) { return hasFryer ? 3 : 2; }

        /// <summary>Step 3.4: the stations that exist now, counting window 2 and the waiters (<paramref name="extra"/> of them).</summary>
        public static int StationCount(bool hasFryer, int extra) { return StationCount(hasFryer) + extra; }

        /// <summary>Team limit: 1 person per piece of equipment per shift (your relative counts).</summary>
        public static int TeamMax(double plannedHours, bool hasFryer, int extraStations = 0)
        {
            return StationCount(hasFryer, extraStations) * ShiftsNeeded(plannedHours) + Balance.Staff.VenueExtraPeople + Balance.Growth.ReliefPeople;   // step 2.1: one relief place so a rest day leaves no hole
        }

        // ---------- the stations that exist (step 3.4) ----------

        private string[] _extras = new string[0];
        private string[] _activeFry = Stations.All, _activeNoFry = { Stations.Grill, Stations.Counter };

        /// <summary>The extra stations that exist now (grill2, counter2, fryer2, waiter1-3), in the schedule's order. Empty at the stand.</summary>
        public IReadOnlyList<string> ExtraStations { get { return _extras; } }

        /// <summary>The stations that exist now, in order: grill, counter, fryer (if owned), then the extra ones.</summary>
        public string[] ActiveStations(bool hasFryer) { return hasFryer ? _activeFry : _activeNoFry; }

        public bool IsActive(string station, bool hasFryer) { return Array.IndexOf(ActiveStations(hasFryer), station) >= 0; }

        /// <summary>How many waiter places exist now.</summary>
        public int WaiterPlaces { get { int n = 0; for (int i = 0; i < _extras.Length; i++) if (Stations.IsWaiter(_extras[i])) n++; return n; } }

        /// <summary>
        /// Tell the roster which extra stations exist (the Simulation does this after every layout change). The schedule rows of stations that
        /// do not exist are cleared. Returns true when something changed.
        /// </summary>
        internal bool SetExtraStations(IList<string> extras)
        {
            string[] want = new string[extras.Count];
            for (int i = 0; i < want.Length; i++) want[i] = extras[i];
            bool same = want.Length == _extras.Length;
            for (int i = 0; same && i < want.Length; i++) if (want[i] != _extras[i]) same = false;
            _extras = want;
            _activeFry = new string[3 + want.Length];
            for (int i = 0; i < 3; i++) _activeFry[i] = Stations.All[i];
            for (int i = 0; i < want.Length; i++) _activeFry[3 + i] = want[i];
            _activeNoFry = new string[2 + want.Length];
            _activeNoFry[0] = Stations.Grill; _activeNoFry[1] = Stations.Counter;
            for (int i = 0; i < want.Length; i++) _activeNoFry[2 + i] = want[i];
            bool cleared = false;
            for (int s = 3; s < Stations.Every.Length; s++)
            {
                string st = Stations.Every[s];
                if (Array.IndexOf(_extras, st) >= 0) continue;
                for (int h = 0; h < Schedule.Hours; h++) if (Schedule.At(st, h) != "") { Schedule.Put(st, h, ""); cleared = true; }
            }
            if (!same || cleared) MarkTodayDirty();
            return !same || cleared;
        }

        // ---------- today's grid (step 2.1) ----------

        private readonly Schedule _today = new Schedule();
        private readonly Dictionary<string, string[]> _covers = new Dictionary<string, string[]>();
        private int _builtVersion = -1;
        private bool _todayDirty = true;

        /// <summary>
        /// Today's grid: the base grid you paint in Hours, minus the people resting today, plus the covers who
        /// take their hours. Crew, on duty, wages, opening and closing, the Every-station goal and Tired all read it.
        /// It is rebuilt by itself whenever the base grid or a rest changes.
        /// </summary>
        public Schedule Today
        {
            get
            {
                EnsureToday();
                return _today;
            }
        }

        /// <summary>Tell the roster a rest changed, so today's grid is rebuilt.</summary>
        internal void MarkTodayDirty() { _todayDirty = true; }

        /// <summary>Who covers this resting person at this hour today ("" = nobody, or they are not resting).</summary>
        public string CoverFor(string restingId, int hour)
        {
            EnsureToday();
            string[] row;
            if (hour < 0 || hour >= Schedule.Hours || !_covers.TryGetValue(restingId, out row)) return "";
            return row[hour] ?? "";
        }

        private void EnsureToday() { if (_todayDirty || _builtVersion != Schedule.Version) RebuildToday(); }

        private void RebuildToday()
        {
            _todayDirty = false;
            _builtVersion = Schedule.Version;
            _today.CopyFrom(Schedule);
            _covers.Clear();
            List<string[]> stationOf = new List<string[]>();
            List<Employee> resting = new List<Employee>();
            for (int i = 0; i < People.Count; i++)
            {
                Employee e = People[i];
                if (e.OffGrid)   // step 5.1: another restaurant too; step 4.1: the truck too; step 3.2: at the stand all day, so nowhere on the restaurant's grid and nobody covers them
                {
                    for (int h = 0; h < Schedule.Hours; h++) { string st0 = Schedule.StationOf(e.Id, h); if (st0 != "") _today.Put(st0, h, ""); }
                    continue;
                }
                if (!e.Resting || e.IsRelative) continue;
                string[] sts = new string[Schedule.Hours];
                bool any = false;
                for (int h = 0; h < Schedule.Hours; h++)
                {
                    sts[h] = Schedule.StationOf(e.Id, h);
                    if (sts[h] != "") { _today.Put(sts[h], h, ""); any = true; }
                }
                if (!any) continue;
                resting.Add(e);
                stationOf.Add(sts);
            }
            for (int r = 0; r < resting.Count; r++)
            {
                string[] cov = new string[Schedule.Hours];
                for (int h = 0; h < Schedule.Hours; h++)
                {
                    cov[h] = "";
                    string st = stationOf[r][h];
                    if (st == "") continue;
                    Employee c = BestCover(st, h);
                    if (c == null) continue;
                    _today.Put(st, h, c.Id);
                    cov[h] = c.Id;
                }
                _covers[resting[r].Id] = cov;
            }
            _builtVersion = Schedule.Version;
            _todayDirty = false;
        }

        /// <summary>Step 5.2: is this a station for this temp? A cook: grills and fryers; a server: counters and waiters.</summary>
        internal static bool TempFits(Employee temp, string station) { return temp.TempCook != Stations.IsServiceStation(station); }

        /// <summary>The cover for one station hour: not resting, allowed then, free then, under 8 hours; idle people first, then best skill, then lowest wage.</summary>
        private Employee BestCover(string station, int hour)
        {
            Employee best = null;
            bool bestIdle = false;
            for (int i = 0; i < People.Count; i++)
            {
                Employee c = People[i];
                if (c.Resting || c.OffGrid || !CanWork(c, hour) || _today.IsBusy(c.Id, hour)) continue;
                if (c.IsTemp && !TempFits(c, station)) continue;   // step 5.2: a cook temp cooks, a server temp serves
                int worked = _today.HoursOf(c.Id);
                if (worked >= Math.Min(Balance.Growth.CoverMaxHours, Contracts.MaxHours(c))) continue;   // step 3.5: part-timers cover 4 hours at most
                bool idle = worked == 0;
                if (best == null) { best = c; bestIdle = idle; continue; }
                if (c.IsTemp != best.IsTemp) { if (c.IsTemp) { best = c; bestIdle = idle; } continue; }   // step 5.2: a temp is the first choice
                if (idle != bestIdle) { if (idle) { best = c; bestIdle = true; } continue; }
                int sc = Stations.IsServiceStation(station) ? c.Service : c.Cook;
                int sb = Stations.IsServiceStation(station) ? best.Service : best.Cook;
                if (sc != sb) { if (sc > sb) best = c; continue; }
                if (c.Wage < best.Wage) best = c;
            }
            return best;
        }

        // ---------- who is where ----------

        /// <summary>The first hour at or after fromHour with somebody scheduled.</summary>
        public int FirstStaffedHour(int fromHour, bool hasFryer) { return Today.FirstStaffedHour(fromHour, hasFryer); }

        /// <summary>The last hour (exclusive) that someone is scheduled, counting from the opening hour.</summary>
        public int CoverEndHour(int openHour, bool hasFryer) { return Today.CoverEnd(openHour, hasFryer); }

        /// <summary>
        /// The crew for a given hour (RULES §7): grill person leads (counter, then fryer, if the grill is
        /// empty), counter person helps, fryer person fries. If nobody is scheduled (e.g. finishing the
        /// line after the shift) the relative stays on.
        /// </summary>
        public Crew CrewAt(int hour, bool hasFryer)
        {
            Employee g = Here(Find(Today.At(Stations.Grill, hour)));
            Employee c = Here(Find(Today.At(Stations.Counter, hour)));
            Employee f = hasFryer ? Here(Find(Today.At(Stations.Fryer, hour))) : null;
            Employee lead = g != null ? g : (c != null ? c : f);
            Crew crew = new Crew();
            if (lead == null)
            {
                // everyone scheduled this hour is still on the way in (running late): nobody serves yet
                for (int i = 0; i < Stations.All.Length; i++) if (Find(Today.At(Stations.All[i], hour)) != null) return crew;
                if (People.Count > 0) crew.Lead = People[0];
                return crew;
            }
            crew.Lead = lead;
            if (c != null && c != lead) crew.Helper = c;
            if (f != null && f != lead) crew.Fry = f;
            return crew;
        }

        /// <summary>
        /// Step 3.4: window 2's crew. Lead = Grill 2, else Counter 2, else Fryer 2; helper = Counter 2; fry = Fryer 2. No fallback: with nobody
        /// there (or everyone late) the crew is empty (Lead null) and window 2 is closed.
        /// </summary>
        public Crew Crew2At(int hour)
        {
            Employee g = Here(Find(Today.At(Stations.Grill2, hour)));
            Employee c = Here(Find(Today.At(Stations.Counter2, hour)));
            Employee f = Here(Find(Today.At(Stations.Fryer2, hour)));
            Crew crew = new Crew();
            Employee lead = g != null ? g : (c != null ? c : f);
            if (lead == null) return crew;
            crew.Lead = lead;
            if (c != null && c != lead) crew.Helper = c;
            if (f != null && f != lead) crew.Fry = f;
            return crew;
        }

        /// <summary>The person on duty at waiter place 1-3 (null when nobody, resting, or running late).</summary>
        public Employee WaiterAt(int hour, int place)
        {
            if (place < 1 || place > Stations.Waiters.Length) return null;
            return Here(Find(Today.At(Stations.Waiters[place - 1], hour)));
        }

        /// <summary>Is at least one waiter on duty this hour? (Table service is on then.)</summary>
        public bool AnyWaiterAt(int hour)
        {
            for (int i = 1; i <= Stations.Waiters.Length; i++) if (WaiterAt(hour, i) != null) return true;
            return false;
        }

        /// <summary>The person, or null while they are running late (RULES §15).</summary>
        private static Employee Here(Employee e) { return e != null && !e.Away && !e.SentHome ? e : null; }

        /// <summary>Mark who is still on their way in (running late) at this game minute.</summary>
        internal void UpdateLate(double minute)
        {
            for (int i = 0; i < People.Count; i++) People[i].Away = People[i].LateUntil > minute;
        }

        /// <summary>A new morning: everyone on time and in a normal mood again.</summary>
        internal void ResetDay()
        {
            for (int i = 0; i < People.Count; i++)
            {
                Employee e = People[i];
                e.Away = false; e.LateUntil = 0; e.HappyToday = false; e.SentHome = false;
                e.WorkedMinutes = 0; e.NightMinutes = 0; e.BusyMinutes = 0;   // LevelsPending is cleared by the midnight that asks for the raise (step 3.5)
            }
            MarkTodayDirty();
        }

        /// <summary>True when every station (grill, counter and the fryer if you own it) has somebody scheduled this hour.</summary>
        public bool EveryStationStaffed(int hour, bool hasFryer)
        {
            string[] act = ActiveStations(hasFryer);
            for (int i = 0; i < act.Length; i++) if (Find(Today.At(act[i], hour)) == null) return false;
            return true;
        }

        /// <summary>People scheduled at a station that exists at this hour (the ones who are "on duty" and get paid).</summary>
        public List<Employee> OnDuty(int hour, bool hasFryer)
        {
            List<Employee> res = new List<Employee>();
            string[] act = ActiveStations(hasFryer);
            for (int i = 0; i < act.Length; i++)
            {
                Employee e = Here(Find(Today.At(act[i], hour)));
                if (e != null && !res.Contains(e)) res.Add(e);
            }
            return res;
        }

        public bool IsOnDuty(Employee e, int hour, bool hasFryer) { return OnDuty(hour, hasFryer).Contains(e); }

        /// <summary>Wages for one game hour at this hour of the day (night hours pay more, RULES §10).</summary>
        public double WagesPerHour(int hour, bool hasFryer)
        {
            double sum = 0;
            List<Employee> duty = OnDuty(hour, hasFryer);
            for (int i = 0; i < duty.Count; i++) if (!duty[i].IsTemp) sum += duty[i].Wage;   // step 5.2: temps are paid for the day at midnight
            // step 4.5: someone sent home ill is still paid for the hours they were scheduled
            string[] act = ActiveStations(hasFryer);
            List<Employee> home = null;
            for (int i = 0; i < act.Length; i++)
            {
                Employee e = Find(Today.At(act[i], hour));
                if (e == null || !e.SentHome) continue;
                if (home == null) home = new List<Employee>();
                if (!home.Contains(e)) { home.Add(e); sum += e.Wage; }
            }
            return sum * (hour < Balance.Staff.NightEndHour ? Balance.Staff.NightWageFactor : 1.0);
        }

        /// <summary>Recalculate everybody's speed for the current hour: tired, night, Night owl, Early bird.</summary>
        public void UpdateFactors(int hour, int openHour, bool hasFryer = true)
        {
            bool night = hour < Balance.Staff.NightEndHour;
            List<Employee> duty = null;   // only looked up when a shift lead exists (step 2.1)
            for (int i = 0; i < People.Count; i++)
                if (People[i].Title == Balance.Growth.TitleLead) { duty = OnDuty(hour, hasFryer); break; }
            Employee lead = null;
            if (duty != null) for (int i = 0; i < duty.Count; i++) if (duty[i].Title == Balance.Growth.TitleLead) { lead = duty[i]; break; }
            for (int i = 0; i < People.Count; i++)
            {
                Employee e = People[i];
                int worked = Today.HoursBetween(e.Id, openHour, hour);
                e.Tired = worked >= Balance.Staff.TiredAfterHours;
                double common = (e.Tired ? Balance.Staff.TiredFactor : 1.0)
                              * (night && e.Quirk != StaffCatalog.QuirkNightOwl && !Contracts.OnNights(e) ? Balance.Staff.NightSlowFactor : 1.0);   // step 3.5
                double quirk = 1.0;
                if (e.Quirk == StaffCatalog.QuirkNightOwl && (hour >= Balance.Staff.NightOwlFromHour || night)) quirk = Balance.Staff.QuirkFastFactor;
                else if (e.Quirk == StaffCatalog.QuirkEarlyBird && !night && hour < Balance.Staff.EarlyBirdUntilHour) quirk = Balance.Staff.QuirkFastFactor;
                if (!e.IsRelative && !MoodOff) common *= GrowthRules.MoodFactor(e);   // step 2.1: happy 5% faster, unhappy 10% slower, burned out 25% slower
                if (lead != null && lead != e && duty.Contains(e)) common *= Balance.Growth.LeadFactor;   // step 2.1: shift lead
                e.ServeMult = common;
                e.CookMult = common * quirk;
            }
        }

        // ---------- scheduling rules ----------

        /// <summary>Why this person cannot go on this station at this hour, or null when it is fine.</summary>
        public string AssignBlockReason(string station, int hour, string empId, bool hasFryer) { return AssignBlockReason(Schedule, station, hour, empId, hasFryer); }

        /// <summary>The same rules on any grid (the hours draft has its own, step 6.18).</summary>
        public string AssignBlockReason(Schedule grid, string station, int hour, string empId, bool hasFryer)
        {
            if (hour < 0 || hour >= Schedule.Hours) return "That hour does not exist.";
            if (Array.IndexOf(Stations.Every, station) < 0) return "Unknown station.";
            if (station == Stations.Fryer && !hasFryer) return "You do not own a fryer yet.";
            if (!IsActive(station, hasFryer)) return Stations.Label(station) + " does not exist yet.";   // step 3.4
            Employee e = Find(empId);
            if (e == null) return "Unknown person.";
            if (e.AtStand) return e.Name + " runs the stand.";   // step 3.2
            if (e.OnTruck) return e.Name + " is on the truck today.";   // step 4.1
            if (e.SiteId.Length > 0) return e.Name + " works at " + Catalog.PlaceName(e.SiteId) + ".";   // step 5.1
            if (grid.At(station, hour) == empId) return null;
            if (!CanWork(e, hour)) return e.Name + " only works 09:00-17:00.";
            if (grid.IsBusy(empId, hour)) return e.Name + " is already working at " + GameClock.Format(hour * 60) + ".";
            if (grid.HoursOf(empId) >= Contracts.MaxHours(e))   // step 3.5: the contract sets the most hours
                return !e.IsRelative && e.Contract == Contracts.Part
                    ? e.Name + " is part-time: " + Balance.Hr.PartHours + " hours a day at most."
                    : e.Name + " already works " + Balance.Staff.MaxHoursPerDay + " hours, the most in a day. Empty one of their hours first.";
            return null;
        }

        /// <summary>Put a person on a station for one hour (replacing whoever was there). Returns false if not allowed.</summary>
        public bool Assign(string station, int hour, string empId, bool hasFryer)
        {
            if (AssignBlockReason(station, hour, empId, hasFryer) != null) return false;
            Schedule.Put(station, hour, empId);
            return true;
        }

        public void ClearHour(string station, int hour) { Schedule.Put(station, hour, ""); }

        /// <summary>Put a person on a station for a run of hours from "fromHour" (stops at the first thing that blocks them). Returns hours added.</summary>
        public int AssignRun(string station, int fromHour, int toHourExclusive, string empId, bool hasFryer)
        {
            int n = 0;
            for (int h = fromHour; h < toHourExclusive && h < Schedule.Hours; h++)
            {
                if (Schedule.At(station, h) == empId) continue;
                if (Schedule.At(station, h) != "") break;
                if (!Assign(station, h, empId, hasFryer)) break;
                n++;
            }
            return n;
        }

        /// <summary>
        /// Auto-fill (RULES §10): fills one station at a time, grill for every hour first, then counter,
        /// then fryer, so a small team covers the whole day before helpers are added. Only fills empty hours, up to the closing hour.
        /// </summary>
        public void AutoFill(int fromHour, bool hasFryer, int toHour = Schedule.Hours) { AutoFill(Schedule, fromHour, hasFryer, toHour); }

        public void AutoFill(Schedule grid, int fromHour, bool hasFryer, int toHour = Schedule.Hours)
        {
            string[] act = ActiveStations(hasFryer);
            for (int s = 0; s < act.Length; s++)
            {
                string st = act[s];
                for (int h = Math.Max(0, fromHour); h < Math.Min(Schedule.Hours, toHour); h++)
                {
                    if (grid.At(st, h) != "") continue;
                    Employee best = null;
                    for (int i = 0; i < People.Count; i++)
                    {
                        Employee e = People[i];
                        if (AssignBlockReason(grid, st, h, e.Id, hasFryer) != null) continue;
                        if (e.IsTemp && !TempFits(e, st)) continue;   // step 5.2
                        if (h > 0 && grid.At(st, h - 1) == e.Id) { best = e; break; }   // keep the same person going
                        if (best == null || Better(st, e, best)) best = e;
                    }
                    if (best != null) grid.Put(st, h, best.Id);
                }
            }
        }

        private static bool Better(string station, Employee a, Employee b)
        {
            int sa = Stations.IsServiceStation(station) ? a.Service : a.Cook;
            int sb = Stations.IsServiceStation(station) ? b.Service : b.Cook;
            if (sa != sb) return sa > sb;
            return a.Wage < b.Wage;
        }

        // ---------- the team (step 3.5) ----------

        /// <summary>HR office level 0-3: each level lifts every new applicant's skill base.</summary>
        public int HrLevel { get; internal set; }

        /// <summary>Places taken in the team limit: a part-timer takes half a one.</summary>
        public double TeamPlaces
        {
            get
            {
                double n = 0;
                for (int i = 0; i < People.Count; i++) if (People[i].SiteId.Length == 0 && !People[i].IsTemp) n += Contracts.Places(People[i]);   // step 5.1: the limit is per place; step 5.2: temps take none
                return n;
            }
        }

        /// <summary>
        /// Keep only the earliest hours of the base grid a person's contract allows. Returns the dropped hours as
        /// "13:00-17:00" (comma separated), or "" when nothing was dropped.
        /// </summary>
        internal string TrimHours(Employee e)
        {
            int max = Contracts.MaxHours(e), kept = 0;
            List<int> dropped = new List<int>();
            for (int h = 0; h < Schedule.Hours; h++)
            {
                string st = Schedule.StationOf(e.Id, h);
                if (st == "") continue;
                if (kept < max) { kept++; continue; }
                while (st != "") { Schedule.Put(st, h, ""); st = Schedule.StationOf(e.Id, h); }
                dropped.Add(h);
            }
            string text = "";
            for (int i = 0; i < dropped.Count; i++)
            {
                int j = i;
                while (j + 1 < dropped.Count && dropped[j + 1] == dropped[j] + 1) j++;
                text += (text == "" ? "" : ", ") + GameClock.Format(dropped[i] * 60) + "-" + GameClock.Format((dropped[j] + 1) * 60);
                i = j;
            }
            return text;
        }

        // ---------- hiring ----------

        /// <summary>Make one random applicant (RULES §10). Skills depend on reputation; wage on skills.</summary>
        public Employee MakeApplicant(Rng rng, double reputation, double skillBonus = 0.0)
        {
            double b = Balance.Staff.SkillBase + (reputation - Balance.Staff.ReputationBaseline) * Balance.Staff.SkillPerReputation + HrLevel * Balance.Staff.SkillPerHrLevel + skillBonus;
            Employee e = new Employee();
            e.Id = "emp" + (NextNumber++);
            e.Cook = RollSkill(rng, b);
            e.Service = RollSkill(rng, b);
            e.Charm = RollSkill(rng, b);
            List<string> free = new List<string>();
            for (int i = 0; i < StaffCatalog.FirstNames.Length; i++) if (!NameUsed(StaffCatalog.FirstNames[i])) free.Add(StaffCatalog.FirstNames[i]);
            e.Name = free.Count > 0 ? rng.Pick(free) : "Temp " + e.Id;
            e.Role = rng.Pick(StaffCatalog.Roles);
            e.Quirk = rng.Pick(StaffCatalog.ApplicantQuirks);
            e.Personality = rng.Pick(StaffCatalog.Personalities);
            e.Wage = RollWage(rng, e);
            e.DaysLeft = Balance.Staff.ApplicantDays;
            return e;
        }

        /// <summary>The wage for these skills, with the usual spread.</summary>
        private static double RollWage(Rng rng, Employee e)
        {
            return RoundWage(WageForSkills(e.Cook + e.Service + e.Charm) + rng.Range(-Balance.Staff.WageSpread, Balance.Staff.WageSpread));
        }

        internal static double WageForSkills(int points) { return Balance.Staff.WageBase + points * Balance.Staff.WagePerSkillPoint; }
        internal static double RoundWage(double raw) { return Math.Floor(raw / Balance.Staff.WageStep + 0.5) * Balance.Staff.WageStep; }

        /// <summary>Step 5.2: the agency's promise: one skill (the applicant dice pick which) of 4, sometimes 5. The wage follows the skills.</summary>
        private static void GiveStarSkill(Rng rng, Employee e)
        {
            int k = rng.Int(0, Skills.Ids.Length - 1);
            if ((k == 0 ? e.Cook : k == 1 ? e.Service : e.Charm) < Balance.Agency.StarSkill)
            {
                int v = rng.Chance(Balance.Agency.StarSkillHighChance) ? Balance.Agency.StarSkillHigh : Balance.Agency.StarSkill;
                if (k == 0) e.Cook = v; else if (k == 1) e.Service = v; else e.Charm = v;
            }
            e.Wage = RollWage(rng, e);
        }

        private static int RollSkill(Rng rng, double baseValue)
        {
            double v = baseValue + rng.Range(-Balance.Staff.SkillSpread, Balance.Staff.SkillSpread);
            int r = (int)Math.Floor(v + 0.5);
            return Math.Max(Balance.Staff.SkillMin, Math.Min(Balance.Staff.SkillMax, r));
        }

        private bool NameUsed(string n)
        {
            for (int i = 0; i < People.Count; i++) if (People[i].Name == n) return true;
            for (int i = 0; i < Applicants.Count; i++) if (Applicants[i].Name == n) return true;
            return false;
        }

        /// <summary>
        /// A new morning: applicants lose a day (and leave after 3), and the job ad that ran yesterday
        /// brings new applicants. Returns how many arrived.
        /// </summary>
        public int NewMorning(Rng rng, double reputation)
        {
            for (int i = Applicants.Count - 1; i >= 0; i--)
            {
                Applicants[i].DaysLeft--;
                if (Applicants[i].DaysLeft <= 0) Applicants.RemoveAt(i);
            }
            int arrived = 0;
            AdDef ad = StaffCatalog.Ad(PendingAdId);
            if (ad != null)
            {
                int n = rng.Int(ad.Min, ad.Max);
                for (int i = 0; i < n; i++)
                {
                    Employee a = MakeApplicant(rng, reputation, ad.SkillBonus);
                    if (ad.StarSkill) GiveStarSkill(rng, a);   // step 5.2
                    Applicants.Add(a);
                }
                arrived = n;
            }
            PendingAdId = "";
            return arrived;
        }

        /// <summary>Hire an applicant: they move onto the payroll (not yet scheduled).</summary>
        public Employee Hire(string applicantId)
        {
            Employee e = FindApplicant(applicantId);
            if (e == null) return null;
            Applicants.Remove(e);
            e.DaysLeft = 0;
            People.Add(e);
            MarkTodayDirty();   // a new hire is a cover candidate at once (step 2.1)
            return e;
        }

        /// <summary>Let someone go (never the relative). They also come off the schedule. Coworkers are upset (-5 morale) unless they quit by themselves.</summary>
        public bool LetGo(string empId, bool upsetOthers = true)
        {
            Employee e = Find(empId);
            if (e == null || e.IsRelative) return false;
            Schedule.Remove(empId);
            People.Remove(e);
            MarkTodayDirty();
            if (upsetOthers) AddMorale(Balance.Growth.MoraleCoworkerLeft);
            return true;
        }

        /// <summary>Change everybody's morale (hired people only), kept between 0 and 100.</summary>
        /// <summary>Step 7.2: the sandbox rule "staff trouble" is off.</summary>
        internal bool MoodOff;
        /// <summary>Step 7.3: the stand opens only in the evening, so the relative comes in then.</summary>
        internal bool RelativeAnyHour;
        internal bool CanWork(Employee e, int hour) { return e.CanWorkAt(hour) || (RelativeAnyHour && e.IsRelative); }

        internal void AddMorale(int delta)
        {
            if (MoodOff) return;
            for (int i = 0; i < People.Count; i++) if (!People[i].IsRelative && !People[i].IsTemp) People[i].Morale = Math.Max(0, Math.Min(100, People[i].Morale + delta));
        }

        // ---------- temps booked for tomorrow (step 5.2) ----------

        public int BookedCooks { get; internal set; }
        public int BookedServers { get; internal set; }
        internal void ClearTempBookings() { BookedCooks = 0; BookedServers = 0; }

        // ---------- saving ----------

        public void Save(SaveState s)
        {
            s.Staff.Clear();
            for (int i = 0; i < People.Count; i++) s.Staff.Add(People[i].ToSave());
            s.Applicants.Clear();
            for (int i = 0; i < Applicants.Count; i++) s.Applicants.Add(Applicants[i].ToSave());
            s.PendingAd = PendingAdId;
            s.NextStaffNumber = NextNumber;
            s.HrLevel = HrLevel;
            s.Agency = BookedCooks + BookedServers > 0 ? new AgencySave { Cooks = BookedCooks, Servers = BookedServers } : null;   // step 5.2
            Schedule.Save(s);
        }

        public void Load(SaveState s)
        {
            People.Clear();
            Applicants.Clear();
            for (int i = 0; i < s.Staff.Count; i++) People.Add(Employee.FromSave(s.Staff[i]));
            if (Find(RelativeId) == null) People.Insert(0, Employee.NewRelative());
            for (int i = 0; i < s.Applicants.Count; i++) Applicants.Add(Employee.FromSave(s.Applicants[i]));
            for (int i = 0; i < Applicants.Count; i++) Applicants[i].IsTemp = false;   // step 5.2
            BookedCooks = s.Agency == null ? 0 : Math.Max(0, Math.Min(Balance.Agency.TempMax, s.Agency.Cooks));
            BookedServers = s.Agency == null ? 0 : Math.Max(0, Math.Min(Balance.Agency.TempMax - BookedCooks, s.Agency.Servers));
            PendingAdId = StaffCatalog.Ad(s.PendingAd) != null ? s.PendingAd : "";
            NextNumber = Math.Max(1, s.NextStaffNumber);
            List<string> ids = new List<string>();
            for (int i = 0; i < People.Count; i++) ids.Add(People[i].Id);
            if (s.Schedule == null) DefaultSchedule();   // saves from before the schedule existed
            else Schedule.Load(s, ids);
            HrLevel = Math.Max(0, Math.Min(Balance.Hr.MaxLevel, s.HrLevel));
            for (int i = 0; i < People.Count; i++) if (People[i].Contract == Contracts.Part) TrimHours(People[i]);   // step 3.5
            MarkTodayDirty();
        }
    }
}
