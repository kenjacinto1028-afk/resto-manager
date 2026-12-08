using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    /// <summary>
    /// The UI of the Shop (step 3.1): the list along the bottom (tabs Equipment / Tables / Seating / Decor, style chips, sort),
    /// the header line "Seats 4 - Cozy 6 (...) - $1,240", Undo / Redo / Done, a hint line, the bar over a selected item
    /// (Move, Turn, Colour, Sell) and the red reason label beside the mouse. All numbers and refusal texts come from Core.
    /// </summary>
    public sealed class ShopPanel
    {
        private static readonly string[] Tabs = { "Equipment", "Tables", "Seating", "Decor" };
        private static readonly string[] TabKinds = { null, FurnitureDef.KindTable, FurnitureDef.KindSeating, FurnitureDef.KindDecor };
        private static readonly string[] Styles = { "All", "Modern", "Rustic", "Cute" };
        private static readonly string[] StyleIds = { null, FurnitureDef.StyleModern, FurnitureDef.StyleRustic, FurnitureDef.StyleCute };
        private static readonly string[] Sorts = { "Price", "Cozy", "Name" };
        private static readonly string[] EquipSorts = { "Price", "Name" };

        private readonly UiRoot _ui;
        private readonly VisualElement _layer;
        private readonly UiCtx _ctx;
        private readonly VisualElement _panel;
        private readonly VisualElement _cards;
        private readonly VisualElement _selBar;
        private readonly Label _selName;
        private readonly Button _selMove, _selTurn, _selColour, _selSell;
        private readonly Label _cursorLabel;
        private int _tab = 1, _style, _sort, _eqSort;
        private readonly VisualElement _chips, _sortFurn, _sortEquip;
        private string _builtKey = "";

        private Simulation Sim { get { return _ui.Sim; } }
        private ShopMode BM { get { return ShopMode.Instance; } }

        public ShopPanel(UiRoot ui, VisualElement layer)
        {
            _ui = ui;
            _layer = layer;
            _ctx = new UiCtx(ui.Runner, ui);

            _panel = Ui.Col("build-panel");
            layer.Add(_panel);

            // header: seats, cozy, cash, undo / redo / done
            VisualElement head = Ui.Row("build-head");
            Label title = Ui.BoldText("Shop", "t-big");
            title.style.marginRight = 12;
            head.Add(title);
            Label summary = Ui.BoldText("", "t");
            _ctx.Text(summary, HeaderText);
            head.Add(summary);
            head.Add(Ui.Spacer());
            Button undo = Ui.Btn("Undo", () => { if (BM != null) BM.DoUndo(); }, "", "back");
            Button redo = Ui.Btn("Redo", () => { if (BM != null) BM.DoRedo(); }, "", "forward");
            undo.style.marginRight = 6; redo.style.marginRight = 10;
            _ctx.Enabled(undo, () => Sim != null && Sim.CanUndo);
            _ctx.Enabled(redo, () => Sim != null && Sim.CanRedo);
            Tooltip.Add(undo, () => Sim == null ? "" : (Sim.CanUndo ? "Take back the last change, with its cost (Ctrl+Z)." : "Nothing to undo."));
            Tooltip.Add(redo, () => Sim == null ? "" : (Sim.CanRedo ? "Do the change again (Ctrl+Y)." : "Nothing to redo."));
            head.Add(undo); head.Add(redo);
            Button done = Ui.Btn("Done", () => { if (BM != null) BM.Exit(); }, "primary", "check");
            Tooltip.Add(done, "Leave the Shop and carry on with the day (B or Esc).");
            head.Add(done);
            _panel.Add(head);

            // hint / reason line
            Label hint = Ui.Text("", "t-small", "t-wrap");
            _ctx.Text(hint, () => BM != null ? BM.Hint ?? "" : "");
            _ctx.Class(hint, "build-bad", () => BM != null && BM.HintBad);
            hint.AddToClassList("build-hint");
            _panel.Add(hint);

            // tabs, style chips, sort
            VisualElement bar = Ui.Row("build-bar");
            bar.Add(Ui.Segmented(_ctx, Tabs, i => _tab == i, i => { _tab = i; }));
            _chips = Ui.Segmented(_ctx, Styles, i => _style == i, i => { _style = i; }, true);
            _chips.style.marginLeft = 14;
            bar.Add(_chips);
            bar.Add(Ui.Spacer());
            Label sl = Ui.Text("Sort", "t-small", "t-soft");
            sl.style.marginRight = 6;
            bar.Add(sl);
            _sortFurn = Ui.Segmented(_ctx, Sorts, i => _sort == i, i => { _sort = i; }, true);
            _sortEquip = Ui.Segmented(_ctx, EquipSorts, i => _eqSort == i, i => { _eqSort = i; }, true);
            bar.Add(_sortFurn);
            bar.Add(_sortEquip);
            _panel.Add(bar);

            ScrollView scroll = new ScrollView(ScrollViewMode.Horizontal);
            scroll.AddToClassList("build-scroll");
            _cards = scroll.contentContainer;
            _cards.AddToClassList("row");
            _panel.Add(scroll);

            // bar over a selected item
            _selBar = Ui.Row("build-selbar");
            _selName = Ui.BoldText("", "t");
            _selName.style.marginRight = 8;
            _selBar.Add(_selName);
            _selMove = Ui.Btn("Move", () => { if (BM != null) BM.BeginMove(BM.SelectedUid); }, "", null);
            _selTurn = Ui.Btn("Turn", () => { if (BM != null) BM.DoTurn(BM.SelectedUid); }, "", null);
            _selColour = Ui.Btn("", () => { if (BM != null) BM.DoNextColour(BM.SelectedUid); }, "", null);
            _selSell = Ui.Btn("", () => { if (BM != null) BM.DoSell(BM.SelectedUid); }, "danger", null);
            foreach (Button b in new[] { _selMove, _selTurn, _selColour, _selSell }) { b.style.marginLeft = 4; _selBar.Add(b); }
            Tooltip.Add(_selMove, () => ReasonOr(s => Sim.MoveBlockReason(s.Uid, s.X, s.Z), "Pick it up and put it somewhere else."));
            Tooltip.Add(_selTurn, () => ReasonOr(s => Sim.TurnBlockReason(s.Uid), "Turn a quarter round (R)."));
            Tooltip.Add(_selColour, () => ReasonOr(s => s.Def.Colors < 2 ? "This one comes in one colour." : Sim.RecolourBlockReason(s.Uid, (s.Color + 1) % s.Def.Colors), "Next colour. Costs " + Wallet.Money(Balance.Build.RecolourPrice) + "."));
            Tooltip.Add(_selSell, () => ReasonOr(s => Sim.SellBlockReason(s.Uid), "Sell it back for part of its price."));
            layer.Add(_selBar);

            _cursorLabel = Ui.BoldText("", "build-cursor");
            _cursorLabel.pickingMode = PickingMode.Ignore;
            layer.Add(_cursorLabel);
            _ctx.Refresh();
        }

        private string ReasonOr(Func<PlacedItem, string> reason, string ok)
        {
            if (Sim == null || BM == null) return "";
            PlacedItem p = Sim.State.Furniture.ByUid(BM.SelectedUid);
            if (p == null) return "";
            string r = reason(p);
            return r ?? ok;
        }

        private string HeaderText()
        {
            Simulation s = Sim;
            if (s == null) return "";
            return (s.AtRestaurant ? s.HerePlace.Name + " restaurant  -  " : "") + "Seats " + s.Seats.Count + "  -  " + s.CozyText() + "  -  " + Wallet.Money(s.Cash);
        }

        // ------------------------------------------------------------------ cards

        private void RebuildCards()
        {
            _cards.Clear();
            if (_tab == 0) { RebuildEquipment(); return; }
            List<FurnitureDef> list = new List<FurnitureDef>();
            for (int i = 0; i < Catalog.Furniture.Length; i++)
            {
                FurnitureDef d = Catalog.Furniture[i];
                if (d.Kind != TabKinds[_tab]) continue;
                if (StyleIds[_style] != null && d.Style != StyleIds[_style]) continue;
                if (!d.SoldAt(_ui.Sim.Area.Venue)) continue;
                list.Add(d);
            }
            int sort = _sort;
            list.Sort((a, b) =>
            {
                int c = sort == 0 ? a.Price.CompareTo(b.Price) : sort == 1 ? b.Cozy.CompareTo(a.Cozy) : string.CompareOrdinal(a.Name, b.Name);
                return c != 0 ? c : string.CompareOrdinal(a.Name, b.Name);
            });
            if (list.Count == 0) _cards.Add(Ui.Text("Nothing here matches that style.", "t-soft"));
            for (int i = 0; i < list.Count; i++) _cards.Add(MakeCard(list[i]));
        }

        /// <summary>The Equipment tab: the non-recipe upgrades (street sign, litter bin, second fridge...). Bought exactly like in the old Upgrades window.</summary>
        private void RebuildEquipment()
        {
            List<UpgradeDef> list = new List<UpgradeDef>();
            for (int i = 0; i < Catalog.Upgrades.Length; i++)
                if (!Catalog.Upgrades[i].IsRecipe && !Catalog.Upgrades[i].Hidden) list.Add(Catalog.Upgrades[i]);
            int sort = _eqSort;
            list.Sort((a, b) =>
            {
                int c = sort == 0 ? a.Price.CompareTo(b.Price) : string.CompareOrdinal(a.Name, b.Name);
                return c != 0 ? c : string.CompareOrdinal(a.Name, b.Name);
            });
            if (list.Count == 0) _cards.Add(Ui.Text("Nothing to buy here.", "t-soft"));
            for (int i = 0; i < list.Count; i++) _cards.Add(MakeEquipmentCard(list[i]));
        }

        private VisualElement MakeEquipmentCard(UpgradeDef def)
        {
            Button card = new Button();
            card.AddToClassList("build-card");
            card.AddToClassList("build-card-wide");
            card.text = "";
            Label name = Ui.BoldText(def.Name, "t");
            name.pickingMode = PickingMode.Ignore;
            card.Add(name);
            Label price = Ui.BoldText(Wallet.Money(def.Price), "t");
            price.pickingMode = PickingMode.Ignore;
            card.Add(price);
            Label desc = Ui.Text(def.Description, "t-small", "t-soft", "t-wrap");
            desc.pickingMode = PickingMode.Ignore;
            card.Add(desc);
            Label status = Ui.BoldText("", "t-small");
            status.pickingMode = PickingMode.Ignore;
            card.Add(status);
            UpgradeDef d = def;
            _ctx.Text(status, () => Sim == null ? "" : Sim.Owns(d.Id) ? "Owned" : (Sim.BuyBlockReason(d.Id) ?? "Click to buy"));
            card.clicked += () =>
            {
                Ui.Click();
                if (Sim != null && !Sim.Owns(d.Id)) { string r = Sim.BuyBlockReason(d.Id); if (r != null) _ui.Runner.AddToast(r); else Sim.BuyUpgrade(d.Id); }
                UiRoot.MarkDirty();
            };
            _ctx.Class(card, "poor", () => Sim != null && (Sim.Owns(d.Id) || Sim.BuyBlockReason(d.Id) != null));
            Tooltip.Add(card, () => d.Name + ": " + Wallet.Money(d.Price) + ". " + d.Description + (Sim != null && Sim.Owns(d.Id) ? " You own this." : ""));
            return card;
        }

        private VisualElement MakeCard(FurnitureDef def)
        {
            Button card = new Button();
            card.AddToClassList("build-card");
            card.text = "";
            VisualElement sw = Ui.El("build-swatch");
            sw.style.backgroundColor = FurnitureView.Swatch(def, 0);
            sw.pickingMode = PickingMode.Ignore;
            card.Add(sw);
            Label name = Ui.BoldText(def.Name, "t");
            name.pickingMode = PickingMode.Ignore;
            card.Add(name);
            Label price = Ui.BoldText(Wallet.Money(def.Price), "t");
            price.pickingMode = PickingMode.Ignore;
            card.Add(price);
            string facts = (def.HasSeats ? def.Seats + " seats  " : "") + "Cozy " + Simulation.PointsText(def.Cozy);
            Label f = Ui.Text(facts, "t-small", "t-soft");
            f.pickingMode = PickingMode.Ignore;
            card.Add(f);
            Label st = Ui.Text(Cap(def.Style), "t-small", "t-soft");
            st.pickingMode = PickingMode.Ignore;
            card.Add(st);
            if (def.Colors > 1)
            {
                VisualElement dots = Ui.Row("build-dots");
                dots.pickingMode = PickingMode.Ignore;
                for (int i = 0; i < def.Colors; i++)
                {
                    VisualElement dot = Ui.El("build-dot");
                    dot.style.backgroundColor = FurnitureView.Swatch(def, i);
                    dot.pickingMode = PickingMode.Ignore;
                    dots.Add(dot);
                }
                card.Add(dots);
            }
            FurnitureDef d = def;
            card.clicked += () => { Ui.Click(); if (BM != null) BM.BeginPlace(d, 0); UiRoot.MarkDirty(); };
            _ctx.Class(card, "on", () => BM != null && BM.Holding && !BM.Moving && BM.HoldDef == d);
            _ctx.Class(card, "poor", () => Sim != null && Sim.Cash < d.Price);
            Tooltip.Add(card, () => d.Name + ": " + Wallet.Money(d.Price) + ". " + (d.HasSeats ? d.Seats + " seats. " : "") + "Cozy " + Simulation.PointsText(d.Cozy) + ", " + Cap(d.Style) + " style. " + (Sim != null && Sim.Cash < d.Price ? "You cannot afford it yet." : "Click, then click the " + (Sim != null ? Sim.Area.Word : "patio") + "."));
            return card;
        }

        private static string Cap(string s) { return string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1); }

        // ------------------------------------------------------------------ every frame

        public void Tick()
        {
            if (Sim == null || BM == null) return;
            bool equip = _tab == 0;
            Ui.Show(_chips, !equip);
            Ui.Show(_sortFurn, !equip);
            Ui.Show(_sortEquip, equip);
            string key = _tab + "/" + _style + "/" + _sort + "/" + _eqSort;
            if (key != _builtKey) { _builtKey = key; RebuildCards(); }
            _ctx.Refresh();

            // the item bar
            PlacedItem p = Sim.State.Furniture.ByUid(BM.SelectedUid);
            Vector2 gui;
            bool show = p != null && !BM.Holding && BM.ScreenAbove(p, out gui);
            if (show && _layer.panel != null)
            {
                BM.ScreenAbove(p, out gui);
                Vector2 pp = RuntimePanelUtils.ScreenToPanel(_layer.panel, gui);
                _selBar.style.left = pp.x - 150;
                _selBar.style.top = Mathf.Max(8f, pp.y - 46f);
                _selName.text = p.Def.Name;
                Ui.SetBtnText(_selColour, p.Def.Colors > 1 ? "Colour " + Wallet.Money(Balance.Build.RecolourPrice) : "Colour");
                Ui.SetBtnText(_selSell, "Sell +" + Wallet.Money(Sim.SellPrice(p.Uid)));
                _selColour.SetEnabled(p.Def.Colors > 1 && Sim.RecolourBlockReason(p.Uid, (p.Color + 1) % p.Def.Colors) == null);
                _selTurn.SetEnabled(Sim.TurnBlockReason(p.Uid) == null);
                _selSell.SetEnabled(Sim.SellBlockReason(p.Uid) == null);
                _selMove.SetEnabled(Sim.MoveBlockReason(p.Uid, p.X, p.Z) == null);
            }
            Ui.Show(_selBar, show);

            // the reason beside the mouse
            bool bad = BM.Holding && BM.HintBad && BM.CursorOnGround && !string.IsNullOrEmpty(BM.Hint) && _layer.panel != null;
            Ui.Show(_cursorLabel, bad);
            if (bad)
            {
                Vector2 pp = RuntimePanelUtils.ScreenToPanel(_layer.panel, _ui.MouseGui);
                _cursorLabel.text = BM.Hint;
                _cursorLabel.style.left = pp.x + 18;
                _cursorLabel.style.top = pp.y + 12;
            }
        }
    }
}
