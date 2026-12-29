using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// Step 3.5 (docs/specs/3.5-hr-contracts.md): the three contract types and what they mean. Plain rules only:
    /// no state, no dice. The per-person contract lives on <see cref="Employee"/>. The relative has no contract.
    /// </summary>
    public static class Contracts
    {
        public const string Full = "full";
        public const string Part = "part";
        public const string Night = "night";

        public static readonly string[] All = { Full, Part, Night };

        public static bool IsType(string id) { return id == Full || id == Part || id == Night; }

        public static string Name(string id) { return id == Part ? "Part-time" : id == Night ? "Night" : "Full-time"; }

        /// <summary>The most hours a day this person may work (the relative: the usual 8).</summary>
        public static int MaxHours(Employee e) { return !e.IsRelative && e.Contract == Part ? Balance.Hr.PartHours : Balance.Staff.MaxHoursPerDay; }

        public static int MaxHoursOf(string type) { return type == Part ? Balance.Hr.PartHours : Balance.Staff.MaxHoursPerDay; }

        /// <summary>Places a contract type takes in the team limit.</summary>
        public static double PlaceOf(string type) { return type == Part ? Balance.Hr.PartPlace : 1.0; }

        public static double Places(Employee e) { return e.IsRelative ? 1.0 : PlaceOf(e.Contract); }

        /// <summary>The extra dollars per hour a contract type adds to the wage.</summary>
        public static double WageExtra(string type) { return type == Night ? Balance.Hr.NightWage : 0.0; }

        /// <summary>Night contract: no night slowdown and no morale lost for night hours.</summary>
        public static bool OnNights(Employee e) { return !e.IsRelative && e.Contract == Night; }

        /// <summary>"3.5", or "3" when there is no half.</summary>
        public static string PlacesText(double places) { return places.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture); }
    }
}
