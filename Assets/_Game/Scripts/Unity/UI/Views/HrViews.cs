using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Staff window, HR tab (step 3.5): the to-do list, contracts, training and the HR office. The training and
    // contract controls are sections of the person card (StaffViews).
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
                    Employee asker = e;
                    r.Add(ConfirmBtn(c, "Accept", "Sure?", "warm", () => c.Sim.AcceptRaise(id), null, null, null,
                        () => "Pay " + Ui.Money(asker.RaiseAsk) + "/h more?"));
                    r.Add(Ui.Btn("Decline", () => c.Sim.DeclineRaise(id), ""));
                    rows.Add(r);
                }
                if (e.ContractDays <= Balance.Hr.WarnDays)
                {
                    VisualElement r = HrTodoRow(c, () => e.Name + "'s contract ends in " + Plural(e.ContractDays, "day", "days") + (e.Renew ? " and renews by itself." : ". They will leave."));
                    Employee who = e;
                    r.Add(Ui.Switch(c, "Renew", () => who.Renew, () => c.Sim.SetRenew(id, !who.Renew)));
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

        private static readonly string[] ContractShort = { "Full", "Part", "Night" };

        /// <summary>Card section: book or cancel a day's course.</summary>
        private static void BuildTraining(UiCtx c, VisualElement root, Employee e)
        {
            string id = e.Id;
            root.Add(Ui.SectionTitle("Training"));
            root.Add(Ui.Segmented(c, Skills.Names, i => TrainPick(id) == i, i => _trainPick[id] = i, true));
            Button book = ConfirmBtn(c, "Train for " + Ui.Money(Balance.Hr.TrainingCost), "Pay " + Ui.Money(Balance.Hr.TrainingCost) + "?", "warm",
                () => c.Sim.BookTraining(id, Skills.Ids[TrainPick(id)]));
            Tooltip.Add(book, "Tomorrow they are away on a course (someone covers, no wage) and gain " + Balance.Hr.TrainingXp.ToString("0") + " hours of XP in the picked skill.");
            root.Add(Ui.Why(c, book, () => c.Sim.TrainBlockReason(id, Skills.Ids[TrainPick(id)])));
            Button cancel = Ui.Btn("Cancel training", () => c.Sim.CancelTraining(id), "");
            Tooltip.Add(cancel, "Cancel the booking and get " + Ui.Money(Balance.Hr.TrainingCost) + " back.");
            c.Visible(cancel, () => e.TrainSkill != "" && !e.InTraining);
            c.Enabled(cancel, () => c.Sim.CancelTrainingBlockReason(id) == null);
            root.Add(cancel);
        }

        /// <summary>Card section: the contract, changing it, and renewal.</summary>
        private static void BuildContract(UiCtx c, VisualElement root, Employee e)
        {
            string id = e.Id;
            root.Add(Ui.SectionTitle("Contract"));
            Label con = Ui.Text("", "t-small", "t-soft", "t-wrap");
            c.Text(con, () => Contracts.Name(e.Contract) + ", " + DaysLeftText(e) + (e.Renew ? ", renews by itself." : ", ends then."));
            root.Add(con);
            VisualElement types = Ui.Row();
            for (int i = 0; i < Contracts.All.Length; i++)
            {
                string type = Contracts.All[i];
                // going part-time throws away painted hours, so it asks twice when there are any to lose
                Button b = ConfirmBtn(c, ContractShort[i], "Sure?", "", () => c.Sim.SetContract(id, type),
                    () => type == Contracts.Part && c.Sim.Staff.Schedule.HoursOf(id) > Balance.Hr.PartHours);
                b.AddToClassList("btn-small");
                c.Class(b, "btn-on", () => e.Contract == type);
                c.Enabled(b, () => e.Contract == type || c.Sim.SetContractBlockReason(id, type) == null);
                Tooltip.Add(b, () => e.Contract == type ? Contracts.Name(type) + " now."
                    : c.Sim.SetContractBlockReason(id, type) ?? "Change to " + Contracts.Name(type) + " (starts a new " + Balance.Hr.ContractDays + "-day contract). " + ContractHelp(type));
                types.Add(b);
            }
            root.Add(types);
            VisualElement renew = Ui.Switch(c, "Renew by itself", () => e.Renew, () => c.Sim.SetRenew(id, !e.Renew));
            Tooltip.Add(renew, "On: the contract renews by itself. Off: they leave when it ends (no fee).");
            root.Add(renew);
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
            BuildBondSummary(c, root);   // step 8.3

            root.Add(Ui.SectionTitle("Contracts and training"));
            bool two = TwoPlaces(c.Sim);
            if (two) root.Add(PlaceFilterBar(c));
            DataTable<Employee> t = new DataTable<Employee>("staff.hr") { Empty = "Nobody on the team yet.", DetailFirst = true };
            t.Filter("All", e => true);
            for (int i = 0; i < Contracts.All.Length; i++)
            {
                string type = Contracts.All[i];
                t.Filter(Contracts.Name(type), e => !e.IsRelative && !e.IsTemp && e.Contract == type);
            }
            t.Col(new Column<Employee>("Name")
            {
                SortKey = e => e.Name,
                Cell = (cx, e) => NameCell(cx, e, () => two ? e.Role + ", " + (e.SiteId.Length > 0 ? Catalog.PlaceName(e.SiteId) : "here") : e.Role)
            });
            t.Col(new Column<Employee>("Contract", 130)
            {
                SortKey = e => e.IsRelative ? 99 : e.IsTemp ? 0 : e.ContractDays,
                Text = e => ContractText(e),
                Sub = e => DaysLeftText(e),
                Tip = "Contract type and days left. Sorting puts the ones ending soonest first."
            });
            t.Col(new Column<Employee>("Hours", 70)
            {
                Right = true,
                DescFirst = true,
                SortKey = e => c.Sim.Staff.Today.HoursOf(e.Id),
                Text = e => e.SiteId.Length > 0 ? "-" : c.Sim.Staff.Today.HoursOf(e.Id) + "/" + Contracts.MaxHours(e),
                Tip = "Hours on today's schedule out of the most the contract allows."
            });
            t.Col(new Column<Employee>("Mood", 90)
            {
                DescFirst = true,
                SortKey = e => e.IsRelative || e.IsTemp ? 50 : e.Morale,
                Tip = "Morale: Happy works faster, Unhappy slower and may call in sick.",
                Cell = (cx, e) =>
                {
                    Label l = Ui.Text("");
                    cx.Text(l, () => MoodText(e));
                    if (!e.IsRelative && !e.IsTemp) MoodColour(cx, l, e);
                    return l;
                }
            });
            t.Col(new Column<Employee>("Stress", 100)
            {
                DescFirst = true,
                SortKey = e => e.Stress,
                Tip = "Burned out people are slower and must rest.",
                Cell = (cx, e) =>
                {
                    Label l = Ui.Text("");
                    cx.Text(l, () => StressText(e));
                    if (!e.IsRelative && !e.IsTemp) StressColour(cx, l, e);
                    return l;
                }
            });
            t.Col(new Column<Employee>("Training", 120)
            {
                SortKey = e => e.TrainSkill,
                Text = e => e.InTraining ? "Today" : e.TrainSkill != "" && Skills.Index(e.TrainSkill) >= 0 ? Skills.Names[Skills.Index(e.TrainSkill)] : "-",
                Sub = e => e.InTraining ? "at a course" : e.TrainSkill != "" ? "tomorrow" : "",
                Tip = "Book a course on the person's card."
            });
            t.Detail(e => e.Id, BuildPersonCard);
            root.Add(t.Build(c, () => PeopleShown(c.Sim)));

            VisualElement office = Ui.Card();
            office.Add(Ui.BoldText("HR office", "t-big"));
            Label level = Ui.Text("", "t-soft", "t-wrap");
            c.Text(level, () => "Level " + c.Sim.HrLevel + " of " + Balance.Hr.MaxLevel + ". A higher level brings better applicants.");
            Tooltip.Add(level, "Each level adds " + Balance.Staff.SkillPerHrLevel.ToString("0.0") + " to the skills new applicants are likely to have.");
            office.Add(level);
            Button up = ConfirmBtn(c, "", "Pay " + Ui.Money(Balance.Hr.LevelCost) + "?", "warm", () => c.Sim.BuyHrLevel(), null, null,
                () => c.Sim.HrLevel >= Balance.Hr.MaxLevel ? "HR office at top level" : "Level " + (c.Sim.HrLevel + 1) + " for " + Ui.Money(Balance.Hr.LevelCost));
            VisualElement why = Ui.Why(c, up, () => c.Sim.HrLevelBlockReason());
            why.style.alignSelf = Align.FlexStart;
            office.Add(why);
            Label places = Ui.Note("");
            c.Text(places, () => "Team " + c.Sim.TeamText + " places" + (TwoPlaces(c.Sim) ? " here in " + c.Sim.HerePlace.TheName : "") + " (part-timers take half a place).");
            office.Add(places);
            root.Add(office);
        }
    }
}
