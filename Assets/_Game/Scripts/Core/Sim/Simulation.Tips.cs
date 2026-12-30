using System;

namespace Cafe.Core
{
    /// <summary>Tips all day: guests who loved their visit leave a tip when they go. The rush hour's tips (step 11.1) come on top.</summary>
    public sealed partial class Simulation
    {
        /// <summary>Not in challenges: their medals were set without tips.</summary>
        private bool TipsOn { get { return !ModeRules.ChecksWithoutTips && !Mode.IsChallenge; } }

        /// <summary>What a guest with this unrounded rating tips on an order that costs this much: the happier, the more. No dice.</summary>
        internal static double HappyTipFor(double score, double menuBill)
        {
            if (score < Balance.Tips.FromScore - 1e-9) return 0.0;
            double k = Math.Min(1.0, (score - Balance.Tips.FromScore) / (Balance.Tips.FullScore - Balance.Tips.FromScore));
            double tip = menuBill * (Balance.Tips.LowShare + (Balance.Tips.HighShare - Balance.Tips.LowShare) * k);
            return Math.Round(tip / Balance.Tips.RoundTo) * Balance.Tips.RoundTo;
        }

        /// <summary>Called once, when the guest has rated the visit.</summary>
        internal void HappyTip(Guest g)
        {
            if (TipsOn && !g.Mistake) AddTip(g, HappyTipFor(g.RawScore, g.MenuBill));
        }

        private void AddTip(Guest g, double tip)
        {
            if (tip <= 0) return;
            State.Wallet.Add(tip);
            State.Ledger.Tips += tip;
            Events.RaiseTipped(g, tip);
        }
    }
}
