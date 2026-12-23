using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Cafe.Core
{
    // step 6.13: Trends. One entry per day, written at midnight; the queries below only read it.

    /// <summary>Step 6.13: how far back the Trends window looks. Week = 7 days, Season = the season so far, Year = the last 56 days.</summary>
    public enum TrendRange { Week, Season, Year }

    /// <summary>Step 6.13: what a day chart shows.</summary>
    public enum TrendMetric { Profit, Guests, Rating, Waste, Sales }

    /// <summary>Step 6.13: one dish on one day.</summary>
    public sealed class TrendDish
    {
        public int Sold;
        public double Price;   // the menu price that day
        public double Cost;    // one portion's ingredients
    }

    /// <summary>Step 6.13: a restaurant you were not in, that night.</summary>
    public sealed class TrendRow
    {
        public string Place = "";
        public double Net, Sales, Rating;   // rating 0 = closed
    }

    /// <summary>Step 6.13: one day as the book keeps it.</summary>
    public sealed class TrendDay
    {
        public int Day;
        public string Place = "";          // where you worked
        public double Profit;              // running profit, all places together
        public double Side;                // the stand's own income and franchise fees inside Profit
        public double Sales, Rating, Waste;
        public int Served;
        public int LostLine, LostSoldOut, LostTable, LostNeeds, LostRival;
        public int OpenHour, CloseHour;    // open from OpenHour up to (not including) CloseHour
        public readonly int[] ServedByHour = new int[24];
        public readonly int[] LostByHour = new int[24];
        public readonly Dictionary<string, TrendDish> Dishes = new Dictionary<string, TrendDish>();
        public readonly Dictionary<string, double> StarsLost = new Dictionary<string, double>();
        public readonly List<TrendRow> Rows = new List<TrendRow>();

        /// <summary>The profit of the place you worked in: all places minus the others, the stand and the franchises.</summary>
        public double OwnProfit
        {
            get
            {
                double p = Profit - Side;
                for (int i = 0; i < Rows.Count; i++) p -= Rows[i].Net;
                return p;
            }
        }

        public TrendRow Row(string place)
        {
            for (int i = 0; i < Rows.Count; i++) if (Rows[i].Place == place) return Rows[i];
            return null;
        }
    }

    /// <summary>Step 6.13: one column of a day chart (one day, or one week in the Year range). Has = false is a gap.</summary>
    public sealed class TrendPoint
    {
        public int FirstDay, LastDay;
        public bool Has;
        public double Value;
    }

    /// <summary>Step 6.13: the four numbers of a range, and the same number of days just before it (null without that data).</summary>
    public sealed class TrendTotals
    {
        public double Profit, Sales, Waste, Rating;   // rating: the average of the rated days, 0 = none
        public int Guests;
        public int Days, WorkedDays, RatedDays;
        public TrendTotals Before;
    }

    public sealed class TrendDishRow
    {
        public string Id;
        public int Sold;
        public double Earned;      // sold x (price - cost), before deals and free meals
        public double Each;        // earned on one portion
        public double CostShare;   // cost / price
        public bool Best, Worst;
    }

    /// <summary>Step 6.13: guests per hour, on an average day you worked.</summary>
    public sealed class TrendHourStats
    {
        public readonly double[] Served = new double[24];
        public readonly double[] Lost = new double[24];
        public readonly int[] OpenDays = new int[24];
        public int Days;
    }

    public sealed class TrendTip
    {
        public string Rule;     // "line", "soldout", "waste", "thin", "slow", "quiet", "stars"
        public string Cause;    // no two tips about the same cause
        public string Text;
        public double Cost;     // what it costs in a week, estimated
        public string Window;   // the window to open ("shop" = the Shop)
        public string Tab;
    }

    /// <summary>Step 6.13: <see cref="GameState.Trends"/>. Places: "" in a query means all places.</summary>
    public sealed class TrendBook
    {
        public readonly List<TrendDay> Days = new List<TrendDay>();
        /// <summary>For checks: nothing is written while this is set.</summary>
        public bool Off;

        public int LastDay { get { return Days.Count == 0 ? 0 : Days[Days.Count - 1].Day; } }

        public void Add(TrendDay d)
        {
            Days.RemoveAll(x => x.Day >= d.Day);
            Days.Add(d);
            if (Days.Count > Calendar.DaysPerYear) Days.RemoveRange(0, Days.Count - Calendar.DaysPerYear);
        }

        /// <summary>Step 6.14: a removed own dish leaves the history, so the next one in its place starts clean.</summary>
        internal void Forget(string dishId) { for (int i = 0; i < Days.Count; i++) Days[i].Dishes.Remove(dishId); }

        public static string PlaceName(string id) { return id == Balance.City.CornerId ? Catalog.CornerStreet.Name : Catalog.PlaceName(id); }

        /// <summary>Every place in the data.</summary>
        public List<string> Places()
        {
            List<string> l = new List<string>();
            for (int i = 0; i < Days.Count; i++)
            {
                if (!l.Contains(Days[i].Place)) l.Add(Days[i].Place);
                for (int k = 0; k < Days[i].Rows.Count; k++) if (!l.Contains(Days[i].Rows[k].Place)) l.Add(Days[i].Rows[k].Place);
            }
            return l;
        }

        /// <summary>The first day number of a range; it ends with the last day in the book.</summary>
        public int FirstDayOf(TrendRange range)
        {
            int last = LastDay;
            if (range == TrendRange.Week) return Math.Max(1, last - Balance.Trends.WeekDays + 1);
            if (range == TrendRange.Season) return Calendar.FirstDayOf(Calendar.SeasonOf(last), last);
            return Math.Max(1, last - Calendar.DaysPerYear + 1);
        }

        public List<TrendDay> TrendDays(TrendRange range) { return Between(FirstDayOf(range), LastDay); }

        private List<TrendDay> Between(int from, int to)
        {
            List<TrendDay> l = new List<TrendDay>();
            for (int i = 0; i < Days.Count; i++) if (Days[i].Day >= from && Days[i].Day <= to) l.Add(Days[i]);
            return l;
        }

        /// <summary>The days of a range on which you worked in this place.</summary>
        public List<TrendDay> WorkedDays(TrendRange range, string place)
        {
            List<TrendDay> l = TrendDays(range);
            if (place.Length > 0) l.RemoveAll(d => d.Place != place);
            return l;
        }

        /// <summary>
        /// One number of one day; false when the data has none (a gap). A closed day is a gap, not a zero, unless money still moved.
        /// A parked place has only profit, sales and rating.
        /// </summary>
        public static bool TryValue(TrendDay d, string place, TrendMetric m, out double v)
        {
            v = 0;
            if (place.Length == 0 || d.Place == place)
            {
                bool closed = d.CloseHour <= d.OpenHour && d.Served == 0;
                switch (m)
                {
                    case TrendMetric.Profit: v = place.Length == 0 ? d.Profit : d.OwnProfit; break;
                    case TrendMetric.Guests: v = d.Served; return !closed;
                    case TrendMetric.Rating: v = d.Rating; return d.Rating > 0;
                    case TrendMetric.Waste: v = d.Waste; break;
                    default: v = d.Sales; break;
                }
                return !closed || Math.Abs(v) >= 0.005;
            }
            TrendRow r = d.Row(place);
            if (r == null) return false;
            bool open = r.Rating > 0;
            if (m == TrendMetric.Profit) { v = r.Net; return open || Math.Abs(v) >= 0.005; }   // closed with rent to pay: a real loss
            if (m == TrendMetric.Sales) { v = r.Sales; return open; }
            if (m == TrendMetric.Rating) { v = r.Rating; return open; }
            return false;
        }

        /// <summary>A column per day; in the Year range a column per week (the sum, or the average for the rating).</summary>
        public List<TrendPoint> Series(TrendRange range, string place, TrendMetric m)
        {
            List<TrendPoint> l = new List<TrendPoint>();
            if (Days.Count == 0) return l;
            int last = LastDay, from = Math.Max(FirstDayOf(range), Days[0].Day);
            int at = 0, count = 0;
            TrendPoint p = null;
            for (int day = from; day <= last; day++)
            {
                // weeks start on day 1, 8, 15...
                if (p == null || range != TrendRange.Year || (day - 1) % 7 == 0) { p = new TrendPoint { FirstDay = day }; l.Add(p); count = 0; }
                p.LastDay = day;
                while (at < Days.Count && Days[at].Day < day) at++;
                double v;
                if (at >= Days.Count || Days[at].Day != day || !TryValue(Days[at], place, m, out v)) continue;
                count++;
                p.Value = m == TrendMetric.Rating ? p.Value + (v - p.Value) / count : p.Value + v;
                p.Has = true;
            }
            return l;
        }

        private static TrendTotals Sum(List<TrendDay> days, string place)
        {
            TrendTotals t = new TrendTotals();
            double stars = 0;
            for (int i = 0; i < days.Count; i++)
            {
                double v;
                bool any = false;
                if (TryValue(days[i], place, TrendMetric.Profit, out v)) { t.Profit += v; any = true; }
                if (TryValue(days[i], place, TrendMetric.Sales, out v)) t.Sales += v;
                if (place.Length == 0 || days[i].Place == place) t.WorkedDays++;
                if (TryValue(days[i], place, TrendMetric.Waste, out v)) t.Waste += v;
                if (TryValue(days[i], place, TrendMetric.Guests, out v)) t.Guests += (int)v;
                if (TryValue(days[i], place, TrendMetric.Rating, out v)) { stars += v; t.RatedDays++; }
                if (any) t.Days++;
            }
            t.Rating = t.RatedDays == 0 ? 0 : stars / t.RatedDays;
            return t;
        }

        /// <summary>The range's totals. Before = the same number of days just before, only when the book has all of them.</summary>
        public TrendTotals Totals(TrendRange range, string place)
        {
            int from = FirstDayOf(range), length = LastDay - from + 1;
            TrendTotals t = Sum(TrendDays(range), place);
            if (Days.Count == 0 || from - length < 1) return t;
            List<TrendDay> before = Between(from - length, from - 1);
            if (before.Count != length) return t;
            TrendTotals b = Sum(before, place);
            // a place you were in (or had) for a different number of days cannot be compared
            if (b.Days == t.Days && b.WorkedDays == t.WorkedDays && t.Days > 0) t.Before = b;
            return t;
        }

        /// <summary>Dishes sold or on the menu in the days you worked there, the best earner first.</summary>
        public List<TrendDishRow> Dishes(TrendRange range, string place)
        {
            Dictionary<string, TrendDishRow> by = new Dictionary<string, TrendDishRow>();
            Dictionary<string, double[]> money = new Dictionary<string, double[]>();   // revenue, cost
            List<TrendDishRow> l = new List<TrendDishRow>();
            foreach (TrendDay d in WorkedDays(range, place))
                foreach (KeyValuePair<string, TrendDish> kv in d.Dishes)
                {
                    TrendDishRow r;
                    if (!by.TryGetValue(kv.Key, out r)) { r = new TrendDishRow { Id = kv.Key }; by[kv.Key] = r; money[kv.Key] = new double[2]; l.Add(r); }
                    r.Sold += kv.Value.Sold;
                    money[kv.Key][0] += kv.Value.Sold * kv.Value.Price;
                    money[kv.Key][1] += kv.Value.Sold * kv.Value.Cost;
                }
            foreach (TrendDishRow r in l)
            {
                double revenue = money[r.Id][0], cost = money[r.Id][1];
                r.Earned = revenue - cost;
                r.Each = r.Sold > 0 ? r.Earned / r.Sold : 0;
                r.CostShare = revenue > 0 ? cost / revenue : 0;
            }
            l.Sort((a, b) => a.Earned != b.Earned ? b.Earned.CompareTo(a.Earned) : string.CompareOrdinal(a.Id, b.Id));
            if (l.Count > 1 && l[0].Earned > l[l.Count - 1].Earned) { l[0].Best = true; l[l.Count - 1].Worst = true; }
            return l;
        }

        public TrendHourStats Hours(TrendRange range, string place)
        {
            TrendHourStats s = new TrendHourStats();
            foreach (TrendDay d in WorkedDays(range, place))
            {
                s.Days++;
                for (int h = 0; h < 24; h++)
                {
                    s.Served[h] += d.ServedByHour[h];
                    s.Lost[h] += d.LostByHour[h];
                    if (h >= d.OpenHour && h < d.CloseHour) s.OpenDays[h]++;
                }
            }
            for (int h = 0; h < 24 && s.Days > 0; h++) { s.Served[h] /= s.Days; s.Lost[h] /= s.Days; }
            return s;
        }

        // ---------- tips ----------

        /// <summary>Enough days for tips?</summary>
        public bool HasTipData(string place) { return WorkedDays(TrendRange.Week, place).Count >= Balance.Trends.TipDays; }

        /// <summary>The (at most 3) costliest problems of the last 7 days, largest first. Empty with too little data.</summary>
        public List<TrendTip> Tips(string place)
        {
            List<TrendTip> tips = new List<TrendTip>();
            List<TrendDay> days = WorkedDays(TrendRange.Week, place);
            if (days.Count < Balance.Trends.TipDays) return tips;

            int served = 0, line = 0, soldOut = 0, rated = 0;
            double sales = 0, waste = 0, stars = 0;
            int[] lostAt = new int[24], servedAt = new int[24], openDays = new int[24];
            Dictionary<string, double> topics = new Dictionary<string, double>();
            foreach (TrendDay d in days)
            {
                served += d.Served;
                line += d.LostLine + d.LostTable;
                soldOut += d.LostSoldOut;
                sales += d.Sales;
                waste += d.Waste;
                if (d.Rating > 0) { stars += d.Rating; rated++; }
                for (int h = 0; h < 24; h++)
                {
                    lostAt[h] += d.LostByHour[h];
                    servedAt[h] += d.ServedByHour[h];
                    if (h >= d.OpenHour && h < d.CloseHour) openDays[h]++;
                }
                foreach (KeyValuePair<string, double> kv in d.StarsLost)
                {
                    double v;
                    topics.TryGetValue(kv.Key, out v);
                    topics[kv.Key] = v + kv.Value;
                }
            }
            double perGuest = served > 0 && sales > 0 ? sales / served : Balance.Trends.SalePerGuest;

            if (line > 0 && line >= Balance.Trends.LineShare * (served + line) - 1e-9)
            {
                int peak = 0;
                for (int h = 1; h < 24; h++) if (lostAt[h] > lostAt[peak]) peak = h;
                tips.Add(new TrendTip
                {
                    Rule = "line", Cause = "wait", Cost = line * perGuest, Window = "staff", Tab = "hours",
                    Text = Count(line, "guest") + " gave up on the line this week" + (lostAt[peak] > 0 ? ", most around " + GameClock.Format(peak * 60) : "") + ". Add people then."
                });
            }
            if (soldOut > 0 && soldOut >= Balance.Trends.SoldOutShare * (served + soldOut) - 1e-9)
                tips.Add(new TrendTip
                {
                    Rule = "soldout", Cause = "soldout", Cost = soldOut * perGuest, Window = "stock", Tab = "onhand",
                    Text = Count(soldOut, "guest") + " found something sold out. Order more."
                });
            if (waste > 0 && waste >= Balance.Trends.WasteShare * sales - 1e-9)
                tips.Add(new TrendTip
                {
                    Rule = "waste", Cause = "waste", Cost = waste, Window = "stock", Tab = "onhand",
                    Text = "You threw away " + Wallet.Money(waste) + " of food. Order or prep less."
                });
            DishTips(tips, days);
            TrendDay lastOpen = days.FindLast(d => d.CloseHour > d.OpenHour);   // a closed day has no hours
            if (lastOpen != null) QuietTip(tips, lastOpen, servedAt, openDays);
            if (rated > 0 && stars / rated < Balance.Trends.LowStars - 1e-9) StarsTip(tips, topics, (Balance.Trends.LowStars - stars / rated) * Balance.Trends.SalesPerStar * sales);

            tips.Sort((a, b) => a.Cost != b.Cost ? b.Cost.CompareTo(a.Cost) : string.CompareOrdinal(a.Rule, b.Rule));
            HashSet<string> causes = new HashSet<string>();
            tips.RemoveAll(t => !causes.Add(t.Cause));
            if (tips.Count > Balance.Trends.MaxTips) tips.RemoveRange(Balance.Trends.MaxTips, tips.Count - Balance.Trends.MaxTips);
            return tips;
        }

        private static string Count(int n, string word) { return n + " " + word + (n == 1 ? "" : "s"); }

        /// <summary>The costliest thin dish and the slowest dish (dishes of the normal menu only).</summary>
        private static void DishTips(List<TrendTip> tips, List<TrendDay> days)
        {
            int total = 0;
            foreach (TrendDay d in days) foreach (TrendDish x in d.Dishes.Values) total += x.Sold;
            TrendDay latest = days[days.Count - 1];
            int menu = 0;
            foreach (string id in latest.Dishes.Keys) if (Catalog.Item(id) != null) menu++;

            TrendTip thin = null;
            string slow = null;
            int slowSold = int.MaxValue;
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef def = Catalog.Items[i];
                int sold = 0, onMenu = 0;
                double revenue = 0, cost = 0;
                foreach (TrendDay d in days)
                {
                    TrendDish x;
                    if (!d.Dishes.TryGetValue(def.Id, out x)) continue;
                    onMenu++;
                    sold += x.Sold;
                    revenue += x.Sold * x.Price;
                    cost += x.Sold * x.Cost;
                }
                if (sold >= Balance.Trends.ThinSold && cost > Balance.Trends.ThinShare * revenue + 1e-9)
                {
                    double over = cost - Balance.Trends.ThinShare * revenue;
                    if (thin == null || over > thin.Cost)
                        thin = new TrendTip
                        {
                            Rule = "thin", Cause = "dish:" + def.Id, Cost = over, Window = "menu", Tab = "prices",
                            Text = def.Name + " costs " + Wallet.Money(cost / sold) + " and sells for " + Wallet.Money(revenue / sold) + ". Raise the price."
                        };
                }
                if (onMenu == days.Count && menu >= Balance.Trends.SlowMenu && total > 0 && sold < Balance.Trends.SlowShare * total - 1e-9 && sold < slowSold) { slow = def.Id; slowSold = sold; }
            }
            if (thin != null) tips.Add(thin);
            if (slow != null)
                tips.Add(new TrendTip
                {
                    Rule = "slow", Cause = "dish:" + slow, Cost = Balance.Trends.SlowDishCost, Window = "menu", Tab = "prices",
                    Text = "Almost nobody orders " + Catalog.Item(slow).Name + ". Switch it off or make it cheaper."
                });
        }

        /// <summary>The emptier of today's first and last open hour, when hardly anyone comes then.</summary>
        private static void QuietTip(List<TrendTip> tips, TrendDay latest, int[] servedAt, int[] openDays)
        {
            int first = latest.OpenHour, last = latest.CloseHour - 1;
            if (last <= first) return;
            int pick = -1;
            double best = Balance.Trends.QuietGuests;
            foreach (int h in new[] { last, first })
            {
                if (openDays[h] < Balance.Trends.QuietDays) continue;
                double per = servedAt[h] / (double)openDays[h];
                if (per < best - 1e-9) { best = per; pick = h; }
            }
            if (pick < 0) return;
            tips.Add(new TrendTip
            {
                Rule = "quiet", Cause = "quiet", Cost = openDays[pick] * Balance.Trends.QuietHourCost, Window = "staff", Tab = "hours",
                Text = "Hardly anyone comes at " + GameClock.Format(pick * 60) + (pick == last ? ". Close earlier." : ". Open later.")
            });
        }

        // topic, text, window, tab
        private static readonly string[][] Topics =
        {
            new[] { "wait", "Waiting costs you the most stars.", "staff", "hours" },
            new[] { "food", "The food costs you the most stars.", "stock", "onhand" },
            new[] { "price", "Your prices cost you the most stars.", "menu", "prices" },
            new[] { "clean", "Dirt costs you the most stars.", "staff", "team" },
            new[] { "place", "The place itself costs you the most stars.", "shop", "" },
            new[] { "staff", "Your service costs you the most stars.", "staff", "team" },
        };

        private static void StarsTip(List<TrendTip> tips, Dictionary<string, double> lost, double cost)
        {
            string[] worst = null;
            double most = 0;
            for (int i = 0; i < Topics.Length; i++)
            {
                double v;
                if (lost.TryGetValue(Topics[i][0], out v) && v > most) { most = v; worst = Topics[i]; }
            }
            if (worst == null) return;
            tips.Add(new TrendTip { Rule = "stars", Cause = worst[0] == "wait" ? "wait" : "stars", Cost = cost, Text = worst[1], Window = worst[2], Tab = worst[3] });
        }

        // ---------- save ----------

        internal void Save(SaveState s)
        {
            if (Days.Count == 0) { s.Trends = null; return; }
            TrendsSave t = new TrendsSave();
            foreach (TrendDay d in Days)
            {
                TrendDaySave x = new TrendDaySave
                {
                    Day = d.Day, Place = d.Place, Profit = Cents(d.Profit), Side = Cents(d.Side), Sales = Cents(d.Sales), Rating = Cents(d.Rating), Waste = Cents(d.Waste),
                    Served = d.Served, Open = d.OpenHour, Close = d.CloseHour,
                    Lost = Trim(new[] { d.LostLine, d.LostSoldOut, d.LostTable, d.LostNeeds, d.LostRival }),
                    ServedByHour = Trim(d.ServedByHour), LostByHour = Trim(d.LostByHour)
                };
                if (d.Dishes.Count > 0)
                {
                    x.Dishes = new SortedDictionary<string, double[]>(StringComparer.Ordinal);
                    foreach (KeyValuePair<string, TrendDish> kv in d.Dishes) x.Dishes[kv.Key] = new[] { kv.Value.Sold, Cents(kv.Value.Price), Cents(kv.Value.Cost) };
                }
                if (d.StarsLost.Count > 0)
                {
                    x.StarsLost = new SortedDictionary<string, double>(StringComparer.Ordinal);
                    foreach (KeyValuePair<string, double> kv in d.StarsLost) x.StarsLost[kv.Key] = Cents(kv.Value);
                }
                if (d.Rows.Count > 0)
                {
                    x.Rows = new List<TrendRowSave>();
                    foreach (TrendRow r in d.Rows) x.Rows.Add(new TrendRowSave { Place = r.Place, Net = Cents(r.Net), Sales = Cents(r.Sales), Rating = Cents(r.Rating) });
                }
                t.Days.Add(x);
            }
            s.Trends = JObject.FromObject(t);
        }

        /// <summary>A broken day is skipped and bad numbers are dropped; days come out sorted, one per number, at most 56.</summary>
        internal void Load(SaveState s, int today)
        {
            Days.Clear();
            JObject block = s.Trends as JObject;
            JArray list = block == null ? null : block["days"] as JArray;
            if (list == null) return;
            SortedDictionary<int, TrendDay> by = new SortedDictionary<int, TrendDay>();
            foreach (JToken token in list)
            {
                TrendDaySave x = null;
                try { x = token.ToObject<TrendDaySave>(); }
                catch (Exception) { }   // one broken day must not lose the save
                if (x == null || x.Day < 1 || x.Day > today || string.IsNullOrEmpty(x.Place)) continue;
                TrendDay d = new TrendDay
                {
                    Day = x.Day, Place = x.Place, Profit = Money(x.Profit), Side = Money(x.Side), Sales = Math.Max(0, Money(x.Sales)), Waste = Math.Max(0, Money(x.Waste)),
                    Rating = Stars(x.Rating), Served = Num(x.Served), OpenHour = Math.Max(0, Math.Min(24, x.Open)), CloseHour = Math.Max(0, Math.Min(24, x.Close))
                };
                d.LostLine = At(x.Lost, 0); d.LostSoldOut = At(x.Lost, 1); d.LostTable = At(x.Lost, 2); d.LostNeeds = At(x.Lost, 3); d.LostRival = At(x.Lost, 4);
                for (int h = 0; h < 24; h++) { d.ServedByHour[h] = At(x.ServedByHour, h); d.LostByHour[h] = At(x.LostByHour, h); }
                if (x.Dishes != null)
                    foreach (KeyValuePair<string, double[]> kv in x.Dishes)
                    {
                        bool known = Catalog.Item(kv.Key) != null || kv.Key == Catalog.SpecialDog || kv.Key == Catalog.SpecialFries;
                        double[] a = kv.Value;
                        if (!known || a == null || a.Length < 3 || !(Money(a[0]) >= 0) || Money(a[1]) < 0 || Money(a[2]) < 0) continue;
                        d.Dishes[kv.Key] = new TrendDish { Sold = Num((int)Money(a[0])), Price = Money(a[1]), Cost = Money(a[2]) };
                    }
                if (x.StarsLost != null)
                    foreach (KeyValuePair<string, double> kv in x.StarsLost)
                        if (Money(kv.Value) > 0) d.StarsLost[kv.Key] = Money(kv.Value);
                if (x.Rows != null)
                    foreach (TrendRowSave r in x.Rows)
                        if (r != null && !string.IsNullOrEmpty(r.Place) && d.Row(r.Place) == null)
                            d.Rows.Add(new TrendRow { Place = r.Place, Net = Money(r.Net), Sales = Math.Max(0, Money(r.Sales)), Rating = Stars(r.Rating) });
                by[d.Day] = d;
            }
            foreach (TrendDay d in by.Values) Add(d);
        }

        private static double Cents(double v) { return Math.Round(v, 2); }
        private static double Money(double v) { return double.IsNaN(v) || double.IsInfinity(v) || Math.Abs(v) > Balance.Trends.MaxMoney ? 0 : v; }
        private static double Stars(double v) { v = Money(v); return v >= 1 && v <= 5 ? v : 0; }
        private static int Num(int v) { return v < 0 || v > Balance.Trends.MaxCount ? 0 : v; }
        private static int At(int[] a, int i) { return a != null && i < a.Length ? Num(a[i]) : 0; }

        /// <summary>Without the zeros at the end; null when all are zero.</summary>
        private static int[] Trim(int[] a)
        {
            int n = a.Length;
            while (n > 0 && a[n - 1] == 0) n--;
            if (n == 0) return null;
            int[] t = new int[n];
            Array.Copy(a, t, n);
            return t;
        }
    }

    /// <summary>Step 6.13: writes a block on one line: the save file is indented, and 56 days of numbers would fill it.</summary>
    public sealed class OneLineJson : JsonConverter
    {
        public override bool CanConvert(Type type) { return typeof(JToken).IsAssignableFrom(type); }
        public override object ReadJson(JsonReader reader, Type type, object existing, JsonSerializer serializer) { return JToken.Load(reader); }
        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer) { writer.WriteRawValue(((JToken)value).ToString(Formatting.None)); }
    }

    /// <summary>Step 6.13: the "trends" block. Short keys, zeros left out.</summary>
    public sealed class TrendsSave
    {
        [JsonProperty("days")] public List<TrendDaySave> Days = new List<TrendDaySave>();
    }

    public sealed class TrendDaySave
    {
        [JsonProperty("d")] public int Day;
        [JsonProperty("p")] public string Place = "";
        [JsonProperty("pr", DefaultValueHandling = DefaultValueHandling.Ignore)] public double Profit;
        [JsonProperty("sd", DefaultValueHandling = DefaultValueHandling.Ignore)] public double Side;
        [JsonProperty("s", DefaultValueHandling = DefaultValueHandling.Ignore)] public double Sales;
        [JsonProperty("r", DefaultValueHandling = DefaultValueHandling.Ignore)] public double Rating;
        [JsonProperty("w", DefaultValueHandling = DefaultValueHandling.Ignore)] public double Waste;
        [JsonProperty("n", DefaultValueHandling = DefaultValueHandling.Ignore)] public int Served;
        [JsonProperty("o", DefaultValueHandling = DefaultValueHandling.Ignore)] public int Open;
        [JsonProperty("c", DefaultValueHandling = DefaultValueHandling.Ignore)] public int Close;
        [JsonProperty("lo", NullValueHandling = NullValueHandling.Ignore)] public int[] Lost;   // line, sold out, no table, needs, rival
        [JsonProperty("h", NullValueHandling = NullValueHandling.Ignore)] public int[] ServedByHour;
        [JsonProperty("l", NullValueHandling = NullValueHandling.Ignore)] public int[] LostByHour;
        [JsonProperty("di", NullValueHandling = NullValueHandling.Ignore)] public SortedDictionary<string, double[]> Dishes;   // sold, price, unit cost
        [JsonProperty("sl", NullValueHandling = NullValueHandling.Ignore)] public SortedDictionary<string, double> StarsLost;
        [JsonProperty("ro", NullValueHandling = NullValueHandling.Ignore)] public List<TrendRowSave> Rows;
    }

    public sealed class TrendRowSave
    {
        [JsonProperty("p")] public string Place = "";
        [JsonProperty("n", DefaultValueHandling = DefaultValueHandling.Ignore)] public double Net;
        [JsonProperty("s", DefaultValueHandling = DefaultValueHandling.Ignore)] public double Sales;
        [JsonProperty("r", DefaultValueHandling = DefaultValueHandling.Ignore)] public double Rating;
    }
}
