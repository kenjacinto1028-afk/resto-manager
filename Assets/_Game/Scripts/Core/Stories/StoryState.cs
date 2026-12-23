using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace Cafe.Core
{
    /// <summary>One answered story card.</summary>
    public sealed class StoryDone
    {
        public string Card;
        public int Option, Day;
        public int Factor = 1;   // the money size then, so the timeline shows what was really paid
        /// <summary>Staff cards (step 8.3): who it was about, and their names then (they may have left since).</summary>
        public string A, B, NameA, NameB;
    }

    /// <summary>Where the stories have got to (step 8.1). Saved in the optional "stories" block.</summary>
    public sealed class StoryState
    {
        public readonly List<StoryDone> Done = new List<StoryDone>();
        /// <summary>The last day a card came up (0 = never).</summary>
        public int LastDay;
        /// <summary>Card to the day "Not now" was picked.</summary>
        public readonly SortedDictionary<string, int> Snoozed = new SortedDictionary<string, int>(StringComparer.Ordinal);
        /// <summary>Card to the day it is (or was) ready.</summary>
        public readonly SortedDictionary<string, int> Ready = new SortedDictionary<string, int>(StringComparer.Ordinal);
        /// <summary>Regular to (first day away, day they are back; 0 = they do not come back).</summary>
        public readonly SortedDictionary<string, int[]> Away = new SortedDictionary<string, int[]>(StringComparer.Ordinal);
        /// <summary>Passersby boost and rating boost with their last day.</summary>
        public double Pull, Rate;
        public int PullUntil, RateUntil;
        /// <summary>How Marco's story ended: "", "partner", "closed" or "fight" (step 8.4).</summary>
        public string MarcoEnd = "";
        /// <summary>There is a yearly Truck Day (step 8.4).</summary>
        public bool TruckDay;
        /// <summary>The last rainy day, noted while the flood story waits for two in a row (step 8.6).</summary>
        public int RainDay;

        public StoryDone Find(string card)
        {
            for (int i = 0; i < Done.Count; i++) if (Done[i].Card == card) return Done[i];
            return null;
        }

        public bool IsDefault { get { return Done.Count == 0 && LastDay == 0 && Snoozed.Count == 0 && Ready.Count == 0 && Away.Count == 0 && PullUntil == 0 && RateUntil == 0 && MarcoEnd == "" && !TruckDay && RainDay == 0; } }

        internal JToken Write()
        {
            if (IsDefault) return null;
            JObject o = new JObject();
            if (Done.Count > 0)
            {
                JArray a = new JArray();
                foreach (StoryDone d in Done)
                {
                    JObject x = new JObject { ["card"] = d.Card, ["option"] = d.Option, ["day"] = d.Day };
                    if (d.Factor != 1) x["x"] = d.Factor;
                    if (d.A != null) x["a"] = new JArray(d.A, d.NameA);
                    if (d.B != null) x["b"] = new JArray(d.B, d.NameB);
                    a.Add(x);
                }
                o["done"] = a;
            }
            if (LastDay > 0) o["lastDay"] = LastDay;
            if (Snoozed.Count > 0) o["snoozed"] = Days(Snoozed);
            if (Ready.Count > 0) o["ready"] = Days(Ready);
            if (Away.Count > 0)
            {
                JObject a = new JObject();
                foreach (KeyValuePair<string, int[]> kv in Away) a[kv.Key] = new JArray(kv.Value[0], kv.Value[1]);
                o["away"] = a;
            }
            if (PullUntil > 0) o["boost"] = new JArray(Pull, PullUntil);
            if (RateUntil > 0) o["rate"] = new JArray(Rate, RateUntil);
            if (MarcoEnd != "") o["marcoEnd"] = MarcoEnd;
            if (TruckDay) o["truckDay"] = true;
            if (RainDay > 0) o["rainDay"] = RainDay;
            return o;
        }

        private static JObject Days(SortedDictionary<string, int> map)
        {
            JObject o = new JObject();
            foreach (KeyValuePair<string, int> kv in map) o[kv.Key] = kv.Value;
            return o;
        }

        /// <summary>Restore. Unknown cards and people are dropped, silly values are put in range.</summary>
        internal void Load(JToken token, int day)
        {
            Done.Clear(); Snoozed.Clear(); Ready.Clear(); Away.Clear();
            LastDay = 0; Pull = 0; Rate = 0; PullUntil = 0; RateUntil = 0;
            MarcoEnd = ""; TruckDay = false; RainDay = 0;
            JObject o = token as JObject;
            if (o == null) return;
            JArray done = o["done"] as JArray;
            for (int i = 0; done != null && i < done.Count; i++)
            {
                JObject x = done[i] as JObject;
                JToken id = x == null ? null : x["card"];
                StoryCard c = id != null && id.Type == JTokenType.String ? StoryCards.Card((string)id) : null;
                if (c == null || (c.Arc.Group != StoryGroup.Staff && Find(c.Id) != null)) continue;   // a staff card comes again for somebody else
                int option = Int(x["option"], 0, int.MaxValue);
                int factor = Int(x["x"], 1, Balance.Stories.HugeFactor);
                StoryDone entry = new StoryDone { Card = c.Id, Option = option < c.Options.Length ? option : 0, Day = Int(x["day"], 1, day), Factor = factor };
                if (c.Arc.Group == StoryGroup.Staff)
                {
                    if (!Person(x["a"], out entry.A, out entry.NameA) || (c.Who == "pair" && !Person(x["b"], out entry.B, out entry.NameB))) continue;
                }
                Done.Add(entry);
            }
            LastDay = Int(o["lastDay"], 0, day);
            JToken end = o["marcoEnd"], truck = o["truckDay"];
            string how = end != null && end.Type == JTokenType.String ? (string)end : "";
            if (how == "partner" || how == "closed" || how == "fight") MarcoEnd = how;
            TruckDay = truck != null && truck.Type == JTokenType.Boolean && (bool)truck;
            RainDay = Int(o["rainDay"], 0, day);
            ReadDays(o["snoozed"] as JObject, Snoozed, day);
            ReadDays(o["ready"] as JObject, Ready, day + Balance.Stories.MaxDaysAhead);
            JObject away = o["away"] as JObject;
            if (away != null)
                foreach (KeyValuePair<string, JToken> kv in away)
                {
                    JArray a = kv.Value as JArray;
                    if (RegularCatalog.ById(kv.Key) == null || a == null || a.Count < 2) continue;
                    int from = Int(a[0], 1, day + Balance.Stories.MaxDaysAhead);
                    int back = Int(a[1], 0, day + Balance.Stories.MaxDaysAhead);
                    Away[kv.Key] = new[] { from, back };
                }
            ReadBoost(o["boost"] as JArray, day, 1.0, Balance.Stories.BoostCap, out Pull, out PullUntil);
            ReadBoost(o["rate"] as JArray, day, 0.0, Balance.Stories.RateCap, out Rate, out RateUntil);
        }

        private static bool Person(JToken t, out string id, out string name)
        {
            id = null; name = null;
            JArray a = t as JArray;
            if (a == null || a.Count < 2 || a[0].Type != JTokenType.String || a[1].Type != JTokenType.String) return false;
            id = (string)a[0]; name = (string)a[1];
            return true;
        }

        private static void ReadDays(JObject o, SortedDictionary<string, int> into, int max)
        {
            if (o == null) return;
            foreach (KeyValuePair<string, JToken> kv in o) if (StoryCards.Card(kv.Key) != null) into[kv.Key] = Int(kv.Value, 1, max);
        }

        private static void ReadBoost(JArray a, int day, double min, double max, out double value, out int until)
        {
            value = 0; until = 0;
            if (a == null || a.Count < 2 || (a[0].Type != JTokenType.Float && a[0].Type != JTokenType.Integer)) return;
            double v = (double)a[0];
            int u = Int(a[1], 0, day + Balance.Stories.MaxDaysAhead);
            if (double.IsNaN(v) || u < day) return;
            value = Math.Max(min, Math.Min(max, v));
            until = u;
        }

        private static int Int(JToken t, int min, int max)
        {
            if (t == null || (t.Type != JTokenType.Integer && t.Type != JTokenType.Float)) return min;
            double v = (double)t;
            return double.IsNaN(v) ? min : (int)Math.Max(min, Math.Min(max, v));
        }
    }
}
