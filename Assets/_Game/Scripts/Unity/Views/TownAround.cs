using System.Collections.Generic;
using UnityEngine;

namespace Cafe.Unity
{
    /// <summary>
    /// Step 12.7: the town around the street, so that there is no bare ground wherever the camera turns. Only data; <see cref="SceneDressing"/> puts it there.
    /// Rows run along the street, a piece every 9 m. From north to south: houses, gardens, houses, YOUR STREET, parks across the road, houses, gardens.
    /// A row of houses that would stand between the camera and your street goes, and low gardens come in its place (<see cref="Side"/>).
    /// </summary>
    public static class TownAround
    {
        /// <summary>When something shows: always, or only while the camera is not behind that row of houses, or only while it is.</summary>
        public static class Side
        {
            public const string North = "city", NorthYard = "yard", South = "south", SouthYard = "southyard";
            /// <summary>The parks across the road: they go while the camera looks at your street from low behind them, because their trees would hide it.</summary>
            public const string Park = "park";
            /// <summary>The same for the gardens behind the houses on your side.</summary>
            public const string Back = "back";
            /// <summary>Flower beds and other things below knee height, seen only from low, in the place of the gardens and parks that went.</summary>
            public const string LowNorth = "lownorth", LowSouth = "lowsouth";
        }

        public struct Piece
        {
            public string Model, Layer;
            public float X, Z, Yaw, Bob;   // Bob: a boat that rocks on the water, 0 = stands still
            public Vector2 Glow;           // its light on the ground: a house has x = 1, y = which way (+1 toward +z); a park with lamps has x = 2
        }

        /// <summary>A flat strip of ground or water: middle, size, how high its top is.</summary>
        public struct Strip
        {
            public float Z, Depth, Top;
            public string Colour, Tex;
            public Strip(float z, float depth, float top, string colour, string tex = null) { Z = z; Depth = depth; Top = top; Colour = colour; Tex = tex; }
        }

        public const float Step = 9f, Width = 192f;
        private const string S = "Own/Street/";

        private static readonly string[] HomeHouses = { "City/building_C", "City/building_F", "City/building_A", "City/building_H", "City/building_B", "City/building_D", "City/building_G", "City/building_E" };

        private static string[] Plots(string city)
        {
            switch (city)
            {
                case "portsol": return new[] { S + "plot_portsol_beach", S + "plot_portsol_palms", S + "plot_portsol_pool", S + "plot_court", S + "plot_portsol_palms" };
                case "kirabashi": return new[] { S + "plot_kirabashi_temple", S + "plot_kirabashi_bamboo", S + "plot_kirabashi_arcade", S + "plot_parking", S + "plot_kirabashi_bamboo" };
                case "alpenhof": return new[] { S + "plot_alpenhof_firs", S + "plot_alpenhof_rink", S + "plot_alpenhof_firs", S + "plot_alpenhof_hill", S + "plot_parking" };
                case "bellacosta": return new[] { S + "plot_bellacosta_vines", S + "plot_bellacosta_boules", S + "plot_bellacosta_olives", S + "plot_plaza", S + "plot_bellacosta_olives" };
                case "rivermouth": return new[] { S + "plot_rivermouth_willows", S + "plot_garden", S + "plot_grove", S + "plot_pond", S + "plot_court" };
                default: return new[] { S + "plot_pond", S + "plot_grove", S + "plot_play", S + "plot_garden", S + "plot_plaza", S + "plot_grove", S + "plot_court", S + "plot_parking" };
            }
        }

        // the small things between your back wall and the first garden, seen when the houses there are gone
        private static string[] Small(string city)
        {
            if (city == null) return new[] { S + "flower_bed_a", S + "tree_a", S + "picnic", S + "bush_b", S + "tree_c", S + "bike_rack", S + "flower_bed_b", S + "tree_b" };
            string tree = StreetLife.For(city).Tree ?? S + "tree_b";
            return new[] { S + "life_" + city + "_a", tree, S + "bush_b", S + "life_" + city + "_b", tree, S + "bit_" + city };
        }

        // free spots on the lawns by the street: near side past the stalls, and across the road (never where Marco stands, x -7 to 0 up to z 20.5)
        private static readonly float[] LawnX = { 28.4f, -28.2f, -25.6f, 17.0f, -15.6f, 24.8f, -31.0f, -26.2f, -3.6f, 0.2f, 21.2f, 28.6f, 31.8f, 7.6f, -9.0f, 13.0f };
        private static readonly float[] LawnZ = { -2.4f, -3.0f, 2.4f, -4.4f, -4.6f, -4.0f, 21.4f, 21.2f, 22.6f, 23.2f, 21.6f, 21.2f, 22.6f, 23.3f, 23.4f, 22.9f };

        public static List<Strip> Strips(string city)
        {
            List<Strip> r = new List<Strip>();
            if (city == "portsol")
            {
                r.Add(new Strip(34.6f, 3.2f, 0.015f, "#E2C48C"));   // wet sand
                r.Add(new Strip(36.0f, 1.6f, 0.03f, "#EFFBFA"));    // foam
                r.Add(new Strip(43.5f, 14f, 0.045f, "#7FD8DC"));    // shallow
                r.Add(new Strip(87f, 74f, 0.06f, "#3FB0C6"));       // deep
            }
            else if (city == "rivermouth")
            {
                r.Add(new Strip(31.9f, 8.6f, 0.04f, "#5E9FB4"));
                r.Add(new Strip(31.9f, 5.2f, 0.055f, "#6FB2C4"));
                r.Add(new Strip(36.4f, 0.5f, 0.3f, "#B9C4C9"));     // the far bank
            }
            else r.Add(new Strip(24.6f, 1.5f, 0.03f, null, "paving"));   // the footpath in front of the parks
            return r;
        }

        /// <summary>Everything around the street of this city ("home" or anything else unknown = home).</summary>
        public static List<Piece> For(string city)
        {
            StreetLife.Look look = StreetLife.For(city);
            if (look.Houses == null) city = null;
            string[] houses = look.Houses ?? HomeHouses, plots = Plots(city), small = Small(city);
            bool sea = city == "portsol", river = city == "rivermouth";
            List<Piece> t = new List<Piece>();

            // your side: the row of houses goes on past the ends (its middle is in scene_dressing.json)
            for (int c = 0; c < 6; c++)
            {
                House(t, houses[(c + 3) % houses.Length], 40.5f + c * Step, -10.9f, 0f, Side.North, true);
                House(t, houses[(c + 6) % houses.Length], -40.5f - c * Step, -10.9f, 0f, Side.North, true);
            }
            for (int c = 0; c < 5; c++)   // the lawn past the stalls
            {
                Plot(t, plots, c, 1, 36f + c * Step, -1.3f, null);
                Plot(t, plots, c, 3, -36f - c * Step, -1.3f, null);
            }
            Row(t, plots, 2, -25.2f, 8, Side.Back);
            for (int c = 0; c < 15; c++) House(t, houses[(c * 3 + 1) % houses.Length], (c - 7) * Step, -36f, 0f, Side.North, false);
            Row(t, plots, 0, -16.3f, 7, Side.NorthYard);
            Row(t, plots, 4, -34.1f, 7, Side.NorthYard);
            Row(t, plots, 6, -43f, 7, Side.NorthYard);
            for (int c = 0; c < 21; c++) t.Add(new Piece { Model = small[c % small.Length], X = -32f + c * 3.2f, Z = -8.8f - 1.9f * (c % 2), Yaw = 180f, Layer = Side.NorthYard });
            for (int c = 0; c < LawnX.Length; c++) t.Add(new Piece { Model = small[(c * 3 + 1) % small.Length], X = LawnX[c], Z = LawnZ[c], Yaw = LawnZ[c] > 0f ? 180f : 0f });

            Low(t, city, -14.5f, -5f, Side.LowNorth);
            if (!sea && !river) Low(t, city, 26.5f, 5f, Side.LowSouth);

            // across the road
            if (sea)
            {
                Row(t, plots, 1, 28.6f, 8, Side.Park);
                for (int c = 0; c < 7; c++) t.Add(new Piece { Model = S + "plot_portsol_pier", X = -67.5f + c * 22.5f, Z = 39.5f, Yaw = 180f });
                for (int c = 0; c < 26; c++)
                {
                    int row = c % 4;
                    t.Add(new Piece { Model = S + (row == 0 ? "boat_row" : "boat_sail"), X = -78f + c * 6.3f, Z = 43f + row * 9.5f + 2.5f * ((c * 5) % 3), Yaw = (c * 67) % 360, Bob = 1f });
                }
                return t;
            }
            if (river)
            {
                for (int c = -8; c <= 8; c++) t.Add(new Piece { Model = S + "plot_rivermouth_quay", X = c * Step, Z = 26.1f, Yaw = 180f });
                for (int c = 0; c < 13; c++) t.Add(new Piece { Model = S + (c % 3 == 2 ? "boat_row" : "boat_narrow"), X = -72f + c * 12f, Z = c % 2 == 0 ? 29.6f : 33.8f, Yaw = c % 2 == 0 ? 0f : 180f, Bob = 0.5f });
            }
            else Row(t, plots, 3, 30f, 8, Side.Park);
            for (int c = 0; c < 17; c++) House(t, houses[(c * 3 + 2) % houses.Length], (c - 8) * Step, 41.2f, 180f, Side.South, true);
            Row(t, plots, 5, 53f, 7, Side.Park);
            Row(t, plots, 1, 41.2f, 8, Side.SouthYard);
            Row(t, plots, 6, 62f, 7, Side.SouthYard);
            for (int c = 0; c < 15; c++) House(t, houses[(c * 5 + 1) % houses.Length], (c - 7) * Step, 64f, 180f, Side.South, false);
            return t;
        }

        // only things that never hide the street behind them
        private static void Low(List<Piece> t, string city, float z, float step, string layer)
        {
            string[] low = city == "alpenhof" ? new[] { S + "bush_a", S + "life_alpenhof_b", S + "bush_c", S + "bush_b" }
                : city == "bellacosta" ? new[] { S + "flower_bed_a", S + "life_bellacosta_a", S + "bush_a", S + "flower_bed_b" }
                : new[] { S + "flower_bed_a", S + "picnic", S + "bush_b", S + "bike_rack", S + "flower_bed_b" };
            for (int row = 0; row < 5; row++)
                for (int c = 0; c < 15; c++)
                    t.Add(new Piece { Model = low[(c + row * 2) % low.Length], X = -35f + c * 5f + (row % 2) * 2.5f, Z = z + row * step, Yaw = (c * 40 + row * 70) % 360, Layer = layer });
        }

        /// <summary>Step 12.7: what stands around the event of the food truck, which has a place of its own (about 24 x 18 m, its middle at z 3). Free: the line at the hatch, which grows toward +x.</summary>
        public static List<Piece> AroundTruck(string scene)
        {
            string[] plots;
            switch (scene)
            {
                case "park": case "festival": plots = Plots(null); break;
                case "night": plots = new[] { S + "plot_kirabashi_arcade", S + "plot_parking", S + "plot_grove", S + "plot_court", S + "plot_plaza" }; break;
                case "stadium": plots = new[] { S + "plot_parking", S + "plot_court", S + "plot_grove", S + "plot_parking", S + "plot_play" }; break;
                case "fair": plots = new[] { S + "plot_garden", S + "plot_grove", S + "plot_bellacosta_vines", S + "plot_pond", S + "plot_garden", S + "plot_grove", S + "plot_play" }; break;
                default: plots = Plots("alpenhof"); break;
            }
            List<Piece> t = new List<Piece>();
            float[] rows = { -38.5f, -29.5f, -20.5f, -11.5f, -2.5f, 7f, 17.5f, 26.5f, 35.5f };
            for (int k = 0; k < rows.Length; k++)
                for (int c = -5; c <= 5; c++)
                {
                    if ((k == 4 || k == 5) && c >= -1 && c <= 2) continue;   // the event itself, and room for the line
                    Plot(t, plots, c + 5, k, c * Step, rows[k], null);
                }
            return t;
        }

        private static void Row(List<Piece> t, string[] plots, int row, float z, int half, string layer)
        {
            for (int c = -half; c <= half; c++) Plot(t, plots, c + half, row, c * Step, z, layer);
        }

        // neighbours are never the same, and each piece is turned its own way
        private static void Plot(List<Piece> t, string[] plots, int c, int row, float x, float z, string layer)
        {
            t.Add(new Piece { Model = plots[(c + row * 2) % plots.Length], X = x, Z = z, Yaw = 90f * ((c * 7 + row * 5) % 4), Layer = layer, Glow = new Vector2(z > -20f && z < 45f ? 2f : 0f, 0f) });
        }

        private static void House(List<Piece> t, string model, float x, float z, float yaw, string layer, bool glow)
        {
            t.Add(new Piece { Model = model, X = x, Z = z, Yaw = yaw, Layer = layer, Glow = new Vector2(glow ? 1f : 0f, yaw == 0f ? 1f : -1f) });
        }
    }
}
