using System.Collections.Generic;
using UnityEngine;

namespace Cafe.Unity
{
    /// <summary>
    /// Step 12.2 and 12.6: what stands on the street at home and in each city: houses, lamps, stalls, bikes, flower beds. Only data; <see cref="SceneDressing"/>
    /// puts it there. Nothing stands where people walk (z 3.2 to 7.3) or where Marco and the other rivals have their stand (x -7 to 0 across the road).
    /// Things inside your own restaurant or lot are hidden by the same rule as the bushes.
    /// </summary>
    public static class StreetLife
    {
        public struct Thing
        {
            public string Model, Tint;
            public float X, Z, Yaw;
            public Thing(string model, float x, float z, float yaw = 0f, string tint = null) { Model = model; X = x; Z = z; Yaw = yaw; Tint = tint; }
        }

        /// <summary>The look of one city. A null part stays as it is at home.</summary>
        public sealed class Look
        {
            public string Tree, GroundTex, Ground, Paving, Patio, Lamp;
            public string[] Houses;      // one per lot of the row behind, from west to east, again from the start when they run out
            public Color LampLight = new Color(1f, 0.74f, 0.42f);
            public Thing[] Things;
        }

        private const string S = "Own/Street/";

        private static string[] Row(string city, string order)
        {
            string[] r = new string[order.Length];
            for (int i = 0; i < r.Length; i++) r[i] = S + "house_" + city + "_" + order[i];
            return r;
        }

        private static readonly Thing[] Home =
        {
            // the lawn on your side
            new Thing(S + "stall_flower", 17.9f, -1.5f, 0f, "#F08FA8"), new Thing(S + "stall_fruit", 21.3f, -1.5f, 0f, "#6DB65B"),
            new Thing(S + "flower_bed_a", 14.4f, -1.0f), new Thing(S + "news_kiosk", -7.6f, 2.1f), new Thing(S + "flower_bed_a", -12.7f, 0.4f),
            new Thing(S + "bike_rack", -12.4f, 2.8f), new Thing(S + "picnic", -19.4f, 0.4f, 20f), new Thing(S + "bike_lean", 13.4f, 3.2f, 90f),
            new Thing(S + "flower_bed_b", 17.6f, 3.6f), new Thing(S + "flower_bed_b", -17.2f, 4.0f), new Thing(S + "flower_bed_a", 24.4f, 0.2f),
            new Thing(S + "bike_rack", 24.0f, 2.9f), new Thing(S + "stall_fruit", -22.0f, -1.6f, 0f, "#F2B632"), new Thing(S + "flower_bed_b", -8.6f, -2.0f),
            new Thing(S + "post_box", 10.2f, 7.72f, 180f), new Thing(S + "post_box", -16.8f, 7.72f, 180f),
            // across the road
            new Thing(S + "flower_bed_a", 6.6f, 21.4f), new Thing(S + "stall_fruit", 14.2f, 20.9f, 180f, "#E2574C"), new Thing(S + "bike_rack", 3.4f, 20.2f, 180f),
            new Thing(S + "picnic", -11.0f, 21.8f, 15f), new Thing(S + "flower_bed_b", 10.7f, 19.95f), new Thing(S + "flower_bed_b", -14.4f, 19.95f), new Thing(S + "flower_bed_a", -18.6f, 21.6f),
            // bulbs between the street lamps
            new Thing(S + "festoon", 13.5f, 7.75f), new Thing(S + "festoon", -13.5f, 7.75f), new Thing(S + "festoon", 22.5f, 7.75f), new Thing(S + "festoon", -22.5f, 7.75f)
        };

        /// <summary>The same spots in every city, filled with the city's own things: A and B are its two small ones, Bit the one it had, Big its landmark.</summary>
        private static Thing[] City(string city, string stallTint, string stall, bool flowers)
        {
            string a = S + "life_" + city + "_a", b = S + "life_" + city + "_b", bit = S + "bit_" + city, big = S + "city_" + city;
            List<Thing> t = new List<Thing>
            {
                new Thing(big, -13.4f, -4.6f), new Thing(bit, -12.4f, 0.4f), new Thing(bit, 21.6f, -0.6f),
                new Thing(b, 15.4f, -1.6f), new Thing(a, 18.6f, -1.4f), new Thing(b, -8.0f, 1.4f), new Thing(a, -18.8f, -0.6f), new Thing(S + stall, -21.8f, -1.4f, 0f, stallTint),
                new Thing(a, 6.8f, 21.2f, 180f), new Thing(S + stall, 13.6f, 21.0f, 180f, stallTint), new Thing(b, -11.2f, 21.4f, 180f), new Thing(bit, -18.4f, 21.4f, 180f),
                new Thing(S + "festoon", 13.5f, 7.75f), new Thing(S + "festoon", -13.5f, 7.75f), new Thing(S + "festoon", 22.5f, 7.75f), new Thing(S + "festoon", -22.5f, 7.75f)
            };
            if (flowers)
            {
                t.Add(new Thing(S + "flower_bed_b", 17.6f, 3.6f)); t.Add(new Thing(S + "flower_bed_b", -17.2f, 4.0f)); t.Add(new Thing(S + "flower_bed_a", 10.4f, 21.6f)); t.Add(new Thing(S + "bike_rack", 24.0f, 2.9f));
            }
            return t.ToArray();
        }

        private static readonly Look HomeLook = new Look { Things = Home };

        private static readonly Dictionary<string, Look> Cities = new Dictionary<string, Look>
        {
            { "portsol", new Look { Tree = S + "tree_palm", GroundTex = "plaster", Ground = "#F2DDAE", Paving = "#FFF1D6", Patio = "#FFE9C4", Lamp = S + "lamp_portsol", Houses = Row("portsol", "abcdabcd"), Things = City("portsol", "#3FB0BC", "stall_fruit", true) } },
            { "kirabashi", new Look { Tree = S + "tree_blossom", GroundTex = "paving", Ground = "#B9B4D2", Paving = "#CFC8E6", Patio = "#C9A6B8", Lamp = S + "lamp_kirabashi", Houses = Row("kirabashi", "dbacbdca"), LampLight = new Color(1f, 0.60f, 0.42f), Things = City("kirabashi", "#7A5BD0", "stall_fruit", false) } },
            { "alpenhof", new Look { Tree = S + "pine_snow", GroundTex = "plaster", Ground = "#F1F7FB", Paving = "#DCE6EE", Patio = "#D8C3AE", Lamp = S + "lamp_alpenhof", Houses = Row("alpenhof", "cabdacbd"), Things = City("alpenhof", "#C8453A", "stall_fruit", false) } },
            { "bellacosta", new Look { Tree = S + "tree_cypress", GroundTex = "plaster", Ground = "#E3CB93", Paving = "#F7DDB4", Patio = "#F0B78C", Lamp = S + "lamp_bellacosta", Houses = Row("bellacosta", "bcadbacd"), Things = City("bellacosta", "#4F8A6A", "stall_flower", true) } },
            { "rivermouth", new Look { Ground = "#A9BFAE", Paving = "#C3CDD2", Patio = "#B79C90", Lamp = S + "lamp_rivermouth", Houses = Row("rivermouth", "badcabdc"), Things = City("rivermouth", "#33507A", "stall_flower", true) } }
        };

        /// <summary>The look of this city; the look of home for anything else.</summary>
        public static Look For(string city)
        {
            Look l;
            return city != null && Cities.TryGetValue(city, out l) ? l : HomeLook;
        }
    }
}
