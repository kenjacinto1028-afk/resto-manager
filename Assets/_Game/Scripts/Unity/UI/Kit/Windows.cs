using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Cafe.Unity.UI
{
    /// <summary>One tab of a window: a title (may include a live count), how to build it, and when to rebuild it.</summary>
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

        public bool IsAvailable { get { return Available == null || Available(); } }
    }

    /// <summary>A window: title, icon, tabs, and optionally a footer (for example "Open tomorrow").</summary>
    public sealed class WindowDef
    {
        public string Id;
        public string Title;
        public Func<string> DynamicTitle;
        public Func<string> Subtitle;
        public string Icon;
        public bool Wide;
        /// <summary>False for windows the player must answer (end of day): no close button, Esc does nothing.</summary>
        public bool Closable = true;
        /// <summary>Centred on screen instead of docked on the left.</summary>
        public bool Centered;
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

        public TabDef Tab(string id, string title, Action<UiCtx, VisualElement> build, Func<string> signature = null)
        {
            TabDef t = new TabDef { Id = id, Title = () => title, Build = build, Signature = signature };
            Tabs.Add(t);
            return t;
        }

        public TabDef Tab(string id, Func<string> title, Action<UiCtx, VisualElement> build, Func<string> signature = null)
        {
            TabDef t = new TabDef { Id = id, Title = title, Build = build, Signature = signature };
            Tabs.Add(t);
            return t;
        }

        public TabDef FindTab(string id)
        {
            for (int i = 0; i < Tabs.Count; i++) if (Tabs[i].Id == id) return Tabs[i];
            return null;
        }
    }

    /// <summary>
    /// Opens one window at a time and keeps a browser-style history: every window or tab you visit is
    /// remembered, so the back and forward arrows in the window header (and Backspace / Shift+Backspace)
    /// step through them. Opening something new after going back drops the "forward" part, like a browser.
    /// </summary>
    public sealed class WindowManager
    {
        private struct Loc
        {
            public string Win, Tab;
            public Loc(string w, string t) { Win = w; Tab = t; }
            public bool Same(Loc o) { return Win == o.Win && Tab == o.Tab; }
        }

        private readonly Dictionary<string, WindowDef> _defs = new Dictionary<string, WindowDef>();
        private readonly List<Loc> _history = new List<Loc>();
        private int _index = -1;
        private readonly Dictionary<string, Vector2> _scroll = new Dictionary<string, Vector2>();

        private readonly VisualElement _layer;     // where docked windows go
        private readonly VisualElement _center;    // where centred windows go
        private readonly UiCtx _ctx;
        private readonly UiCtx _chromeCtx;

        private WindowDef _open;
        private TabDef _tab;
        private VisualElement _window;
        private ScrollView _body;
        private string _signature;
        private float _nextRefresh;
        private const float RefreshEvery = 0.2f;

        public event Action Changed;

        public WindowManager(VisualElement layer, VisualElement center, GameRunner runner, UiRoot root)
        {
            _layer = layer;
            _center = center;
            _ctx = new UiCtx(runner, root);
            _chromeCtx = new UiCtx(runner, root);
        }

        public void Register(WindowDef def) { _defs[def.Id] = def; }
        public WindowDef Def(string id) { WindowDef d; return _defs.TryGetValue(id, out d) ? d : null; }
        public string OpenId { get { return _open != null ? _open.Id : null; } }
        public string TabId { get { return _tab != null ? _tab.Id : null; } }
        public bool IsOpen(string id) { return _open != null && _open.Id == id; }
        public bool AnyOpen { get { return _open != null; } }
        public bool CanBack { get { return _index > 0; } }
        public bool CanForward { get { return _index >= 0 && _index < _history.Count - 1; } }
        public bool OpenIsClosable { get { return _open == null || _open.Closable; } }

        /// <summary>Open a window (on a given tab, or the tab it was last on) and remember it in the history.</summary>
        public void Open(string id, string tab = null)
        {
            WindowDef d = Def(id);
            if (d == null) { Debug.LogWarning("[UI] unknown window " + id); return; }
            TabDef t = tab != null ? d.FindTab(tab) : null;
            if (t == null || !t.IsAvailable) t = LastTabOf(d);
            Loc loc = new Loc(d.Id, t != null ? t.Id : null);
            if (_index >= 0 && _index < _history.Count && _history[_index].Same(loc) && _open == d) return;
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
            _ctx.Clear();
            _chromeCtx.Clear();
            if (_window != null) _window.RemoveFromHierarchy();
            _window = null;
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
                _history.Add(new Loc(_open.Id, _tab != null ? _tab.Id : null));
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

        private TabDef LastTabOf(WindowDef d)
        {
            for (int i = _history.Count - 1; i >= 0; i--)
            {
                if (_history[i].Win != d.Id) continue;
                TabDef t = d.FindTab(_history[i].Tab);
                if (t != null && t.IsAvailable) return t;
                break;
            }
            for (int i = 0; i < d.Tabs.Count; i++) if (d.Tabs[i].IsAvailable) return d.Tabs[i];
            return null;
        }

        private string ScrollKey() { return _open == null ? "" : _open.Id + "/" + (_tab != null ? _tab.Id : ""); }

        private void SaveScroll()
        {
            if (_body != null && _open != null) _scroll[ScrollKey()] = _body.scrollOffset;
        }

        private void Show(Loc loc)
        {
            WindowDef d = Def(loc.Win);
            if (d == null) return;
            TabDef t = d.FindTab(loc.Tab);
            if (t == null || !t.IsAvailable) t = LastTabOf(d);
            SaveScroll();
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

            // header: back, forward, icon, title, subtitle, help, close
            VisualElement head = Ui.Row("window-head");
            Button back = Ui.IconBtn("back", Back, "Back (Backspace)", "ghost");
            back.AddToClassList("nav-btn");
            Button fwd = Ui.IconBtn("forward", Forward, "Forward (Shift+Backspace)", "ghost");
            fwd.AddToClassList("nav-btn");
            _chromeCtx.Enabled(back, () => CanBack);
            _chromeCtx.Enabled(fwd, () => CanForward);
            head.Add(back);
            head.Add(fwd);
            VisualElement iconBox = Ui.El("window-icon");
            iconBox.Add(Ui.Icon(d.Icon ?? "info"));
            head.Add(iconBox);
            Label title = Ui.Bold(Ui.Text(d.DynamicTitle != null ? d.DynamicTitle() : d.Title, "window-title"));
            if (d.DynamicTitle != null) _chromeCtx.Text(title, d.DynamicTitle);
            head.Add(title);
            Label sub = Ui.Text("", "window-sub");
            if (d.Subtitle != null) _chromeCtx.Text(sub, d.Subtitle);
            head.Add(sub);
            if (d.Help != null)
            {
                Button help = Ui.IconBtn("help", null, d.Help, "ghost");
                help.AddToClassList("nav-btn");
                head.Add(help);
            }
            if (d.Closable)
            {
                Button close = Ui.IconBtn("close", Close, "Close (Esc)", "ghost");
                close.AddToClassList("nav-btn");
                head.Add(close);
            }
            _window.Add(head);

            // tabs
            if (d.Tabs.Count > 1)
            {
                VisualElement tabsWrap = Ui.El("window-tabs");
                VisualElement seg = Ui.Row("seg");
                for (int i = 0; i < d.Tabs.Count; i++)
                {
                    TabDef t = d.Tabs[i];
                    Button b = new Button();
                    b.AddToClassList("seg-item");
                    b.text = t.Title();
                    b.clicked += () => { Ui.Click(); Open(d.Id, t.Id); };
                    _chromeCtx.Add(() =>
                    {
                        string s = t.Title();
                        if (b.text != s) b.text = s;
                        b.EnableInClassList("on", _tab == t);
                        Ui.Show(b, t.IsAvailable);
                    });
                    seg.Add(b);
                }
                tabsWrap.Add(seg);
                _window.Add(tabsWrap);
            }

            _body = new ScrollView(ScrollViewMode.Vertical);
            _body.AddToClassList("window-body");
            _window.Add(_body);

            if (d.Footer != null)
            {
                VisualElement foot = Ui.Row("window-foot");
                d.Footer(_chromeCtx, foot);
                _window.Add(foot);
            }

            (d.Centered ? _center : _layer).Add(_window);
            _chromeCtx.Refresh();
        }

        private void BuildBody(bool restoreScroll)
        {
            if (_body == null) return;
            Vector2 keep = _body.scrollOffset;
            _ctx.Clear();
            _body.Clear();
            Tooltip.Hide();
            if (_tab != null && _tab.Build != null)
            {
                try { _tab.Build(_ctx, _body.contentContainer); }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                    _body.Add(Ui.Text("Something went wrong drawing this tab. The error is in the Console.", "t-bad", "t-wrap"));
                }
            }
            _signature = _tab != null && _tab.Signature != null ? SafeSig(_tab.Signature) : null;
            _ctx.Refresh();
            _chromeCtx.Refresh();
            Vector2 target = keep;
            if (restoreScroll)
            {
                Vector2 saved;
                target = _scroll.TryGetValue(ScrollKey(), out saved) ? saved : Vector2.zero;
            }
            // the content has no size until the next layout pass, so set the offset after it
            ScrollView body = _body;
            body.schedule.Execute(() => { body.scrollOffset = target; });
        }

        private static string SafeSig(Func<string> f)
        {
            try { return f(); } catch (Exception) { return "!"; }
        }

        /// <summary>Rebuild the open tab now (keeps the scroll position).</summary>
        public void Rebuild() { if (_open != null) BuildBody(false); }

        /// <summary>Called every frame: live bindings a few times a second, rebuild when the tab's shape changed.</summary>
        public void Tick(bool now)
        {
            if (_open == null) return;
            if (!now && Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + RefreshEvery;
            if (_tab != null && !_tab.IsAvailable) { Open(_open.Id); return; }
            if (_tab != null && _tab.Signature != null)
            {
                string sig = SafeSig(_tab.Signature);
                if (sig != _signature) { BuildBody(false); return; }
            }
            _ctx.Refresh();
            _chromeCtx.Refresh();
        }
    }
}
