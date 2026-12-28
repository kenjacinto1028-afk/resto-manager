using System;

namespace Cafe.Core
{
    /// <summary>How a person feels (step 2.1 section 5).</summary>
    public enum Mood { Happy, Okay, Unhappy }

    /// <summary>Stress bands (step 2.1 section 6).</summary>
    public enum StressBand { Fresh, Strained, Stressed, BurnedOut }

    /// <summary>A promotion title (step 2.1 section 7).</summary>
    public sealed class TitleDef
    {
        public string Id;
        public string Name;
        public double Wage;
        public string Needs;
        public string Effect;
    }

    /// <summary>Plain rules of staff growth: XP tables, moods, stress bands, titles. No state, no dice.</summary>
    public static class GrowthRules
    {
        public static readonly TitleDef[] Titles =
        {
            new TitleDef { Id = Balance.Growth.TitleLead, Name = "Shift lead", Wage = Balance.Growth.LeadWage,
                Needs = "any skill 4+, 60 hours worked", Effect = "Everyone else on duty works 5% faster. A late start costs 15 minutes, not 30." },
            new TitleDef { Id = Balance.Growth.TitleHead, Name = "Head cook", Wage = Balance.Growth.HeadWage,
                Needs = "Cook 5 (one per stand)", Effect = "Food quality +0.3 while on the grill or fryer." },
            new TitleDef { Id = Balance.Growth.TitleManager, Name = "Manager", Wage = Balance.Growth.ManagerWage,
                Needs = "Service 4, Charm 4, 150 hours, a restaurant", Effect = "Runs another restaurant while you are away. Works as usual where you are." },
        };

        public static TitleDef Title(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < Titles.Length; i++) if (Titles[i].Id == id) return Titles[i];
            return null;
        }

        public static string TitleName(string id) { TitleDef t = Title(id); return t == null ? "" : t.Name; }

        public static bool IsRestSetting(string id)
        {
            return id == Balance.Growth.RestFive || id == Balance.Growth.RestSix || id == Balance.Growth.RestManual;
        }

        public static string RestLabel(string id)
        {
            switch (id)
            {
                case Balance.Growth.RestSix: return "Day off after 6 days";
                case Balance.Growth.RestManual: return "Only when I say";
                default: return "Day off after 5 days";
            }
        }

        /// <summary>Days in a row after which the rest setting asks for a day off (0 = never).</summary>
        public static int RestAfter(string id)
        {
            if (id == Balance.Growth.RestManual) return 0;
            return id == Balance.Growth.RestSix ? Balance.Growth.RestAfterSix : Balance.Growth.RestAfterFive;
        }

        /// <summary>XP (hours) to go from this level to the next (0 at the top level).</summary>
        public static double XpNeeded(int level)
        {
            if (level < 1 || level >= Balance.Staff.SkillMax) return 0;
            return Balance.Growth.XpNeeded[level];
        }

        public static double PersonalityXp(string personality)
        {
            if (personality == "Ambitious") return Balance.Growth.AmbitiousXp;
            if (personality == "Laid-back") return Balance.Growth.LaidBackXp;
            return 1.0;
        }

        public static Mood MoodOf(Employee e)
        {
            if (e.IsRelative) return Mood.Okay;
            if (e.Morale >= Balance.Growth.MoraleHappyFrom) return Mood.Happy;
            if (e.Morale < Balance.Growth.MoraleUnhappyBelow) return Mood.Unhappy;
            return Mood.Okay;
        }

        public static string MoodFace(Mood m)
        {
            switch (m)
            {
                case Mood.Happy: return "\U0001F60A";
                case Mood.Unhappy: return "☹";
                default: return "\U0001F642";
            }
        }

        public static string MoodName(Mood m) { return m == Mood.Happy ? "Happy" : m == Mood.Unhappy ? "Unhappy" : "Okay"; }

        public static StressBand BandOf(Employee e)
        {
            if (e.IsRelative) return StressBand.Fresh;
            if (e.Stress >= Balance.Growth.StressMax - 1e-9) return StressBand.BurnedOut;
            if (e.Stress >= Balance.Growth.StressStressedFrom) return StressBand.Stressed;
            if (e.Stress >= Balance.Growth.StressStrainedFrom) return StressBand.Strained;
            return StressBand.Fresh;
        }

        public static string BandName(StressBand b)
        {
            switch (b)
            {
                case StressBand.Strained: return "Strained";
                case StressBand.Stressed: return "Stressed";
                case StressBand.BurnedOut: return "Burned out";
                default: return "Fresh";
            }
        }

        /// <summary>Time multiplier from mood and burnout (1 = no change; below 1 faster).</summary>
        public static double MoodFactor(Employee e)
        {
            double f = 1.0;
            Mood m = MoodOf(e);
            if (m == Mood.Happy) f *= Balance.Growth.HappyFactor;
            else if (m == Mood.Unhappy) f *= Balance.Growth.UnhappyFactor;
            if (BandOf(e) == StressBand.BurnedOut) f *= Balance.Growth.BurnedOutFactor;
            return f;
        }

        public static double WeekHours(Employee e)
        {
            double s = 0;
            for (int i = 0; i < e.Hours7.Count; i++) s += e.Hours7[i];
            return s;
        }
    }
}
