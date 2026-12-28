using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>The three work stations of the stand (RULES §7). Ids are strings so saves never break.</summary>
    public static class Stations
    {
        public const string Grill = "grill";
        public const string Counter = "counter";
        public const string Fryer = "fryer";
        // step 3.4: window 2 (needs the second till) and the waiters (restaurant only)
        public const string Grill2 = "grill2";
        public const string Counter2 = "counter2";
        public const string Fryer2 = "fryer2";
        public const string Waiter1 = "waiter1";
        public const string Waiter2 = "waiter2";
        public const string Waiter3 = "waiter3";
        public const string Waiter4 = "waiter4";   // step 5.4: only in an own building
        public const string Waiter5 = "waiter5";

        /// <summary>The stand's three stations, in the order the schedule shows them and Auto-fill fills them.</summary>
        public static readonly string[] All = { Grill, Counter, Fryer };

        /// <summary>Every station that can ever exist, in the order they are listed (step 3.4). Which ones exist now is <see cref="Roster.ActiveStations"/>.</summary>
        public static readonly string[] Every = { Grill, Counter, Fryer, Grill2, Counter2, Fryer2, Waiter1, Waiter2, Waiter3, Waiter4, Waiter5 };

        /// <summary>The waiter stations, in order.</summary>
        public static readonly string[] Waiters = { Waiter1, Waiter2, Waiter3, Waiter4, Waiter5 };

        public static bool IsWaiter(string id) { return id == Waiter1 || id == Waiter2 || id == Waiter3 || id == Waiter4 || id == Waiter5; }

        /// <summary>Stations that train Service and Charm (the counters and the waiters); the others train Cook.</summary>
        public static bool IsServiceStation(string id) { return id == Counter || id == Counter2 || IsWaiter(id); }

        public static string Label(string id)
        {
            switch (id)
            {
                case Grill: return "Grill";
                case Counter: return "Counter";
                case Fryer: return "Fryer";
                case Grill2: return "Grill 2";
                case Counter2: return "Counter 2";
                case Fryer2: return "Fryer 2";
                case Waiter1: return "Waiter 1";
                case Waiter2: return "Waiter 2";
                case Waiter3: return "Waiter 3";
                case Waiter4: return "Waiter 4";
                case Waiter5: return "Waiter 5";
                default: return id;
            }
        }
    }

    /// <summary>
    /// A person who works at the stand, with the three skills (1-5) from RULES §10: Cook, Service and
    /// Charm, a wage, a quirk and a personality. Your relative is the first one (Cook 2, Service 2,
    /// Charm 4, free, only 09:00-17:00). Other people start as applicants and are hired.
    /// </summary>
    public sealed class Employee
    {
        public string Id = "relative";
        public string Name = "Your relative";
        public string Role = "Family, helping out";
        public string Personality = "Cheerful";
        public int Cook = 2;
        public int Service = 2;
        public int Charm = 4;
        /// <summary>Quirk id: "family", "night", "early", "multi", "chatty", "blunt", "tidy" (RULES §10).</summary>
        public string Quirk = StaffCatalog.QuirkFamily;
        /// <summary>Dollars per hour on duty (night hours pay more).</summary>
        public double Wage = 0.0;
        /// <summary>Step 5.2: a one-day temp from the agency (gone after midnight). Saved.</summary>
        public bool IsTemp;
        /// <summary>Step 5.2: a cook temp (else a server temp).</summary>
        public bool TempCook { get { return Cook > Service; } }
        /// <summary>Applicants only: days left before they take another job (RULES §10: 3).</summary>
        public int DaysLeft;

        // ---- live values, recalculated by Roster.UpdateFactors (never saved) ----
        /// <summary>Time multiplier for cooking (below 1 = faster). Quirks, tiredness and night work.</summary>
        public double CookMult = 1.0;
        /// <summary>Time multiplier for orders and hand-offs (tiredness and night work).</summary>
        public double ServeMult = 1.0;
        /// <summary>True after 6 hours worked today (RULES §10).</summary>
        public bool Tired;
        /// <summary>Running late today (RULES §15 moment): not at the stand until <see cref="LateUntil"/>.</summary>
        public bool Away;
        /// <summary>Game minute they arrive when running late (0 = on time). Reset every morning.</summary>
        public double LateUntil;
        /// <summary>Step 3.2: this person runs the stand while you work at the restaurant (taken off the hour grid; never saved: it follows the city block).</summary>
        public bool AtStand;
        /// <summary>Step 4.1: away with the food truck today (off the hour grid like <see cref="AtStand"/>; never saved: the morning works it out again).</summary>
        public bool OnTruck;
        /// <summary>Step 5.1: the parked restaurant this person works at ("" = where you are). Saved.</summary>
        public string SiteId = "";
        /// <summary>Step 5.1: the place a planned move takes them to tonight ("" = none). Never saved.</summary>
        public string MovesTo = "";
        /// <summary>Step 5.1: the rating of the parked place they worked at today (for the good-day morale). Never saved.</summary>
        internal double SiteRating;
        /// <summary>Step 5.1: not on the grid of the place you are in: at the stand, on the truck, or at another restaurant.</summary>
        public bool OffGrid { get { return AtStand || OnTruck || SiteId.Length > 0 || Travelling; } }
        /// <summary>Step 9.2: the first day they work again after a trip to another city (0 = not on the road). <see cref="SiteId"/> is where they go. Saved.</summary>
        public int TravelUntil;
        public bool Travelling { get { return TravelUntil > 0; } }
        /// <summary>You let them come in late: they work happier today (+0.3 to the ratings of guests they serve).</summary>
        public bool HappyToday;
        /// <summary>Step 4.5: went home ill today (not at the station, still paid). Never saved.</summary>
        public bool SentHome;
        /// <summary>Step 4.5: days this person has worked, and the last day they asked for a raise in a moment (0 = never).</summary>
        public int DaysWorked, LastRaiseAskDay;

        // ---- step 2.1 staff growth (saved, see EmployeeSave) ----
        /// <summary>XP (in hours) towards the next level of each skill.</summary>
        public double XpCook, XpService, XpCharm;
        /// <summary>0-100, new hires 70. The relative has none.</summary>
        public int Morale = Balance.Growth.MoraleStart;
        /// <summary>0-100, starts at 0. The relative has none.</summary>
        public double Stress;
        /// <summary>Days worked in a row.</summary>
        public int Streak;
        /// <summary>Hours of the last 7 days, newest last.</summary>
        public readonly List<double> Hours7 = new List<double>();
        public double TotalHours;
        /// <summary>"" or a title id ("lead", "head", "manager").</summary>
        public string Title = "";
        /// <summary>Rest setting id: "after5", "after6" or "manual".</summary>
        public string RestSetting = Balance.Growth.RestFive;
        /// <summary>The "Day off tomorrow" switch.</summary>
        public bool OffTomorrow;
        /// <summary>Forced rest days left (burnout).</summary>
        public int ForcedRest;
        /// <summary>0 = no notice, else days left before they leave.</summary>
        public int NoticeDays;
        /// <summary>Raise they ask for (dollars per hour), 0 = no request.</summary>
        public double RaiseAsk;
        public int RaiseDays;
        /// <summary>Why they rest today: 0 working, 1 day off, 2 sick, 3 burned out, 4 training, 5 weekends only, 6 on a trip (saved; 6 is worked out again from the trip block).</summary>
        public int RestToday;

        // ---- step 3.5 contracts and training (saved; the relative has none of these) ----
        /// <summary>"full", "part" or "night" (see <see cref="Contracts"/>).</summary>
        public string Contract = Contracts.Full;
        /// <summary>Days left on the contract (1-14).</summary>
        public int ContractDays = Balance.Hr.ContractDays;
        /// <summary>Renew the contract by itself when it ends; off means they leave then.</summary>
        public bool Renew = true;
        /// <summary>"" or "cook", "service", "charm": training booked for tomorrow (or going on today, when <see cref="RestToday"/> is 4).</summary>
        public string TrainSkill = "";

        // ---- today's tallies (reset every morning, not saved) ----
        public double WorkedMinutes;
        public double NightMinutes;
        public double BusyMinutes;
        public int LevelsPending;

        public bool IsRelative { get { return Id == "relative"; } }
        public bool Resting { get { return RestToday != 0; } }
        /// <summary>Step 8.2: Milo only works Saturday and Sunday; other days are <see cref="RestToday"/> 5.</summary>
        public bool WeekendsOnly { get { return Id == "milo"; } }
        /// <summary>Away on a training day (step 3.5).</summary>
        public bool InTraining { get { return RestToday == 4; } }

        /// <summary>May this person be put on the schedule at this hour? (The relative only works 09:00-17:00.)</summary>
        public bool CanWorkAt(int hour)
        {
            if (Quirk == StaffCatalog.QuirkFamily) return hour >= Balance.Staff.FamilyFromHour && hour < Balance.Staff.FamilyToHour;
            return true;
        }

        public static Employee NewRelative() { return new Employee(); }

        public EmployeeSave ToSave()
        {
            EmployeeSave s = new EmployeeSave { Id = Id, Name = Name, Role = Role, Personality = Personality, Cook = Cook, Service = Service, Charm = Charm, Quirk = Quirk, Wage = Wage, DaysLeft = DaysLeft };
            s.GrowthV = 1;
            s.XpCook = XpCook; s.XpService = XpService; s.XpCharm = XpCharm;
            s.Morale = Morale; s.Stress = Stress; s.Streak = Streak;
            s.Hours7 = new List<double>(Hours7);
            s.TotalHours = TotalHours; s.Title = Title; s.Rest = RestSetting; s.OffTomorrow = OffTomorrow;
            s.DaysWorked = DaysWorked; s.LastRaiseAskDay = LastRaiseAskDay;   // step 4.5
            s.ForcedRest = ForcedRest; s.NoticeDays = NoticeDays; s.RaiseAsk = RaiseAsk; s.RaiseDays = RaiseDays; s.RestToday = RestToday;
            s.Contract = Contract; s.ContractDays = ContractDays; s.Renew = Renew; s.TrainSkill = TrainSkill; s.LevelsPending = LevelsPending;
            s.TravelUntil = TravelUntil;   // step 9.2
            s.SiteId = SiteId.Length > 0 ? SiteId : null;   // step 5.1
            s.Temp = IsTemp;   // step 5.2
            return s;
        }

        public static Employee FromSave(EmployeeSave s)
        {
            Employee e = new Employee
            {
                Id = s.Id, Name = s.Name, Role = s.Role, Personality = s.Personality,
                Cook = Clamp(s.Cook), Service = Clamp(s.Service), Charm = Clamp(s.Charm),
                Quirk = s.Quirk, Wage = s.Wage, DaysLeft = s.DaysLeft
            };
            e.IsTemp = s.Temp && !e.IsRelative;   // step 5.2
            e.TravelUntil = e.IsRelative ? 0 : Math.Max(0, s.TravelUntil);   // step 9.2
            e.SiteId = e.IsRelative || s.SiteId == null ? "" : s.SiteId;   // step 5.1 (checked against the parked places after loading)
            // step 3.5: old saves have none of these fields, so they load as full-time, 14 days, renew on
            e.Contract = Contracts.IsType(s.Contract) ? s.Contract : Contracts.Full;
            e.ContractDays = Math.Max(1, Math.Min(Balance.Hr.ContractDays, s.ContractDays));
            e.Renew = s.Renew;
            e.TrainSkill = Skills.Index(s.TrainSkill) >= 0 && !e.IsRelative ? s.TrainSkill : "";
            e.DaysWorked = e.IsRelative ? 0 : Math.Max(0, s.DaysWorked);   // step 4.5
            e.LastRaiseAskDay = e.IsRelative ? 0 : Math.Max(0, s.LastRaiseAskDay);
            e.LevelsPending = e.IsRelative ? 0 : Math.Max(0, Math.Min(8, s.LevelsPending));
            if (s.GrowthV < 1) return e;   // old save: XP 0, morale 70, stress 0, rest after 5 days
            e.XpCook = ClampXp(s.XpCook, e.Cook); e.XpService = ClampXp(s.XpService, e.Service); e.XpCharm = ClampXp(s.XpCharm, e.Charm);
            e.Morale = Math.Max(0, Math.Min(100, s.Morale));
            e.Stress = Math.Max(0, Math.Min(100, double.IsNaN(s.Stress) ? 0 : s.Stress));
            e.Streak = Math.Max(0, Math.Min(60, s.Streak));
            if (s.Hours7 != null)
                for (int i = Math.Max(0, s.Hours7.Count - 7); i < s.Hours7.Count; i++)
                    e.Hours7.Add(double.IsNaN(s.Hours7[i]) ? 0 : Math.Max(0, Math.Min(24, s.Hours7[i])));
            e.TotalHours = double.IsNaN(s.TotalHours) ? 0 : Math.Max(0, s.TotalHours);
            e.Title = GrowthRules.Title(s.Title) != null ? s.Title : "";
            e.RestSetting = GrowthRules.IsRestSetting(s.Rest) ? s.Rest : Balance.Growth.RestFive;
            e.OffTomorrow = s.OffTomorrow;
            e.ForcedRest = Math.Max(0, Math.Min(Balance.Growth.ForcedRestDays, s.ForcedRest));
            e.NoticeDays = Math.Max(0, Math.Min(Balance.Growth.QuitNoticeDays, s.NoticeDays));
            e.RaiseAsk = double.IsNaN(s.RaiseAsk) ? 0 : Math.Max(0, Math.Min(10, s.RaiseAsk));
            e.RaiseDays = e.RaiseAsk > 0 ? Math.Max(1, Math.Min(Balance.Growth.RaiseDays, s.RaiseDays)) : 0;
            e.RestToday = s.RestToday >= 1 && s.RestToday <= 3 ? s.RestToday : 0;
            if (s.RestToday == 4 && e.TrainSkill != "") e.RestToday = 4;   // step 3.5: a training day needs its skill
            if (s.RestToday == 5 && e.WeekendsOnly) e.RestToday = 5;   // step 8.2
            if (e.IsRelative) { e.Morale = Balance.Growth.MoraleStart; e.Stress = 0; e.Streak = 0; e.Title = ""; e.OffTomorrow = false; e.ForcedRest = 0; e.NoticeDays = 0; e.RaiseAsk = 0; e.RaiseDays = 0; e.RestToday = 0; }
            return e;
        }

        private static double ClampXp(double xp, int level)
        {
            if (double.IsNaN(xp)) return 0;
            return Math.Max(0, Math.Min(GrowthRules.XpNeeded(level), xp));
        }

        private static int Clamp(int v) { return Math.Max(Balance.Staff.SkillMin, Math.Min(Balance.Staff.SkillMax, v)); }
    }

    /// <summary>The three skills by id and number (step 3.5 training): 0 Cook, 1 Service, 2 Charm.</summary>
    public static class Skills
    {
        public static readonly string[] Ids = { "cook", "service", "charm" };
        public static readonly string[] Names = { "Cook", "Service", "Charm" };
        public static int Index(string id) { return Array.IndexOf(Ids, id); }
    }

    /// <summary>Who is working at which station right now. Lead cooks (and, alone, does everything).</summary>
    public sealed class Crew
    {
        /// <summary>The grill person (or counter, or fryer person when the grill is empty). When alone, does everything.</summary>
        public Employee Lead;
        /// <summary>Counter helper (orders, drinks, hand-off), or null.</summary>
        public Employee Helper;
        /// <summary>Dedicated fryer person, or null.</summary>
        public Employee Fry;
    }
}
