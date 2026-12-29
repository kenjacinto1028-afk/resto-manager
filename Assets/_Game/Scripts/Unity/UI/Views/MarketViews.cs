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
            if (!sim.State.Market.Started)
            {
                VisualElement card = Ui.Card("card-sunken");
                card.Add(Ui.Text(sim.LoyaltyOn ? "Prices start to move tonight at midnight." : "Prices start moving when Chapter 2 is done.", "t-wrap"));
                root.Add(card);
                return;
            }
            root.Add(Ui.Note("Prices change at midnight. The paper warns you two days before a big jump."));

            DataTable<MarketGoodDef> t = new DataTable<MarketGoodDef>("stock.market") { DetailFirst = true };
            t.Filter("All", g => true);
            t.Filter("I use these", g => c.Sim.UsesMarketGroup(g.Id));
            t.Filter("Going up", g => c.Sim.MarketChange(g.Id) > 0);
            t.Filter("Going down", g => c.Sim.MarketChange(g.Id) < 0);
            t.Filter("Locked", g => c.Sim.MarketLockOn(g.Id) != null);
            t.Col(new Column<MarketGoodDef>("Group")
            {
                SortKey = g => g.Name,
                Cell = (cx, g) => StockNameCell(cx, Ui.Pic("market_" + g.Id, "gold", "crate"), g.Name, () => cx.Sim.MarketNewsText(g.Id) ?? "")
            });
            t.Col(new Column<MarketGoodDef>("Tonight", 80)
            {
                Right = true,
                DescFirst = true,
                SortKey = g => c.Sim.MarketPercent(g.Id),
                Tip = "Tonight's market price against the usual one. Cash & Carry moves half as much.",
                Cell = (cx, g) => MarketTonight(cx, g)
            });
            t.Col(new Column<MarketGoodDef>("Change", 80)
            {
                Right = true,
                DescFirst = true,
                SortKey = g => c.Sim.MarketChange(g.Id),
                Tip = "Change since yesterday.",
                Text = g => c.Sim.MarketChange(g.Id) == 0 ? "same" : PercentText(c.Sim.MarketChange(g.Id))
            });
            t.Col(new Column<MarketGoodDef>("14 nights", 128)
            {
                Tip = "Oldest on the left. Taller is dearer: red is above the usual price, green below it.",
                Cell = MarketBars
            });
            t.Col(new Column<MarketGoodDef>("Lock", 92)
            {
                Tip = "Hold a price for " + Balance.Market.LockNights + " nights. Click a row to lock it.",
                Text = g => MarketLockShort(c.Sim, g.Id)
            });
            t.Detail(g => g.Id, BuildMarketDetail);
            root.Add(t.Build(c, () => MarketCatalog.Groups));
        }

        private static Label MarketTonight(UiCtx c, MarketGoodDef g)
        {
            Label l = Ui.BoldText("", "t-right");
            c.Text(l, () => PercentText(c.Sim.MarketPercent(g.Id) - 100));
            c.Class(l, "t-bad", () => c.Sim.MarketPercent(g.Id) - 100 > Balance.Market.ShowAbove);
            c.Class(l, "t-good", () => c.Sim.MarketPercent(g.Id) - 100 < -Balance.Market.ShowAbove);
            return l;
        }

        private static string MarketLockShort(Simulation sim, string id)
        {
            MarketLock held = sim.MarketLockOn(id);
            if (held != null) return held.Factor + "%, " + sim.LockNightsLeft(id) + " left";
            string why = sim.LockBlockReason(id);
            return why == null ? "can lock" : why == Simulation.MarketMidnightText ? "at midnight" : "not now";
        }

        private static void BuildMarketDetail(UiCtx c, MarketGoodDef g, VisualElement root)
        {
            root.Add(Ui.Hero(Ui.Pic("market_" + g.Id, "gold", "crate")));
            root.Add(Ui.TitleText(g.Name, "detail-title"));
            root.Add(Ui.Lead(GroupGoodsText(g.Id)));
            root.Add(Ui.Big3(c,
                ("Tonight", () => PercentText(c.Sim.MarketPercent(g.Id) - 100)),
                ("Change", () => PercentText(c.Sim.MarketChange(g.Id))),
                ("Locked at", () => c.Sim.MarketLockOn(g.Id) != null ? c.Sim.MarketLockOn(g.Id).Factor + "%" : "-")));
            root.Add(MarketBars(c, g));
            string news = c.Sim.MarketNewsText(g.Id);
            if (!string.IsNullOrEmpty(news)) root.Add(Ui.Tip(news));

            Button b = ConfirmBtn(c, "Lock", "Sure?", "primary", () => c.Sim.LockPrice(g.Id), null,
                "It cannot be cancelled: if prices fall, you still pay the locked one.", () => "Lock at " + c.Sim.LockOffer(g.Id) + "%");
            root.Add(Ui.Why(c, b, () =>
            {
                MarketLock held = c.Sim.MarketLockOn(g.Id);
                return held != null ? "Locked at " + held.Factor + "%, " + Plural(c.Sim.LockNightsLeft(g.Id), "night", "nights") + " left." : c.Sim.LockBlockReason(g.Id);
            }));
            Label rules = Ui.Text("A lock holds tonight's price plus " + Balance.Market.LockExtra + "% for " + Balance.Market.LockNights + " nights. " + Balance.Market.MaxLocks + " locks at a time.", "t-small", "t-soft", "t-wrap");
            rules.style.marginTop = 6;
            Tooltip.Add(rules, "It holds whether the market goes up or down, and cannot be cancelled. Cash & Carry never honours a lock.");
            root.Add(rules);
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
