using System.Collections.Generic;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// What goes up for each holiday (days: <see cref="Calendar.HolidayDecorOn"/>) and each season. Only data, like <see cref="StreetLife"/>;
    /// <see cref="SceneDressing.SetDecor"/> puts it there. The spots keep at least 1.3 m from everything that stands on the street at home and
    /// in the cities, off the pavements, and away from the stand and the rivals.
    /// </summary>
    public static class HolidayDecor
    {
        public sealed class Set
        {
            public string String, Lamp;            // between the lamps (instead of the festoons), and on the lamp posts
            public StreetLife.Thing[] Pieces;      // on the lawns
        }

        /// <summary>Lamp posts this far from the stand (in x) are dressed, on both sides of the road.</summary>
        public const float LampReach = 36f;

        private const string S = "Own/Street/";

        // Lawn spots, the best first: x, z, yaw. Across the road they face back toward the road.
        private static readonly float[][] Spots =
        {
            new[] { 11.5f, 0.8f, 0f }, new[] { -6.3f, 0.6f, 0f }, new[] { 4.8f, 20.9f, 180f },
            new[] { -14.4f, 1.6f, 0f }, new[] { 8.6f, 21.0f, 180f }, new[] { 16.0f, 0.6f, 0f },
            new[] { -4.9f, 21.1f, 180f }, new[] { 22.6f, 1.6f, 0f }, new[] { -27.0f, 0.6f, 0f },
            new[] { 19.6f, 21.0f, 180f }, new[] { -20.6f, 21.0f, 180f }, new[] { 29.6f, 0.4f, 0f }
        };

        private static readonly float[][] LeafSpots =
        {
            new[] { 13.2f, -1.8f }, new[] { -11.2f, 1.8f }, new[] { 6.2f, 23.0f }, new[] { -13.0f, 21.0f },
            new[] { 26.8f, -3.4f }, new[] { -23.6f, -0.2f }, new[] { 23.2f, 20.8f }, new[] { -24.6f, 20.6f }
        };

        /// <summary>One model per spot, in the order of <see cref="Spots"/>; "" leaves a spot free.</summary>
        private static StreetLife.Thing[] Lawns(params string[] models)
        {
            List<StreetLife.Thing> t = new List<StreetLife.Thing>();
            for (int i = 0; i < models.Length; i++)
                if (models[i].Length > 0) t.Add(new StreetLife.Thing(S + models[i], Spots[i][0], Spots[i][1], Spots[i][2]));
            return t.ToArray();
        }

        private static Set Of(string holiday, params string[] pieces)
        {
            return new Set { String = S + "holi_string_" + holiday, Lamp = S + "holi_lamp_" + holiday, Pieces = Lawns(pieces) };
        }

        private const string Arch = "holi_arch", Pole = "holi_maypole", Lanterns = "holi_lantern_stand", Rangoli = "holi_rangoli", Diyas = "holi_diyas",
            Jack = "holi_jack", Crow = "holi_scarecrow", Hay = "hay", Pumpkins = "pumpkins", Gate = "holi_lunar_gate", Kumquat = "holi_kumquat",
            Tree = "holi_tree", Gifts = "holi_gifts", Balloons = "holi_balloons";

        private static readonly Dictionary<string, Set> Holidays = new Dictionary<string, Set>
        {
            { Catalog.HolSpringFair, Of("fair", Arch, Pole, Pole, Arch, Arch, Pole, Pole, Arch, Pole, Arch, Pole) },
            { Catalog.HolSummerNight, Of("summer", Lanterns, Lanterns, Lanterns, Lanterns, Lanterns, Lanterns, Lanterns, Lanterns, Lanterns, Lanterns, Lanterns) },
            { Catalog.HolDiwali, Of("diwali", Rangoli, Diyas, Rangoli, Diyas, Diyas, Rangoli, Diyas, Rangoli, Diyas, Rangoli, Diyas) },
            { Catalog.HolHarvest, Of("harvest", Jack, Crow, Jack, Hay, Pumpkins, Pumpkins, Jack, Crow, Hay, Jack, Crow, Pumpkins) },
            { Catalog.HolLunar, Of("lunar", Gate, Kumquat, Gate, Kumquat, Kumquat, Kumquat, Kumquat, Kumquat, Kumquat, Kumquat, Kumquat) },
            { Catalog.HolWinter, Of("winter", Tree, Gifts, Tree, Gifts, Gifts, Gifts, Gifts, Tree, Gifts, Gifts, Tree) },
            { Catalog.HolNewYear, Of("newyear", Tree, Balloons, Tree, Gifts, Balloons, Balloons, Gifts, Tree, Balloons, Balloons, Tree) }
        };

        /// <summary>The decorations of this holiday, or null.</summary>
        public static Set For(string holidayId)
        {
            Set s;
            return holidayId != null && Holidays.TryGetValue(holidayId, out s) ? s : null;
        }

        /// <summary>Pieces with light in them get a pool of light on the ground.</summary>
        public static bool Glows(string model)
        {
            return model == S + Lanterns || model == S + Rangoli || model == S + Diyas || model == S + Jack || model == S + Gate || model == S + Tree;
        }

        /// <summary>What the season itself puts on the lawns: leaf piles in autumn (no leaves fall in Port Sol), snowmen where snow lies in winter.</summary>
        public static List<StreetLife.Thing> SeasonPieces(Season season, string city, bool snow)
        {
            List<StreetLife.Thing> t = new List<StreetLife.Thing>();
            if (season == Season.Autumn && city != World.PortSol)
                for (int i = 0; i < LeafSpots.Length; i++) t.Add(new StreetLife.Thing(S + (i % 2 == 0 ? "leaf_pile_a" : "leaf_pile_b"), LeafSpots[i][0], LeafSpots[i][1], i * 70f));
            if (season == Season.Winter && snow)
                for (int i = 0; i < 5; i++) t.Add(new StreetLife.Thing(S + (i % 2 == 0 ? "snowman_a" : "snowman_b"), LeafSpots[i][0], LeafSpots[i][1], LeafSpots[i][1] > 10f ? 180f : 0f));
            return t;
        }
    }
}
