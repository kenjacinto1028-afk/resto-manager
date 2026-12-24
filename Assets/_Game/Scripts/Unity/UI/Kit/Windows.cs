using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Cafe.Unity.UI
{
    /// <summary>
    /// One tab of a window: a title (may include a live count), how to build it, and when to rebuild it.
    /// A tab belongs to a page (what used to be a window of its own, like "menu") inside a window (like "food").
    /// </summary>
    public sealed class TabDef
    {
        public string Id;
        public Func<string> Title;
        /// <summary>Builds the tab's content into the given container (the scrolling window body).</summary>
        public Action<UiCtx, VisualElement> Build;
        /// <summary>
        /// Optional "shape" of the tab: when this text changes the tab is rebuilt (for example the list of
        /// people on the team). Live numbers do not belong here; they are bindings (see <see cref="UiCtx"/>).
        /// </summary>
        public Func<string> Signature;
        /// <summary>Optional: the tab is hidden while this is false.</summary>
        public Func<bool> Available;
        /// <summary>Optional: the window and the card beside it get the class "look-..." while this tab is open (their own size).</summary>
        public string Look;
        /// <summary>Optional: more words Find anything knows the tab by.</summary>
        public string Words;
        public PageDef Owner;

        public string Page { get { return Owner.Id; } }
        public string Group { get { return Owner.Group; } }
        public Func<string> Subtitle { get { return Owner.Subtitle; } }
        public string Help { get { return Owner.Help; } }

        public bool IsAvailable { get { return Available == null || Available(); } }
        /// <summary>Why the tab's page is still closed, or null.</summary>
        public string LockedText { get { return Owner.Locked != null ? Owner.Locked() : null; } }
    }

    /// <summary>A page of a window: its tabs share a group (the first tab row), a subtitle, help and a lock.</summary>
    public sealed class PageDef
    {
        public string Id;
        public string Group;
        public Func<string> Subtitle;
        public string Help;
        /// <summary>Optional: while this returns a text the page's tabs only show that text.</summary>
        public Func<string> Locked;
        public WindowDef Window;

        public TabDef Tab(string id, string title, Action<UiCtx, VisualElement> build, Func<string> signature = null)
        {
            return Tab(id, () => title, build, signature);
        }

        public TabDef Tab(string id, Func<string> title, Action<UiCtx, VisualElement> build, Func<string> signature = null)
        {
            TabDef t = new TabDef { Id = id, Title = title, Build = build, Signature = signature, Owner = this };
            Window.Tabs.Add(t);
            return t;
        }
    }

    /// <summary>A window: title, tabs, and optionally a footer (for example "Open tomorrow").</summary>
    public sealed class WindowDef
    {
        public string Id;
        public string Title;
        public Func<string> DynamicTitle;
        public Func<string> Subtitle;
        /// <summary>The small line over the title; null = place and group.</summary>
        public Func<string> Path;
        public string Icon;
        /// <summary>Name of the picture on the bottom button (see <see cref="Ui.Pic"/>).</summary>
        public string Pic;
        /// <summary>Class suffix of the area's colour: food, stock, team...</summary>
        public string Color;
        public bool Wide;
        /// <summary>False for windows the player must answer (end of day): no close button, Esc does nothing.</summary>
        public bool Closable = true;
        /// <summary>Centred on screen instead of docked on the left.</summary>
        public bool Centered;
        /// <summary>The first tab row is numbered steps (the end of the day).</summary>
        public bool Steps;
        public readonly List<TabDef> Tabs = new List<TabDef>();
        public Action<UiCtx, VisualElement> Footer;
        /// <summary>Shown in the dock (bottom toolbar) when true.</summary>
        public bool InDock = true;
        public string DockLabel;
        /// <summary>Optional small red number on the dock button (applicants waiting, goals ready...). 0 hides it.</summary>
        public Func<int> Badge;
        /// <summary>Optional: while this returns a text the dock button is greyed out and shows it (the window cannot be opened from the dock).</summary>
        public Func<string> Locked;
        /// <summary>Optional text for the help (?) button in the header.</summary>
        public string Help;

        private PageDef _own;   // the page of a window without pages

        public PageDef Page(string pageId, string group) { return new PageDef { Id = pageId, Group = group, Window = this }; }

        private PageDef Own { get { return _own ?? (_own = Page(Id, Title)); } }

        public TabDef Tab(string id, string title, Action<UiCtx, VisualElement> build, Func<string> signature = null)
        {
            return Own.Tab(id, title, build, signature);
        }

        public TabDef Tab(string id, Func<string> title, Action<UiCtx, VisualElement> build, Func<string> signature = null)
        {
            return Own.Tab(id, title, build, signature);
        }

        public TabDef FindTab(string page, string id)
        {
            for (int i = 0; i < Tabs.Count; i++) if (Tabs[i].Page == page && Tabs[i].Id == id) return Tabs[i];
            return null;
        }

        /// <summary>The first-row labels, in the order their first tab was added.</summary>
        public List<string> Groups()
        {
            List<string> g = new List<string>();
            for (int i = 0; i < Tabs.Count; i++) if (!g.Contains(Tabs[i].Group)) g.Add(Tabs[i].Group);
            return g;
        }
    }

    /// <summary>
    /// Opens one window at a time and keeps a browser-style history: every window or tab you visit is
    /// remembered, so the back and forward arrows in the window header (and Backspace / Shift+Backspace)
    /// step through them. Opening something new after going back drops the "forward" part, like a browser.
    /// Ids given to <see cref="Open"/>, <see cref="IsOpen"/> and <see cref="Toggle"/> may be a window or a page.
    /// </summary>
    public sealed class WindowManager
    {
        private struct Loc
        {
            public string Win, Page, Tab;
            public Loc(WindowDef w, TabDef t) { Win = w.Id; Page = t != null ? t.Page : null; Tab = t != null ? t.Id : null; }
            public bool Same(Loc o) { return Win == o.Win && Page == o.Page && Tab == o.Tab; }
        }

        private readonly Dictionary<string, WindowDef> _defs = new Dictionary<string, WindowDef>();
        private readonly List<WindowDef> _order = new List<WindowDef>();
        private readonly List<Loc> _history = new List<Loc>();
        private int _index = -1;
        private readonly Dictionary<string, Vector2> _scroll = new Dictionary<string, Vector2>();

        private readonly VisualElement _layer;     // where docked windows go
        private readonly VisualElement _center;    // where centred windows go
        private readonly UiCtx _ctx;
        private readonly UiCtx _chromeCtx;
        private readonly UiCtx _detailCtx;

        private WindowDef _open;
        private TabDef _tab;
        private VisualElement _window;
        private VisualElement _split;   // body and detail card side by side (centred windows)
        private ScrollView _body;
        private string _signature;
        private float _nextRefresh;
        private const float RefreshEvery = 0.2f;

        private VisualElement _detail;
        private string _detailKey;
        private Action<UiCtx, VisualElement> _detailBuild;
        private Func<bool> _detailAlive;

        public event Action Changed;

        public WindowManager(VisualElement layer, VisualElement center, GameRunner runner, UiRoot root)
        {
            _layer = layer;
            _center = center;
            _ctx = new UiCtx(runner, root);
            _chromeCtx = new UiCtx(runner, root);
            _detailCtx = new UiCtx(runner, root);
        }

        public IEnumerable<WindowDef> All { get { return _order; } }
        public void Register(WindowDef def) { _defs[def.Id] = def; _order.Add(def); }
        public WindowDef Def(string id) { WindowDef d; return _defs.TryGetValue(id, out d) ? d : null; }
        public string OpenId { get { return _open != null ? _open.Id : null; } }
        public string TabId { get { return _tab != null ? _tab.Id : null; } }
        /// <summary>The open tab's <see cref="TabDef.Look"/>, or null.</summary>
        public string Look { get { return _tab != null ? _tab.Look : null; } }
        private string _look;
        public bool AnyOpen { get { return _open != null; } }
        public bool CanBack { get { return _index > 0; } }
        public bool CanForward { get { return _index >= 0 && _index < _history.Count - 1; } }
        public bool OpenIsClosable { get { return _open == null || _open.Closable; } }

        /// <summary>True for the open window's id, or the open tab's page. A window id means only the window.</summary>
        public bool IsOpen(string id)
        {
            if (_open == null) return false;
            if (_defs.ContainsKey(id)) return _open.Id == id;
            return _tab != null && _tab.Page == id;
        }

        /// <summary>Open a window or page (on a given tab, or the tab it was last on) and remember it in the history.</summary>
        public void Open(string id, string tab = null)
        {
            WindowDef d = null;
            TabDef t = null;
            if (tab != null)
            {
                // a page's tab may live in any window ("goals", "rival" is in Town)
                for (int i = 0; i < _order.Count && t == null; i++)
                {
                    t = _order[i].FindTab(id, tab);
                    if (t != null) d = _order[i];
                }
                WindowDef w = Def(id);
                if (t == null && w != null) { d = w; t = w.Tabs.Find(x => x.Id == tab); }
                if (t != null && !t.IsAvailable) t = null;
            }
            if (t == null)
            {
                d = Def(id);
                if (d != null) t = LastTabOf(d, null);
                else
                {
                    d = _order.Find(w => w.Tabs.Exists(x => x.Page == id));
                    if (d != null) t = LastTabOf(d, x => x.Page == id);
                }
            }
            if (d == null) { Debug.LogWarning("[UI] unknown window " + id); return; }
            Push(d, t);
        }

        private void Push(WindowDef d, TabDef t)
        {
            Loc loc = new Loc(d, t);
            if (_index >= 0 && _index < _history.Count && _history[_index].Same(loc) && _open == d) { Rebuild(); return; }   // a search or a pick may wait for it
            if (_index < _history.Count - 1) _history.RemoveRange(_index + 1, _history.Count - _index - 1);
            _history.Add(loc);
            if (_history.Count > 50) _history.RemoveAt(0);
            _index = _history.Count - 1;
            Show(loc);
        }

        /// <summary>Dock button: open the window, or close it if it is already open.</summary>
        public void Toggle(string id)
        {
            if (IsOpen(id)) Close();
            else Open(id);
        }

        public void Close()
        {
            if (_open == null) return;
            SaveScroll();
            HideDetail();
            _ctx.Clear();
            _chromeCtx.Clear();
            if (_window != null) _window.RemoveFromHierarchy();
            _window = null;
            _split = null;
            _body = null;
            _open = null;
            _tab = null;
            Tooltip.Hide();
            if (Changed != null) Changed();
        }

        /// <summary>Close even a window that normally can't be closed (used when the day starts).</summary>
        public void ForceClose() { Close(); }

        /// <summary>Forget the history (new game, new day).</summary>
        public void ClearHistory()
        {
            _history.Clear();
            _index = -1;
            if (_open != null)
            {
                _history.Add(new Loc(_open, _tab));
                _index = 0;
            }
        }

        public void Back()
        {
            if (!CanBack) return;
            _index--;
            Show(_history[_index]);
        }

        public void Forward()
        {
            if (!CanForward) return;
            _index++;
            Show(_history[_index]);
        }

        // ------------------------------------------------------------------ groups (the end of the day's steps)

        /// <summary>Which first-row group the open tab is in (0 = first), and how many there are.</summary>
        public int GroupIndex { get { return _open == null || _tab == null ? 0 : _open.Groups().IndexOf(_tab.Group); } }
        public int GroupCount { get { return _open == null ? 0 : _open.Groups().Count; } }
        public string GroupName(int i) { return i >= 0 && i < GroupCount ? _open.Groups()[i] : ""; }

        /// <summary>Open a group of the open window: on its first tab, or the one used last.</summary>
        public void OpenGroup(int i, bool fromStart = false)
        {
            string g = GroupName(i);
            TabDef t = null;
            if (fromStart) t = _open.Tabs.Find(x => x.Group == g && x.IsAvailable);
            else if (_open != null) t = LastTabOf(_open, x => x.Group == g);
            if (t != null) Push(_open, t);
        }

        /// <summary>The tab used last among those that pass (null = all), else the first open one.</summary>
        private TabDef LastTabOf(WindowDef d, Predicate<TabDef> pass)
        {
            for (int i = _history.Count - 1; i >= 0; i--)
            {
                if (_history[i].Win != d.Id) continue;
                TabDef t = d.FindTab(_history[i].Page, _history[i].Tab);
                if (t == null || (pass != null && !pass(t))) continue;
                if (t.IsAvailable) return t;
                break;
            }
            TabDef any = null;
            for (int i = 0; i < d.Tabs.Count; i++)
            {
                TabDef t = d.Tabs[i];
                if (!t.IsAvailable || (pass != null && !pass(t))) continue;
                if (t.LockedText == null) return t;
                if (any == null) any = t;
            }
            return any;
        }

        private string ScrollKey() { return _open == null ? "" : _open.Id + "/" + (_tab != null ? _tab.Page + "/" + _tab.Id : ""); }

        private void SaveScroll()
        {
            if (_body != null && _open != null) _scroll[ScrollKey()] = _body.scrollOffset;
        }

        private void Show(Loc loc)
        {
            WindowDef d = Def(loc.Win);
            if (d == null) return;
            TabDef t = d.FindTab(loc.Page, loc.Tab);
            if (t == null || !t.IsAvailable) t = LastTabOf(d, null);
            SaveScroll();
            HideDetail();
            bool sameWindow = _open == d && _window != null;
            _open = d;
            _tab = t;
            if (!sameWindow) BuildChrome();
            BuildBody(true);
            Tooltip.Hide();
            if (Changed != null) Changed();
        }

        // ------------------------------------------------------------------ chrome (frame, header, tabs, footer)

        private void BuildChrome()
        {
            _chromeCtx.Clear();
            if (_window != null) _window.RemoveFromHierarchy();
            WindowDef d = _open;
            _window = Ui.Col("window");
            if (d.Wide) _window.AddToClassList("window-wide");
            if (d.Centered) _window.AddToClassList("window-eod");
            _window.name = "window-" + d.Id;

            // header: back, forward, path over title, subtitle, help, close
            VisualElement head = Ui.Row("window-head");
            Button back = Ui.IconBtn("back", Back, "Back (Backspace)", "ghost");
            back.AddToClassList("nav-btn");
            Button fwd = Ui.IconBtn("forward", Forward, "Forward (Shift+Backspace)", "ghost");
            fwd.AddToClassList("nav-btn");
            _chromeCtx.Enabled(back, () => CanBack);
            _chromeCtx.Enabled(fwd, () => CanForward);
            head.Add(back);
            head.Add(fwd);
            VisualElement names = Ui.Col("window-titles");
            Label path = Ui.Text("", "window-path");
            names.Add(path);
            _chromeCtx.Add(() =>
            {
                string s = PathText(d);
                if (path.text != s) path.text = s;
                Ui.Show(path, s.Length > 0);
            });
            Label title = Ui.TitleText(d.DynamicTitle != null ? d.DynamicTitle() : d.Title, "window-title");
            if (d.DynamicTitle != null) _chromeCtx.Text(title, d.DynamicTitle);
            names.Add(title);
            head.Add(names);
            Label sub = Ui.Text("", "window-sub");
            _chromeCtx.Text(sub, () =>
            {
                Func<string> f = (_tab != null ? _tab.Subtitle : null) ?? d.Subtitle;
                return f != null ? f() : "";
            });
            head.Add(sub);
            Button help = Ui.IconBtn("help", null, null, "ghost");
            help.AddToClassList("nav-btn");
            Tooltip.Add(help, () => HelpText(d));
            _chromeCtx.Visible(help, () => HelpText(d) != null);
            head.Add(help);
            if (d.Closable)
            {
                Button close = Ui.IconBtn("close", Close, "Close (Esc)", "ghost");
                close.AddToClassList("nav-btn");
                head.Add(close);
            }
            _window.Add(head);

            BuildTabRows(d);

            _body = new ScrollView(ScrollViewMode.Vertical);
            _body.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            _body.AddToClassList("window-body");
            if (d.Centered)
            {
                _split = Ui.Row("window-split");
                _split.style.flexGrow = 1;
                _split.style.flexShrink = 1;
                _split.style.flexBasis = 0;
                _split.style.minHeight = 0;
                _split.style.alignItems = Align.Stretch;
                _split.Add(_body);
                _window.Add(_split);
            }
            else
            {
                _split = null;
                _window.Add(_body);
            }

            if (d.Footer != null)
            {
                VisualElement foot = Ui.Row("window-foot");
                d.Footer(_chromeCtx, foot);
                _window.Add(foot);
            }

            (d.Centered ? _center : _layer).Add(_window);
        }

        private string PathText(WindowDef d)
        {
            if (d.Path != null) return d.Path();
            Cafe.Core.Simulation sim = _chromeCtx.Sim;
            if (!d.InDock || sim == null || _tab == null) return "";
            return (sim.AtRestaurant ? sim.HerePlace.Name : "Corner stand") + " \u203A " + _tab.Group;
        }

        private string HelpText(WindowDef d) { return (_tab != null ? _tab.Help : null) ?? d.Help; }

        /// <summary>One group: its tabs are the big row. Several: the groups are the big row, the open group's tabs are chips.</summary>
        private void BuildTabRows(WindowDef d)
        {
            List<string> groups = d.Groups();
            bool grouped = groups.Count > 1;
            if (!grouped && d.Tabs.Count < 2) return;

            VisualElement tabsWrap = Ui.El("window-tabs");
            VisualElement seg = Ui.Row("seg", "seg-main");
            tabsWrap.Add(seg);
            _window.Add(tabsWrap);

            if (!grouped)
            {
                for (int i = 0; i < d.Tabs.Count; i++) seg.Add(TabButton(d, d.Tabs[i], "seg-item", false));
                return;
            }

            for (int i = 0; i < groups.Count; i++)
            {
                string g = groups[i];
                int idx = i;
                Button b = MainButton();
                b.clicked += () => { Ui.Click(); OpenGroup(idx); };
                if (d.Steps)
                {
                    b.style.flexDirection = FlexDirection.Row;
                    b.style.justifyContent = Justify.Center;
                    b.style.alignItems = Align.Center;
                    Label num = Ui.TitleText((i + 1).ToString(), "step-num");
                    num.pickingMode = PickingMode.Ignore;
                    Label name = new Label(g);   // no "t" class: it takes the button's colour
                    name.AddToClassList("seg-label");
                    name.pickingMode = PickingMode.Ignore;
                    b.Add(num);
                    b.Add(name);
                }
                else b.text = g;
                _chromeCtx.Add(() =>
                {
                    bool any = false, open = false;
                    for (int k = 0; k < d.Tabs.Count; k++)
                    {
                        TabDef t = d.Tabs[k];
                        if (t.Group != g || !t.IsAvailable) continue;
                        any = true;
                        if (t.LockedText == null) open = true;
                    }
                    b.EnableInClassList("on", _tab != null && _tab.Group == g);
                    b.EnableInClassList("locked", any && !open);
                    Ui.Show(b, any);
                });
                seg.Add(b);
            }

            VisualElement chips = Ui.Row("window-chips");
            for (int i = 0; i < d.Tabs.Count; i++) chips.Add(TabButton(d, d.Tabs[i], "chip-btn", true));
            _chromeCtx.Visible(chips, () =>
            {
                int n = 0;
                for (int k = 0; k < d.Tabs.Count; k++) if (_tab != null && d.Tabs[k].Group == _tab.Group && d.Tabs[k].IsAvailable) n++;
                return n > 1;
            });
            _window.Add(chips);
        }

        private static Button MainButton()
        {
            Button b = new Button();
            b.AddToClassList("seg-item");
            b.style.flexGrow = 1;      // equal widths
            b.style.flexBasis = 0;
            return b;
        }

        private Button TabButton(WindowDef d, TabDef t, string cls, bool chip)
        {
            Button b = chip ? new Button() : MainButton();
            b.AddToClassList(cls);
            b.text = t.Title();
            b.clicked += () => { Ui.Click(); Push(d, t); };
            _chromeCtx.Add(() =>
            {
                string s = t.Title();
                if (b.text != s) b.text = s;
                b.EnableInClassList("on", _tab == t);
                Ui.Show(b, t.IsAvailable && (!chip || (_tab != null && t.Group == _tab.Group)));
            });
            return b;
        }

        // ------------------------------------------------------------------ body

        private void BuildBody(bool fresh)
        {
            if (_body == null) return;
            if (_look != null) _window.RemoveFromClassList("look-" + _look);
            _look = Look;
            if (_look != null) _window.AddToClassList("look-" + _look);
            Vector2 keep = _body.scrollOffset;
            string detailKey = _detailKey;
            Action<UiCtx, VisualElement> detailBuild = _detailBuild;
            Func<bool> detailAlive = _detailAlive;
            HideDetail();
            PendingDetailKey = fresh ? null : detailKey;
            FreshBuild = fresh;
            _ctx.Clear();
            _body.Clear();
            Tooltip.Hide();
            string locked = _tab != null ? _tab.LockedText : null;
            if (locked != null)
            {
                VisualElement card = Ui.Card("card-tip");
                card.Add(Ui.Icon("lock"));
                card.Add(Ui.Text(locked, "t-wrap"));
                _body.Add(card);
            }
            else if (_tab != null && _tab.Build != null)
            {
                try { _tab.Build(_ctx, _body.contentContainer); }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                    _body.Add(Ui.Text("Something went wrong drawing this tab. The error is in the Console.", "t-bad", "t-wrap"));
                }
            }
            _signature = Sig();
            // a rebuild keeps the detail card (a table may already have reopened it with fresh rows)
            if (!fresh && detailKey != null && _detail == null && (detailAlive == null || detailAlive()))
                ShowDetail(detailKey, detailBuild, detailAlive);
            PendingDetailKey = null;
            FreshBuild = false;
            _ctx.Refresh();
            _chromeCtx.Refresh();
            Vector2 target = keep;
            if (fresh)
            {
                Vector2 saved;
                target = _scroll.TryGetValue(ScrollKey(), out saved) ? saved : Vector2.zero;
            }
            // the content has no size until the next layout pass, so set the offset after it
            ScrollView body = _body;
            body.schedule.Execute(() => { body.scrollOffset = target; });
        }

        /// <summary>The tab's shape; a page unlocking changes it too.</summary>
        private string Sig()
        {
            if (_tab == null) return null;
            if (_tab.LockedText != null) return "locked";
            if (_tab.Signature == null) return "";
            try { return _tab.Signature(); } catch (Exception) { return "!"; }
        }

        /// <summary>Rebuild the open tab now (keeps the scroll position).</summary>
        public void Rebuild() { if (_open != null) BuildBody(false); }

        // ------------------------------------------------------------------ detail card

        public bool DetailOpen { get { return _detail != null; } }
        public string DetailKey { get { return _detailKey; } }
        /// <summary>While a tab is being rebuilt: the key of the card that was open.</summary>
        public string PendingDetailKey { get; private set; }
        /// <summary>While a newly opened tab is being built (not a rebuild).</summary>
        public bool FreshBuild { get; private set; }

        /// <summary>Open the card beside the window. It closes on a tab change, or when alive says so.</summary>
        public void ShowDetail(string key, Action<UiCtx, VisualElement> build, Func<bool> alive = null)
        {
            if (_window == null || (_detail != null && _detailKey == key)) return;
            HideDetail();
            _detailKey = key;
            _detailBuild = build;
            _detailAlive = alive;
            _detail = Ui.Col("card", "detail");
            if (Look != null) _detail.AddToClassList("look-" + Look);
            Button close = Ui.IconBtn("close", HideDetail, "Close this card");
            close.AddToClassList("detail-close");
            ScrollView scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.AddToClassList("detail-body");
            scroll.style.flexShrink = 1;
            _detail.Add(scroll);
            _detail.Add(close);   // over the picture
            if (_split != null)
            {
                _detail.AddToClassList("detail-in");
                _split.Add(_detail);
            }
            else
            {
                _layer.Add(_detail);
                PlaceDetail();
            }
            try { build(_detailCtx, scroll.contentContainer); }
            catch (Exception ex) { Debug.LogException(ex); }
            _detailCtx.Refresh();
        }

        public void HideDetail()
        {
            if (_detail == null) return;
            _detailCtx.Clear();
            _detail.RemoveFromHierarchy();
            _detail = null;
            _detailKey = null;
            _detailBuild = null;
            _detailAlive = null;
            Tooltip.Hide();
        }

        /// <summary>Just right of the docked window, whatever its width.</summary>
        private void PlaceDetail()
        {
            if (_detail == null || _split != null || _window == null) return;
            float x = _window.layout.xMax;
            if (!float.IsNaN(x) && x > 0f) _detail.style.left = x + 10f;
        }

        /// <summary>Called every frame: live bindings a few times a second, rebuild when the tab's shape changed.</summary>
        public void Tick(bool now)
        {
            if (_open == null) return;
            PlaceDetail();
            if (!now && Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + RefreshEvery;
            if (_tab != null && !_tab.IsAvailable) { Open(_open.Id); return; }
            if (Sig() != _signature) { BuildBody(false); return; }
            if (_detail != null && _detailAlive != null && !_detailAlive()) HideDetail();
            _ctx.Refresh();
            _chromeCtx.Refresh();
            _detailCtx.Refresh();
        }
    }
}
