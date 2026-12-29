using System;

namespace Cafe.Core
{
    /// <summary>
    /// Step 3.5 (docs/specs/3.5-hr-contracts.md): contracts, training, the HR office. HR unlocks when Chapter 3 is
    /// done. Nothing here rolls a die, and before the unlock nothing here changes the game.
    /// </summary>
    public sealed partial class Simulation
    {
        public const string HrLockedText = "Unlocks with Chapter 3";

        public bool HrUnlocked { get { return State.UnlockChapters >= Balance.Hr.UnlockChapter; } }

        /// <summary>The checks every HR action on one person starts with (null = fine).</summary>
        private string HrPersonReason(Employee e, string familyText)
        {
            if (e == null) return "Unknown person.";
            if (e.IsRelative) return familyText;
            if (e.IsTemp) return TempOnlyText;   // step 5.2
            if (Phase == DayPhase.GameOver) return "The bank has closed the stand.";
            if (!HrUnlocked) return HrLockedText;
            return null;
        }

        // ---------- contracts ----------

        public string SetContractBlockReason(string empId, string contract)
        {
            Employee e = State.Staff.Find(empId);
            string r = HrPersonReason(e, "Family has no contract.");
            if (r != null) return r;
            if (!Contracts.IsType(contract)) return "Unknown contract.";
            if (e.Contract == contract) return "Already " + Contracts.Name(contract) + ".";
            if (contract == Contracts.Part && e.OnTruck) return e.Name + " is on the truck today.";
            if (contract == Contracts.Part && (e.AtStand || City.StandStaff.Contains(e.Id))) return e.Name + " runs the stand, which needs full days.";
            double more = Contracts.PlaceOf(contract) - Contracts.Places(e);
            if (more > 0 && e.SiteId.Length == 0 && TeamCount + more > TeamMax + 1e-9) return "Team is full (" + TeamMax + "): a " + Contracts.Name(contract) + " contract takes a whole place.";
            return null;
        }

        /// <summary>Change the contract type: a new 14-day contract, the night extra added or taken off, part-time hours cut to 4.</summary>
        public bool SetContract(string empId, string contract)
        {
            if (SetContractBlockReason(empId, contract) != null) return false;
            Employee e = State.Staff.Find(empId);
            e.Wage = Math.Max(0.0, e.Wage + Contracts.WageExtra(contract) - Contracts.WageExtra(e.Contract));
            e.Contract = contract;
            e.ContractDays = Balance.Hr.ContractDays;
            Events.RaiseNotice(e.Name + " is now on a " + Contracts.Name(contract) + " contract.");
            if (contract == Contracts.Part)
            {
                string dropped = State.Staff.TrimHours(e);
                if (dropped != "") Events.RaiseNotice(e.Name + " now works " + Balance.Hr.PartHours + " hours a day: " + dropped + " dropped.");
            }
            State.Staff.MarkTodayDirty();
            AfterScheduleChange();
            return true;
        }

        /// <summary>The "Renew" switch: off means they leave when the contract ends.</summary>
        public bool SetRenew(string empId, bool on)
        {
            Employee e = State.Staff.Find(empId);
            if (HrPersonReason(e, "Family has no contract.") != null) return false;
            e.Renew = on;
            return true;
        }

        /// <summary>What letting this person go costs right now: one day's pay, at least $10 (0 before HR unlocks, and for someone who already gave notice).</summary>
        public double LetGoFee(string empId)
        {
            Employee e = State.Staff.Find(empId);
            if (e == null || e.IsRelative || e.IsTemp || !HrUnlocked || e.ContractDays <= 0 || e.NoticeDays > 0) return 0.0;
            return Math.Max(Balance.Hr.MinFee, Contracts.MaxHours(e) * e.Wage);
        }

        /// <summary>One midnight off the contract: renew it, or the person leaves (no fee, nobody is upset).</summary>
        private void ContractMidnight(Employee e)
        {
            e.ContractDays--;
            if (e.ContractDays > 0) return;
            if (e.Renew)
            {
                e.ContractDays = Balance.Hr.ContractDays;
                Stats.ContractsRenewed++;
                Stats.StaffLines.Add(e.Name + "'s contract renewed for " + Balance.Hr.ContractDays + " days.");
                return;
            }
            if (e.TrainSkill != "") RefundTraining(e);
            State.Staff.LetGo(e.Id, false);
            SyncStand();
            string text = e.Name + "'s contract ended. They have left.";
            Events.RaiseNotice(text);
            Stats.StaffLines.Add(text);
        }

        // ---------- training ----------

        public string TrainBlockReason(string empId, string skill)
        {
            Employee e = State.Staff.Find(empId);
            string r = HrPersonReason(e, "Family learns on the job.");
            if (r != null) return r;
            int k = Skills.Index(skill);
            if (k < 0) return "Unknown skill.";
            if (Phase != DayPhase.Open) return "You can only book training during the day.";
            if ((k == 0 ? e.Cook : k == 1 ? e.Service : e.Charm) >= Balance.Staff.SkillMax) return Skills.Names[k] + " is already " + Balance.Staff.SkillMax + ".";
            if (e.InTraining) return e.Name + " is at training today.";
            if (State.Trips.Away(e.Id, State.Day + 1)) return e.Name + " is on a trip tomorrow.";   // step 11.3
            if (e.TrainSkill != "") return "Training is already booked.";
            if (e.ForcedRest > (e.RestToday == 3 ? 1 : 0)) return e.Name + " is resting tomorrow (burned out).";
            if (e.NoticeDays > 0) return e.Name + " has handed in their notice.";
            if (e.AtStand) return e.Name + " runs the stand.";
            if (e.OnTruck) return e.Name + " is on the truck today.";   // step 4.1
            if (State.Wallet.Cash < 0 || !State.Wallet.CanAfford(Balance.Hr.TrainingCost)) return "Not enough cash.";
            return null;
        }

        /// <summary>Book a training day for tomorrow (paid now).</summary>
        public bool BookTraining(string empId, string skill)
        {
            if (TrainBlockReason(empId, skill) != null) return false;
            Employee e = State.Staff.Find(empId);
            State.Wallet.Spend(Balance.Hr.TrainingCost);
            State.Ledger.Equipment += Balance.Hr.TrainingCost;
            e.TrainSkill = skill;
            Events.RaiseNotice(e.Name + " trains " + Skills.Names[Skills.Index(skill)] + " tomorrow.");
            return true;
        }

        public string CancelTrainingBlockReason(string empId)
        {
            Employee e = State.Staff.Find(empId);
            string r = HrPersonReason(e, "Family learns on the job.");
            if (r != null) return r;
            if (e.TrainSkill == "" || e.InTraining) return "No training is booked.";
            return null;
        }

        /// <summary>Cancel a booking made today: the money comes back.</summary>
        public bool CancelTraining(string empId)
        {
            if (CancelTrainingBlockReason(empId) != null) return false;
            RefundTraining(State.Staff.Find(empId));
            return true;
        }

        private void RefundTraining(Employee e)
        {
            e.TrainSkill = "";
            State.Wallet.Add(Balance.Hr.TrainingCost);
            State.Ledger.Equipment -= Balance.Hr.TrainingCost;
            Events.RaiseNotice(e.Name + "'s training is cancelled. " + Wallet.Money(Balance.Hr.TrainingCost) + " back.");
        }

        // ---------- the HR office ----------

        public int HrLevel { get { return State.Staff.HrLevel; } }

        public string HrLevelBlockReason()
        {
            if (Phase == DayPhase.GameOver) return "The bank has closed the stand.";
            if (!HrUnlocked) return HrLockedText;
            if (State.Staff.HrLevel >= Balance.Hr.MaxLevel) return "The HR office is at the top level.";
            if (State.Wallet.Cash < 0 || !State.Wallet.CanAfford(Balance.Hr.LevelCost)) return "Not enough cash.";
            return null;
        }

        public bool BuyHrLevel()
        {
            if (HrLevelBlockReason() != null) return false;
            State.Wallet.Spend(Balance.Hr.LevelCost);
            State.Ledger.Equipment += Balance.Hr.LevelCost;
            State.Staff.HrLevel++;
            Events.RaiseNotice("HR office is now level " + State.Staff.HrLevel + ". Better people will apply.");
            return true;
        }
    }
}
