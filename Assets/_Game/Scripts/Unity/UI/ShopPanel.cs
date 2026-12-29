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
    /// At a restaurant (step 3.3) there is also a Kitchen tab (the three machines, a sortable Layout table, a summary and a tip)
    /// and a Heat map button in the header. Step 5.4: a Build tab with the three floor tools (locked while you rent) and a price tag at the pointer.
    /// Step 5.4b: the Build tab has Floor / Walls / Rooms: the wall tools, and a card per room with its name, seats and style.
    /// Step 6.12: a "Select several" switch, a bar for several items (Move, Copy, Sell), a Layouts tab and its confirm row.
    /// </summary>
    public sealed class ShopPanel
    {
        private static readonly string[] Tabs = { "Equipment", "Tables", "Seating", "Decor", "Kitchen", "Build", "Layouts" };
        private const int KitchenTab = 4, BuildTab = 5, LayoutsTab = 6;
        private static readonly string[] TabKinds = { null, FurnitureDef.KindTable, FurnitureDef.KindSeating, FurnitureDef.KindDecor, null, null, null };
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
        private readonly VisualElement _chips, _sortFurn, _sortEquip, _tabBar;
        private readonly VisualElement _heat;
        private readonly Label _sortLabel;
        private readonly ScrollView _scroll;
        private ScrollView _kitchenTable;   // the right part of the Kitchen tab; null on other tabs
        private float _fitHeight;
        private readonly UiCtx _kctx;
        private string _builtKey = "";
        private static readonly string[] BuildChips = { "Floor", "Walls", "Rooms" };   // step 5.4b
        private const int WallsChip = 1, RoomsChip = 2;
        private int _buildChip;
        private readonly VisualElement _buildChips;

        // step 6.12: several items and saved layouts
        private static readonly string[] LayoutSorts = { "Newest", "Name", "Price" };
        private int _layoutSort, _renaming = -1;
        private string _layoutName = "";
        private readonly Button _selCopy;
        private readonly VisualElement _sortLayouts, _planRow;
        private readonly VisualElement _buyRow;   // step 6.18: confirm what you bought
        private readonly Dictionary<int, LayoutPlan> _previews = new Dictionary<int, LayoutPlan>();
        private int _stamp;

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
            title.style.marginRight = 8;
            head.Add(title);
            VisualElement place = HeadChip(head, "building", () => Sim.AtRestaurant ? Sim.HerePlace.Name + " restaurant" : "");
            _ctx.Visible(place, () => Sim != null && Sim.AtRestaurant);
            HeadChip(head, "armchair", () => "Seats " + Sim.Seats.Count);
            Tooltip.Add(HeadChip(head, "heart", () => "Cozy " + Simulation.PointsText(Sim.CozyPoints)), () => Sim == null ? "" : Sim.CozyText());
            HeadChip(head, "coins", () => Wallet.Money(Sim.Cash));
            head.Add(Ui.Spacer());
            Button undo = Ui.IconBtn("back", () => { if (BM != null) BM.DoUndo(); }, null);
            Button redo = Ui.IconBtn("forward", () => { if (BM != null) BM.DoRedo(); }, null);
            redo.style.marginRight = 10;
            _ctx.Enabled(undo, () => Sim != null && Sim.CanUndo);
            _ctx.Enabled(redo, () => Sim != null && Sim.CanRedo);
            Tooltip.Add(undo, () => Sim == null ? "" : (Sim.CanUndo ? "Undo: take back the last change, with its cost (Ctrl+Z)." : "Nothing to undo."));
            Tooltip.Add(redo, () => Sim == null ? "" : (Sim.CanRedo ? "Redo: do the change again (Ctrl+Y)." : "Nothing to redo."));
            head.Add(undo); head.Add(redo);
            // step 3.3: the heat map of where staff walk (restaurant only; the H key does the same)
            _heat = Ui.Switch(_ctx, "Heat map", () => HeatMapView.On, HeatMapView.Toggle);
            _heat.style.marginRight = 10;
            Tooltip.Add(_heat, "Show where staff walked today in the kitchen: blue a little, yellow more, red the busiest (" + KeyBinds.Label(KeyAction.HeatMap) + ").");
            head.Add(_heat);
            // step 6.12: the same as holding Shift
            VisualElement several = Ui.Switch(_ctx, "Select several", () => BM != null && BM.Several, () => { if (BM != null) BM.Several = !BM.Several; });
            several.style.marginRight = 10;
            Tooltip.Add(several, "Each click adds or takes away an item, and dragging a box on the ground selects what it touches. Holding Shift does the same.");
            head.Add(several);
            Button done = Ui.Btn("Done", () => { if (BM != null) BM.TryExit(); }, "primary", "check");
            _ctx.Class(done, "btn-primary", () => Sim == null || Sim.ShopPending == 0);   // step 6.18: then "Confirm purchases" is the main button
            Tooltip.Add(done, () => Sim != null && Sim.Phase == DayPhase.Midnight ? "Leave the Shop and go back to the day report (B or Esc)." : "Leave the Shop and carry on with the day (B or Esc).");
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
            _tabBar = Ui.Segmented(_ctx, Tabs, i => _tab == i, i => { _tab = i; });
            _tabBar.AddToClassList("seg-main");
            _tabBar.AddToClassList("city-shop-tabs");
            bar.Add(_tabBar);
            _chips = Ui.Segmented(_ctx, Styles, i => _style == i, i => { _style = i; }, true);
            _chips.style.marginLeft = 14;
            bar.Add(_chips);
            // step 5.4b: the groups of the Build tab; another group puts the tool down
            _buildChips = Ui.Segmented(_ctx, BuildChips, i => _buildChip == i, i => { _buildChip = i; if (BM != null) BM.PickTool(null); }, true);
            _buildChips.style.marginLeft = 14;
            bar.Add(_buildChips);
            bar.Add(Ui.Spacer());
            _sortLabel = Ui.Text("Sort", "t-small", "t-soft");
            _sortLabel.style.marginRight = 6;
            bar.Add(_sortLabel);
            _sortFurn = Ui.Segmented(_ctx, Sorts, i => _sort == i, i => { _sort = i; }, true);
            _sortEquip = Ui.Segmented(_ctx, EquipSorts, i => _eqSort == i, i => { _eqSort = i; }, true);
            bar.Add(_sortFurn);
            bar.Add(_sortEquip);
            _sortLayouts = Ui.Segmented(_ctx, LayoutSorts, i => _layoutSort == i, i => { _layoutSort = i; }, true);
            bar.Add(_sortLayouts);
            _panel.Add(bar);

            // step 6.12: the plan of a layout, to confirm or cancel
            _planRow = Ui.Row("build-plan");
            Label planText = Ui.Text("", "t-small", "t-wrap", "build-plan-text");
            planText.enableRichText = false;   // holds a typed name
            _ctx.Text(planText, PlanText);
            _planRow.Add(planText);
            Button confirm = Ui.Btn("Confirm", () => { if (BM != null) BM.ConfirmPlan(); }, "primary");
            _ctx.Enabled(confirm, () => BM != null && BM.Plan != null && BM.Plan.Reason == null);
            Tooltip.Add(confirm, () => BM == null || BM.Plan == null ? "" : BM.Plan.Reason ?? "Set the room up like this. One Undo takes it all back.");
            _planRow.Add(confirm);
            Button cancel = Ui.Btn("Cancel", () => { if (BM != null) BM.ClosePlan(); });
            cancel.style.marginLeft = 6;
            _planRow.Add(cancel);
            _panel.Add(_planRow);
            _buyRow = BuildBuyRow();
            _panel.Add(_buyRow);

            _scroll = new ScrollView(ScrollViewMode.Horizontal);
            _scroll.AddToClassList("build-scroll");
            _cards = _scroll.contentContainer;
            _cards.AddToClassList("row");
            _cards.style.alignItems = Align.FlexStart;   // play test 1: a tall card keeps its top
            _panel.Add(_scroll);
            _kctx = _ctx.Child();

            // bar over a selected item
            _selBar = Ui.Row("build-selbar");
            _selName = Ui.BoldText("", "t");
            _selName.style.marginRight = 8;
            _selBar.Add(_selName);
            _selMove = Ui.Btn("Move", () => { if (BM == null) return; if (BM.Selected.Count > 1) BM.BeginGroupMove(); else BM.BeginMove(BM.SelectedUid); }, "", null);
            _selCopy = Ui.Btn("Copy", () => { if (BM != null) BM.BeginCopy(); }, "", null);   // step 6.12
            _selTurn = Ui.Btn("Turn", () => { if (BM != null) BM.DoTurn(BM.SelectedUid); }, "", null);
            _selColour = Ui.Btn("", () => { if (BM != null) BM.DoNextColour(BM.SelectedUid); }, "", null);
            _selSell = Ui.Btn("", () => { if (BM != null) BM.DoSellSelected(); }, "danger", null);
            foreach (Button b in new[] { _selMove, _selCopy, _selTurn, _selColour, _selSell }) { b.style.marginLeft = 4; _selBar.Add(b); }
            Tooltip.Add(_selMove, () => Several ? Sim.GroupMoveReason(BM.Selected, 0, 0) ?? "Pick them all up and put them somewhere else." : ReasonOr(s => Sim.MoveBlockReason(s.Uid, s.X, s.Z), "Pick it up and put it somewhere else."));
            Tooltip.Add(_selCopy, () => Sim == null || BM == null ? "" : "Buy the same again for " + Wallet.Money(Sim.GroupPrice(BM.Selected)) + ": a copy follows the mouse, every click buys one more.");
            Tooltip.Add(_selTurn, () => ReasonOr(s => Sim.TurnBlockReason(s.Uid), "Turn a quarter round (" + KeyBinds.Label(KeyAction.TurnFurniture) + ")."));
            Tooltip.Add(_selColour, () => ReasonOr(s => s.Def.IsMachine ? Sim.RecolourBlockReason(s.Uid, 1) : s.Def.Colors < 2 ? "This one comes in one colour." : Sim.RecolourBlockReason(s.Uid, (s.Color + 1) % s.Def.Colors), "Next colour. Costs " + Wallet.Money(Cost(Balance.Build.RecolourPrice)) + "."));
            Tooltip.Add(_selSell, () => Several ? Sim.GroupSellReason(BM.Selected) ?? "Sell them all back for part of their price." : ReasonOr(s => Sim.SellBlockReason(s.Uid), "Sell it back for part of its price."));
            layer.Add(_selBar);

            _cursorLabel = Ui.BoldText("", "build-cursor");
            _cursorLabel.pickingMode = PickingMode.Ignore;
            layer.Add(_cursorLabel);
            _ctx.Refresh();
        }

        // ------------------------------------------------------------------ step 6.18: confirm purchases

        /// <summary>The equipment picked and still for sale, or null.</summary>
        private UpgradeDef Picked
        {
            get { return Sim == null || BM == null || BM.PickedUpgrade == null || Sim.Owns(BM.PickedUpgrade) ? null : Catalog.Upgrade(BM.PickedUpgrade); }
        }

        private string BuyText()
        {
            if (Sim == null || BM == null) return "";
            UpgradeDef u = Picked;
            if (u != null) return u.Name + ", " + Wallet.Money(Sim.UpgradeCost(u)) + ". This cannot be undone.";
            int n = Sim.ShopPending;
            double cost = Sim.ShopPendingCost;
            string text = n + (n == 1 ? " change" : " changes") + (cost < -1e-9 ? ", you get " + Wallet.Money(-cost) + " back" : ", " + Wallet.Money(cost) + " in total");
            return BM.PendingWarn ? text + ". Confirm or cancel first." : text;
        }

        private VisualElement BuildBuyRow()
        {
            VisualElement row = Ui.Row("build-plan", "build-buy");
            Label text = Ui.BoldText("", "t-small", "t-wrap", "build-plan-text");
            _ctx.Text(text, BuyText);
            row.Add(text);
            Button confirm = Ui.Btn("Confirm purchases", () =>
            {
                if (Sim == null || BM == null) return;
                UpgradeDef u = Picked;
                if (u != null) { Sim.BuyUpgrade(u.Id); BM.PickedUpgrade = null; }
                else Sim.ConfirmPending();
                BM.PendingWarn = false;
                UiRoot.MarkDirty();
            }, "primary", "check");
            _ctx.BtnText(confirm, () => Picked != null ? "Confirm purchase" : "Confirm purchases");
            _ctx.Enabled(confirm, () => Picked == null || Sim.BuyBlockReason(Picked.Id) == null);
            row.Add(confirm);
            Button cancel = Ui.Btn("Cancel all", () =>
            {
                if (Sim == null || BM == null) return;
                if (Picked != null) BM.PickedUpgrade = null;
                else
                {
                    BM.CancelHold();
                    BM.Select(0);
                    BM.ClosePlan();
                    string r = Sim.CancelPending();
                    if (r != null) _ui.Runner.AddToast(r);
                    BM.PendingWarn = false;
                }
                UiRoot.MarkDirty();
            });
            _ctx.BtnText(cancel, () => Picked != null ? "Cancel" : "Cancel all");
            cancel.style.marginLeft = 6;
            row.Add(cancel);
            _ctx.Class(row, "warn", () => BM != null && BM.PendingWarn && Picked == null);
            return row;
        }

        private bool Several { get { return Sim != null && BM != null && BM.Selected.Count > 1; } }

        private string ReasonOr(Func<PlacedItem, string> reason, string ok)
        {
            if (Sim == null || BM == null) return "";
            PlacedItem p = Sim.State.Furniture.ByUid(BM.SelectedUid);
            if (p == null) return "";
            string r = reason(p);
            return r ?? ok;
        }

        private VisualElement HeadChip(VisualElement head, string icon, Func<string> text)
        {
            VisualElement chip = Ui.Chip("", icon);
            _ctx.Add(() => { if (Sim != null) Ui.SetChipText(chip, text()); });
            head.Add(chip);
            return chip;
        }

        // ------------------------------------------------------------------ the parts every card is made of

        private static Button ShopCard(VisualElement picture)
        {
            Button card = new Button();
            card.AddToClassList("build-card");
            card.text = "";
            CardAdd(card, picture);
            return card;
        }

        private static T CardAdd<T>(VisualElement card, T e) where T : VisualElement
        {
            e.pickingMode = PickingMode.Ignore;
            card.Add(e);
            return e;
        }

        private static VisualElement Swatch(Color colour, string icon = null)
        {
            VisualElement sw = Ui.El("build-swatch");
            sw.style.backgroundColor = colour;
            if (icon != null) { VisualElement i = Ui.Icon(icon, "icon-big"); sw.Add(i); }
            return sw;
        }

        /// <summary>The picture of a thing you can place (Resources/UI/Pics/item_id, made with tools/SceneShot), or the coloured bar if there is none.</summary>
        private static VisualElement ItemPicture(FurnitureDef def, Color colour, string icon = null)
        {
            Texture2D t = def == null ? null : Resources.Load<Texture2D>("UI/Pics/item_" + def.Id);
            if (t == null) return Swatch(colour, icon);
            VisualElement e = Ui.El("build-item");
            e.style.backgroundImage = new StyleBackground(t);
            return e;
        }

        /// <summary>The bottom line of a card: what you can do with it, or why not.</summary>
        private static Label State(VisualElement card) { return CardAdd(card, Ui.BoldText("", "t-small", "t-wrap", "build-state")); }

        private static void SetState(Label l, string text, bool warn, bool good = false)
        {
            if (l.text != text) l.text = text;
            l.EnableInClassList("t-warn", warn);
            l.EnableInClassList("t-good", good);
        }

        // ------------------------------------------------------------------ cards

        private void RebuildCards()
        {
            _cards.Clear();
            _kctx.Clear();
            _kitchenTable = null;
            if (_tab == 0) { RebuildEquipment(); return; }
            if (_tab == KitchenTab) { RebuildKitchen(); return; }
            if (_tab == BuildTab) { RebuildBuild(); return; }
            if (_tab == LayoutsTab) { RebuildLayouts(); return; }
            List<FurnitureDef> list = new List<FurnitureDef>();
            for (int i = 0; i < Catalog.Furniture.Length; i++)
            {
                FurnitureDef d = Catalog.Furniture[i];
                if (d.Kind != TabKinds[_tab]) continue;
                if (StyleIds[_style] != null && d.Style != StyleIds[_style]) continue;
                if (!d.SoldAt(_ui.Sim.Area.Venue)) continue;
                list.Add(d);
            }
            if (FurnitureDef.KindDecor == TabKinds[_tab] && _ui.Sim.HasPet && _ui.Sim.Area.Venue == Balance.City.RestaurantVenue) list.Add(Catalog.PetBasket);   // step 8.8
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
        /// <summary>A price as it counts under today's rules (step 7.2: free building).</summary>
        private double Cost(double price) { return Sim != null ? Sim.BuildCost(price) : price; }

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
            VisualElement pic = Ui.Pic("equip_" + def.Id, "mint", "package");
            pic.AddToClassList("build-pic");
            Button card = ShopCard(pic);
            CardAdd(card, Ui.BoldText(def.Name, "t", "t-wrap"));
            Label price = CardAdd(card, Ui.BoldText(Wallet.Money(Sim != null ? Sim.UpgradeCost(def) : def.Price), "t"));
            _ctx.Text(price, () => Wallet.Money(Sim != null ? Sim.UpgradeCost(def) : def.Price));   // step 7.2: free building
            CardAdd(card, Ui.Text(def.Description, "t-small", "t-soft", "t-wrap"));
            Label status = State(card);
            UpgradeDef d = def;
            _ctx.Add(() =>
            {
                if (Sim == null) return;
                if (Sim.Owns(d.Id)) SetState(status, "Owned", false, true);
                else { string r = Sim.BuyBlockReason(d.Id); SetState(status, r ?? (BM != null && BM.PickedUpgrade == d.Id ? "Confirm above" : "Click to buy"), r != null); }
            });
            card.clicked += () =>
            {
                Ui.Click();
                if (Sim != null && BM != null && !Sim.Owns(d.Id)) { string r = Sim.BuyBlockReason(d.Id); if (r != null) _ui.Runner.AddToast(r); else BM.PickedUpgrade = d.Id; }   // step 6.18: the bar asks first
                UiRoot.MarkDirty();
            };
            _ctx.Class(card, "poor", () => Sim != null && !Sim.Owns(d.Id) && Sim.BuyBlockReason(d.Id) != null);
            _ctx.Class(card, "owned", () => Sim != null && Sim.Owns(d.Id));
            _ctx.Class(card, "on", () => BM != null && BM.PickedUpgrade == d.Id);
            Tooltip.Add(card, () => d.Name + ": " + Wallet.Money(Sim != null ? Sim.UpgradeCost(d) : d.Price) + ". " + d.Description + (Sim != null && Sim.Owns(d.Id) ? " You own this." : ""));
            return card;
        }

        private VisualElement MakeCard(FurnitureDef def)
        {
            Button card = ShopCard(ItemPicture(def, FurnitureView.Swatch(def, 0)));
            CardAdd(card, Ui.BoldText(def.Name, "t", "t-wrap"));
            Label price = CardAdd(card, Ui.BoldText(Wallet.Money(Cost(def.Price)), "t"));
            _ctx.Text(price, () => Wallet.Money(Cost(def.Price)));
            CardAdd(card, Ui.Text((def.HasSeats ? def.Seats + " seats, " : "") + "cozy " + Simulation.PointsText(def.Cozy) + ", " + Cap(def.Style), "t-small", "t-soft", "t-wrap"));
            // step 4.5: what an upgrade does, and when the Shop starts selling it
            if (def.Effect.Length > 0) CardAdd(card, Ui.Text(def.Effect, "t-small", "t-wrap"));
            if (def.Colors > 1)
            {
                VisualElement dots = CardAdd(card, Ui.Row("build-dots"));
                for (int i = 0; i < def.Colors; i++)
                {
                    VisualElement dot = Ui.El("build-dot");
                    dot.style.backgroundColor = FurnitureView.Swatch(def, i);
                    CardAdd(dots, dot);
                }
            }
            Label state = State(card);
            _ctx.Add(() =>
            {
                string locked = Sim != null ? Sim.FurnitureLockedReason(def) : null;
                bool poor = Sim != null && Sim.Cash < Cost(def.Price) && Cost(def.Price) > 0;
                SetState(state, locked ?? (poor ? "Not enough cash" : "Click, then place it"), locked != null || poor);
            });
            FurnitureDef d = def;
            card.clicked += () =>
            {
                Ui.Click();
                string locked = Sim != null ? Sim.FurnitureLockedReason(d) : null;   // step 4.5
                if (locked != null) _ui.Runner.AddToast(locked + "."); else if (BM != null) BM.BeginPlace(d, 0);
                UiRoot.MarkDirty();
            };
            _ctx.Class(card, "on", () => BM != null && BM.Holding && !BM.Moving && BM.HoldDef == d);
            _ctx.Class(card, "poor", () => Sim != null && (Sim.Cash < Cost(d.Price) && Cost(d.Price) > 0 || Sim.FurnitureLockedReason(d) != null));
            Tooltip.Add(card, () => d.Name + ": " + Wallet.Money(Cost(d.Price)) + ". " + (d.HasSeats ? d.Seats + " seats. " : "") + "Cozy " + Simulation.PointsText(d.Cozy) + ", " + Cap(d.Style) + " style. " + (d.Effect.Length > 0 ? d.Effect + " " : "") + (Sim != null && Sim.FurnitureLockedReason(d) != null ? Sim.FurnitureLockedReason(d) + "." : Sim != null && Sim.Cash < Cost(d.Price) && Cost(d.Price) > 0 ? "You cannot afford it yet." : "Click, then click the " + (Sim != null ? Sim.Area.Word : "patio") + "."));
            return card;
        }

        // ------------------------------------------------------------------ step 6.12: saved layouts

        private LayoutPlan PreviewOf(int index)
        {
            LayoutPlan p;
            if (!_previews.TryGetValue(index, out p)) _previews[index] = p = Sim.PreviewLayout(index);
            return p;
        }

        private static string PlaceText(string id) { return id == Balance.City.CornerId ? Catalog.CornerStreet.Name : Catalog.PlaceName(id); }

        private static string ResultText(LayoutPlan p)
        {
            List<string> l = new List<string>();
            if (p.Buys > 0) l.Add("buys " + p.Buys + " (" + Wallet.Money(p.BuyCost) + ")");
            if (p.Moves > 0) l.Add("moves " + p.Moves);
            if (p.Sells > 0) l.Add("sells " + p.Sells + " (+" + Wallet.Money(p.SellBack) + ")");
            if (p.Skips.Count > 0) l.Add("skips " + p.Skips.Count);
            return l.Count == 0 ? p.Reason ?? "" : Cap(string.Join(", ", l));
        }

        private string PlanText()
        {
            LayoutPlan p = BM != null ? BM.Plan : null;
            if (p == null || Sim == null || BM.PlanIndex >= Sim.Layouts.Count) return "";
            string total = p.Net > 1e-9 ? "costs " + Wallet.Money(p.Net) : p.Net < -1e-9 ? "you get " + Wallet.Money(-p.Net) + " back" : "costs nothing";
            string text = "\"" + Sim.Layouts[BM.PlanIndex].Name + "\": " + total + ". " + ResultText(p) + ".";
            if (p.Skips.Count > 0)
            {
                Dictionary<string, int> skips = new Dictionary<string, int>();
                foreach (LayoutSkip k in p.Skips) { string key = k.Name + ": " + k.Reason; int n; skips.TryGetValue(key, out n); skips[key] = n + 1; }
                text += " Skipped:";
                foreach (KeyValuePair<string, int> k in skips) text += " " + (k.Value > 1 ? k.Value + " x " : "") + k.Key;
            }
            return p.Reason == null ? text : text + " " + p.Reason;
        }

        private TextField NameBox(string value, Action<string> changed)
        {
            TextField t = new TextField();
            t.AddToClassList("build-name");
            t.maxLength = Balance.Build.LayoutNameMax;
            t.SetValueWithoutNotify(value);
            t.RegisterValueChangedCallback(ev => changed(ev.newValue));
            // Enter (or Esc) leaves the box, so the game gets its keys back
            t.RegisterCallback<KeyDownEvent>(ev =>
            {
                if (ev.keyCode == KeyCode.Return || ev.keyCode == KeyCode.KeypadEnter || ev.keyCode == KeyCode.Escape) t.schedule.Execute(() => _ui.DropTextFocus());
            }, TrickleDown.TrickleDown);
            return t;
        }

        private void RebuildLayouts()
        {
            if (Sim == null) return;
            VisualElement first = Ui.Card("build-room");
            first.Add(Ui.BoldText("Name this layout", "t"));
            TextField name = NameBox(_layoutName, v => _layoutName = v);
            Tooltip.Add(name, "A name for this room, up to " + Balance.Build.LayoutNameMax + " characters.");
            first.Add(name);
            Button save = Ui.Btn("Save this room", () =>
            {
                if (Sim == null) return;
                string r = Sim.SaveLayoutReason(_layoutName);
                if (r != null) { _ui.Runner.AddToast(r); return; }
                Sim.SaveLayout(_layoutName);
                _layoutName = "";
                _builtKey = "";
            }, "primary");
            Tooltip.Add(save, () => Sim == null ? "" : Sim.SaveLayoutReason(_layoutName) ?? "Saves the tables, seats and decor. Machines, floors and walls are not saved.");
            _kctx.Class(save, "poor", () => Sim != null && Sim.SaveLayoutReason(_layoutName) != null);
            first.Add(save);
            _cards.Add(first);

            List<int> order = new List<int>();
            for (int i = 0; i < Sim.Layouts.Count; i++) order.Add(i);
            order.Sort((a, b) =>
            {
                SavedLayout x = Sim.Layouts[a], y = Sim.Layouts[b];
                int c = _layoutSort == 0 ? y.Day.CompareTo(x.Day) : _layoutSort == 1 ? string.CompareOrdinal(x.Name, y.Name) : PreviewOf(a).Net.CompareTo(PreviewOf(b).Net);
                return c != 0 ? c : b.CompareTo(a);   // the later one first
            });
            foreach (int i in order) _cards.Add(MakeLayoutCard(i));
            if (order.Count == 0) _cards.Add(Ui.Text("No saved layouts yet. Name this room and save it.", "t-soft"));
        }

        private VisualElement MakeLayoutCard(int index)
        {
            SavedLayout l = Sim.Layouts[index];
            VisualElement card = Ui.Card("build-room");
            if (_renaming == index)
            {
                string typed = l.Name;
                card.Add(NameBox(l.Name, v => typed = v));
                VisualElement row = Ui.Row("build-styles");
                row.Add(Ui.Btn("Keep name", () =>
                {
                    if (Sim == null) return;
                    string r = Sim.RenameLayoutReason(index, typed);
                    if (r != null) { _ui.Runner.AddToast(r); return; }
                    Sim.RenameLayout(index, typed);
                    _renaming = -1; _builtKey = "";
                }, "primary"));
                row.Add(Ui.Btn("Cancel", () => { _renaming = -1; _builtKey = ""; }));
                card.Add(row);
                return card;
            }
            Label title = Ui.BoldText(l.Name, "t");
            title.enableRichText = false;
            card.Add(title);
            card.Add(Ui.Text(PlaceText(l.Place) + ", day " + l.Day, "t-small", "t-soft"));
            int seats = 0;
            foreach (LayoutItem i in l.Items) { FurnitureDef d = Catalog.FurnitureItem(i.Id); if (d != null) seats += d.Seats; }
            card.Add(Ui.Text(l.Items.Count + (l.Items.Count == 1 ? " item, " : " items, ") + seats + " seats", "t-small", "t-soft"));
            Label result = Ui.Text("", "t-small", "t-wrap");
            _kctx.Text(result, () => Sim == null || index >= Sim.Layouts.Count ? "" : ResultText(PreviewOf(index)));
            Tooltip.Add(result, "What using it here would do. Pieces you have move for free, the rest is bought; what the layout does not use is sold for half.");
            card.Add(result);

            VisualElement buttons = Ui.Row("build-styles");
            Button use = Ui.Btn("Use", () => { if (BM != null) BM.ShowPlan(index); }, "warm");
            _kctx.Class(use, "poor", () => Sim != null && index < Sim.Layouts.Count && PreviewOf(index).Reason != null);
            Tooltip.Add(use, () => Sim == null || index >= Sim.Layouts.Count ? "" : PreviewOf(index).Reason ?? "Show it on the ground first, then confirm.");
            buttons.Add(use);
            buttons.Add(Ui.Btn("Rename", () => { if (BM != null) BM.ClosePlan(); _renaming = index; _builtKey = ""; }));
            buttons.Add(GameWindows.ConfirmBtn(_kctx, "Delete", "Sure?", "", () =>
            {
                if (Sim == null) return;
                if (BM != null) BM.ClosePlan();
                Sim.DeleteLayout(index);
                _renaming = -1; _builtKey = "";
            }, null, "Delete this layout. The furniture stays."));
            buttons.Add(GameWindows.ConfirmBtn(_kctx, "Replace", "Sure?", "", () =>
            {
                if (Sim == null) return;
                if (BM != null) BM.ClosePlan();
                string r = Sim.OverwriteLayoutReason(index);
                if (r != null) { _ui.Runner.AddToast(r); return; }
                Sim.OverwriteLayout(index);
                _builtKey = "";
            }, null, "Save this room over it. The name stays."));
            foreach (VisualElement b in buttons.Children()) b.AddToClassList("btn-small");
            card.Add(buttons);
            return card;
        }

        // ------------------------------------------------------------------ the Build tab (step 5.4)

        public void ShowBuildTab() { _tab = BuildTab; UiRoot.MarkDirty(); }

        private void RebuildBuild()
        {
            if (Sim == null || !Sim.OwnsHere)
            {
                VisualElement locked = Ui.Card("card-sunken");
                locked.Add(Ui.BoldText("Locked", "t-big"));
                locked.Add(Ui.Text(Simulation.BuildLockedText, "t-wrap"));
                locked.Add(Ui.Text("Lots are in Town, City, on each street's card.", "t-small", "t-soft", "t-wrap"));
                _cards.Add(locked);
                return;
            }
            if (_buildChip == RoomsChip) { RebuildRooms(); return; }
            if (_buildChip == WallsChip)
            {
                _cards.Add(MakeWallCard(WallTool.Wall, "Wall", Wallet.Money(Balance.Lot.WallPrice) + " an edge", "Splits the dining room into rooms.", new Color(0.62f, 0.55f, 0.48f), "Click or drag along the grid lines."));
                _cards.Add(MakeWallCard(WallTool.Half, "Half wall", Wallet.Money(Balance.Lot.HalfWallPrice) + " an edge", "A low divider. It does not make a room.", new Color(0.78f, 0.71f, 0.62f), "Click or drag along the grid lines."));
                _cards.Add(MakeWallCard(WallTool.Door, "Door", Wallet.Money(Balance.Lot.DoorPrice), "Two edges wide, inside the dining room.", new Color(0.55f, 0.38f, 0.26f), "Click between two dining cells."));
                _cards.Add(MakeWallCard(WallTool.Window, "Window", Wallet.Money(Balance.Lot.WindowPrice), "For outside walls. Adds cozy points.", new Color(0.66f, 0.84f, 0.95f),
                    "Click an outside wall of the dining room. Each adds " + Simulation.PointsText(Balance.Lot.WindowCozy) + " cozy, for up to " + Balance.Lot.WindowsMax + " windows."));
                _cards.Add(MakeWallCard(WallTool.Remove, "Remove walls", "Half the price back", "Walls, doors and windows.", new Color(0.93f, 0.66f, 0.62f), "Click a wall, door or window, or drag along walls."));
                AddBuildReason();
                return;
            }
            _cards.Add(MakeToolCard(FloorTool.Kitchen, "Kitchen floor", Wallet.Money(Balance.Lot.KitchenCellPrice) + " a cell", "More room for machines, to the west and back.", new Color(0.66f, 0.79f, 0.84f)));
            _cards.Add(MakeToolCard(FloorTool.Dining, "Dining floor", Wallet.Money(Balance.Lot.DiningCellPrice) + " a cell", "More room for tables, to the east and back.", new Color(0.91f, 0.84f, 0.66f)));
            _cards.Add(MakeToolCard(FloorTool.Remove, "Remove floor", "Half the price back", "The building you started with is free to remove and put back.", new Color(0.93f, 0.66f, 0.62f)));
            AddBuildReason();
        }

        private void AddBuildReason()
        {
            Label why = Ui.Text("", "t-wrap", "t-bad");
            why.style.width = 240;
            why.style.marginLeft = 8;
            _kctx.Text(why, () => Sim == null ? "" : Sim.BuildBlockReason() ?? "");
            _cards.Add(why);
        }

        private VisualElement MakeToolCard(FloorTool tool, string title, string price, string what, Color colour)
        {
            FloorTool t = tool;
            return MakeBuildCard(title, price, what, colour, "Click, then drag a rectangle on the ground.",
                () => BM != null && BM.Tool == t, () => BM.PickTool(BM.Tool == t ? (FloorTool?)null : t));
        }

        private VisualElement MakeWallCard(WallTool tool, string title, string price, string what, Color colour, string how)
        {
            WallTool t = tool;
            return MakeBuildCard(title, price, what, colour, how,
                () => BM != null && BM.WallToolInHand == t, () => BM.PickWallTool(BM.WallToolInHand == t ? (WallTool?)null : t));
        }

        private VisualElement MakeBuildCard(string title, string price, string what, Color colour, string how, Func<bool> inHand, Action toggle)
        {
            Button card = ShopCard(Swatch(colour, "wall"));
            CardAdd(card, Ui.BoldText(title, "t", "t-wrap"));
            CardAdd(card, Ui.BoldText(price, "t", "t-wrap"));
            CardAdd(card, Ui.Text(what, "t-small", "t-soft", "t-wrap"));
            Label state = State(card);
            _kctx.Add(() => SetState(state, inHand() ? "In your hand" : "Click to pick it up", false, inHand()));
            card.clicked += () =>
            {
                Ui.Click();
                if (BM == null || Sim == null) return;
                string r = Sim.BuildBlockReason();
                if (r != null) _ui.Runner.AddToast(r); else toggle();
                UiRoot.MarkDirty();
            };
            _kctx.Class(card, "on", inHand);
            _kctx.Class(card, "poor", () => Sim != null && Sim.BuildBlockReason() != null);
            Tooltip.Add(card, () => title + " (" + price + "). " + (Sim != null && Sim.BuildBlockReason() != null ? Sim.BuildBlockReason() : how));
            return card;
        }

        // ------------------------------------------------------------------ step 5.4b: the rooms

        /// <summary>Changes when a room appears, goes or moves, or a room style is bought (names, seats and picks refresh by themselves).</summary>
        private string RoomsKey()
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            foreach (DiningRoom r in Sim.Rooms) sb.Append(r.Cells[0].X).Append(',').Append(r.Cells[0].Z).Append(',').Append(r.Cells.Count).Append(';');
            for (int i = 0; i < StyleCatalog.All.Length; i++)
                if (StyleCatalog.All[i].Kind == StyleKinds.Room && Sim.Style.Owns(StyleCatalog.All[i].Id)) sb.Append(StyleCatalog.All[i].Id);
            return sb.ToString();
        }

        private void RebuildRooms()
        {
            for (int i = 0; i < Sim.Rooms.Count; i++) _cards.Add(MakeRoomCard(i));
        }

        private DiningRoom RoomNo(int index) { return Sim != null && index < Sim.Rooms.Count ? Sim.Rooms[index] : null; }

        private VisualElement MakeRoomCard(int index)
        {
            VisualElement card = Ui.Card("build-room");

            TextField name = new TextField();
            name.AddToClassList("build-name");
            name.maxLength = Balance.Lot.RoomNameMax;
            name.isDelayed = true;   // the name is taken on Enter or when you leave the box, not on every key
            name.SetValueWithoutNotify(RoomNo(index).Name);
            int game = _ui.Runner.Generation;
            name.RegisterValueChangedCallback(ev =>
            {
                if (Sim == null || game != _ui.Runner.Generation) return;   // another game was loaded meanwhile
                Sim.RenameRoom(index, ev.newValue);
                UiRoot.MarkDirty();
            });
            _kctx.Add(() => { DiningRoom r = RoomNo(index); if (r != null && !_ui.TextFocused && name.value != r.Name) name.SetValueWithoutNotify(r.Name); });
            // Enter (or Esc) also leaves the box, so the game gets its keys back
            name.RegisterCallback<KeyDownEvent>(ev =>
            {
                if (ev.keyCode == KeyCode.Return || ev.keyCode == KeyCode.KeypadEnter || ev.keyCode == KeyCode.Escape) name.schedule.Execute(() => _ui.DropTextFocus());
            }, TrickleDown.TrickleDown);
            Tooltip.Add(name, "Click to name this room. Enter keeps the name.");
            card.Add(name);

            VisualElement facts = Ui.Row();
            Label seats = Ui.BoldText("", "t-small");
            seats.style.marginRight = 8;
            _kctx.Text(seats, () => Sim == null ? "" : "Seats " + Sim.RoomSeats(index));
            facts.Add(seats);
            VisualElement tag = Ui.Chip("", "star", "good");
            _kctx.Add(() => { if (Sim != null) Ui.SetChipText(tag, Sim.RoomPrivateText(index)); });
            _kctx.Visible(tag, () => Sim != null && Sim.RoomIsPrivate(index));
            facts.Add(tag);
            Label why = Ui.Text("", "t-small", "t-soft");
            _kctx.Text(why, () => Sim == null ? "" : index == 0 ? "Main room" : Sim.RoomPrivateText(index));
            _kctx.Visible(why, () => Sim != null && !Sim.RoomIsPrivate(index));
            facts.Add(why);
            Tooltip.Add(facts, "A room behind a door with " + Balance.Lot.PrivateSeatsMin + " to " + Balance.Lot.PrivateSeatsMax + " seats is private: guests there rate you a little higher. Up to "
                + Balance.Lot.PrivateRoomsMax + " private rooms count.");
            card.Add(facts);

            Label style = Ui.Text("", "t-small", "t-soft");
            _kctx.Text(style, () =>
            {
                DiningRoom r = RoomNo(index);
                StyleItem item = r == null ? null : StyleCatalog.Get(r.StyleId);
                if (item == null) return "Style: same as Build, Style";
                return "Style: " + item.Name + (item.ColorNames.Length > 1 ? ", " + item.ColorNames[Mathf.Clamp(r.StyleColor, 0, item.ColorNames.Length - 1)] : "");
            });
            card.Add(style);

            VisualElement row = Ui.Row("build-styles");
            Button same = Ui.Btn("Same as Build, Style", () => { if (Sim != null) Sim.SetRoomStyle(index, ""); });
            same.AddToClassList("btn-small");
            _kctx.Class(same, "btn-on", () => { DiningRoom r = RoomNo(index); return r != null && r.StyleId.Length == 0; });
            row.Add(same);
            for (int i = 0; i < StyleCatalog.All.Length; i++)
            {
                StyleItem item = StyleCatalog.All[i];
                if (item.Kind != StyleKinds.Room || !Sim.Style.Owns(item.Id)) continue;
                for (int k = 0; k < item.ColorNames.Length; k++)
                {
                    int colour = k;
                    Button b = new Button();
                    b.AddToClassList("swatch");
                    b.style.backgroundColor = StyleLooks.Swatch(item, colour);
                    b.clicked += () => { Ui.Click(); if (Sim != null) Sim.SetRoomStyle(index, item.Id, colour); UiRoot.MarkDirty(); };
                    Tooltip.Add(b, item.ColorNames.Length > 1 ? item.Name + ", " + item.ColorNames[colour] : item.Name);
                    _kctx.Class(b, "on", () => { DiningRoom r = RoomNo(index); return r != null && r.StyleId == item.Id && r.StyleColor == colour; });
                    row.Add(b);
                }
            }
            card.Add(row);
            return card;
        }

        // ------------------------------------------------------------------ the Kitchen tab (step 3.3)

        private static List<string> PlacedRoles(Simulation sim)
        {
            List<string> l = new List<string>();
            for (int i = 0; i < Simulation.KitchenRoles.Length; i++) if (sim.KitchenHas(Simulation.KitchenRoles[i])) l.Add(Simulation.KitchenRoles[i]);
            return l;
        }

        private static string MachineName(string role) { FurnitureDef d = Catalog.MachineFor(role); return d == null ? role : d.Name; }

        private static string TilesText(int tiles) { return tiles + (tiles == 1 ? " tile" : " tiles"); }

        private static string ExtraText(double s) { return s > 1e-9 ? "+" + s.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " s" : "none"; }

        private void RebuildKitchen()
        {
            for (int i = 0; i < Simulation.KitchenRoles.Length; i++)
                if (!Catalog.MachineFor(Simulation.KitchenRoles[i]).Big) _cards.Add(MakeMachineCard(Simulation.KitchenRoles[i]));
            _cards.Add(MakeCopyCard(FurnitureDef.MachineTill, "Second till"));   // step 3.4
            _cards.Add(MakeCopyCard(FurnitureDef.MachineGrill, CopyTitle(FurnitureDef.MachineGrill, "grill")));
            _cards.Add(MakeCopyCard(FurnitureDef.MachineFryer, CopyTitle(FurnitureDef.MachineFryer, "fryer")));
            _cards.Add(MakeCopyCard(FurnitureDef.MachineWalkIn, "Walk-in cooler"));   // step 3.6
            for (int i = 0; i < Catalog.BigMachines.Length; i++) _cards.Add(MakeCopyCard(Catalog.BigMachines[i].Machine, Catalog.BigMachines[i].Name));   // step 3.7

            ScrollView right = new ScrollView(ScrollViewMode.Vertical);   // play test 1: it can be taller than the panel
            right.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            right.AddToClassList("build-table");
            right.style.marginLeft = 8;
            right.style.width = 660;
            _kitchenTable = right;
            Label summary = Ui.BoldText("", "t");
            _kctx.Text(summary, () => Sim == null ? "" : Sim.KitchenSummaryText());
            Tooltip.Add(summary, "How far staff walked in the kitchen today, and the seconds that added to orders. The first two tiles of each walk are free, every tile after that costs 0.3 s.");
            right.Add(summary);

            DataTable<int> t = new DataTable<int>("shop.kitchen") { Empty = "No machines in the kitchen yet." };
            t.DefaultSort = 2; t.DefaultDesc = true;
            t.Col(new Column<int>("Machine") { Grow = 1.3f, SortKey = r => Sim == null ? "" : Sim.KitchenMachineName(r), Text = r => Sim == null ? "" : Sim.KitchenMachineName(r), BoldText = true, Tip = "The grill, the fryer and the drinks station (and the second grill and fryer if you bought them)." });
            t.Col(new Column<int>("Lane", 80) { SortKey = r => Sim == null ? "" : Sim.KitchenLaneText(r), Text = r => Sim == null ? "" : Sim.KitchenLaneText(r), Tip = "Which window uses this machine. With the second till, window 1 takes the copy nearest its counter and window 2 takes the other one. Drinks are shared." });
            t.Col(new Column<int>("Tiles to counter", 110) { Right = true, DescFirst = true, SortKey = r => Sim == null ? 0 : Sim.KitchenTilesOfUid(r), Text = r => Sim == null ? "" : TilesText(Sim.KitchenTilesOfUid(r)), Tip = "Steps from the counter (the pass) of the window that uses it to where the person stands at the machine. Staff walk 1 tile in 0.3 s." });
            t.Col(new Column<int>("Extra per order", 110) { Right = true, DescFirst = true, SortKey = r => Sim == null ? 0.0 : Sim.KitchenExtraOfUid(r), Text = r => Sim == null ? "" : ExtraText(Sim.KitchenExtraOfUid(r)), Tip = "Seconds each order loses to walking: 0.3 s for every tile after the first two." });
            t.Col(new Column<int>("Trips today", 90) { Right = true, DescFirst = true, SortKey = r => Sim == null ? 0 : Sim.KitchenToday.TripsOfUid(r), Text = r => Sim == null ? "" : Sim.KitchenToday.TripsOfUid(r).ToString(), Tip = "How many times staff went to this machine today (food from the warmer needs no trip)." });
            t.Col(new Column<int>("Time walked today", 120) { Right = true, DescFirst = true, SortKey = r => Sim == null ? 0.0 : Sim.KitchenToday.SecondsOfUid(r), Text = r => Sim == null ? "" : "+" + Simulation.WalkTimeText(Sim.KitchenToday.SecondsOfUid(r)), Tip = "The seconds these trips added to orders today." });
            t.RowTip = r => Sim == null ? "" : Sim.KitchenMachineName(r) + " (" + Sim.KitchenLaneText(r) + "): " + TilesText(Sim.KitchenTilesOfUid(r)) + " from the counter, " + ExtraText(Sim.KitchenExtraOfUid(r)) + " per order, " + Sim.KitchenToday.TripsOfUid(r) + " trips today.";
            right.Add(t.Build(_kctx, () => Sim == null ? new List<int>() : Sim.KitchenMachineUids()));

            Label tip = Ui.Text("", "t-small", "t-soft", "t-wrap");
            _kctx.Text(tip, () => Sim == null ? "" : Sim.KitchenTip());
            right.Add(tip);
            _cards.Add(right);
        }

        /// <summary>Step 5.4: an own kitchen takes a third grill and fryer.</summary>
        private string CopyTitle(string role, string word) { return (Sim != null && Sim.OwnsHere && Sim.State.Furniture.MachineCount(role) >= 2 ? "Third " : "Second ") + word; }

        private VisualElement MakeMachineCard(string role)
        {
            FurnitureDef def = Catalog.MachineFor(role);
            Button card = ShopCard(ItemPicture(def, new Color(0.62f, 0.66f, 0.70f), "kitchen"));
            CardAdd(card, Ui.BoldText(def.Name, "t", "t-wrap"));
            CardAdd(card, Ui.Text("Comes with the kitchen", "t-small", "t-soft", "t-wrap"));
            Label status = State(card);
            string r = role;
            _kctx.Text(status, () => Sim == null ? "" : Sim.KitchenHas(r) ? "Placed: " + TilesText(Sim.KitchenTiles(r)) + " from the counter" : r == FurnitureDef.MachineFryer ? "Buy the Fryer in Recipes" : "Not placed");
            card.clicked += () =>
            {
                Ui.Click();
                PlacedItem p = Sim != null ? Sim.State.Furniture.MachineOf(r) : null;
                if (p != null && BM != null) BM.Select(p.Uid);
                UiRoot.MarkDirty();
            };
            _kctx.Class(card, "poor", () => Sim == null || !Sim.KitchenHas(r));
            _kctx.Class(card, "on", () => Sim != null && BM != null && Sim.State.Furniture.MachineOf(r) != null && BM.SelectedUid == Sim.State.Furniture.MachineOf(r).Uid);
            Tooltip.Add(card, () => def.Name + ". " + (Sim != null && Sim.KitchenHas(r) ? "It is " + TilesText(Sim.KitchenTiles(r)) + " from the counter, so each order that uses it takes " + ExtraText(Sim.KitchenExtra(r)) + " longer. Click it, then Move or Turn it to change that." : r == FurnitureDef.MachineFryer ? "You get the fryer when you buy the Fryer (Recipes). It then appears in the kitchen." : "Not in the kitchen."));
            return card;
        }

        /// <summary>Step 3.4: the Second till / grill / fryer cards. Clicking buys it and puts it at the best free spot; the reason it cannot be bought is shown greyed.</summary>
        private VisualElement MakeCopyCard(string role, string title)
        {
            Button card = ShopCard(ItemPicture(Catalog.MachineFor(role), new Color(0.62f, 0.66f, 0.70f), "kitchen"));
            CardAdd(card, Ui.BoldText(title, "t", "t-wrap"));
            Label price = CardAdd(card, Ui.BoldText(Wallet.Money(Cost(Catalog.CopyPrice(role))), "t"));
            _kctx.Text(price, () => Wallet.Money(Cost(Catalog.CopyPrice(role))));
            Label status = State(card);
            string r = role;
            // the long list of dishes of a big machine is in the tooltip
            string about = r == FurnitureDef.MachineTill ? "Opens window 2" : r == FurnitureDef.MachineWalkIn ? WalkInPitch : Catalog.MachineFor(r).Big ? "New dishes for your menu" : "A second cooking spot";
            status.parent.Insert(status.parent.IndexOf(status), Ui.Text(about, "t-small", "t-soft", "t-wrap"));
            _kctx.Add(() =>
            {
                if (Sim == null) return;
                string why = Sim.CopyBlockReason(r);
                SetState(status, why ?? "Click to buy", why != null);
            });
            card.clicked += () =>
            {
                Ui.Click();
                if (Sim == null || Sim.CopyBlockReason(r) != null) return;
                int uid = r == FurnitureDef.MachineTill ? Sim.BuyTill2() : r == FurnitureDef.MachineWalkIn ? Sim.BuyWalkIn() : Sim.BuyMachineCopy(r);
                if (uid != 0 && BM != null) BM.Select(uid);
                UiRoot.MarkDirty();
            };
            _kctx.Class(card, "poor", () => Sim == null || Sim.CopyBlockReason(r) != null);
            Tooltip.Add(card, () => title + " " + Wallet.Money(Cost(Catalog.CopyPrice(r))) + ". " + (Sim == null ? "" : Sim.CopyBlockReason(r) ?? (r == FurnitureDef.MachineTill ? "A second window on the counter: a second cook line, with its own queue." : r == FurnitureDef.MachineWalkIn ? "Walk-in cooler, $1,200: " + WalkInPitch + ". It goes behind the kitchen's back wall." : Catalog.MachineFor(r).Big ? BigPitch(r) + " Bought at the best free spot in the kitchen." : "Bought at the best free spot in the kitchen. Move it afterwards if you like.")));
            return card;
        }

        /// <summary>Step 3.7: what a big machine adds to the menu.</summary>
        private static string BigPitch(string role)
        {
            if (role == FurnitureDef.MachineOven) return "Margherita, Pepperoni and Garlic bread. Calzone, Bruschetta, Lasagna and Focaccia with their recipes. Pastries and cakes too, and bibingka in winter. Beef and ale pie with the bar counter.";
            if (role == FurnitureDef.MachinePasta) return "Spaghetti pomodoro. Carbonara, Minestrone and Mushroom risotto with their recipes.";
            if (role == FurnitureDef.MachinePlancha) return "Tacos and Nachos. Quesadilla, Enchiladas, Elote and Torta with their recipes.";
            if (role == FurnitureDef.MachineWok) return "Chicken adobo, Pancit, Lumpia and Garlic rice. Lechon kawali, Sisig, Sinigang, Tapsilog, Longsilog and Kare-kare with their recipes. Chinese, Korean and Thai wok dishes with theirs.";   // menu packs 2-4, 6
            if (role == FurnitureDef.MachineBamboo) return "Dumplings. Char siu bao, Dim sum basket and Wonton soup with their recipes. The Chinese wok dishes need the wok burner.";   // menu pack 3
            if (role == FurnitureDef.MachineKoreanGrill) return "Bibimbap. Tteokbokki, Bulgogi and Korean BBQ with their recipes. Kimchi fried rice and Japchae need the wok burner, Korean fried chicken the fryer.";   // menu pack 4
            if (role == FurnitureDef.MachineTandoor) return "Butter chicken. Dal, Naan, Biryani, Paneer tikka and Thali with their recipes. Samosas need the fryer.";   // menu pack 5
            if (role == FurnitureDef.MachineStockPot) return "Broth for ramen, udon and ph\u1edf: 6 hours a pot, up to 60 bowls. Ramen and udon also need the noodle boiler. Ph\u1edf needs only this pot.";   // step 4.7, menu pack 7
            if (role == FurnitureDef.MachineNoodle) return "Gyoza and Iced green tea. Shoyu ramen with the stock pot too, Spicy miso ramen with its recipe. Udon soup with the stock pot, from your first udon noodle delivery. Karaage needs the fryer.";
            if (role == FurnitureDef.MachineRange) return "Soup of the day and Roast chicken. Steak frites (with the fryer), the weekly special, Cr\u00e8me br\u00fbl\u00e9e, Duck confit, Beef Wellington and Chocolate fondant with their recipes. Guests at a table only.";   // step 5.3
            if (role == FurnitureDef.MachineWineFridge) return "House wine for guests at a table. Needs the alcohol licence.";
            if (role == FurnitureDef.MachineRotisserie) return "Shawarma, carved in seconds. Falafel needs the fryer.";   // menu pack 8
            if (role == FurnitureDef.MachineBar) return "Chicken wings and Pub fries from the fryer. Fish & chips, Bangers and mash, Beef and ale pie, Loaded wedges and Cocktail with their recipes. Beer taps need it too.";   // step 4.8
            if (role == FurnitureDef.MachineTaps) return "Draft beer and Cider. House brew with its recipe. Needs the bar counter.";
            return "Burrito. Tamales and Pozole with their recipes.";
        }

        private static readonly string WalkInPitch = "+" + Balance.Storage.WalkInPortions + " cooler space, fresh food keeps longer";

        private static string Cap(string s) { return string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1); }

        // ------------------------------------------------------------------ every frame

        /// <summary>Play test 1: the list is as tall as its tallest card (150 to 330).</summary>
        private void FitHeight()
        {
            float max = 0f;
            foreach (VisualElement child in _cards.Children())
            {
                float y = child.layout.yMax;
                if (!float.IsNaN(y) && !child.ClassListContains("build-table")) max = Mathf.Max(max, y);
            }
            if (max > 0f)
            {
                float want = Mathf.Clamp(max + 24f, 230f, 340f);   // card margin and the sideways scroll bar
                if (Mathf.Abs(want - _fitHeight) > 0.5f) { _fitHeight = want; _scroll.style.height = want; }
            }
            if (_kitchenTable != null && _fitHeight > 0f) _kitchenTable.style.height = _fitHeight - 24f;
        }

        public void Tick()
        {
            if (Sim == null || BM == null) return;
            bool resto = Sim.AtRestaurant;
            if (_tabBar.childCount > KitchenTab) Ui.Show(_tabBar[KitchenTab], resto);   // the Kitchen tab only exists at a restaurant
            if (!resto && _tab == KitchenTab) _tab = 1;
            if (_tabBar.childCount > BuildTab)   // step 5.4: at a restaurant; locked while you rent
            {
                Ui.Show(_tabBar[BuildTab], resto);
                Button build = _tabBar[BuildTab] as Button;
                if (build != null) Ui.SetBtnText(build, Sim.OwnsHere ? "Build" : "Build (locked)");
            }
            if (!resto && _tab == BuildTab) _tab = 1;
            if (_tab != BuildTab && BM.HasTool) BM.PickTool(null);
            Ui.Show(_heat, resto);
            bool kitchen = _tab == KitchenTab;
            bool equip = _tab == 0;
            bool floor = _tab == BuildTab;
            bool layouts = _tab == LayoutsTab;   // step 6.12
            Ui.Show(_chips, !equip && !kitchen && !floor && !layouts);
            Ui.Show(_sortFurn, !equip && !kitchen && !floor && !layouts);
            Ui.Show(_sortLayouts, layouts);
            if (!layouts) { BM.ClosePlan(); _renaming = -1; }
            Ui.Show(_planRow, BM.PlanIndex >= 0);
            if (_tab != 0) BM.PickedUpgrade = null;
            if (Sim.ShopPending == 0) BM.PendingWarn = false;
            Ui.Show(_buyRow, Picked != null || Sim.ShopPending > 0);
            int stamp = layouts ? BM.Stamp(Sim) : 0;
            if (stamp != _stamp) { _stamp = stamp; _previews.Clear(); }
            Ui.Show(_sortEquip, equip);
            Ui.Show(_sortLabel, !kitchen && !floor);
            Ui.Show(_buildChips, floor && Sim.OwnsHere);   // step 5.4b
            BM.BuildOpen = floor && Sim.OwnsHere;
            string key = _tab + "/" + _style + "/" + _sort + "/" + _eqSort + "/" + Sim.OwnsHere
                + CopyTitle(FurnitureDef.MachineGrill, "grill") + CopyTitle(FurnitureDef.MachineFryer, "fryer")
                + "/" + _ui.Runner.Generation + (layouts ? "/" + _layoutSort + "/" + Sim.Layouts.Count + (_layoutSort == 2 ? "/" + stamp : "") : "") + (floor ? "/" + _buildChip + (_buildChip == RoomsChip && Sim.OwnsHere ? "/" + RoomsKey() : "") : "");
            if (key != _builtKey) { _builtKey = key; RebuildCards(); }
            _ctx.Refresh();
            FitHeight();

            // the item bar (step 6.12: also for several items)
            IList<int> sel = BM.Selected;
            PlacedItem p = sel.Count == 1 ? Sim.State.Furniture.ByUid(sel[0]) : null;
            double bx = p != null ? p.X : 0, bz = p != null ? p.Z : 0;
            if (sel.Count > 1)
            {
                foreach (int uid in sel)
                {
                    PlacedItem o = Sim.State.Furniture.ByUid(uid);
                    if (o != null) { bx += o.X / sel.Count; bz += o.Z / sel.Count; }
                }
            }
            Vector2 gui = default(Vector2);
            bool show = (p != null || sel.Count > 1) && !BM.Holding && BM.ScreenAbove(bx, bz, out gui);
            if (show && _layer.panel != null)
            {
                Vector2 pp = RuntimePanelUtils.ScreenToPanel(_layer.panel, gui);
                _selBar.style.left = pp.x - 150;
                _selBar.style.top = Mathf.Max(8f, pp.y - 46f);
                if (p == null)
                {
                    _selName.text = sel.Count + " items";
                    Ui.Show(_selMove, true); Ui.Show(_selCopy, true); Ui.Show(_selTurn, false); Ui.Show(_selColour, false);
                    Ui.SetBtnText(_selSell, "Sell +" + Wallet.Money(Sim.GroupSellPrice(sel)));
                    _selMove.SetEnabled(Sim.GroupMoveReason(sel, 0, 0) == null);
                    _selCopy.SetEnabled(true);
                    _selSell.SetEnabled(Sim.GroupSellReason(sel) == null);
                }
                else
                {
                    _selName.text = p.Def.Name;
                    Ui.SetBtnText(_selColour, p.Def.Colors > 1 ? "Colour " + Wallet.Money(Cost(Balance.Build.RecolourPrice)) : "Colour");
                    bool walkIn = p.Def.Machine == FurnitureDef.MachineWalkIn;   // step 3.6: it can only be sold
                    Ui.Show(_selMove, !walkIn); Ui.Show(_selTurn, !walkIn); Ui.Show(_selColour, !walkIn);
                    Ui.Show(_selCopy, !p.Def.IsMachine);
                    Ui.SetBtnText(_selSell, walkIn ? "Sell +" + Wallet.Money(Sim.SellPrice(p.Uid)) : p.Def.IsMachine ? "Sell" : "Sell +" + Wallet.Money(Sim.SellPrice(p.Uid)));
                    _selColour.SetEnabled(!p.Def.IsMachine && p.Def.Colors > 1 && Sim.RecolourBlockReason(p.Uid, (p.Color + 1) % p.Def.Colors) == null);
                    _selTurn.SetEnabled(Sim.TurnBlockReason(p.Uid) == null);
                    _selSell.SetEnabled(Sim.SellBlockReason(p.Uid) == null);
                    _selMove.SetEnabled(Sim.MoveBlockReason(p.Uid, p.X, p.Z) == null);
                    _selCopy.SetEnabled(true);
                }
            }
            Ui.Show(_selBar, show);

            // step 5.4: the price tag at the pointer while a floor or wall tool is in hand
            FloorPreview fp = BM.Tool != null ? BM.Preview : null;
            WallPreview wp = BM.WallToolInHand != null ? BM.WallsPreview : null;   // step 5.4b
            string tagReason = fp != null ? fp.Reason : wp != null ? wp.Reason : null;
            _cursorLabel.EnableInClassList("build-price", (fp != null || wp != null) && tagReason == null);
            if ((fp != null || wp != null) && _layer.panel != null)
            {
                Vector2 at = RuntimePanelUtils.ScreenToPanel(_layer.panel, _ui.MouseGui);
                int count = fp != null ? fp.Count : wp.Count;
                string price = count == 0 ? "" : fp != null ? fp.PriceText : wp.PriceText;
                _cursorLabel.text = tagReason != null ? (count > 0 ? price + "\n" + tagReason : tagReason)
                    : count > 0 ? price : wp != null && wp.Tool == WallTool.Remove ? "Nothing to remove here" : wp != null ? "Nothing to change" : "Already like this";
                _cursorLabel.style.left = at.x + 18;
                _cursorLabel.style.top = at.y + 12;
                Ui.Show(_cursorLabel, true);
                return;
            }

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
