using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace Cafe.Core
{
    /// <summary>Step 8.3: how two people on the team get on. <see cref="A"/> sorts before <see cref="B"/>.</summary>
    public sealed class Bond
    {
        public string A, B;
        public int Value;
        /// <summary>Midnights without a shared shift, towards the next step back to 0.</summary>
        public int Apart;
    }

    /// <summary>Step 8.3: money you lent somebody on the team.</summary>
    public sealed class StaffLoan { public string Emp; public int Amount, Due; }

    /// <summary>Step 8.3: a former employee's own place: a friend's (it pays you) or a small rival (it takes a few passersby).</summary>
    public sealed class StaffVenture
    {
        public string Emp, Name;
        /// <summary>The small rival only: the street it is on, and its last day (0 = they have not left yet).</summary>
        public string Street = "";
        public int Until;
    }

    /// <summary>Step 8.3 (spec docs/specs/8.3-staff-stories.md). Saved in the optional "bonds" block.</summary>
    public sealed class BondState
    {
        public readonly List<Bond> Pairs = new List<Bond>();
        public readonly List<StaffLoan> Loans = new List<StaffLoan>();
        public readonly List<StaffVenture> Places = new List<StaffVenture>();
        public StaffVenture Rival;

        public Bond Find(string x, string y)
        {
            if (string.CompareOrdinal(x, y) > 0) { string t = x; x = y; y = t; }
            for (int i = 0; i < Pairs.Count; i++) if (Pairs[i].A == x && Pairs[i].B == y) return Pairs[i];
            return null;
        }

        public int Value(string x, string y) { Bond b = Find(x, y); return b == null ? 0 : b.Value; }

        internal Bond Pair(string x, string y)
        {
            Bond b = Find(x, y);
            if (b != null) return b;
            if (string.CompareOrdinal(x, y) > 0) { string t = x; x = y; y = t; }
            b = new Bond { A = x, B = y };
            Pairs.Add(b);
            return b;
        }

        internal void Change(string x, string y, int delta)
        {
            Bond b = Pair(x, y);
            b.Value = Math.Max(Balance.Stories.BondMin, Math.Min(Balance.Stories.BondMax, b.Value + delta));
        }

        /// <summary>Has this person said they are leaving for a place of their own?</summary>
        public bool Leaving(string emp)
        {
            for (int i = 0; i < Places.Count; i++) if (Places[i].Emp == emp) return true;
            return Rival != null && Rival.Emp == emp;
        }

        public bool IsDefault { get { return Pairs.Count == 0 && Loans.Count == 0 && Places.Count == 0 && Rival == null; } }

        internal JToken Write()
        {
            if (IsDefault) return null;
            JObject o = new JObject();
            JArray pairs = new JArray();
            foreach (Bond b in Pairs)
            {
                if (b.Value == 0) continue;
                JArray a = new JArray(b.A, b.B, b.Value);
                if (b.Apart > 0) a.Add(b.Apart);
                pairs.Add(a);
            }
            if (pairs.Count > 0) o["pairs"] = pairs;
            if (Loans.Count > 0)
            {
                JArray a = new JArray();
                foreach (StaffLoan l in Loans) a.Add(new JArray(l.Emp, l.Amount, l.Due));
                o["loans"] = a;
            }
            if (Places.Count > 0)
            {
                JArray a = new JArray();
                foreach (StaffVenture p in Places) a.Add(new JArray(p.Emp, p.Name));
                o["places"] = a;
            }
            if (Rival != null) o["rival"] = new JArray(Rival.Emp, Rival.Name, Rival.Street, Rival.Until);
            return o.Count > 0 ? o : null;
        }

        /// <summary>Restore. Pairs of people who are not on the team are dropped (a loan stays: somebody who just left still pays it back tonight), silly values are put in range.</summary>
        internal void Load(JToken token, Roster staff, int day)
        {
            Pairs.Clear(); Loans.Clear(); Places.Clear(); Rival = null;
            JObject o = token as JObject;
            if (o == null) return;
            foreach (JArray a in Rows(o["pairs"], 3))
            {
                string x = Str(a[0]), y = Str(a[1]);
                if (x == y || !Hired(staff, x) || !Hired(staff, y) || Find(x, y) != null) continue;
                Bond b = Pair(x, y);
                b.Value = Int(a[2], Balance.Stories.BondMin, Balance.Stories.BondMax);
                b.Apart = a.Count > 3 ? Int(a[3], 0, Balance.Stories.BondFadeDays - 1) : 0;
                if (b.Value == 0) Pairs.Remove(b);
            }
            foreach (JArray a in Rows(o["loans"], 3))
            {
                string emp = Str(a[0]);
                if (emp.Length > 0) Loans.Add(new StaffLoan { Emp = emp, Amount = Int(a[1], 0, Balance.Stories.MaxLoan), Due = Int(a[2], 1, day + Balance.Stories.MaxDaysAhead) });
            }
            foreach (JArray a in Rows(o["places"], 2))
                if (Str(a[0]).Length > 0 && Str(a[1]).Length > 0 && Places.Count < Balance.Stories.MaxFriendPlaces) Places.Add(new StaffVenture { Emp = Str(a[0]), Name = Str(a[1]) });
            JArray r = o["rival"] as JArray;
            if (r != null && r.Count >= 4 && Str(r[0]).Length > 0 && Str(r[1]).Length > 0 && Catalog.Place(Str(r[2])) != null)
                Rival = new StaffVenture { Emp = Str(r[0]), Name = Str(r[1]), Street = Str(r[2]), Until = Int(r[3], 0, day + Balance.Stories.MaxDaysAhead) };
        }

        private static bool Hired(Roster staff, string id) { Employee e = staff.Find(id); return e != null && !e.IsRelative && !e.IsTemp; }

        private static IEnumerable<JArray> Rows(JToken t, int length)
        {
            JArray all = t as JArray;
            for (int i = 0; all != null && i < all.Count; i++)
            {
                JArray a = all[i] as JArray;
                if (a != null && a.Count >= length) yield return a;
            }
        }

        private static string Str(JToken t) { return t != null && t.Type == JTokenType.String ? (string)t : ""; }

        private static int Int(JToken t, int min, int max)
        {
            if (t == null || (t.Type != JTokenType.Integer && t.Type != JTokenType.Float)) return Math.Max(min, 0);
            double v = (double)t;
            return double.IsNaN(v) ? Math.Max(min, 0) : (int)Math.Max(min, Math.Min(max, v));
        }
    }
}
