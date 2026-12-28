// A small stand-in for UI Toolkit: the element tree the UI code builds. Html.cs turns it into a page.
using System;
using System.Collections.Generic;

namespace UnityEngine.UIElements
{
    public enum PickingMode { Position, Ignore }
    public enum TrickleDown { NoTrickleDown, TrickleDown }
    public enum ScrollViewMode { Vertical, Horizontal, VerticalAndHorizontal }
    public enum ScrollerVisibility { Auto, AlwaysVisible, Hidden }

    public class EventBase
    {
        public object target, currentTarget;
        public bool Stopped;
        public void StopPropagation() { Stopped = true; }
        public void StopImmediatePropagation() { Stopped = true; }
        public void PreventDefault() { }
    }
    public class ClickEvent : EventBase { public int button; public int clickCount = 1; }
    public class KeyDownEvent : EventBase { public KeyCode keyCode; }
    public class PointerDownEvent : EventBase { public int button; }
    public class PointerUpEvent : EventBase { public int button; }
    public class PointerEnterEvent : EventBase { }
    public class PointerLeaveEvent : EventBase { }
    public class MouseEnterEvent : EventBase { }
    public class MouseLeaveEvent : EventBase { }
    public class WheelEvent : EventBase { public Vector3 delta; }
    public class FocusInEvent : EventBase { }
    public class FocusOutEvent : EventBase { }
    public class GeometryChangedEvent : EventBase { public Rect oldRect, newRect; }
    public class AttachToPanelEvent : EventBase { }
    public class DetachFromPanelEvent : EventBase { }
    public class ChangeEvent<T> : EventBase { public T previousValue, newValue; }
    public delegate void EventCallback<in T>(T evt);

    public class Focusable
    {
        public bool focusable = true;
        public virtual void Focus() { }
        public virtual void Blur() { }
    }
    public class FocusController { public Focusable focusedElement; }

    public interface IPanel
    {
        VisualElement Pick(Vector2 p);
        FocusController focusController { get; }
        VisualElement visualTree { get; }
    }

    internal sealed class Panel : IPanel
    {
        public VisualElement visualTree { get; set; }
        public FocusController focusController { get; } = new FocusController();
        public VisualElement Pick(Vector2 p) { return null; }
    }

    public static class RuntimePanelUtils
    {
        public static Vector2 ScreenToPanel(IPanel panel, Vector2 p) { return p; }
        public static Vector2 CameraTransformWorldToPanel(IPanel panel, Vector3 world, Camera cam) { return Vector2.zero; }
    }

    // ---------- scheduler (run by the preview's fake clock) ----------

    public interface IVisualElementScheduledItem
    {
        IVisualElementScheduledItem StartingIn(long ms);
        IVisualElementScheduledItem Every(long ms);
        IVisualElementScheduledItem Until(Func<bool> stop);
        IVisualElementScheduledItem ForDuration(long ms);
        void Pause();
        void Resume();
        void ExecuteLater(long ms);
    }

    public sealed class Scheduled : IVisualElementScheduledItem
    {
        public static readonly List<Scheduled> All = new List<Scheduled>();
        private VisualElement _owner;
        private Action _run;
        private float _due, _every, _end = float.MaxValue;
        private Func<bool> _until;
        private bool _paused, _done;

        public static Scheduled Add(VisualElement owner, Action run)
        {
            var s = new Scheduled { _owner = owner, _run = run, _due = Time.unscaledTime };
            All.Add(s);
            return s;
        }
        public IVisualElementScheduledItem StartingIn(long ms) { _due = Time.unscaledTime + ms / 1000f; return this; }
        public IVisualElementScheduledItem Every(long ms) { _every = ms / 1000f; return this; }
        public IVisualElementScheduledItem Until(Func<bool> stop) { _until = stop; return this; }
        public IVisualElementScheduledItem ForDuration(long ms) { _end = Time.unscaledTime + ms / 1000f; return this; }
        public void Pause() { _paused = true; }
        public void Resume() { _paused = false; _done = false; if (!All.Contains(this)) All.Add(this); }
        public void ExecuteLater(long ms) { Resume(); StartingIn(ms); }

        public static void RunDue()
        {
            foreach (Scheduled s in All.ToArray())
            {
                if (s._paused || s._done || s._due > Time.unscaledTime) continue;
                if (s._owner.panel == null) { if (s._every <= 0) s._done = true; continue; }
                try { s._run(); } catch (Exception e) { Debug.LogException(e); s._done = true; }
                if (s._every > 0 && Time.unscaledTime < s._end && (s._until == null || !s._until())) s._due = Time.unscaledTime + s._every;
                else s._done = true;
            }
            All.RemoveAll(s => s._done);
        }
    }

    public struct VisualElementSchedule
    {
        private readonly VisualElement _e;
        public VisualElementSchedule(VisualElement e) { _e = e; }
        public IVisualElementScheduledItem Execute(Action a) { return Scheduled.Add(_e, a); }
    }

    public sealed class StyleSheet : Object { public string path; }
    public sealed class ThemeStyleSheet : Object { public string path; }
    public sealed class StyleSheetSet
    {
        public readonly List<StyleSheet> List = new List<StyleSheet>();
        public void Add(StyleSheet s) { List.Add(s); }
        public void Remove(StyleSheet s) { List.Remove(s); }
    }

    // ---------- elements ----------

    public class VisualElement : Focusable
    {
        public struct Hierarchy
        {
            private readonly VisualElement _e;
            public Hierarchy(VisualElement e) { _e = e; }
            public void Add(VisualElement c) { _e.InsertChild(_e._children.Count, c); }
            public void Insert(int i, VisualElement c) { _e.InsertChild(i, c); }
            public void Remove(VisualElement c) { if (c._parent == _e) { _e._children.Remove(c); c._parent = null; } }
            public void Clear() { foreach (var c in _e._children) c._parent = null; _e._children.Clear(); }
            public int childCount { get { return _e._children.Count; } }
            public VisualElement this[int i] { get { return _e._children[i]; } }
            public IEnumerable<VisualElement> Children() { return _e._children; }
            public VisualElement parent { get { return _e._parent; } }
        }

        private readonly List<VisualElement> _children = new List<VisualElement>();
        private VisualElement _parent;
        internal Panel OwnPanel;
        public readonly List<string> Classes = new List<string>();
        private readonly List<KeyValuePair<Type, Delegate>> _callbacks = new List<KeyValuePair<Type, Delegate>>();
        private bool _enabled = true;

        public string name { get; set; } = "";
        public string tooltip { get; set; }
        public object userData { get; set; }
        public PickingMode pickingMode { get; set; }
        public Style style { get; } = new Style();
        public ResolvedStyle resolvedStyle { get { return new ResolvedStyle(this); } }
        /// <summary>Set by the preview from the browser's layout.</summary>
        public Rect layout { get; set; } = new Rect(float.NaN, float.NaN, float.NaN, float.NaN);
        public Rect worldBound { get; set; }
        public Rect contentRect { get { return new Rect(0, 0, layout.width, layout.height); } }
        public StyleSheetSet styleSheets { get; } = new StyleSheetSet();
        public VisualElementSchedule schedule { get { return new VisualElementSchedule(this); } }
        public Hierarchy hierarchy { get { return new Hierarchy(this); } }
        public virtual VisualElement contentContainer { get { return this; } }
        public VisualElement parent { get { return _parent; } }
        public IPanel panel { get { for (var x = this; x != null; x = x._parent) if (x.OwnPanel != null) return x.OwnPanel; return null; } }
        public bool visible { get { return style.visibility.value == Visibility.Visible; } set { style.visibility = value ? Visibility.Visible : Visibility.Hidden; } }

        private void InsertChild(int i, VisualElement c)
        {
            if (c == null) throw new ArgumentNullException("child");
            if (c._parent != null) c._parent._children.Remove(c);
            _children.Insert(Math.Min(i, _children.Count), c);
            c._parent = this;
        }

        public void Add(VisualElement c) { contentContainer.hierarchy.Add(c); }
        public void Insert(int i, VisualElement c) { contentContainer.hierarchy.Insert(i, c); }
        public void Remove(VisualElement c) { contentContainer.hierarchy.Remove(c); }
        public void RemoveAt(int i) { contentContainer.hierarchy.Remove(contentContainer._children[i]); }
        public void Clear() { contentContainer.hierarchy.Clear(); }
        public int childCount { get { return contentContainer._children.Count; } }
        public VisualElement this[int i] { get { return contentContainer._children[i]; } }
        public VisualElement ElementAt(int i) { return this[i]; }
        public IEnumerable<VisualElement> Children() { return contentContainer._children; }
        public int IndexOf(VisualElement c) { return contentContainer._children.IndexOf(c); }
        public bool Contains(VisualElement c) { for (var x = c; x != null; x = x._parent) if (x == this) return true; return false; }
        public void RemoveFromHierarchy() { if (_parent != null) _parent.hierarchy.Remove(this); }
        public void BringToFront() { var p = _parent; if (p != null) p.hierarchy.Add(this); }
        public void SendToBack() { var p = _parent; if (p != null) p.hierarchy.Insert(0, this); }
        public void PlaceBehind(VisualElement s) { var p = s._parent; RemoveFromHierarchy(); p.hierarchy.Insert(p._children.IndexOf(s), this); }
        public void PlaceInFront(VisualElement s) { var p = s._parent; RemoveFromHierarchy(); p.hierarchy.Insert(p._children.IndexOf(s) + 1, this); }

        public void AddToClassList(string c) { if (!Classes.Contains(c)) Classes.Add(c); }
        public void RemoveFromClassList(string c) { Classes.Remove(c); }
        public void EnableInClassList(string c, bool on) { if (on) AddToClassList(c); else RemoveFromClassList(c); }
        public void ToggleInClassList(string c) { EnableInClassList(c, !Classes.Contains(c)); }
        public bool ClassListContains(string c) { return Classes.Contains(c); }
        public void ClearClassList() { Classes.Clear(); }

        public void SetEnabled(bool on) { _enabled = on; }
        public bool enabledSelf { get { return _enabled; } }
        public bool enabledInHierarchy { get { for (var x = this; x != null; x = x._parent) if (!x._enabled) return false; return true; } }
        public void MarkDirtyRepaint() { }

        public override void Focus() { if (panel != null) panel.focusController.focusedElement = this; }
        public override void Blur() { if (panel != null && panel.focusController.focusedElement == this) panel.focusController.focusedElement = null; }

        public void RegisterCallback<T>(EventCallback<T> cb, TrickleDown t = TrickleDown.NoTrickleDown) where T : EventBase
        {
            _callbacks.Add(new KeyValuePair<Type, Delegate>(typeof(T), cb));
        }
        public void UnregisterCallback<T>(EventCallback<T> cb, TrickleDown t = TrickleDown.NoTrickleDown) where T : EventBase
        {
            _callbacks.RemoveAll(p => p.Value.Equals(cb));
        }
        public bool Handles<T>() { return _callbacks.Exists(p => p.Key == typeof(T)); }

        /// <summary>Runs the callbacks here and up the tree (bubbling).</summary>
        public void Send<T>(T evt) where T : EventBase
        {
            evt.target = this;
            for (var x = this; x != null && !evt.Stopped; x = x._parent)
            {
                evt.currentTarget = x;
                foreach (var p in x._callbacks.ToArray()) if (p.Key == typeof(T)) ((EventCallback<T>)p.Value)(evt);
            }
        }

        public T GetFirstAncestorOfType<T>() where T : class
        {
            for (var x = _parent; x != null; x = x._parent) if (x is T t) return t;
            return null;
        }

        public IEnumerable<VisualElement> Descendants()
        {
            foreach (var c in _children)
            {
                yield return c;
                foreach (var d in c.Descendants()) yield return d;
            }
        }

        public T Q<T>(string name = null, string className = null) where T : VisualElement
        {
            foreach (var d in Descendants())
                if (d is T t && (name == null || d.name == name) && (className == null || d.Classes.Contains(className))) return t;
            return null;
        }
        public VisualElement Q(string name = null, string className = null) { return Q<VisualElement>(name, className); }
    }

    public class TextElement : VisualElement
    {
        public virtual string text { get; set; } = "";
        public bool enableRichText { get; set; } = true;
        public TextElement() { AddToClassList("unity-text-element"); }
    }

    public class Label : TextElement
    {
        public Label() { AddToClassList("unity-label"); }
        public Label(string t) : this() { text = t; }
    }

    public class Button : TextElement
    {
        public event Action clicked;
        public Button() { AddToClassList("unity-button"); }
        public Button(Action onClick) : this() { if (onClick != null) clicked += onClick; }
        public void Click() { clicked?.Invoke(); }
    }

    public class Image : VisualElement
    {
        public Texture image { get; set; }
        public ScaleMode scaleMode { get; set; }
        public Color tintColor { get; set; } = Color.white;
        public Image() { AddToClassList("unity-image"); }
    }

    public interface INotifyValueChanged<T>
    {
        T value { get; set; }
        void SetValueWithoutNotify(T v);
    }

    public static class ValueExtensions
    {
        public static bool RegisterValueChangedCallback<T>(this INotifyValueChanged<T> c, EventCallback<ChangeEvent<T>> cb)
        {
            ((VisualElement)c).RegisterCallback(cb);
            return true;
        }
    }

    public abstract class BaseField<T> : VisualElement, INotifyValueChanged<T>
    {
        protected T Value;
        protected readonly VisualElement Input = new VisualElement();
        public Label labelElement { get; private set; }
        public string label
        {
            get { return labelElement == null ? "" : labelElement.text; }
            set
            {
                if (string.IsNullOrEmpty(value)) { labelElement?.RemoveFromHierarchy(); labelElement = null; return; }
                if (labelElement == null) { labelElement = new Label(); labelElement.AddToClassList("unity-base-field__label"); hierarchy.Insert(0, labelElement); }
                labelElement.text = value;
            }
        }
        protected BaseField(string kind)
        {
            AddToClassList("unity-base-field");
            Input.AddToClassList("unity-base-field__input");
            Input.AddToClassList("unity-" + kind + "__input");
            hierarchy.Add(Input);
        }
        public virtual T value
        {
            get { return Value; }
            set
            {
                if (EqualityComparer<T>.Default.Equals(Value, value)) return;
                T old = Value;
                SetValueWithoutNotify(value);
                Send(new ChangeEvent<T> { previousValue = old, newValue = value });
            }
        }
        public virtual void SetValueWithoutNotify(T v) { Value = v; Show(); }
        protected virtual void Show() { }
    }

    public class TextField : BaseField<string>
    {
        private readonly TextElement _text = new TextElement();
        public int maxLength { get; set; } = -1;
        public bool multiline { get; set; }
        public bool isDelayed { get; set; }
        public TextField() : base("text-field")
        {
            Value = "";
            AddToClassList("unity-base-text-field");
            AddToClassList("unity-text-field");
            Input.AddToClassList("unity-base-text-field__input");
            Input.hierarchy.Add(_text);
        }
        public TextField(string lbl) : this() { label = lbl; }
        protected override void Show() { _text.text = Value ?? ""; }
    }

    public class Toggle : BaseField<bool>
    {
        private readonly VisualElement _mark = new VisualElement();
        private Label _text;
        public Toggle() : base("toggle")
        {
            AddToClassList("unity-toggle");
            _mark.AddToClassList("unity-toggle__checkmark");
            Input.hierarchy.Add(_mark);
        }
        public Toggle(string lbl) : this() { label = lbl; }
        public string text
        {
            get { return _text == null ? "" : _text.text; }
            set { if (_text == null) { _text = new Label(); _text.AddToClassList("unity-toggle__text"); Input.hierarchy.Add(_text); } _text.text = value; }
        }
        protected override void Show() { _mark.EnableInClassList("checked", Value); }
    }

    public class Slider : BaseField<float>
    {
        private readonly VisualElement _dragger = new VisualElement();
        public float lowValue, highValue;
        public Slider(float low = 0, float high = 10) : base("slider")
        {
            lowValue = low; highValue = high;
            AddToClassList("unity-base-slider");
            AddToClassList("unity-slider");
            Input.AddToClassList("unity-base-slider__input");
            var drag = new VisualElement(); drag.AddToClassList("unity-base-slider__drag-container");
            var track = new VisualElement(); track.AddToClassList("unity-base-slider__tracker");
            _dragger.AddToClassList("unity-base-slider__dragger");
            drag.hierarchy.Add(track);
            drag.hierarchy.Add(_dragger);
            Input.hierarchy.Add(drag);
            Value = low;
            Show();
        }
        protected override void Show()
        {
            _dragger.style.left = Length.Percent(highValue > lowValue ? Mathf.Clamp01((Value - lowValue) / (highValue - lowValue)) * 100f : 0f);
        }
    }

    public class Scroller : VisualElement
    {
        public Scroller(string way)
        {
            AddToClassList("unity-scroller");
            AddToClassList("unity-scroller--" + way);
            var slider = new VisualElement(); slider.AddToClassList("unity-scroller__thumb");
            hierarchy.Add(slider);
        }
    }

    public class ScrollView : VisualElement
    {
        private readonly VisualElement _content = new VisualElement();
        public readonly VisualElement contentViewport = new VisualElement();
        public override VisualElement contentContainer { get { return _content; } }
        public Vector2 scrollOffset { get; set; }
        public ScrollViewMode mode { get; set; }
        public ScrollerVisibility verticalScrollerVisibility { get; set; }
        public ScrollerVisibility horizontalScrollerVisibility { get; set; }
        public float mouseWheelScrollSize { get; set; }
        public Scroller verticalScroller { get; } = new Scroller("vertical");
        public Scroller horizontalScroller { get; } = new Scroller("horizontal");

        public ScrollView() : this(ScrollViewMode.Vertical) { }
        public ScrollView(ScrollViewMode m)
        {
            mode = m;
            AddToClassList("unity-scroll-view");
            var row = new VisualElement();
            row.AddToClassList("unity-scroll-view__content-and-vertical-scroll-container");
            hierarchy.Add(row);
            contentViewport.AddToClassList("unity-scroll-view__content-viewport");
            row.hierarchy.Add(contentViewport);
            _content.AddToClassList("unity-scroll-view__content-container");
            _content.AddToClassList("unity-scroll-view__content-container--" + m.ToString().ToLowerInvariant());
            contentViewport.hierarchy.Add(_content);
            row.hierarchy.Add(verticalScroller);
            hierarchy.Add(horizontalScroller);
        }
        public void ScrollTo(VisualElement child) { }
    }

    // ---------- panel ----------

    public enum PanelScaleMode { ConstantPixelSize, ConstantPhysicalSize, ScaleWithScreenSize }
    public enum PanelScreenMatchMode { MatchWidthOrHeight, Shrink, Expand }

    public class PanelSettings : ScriptableObject
    {
        public PanelScaleMode scaleMode;
        public Vector2Int referenceResolution;
        public PanelScreenMatchMode screenMatchMode;
        public float match, sortingOrder;
        public ThemeStyleSheet themeStyleSheet;
    }

    public class UIDocument : MonoBehaviour
    {
        public static UIDocument Last;
        public PanelSettings panelSettings;
        public VisualElement rootVisualElement { get; }
        public UIDocument()
        {
            var panel = new Panel();
            rootVisualElement = new VisualElement { OwnPanel = panel };
            panel.visualTree = rootVisualElement;
            Last = this;
        }
    }
}
