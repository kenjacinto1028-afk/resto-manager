using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>What the game-over screen shows.</summary>
    public sealed class GameOverStats
    {
        public int Day;
        public int GuestsServed;
        public int BestDay;
        public double TotalEarned;
        public int Achievements;
    }

    /// <summary>
    /// Bankruptcy rescue (step 1.6, UNITY-PLAN C13, spec docs/specs/1.6-bankruptcy-rescue.md). The rule stays: below $0 at midnight
    /// two nights in a row is game over. After the first red night the end-of-day screen offers "Money trouble": sell
    /// equipment back, an emergency small loan, a family loan, or "I'll manage". No dice.
    /// </summary>
    public sealed partial class Simulation
    {
        private bool _rescueOpen;

        public RescueState Rescue { get { return State.Rescue; } }

        /// <summary>The "Money trouble" moment is waiting on the end-of-day screen.</summary>
        public bool RescueOpen { get { return _rescueOpen && Phase == DayPhase.Midnight; } }

        /// <summary>Stats for the game-over screen.</summary>
        public GameOverStats GameOverInfo()
        {
            return new GameOverStats
            {
                Day = DaysPlayed, GuestsServed = State.LifetimeServed, BestDay = State.BestDayServed,
                TotalEarned = State.Rescue.TotalEarned, Achievements = State.Progress.EarnedCount
            };
        }

        // ---------- sell back ----------

        /// <summary>Equipment you own that can be sold back (recipes cannot).</summary>
        public List<UpgradeDef> SellableEquipment()
        {
            List<UpgradeDef> l = new List<UpgradeDef>();
            for (int i = 0; i < Balance.Rescue.Sellable.Length; i++)
            {
                UpgradeDef u = Catalog.Upgrade(Balance.Rescue.Sellable[i]);
                if (u != null && Owns(u.Id)) l.Add(u);
            }
            return l;
        }

        public double SellBackPrice(string upgradeId)
        {
            UpgradeDef u = Catalog.Upgrade(upgradeId);
            return u == null ? 0.0 : (IsEquipment(u) ? BuildCost(u.Price) : u.Price) * Balance.Rescue.SellBackFactor;
        }

        public string SellBackBlockReason(string upgradeId)
        {
            if (!RescueOpen) return "Selling back is only offered in Money trouble.";
            if (Array.IndexOf(Balance.Rescue.Sellable, upgradeId) < 0) return "Recipes cannot be sold back.";
            if (!Owns(upgradeId)) return "You do not own this.";
            return null;
        }

        /// <summary>Sell a piece of equipment for 50% of its price. It is gone (menu items that need it go off the menu).</summary>
        public bool SellBack(string upgradeId)
        {
            if (SellBackBlockReason(upgradeId) != null) return false;
            UpgradeDef u = Catalog.Upgrade(upgradeId);
            State.Wallet.Add(SellBackPrice(upgradeId));
            State.Owned.Remove(upgradeId);
            if (upgradeId == Catalog.UpTable) SellExtraTableItem();   // step 3.1: one spare table or bench goes
            if (upgradeId == Catalog.UpFryer) SyncMachines();          // step 3.3: the fryer machine goes with it
            State.Rescue.Belt = true;
            Events.RaiseNotice(u.Name + " sold for " + Wallet.Money(SellBackPrice(upgradeId)) + ".");
            return true;
        }

        // ---------- loans ----------

        /// <summary>Why the emergency small loan cannot be taken, or null.</summary>
        public string EmergencyLoanBlockReason()
        {
            if (!RescueOpen) return "Only in Money trouble.";
            return LoanBlockReason(Catalog.LoanSmall);
        }

        public bool TakeEmergencyLoan()
        {
            if (EmergencyLoanBlockReason() != null) return false;
            if (!TakeLoan(Catalog.LoanSmall)) return false;
            State.Rescue.Belt = true;
            _rescueOpen = false;
            return true;
        }

        public string FamilyLoanBlockReason()
        {
            if (!RescueOpen) return "Only in Money trouble.";
            if (Rules.NoLoans) return RulesSay + " no loans.";   // step 7.3
            if (State.Rescue.FamilyLoanLeft > 0) return "You still owe your relative.";
            return null;
        }

        /// <summary>$200 with no interest; paid back $20 a night from 3 nights later, only when the night ends above $20.</summary>
        public bool TakeFamilyLoan()
        {
            if (FamilyLoanBlockReason() != null) return false;
            State.Wallet.Add(Balance.Rescue.FamilyAmount);
            State.Ledger.Borrowed += Balance.Rescue.FamilyAmount;
            State.Rescue.FamilyLoanLeft = Balance.Rescue.FamilyAmount;
            State.Rescue.FamilyLoanStartsDay = State.Day + Balance.Rescue.FamilyStartsAfterNights;
            State.Rescue.FamilyLoanTaken = true;
            State.Rescue.Belt = true;
            _rescueOpen = false;
            Events.RaiseNotice("Your relative lends you " + Wallet.Money(Balance.Rescue.FamilyAmount) + ", no interest. Pay it back when you can.");
            return true;
        }

        /// <summary>"I'll manage": close the moment.</summary>
        public void DeclineRescue() { _rescueOpen = false; }

        /// <summary>Done choosing (after selling): close the moment.</summary>
        public void CloseRescue() { _rescueOpen = false; }

        // ---------- midnight hooks ----------

        /// <summary>Midnight, before the bankrupt check: the family loan takes its $20 on a good night.</summary>
        private void RescueRepay()
        {
            RescueState r = State.Rescue;
            if (r.FamilyLoanLeft <= 0 || State.Day < r.FamilyLoanStartsDay) return;
            if (State.Wallet.Cash <= Balance.Rescue.FamilyMinCash) return;
            double pay = Math.Min(Balance.Rescue.FamilyPerNight, r.FamilyLoanLeft);
            State.Wallet.Spend(pay);
            State.Ledger.LoanPayment += pay;
            State.Ledger.LoanPrincipalPaid += pay;
            r.FamilyLoanLeft -= pay;
            if (r.FamilyLoanLeft < 1e-9) r.FamilyLoanLeft = 0;
        }

        /// <summary>Midnight, after the bankrupt check: open Money trouble on the first red night of a streak.</summary>
        private void RescueAfterCheck(bool over)
        {
            RescueState r = State.Rescue;
            r.TotalEarned += State.Ledger.Sales;
            _rescueOpen = false;
            if (State.Bank.RedNights == 0) r.Offered = false;
            else if (!over && State.Bank.RedNights == 1 && !r.Offered)
            {
                r.Offered = true;
                _rescueOpen = true;
            }
        }

        private void RescuePaper()
        {
            if (!State.Rescue.Belt || _rescueOpen) return;
            State.Rescue.Belt = false;
            LastReport.News.Add(new NewsStory { Section = "Around town", Headline = "Corner stand tightens its belt", Text = "The little stand on the corner is watching every dollar this week. Regulars say the coffee smells the same as ever." });
        }
    }
}
