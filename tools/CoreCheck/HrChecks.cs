using System;
using System.Collections.Generic;
using System.Linq;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for step 3.5 (HR tab, job fair and contracts). See docs/specs/3.5-hr-contracts.md section 8.</summary>
    internal static partial class Program
    {
        private static void CheckHr()
        {
            CheckHrUnlock();
            CheckHrContracts();
            CheckHrNight();
            CheckHrRenewal();
            CheckHrFee();
            CheckHrTraining();
            CheckHrFairAndOffice();
            CheckHrSaves();
            CheckHrGiveUp();
            CheckHrBot();
            CheckHrStandUnchanged();
        }

        // ------------------------------------------------------------------ helpers

        private static Simulation HSim(uint seed, double cash = 6000)
        {
            Simulation s = CSim(seed, cash);
            Restock(s);
            return s;
        }

        private static Employee HApplicant(Simulation sim, double wage = 6.0)
        {
            Employee e = sim.State.Staff.MakeApplicant(sim.State.Rng, 3.0);
            e.Cook = 3; e.Service = 3; e.Charm = 3; e.Quirk = ""; e.Personality = "Calm"; e.Wage = wage;
            sim.State.Staff.Applicants.Add(e);
            return e;
        }

        private static Employee HHire(Simulation sim, double wage = 6.0, string contract = Contracts.Full)
        {
            Employee e = HApplicant(sim, wage);
            if (!sim.Hire(e.Id, contract)) throw new Exception("hire refused: " + sim.HireBlockReason(e.Id, contract));
            return e;
        }

        private static void HNextDay(Simulation sim)
        {
            if (sim.Phase == DayPhase.Open) RunDay(sim, null);
            sim.State.Wallet.Cash = Math.Max(sim.Cash, 3000);
            sim.ClearOrder();
            if (!sim.StartNextDay()) throw new Exception("could not start the next day");
        }

        // ------------------------------------------------------------------ unlock

        private static void CheckHrUnlock()
        {
            Simulation s = HSim(9500);
            s.State.ChaptersCompleted = 2;
            Employee e = HHire(s);
            Employee a = HApplicant(s);
            string t = Simulation.HrLockedText;
            Check("HR locked before Chapter 3: contract, training, cancel, HR office, job fair and hiring part-time or night all say \"Unlocks with Chapter 3\"",
                !s.HrUnlocked && t == "Unlocks with Chapter 3" && s.SetContractBlockReason(e.Id, Contracts.Part) == t && s.TrainBlockReason(e.Id, "cook") == t && s.CancelTrainingBlockReason(e.Id) == t
                && s.HrLevelBlockReason() == t && s.AdBlockReason(StaffCatalog.AdFair) == t && s.HireBlockReason(a.Id, Contracts.Part) == t && s.HireBlockReason(a.Id, Contracts.Night) == t, "");
            double cash = s.Cash;
            Check("...and nothing happens when tried; full-time hiring still works", !s.SetContract(e.Id, Contracts.Night) && !s.SetRenew(e.Id, false) && !s.BookTraining(e.Id, "cook") && !s.BuyHrLevel() && !s.RunAd(StaffCatalog.AdFair)
                && !s.Hire(a.Id, Contracts.Part) && Near(cash, s.Cash, 1e-9) && e.Contract == Contracts.Full && e.Renew && s.HireBlockReason(a.Id) != t, "");
            e.ContractDays = 1; e.Renew = false;
            GMid(s, e, 480, 0, 0, 0);
            Check("Locked: contracts do not count down", e.ContractDays == 1 && s.Staff.Find(e.Id) != null, e.ContractDays.ToString());
            e.ContractDays = 14; e.Renew = true;
            s.State.ChaptersCompleted = 3;
            Check("After Chapter 3 the same actions are allowed", s.HrUnlocked && s.SetContractBlockReason(e.Id, Contracts.Night) == null && s.TrainBlockReason(e.Id, "cook") == null && s.HrLevelBlockReason() == null && s.AdBlockReason(StaffCatalog.AdFair) == null && s.HireBlockReason(a.Id, Contracts.Part) == null, "");
            Check("The relative has no contract or training", s.SetContractBlockReason("relative", Contracts.Part) == "Family has no contract." && s.TrainBlockReason("relative", "cook") == "Family learns on the job." && s.LetGoFee("relative") == 0, "");
        }

        // ------------------------------------------------------------------ contract types

        private static void CheckHrContracts()
        {
            Simulation s = HSim(9501);
            Employee p = HHire(s, 6.0, Contracts.Part);
            Check("Hired part-time: 14 days, renew on, same wage", p.Contract == Contracts.Part && p.ContractDays == 14 && p.Renew && Near(p.Wage, 6.0, 1e-9), "");
            s.State.Staff.Schedule.ClearAll();
            int n = s.SetShiftRun(Stations.Counter, 9, 17, p.Id);
            Check("Part-time: 4 hours a day at most (assign)", n == 4 && s.ShiftBlockReason(Stations.Counter, 14, p.Id) == p.Name + " is part-time: 4 hours a day at most.", n + " " + s.ShiftBlockReason(Stations.Counter, 14, p.Id));
            s.State.Staff.Schedule.ClearAll();
            s.AutoFillSchedule();
            Check("Part-time: Auto-fill keeps to 4 hours too", s.State.Staff.Schedule.HoursOf(p.Id) <= 4, s.State.Staff.Schedule.HoursOf(p.Id).ToString());
            Employee f = HHire(s, 6.0);
            s.State.Staff.Schedule.ClearAll();
            s.SetShiftRun(Stations.Grill, 9, 17, f.Id);
            f.RestToday = 1; s.State.Staff.MarkTodayDirty();
            int covered = s.State.Staff.Today.HoursOf(p.Id);
            Check("Part-time: covers at most 4 hours", covered == 4, covered.ToString());
            f.RestToday = 0; s.State.Staff.MarkTodayDirty();

            // team places
            Simulation q = HSim(9502);
            Employee a = HHire(q, 6.0);
            Employee b = HHire(q, 6.0, Contracts.Part);
            Check("Team places: relative 1 + full 1 + part 0.5 = 2.5 of 3, shown with a decimal only for a half", Near(q.TeamCount, 2.5, 1e-9) && q.TeamMax == 3 && q.TeamText == "2.5 / 3", q.TeamText);
            Employee c = HApplicant(q);
            Check("Half a place left: a full-timer is refused, a part-timer fits", q.HireBlockReason(c.Id).StartsWith("Team is full") && q.HireBlockReason(c.Id, Contracts.Part) == null, q.HireBlockReason(c.Id));
            Check("Part to full-time is refused when it breaks the limit", q.Hire(c.Id, Contracts.Part) && q.TeamText == "3 / 3" && q.SetContractBlockReason(b.Id, Contracts.Full).StartsWith("Team is full") && !q.SetContract(b.Id, Contracts.Full) && b.Contract == Contracts.Part, q.TeamText);
            Check("Full to night stays within the limit (same place)", q.SetContractBlockReason(a.Id, Contracts.Night) == null, q.SetContractBlockReason(a.Id, Contracts.Night));

            // change type
            Simulation r = HSim(9503);
            Employee j = HHire(r, 6.0);
            r.State.Staff.Schedule.ClearAll();
            r.SetShiftRun(Stations.Counter, 9, 17, j.Id);
            j.ContractDays = 3;
            List<string> notes = new List<string>();
            r.Events.Notice += notes.Add;
            bool night = r.SetContract(j.Id, Contracts.Night);
            Check("Change to Night: wage +$0.50 and a new 14-day contract", night && Near(j.Wage, 6.5, 1e-9) && j.ContractDays == 14, F(j.Wage));
            j.ContractDays = 5;
            r.SetContract(j.Id, Contracts.Part);
            string st = r.State.Staff.Schedule.At(Stations.Counter, 12) + "|" + r.State.Staff.Schedule.At(Stations.Counter, 13);
            Check("Night to Part-time: wage -$0.50, 14 days again, the earliest 4 base hours are kept and the rest dropped with a notice",
                Near(j.Wage, 6.0, 1e-9) && j.ContractDays == 14 && r.State.Staff.Schedule.HoursOf(j.Id) == 4 && st == j.Id + "|" && Has(notes, j.Name + " now works 4 hours a day: 13:00-17:00 dropped."), string.Join(" / ", notes));
            Check("Changing to the type they already have is refused", r.SetContractBlockReason(j.Id, Contracts.Part) == "Already Part-time.", r.SetContractBlockReason(j.Id, Contracts.Part));
        }

        // ------------------------------------------------------------------ night

        private static void CheckHrNight()
        {
            Simulation s = HSim(9505);
            Employee f = HHire(s, 6.0), n = HHire(s, 6.0, Contracts.Night);
            s.State.Staff.UpdateFactors(2, 0, false);
            Check("Night contract: no 10% night slowdown (others still have it)", Near(f.ServeMult / n.ServeMult, Balance.Staff.NightSlowFactor, 1e-9) && Near(n.ServeMult, 1.0, 1e-9), F(f.ServeMult) + " " + F(n.ServeMult));
            s.State.Staff.Schedule.ClearAll();
            s.State.Staff.Schedule.Put(Stations.Grill, 2, n.Id);
            Check("Night contract: +$0.50/h on the wage, and night hours still pay x1.5", Near(n.Wage, 6.5, 1e-9) && Near(s.State.Staff.WagesPerHour(2, false), 6.5 * 1.5, 1e-9), F(s.State.Staff.WagesPerHour(2, false)));
            f.Morale = 70; n.Morale = 70; f.WorkedMinutes = 240; f.NightMinutes = 240; f.RestToday = 0;
            GMid(s, n, 240, 240, 0, 0);
            Check("Night contract: no morale lost for night hours", f.Morale == 66 && n.Morale == 70, f.Morale + " " + n.Morale);
        }

        // ------------------------------------------------------------------ renewal

        private static void CheckHrRenewal()
        {
            Simulation s = HSim(9506);
            Employee a = HHire(s), b = HHire(s);
            GMid(s, a, 0, 0, 0, 0);
            Check("A contract loses a day at each midnight", a.ContractDays == 13 && b.ContractDays == 13, a.ContractDays.ToString());
            a.ContractDays = 1;
            RunDay(s, null);
            Check("Renew on: a new 14-day contract of the same type, a line in the day report and on the Team line",
                a.ContractDays == 14 && Has(s.LastReport.StaffLines, a.Name + "'s contract renewed for 14 days.") && s.LastReport.TeamLine.Contains("1 contract renewed"), s.LastReport.TeamLine);

            Simulation t = HSim(9507), control = HSim(9507);
            Employee l = HHire(t), stay = HHire(t);
            HHire(control); Employee stay2 = HHire(control);
            t.SetRenew(l.Id, false); l.ContractDays = 1;
            double cash = t.Cash;
            GMid(t, stay, 0, 0, 0, 0);
            GMid(control, stay2, 0, 0, 0, 0);
            Check("Renew off: they leave at the end, no fee and no morale hit to the others",
                t.Staff.Find(l.Id) == null && Has(t.Stats.StaffLines, l.Name + "'s contract ended. They have left.") && Near(t.Cash, cash, 1e-9) && stay.Morale == stay2.Morale, stay.Morale + " vs " + stay2.Morale);
        }

        // ------------------------------------------------------------------ fee

        private static void CheckHrFee()
        {
            Simulation s = HSim(9508);
            Employee a = HHire(s, 6.0);
            double cash = s.Cash, wages = s.State.Ledger.Wages;
            Check("Leaving early costs one day's pay (8 h x $6 = $48)", Near(s.LetGoFee(a.Id), 48, 1e-9), F(s.LetGoFee(a.Id)));
            s.LetGo(a.Id);
            Check("...paid from cash and booked under wages", Near(cash - s.Cash, 48, 1e-9) && Near(s.State.Ledger.Wages - wages, 48, 1e-9), F(cash - s.Cash));
            Employee p = HHire(s, 2.0, Contracts.Part);
            Check("...at least $10 (part-time 4 h x $2)", Near(s.LetGoFee(p.Id), 10, 1e-9), F(s.LetGoFee(p.Id)));
            s.State.Wallet.Cash = 2;
            Check("The fee may take cash below $0", s.LetGo(p.Id) && Near(s.Cash, -8, 1e-9), F(s.Cash));
            s.State.Wallet.Cash = 100;
            Employee n = HHire(s);
            n.NoticeDays = 2;
            Check("No fee for someone who has handed in their notice", s.LetGoFee(n.Id) == 0, "");
            Simulation l = HSim(9509);
            l.State.ChaptersCompleted = 2;
            Employee x = HHire(l);
            double c2 = l.Cash;
            Check("Before HR unlocks letting go is free, as before", l.LetGoFee(x.Id) == 0 && l.LetGo(x.Id) && Near(l.Cash, c2, 1e-9), "");
        }

        // ------------------------------------------------------------------ training

        private static void CheckHrTraining()
        {
            Simulation s = HSim(9510);
            Employee a = HHire(s), b = HHire(s);
            double cash = s.Cash;
            bool booked = s.BookTraining(a.Id, "cook");
            Check("Training costs $40, paid when booked", booked && Near(cash - s.Cash, 40, 1e-9) && a.TrainSkill == "cook", F(cash - s.Cash));
            Check("A second booking is refused", s.TrainBlockReason(a.Id, "service") == "Training is already booked.", s.TrainBlockReason(a.Id, "service"));
            Check("Cancel gives the money back", s.CancelTraining(a.Id) && Near(s.Cash, cash, 1e-9) && a.TrainSkill == "" && !s.CancelTraining(a.Id), F(s.Cash));
            b.Cook = 5;
            Check("Refused: skill already 5", s.TrainBlockReason(b.Id, "cook") == "Cook is already 5.", s.TrainBlockReason(b.Id, "cook"));
            b.ForcedRest = 2;
            Check("Refused: resting tomorrow for burnout", s.TrainBlockReason(b.Id, "service").Contains("resting tomorrow"), s.TrainBlockReason(b.Id, "service"));
            b.ForcedRest = 0; b.NoticeDays = 1;
            Check("Refused: on notice", s.TrainBlockReason(b.Id, "service").Contains("notice"), "");
            b.NoticeDays = 0; s.State.Wallet.Cash = 30;
            Check("Refused: not enough cash", s.TrainBlockReason(b.Id, "service") == "Not enough cash.", "");

            // a real training day
            Simulation t = HSim(9511);
            Employee m = HHire(t, 6.0), idle = HHire(t, 6.0);
            m.Personality = "Ambitious";
            t.State.Staff.Schedule.ClearAll();
            t.SetShiftRun(Stations.Grill, 9, 17, m.Id);
            t.BookTraining(m.Id, "cook");
            HNextDay(t);
            m.Cook = 1; m.XpCook = 7;
            double wages = 0, expected = t.State.Staff.Today.HoursOf(idle.Id) * idle.Wage;
            bool covered = true;
            for (int h = 9; h < 17; h++)
            {
                wages += t.State.Staff.WagesPerHour(h, false);
                string who = t.State.Staff.Today.At(Stations.Grill, h);
                if (who == "" || who == m.Id) covered = false;
            }
            Check("The next morning they rest for training (rest value 4), covers take every hour and they earn no wage",
                m.RestToday == 4 && covered && t.State.Staff.Today.HoursOf(m.Id) == 0 && Near(wages, expected, 1e-9), m.RestToday + " " + F(wages) + " " + F(expected));
            Check("Booking again on the training day is refused", t.TrainBlockReason(m.Id, "service") != null, t.TrainBlockReason(m.Id, "service"));
            m.Streak = 3; m.Stress = 50; m.Morale = 70;
            RunDay(t, null);
            Check("After the training day: +8 XP x 1.25 (Ambitious) levels Cook 1 to 2 with the usual report line, training cleared",
                m.Cook == 2 && m.TrainSkill == "" && Has(t.LastReport.StaffLines, m.Name + " got better at cooking (Cook 2).") && t.LastReport.TeamLine.Contains("1 in training"), m.Cook + " " + t.LastReport.TeamLine);
            Check("Training day: streak and stress unchanged, morale +3", m.Streak == 3 && Near(m.Stress, 50, 1e-9) && m.Morale == 73, m.Streak + " " + F(m.Stress) + " " + m.Morale);
            Check("No raise asked yet that night", m.RaiseAsk == 0, F(m.RaiseAsk));
            HNextDay(t);
            Simulation loaded = Simulation.FromSave(HCopy(t.MorningSnapshot));
            RunDay(t, null);
            RunDay(loaded, null);
            Check("...the raise is asked at the next midnight, also from a loaded save", Near(m.RaiseAsk, 0.5, 1e-9) && Near(loaded.Staff.Find(m.Id).RaiseAsk, 0.5, 1e-9), F(m.RaiseAsk) + " " + F(loaded.Staff.Find(m.Id).RaiseAsk));

            Simulation u = HSim(9512);
            Employee k = HHire(u);
            k.Personality = "Laid-back"; k.Service = 2; k.XpService = 0;
            u.BookTraining(k.Id, "service");
            HNextDay(u);
            RunDay(u, null);
            Check("Laid-back learns x0.85 on a training day (6.8 XP)", Near(k.XpService, 6.8, 1e-9) && k.Service == 2, F(k.XpService));
        }

        // ------------------------------------------------------------------ job fair and HR office

        private static double HSkillSum(Employee e) { return e.Cook + e.Service + e.Charm; }

        private static void CheckHrFairAndOffice()
        {
            Simulation s = HSim(9520);
            double cash = s.Cash;
            Check("Job fair costs $60", s.RunAd(StaffCatalog.AdFair) && Near(cash - s.Cash, 60, 1e-9) && s.AdBlockReason(StaffCatalog.AdPaper) != null, "");
            Roster r = new Roster();
            Rng rng = new Rng(9521);
            int min = 99, max = 0, fairN = 0, paperN = 0;
            double fair = 0, paper = 0;
            for (int i = 0; i < 200; i++)
            {
                r.Applicants.Clear(); r.PendingAdId = StaffCatalog.AdFair;
                int n = r.NewMorning(rng, 3.0);
                min = Math.Min(min, n); max = Math.Max(max, n);
                foreach (Employee e in r.Applicants) { fair += HSkillSum(e); fairN++; }
                r.Applicants.Clear(); r.PendingAdId = StaffCatalog.AdPaper;
                r.NewMorning(rng, 3.0);
                foreach (Employee e in r.Applicants) { paper += HSkillSum(e); paperN++; }
            }
            Check("Job fair: 5 to 8 applicants", min == 5 && max == 8, min + "-" + max);
            Check("Job fair: applicants are more skilled than the newspaper's on average", fair / fairN > paper / paperN + 0.8, F(fair / fairN) + " vs " + F(paper / paperN));

            double[] avg = new double[4];
            Simulation t = HSim(9522);
            cash = t.Cash;
            double eq = t.State.Ledger.Equipment;
            for (int level = 0; level <= 3; level++)
            {
                Rng g = new Rng(9523);
                for (int i = 0; i < 600; i++) avg[level] += HSkillSum(t.State.Staff.MakeApplicant(g, 3.0)) / 600.0 / 3.0;
                if (level < 3) t.BuyHrLevel();
            }
            Check("HR office: $300 a level (booked as equipment), at most 3", t.HrLevel == 3 && Near(cash - t.Cash, 900, 1e-9) && Near(t.State.Ledger.Equipment - eq, 900, 1e-9) && t.HrLevelBlockReason() == "The HR office is at the top level." && !t.BuyHrLevel(), t.HrLevel.ToString());
            Check("HR office: each level lifts new applicants' skills", avg[1] > avg[0] + 0.3 && avg[2] > avg[1] + 0.3 && avg[3] > avg[2] + 0.2, F(avg[0]) + " " + F(avg[1]) + " " + F(avg[2]) + " " + F(avg[3]));
            Simulation poor = HSim(9524, 100);
            Check("HR office: refused without the cash", poor.HrLevelBlockReason() == "Not enough cash.", "");
        }

        // ------------------------------------------------------------------ saves

        private static SaveState HCopy(SaveState s)
        {
            return Newtonsoft.Json.JsonConvert.DeserializeObject<SaveState>(Newtonsoft.Json.JsonConvert.SerializeObject(s),
                new Newtonsoft.Json.JsonSerializerSettings { ObjectCreationHandling = Newtonsoft.Json.ObjectCreationHandling.Replace });
        }

        private static void CheckHrSaves()
        {
            Simulation s = HSim(9530);
            Employee a = HHire(s, 6.0, Contracts.Night), b = HHire(s, 6.0, Contracts.Part);
            a.ContractDays = 5; a.Renew = false; b.TrainSkill = "charm"; b.RestToday = 4;
            s.BuyHrLevel(); s.BuyHrLevel();
            SaveState st = new SaveState();
            s.State.Save(st);
            Simulation l = Simulation.FromSave(HCopy(st));
            Employee a2 = l.Staff.Find(a.Id), b2 = l.Staff.Find(b.Id);
            Check("Save round trip: contract, days, renew, training, rest value 4 and HR level",
                a2.Contract == Contracts.Night && a2.ContractDays == 5 && !a2.Renew && Near(a2.Wage, 6.5, 1e-9) && b2.Contract == Contracts.Part && b2.TrainSkill == "charm" && b2.RestToday == 4 && l.HrLevel == 2, "");

            SaveService p = new SaveService(new MemorySaveStore(), () => "2026-01-01T00:00:00Z");
            string old = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":5,\"cash\":80,\"chaptersCompleted\":3,\"staff\":[{\"id\":\"relative\",\"name\":\"R\",\"quirk\":\"family\"},"
                + "{\"id\":\"emp3\",\"name\":\"Ollie\",\"cook\":3,\"service\":3,\"charm\":3,\"wage\":5.0,\"growthV\":1,\"restToday\":4}]}}";
            Simulation o = Simulation.FromSave(p.FromJson(old).State);
            Employee ol = o.Staff.Find("emp3");
            Check("Old save: full-time, 14 days, renew on, HR level 0, rest value 4 without a skill becomes 0",
                ol.Contract == Contracts.Full && ol.ContractDays == 14 && ol.Renew && ol.TrainSkill == "" && ol.RestToday == 0 && o.HrLevel == 0, ol.Contract + " " + ol.RestToday);

            string silly = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":5,\"hrLevel\":9,\"staff\":[{\"id\":\"relative\",\"name\":\"R\",\"quirk\":\"family\",\"trainSkill\":\"cook\"},"
                + "{\"id\":\"emp3\",\"name\":\"A\",\"wage\":4,\"contract\":\"gold\",\"contractDays\":99,\"trainSkill\":\"dance\"},{\"id\":\"emp4\",\"name\":\"B\",\"wage\":4,\"contract\":\"part\",\"contractDays\":-3}],"
                + "\"schedule\":{\"counter\":[\"\",\"\",\"\",\"\",\"\",\"\",\"\",\"\",\"\",\"emp4\",\"emp4\",\"emp4\",\"emp4\",\"emp4\",\"emp4\",\"\",\"\",\"\",\"\",\"\",\"\",\"\",\"\",\"\"]}}}";
            Simulation q = Simulation.FromSave(p.FromJson(silly).State);
            Employee q3 = q.Staff.Find("emp3"), q4 = q.Staff.Find("emp4");
            Check("Silly save: unknown type is full, days 1-14, unknown skill dropped, HR level 0-3, the relative never trains",
                q3.Contract == Contracts.Full && q3.ContractDays == 14 && q3.TrainSkill == "" && q4.ContractDays == 1 && q.HrLevel == 3 && q.Staff.Find("relative").TrainSkill == "", q3.ContractDays + " " + q4.ContractDays + " " + q.HrLevel);
            Check("A part-timer loaded with 6 base hours keeps the earliest 4", q.State.Staff.Schedule.HoursOf("emp4") == 4 && q.State.Staff.Schedule.At("counter", 9) == "emp4" && q.State.Staff.Schedule.At("counter", 13) == "", q.State.Staff.Schedule.HoursOf("emp4").ToString());
        }

        // ------------------------------------------------------------------ giving up (the known gap from 3.4)

        private static void CheckHrGiveUp()
        {
            CheckHrGiveUpCase(false);
            CheckHrGiveUpCase(true);

            // last call with two groups seated before the cut-off: the waiter is held back until 09:42, then serves them all
            bool found = false;
            for (uint seed = 9600; seed < 9640 && !found; seed++)
            {
                Simulation s = KResto(seed);
                WStaff(s, "w1", Stations.Waiter1, 9, 10);
                s.State.Wallet.Cash = 5000;
                Restock(s);
                bool held = false;
                List<int> seated = new List<int>();
                for (int tick = 0; tick < 36000 && s.Phase == DayPhase.Open; tick++)
                {
                    s.Tick(0.1);
                    Waiter w = s.Waiters.Count > 0 ? s.Waiters[0] : null;
                    if (w == null) continue;
                    if (s.State.Clock.Hour < 9.7) { if (w.Group == null) { w.Stage = WaiterStage.Taking; w.Timer = 1e9; held = true; } }
                    else if (held)
                    {
                        held = false;
                        seated = s.Groups.Where(g => g.State == GroupState.WaitOrder || g.State == GroupState.ToTable).Select(g => g.Id).ToList();
                        w.Stage = WaiterStage.Idle; w.Timer = 0;
                    }
                }
                if (seated.Count < 2) continue;
                found = true;
                Check("Last call with " + seated.Count + " groups seated before the cut-off: all served, none stranded",
                    s.Stats.GroupsGaveUp == 0 && s.Stats.TableGroups >= seated.Count && s.Groups.Count == 0 && s._tickets.Count == 0 && s.Stats.Served > 0, s.Stats.GroupsGaveUp + " gave up, " + s.Stats.TableGroups + " groups");
            }
            Check("Last call: a day with two groups seated was found", found, "");
        }

        private static void CheckHrGiveUpCase(bool food)
        {
            Simulation s = KResto(9550);
            s.State.Needs.Frozen = true;   // step 5B.3: a family's kid does not rate, and this check counts one star for every member
            WStaff(s, "w1", Stations.Waiter1, 9, 18);
            s.State.Wallet.Cash = 5000;
            Restock(s);
            HashSet<Guest> served = new HashSet<Guest>();
            s.Events.Served += (g, bill) => served.Add(g);
            TableGroup grp = null;
            List<Guest> members = null;
            double since = 0, waited = -1, salesBefore = 0, salesAfter = 0;
            int servedBefore = 0, servedAfter = 0;
            for (int tick = 0; tick < 36000 && s.Phase == DayPhase.Open; tick++)
            {
                // the order is never taken: the waiter is kept busy. The food never comes: the tickets never reach the kitchen.
                Waiter w = s.Waiters.Count > 0 ? s.Waiters[0] : null;
                if (!food && w != null && w.Group == null) { w.Stage = WaiterStage.Taking; w.Timer = 1e9; }
                if (food) s._tickets.Clear();
                double sales = s.State.Ledger.Sales;
                int count = s.Stats.Served;
                s.Tick(0.1);
                if (grp == null)
                {
                    grp = s.Groups.FirstOrDefault(g => g.State == (food ? GroupState.Cooking : GroupState.WaitOrder));
                    if (grp != null) { since = food ? grp.OrderedAt : grp.SeatedAt; members = grp.Members.ToList(); }
                }
                else if (grp.State == GroupState.Gone)
                {
                    waited = s.Now - since;
                    salesBefore = sales; salesAfter = s.State.Ledger.Sales; servedBefore = count; servedAfter = s.Stats.Served;
                    break;
                }
            }
            double patience = food ? Balance.Waiters.FoodPatienceSeconds : Balance.Waiters.TablePatienceSeconds;
            string what = food ? "Food never arrives" : "Order never taken";
            Check(what + ": the seated group gives up after " + patience + " s", waited >= patience - 1e-6 && waited < patience + 0.5, F(waited));
            Check(what + ": 1 star each and \"We gave up.\"", members != null && members.All(m => m.Rated && m.RatingGiven == 1) && s.Stats.Comments.Count(c => c.Text == "We gave up.") >= members.Count, "");
            Check(what + ": nothing charged, cash from sales and served count unchanged", members != null && members.All(m => !served.Contains(m)) && Near(salesBefore, salesAfter, 1e-9) && servedBefore == servedAfter && s.Stats.GroupsGaveUp >= 1, F(salesBefore) + " " + F(salesAfter));
        }

        // ------------------------------------------------------------------ bot and the old game

        private static void CheckHrBot()
        {
            Simulation s = KResto(9560);
            s.State.Wallet.Cash = 3000;
            Restock(s);
            s.State.Staff.Schedule.ClearAll();
            Employee p = HHire(s, 5.0, Contracts.Part), n = HHire(s, 5.0, Contracts.Night);
            s.SetShiftRun(Stations.Grill, 9, 17, "relative");
            s.SetShiftRun(Stations.Counter, 9, 13, p.Id);
            s.SetShiftRun(Stations.Counter, 13, 21, n.Id);
            s.SetCloseHour(21);
            BotState bot = new BotState();
            int days = 0, renewed = 0;
            for (int d = 1; d <= 28 && s.Phase != DayPhase.GameOver; d++)
            {
                // step 4.4: without Marco the restaurant is busier and the night worker quit from stress; this check is about contracts, so keep them rested
                foreach (Employee e in s.Staff.People) { e.Morale = Balance.Growth.MoraleStart; e.Stress = 0; }
                RunDay(s, null);
                days++;
                renewed += s.LastReport.StaffLines.Count(x => x.Contains("contract renewed"));
                foreach (Employee e in s.Staff.People.ToArray()) if (e.RaiseAsk > 0) s.AcceptRaise(e.Id);
                if (s.Phase == DayPhase.GameOver) break;
                BotRestock(s, bot);
                if (!s.StartNextDay()) { s.ClearOrder(); s.StartNextDay(); }
            }
            Check("28-day restaurant bot with a part-timer and a night contract: no game over, both still there, contracts renewed (" + renewed + ")",
                days == 28 && s.Phase != DayPhase.GameOver && s.Staff.Find(p.Id) != null && s.Staff.Find(n.Id) != null && renewed >= 4, days + " days, cash " + F(s.Cash));
        }

        /// <summary>10 days at the stand with a team, all before Chapter 3.</summary>
        private static string HStandRun(uint seed, out int chapters)
        {
            Simulation sim = Simulation.NewGame(seed);
            BotState bot = new BotState();
            int served = 0;
            for (int d = 1; d <= 10 && sim.Phase != DayPhase.GameOver; d++)
            {
                BotBuy(sim);
                StaffBotDay(sim);
                RunDay(sim, BotBuy);
                served += sim.LastReport.Served;
                if (sim.Phase == DayPhase.GameOver) break;
                BotRestock(sim, bot);
                StaffBotNight(sim);
                if (!sim.StartNextDay()) { sim.ClearOrder(); sim.StartNextDay(); }
            }
            chapters = sim.State.ChaptersCompleted;
            return served + " served, cash " + F(sim.Cash) + ", team " + sim.State.Staff.People.Count;
        }

        private static void CheckHrStandUnchanged()
        {
            // recorded by running HStandRun on the step 3.4 code
            string[] before = { "372 served, cash 445.00, team 3", "593 served, cash 456.47, team 5", "501 served, cash 300.98, team 5" };
            for (int i = 0; i < before.Length; i++)
            {
                int ch;
                string now = HStandRun((uint)(9501 + i), out ch);
                Check("The stand before Chapter 3 plays as in step 3.4 (seed " + (9501 + i) + ")", now == before[i] && ch < 3, now);
            }
        }
    }
}
