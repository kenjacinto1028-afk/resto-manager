using System;

namespace Cafe.Core
{
    /// <summary>
    /// The health inspector's plan and the grade sticker (step 2.5, spec docs/specs/2.5-health-inspector.md). Saved in the "inspector" block.
    /// "Used a bad batch" is not kept here: it is step 2.3's <see cref="SupplierBook.UsedBadBatchDay"/>.
    /// </summary>
    public sealed class InspectorState
    {
        /// <summary>Day of the planned visit (0 = nothing planned).</summary>
        public int NextDay;
        /// <summary>Minute of the day of the planned visit (660-960).</summary>
        public int NextMinute;
        /// <summary>The sticker: "" (none yet), "A", "B", "C" or "F" (Fail).</summary>
        public string Grade = "";
        /// <summary>The day of the last visit (0 = never).</summary>
        public int LastDay;
        /// <summary>The planned visit was already moved sooner once.</summary>
        public bool MovedSooner;

        public bool IsDefault { get { return NextDay == 0 && NextMinute == 0 && Grade.Length == 0 && LastDay == 0 && !MovedSooner; } }

        /// <summary>Human text of the sticker: "A", "B", "C", "Fail" or "" (none).</summary>
        public static string GradeText(string grade) { return grade == "F" ? "Fail" : (grade ?? ""); }

        internal void Save(SaveState s)
        {
            if (IsDefault) { s.Inspector = null; return; }
            s.Inspector = new InspectorSave { NextDay = NextDay, NextMinute = NextMinute, Grade = Grade, LastDay = LastDay, MovedSooner = MovedSooner };
        }

        /// <summary>Restore from a save. Silly values are fixed: days 0 or more, a planned day not in the past nor more than 20 days ahead, minute 11:00-16:00, unknown grade forgotten.</summary>
        internal void Load(SaveState s, int day)
        {
            NextDay = 0; NextMinute = 0; Grade = ""; LastDay = 0; MovedSooner = false;
            InspectorSave o = s.Inspector;
            if (o == null) return;
            NextDay = Math.Max(0, o.NextDay);
            if (NextDay > 0) NextDay = Math.Max(day, Math.Min(day + Balance.Inspector.MaxAheadDays, NextDay));
            NextMinute = NextDay > 0 ? Math.Max(Balance.Inspector.FromMinute, Math.Min(Balance.Inspector.ToMinute, o.NextMinute)) : 0;
            string g = o.Grade ?? "";
            Grade = g == "A" || g == "B" || g == "C" || g == "F" ? g : "";
            LastDay = Math.Max(0, Math.Min(day, o.LastDay));
            MovedSooner = o.MovedSooner && NextDay > 0;
        }
    }
}
