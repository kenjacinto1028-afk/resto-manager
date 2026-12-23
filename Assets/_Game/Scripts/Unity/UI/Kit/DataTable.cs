using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Cafe.Unity.UI
{
    /// <summary>One column of a <see cref="DataTable{T}"/>.</summary>
    public sealed class Column<T>
    {
        public string Title;
        /// <summary>Fixed width in pixels; 0 = share the free space (see Grow).</summary>
        public float Width;
        public float Grow = 1f;
        public bool Right;
        /// <summary>Makes the column sortable (click the header). Return a number or a string.</summary>
        public Func<T, IComparable> SortKey;
        /// <summary>First click sorts high to low (good for money, skills, hearts).</summary>
        public bool DescFirst;
        /// <summary>Simple text cell, kept up to date while the window is open.</summary>
        public Func<T, string> Text;
        /// <summary>Optional small grey second line under Text.</summary>
        public Func<T, string> Sub;
        /// <summary>Use instead of Text for anything richer (buttons, steppers, bars, hearts).</summary>
        public Func<UiCtx, T, VisualElement> Cell;
        /// <summary>Tooltip on the header explaining the column.</summary>
        public string Tip;
        public bool BoldText;

        public Column(string title, float width = 0f) { Title = title; Width = width; }
    }

    /// <summary>The sort, filter and search of every table (by id), kept while the game runs.</summary>
    public static class DataTableState
    {
        internal sealed class State { public int Sort = -2; public bool Desc; public int Filter; public int Sub; public bool SubOpen; public string Search = ""; public string Pick; }
        private static readonly Dictionary<string, State> States = new Dictionary<string, State>();

        /// <summary>The next time this table is built, open the card of the row with this key.</summary>
        public static void SetPick(string tableId, string key) { Get(tableId).Pick = key; }

        internal static State Get(string tableId)
        {
            State s;
            if (!States.TryGetValue(tableId, out s)) { s = new State(); States[tableId] = s; }
            return s;
        }

        /// <summary>Prefill a table's search box (Find anything), showing all rows that match.</summary>
        public static void SetSearch(string tableId, string text)
        {
            State s = Get(tableId);
            s.Search = text ?? "";
            s.Filter = 0;
            s.Sub = 0;
        }
    }

    /// <summary>
    /// A sortable, filterable table: filter chips (with counts), an optional search box, clickable column
    /// headers (click again to flip the order) and an empty-state message. The chosen sort, filter and
    /// search are remembered per table Id while the game runs, so reopening a window keeps them.
    /// </summary>
    public sealed class DataTable<T>
    {
        public string Id;
        public readonly List<Column<T>> Columns = new List<Column<T>>();
        public readonly List<KeyValuePair<string, Func<T, bool>>> Filters = new List<KeyValuePair<string, Func<T, bool>>>();
        /// <summary>Optional second row of smaller chips (first one = all). Both rows work together.</summary>
        public readonly List<KeyValuePair<string, Func<T, bool>>> SubFilters = new List<KeyValuePair<string, Func<T, bool>>>();
        /// <summary>When set, a search box filters rows whose text contains what was typed.</summary>
        public Func<T, string> Search;
        public string Empty = "Nothing to show here yet.";
        /// <summary>Optional button under the Empty text (what to do next).</summary>
        public string EmptyButton;
        public Action EmptyClick;
        /// <summary>With Detail set: open the first row's card when the tab opens.</summary>
        public bool DetailFirst;
        public int DefaultSort = -1;
        public bool DefaultDesc;
        public Func<T, bool> Dim;
        public Func<T, bool> Highlight;
        public Func<T, string> RowTip;
        /// <summary>Called when a row is clicked (clicks on buttons inside the row do not count).</summary>
        public Action<T> RowClick;
        /// <summary>Most rows shown before "and N more" (keeps long lists quick).</summary>
        public int MaxRows = 60;

        private Func<T, string> _detailKey;
        private Action<UiCtx, T, VisualElement> _detailBuild;
        private WindowManager _windows;
        private readonly List<T> _shown = new List<T>();

        private UiCtx _ctx;
        private Func<IEnumerable<T>> _source;
        private VisualElement _body, _head, _filterBar, _subBar;
        private DataTableState.State _state;

        public DataTable(string id) { Id = id; }

        public DataTable<T> Col(Column<T> c) { Columns.Add(c); return this; }

        public DataTable<T> Filter(string label, Func<T, bool> test) { Filters.Add(new KeyValuePair<string, Func<T, bool>>(label, test)); return this; }

        public DataTable<T> SubFilter(string label, Func<T, bool> test) { SubFilters.Add(new KeyValuePair<string, Func<T, bool>>(label, test)); return this; }

        /// <summary>A row click opens the row's detail card. key names the row (it survives rebuilds).</summary>
        public DataTable<T> Detail(Func<T, string> key, Action<UiCtx, T, VisualElement> build)
        {
            _detailKey = key;
            _detailBuild = build;
            return this;
        }

        private string DetailId(T r) { return Id + "/" + _detailKey(r); }

        private bool Find(string id, out T row)
        {
            foreach (T r in _source()) if (DetailId(r) == id) { row = r; return true; }
            row = default(T);
            return false;
        }

        private void OpenDetail(T r)
        {
            string id = DetailId(r);
            _windows.ShowDetail(id, (c, root) => { T row; if (Find(id, out row)) _detailBuild(c, row, root); }, () => { T row; return Find(id, out row); });
        }

        /// <summary>Builds the table. rows is read again whenever the sort, filter or search changes.</summary>
        public VisualElement Build(UiCtx parent, Func<IEnumerable<T>> rows)
        {
            _state = DataTableState.Get(Id);
            if (_state.Sort == -2) { _state.Sort = DefaultSort; _state.Desc = DefaultDesc; }
            if (_state.Filter >= Filters.Count) _state.Filter = 0;
            if (_state.Sub >= SubFilters.Count) _state.Sub = 0;
            _ctx = parent.Child();
            _source = rows;
            _windows = parent.Root != null ? parent.Root.Windows : null;

            VisualElement root = Ui.Col("tbl");
            if (Filters.Count > 0 || Search != null)
            {
                VisualElement tools = Ui.El("tbl-tools");
                _filterBar = Ui.Row("chips-row");
                if (SubFilters.Count > 0)
                {
                    VisualElement both = Ui.Col("chips-col");
                    both.Add(_filterBar);
                    _subBar = Ui.Row("chips-row", "chips-sub");
                    both.Add(_subBar);
                    tools.Add(both);
                }
                else
                {
                    if (Filters.Count > 0) tools.Add(_filterBar);
                    tools.Add(Ui.Spacer());
                }
                if (Search != null) tools.Add(SearchBox());
                root.Add(tools);
            }
            _head = Ui.El("tbl-head");
            root.Add(_head);
            _body = Ui.Col("tbl-body");
            root.Add(_body);
            Render();
            if (_detailKey != null && _windows != null)
            {
                T row;
                string pick = _state.Pick != null ? Id + "/" + _state.Pick : null;
                _state.Pick = null;
                if (pick != null && Find(pick, out row)) OpenDetail(row);
                else if (_windows.PendingDetailKey != null && Find(_windows.PendingDetailKey, out row)) OpenDetail(row);
                else if (DetailFirst && _windows.FreshBuild && !_windows.DetailOpen && _shown.Count > 0) OpenDetail(_shown[0]);
                _ctx.Refresh();
            }
            // keep filter counts and the sort order right while the game runs (re-render only when they change)
            parent.Add(() => { if (root.panel != null && DataKey() != _lastKey) Render(); });
            return root;
        }

        /// <summary>The search field with its icon and a "Search" hint (2021 TextField has no placeholder).</summary>
        private VisualElement SearchBox()
        {
            VisualElement box = Ui.Row("tbl-searchbox");
            box.Add(Ui.Icon("search", "icon-soft"));
            TextField tf = new TextField();
            tf.AddToClassList("tbl-search");
            tf.value = _state.Search;
            Label hint = Ui.Text("Search", "tbl-search-hint");
            hint.pickingMode = PickingMode.Ignore;
            bool focused = false;
            Action show = () => Ui.Show(hint, !focused && string.IsNullOrEmpty(tf.value));
            tf.RegisterValueChangedCallback(ev => { _state.Search = ev.newValue ?? ""; Render(); show(); });
            tf.RegisterCallback<FocusInEvent>(ev => { focused = true; show(); });
            tf.RegisterCallback<FocusOutEvent>(ev => { focused = false; show(); });
            show();
            tf.Add(hint);
            box.Add(tf);
            return box;
        }

        private static void Size(VisualElement e, Column<T> c)
        {
            if (c.Width > 0f) { e.style.width = c.Width; e.style.flexShrink = 0; }
            else { e.style.flexGrow = c.Grow; e.style.flexShrink = 1; e.style.flexBasis = 0; }
        }

        private string _lastKey;

        /// <summary>A short text that changes when a row appears or goes, a filter result flips, or a sort value changes.</summary>
        private string DataKey()
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            Func<T, IComparable> key = _state.Sort >= 0 && _state.Sort < Columns.Count ? Columns[_state.Sort].SortKey : null;
            foreach (T r in _source())
            {
                sb.Append(r == null ? 0 : r.GetHashCode()).Append(':');
                for (int i = 0; i < Filters.Count; i++) sb.Append(Filters[i].Value(r) ? '1' : '0');
                for (int i = 0; i < SubFilters.Count; i++) sb.Append(SubFilters[i].Value(r) ? '1' : '0');
                if (key != null) { IComparable k = key(r); sb.Append(':').Append(k == null ? "" : k.ToString()); }
                sb.Append('|');
            }
            return sb.ToString();
        }

        private void Render()
        {
            _lastKey = DataKey();
            _ctx.Clear();
            List<T> all = new List<T>();
            foreach (T r in _source()) all.Add(r);

            // filters with counts; each row counts what the other row's choice leaves
            Chips(_filterBar, Filters, _state.Filter, i => _state.Filter = i, all, SubFilters.Count > 0 ? SubFilters[_state.Sub].Value : null);
            Chips(_subBar, SubFilters, _state.Sub, i => _state.Sub = i, all, Filters.Count > 0 ? Filters[_state.Filter].Value : null);
            FoldSubBar();

            List<T> list = new List<T>();
            string q = (_state.Search ?? "").Trim().ToLowerInvariant();
            for (int i = 0; i < all.Count; i++)
            {
                T r = all[i];
                if (Filters.Count > 0 && !Filters[_state.Filter].Value(r)) continue;
                if (SubFilters.Count > 0 && !SubFilters[_state.Sub].Value(r)) continue;
                if (q.Length > 0 && Search != null)
                {
                    string s = Search(r);
                    if (s == null || s.ToLowerInvariant().IndexOf(q, StringComparison.Ordinal) < 0) continue;
                }
                list.Add(r);
            }

            if (_state.Sort >= 0 && _state.Sort < Columns.Count && Columns[_state.Sort].SortKey != null)
            {
                Func<T, IComparable> key = Columns[_state.Sort].SortKey;
                bool desc = _state.Desc;
                List<KeyValuePair<int, T>> indexed = new List<KeyValuePair<int, T>>();
                for (int i = 0; i < list.Count; i++) indexed.Add(new KeyValuePair<int, T>(i, list[i]));
                indexed.Sort((a, b) =>
                {
                    int c = Compare(key(a.Value), key(b.Value));
                    if (desc) c = -c;
                    return c != 0 ? c : a.Key.CompareTo(b.Key);   // stable
                });
                list.Clear();
                for (int i = 0; i < indexed.Count; i++) list.Add(indexed[i].Value);
            }

            // header
            _head.Clear();
            for (int i = 0; i < Columns.Count; i++)
            {
                Column<T> c = Columns[i];
                int idx = i;
                VisualElement th = Ui.Row("tbl-th");
                Size(th, c);
                if (c.Right) th.style.justifyContent = Justify.FlexEnd;
                Label l = new Label(c.Title);
                l.pickingMode = PickingMode.Ignore;
                th.Add(l);
                if (c.SortKey != null)
                {
                    th.AddToClassList("sortable");
                    if (_state.Sort == i)
                    {
                        th.AddToClassList("sorted");
                        th.Add(Ui.Icon(_state.Desc ? "down" : "up"));
                    }
                    th.RegisterCallback<ClickEvent>(ev =>
                    {
                        Ui.Click();
                        if (_state.Sort == idx) _state.Desc = !_state.Desc;
                        else { _state.Sort = idx; _state.Desc = Columns[idx].DescFirst; }
                        Render();
                    });
                }
                string tip = c.Tip;
                if (c.SortKey != null) tip = (tip != null ? tip + "\n" : "") + "Click to sort.";
                if (tip != null) Tooltip.Add(th, tip);
                _head.Add(th);
            }

            // rows
            _body.Clear();
            _shown.Clear();
            _shown.AddRange(list);
            if (list.Count == 0)
            {
                _body.Add(Ui.Text(all.Count > 0 ? "Nothing matches this filter." : Empty, "tbl-empty"));
                if (all.Count == 0 && EmptyButton != null)
                {
                    Button next = Ui.Btn(EmptyButton, EmptyClick, "primary");
                    next.style.alignSelf = Align.Center;
                    _body.Add(next);
                }
                return;
            }
            int shown = Mathf.Min(list.Count, MaxRows);
            for (int i = 0; i < shown; i++)
            {
                T r = list[i];
                VisualElement row = Ui.El("tbl-row");
                if (Dim != null) _ctx.Class(row, "dim", () => Dim(r));
                if (Highlight != null) _ctx.Class(row, "hi", () => Highlight(r));
                if (RowTip != null) Tooltip.Add(row, () => RowTip(r));
                bool detail = _detailKey != null && _windows != null;
                if (detail)
                {
                    string id = DetailId(r);
                    _ctx.Class(row, "sel", () => _windows.DetailKey == id);
                }
                if (RowClick != null || detail)
                {
                    row.AddToClassList("clickable");
                    row.RegisterCallback<ClickEvent>(ev =>
                    {
                        VisualElement ve = ev.target as VisualElement;
                        if (ve != null && (ve is Button || ve.GetFirstAncestorOfType<Button>() != null)) return;
                        Ui.Click();
                        if (detail) { OpenDetail(r); UiRoot.MarkDirty(); }
                        if (RowClick != null) RowClick(r);
                    });
                }
                for (int k = 0; k < Columns.Count; k++)
                {
                    Column<T> c = Columns[k];
                    VisualElement td = Ui.Col("tbl-td");
                    if (c.Right) td.AddToClassList("right");
                    else td.AddToClassList("wraps");   // play test 1
                    Size(td, c);
                    if (c.Cell != null)
                    {
                        VisualElement inner = c.Cell(_ctx, r);
                        if (inner != null) td.Add(inner);
                    }
                    else if (c.Text != null)
                    {
                        Label l = Ui.Text(c.Text(r));
                        if (c.BoldText) Ui.Bold(l);
                        if (c.Right) l.AddToClassList("t-right");
                        Func<T, string> f = c.Text;
                        _ctx.Text(l, () => f(r));
                        td.Add(l);
                        if (c.Sub != null)
                        {
                            Label s = Ui.Text(c.Sub(r), "tbl-sub");
                            if (c.Right) s.AddToClassList("t-right");
                            Func<T, string> fs = c.Sub;
                            _ctx.Text(s, () => fs(r));
                            td.Add(s);
                        }
                    }
                    row.Add(td);
                }
                _body.Add(row);
            }
            if (list.Count > shown) _body.Add(Ui.Text("and " + (list.Count - shown) + " more (use the filters or search)", "tbl-empty"));
            _ctx.Refresh();
        }

        private void Chips(VisualElement bar, List<KeyValuePair<string, Func<T, bool>>> group, int on, Action<int> pick, List<T> all, Func<T, bool> other)
        {
            if (bar == null || group.Count == 0) return;
            bar.Clear();
            for (int i = 0; i < group.Count; i++)
            {
                int idx = i;
                int n = 0;
                for (int k = 0; k < all.Count; k++) if (group[i].Value(all[k]) && (other == null || other(all[k]))) n++;
                if (n == 0 && i > 0 && on != i) continue;   // a filter that would show nothing
                Button b = new Button();
                b.AddToClassList("chip-btn");
                b.text = group[i].Key + "  " + n;
                b.EnableInClassList("on", on == i);
                b.clicked += () => { Ui.Click(); pick(idx); Render(); };
                bar.Add(b);
            }
        }

        private const int SubFold = 5;   // chips shown before "More"

        /// <summary>A long second row (15 suppliers) folds to one line, so the table stays near the top. The picked chip always shows.</summary>
        private void FoldSubBar()
        {
            if (_subBar == null || _subBar.childCount <= SubFold + 1) return;
            int hidden = 0;
            for (int i = SubFold; i < _subBar.childCount; i++)
            {
                bool show = _state.SubOpen || _subBar[i].ClassListContains("on");
                Ui.Show(_subBar[i], show);
                if (!show) hidden++;
            }
            Button more = new Button();
            more.AddToClassList("chip-btn");
            more.text = _state.SubOpen ? "Show fewer" : hidden + " more";
            more.clicked += () => { Ui.Click(); _state.SubOpen = !_state.SubOpen; Render(); };
            _subBar.Add(more);
        }

        private static int Compare(IComparable a, IComparable b)
        {
            if (a == null && b == null) return 0;
            if (a == null) return -1;
            if (b == null) return 1;
            if (a is string && b is string) return string.Compare((string)a, (string)b, StringComparison.OrdinalIgnoreCase);
            try { return a.CompareTo(b); }
            catch (ArgumentException) { return string.CompareOrdinal(a.ToString(), b.ToString()); }
        }
    }
}
