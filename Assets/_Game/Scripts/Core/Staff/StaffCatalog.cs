using System;

namespace Cafe.Core
{
    /// <summary>One quirk (RULES §10 table). Ids are strings so saves never break.</summary>
    public sealed class QuirkDef
    {
        public string Id;
        public string Name;
        public string Description;
    }

    /// <summary>A way to look for staff (RULES §10 "Job ads").</summary>
    public sealed class AdDef
    {
        public string Id;
        public string Name;
        public double Cost;
        public int Min;
        public int Max;
        public string Description;
        /// <summary>Step 3.5: added to the skill base of the applicants this ad brings.</summary>
        public double SkillBonus;
        /// <summary>Step 3.5: only after HR unlocks.</summary>
        public bool NeedsHr;
        /// <summary>Step 5.2: chapters that must be completed (0 = no limit).</summary>
        public int UnlockChapters;
        /// <summary>Step 5.2: every applicant has one skill of 4 or more (the hiring agency).</summary>
        public bool StarSkill;
    }

    /// <summary>The data tables of the staff system: quirks, personalities, roles, names and job ads.</summary>
    public static class StaffCatalog
    {
        public const string QuirkFamily = "family";
        public const string QuirkNightOwl = "night";
        public const string QuirkEarlyBird = "early";
        public const string QuirkMultitasker = "multi";
        public const string QuirkChatterbox = "chatty";
        public const string QuirkNoSmallTalk = "blunt";
        public const string QuirkTidy = "tidy";

        public const string AdWindow = "window";
        public const string AdPaper = "paper";
        public const string AdFair = "fair";   // step 3.5
        public const string AdAgency = "agency";   // step 5.2

        public static readonly QuirkDef[] Quirks =
        {
            new QuirkDef { Id = QuirkFamily, Name = "Family", Description = "Works for free, only between 09:00 and 17:00." },
            new QuirkDef { Id = QuirkNightOwl, Name = "Night owl", Description = "Grills 25% faster after 18:00 (and before 06:00)." },
            new QuirkDef { Id = QuirkEarlyBird, Name = "Early bird", Description = "Grills 25% faster from 06:00 to 12:00." },
            new QuirkDef { Id = QuirkMultitasker, Name = "Multitasker", Description = "At the counter, drinks add almost no wait." },
            new QuirkDef { Id = QuirkChatterbox, Name = "Chatterbox", Description = "Guests love the chat (better ratings), but orders take longer." },
            new QuirkDef { Id = QuirkNoSmallTalk, Name = "No small talk", Description = "Quick at the counter, but guests rate a little lower." },
            new QuirkDef { Id = QuirkTidy, Name = "Tidy", Description = "Food in the warmer stays fresh longer (+15 minutes, fries +10)." },
        };

        /// <summary>Quirks a random applicant can have (everything except Family).</summary>
        public static readonly string[] ApplicantQuirks =
        {
            QuirkNightOwl, QuirkEarlyBird, QuirkMultitasker, QuirkChatterbox, QuirkNoSmallTalk, QuirkTidy
        };

        public static readonly string[] Personalities = { "Cheerful", "Calm", "Ambitious", "Shy", "Laid-back", "Perfectionist" };

        public static string PersonalityText(string p)
        {
            switch (p)
            {
                case "Cheerful": return "Always smiling, even in a long line.";
                case "Calm": return "Never flustered by a rush.";
                case "Ambitious": return "Wants to run their own place one day.";
                case "Shy": return "Quiet with guests, happiest at the grill.";
                case "Laid-back": return "Easy-going; would rather sleep in.";
                case "Perfectionist": return "Every bun lined up just so.";
                default: return "";
            }
        }

        public static readonly string[] Roles =
        {
            "Student", "Career changer", "Retired cook", "Part-timer", "Barista", "Ex-waiter", "Food-truck veteran", "Graduate"
        };

        public static readonly string[] FirstNames =
        {
            "Theo", "Jo", "Mara", "Ravi", "Bea", "Luca", "Ines", "Kai", "Noor", "Otto", "Sana", "Tomas",
            "Mei", "Dev", "Ada", "Rui", "Lola", "Femi", "Hugo", "Zara", "Ike", "Wanda", "Pavel", "Rina"
        };

        public static readonly AdDef[] Ads =
        {
            new AdDef { Id = AdWindow, Name = "Note in the window", Cost = Balance.Staff.WindowAdCost, Min = Balance.Staff.WindowAdMin, Max = Balance.Staff.WindowAdMax,
                        Description = "Free. 1-2 applicants tomorrow." },
            new AdDef { Id = AdPaper, Name = "Newspaper ad", Cost = Balance.Staff.PaperAdCost, Min = Balance.Staff.PaperAdMin, Max = Balance.Staff.PaperAdMax,
                        Description = "$20. 3-5 applicants tomorrow." },
            new AdDef { Id = AdFair, Name = "Job fair", Cost = Balance.Hr.FairCost, Min = Balance.Hr.FairMin, Max = Balance.Hr.FairMax, SkillBonus = Balance.Hr.FairSkill, NeedsHr = true,
                        Description = "$60. 5-8 better applicants tomorrow." },
            new AdDef { Id = AdAgency, Name = "Hiring agency", Cost = Balance.Agency.AdCost, Min = Balance.Agency.Applicants, Max = Balance.Agency.Applicants, NeedsHr = true, UnlockChapters = Balance.Agency.UnlockChapters, StarSkill = true,
                        Description = "$150. 3 applicants tomorrow, each with one skill of 4 or more." },   // step 5.2
        };

        public static QuirkDef Quirk(string id)
        {
            for (int i = 0; i < Quirks.Length; i++) if (Quirks[i].Id == id) return Quirks[i];
            return null;
        }

        public static string QuirkName(string id)
        {
            QuirkDef q = Quirk(id);
            return q == null ? "None" : q.Name;
        }

        public static AdDef Ad(string id)
        {
            for (int i = 0; i < Ads.Length; i++) if (Ads[i].Id == id) return Ads[i];
            return null;
        }
    }
}
