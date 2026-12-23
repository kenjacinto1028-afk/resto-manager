using System;
using System.Collections.Generic;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Step 3.6: the Standing orders tab (Stock window and end of day).
    public static partial class GameWindows
    {
        private static readonly string[] DayLetters = { "M", "T", "W", "T", "F", "S", "S" };
        private static readonly string[] DayNames = { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };

        /// <summary>The rows change when a line is added or removed, or a product can newly be added.</summary>
        private static string SigStanding()
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.Append(Sim.Phase).Append(Sim.StandingUnlocked);
            for (int i = 0; i < Sim.State.Standing.Lines.Count; i++) sb.Append(Sim.State.Standing.Lines[i].Product).Append(',');
            sb.Append('|');
            List<ProductDef> can = Sim.StandingCandidates();
            for (int i = 0; i < can.Count; i++) sb.Append(can[i].Id).Append(',');
            return sb.ToString();
        }

        /// <summary>What tonight's fill added (and, in amber, what it cut or skipped).</summary>
        private static void BuildStandingResult(UiCtx c, VisualElement root)
        {
            for (int i = 0; i < c.Sim.StandingFilledLines.Count; i++) root.Add(Ui.Text(c.Sim.StandingFilledLines[i], "t-small", "t-wrap"));
            for (int i = 0; i < c.Sim.StandingSkippedLines.Count; i++)
            {
                VisualElement chip = Ui.Chip(c.Sim.StandingSkippedLines[i], null, "warm");
                chip.style.alignSelf = Align.FlexStart;
                root.Add(chip);
            }
        }

        private static bool _standingAdd;   // the "Add" picker is open

        private static void BuildStanding(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            if (!sim.StandingUnlocked)
            {
                VisualElement locked = Ui.Card("card-sunken");
                locked.Add(Ui.Text("Standing orders unlock with a rented restaurant, or at Partner level with a supplier.", "t-wrap"));
                root.Add(locked);
                if (sim.State.Standing.Lines.Count == 0) return;
            }
            Label note = Ui.Note("Added to the order by themselves when the day ends. The days are delivery days.");
            Tooltip.Add(note, "You can still change that night's order.");
            root.Add(note);

            VisualElement top = Ui.Row("wrap");
            Label summary = Ui.BoldText("", "t", "grow");
            c.Text(summary, () => Plural(c.Sim.State.Standing.Lines.Count, "standing order", "standing orders") + ", about " + Ui.Money(Math.Round(c.Sim.StandingWeekCost())) + " a week");
            Tooltip.Add(summary, "What the lines that can be delivered cost in one week, at today's prices.");
            top.Add(summary);
            top.Add(Ui.Segmented(c, new[] { "Running", "Pause all" }, i => c.Sim.State.Standing.Paused == (i == 1), i => c.Sim.SetStandingPaused(i == 1), true));
            Button add = Ui.Btn(_standingAdd ? "Done adding" : "Add", () => { _standingAdd = !_standingAdd; c.Root.Windows.Rebuild(); }, _standingAdd ? "" : "primary", _standingAdd ? null : "plus");
            add.style.marginLeft = 8;
            top.Add(add);
            root.Add(top);

            if (_standingAdd) BuildStandingPicker(c, root);

            DataTable<StandingLine> t = new DataTable<StandingLine>("stock.standing") { Empty = "No standing orders yet. Press Add." };
            t.Col(new Column<StandingLine>("Product")
            {
                SortKey = l => Catalog.Product(l.Product).Name,
                Cell = (cx, l) =>
                {
                    ProductDef p = Catalog.Product(l.Product);
                    return StockNameCell(cx, StockPic(p.ItemId), p.Name, () => p.Supplier + ", " + cx.Sim.StandingStatus(l.Product));
                }
            });
            t.Col(new Column<StandingLine>("Packs", 108)
            {
                SortKey = l => l.Packs,
                Tip = "Packs in each delivery, " + Balance.Standing.MinPacks + " to " + Balance.Standing.MaxPacks + ".",
                Cell = (cx, l) =>
                {
                    VisualElement st = Ui.Stepper(cx,
                        () => l.Packs.ToString(),
                        () => cx.Sim.SetStandingPacks(l.Product, l.Packs - 1),
                        () => cx.Sim.SetStandingPacks(l.Product, l.Packs + 1),
                        () => l.Packs > Balance.Standing.MinPacks,
                        () => l.Packs < Balance.Standing.MaxPacks);
                    st.AddToClassList("stk-packs");
                    return st;
                }
            });
            t.Col(new Column<StandingLine>("Tier", 224)
            {
                Tip = "Quality tier of the line. Select needs Valued, Reserve needs Partner.",
                Cell = (cx, l) =>
                {
                    ProductDef p = Catalog.Product(l.Product);
                    if (p.Quality >= 5) return Ui.Text("already 5 stars", "t-small", "t-soft");
                    if (!cx.Sim.HasTierChoice(p)) return Ui.Text("Standard only", "t-small", "t-soft");
                    string[] names = Balance.Loyalty.TierNames;
                    VisualElement seg = Ui.Segmented(cx, names, i => cx.Sim.StandingTier(l) == i, i => cx.Sim.SetStandingTier(l.Product, i), true);
                    seg.AddToClassList("stk-seg");
                    int idx = 0;
                    foreach (VisualElement child in seg.Children())
                    {
                        int tier = idx++;
                        cx.Enabled(child, () => cx.Sim.TierBlockReason(p, tier) == null);
                        Tooltip.Add(child, () => cx.Sim.TierBlockReason(p, tier) ?? names[tier] + " quality.");
                    }
                    return seg;
                }
            });
            t.Col(new Column<StandingLine>("Days", 182)
            {
                Tip = "The mornings the food arrives (Monday to Sunday).",
                Cell = (cx, l) =>
                {
                    VisualElement row = Ui.Row("seg", "seg-small", "stk-seg", "stk-days");
                    for (int i = 0; i < DayLetters.Length; i++)
                    {
                        int day = i;
                        Button b = new Button();
                        b.AddToClassList("seg-item");
                        b.text = DayLetters[i];
                        b.clicked += () => { Ui.Click(); cx.Sim.SetStandingDay(l.Product, day, !cx.Sim.StandingHasDay(l.Product, day)); UiRoot.MarkDirty(); };
                        cx.Class(b, "on", () => cx.Sim.StandingHasDay(l.Product, day));
                        Tooltip.Add(b, DayNames[i]);
                        row.Add(b);
                    }
                    return row;
                }
            });
            t.Col(new Column<StandingLine>("Cost", 72) { Right = true, DescFirst = true, SortKey = l => c.Sim.StandingCost(l), Text = l => Ui.Money(c.Sim.StandingCost(l)), Tip = "Cost of each delivery, with your discount." });
            t.Col(new Column<StandingLine>("", 88) { Cell = (cx, l) => Ui.Btn("Remove", () => cx.Sim.RemoveStanding(l.Product)) });
            root.Add(t.Build(c, () => c.Sim.State.Standing.Lines));
        }

        private static void BuildStandingPicker(UiCtx c, VisualElement root)
        {
            VisualElement card = Ui.Card("card-sunken");
            card.Add(Ui.BoldText("Add a standing order", "t-big"));
            DataTable<ProductDef> t = new DataTable<ProductDef>("stock.standing.add") { Empty = "Nothing more can be added.", MaxRows = 8 };
            t.Search = p => p.Name + " " + p.Supplier;
            t.Col(new Column<ProductDef>("Product")
            {
                SortKey = p => p.Name,
                Cell = (cx, p) => StockNameCell(cx, StockPic(p.ItemId), p.Name, () => "pack of " + p.Portions)
            });
            t.Col(new Column<ProductDef>("Supplier", 150) { SortKey = p => SupplierOrder(p.SupplierId), Text = p => p.Supplier });
            t.Col(new Column<ProductDef>("Pack", 90) { Right = true, SortKey = p => c.Sim.PackPriceNow(p), Text = p => Ui.Money(c.Sim.PackPriceNow(p)) });
            t.Col(new Column<ProductDef>("", 100)
            {
                Cell = (cx, p) =>
                {
                    Button b = Ui.Btn("Add", () => cx.Sim.AddStanding(p.Id), "warm", "plus");
                    Tooltip.Add(b, "Starts with 1 pack every day.");
                    return b;
                }
            });
            root.Add(card);
            card.Add(t.Build(c, () => c.Sim.StandingCandidates()));
        }
    }
}
