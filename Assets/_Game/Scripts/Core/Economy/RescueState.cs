using System;

namespace Cafe.Core
{
    /// <summary>
    /// What the bankruptcy rescue remembers (step 1.6): the interest-free family loan, whether the "Money trouble"
    /// moment was already offered in this red streak, and the money earned in total (for the game-over screen).
    /// Saved in the optional "rescue" block.
    /// </summary>
    public sealed class RescueState
    {
        /// <summary>Money still owed to the relative (0 = nothing).</summary>
        public double FamilyLoanLeft;
        /// <summary>The first night (day number at midnight) a repayment is taken.</summary>
        public int FamilyLoanStartsDay;
        /// <summary>A family loan was taken at some point. Phase 2 will use this for the relative's morale (-10).</summary>
        public bool FamilyLoanTaken;
        /// <summary>The Money trouble moment was shown in this streak of red nights.</summary>
        public bool Offered;
        /// <summary>Tomorrow night's paper prints "Corner stand tightens its belt".</summary>
        public bool Belt;
        /// <summary>All sales money ever earned.</summary>
        public double TotalEarned;

        public bool IsDefault { get { return FamilyLoanLeft <= 0 && FamilyLoanStartsDay == 0 && !FamilyLoanTaken && !Offered && !Belt && TotalEarned <= 0; } }

        internal void Save(SaveState s)
        {
            s.Rescue = IsDefault ? null : new RescueSave
            {
                FamilyLoanLeft = FamilyLoanLeft, FamilyLoanStartsDay = FamilyLoanStartsDay, FamilyLoanTaken = FamilyLoanTaken,
                RescueOffered = Offered, Belt = Belt, TotalEarned = TotalEarned
            };
        }

        internal void Load(SaveState s)
        {
            FamilyLoanLeft = 0; FamilyLoanStartsDay = 0; FamilyLoanTaken = false; Offered = false; Belt = false; TotalEarned = 0;
            if (s.Rescue == null) return;
            double left = double.IsNaN(s.Rescue.FamilyLoanLeft) ? 0 : s.Rescue.FamilyLoanLeft;
            FamilyLoanLeft = Math.Max(0.0, Math.Min(Balance.Rescue.FamilyAmount, left));
            FamilyLoanStartsDay = Math.Max(0, s.Rescue.FamilyLoanStartsDay);
            FamilyLoanTaken = s.Rescue.FamilyLoanTaken || FamilyLoanLeft > 0;
            Offered = s.Rescue.RescueOffered;
            Belt = s.Rescue.Belt;
            TotalEarned = double.IsNaN(s.Rescue.TotalEarned) ? 0 : Math.Max(0.0, s.Rescue.TotalEarned);
        }
    }
}
