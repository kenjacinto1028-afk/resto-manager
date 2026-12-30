using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace Cafe.Core
{
    /// <summary>One gala that was held: stars in tenths are score / 20, Back is the ticket money.</summary>
    public sealed class GalaRecord
    {
        public int Day, Score, Style, Back;
        public string Dish = "", Guest = "";   // Guest: who signed the book that night, "" = nobody
        public double Stars { get { return Score / 20.0; } }
        public int Cost { get { return LandmarkCatalog.Styles[Style].Cost; } }
    }

    /// <summary>Step 14.0: the landmark. Saved in the optional "landmark" block, left out while nothing was bought.</summary>
    public sealed class LandmarkState
    {
        public const int HistoryKept = 60;

        /// <summary>Finished stages, 0 to 5.</summary>
        public int Stage;
        /// <summary>The next stage is finished at the midnight of this day (0 = nothing is being built).</summary>
        public int ReadyDay;
        /// <summary>The gala waiting for tonight ("" = none).</summary>
        public string PlanDish = "";
        public int PlanStyle;
        public int LastGalaDay;
        /// <summary>Where the famous guests are in their fixed order.</summary>
        public int NextGuest;
        public readonly List<string> Signed = new List<string>();      // guest names
        public readonly List<GalaRecord> History = new List<GalaRecord>();   // oldest first

        public bool Building { get { return ReadyDay > 0; } }
        public bool IsDefault { get { return Stage == 0 && !Building; } }

        internal JToken Write()
        {
            if (IsDefault) return null;
            JObject o = new JObject { ["stage"] = Stage };
            if (Building) o["ready"] = ReadyDay;
            if (PlanDish != "") { o["dish"] = PlanDish; o["style"] = PlanStyle; }
            if (LastGalaDay > 0) o["last"] = LastGalaDay;
            if (NextGuest > 0) o["next"] = NextGuest;
            if (Signed.Count > 0) o["signed"] = new JArray(Signed.ToArray());
            if (History.Count > 0)
            {
                JArray a = new JArray();
                foreach (GalaRecord g in History) a.Add(new JObject { ["day"] = g.Day, ["score"] = g.Score, ["style"] = g.Style, ["back"] = g.Back, ["dish"] = g.Dish, ["guest"] = g.Guest });
                o["galas"] = a;
            }
            return o;
        }

        /// <summary>Restore. Broken or silly values are dropped or put in range.</summary>
        internal void Load(JToken token, int today)
        {
            Stage = ReadyDay = PlanStyle = LastGalaDay = NextGuest = 0;
            PlanDish = ""; Signed.Clear(); History.Clear();
            JObject o = token as JObject;
            if (o == null) return;
            int stages = LandmarkCatalog.Stages.Length, styles = LandmarkCatalog.Styles.Length;
            Stage = Int(o["stage"], 0, stages);
            if (Stage < stages) ReadyDay = Int(o["ready"], 0, today + 30);
            PlanDish = Text(o["dish"]);
            PlanStyle = Int(o["style"], 0, styles - 1);
            if (Stage == 0) PlanDish = "";
            LastGalaDay = Int(o["last"], 0, today);
            NextGuest = Int(o["next"], 0, LandmarkCatalog.Guests.Length - 1);
            JArray signed = o["signed"] as JArray;
            for (int i = 0; signed != null && i < signed.Count; i++)
            {
                string name = Text(signed[i]);
                if (!Signed.Contains(name) && Array.Exists(LandmarkCatalog.Guests, g => g.Name == name)) Signed.Add(name);
            }
            JArray galas = o["galas"] as JArray;
            for (int i = 0; galas != null && i < galas.Count; i++)
            {
                JObject g = galas[i] as JObject;
                if (g == null) continue;
                History.Add(new GalaRecord
                {
                    Day = Int(g["day"], 0, today), Score = Int(g["score"], 0, 100), Style = Int(g["style"], 0, styles - 1),
                    Back = Int(g["back"], 0, 100000), Dish = Text(g["dish"]), Guest = Text(g["guest"])
                });
            }
            while (History.Count > HistoryKept) History.RemoveAt(0);
        }

        private static string Text(JToken t) { return t != null && t.Type == JTokenType.String ? (string)t : ""; }

        private static int Int(JToken t, int min, int max)
        {
            if (t == null || (t.Type != JTokenType.Integer && t.Type != JTokenType.Float)) return min;
            double v = (double)t;
            return double.IsNaN(v) ? min : (int)Math.Max(min, Math.Min(max, v));
        }
    }
}
