using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Bank window: cash, the current loan, and the loans on offer.
    public static partial class GameWindows
    {
        private static string SigBank()
        {
            Bank b = Sim.State.Bank;
            return (b.LoanId ?? "") + "|" + b.RedNights;
        }

        private static void BuildBank(UiCtx c, VisualElement root)
        {
            root.Add(Ui.SectionTitle("Your money"));
            VisualElement money = Ui.Card();
            Label cash = Ui.KeyValue(money, "Cash", Ui.Money(c.Sim.Cash), "All the money you have right now.");
            c.Text(cash, () => Ui.Money(c.Sim.Cash));
            c.Class(cash, "t-bad", () => c.Sim.Cash < 0);
            Label owed = Ui.KeyValue(money, "Loan still owed", Ui.Money(c.Sim.State.Bank.PrincipalLeft), "What you still have to pay back to the bank (not counting interest).");
            c.Text(owed, () => Ui.Money(c.Sim.State.Bank.PrincipalLeft));
            Label net = Ui.KeyValue(money, "Cash not counting loans", Ui.Money(c.Sim.CashNotCountingLoans), "Your cash minus what you owe. This is what goals and the bigger venue look at.");
            c.Text(net, () => Ui.Money(c.Sim.CashNotCountingLoans));
            root.Add(money);

            VisualElement warn = Ui.Card("card-warn");
            warn.style.marginTop = 6;
            warn.Add(Ui.Text("In the red since last night. Be above $0 at midnight tonight or the stand goes bankrupt and the game is over.", "t-wrap", "t-bad"));
            c.Visible(warn, () => c.Sim.State.Bank.RedNights > 0);
            root.Add(warn);

            VisualElement cur = Ui.Card("card-tip");
            cur.style.marginTop = 6;
            Label title = Ui.BoldText("", "t-big");
            c.Text(title, () => { Bank b = c.Sim.State.Bank; return b.HasLoan ? b.Loan.Name + " - " + b.NightsLeft + " of " + b.Loan.Nights + " nights left" : ""; });
            cur.Add(title);
            Label pay = Ui.Text("", "t-small", "t-soft", "t-wrap");
            c.Text(pay, () => c.Sim.State.Bank.HasLoan ? "You pay " + Ui.Money(c.Sim.State.Bank.Loan.NightlyPayment) + " every night at midnight." : "");
            cur.Add(pay);
            Button off = Ui.Btn("", () => c.Sim.PayOffLoan(), "primary");
            off.style.marginLeft = 0;
            off.style.marginTop = 6;
            off.style.alignSelf = Align.FlexStart;
            c.BtnText(off, () => "Pay off " + Ui.Money(c.Sim.State.Bank.PrincipalLeft) + " (skips the interest left)");
            c.Enabled(off, () => c.Sim.State.Wallet.CanAfford(c.Sim.State.Bank.PrincipalLeft));
            Tooltip.Add(off, () => c.Sim.State.Wallet.CanAfford(c.Sim.State.Bank.PrincipalLeft)
                ? "Pay back what you still owe right now. You skip the interest that is left."
                : "You do not have enough cash to pay the loan off yet.");
            cur.Add(off);
            c.Visible(cur, () => c.Sim.State.Bank.HasLoan);
            root.Add(cur);

            root.Add(Ui.SectionTitle("Loans on offer"));
            for (int i = 0; i < Catalog.Loans.Length; i++)
            {
                LoanDef l = Catalog.Loans[i];
                string id = l.Id;
                VisualElement card = Ui.Card();
                card.style.marginBottom = 6;
                VisualElement head = Ui.Row();
                Label name = Ui.BoldText(l.Name + " " + Ui.Money(l.Amount), "t-big");
                name.style.flexGrow = 1;
                head.Add(name);
                Button borrow = ReasonBtn(c, "Borrow", () => c.Sim.TakeLoan(id), () => c.Sim.LoanBlockReason(id), "warm", "Get " + Ui.Money(l.Amount) + " in cash right now.");
                head.Add(borrow);
                card.Add(head);
                Label detail = Ui.Text(Ui.Money(l.NightlyPayment) + " a night for " + l.Nights + " nights = " + Ui.Money(l.TotalPaid) + " (" + Mathf.RoundToInt((float)(l.Rate * 100)) + "% interest)", "t-small", "t-soft", "t-wrap");
                Tooltip.Add(detail, "Each midnight the nightly payment is taken from your cash. The total includes the interest.");
                card.Add(detail);
                Label why = Ui.Text("", "t-small", "t-bad", "t-wrap");
                c.Text(why, () => c.Sim.LoanBlockReason(id) ?? "");
                c.Visible(why, () => c.Sim.LoanBlockReason(id) != null);
                card.Add(why);
                root.Add(card);
            }
            root.Add(Ui.Note("One loan at a time. If your cash is below $0 at midnight two nights in a row, the stand goes bankrupt. You cannot buy anything while below $0, but you can borrow."));
        }
    }
}
