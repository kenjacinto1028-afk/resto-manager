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

        /// <summary>Every station, in the order the schedule shows them and Auto-fill fills them.</summary>
        public static readonly string[] All = { Grill, Counter, Fryer };

        public static string Label(string id)
        {
            switch (id)
            {
                case Grill: return "Grill";
                case Counter: return "Counter";
                case Fryer: return "Fryer";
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
        /// <summary>You let them come in late: they work happier today (+0.3 to the ratings of guests they serve).</summary>
        public bool HappyToday;

        public bool IsRelative { get { return Id == "relative"; } }

        /// <summary>May this person be put on the schedule at this hour? (The relative only works 09:00-17:00.)</summary>
        public bool CanWorkAt(int hour)
        {
            if (Quirk == StaffCatalog.QuirkFamily) return hour >= Balance.Staff.FamilyFromHour && hour < Balance.Staff.FamilyToHour;
            return true;
        }

        public static Employee NewRelative() { return new Employee(); }

        public EmployeeSave ToSave()
        {
            return new EmployeeSave { Id = Id, Name = Name, Role = Role, Personality = Personality, Cook = Cook, Service = Service, Charm = Charm, Quirk = Quirk, Wage = Wage, DaysLeft = DaysLeft };
        }

        public static Employee FromSave(EmployeeSave s)
        {
            return new Employee
            {
                Id = s.Id, Name = s.Name, Role = s.Role, Personality = s.Personality,
                Cook = Clamp(s.Cook), Service = Clamp(s.Service), Charm = Clamp(s.Charm),
                Quirk = s.Quirk, Wage = s.Wage, DaysLeft = s.DaysLeft
            };
        }

        private static int Clamp(int v) { return Math.Max(Balance.Staff.SkillMin, Math.Min(Balance.Staff.SkillMax, v)); }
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
