using System;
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

        private static int WarmerFresh(Simulation sim, string id)
        {
            Tray t = sim.Warmer.Get(id);
            double fl = sim.FreshLimit(id);
            int fresh = 0;
            for (int k = 0; k < t.Items.Count; k++) if (t.Items[k].Age < fl) fresh++;
            return fresh;
        }

        private static VisualElement FoodHead(string picId, string name, out VisualElement col)
        {
            VisualElement head = Ui.Row("tbl-name");
            head.Add(Ui.DishPic(picId));
            col = Ui.Col();
            col.Add(Ui.BoldText(name, "t-big"));
            head.Add(col);
            return head;
        }

        private static void BuildPrep(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            root.Add(Ui.SectionTitle("Prep ahead"));
            VisualElement cards = Ui.El("food-cards");
            bool any = false;
            for (int i = 0; i < Warmer.ItemIds.Length; i++)
            {
                string id = Warmer.ItemIds[i];
                if (!sim.OwnsItem(id)) continue;
                any = true;
                MenuItemDef d = Catalog.Item(id);

                VisualElement card = Ui.Card("food-card");
                VisualElement col;
                card.Add(FoodHead(id, d.Name, out col));
                Label how = Ui.Text("", "tbl-sub");
                c.Text(how, () => c.Sim.Warmer.Get(id).PrepAhead ? "Kept ready in the warmer" : "Cooked to order");
                col.Add(how);
                VisualElement mode = Ui.Switch(c, "Prep ahead", () => c.Sim.Warmer.Get(id).PrepAhead,
                    () => c.Sim.SetPrepAhead(id, !c.Sim.Warmer.Get(id).PrepAhead));
                Tooltip.Add(mode, "Off: each hot item is made when a guest asks. On: keep some ready in the warmer so guests are served at once (old food tastes worse).");
                card.Add(mode);

                if (sim.Warmer.Get(id).PrepAhead)
                {
                    VisualElement target = Ui.Stepper(c,
                        () => c.Sim.Warmer.Get(id).Target.ToString(),
                        () => c.Sim.StepPrepTarget(id, -1),
                        () => c.Sim.StepPrepTarget(id, 1),
                        () => c.Sim.Warmer.Get(id).Target > Balance.Warmer.TargetMin,
                        () => c.Sim.Warmer.Get(id).Target < Balance.Warmer.TargetMax,
                        "Keep fewer", "Keep more");
                    card.Add(LabeledRow("Keep ready", target, "How many portions the kitchen tries to keep ready (" + Balance.Warmer.TargetMin + " to " + Balance.Warmer.TargetMax + ")."));

                    VisualElement refill = Ui.Segmented(c, new[] { "When empty", "Keep topped up" },
                        k => c.Sim.Warmer.Get(id).Refill == (k == 0 ? Tray.RefillWhenEmpty : Tray.RefillTopUp),
                        k => c.Sim.SetPrepRefill(id, k == 0 ? Tray.RefillWhenEmpty : Tray.RefillTopUp), true);
                    Tooltip.Add(refill, "Refill. When empty: cook a new batch only when the warmer runs out. Keep topped up: cook one whenever you are below the number you want.");
                    card.Add(refill);
                }

                VisualElement boxes = Ui.Big3(c,
                    ("In warmer", () => c.Sim.Warmer.Get(id).Count.ToString()),
                    ("Fresh", () => WarmerFresh(c.Sim, id).ToString()),
                    ("Getting old", () => (c.Sim.Warmer.Get(id).Count - WarmerFresh(c.Sim, id)).ToString()));
                Tooltip.Add(boxes, "Food is fresh for a while, then gets old: old food tastes worse and is finally thrown out.");
                card.Add(boxes);
                VisualElement bar = Ui.Bar(0f, "warm");
                bar.AddToClassList("food-bar");
                c.BarValue(bar, () =>
                {
                    Tray t = c.Sim.Warmer.Get(id);
                    float cap = t.PrepAhead ? Mathf.Max(1, t.Target) : Balance.Warmer.TargetMax;
                    return t.Count / cap;
                });
                card.Add(bar);
                Label fresh = Ui.Text("", "t-small", "t-soft", "t-wrap");
                c.Text(fresh, () => (c.Sim.Warmer.Get(id).Busy ? "Cooking one now. " : "") + "Fresh for " + (int)c.Sim.FreshLimit(id) + " min, thrown out after " + (int)c.Sim.TossLimit(id) + " min.");
                card.Add(fresh);
                cards.Add(card);
            }
            root.Add(cards);
            if (!any) root.Add(Ui.Note("Nothing on your menu can be prepped yet."));
            root.Add(Ui.Note("Prepped food is served at once. No prepping in the last 30 min."));
        }

        private static void BuildSpecials(UiCtx c, VisualElement root)
        {
            root.Add(Ui.SectionTitle("Specials board"));
            VisualElement mode = Ui.Switch(c, "Sell leftovers as specials", () => c.Sim.Specials.On, () => c.Sim.SetSpecialsOn(!c.Sim.Specials.On));
            mode.style.alignSelf = Align.FlexStart;
            Tooltip.Add(mode, "What happens to hot dogs and fries left in the warmer when you close.");
            root.Add(mode);
            Label off = Ui.Text("", "why", "t-wrap");
            c.Text(off, () => "Off: leftover food is thrown out at closing.");
            c.Visible(off, () => !c.Sim.Specials.On);
            root.Add(off);

            VisualElement cards = Ui.El("food-cards");
            string[] ids = { Catalog.SpecialDog, Catalog.SpecialFries };
            string[] pics = { Catalog.HotDog, Catalog.Fries };
            string[] names = { "Chili dog", "Loaded fries" };
            for (int i = 0; i < ids.Length; i++)
            {
                string id = ids[i];
                VisualElement card = Ui.Card("food-card");
                VisualElement col;
                card.Add(FoodHead(pics[i], names[i], out col));
                Label left = Ui.Text("", "tbl-sub");
                c.Text(left, () => (id == Catalog.SpecialFries ? c.Sim.Specials.Fries : c.Sim.Specials.Dog) + " on the board today");
                Tooltip.Add(left, "How many of this special are ready to sell today.");
                col.Add(left);
                Func<bool> canDown = () => c.Sim.Specials.PriceOf(id) > Balance.Specials.MinPrice + 1e-9;
                Func<bool> canUp = () => c.Sim.Specials.PriceOf(id) < Balance.Specials.MaxPrice - 1e-9 && c.Sim.PriceUpBlockReason(c.Sim.Specials.PriceOf(id)) == null;
                card.Add(LabeledRow("Price", Ui.Stepper(c,
                    () => Ui.Money(c.Sim.Specials.PriceOf(id)),
                    () => c.Sim.StepSpecialPrice(id, -1),
                    () => c.Sim.StepSpecialPrice(id, 1),
                    canDown, canUp, "Cheaper", "Pricier")));
                Label why = Ui.Text("", "why", "t-wrap");
                c.Text(why, () => !canDown() ? "This is the lowest price." : !canUp() ? c.Sim.PriceUpBlockReason(c.Sim.Specials.PriceOf(id)) ?? "This is the highest price." : "");
                c.Visible(why, () => !canDown() || !canUp());
                card.Add(why);
                if (id == Catalog.SpecialFries) c.Visible(card, () => c.Sim.HasFryer);
                cards.Add(card);
            }
            root.Add(cards);
            Label note = Ui.Note("Leftovers are sold tomorrow as cheap specials. About 4 in 10 guests pick one.");
            Tooltip.Add(note, "Hot dogs and fries still in the warmer at closing are kept and sold tomorrow. Unsold specials are thrown out at the next closing. Burgers are always thrown out.");
            root.Add(note);
        }
    }
}
