using System;
using System.Collections.Generic;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Step 6.13: the Trends window (id "trends"). Only reads State.Trends; every number, rule and tip text lives in Core.
    public static partial class GameWindows
    {
        public const string Trends = "trends";

        private static TrendRange _trendRange = TrendRange.Week;
        private static string _trendPlace = "";   // "" = all places
        private static bool _trendTable;          // "Show as table" on Overview and Hours

        private static readonly string[] Weekdays = { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };

        private static void RegisterTrends(WindowDef money)
        {
            PageDef w = money.Page(Trends, "Trends");
            w.Help = "Trends: how your days went, which dishes earn and when people come. A day is added at midnight; the last 56 days are kept.";
            w.Tab("overview", "Overview", BuildTrendOverview, SigTrends);
            w.Tab("dishes", "Dishes", BuildTrendDishes, SigTrends);
            w.Tab("hours", "Hours", BuildTrendHours, SigTrends);
        }

        private static string SigTrends()
        {
            return "" + _trendRange + _trendPlace + _trendTable + Sim.State.Trends.Days.Count + "/" + Sim.State.Trends.LastDay + Sim.Phase;
        }

        /// <summary>The filter row (range and place). False (with the empty text) before the first midnight.</summary>
        private static bool TrendFilters(UiCtx c, VisualElement root, bool viewSwitch = false)
        {
            TrendBook book = c.Sim.State.Trends;
            if (book.Days.Count == 0)
            {
                root.Add(Ui.Note("Your first day is not over yet. Come back after midnight."));
                return false;
            }
            List<string> places = book.Places();
            if (_trendPlace.Length > 0 && !places.Contains(_trendPlace)) _trendPlace = "";
            VisualElement row = Ui.Row("wrap");
            row.Add(Ui.Segmented(c, new[] { "7 days", "Season", "Year" }, i => (int)_trendRange == i, i => _trendRange = (TrendRange)i, true));
            string[] names = new string[places.Count + 1];
            names[0] = "All places";
            for (int i = 0; i < places.Count; i++) names[i + 1] = TrendBook.PlaceName(places[i]);
            VisualElement seg = Ui.Segmented(c, names, i => _trendPlace == (i == 0 ? "" : places[i - 1]), i => _trendPlace = i == 0 ? "" : places[i - 1], true);
            seg.style.marginLeft = 8;
            row.Add(seg);
            if (viewSwitch && !TrendParked(book))
            {
                VisualElement view = Ui.Segmented(c, new[] { "Charts", "Table" }, i => (i == 1) == _trendTable, i => _trendTable = i == 1, true);
                view.style.marginLeft = 8;
                row.Add(view);
            }
            root.Add(row);
            return true;
        }

        /// <summary>A place you did not work in during this range: there is no more than profit, sales and rating.</summary>
        private static bool TrendParked(TrendBook book) { return _trendPlace.Length > 0 && book.WorkedDays(_trendRange, _trendPlace).Count == 0; }

        private const string ParkedNote = "Dishes and hours are kept only for the place you work in.";

        // ------------------------------------------------------------------ Overview

        private static void BuildTrendOverview(UiCtx c, VisualElement root)
        {
            if (!TrendFilters(c, root, true)) return;
            TrendBook book = c.Sim.State.Trends;
            bool parked = TrendParked(book);
            if (parked) root.Add(Ui.Note(ParkedNote));

            TrendTotals t = book.Totals(_trendRange, _trendPlace);
            VisualElement tiles = Ui.El("trend-tiles");
            string profitTip = "Running profit: the day's money in and out without one-off purchases (upgrades, recipes, ads, rush vans), less the food used and thrown away. A day you buy a table is not a bad day. "
                + "The goals count profit differently: they take off what you buy during the day, and not the food you use."
                + (_trendPlace.Length > 0 ? " This place only: without your other places, the stand and franchise fees." : "");
            TrendTotals b = t.Before;
            tiles.Add(TrendTile("Profit", Ui.Signed(t.Profit), profitTip, b == null ? (double?)null : t.Profit - b.Profit, v => Ui.Money(v)));
            if (parked) tiles.Add(TrendTile("Sales", Ui.Money(t.Sales), "What guests paid at this place.", b == null ? (double?)null : t.Sales - b.Sales, v => Ui.Money(v)));
            else tiles.Add(TrendTile("Guests", t.Guests.ToString(), "Guests served where you worked.", b == null ? (double?)null : t.Guests - b.Guests, v => v.ToString("0")));
            tiles.Add(TrendTile("Rating", t.Rating > 0 ? Ui.StarsText(t.Rating) : "no ratings", "The average rating of the days, where you worked (or of the picked place).",
                b == null || b.Rating <= 0 || t.Rating <= 0 ? (double?)null : t.Rating - b.Rating, v => v.ToString("0.0") + " stars"));
            if (!parked) tiles.Add(TrendTile("Waste", Ui.Money(t.Waste), "What the food cost that you threw away or let spoil.", b == null ? (double?)null : t.Waste - b.Waste, v => Ui.Money(v)));
            root.Add(tiles);

            if (!parked) BuildTrendTips(c, root, book);

            TrendMetric[] metrics = parked
                ? new[] { TrendMetric.Profit, TrendMetric.Sales, TrendMetric.Rating }
                : new[] { TrendMetric.Profit, TrendMetric.Guests, TrendMetric.Rating, TrendMetric.Waste };
            if (_trendTable) { BuildTrendDayTable(c, root, book, metrics); return; }
            bool weeks = _trendRange == TrendRange.Year;
            VisualElement charts = Ui.El("mn-charts");   // two by two
            root.Add(charts);
            foreach (TrendMetric m in metrics)
            {
                string title = m == TrendMetric.Profit ? "Profit" : m == TrendMetric.Guests ? "Guests" : m == TrendMetric.Rating ? "Rating" : m == TrendMetric.Sales ? "Sales" : "Waste";
                VisualElement card = Ui.Card("mn-chart");
                charts.Add(card);
                card.Add(Ui.SectionTitle(title + (weeks ? " per week" + (m == TrendMetric.Rating ? " (average)" : " (sum)") : " per day")));
                List<BarColumn> cols = new List<BarColumn>();
                foreach (TrendPoint p in book.Series(_trendRange, _trendPlace, m))
                    cols.Add(new BarColumn { Label = "Day " + p.FirstDay, Has = p.Has, Value = p.Value, Tip = TrendWhen(p) + ": " + (p.Has ? TrendValueText(m, p.Value) : "no numbers") });
                TrendMetric metric = m;
                if (m == TrendMetric.Rating) card.Add(BarChart.Build(cols, v => v.ToString("0.#"), 1, 5));
                else card.Add(BarChart.Build(cols, v => metric == TrendMetric.Guests ? v.ToString("0.#") : (v < 0 ? "-" : "") + "$" + Math.Abs(v).ToString("0.##")));
            }
        }

        private static string TrendWhen(TrendPoint p)
        {
            if (_trendRange == TrendRange.Year) return "Days " + p.FirstDay + " to " + p.LastDay;
            return "Day " + p.FirstDay + ", " + Weekdays[(p.FirstDay - 1) % 7];
        }

        private static string TrendValueText(TrendMetric m, double v)
        {
            if (m == TrendMetric.Profit) return Ui.Signed(v);
            if (m == TrendMetric.Guests) return v + " guests";
            if (m == TrendMetric.Rating) return Ui.StarsText(v);
            return Ui.Money(v);
        }

        private static VisualElement TrendTile(string name, string value, string tip, double? change, Func<double, string> amount)
        {
            VisualElement card = Ui.Card();
            card.Add(Ui.Text(name, "t-small", "t-soft"));
            card.Add(Ui.BoldText(value, "t-big"));
            VisualElement line = Ui.Row();
            if (change == null) line.Add(Ui.Text("nothing to compare yet", "t-small", "t-faint"));
            else
            {
                double v = change.Value;
                bool same = Math.Abs(v) < 0.005;
                if (!same) line.Add(Ui.Icon(v > 0 ? "up" : "down", "icon-small"));
                line.Add(Ui.Text(same ? "Same as before" : (v > 0 ? "Up " : "Down ") + amount(Math.Abs(v)), "t-small", "t-soft"));
            }
            card.Add(line);
            Tooltip.Add(card, tip + " The change is against the same number of days just before.");
            return card;
        }

        private static void BuildTrendTips(UiCtx c, VisualElement root, TrendBook book)
        {
            root.Add(Ui.SectionTitle("What to fix (last 7 days)"));
            if (!book.HasTipData(_trendPlace)) { root.Add(Ui.Note("Tips start after " + Balance.Trends.TipDays + " days.")); return; }
            List<TrendTip> tips = book.Tips(_trendPlace);
            if (tips.Count == 0) { root.Add(Ui.Note("Nothing needs fixing this week.")); return; }
            foreach (TrendTip tip in tips)
            {
                TrendTip x = tip;
                VisualElement card = Ui.Card("card-tip", "trend-tip");
                Label text = Ui.Text(x.Text, "t-wrap", "grow");
                Tooltip.Add(text, "About " + Ui.Money(x.Cost) + " a week, roughly.");
                card.Add(text);
                string label = x.Window == "shop" ? "Shop" : x.Window == Staff ? (x.Tab == "hours" ? "Hours" : "Team") : x.Window == Stock ? "Stock" : "Prices";
                Button go = Ui.Btn("Open " + label, () => OpenTrendTip(c, x), "", null);
                if (x.Window == "shop") c.Enabled(go, () => ShopMode.Instance != null && ShopMode.Instance.CanEnter);
                card.Add(go);
                root.Add(card);
            }
        }

        /// <summary>At midnight the end-of-day window has its own order, staff and hours tabs.</summary>
        private static void OpenTrendTip(UiCtx c, TrendTip tip)
        {
            if (tip.Window == "shop") { if (ShopMode.Instance != null) ShopMode.Instance.Enter(); return; }
            if (c.Sim.Phase == DayPhase.Midnight && tip.Window == Stock) c.Root.Windows.Open(EndOfDay, "restock");
            else if (c.Sim.Phase == DayPhase.Midnight && tip.Window == Staff) c.Root.Windows.Open(EndOfDay, tip.Tab == "hours" ? "hours" : "staff");
            else c.Root.Windows.Open(tip.Window, tip.Tab);
        }

        private sealed class TrendDayRow
        {
            public TrendPoint[] Points;
        }

        private static void BuildTrendDayTable(UiCtx c, VisualElement root, TrendBook book, TrendMetric[] metrics)
        {
            List<TrendDayRow> rows = new List<TrendDayRow>();
            for (int m = 0; m < metrics.Length; m++)
            {
                List<TrendPoint> series = book.Series(_trendRange, _trendPlace, metrics[m]);
                for (int i = 0; i < series.Count; i++)
                {
                    if (m == 0) rows.Add(new TrendDayRow { Points = new TrendPoint[metrics.Length] });
                    rows[i].Points[m] = series[i];
                }
            }
            DataTable<TrendDayRow> t = new DataTable<TrendDayRow>("trends.days");
            t.Col(new Column<TrendDayRow>(_trendRange == TrendRange.Year ? "Week" : "Day") { SortKey = r => r.Points[0].FirstDay, DescFirst = true, Text = r => TrendWhen(r.Points[0]), BoldText = true });
            for (int m = 0; m < metrics.Length; m++)
            {
                int k = m;
                TrendMetric metric = metrics[m];
                t.Col(new Column<TrendDayRow>(metric.ToString(), 100)
                {
                    Right = true,
                    DescFirst = true,
                    SortKey = r => r.Points[k].Has ? (IComparable)r.Points[k].Value : null,
                    Text = r => !r.Points[k].Has ? "-" : metric == TrendMetric.Guests ? r.Points[k].Value.ToString("0") : metric == TrendMetric.Rating ? r.Points[k].Value.ToString("0.0") : metric == TrendMetric.Profit ? Ui.Signed(r.Points[k].Value) : Ui.Money(r.Points[k].Value)
                });
            }
            root.Add(t.Build(c, () => rows));
        }

        // ------------------------------------------------------------------ Dishes

        private static bool IsDrinkDish(string id) { MenuItemDef d = Catalog.Item(id); return d != null && d.IsDrink; }

        private static string DishName(string id)
        {
            if (id == Catalog.SpecialDog) return "Chili dog (special)";
            if (id == Catalog.SpecialFries) return "Loaded fries (special)";
            MenuItemDef d = Catalog.Item(id);
            return d != null ? d.Name : id;
        }

        private static void BuildTrendDishes(UiCtx c, VisualElement root)
        {
            if (!TrendFilters(c, root)) return;
            TrendBook book = c.Sim.State.Trends;
            if (TrendParked(book)) { root.Add(Ui.Note(ParkedNote)); return; }
            List<TrendDishRow> rows = book.Dishes(_trendRange, _trendPlace);
            double most = 0;
            foreach (TrendDishRow r in rows) most = Math.Max(most, r.Earned);
            DataTable<TrendDishRow> t = new DataTable<TrendDishRow>("trends.dishes") { Empty = "No dishes yet.", MaxRows = 200 };
            t.Filter("All", r => true);
            t.Filter("Food", r => !IsDrinkDish(r.Id));
            t.Filter("Drinks", r => IsDrinkDish(r.Id));
            t.Col(new Column<TrendDishRow>("Dish")
            {
                SortKey = r => DishName(r.Id),
                Cell = (cx, r) =>
                {
                    VisualElement box = Ui.El("tbl-name");
                    box.Add(Ui.DishPic(r.Id));
                    VisualElement col = Ui.Col();
                    col.Add(Ui.BoldText(DishName(r.Id)));
                    if (r.Best) col.Add(Ui.Text("Earns the most", "tbl-sub", "t-good"));
                    if (r.Worst) col.Add(Ui.Text("Earns the least", "tbl-sub", "t-bad"));
                    box.Add(col);
                    return box;
                }
            });
            t.Col(new Column<TrendDishRow>("Sold", 70) { Right = true, DescFirst = true, SortKey = r => r.Sold, Text = r => r.Sold.ToString() });
            t.Col(new Column<TrendDishRow>("Earned", 120)
            {
                Right = true,
                DescFirst = true,
                Tip = "Sold times (menu price that day minus ingredient cost), before deals and free meals.",
                SortKey = r => r.Earned,
                Cell = (cx, r) =>
                {
                    VisualElement box = Ui.Col();
                    box.Add(Ui.Text(Ui.Money(r.Earned), "t-right"));
                    VisualElement bar = Ui.Bar(most > 0 ? (float)(r.Earned / most) : 0f);
                    bar.style.width = 100;
                    box.Add(bar);
                    return box;
                }
            });
            t.Col(new Column<TrendDishRow>("Each", 80) { Right = true, DescFirst = true, SortKey = r => r.Each, Text = r => r.Sold > 0 ? Ui.Money(r.Each) : "-", Tip = "What you earned on one portion." });
            t.Col(new Column<TrendDishRow>("Cost %", 80) { Right = true, DescFirst = true, SortKey = r => r.CostShare, Text = r => r.Sold > 0 ? Ui.Pct(r.CostShare) : "-", Tip = "Ingredient cost as a share of the price. Lower is better." });
            root.Add(t.Build(c, () => rows));
        }

        // ------------------------------------------------------------------ Hours

        private sealed class TrendHourRow { public int Hour; public double Served, Lost; }

        private static void BuildTrendHours(UiCtx c, VisualElement root)
        {
            if (!TrendFilters(c, root, true)) return;
            TrendBook book = c.Sim.State.Trends;
            if (TrendParked(book)) { root.Add(Ui.Note(ParkedNote)); return; }
            TrendHourStats h = book.Hours(_trendRange, _trendPlace);
            int first = 24, last = -1;
            for (int i = 0; i < 24; i++)
                if (h.OpenDays[i] > 0 || h.Served[i] > 0 || h.Lost[i] > 0) { first = Math.Min(first, i); last = i; }
            if (last < 0) { root.Add(Ui.Note("No open hours in these days.")); return; }

            if (_trendTable)
            {
                List<TrendHourRow> rows = new List<TrendHourRow>();
                for (int i = first; i <= last; i++) rows.Add(new TrendHourRow { Hour = i, Served = h.Served[i], Lost = h.Lost[i] });
                DataTable<TrendHourRow> t = new DataTable<TrendHourRow>("trends.hours");
                t.Col(new Column<TrendHourRow>("Hour") { BoldText = true, SortKey = r => r.Hour, Text = r => GameClock.Format(r.Hour * 60) });
                t.Col(new Column<TrendHourRow>("Served a day", 130) { Right = true, DescFirst = true, SortKey = r => r.Served, Text = r => r.Served.ToString("0.0") });
                t.Col(new Column<TrendHourRow>("Lost a day", 130) { Right = true, DescFirst = true, SortKey = r => r.Lost, Text = r => r.Lost.ToString("0.0") });
                root.Add(t.Build(c, () => rows));
                return;
            }
            VisualElement served = Ui.Card();
            served.Add(Ui.SectionTitle("Guests served per hour (average a day)"));
            served.Add(HourChart(h.Served, first, last, "served"));
            root.Add(served);
            VisualElement lost = Ui.Card();
            lost.Add(Ui.SectionTitle("Guests lost to the line (average a day)"));
            lost.Add(HourChart(h.Lost, first, last, "lost"));
            root.Add(lost);
        }

        private static VisualElement HourChart(double[] values, int first, int last, string word)
        {
            List<BarColumn> cols = new List<BarColumn>();
            for (int i = first; i <= last; i++)
                cols.Add(new BarColumn { Label = GameClock.Format(i * 60), Has = true, Value = values[i], Tip = GameClock.Format(i * 60) + ": " + values[i].ToString("0.0") + " " + word + " a day" });
            return BarChart.Build(cols, v => v.ToString("0.#"));
        }
    }
}
