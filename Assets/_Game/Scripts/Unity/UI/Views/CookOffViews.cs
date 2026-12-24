using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Step 8.7: the contest window, Goals > Cook-off and Scrapbook > Cook-offs.
    public sealed partial class FloatingView
    {
        private const float CookOffBarSeconds = 6f;
        private CookOffView _cookShownResult;   // the result whose bars have finished or were skipped
        private CookOffView _cookFilling;
        private float _cookFillFrom;

        /// <summary>Where the pop-up is: the two questions, the bars, the places.</summary>
        private object CookOffKey() { CookOffView v = Sim.CookOffNow; return (v, v.Stage, v == _cookShownResult); }

        private void BuildCookOff(VisualElement card, CookOffView v)
        {
            card.style.width = 860;
            bool placed = v.Stage == 2 && v == _cookShownResult;
            string title = v.Stage < 2 ? "Cook-off: " + v.Theme : !placed ? "The jury is tasting..." : v.Place == 1 ? v.Cook + " wins the cook-off!" : v.Place == 2 ? v.Cook + " came second" : v.Place == 3 ? v.Cook + " came third" : v.Cook + " came fourth";
            card.Add(Ui.Bold(Ui.Text(title, "modal-title", "t-wrap")));

            VisualElement tables = Ui.Row();
            tables.style.alignItems = Align.Stretch;
            tables.style.marginBottom = 12;
            List<CookOffRow> rows = new List<CookOffRow>(v.Tables);
            if (placed) rows.Sort((a, b) => a.Place - b.Place);
            double top = 1;
            foreach (CookOffRow r in rows) top = System.Math.Max(top, r.Score);
            if (v.Stage == 2 && _cookFilling != v) { _cookFilling = v; _cookFillFrom = Time.unscaledTime; }
            for (int i = 0; i < rows.Count; i++)
            {
                CookOffRow r = rows[i];
                VisualElement table = Ui.Card(r.You ? "card-tip" : "card-sunken");
                table.style.flexGrow = 1;
                table.style.flexBasis = 0;
                table.style.marginLeft = i == 0 ? 0 : 8;
                table.style.marginBottom = 0;
                table.style.alignItems = Align.Center;
                if (placed) table.Add(Ui.Chip(r.Place == 1 ? "1st" : r.Place == 2 ? "2nd" : r.Place == 3 ? "3rd" : "4th", r.Place == 1 ? "trophy" : null, r.Place == 1 ? "warm" : r.Place < 4 ? "good" : ""));
                Label name = Ui.BoldText(r.You ? v.Cook + " (you)" : r.Name, "t-wrap", "t-big", "t-center");
                table.Add(name);
                Label dish = Ui.Text(r.Dish, "t-soft", "t-wrap", "t-center");
                dish.style.flexGrow = 1;
                table.Add(dish);
                if (v.Stage == 2)
                {
                    float full = (float)(r.Score / top);
                    VisualElement bar = Ui.Bar(0f, r.You ? "peach" : "warm");
                    bar.style.alignSelf = Align.Stretch;
                    bar.style.flexGrow = 0;
                    bar.style.marginTop = 10;
                    bar.style.height = 16;
                    table.Add(bar);
                    if (placed) Ui.SetBar(bar, full);
                    else
                    {
                        float pace = 1f - 0.07f * i;   // they do not all move alike
                        _modalCtx.Add(() =>
                        {
                            float t = Mathf.Clamp01((Time.unscaledTime - _cookFillFrom) / CookOffBarSeconds);
                            Ui.SetBar(bar, Mathf.Min(full, t / pace));
                        });
                    }
                }
                tables.Add(table);
            }
            card.Add(tables);

            if (v.Stage < 2)
            {
                card.Add(Ui.Text(v.Text, "modal-text"));
                for (int i = 0; i < v.Options.Count; i++)
                {
                    int idx = i;
                    card.Add(Choice(v.Options[i], i == 0, () => Sim.ChooseCookOff(idx)));
                }
                return;
            }
            VisualElement foot = Ui.Row();
            foot.style.alignItems = Align.Center;
            if (placed)
            {
                Label prize = Ui.Text(v.Prize, "modal-text", "grow");
                prize.style.flexShrink = 1;
                prize.style.marginBottom = 0;
                prize.style.marginRight = 12;
                foot.Add(prize);
                foot.Add(Ui.Btn("Nice", () => { Sim.CloseCookOff(); UiRoot.MarkDirty(); }, "primary"));
            }
            else
            {
                foot.Add(Ui.Spacer());
                foot.Add(Ui.Btn("Skip", () => { _cookShownResult = v; UiRoot.MarkDirty(); }));
                _modalCtx.Add(() =>
                {
                    if (Time.unscaledTime - _cookFillFrom >= CookOffBarSeconds) { _cookShownResult = v; UiRoot.MarkDirty(); }
                });
            }
            card.Add(foot);
        }
    }

    public static partial class GameWindows
    {
        private static string _coCook = "", _coDish = "";

        private static string PlaceWord(int place) { return place == 1 ? "1st" : place == 2 ? "2nd" : place == 3 ? "3rd" : "4th"; }

        private static string SigCookOffTab()
        {
            Simulation sim = Sim;
            CookOffState s = sim.CookOff;
            StringBuilder sb = new StringBuilder();
            sb.Append(s.Day).Append(s.Theme).Append('|').Append(s.Cook).Append(s.Dish).Append(sim.Day).Append(sim.Phase).Append(sim.State.UnlockChapters)
              .Append(s.History.Count).Append(_coCook).Append(_coDish).Append('|').Append(_ui.Runner.Generation);
            if (sim.CookOffOpen && !s.Entered)
            {
                foreach (MenuItemDef d in sim.CookOffDishes()) sb.Append(d.Id).Append(sim.Avail(d.Id) > 0 ? '+' : '-');
                foreach (Employee e in sim.CookOffCooks()) sb.Append(e.Id).Append(e.Cook);
            }
            return sb.ToString();
        }

        private static void BuildCookOffTab(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            CookOffState s = sim.CookOff;
            if (!sim.CookOffAnnounced)
            {
                int next = sim.Day - Calendar.DayOfSeason(sim.Day) + Balance.CookOff.DayOfSeason;
                if (next <= sim.Day) next += Calendar.DaysPerSeason;
                EmptyBox(root, "trophy", "Once a season your best cook can face three rivals. The next cook-off is on day " + next + "; the paper announces it a few days before.",
                    Ui.Btn("Back to the day", () => c.Root.Windows.Close(), "primary"));
                BuildCookOffPast(c, root);
                return;
            }

            CookOffTheme theme = sim.CookOffThemeNow;
            VisualElement head = Ui.Card("chap-now");
            VisualElement top = Ui.Row();
            top.style.alignItems = Align.Center;
            top.Add(Ui.TitleText("Day " + s.Day + ": " + theme.Name, "detail-title", "t-wrap", "grow"));
            top.Add(Ui.Chip(s.Day == sim.Day ? "Today" : s.Day == sim.Day + 1 ? "Tomorrow" : "In " + (s.Day - sim.Day) + " days", "clock", "warm"));
            head.Add(top);
            head.Add(Ui.Text(theme.Wants, "t-wrap"));
            head.Add(Ui.Text("Against " + sim.CookOffRivalNames() + ". Your cook is away " + GameClock.Format(Balance.CookOff.LeaveHour * 60) + " to " + GameClock.Format(Balance.CookOff.BackHour * 60)
                + " and takes one portion of the dish.", "t-soft", "t-wrap"));
            root.Add(head);

            if (s.Entered)
            {
                Employee cook = sim.Staff.Find(s.Cook);
                MenuItemDef dish = Catalog.Item(s.Dish);
                VisualElement card = Ui.Card();
                VisualElement row = Ui.Row();
                row.style.alignItems = Align.Center;
                VisualElement pic = Ui.DishPic(s.Dish);
                pic.style.marginRight = 14;
                row.Add(pic);
                VisualElement words = Ui.Col("grow");
                words.style.flexBasis = 0;
                words.Add(Ui.BoldText("You are in!", "t-big"));
                words.Add(Ui.Text((cook != null ? cook.Name : "Nobody") + " cooks " + (dish != null ? dish.Name : "?") + ". " + (dish != null ? Simulation.FitText(theme.Fit(dish)) + "." : ""), "t-wrap"));
                if (sim.CookOffOpen) words.Add(Ui.Text("Keep the ingredients in stock for the day.", "t-small", "t-soft", "t-wrap"));
                row.Add(words);
                if (sim.CookOffOpen) row.Add(ConfirmBtn(c, "Withdraw", "Sure? Fee back", "", () => c.Sim.WithdrawCookOff(), null, "Take the entry back and get the " + Simulation.Dollars(s.Fee) + " fee again."));
                card.Add(row);
                root.Add(card);
                BuildCookOffPast(c, root);
                return;
            }
            if (!sim.CookOffOpen)
            {
                root.Add(Ui.Note("Entry closed the evening before. There is another cook-off next season."));
                BuildCookOffPast(c, root);
                return;
            }

            List<Employee> cooks = sim.CookOffCooks();
            List<MenuItemDef> dishes = sim.CookOffDishes();
            if (!dishes.Exists(d => d.Id == _coDish)) _coDish = dishes.Count > 0 ? dishes[0].Id : "";
            if (!cooks.Exists(e => e.Id == _coCook))
            {
                _coCook = "";
                int best = -1;   // the best cook who can be spared
                foreach (Employee e in cooks)
                {
                    int worth = e.Cook + (sim.CookOffBlockReason(e.Id, _coDish) == "Nobody would be cooking here." ? 0 : 10);
                    if (worth > best) { best = worth; _coCook = e.Id; }
                }
            }

            VisualElement split = Ui.Row();
            split.style.alignItems = Align.FlexStart;
            VisualElement left = Ui.Col();
            left.style.width = Length.Percent(36);
            left.style.marginRight = Length.Percent(2);
            left.Add(Ui.SectionTitle("Your cook"));
            foreach (Employee e in cooks)
            {
                string id = e.Id;
                Button b = Ui.Btn(e.Name, () => _coCook = id);
                b.AddToClassList("who-pick");
                b.EnableInClassList("sel", id == _coCook);
                VisualElement face = StaffFace(id, 36);
                face.pickingMode = PickingMode.Ignore;
                face.style.marginRight = 8;
                b.Insert(0, face);
                Label skill = Ui.Text("Cooking " + e.Cook, "t-small", "t-soft");
                skill.pickingMode = PickingMode.Ignore;
                skill.style.marginLeft = 8;
                b.Add(skill);
                left.Add(b);
            }
            split.Add(left);

            VisualElement right = Ui.Col("grow");
            right.style.flexBasis = 0;
            right.Add(Ui.SectionTitle("Your dish"));
            foreach (MenuItemDef d in dishes)
            {
                string id = d.Id;
                int fit = theme.Fit(d);
                Button b = Ui.Btn(d.Name, () => _coDish = id);
                b.AddToClassList("who-pick");
                b.EnableInClassList("sel", id == _coDish);
                VisualElement face = Ui.DishPic(id);
                face.AddToClassList("pic-small");
                face.pickingMode = PickingMode.Ignore;
                b.Insert(0, face);
                if (sim.Avail(id) <= 0)
                {
                    Label none = Ui.Text("none in stock", "t-small", "t-soft");
                    none.pickingMode = PickingMode.Ignore;
                    none.style.marginLeft = 8;
                    b.Add(none);
                }
                VisualElement chip = Ui.Chip(Simulation.FitText(fit), null, fit == Balance.CookOff.FullFit ? "good" : fit > 0 ? "warm" : "");
                chip.pickingMode = PickingMode.Ignore;
                chip.style.marginLeft = 8;
                b.Add(chip);
                right.Add(b);
            }
            split.Add(right);

            VisualElement foot = Ui.Card();
            VisualElement line = Ui.Row();
            line.style.alignItems = Align.Center;
            Label words2 = Ui.Text("Win x6 the fee, second x2.5, third gets it back. You can skip: nothing happens.", "grow", "t-wrap", "t-soft");
            words2.style.flexBasis = 0;
            words2.style.marginRight = 12;
            line.Add(words2);
            Button enter = ConfirmBtn(c, "Enter for " + Simulation.Dollars(sim.CookOffFee), "Sure? Pay " + Simulation.Dollars(sim.CookOffFee), "primary", () => c.Sim.EnterCookOff(_coCook, _coDish));
            line.Add(Ui.Why(c, enter, () => c.Sim.CookOffBlockReason(_coCook, _coDish)));
            foot.Add(line);
            root.Add(foot);
            root.Add(split);
            BuildCookOffPast(c, root);
        }

        private static void BuildCookOffPast(UiCtx c, VisualElement root)
        {
            int n = c.Sim.CookOff.History.Count;
            if (n == 0) return;
            CookOffResult r = c.Sim.CookOff.History[n - 1];
            root.Add(Ui.Note("Last time: " + r.Cook + " came " + PlaceWord(r.Place) + " with " + r.DishName + ". All results are in the Scrapbook."));
        }

        private static string SigScrapbookCookOffs() { return "" + Sim.CookOff.History.Count + _ui.Runner.Generation; }

        private static void BuildScrapbookCookOffs(UiCtx c, VisualElement root)
        {
            List<CookOffResult> all = c.Sim.CookOff.History;
            int wins = all.FindAll(r => r.Place == 1).Count, medals = all.FindAll(r => r.Place == 2 || r.Place == 3).Count;
            root.Add(Ui.SectionTitle(Plural(wins, "trophy", "trophies") + ", " + Plural(medals, "medal", "medals")));
            VisualElement grid = Ui.Row("sb-parts");
            for (int i = all.Count - 1; i >= 0; i--)
            {
                CookOffResult r = all[i];
                VisualElement card = Ui.Card(r.Place == 1 ? "card-tip" : "card-sunken");
                card.style.flexDirection = FlexDirection.Row;
                card.style.alignItems = Align.Center;
                card.style.width = Length.Percent(48);
                card.style.marginRight = Length.Percent(2);
                card.Add(Ui.Chip(PlaceWord(r.Place), r.Place < 4 ? "trophy" : null, r.Place == 1 ? "warm" : r.Place < 4 ? "good" : ""));
                VisualElement words = Ui.Col("grow");
                words.style.flexBasis = 0;
                words.style.marginLeft = 10;
                words.Add(Ui.BoldText(r.DishName, "t-wrap"));
                words.Add(Ui.Text("Day " + r.Day + " \u00b7 " + CookOffBook.Theme(r.Theme).Name + " \u00b7 " + r.Cook, "t-small", "t-soft", "t-wrap"));
                card.Add(words);
                grid.Add(card);
            }
            root.Add(grid);
        }
    }
}
