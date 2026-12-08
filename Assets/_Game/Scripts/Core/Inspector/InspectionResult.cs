using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>What the health inspector found on one visit (step 2.5).</summary>
    public sealed class InspectionResult
    {
        /// <summary>"A", "B", "C" or "F".</summary>
        public string Grade = "A";
        /// <summary>0-100.</summary>
        public int Score;
        public double Cleanliness;
        public int Messes;
        public int StalePortions;
        /// <summary>The warmer item with the most stale portions, or null.</summary>
        public string StaleItem;
        public bool BadBatch;
        public bool OldStock;
        public double Fine;
        /// <summary>Short reasons in the order of the report line ("1 mess", "1 stale hot dog", ...). Empty on a clean visit.</summary>
        public readonly List<string> Parts = new List<string>();
        /// <summary>The biggest reason as a phrase for the notice ("sticky tables and stale fries in the warmer"), or "".</summary>
        public string Biggest = "";

        public bool Failed { get { return Grade == "F"; } }
        public string GradeText { get { return InspectorState.GradeText(Grade); } }

        /// <summary>"Grade B" or "Fail".</summary>
        public string GradeLabel { get { return Failed ? "Fail" : "Grade " + Grade; } }

        public static string GradeFor(int score)
        {
            if (score >= Balance.Inspector.GradeA) return "A";
            if (score >= Balance.Inspector.GradeB) return "B";
            if (score >= Balance.Inspector.GradeC) return "C";
            return "F";
        }

        /// <summary>The stop-chance multiplier a sticker gives ("" = no sticker = 1).</summary>
        public static double StopMultiplier(string grade)
        {
            switch (grade)
            {
                case "A": return Balance.Inspector.StopA;
                case "B": return Balance.Inspector.StopB;
                case "C": return Balance.Inspector.StopC;
                case "F": return Balance.Inspector.StopFail;
                default: return 1.0;
            }
        }

        /// <summary>The Day summary line: "Health inspection: Grade B (score 78: 1 mess, 1 stale hot dog)."</summary>
        public string ReportLine
        {
            get
            {
                string s = "Health inspection: " + GradeLabel + " (score " + Score + (Parts.Count > 0 ? ": " + string.Join(", ", Parts.ToArray()) : "") + ").";
                if (Fine > 0) s += " Fined " + Wallet.Money(Fine) + ", the stand was closed for the rest of the day.";
                return s;
            }
        }

        /// <summary>The notice at the visit: "The health inspector came by: Grade A!" or "...: Grade C: sticky tables and stale fries in the warmer."</summary>
        public string Notice
        {
            get
            {
                if (Grade == "A" || Biggest.Length == 0) return "The health inspector came by: " + GradeLabel + (Failed ? "." : "!");
                return "The health inspector came by. " + GradeLabel + ": " + Biggest + ".";
            }
        }
    }
}
