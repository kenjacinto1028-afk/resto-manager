using Newtonsoft.Json.Linq;

namespace Cafe.Core
{
    /// <summary>
    /// Step 11.1 (spec docs/specs/11.1-rush-hour.md): what a save keeps of the rush hour. Which bands of a day are done, that day's best
    /// grade and which of the three first-time hints were shown. A running rush is never saved. Left out of the save while nothing happened.
    /// </summary>
    public sealed class JumpInState
    {
        /// <summary>The day <see cref="Bands"/> and <see cref="Grade"/> belong to (0 = never rushed).</summary>
        public int Day;
        /// <summary>Bit 1 = lunch done, bit 2 = dinner done, on <see cref="Day"/>.</summary>
        public int Bands;
        /// <summary>Best grade on <see cref="Day"/>: 0 none, 1 C, 2 B, 3 A.</summary>
        public int Grade;
        /// <summary>Bit 1 cook, 2 pour, 4 serve: the hint was shown.</summary>
        public int Hints;

        internal JToken Write()
        {
            if (Day == 0 && Hints == 0) return null;
            JObject o = new JObject();
            if (Day > 0) { o["day"] = Day; o["bands"] = Bands; o["grade"] = Grade; }
            if (Hints != 0) o["hints"] = Hints;
            return o;
        }

        /// <summary>Restore. Silly numbers are put in range; a day from the future is dropped.</summary>
        internal void Load(JToken token, int today)
        {
            Day = 0; Bands = 0; Grade = 0; Hints = 0;
            JObject o = token as JObject;
            if (o == null) return;
            Hints = Int(o["hints"]) & 7;
            int day = Int(o["day"]);
            if (day <= 0 || day > today) return;
            Day = day;
            Bands = Int(o["bands"]) & 3;
            Grade = System.Math.Max(0, System.Math.Min(3, Int(o["grade"])));
        }

        private static int Int(JToken t)
        {
            if (t == null || (t.Type != JTokenType.Integer && t.Type != JTokenType.Float)) return 0;
            double v = (double)t;
            return double.IsNaN(v) || v < 0 || v > int.MaxValue ? 0 : (int)v;
        }
    }
}
