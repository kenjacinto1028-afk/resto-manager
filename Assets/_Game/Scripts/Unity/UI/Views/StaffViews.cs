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
        private static string _selStaff = "";   // the person whose card is open (step 2.1)
        private static string _hireAs = Contracts.Full;   // the "Hire as" choice (step 3.5)

        private static string HireAs(Simulation sim) { return sim.HrUnlocked ? _hireAs : Contracts.Full; }

        /// <summary>No room for the picked contract type.</summary>
        private static bool TeamFull(Simulation sim) { return sim.TeamCount + Contracts.PlaceOf(HireAs(sim)) > sim.TeamMax + 1e-9; }

        /// <summary>Show this person's card on the Team tab (Needs you, Find anything).</summary>
        public static void PickStaff(string id) { _placeFilter = ""; _selStaff = id; }

        private static string SigTeam()
        {
            StringBuilder sb = new StringBuilder();
            System.Collections.Generic.List<Employee> p = Sim.Staff.People;
            for (int i = 0; i < p.Count; i++) sb.Append(p[i].Id).Append(',');
            sb.Append('|').Append(_selStaff);
            SigPeoplePlaces(sb);   // step 5.1
            return sb.ToString();
        }

        private static string SigHire()
        {
            Simulation sim = Sim;
            StringBuilder sb = new StringBuilder();
            System.Collections.Generic.List<Employee> a = sim.Staff.Applicants;
            for (int i = 0; i < a.Count; i++) sb.Append(a[i].Id).Append(',');
            sb.Append('|').Append(sim.Staff.PendingAdId).Append('|').Append(TeamFull(sim)).Append(sim.HrUnlocked).Append(sim.City.Here).Append(sim.SiteCount);
            sb.Append(sim.AgencyUnlocked);   // step 5.2
            return sb.ToString();
        }

        private static string SigTeamAndHire() { return SigTeam() + "#" + SigHire(); }

        private static string StatusText(Simulation sim, Employee e)
        {
            if (e.SiteId.Length > 0) return "At " + Catalog.PlaceName(e.SiteId);   // step 5.1
            int hour = Mathf.Min(23, (int)Math.Floor(sim.Clock.Hour));
            if (sim.Phase == DayPhase.Open && sim.Staff.IsOnDuty(e, hour, sim.HasFryer)) return e.Tired ? "On duty, tired" : "On duty";
            return "Off";
        }

        private static Column<Employee> SkillCol(string title, float width, Func<Employee, int> get, string tip)
        {
            return new Column<Employee>(title, width) { Right = true, DescFirst = true, SortKey = e => get(e), Text = e => get(e).ToString(), Tip = tip };
        }

        private static string XpText(Employee e, int skill)
        {
            int lvl = skill == 0 ? e.Cook : skill == 1 ? e.Service : e.Charm;
            double xp = skill == 0 ? e.XpCook : skill == 1 ? e.XpService : e.XpCharm;
            double need = GrowthRules.XpNeeded(lvl);
            return need <= 0 ? "max level" : Math.Floor(xp) + " / " + need + " h";
        }

        /// <summary>A skill number with a thin XP bar under it (step 2.1).</summary>
        private static Column<Employee> SkillXpCol(string title, float width, int skill, string tip)
        {
            return new Column<Employee>(title, width)
            {
                Right = true,
                DescFirst = true,
                SortKey = e => skill == 0 ? e.Cook : skill == 1 ? e.Service : e.Charm,
                Tip = tip + " The bar is the progress to the next level.",
                Cell = (cx, e) =>
                {
                    VisualElement col = Ui.Col();
                    Label l = Ui.Text("", "t-right");
                    cx.Text(l, () => (skill == 0 ? e.Cook : skill == 1 ? e.Service : e.Charm).ToString());
                    col.Add(l);
                    VisualElement bar = Ui.Bar(0f);
                    cx.BarValue(bar, () =>
                    {
                        int lvl = skill == 0 ? e.Cook : skill == 1 ? e.Service : e.Charm;
                        double xp = skill == 0 ? e.XpCook : skill == 1 ? e.XpService : e.XpCharm;
                        double need = GrowthRules.XpNeeded(lvl);
                        return need <= 0 ? 1f : (float)Math.Min(1.0, xp / need);
                    });
                    col.Add(bar);
                    Tooltip.Add(col, () => "XP " + XpText(e, skill));
                    return col;
                }
            };
        }

        private static string BadgeText(Employee e)
        {
            if (e.IsRelative || e.IsTemp) return "";
            string b = "";
            if (e.NoticeDays > 0) b += " | Notice: " + e.NoticeDays + "d";
            if (e.RaiseAsk > 0) b += " | Asks for a raise";
            if (e.RestToday == 2) b += " | Sick today";
            else if (e.InTraining) b += " | At training";
            else if (e.Resting) b += " | Resting today";
            if (e.OffTomorrow) b += " | Day off tomorrow";
            if (e.TrainSkill != "" && !e.InTraining) b += " | Training tomorrow";
            return b;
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
            bool two = TwoPlaces(c.Sim);
            if (two)
            {
                root.Add(PlaceFilterBar(c));
                root.Add(Ui.Note("Click a person to open their card and move them to another restaurant."));
            }
            DataTable<Employee> t = new DataTable<Employee>("staff.team") { Empty = "Nobody on the team yet." };
            t.Search = e => e.Name;
            t.Col(new Column<Employee>("Name") { Grow = 1.3f, BoldText = true, SortKey = e => e.Name, Text = e => e.Name, Sub = e => e.IsTemp ? TempTag : e.Role + (e.IsRelative ? "" : ", " + Contracts.Name(e.Contract)) + BadgeText(e) });
            t.Col(SkillXpCol("Cook", 50, 0, "Cooking sets grill speed (1 to 5)."));
            t.Col(SkillXpCol("Service", 62, 1, "Service sets how fast orders are taken and handed over (1 to 5)."));
            t.Col(SkillXpCol("Charm", 54, 2, "Charm lifts guest ratings (1 to 5)."));
            t.Col(new Column<Employee>("Mood", 84)
            {
                SortKey = e => e.IsRelative || e.IsTemp ? 50 : e.Morale,
                DescFirst = true,
                Text = e => e.IsRelative || e.IsTemp ? "" : GrowthRules.MoodFace(GrowthRules.MoodOf(e)) + " " + GrowthRules.MoodName(GrowthRules.MoodOf(e)),
                Tip = "Morale: Happy (80+) works 5% faster, Unhappy (under 40) 10% slower and may call in sick. Hover a row for the number."
            });
            t.Col(new Column<Employee>("Stress", 78)
            {
                SortKey = e => e.Stress,
                DescFirst = true,
                Cell = (cx, e) =>
                {
                    Label l = Ui.Text("", "t-small");
                    if (e.IsRelative || e.IsTemp) return l;
                    cx.Text(l, () => GrowthRules.BandName(GrowthRules.BandOf(e)));
                    cx.Class(l, "t-good", () => GrowthRules.BandOf(e) == StressBand.Fresh);
                    cx.Class(l, "t-warn", () => GrowthRules.BandOf(e) == StressBand.Strained);
                    cx.Class(l, "t-orange", () => GrowthRules.BandOf(e) == StressBand.Stressed);
                    cx.Class(l, "t-bad", () => GrowthRules.BandOf(e) == StressBand.BurnedOut);
                    Tooltip.Add(l, () => "Stress " + Math.Round(e.Stress) + " of 100. Burned out people are slower, get orders wrong and must rest 2 days.");
                    return l;
                }
            });
            t.Col(new Column<Employee>("Title", 78)
            {
                SortKey = e => e.Title,
                Text = e => GrowthRules.TitleName(e.Title)
            });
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
                Text = e => e.SiteId.Length > 0 ? "-" : c.Sim.Staff.Schedule.HoursOf(e.Id) + "/" + Contracts.MaxHours(e),
                Tip = "Hours on today's schedule out of the most one person can work in a day."
            });
            if (two) t.Col(PlaceCol(c, 100));   // step 5.1: takes the Status column's room
            else t.Col(new Column<Employee>("Status", 92)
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
                    if (e.IsTemp)   // step 5.2: paid at midnight, then gone
                    {
                        Label temp = Ui.Text("Temp", "t-faint", "t-small");
                        Tooltip.Add(temp, "Here for today only. Paid by the hour at midnight, then gone.");
                        return temp;
                    }
                    Button b = LetGoBtn(cx, e);
                    return b;
                }
            });
            t.RowClick = e => { _selStaff = e.Id; UiRoot.MarkDirty(); };
            t.RowTip = e => e.IsTemp ? TempTag + ". Click for the card." : e.IsRelative ? "Click for the card." : "Morale " + e.Morale + ", stress " + Math.Round(e.Stress) + ". Click for the card.";
            root.Add(t.Build(c, () => PeopleShown(c.Sim)));

            Employee sel = c.Sim.Staff.Find(_selStaff);
            if (sel != null) BuildPersonCard(c, root, sel);
            else root.Add(Ui.Note("Click a person in the table to open their card: skills and XP, morale, stress, rest days, raises and titles."));

            Label limit = Ui.Note("");
            c.Text(limit, () =>
            {
                Simulation sim = c.Sim;
                return "Cooking sets grill speed, Service sets order speed, Charm lifts ratings. Team limit: 1 person per piece of equipment per shift ("
                    + sim.StationCount + " stations x " + sim.Shifts + " shift" + (sim.Shifts > 1 ? "s" : "") + " for your planned " + sim.PlannedHours.ToString("0.#")
                    + " open hours), plus one relief place so a day off does not leave a hole. Part-timers take half a place. Shortening your hours never fires anyone; you just cannot hire until you are under the limit. Put people on the schedule in Hours."
                    + (TwoPlaces(sim) ? " Each restaurant has its own limit: people at your other places do not count here." : "");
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
                bool locked = c.Sim.State.UnlockChapters < ad.UnlockChapters;   // step 5.2
                Button b = ReasonBtn(c, ad.Name + (ad.Cost > 0 ? " " + Ui.Money(ad.Cost) : " (free)") + (locked ? " \u00B7 Chapter " + ad.UnlockChapters : ""), () => c.Sim.RunAd(id), () => c.Sim.AdBlockReason(id), "warm",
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

            BuildTemps(c, root);   // step 5.2

            root.Add(Ui.SectionTitle("Applicants"));
            if (TwoPlaces(c.Sim)) root.Add(Ui.Note("New people start where you are: " + c.Sim.HerePlace.Name + "."));
            string[] typeNames = new string[Contracts.All.Length];
            for (int i = 0; i < typeNames.Length; i++) typeNames[i] = Contracts.Name(Contracts.All[i]);
            VisualElement hireAs = Ui.Segmented(c, typeNames, i => HireAs(c.Sim) == Contracts.All[i], i => _hireAs = Contracts.All[i], true);
            c.Enabled(hireAs, () => c.Sim.HrUnlocked);
            root.Add(LabeledRow("Hire as", hireAs));
            Label hireNote = Ui.Note("");
            c.Text(hireNote, () => !c.Sim.HrUnlocked ? Simulation.HrLockedText + ": until then everybody is full-time." : ContractHelp(HireAs(c.Sim)));
            root.Add(hireNote);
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
            t.Col(new Column<Employee>("Wage/h", 96)
            {
                Right = true,
                DescFirst = true,
                SortKey = e => e.Wage,
                Text = e => Ui.Money(e.Wage + Contracts.WageExtra(HireAs(c.Sim))),
                Sub = e => Ui.Money((e.Wage + Contracts.WageExtra(HireAs(c.Sim))) * Contracts.MaxHoursOf(HireAs(c.Sim))) + " for " + Contracts.MaxHoursOf(HireAs(c.Sim)) + "h",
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
                    Button b = ReasonBtn(cx, "Hire", () => cx.Sim.Hire(e.Id, HireAs(cx.Sim)), () => cx.Sim.HireBlockReason(e.Id, HireAs(cx.Sim)), "warm", "Hire this person for your team.");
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
            c.Visible(full, () => TeamFull(c.Sim));
            root.Add(full);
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
            return row;
        }

        private static void BuildPersonCard(UiCtx c, VisualElement root, Employee e)
        {
            string id = e.Id;
            VisualElement card = Ui.Card();
            card.style.marginTop = 6;
            VisualElement head = Ui.Row();
            head.Add(Ui.BoldText(e.Name, "t-big"));
            head.Add(Ui.Spacer());
            head.Add(Ui.Btn("Close", () => { _selStaff = ""; }, ""));
            card.Add(head);
            card.Add(Ui.Text(e.Role + ", " + e.Personality + ". " + StaffCatalog.PersonalityText(e.Personality), "t-soft", "t-wrap"));
            if (e.IsRelative)
            {
                card.Add(Ui.Text("Family. Not going anywhere. Learns new skills but has no mood, stress or days off.", "t-wrap"));
                Label xr = Ui.Text("", "t-small");
                c.Text(xr, () => "Cook " + e.Cook + " (" + XpText(e, 0) + "), Service " + e.Service + " (" + XpText(e, 1) + "), Charm " + e.Charm + " (" + XpText(e, 2) + ")");
                card.Add(xr);
                if (TwoPlaces(c.Sim)) card.Add(Small("Your relative comes with you."));
                root.Add(card);
                return;
            }
            if (e.IsTemp)   // step 5.2: no contract, training, rest days, raises or titles
            {
                card.Add(Ui.Text(TempTag + ". Cook " + e.Cook + ", Service " + e.Service + ", Charm " + e.Charm + ".", "t-wrap"));
                card.Add(Ui.Text(Ui.Money(e.Wage) + " an hour on the schedule, paid at midnight. Change their hours in Team, Hours.", "t-small", "t-soft", "t-wrap"));
                root.Add(card);
                return;
            }
            Label con = Ui.Text("", "t-wrap");
            c.Text(con, () => Contracts.Name(e.Contract) + " contract"
                + (c.Sim.HrUnlocked ? ", " + DaysLeftText(e) + (e.Renew ? ", renews by itself." : ", ends then.") : "."));
            Tooltip.Add(con, "Contracts are changed in the HR tab (from Chapter 3).");
            card.Add(con);
            Label xp = Ui.Text("", "t-small", "t-wrap");
            c.Text(xp, () => "Cook " + e.Cook + " (" + XpText(e, 0) + ")   Service " + e.Service + " (" + XpText(e, 1) + ")   Charm " + e.Charm + " (" + XpText(e, 2) + ")");
            Tooltip.Add(xp, "Hours of work towards the next level. Grill and fryer train Cook; the counter trains Service and (half as fast) Charm. Ambitious learns 25% faster, Laid-back 15% slower.");
            card.Add(xp);
            Label mood = Ui.Text("", "t-wrap");
            c.Text(mood, () => "Morale " + e.Morale + " " + GrowthRules.MoodFace(GrowthRules.MoodOf(e)) + " " + GrowthRules.MoodName(GrowthRules.MoodOf(e))
                + "   Stress " + Math.Round(e.Stress) + " (" + GrowthRules.BandName(GrowthRules.BandOf(e)) + ")");
            Tooltip.Add(mood, "Morale goes up with rest days (+4), good days (+2), raises (+10) and promotions (+20). It drops with 8-hour days (-3), night hours (-1 each), busy lines (-4), declined raises (-15) and coworkers leaving (-5). Under 20 they quit. Stress goes up after more than 5 days in a row (+12) and for hours over 40 a week (+0.5 each); a rest day takes off 35. At 100 they burn out.");
            card.Add(mood);
            Label wk = Ui.Text("", "t-small", "t-soft");
            c.Text(wk, () => "Last 7 days: " + Math.Round(GrowthRules.WeekHours(e), 1) + " h. In a row: " + e.Streak + " days. Total: " + Math.Round(e.TotalHours) + " h."
                + (e.NoticeDays > 0 ? " Has handed in notice: leaves in " + e.NoticeDays + " days." : ""));
            card.Add(wk);

            if (TwoPlaces(c.Sim)) BuildPersonPlace(c, card, e);   // step 5.1

            // rest setting and day off
            string[] labels = { "After 5 days", "After 6 days", "Only when I say" };
            string[] ids = { Balance.Growth.RestFive, Balance.Growth.RestSix, Balance.Growth.RestManual };
            VisualElement seg = Ui.Segmented(c, labels, i => e.RestSetting == ids[i], i => c.Sim.SetRestSetting(id, ids[i]), true);
            card.Add(LabeledRow("Day off", seg, "When this person gets a day off by themselves. Another person on the team covers the hours (the base schedule in Hours does not change)."));
            Button off = Ui.Btn("", () => c.Sim.SetDayOffTomorrow(id, !e.OffTomorrow), "");
            c.BtnText(off, () => e.OffTomorrow ? "Day off tomorrow: yes" : "Day off tomorrow: no");
            c.Class(off, "btn-on", () => e.OffTomorrow);
            c.Enabled(off, () => c.Sim.GrowthBlockReason(id) == null);
            Tooltip.Add(off, "Give them tomorrow off (this once). Someone else covers their hours.");
            card.Add(off);

            // raise request
            VisualElement raise = Ui.Card("card-tip");
            raise.style.marginTop = 4;
            Label rl = Ui.Text("", "t-wrap");
            c.Text(rl, () => e.Name + " asks for a raise of " + Ui.Money(e.RaiseAsk) + "/h (" + e.RaiseDays + " days left; ignoring it counts as no).");
            raise.Add(rl);
            VisualElement rb = Ui.Row();
            rb.Add(Ui.Btn("Accept", () => c.Sim.AcceptRaise(id), "warm"));
            rb.Add(Ui.Btn("Decline", () => c.Sim.DeclineRaise(id), ""));
            raise.Add(rb);
            c.Visible(raise, () => e.RaiseAsk > 0);
            card.Add(raise);

            // titles
            card.Add(Ui.SectionTitle("Title"));
            Label cur = Ui.Text("", "t-soft");
            c.Text(cur, () => e.Title == "" ? "No title." : GrowthRules.TitleName(e.Title) + " (" + GrowthRules.Title(e.Title).Effect + ")");
            card.Add(cur);
            VisualElement pb = Ui.Row("wrap");
            for (int i = 0; i < GrowthRules.Titles.Length; i++)
            {
                TitleDef td = GrowthRules.Titles[i];
                string tid = td.Id;
                Button b = ReasonBtn(c, "Make " + td.Name + " (+" + Ui.Money(td.Wage) + "/h)", () => c.Sim.Promote(id, tid), () => c.Sim.PromoteBlockReason(id, tid), "warm", td.Needs + ". " + td.Effect);
                b.style.marginLeft = 0;
                pb.Add(b);
            }
            Button rem = ConfirmBtn(c, "Remove title", "Sure?", "", () => c.Sim.RemoveTitle(id), null, "Takes the extra wage away and costs morale -10.");
            c.Enabled(rem, () => e.Title != "");
            pb.Add(rem);
            card.Add(pb);
            root.Add(card);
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
