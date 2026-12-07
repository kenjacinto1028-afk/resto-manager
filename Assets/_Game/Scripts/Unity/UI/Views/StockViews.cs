using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Stock window: what is on hand, rush deliveries, and the overnight order (end of day).
    public static partial class GameWindows
    {
        private static void BuildOnHand(UiCtx c, VisualElement root)
        {
            root.Add(Ui.SectionTitle("Stock on hand"));
            DataTable<MenuItemDef> t = new DataTable<MenuItemDef>("stock.onhand") { Empty = "Nothing on the menu yet." };
            t.Col(new Column<MenuItemDef>("Item") { BoldText = true, SortKey = d => d.Name, Text = d => d.Name, Grow = 1.2f });
            t.Col(new Column<MenuItemDef>("Portions", 80)
            {
                Right = true,
                DescFirst = true,
                SortKey = d => c.Sim.State.Stock.Qty(d.Id),
                Text = d => c.Sim.State.Stock.Qty(d.Id).ToString(),
                Tip = "How many portions are on the shelf right now."
            });
            t.Col(new Column<MenuItemDef>("Quality", 100)
            {
                DescFirst = true,
                SortKey = d => c.Sim.State.Stock.AvgQuality(d.Id),
                Tip = "Average quality of what is on the shelf. Better stock makes guests happier.",
                Cell = (cx, d) => LiveStars(cx, () => cx.Sim.State.Stock.AvgQuality(d.Id))
            });
            t.Col(new Column<MenuItemDef>("Cost each", 80)
            {
                Right = true,
                DescFirst = true,
                SortKey = d => c.Sim.State.Stock.AvgCost(d.Id),
                Text = d => Ui.Money(c.Sim.State.Stock.AvgCost(d.Id)),
                Tip = "Average price you paid for one portion."
            });
            t.RowTip = d => Ui.StarsText(c.Sim.State.Stock.AvgQuality(d.Id)) + " quality, " + Ui.Money(c.Sim.State.Stock.AvgCost(d.Id)) + " per portion.";
            root.Add(t.Build(c, OwnedItems));
            root.Add(Ui.Note("Overnight orders are placed when the day ends (at midnight): choose 0-10 packs of each product and they arrive next morning. Need something now? Use Rush delivery (about 40 seconds)."));
        }

        private static void BuildRush(UiCtx c, VisualElement root)
        {
            root.Add(Ui.SectionTitle("Rush delivery"));
            root.Add(Ui.Note("A van brings the goods in about 40 seconds. One order of each item at a time."));
            Simulation sim = c.Sim;
            bool any = false;
            for (int i = 0; i < Catalog.Rush.Length; i++)
            {
                RushDef d = Catalog.Rush[i];
                if (!sim.OwnsItem(d.ItemId)) continue;
                any = true;
                MenuItemDef item = Catalog.Item(d.ItemId);
                VisualElement card = Ui.Card();
                card.style.marginTop = 6;
                VisualElement head = Ui.Row();
                Label name = Ui.BoldText(item.Name, "t-big");
                name.style.flexGrow = 1;
                head.Add(name);
                Label have = Ui.Text("", "t-soft");
                c.Text(have, () => "have " + c.Sim.State.Stock.Qty(d.ItemId));
                Tooltip.Add(have, "Portions on the shelf now.");
                head.Add(have);
                card.Add(head);

                Button buy = Ui.Btn("", () => c.Sim.RushBuy(d.ItemId), "warm", "truck");
                buy.style.marginLeft = 0;
                buy.style.marginTop = 6;
                c.BtnText(buy, () =>
                {
                    double left = c.Sim.RushSecondsLeft(d.ItemId);
                    return left >= 0 ? "Arriving in " + Math.Ceiling(left) + "s" : "+" + d.Portions + " " + d.Label + "  " + Ui.Money(d.Price);
                });
                c.Enabled(buy, () => c.Sim.RushBlockReason(d.ItemId) == null);
                Tooltip.Add(buy, () => c.Sim.RushBlockReason(d.ItemId) ?? ("Order " + d.Portions + " " + d.Label + " for " + Ui.Money(d.Price) + " (" + d.Quality + " star quality). They arrive in about 40 seconds."));
                card.Add(buy);

                Label why = Ui.Text("", "t-small", "t-soft", "t-wrap");
                c.Text(why, () => c.Sim.RushSecondsLeft(d.ItemId) >= 0 ? "" : (c.Sim.RushBlockReason(d.ItemId) ?? ""));
                c.Visible(why, () => c.Sim.RushSecondsLeft(d.ItemId) < 0 && c.Sim.RushBlockReason(d.ItemId) != null);
                card.Add(why);
                root.Add(card);
            }
            if (!any) root.Add(Ui.Note("Nothing on your menu can be rushed yet."));
        }

        private static void BuildOrder(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            root.Add(Ui.SectionTitle("Order for tomorrow"));

            DataTable<ProductDef> t = new DataTable<ProductDef>("stock.order") { Empty = "Nothing to order yet." };
            t.Filter("All", p => true);
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef d = Catalog.Items[i];
                if (!sim.OwnsItem(d.Id)) continue;
                string itemId = d.Id;
                t.Filter(d.Name, p => p.ItemId == itemId);
            }
            t.Col(new Column<ProductDef>("Product")
            {
                Grow = 1.6f,
                BoldText = true,
                SortKey = p => p.Name,
                Text = p => p.Name,
                Sub = p => p.Supplier + ", " + p.Portions + " portions, pack " + Ui.Money(p.PackPrice)
            });
            t.Col(new Column<ProductDef>("Each", 62)
            {
                Right = true,
                DescFirst = true,
                SortKey = p => p.PerPortion,
                Text = p => Ui.Money(p.PerPortion),
                Tip = "Price of one portion (the pack price divided by the portions in the pack)."
            });
            t.Col(new Column<ProductDef>("Quality", 90)
            {
                DescFirst = true,
                SortKey = p => p.Quality,
                Tip = "Star quality. Better quality costs more and keeps guests happier.",
                Cell = (cx, p) => Ui.Stars(p.Quality)
            });
            t.Col(new Column<ProductDef>("Packs", 124)
            {
                Tip = "How many packs to order, 0 to " + Balance.Stock.MaxPacksPerProduct + ". They arrive next morning.",
                Cell = (cx, p) => Ui.Stepper(cx,
                    () => cx.Sim.PacksOrdered(p.Id).ToString(),
                    () => cx.Sim.AddPacks(p.Id, -1),
                    () => cx.Sim.AddPacks(p.Id, 1),
                    () => cx.Sim.PacksOrdered(p.Id) > 0,
                    () => cx.Sim.PacksOrdered(p.Id) < Balance.Stock.MaxPacksPerProduct,
                    "One pack less", "One pack more")
            });
            t.Col(new Column<ProductDef>("Total", 66)
            {
                Right = true,
                BoldText = true,
                Text = p => Ui.Money(c.Sim.PacksOrdered(p.Id) * p.PackPrice),
                Tip = "Packs times pack price."
            });
            root.Add(t.Build(c, () => c.Sim.OrderableProducts()));

            VisualElement sum = Ui.Card("card-sunken");
            sum.style.marginTop = 8;
            Label cash = Ui.KeyValue(sum, "Cash", Ui.Money(sim.Cash), "Your cash right now.");
            c.Text(cash, () => Ui.Money(c.Sim.Cash));
            Label order = Ui.KeyValue(sum, "Order", Ui.Money(sim.OrderTotal()), "What the whole order costs. It is paid now, and the stock arrives tomorrow morning.");
            c.Text(order, () => Ui.Money(c.Sim.OrderTotal()));
            Label left = Ui.KeyValue(sum, "Left", Ui.Money(sim.Cash - sim.OrderTotal()), "Cash you keep after paying for the order. Below $0 you cannot open tomorrow.");
            c.Text(left, () => Ui.Money(c.Sim.Cash - c.Sim.OrderTotal()));
            c.Class(left, "t-bad", () => c.Sim.Cash - c.Sim.OrderTotal() < 0);
            root.Add(sum);

            VisualElement buttons = Ui.Row();
            buttons.style.marginTop = 6;
            Button re = Ui.Btn("Reorder last", () => c.Sim.ReorderLast(), "");
            re.style.marginLeft = 0;
            c.Enabled(re, () => c.Sim.HasLastOrder);
            Tooltip.Add(re, "Put the same packs as your last order into tonight's order.");
            Button clear = Ui.Btn("Clear order", () => c.Sim.ClearOrder(), "");
            c.Enabled(clear, () => c.Sim.OrderTotal() > 0);
            Tooltip.Add(clear, "Set every product back to 0 packs.");
            buttons.Add(re);
            buttons.Add(clear);
            root.Add(buttons);

            Label onHand = Ui.Text("", "t-small", "t-soft", "t-wrap");
            onHand.style.marginTop = 8;
            c.Text(onHand, () =>
            {
                StringBuilder sb = new StringBuilder("On hand: ");
                for (int i = 0; i < Catalog.Items.Length; i++)
                {
                    MenuItemDef d = Catalog.Items[i];
                    if (c.Sim.OwnsItem(d.Id)) sb.Append(c.Sim.State.Stock.Qty(d.Id)).Append(' ').Append(d.Name.ToLowerInvariant()).Append("   ");
                }
                return sb.ToString();
            });
            root.Add(onHand);
            root.Add(Ui.Note("Overnight orders arrive next morning. Stock does not spoil overnight."));
        }
    }
}
