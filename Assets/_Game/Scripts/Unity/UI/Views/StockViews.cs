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
            public bool IsIngredient;   // step 3.7
        }

        private static List<StockRow> _stockRows;

        private static IEnumerable<StockRow> StockRows()
        {
            if (_stockRows == null)
            {
                _stockRows = new List<StockRow>();
                for (int i = 0; i < Catalog.Items.Length; i++) if (Catalog.Items[i].Uses == null) _stockRows.Add(new StockRow { Id = Catalog.Items[i].Id, Name = Catalog.Items[i].Name });
                for (int i = 0; i < Catalog.Ingredients.Length; i++) _stockRows.Add(new StockRow { Id = Catalog.Ingredients[i].Id, Name = Catalog.Ingredients[i].Name, IsIngredient = true });
                for (int i = 0; i < Catalog.Extras.Length; i++) _stockRows.Add(new StockRow { Id = Catalog.Extras[i].Id, Name = Catalog.Extras[i].Name, IsExtra = true });
            }
            Simulation sim = Sim;
            for (int i = 0; i < _stockRows.Count; i++)
            {
                StockRow r = _stockRows[i];
                if (r.IsIngredient) { if (ShowIngredient(sim, r.Id)) yield return r; }
                else if (!r.IsExtra) { if (sim.OwnsItem(r.Id)) yield return r; }
                else
                {
                    // an extra shows once its supplier is open (or while some is left)
                    ExtraDef ex = Catalog.Extra(r.Id);
                    if (sim.SupplierUnlocked(ex.SupplierId) || sim.State.Stock.Qty(r.Id) > 0) yield return r;
                }
            }
        }

        /// <summary>Step 3.7: an ingredient shows while some is left, or at a restaurant once you own a dish that uses it.</summary>
        private static bool ShowIngredient(Simulation sim, string id)
        {
            if (sim.State.Stock.Qty(id) > 0) return true;
            if (!sim.AtRestaurant) return false;
            if (id == Catalog.PorkBones) return ShowIngredient(sim, Catalog.Broth);   // step 4.7: bones are there for the broth
            if (id == Catalog.BeerKeg) return sim.Sellable(Catalog.DraftBeer);   // step 4.8
            if (id == Catalog.HouseKeg) return sim.Sellable(Catalog.HouseBrew);
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef d = Catalog.Items[i];
                if (d.Uses != null && Array.IndexOf(d.Uses, id) >= 0 && sim.OwnsItem(d.Id)) return true;
            }
            return false;
        }

        /// <summary>Find anything: the names listed under Stock, On hand.</summary>
        public static IEnumerable<string> StockNames() { foreach (StockRow r in StockRows()) yield return r.Name; }

        private static string StockSub(StockRow d) { return d.IsExtra ? Catalog.Extra(d.Id).Hint : d.IsIngredient ? Catalog.UsedByText(d.Id) : ""; }

        private static void BuildOnHand(UiCtx c, VisualElement root)
        {
            root.Add(Ui.SectionTitle("Stock on hand"));
            BuildCoolerBar(c, root);
            BuildBrothCard(c, root);   // step 4.7
            DataTable<StockRow> t = new DataTable<StockRow>("stock.onhand") { Empty = "Nothing on the menu yet." };
            t.Search = d => d.Name;
            t.Col(new Column<StockRow>("Item")
            {
                BoldText = true,
                SortKey = d => d.Name,
                Text = d => d.Name,
                Sub = d => StockSub(d),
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
                + (d.IsExtra ? " " + Catalog.Extra(d.Id).Hint + " while in stock." : d.IsIngredient ? " " + Catalog.UsedByText(d.Id) + "." : "");
            root.Add(t.Build(c, StockRows));
            BuildBatchChips(c, root);
            root.Add(Ui.Note("Overnight orders are placed when the day ends (at midnight): choose 0-10 packs of each product and they arrive next morning. Need something now? Use Rush delivery (about 40 seconds)."));
        }

        private static string CoolerName(Simulation sim) { return sim.HasWalkIn ? "Cooler + walk-in" : "Cooler"; }   // step 3.6

        /// <summary>"Cooler 84 / 120" with a bar (step 2.4).</summary>
        private static void BuildCoolerBar(UiCtx c, VisualElement root)
        {
            VisualElement box = Ui.Card("card-sunken");
            box.style.marginBottom = 6;
            Label l = Ui.BoldText("", "t-small");
            c.Text(l, () => CoolerName(c.Sim) + " " + c.Sim.CoolerNow() + " / " + c.Sim.CoolerSize);
            box.Add(l);
            VisualElement bar = Ui.Bar(0f, "warm");
            bar.style.marginTop = 3;
            c.BarValue(bar, () => c.Sim.CoolerNow() / (float)c.Sim.CoolerSize);
            box.Add(bar);
            Tooltip.Add(box, () => (c.Sim.HasWalkIn ? "Your cooler and walk-in hold " : "The stand cooler holds ") + c.Sim.CoolerSize + " portions of fresh food (meat, fries, buns, cheese, milk, lemons). Soda and coffee beans keep on the shelf and do not use it.");
            root.Add(box);
        }

        /// <summary>Step 4.7: the stock pot: bowls ready, the pot that is on, and the two buttons. Shown while you own a stock pot.</summary>
        private static void BuildBrothCard(UiCtx c, VisualElement root)
        {
            VisualElement box = Ui.Card("card-sunken");
            box.style.marginBottom = 6;
            Label ready = Ui.BoldText("", "t-small");
            c.Text(ready, () => "Broth: " + c.Sim.State.Stock.Qty(Catalog.Broth) + (c.Sim.State.Stock.Qty(Catalog.Broth) == 1 ? " bowl ready" : " bowls ready"));
            box.Add(ready);
            Label pot = Ui.Text("", "t-small", "t-wrap");
            c.Text(pot, () => c.Sim.PotSimmering ? c.Sim.PotBowls + " bowls simmering, " + c.Sim.BrothReadyText : "The pot is empty");
            box.Add(pot);
            VisualElement bar = Ui.Bar(0f, "warm");
            bar.style.marginTop = 3;
            c.BarValue(bar, () => (float)c.Sim.BrothProgress);
            c.Visible(bar, () => c.Sim.PotSimmering);
            box.Add(bar);
            VisualElement buttons = Ui.Row();
            buttons.style.marginTop = 4;
            buttons.style.flexWrap = Wrap.Wrap;
            Button start = Ui.Btn("Start a pot", () => c.Sim.StartBroth(), "warm");
            start.style.marginLeft = 0;
            c.Enabled(start, () => c.Sim.BrothBlockReason() == null);
            Tooltip.Add(start, () => c.Sim.BrothBlockReason() ?? "Put up to " + Balance.Broth.BowlsPerPot + " pork bones in the pot now.");
            buttons.Add(start);
            Button auto = Ui.Btn("", () => c.Sim.SetBrothAuto(!c.Sim.BrothAuto));
            c.BtnText(auto, () => "Keep it going: " + (c.Sim.BrothAuto ? "On" : "Off"));
            Tooltip.Add(auto, () => "On: while ramen or ph\u1edf is on the menu, a new pot starts by itself when fewer than " + Balance.Broth.AutoBelow + " bowls are left.");
            buttons.Add(auto);
            box.Add(buttons);
            c.Visible(box, () => c.Sim.HasStockPot);
            Tooltip.Add(box, "Ramen and ph\u1edf need broth. One pork bone makes one bowl, and a pot simmers for " + (int)(Balance.Broth.SimmerMinutes / 60) + " hours while you are open. At closing it is switched off and carries on the next morning.");
            root.Add(box);
        }

        /// <summary>Per item, a small stack of batch chips, oldest first: "12 · 3 nights", "8 · use today" in amber (step 2.4).</summary>
        private static void BuildBatchChips(UiCtx c, VisualElement root)
        {
            root.Add(Ui.SectionTitle("Batches, oldest first"));
            foreach (StockRow r in StockRows())
            {
                StockRow row = r;
                VisualElement line = Ui.Row();
                line.style.flexWrap = Wrap.Wrap;
                line.style.marginTop = 3;
                Label name = Ui.Text(row.Name, "t-small");
                name.style.width = 120;
                line.Add(name);
                VisualElement chips = Ui.Row();
                chips.style.flexWrap = Wrap.Wrap;
                chips.style.flexGrow = 1;
                string shown = null;
                c.Add(() =>
                {
                    List<Batch> bs = c.Sim.State.Stock.Batches(row.Id);
                    StringBuilder key = new StringBuilder();
                    for (int i = 0; i < bs.Count; i++) key.Append(bs[i].Qty).Append(':').Append(bs[i].Nights).Append(';');
                    if (key.ToString() == shown) return;
                    shown = key.ToString();
                    chips.Clear();
                    if (bs.Count == 0) { chips.Add(Ui.Text("none", "t-small", "t-soft")); return; }
                    for (int i = 0; i < bs.Count; i++)
                    {
                        bool today = bs[i].Nights <= Balance.Storage.UseTodayNights;
                        string t = bs[i].Qty + " \u00b7 " + (today ? "use today" : bs[i].Nights + " nights");
                        VisualElement chip = Ui.Chip(t, null, today ? "warm" : "");
                        chip.style.marginRight = 4;
                        Tooltip.Add(chip, Ui.StarsText(bs[i].Quality) + " quality, " + Ui.Money(bs[i].Cost) + " per portion. " + (today ? "Last night: thrown out at midnight." : "Thrown out after " + bs[i].Nights + " more night" + (bs[i].Nights == 1 ? "" : "s") + "."));
                        chips.Add(chip);
                    }
                });
                line.Add(chips);
                root.Add(line);
            }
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
            BuildStandingResult(c, root);   // step 3.6
            if (sim.ReserveOpenText.Length > 0) root.Add(Ui.Text(sim.ReserveOpenText, "t-small", "t-good", "t-wrap"));   // step 5.4

            // play test 1: the total and the buttons come before the long table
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

            DataTable<ProductDef> t = new DataTable<ProductDef>("stock.order") { Empty = "Nothing to order yet." };
            t.Filter("All", p => true);
            t.Filter("Open", p => LockReason(c.Sim, p) == null);
            t.Filter("Locked", p => LockReason(c.Sim, p) != null);
            t.Search = p => p.Name + " " + p.Supplier;
            t.Dim = p => LockReason(c.Sim, p) != null;
            t.RowTip = p => LockReason(c.Sim, p) ?? (Catalog.IsExtra(p.ItemId) ? Catalog.Extra(p.ItemId).Hint + " while in stock." : Catalog.IsIngredient(p.ItemId) ? Catalog.UsedByText(p.ItemId) + "." : p.Name);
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
                Cell = (cx, p) =>
                {
                    VisualElement box = Ui.Col();
                    VisualElement head = Ui.Row();
                    Label name = Ui.BoldText(p.Name, "t");
                    head.Add(name);
                    if (cx.Sim.State.Standing.Find(p.Id) != null)   // step 3.6: the "Standing" tag
                    {
                        VisualElement tag = Ui.Chip("Standing", null, "cool");
                        cx.Add(() => Ui.SetChipText(tag, cx.Sim.StandingBonusApplies(p.Id) ? "Standing -2%" : "Standing"));
                        Tooltip.Add(tag, "You have a standing order for this. A Partner supplier takes 2% more off the packs it covers.");
                        head.Add(tag);
                    }
                    if (Catalog.IsIngredient(p.ItemId))   // step 3.7: the "New" tag until you first have some
                    {
                        VisualElement fresh = Ui.Chip("New", null, "warm");
                        cx.Visible(fresh, () => cx.Sim.NeverBought(p.ItemId));
                        head.Add(fresh);
                    }
                    box.Add(head);
                    Label sub = Ui.Text("", "tbl-sub");
                    cx.Text(sub, () => LockReason(cx.Sim, p)
                        ?? (Catalog.IsExtra(p.ItemId) ? Catalog.Extra(p.ItemId).Hint + ", " : Catalog.IsIngredient(p.ItemId) ? Catalog.UsedByText(p.ItemId) + ", " : "") + p.Portions + " portions, pack " + PackPriceText(cx.Sim, p)
                            + (cx.Sim.StandingBonusApplies(p.Id) ? " (standing -2%)" : ""));
                    box.Add(sub);
                    return box;
                }
            });
            t.Col(new Column<ProductDef>("Each", 66)
            {
                Right = true,
                DescFirst = true,
                SortKey = p => p.PerPortion,
                Text = p => Ui.Money(c.Sim.PackPriceNow(p) / p.Portions),
                Tip = "Price of one portion (the pack price, with your tier and discount, divided by the portions in the pack)."
            });
            t.Col(new Column<ProductDef>("Quality", 90)
            {
                DescFirst = true,
                SortKey = p => p.Quality,
                Tip = "Star quality of what arrives (the tier you pick adds stars). Better quality costs more and keeps guests happier.",
                Cell = (cx, p) =>
                {
                    VisualElement holder = Ui.El();
                    int shown = -1;
                    Action update = () =>
                    {
                        int q = Simulation.TierQuality(p, cx.Sim.TierOf(p.Id));
                        if (q == shown) return;
                        shown = q;
                        holder.Clear();
                        holder.Add(Ui.Stars(q));
                    };
                    update();
                    cx.Add(update);
                    return holder;
                }
            });
            t.Col(new Column<ProductDef>("Tier", 212)
            {
                Tip = "Standard, Select (+1 star, price x1.25) or Reserve (+2 stars, price x1.60). Select opens at Valued, Reserve at Partner, once Chapter 2 is done.",
                Cell = (cx, p) =>
                {
                    if (p.Quality >= 5) return Ui.Text("already 5 stars", "t-small", "t-soft");
                    if (!cx.Sim.HasTierChoice(p)) return Ui.Text("Standard only", "t-small", "t-soft");   // step 3.6: Cash & Carry
                    string[] names = Balance.Loyalty.TierNames;
                    VisualElement seg = Ui.Segmented(cx, names, i => cx.Sim.TierOf(p.Id) == i, i => cx.Sim.SetTier(p.Id, i), true);
                    int idx = 0;
                    foreach (VisualElement child in seg.Children())
                    {
                        int tier = idx++;
                        cx.Enabled(child, () => cx.Sim.TierBlockReason(p, tier) == null);
                        Tooltip.Add(child, () => cx.Sim.TierBlockReason(p, tier) ?? (tier == 0 ? "Standard quality and price." : names[tier] + ": +" + Balance.Loyalty.TierStars[tier] + " star" + (tier > 1 ? "s" : "") + ", pack " + Ui.Money(cx.Sim.PackPriceFor(p, tier)) + "."));
                    }
                    return seg;
                }
            });
            t.Col(new Column<ProductDef>("Packs", 124)
            {
                Tip = "How many packs to order, 0 to " + Balance.Stock.MaxPacksPerProduct + ". They arrive next morning.",
                Cell = (cx, p) =>
                {
                    VisualElement st = Ui.Stepper(cx,
                        () => cx.Sim.PacksOrdered(p.Id).ToString(),
                        () => cx.Sim.AddPacks(p.Id, -1),
                        () => cx.Sim.AddPacks(p.Id, 1),
                        () => cx.Sim.PacksOrdered(p.Id) > 0,
                        () => cx.Sim.PacksOrdered(p.Id) < Balance.Stock.MaxPacksPerProduct && LockReason(cx.Sim, p) == null && cx.Sim.PackBlockReason(p.Id) == null,
                        "One pack less", null);
                    VisualElement plus = null;
                    foreach (VisualElement child in st.Children()) plus = child;   // the last one is the + button
                    if (plus != null) Tooltip.Add(plus, () => cx.Sim.PackBlockReason(p.Id) ?? "One pack more");
                    return st;
                }
            });
            t.Col(new Column<ProductDef>("Total", 84)
            {
                Right = true,
                BoldText = true,
                Text = p => Ui.Money(c.Sim.OrderLineCost(p.Id, c.Sim.PacksOrdered(p.Id))),
                Tip = "Packs times pack price (with your tier and discount)."
            });
            root.Add(t.Build(c, RestockProducts));

            Label cooler = Ui.Text("", "t-small", "t-wrap");
            cooler.style.marginTop = 6;
            c.Text(cooler, () => c.Sim.OrderBlockReason() ?? (CoolerName(c.Sim) + ": " + c.Sim.CoolerAfterDelivery() + " / " + c.Sim.CoolerSize + " after delivery"));
            c.Class(cooler, "t-bad", () => c.Sim.OrderBlockReason() != null);
            Tooltip.Add(cooler, "Fridge stock now, minus what spoils tonight, plus this order. The cooler holds " + c.Sim.CoolerSize + " portions.");
            root.Add(cooler);

            Label onHand = Ui.Text("", "t-small", "t-soft", "t-wrap");
            onHand.style.marginTop = 8;
            c.Text(onHand, () =>
            {
                StringBuilder sb = new StringBuilder("On hand: ");
                for (int i = 0; i < Catalog.Items.Length; i++)
                {
                    MenuItemDef d = Catalog.Items[i];
                    if (d.Uses == null && c.Sim.OwnsItem(d.Id)) sb.Append(c.Sim.State.Stock.Qty(d.Id)).Append(' ').Append(d.Name.ToLowerInvariant()).Append("   ");
                }
                for (int i = 0; i < Catalog.Ingredients.Length; i++)
                {
                    IngredientDef d = Catalog.Ingredients[i];
                    if (ShowIngredient(c.Sim, d.Id)) sb.Append(c.Sim.State.Stock.Qty(d.Id)).Append(' ').Append(d.Name.ToLowerInvariant()).Append("   ");
                }
                for (int i = 0; i < Catalog.Extras.Length; i++)
                {
                    ExtraDef d = Catalog.Extras[i];
                    if (c.Sim.SupplierUnlocked(d.SupplierId)) sb.Append(c.Sim.State.Stock.Qty(d.Id)).Append(' ').Append(d.Name.ToLowerInvariant()).Append("   ");
                }
                return sb.ToString();
            });
            root.Add(onHand);
            root.Add(Ui.Note("Overnight orders arrive next morning. Food spoils: each night a batch loses a night, and one that reaches 0 is thrown out."));
            BuildSupplierCards(c, root);   // step 2.3: loyalty levels
        }
        /// <summary>Why this product cannot be ordered: its supplier is closed, or it needs the walk-in (step 3.6). Null when it can.</summary>
        private static string LockReason(Simulation sim, ProductDef p) { return sim.SupplierLockedReason(p.SupplierId) ?? sim.WalkInNeededReason(p); }

        /// <summary>
        /// "$35.25 (was $30.00)" when a tier or a discount changes the price. Step 5B.2: when only the market moved it, "$33.60 (usually
        /// $30.00)" from 3% difference. Else just the price.
        /// </summary>
        private static string PackPriceText(Simulation sim, ProductDef p)
        {
            double now = sim.PackPriceNow(p);
            if (Math.Abs(now - p.PackPrice) < 0.005) return Ui.Money(p.PackPrice);
            if (Math.Abs(sim.UsualPackPrice(p) - p.PackPrice) >= 0.005) return Ui.Money(now) + " (was " + Ui.Money(p.PackPrice) + ")";
            bool far = Math.Abs(now - p.PackPrice) >= p.PackPrice * Balance.Market.PriceNote - 0.005;
            return far ? Ui.Money(now) + " (usually " + Ui.Money(p.PackPrice) + ")" : Ui.Money(now);
        }

        private static VisualElement LockedSupplierCard(SupplierDef sup, string reason)
        {
            VisualElement card = Ui.Card("card-sunken");
            card.style.marginTop = 4;
            card.style.opacity = 0.6f;
            card.Add(Ui.BoldText(sup.Name, "t-big"));
            card.Add(Ui.Text(sup.Blurb + " " + reason + ".", "t-small", "t-soft", "t-wrap"));
            return card;
        }

        /// <summary>One card per open supplier: level badge, progress to the next level and the discount (step 2.3).</summary>
        private static void BuildSupplierCards(UiCtx c, VisualElement root)
        {
            root.Add(Ui.SectionTitle("Your suppliers"));
            Label locked = Ui.Text("Loyalty levels unlock with Chapter 2. Your points are already counting.", "t-small", "t-soft", "t-wrap");
            c.Visible(locked, () => !c.Sim.LoyaltyOn);
            root.Add(locked);
            for (int i = 0; i < Catalog.Suppliers.Length; i++)
            {
                SupplierDef sup = Catalog.Suppliers[i];
                string id = sup.Id;
                if (!c.Sim.SupplierUnlocked(id))
                {
                    if (sup.NeedsRestaurant) root.Add(LockedSupplierCard(sup, c.Sim.SupplierLockedReason(id)));   // step 3.6
                    continue;
                }
                VisualElement card = Ui.Card("card-sunken");
                card.style.marginTop = 4;
                VisualElement head = Ui.Row();
                Label name = Ui.BoldText(sup.Name, "t-big");
                name.style.flexGrow = 1;
                head.Add(name);
                VisualElement badge = Ui.Chip(Simulation.LevelShort(c.Sim.SupplierLevel(id)), "star", "warm");
                c.Add(() => Ui.SetChipText(badge, Simulation.LevelShort(c.Sim.SupplierLevel(id))));
                c.Visible(badge, () => c.Sim.LoyaltyOn);
                Tooltip.Add(badge, () => "Level: " + Simulation.LevelName(c.Sim.SupplierLevel(id)) + ". Every $1 you pay this supplier is 1 point. Unused suppliers slowly lose points.");
                head.Add(badge);
                card.Add(head);
                VisualElement bar = Ui.Bar(0f, "warm");
                bar.style.marginTop = 4;
                c.BarValue(bar, () =>
                {
                    int next = c.Sim.NextLevelPoints(id);
                    if (next < 0) return 1f;
                    int cur = c.Sim.CurrentLevelPoints(id);
                    return (c.Sim.SupplierPoints(id) - cur) / (float)(next - cur);
                });
                c.Add(() => bar.style.opacity = c.Sim.LoyaltyOn ? 1f : 0.45f);
                card.Add(bar);
                Label info = Ui.Text("", "t-small", "t-soft", "t-wrap");
                c.Text(info, () =>
                {
                    int pts = c.Sim.SupplierPoints(id), next = c.Sim.NextLevelPoints(id);
                    string pointsText = next < 0 ? pts + " points (top level)" : pts + " / " + next + " points";
                    if (!c.Sim.LoyaltyOn) return pointsText + ". Levels unlock with Chapter 2.";
                    double disc = c.Sim.SupplierDiscount(id);
                    return pointsText + (disc > 0 ? ", " + Ui.Pct(disc) + " off" : ", no discount yet");
                });
                card.Add(info);
                root.Add(card);
            }
        }
    }
}