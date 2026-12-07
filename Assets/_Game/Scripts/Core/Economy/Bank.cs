using System;

namespace Cafe.Core
{
    /// <summary>
    /// Loans and bankruptcy (RULES §21). One loan at a time. Every midnight the nightly payment
    /// (principal + interest) is taken from cash. Paying off early costs only the principal still
    /// owed. Cash below $0 at midnight twice in a row is game over.
    /// </summary>
    public sealed class Bank
    {
        /// <summary>Id of the current loan, or null when you owe nothing.</summary>
        public string LoanId;
        /// <summary>Nights of payments still to go.</summary>
        public int NightsLeft;
        /// <summary>How many midnights in a row cash has been below $0.</summary>
        public int RedNights;
        /// <summary>How many loans were ever taken (information).</summary>
        public int LoansTaken;

        public LoanDef Loan { get { return Catalog.Loan(LoanId); } }
        public bool HasLoan { get { return Loan != null && NightsLeft > 0; } }

        /// <summary>Principal still owed = amount x nights left / total nights.</summary>
        public double PrincipalLeft
        {
            get
            {
                LoanDef l = Loan;
                return l == null ? 0.0 : l.Amount * NightsLeft / l.Nights;
            }
        }

        /// <summary>Nightly payment of the current loan (0 when none).</summary>
        public double NightlyPayment { get { LoanDef l = Loan; return l == null ? 0.0 : l.NightlyPayment; } }

        /// <summary>Cash without counting borrowed money (used by goals and the bigger venue).</summary>
        public double CashNotCountingLoans(double cash) { return cash - PrincipalLeft; }

        /// <summary>Is this loan offered right now? Returns null if yes, otherwise the reason text.</summary>
        public string LockedReason(LoanDef def, int day, int chaptersCompleted)
        {
            if (def.Id == Catalog.LoanBusiness && day < Balance.Bank.BusinessLoanFromDay) return "Locked: from day " + Balance.Bank.BusinessLoanFromDay + ".";
            if (def.Id == Catalog.LoanExpansion && chaptersCompleted < Balance.Bank.ExpansionLoanChaptersNeeded) return "Locked: needs Chapter 1 done.";
            return null;
        }

        /// <summary>Take a loan: the money arrives at once. Returns false if not allowed.</summary>
        public bool Take(LoanDef def, int day, int chaptersCompleted, Wallet wallet, Ledger ledger)
        {
            if (def == null || HasLoan) return false;
            if (LockedReason(def, day, chaptersCompleted) != null) return false;
            LoanId = def.Id;
            NightsLeft = def.Nights;
            LoansTaken++;
            wallet.Add(def.Amount);
            ledger.Borrowed += def.Amount;
            return true;
        }

        /// <summary>Pay the loan off early: you pay only the principal still owed. False if you cannot afford it.</summary>
        public bool PayOff(Wallet wallet, Ledger ledger)
        {
            if (!HasLoan) return false;
            double owed = PrincipalLeft;
            if (!wallet.CanAfford(owed)) return false;
            wallet.Spend(owed);
            ledger.LoanPayment += owed;
            ledger.LoanPrincipalPaid += owed;
            LoanId = null;
            NightsLeft = 0;
            return true;
        }

        /// <summary>Called at midnight: take tonight's payment from cash (before the bankrupt check).</summary>
        public void PayNight(Wallet wallet, Ledger ledger)
        {
            LoanDef l = Loan;
            if (l == null || NightsLeft <= 0) return;
            double pay = l.NightlyPayment;
            wallet.Spend(pay);
            ledger.LoanPayment += pay;
            ledger.LoanPrincipalPaid += l.Amount / l.Nights;
            NightsLeft--;
            if (NightsLeft <= 0) { LoanId = null; NightsLeft = 0; }
        }

        /// <summary>Called at midnight after the payment. Returns true when the game is over.</summary>
        public bool CheckBankrupt(double cash)
        {
            RedNights = cash < 0 ? RedNights + 1 : 0;
            return RedNights >= Balance.Bank.RedNightsForGameOver;
        }

        public void Save(SaveState s)
        {
            s.Bank.LoanId = HasLoan ? LoanId : null;
            s.Bank.PrincipalLeft = HasLoan ? PrincipalLeft : 0.0;
            s.Bank.NightsLeft = HasLoan ? NightsLeft : 0;
            s.Bank.RedNights = RedNights;
            s.Bank.LoansTaken = LoansTaken;
        }

        public void Load(SaveState s)
        {
            LoanId = Catalog.Loan(s.Bank.LoanId) != null ? s.Bank.LoanId : null;
            NightsLeft = LoanId == null ? 0 : s.Bank.NightsLeft;
            RedNights = s.Bank.RedNights;
            LoansTaken = s.Bank.LoansTaken;
        }
    }
}
