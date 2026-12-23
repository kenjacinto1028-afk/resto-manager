using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Cafe.Core
{
    /// <summary>One group's slow drift and its factor on the last nights (whole percents, newest last).</summary>
    public sealed class MarketGroupState
    {
        public double Drift = 1.0;
        public readonly List<int> History = new List<int>();
        /// <summary>Tonight's price as a percent of the usual one (100 before the first night).</summary>
        public int Tonight { get { return History.Count > 0 ? History[History.Count - 1] : 100; } }
        /// <summary>Points moved since the night before (0 on the first night).</summary>
        public int Change { get { return History.Count > 1 ? History[History.Count - 1] - History[History.Count - 2] : 0; } }
    }

    /// <summary>A shock that is running or announced. From and Until are midnights (day numbers), both included.</summary>
    public sealed class MarketShock
    {
        public string Id;
        public int From;
        public int Until;
    }

    /// <summary>A locked price: the group costs Factor percent up to and including the midnight of day Until.</summary>
    public sealed class MarketLock
    {
        public string Group;
        public int Factor;
        public int Until;
    }

    /// <summary>Step 5B.2: the supplier market. Saved in the optional "market" block, which is left out until prices start to move.</summary>
    public sealed class MarketState
    {
        public bool Started;
        /// <summary>By group id (never the steady one).</summary>
        public readonly Dictionary<string, MarketGroupState> Groups = new Dictionary<string, MarketGroupState>();
        public MarketShock Shock;
        public readonly List<MarketLock> Locks = new List<MarketLock>();
        /// <summary>Not saved: tests and BalanceSim set it so that nothing is rolled and every price is the usual one.</summary>
        public bool Frozen { get { return _frozen || RuleOff; } set { _frozen = value; } }
        private bool _frozen;
        /// <summary>Step 7.2: the sandbox rule "needs and market" is off (not saved here: it comes from the rules).</summary>
        internal bool RuleOff;

        /// <summary>The group's numbers, made when first asked for.</summary>
        public MarketGroupState Of(string groupId)
        {
            MarketGroupState g;
            if (!Groups.TryGetValue(groupId, out g)) { g = new MarketGroupState(); Groups[groupId] = g; }
            return g;
        }

        public MarketLock LockOf(string groupId)
        {
            for (int i = 0; i < Locks.Count; i++) if (Locks[i].Group == groupId) return Locks[i];
            return null;
        }

        internal void Save(SaveState s)
        {
            if (!Started) { s.Market = null; return; }
            MarketSave m = new MarketSave();
            for (int i = 0; i < MarketCatalog.Groups.Length; i++)
            {
                string id = MarketCatalog.Groups[i].Id;
                MarketGroupState g;
                if (!Groups.TryGetValue(id, out g)) continue;   // never the steady one
                MarketGroupSave gs = new MarketGroupSave { Id = id, Drift = g.Drift };
                gs.History.AddRange(g.History);
                m.Groups.Add(gs);
            }
            if (Shock != null) m.Shock = new MarketShockSave { Id = Shock.Id, From = Shock.From, Until = Shock.Until };
            for (int i = 0; i < Locks.Count; i++) m.Locks.Add(new MarketLockSave { Group = Locks[i].Group, Factor = Locks[i].Factor, Until = Locks[i].Until });
            s.Market = m;
        }

        /// <summary>
        /// Restore from a save (after the chapters). Without Chapter 2 the block is dropped. Silly values: drift and percents are kept in
        /// range, unknown or repeated ids are dropped, a lock runs at most 14 nights from today, and a shock that ended or whose dates are
        /// nonsense is dropped. A shock that ended last night is kept for one more midnight, so the paper can say prices are back to normal.
        /// </summary>
        internal void Load(SaveState s, int day, int chapters)
        {
            Started = false; Shock = null; Groups.Clear(); Locks.Clear();
            MarketSave m = s.Market;
            if (m == null || chapters < Balance.Loyalty.UnlockChapter) return;
            Started = true;
            for (int i = 0; m.Groups != null && i < m.Groups.Count; i++)
            {
                MarketGroupSave gs = m.Groups[i];
                if (gs == null || !CanMove(gs.Id) || Groups.ContainsKey(gs.Id)) continue;
                MarketGroupState g = Of(gs.Id);
                g.Drift = double.IsNaN(gs.Drift) ? 1.0 : Math.Max(Balance.Market.DriftMin, Math.Min(Balance.Market.DriftMax, gs.Drift));
                int count = gs.History == null ? 0 : gs.History.Count;
                for (int k = Math.Max(0, count - Balance.Market.HistoryNights); k < count; k++)
                    g.History.Add(Math.Max(Balance.Market.MinPercent, Math.Min(Balance.Market.MaxPercent, gs.History[k])));
            }
            MarketShockSave sh = m.Shock;
            MarketShockDef def = sh == null || sh.Id == null ? null : MarketCatalog.Shock(sh.Id);
            if (def != null && sh.From >= 1 && sh.From <= day + Balance.Market.NoticeNights && sh.Until >= sh.From
                && sh.Until - sh.From < def.MaxNights && sh.Until >= day - 1)
                Shock = new MarketShock { Id = def.Id, From = sh.From, Until = sh.Until };
            for (int i = 0; m.Locks != null && i < m.Locks.Count && Locks.Count < Balance.Market.MaxLocks; i++)
            {
                MarketLockSave l = m.Locks[i];
                if (l == null || !CanMove(l.Group) || LockOf(l.Group) != null || l.Until < day) continue;
                Locks.Add(new MarketLock
                {
                    Group = l.Group, Until = Math.Min(l.Until, day + Balance.Market.LockNights - 1),
                    Factor = Math.Max(Balance.Market.MinPercent + Balance.Market.LockExtra, Math.Min(Balance.Market.MaxPercent + Balance.Market.LockExtra, l.Factor))
                });
            }
        }

        private static bool CanMove(string groupId) { return groupId != null && groupId != MarketCatalog.Steady && MarketCatalog.Group(groupId) != null; }
    }

    public sealed class MarketSave
    {
        [JsonProperty("groups")] public List<MarketGroupSave> Groups = new List<MarketGroupSave>();
        [JsonProperty("shock", NullValueHandling = NullValueHandling.Ignore)] public MarketShockSave Shock;
        [JsonProperty("locks")] public List<MarketLockSave> Locks = new List<MarketLockSave>();
    }

    public sealed class MarketGroupSave
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("drift")] public double Drift = 1.0;
        [JsonProperty("history")] public List<int> History = new List<int>();
    }

    public sealed class MarketShockSave
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("from")] public int From;
        [JsonProperty("until")] public int Until;
    }

    public sealed class MarketLockSave
    {
        [JsonProperty("group")] public string Group;
        [JsonProperty("factor")] public int Factor;
        [JsonProperty("until")] public int Until;
    }
}
