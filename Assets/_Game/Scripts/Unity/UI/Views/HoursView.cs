using System;
using System.Collections.Generic;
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
            if (current != "" && current == _brush) { sim.DraftClearShift(station, hour); _hoursHint = ""; return; }
            if (_brush == "")
            {
                if (current != "") { sim.DraftClearShift(station, hour); _hoursHint = ""; }
                else _hoursHint = "Pick a person first.";
                return;
            }
            string reason = sim.DraftShiftBlockReason(station, hour, _brush);
            if (reason != null) { _hoursHint = reason; return; }
            sim.DraftSetShift(station, hour, _brush);
            _hoursHint = "";
        }

        /// <summary>Is there an hours change you have not confirmed? (Needs you and the end of the day ask.)</summary>
        public static bool HoursNotConfirmed(Simulation sim) { return sim.HoursDirty; }

        /// <summary>Open the Hours tab with this person already picked (Needs you).</summary>
        public static void PickBrush(string id) { _brush = id; _hoursHint = ""; }

        private static bool InDraftOpen(Simulation sim, int hour) { return hour >= sim.DraftOpenHour && hour < sim.DraftCloseHour; }

        private static void ConfirmHours(Simulation sim)
        {
            List<string> fails = sim.ApplyHours();
            _hoursHint = fails.Count == 0 ? "" : "Could not place: " + string.Join(" ", fails.ToArray());
        }

        /// <summary>Are these hours confirmed? With Undo and Confirm, under the times.</summary>
        private static void BuildHoursState(UiCtx c, VisualElement root)
        {
            VisualElement bar = Ui.Card();
            VisualElement row = Ui.Row();
            Label what = Ui.BoldText("", "t-wrap");
            c.Text(what, () => c.Sim.HoursDirty ? "New hours, not confirmed yet" : "These are your hours");
            what.style.flexGrow = 1;
            what.style.flexShrink = 1;
            row.Add(what);
            Button undo = Ui.Btn("Undo changes", () => { c.Sim.UndoHours(); _hoursHint = ""; }, "");
            Button confirm = Ui.Btn("Confirm new hours", () => ConfirmHours(c.Sim), "");
            c.Enabled(undo, () => c.Sim.HoursDirty);
            c.Enabled(confirm, () => c.Sim.HoursDirty);
            c.Class(confirm, "btn-primary", () => c.Sim.HoursDirty);
            row.Add(undo);
            row.Add(confirm);
            bar.Add(row);
            c.Class(bar, "card-tip", () => c.Sim.HoursDirty);
            root.Add(bar);   // always there, so the grid never moves under the mouse
        }

        /// <summary>Today's real hours and the closing warning, under the grid.</summary>
        private static void BuildHoursNotes(UiCtx c, VisualElement root)
        {
            Label today = Ui.Note("");
            c.Text(today, () =>
            {
                Simulation s = c.Sim;
                GameClock k = s.Clock;
                if (s.Phase != DayPhase.Open || (k.OpenMinute == s.DraftOpenHour * 60 && k.CloseMinute == s.DraftCloseHour * 60)) return "";
                return "Today: " + GameClock.Format(k.OpenMinute) + " to " + GameClock.Format(k.CloseMinute) + "."
                    + (k.OpenMinute != s.DraftOpenHour * 60 ? " A new opening time starts tomorrow." : "");
            });
            c.Visible(today, () => today.text.Length > 0);
            root.Add(today);

            Label warn = Ui.Text("", "t-small", "t-warn", "t-wrap");
            c.Text(warn, () =>
            {
                int until = c.Sim.DraftStaffedUntil;
                if (until < 0) return "Nobody is scheduled, so you would not open.";
                return c.Sim.DraftCloseHour > until ? "Nobody is scheduled after " + GameClock.Format(until * 60) + ", so you would close then." : "";
            });
            c.Visible(warn, () => warn.text.Length > 0);
            root.Add(warn);
        }

        /// <summary>A dark frame around a cell that is not confirmed yet (inline: it must win over "now" and hover).</summary>
        private static void MarkChanged(VisualElement e, bool on)
        {
            StyleColor col = StyleKeyword.Null;
            if (on) col = new Color(0.18f, 0.13f, 0.1f);
            e.style.borderTopColor = col; e.style.borderBottomColor = col; e.style.borderLeftColor = col; e.style.borderRightColor = col;
        }

        /// <summary>Two letters for a cell of the grid ("Re" for your relative).</summary>
        private static string ShortName(Employee e)
        {
            string n = e.IsRelative ? "Relative" : e.Name;
            return n.Length > 2 ? n.Substring(0, 2) : n;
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
                () => GameClock.Format(c.Sim.DraftOpenHour * 60),
                () => c.Sim.DraftSetOpenHour(c.Sim.DraftOpenHour - 1),
                () => c.Sim.DraftSetOpenHour(c.Sim.DraftOpenHour + 1),
                () => c.Sim.DraftOpenHour > c.Sim.EarliestOpenHour,
                () => c.Sim.DraftOpenHour < c.Sim.LatestOpenHour,
                "Open earlier", "Open later");
            times.Add(Ui.BoldText("Opens"));
            times.Add(opens);
            Tooltip.Add(opens, "When the stand opens. A change applies tomorrow.");

            VisualElement closes = Ui.Stepper(c,
                () => GameClock.Format(c.Sim.DraftCloseHour * 60),
                () => c.Sim.DraftSetCloseHour(c.Sim.DraftCloseHour - 1),
                () => c.Sim.DraftSetCloseHour(c.Sim.DraftCloseHour + 1),
                () => c.Sim.DraftCloseHour > Balance.Time.EarliestCloseHour,
                () => c.Sim.DraftCloseHour < 24 && c.Sim.CloseHourBlockReason(c.Sim.DraftCloseHour + 1) == null,
                "Close earlier", "Close later");
            times.Add(Ui.BoldText("Closes", "tm-gap"));
            times.Add(closes);
            Tooltip.Add(closes, "When the stand closes. After closing, the line is still served, then the clock fast-forwards to midnight.");
            times.Add(Ui.Spacer());
            Label until = Ui.Text("", "t-small", "t-soft");
            c.Text(until, () => c.Sim.DraftStaffedUntil < 0 ? "Nobody scheduled" : "Staffed until " + GameClock.Format(c.Sim.DraftStaffedUntil * 60));
            Tooltip.Add(until, "You cannot stay open past the last hour someone is scheduled. Closing is cut back each morning to the hours someone is scheduled.");
            times.Add(until);
            root.Add(times);
            BuildHoursState(c, root);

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
                c.BtnText(b, () => c.Sim.Staff.Find(id) != null && c.Sim.Staff.Find(id).AtStand ? nm + " at the stand" : c.Sim.Staff.Find(id) != null && c.Sim.Staff.Find(id).OnTruck ? nm + " on the truck" : nm + "  " + c.Sim.DraftSchedule.HoursOf(id) + "h");
                c.Class(b, "on", () => _brush == id);
                Tooltip.Add(b, (e.IsTemp ? "Temp, today only: " + Ui.Money(e.Wage) + " an hour on the grid, paid at midnight. " : "")
                    + "Click to pick " + nm + ", then click hours in the grid to schedule them. Click again to put the brush down.");
                people.Add(b);
            }
            c.Add(() => { if (_brush != "" && (c.Sim.Staff.Find(_brush) == null || c.Sim.Staff.Find(_brush).SiteId.Length > 0)) _brush = ""; });
            root.Add(people);
            if (roster.People.Exists(x => x.IsTemp)) root.Add(Ui.Note("Temps are here for today only. They are not in the wages row below: they are paid at midnight."));   // step 5.2

            VisualElement actions = Ui.Row("tm-actions");
            Button auto = Ui.Btn("Auto-fill", () => { c.Sim.DraftAutoFill(); _hoursHint = "Filled the empty hours you are open: grill first, then counter, then fryer."; }, "primary");
            c.Class(auto, "btn-primary", () => !c.Sim.HoursDirty);   // Confirm is the one red button then
            Tooltip.Add(auto, "Fill the empty hours you are open: grill first, then counter, then fryer.");
            Button clear = Ui.Btn("Clear picked person", () => { c.Sim.DraftClearShiftsOf(_brush); _hoursHint = ""; }, "");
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
                foreach (Employee pe in c.Sim.Staff.People) if (pe.Resting && pe.RestToday != 6 && pe.SiteId.Length == 0) who += (who == "" ? "" : ", ") + pe.Name;
                string rest = who == "" ? "" : "Today " + who + (who.Contains(",") ? " are" : " is") + " resting. The plan you paint stays the same.";
                Employee gone = c.Sim.Traveller;   // step 11.3
                if (gone != null && c.Sim.OnTrip(gone, c.Sim.State.Day)) rest = (rest + " " + gone.Name + " is away: " + c.Sim.TripText(gone) + ".").Trim();
                return rest;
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
                c.Class(cell, "open", () => InDraftOpen(c.Sim, hh));
                Tooltip.Add(cell, () => InDraftOpen(c.Sim, hh) ? "Open for guests." : "Closed.");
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
                    VisualElement suitcase = Ui.Icon("suitcase", "tm-suitcase");   // step 11.3: the traveller's hours
                    suitcase.pickingMode = PickingMode.Ignore;
                    Ui.Show(suitcase, false);
                    cell.Add(suitcase);
                    string shown = null;
                    if (exists) c.Class(cell, "tm-gap-cell", () => c.Sim.DraftSchedule.At(st, hh) == "" && InDraftOpen(c.Sim, hh));
                    c.Class(cell, "now", () => c.Sim.Phase == DayPhase.Open && hh == Mathf.Min(23, (int)Math.Floor(c.Sim.Clock.Hour)));
                    c.Add(() =>
                    {
                        Roster ro = c.Sim.Staff;
                        string occId = c.Sim.DraftSchedule.At(st, hh);
                        Employee occ = occId == "" ? null : ro.Find(occId);
                        bool changed = c.Sim.HoursCellChanged(st, hh);
                        bool rest = occ != null && occ.Resting && !changed;
                        string cov = rest ? ro.CoverFor(occ.Id, hh) : "";
                        bool trip = rest && occ.RestToday == 6;
                        string key = occId + "|" + rest + "|" + trip + "|" + cov + "|" + changed;
                        if (key == shown) return;
                        shown = key;
                        MarkChanged(cell, changed);
                        Ui.Show(suitcase, trip);
                        if (occ == null)
                        {
                            cell.style.backgroundColor = StyleKeyword.Null;
                            cell.style.color = StyleKeyword.Null;
                            cell.text = "";
                        }
                        else if (rest)
                        {
                            // resting today: greyed, with the cover's initials (red when nobody covers)
                            Employee cv = cov == "" ? null : ro.Find(cov);
                            cell.style.backgroundColor = cv == null ? new Color(0.85f, 0.45f, 0.42f) : new Color(0.8f, 0.8f, 0.8f);
                            cell.style.color = new Color(0.3f, 0.3f, 0.3f);
                            cell.text = trip ? "" : cv == null ? "!" : ShortName(cv);
                        }
                        else
                        {
                            cell.style.backgroundColor = PersonColor(occ.Id);
                            cell.style.color = new Color(0.18f, 0.13f, 0.1f);
                            cell.text = ShortName(occ);
                        }
                    });
                    Tooltip.Add(cell, () =>
                    {
                        if (!exists) return "Buy the fryer to use this station.";
                        Roster ro = c.Sim.Staff;
                        string occId = c.Sim.DraftSchedule.At(st, hh);
                        Employee occ = occId == "" ? null : ro.Find(occId);
                        bool changed = c.Sim.HoursCellChanged(st, hh);
                        string baseText = Stations.Label(st) + " at " + hh.ToString("00") + ":00" + (changed ? " (not confirmed)" : "") + ": ";
                        if (occ != null && occ.Resting && !changed)
                        {
                            string cov = ro.CoverFor(occ.Id, hh);
                            Employee cv = cov == "" ? null : ro.Find(cov);
                            return baseText + occ.Name + (occ.RestToday == 6 ? " is away on a trip. " : " is resting today. ") + (cv != null ? "Covered by " + cv.Name + "." : "Nobody can cover this hour: it stays empty.") + " Click to change the base schedule.";
                        }
                        return baseText + (occ == null ? "nobody. Click to put the picked person here." : occ.Name + ". Click to change.");
                    });
                    if (exists)
                    {
                        cell.clicked += () =>
                        {
                            Ui.Click();
                            ClickCell(c.Sim, st, hh, c.Sim.DraftSchedule.At(st, hh));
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
                    double wg = c.Sim.HoursDirty ? c.Sim.DraftWagesPerHour(hh) : c.Sim.Staff.WagesPerHour(hh, c.Sim.HasFryer);
                    return wg > 0 ? wg.ToString(wg % 1 == 0 ? "0" : "0.##") : "";
                });
                wages.Add(w);
            }
            grid.Add(wages);
            root.Add(grid);
            BuildHoursNotes(c, root);

            VisualElement legend = Ui.Row("tm-legend");
            LegendItem(legend, new Color(0.75f, 0.89f, 0.78f), "Open");
            LegendItem(legend, new Color(0.99f, 0.86f, 0.85f), "Open, nobody there");
            LegendItem(legend, new Color(0.8f, 0.8f, 0.8f), "Resting, cover shown");
            LegendItem(legend, new Color(0.85f, 0.45f, 0.42f), "! no cover");
            VisualElement changedMark = LegendItem(legend, Color.clear, "Not confirmed");
            changedMark.AddToClassList("tm-now");
            MarkChanged(changedMark, true);
            VisualElement now = LegendItem(legend, Color.clear, "Now");
            now.AddToClassList("tm-now");
            root.Add(legend);
            BuildShiftBonds(c, root);   // step 8.3
        }
    }
}
