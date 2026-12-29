using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// Step 5.2 (docs/specs/5.2-importer-agency.md): one-day temps from the hiring agency, and the two things the specialty
    /// importer sells (the wagyu burger and craft soda). Own dice only: a game that books no temp and sells no import plays as before.
    /// </summary>
    public sealed partial class Simulation
    {
        public const string CookTemp = "cook", ServerTemp = "server";
        public const string AgencyLockedText = "Unlocks with Chapter 5";
        public const string TempOnlyText = "Temps work for one day only.";
        public const string TempsFullText = "Two temps are booked already.";
        public const string TempSuffix = " (temp)";

        public bool AgencyUnlocked { get { return State.UnlockChapters >= Balance.Agency.UnlockChapters; } }

        // ---------- booking ----------

        public int TempsBooked(string role) { return role == CookTemp ? State.Staff.BookedCooks : role == ServerTemp ? State.Staff.BookedServers : 0; }
        public int TempsBookedTotal { get { return State.Staff.BookedCooks + State.Staff.BookedServers; } }

        /// <summary>Dollars per hour: twice the usual wage for the temp's skills (the same for both kinds; no night extra).</summary>
        public double TempWage(string role)
        {
            int points = Balance.Agency.TempSkill + 2 * Balance.Agency.TempOtherSkill;
            return Roster.RoundWage(Balance.Agency.TempWageFactor * Roster.WageForSkills(points));
        }

        /// <summary>What a full day costs (the bill follows the hours on the grid).</summary>
        public double TempPrice(string role) { return TempWage(role) * Balance.Agency.TempHours; }

        public string TempBlockReason(string role)
        {
            if (role != CookTemp && role != ServerTemp) return "Unknown temp.";
            if (!AgencyUnlocked) return AgencyLockedText;
            if (Phase == DayPhase.GameOver) return "The bank has closed the stand.";
            if (TempsBookedTotal >= Balance.Agency.TempMax) return TempsFullText;
            if (StaffCapReason() != null) return StaffCapReason();   // step 7.3
            return null;
        }

        /// <summary>Book a temp for tomorrow (paid at tomorrow's midnight, by the hour).</summary>
        public bool BookTemp(string role)
        {
            if (TempBlockReason(role) != null) return false;
            if (role == CookTemp) State.Staff.BookedCooks++; else State.Staff.BookedServers++;
            Events.RaiseNotice("A " + role + " temp is booked for tomorrow.");
            return true;
        }

        public string CancelTempBlockReason(string role)
        {
            if (Phase == DayPhase.GameOver) return "The bank has closed the stand.";
            return TempsBooked(role) > 0 ? null : "None is booked.";
        }

        /// <summary>Cancelling before midnight is free.</summary>
        public bool CancelTemp(string role)
        {
            if (CancelTempBlockReason(role) != null) return false;
            if (role == CookTemp) State.Staff.BookedCooks--; else State.Staff.BookedServers--;
            Events.RaiseNotice("The " + role + " temp is cancelled.");
            return true;
        }

        // ---------- the day ----------

        /// <summary>The new day: the booked temps join and get their hours.</summary>
        private void TempMorning()
        {
            if (TempsBookedTotal == 0) return;
            Roster st = State.Staff;
            List<Employee> temps = new List<Employee>();
            Rng rng;
            unchecked { rng = new Rng(State.Rng.State ^ ((uint)State.Day * 0x9E3779B1u) ^ 0x7E3D5A11u); }   // own dice for the names
            for (int i = 0; i < st.BookedCooks + st.BookedServers; i++)
            {
                bool cook = i < st.BookedCooks;
                List<string> free = new List<string>();
                foreach (string n in StaffCatalog.FirstNames)
                    if (!st.People.Exists(p => p.Name == n || p.Name == n + TempSuffix) && !st.Applicants.Exists(p => p.Name == n)) free.Add(n);
                Employee e = new Employee
                {
                    Id = "temp" + State.Day + "_" + i,
                    Name = (free.Count > 0 ? rng.Pick(free) : "Agency " + (i + 1)) + TempSuffix,
                    Role = cook ? "Temp cook" : "Temp server", Personality = "Calm", Quirk = "",
                    Cook = cook ? Balance.Agency.TempSkill : Balance.Agency.TempOtherSkill,
                    Service = cook ? Balance.Agency.TempOtherSkill : Balance.Agency.TempSkill,
                    Charm = Balance.Agency.TempOtherSkill,
                    Wage = TempWage(cook ? CookTemp : ServerTemp), IsTemp = true
                };
                st.People.Add(e);
                temps.Add(e);
            }
            st.ClearTempBookings();
            // someone of the temp's kind rests: no hours of their own, they cover (Roster.BestCover picks a temp first)
            foreach (Employee e in temps) if (!KindRests(e)) GiveTempHours(e);
            st.MarkTodayDirty();
            // nothing was left to cover: the free hours instead
            foreach (Employee e in temps) if (st.Today.HoursOf(e.Id) == 0 && st.Schedule.HoursOf(e.Id) == 0) GiveTempHours(e);
            foreach (Employee e in temps)
                Events.RaiseNotice(st.Today.HoursOf(e.Id) == 0 ? e.Name + " has no hours yet. See Team, Hours." : e.Name + " is in for the day.");
        }

        private bool KindRests(Employee temp)
        {
            Roster st = State.Staff;
            foreach (Employee p in st.People)
            {
                if (p.IsRelative || p.IsTemp || !p.Resting || p.OffGrid) continue;
                foreach (string s in st.ActiveStations(HasFryer))
                    if (Roster.TempFits(temp, s))
                        for (int h = 0; h < Schedule.Hours; h++) if (st.Schedule.At(s, h) == p.Id) return true;
            }
            return false;
        }

        /// <summary>Up to 8 empty hours in a row from the opening hour, on the matching station with the most empty hours. Nobody's hours are overwritten.</summary>
        private void GiveTempHours(Employee e)
        {
            Roster st = State.Staff;
            int open = State.Clock.PlannedOpenMinute / 60, close = Math.Min(Schedule.Hours, (State.Clock.WantedCloseMinute + 59) / 60);
            string best = null;
            int most = 0;
            foreach (string s in st.ActiveStations(HasFryer))
            {
                if (!Roster.TempFits(e, s)) continue;
                int n = 0;
                for (int h = open; h < close; h++) if (st.Schedule.At(s, h) == "") n++;
                if (n > most) { most = n; best = s; }
            }
            if (best == null) return;
            int at = open;
            while (at < close && st.Schedule.At(best, at) != "") at++;
            for (int n = 0; at < close && n < Balance.Agency.TempHours && st.Schedule.At(best, at) == ""; at++, n++) st.Schedule.Put(best, at, e.Id);
        }

        /// <summary>Midnight: each temp is paid for the hours on today's grid (or worked, if more; a few minutes past closing are not another hour), and is gone.</summary>
        private void TempMidnight()
        {
            Roster st = State.Staff;
            List<Employee> temps = st.People.FindAll(e => e.IsTemp);
            if (temps.Count == 0) return;
            List<int> hours = new List<int>();   // all worked out before anybody leaves (leaving reshuffles the covers)
            foreach (Employee e in temps) hours.Add(Math.Max(st.Today.HoursOf(e.Id), (int)Math.Ceiling((e.WorkedMinutes - Balance.Agency.GraceMinutes) / 60.0)));
            for (int i = 0; i < temps.Count; i++)
            {
                Employee e = temps[i];
                double pay = e.Wage * hours[i];
                if (pay > 0)
                {
                    State.Wallet.Spend(pay);
                    State.Ledger.Wages += pay;
                }
                string name = e.Name.EndsWith(TempSuffix, StringComparison.Ordinal) ? e.Name.Substring(0, e.Name.Length - TempSuffix.Length) : e.Name;
                Stats.StaffLines.Add("Temp: " + name + ", " + hours[i] + " h, " + Wallet.Money(pay) + ".");
            }
            foreach (Employee e in temps) { st.Schedule.Remove(e.Id); st.People.Remove(e); }
            st.MarkTodayDirty();
        }

        // ---------- the to-do line ----------

        /// <summary>"Sam is away tomorrow and nobody can cover. Book a temp?", or "" when there is nothing to say (spec §7).</summary>
        public string TempSuggestion()
        {
            if (!AgencyUnlocked || Phase == DayPhase.GameOver || TempsBookedTotal > 0) return "";
            Roster st = State.Staff;
            List<Employee> away = st.People.FindAll(e => !e.IsRelative && !e.IsTemp && !e.OffGrid && (e.RestToday == 2 || AwayTomorrow(e)));
            if (away.Count == 0) return "";
            string[] stations = st.ActiveStations(HasFryer);
            Dictionary<string, int> extra = new Dictionary<string, int>();   // cover hours already given out in this count
            int open = State.Clock.PlannedOpenMinute / 60, close = Math.Min(Schedule.Hours, (State.Clock.WantedCloseMinute + 59) / 60);
            for (int h = open; h < close; h++)
            {
                HashSet<string> used = new HashSet<string>();
                foreach (Employee a in away)
                {
                    string s = st.Schedule.StationOf(a.Id, h);
                    if (s == "" || Array.IndexOf(stations, s) < 0) continue;
                    Employee cover = null;
                    foreach (Employee c in st.People)
                    {
                        int more;
                        extra.TryGetValue(c.Id, out more);
                        if (c.IsTemp || c.OffGrid || away.Contains(c) || used.Contains(c.Id) || !st.CanWork(c, h) || st.Schedule.IsBusy(c.Id, h)
                            || st.Schedule.HoursOf(c.Id) + more >= Math.Min(Balance.Growth.CoverMaxHours, Contracts.MaxHours(c))) continue;
                        cover = c;
                        break;
                    }
                    if (cover == null) return a.Name + (a.RestToday == 2 ? " is sick" : " is away tomorrow") + " and nobody can cover. Book a temp?";
                    int n;
                    extra.TryGetValue(cover.Id, out n);
                    extra[cover.Id] = n + 1;
                    used.Add(cover.Id);
                }
            }
            return "";
        }

        private bool AwayTomorrow(Employee e)
        {
            bool day = Phase == DayPhase.Open;
            if (State.Trips.Away(e.Id, State.Day + 1)) return true;   // step 11.3
            if (e.ForcedRest > (day && e.RestToday == 3 ? 1 : 0) || e.OffTomorrow || (e.TrainSkill != "" && !e.InTraining)) return true;
            int after = GrowthRules.RestAfter(e.RestSetting);
            if (after <= 0) return false;
            int streak = !day ? e.Streak : e.Resting ? 0 : e.Streak + (State.Staff.Today.HoursOf(e.Id) > 0 ? 1 : 0);
            return streak >= after;
        }

        // ---------- the specialty importer ----------

        /// <summary>The wagyu burger is on sale and there is a patty for it.</summary>
        internal bool WagyuLeft() { return Sellable(Catalog.WagyuBurger) && Avail(Catalog.WagyuBurger) > 0; }

        /// <summary>Craft soda is on sale and in stock.</summary>
        internal bool CraftSodaLeft() { return Sellable(Catalog.CraftSoda) && State.Stock.Qty(Catalog.CraftSoda) > 0; }

        /// <summary>Does this burger wish take the wagyu? A guest's own die (like the taste): the main Rng is never touched.</summary>
        internal bool RollWagyu(int guestId) { return GuestDie(guestId, 0x57A69121u).Chance(Balance.Import.WagyuShare * DishPriceFactor(Catalog.Item(Catalog.WagyuBurger))); }

        /// <summary>Does this soda drinker take the craft one?</summary>
        internal bool RollCraftSoda(int guestId) { return GuestDie(guestId, 0x50DAC0DAu).Chance(Balance.Import.CraftSodaShare * DishPriceFactor(Catalog.Item(Catalog.CraftSoda))); }

        private Rng GuestDie(int guestId, uint salt)
        {
            uint seed;
            unchecked { seed = _tasteSeed ^ ((uint)State.Day * 0x9E3779B1u) ^ ((uint)guestId * 0x85EBCA6Bu) ^ salt; }
            Rng r = new Rng(seed);
            r.NextUInt();
            return r;
        }
    }
}
