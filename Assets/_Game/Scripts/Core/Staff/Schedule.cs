using System;
using System.Collections.Generic;
using System.Text;

namespace Cafe.Core
{
    /// <summary>
    /// The hour grid (RULES §10): for each station (grill, counter, fryer) and each hour of the day
    /// 0-23, the id of the one person working there, or "" for nobody. The same grid is used every
    /// day until the player changes it. This class only stores and reads the grid; the rules about
    /// who may be put where live in <see cref="Roster"/>.
    /// </summary>
    public sealed class Schedule
    {
        public const int Hours = 24;

        private readonly Dictionary<string, string[]> _grid = new Dictionary<string, string[]>();

        /// <summary>Goes up on every change, so a copy of the grid (today's grid, step 2.1) knows when it is out of date.</summary>
        public int Version { get; private set; }

        public Schedule()
        {
            for (int i = 0; i < Stations.Every.Length; i++) _grid[Stations.Every[i]] = NewRow();
        }

        private static string[] NewRow()
        {
            string[] r = new string[Hours];
            for (int i = 0; i < Hours; i++) r[i] = "";
            return r;
        }

        /// <summary>Who works this station at this hour ("" = nobody).</summary>
        public string At(string station, int hour)
        {
            string[] row;
            if (hour < 0 || hour >= Hours || !_grid.TryGetValue(station, out row)) return "";
            return row[hour];
        }

        internal void Put(string station, int hour, string empId)
        {
            string[] row;
            if (hour < 0 || hour >= Hours || !_grid.TryGetValue(station, out row)) return;
            row[hour] = empId ?? "";
            Version++;
        }

        /// <summary>Make this grid an exact copy of another one.</summary>
        internal void CopyFrom(Schedule other)
        {
            for (int s = 0; s < Stations.Every.Length; s++)
                for (int h = 0; h < Hours; h++) _grid[Stations.Every[s]][h] = other.At(Stations.Every[s], h);
            Version++;
        }

        /// <summary>Is this person on any station at this hour?</summary>
        public bool IsBusy(string empId, int hour)
        {
            for (int i = 0; i < Stations.Every.Length; i++) if (At(Stations.Every[i], hour) == empId) return true;
            return false;
        }

        /// <summary>The station this person works at this hour, or "".</summary>
        public string StationOf(string empId, int hour)
        {
            for (int i = 0; i < Stations.Every.Length; i++) if (At(Stations.Every[i], hour) == empId) return Stations.Every[i];
            return "";
        }

        /// <summary>Total scheduled hours of a person (the grid is per day, so this is hours per day).</summary>
        public int HoursOf(string empId)
        {
            int n = 0;
            for (int h = 0; h < Hours; h++) if (IsBusy(empId, h)) n++;
            return n;
        }

        /// <summary>Scheduled hours in [fromHour, toHour) (used for "worked today, so tired").</summary>
        public int HoursBetween(string empId, int fromHour, int toHour)
        {
            int n = 0;
            for (int h = Math.Max(0, fromHour); h < Math.Min(Hours, toHour); h++) if (IsBusy(empId, h)) n++;
            return n;
        }

        /// <summary>Is anyone scheduled at this hour at a station that exists?</summary>
        public bool AnyoneOn(int hour, bool hasFryer)
        {
            if (At(Stations.Grill, hour) != "" || At(Stations.Counter, hour) != "") return true;
            if (hasFryer && At(Stations.Fryer, hour) != "") return true;
            for (int i = 3; i < Stations.Every.Length; i++) if (At(Stations.Every[i], hour) != "") return true;   // step 3.4: window 2 and the waiters (rows of stations that do not exist are always empty)
            return false;
        }

        /// <summary>First hour from "fromHour" on with somebody scheduled (24 when none).</summary>
        public int FirstStaffedHour(int fromHour, bool hasFryer)
        {
            for (int h = Math.Max(0, fromHour); h < Hours; h++) if (AnyoneOn(h, hasFryer)) return h;
            return Math.Max(0, fromHour);
        }

        /// <summary>The hour (exclusive) where an unbroken run of staffed hours starting at openHour ends.</summary>
        public int CoverEnd(int openHour, bool hasFryer)
        {
            int h = Math.Max(0, openHour);
            while (h < Hours && AnyoneOn(h, hasFryer)) h++;
            return h;
        }

        /// <summary>Take a person off every station.</summary>
        internal void Remove(string empId)
        {
            for (int s = 0; s < Stations.Every.Length; s++)
            {
                string[] row = _grid[Stations.Every[s]];
                for (int h = 0; h < Hours; h++) if (row[h] == empId) row[h] = "";
            }
            Version++;
        }

        internal void ClearAll()
        {
            foreach (KeyValuePair<string, string[]> kv in _grid) for (int h = 0; h < Hours; h++) kv.Value[h] = "";
            Version++;
        }

        /// <summary>"Grill 09:00-17:00" style lines for one person (one per unbroken block).</summary>
        public List<string> Blocks(string empId)
        {
            List<string> res = new List<string>();
            for (int s = 0; s < Stations.Every.Length; s++)
            {
                string st = Stations.Every[s];
                int h = 0;
                while (h < Hours)
                {
                    if (At(st, h) != empId) { h++; continue; }
                    int e = h;
                    while (e < Hours && At(st, e) == empId) e++;
                    res.Add(Stations.Label(st) + " " + GameClock.Format(h * 60) + "-" + GameClock.Format(e * 60));
                    h = e;
                }
            }
            return res;
        }

        // ---------- saving ----------

        public void Save(SaveState s)
        {
            s.Schedule = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
            for (int i = 0; i < Stations.Every.Length; i++)
            {
                string st = Stations.Every[i];
                List<string> row = new List<string>(Hours);
                bool any = false;
                for (int h = 0; h < Hours; h++) { row.Add(At(st, h)); if (At(st, h) != "") any = true; }
                if (any) s.Schedule[st] = row;
            }
        }

        public void Load(SaveState s, ICollection<string> knownIds)
        {
            ClearAll();
            if (s.Schedule == null) return;
            foreach (KeyValuePair<string, List<string>> kv in s.Schedule)
            {
                if (!_grid.ContainsKey(kv.Key)) continue;
                for (int h = 0; h < Hours && h < kv.Value.Count; h++)
                {
                    string id = kv.Value[h] ?? "";
                    if (id != "" && !knownIds.Contains(id)) id = "";
                    Put(kv.Key, h, id);
                }
            }
        }
    }
}
