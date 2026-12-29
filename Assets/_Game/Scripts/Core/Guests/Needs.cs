using System;

namespace Cafe.Core
{
    /// <summary>Step 5B.3: what is in a food. A dish has a flag when any of its ingredients has it.</summary>
    [Flags]
    public enum FoodFlags { None = 0, Meat = 1, Dairy = 2, Egg = 4, Gluten = 8 }

    /// <summary>One guest need (spec docs/specs/5b.3-guest-needs.md). The numbers are in <see cref="Balance.Needs"/>.</summary>
    public sealed class NeedDef
    {
        public string Id;       // saved in files, never change
        public string Name;     // table and guest card
        public string Plural;   // hint: "Vegans walked on ..."
        public string Short;    // report: "4 vegan"
        public double Share;    // of walkers, before the street factor
        public bool Food;       // only some dishes will do (family and foodie eat anything)
        public FoodFlags Avoid; // what a dish must not hold
    }

    /// <summary>Step 5B.3: the six needs, in the order the one die reads them.</summary>
    public static class Needs
    {
        public const string Vegetarian = "vegetarian", Vegan = "vegan", Gluten = "gluten", Dairy = "dairy", Family = "family", Foodie = "foodie";

        public static readonly NeedDef[] All =
        {
            new NeedDef { Id = Vegetarian, Name = "Vegetarian", Plural = "Vegetarians", Short = "vegetarian", Share = Balance.Needs.VegetarianShare, Food = true, Avoid = FoodFlags.Meat },
            new NeedDef { Id = Vegan, Name = "Vegan", Plural = "Vegans", Short = "vegan", Share = Balance.Needs.VeganShare, Food = true, Avoid = FoodFlags.Meat | FoodFlags.Dairy | FoodFlags.Egg },
            new NeedDef { Id = Gluten, Name = "Gluten allergy", Plural = "Guests with a gluten allergy", Short = "gluten allergy", Share = Balance.Needs.GlutenShare, Food = true, Avoid = FoodFlags.Gluten },
            new NeedDef { Id = Dairy, Name = "Milk allergy", Plural = "Guests with a milk allergy", Short = "milk allergy", Share = Balance.Needs.DairyShare, Food = true, Avoid = FoodFlags.Dairy },
            new NeedDef { Id = Family, Name = "Family with a kid", Plural = "Families", Short = "family", Share = Balance.Needs.FamilyShare },
            new NeedDef { Id = Foodie, Name = "Picky food lover", Plural = "Picky food lovers", Short = "picky food lover", Share = Balance.Needs.FoodieShare }
        };

        public static NeedDef Of(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return All[i];
            return null;
        }

        /// <summary>A vegetarian, vegan or allergy: only dishes that fit will do.</summary>
        public static bool IsFood(string id) { NeedDef d = Of(id); return d != null && d.Food; }

        public static bool IsAllergy(string id) { return id == Gluten || id == Dairy; }
    }
}
