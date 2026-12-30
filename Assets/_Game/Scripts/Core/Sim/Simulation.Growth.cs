using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// Step 2.1 staff growth (docs/specs/2.1-staff-growth.md): skill XP while people work, raise requests,
    /// rest days, sick days and cover, morale, stress and burnout, promotions. The numbers live in
    /// <see cref="Balance.Growth"/>; the per-person state lives on <see cref="Employee"/>.
    /// </summary>
    public sealed partial class Simulation
    {
        // ---------- XP while working (called from Tick, same minutes as the wages) ----------

        private void TickGrowth(int hour, double minutes)
        {
            Roster st = State.Staff;
            List<Employee> duty = st.OnDuty(hour, HasFryer);
            if (duty.Count == 0) return;
            bool busy = QueueList.Count >= Balance.Growth.BusyLineLength;
            for (int i = 0; i < duty.Count; i++)
            {
                Employee e = duty[i];
                e.WorkedMinutes += minutes;
                if (hour < Balance.Staff.NightEndHour) e.NightMinutes += minutes;
                if (busy) e.BusyMinutes += minutes;
                if (e.IsTemp) continue;   // step 5.2: no XP
                double hrs = minutes / 60.0 * GrowthRules.PersonalityXp(e.Personality);
                if (Stations.IsServiceStation(st.Today.StationOf(e.Id, hour)))   // step 3.4: counters and waiters train Service
                {
                    GainXp(e, 1, hrs * Balance.Growth.XpPerHour);
                    GainXp(e, 2, hrs * Balance.Growth.CharmXpPerHour);
                }
                else GainXp(e, 0, hrs * Balance.Growth.XpPerHour);
            }
        }

        /// <summary>skill: 0 Cook, 1 Service, 2 Charm.</summary>
        private void GainXp(Employee e, int skill, double amount)
        {
            int level = skill == 0 ? e.Cook : skill == 1 ? e.Service : e.Charm;
            if (level >= Balance.Staff.SkillMax) return;
            if (e.Id == "milo") amount *= Balance.Stories.MiloLearn;   // step 8.2
            double xp = (skill == 0 ? e.XpCook : skill == 1 ? e.XpService : e.XpCharm) + amount;
            if (xp < GrowthRules.XpNeeded(level) - 1e-9)
            {
                if (skill == 0) e.XpCook = xp; else if (skill == 1) e.XpService = xp; else e.XpCharm = xp;
                return;
            }
            level++;
            string text;
            if (skill == 0) { e.Cook = level; e.XpCook = 0; text = e.Name + " got better at cooking (Cook " + level + ")."; }
            else if (skill == 1) { e.Service = level; e.XpService = 0; text = e.Name + " got better at serving (Service " + level + ")."; }
            else { e.Charm = level; e.XpCharm = 0; text = e.Name + " got friendlier with guests (Charm " + level + ")."; }
            Stats.LevelUps++;
            Stats.StaffLines.Add(text);
            Events.RaiseNotice(text);
            if (!e.IsRelative) e.LevelsPending++;
        }

        // ---------- the morning: who rests today ----------

        /// <summary>
        /// Decide who rests today (called when a new day starts, before the clock is set up so the open and close
        /// times see today's grid). Own switch, burnout and sick days are never pushed back; a day off from the
        /// rest setting is pushed back a day when someone else already rests (at most 2 days).
        /// </summary>
        internal void GrowthMorning()
        {
            Roster st = State.Staff;
            for (int i = 0; i < st.People.Count; i++) st.People[i].RestToday = 0;
            for (int i = 0; i < st.People.Count; i++)
            {
                Employee e = st.People[i];
                if ((e.AtStand || e.OnTruck) && e.TrainSkill != "") RefundTraining(e);   // step 3.5: sent to the stand after booking
                if (!Rules.StaffMood) CalmDown(e);   // step 7.2
                if (State.Trips.Away(e.Id, State.Day)) { e.RestToday = 6; continue; }   // step 11.3: on a trip (no sick roll)
                if (e.WeekendsOnly && !Demand.IsWeekend(State.Day)) { e.RestToday = 5; continue; }   // step 8.2
                if (e.IsRelative || e.IsTemp || e.AtStand || e.OnTruck) continue;   // step 3.2: the people at the stand work there every day
                if (e.TrainSkill != "" && e.ForcedRest == 0) { e.RestToday = 4; continue; }   // step 3.5: a booked training day (no sick roll)
                if (e.TrainSkill != "") RefundTraining(e);   // burned out: the booking is off
                if (e.ForcedRest > 0) e.RestToday = 3;
                else if (e.OffTomorrow) e.RestToday = 1;
                else if (Rules.StaffMood && GrowthRules.MoodOf(e) == Mood.Unhappy && Rng.Chance(Balance.Growth.SickChance))
                {
                    e.RestToday = 2;
                    Events.RaiseNotice(e.Name + " called in sick.");
                }
            }
            for (int i = 0; i < st.People.Count; i++)
            {
                Employee e = st.People[i];
                if (e.IsRelative || e.AtStand || e.OnTruck || e.RestToday != 0) continue;
                int after = GrowthRules.RestAfter(e.RestSetting);
                if (after <= 0 || e.Streak < after) continue;
                if (State.Truck.BookingOn(State.Day) != null && State.Truck.Crew.Contains(e.Id)) continue;   // whole-story check: the truck is booked today, so the day off waits a day
                if (e.Streak < after + Balance.Growth.MaxPushDays && SomeoneElseRests(e)) continue;
                e.RestToday = 1;
            }
            for (int i = 0; i < st.People.Count; i++) st.People[i].OffTomorrow = false;
            st.MarkTodayDirty();
        }

        private bool SomeoneElseRests(Employee me)
        {
            List<Employee> p = State.Staff.People;
            for (int i = 0; i < p.Count; i++) if (p[i] != me && p[i].Resting && p[i].RestToday != 5 && p[i].RestToday != 6 && p[i].SiteId == me.SiteId) return true;   // step 5.1: only the same place
            return false;
        }

        /// <summary>The first lines of the day report: who is sick or burned out today (also right after loading a saved morning).</summary>
        private void GrowthDayLines()
        {
            List<Employee> p = State.Staff.People;
            for (int i = 0; i < p.Count; i++)
            {
                if (p[i].RestToday == 2) Stats.StaffLines.Add(p[i].Name + " called in sick today.");
                else if (p[i].RestToday == 3) Stats.StaffLines.Add(p[i].Name + " is resting today (burned out).");
                else if (p[i].RestToday == 4) Stats.StaffLines.Add(p[i].Name + " is at training today.");   // step 3.5
                else if (p[i].RestToday == 6) Stats.StaffLines.Add(p[i].Name + " is away on a trip.");   // step 11.3
            }
        }

        // ---------- midnight ----------

        internal void GrowthMidnight()
        {
            Roster st = State.Staff;
            Employee[] people = st.People.ToArray();
            for (int i = 0; i < people.Length; i++)
            {
                Employee e = people[i];
                if (e.IsRelative) continue;
                double hours = e.WorkedMinutes / 60.0;
                bool worked = e.WorkedMinutes >= 1.0;
                bool training = e.InTraining;   // step 3.5: not a rest day; streak and stress stay as they are
                bool away = e.RestToday == 6;   // step 11.3: like training, not a day off
                bool rested = e.Resting && !training && !away && e.RestToday != 5;
                bool forced = e.RestToday == 3;

                // morale
                int d = 0;
                if (e.WorkedMinutes >= Balance.Growth.FullDayHours * 60.0 - 0.5) d += Balance.Growth.MoraleFullDay;
                if (worked && e.Stress >= Balance.Growth.StressStressedFrom) d += Balance.Growth.MoraleStressedDay;
                if (e.Quirk != StaffCatalog.QuirkNightOwl && !Contracts.OnNights(e)) d += Balance.Growth.MoraleNightHour * (int)Math.Round(e.NightMinutes / 60.0);
                double dayRating = e.SiteId.Length > 0 ? e.SiteRating : Stats.Ratings.Count > 0 ? Stats.AverageRating : 0.0;   // step 5.1: the place they worked in
                if (worked && dayRating >= Balance.Growth.GoodDayRating - 1e-9) d += Balance.Growth.MoraleGoodDay;
                if (rested)
                {
                    d += Balance.Growth.MoraleRestDay;
                    if (e.Streak >= Balance.Growth.RestAfterFive) d += Balance.Growth.MoraleFirstRestBonus;
                }
                if (e.Morale < Balance.Growth.MoraleSettleBelow) d += Balance.Growth.MoraleSettleGain;
                if (hours >= Balance.Growth.BusyMinHours && e.BusyMinutes >= Balance.Growth.BusyShare * e.WorkedMinutes) d += Balance.Growth.MoraleBusyLine;
                if (training) d += Balance.Hr.MoraleTraining;
                if (Rules.StaffMood) e.Morale = Math.Max(0, Math.Min(Balance.Growth.MoraleMax, e.Morale + d));

                // days in a row, hours of the week
                if (worked) e.Streak++; else if (!training && !away) e.Streak = 0;
                e.Hours7.Add(worked ? hours : 0.0);
                while (e.Hours7.Count > 7) e.Hours7.RemoveAt(0);
                e.TotalHours += hours;

                // stress and burnout
                if (worked)
                {
                    if (e.Streak > Balance.Growth.StreakLimit) e.Stress += Balance.Growth.StressLongStreak;
                    double over = GrowthRules.WeekHours(e) - Balance.Growth.WeekHoursLimit;
                    if (over > 0) e.Stress += over * Balance.Growth.StressPerHourOver;
                }
                else if (rested && !forced) e.Stress += Balance.Growth.StressRest;
                e.Stress = Math.Max(0, Math.Min(Balance.Growth.StressMax, e.Stress));
                if (!Rules.StaffMood) CalmDown(e);   // step 7.2: no burnout, raise requests or notice
                if (forced)
                {
                    e.ForcedRest = Math.Max(0, e.ForcedRest - 1);
                    if (e.ForcedRest == 0) e.Stress = Balance.Growth.StressAfterBurnout;
                }
                else if (e.Stress >= Balance.Growth.StressMax - 1e-9 && e.ForcedRest == 0 && Rules.StaffMood)
                {
                    e.ForcedRest = Balance.Growth.ForcedRestDays;
                    ChangeMorale(e, Balance.Growth.MoraleBurnedOut);
                    Stats.StaffLines.Add(e.Name + " is burned out and needs " + Balance.Growth.ForcedRestDays + " days off.");
                }

                // raise requests
                if (e.RaiseAsk > 0)
                {
                    e.RaiseDays--;
                    if (e.RaiseDays <= 0)
                    {
                        e.RaiseAsk = 0; e.RaiseDays = 0;
                        ChangeMorale(e, Balance.Growth.MoraleRaiseDeclined);
                        Stats.StaffLines.Add(e.Name + " got no answer about the raise (counts as declined).");
                    }
                }
                if (e.LevelsPending > 0 && !State.Trips.Calm.ContainsKey(e.Id))   // step 11.3: no raise talk for a week after a recipe trip (it waits)
                {
                    bool fresh = e.RaiseAsk <= 0;
                    e.RaiseAsk += Balance.Growth.RaisePerLevel * e.LevelsPending;
                    if (fresh) e.RaiseDays = Balance.Growth.RaiseDays;
                    e.LevelsPending = 0;
                    Stats.RaisesAsked++;
                    Stats.StaffLines.Add(e.Name + " asks for a raise of " + Wallet.Money(e.RaiseAsk) + "/h.");
                }

                // step 3.5: the training day's XP (after the raise check, so a level-up here is asked about next midnight)
                if (training)
                {
                    int skill = Skills.Index(e.TrainSkill);
                    if (skill >= 0) GainXp(e, skill, Balance.Hr.TrainingXp * GrowthRules.PersonalityXp(e.Personality));
                    e.TrainSkill = "";
                    Stats.InTraining++;
                }

                // notice and leaving
                if (e.NoticeDays > 0)
                {
                    e.NoticeDays--;
                    if (e.NoticeDays == 0)
                    {
                        if (e.TrainSkill != "") RefundTraining(e);   // step 3.5
                        st.LetGo(e.Id, false);
                        Events.RaiseNotice(e.Name + " has left the stand.");
                        Stats.StaffLines.Add(e.Name + " has left.");
                    }
                }
                else if (e.Morale < Balance.Growth.MoraleQuitBelow && Rules.StaffMood)
                {
                    e.NoticeDays = Balance.Growth.QuitNoticeDays;
                    Events.RaiseNotice(e.Name + " has handed in their notice and leaves in " + Balance.Growth.QuitNoticeDays + " days.");
                    Stats.StaffLines.Add(e.Name + " handed in their notice (leaves in " + Balance.Growth.QuitNoticeDays + " days).");
                }

                // step 3.5: the contract runs down (only once HR is unlocked, so the stand before it plays as before)
                if (HrUnlocked && st.Find(e.Id) != null) ContractMidnight(e);
            }
            // who rests tomorrow, and why (what the game knows tonight; sick days are rolled in the morning)
            for (int i = 0; i < st.People.Count; i++)
            {
                Employee e = st.People[i];
                if (e.IsRelative) continue;
                string why = null;
                if (e.ForcedRest > 0) why = "burned out";
                else if (e.TrainSkill != "") { Stats.StaffLines.Add(e.Name + " goes to training tomorrow."); continue; }   // step 3.5
                else if (e.OffTomorrow) why = "day off";
                else
                {
                    int after = GrowthRules.RestAfter(e.RestSetting);
                    if (after > 0 && e.Streak >= after) why = "due a day off";
                }
                if (why != null) { Stats.RestTomorrow.Add(e.Name); Stats.StaffLines.Add(e.Name + " rests tomorrow (" + why + ")."); }
            }
            st.MarkTodayDirty();
        }

        /// <summary>The one-line team summary for the Day summary tab, or "" when there is nothing to say.</summary>
        internal static string BuildTeamLine(DayStats s)
        {
            List<string> bits = new List<string>();
            if (s.LevelUps > 0) bits.Add(s.LevelUps + (s.LevelUps == 1 ? " level-up" : " level-ups"));
            if (s.RaisesAsked > 0) bits.Add(s.RaisesAsked + (s.RaisesAsked == 1 ? " raise asked" : " raises asked"));
            if (s.ContractsRenewed > 0) bits.Add(s.ContractsRenewed + (s.ContractsRenewed == 1 ? " contract renewed" : " contracts renewed"));   // step 3.5
            if (s.InTraining > 0) bits.Add(s.InTraining + " in training");
            if (s.RestTomorrow.Count > 0) bits.Add(string.Join(" and ", s.RestTomorrow.ToArray()) + " resting tomorrow");
            if (bits.Count == 0) return "";
            return "Team: " + string.Join(", ", bits.ToArray()) + ".";
        }

        /// <summary>Step 7.2, "staff trouble" off: nobody is stressed, burned out, asking for more or leaving.</summary>
        private void CalmDown(Employee e)
        {
            e.Stress = 0; e.ForcedRest = 0; e.RaiseAsk = 0; e.RaiseDays = 0; e.LevelsPending = 0;
            if (!State.Bonds.Leaving(e.Id)) e.NoticeDays = 0;   // step 8.3: leaving for a place of their own is not trouble
        }

        private void ChangeMorale(Employee e, int delta)
        {
            if (e.IsRelative || e.IsTemp || !Rules.StaffMood) return;
            e.Morale = Math.Max(0, Math.Min(Balance.Growth.MoraleMax, e.Morale + delta));
        }

        // ---------- what the crew does to the service ----------

        /// <summary>Food quality bonus from a head cook on the grill or fryer right now (0 when there is none).</summary>
        internal double HeadCookBonus()
        {
            Roster st = State.Staff;
            int hour = Math.Min(23, (int)Math.Floor(State.Clock.Hour));
            List<Employee> duty = st.OnDuty(hour, HasFryer);
            for (int i = 0; i < duty.Count; i++)
            {
                if (duty[i].Title != Balance.Growth.TitleHead) continue;
                string station = st.Today.StationOf(duty[i].Id, hour);
                if (station == Stations.Grill || station == Stations.Fryer || station == Stations.Grill2 || station == Stations.Fryer2) return Balance.Growth.HeadQuality;
            }
            return 0.0;
        }

        private static bool BurnedOut(Employee e) { return e != null && !e.IsRelative && GrowthRules.BandOf(e) == StressBand.BurnedOut; }

        /// <summary>Does this order go wrong? Only burned-out people can slip, and only then is a die rolled.</summary>
        internal bool RollWrongOrder(Employee taker, Employee cook)
        {
            if (BurnedOut(taker) && Rng.Chance(Balance.Growth.WrongOrderChance)) return true;
            if (cook != taker && BurnedOut(cook) && Rng.Chance(Balance.Growth.WrongOrderChance)) return true;
            return false;
        }

        /// <summary>A shift lead who is on duty right now (not still on the way in), or null.</summary>
        private Employee ShiftLeadOnDuty()
        {
            int hour = Math.Min(23, (int)Math.Floor(State.Clock.Hour));
            List<Employee> duty = State.Staff.OnDuty(hour, HasFryer);
            for (int i = 0; i < duty.Count; i++) if (duty[i].Title == Balance.Growth.TitleLead) return duty[i];
            return null;
        }

        /// <summary>The "running late" moment while a shift lead is on duty: no pause, the late person is only 15 minutes late.</summary>
        private bool HandleLateWithLead(Employee lead)
        {
            List<Employee> c = LateCandidates();
            if (c.Count == 0) return false;
            Employee e = Rng.Pick(c);
            e.LateUntil = (Math.Floor(State.Clock.Minute / 60.0) + 1.0) * 60.0 + Balance.Growth.LeadLateMinutes;
            _lastMomentId = MomentIds.StaffLate;
            Events.RaiseNotice(lead.Name + " (shift lead) sorted out a late start.");
            return true;
        }

        // ---------- the things the player can do ----------

        /// <summary>Why this person cannot be given rest settings, a switch or a raise answer (null = fine).</summary>
        public string GrowthBlockReason(string empId)
        {
            Employee e = State.Staff.Find(empId);
            if (e == null) return "Unknown person.";
            if (e.IsRelative) return "Family. Not going anywhere.";
            if (e.IsTemp) return TempOnlyText;   // step 5.2
            if (Phase == DayPhase.GameOver) return "The bank has closed the stand.";
            return null;
        }

        public bool SetRestSetting(string empId, string setting)
        {
            if (GrowthBlockReason(empId) != null || !GrowthRules.IsRestSetting(setting)) return false;
            State.Staff.Find(empId).RestSetting = setting;
            State.Staff.MarkTodayDirty();
            return true;
        }

        /// <summary>The "Day off tomorrow" switch (applies to the next day only).</summary>
        public bool SetDayOffTomorrow(string empId, bool on)
        {
            if (GrowthBlockReason(empId) != null) return false;
            State.Staff.Find(empId).OffTomorrow = on;
            State.Staff.MarkTodayDirty();
            return true;
        }

        public bool AcceptRaise(string empId)
        {
            if (GrowthBlockReason(empId) != null) return false;
            Employee e = State.Staff.Find(empId);
            if (e.RaiseAsk <= 0) return false;
            e.Wage += e.RaiseAsk;
            e.RaiseAsk = 0; e.RaiseDays = 0;
            ChangeMorale(e, Balance.Growth.MoraleRaiseAccepted);
            Events.RaiseNotice(e.Name + " is pleased with the raise. Now " + Wallet.Money(e.Wage) + "/h.");
            return true;
        }

        public bool DeclineRaise(string empId)
        {
            if (GrowthBlockReason(empId) != null) return false;
            Employee e = State.Staff.Find(empId);
            if (e.RaiseAsk <= 0) return false;
            e.RaiseAsk = 0; e.RaiseDays = 0;
            ChangeMorale(e, Balance.Growth.MoraleRaiseDeclined);
            Events.RaiseNotice(e.Name + " is not happy about the answer.");
            return true;
        }

        /// <summary>Why this person cannot get this title (null = they can). Also used for the greyed-out button text.</summary>
        public string PromoteBlockReason(string empId, string titleId)
        {
            Employee e = State.Staff.Find(empId);
            TitleDef t = GrowthRules.Title(titleId);
            if (e == null || t == null) return "Unknown person or title.";
            if (e.IsRelative) return "Family. Not going anywhere.";
            if (e.IsTemp) return TempOnlyText;   // step 5.2
            if (Phase == DayPhase.GameOver) return "The bank has closed the stand.";
            if (Rules.NoPromotions) return RulesSay + " no promotions.";   // step 7.3
            if (State.UnlockChapters < Balance.Growth.PromotionChapter) return "Unlocks with Chapter " + Balance.Growth.PromotionChapter;
            if (titleId == Balance.Growth.TitleManager && !City.HasLease && State.Sites.Parked.Count == 0) return "Needs a restaurant";
            if (e.Title != "") return "Already " + GrowthRules.TitleName(e.Title) + ". Remove the title first.";
            if (titleId == Balance.Growth.TitleLead)
            {
                if (Math.Max(e.Cook, Math.Max(e.Service, e.Charm)) < Balance.Growth.LeadSkill) return "Needs a skill of " + Balance.Growth.LeadSkill + " or more.";
                if (e.TotalHours < Balance.Growth.LeadHours) return "Needs " + (int)Balance.Growth.LeadHours + " hours worked (has " + (int)e.TotalHours + ").";
            }
            else if (titleId == Balance.Growth.TitleHead)
            {
                if (e.Cook < Balance.Growth.HeadCookSkill) return "Needs Cook " + Balance.Growth.HeadCookSkill + ".";
                for (int i = 0; i < State.Staff.People.Count; i++)
                    if (State.Staff.People[i].Title == Balance.Growth.TitleHead && State.Staff.People[i].SiteId == e.SiteId) return State.Staff.People[i].Name + " is already the head cook.";
            }
            else if (titleId == Balance.Growth.TitleManager)   // step 5.1
            {
                if (e.Service < Balance.Sites.ManagerSkill || e.Charm < Balance.Sites.ManagerSkill) return "Needs Service " + Balance.Sites.ManagerSkill + " and Charm " + Balance.Sites.ManagerSkill + ".";
                if (e.TotalHours < Balance.Sites.ManagerHours) return "Needs " + (int)Balance.Sites.ManagerHours + " hours worked (has " + (int)e.TotalHours + ").";
                for (int i = 0; i < State.Staff.People.Count; i++)
                    if (State.Staff.People[i].Title == Balance.Growth.TitleManager && State.Staff.People[i].SiteId == e.SiteId && !(e.SiteId.Length == 0 && GoesWithYou(State.Staff.People[i]))) return State.Staff.People[i].Name + " is already the manager here.";
            }
            return null;
        }

        public bool Promote(string empId, string titleId)
        {
            if (PromoteBlockReason(empId, titleId) != null) return false;
            Employee e = State.Staff.Find(empId);
            TitleDef t = GrowthRules.Title(titleId);
            e.Title = titleId;
            e.Wage += t.Wage;
            ChangeMorale(e, Balance.Growth.MoralePromoted);
            Events.RaiseNotice(e.Name + " is now " + t.Name + " (+" + Wallet.Money(t.Wage) + "/h).");
            Stats.StaffLines.Add(e.Name + " was promoted to " + t.Name + ".");
            return true;
        }

        public bool RemoveTitle(string empId)
        {
            Employee e = State.Staff.Find(empId);
            if (e == null || e.IsRelative || e.Title == "" || Phase == DayPhase.GameOver) return false;
            TitleDef t = GrowthRules.Title(e.Title);
            if (t != null) e.Wage = Math.Max(0.0, e.Wage - t.Wage);
            e.Title = "";
            ChangeMorale(e, Balance.Growth.MoraleTitleRemoved);
            Events.RaiseNotice(e.Name + " lost the title and is upset about it.");
            Stats.StaffLines.Add(e.Name + " lost their title.");
            return true;
        }
    }
}
