using System;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.UIElements;

namespace Cafe.Unity.UI
{
    /// <summary>
    /// Hover tooltips for the game UI. (UI Toolkit's own "tooltip" only works in the Unity editor, so the game
    /// draws its own.) Hover an element for a moment and a dark bubble explains it.
    ///
    /// It does not rely on hover events, because greyed-out (disabled) buttons get none and those are exactly
    /// the ones whose tooltip says why you can't click. Instead, every frame it looks up what is under the
    /// mouse (panel.Pick) and walks up to the nearest element that has a tooltip.
    /// </summary>
    public static class Tooltip
    {
        private static readonly ConditionalWeakTable<VisualElement, Func<string>> Tips = new ConditionalWeakTable<VisualElement, Func<string>>();
        private static Label _bubble;
        private static VisualElement _layer;
        private static VisualElement _target;
        private static VisualElement _suppressed;
        private static float _showAt = -1f;
        private const float Delay = 0.35f;

        /// <summary>Called once by UiRoot with the top-most layer.</summary>
        public static void Init(VisualElement layer)
        {
            _layer = layer;
            _bubble = new Label();
            _bubble.AddToClassList("tooltip");
            _bubble.pickingMode = PickingMode.Ignore;
            _bubble.style.display = DisplayStyle.None;
            layer.Add(_bubble);
        }

        public static void Add(VisualElement e, string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            Add(e, () => text);
        }

        /// <summary>A tooltip whose text is worked out when it appears (for live numbers).</summary>
        public static void Add(VisualElement e, Func<string> text)
        {
            if (e == null || text == null) return;
            Tips.Remove(e);
            Tips.Add(e, text);
        }

        public static void Hide()
        {
            _target = null;
            _showAt = -1f;
            if (_bubble != null)
            {
                _bubble.RemoveFromClassList("show");
                _bubble.style.display = DisplayStyle.None;
            }
        }

        /// <summary>A click hides the tooltip until the mouse moves to something else.</summary>
        public static void OnClick()
        {
            _suppressed = _target;
            Hide();
        }

        /// <summary>Called every frame by UiRoot with the mouse position in panel coordinates.</summary>
        public static void Tick(IPanel panel, Vector2 pos, bool mouseKnown)
        {
            if (_bubble == null || panel == null) return;
            VisualElement hit = mouseKnown ? panel.Pick(pos) : null;
            VisualElement owner = null;
            Func<string> text = null;
            for (VisualElement x = hit; x != null; x = x.parent)
            {
                if (Tips.TryGetValue(x, out text)) { owner = x; break; }
            }
            if (owner != _suppressed) _suppressed = null;
            if (owner == null || owner == _suppressed) { if (_target != null) Hide(); return; }
            if (owner != _target)
            {
                Hide();
                _target = owner;
                _showAt = Time.unscaledTime + Delay;
                return;
            }
            if (Time.unscaledTime < _showAt) return;

            string s = null;
            try { s = text(); } catch (Exception) { }
            if (string.IsNullOrEmpty(s)) { _bubble.style.display = DisplayStyle.None; return; }
            if (_bubble.text != s) _bubble.text = s;
            _bubble.style.display = DisplayStyle.Flex;
            _bubble.AddToClassList("show");
            // place it below-right of the pointer, kept on screen
            float w = _layer.layout.width, h = _layer.layout.height;
            float bw = float.IsNaN(_bubble.layout.width) ? 200f : _bubble.layout.width;
            float bh = float.IsNaN(_bubble.layout.height) ? 40f : _bubble.layout.height;
            float x0 = pos.x + 16f, y0 = pos.y + 20f;
            if (w > 0 && x0 + bw > w - 8f) x0 = Mathf.Max(8f, pos.x - bw - 10f);
            if (h > 0 && y0 + bh > h - 8f) y0 = Mathf.Max(8f, pos.y - bh - 12f);
            _bubble.style.left = x0;
            _bubble.style.top = y0;
        }
    }
}
