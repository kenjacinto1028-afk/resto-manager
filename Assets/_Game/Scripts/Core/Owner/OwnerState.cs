using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Cafe.Core
{
    /// <summary>Step 5B.1: the owner's skills. Saved in the optional "owner" block; the points themselves are worked out, never stored.</summary>
    public sealed class OwnerState
    {
        /// <summary>Learned skill ids, in the order they were learned.</summary>
        public readonly List<string> Skills = new List<string>();
        /// <summary>The signature dish ("" = none).</summary>
        public string Signature = "";
        /// <summary>The day of the last "Start again" (0 = never).</summary>
        public int LastResetDay;

        internal void Save(SaveState s)
        {
            if (Skills.Count == 0 && Signature.Length == 0 && LastResetDay <= 0) { s.Owner = null; return; }
            OwnerSave o = new OwnerSave { Signature = Signature, LastResetDay = LastResetDay };
            o.Skills.AddRange(Skills);
            s.Owner = o;
        }

        /// <summary>
        /// Restore from a save (after the chapters and the guests served). Silly values: unknown or repeated ids are dropped, a skill without
        /// the one above it is dropped, and if more is spent than earned the list is cut from the end.
        /// </summary>
        internal void Load(SaveState s, int day, int points)
        {
            Skills.Clear(); Signature = ""; LastResetDay = 0;
            OwnerSave o = s.Owner;
            if (o == null) return;
            for (int i = 0; o.Skills != null && i < o.Skills.Count; i++)
            {
                OwnerSkillDef d = o.Skills[i] == null ? null : OwnerCatalog.ById(o.Skills[i]);
                if (d == null || Skills.Contains(d.Id)) continue;
                OwnerSkillDef before = OwnerCatalog.Before(d);
                if (before != null && !Skills.Contains(before.Id)) continue;
                Skills.Add(d.Id);
            }
            while (Skills.Count > 0 && OwnerCatalog.CostOf(Skills) > points) Skills.RemoveAt(Skills.Count - 1);
            if (OwnerCatalog.IsFood(o.Signature)) Signature = o.Signature;   // step 11.2: the game drops it again without the skill or mastery
            LastResetDay = Math.Max(0, Math.Min(day, o.LastResetDay));
        }
    }

    public sealed class OwnerSave
    {
        [JsonProperty("skills")] public List<string> Skills = new List<string>();
        [JsonProperty("signature", DefaultValueHandling = DefaultValueHandling.Ignore)] public string Signature;
        [JsonProperty("lastResetDay", DefaultValueHandling = DefaultValueHandling.Ignore)] public int LastResetDay;
    }
}
