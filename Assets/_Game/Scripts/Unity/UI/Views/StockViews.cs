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

        // ------------------------------------------------------------------ pictures and name cells

        /// <summary>A dish's picture; a crate tile for ingredients and extras.</summary>
        private static VisualElement StockPic(string itemId)
        {
            if (Catalog.Item(itemId) != null) return Ui.DishPic(itemId);
            return Ui.Pic("dish_" + itemId, Catalog.IsExtra(itemId) ? "mint" : "orange", "crate");
        }

        /// <summary>Picture, bold name and a small second line.</summary>
        private static VisualElement StockNameCell(UiCtx c, VisualElement pic, string name, Func<string> sub, Func<bool> star = null)
        {
            VisualElement row = Ui.Row("tbl-name");
            row.Add(pic);
            VisualElement col = Ui.Col();
            if (star == null) col.Add(Ui.BoldText(name));
            else
            {
                VisualElement top = Ui.Row("sig-line");   // step 11.2: a small gold star on the signature dish
                top.Add(Ui.BoldText(name));
                VisualElement mark = Ui.Icon("star", "sig-star");
                c.Visible(mark, star);
                top.Add(mark);
                col.Add(top);
            }
            Label l = Ui.Text(sub(), "tbl-sub");
            c.Text(l, sub);
            c.Visible(l, () => sub().Length > 0);
            col.Add(l);
            row.Add(col);
            return row;
        }

        /// <summary>"Running low": fewer than you sold on the last day, or than 8.</summary>
        private static bool StockLow(Simulation sim, string itemId)
        {
            int q = sim.State.Stock.Qty(itemId), sold = 0;
            if (sim.LastReport != null) sim.LastReport.SoldByItem.TryGetValue(itemId, out sold);
            int dogs;   // menu pack 10: a corn dog takes a hot dog too
            if (itemId == Catalog.HotDog && sim.LastReport != null && sim.LastReport.SoldByItem.TryGetValue(Catalog.CornDog, out dogs)) sold += dogs;
            return q > 0 && q < Math.Max(8, sold);
        }

        /// <summary>Sort order: sold out, low, never bought, fine.</summary>
        private static int StockLevel(Simulation sim, string itemId) { return sim.NeverBought(itemId) ? 2 : sim.State.Stock.Qty(itemId) == 0 ? 0 : StockLow(sim, itemId) ? 1 : 3; }

        /// <summary>The number on the shelf with "low" or "sold out" under it.</summary>
        private static VisualElement StockLeftCell(UiCtx c, string itemId)
        {
            VisualElement col = Ui.Col("stk-left");
            Label n = Ui.BoldText("", "t-right");
            c.Text(n, () => c.Sim.State.Stock.Qty(itemId).ToString());
            Label tag = Ui.Text("", "tbl-sub", "t-right");
            c.Text(tag, () => c.Sim.NeverBought(itemId) ? "none yet" : c.Sim.State.Stock.Qty(itemId) == 0 ? "sold out" : StockLow(c.Sim, itemId) ? "low" : "good");
            c.Class(tag, "t-bad", () => !c.Sim.NeverBought(itemId) && c.Sim.State.Stock.Qty(itemId) == 0);
            c.Class(tag, "t-warn", () => StockLow(c.Sim, itemId));
            c.Class(tag, "t-good", () => StockLevel(c.Sim, itemId) == 3);
            col.Add(n);
            col.Add(tag);
            return col;
        }

        private static int NightsLeft(Simulation sim, string itemId)
        {
            int n = int.MaxValue;
            List<Batch> bs = sim.State.Stock.Batches(itemId);
            for (int i = 0; i < bs.Count; i++) n = Math.Min(n, bs[i].Nights);
            return n;
        }

        private static string LastsText(Simulation sim, string itemId)
        {
            int n = NightsLeft(sim, itemId);
            return n == int.MaxValue ? "-" : n <= Balance.Storage.UseTodayNights ? "tonight" : n + " nights";
        }

        // ------------------------------------------------------------------ food types and what was sold

        private static readonly string[] FoodTypes = { "Mains", "Sides", "Drinks", "Desserts", "Meat", "Fish", "Fruit and veg", "Dairy", "Bread and rice", "Sauces and more", "Extras" };

        private static int FoodType(string itemId)
        {
            MenuItemDef d = Catalog.Item(itemId);
            if (d == null)
            {
                if (Catalog.IsExtra(itemId)) return 10;
                switch (MarketCatalog.GroupOf(itemId))   // ingredients go by their market group
                {
                    case MarketCatalog.Meat: case MarketCatalog.Poultry: return 4;
                    case MarketCatalog.Fish: return 5;
                    case MarketCatalog.Veg: return 6;
                    case MarketCatalog.Dairy: return 7;
                    case MarketCatalog.Grain: return 8;
                    default: return 9;
                }
            }
            return d.Kind == "side" ? 1 : d.Kind == "drink" ? 2 : d.Kind == "dessert" ? 3 : 0;
        }

        /// <summary>The first row of chips: All, Mains, Sides ... (a type with nothing in it is hidden).</summary>
        private static void FoodFilters<T>(DataTable<T> t, Func<T, string> itemId)
        {
            t.Filter("All", r => true);
            for (int i = 0; i < FoodTypes.Length; i++)
            {
                int type = i;
                t.Filter(FoodTypes[i], r => FoodType(itemId(r)) == type);
            }
        }

        /// <summary>
        /// Portions sold on a day (for ingredients and extras: what the dishes sold take, in stock or not), from the last report or Trends.
        /// -1 = no record of that day.
        /// </summary>
        private static int SoldOn(Simulation sim, int day, string itemId)
        {
            Dictionary<string, int> sold = null;
            DayReport r = sim.LastReport;
            if (r != null && r.Day == day) sold = r.SoldByItem;
            else
            {
                TrendDay d = sim.State.Trends.Days.Find(x => x.Day == day);
                if (d == null) return -1;
                sold = new Dictionary<string, int>();
                foreach (KeyValuePair<string, TrendDish> kv in d.Dishes) sold[kv.Key] = kv.Value.Sold;
            }
            ExtraDef extra = Catalog.IsExtra(itemId) ? Catalog.Extra(itemId) : null;
            int n = 0;
            foreach (KeyValuePair<string, int> kv in sold)
            {
                MenuItemDef dish = Catalog.Item(kv.Key);
                if (kv.Key == itemId
                    || extra != null && Array.IndexOf(extra.Boosts, kv.Key) >= 0
                    || dish != null && dish.Uses != null && Array.IndexOf(dish.Uses, itemId) >= 0) n += kv.Value;
            }
            return n;
        }

        private static string SoldText(Simulation sim, int day, string itemId)
        {
            int n = SoldOn(sim, day, itemId);
            return n < 0 ? "-" : n.ToString();
        }

        // ------------------------------------------------------------------ On hand

        private static string StockSub(StockRow d)
        {
            if (d.IsExtra) return Catalog.Extra(d.Id).Hint;
            if (!d.IsIngredient) return "";
            string used = Catalog.UsedByText(d.Id);
            string[] parts = used.Split(',');
            return parts.Length > 2 ? "Used by " + parts.Length + " dishes" : used;
        }

        private static void BuildOnHand(UiCtx c, VisualElement root)
        {
            BuildCoolerBar(c, root);
            BuildBrothCard(c, root);   // step 4.7
            DataTable<StockRow> t = new DataTable<StockRow>("stock.onhand") { Empty = "Nothing on the menu yet.", DetailFirst = true, DefaultSort = 1, MaxRows = 150 };
            FoodFilters(t, d => d.Id);
            t.SubFilter("Any stock", d => true);
            t.SubFilter("Running low", d => StockLow(c.Sim, d.Id));
            t.SubFilter("Sold out", d => c.Sim.State.Stock.Qty(d.Id) == 0);
            t.Search = d => d.Name;
            t.Col(new Column<StockRow>("Item")
            {
                SortKey = d => d.Name,
                Cell = (cx, d) => StockNameCell(cx, StockPic(d.Id), d.Name, () => StockSub(d))
            });
            t.Col(new Column<StockRow>("Left", 80)
            {
                Right = true,
                SortKey = d => StockLevel(c.Sim, d.Id) * 100000 + c.Sim.State.Stock.Qty(d.Id),
                Tip = "How many portions are on the shelf right now.",
                Cell = (cx, d) => StockLeftCell(cx, d.Id)
            });
            t.Col(new Column<StockRow>("Sold yesterday", 112)
            {
                Right = true,
                DescFirst = true,
                SortKey = d => SoldOn(c.Sim, c.Sim.Day - 1, d.Id),
                Text = d => SoldText(c.Sim, c.Sim.Day - 1, d.Id),
                Tip = "Portions sold the day before today. Ingredients and extras: used by the dishes sold."
            });
            t.Col(new Column<StockRow>("Lasts", 84)
            {
                Right = true,
                SortKey = d => NightsLeft(c.Sim, d.Id),
                Text = d => LastsText(c.Sim, d.Id),
                Tip = "When the oldest of it is thrown out."
            });
            t.Col(new Column<StockRow>("Quality", 96)
            {
                DescFirst = true,
                SortKey = d => c.Sim.State.Stock.AvgQuality(d.Id),
                Tip = "Average quality of what is on the shelf. Better stock makes guests happier.",
                Cell = (cx, d) => LiveStars(cx, () => cx.Sim.State.Stock.AvgQuality(d.Id))
            });
            t.Col(new Column<StockRow>("Cost each", 84)
            {
                Right = true,
                DescFirst = true,
                SortKey = d => c.Sim.State.Stock.AvgCost(d.Id),
                Text = d => Ui.Money(c.Sim.State.Stock.AvgCost(d.Id)),
                Tip = "Average price you paid for one portion."
            });
            t.Detail(d => d.Id, BuildOnHandDetail);
            root.Add(t.Build(c, StockRows));
            Label note = Ui.Note("New orders are placed at midnight.");
            Tooltip.Add(note, "Overnight orders are placed when the day ends: choose 0-10 packs of each product and they arrive next morning. Need something now? Use Rush delivery (about 40 seconds).");
            root.Add(note);
        }

        private static void BuildOnHandDetail(UiCtx c, StockRow d, VisualElement root)
        {
            string id = d.Id;
            root.Add(Ui.Hero(StockPic(id)));
            root.Add(Ui.TitleText(d.Name, "detail-title"));
            root.Add(Ui.Lead(d.IsExtra ? Catalog.Extra(id).Hint + " while in stock." : d.IsIngredient ? Catalog.UsedByText(id) + "." : "Sold from your menu."));
            root.Add(Ui.Big3(c,
                ("Left", () => c.Sim.State.Stock.Qty(id).ToString()),
                ("Stars", () => c.Sim.State.Stock.AvgQuality(id).ToString("0.0")),
                ("Cost each", () => Ui.Money(c.Sim.State.Stock.AvgCost(id)))));
            Ui.KeyValue(root, "Sold yesterday", SoldText(c.Sim, c.Sim.Day - 1, id));
            Ui.KeyValue(root, "The day before", SoldText(c.Sim, c.Sim.Day - 2, id));
            if (c.Sim.State.Stock.Qty(id) == 0 && !c.Sim.NeverBought(id)) root.Add(Ui.Tip("Nothing left. Order more tonight, or rush some in."));

            root.Add(Ui.SectionTitle("Batches, oldest first"));
            VisualElement batches = Ui.Col();
            string shown = null;
            c.Add(() =>
            {
                List<Batch> bs = c.Sim.State.Stock.Batches(id);
                StringBuilder key = new StringBuilder("|");
                for (int i = 0; i < bs.Count; i++) key.Append(bs[i].Qty).Append(':').Append(bs[i].Nights).Append(';');
                if (key.ToString() == shown) return;
                shown = key.ToString();
                batches.Clear();
                if (bs.Count == 0) { batches.Add(Ui.Text("none", "t-small", "t-soft")); return; }
                for (int i = 0; i < bs.Count; i++)
                {
                    bool today = bs[i].Nights <= Balance.Storage.UseTodayNights;
                    VisualElement chip = Ui.Chip(bs[i].Qty + " \u00b7 " + (today ? "use today" : bs[i].Nights + " nights"), null, today ? "warm" : "");
                    chip.style.alignSelf = Align.FlexStart;
                    batches.Add(chip);
                    batches.Add(Ui.Text(Ui.StarsText(bs[i].Quality) + ", " + Ui.Money(bs[i].Cost) + " each. " + (today ? "Thrown out at midnight." : "Thrown out after " + Plural(bs[i].Nights, "more night", "more nights") + "."), "t-small", "t-soft", "t-wrap"));
                }
            });
            root.Add(batches);

            RushDef rush = Catalog.RushFor(id);
            if (rush != null && c.Sim.OwnsItem(id))
            {
                Button buy = ConfirmBtn(c, "Rush", "Pay " + Ui.Money(rush.Price) + "?", "primary", () => c.Sim.RushBuy(id), null, null, () =>
                {
                    double left = c.Sim.RushSecondsLeft(id);
                    return left >= 0 ? "Arriving in " + Math.Ceiling(left) + "s" : "Rush " + rush.Portions + " for " + Ui.Money(rush.Price);
                });
                buy.Insert(0, Ui.Icon("truck"));
                root.Add(Ui.Why(c, buy, () => c.Sim.RushBlockReason(id)));
            }
            Button standing = Ui.Btn("Standing order", () => c.Root.Windows.Open(Stock, "standing"));
            standing.style.marginTop = 6;
            root.Add(standing);
        }

        private static string CoolerName(Simulation sim) { return sim.HasWalkIn ? "Cooler + walk-in" : "Cooler"; }   // step 3.6

        /// <summary>"Cooler 84 / 120" with a bar (step 2.4).</summary>
        private static void BuildCoolerBar(UiCtx c, VisualElement root)
        {
            VisualElement box = Ui.Card("card-sunken");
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

        /// <summary>Step 4.7: the stock pot: bowls ready, the pot that is on, and the two controls. Shown while you own a stock pot.</summary>
        private static void BuildBrothCard(UiCtx c, VisualElement root)
        {
            VisualElement box = Ui.Card("card-sunken");
            VisualElement row = Ui.Row("wrap");
            VisualElement texts = Ui.Col("grow");
            Label ready = Ui.BoldText("", "t-small");
            c.Text(ready, () => "Broth: " + Plural(c.Sim.State.Stock.Qty(Catalog.Broth), "bowl ready", "bowls ready"));
            texts.Add(ready);
            Label pot = Ui.Text("", "t-small", "t-soft", "t-wrap");
            c.Text(pot, () => c.Sim.PotSimmering ? c.Sim.PotBowls + " bowls simmering, " + c.Sim.BrothReadyText : "The pot is empty");
            texts.Add(pot);
            row.Add(texts);
            VisualElement auto = Ui.Switch(c, "Keep it going", () => c.Sim.BrothAuto, () => c.Sim.SetBrothAuto(!c.Sim.BrothAuto));
            Tooltip.Add(auto, () => "On: while ramen, udon or ph\u1edf is on the menu, a new pot starts by itself when fewer than " + Balance.Broth.AutoBelow + " bowls are left.");
            row.Add(auto);
            Button start = Ui.Btn("Start a pot", () => c.Sim.StartBroth(), "warm");
            Tooltip.Add(start, () => "Put up to " + Balance.Broth.BowlsPerPot + " pork bones in the pot now.");
            row.Add(Ui.Why(c, start, () => c.Sim.BrothBlockReason()));
            box.Add(row);
            VisualElement bar = Ui.Bar(0f, "warm");
            bar.style.marginTop = 3;
            c.BarValue(bar, () => (float)c.Sim.BrothProgress);
            c.Visible(bar, () => c.Sim.PotSimmering);
            box.Add(bar);
            c.Visible(box, () => c.Sim.HasStockPot);
            Tooltip.Add(box, "Ramen, udon and ph\u1edf need broth. One pork bone makes one bowl, and a pot simmers for " + (int)(Balance.Broth.SimmerMinutes / 60) + " hours while you are open. At closing it is switched off and carries on the next morning.");
            root.Add(box);
        }

        private static void BuildRush(UiCtx c, VisualElement root)
        {
            Label note = Ui.Note("A van brings the goods in about 40 seconds.");
            Tooltip.Add(note, "One order of each item at a time.");
            root.Add(note);
            DataTable<RushDef> t = new DataTable<RushDef>("stock.rush") { Empty = "Nothing on your menu can be rushed yet." };
            t.Col(new Column<RushDef>("Item")
            {
                SortKey = d => Catalog.Item(d.ItemId).Name,
                Cell = (cx, d) => StockNameCell(cx, Ui.DishPic(d.ItemId), Catalog.Item(d.ItemId).Name,
                    () => cx.Sim.RushSecondsLeft(d.ItemId) >= 0 ? "" : (cx.Sim.RushBlockReason(d.ItemId) ?? ""))
            });
            t.Col(new Column<RushDef>("Left", 80)
            {
                Right = true,
                SortKey = d => c.Sim.State.Stock.Qty(d.ItemId),
                Tip = "Portions on the shelf now.",
                Cell = (cx, d) => StockLeftCell(cx, d.ItemId)
            });
            t.Col(new Column<RushDef>("You get", 150)
            {
                SortKey = d => d.Portions,
                Text = d => d.Portions + " " + d.Label,
                Sub = d => d.Quality + " star quality"
            });
            t.Col(new Column<RushDef>("Price", 90) { Right = true, SortKey = d => d.Price, Text = d => Ui.Money(d.Price) });
            t.Col(new Column<RushDef>("", 170)
            {
                Cell = (cx, d) =>
                {
                    Button buy = ConfirmBtn(cx, "Order", "Pay " + Ui.Money(d.Price) + "?", "warm", () => cx.Sim.RushBuy(d.ItemId), null, null, () =>
                    {
                        double left = cx.Sim.RushSecondsLeft(d.ItemId);
                        return left >= 0 ? "In " + Math.Ceiling(left) + "s" : "Order";
                    });
                    buy.Insert(0, Ui.Icon("truck"));
                    cx.Enabled(buy, () => cx.Sim.RushBlockReason(d.ItemId) == null);
                    Tooltip.Add(buy, () => cx.Sim.RushBlockReason(d.ItemId) ?? ("Order " + d.Portions + " " + d.Label + " for " + Ui.Money(d.Price) + ". They arrive in about 40 seconds."));
                    return buy;
                }
            });
            root.Add(t.Build(c, () => RushItems(c.Sim)));
        }

        private static IEnumerable<RushDef> RushItems(Simulation sim)
        {
            for (int i = 0; i < Catalog.Rush.Length; i++) if (sim.OwnsItem(Catalog.Rush[i].ItemId)) yield return Catalog.Rush[i];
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

        private static bool _restockMore;   // the fold under the order table, remembered while the game runs

        private static VisualElement OrderStat(UiCtx c, string key, Func<string> value, string tip)
        {
            VisualElement col = Ui.Col("stk-stat");
            col.Add(Ui.Text(key, "tbl-sub"));
            Label v = Ui.TitleText(value(), "stk-stat-val");
            c.Text(v, value);
            col.Add(v);
            Tooltip.Add(col, tip);
            return col;
        }

        // ------------------------------------------------------------------ step 6.18: "Confirm restock" (kept while the game runs, not saved)

        private static Simulation _confirmedSim;
        private static int _confirmedDay;
        private static string _confirmedOrder;

        private static string OrderKey(Simulation sim)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < Catalog.Products.Length; i++)
            {
                string id = Catalog.Products[i].Id;
                int n = sim.PacksOrdered(id);
                if (n > 0) sb.Append(id).Append(':').Append(n).Append(':').Append(sim.TierOf(id)).Append(';');
            }
            return sb.ToString();
        }

        /// <summary>
        /// The order costs something and was changed since it was confirmed. The first look on a new midnight takes what is
        /// there (the standing orders) as confirmed.
        /// </summary>
        private static bool OrderUnconfirmed(Simulation sim)
        {
            if (_confirmedSim != sim || _confirmedDay != sim.Day)
            {
                _confirmedSim = sim;
                _confirmedDay = sim.Day;
                _confirmedOrder = OrderKey(sim);
            }
            return sim.OrderTotal() > 0 && OrderKey(sim) != _confirmedOrder;
        }

        private static void BuildOrder(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            OrderUnconfirmed(sim);   // remember what the standing orders put in, before anything is changed

            // one slim line, then the table
            VisualElement sum = Ui.Card("card-sunken", "stk-sum");
            VisualElement line = Ui.Row("wrap");
            line.Add(OrderStat(c, "Cash", () => Ui.Money(c.Sim.Cash), "Your cash right now."));
            line.Add(OrderStat(c, "Order", () => Ui.Money(c.Sim.OrderTotal()), "What the whole order costs. You pay when you open tomorrow, and the stock arrives that morning."));
            VisualElement left = OrderStat(c, "Left after", () => Ui.Money(c.Sim.Cash - c.Sim.OrderTotal()), "Cash you keep after paying for the order. Below $0 you cannot open tomorrow.");
            c.Class(left, "bad", () => c.Sim.Cash - c.Sim.OrderTotal() < 0);
            line.Add(left);
            VisualElement cool = Ui.Col("stk-cool");
            Label cl = Ui.Text("", "tbl-sub");
            c.Text(cl, () => "Cooler" + " " + c.Sim.CoolerAfterDelivery() + " / " + c.Sim.CoolerSize);
            cool.Add(cl);
            VisualElement bar = Ui.Bar(0f, "warm");
            c.BarValue(bar, () => c.Sim.CoolerAfterDelivery() / (float)c.Sim.CoolerSize);
            cool.Add(bar);
            Tooltip.Add(cool, "Cooler after the delivery: fridge stock now, minus what spoils tonight, plus this order. The cooler holds " + sim.CoolerSize + " portions.");
            line.Add(cool);
            line.Add(Ui.Spacer());
            Button re = Ui.Btn("Reorder last", () => c.Sim.ReorderLast());
            c.Enabled(re, () => c.Sim.HasLastOrder);
            Tooltip.Add(re, () => c.Sim.HasLastOrder ? "Put the same packs as your last order into tonight's order." : "You have not ordered anything yet.");
            line.Add(re);
            Button clear = Ui.Btn("Clear", () => c.Sim.ClearOrder());
            c.Enabled(clear, () => c.Sim.OrderTotal() > 0);
            Tooltip.Add(clear, "Set every product back to 0 packs.");
            line.Add(clear);
            sum.Add(line);
            VisualElement ok = Ui.Row("stk-confirm");
            ok.Add(Ui.Text("You pay when you open tomorrow.", "t-small", "t-soft", "t-wrap"));
            Button confirm = Ui.Btn("Confirm restock", () => _confirmedOrder = OrderKey(c.Sim), "primary");
            c.BtnText(confirm, () => "Confirm restock, " + Ui.Money(c.Sim.OrderTotal()));
            c.Enabled(confirm, () => c.Sim.CanStartNextDay);
            c.Visible(confirm, () => OrderUnconfirmed(c.Sim));
            ok.Add(confirm);
            VisualElement confirmed = Ui.Chip("Restock confirmed", "check", "good");
            c.Visible(confirmed, () => !OrderUnconfirmed(c.Sim));
            ok.Add(confirmed);
            c.Visible(ok, () => c.Sim.OrderTotal() > 0);
            sum.Add(ok);
            Label blocked = Ui.Text("", "t-small", "t-bad", "t-wrap");
            c.Text(blocked, () => c.Sim.OrderBlockReason() ?? "");
            c.Visible(blocked, () => c.Sim.OrderBlockReason() != null);
            sum.Add(blocked);
            if (sim.StandingSkippedLines.Count > 0) sum.Add(Ui.Text("Some standing orders were cut or skipped. See below the table.", "t-small", "t-warn", "t-wrap"));
            root.Add(sum);

            DataTable<ProductDef> t = new DataTable<ProductDef>("stock.order") { Empty = "Nothing to order yet.", DetailFirst = true, DefaultSort = 2, MaxRows = 200 };
            FoodFilters(t, p => p.ItemId);
            t.SubFilter("All suppliers", p => true);
            for (int i = 0; i < Catalog.Suppliers.Length; i++)
            {
                SupplierDef sup = Catalog.Suppliers[i];
                if (sim.SupplierUnlocked(sup.Id)) t.SubFilter(sup.Name, p => p.SupplierId == sup.Id);
            }
            t.SubFilter("Locked", p => LockReason(c.Sim, p) != null);
            t.Search = p => p.Name + " " + p.Supplier;
            t.Dim = p => LockReason(c.Sim, p) != null;
            t.Col(new Column<ProductDef>("Product")
            {
                SortKey = p => p.Name,
                Cell = (cx, p) =>
                {
                    VisualElement cell = StockNameCell(cx, StockPic(p.ItemId), p.Name, () => LockReason(cx.Sim, p)
                        ?? cx.Sim.PackBlockReason(p.Id)
                        ?? "pack of " + p.Portions + ", " + Ui.Money(cx.Sim.PackPriceNow(p)));
                    VisualElement tags = Ui.Row("wrap");
                    if (cx.Sim.State.Standing.Find(p.Id) != null)   // step 3.6
                    {
                        VisualElement tag = Ui.Chip("Standing", null, "cool");
                        cx.Add(() => Ui.SetChipText(tag, cx.Sim.StandingBonusApplies(p.Id) ? "Standing -2%" : "Standing"));
                        Tooltip.Add(tag, "You have a standing order for this. A Partner supplier takes 2% more off the packs it covers.");
                        tags.Add(tag);
                    }
                    if (Catalog.IsIngredient(p.ItemId))   // step 3.7: the "New" tag until you first have some
                    {
                        VisualElement fresh = Ui.Chip("New", null, "warm");
                        cx.Visible(fresh, () => cx.Sim.NeverBought(p.ItemId));
                        tags.Add(fresh);
                    }
                    if (tags.childCount > 0) cell.Q(className: "col").Add(tags);
                    return cell;
                }
            });
            t.Col(new Column<ProductDef>("Supplier", 118)
            {
                SortKey = p => SupplierOrder(p.SupplierId),
                Text = p => p.Supplier,
                Tip = "Who sells it. New suppliers open when you complete chapters."
            });
            t.Col(new Column<ProductDef>("Left", 72)
            {
                Right = true,
                // running low first, locked last
                SortKey = p => (LockReason(c.Sim, p) != null ? 4 : StockLevel(c.Sim, p.ItemId)) * 100000 + c.Sim.State.Stock.Qty(p.ItemId),
                Tip = "Portions on the shelf now.",
                Cell = (cx, p) => StockLeftCell(cx, p.ItemId)
            });
            t.Col(new Column<ProductDef>("Sold", 86)
            {
                Right = true,
                DescFirst = true,
                SortKey = p => SoldOn(c.Sim, c.Sim.Day, p.ItemId),
                Text = p => SoldText(c.Sim, c.Sim.Day, p.ItemId),
                Sub = p => SoldText(c.Sim, c.Sim.Day - 1, p.ItemId) + " yesterday",
                Tip = "Portions sold today (the day that just ended), and yesterday. Ingredients and extras: used by the dishes sold."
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
                    st.AddToClassList("stk-packs");
                    VisualElement plus = null;
                    foreach (VisualElement child in st.Children()) plus = child;   // the last one is the + button
                    if (plus != null) Tooltip.Add(plus, () => cx.Sim.PackBlockReason(p.Id) ?? "One pack more");
                    return st;
                }
            });
            t.Col(new Column<ProductDef>("Total", 76)
            {
                Right = true,
                BoldText = true,
                SortKey = p => c.Sim.OrderLineCost(p.Id, c.Sim.PacksOrdered(p.Id)),
                DescFirst = true,
                Text = p => Ui.Money(c.Sim.OrderLineCost(p.Id, c.Sim.PacksOrdered(p.Id))),
                Tip = "Packs times pack price (with your tier and discount)."
            });
            t.Detail(p => p.Id, BuildProductDetail);
            VisualElement table = t.Build(c, RestockProducts);
            table.AddToClassList("stk-order");
            root.Add(table);

            BuildStandingResult(c, root);   // step 3.6
            if (sim.ReserveOpenText.Length > 0) root.Add(Ui.Text(sim.ReserveOpenText, "t-small", "t-good", "t-wrap"));   // step 5.4
            root.Add(Ui.Note("Overnight orders arrive next morning. Food spoils: each night a batch loses a night, and one that reaches 0 is thrown out."));

            VisualElement more = Ui.Col();
            Button fold = null;
            fold = Ui.Btn("", () => { _restockMore = !_restockMore; Ui.Show(more, _restockMore); Ui.SetBtnText(fold, RestockFoldText()); });
            fold.Add(Ui.Text(RestockFoldText(), "btn-label"));
            fold.style.alignSelf = Align.FlexStart;
            root.Add(fold);
            Ui.Show(more, _restockMore);
            Label onHand = Ui.Text("", "t-small", "t-soft", "t-wrap");
            c.Text(onHand, () =>
            {
                StringBuilder sb = new StringBuilder("On hand: ");
                foreach (StockRow r in StockRows()) sb.Append(c.Sim.State.Stock.Qty(r.Id)).Append(' ').Append(r.Name.ToLowerInvariant()).Append("   ");
                return sb.ToString();
            });
            more.Add(onHand);
            BuildSupplierCards(c, more);   // step 2.3: loyalty levels
            root.Add(more);
        }

        private static string RestockFoldText() { return _restockMore ? "Hide suppliers and stock" : "All suppliers and stock on hand"; }

        private static void BuildProductDetail(UiCtx c, ProductDef p, VisualElement root)
        {
            Simulation sim = c.Sim;
            root.Add(Ui.Hero(StockPic(p.ItemId)));
            root.Add(Ui.TitleText(p.Name, "detail-title"));
            string use = Catalog.IsExtra(p.ItemId) ? " " + Catalog.Extra(p.ItemId).Hint + " while in stock." : Catalog.IsIngredient(p.ItemId) ? " " + Catalog.UsedByText(p.ItemId) + "." : "";
            root.Add(Ui.Lead(p.Portions + " portions from " + p.Supplier.TrimEnd('.') + "." + use));
            string locked = LockReason(sim, p);
            if (locked != null) root.Add(Ui.Text(locked, "why", "t-wrap"));
            root.Add(LiveStars(c, () => Simulation.TierQuality(p, c.Sim.TierOf(p.Id))));
            root.Add(Ui.Big3(c,
                ("Pack", () => Ui.Money(c.Sim.PackPriceNow(p))),
                ("Each", () => Ui.Money(c.Sim.PackPriceNow(p) / p.Portions)),
                ("Left", () => c.Sim.State.Stock.Qty(p.ItemId).ToString())));

            Ui.KeyValue(root, "Sold today", SoldText(sim, sim.Day, p.ItemId));
            Ui.KeyValue(root, "Sold yesterday", SoldText(sim, sim.Day - 1, p.ItemId));

            root.Add(Ui.SectionTitle("Quality tier"));
            if (p.Quality >= 5) root.Add(Ui.Text("Already 5 stars.", "t-small", "t-soft"));
            else if (!sim.HasTierChoice(p)) root.Add(Ui.Text("Standard only.", "t-small", "t-soft"));   // step 3.6: Cash & Carry
            else
            {
                string[] names = Balance.Loyalty.TierNames;
                VisualElement seg = Ui.Segmented(c, names, i => c.Sim.TierOf(p.Id) == i, i => c.Sim.SetTier(p.Id, i), true);
                int idx = 0;
                foreach (VisualElement child in seg.Children())
                {
                    int tier = idx++;
                    c.Enabled(child, () => c.Sim.TierBlockReason(p, tier) == null);
                    Tooltip.Add(child, () => c.Sim.TierBlockReason(p, tier) ?? (tier == 0 ? "Standard quality and price." : names[tier] + ": +" + Balance.Loyalty.TierStars[tier] + " star" + (tier > 1 ? "s" : "") + ", pack " + Ui.Money(c.Sim.PackPriceFor(p, tier)) + "."));
                }
                root.Add(seg);
                for (int tier = 1; tier < names.Length; tier++)
                {
                    string why = sim.TierBlockReason(p, tier);
                    if (why != null) root.Add(Ui.Text(names[tier] + ": " + why, "why", "t-wrap"));
                }
            }

            string price = PackPriceText(sim, p);
            string group = MarketCatalog.GroupOf(p.ItemId);
            bool market = group != null && sim.State.Market.Started;
            if (price.IndexOf('(') >= 0 || market)
            {
                root.Add(Ui.SectionTitle("Price"));
                if (price.IndexOf('(') >= 0) root.Add(Ui.Text("Pack " + price, "t-small", "t-wrap"));
                if (market)
                {
                    int diff = sim.MarketPercent(group) - 100;
                    root.Add(Ui.Text("Market tonight: " + (diff == 0 ? "usual price" : PercentText(diff)) + (sim.StandingBonusApplies(p.Id) ? ", standing order -2%" : ""), "t-small", "t-soft", "t-wrap"));
                }
            }

            root.Add(Ui.SectionTitle("Storage"));
            root.Add(Ui.Text((Simulation.UsesCooler(p.ItemId) ? "Each pack takes " + p.Portions + " cooler spaces." : "Keeps on the shelf, no cooler space.")
                + " Keeps " + Plural(sim.HasWalkIn ? Catalog.GroupOf(p.ItemId).WalkInNights : Catalog.GroupOf(p.ItemId).Nights, "night", "nights") + ".", "t-small", "t-soft", "t-wrap"));

            if (sim.SupplierUnlocked(p.SupplierId))
            {
                root.Add(Ui.SectionTitle("Loyalty: " + p.Supplier));
                BuildLoyalty(c, root, p.SupplierId);
            }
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
                    if (sup.City != null && !c.Sim.CityOpen(sup.City)) continue;   // step 9.2: shown once its city is open
                    if (sup.NeedsRestaurant) root.Add(LockedSupplierCard(sup, c.Sim.SupplierLockedReason(id)));   // step 3.6
                    continue;
                }
                VisualElement card = Ui.Card("card-sunken");
                card.Add(Ui.BoldText(sup.Name, "t-big"));
                BuildLoyalty(c, card, id);
                root.Add(card);
            }
        }

        /// <summary>Level badge, progress to the next level and the discount (step 2.3).</summary>
        private static void BuildLoyalty(UiCtx c, VisualElement card, string id)
        {
            VisualElement badge = Ui.Chip(Simulation.LevelShort(c.Sim.SupplierLevel(id)), "star", "warm");
            badge.style.alignSelf = Align.FlexStart;
            c.Add(() => Ui.SetChipText(badge, Simulation.LevelShort(c.Sim.SupplierLevel(id))));
            c.Visible(badge, () => c.Sim.LoyaltyOn);
            Tooltip.Add(badge, () => "Level: " + Simulation.LevelName(c.Sim.SupplierLevel(id)) + ". Every $1 you pay this supplier is 1 point. Unused suppliers slowly lose points.");
            card.Add(badge);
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
        }
    }
}
