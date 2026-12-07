using System.Text;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // "Money trouble" (step 1.6): after the first night in the red the end-of-day report opens with a few ways out.
    public static partial class GameWindows
    {
        private static string SigReport()
        {
            Simulation sim = Sim;
            StringBuilder sb = new StringBuilder();
            sb.Append(sim.Day).Append('|').Append(sim.RescueOpen).Append('|').Append(sim.State.Bank.HasLoan).Append('|').Append(sim.Rescue.FamilyLoanLeft);
            for (int i = 0; i < Balance.Rescue.Sellable.Length; i++) if (sim.Owns(Balance.Rescue.Sellable[i])) sb.Append(',').Append(Balance.Rescue.Sellable[i]);
            return sb.ToString();
        }

        private static void BuildRescueCard(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            if (!sim.RescueOpen) return;
            VisualElement card = Ui.Card("card-warn");
            card.style.marginTop = 6;
            card.Add(Ui.BoldText("Money trouble", "t-big"));
            card.Add(Ui.Text("You are " + Ui.Money(-sim.Cash) + " in the red. One more night below $0 and the stand is closed. Choose a way out, or press \"I'll manage\".", "t-wrap"));

            // sell equipment back
            System.Collections.Generic.List<UpgradeDef> owned = sim.SellableEquipment();
            card.Add(Ui.SectionTitle("Sell equipment back (half price)"));
            if (owned.Count == 0) card.Add(Ui.Note("You have no equipment to sell."));
            for (int i = 0; i < owned.Count; i++)
            {
                UpgradeDef u = owned[i];
                VisualElement row = Ui.Row("kv");
                row.Add(Ui.Bold(Ui.Text(u.Name)));
                Label cap = Ui.Text("sells for " + Ui.Money(sim.SellBackPrice(u.Id)), "t-soft", "t-small");
                cap.style.marginLeft = 10;
                cap.AddToClassList("grow");
                row.Add(cap);
                Button sell = Ui.Btn("Sell", () => { sim.SellBack(u.Id); UiRoot.MarkDirty(); });
                sell.AddToClassList("btn-small");
                Tooltip.Add(sell, "You get half of what it cost. It is gone: anything that needs it comes off the menu.");
                row.Add(sell);
                card.Add(row);
            }

            // loans
            card.Add(Ui.SectionTitle("Borrow"));
            string eb = sim.EmergencyLoanBlockReason();
            Button emergency = Ui.Btn("Emergency loan: $300 from the bank", () => { sim.TakeEmergencyLoan(); UiRoot.MarkDirty(); });
            emergency.SetEnabled(eb == null);
            Tooltip.Add(emergency, eb ?? "The bank's small loan: $300 now, paid back over 10 nights with 15% interest.");
            card.Add(emergency);
            string fb = sim.FamilyLoanBlockReason();
            Button family = Ui.Btn("Family loan: $200, no interest", () => { sim.TakeFamilyLoan(); UiRoot.MarkDirty(); });
            family.style.marginTop = 4;
            family.SetEnabled(fb == null);
            Tooltip.Add(family, fb ?? "Your relative lends $200. You pay back $20 a night from 3 nights later, only on nights you end above $20.");
            card.Add(family);

            Button manage = Ui.Btn("I'll manage", () => { sim.DeclineRescue(); UiRoot.MarkDirty(); }, "primary");
            manage.style.marginTop = 8;
            card.Add(manage);
            root.Add(card);
        }
    }
}
