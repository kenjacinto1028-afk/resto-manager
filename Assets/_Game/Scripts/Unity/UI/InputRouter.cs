using System.Collections.Generic;
using UnityEngine;

namespace Cafe.Unity
{
    /// <summary>
    /// Collects keyboard and mouse input from IMGUI events (Event.current), so the game works with
    /// ANY Unity input backend (old Input Manager, new Input System, or both). Never uses
    /// UnityEngine.Input. The HUD's OnGUI feeds every event in here; the camera reads the result.
    /// </summary>
    public static class InputRouter
    {
        private static readonly HashSet<KeyCode> Held = new HashSet<KeyCode>();

        /// <summary>Mouse wheel movement since the camera last looked (positive = scrolled down).</summary>
        public static float ScrollDelta;
        /// <summary>Where the mouse was at the last wheel movement (IMGUI pixels, top-left origin); zooming in goes there.</summary>
        public static Vector2 ScrollPointer;
        /// <summary>Right-button drag since the camera last looked, in screen pixels.</summary>
        public static Vector2 DragDelta;
        /// <summary>Step 6.15: middle-button drag (turns and tilts) since the camera last looked, in screen pixels.</summary>
        public static Vector2 TurnDelta;

        public static bool IsHeld(KeyCode key) { return Held.Contains(key); }

        /// <summary>Called for every IMGUI event.</summary>
        public static void Feed(Event e)
        {
            if (e == null) return;
            switch (e.type)
            {
                case EventType.KeyDown:
                    if (e.keyCode != KeyCode.None) Held.Add(e.keyCode);
                    break;
                case EventType.KeyUp:
                    if (e.keyCode != KeyCode.None) Held.Remove(e.keyCode);
                    break;
                case EventType.ScrollWheel:
                    ScrollDelta += e.delta.y;
                    ScrollPointer = e.mousePosition;
                    break;
                case EventType.MouseDrag:
                    if (e.button == 1) DragDelta += e.delta;
                    else if (e.button == 2) TurnDelta += e.delta;
                    break;
            }
        }

        /// <summary>Forget all held keys (for example when the window loses focus).</summary>
        public static void ReleaseAll() { Held.Clear(); }
    }
}
