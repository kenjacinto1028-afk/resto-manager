using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Step 5B.2 living ingredient prices: the Stock > Market tab (also at midnight, after Restock). Only reads
    // Simulation and calls its methods; every rule and every refusal text lives in Core.
    public static partial class GameWindows
    {
        private static string SigMarket() { return "" + Sim.State.Market.Started + Sim.Phase; }

        private static string PercentText(int points) { return (points > 0 ? "+" : "") + points + "%"; }

        private static void BuildMarket(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            root.Add(Ui.SectionTitle("Supplier prices"));
            if (!sim.State.Market.Started)
            {
                root.Add(Ui.Text(sim.LoyaltyOn ? "Prices start to move tonight at midnight." : "Prices start moving when Chapter 2 is done.", "t-wrap"));
                return;
            }
            root.Add(Ui.Text("Prices change at midnight. The paper warns you two days before a big jump.", "t-small", "t-soft", "t-wrap"));

            DataTable<MarketGoodDef> t = new DataTable<MarketGoodDef>("stock.market");
            t.Filter("All", g => true);
            t.Filter("Going up", g => c.Sim.MarketChange(g.Id) > 0);
            t.Filter("Going down", g => c.Sim.MarketChange(g.Id) < 0);
            t.Filter("Locked", g => c.Sim.MarketLockOn(g.Id) != null);
            t.Filter("I use these", g => c.Sim.UsesMarketGroup(g.Id));
            t.RowTip = g => GroupGoodsText(g.Id);
            t.Col(new Column<MarketGoodDef>("Group")
            {
                Grow = 1.3f,
                BoldText = true,
                SortKey = g => g.Name,
                Text = g => g.Name
            });
            t.Col(new Column<MarketGoodDef>("Tonight", 74)
            {
                Right = true,
                DescFirst = true,
                SortKey = g => c.Sim.MarketPercent(g.Id),
                Tip = "Tonight's market price against the usual one. Cash & Carry moves half as much.",
                Cell = (cx, g) =>
                {
                    Label l = Ui.BoldText("", "t-right");
                    cx.Text(l, () => PercentText(cx.Sim.MarketPercent(g.Id) - 100));
                    cx.Class(l, "t-bad", () => cx.Sim.MarketPercent(g.Id) - 100 > Balance.Market.ShowAbove);
                    cx.Class(l, "t-good", () => cx.Sim.MarketPercent(g.Id) - 100 < -Balance.Market.ShowAbove);
                    return l;
                }
            });
            t.Col(new Column<MarketGoodDef>("Change", 76)
            {
                DescFirst = true,
                SortKey = g => c.Sim.MarketChange(g.Id),
                Tip = "Change since yesterday.",
                Cell = (cx, g) =>
                {
                    VisualElement row = Ui.Row();
                    VisualElement up = Ui.Icon("up", "icon-soft");
                    VisualElement down = Ui.Icon("down", "icon-soft");
                    Label l = Ui.Text("", "t-small");
                    cx.Visible(up, () => cx.Sim.MarketChange(g.Id) > 0);
                    cx.Visible(down, () => cx.Sim.MarketChange(g.Id) < 0);
                    cx.Text(l, () => cx.Sim.MarketChange(g.Id) == 0 ? "same" : PercentText(cx.Sim.MarketChange(g.Id)));
                    row.Add(up);
                    row.Add(down);
                    row.Add(l);
                    return row;
                }
            });
            t.Col(new Column<MarketGoodDef>("Last 14 nights", 120)
            {
                Tip = "Oldest on the left. Taller is dearer: red is above the usual price, green below it.",
                Cell = MarketBars
            });
            t.Col(new Column<MarketGoodDef>("News")
            {
                Grow = 1.4f,
                Cell = (cx, g) =>
                {
                    Label l = Ui.Text("", "t-small", "t-wrap");
                    l.style.whiteSpace = WhiteSpace.Normal;
                    cx.Text(l, () => cx.Sim.MarketNewsText(g.Id));
                    return l;
                }
            });
            t.Col(new Column<MarketGoodDef>("Lock", 176)
            {
                Tip = "Hold a price for " + Balance.Market.LockNights + " nights at tonight's price plus " + Balance.Market.LockExtra + "%, whether the market goes up or down. It cannot be cancelled. "
                    + Balance.Market.MaxLocks + " locks at a time. Cash & Carry never honours a lock.",
                Cell = (cx, g) =>
                {
                    VisualElement box = Ui.Col();
                    Button b = ConfirmBtn(cx, "Lock", "Sure?", "", () => cx.Sim.LockPrice(g.Id), null,
                        "It cannot be cancelled: if prices fall, you still pay the locked one.", () => "Lock at " + cx.Sim.LockOffer(g.Id) + "%");
                    cx.Visible(b, () => cx.Sim.LockBlockReason(g.Id) == null);
                    box.Add(b);
                    Label l = Ui.Text("", "t-small", "t-soft", "t-wrap");
                    l.style.whiteSpace = WhiteSpace.Normal;
                    cx.Visible(l, () => cx.Sim.LockBlockReason(g.Id) != null);
                    cx.Text(l, () =>
                    {
                        MarketLock held = cx.Sim.MarketLockOn(g.Id);
                        return held != null ? "Locked at " + held.Factor + "%, " + Plural(cx.Sim.LockNightsLeft(g.Id), "night", "nights") : cx.Sim.LockBlockReason(g.Id) ?? "";
                    });
                    box.Add(l);
                    return box;
                }
            });
            root.Add(t.Build(c, () => MarketCatalog.Groups));
        }

        /// <summary>The small history chart: one bar per night, built from plain elements.</summary>
        private static VisualElement MarketBars(UiCtx c, MarketGoodDef g)
        {
            VisualElement holder = Ui.Row("mkt-bars");
            string shown = null;
            Action update = () =>
            {
                MarketGroupState s;
                List<int> h = c.Sim.State.Market.Groups.TryGetValue(g.Id, out s) ? s.History : new List<int>();
                string key = string.Join(",", h);
                if (key == shown) return;
                shown = key;
                holder.Clear();
                for (int i = 0; i < h.Count; i++)
                {
                    VisualElement bar = Ui.El("mkt-bar");
                    bar.style.height = 3f + 23f * (h[i] - Balance.Market.MinPercent) / (Balance.Market.MaxPercent - Balance.Market.MinPercent);
                    bar.EnableInClassList("up", h[i] > 100);
                    bar.EnableInClassList("down", h[i] < 100);
                    holder.Add(bar);
                }
            };
            update();
            c.Add(update);
            Tooltip.Add(holder, () =>
            {
                MarketGroupState s;
                if (!c.Sim.State.Market.Groups.TryGetValue(g.Id, out s)) return "Never moves.";
                StringBuilder sb = new StringBuilder("Oldest first:");
                for (int i = 0; i < s.History.Count; i++) sb.Append(' ').Append(PercentText(s.History[i] - 100));
                return sb.ToString();
            });
            return holder;
        }

        /// <summary>"Chicken thighs, Farm eggs..." : what you could order from this group, for the row tooltip.</summary>
        private static string GroupGoodsText(string groupId)
        {
            List<string> names = new List<string>();
            for (int i = 0; i < Catalog.Products.Length; i++)
            {
                ProductDef p = Catalog.Products[i];
                if (MarketCatalog.GroupOf(p.ItemId) == groupId && Sim.CanOrderProduct(p) && !names.Contains(p.Short)) names.Add(p.Short);
            }
            return names.Count == 0 ? "Nothing from this group on your order list yet." : "On your order list: " + string.Join(", ", names) + ".";
        }
    }
}
