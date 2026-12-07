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
        /// <summary>One line of "Stock on hand": a menu item or an extra (buns, cheese). Kept in a static list so rows stay the same objects.</summary>
        private sealed class StockRow
        {
            public string Id;
            public string Name;
            public bool IsExtra;
        }

        private static List<StockRow> _stockRows;

        private static IEnumerable<StockRow> StockRows()
        {
            if (_stockRows == null)
            {
                _stockRows = new List<StockRow>();
                for (int i = 0; i < Catalog.Items.Length; i++) _stockRows.Add(new StockRow { Id = Catalog.Items[i].Id, Name = Catalog.Items[i].Name });
                for (int i = 0; i < Catalog.Extras.Length; i++) _stockRows.Add(new StockRow { Id = Catalog.Extras[i].Id, Name = Catalog.Extras[i].Name, IsExtra = true });
            }
            Simulation sim = Sim;
            for (int i = 0; i < _stockRows.Count; i++)
            {
                StockRow r = _stockRows[i];
                if (!r.IsExtra) { if (sim.OwnsItem(r.Id)) yield return r; }
                else
                {
                    // an extra shows once its supplier is open (or while some is left)
                    ExtraDef ex = Catalog.Extra(r.Id);
                    if (sim.SupplierUnlocked(ex.SupplierId) || sim.State.Stock.Qty(r.Id) > 0) yield return r;
                }
            }
        }

        private static void BuildOnHand(UiCtx c, VisualElement root)
        {
            root.Add(Ui.SectionTitle("Stock on hand"));
            DataTable<StockRow> t = new DataTable<StockRow>("stock.onhand") { Empty = "Nothing on the menu yet." };
            t.Col(new Column<StockRow>("Item")
            {
                BoldText = true,
                SortKey = d => d.Name,
                Text = d => d.Name,
                Sub = d => d.IsExtra ? Catalog.Extra(d.Id).Hint : "",
                Grow = 1.2f
            });
            t.Col(new Column<StockRow>("Portions", 80)
            {
                Right = true,
                DescFirst = true,
                SortKey = d => c.Sim.State.Stock.Qty(d.Id),
                Text = d => c.Sim.State.Stock.Qty(d.Id).ToString(),
                Tip = "How many portions are on the shelf right now."
            });
            t.Col(new Column<StockRow>("Quality", 100)
            {
                DescFirst = true,
                SortKey = d => c.Sim.State.Stock.AvgQuality(d.Id),
                Tip = "Average quality of what is on the shelf. Better stock makes guests happier.",
                Cell = (cx, d) => LiveStars(cx, () => cx.Sim.State.Stock.AvgQuality(d.Id))
            });
            t.Col(new Column<StockRow>("Cost each", 80)
            {
                Right = true,
                DescFirst = true,
                SortKey = d => c.Sim.State.Stock.AvgCost(d.Id),
                Text = d => Ui.Money(c.Sim.State.Stock.AvgCost(d.Id)),
                Tip = "Average price you paid for one portion."
            });
            t.RowTip = d => Ui.StarsText(c.Sim.State.Stock.AvgQuality(d.Id)) + " quality, " + Ui.Money(c.Sim.State.Stock.AvgCost(d.Id)) + " per portion."
                + (d.IsExtra ? " " + Catalog.Extra(d.Id).Hint + " while in stock." : "");
            root.Add(t.Build(c, StockRows));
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

        /// <summary>Position of a supplier in the catalog (open ones first), so sorting by supplier groups the rows in the order they unlock.</summary>
        private static int SupplierOrder(string supplierId)
        {
            for (int i = 0; i < Catalog.Suppliers.Length; i++) if (Catalog.Suppliers[i].Id == supplierId) return i;
            return Catalog.Suppliers.Length;
        }

        /// <summary>Every product for the menu you own and the extras, locked ones included (they are shown greyed out).</summary>
        private static IEnumerable<ProductDef> RestockProducts()
        {
            List<RestockRow> rows = Sim.AllProductsForRestock();
            for (int i = 0; i < rows.Count; i++) yield return rows[i].Product;
        }

        private static void BuildOrder(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            root.Add(Ui.SectionTitle("Order for tomorrow"));

            DataTable<ProductDef> t = new DataTable<ProductDef>("stock.order") { Empty = "Nothing to order yet." };
            t.Filter("All", p => true);
            t.Filter("Open", p => c.Sim.SupplierUnlocked(p.SupplierId));
            t.Filter("Locked", p => !c.Sim.SupplierUnlocked(p.SupplierId));
            t.Search = p => p.Name + " " + p.Supplier;
            t.Dim = p => !c.Sim.SupplierUnlocked(p.SupplierId);
            t.RowTip = p => c.Sim.SupplierLockedReason(p.SupplierId) ?? (Catalog.IsExtra(p.ItemId) ? Catalog.Extra(p.ItemId).Hint + " while in stock." : p.Name);
            t.Col(new Column<ProductDef>("Supplier", 118)
            {
                SortKey = p => SupplierOrder(p.SupplierId),
                Text = p => p.Supplier,
                Tip = "Who sells it. New suppliers open when you complete chapters."
            });
            t.Col(new Column<ProductDef>("Product")
            {
                Grow = 1.6f,
                BoldText = true,
                SortKey = p => p.Name,
                Text = p => p.Name,
                Sub = p => c.Sim.SupplierLockedReason(p.SupplierId)
                    ?? (Catalog.IsExtra(p.ItemId) ? Catalog.Extra(p.ItemId).Hint : p.Portions + " portions, pack " + Ui.Money(p.PackPrice))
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
                    () => cx.Sim.PacksOrdered(p.Id) < Balance.Stock.MaxPacksPerProduct && cx.Sim.SupplierUnlocked(p.SupplierId),
                    "One pack less", "One pack more")
            });
            t.Col(new Column<ProductDef>("Total", 66)
            {
                Right = true,
                BoldText = true,
                Text = p => Ui.Money(c.Sim.PacksOrdered(p.Id) * p.PackPrice),
                Tip = "Packs times pack price."
            });
            root.Add(t.Build(c, RestockProducts));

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
                for (int i = 0; i < Catalog.Extras.Length; i++)
                {
                    ExtraDef d = Catalog.Extras[i];
                    if (c.Sim.SupplierUnlocked(d.SupplierId)) sb.Append(c.Sim.State.Stock.Qty(d.Id)).Append(' ').Append(d.Name.ToLowerInvariant()).Append("   ");
                }
                return sb.ToString();
            });
            root.Add(onHand);
            root.Add(Ui.Note("Overnight orders arrive next morning. Stock does not spoil overnight."));
        }
    }
}
