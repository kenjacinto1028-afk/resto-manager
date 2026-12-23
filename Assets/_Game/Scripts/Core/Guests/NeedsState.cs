using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Cafe.Core
{
    /// <summary>One day's guests with a need: need id to how many were served and how many walked on.</summary>
    public sealed class NeedsDay
    {
        public readonly Dictionary<string, int> Served = new Dictionary<string, int>();
        public readonly Dictionary<string, int> Missed = new Dictionary<string, int>();
    }

    /// <summary>Step 5B.3: guest needs. Saved in the optional "needs" block, which is left out while there is nothing to keep.</summary>
    public sealed class NeedsState
    {
        public bool KidsMenu;
        /// <summary>Happy food lovers of the day before <see cref="BuzzDay"/> (0 to 5): more walkers on that day.</summary>
        public int FoodieBuzz;
        public int BuzzDay;
        /// <summary>The last finished days, newest last.</summary>
        public readonly List<NeedsDay> Week = new List<NeedsDay>();
        /// <summary>Not saved: old tests and BalanceSim set it so that nobody gets a need.</summary>
        public bool Frozen { get { return _frozen || RuleOff; } set { _frozen = value; } }
        private bool _frozen;
        /// <summary>Step 7.2: the sandbox rule "needs and market" is off.</summary>
        internal bool RuleOff;

        internal void Save(SaveState s)
        {
            bool any = KidsMenu || FoodieBuzz > 0;
            for (int i = 0; i < Week.Count; i++) any = any || Week[i].Served.Count > 0 || Week[i].Missed.Count > 0;
            if (!any) { s.Needs = null; return; }
            NeedsSave n = new NeedsSave { KidsMenu = KidsMenu, FoodieBuzz = FoodieBuzz, BuzzDay = BuzzDay };
            for (int i = 0; i < Week.Count; i++)
                n.Week.Add(new NeedsDaySave { Served = new Dictionary<string, int>(Week[i].Served), Missed = new Dictionary<string, int>(Week[i].Missed) });
            s.Needs = n;
        }

        /// <summary>Silly values: counts stay 0 to 9999, unknown needs are dropped, only the last 7 days are read, the buzz is 0 to 5 and only for today.</summary>
        internal void Load(SaveState s, int day)
        {
            KidsMenu = false; FoodieBuzz = 0; BuzzDay = 0; Week.Clear();
            NeedsSave n = s.Needs;
            if (n == null) return;
            KidsMenu = n.KidsMenu;
            if (n.BuzzDay == day) { BuzzDay = day; FoodieBuzz = Math.Max(0, Math.Min(Balance.Needs.BuzzMax, n.FoodieBuzz)); }
            int count = n.Week == null ? 0 : n.Week.Count;
            for (int i = Math.Max(0, count - Balance.Needs.HistoryDays); i < count; i++)
            {
                NeedsDay d = new NeedsDay();
                if (n.Week[i] != null) { Read(n.Week[i].Served, d.Served); Read(n.Week[i].Missed, d.Missed); }
                Week.Add(d);
            }
        }

        private static void Read(Dictionary<string, int> from, Dictionary<string, int> to)
        {
            if (from == null) return;
            foreach (KeyValuePair<string, int> kv in from)
                if (Needs.Of(kv.Key) != null && kv.Value > 0) to[kv.Key] = Math.Min(Balance.Needs.CountMax, kv.Value);
        }
    }

    public sealed class NeedsSave
    {
        [JsonProperty("kidsMenu")] public bool KidsMenu;
        [JsonProperty("foodieBuzz")] public int FoodieBuzz;
        [JsonProperty("buzzDay")] public int BuzzDay;
        [JsonProperty("week")] public List<NeedsDaySave> Week = new List<NeedsDaySave>();
    }

    public sealed class NeedsDaySave
    {
        [JsonProperty("served")] public Dictionary<string, int> Served = new Dictionary<string, int>();
        [JsonProperty("missed")] public Dictionary<string, int> Missed = new Dictionary<string, int>();
    }
}
