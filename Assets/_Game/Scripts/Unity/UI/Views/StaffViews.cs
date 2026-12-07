using System;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Staff window: the team, hiring, and (end of day) both on one tab.
    public static partial class GameWindows
    {
        private static string SigTeam()
        {
            StringBuilder sb = new StringBuilder();
            System.Collections.Generic.List<Employee> p = Sim.Staff.People;
            for (int i = 0; i < p.Count; i++) sb.Append(p[i].Id).Append(',');
            return sb.ToString();
        }

        private static string SigHire()
        {
            Simulation sim = Sim;
            StringBuilder sb = new StringBuilder();
            System.Collections.Generic.List<Employee> a = sim.Staff.Applicants;
            for (int i = 0; i < a.Count; i++) sb.Append(a[i].Id).Append(',');
            sb.Append('|').Append(sim.Staff.PendingAdId).Append('|').Append(sim.TeamCount >= sim.TeamMax);
            return sb.ToString();
        }

        private static string SigTeamAndHire() { return SigTeam() + "#" + SigHire(); }

        private static string StatusText(Simulation sim, Employee e)
        {
            int hour = Mathf.Min(23, (int)Math.Floor(sim.Clock.Hour));
            if (sim.Phase == DayPhase.Open && sim.Staff.IsOnDuty(e, hour, sim.HasFryer)) return e.Tired ? "On duty, tired" : "On duty";
            return "Off";
        }

        private static Column<Employee> SkillCol(string title, float width, Func<Employee, int> get, string tip)
        {
            return new Column<Employee>(title, width) { Right = true, DescFirst = true, SortKey = e => get(e), Text = e => get(e).ToString(), Tip = tip };
        }

        private static Column<Employee> QuirkCol()
        {
            return new Column<Employee>("Quirk")
            {
                Grow = 0.9f,
                SortKey = e => StaffCatalog.QuirkName(e.Quirk),
                Tip = "A special trait. Hover a quirk to read what it does.",
                Cell = (cx, e) =>
                {
                    Label l = Ui.Text(StaffCatalog.QuirkName(e.Quirk), "t-small");
                    QuirkDef q = StaffCatalog.Quirk(e.Quirk);
                    Tooltip.Add(l, q != null ? q.Description : StaffCatalog.QuirkName(e.Quirk));
                    return l;
                }
            };
        }

        private static void BuildTeam(UiCtx c, VisualElement root)
        {
            root.Add(Ui.SectionTitle("Your team"));
            DataTable<Employee> t = new DataTable<Employee>("staff.team") { Empty = "Nobody on the team yet." };
            t.Col(new Column<Employee>("Name") { Grow = 1.3f, BoldText = true, SortKey = e => e.Name, Text = e => e.Name, Sub = e => e.Role });
            t.Col(SkillCol("Cook", 50, e => e.Cook, "Cooking sets grill speed (1 to 5)."));
            t.Col(SkillCol("Service", 62, e => e.Service, "Service sets how fast orders are taken and handed over (1 to 5)."));
            t.Col(SkillCol("Charm", 54, e => e.Charm, "Charm lifts guest ratings (1 to 5)."));
            t.Col(QuirkCol());
            t.Col(new Column<Employee>("Wage/h", 66)
            {
                Right = true,
                DescFirst = true,
                SortKey = e => e.Wage,
                Text = e => e.Wage > 0 ? Ui.Money(e.Wage) : "Unpaid",
                Tip = "What this person costs for each hour they are on the schedule (night hours pay 1.5x)."
            });
            t.Col(new Column<Employee>("Hours", 58)
            {
                Right = true,
                SortKey = e => c.Sim.Staff.Schedule.HoursOf(e.Id),
                DescFirst = true,
                Text = e => c.Sim.Staff.Schedule.HoursOf(e.Id) + "/" + Balance.Staff.MaxHoursPerDay,
                Tip = "Hours on today's schedule out of the most one person can work in a day."
            });
            t.Col(new Column<Employee>("Status", 92)
            {
                Text = e => StatusText(c.Sim, e),
                Tip = "On duty means working right now. Tired workers are 15% slower."
            });
            t.Col(new Column<Employee>("", 96)
            {
                Cell = (cx, e) =>
                {
                    if (e.IsRelative)
                    {
                        Label fam = Ui.Text("Family", "t-faint", "t-small");
                        Tooltip.Add(fam, "Your relative helps out for free and cannot be let go.");
                        return fam;
                    }
                    Button b = ConfirmBtn(cx, "Let go", "Sure?", "", () => cx.Sim.LetGo(e.Id), null, "Let this person go. They leave the team and the schedule.");
                    b.AddToClassList("btn-small");
                    cx.Enabled(b, () => cx.Sim.LetGoBlockReason(e.Id) == null);
                    Tooltip.Add(b, () => cx.Sim.LetGoBlockReason(e.Id) ?? (b.Q<Label>() != null && b.Q<Label>().text == "Sure?" ? "Click again within 3 seconds to confirm." : "Let this person go. They leave the team and the schedule."));
                    return b;
                }
            });
            root.Add(t.Build(c, () => c.Sim.Staff.People));

            Label limit = Ui.Note("");
            c.Text(limit, () =>
            {
                Simulation sim = c.Sim;
                return "Cooking sets grill speed, Service sets order speed, Charm lifts ratings. Team limit: 1 person per piece of equipment per shift ("
                    + Roster.StationCount(sim.HasFryer) + " stations x " + sim.Shifts + " shift" + (sim.Shifts > 1 ? "s" : "") + " for your planned " + sim.PlannedHours.ToString("0.#")
                    + " open hours). Shortening your hours never fires anyone; you just cannot hire until you are under the limit. Put people on the schedule in Hours.";
            });
            root.Add(limit);
        }

        private static void BuildHire(UiCtx c, VisualElement root)
        {
            Label rep = Ui.Text("", "t-soft", "t-wrap");
            rep.style.marginTop = 6;
            c.Text(rep, () => "Reputation " + c.Sim.Reputation.ToString("0.0") + " (last 3 days): better ratings bring better applicants.");
            Tooltip.Add(rep, "Your average rating over the last 3 days. The better it is, the better the people who apply.");
            root.Add(rep);

            root.Add(Ui.SectionTitle("Job ads"));
            VisualElement ads = Ui.Row("wrap");
            for (int i = 0; i < StaffCatalog.Ads.Length; i++)
            {
                AdDef ad = StaffCatalog.Ads[i];
                string id = ad.Id;
                Button b = ReasonBtn(c, ad.Name + (ad.Cost > 0 ? " " + Ui.Money(ad.Cost) : " (free)"), () => c.Sim.RunAd(id), () => c.Sim.AdBlockReason(id), "warm",
                    ad.Description);
                b.style.marginLeft = 0;
                ads.Add(b);
            }
            root.Add(ads);
            Label pending = Ui.Note("");
            c.Text(pending, () => c.Sim.Staff.PendingAdId != ""
                ? StaffCatalog.Ad(c.Sim.Staff.PendingAdId).Name + " is running. Applicants arrive tomorrow morning."
                : "One ad at a time. Applicants arrive the next morning and leave after 3 days.");
            root.Add(pending);

            root.Add(Ui.SectionTitle("Applicants"));
            DataTable<Employee> t = new DataTable<Employee>("staff.hire") { Empty = "No applicants right now. Run a job ad above." };
            t.Col(new Column<Employee>("Name")
            {
                Grow = 1.3f,
                BoldText = true,
                SortKey = e => e.Name,
                Text = e => e.Name,
                Sub = e => e.Role + ", " + e.Personality,
                Tip = "Name, job and personality. Hover a row for what the personality means."
            });
            t.Col(SkillCol("Cook", 50, e => e.Cook, "Cooking sets grill speed (1 to 5)."));
            t.Col(SkillCol("Service", 62, e => e.Service, "Service sets how fast orders are taken and handed over (1 to 5)."));
            t.Col(SkillCol("Charm", 54, e => e.Charm, "Charm lifts guest ratings (1 to 5)."));
            t.Col(QuirkCol());
            t.Col(new Column<Employee>("Wage/h", 74)
            {
                Right = true,
                DescFirst = true,
                SortKey = e => e.Wage,
                Text = e => Ui.Money(e.Wage),
                Sub = e => Ui.Money(e.Wage * 8) + " for 8h",
                Tip = "What they cost per hour on the schedule, and for a full 8-hour day."
            });
            t.Col(new Column<Employee>("Left", 46)
            {
                Right = true,
                SortKey = e => e.DaysLeft,
                Text = e => e.DaysLeft + "d",
                Tip = "Days before this applicant finds another job and leaves."
            });
            t.Col(new Column<Employee>("", 74)
            {
                Cell = (cx, e) =>
                {
                    Button b = ReasonBtn(cx, "Hire", () => cx.Sim.Hire(e.Id), () => cx.Sim.HireBlockReason(e.Id), "warm", "Hire this person for your team.");
                    b.AddToClassList("btn-small");
                    return b;
                }
            });
            t.RowTip = e => e.Personality + ": " + StaffCatalog.PersonalityText(e.Personality);
            root.Add(t.Build(c, () => c.Sim.Staff.Applicants));

            VisualElement full = Ui.Card("card-warn");
            full.style.marginTop = 6;
            Label fl = Ui.Text("", "t-wrap");
            c.Text(fl, () => "Team is full (" + c.Sim.TeamMax + "): plan longer hours, buy equipment or move to a bigger venue for more.");
            full.Add(fl);
            c.Visible(full, () => c.Sim.TeamCount >= c.Sim.TeamMax);
            root.Add(full);
        }

        private static void BuildTeamAndHire(UiCtx c, VisualElement root)
        {
            BuildTeam(c, root);
            root.Add(Ui.SectionTitle("Hire"));
            BuildHire(c, root);
        }
    }
}
