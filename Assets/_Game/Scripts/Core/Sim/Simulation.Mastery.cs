using System;
using System.Collections.Generic;
using System.Globalization;

namespace Cafe.Core
{
    // step 11.2 dish mastery (docs/specs/11.2-dish-mastery.md): levels per food, what they give, and the midnight count. No dice.
    public sealed partial class Simulation
    {
        private Func<string, double> _cookTime;

        /// <summary>Is mastery part of this game? On in normal games, a switch in Sandbox, off in challenges.</summary>
        public bool MasteryOn { get { return MasteryCounting && Rules.Mastery; } }

        // sales are counted with the sandbox switch off too, so nothing is lost when it is turned on again
        private bool MasteryCounting { get { return !ModeRules.ChecksWithoutMastery && !Mode.IsChallenge; } }

        /// <summary>Sold in total, up to last midnight.</summary>
        public int MasterySold(string itemId) { return State.Mastery.Of(itemId); }

        /// <summary>0 New to 4 Mastered. Always 0 while mastery is off.</summary>
        public int MasteryLevel(string itemId) { return MasteryOn ? State.Mastery.Level(itemId) : 0; }

        public bool IsMastered(string itemId) { return MasteryLevel(itemId) >= MasteryState.MaxLevel; }

        /// <summary>How many foods are at this level or higher.</summary>
        public int MasteryFoodsAtLeast(int level)
        {
            int n = 0;
            foreach (KeyValuePair<string, int> kv in State.Mastery.Sold) if (OwnerCatalog.IsFood(kv.Key) && MasteryLevel(kv.Key) >= level) n++;
            return n;
        }

        /// <summary>"8% faster, tastes better" ("" for level 0).</summary>
        public static string MasteryGives(int level)
        {
            if (level <= 0) return "";
            return Math.Round(Balance.Mastery.CookCut[level] * 100) + "% faster" + (Balance.Mastery.Quality[level] > 0 ? ", tastes better" : "");
        }

        private static string Count(int n) { return n.ToString("#,##0", CultureInfo.InvariantCulture); }

        /// <summary>"212 of 400 to Expert", or "1,240 sold" once Mastered.</summary>
        public string MasteryProgressText(string itemId)
        {
            int sold = MasterySold(itemId), next = MasteryLevel(itemId) + 1;
            if (next > MasteryState.MaxLevel) return Count(sold) + " sold";
            return Count(sold) + " of " + Count(Balance.Mastery.Sold[next]) + " to " + Balance.Mastery.Names[next];
        }

        /// <summary>A plate of this food: a better level tastes a bit better, never above the cap.</summary>
        internal double MasteryQuality(string itemId, double quality)
        {
            double bonus = Balance.Mastery.Quality[MasteryLevel(itemId)];
            return bonus > 0 ? Math.Min(Balance.Suppliers.QualityCap, quality + bonus) : quality;
        }

        /// <summary>The share of the normal cooking time each food needs (null while mastery is off).</summary>
        internal Func<string, double> MasteryCookTime
        {
            get
            {
                if (!MasteryOn) return null;
                return _cookTime ?? (_cookTime = id => 1.0 - Balance.Mastery.CookCut[MasteryLevel(id)]);
            }
        }

        /// <summary>Midnight: today's sales join the totals, so a level never changes during a day. One report line per level reached.</summary>
        private void MasteryMidnight()
        {
            if (!MasteryCounting) return;
            bool hadMastered = MasteryFoodsAtLeast(MasteryState.MaxLevel) > 0;
            Dictionary<string, int> today = new Dictionary<string, int>();
            foreach (KeyValuePair<string, int> kv in Stats.SoldByItem)
            {
                string id = MasteryState.FoodOf(kv.Key);
                if (kv.Value <= 0 || !OwnerCatalog.IsFood(id)) continue;
                int n;
                today.TryGetValue(id, out n);
                today[id] = n + kv.Value;
            }
            List<string> lines = new List<string>();
            foreach (KeyValuePair<string, int> kv in today)
            {
                int before = MasteryLevel(kv.Key);
                State.Mastery.Add(kv.Key, kv.Value);
                for (int level = before + 1; level <= MasteryLevel(kv.Key); level++)
                {
                    string name = Catalog.Item(kv.Key).Name.Replace(" (each)", "");
                    lines.Add(name + ": " + Balance.Mastery.Names[level] + ". " + MasteryGives(level) + ".");
                    if (level == MasteryState.MaxLevel && !hadMastered && Stats.FirstMastered == null) Stats.FirstMastered = name;
                }
            }
            if (lines.Count > Balance.Mastery.MaxLines) Stats.MasteryLines.Add(lines.Count + " new mastery levels today. See Food, My menu.");
            else Stats.MasteryLines.AddRange(lines);
        }
    }
}
