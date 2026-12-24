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
            VisualElement money = Ui.Card();
            VisualElement boxes = Ui.Big3(c,
                ("Cash", () => Ui.Money(c.Sim.Cash)),
                ("Loan still owed", () => Ui.Money(c.Sim.State.Bank.PrincipalLeft)),
                ("Cash not counting loans", () => Ui.Money(c.Sim.CashNotCountingLoans)));
            boxes.AddToClassList("mn-cash");
            Tooltip.Add(boxes[0], "All the money you have right now.");
            Tooltip.Add(boxes[1], "What you still have to pay back to the bank (not counting interest).");
            Tooltip.Add(boxes[2], "Your cash minus what you owe. This is what goals and the bigger venue look at.");
            c.Class(boxes[0], "mn-red", () => c.Sim.Cash < 0);
            money.Add(boxes);
            root.Add(money);

            VisualElement warn = Ui.Card("card-warn");
            warn.Add(Ui.Text("In the red since last night. Be above $0 at midnight tonight or the stand goes bankrupt and the game is over.", "t-wrap", "t-bad"));
            c.Visible(warn, () => c.Sim.State.Bank.RedNights > 0);
            root.Add(warn);

            VisualElement cur = Ui.Card("card-tip");
            Label title = Ui.BoldText("", "t-big", "t-wrap");
            c.Text(title, () => { Bank b = c.Sim.State.Bank; return b.HasLoan ? b.Loan.Name + ": " + b.NightsLeft + " of " + b.Loan.Nights + " nights left" : ""; });
            cur.Add(title);
            VisualElement bar = Ui.Bar(0f, "good");
            bar.AddToClassList("mn-paid");
            c.BarValue(bar, () => { Bank b = c.Sim.State.Bank; return b.HasLoan ? 1f - b.NightsLeft / (float)b.Loan.Nights : 0f; });
            cur.Add(bar);
            Label pay = Ui.Text("", "t-small", "t-wrap");
            c.Text(pay, () =>
            {
                Bank b = c.Sim.State.Bank;
                return b.HasLoan ? "Paid back " + Ui.Money(b.Loan.Amount - b.PrincipalLeft) + " of " + Ui.Money(b.Loan.Amount) + ". " + Ui.Money(b.Loan.NightlyPayment) + " is taken every night at midnight." : "";
            });
            cur.Add(pay);
            Button off = AskBtn(c, "primary", () => "Pay back " + Ui.Money(c.Sim.State.Bank.PrincipalLeft) + " now",
                () => "Pay " + Ui.Money(c.Sim.State.Bank.PrincipalLeft) + "?", () => c.Sim.PayOffLoan());
            Tooltip.Add(off, "Pay back what you still owe right now. You skip the interest that is left.");
            VisualElement offWhy = Ui.Why(c, off, () => c.Sim.State.Wallet.CanAfford(c.Sim.State.Bank.PrincipalLeft) ? null : "You do not have enough cash to pay the loan off yet.");
            offWhy.style.alignSelf = Align.FlexStart;
            cur.Add(offWhy);
            c.Visible(cur, () => c.Sim.State.Bank.HasLoan);
            root.Add(cur);

            root.Add(Ui.SectionTitle("Loans on offer"));
            VisualElement loans = Ui.El("mn-loans");
            for (int i = 0; i < Catalog.Loans.Length; i++)
            {
                LoanDef l = Catalog.Loans[i];
                string id = l.Id;
                VisualElement card = Ui.Card("mn-loan");
                card.Add(Ui.BoldText(l.Name, "t-wrap"));
                card.Add(Ui.Text("You get", "t-small", "t-soft"));
                card.Add(Ui.TitleText(Ui.Money(l.Amount), "mn-amount"));
                card.Add(Ui.Text("You pay " + Ui.Money(l.NightlyPayment) + " a night for " + l.Nights + " nights.", "t-small", "t-wrap"));
                Label total = Ui.Text("Total " + Ui.Money(l.TotalPaid) + " (" + Mathf.RoundToInt((float)(l.Rate * 100)) + "% interest).", "t-small", "t-soft", "t-wrap");
                Tooltip.Add(total, "Each midnight the nightly payment is taken from your cash. The total includes the interest.");
                card.Add(total);
                card.Add(Ui.Spacer());
                Button borrow = ConfirmBtn(c, "Borrow", "Borrow " + Ui.Money(l.Amount) + "?", "warm", () => c.Sim.TakeLoan(id));
                Tooltip.Add(borrow, "Get " + Ui.Money(l.Amount) + " in cash right now.");
                card.Add(Ui.Why(c, borrow, () => c.Sim.LoanBlockReason(id)));
                loans.Add(card);
            }
            root.Add(loans);
            Label rules = Ui.Note("One loan at a time. Below $0 at midnight two nights in a row means bankruptcy.");
            Tooltip.Add(rules, "You cannot buy anything while below $0, but you can borrow.");
            root.Add(rules);
        }
    }
}
