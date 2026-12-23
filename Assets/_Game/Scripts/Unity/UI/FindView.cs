using System;
using System.Collections.Generic;
using Cafe.Core;
using Cafe.Unity.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace Cafe.Unity
{
    /// <summary>Find anything (step 6.8b §5): type to reach any screen, dish, person or product. Arrows, Enter, Esc.</summary>
    public sealed class FindView
    {
        private const int Max = 8;

        private sealed class Entry
        {
            public string Title, Path, Words;
            public Func<VisualElement> Pic;
            public Action Go;
        }

        private readonly UiRoot _ui;
        private readonly VisualElement _layer;
        private readonly List<Entry> _all = new List<Entry>();
        private readonly List<Entry> _shown = new List<Entry>();
        private VisualElement _scrim, _rows;
        private int _on;
        private float _closedAt = -1f;
        private DayPhase _phase;

        private Simulation Sim { get { return _ui.Sim; } }

        public FindView(UiRoot ui, VisualElement layer) { _ui = ui; _layer = layer; }

        public bool IsOpen { get { return _scrim != null; } }
        public bool JustClosed { get { return Time.unscaledTime - _closedAt < 0.1f; } }

        public bool CanOpen
        {
            get { return (Sim.Phase == DayPhase.Open || Sim.Phase == DayPhase.Midnight) && Sim.PendingMoment == null && !Sim.ChallengeFinished && !ShopMode.Active && !PhotoMode.Active; }
        }

        public void Close()
        {
            if (_scrim == null) return;
            _scrim.RemoveFromHierarchy();
            _scrim = null;
            _closedAt = Time.unscaledTime;
            Tooltip.Hide();
        }

        public void Tick()
        {
            if (IsOpen && (!CanOpen || Sim.Phase != _phase)) Close();
        }

        public void Open()
        {
            if (IsOpen || !CanOpen) return;
            _phase = Sim.Phase;
            Tooltip.Hide();
            Collect();

            _scrim = Ui.El("scrim", "find-scrim");
            _scrim.RegisterCallback<ClickEvent>(ev => { if (ev.target == _scrim) Close(); });
            VisualElement box = Ui.El("find-box");
            TextField input = new TextField();
            input.AddToClassList("find-input");
            input.RegisterValueChangedCallback(ev => Search(ev.newValue));
            input.RegisterCallback<KeyDownEvent>(OnKey, TrickleDown.TrickleDown);
            box.Add(input);
            box.Add(Ui.Text("Type a screen, dish, person or product. Enter opens it, Esc closes.", "t-small", "t-soft", "t-wrap"));
            _rows = Ui.Col("find-rows");
            box.Add(_rows);
            _scrim.Add(box);
            _layer.Add(_scrim);
            Search("");
            // a moment later, so the F that opened this is not typed into the box
            input.schedule.Execute(() => input.Q("unity-text-input")?.Focus()).StartingIn(50);
        }

        private void OnKey(KeyDownEvent ev)
        {
            if (ev.keyCode == KeyCode.DownArrow) Select(_on + 1);
            else if (ev.keyCode == KeyCode.UpArrow) Select(_on - 1);
            else if (ev.keyCode == KeyCode.Return || ev.keyCode == KeyCode.KeypadEnter) { if (_on < _shown.Count) Pick(_shown[_on]); }
            else if (ev.keyCode == KeyCode.Escape) Close();
            else return;
            ev.StopPropagation();
            ev.PreventDefault();
        }

        private void Select(int i)
        {
            if (_shown.Count == 0) return;
            _on = (i + _shown.Count) % _shown.Count;
            for (int k = 0; k < _rows.childCount; k++) _rows[k].EnableInClassList("on", k == _on);
        }

        private void Pick(Entry e)
        {
            Ui.Click();
            Close();
            e.Go();
            NeedsYou.Invalidate();
            UiRoot.MarkDirty();
        }

        private void Search(string text)
        {
            string q = (text ?? "").Trim().ToLowerInvariant();
            _shown.Clear();
            // title starts with it, then a word starts with it, then it appears anywhere
            for (int rank = 0; rank < 3 && _shown.Count < Max; rank++)
                for (int i = 0; i < _all.Count && _shown.Count < Max; i++)
                    if (Rank(_all[i], q) == rank) _shown.Add(_all[i]);

            _rows.Clear();
            for (int i = 0; i < _shown.Count; i++)
            {
                Entry e = _shown[i];
                VisualElement row = Ui.Row("find-row");
                VisualElement pic = e.Pic();
                pic.AddToClassList("pic-small");
                row.Add(pic);
                Label t = Ui.Bold(Ui.Text(e.Title, "grow"));
                row.Add(t);
                row.Add(Ui.Text(e.Path, "t-small", "t-soft"));
                row.RegisterCallback<ClickEvent>(ev => Pick(e));
                _rows.Add(row);
            }
            if (_shown.Count == 0) _rows.Add(Ui.Text("Nothing found. Try a shorter word.", "tbl-empty"));
            _on = 0;
            Select(0);
        }

        private int Rank(Entry e, string q)
        {
            if (q.Length == 0) return e.Path == "Screen" || Sim.Phase == DayPhase.Midnight ? 0 : 3;   // nothing typed: the screens
            string t = e.Title.ToLowerInvariant();
            if (t.StartsWith(q, StringComparison.Ordinal)) return 0;
            if ((" " + t).Contains(" " + q)) return 1;
            return e.Words.Contains(q) ? 2 : 3;
        }

        private void Add(string title, string path, Func<VisualElement> pic, Action go)
        {
            _all.Add(new Entry { Title = title, Path = path, Words = (title + " " + path).ToLowerInvariant(), Pic = pic, Go = go });
        }

        private static Func<VisualElement> Icon(string icon) { return () => Ui.Pic("find_" + icon, "gold", icon); }

        private void Collect()
        {
            _all.Clear();
            Simulation sim = Sim;
            WindowManager w = _ui.Windows;
            bool night = sim.Phase == DayPhase.Midnight;

            // every screen
            foreach (WindowDef d in w.All)
            {
                bool wanted = night ? d.Id == GameWindows.EndOfDay : d.InDock || d.Id == GameWindows.Game;
                if (!wanted || (d.Locked != null && d.Locked() != null)) continue;
                WindowDef def = d;
                string name = night ? "End of day" : def.Title;
                Func<VisualElement> pic = def.Pic != null ? (Func<VisualElement>)(() => Ui.Pic(def.Pic)) : Icon(def.Icon ?? "menu");
                if (!night) Add(def.Title, "Screen", pic, () => w.Open(def.Id));
                foreach (TabDef t in def.Tabs)
                {
                    if (!t.IsAvailable) continue;
                    TabDef tab = t;
                    string group = tab.Group != null && tab.Group != def.Title ? " \u203A " + tab.Group : "";
                    Add(tab.Title(), name + group, pic, () => w.Open(tab.Page, tab.Id));
                }
            }

            if (ShopMode.Instance != null && ShopMode.Instance.CanEnter) Add("The Shop", "Build, key B", Icon("shop"), () => ShopMode.Instance.Enter());
            if (!night && PhotoMode.Instance != null && PhotoMode.Instance.CanEnter) Add("Photo mode", "Guests, key P", Icon("camera"), () => PhotoMode.Instance.Enter());
            Add("Roof", ViewToggles.RoofOn ? "Hide it, key R" : "Show it, key R", Icon("roof"), ViewToggles.ToggleRoof);
            Add("Walls", ViewToggles.WallsOn ? "Hide them, key V" : "Show them, key V", Icon("wall"), ViewToggles.ToggleWalls);
            if (!night) Add("Pause menu", "Save, sound, controls", Icon("gear"), () => w.Open(GameWindows.Game));

            foreach (string s in GameWindows.StockNames())
            {
                string item = s;
                string table = night ? "stock.order" : "stock.onhand";
                Add(item, night ? "End of day \u203A Restock" : "Stock \u203A On hand", Icon("crate"), () =>
                {
                    DataTableState.SetSearch(table, item);
                    if (night) w.Open(GameWindows.EndOfDay, "restock"); else w.Open(GameWindows.Stock, "onhand");
                });
            }
            if (night) return;

            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef d = Catalog.Items[i];
                if (!sim.OwnsItem(d.Id)) continue;
                Add(d.Name, "Food \u203A Prices", () => Ui.DishPic(d.Id), () => { DataTableState.SetSearch("menu.prices", d.Name); w.Open(GameWindows.Menu, "prices"); });
            }
            foreach (Employee p in sim.State.Staff.People)
            {
                Employee e = p;
                Add(e.Name, "Team", Icon("staff"), () => { DataTableState.SetSearch("staff.team", e.Name); GameWindows.PickStaff(e.Id); w.Open(GameWindows.Staff, "team"); });
            }
            foreach (Regular p in sim.State.Regulars.All)
            {
                if (!p.Met) continue;
                Regular r = p;
                Add(r.Name, "Guests \u203A Regulars", () => Ui.Pic("person_" + r.Def.Id, "pink", "heart"),
                    () => { DataTableState.SetSearch("regulars", r.Name); GameWindows.PickRegular(r.Def.Id); w.Open(GameWindows.Regulars, "people"); });
            }
        }
    }
}
