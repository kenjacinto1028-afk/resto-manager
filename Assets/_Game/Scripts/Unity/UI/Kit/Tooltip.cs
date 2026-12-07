using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Cafe.Unity.UI
{
    /// <summary>
    /// Hover tooltips for the game UI. (UI Toolkit's own "tooltip" only works in the Unity editor, so the game
    /// draws its own.) Hover an element for a moment and a dark bubble explains it.
    /// </summary>
    public static class Tooltip
    {
        private static Label _bubble;
        private static VisualElement _layer;
        private static VisualElement _target;
        private static Func<string> _text;
        private static Vector2 _pos;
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
            e.RegisterCallback<PointerEnterEvent>(ev =>
            {
                _target = e;
                _text = text;
                _pos = ev.position;
                _showAt = Time.unscaledTime + Delay;
            });
            e.RegisterCallback<PointerMoveEvent>(ev => { if (_target == e) _pos = ev.position; });
            e.RegisterCallback<PointerLeaveEvent>(ev => { if (_target == e) Hide(); });
            e.RegisterCallback<PointerDownEvent>(ev => { if (_target == e) Hide(); });
        }

        public static void Hide()
        {
            _target = null;
            _text = null;
            _showAt = -1f;
            if (_bubble != null)
            {
                _bubble.RemoveFromClassList("show");
                _bubble.style.display = DisplayStyle.None;
            }
        }

        /// <summary>Called every frame by UiRoot.</summary>
        public static void Tick()
        {
            if (_bubble == null) return;
            if (_target != null && _target.panel == null) { Hide(); return; }
            if (_target == null || _showAt < 0f || Time.unscaledTime < _showAt) return;
            string s = null;
            try { s = _text(); } catch (Exception) { }
            if (string.IsNullOrEmpty(s)) { _bubble.style.display = DisplayStyle.None; return; }
            if (_bubble.text != s) _bubble.text = s;
            _bubble.style.display = DisplayStyle.Flex;
            _bubble.AddToClassList("show");
            // place it below-right of the pointer, kept on screen
            float w = _layer.layout.width, h = _layer.layout.height;
            float bw = float.IsNaN(_bubble.layout.width) ? 200f : _bubble.layout.width;
            float bh = float.IsNaN(_bubble.layout.height) ? 40f : _bubble.layout.height;
            float x = _pos.x + 16f, y = _pos.y + 20f;
            if (w > 0 && x + bw > w - 8f) x = Mathf.Max(8f, _pos.x - bw - 10f);
            if (h > 0 && y + bh > h - 8f) y = Mathf.Max(8f, _pos.y - bh - 12f);
            _bubble.style.left = x;
            _bubble.style.top = y;
        }
    }
}
