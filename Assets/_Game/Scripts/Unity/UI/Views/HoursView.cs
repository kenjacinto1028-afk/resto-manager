using System;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Staff window, Hours tab: opening times and the 24-hour schedule grid.
    public static partial class GameWindows
    {
        private static string _brush = "";       // the person whose name is "painted" into the grid
        private static string _hoursHint = "";

        private static string SigHours()
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            System.Collections.Generic.List<Employee> p = Sim.Staff.People;
            for (int i = 0; i < p.Count; i++) sb.Append(p[i].Id).Append(',');
            sb.Append(Sim.HasFryer).Append(string.Join(",", Sim.HoursRows()));
            for (int i = 0; i < p.Count; i++) sb.Append(p[i].Resting ? "r" : "w").Append(p[i].Contract);
            SigPeoplePlaces(sb);   // step 5.1
            sb.Append(SigBonds(Sim));   // step 8.3
            return sb.ToString();
        }

        private static Color PersonColor(string id)
        {
            int h = 17;
            for (int i = 0; i < id.Length; i++) h = h * 31 + id[i];
            float hue = (float)((h & 0x7fffffff) * 0.6180339887 % 1.0);   // ids in a row get colours far apart
            return Color.HSVToRGB(hue, 0.45f, 0.75f);
        }

        private static void ClickCell(Simulation sim, string station, int hour, string current)
        {
            if (current != "" && current == _brush) { sim.ClearShift(station, hour); _hoursHint = ""; return; }
            if (_brush == "")
            {
                if (current != "") { sim.ClearShift(station, hour); _hoursHint = ""; }
                else _hoursHint = "Pick a person first.";
                return;
            }
            string reason = sim.ShiftBlockReason(station, hour, _brush);
            if (reason != null) { _hoursHint = reason; return; }
            sim.SetShift(station, hour, _brush);
            _hoursHint = "";
        }

        private static VisualElement LegendItem(VisualElement legend, Color colour, string text)
        {
            VisualElement swatch = Ui.El("tm-swatch");
            swatch.style.backgroundColor = colour;
            legend.Add(swatch);
            legend.Add(Ui.Text(text, "t-small", "t-soft", "tm-legend-text"));
            return swatch;
        }

        private static void BuildHours(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            VisualElement times = Ui.Card("tm-times");
            VisualElement opens = Ui.Stepper(c,
                () => GameClock.Format(c.Sim.Clock.PlannedOpenMinute),
                () => c.Sim.SetOpenHour(c.Sim.Clock.PlannedOpenMinute / 60 - 1),
                () => c.Sim.SetOpenHour(c.Sim.Clock.PlannedOpenMinute / 60 + 1),
                () => c.Sim.Clock.PlannedOpenMinute / 60 > c.Sim.EarliestOpenHour,
                () => c.Sim.Clock.PlannedOpenMinute / 60 < c.Sim.LatestOpenHour,
                "Open earlier", "Open later");
            times.Add(Ui.BoldText("Opens"));
            times.Add(opens);
            Tooltip.Add(opens, "When the stand opens. A change applies tomorrow.");

            VisualElement closes = Ui.Stepper(c,
                () => GameClock.Format(c.Sim.Clock.WantedCloseMinute),
                () => c.Sim.SetCloseHour(c.Sim.Clock.WantedCloseMinute / 60 - 1),
                () => c.Sim.SetCloseHour(c.Sim.Clock.WantedCloseMinute / 60 + 1),
                () => c.Sim.Clock.WantedCloseMinute / 60 > Balance.Time.EarliestCloseHour,
                () => c.Sim.Clock.WantedCloseMinute / 60 < 24 && c.Sim.CloseHourBlockReason(c.Sim.Clock.WantedCloseMinute / 60 + 1) == null,
                "Close earlier", "Close later");
            times.Add(Ui.BoldText("Closes", "tm-gap"));
            times.Add(closes);
            Tooltip.Add(closes, "When the stand closes. After closing, the line is still served, then the clock fast-forwards to midnight.");
            times.Add(Ui.Spacer());
            Label until = Ui.Text("", "t-small", "t-soft");
            c.Text(until, () => "Staffed until " + GameClock.Format(c.Sim.MaxCloseHour * 60));
            Tooltip.Add(until, "You cannot stay open past the last hour someone is scheduled. Closing is cut back each morning to the hours someone is scheduled.");
            times.Add(until);
            root.Add(times);

            string limit = sim.HoursRuleText;   // step 7.3
            if (limit != null) root.Add(Ui.Note(limit));

            // who to paint
            root.Add(Ui.SectionTitle("Who to place"));
            VisualElement people = Ui.Row("wrap");
            Roster roster = sim.Staff;
            for (int i = 0; i < roster.People.Count; i++)
            {
                Employee e = roster.People[i];
                string id = e.Id, nm = e.Name + (!e.IsRelative && e.Contract == Contracts.Part ? " PT" : "");   // step 3.5
                Button b = Ui.Btn(nm, () => { _brush = _brush == id ? "" : id; }, "");
                b.AddToClassList("tm-pick");
                VisualElement dot = Ui.El("tm-dot");
                dot.style.backgroundColor = PersonColor(id);
                dot.pickingMode = PickingMode.Ignore;
                b.Insert(0, dot);
                if (e.SiteId.Length > 0)   // step 5.1: only people who are here can be put on the grid
                {
                    Ui.SetBtnText(b, e.Name + " at " + Catalog.PlaceName(e.SiteId));
                    b.SetEnabled(false);
                    Tooltip.Add(b, e.Name + " works at " + Catalog.PlaceName(e.SiteId) + ". Move them here in Team.");
                    people.Add(b);
                    continue;
                }
                c.BtnText(b, () => c.Sim.Staff.Find(id) != null && c.Sim.Staff.Find(id).AtStand ? nm + " at the stand" : c.Sim.Staff.Find(id) != null && c.Sim.Staff.Find(id).OnTruck ? nm + " on the truck" : nm + "  " + c.Sim.Staff.Schedule.HoursOf(id) + "h");
                c.Class(b, "on", () => _brush == id);
                Tooltip.Add(b, (e.IsTemp ? "Temp, today only: " + Ui.Money(e.Wage) + " an hour on the grid, paid at midnight. " : "")
                    + "Click to pick " + nm + ", then click hours in the grid to schedule them. Click again to put the brush down.");
                people.Add(b);
            }
            c.Add(() => { if (_brush != "" && (c.Sim.Staff.Find(_brush) == null || c.Sim.Staff.Find(_brush).SiteId.Length > 0)) _brush = ""; });
            root.Add(people);
            if (roster.People.Exists(x => x.IsTemp)) root.Add(Ui.Note("Temps are here for today only. They are not in the wages row below: they are paid at midnight."));   // step 5.2

            VisualElement actions = Ui.Row("tm-actions");
            Button auto = Ui.Btn("Auto-fill", () => { c.Sim.AutoFillSchedule(); _hoursHint = "Filled the empty hours: grill first, then counter, then fryer."; }, "primary");
            Tooltip.Add(auto, "Fill the empty hours for you: grill first, then counter, then fryer.");
            Button clear = Ui.Btn("Clear picked person", () => { c.Sim.ClearShiftsOf(_brush); _hoursHint = ""; }, "");
            c.Enabled(clear, () => _brush != "");
            Tooltip.Add(clear, "Take the picked person off every hour of the schedule.");
            actions.Add(auto);
            actions.Add(clear);
            Label hint = Ui.Text("", "t-small", "t-soft", "t-wrap", "tm-hint");
            c.Text(hint, () => _hoursHint != "" ? _hoursHint
                : _brush == "" ? "Pick a person, then click hours. Click a filled hour to empty it."
                : "Click hours to place them. Click a filled hour to empty it.");
            c.Class(hint, "t-bad", () => _hoursHint != "" && _hoursHint != "Pick a person first." && !_hoursHint.StartsWith("Filled"));
            Tooltip.Add(hint, "Max 8 hours a day each (4 for part-timers, marked PT); after 6 hours people get tired (15% slower). Night hours (00:00-06:00) pay 1.5x and everyone except Night owls works 10% slower. Your relative only works 09:00-17:00 and is unpaid.");
            actions.Add(hint);
            root.Add(actions);

            // the grid
            Label todayNote = Ui.Text("", "t-small", "t-warn", "t-wrap");
            c.Text(todayNote, () =>
            {
                string who = "";
                foreach (Employee pe in c.Sim.Staff.People) if (pe.Resting && pe.SiteId.Length == 0) who += (who == "" ? "" : ", ") + pe.Name;
                return who == "" ? "" : "Today " + who + (who.Contains(",") ? " are" : " is") + " resting. The plan you paint stays the same.";
            });
            c.Visible(todayNote, () => todayNote.text.Length > 0);
            root.Add(todayNote);
            VisualElement grid = Ui.Col();
            grid.style.marginTop = 8;
            VisualElement hoursRow = Ui.El("grid-row");
            hoursRow.Add(Ui.Text("", "grid-label", "tm-station"));
            for (int h = 0; h < Schedule.Hours; h++) hoursRow.Add(Ui.Text(h.ToString("00"), "grid-hour"));
            grid.Add(hoursRow);

            VisualElement openRow = Ui.El("grid-row");
            openRow.Add(Ui.Text("Open", "grid-label", "tm-station"));
            for (int h = 0; h < Schedule.Hours; h++)
            {
                int hh = h;
                VisualElement cell = Ui.El("grid-cell");
                c.Class(cell, "open", () => hh >= c.Sim.Clock.OpenMinute / 60 && hh < c.Sim.Clock.CloseMinute / 60);
                Tooltip.Add(cell, () => hh >= c.Sim.Clock.OpenMinute / 60 && hh < c.Sim.Clock.CloseMinute / 60 ? "Open for guests." : "Closed.");
                openRow.Add(cell);
            }
            grid.Add(openRow);

            string[] rows = sim.HoursRows();
            for (int s = 0; s < rows.Length; s++)
            {
                string st = rows[s];
                bool exists = st != Stations.Fryer || sim.HasFryer;
                VisualElement row = Ui.El("grid-row");
                Label lab = Ui.Text(Stations.Label(st) + (exists ? "" : " (locked)"), "grid-label");
                if (!exists) lab.AddToClassList("t-faint");
                lab.AddToClassList("tm-station");
                row.Add(lab);
                for (int h = 0; h < Schedule.Hours; h++)
                {
                    int hh = h;
                    Button cell = new Button();
                    cell.AddToClassList("grid-cell");
                    cell.AddToClassList("tm-cell");
                    if (!exists) cell.AddToClassList("locked");
                    string shown = null;
                    if (exists) c.Class(cell, "tm-gap-cell", () => c.Sim.Staff.Schedule.At(st, hh) == "" && hh >= c.Sim.Clock.OpenMinute / 60 && hh < c.Sim.Clock.CloseMinute / 60);
                    c.Class(cell, "now", () => c.Sim.Phase == DayPhase.Open && hh == Mathf.Min(23, (int)Math.Floor(c.Sim.Clock.Hour)));
                    c.Add(() =>
                    {
                        Roster ro = c.Sim.Staff;
                        string occId = ro.Schedule.At(st, hh);
                        Employee occ = occId == "" ? null : ro.Find(occId);
                        string cov = occ != null && occ.Resting ? ro.CoverFor(occ.Id, hh) : "";
                        string key = occId + "|" + (occ != null && occ.Resting) + "|" + cov;
                        if (key == shown) return;
                        shown = key;
                        if (occ == null)
                        {
                            cell.style.backgroundColor = StyleKeyword.Null;
                            cell.style.color = StyleKeyword.Null;
                            cell.text = "";
                        }
                        else if (occ.Resting)
                        {
                            // resting today: greyed, with the cover's initials (red when nobody covers)
                            Employee cv = cov == "" ? null : ro.Find(cov);
                            cell.style.backgroundColor = cv == null ? new Color(0.85f, 0.45f, 0.42f) : new Color(0.8f, 0.8f, 0.8f);
                            cell.style.color = new Color(0.3f, 0.3f, 0.3f);
                            cell.text = cv == null ? "!" : (cv.Name.Length > 2 ? cv.Name.Substring(0, 2) : cv.Name);
                        }
                        else
                        {
                            cell.style.backgroundColor = PersonColor(occ.Id);
                            cell.style.color = new Color(0.18f, 0.13f, 0.1f);
                            cell.text = occ.Name.Length > 2 ? occ.Name.Substring(0, 2) : occ.Name;
                        }
                    });
                    Tooltip.Add(cell, () =>
                    {
                        if (!exists) return "Buy the fryer to use this station.";
                        Roster ro = c.Sim.Staff;
                        string occId = ro.Schedule.At(st, hh);
                        Employee occ = occId == "" ? null : ro.Find(occId);
                        string baseText = Stations.Label(st) + " at " + hh.ToString("00") + ":00: ";
                        if (occ != null && occ.Resting)
                        {
                            string cov = ro.CoverFor(occ.Id, hh);
                            Employee cv = cov == "" ? null : ro.Find(cov);
                            return baseText + occ.Name + " is resting today. " + (cv != null ? "Covered by " + cv.Name + "." : "Nobody can cover this hour: it stays empty.") + " Click to change the base schedule.";
                        }
                        return baseText + (occ == null ? "nobody. Click to put the picked person here." : occ.Name + ". Click to change.");
                    });
                    if (exists)
                    {
                        cell.clicked += () =>
                        {
                            Ui.Click();
                            ClickCell(c.Sim, st, hh, c.Sim.Staff.Schedule.At(st, hh));
                            UiRoot.MarkDirty();
                        };
                    }
                    row.Add(cell);
                }
                grid.Add(row);
            }

            VisualElement wages = Ui.El("grid-row");
            Label wl = Ui.Text("Wage $/h", "grid-label", "tm-station");
            Tooltip.Add(wl, "What the people scheduled in each hour cost you for that hour.");
            wages.Add(wl);
            for (int h = 0; h < Schedule.Hours; h++)
            {
                int hh = h;
                Label w = Ui.Text("", "grid-hour");
                c.Text(w, () =>
                {
                    double wg = c.Sim.Staff.WagesPerHour(hh, c.Sim.HasFryer);
                    return wg > 0 ? wg.ToString(wg % 1 == 0 ? "0" : "0.##") : "";
                });
                wages.Add(w);
            }
            grid.Add(wages);
            root.Add(grid);

            VisualElement legend = Ui.Row("tm-legend");
            LegendItem(legend, new Color(0.75f, 0.89f, 0.78f), "Open");
            LegendItem(legend, new Color(0.99f, 0.86f, 0.85f), "Open, nobody there");
            LegendItem(legend, new Color(0.8f, 0.8f, 0.8f), "Resting, cover shown");
            LegendItem(legend, new Color(0.85f, 0.45f, 0.42f), "! no cover");
            VisualElement now = LegendItem(legend, Color.clear, "Now");
            now.AddToClassList("tm-now");
            root.Add(legend);
            BuildShiftBonds(c, root);   // step 8.3
        }
    }
}
