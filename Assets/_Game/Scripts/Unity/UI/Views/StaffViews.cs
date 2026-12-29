using System;
using System.Collections.Generic;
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
        private static string _hireAs = Contracts.Full;   // the "Hire as" choice (step 3.5)

        private static string HireAs(Simulation sim) { return sim.HrUnlocked ? _hireAs : Contracts.Full; }

        /// <summary>No room for the picked contract type.</summary>
        private static bool TeamFull(Simulation sim) { return sim.TeamCount + Contracts.PlaceOf(HireAs(sim)) > sim.TeamMax + 1e-9; }

        /// <summary>Show this person's card on the Team tab (Needs you, Find anything).</summary>
        public static void PickStaff(string id) { _placeFilter = ""; DataTableState.SetPick("staff.team", id); }

        private static string SigTeam()
        {
            StringBuilder sb = new StringBuilder();
            List<Employee> p = Sim.Staff.People;
            for (int i = 0; i < p.Count; i++) sb.Append(p[i].Id).Append(',');
            sb.Append('|').Append(Sim.HrUnlocked);
            SigPeoplePlaces(sb);   // step 5.1
            return sb.ToString();
        }

        private static string SigHire()
        {
            Simulation sim = Sim;
            StringBuilder sb = new StringBuilder();
            List<Employee> a = sim.Staff.Applicants;
            for (int i = 0; i < a.Count; i++) sb.Append(a[i].Id).Append(',');
            sb.Append('|').Append(sim.Staff.PendingAdId).Append('|').Append(TeamFull(sim)).Append(sim.HrUnlocked).Append(sim.City.Here).Append(sim.SiteCount);
            sb.Append(sim.AgencyUnlocked);   // step 5.2
            return sb.ToString();
        }

        private static string SigTeamAndHire() { return SigTeam() + "#" + SigHire(); }

        private static string StatusText(Simulation sim, Employee e)
        {
            if (e.Travelling) return sim.TravelText(e);   // step 9.2
            if (sim.OnTrip(e, sim.State.Day)) return sim.TripText(e);   // step 11.3
            if (e.SiteId.Length > 0) return "At " + Catalog.PlaceName(e.SiteId);   // step 5.1
            int hour = Mathf.Min(23, (int)Math.Floor(sim.Clock.Hour));
            if (sim.Phase == DayPhase.Open && !sim.Clock.Closed && sim.Staff.IsOnDuty(e, hour, sim.HasFryer)) return e.Tired ? "On duty, tired" : "On duty";
            return "Off";
        }

        // ------------------------------------------------------------------ shared pieces (Team, Hire, HR)

        /// <summary>The person's tile: their initial on their own colour (the colour of their hours in the grid).</summary>
        private static VisualElement Face(Employee e)
        {
            if (e.IsRelative) return Ui.Pic("person_cook", "blue", "users");
            VisualElement v = Ui.El("pic", "pic-tile", "tm-face");
            v.style.backgroundColor = PersonColor(e.Id);
            v.Add(Ui.TitleText(e.Name.Length > 0 ? e.Name.Substring(0, 1) : "?", "tm-initial"));
            return v;
        }

        private static VisualElement NameCell(UiCtx c, Employee e, Func<string> sub, Func<string> tag = null)
        {
            VisualElement r = Ui.El("tbl-name");
            r.Add(Face(e));
            VisualElement col = Ui.Col();
            col.Add(Ui.BoldText(e.Name));
            Label s = Ui.Text("", "tbl-sub");
            c.Text(s, sub);
            col.Add(s);
            if (tag != null)
            {
                Label t = Ui.Text("", "tm-tag");
                c.Text(t, tag);
                c.Visible(t, () => tag().Length > 0);
                col.Add(t);
            }
            r.Add(col);
            return r;
        }

        private static int SkillOf(Employee e, int skill) { return skill == 0 ? e.Cook : skill == 1 ? e.Service : e.Charm; }

        /// <summary>A skill number with a thin bar (out of the top level).</summary>
        private static Column<Employee> SkillCol(int skill, float width, string tip)
        {
            return new Column<Employee>(Skills.Names[skill], width)
            {
                Right = true,
                DescFirst = true,
                SortKey = e => SkillOf(e, skill),
                Tip = tip,
                Cell = (cx, e) =>
                {
                    VisualElement col = Ui.Col("tm-skill");
                    Label l = Ui.Text("", "t-right");
                    cx.Text(l, () => SkillOf(e, skill).ToString());
                    col.Add(l);
                    VisualElement bar = Ui.Bar(0f);
                    cx.BarValue(bar, () => SkillOf(e, skill) / (float)Balance.Staff.SkillMax);
                    col.Add(bar);
                    return col;
                }
            };
        }

        private static readonly string[] SkillTips =
        {
            "Cooking sets grill speed (1 to 5).",
            "Service sets how fast orders are taken and handed over (1 to 5).",
            "Charm lifts guest ratings (1 to 5)."
        };

        private static string XpText(Employee e, int skill)
        {
            double xp = skill == 0 ? e.XpCook : skill == 1 ? e.XpService : e.XpCharm;
            double need = GrowthRules.XpNeeded(SkillOf(e, skill));
            return need <= 0 ? "max level" : Math.Floor(xp) + " / " + need + " h";
        }

        private static string MoodText(Employee e) { return e.IsRelative || e.IsTemp ? "" : GrowthRules.MoodName(GrowthRules.MoodOf(e)); }

        private static void MoodColour(UiCtx c, Label l, Employee e)
        {
            c.Class(l, "t-good", () => GrowthRules.MoodOf(e) == Mood.Happy);
            c.Class(l, "t-warn", () => GrowthRules.MoodOf(e) == Mood.Unhappy);
        }

        private static string StressText(Employee e) { return e.IsRelative || e.IsTemp ? "" : GrowthRules.BandName(GrowthRules.BandOf(e)); }

        private static void StressColour(UiCtx c, Label l, Employee e)
        {
            c.Class(l, "t-good", () => GrowthRules.BandOf(e) == StressBand.Fresh);
            c.Class(l, "t-warn", () => GrowthRules.BandOf(e) == StressBand.Strained);
            c.Class(l, "t-orange", () => GrowthRules.BandOf(e) == StressBand.Stressed);
            c.Class(l, "t-bad", () => GrowthRules.BandOf(e) == StressBand.BurnedOut);
        }

        /// <summary>The hours someone works today, like "9-12, 14-17". Empty when they have none.</summary>
        private static string ShiftText(Simulation sim, string id)
        {
            Schedule today = sim.Staff.Today;
            string[] rows = sim.HoursRows();
            StringBuilder sb = new StringBuilder();
            int from = -1;
            for (int h = 0; h <= Schedule.Hours; h++)
            {
                bool on = false;
                for (int i = 0; h < Schedule.Hours && i < rows.Length && !on; i++) on = today.At(rows[i], h) == id;
                if (on && from < 0) from = h;
                if (!on && from >= 0) { sb.Append(sb.Length > 0 ? ", " : "").Append(from).Append('-').Append(h); from = -1; }
            }
            return sb.ToString();
        }

        private static string TodayWord(Simulation sim, Employee e)
        {
            if (e.AtStand) return "At the stand";
            if (e.OnTruck) return "On the truck";
            if (e.SiteId.Length > 0) return StatusText(sim, e);
            if (sim.OnTrip(e, sim.State.Day)) return sim.TripText(e);   // step 11.3
            if (e.RestToday == 2) return "Sick";
            if (e.InTraining) return "Training";
            if (e.RestToday == 5) return "Weekends only";
            if (e.Resting) return "Resting";
            string now = StatusText(sim, e);
            if (now != "Off") return now;
            if (ShiftText(sim, e.Id).Length > 0) return sim.Phase == DayPhase.Open ? "Off now" : "Scheduled";
            return sim.Staff.Schedule.HoursOf(e.Id) == 0 ? "No hours yet" : "Off";
        }

        private static string TagText(Employee e)
        {
            if (e.IsRelative || e.IsTemp) return "";
            List<string> l = new List<string>();
            if (e.NoticeDays > 0) l.Add("Leaves in " + e.NoticeDays + "d");
            if (e.RaiseAsk > 0) l.Add("Wants a raise");
            if (GrowthRules.MoodOf(e) == Mood.Unhappy) l.Add("Unhappy");
            if (e.OffTomorrow) l.Add("Off tomorrow");
            if (e.TrainSkill != "" && !e.InTraining) l.Add("Trains tomorrow");
            return string.Join(", ", l.ToArray());
        }

        private static string RoleLine(Employee e)
        {
            if (e.IsTemp) return TempTag;
            if (e.IsRelative) return e.Role;
            return e.Role + ", " + Contracts.Name(e.Contract) + (e.Title == "" ? "" : ", " + GrowthRules.TitleName(e.Title));
        }

        // ------------------------------------------------------------------ Team

        private static void BuildTeam(UiCtx c, VisualElement root)
        {
            bool two = TwoPlaces(c.Sim);
            if (two) root.Add(PlaceFilterBar(c));
            DataTable<Employee> t = new DataTable<Employee>("staff.team") { Empty = "Nobody on the team yet.", DetailFirst = true };
            t.Col(new Column<Employee>("Name")
            {
                SortKey = e => e.Name,
                Cell = (cx, e) => NameCell(cx, e, () => two ? RoleLine(e) + ", " + (e.SiteId.Length > 0 ? Catalog.PlaceName(e.SiteId) : "here") : RoleLine(e), () => TagText(e))
            });
            for (int i = 0; i < 3; i++) t.Col(SkillCol(i, i == 1 ? 70 : 60, SkillTips[i]));
            t.Col(new Column<Employee>("Mood", 82)
            {
                SortKey = e => e.IsRelative || e.IsTemp ? 50 : e.Morale,
                DescFirst = true,
                Tip = "Happy (80+) works 5% faster, Unhappy (under 40) 10% slower and may call in sick.",
                Cell = (cx, e) =>
                {
                    Label l = Ui.Text("");
                    if (e.IsRelative || e.IsTemp) return l;
                    cx.Text(l, () => MoodText(e));
                    MoodColour(cx, l, e);
                    return l;
                }
            });
            t.Col(new Column<Employee>("Today", 104)
            {
                SortKey = e => c.Sim.Staff.Schedule.HoursOf(e.Id),
                DescFirst = true,
                Text = e => TodayWord(c.Sim, e),
                Sub = e => e.MovesTo.Length > 0 ? "moves tonight" : e.OffGrid ? "" : ShiftText(c.Sim, e.Id),
                Tip = "On duty means working right now. Tired workers are 15% slower."
            });
            t.Col(new Column<Employee>("Wage/h", 68)
            {
                Right = true,
                DescFirst = true,
                SortKey = e => e.Wage,
                Text = e => e.Wage > 0 ? Ui.Money(e.Wage) : "Unpaid",
                Tip = "What this person costs for each hour they are on the schedule (night hours pay 1.5x)."
            });
            t.Detail(e => e.Id, BuildPersonCard);
            t.RowTip = e => e.IsTemp || e.IsRelative ? "Click for the card." : "Morale " + e.Morale + ", stress " + Math.Round(e.Stress) + ". Click for the card.";
            root.Add(t.Build(c, () => PeopleShown(c.Sim)));

            Label limit = Ui.Note("");
            c.Text(limit, () => "Team limit: " + c.Sim.TeamText + " places. Part-timers take half a place.");
            Tooltip.Add(limit, () =>
            {
                Simulation sim = c.Sim;
                return "1 person per piece of equipment per shift (" + sim.StationCount + " stations x " + sim.Shifts + " shift" + (sim.Shifts > 1 ? "s" : "") + " for your planned "
                    + sim.PlannedHours.ToString("0.#") + " open hours), plus one relief place so a day off does not leave a hole. Shortening your hours never fires anyone; you just cannot hire until you are under the limit."
                    + (TwoPlaces(sim) ? " Each restaurant has its own limit: people at your other places do not count here." : "");
            });
            root.Add(limit);
        }

        // ------------------------------------------------------------------ the person card (Team and HR)

        private static void CardTop(VisualElement root, Employee e, string lead)
        {
            root.Add(Ui.Hero(Face(e)));
            root.Add(Ui.TitleText(e.Name, "detail-title"));
            root.Add(Ui.Lead(lead));
        }

        private static VisualElement SetHoursBtn(UiCtx c, Employee e)
        {
            string id = e.Id;
            Button b = Ui.Btn("Set their hours", () =>
            {
                _brush = id;
                c.Root.Windows.Open(c.Sim.Phase == DayPhase.Midnight ? EndOfDay : Staff, "hours");
            }, "primary");
            c.Class(b, "btn-primary", () => e.RaiseAsk <= 0);   // the raise takes the one red button
            c.Enabled(b, () => e.SiteId.Length == 0);
            return b;
        }

        private static void SkillLines(UiCtx c, VisualElement root, Employee e)
        {
            root.Add(Ui.SectionTitle("Skills"));
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                VisualElement r = Ui.Row("tm-xp");
                Label n = Ui.Text("", "tm-xp-name");
                c.Text(n, () => Skills.Names[k] + " " + SkillOf(e, k));
                r.Add(n);
                VisualElement bar = Ui.Bar(0f);
                c.BarValue(bar, () =>
                {
                    double need = GrowthRules.XpNeeded(SkillOf(e, k));
                    return need <= 0 ? 1f : (float)Math.Min(1.0, (k == 0 ? e.XpCook : k == 1 ? e.XpService : e.XpCharm) / need);
                });
                r.Add(bar);
                Label x = Ui.Text("", "tm-xp-val");
                c.Text(x, () => XpText(e, k));
                r.Add(x);
                Tooltip.Add(r, SkillTips[k] + " The bar is the hours of work towards the next level. Grill and fryer train Cook; the counter trains Service and (half as fast) Charm. Ambitious learns 25% faster, Laid-back 15% slower.");
                root.Add(r);
            }
        }

        private static void BuildPersonCard(UiCtx c, Employee e, VisualElement root)
        {
            string id = e.Id;
            if (e.IsRelative)
            {
                CardTop(root, e, "Family. Not going anywhere. Learns new skills but has no mood, stress or days off.");
                root.Add(SetHoursBtn(c, e));
                SkillLines(c, root, e);
                if (TwoPlaces(c.Sim)) root.Add(Small("Your relative comes with you."));
                return;
            }
            if (e.IsTemp)   // step 5.2: no contract, training, rest days, raises or titles
            {
                CardTop(root, e, TempTag + ". " + Ui.Money(e.Wage) + " an hour on the schedule, paid at midnight.");
                root.Add(SetHoursBtn(c, e));
                SkillLines(c, root, e);
                return;
            }
            CardTop(root, e, RoleLine(e));
            root.Add(Ui.Big3(c,
                ("Hours", () => e.SiteId.Length > 0 ? "-" : c.Sim.Staff.Schedule.HoursOf(id) + "/" + Contracts.MaxHours(e)),
                ("Wage/h", () => Ui.Money(e.Wage)),
                ("Morale", () => e.Morale.ToString())));

            // raise request
            VisualElement raise = Ui.Card("card-tip");
            Label rl = Ui.Text("", "t-wrap");
            c.Text(rl, () => "Asks for " + Ui.Money(e.RaiseAsk) + "/h more. " + Plural(e.RaiseDays, "day", "days") + " left to answer; no answer counts as no.");
            raise.Add(rl);
            raise.Add(ConfirmBtn(c, "Accept raise", "Sure?", "primary", () => c.Sim.AcceptRaise(id), null, null, null,
                () => "Pay " + Ui.Money(e.RaiseAsk) + "/h more?"));
            raise.Add(Ui.Btn("Decline", () => c.Sim.DeclineRaise(id), ""));
            c.Visible(raise, () => e.RaiseAsk > 0);
            root.Add(raise);
            root.Add(SetHoursBtn(c, e));

            VisualElement how = Ui.Card("card-sunken");
            Label mood = Ui.Text("", "t-wrap");
            c.Text(mood, () => "Mood: " + MoodText(e));
            MoodColour(c, mood, e);
            how.Add(mood);
            Label stress = Ui.Text("", "t-wrap");
            c.Text(stress, () => "Stress: " + StressText(e) + " (" + Math.Round(e.Stress) + " of 100)");
            StressColour(c, stress, e);
            how.Add(stress);
            Label wk = Ui.Text("", "t-small", "t-soft", "t-wrap");
            c.Text(wk, () => "Last 7 days: " + Math.Round(GrowthRules.WeekHours(e), 1) + " h. In a row: " + e.Streak + " days. Total: " + Math.Round(e.TotalHours) + " h."
                + (e.NoticeDays > 0 ? " Has handed in notice: leaves in " + e.NoticeDays + " days." : ""));
            how.Add(wk);
            Tooltip.Add(how, "Morale goes up with rest days (+4), good days (+2), raises (+10) and promotions (+20). It drops with 8-hour days (-3), night hours (-1 each), busy lines (-4), declined raises (-15) and coworkers leaving (-5). Under 20 they quit. Stress goes up after more than 5 days in a row (+12) and for hours over 40 a week (+0.5 each); a rest day takes off 35. At 100 they burn out and are slower, get orders wrong and must rest 2 days.");
            root.Add(how);

            SkillLines(c, root, e);
            BuildGetsOn(c, root, e);   // step 8.3

            root.Add(Ui.SectionTitle("About"));
            root.Add(Small(e.Personality + ": " + StaffCatalog.PersonalityText(e.Personality)));
            QuirkLine(root, e);

            root.Add(Ui.SectionTitle("Days off"));
            VisualElement off = Ui.Switch(c, "Day off tomorrow", () => e.OffTomorrow, () => c.Sim.SetDayOffTomorrow(id, !e.OffTomorrow));
            c.Enabled(off, () => c.Sim.GrowthBlockReason(id) == null);
            Tooltip.Add(off, "Give them tomorrow off (this once). Someone else covers their hours.");
            root.Add(off);
            root.Add(Small("A rest day by itself after:"));
            string[] labels = { "5 days", "6 days", "I decide" };
            string[] ids = { Balance.Growth.RestFive, Balance.Growth.RestSix, Balance.Growth.RestManual };
            VisualElement seg = Ui.Segmented(c, labels, i => e.RestSetting == ids[i], i => c.Sim.SetRestSetting(id, ids[i]), true);
            Tooltip.Add(seg, "Another person on the team covers the hours (the base schedule in Hours does not change).");
            root.Add(seg);

            if (c.Sim.HrUnlocked)
            {
                BuildTraining(c, root, e);
                BuildContract(c, root, e);
            }
            else root.Add(Small("Training and contract changes start with Chapter 3."));

            // titles
            root.Add(Ui.SectionTitle("Title"));
            Label cur = Ui.Text("", "t-small", "t-soft", "t-wrap");
            c.Text(cur, () => e.Title == "" ? "No title." : GrowthRules.TitleName(e.Title) + " (" + GrowthRules.Title(e.Title).Effect + ")");
            root.Add(cur);
            for (int i = 0; i < GrowthRules.Titles.Length; i++)
            {
                TitleDef td = GrowthRules.Titles[i];
                string tid = td.Id;
                Button b = ConfirmBtn(c, "Make " + td.Name + " (+" + Ui.Money(td.Wage) + "/h)", "Pay " + Ui.Money(td.Wage) + "/h more?", "", () => c.Sim.Promote(id, tid));
                Tooltip.Add(b, td.Needs + ". " + td.Effect);
                root.Add(Ui.Why(c, b, () => c.Sim.PromoteBlockReason(id, tid)));
            }
            Button rem = ConfirmBtn(c, "Remove title", "Sure?", "", () => c.Sim.RemoveTitle(id), null, "Takes the extra wage away and costs morale -10.");
            c.Visible(rem, () => e.Title != "");
            root.Add(rem);

            if (TwoPlaces(c.Sim)) BuildPersonPlace(c, root, e);   // step 5.1

            VisualElement go = Ui.Card("card-sunken");
            go.Add(Ui.Why(c, LetGoBtn(c, e), () => c.Sim.LetGoBlockReason(id)));
            root.Add(go);
        }

        private static void QuirkLine(VisualElement root, Employee e)
        {
            QuirkDef q = StaffCatalog.Quirk(e.Quirk);
            root.Add(Small("Quirk, " + StaffCatalog.QuirkName(e.Quirk) + (q != null ? ": " + q.Description : "")));
        }

        // ------------------------------------------------------------------ Hire

        private static void BuildHire(UiCtx c, VisualElement root)
        {
            Label rep = Ui.Text("", "t-small", "t-soft", "t-wrap");
            c.Text(rep, () => "Rating " + c.Sim.Reputation.ToString("0.0") + " over the last 3 days. Better ratings bring better applicants.");
            root.Add(rep);
            // applicants first when somebody is waiting, job ads first when not
            if (c.Sim.Staff.Applicants.Count > 0)
            {
                BuildApplicants(c, root);
                BuildAds(c, root);
                BuildTemps(c, root);   // step 5.2
            }
            else
            {
                BuildAds(c, root);
                BuildTemps(c, root);
                BuildApplicants(c, root);
            }
        }

        private static void BuildAds(UiCtx c, VisualElement root)
        {
            root.Add(Ui.SectionTitle("Job ads"));
            VisualElement ads = Ui.El("tm-ads");
            for (int i = 0; i < StaffCatalog.Ads.Length; i++)
            {
                AdDef ad = StaffCatalog.Ads[i];
                string id = ad.Id;
                VisualElement card = Ui.Card("tm-ad");
                card.Add(Ui.BoldText(ad.Name, "t-wrap"));
                card.Add(Ui.TitleText(ad.Cost > 0 ? Ui.Money(ad.Cost) : "Free", "tm-price"));
                int dot = ad.Description.IndexOf(". ", StringComparison.Ordinal);
                card.Add(Ui.Text(dot >= 0 ? ad.Description.Substring(dot + 2) : ad.Description, "t-small", "t-soft", "t-wrap"));
                card.Add(Ui.Spacer());
                Button b = ConfirmBtn(c, "Place ad", "Pay " + Ui.Money(ad.Cost) + "?", "", () => c.Sim.RunAd(id), () => ad.Cost > 0, null,
                    () => c.Sim.Staff.PendingAdId == id ? "Running" : "Place ad");
                card.Add(Ui.Why(c, b, () =>
                {
                    string reason = c.Sim.AdBlockReason(id);
                    if (reason == null || c.Sim.Staff.PendingAdId == "" || c.Sim.State.UnlockChapters < ad.UnlockChapters) return reason;
                    return c.Sim.Staff.PendingAdId == id ? "Arrives tomorrow." : "One ad at a time.";   // the note below says the rest
                }));
                ads.Add(card);
            }
            root.Add(ads);
            Label pending = Ui.Note("");
            c.Text(pending, () => c.Sim.Staff.PendingAdId != ""
                ? StaffCatalog.Ad(c.Sim.Staff.PendingAdId).Name + " is running. Applicants arrive tomorrow morning."
                : "One ad at a time. Applicants arrive the next morning and leave after 3 days.");
            root.Add(pending);
        }

        private static void BuildApplicants(UiCtx c, VisualElement root)
        {
            root.Add(Ui.SectionTitle("Applicants"));
            if (TwoPlaces(c.Sim)) root.Add(Ui.Note("New people start where you are: " + c.Sim.HerePlace.Name + "."));
            VisualElement full = Ui.Card("card-warn");
            Label fl = Ui.Text("", "t-wrap");
            c.Text(fl, () => "Team is full (" + c.Sim.TeamMax + "): plan longer hours, buy equipment or move to a bigger venue for more.");
            full.Add(fl);
            c.Visible(full, () => TeamFull(c.Sim));
            root.Add(full);

            DataTable<Employee> t = new DataTable<Employee>("staff.hire") { Empty = "Nobody has applied yet. Place a job ad and they arrive tomorrow.", DetailFirst = c.Sim.Phase != DayPhase.Midnight };
            t.Col(new Column<Employee>("Name")
            {
                SortKey = e => e.Name,
                Cell = (cx, e) => NameCell(cx, e, () => e.Role + ", " + e.Personality)
            });
            for (int i = 0; i < 3; i++) t.Col(SkillCol(i, i == 1 ? 70 : 60, SkillTips[i]));
            t.Col(new Column<Employee>("Wage/h", 100)
            {
                Right = true,
                DescFirst = true,
                SortKey = e => e.Wage,
                Text = e => Ui.Money(e.Wage + Contracts.WageExtra(HireAs(c.Sim))),
                Sub = e => Ui.Money((e.Wage + Contracts.WageExtra(HireAs(c.Sim))) * Contracts.MaxHoursOf(HireAs(c.Sim))) + " for " + Contracts.MaxHoursOf(HireAs(c.Sim)) + "h",
                Tip = "What they cost per hour on the schedule, and for their longest day."
            });
            t.Col(new Column<Employee>("Leaves in", 80)
            {
                Right = true,
                SortKey = e => e.DaysLeft,
                Text = e => Plural(e.DaysLeft, "day", "days"),
                Tip = "Days before this applicant finds another job and leaves."
            });
            t.Col(new Column<Employee>("", 112)
            {
                Right = true,
                Cell = (cx, e) =>
                {
                    string id = e.Id;
                    Button b = ConfirmBtn(cx, "Remove", "Sure?", "", () => c.Sim.DismissApplicant(id), null, "Take them off the list. They do not come back.");
                    b.AddToClassList("btn-small");
                    b.style.marginLeft = 12;   // clear of "3 days"
                    return b;
                }
            });
            t.Detail(e => e.Id, BuildApplicantCard);
            t.RowTip = e => e.Personality + ": " + StaffCatalog.PersonalityText(e.Personality);
            root.Add(t.Build(c, () => c.Sim.Staff.Applicants));
            if (c.Sim.Staff.Applicants.Count > 1)
            {
                Button all = ConfirmBtn(c, "Remove all", "Sure?", "", () =>
                {
                    foreach (Employee a in c.Sim.Staff.Applicants.ToArray()) c.Sim.DismissApplicant(a.Id);
                }, null, "Take every applicant off the list. They do not come back.");
                all.style.alignSelf = Align.FlexEnd;
                root.Add(all);
            }
        }

        private static void BuildApplicantCard(UiCtx c, Employee e, VisualElement root)
        {
            string id = e.Id;
            CardTop(root, e, e.Role + ", " + e.Personality + ". " + StaffCatalog.PersonalityText(e.Personality));
            root.Add(Ui.Big3(c, ("Cook", () => e.Cook.ToString()), ("Service", () => e.Service.ToString()), ("Charm", () => e.Charm.ToString())));
            root.Add(Ui.Big3(c,
                ("Wage/h", () => Ui.Money(e.Wage + Contracts.WageExtra(HireAs(c.Sim)))),
                ("Full day", () => Ui.Money((e.Wage + Contracts.WageExtra(HireAs(c.Sim))) * Contracts.MaxHoursOf(HireAs(c.Sim)))),
                ("Leaves in", () => e.DaysLeft + "d")));
            QuirkLine(root, e);
            root.Add(Ui.SectionTitle("Hire as"));
            VisualElement hireAs = Ui.Segmented(c, ContractShort, i => HireAs(c.Sim) == Contracts.All[i], i => _hireAs = Contracts.All[i], true);
            c.Enabled(hireAs, () => c.Sim.HrUnlocked);
            root.Add(hireAs);
            Label note = Ui.Text("", "t-small", "t-soft", "t-wrap");
            c.Text(note, () => !c.Sim.HrUnlocked ? Simulation.HrLockedText + ": until then everybody is full-time." : ContractHelp(HireAs(c.Sim)));
            root.Add(note);
            Button hire = ConfirmBtn(c, "Hire", "Sure?", "primary", () => c.Sim.Hire(id, HireAs(c.Sim)), null, null, null,
                () => "Hire for " + Ui.Money(e.Wage + Contracts.WageExtra(HireAs(c.Sim))) + "/h?");
            root.Add(Ui.Why(c, hire, () => c.Sim.HireBlockReason(id, HireAs(c.Sim))));
            root.Add(ConfirmBtn(c, "Remove from list", "Sure?", "", () => c.Sim.DismissApplicant(id), null, "They do not come back."));
        }

        private const string TempTag = "Temp, today only";   // step 5.2

        /// <summary>Step 5.2: book or cancel a cook or server for tomorrow.</summary>
        private static void BuildTemps(UiCtx c, VisualElement root)
        {
            root.Add(Ui.SectionTitle("Temp for a day"));
            if (!c.Sim.AgencyUnlocked)
            {
                VisualElement locked = Ui.Card("card-sunken");
                locked.Add(Ui.Chip("Chapter " + Balance.Agency.UnlockChapters, "lock"));
                locked.Add(Ui.Text("Finish Chapter " + Balance.Agency.UnlockChapters + " to borrow a cook or a server from the agency for one day.", "t-small", "t-soft", "t-wrap"));
                root.Add(locked);
                return;
            }
            Label need = Ui.Text("", "t-warn", "t-wrap");
            c.Text(need, () => c.Sim.TempSuggestion());
            c.Visible(need, () => c.Sim.TempSuggestion().Length > 0);
            VisualElement card = Ui.Card();
            card.Add(need);
            card.Add(Ui.Text("One extra pair of hands for tomorrow. Paid by the hour at midnight; cancelling before then is free.", "t-small", "t-soft", "t-wrap"));
            card.Add(TempRow(c, Simulation.CookTemp, "Cook", "Cooking " + Balance.Agency.TempSkill));
            card.Add(TempRow(c, Simulation.ServerTemp, "Server", "Service " + Balance.Agency.TempSkill));
            Label count = Ui.Note("");
            c.Text(count, () => c.Sim.TempsBookedTotal + " of " + Balance.Agency.TempMax + " booked for tomorrow.");
            card.Add(count);
            root.Add(card);
        }

        private static VisualElement TempRow(UiCtx c, string role, string name, string skill)
        {
            VisualElement row = Ui.Row();
            row.style.marginTop = 4;
            VisualElement who = Ui.Col();
            who.Add(Ui.BoldText(name));
            Label info = Ui.Text("", "t-small", "t-soft");
            c.Text(info, () => skill + ", other skills " + Balance.Agency.TempOtherSkill + ". " + Ui.Money(c.Sim.TempPrice(role)) + " for " + Balance.Agency.TempHours + " hours.");
            who.Add(info);
            who.style.flexShrink = 1;
            row.Add(who);
            row.Add(Ui.Spacer());
            Label booked = Ui.Text("", "t-good");
            booked.style.marginRight = 8;
            c.Text(booked, () => c.Sim.TempsBooked(role) > 0 ? c.Sim.TempsBooked(role) + " booked" : "");
            row.Add(booked);
            row.Add(ReasonBtn(c, "Book", () => c.Sim.BookTemp(role), () => c.Sim.TempBlockReason(role), "warm", "Book a " + name.ToLowerInvariant() + " for tomorrow."));
            Button cancel = Ui.Btn("Cancel", () => c.Sim.CancelTemp(role), "");
            c.Visible(cancel, () => c.Sim.TempsBooked(role) > 0);
            Tooltip.Add(cancel, "Free before midnight.");
            row.Add(cancel);
            VisualElement col = Ui.Col();
            col.Add(row);
            Label why = Ui.Text("", "why", "t-wrap");
            c.Text(why, () => c.Sim.TempBlockReason(role) ?? "");
            c.Visible(why, () => c.Sim.TempBlockReason(role) != null);
            col.Add(why);
            return col;
        }

        private static void BuildStaffLines(UiCtx c, VisualElement root)
        {
            DayReport r = c.Sim.LastReport;
            if (r == null || r.StaffLines.Count == 0) return;
            VisualElement card = Ui.Card();
            card.Add(Ui.BoldText("Team news", "t-big"));
            for (int i = 0; i < r.StaffLines.Count; i++) card.Add(Ui.Text(r.StaffLines[i], "t-wrap"));
            root.Add(card);
        }

        private static void BuildTeamAndHire(UiCtx c, VisualElement root)
        {
            if (c.Sim.Phase == DayPhase.Midnight) BuildStaffLines(c, root);
            BuildTeam(c, root);
            root.Add(Ui.SectionTitle("Hire"));
            BuildHire(c, root);
        }
    }
}
