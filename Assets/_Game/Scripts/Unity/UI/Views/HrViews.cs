using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Staff window, HR tab (step 3.5): the to-do list, contracts, training and the HR office.
    public static partial class GameWindows
    {
        private static readonly Dictionary<string, int> _trainPick = new Dictionary<string, int>();   // the skill chip picked per person

        private static string SigHr()
        {
            Simulation sim = Sim;
            StringBuilder sb = new StringBuilder();
            sb.Append(sim.HrUnlocked);
            List<Employee> p = sim.Staff.People;
            for (int i = 0; i < p.Count; i++)
            {
                Employee e = p[i];
                sb.Append(e.Id);
                if (e.RaiseAsk > 0) sb.Append('r');
                if (!e.IsRelative && e.ContractDays <= Balance.Hr.WarnDays) sb.Append('c');
                if (e.NoticeDays > 0) sb.Append('n');
                if (e.TrainSkill != "" && !e.InTraining) sb.Append('t').Append(e.TrainSkill);
                sb.Append(',');
            }
            SigPeoplePlaces(sb);   // step 5.1
            sb.Append(string.Join("|", sim.SiteToDoLines().ToArray())).Append(sim.PlannedText).Append(sim.TempSuggestion());
            return sb.ToString();
        }

        private static string ContractText(Employee e)
        {
            return e.IsRelative ? "Family" : e.IsTemp ? "Temp" : Contracts.Name(e.Contract);
        }

        private static string DaysLeftText(Employee e)
        {
            return e.IsRelative ? "" : e.IsTemp ? "today only" : Plural(e.ContractDays, "day", "days") + " left";
        }

        /// <summary>"Let go", or "Let go ($64 fee)" when leaving early costs something.</summary>
        private static string LetGoText(Simulation sim, Employee e)
        {
            double fee = sim.LetGoFee(e.Id);
            return fee > 0 ? "Let go (" + Ui.Money(fee) + " fee)" : "Let go";
        }

        private static Button LetGoBtn(UiCtx c, Employee e)
        {
            string id = e.Id;
            Button b = ConfirmBtn(c, "Let go", "Sure?", "", () => c.Sim.LetGo(id), null, null, () => LetGoText(c.Sim, e));
            b.AddToClassList("btn-small");
            c.Enabled(b, () => c.Sim.LetGoBlockReason(id) == null);
            Tooltip.Add(b, () => c.Sim.LetGoBlockReason(id)
                ?? "Let this person go. Click twice to confirm." + (c.Sim.LetGoFee(id) > 0 ? " Leaving before the contract ends costs one day's pay." : ""));
            return b;
        }

        private static Button RenewBtn(UiCtx c, Employee e)
        {
            string id = e.Id;
            Button b = Ui.Btn("", () => c.Sim.SetRenew(id, !e.Renew), "");
            b.AddToClassList("btn-small");
            c.BtnText(b, () => e.Renew ? "On" : "Off");
            c.Class(b, "btn-on", () => e.Renew);
            c.Enabled(b, () => c.Sim.HrUnlocked);
            Tooltip.Add(b, () => e.Renew ? "The contract renews by itself. Click to let it run out instead." : "They leave when the contract ends (no fee). Click to renew it instead.");
            return b;
        }

        private static void BuildHrTodo(UiCtx c, VisualElement root)
        {
            List<VisualElement> rows = new List<VisualElement>();
            List<Employee> p = c.Sim.Staff.People;
            for (int i = 0; i < p.Count; i++)
            {
                Employee e = p[i];
                if (e.IsRelative || e.IsTemp) continue;
                string id = e.Id;
                if (e.RaiseAsk > 0)
                {
                    VisualElement r = HrTodoRow(c, () => e.Name + " asks for a raise of " + Ui.Money(e.RaiseAsk) + "/h (" + Plural(e.RaiseDays, "day", "days") + " left to answer).");
                    r.Add(Ui.Btn("Accept", () => c.Sim.AcceptRaise(id), "warm"));
                    r.Add(Ui.Btn("Decline", () => c.Sim.DeclineRaise(id), ""));
                    rows.Add(r);
                }
                if (e.ContractDays <= Balance.Hr.WarnDays)
                {
                    VisualElement r = HrTodoRow(c, () => e.Name + "'s contract ends in " + Plural(e.ContractDays, "day", "days") + (e.Renew ? " and renews by itself." : ". They will leave."));
                    r.Add(Ui.Text("Renew", "t-soft"));
                    r.Add(RenewBtn(c, e));
                    rows.Add(r);
                }
                if (e.NoticeDays > 0)
                    rows.Add(HrTodoRow(c, () => e.Name + " has handed in notice and leaves in " + Plural(e.NoticeDays, "day", "days") + "."));
                if (e.TrainSkill != "" && !e.InTraining)
                {
                    VisualElement r = HrTodoRow(c, () => Skills.Index(e.TrainSkill) < 0 ? "" : e.Name + " trains " + Skills.Names[Skills.Index(e.TrainSkill)] + " tomorrow.");
                    r.Add(ReasonBtn(c, "Cancel", () => c.Sim.CancelTraining(id), () => c.Sim.CancelTrainingBlockReason(id), "", "Cancel the booking and get " + Ui.Money(Balance.Hr.TrainingCost) + " back."));
                    rows.Add(r);
                }
            }
            foreach (string line in c.Sim.PlannedLines()) rows.Add(HrTodoRow(c, () => line));   // step 5.1
            foreach (string line in c.Sim.SiteToDoLines()) rows.Add(HrTodoRow(c, () => line + "."));
            if (c.Sim.TempSuggestion().Length > 0)   // step 5.2
            {
                VisualElement r = HrTodoRow(c, () => c.Sim.TempSuggestion());
                r.Add(Ui.Btn("Book a temp", () => c.Root.Windows.Open(Staff, "hire"), "warm"));
                rows.Add(r);
            }
            if (rows.Count == 0) return;
            root.Add(Ui.SectionTitle("To do"));
            VisualElement card = Ui.Card("card-tip");
            for (int i = 0; i < rows.Count; i++) card.Add(rows[i]);
            root.Add(card);
        }

        private static VisualElement HrTodoRow(UiCtx c, Func<string> text)
        {
            VisualElement r = Ui.Row();
            Label l = Ui.Text("", "t-wrap");
            l.style.flexGrow = 1;
            l.style.flexShrink = 1;
            c.Text(l, text);
            r.Add(l);
            return r;
        }

        /// <summary>The buttons of one row: contract chips, training chips with the book button, and Let go.</summary>
        private static VisualElement HrActions(UiCtx c, Employee e)
        {
            VisualElement col = Ui.Col();
            if (e.IsRelative) { col.Add(Ui.Text("Family", "t-faint", "t-small")); return col; }
            if (e.IsTemp) { col.Add(Ui.Text(TempTag, "t-faint", "t-small")); return col; }   // step 5.2
            string id = e.Id;

            VisualElement types = Ui.Row();
            string[] shortNames = { "Full", "Part", "Night" };
            for (int i = 0; i < Contracts.All.Length; i++)
            {
                string type = Contracts.All[i];
                // going part-time throws away painted hours, so it asks twice when there are any to lose
                Button b = ConfirmBtn(c, shortNames[i], "Sure?", "", () => c.Sim.SetContract(id, type),
                    () => type == Contracts.Part && c.Sim.Staff.Schedule.HoursOf(id) > Balance.Hr.PartHours);
                b.AddToClassList("btn-small");
                c.Class(b, "btn-on", () => e.Contract == type);
                c.Enabled(b, () => e.Contract == type || c.Sim.SetContractBlockReason(id, type) == null);
                Tooltip.Add(b, () => e.Contract == type ? Contracts.Name(type) + " now."
                    : c.Sim.SetContractBlockReason(id, type) ?? "Change to " + Contracts.Name(type) + " (starts a new " + Balance.Hr.ContractDays + "-day contract). " + ContractHelp(type));
                types.Add(b);
            }
            col.Add(types);

            VisualElement train = Ui.Row();
            string[] chips = { "C", "S", "Ch" };
            for (int i = 0; i < Skills.Ids.Length; i++)
            {
                int k = i;
                Button b = Ui.Btn(chips[i], () => _trainPick[id] = k, "");
                b.AddToClassList("btn-small");
                c.Class(b, "btn-on", () => TrainPick(id) == k);
                Tooltip.Add(b, "Train " + Skills.Names[i] + ".");
                train.Add(b);
            }
            Button book = ReasonBtn(c, "Train " + Ui.Money(Balance.Hr.TrainingCost), () => c.Sim.BookTraining(id, Skills.Ids[TrainPick(id)]),
                () => c.Sim.TrainBlockReason(id, Skills.Ids[TrainPick(id)]), "warm",
                "Tomorrow they are away on a course (someone covers, no wage) and gain " + Balance.Hr.TrainingXp.ToString("0") + " hours of XP in the picked skill.");
            book.AddToClassList("btn-small");
            train.Add(book);
            col.Add(train);
            if (TwoPlaces(c.Sim)) col.Add(MoveButtons(c, e, false));   // step 5.1
            col.Add(LetGoBtn(c, e));
            return col;
        }

        private static int TrainPick(string id)
        {
            int k;
            return _trainPick.TryGetValue(id, out k) ? k : 0;
        }

        private static string ContractHelp(string type)
        {
            if (type == Contracts.Part) return "At most " + Balance.Hr.PartHours + " hours a day, half a team place.";
            if (type == Contracts.Night) return "+" + Ui.Money(Balance.Hr.NightWage) + "/h, no night slowdown and no morale lost at night.";
            return "At most " + Balance.Staff.MaxHoursPerDay + " hours a day.";
        }

        private static void BuildHr(UiCtx c, VisualElement root)
        {
            if (!c.Sim.HrUnlocked)
            {
                VisualElement locked = Ui.Card("card-sunken");
                locked.Add(Ui.Text("HR unlocks with Chapter 3: contracts, training, the job fair and the HR office.", "t-wrap"));
                root.Add(locked);
                return;
            }
            BuildHrTodo(c, root);

            root.Add(Ui.SectionTitle("Contracts and training"));
            bool two = TwoPlaces(c.Sim);
            if (two) root.Add(PlaceFilterBar(c));
            DataTable<Employee> t = new DataTable<Employee>("staff.hr") { Empty = "Nobody on the team yet." };
            t.Filter("All", e => true);
            for (int i = 0; i < Contracts.All.Length; i++)
            {
                string type = Contracts.All[i];
                t.Filter(Contracts.Name(type), e => !e.IsRelative && !e.IsTemp && e.Contract == type);
            }
            t.Col(new Column<Employee>("Name") { BoldText = true, SortKey = e => e.Name, Text = e => e.Name });
            t.Col(new Column<Employee>("Contract", 92)
            {
                SortKey = e => e.IsRelative ? 99 : e.IsTemp ? 0 : e.ContractDays,
                Text = e => ContractText(e),
                Sub = e => DaysLeftText(e),
                Tip = "Contract type and days left. Sorting puts the ones ending soonest first."
            });
            t.Col(new Column<Employee>("Hours", 48)
            {
                Right = true,
                DescFirst = true,
                SortKey = e => c.Sim.Staff.Today.HoursOf(e.Id),
                Text = e => e.SiteId.Length > 0 ? "-" : c.Sim.Staff.Today.HoursOf(e.Id) + "/" + Contracts.MaxHours(e),
                Tip = "Hours on today's schedule out of the most the contract allows."
            });
            if (two) t.Col(PlaceCol(c, 86));   // step 5.1
            t.Col(new Column<Employee>("Mood", 72)
            {
                DescFirst = true,
                SortKey = e => e.IsRelative || e.IsTemp ? 50 : e.Morale,
                Text = e => e.IsRelative || e.IsTemp ? "" : GrowthRules.MoodName(GrowthRules.MoodOf(e)),
                Tip = "Morale: Happy works faster, Unhappy slower and may call in sick."
            });
            t.Col(new Column<Employee>("Stress", 76)
            {
                DescFirst = true,
                SortKey = e => e.Stress,
                Text = e => e.IsRelative || e.IsTemp ? "" : GrowthRules.BandName(GrowthRules.BandOf(e)),
                Tip = "Burned out people are slower and must rest."
            });
            t.Col(new Column<Employee>("C/S/Ch", 54)
            {
                DescFirst = true,
                SortKey = e => e.Cook + e.Service + e.Charm,
                Text = e => e.Cook + "/" + e.Service + "/" + e.Charm,
                Tip = "Cook, Service and Charm, 1 to 5."
            });
            t.Col(new Column<Employee>("Wage/h", 58)
            {
                Right = true,
                DescFirst = true,
                SortKey = e => e.Wage,
                Text = e => e.Wage > 0 ? Ui.Money(e.Wage) : "Unpaid",
                Tip = "What they cost per hour on the schedule."
            });
            t.Col(new Column<Employee>("Renew", 54)
            {
                Cell = (cx, e) => e.IsRelative || e.IsTemp ? Ui.Text("", "t-small") : (VisualElement)RenewBtn(cx, e),
                Tip = "On: the contract renews by itself. Off: they leave when it ends."
            });
            t.Col(new Column<Employee>("Actions", 210)
            {
                Cell = (cx, e) => HrActions(cx, e),
                Tip = "Change contract, book training (C Cook, S Service, Ch Charm) or let go."
            });
            root.Add(t.Build(c, () => PeopleShown(c.Sim)));

            root.Add(Ui.SectionTitle("HR office"));
            Label level = Ui.Text("", "t-soft", "t-wrap");
            c.Text(level, () => "HR office level " + c.Sim.HrLevel + " of " + Balance.Hr.MaxLevel + ".");
            Tooltip.Add(level, "Each level adds " + Balance.Staff.SkillPerHrLevel.ToString("0.0") + " to the skills new applicants are likely to have.");
            root.Add(level);
            Button up = ReasonBtn(c, "", () => c.Sim.BuyHrLevel(), () => c.Sim.HrLevelBlockReason(), "warm", "Better applicants from now on.");
            c.BtnText(up, () => c.Sim.HrLevel >= Balance.Hr.MaxLevel ? "HR office at top level" : "HR office level " + (c.Sim.HrLevel + 1) + ", " + Ui.Money(Balance.Hr.LevelCost));
            up.style.marginLeft = 0;
            up.style.alignSelf = Align.FlexStart;
            root.Add(up);
            Label places = Ui.Note("");
            c.Text(places, () => "Team " + c.Sim.TeamText + " places" + (TwoPlaces(c.Sim) ? " here in " + c.Sim.HerePlace.TheName : "") + " (part-timers take half a place).");
            root.Add(places);
        }
    }
}
