using System.Collections.Generic;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Menu window: the prices table. (Reference example for the other views: a DataTable with live cells,
    // a stepper per row, tooltips on every number, and a short note at the bottom.)
    public static partial class GameWindows
    {
        private static IEnumerable<MenuItemDef> OwnedItems()
        {
            Simulation sim = Sim;
            for (int i = 0; i < Catalog.Items.Length; i++) if (sim.OwnsItem(Catalog.Items[i].Id)) yield return Catalog.Items[i];
        }

        /// <summary>Step 1.2: " · in season (spring)" or " · back in Winter" for seasonal items.</summary>
        private static string SeasonNote(Simulation sim, MenuItemDef d)
        {
            if (d.OnlyIn == null) return "";
            string out_ = sim.OutOfSeasonText(d.Id);
            return out_ != null ? " · " + out_.ToLowerInvariant() + " (not sold now)" : " · in season, " + Calendar.Name(d.OnlyIn.Value).ToLowerInvariant() + " only";
        }

        private static void BuildPrices(UiCtx c, VisualElement root)
        {
            root.Add(Ui.SectionTitle("Your prices"));

            DataTable<MenuItemDef> t = new DataTable<MenuItemDef>("menu.prices") { Empty = "Nothing on the menu yet." };
            t.Col(new Column<MenuItemDef>("Item") { BoldText = true, SortKey = d => d.Name, Text = d => d.Name, Sub = d => "fair price " + Ui.Money(d.DefaultPrice) + SeasonNote(c.Sim, d), Grow = 1.4f });
            t.Col(new Column<MenuItemDef>("Price", 150)
            {
                SortKey = d => c.Sim.State.Prices.Get(d.Id),
                DescFirst = true,
                Tip = "What guests pay. Steps of $0.25.",
                Cell = (cx, d) => Ui.Stepper(cx,
                    () => Ui.Money(cx.Sim.State.Prices.Get(d.Id)),
                    () => cx.Sim.StepPrice(d.Id, -1),
                    () => cx.Sim.StepPrice(d.Id, 1),
                    () => cx.Sim.State.Prices.Get(d.Id) > d.MinPrice + 1e-9,
                    () => cx.Sim.State.Prices.Get(d.Id) < d.MaxPrice - 1e-9,
                    "Cheaper", "Pricier")
            });
            t.Col(new Column<MenuItemDef>("Cost", 70) { Right = true, SortKey = d => c.Sim.State.Stock.AvgCost(d.Id), Text = d => Ui.Money(c.Sim.State.Stock.AvgCost(d.Id)), Tip = "Average cost of one portion of what is in stock now." });
            t.Col(new Column<MenuItemDef>("Margin", 76)
            {
                Right = true,
                DescFirst = true,
                SortKey = d => c.Sim.State.Prices.Get(d.Id) - c.Sim.State.Stock.AvgCost(d.Id),
                Tip = "Price minus cost: what you keep from each sale (before wages).",
                Cell = (cx, d) =>
                {
                    Label l = Ui.Bold(Ui.Text("", "t-right"));
                    cx.Text(l, () => Ui.Money(cx.Sim.State.Prices.Get(d.Id) - cx.Sim.State.Stock.AvgCost(d.Id)));
                    cx.Class(l, "t-bad", () => cx.Sim.State.Prices.Get(d.Id) - cx.Sim.State.Stock.AvgCost(d.Id) < 0);
                    return l;
                }
            });
            t.Col(new Column<MenuItemDef>("Stock", 64) { Right = true, DescFirst = true, SortKey = d => c.Sim.State.Stock.Qty(d.Id), Text = d => c.Sim.State.Stock.Qty(d.Id).ToString(), Tip = "Portions on hand." });
            root.Add(t.Build(c, OwnedItems));

            VisualElement label = Ui.Card("card-sunken");
            Label lt = Ui.Text("", "t-wrap");
            c.Text(lt, () => "Price label: " + c.Sim.PriceLabel + " (your prices are " + c.Sim.State.Prices.LabelRatio(c.Sim.HasFryer).ToString("0.00") + "x the fair prices).");
            label.Add(lt);
            Tooltip.Add(label, "Passersby judge your prices at a glance. Cheap and Fair bring more people; Pricey and Steep bring fewer but earn more per sale.");
            root.Add(label);
            root.Add(Ui.Note("Specials (chili dog, loaded fries) have their own prices in Kitchen, Specials board. Opening and closing times are in Staff, Hours."));
        }
    }
}
