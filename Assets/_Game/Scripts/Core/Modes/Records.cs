using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Cafe.Core
{
    /// <summary>The best result of one challenge or one week.</summary>
    public sealed class ChallengeRecord
    {
        public double Score;
        public double Cash;       // breaks ties ("Grade C rescue")
        public int Medal;         // 0-3
        public string Date = "";
    }

    /// <summary>
    /// Step 7.3: best scores and medals, kept outside the saves in "records.json" through <see cref="ISaveStore"/>. A damaged
    /// file means empty records and <see cref="Damaged"/>, never a crash. A record only ever gets better.
    /// </summary>
    public sealed class Records
    {
        public const string StoreName = "records";
        private const string Format = "isocafe-records";

        public readonly Dictionary<string, ChallengeRecord> Challenges = new Dictionary<string, ChallengeRecord>();
        public readonly SortedDictionary<int, ChallengeRecord> Weeks = new SortedDictionary<int, ChallengeRecord>();
        /// <summary>The file was there but could not be read (tell the player once).</summary>
        public bool Damaged { get; private set; }
        /// <summary>The records came from the backup copy.</summary>
        public bool Restored { get; private set; }
        /// <summary>What to tell the player after loading (null = all was well).</summary>
        public string Notice
        {
            get
            {
                if (Restored) return "Your challenge records were restored from the backup.";
                return Damaged ? "Your challenge records could not be read. They start again from empty." : null;
            }
        }
        /// <summary>Goes up when a record changes, so that screens know to redraw.</summary>
        public int Version { get; private set; }

        public static Records Load(ISaveStore store)
        {
            string main = null, bak = null;
            bool unreadable = false;
            try { main = store.Read(StoreName); } catch (Exception) { unreadable = true; }
            Records r = Parse(main);
            if (r != null) return r;
            try { bak = store.ReadBackup(StoreName); } catch (Exception) { unreadable = true; }
            r = Parse(bak);
            if (r != null) { r.Restored = true; return r; }   // also when the file itself is gone
            return new Records { Damaged = unreadable || main != null || bak != null };
        }

        private static Records Parse(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                JObject root = JObject.Parse(json);
                JToken f = root["format"];
                if (f == null || f.Type != JTokenType.String || (string)f != Format) return null;
                Records r = new Records();
                JObject c = root["challenges"] as JObject;
                if (c != null)
                    foreach (KeyValuePair<string, JToken> kv in c)
                        if (ChallengeCatalog.Get(kv.Key) != null && kv.Value is JObject) r.Challenges[kv.Key] = Read((JObject)kv.Value);
                JObject w = root["weeks"] as JObject;
                int week;
                if (w != null)
                    foreach (KeyValuePair<string, JToken> kv in w)
                        if (int.TryParse(kv.Key, NumberStyles.None, CultureInfo.InvariantCulture, out week) && kv.Value is JObject) r.Weeks[week] = Read((JObject)kv.Value);
                r.Trim();
                return r;
            }
            catch (Exception) { return null; }
        }

        private static ChallengeRecord Read(JObject o)
        {
            ChallengeRecord r = new ChallengeRecord();
            r.Score = Num(o["score"]);
            r.Cash = Num(o["cash"]);
            r.Medal = (int)Math.Max(0, Math.Min(3, Num(o["medal"])));
            JToken d = o["date"];
            r.Date = d != null && d.Type == JTokenType.String ? (string)d : "";
            return r;
        }

        private static double Num(JToken t)
        {
            if (t == null || (t.Type != JTokenType.Integer && t.Type != JTokenType.Float)) return 0;
            double v = (double)t;
            return double.IsNaN(v) || double.IsInfinity(v) ? 0 : v;
        }

        public bool Save(ISaveStore store)
        {
            JObject c = new JObject(), w = new JObject();
            foreach (KeyValuePair<string, ChallengeRecord> kv in Challenges) c[kv.Key] = Write(kv.Value);
            foreach (KeyValuePair<int, ChallengeRecord> kv in Weeks) w[kv.Key.ToString(CultureInfo.InvariantCulture)] = Write(kv.Value);
            try
            {
                store.Write(StoreName, new JObject { ["format"] = Format, ["version"] = 1, ["challenges"] = c, ["weeks"] = w }.ToString(Formatting.Indented));
                return true;
            }
            catch (Exception) { return false; }
        }

        private static JObject Write(ChallengeRecord r) { return new JObject { ["score"] = r.Score, ["cash"] = r.Cash, ["medal"] = r.Medal, ["date"] = r.Date }; }

        private void Trim()
        {
            while (Weeks.Count > Balance.Weekly.WeeksKept)
            {
                int oldest = 0;
                foreach (int k in Weeks.Keys) { oldest = k; break; }
                Weeks.Remove(oldest);
            }
        }

        /// <summary>The record of this challenge (the weekly: of its week), or null when it was never finished.</summary>
        public ChallengeRecord Best(ChallengeDef def)
        {
            ChallengeRecord r;
            if (def == null) return null;
            return def.Id == ChallengeCatalog.Weekly ? (Weeks.TryGetValue(def.Week, out r) ? r : null) : (Challenges.TryGetValue(def.Id, out r) ? r : null);
        }

        /// <summary>A finished game. Kept only when it beats the best one; true when it did.</summary>
        public bool Offer(ChallengeDef def, double score, double cash, string date)
        {
            if (def == null) return false;
            ChallengeRecord old = Best(def);
            if (def.Id == ChallengeCatalog.Weekly && old == null && Weeks.Count >= Balance.Weekly.WeeksKept && def.Week < Weeks.Keys.First()) return false;   // too old to be kept
            if (old != null && (score < old.Score - 1e-9 || (score <= old.Score + 1e-9 && cash <= old.Cash + 1e-9))) return false;
            ChallengeRecord r = new ChallengeRecord { Score = score, Cash = cash, Medal = Math.Max(def.MedalFor(score), old == null ? 0 : old.Medal), Date = date ?? "" };
            if (def.Id == ChallengeCatalog.Weekly) { Weeks[def.Week] = r; Trim(); }
            else Challenges[def.Id] = r;
            Version++;
            return true;
        }

        /// <summary>Record a finished challenge game; false when there is nothing to record.</summary>
        public bool Offer(Simulation sim, string date)
        {
            return sim != null && sim.ChallengeFinished && Offer(sim.Challenge, sim.ChallengeScoreNow(), sim.Cash, date);
        }

        /// <summary>How many of the challenges have at least this medal (weekly ones do not count).</summary>
        public int Medals(int atLeast)
        {
            int n = 0;
            foreach (ChallengeRecord r in Challenges.Values) if (r.Medal >= atLeast) n++;
            return n;
        }

        /// <summary>The awning cosmetics your medals have earned.</summary>
        public List<string> Rewards()
        {
            List<string> l = new List<string>();
            if (Medals(1) >= Balance.Modes.BronzeAwningMedals) l.Add(StyleCatalog.AwningBronze);
            if (Medals(2) >= Balance.Modes.SilverAwningMedals) l.Add(StyleCatalog.AwningSilver);
            if (Medals(3) >= Balance.Modes.GoldAwningMedals) l.Add(StyleCatalog.AwningGold);
            return l;
        }
    }
}
