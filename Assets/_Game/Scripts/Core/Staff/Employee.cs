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
    }

    /// <summary>
    /// A person who works at the stand, with the three skills (1-5) from RULES §10: Cook, Service and
    /// Charm. In Phase 0.1 only your relative exists (Cook 2, Service 2, Charm 4, works for free
    /// 09:00-17:00). Phase 0.2 adds hiring, wages, quirks and schedules on top of this class.
    /// </summary>
    public sealed class Employee
    {
        public string Id = "relative";
        public string Name = "Your relative";
        public int Cook = 2;
        public int Service = 2;
        public int Charm = 4;
        /// <summary>Quirk id: "", "family", "night", "early", "multi", "chatty", "blunt", "tidy" (RULES §10).</summary>
        public string Quirk = "family";
        public double Wage = 0.0;
        public int ShiftStartHour = 9;
        public int ShiftEndHour = 17;

        public bool OnDuty(int hour) { return hour >= ShiftStartHour && hour < ShiftEndHour; }

        public static Employee NewRelative() { return new Employee(); }

        public EmployeeSave ToSave()
        {
            return new EmployeeSave { Id = Id, Name = Name, Cook = Cook, Service = Service, Charm = Charm, Quirk = Quirk, Wage = Wage, ShiftStartHour = ShiftStartHour, ShiftEndHour = ShiftEndHour };
        }

        public static Employee FromSave(EmployeeSave s)
        {
            return new Employee { Id = s.Id, Name = s.Name, Cook = s.Cook, Service = s.Service, Charm = s.Charm, Quirk = s.Quirk, Wage = s.Wage, ShiftStartHour = s.ShiftStartHour, ShiftEndHour = s.ShiftEndHour };
        }
    }

    /// <summary>Who is working at which station right now. Lead cooks (and, alone, does everything).</summary>
    public sealed class Crew
    {
        /// <summary>The grill person. When alone, does everything.</summary>
        public Employee Lead;
        /// <summary>Counter helper (orders, drinks, hand-off), or null.</summary>
        public Employee Helper;
        /// <summary>Dedicated fryer person, or null.</summary>
        public Employee Fry;
    }

    /// <summary>
    /// The list of people who work for you plus a simple way to turn "what hour is it" into a Crew.
    /// Phase 0.2 will replace the simple rules inside <see cref="CrewAt"/> with the real schedule grid.
    /// </summary>
    public sealed class Roster
    {
        public readonly List<Employee> People = new List<Employee>();

        public static Roster NewGame()
        {
            Roster r = new Roster();
            r.People.Add(Employee.NewRelative());
            return r;
        }

        /// <summary>The last hour (exclusive) that someone is scheduled, starting from the opening hour.</summary>
        public int CoverEndHour(int openHour)
        {
            int h = openHour;
            while (h < 24 && AnyoneOn(h)) h++;
            return h;
        }

        private bool AnyoneOn(int hour)
        {
            for (int i = 0; i < People.Count; i++) if (People[i].OnDuty(hour)) return true;
            return false;
        }

        /// <summary>The crew for a given hour. If nobody is scheduled (e.g. finishing the line after the shift), the first person stays on.</summary>
        public Crew CrewAt(int hour, bool hasFryer)
        {
            List<Employee> duty = new List<Employee>();
            for (int i = 0; i < People.Count; i++) if (People[i].OnDuty(hour)) duty.Add(People[i]);
            if (duty.Count == 0 && People.Count > 0) duty.Add(People[0]);
            Crew c = new Crew();
            if (duty.Count > 0) c.Lead = duty[0];
            if (duty.Count > 1) c.Helper = duty[1];
            if (hasFryer && duty.Count > 2) c.Fry = duty[2];
            return c;
        }

        public void Save(SaveState s)
        {
            s.Staff.Clear();
            for (int i = 0; i < People.Count; i++) s.Staff.Add(People[i].ToSave());
        }

        public void Load(SaveState s)
        {
            People.Clear();
            for (int i = 0; i < s.Staff.Count; i++) People.Add(Employee.FromSave(s.Staff[i]));
            if (People.Count == 0) People.Add(Employee.NewRelative());
        }
    }
}
