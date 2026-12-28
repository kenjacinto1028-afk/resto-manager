using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for step 6.18 part B: "Confirm purchases" in the Shop. See docs/specs/6.18-screens-hiring-hours.md.</summary>
    internal static partial class Program
    {
        private static void CheckPurchases()
        {
            Simulation sim = BSim(9150);
            sim.EnterShop();
            double c0 = sim.Cash;
            int a = sim.Place("table_bistro", 8.0, 0.0, 0);
            Check("6.18: a purchase is pending, with its price", a > 0 && sim.ShopPending == 1 && Near(sim.ShopPendingCost, 180, 1e-9), sim.ShopPending + " " + F(sim.ShopPendingCost));
            sim.Turn(a);
            int b = sim.Place("plant_pot", 5.0, -1.5, 0);
            Check("6.18: turning is free and not counted; a second purchase is", b > 0 && sim.ShopPending == 2 && Near(sim.ShopPendingCost, c0 - sim.Cash, 1e-9), sim.ShopPending + " " + F(sim.ShopPendingCost));
            string why = sim.CancelPending();
            Check("6.18: cancel gives back exactly the cash and the ledger", why == null && Near(sim.Cash, c0, 1e-9) && Near(sim.State.Ledger.Equipment, 0, 1e-9)
                && sim.State.Furniture.ByUid(a) == null && sim.State.Furniture.ByUid(b) == null && sim.ShopPending == 0 && Near(sim.ShopPendingCost, 0, 1e-9), why + " " + F(sim.Cash));
            Check("6.18: a cancelled purchase redone is pending again", sim.Redo() && sim.ShopPending == 1 && Near(sim.ShopPendingCost, 180, 1e-9), F(sim.ShopPendingCost));

            sim.ConfirmPending();
            Check("6.18: confirmed: nothing pending, undo still works", sim.ShopPending == 0 && Near(sim.ShopPendingCost, 0, 1e-9) && sim.CanUndo, "");
            sim.Turn(a);
            Check("6.18: a free change alone needs no confirm", sim.ShopPending == 0 && sim.CancelPending() == null && sim.State.Furniture.ByUid(a) != null && sim.State.Furniture.ByUid(a).Rot != 0, "");
            sim.Undo();
            while (sim.State.Furniture.ByUid(a) != null && sim.Undo()) { }
            Check("6.18: undo below the mark gives the money back and leaves nothing pending", Near(sim.Cash, c0, 1e-9) && sim.ShopPending == 0, F(sim.Cash));
            sim.Redo();
            Check("6.18: ...and redo makes it pending again", sim.ShopPending == 1 && Near(sim.ShopPendingCost, 180, 1e-9), sim.ShopPending.ToString());

            sim.ConfirmPending();
            double c1 = sim.Cash;
            sim.Sell(a);
            Check("6.18: selling counts, as money back", sim.ShopPending == 1 && Near(sim.ShopPendingCost, c1 - sim.Cash, 1e-9) && sim.ShopPendingCost < 0, F(sim.ShopPendingCost));
            double sold = sim.Cash;
            sim.State.Wallet.Cash = 0;
            why = sim.CancelPending();
            Check("6.18: cancel stops with the reason when a change cannot be undone", why == "Not enough cash." && sim.ShopPending == 1 && sim.State.Furniture.ByUid(a) == null, why);
            sim.State.Wallet.Cash = sold;
            Check("6.18: ...and works once it can", sim.CancelPending() == null && Near(sim.Cash, c1, 1e-9) && sim.State.Furniture.ByUid(a) != null, F(sim.Cash));

            // the history is trimmed
            Simulation t = BSim(9151);
            t.EnterShop();
            double t0 = t.Cash;
            int bench = t.Place("bench", 7.75, 2.25, 0);
            int many = Balance.Build.HistoryMax + 10;
            for (int i = 0; i < many; i++) t.Recolour(bench, (i + 1) % 2);
            Check("6.18: pending changes are never trimmed away", t.ShopPending == many + 1 && Near(t.ShopPendingCost, t0 - t.Cash, 1e-9), t.ShopPending.ToString());
            Check("6.18: ...so cancel still gives everything back", t.CancelPending() == null && Near(t.Cash, t0, 1e-9) && t.State.Furniture.ByUid(bench) == null, F(t.Cash));
            while (t.Redo()) { }
            t.ConfirmPending();
            int undos = 0;
            while (t.Undo()) undos++;
            Check("6.18: after confirm the history is trimmed as before", undos == Balance.Build.HistoryMax && t.ShopPending == 0, undos.ToString());

            // the history is cleared (the Shop closed by force)
            Simulation e = BSim(9152);
            e.EnterShop();
            e.Place("bench", 7.75, 2.25, 0);
            double spent = e.Cash;
            e.ExitShop();
            Check("6.18: closing the Shop keeps what is pending bought", e.ShopPending == 0 && Near(e.Cash, spent, 1e-9) && e.Furniture.Count > 0, "");
            e.EnterShop();
            Check("6.18: a new visit starts with nothing pending", e.ShopPending == 0 && e.CancelPending() == null && Near(e.Cash, spent, 1e-9), "");
        }
    }
}
