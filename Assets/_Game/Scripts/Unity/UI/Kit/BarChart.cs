using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace Cafe.Unity.UI
{
    /// <summary>One column of a <see cref="BarChart"/>. Has = false is a gap.</summary>
    public struct BarColumn
    {
        public string Label;   // under the axis
        public bool Has;
        public double Value;
        public string Tip;
    }

    /// <summary>
    /// Step 6.13: columns on one baseline, made of plain boxes (classes "chart-..." in Cafe.uss). One series and one axis:
    /// values above the baseline, losses below it in another colour, the best one highlighted. The best and the last column carry their value.
    /// </summary>
    public static class BarChart
    {
        private const int MaxDateLabels = 8;

        public static VisualElement Build(IList<BarColumn> cols, Func<double, string> format, double baseline = 0, double? top = null)
        {
            double lo = baseline, hi = top ?? baseline;
            int best = -1, last = -1;
            for (int i = 0; i < cols.Count; i++)
            {
                if (!cols[i].Has) continue;
                lo = Math.Min(lo, cols[i].Value);
                hi = Math.Max(hi, cols[i].Value);
                if (best < 0 || cols[i].Value > cols[best].Value) best = i;
                last = i;
            }
            if (hi - lo < 1e-9) hi = lo + 1;
            // round grid lines: 2 or 3 steps of 1, 2 or 5
            double step = NiceStep((hi - lo) / 3.0);
            double min = baseline + Math.Floor((lo - baseline) / step + 1e-9) * step;
            double max = baseline + Math.Ceiling((hi - baseline) / step - 1e-9) * step;
            Func<double, float> y = v => (float)((max - v) / (max - min) * 100.0);   // percent from the top

            VisualElement chart = Ui.El("chart");
            VisualElement main = Ui.El("chart-main");
            VisualElement axis = Ui.El("chart-axis");
            VisualElement plot = Ui.El("chart-plot");
            for (double v = min; v <= max + step * 0.5; v += step)
            {
                Label l = Ui.Text(format(v), "chart-tick");
                l.style.top = Pct(y(v));
                axis.Add(l);
                VisualElement line = Ui.El("chart-grid", Math.Abs(v - baseline) < step * 0.01 ? "chart-zero" : "");
                line.style.top = Pct(y(v));
                line.pickingMode = PickingMode.Ignore;
                plot.Add(line);
            }

            VisualElement row = Ui.El("chart-cols");
            VisualElement dates = Ui.El("chart-dates");
            int every = Math.Max(1, (cols.Count + MaxDateLabels - 1) / MaxDateLabels);
            for (int i = 0; i < cols.Count; i++)
            {
                BarColumn c = cols[i];
                VisualElement col = Ui.El("chart-col");   // full height: the tooltip's hit area
                if (c.Tip != null) Tooltip.Add(col, c.Tip);
                if (c.Has)
                {
                    bool down = c.Value < baseline;
                    float a = y(Math.Max(c.Value, baseline)), b = y(Math.Min(c.Value, baseline));
                    VisualElement bar = Ui.El("chart-bar", down ? "down" : "up");
                    bar.style.top = Pct(a);
                    bar.style.height = Pct(b - a);
                    if (i == best && !down) bar.AddToClassList("peak");
                    col.Add(bar);
                    if (i == best || i == last)
                    {
                        Label l = Ui.Text(format(c.Value), "chart-value");
                        l.style.top = Pct(down ? b : a);
                        if (down) l.AddToClassList("down");
                        col.Add(l);
                    }
                }
                row.Add(col);

                VisualElement cell = Ui.El("chart-date");
                if ((cols.Count - 1 - i) % every == 0) cell.Add(Ui.Text(c.Label, "chart-date-text"));
                dates.Add(cell);
            }
            plot.Add(row);
            main.Add(axis);
            main.Add(plot);
            chart.Add(main);
            chart.Add(dates);
            return chart;
        }

        private static Length Pct(float v) { return new Length(v, LengthUnit.Percent); }

        private static double NiceStep(double raw)
        {
            double pow = Math.Pow(10, Math.Floor(Math.Log10(Math.Max(raw, 1e-6))));
            double f = raw / pow;
            return (f <= 1 ? 1 : f <= 2 ? 2 : f <= 5 ? 5 : 10) * pow;
        }
    }
}
