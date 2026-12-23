using System.Text;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Kitchen window: prep ahead (the warmer) and the specials board.
    public static partial class GameWindows
    {
        private static string SigPrep()
        {
            Simulation sim = Sim;
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < Warmer.ItemIds.Length; i++)
            {
                string id = Warmer.ItemIds[i];
                if (!sim.OwnsItem(id)) continue;
                sb.Append(id).Append(sim.Warmer.Get(id).PrepAhead ? "+" : "-").Append(',');
            }
            sb.Append(sim.Phase);
            return sb.ToString();
        }

        private static string WarmerNow(Simulation sim, string id)
        {
            Tray t = sim.Warmer.Get(id);
            double fl = sim.FreshLimit(id);
            int fresh = 0;
            for (int k = 0; k < t.Items.Count; k++) if (t.Items[k].Age < fl) fresh++;
            string state = t.Count == 0 ? "empty" : (t.Count + " in the warmer: " + fresh + " fresh, " + (t.Count - fresh) + " getting old");
            return "Now: " + state + (t.Busy ? " (cooking one...)" : "");
        }

        private static void BuildPrep(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            root.Add(Ui.SectionTitle("Prep ahead"));
            bool any = false;
            for (int i = 0; i < Warmer.ItemIds.Length; i++)
            {
                string id = Warmer.ItemIds[i];
                if (!sim.OwnsItem(id)) continue;
                any = true;
                MenuItemDef d = Catalog.Item(id);

                VisualElement card = Ui.Card();
                card.style.marginBottom = 8;
                VisualElement head = Ui.Row();
                Label name = Ui.BoldText(d.Name, "t-big");
                name.style.flexGrow = 1;
                head.Add(name);
                VisualElement mode = Ui.Segmented(c, new[] { "Cook to order", "Prep ahead" },
                    k => c.Sim.Warmer.Get(id).PrepAhead == (k == 1),
                    k => c.Sim.SetPrepAhead(id, k == 1), true);
                Tooltip.Add(mode, "Cook to order: each hot item is made when a guest asks. Prep ahead: keep some ready in the warmer so guests are served at once (old food tastes worse).");
                head.Add(mode);
                card.Add(head);

                if (sim.Warmer.Get(id).PrepAhead)
                {
                    VisualElement target = Ui.Stepper(c,
                        () => c.Sim.Warmer.Get(id).Target.ToString(),
                        () => c.Sim.StepPrepTarget(id, -1),
                        () => c.Sim.StepPrepTarget(id, 1),
                        () => c.Sim.Warmer.Get(id).Target > Balance.Warmer.TargetMin,
                        () => c.Sim.Warmer.Get(id).Target < Balance.Warmer.TargetMax,
                        "Keep fewer", "Keep more");
                    card.Add(LabeledRow("Keep in warmer", target, "How many portions the kitchen tries to keep ready."));

                    VisualElement refill = Ui.Segmented(c, new[] { "When empty", "Keep topped up" },
                        k => c.Sim.Warmer.Get(id).Refill == (k == 0 ? Tray.RefillWhenEmpty : Tray.RefillTopUp),
                        k => c.Sim.SetPrepRefill(id, k == 0 ? Tray.RefillWhenEmpty : Tray.RefillTopUp), true);
                    card.Add(LabeledRow("Refill", refill, "When empty: cook a new batch only when the warmer runs out. Keep topped up: cook one whenever you are below the number you want."));
                }

                VisualElement now = Ui.Col("card-sunken");
                Label nowText = Ui.Text("", "t-small");
                c.Text(nowText, () => WarmerNow(c.Sim, id));
                now.Add(nowText);
                VisualElement bar = Ui.Bar(0f, "warm");
                bar.style.marginTop = 4;
                c.BarValue(bar, () =>
                {
                    Tray t = c.Sim.Warmer.Get(id);
                    float cap = t.PrepAhead ? Mathf.Max(1, t.Target) : Balance.Warmer.TargetMax;
                    return t.Count / cap;
                });
                now.Add(bar);
                Label fresh = Ui.Text("", "t-small", "t-soft");
                c.Text(fresh, () => "Fresh for " + (int)c.Sim.FreshLimit(id) + " min, thrown out after " + (int)c.Sim.TossLimit(id) + " min.");
                now.Add(fresh);
                Tooltip.Add(now, "How full the warmer is. Food is fresh for a while, then gets old: old food tastes worse and is finally thrown out.");
                card.Add(now);
                root.Add(card);
            }
            if (!any) root.Add(Ui.Note("Nothing on your menu can be prepped yet."));
            root.Add(Ui.Note("Prepped food is served at once. Old food tastes worse and is thrown out. No prepping in the last 30 min."));
        }

        private static void BuildSpecials(UiCtx c, VisualElement root)
        {
            root.Add(Ui.SectionTitle("Specials board"));
            VisualElement mode = Ui.Segmented(c, new[] { "Leftovers become specials", "Throw leftovers out" },
                k => c.Sim.Specials.On == (k == 0),
                k => c.Sim.SetSpecialsOn(k == 0));
            Tooltip.Add(mode, "What happens to hot dogs and fries left in the warmer when you close.");
            root.Add(mode);

            string[] ids = { Catalog.SpecialDog, Catalog.SpecialFries };
            string[] names = { "Chili dog", "Loaded fries" };
            for (int i = 0; i < ids.Length; i++)
            {
                string id = ids[i];
                VisualElement card = Ui.Card();
                card.style.marginTop = 8;
                VisualElement row = Ui.Row();
                Label n = Ui.BoldText(names[i], "t-big");
                n.style.flexGrow = 1;
                row.Add(n);
                row.Add(Ui.Stepper(c,
                    () => Ui.Money(c.Sim.Specials.PriceOf(id)),
                    () => c.Sim.StepSpecialPrice(id, -1),
                    () => c.Sim.StepSpecialPrice(id, 1),
                    () => c.Sim.Specials.PriceOf(id) > Balance.Specials.MinPrice + 1e-9,
                    () => c.Sim.Specials.PriceOf(id) < Balance.Specials.MaxPrice - 1e-9 && c.Sim.PriceUpBlockReason(c.Sim.Specials.PriceOf(id)) == null,
                    "Cheaper", "Pricier"));
                card.Add(row);
                Label left = Ui.Text("", "t-small", "t-soft");
                c.Text(left, () => (id == Catalog.SpecialFries ? c.Sim.Specials.Fries : c.Sim.Specials.Dog) + " on the board today");
                Tooltip.Add(left, "How many of this special are ready to sell today.");
                card.Add(left);
                if (id == Catalog.SpecialFries) c.Visible(card, () => c.Sim.HasFryer);
                root.Add(card);
            }
            root.Add(Ui.Note("Hot dogs and fries still in the warmer at closing are kept and sold tomorrow as cheap specials (about 4 in 10 guests pick one). Unsold specials are thrown out at the next closing. Burgers are always thrown out."));
        }
    }
}
