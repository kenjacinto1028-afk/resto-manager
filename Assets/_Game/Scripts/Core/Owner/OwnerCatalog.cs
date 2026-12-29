using System.Globalization;

namespace Cafe.Core
{
    /// <summary>Step 5B.1: one owner skill. Each path is a ladder in table order: a skill needs the one above it.</summary>
    public sealed class OwnerSkillDef
    {
        public string Id;            // saved in files, never change
        public string Path;          // "chef", "host", "tycoon"
        public string Name;
        public int Cost;
        public string Effect;        // plain words, for the card
    }

    /// <summary>Step 5B.1: the three paths (spec docs/specs/5b.1-owner-skills.md). Numbers: <see cref="Balance.Owner"/>.</summary>
    public static class OwnerCatalog
    {
        public const string Chef = "chef", Host = "host", Tycoon = "tycoon";
        public const string Chef1 = "chef1", Chef2 = "chef2", Chef3 = "chef3", Chef4 = "chef4", Chef5 = "chef5";
        public const string Host1 = "host1", Host2 = "host2", Host3 = "host3", Host4 = "host4", Host5 = "host5";
        public const string Ty1 = "ty1", Ty2 = "ty2", Ty3 = "ty3", Ty4 = "ty4", Ty5 = "ty5";

        public static readonly string[] Paths = { Chef, Host, Tycoon };
        public static readonly string[] PathNames = { "Chef", "Host", "Tycoon" };

        private static string Pct(double v) { return (System.Math.Abs(v) * 100.0).ToString("0", CultureInfo.InvariantCulture) + "%"; }
        private static string Num(double v) { return v.ToString("0.0#", CultureInfo.InvariantCulture); }
        private static OwnerSkillDef S(string id, string path, int rung, string name, string effect) { return new OwnerSkillDef { Id = id, Path = path, Name = name, Cost = Balance.Owner.Costs[rung], Effect = effect }; }

        public static readonly OwnerSkillDef[] Skills =
        {
            S(Chef1, Chef, 0, "Sharp knives", "Cooking is " + Pct(1.0 - Balance.Owner.CookTimeFactor) + " faster."),
            S(Chef2, Chef, 1, "Taste test", "Food quality +" + Num(Balance.Owner.TasteQuality) + " stars."),
            S(Chef3, Chef, 2, "Nothing wasted", "Fresh food in the cooler keeps 1 night longer (not broth). Food you already have stays as it is."),
            S(Chef4, Chef, 3, "Bigger menu", Balance.Owner.ExtraSlots + " more menu places at a restaurant."),
            S(Chef5, Chef, 4, "Signature dish", "Pick one food: quality +" + Num(Balance.Owner.SignatureQuality) + ", and guests who want its cuisine pick it " + Num(Balance.Owner.SignatureWeight) + "x as often."),
            S(Host1, Host, 0, "Warm welcome", "Guests wait " + Pct(Balance.Owner.PatienceFactor - 1.0) + " longer."),
            S(Host2, Host, 1, "Good memory", "Regulars come " + Pct(Balance.Owner.RegularFactor - 1.0) + " more often."),
            S(Host3, Host, 2, "Smooth it over", "The first " + Balance.Owner.SmoothedPerDay + " ratings of 1 or 2 stars each day at your place become one star better (not critics)."),
            S(Host4, Host, 3, "Word gets around", "Passersby stop " + Pct(Balance.Owner.StopFactor - 1.0) + " more often."),
            S(Host5, Host, 4, "Famous host", "Every rating at your place +" + Num(Balance.Owner.RatingBonus) + " before rounding."),
            S(Ty1, Tycoon, 0, "Haggler", "Overnight orders are " + Pct(Balance.Owner.OrderDiscount) + " cheaper."),
            S(Ty2, Tycoon, 1, "App deal", "The delivery app keeps " + Pct(Balance.Owner.AppFeeShare) + ", not " + Pct(Balance.Delivery.FeeShare) + "."),
            S(Ty3, Tycoon, 2, "Good tenant", "Rent is " + Pct(1.0 - Balance.Owner.RentFactor) + " lower."),
            S(Ty4, Tycoon, 3, "Lean team", "Wages are " + Pct(1.0 - Balance.Owner.PayFactor) + " lower (not temps)."),
            S(Ty5, Tycoon, 4, "Big name", Pct(Balance.Owner.WalkerFactor - 1.0) + " more people walk by.")
        };

        public static OwnerSkillDef ById(string id)
        {
            for (int i = 0; i < Skills.Length; i++) if (Skills[i].Id == id) return Skills[i];
            return null;
        }

        /// <summary>The skill above this one on its path (null for the first).</summary>
        public static OwnerSkillDef Before(OwnerSkillDef d)
        {
            OwnerSkillDef before = null;
            for (int i = 0; i < Skills.Length; i++)
            {
                if (Skills[i] == d) return before;
                if (Skills[i].Path == d.Path) before = Skills[i];
            }
            return null;
        }

        /// <summary>Skill points: one for each finished chapter and one for each guest milestone reached.</summary>
        public static int PointsFor(int chaptersDone, int lifetimeServed)
        {
            int n = System.Math.Max(0, chaptersDone);
            for (int i = 0; i < Balance.Owner.GuestMilestones.Length; i++) if (lifetimeServed >= Balance.Owner.GuestMilestones[i]) n++;
            return n;
        }

        public static int CostOf(System.Collections.Generic.IList<string> ids)
        {
            int n = 0;
            for (int i = 0; i < ids.Count; i++) { OwnerSkillDef d = ById(ids[i]); if (d != null) n += d.Cost; }
            return n;
        }

        /// <summary>A signature dish is a food, not a drink.</summary>
        public static bool IsFood(string itemId)
        {
            MenuItemDef d = itemId == null ? null : Catalog.Item(itemId);
            return d != null && !d.IsDrink;
        }
    }
}
