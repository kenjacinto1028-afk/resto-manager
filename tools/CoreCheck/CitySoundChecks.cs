using System;
using System.Linq;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for step 12.8 (city sounds): the table and the mix rules. See docs/specs/12.8-city-sounds.md.</summary>
    internal static partial class Program
    {
        private static bool Near(double a, double b) { return Math.Abs(a - b) < 1e-9; }

        private static void CheckCitySounds()
        {
            CitySound home = CitySounds.For(Balance.World.Home), port = CitySounds.For(World.PortSol), bella = CitySounds.For(World.Bellacosta), river = CitySounds.For(World.Rivermouth);
            Check("12.8: home and every city of the world have their own row", CitySounds.All.Length == World.Cities.Length + 1 && home.City == Balance.World.Home && World.Cities.All(c => CitySounds.For(c.Id).City == c.Id), "");
            Check("12.8: an unknown city sounds like home", CitySounds.For("atlantis") == home && CitySounds.For(null) == home, "");
            Check("12.8: home keeps the street, with no traffic or water of its own", home.Day == "street_day" && home.Night == "street_night" && home.Traffic == 0 && home.Water == "" && CitySounds.Traffic(home, 8, false) == 0 && CitySounds.Water(home, 26) == 0, "");
            Check("12.8: every call has a name, a sensible pause and a level", CitySounds.All.All(s => s.DayCalls.Concat(s.NightCalls).All(c => c.Name.Length > 0 && c.MinPause > 0 && c.MaxPause >= c.MinPause && c.Volume > 0 && c.Volume <= 1)
                && s.DayCalls.Length > 0 && s.NightCalls.Length > 0 && s.DayCalls.Length <= 4 && s.NightCalls.Length <= 4), "");
            Check("12.8: day from 6 to 20", !CitySounds.IsDay(5.99) && CitySounds.IsDay(6) && CitySounds.IsDay(19.99) && !CitySounds.IsDay(20), "");

            double[] at = { 3, 8, 13, 17.5, 22 }, level = { 0.15, 0.8, 0.6, 1.0, 0.45 };
            Check("12.8: the traffic curve goes through its points", Enumerable.Range(0, at.Length).All(i => Near(CitySounds.TrafficByHour(at[i]), level[i])) && Near(CitySounds.TrafficByHour(5.5), 0.475), CitySounds.TrafficByHour(5.5).ToString());
            Check("12.8: traffic wraps at midnight in one straight line", Near(CitySounds.TrafficByHour(0), 0.45 - 0.3 * 2 / 5) && Near(CitySounds.TrafficByHour(24), CitySounds.TrafficByHour(0)) && Math.Abs(CitySounds.TrafficByHour(23.999) - CitySounds.TrafficByHour(0)) < 0.001, CitySounds.TrafficByHour(0).ToString());
            Check("12.8: each city scales the traffic", CitySounds.All.Skip(1).Select(s => CitySounds.Traffic(s, 17.6, false) / CitySounds.TrafficByHour(17.6)).Zip(new[] { 0.45, 0.4, 0.25, 0.4, 0.6 }, Near).All(x => x), "");
            Check("12.8: Bellacosta falls quiet from 14:30 to 17:30, nowhere else", Near(CitySounds.Traffic(bella, 15, false), CitySounds.TrafficByHour(15) * 0.4 * 0.3) && Near(CitySounds.Traffic(bella, 14.49, false), CitySounds.TrafficByHour(14.49) * 0.4)
                && Near(CitySounds.Traffic(bella, 17.5, false), 0.4) && Near(CitySounds.Traffic(river, 15, false), CitySounds.TrafficByHour(15) * 0.6), "");
            Check("12.8: snow halves the traffic", Near(CitySounds.Traffic(river, 8, true), 0.24), "");

            Check("12.8: full rain takes 60% off the bed", Near(CitySounds.Bed(0), 1) && Near(CitySounds.Bed(0.5), 0.7) && Near(CitySounds.Bed(1), 0.4) && Near(CitySounds.Bed(5), 0.4), "");
            Check("12.8: animals stop calling above 0.3 rain, bells and horns do not", CitySounds.All.SelectMany(s => s.DayCalls.Concat(s.NightCalls)).All(c => CitySounds.CallAllowed(c, 0.3) && CitySounds.CallAllowed(c, 0.31) == !c.Animal)
                && port.DayCalls[0].Animal && !port.NightCalls[0].Animal, "");

            double[] z = { -14, -5, 0, 4.5, 12, 20, 26, 28 };
            Check("12.8: water is where it should be", port.Water == "waves" && port.WaterZ == 39 && river.Water == "river" && river.WaterZ == 26 && CitySounds.All.Count(s => s.Water != "") == 2, "");
            Check("12.8: water is never silent, never above full, and louder nearer", new[] { port, river }.All(s => z.All(v => CitySounds.Water(s, v) >= CitySounds.WaterFarLevel - 1e-9 && CitySounds.Water(s, v) <= 1 + 1e-9))
                && CitySounds.Water(port, 28) > CitySounds.Water(port, 4.5) && CitySounds.Water(port, 4.5) > CitySounds.Water(port, -5) && Near(CitySounds.Water(port, -14), 0.3) && Near(CitySounds.Water(river, 26), 1), "");
            Check("12.8: music is softer only at night in a city", Near(CitySounds.Music(port, 23), 0.75) && Near(CitySounds.Music(port, 12), 1) && Near(CitySounds.Music(home, 23), 1), "");
            Check("12.8: a missing busker falls back to one that is listed", CitySounds.Spots.Contains(CitySounds.BuskerFallback), "");

            Func<CitySound, double, string> songs = (s, h) => string.Join(",", CitySounds.Tracks(s, CitySounds.MusicPeriod(s, h)));
            Check("Music: home keeps its periods and songs", songs(home, 5.9) == "night_dream_pop" && songs(home, 6) == "morning_families" && songs(home, 11) == "day_opinions,day_autumn"
                && songs(home, 17) == "evening_city_in_the_rearview" && songs(home, 21) == "night_dream_pop", "");
            foreach (CitySound s in CitySounds.All.Skip(1))
                Check("Music: " + s.City + " has two day songs and one for the evening and night", songs(s, 12) == s.City + "_day," + s.City + "_day_2"
                    && new double[] { 17, 23, 3 }.All(h => songs(s, h) == s.City + "_evening" && CitySounds.MusicPeriod(s, h) == "evening"), songs(s, 12) + " / " + songs(s, 23));
            string[][] owned = CitySounds.All.Select(s => new double[] { 6, 11, 17, 21 }.SelectMany(h => CitySounds.Tracks(s, CitySounds.MusicPeriod(s, h))).Distinct().ToArray()).ToArray();
            string[] named = owned.SelectMany(n => n).ToArray();
            Check("Music: no two cities share a song", named.Distinct().Count() == named.Length, "");
            string[] missing = named.Where(n => !System.IO.File.Exists(System.IO.Path.Combine(ScRepo(), "Assets/_Game/Resources/Audio/Music", n + ".ogg"))).ToArray();
            Check("Music: every song has its file", missing.Length == 0, string.Join(" ", missing));
        }
    }
}
