using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace Cafe.Core
{
    /// <summary>One cook-off you entered, for the Scrapbook and the paper.</summary>
    public sealed class CookOffResult
    {
        public int Day, Place;   // 1 to 4
        public string Theme, Dish, DishName, Cook;
        /// <summary>The winner, or the runner-up when you won: who and with what.</summary>
        public string Other, OtherDish;
    }

    /// <summary>
    /// Step 8.7: the announced cook-off, your entry and past results. Saved in the optional "cookoff" block.
    /// </summary>
    public sealed class CookOffState
    {
        /// <summary>The day of the announced contest (0 = none), its theme, its three rivals and the number its dice come from.</summary>
        public int Day;
        public string Theme = "", LastTheme = "";
        public uint Seed;
        public readonly List<string> Rivals = new List<string>();
        /// <summary>Your entry ("" = none) and the fee you paid.</summary>
        public string Cook = "", Dish = "";
        public int Fee;
        public readonly List<CookOffResult> History = new List<CookOffResult>();   // oldest first
        public string Medal = "";
        public int MedalUntil;

        public bool Entered { get { return Cook.Length > 0; } }
        public bool IsDefault { get { return Day == 0 && LastTheme == "" && History.Count == 0 && Medal == ""; } }

        public void ClearContest() { Day = 0; Theme = ""; Seed = 0; Rivals.Clear(); ClearEntry(); }
        public void ClearEntry() { Cook = ""; Dish = ""; Fee = 0; }

        internal JToken Write()
        {
            if (IsDefault) return null;
            JObject o = new JObject();
            if (Day > 0) { o["day"] = Day; o["theme"] = Theme; o["seed"] = Seed; o["rivals"] = new JArray(Rivals.ToArray()); }
            if (LastTheme != "") o["last"] = LastTheme;
            if (Entered) o["entry"] = new JObject { ["cook"] = Cook, ["dish"] = Dish, ["fee"] = Fee };
            if (History.Count > 0)
            {
                JArray a = new JArray();
                foreach (CookOffResult r in History)
                    a.Add(new JObject { ["day"] = r.Day, ["place"] = r.Place, ["theme"] = r.Theme, ["dish"] = r.Dish, ["name"] = r.DishName, ["cook"] = r.Cook, ["other"] = r.Other, ["otherDish"] = r.OtherDish });
                o["history"] = a;
            }
            if (Medal != "") { o["medal"] = Medal; o["medalUntil"] = MedalUntil; }
            return o;
        }

        /// <summary>Restore. Unknown themes and rivals are dropped, silly numbers are put in range.</summary>
        internal void Load(JToken token, int today)
        {
            ClearContest();
            LastTheme = ""; History.Clear(); Medal = ""; MedalUntil = 0;
            JObject o = token as JObject;
            if (o == null) return;
            if (CookOffBook.Theme(Text(o["last"])) != null) LastTheme = Text(o["last"]);
            int day = Int(o["day"], 0, today + Calendar.DaysPerSeason);
            if (day >= today && CookOffBook.Theme(Text(o["theme"])) != null)
            {
                Day = day;
                Theme = Text(o["theme"]);
                uint seed;
                if (o["seed"] != null && uint.TryParse(o["seed"].ToString(), out seed)) Seed = seed;
                JArray rivals = o["rivals"] as JArray;
                for (int i = 0; rivals != null && i < rivals.Count && Rivals.Count < 3; i++)
                    if (CookOffBook.Rival(Text(rivals[i])) != null && !Rivals.Contains(Text(rivals[i]))) Rivals.Add(Text(rivals[i]));
                for (int i = CookOffBook.TownRivals; Rivals.Count < 3 && i < CookOffBook.Rivals.Length; i++)
                    if (!Rivals.Contains(CookOffBook.Rivals[i].Id)) Rivals.Add(CookOffBook.Rivals[i].Id);
                JObject e = o["entry"] as JObject;
                if (e != null && Text(e["cook"]) != "" && Text(e["dish"]) != "")
                {
                    Cook = Text(e["cook"]);
                    Dish = Text(e["dish"]);
                    Fee = Int(e["fee"], 0, Balance.CookOff.Fee * Balance.Stories.HugeFactor);
                }
            }
            JArray history = o["history"] as JArray;
            for (int i = 0; history != null && i < history.Count; i++)
            {
                JObject x = history[i] as JObject;
                if (x == null || CookOffBook.Theme(Text(x["theme"])) == null) continue;
                History.Add(new CookOffResult
                {
                    Day = Int(x["day"], 1, today), Place = Int(x["place"], 1, 4), Theme = Text(x["theme"]), Dish = Text(x["dish"]),
                    DishName = Text(x["name"]), Cook = Text(x["cook"]), Other = Text(x["other"]), OtherDish = Text(x["otherDish"])
                });
            }
            while (History.Count > Balance.CookOff.HistoryKept) History.RemoveAt(0);
            int until = Int(o["medalUntil"], 0, today + Balance.CookOff.MedalDays);
            if (until > today && Text(o["medal"]) != "") { Medal = Text(o["medal"]); MedalUntil = until; }
        }

        private static string Text(JToken t) { return t != null && t.Type == JTokenType.String ? (string)t : ""; }

        private static int Int(JToken t, int min, int max)
        {
            if (t == null || (t.Type != JTokenType.Integer && t.Type != JTokenType.Float)) return min;
            double v = (double)t;
            return double.IsNaN(v) ? min : (int)System.Math.Max(min, System.Math.Min(max, v));
        }
    }
}
