using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// Reads the keyboard and mouse through IMGUI events (works with any Unity input setting) and passes them on:
    /// camera keys and wheel to <see cref="InputRouter"/>, shortcut keys to the game, and left clicks in the
    /// 3D world to the guest card. Mouse wheel and drags that happen over a window are left to the window
    /// (so scrolling a list does not zoom the camera), and keys are ignored while typing in a search box.
    /// </summary>
    public sealed class InputFeeder : MonoBehaviour
    {
        private GameRunner _runner;
        private StandView _stand;
        private DebugHud _legacy;

        public void Bind(GameRunner runner, StandView stand, DebugHud legacy)
        {
            _runner = runner;
            _stand = stand;
            _legacy = legacy;
        }

        private void OnGUI()
        {
            if (_runner == null || _runner.Sim == null) return;
            Event e = Event.current;
            if (e == null) return;
            UiRoot ui = UiRoot.Instance;
            bool newUi = ui != null && ui.Active;
            // Settings, Controls: the next key press is the new key
            if (KeyBinds.Waiting != null && (!newUi || !ui.Windows.AnyOpen)) KeyBinds.Waiting = null;
            if (KeyBinds.Capture(e)) { InputRouter.ReleaseAll(); UiRoot.MarkDirty(); return; }
            if (ui != null && (e.isMouse || e.type == EventType.Repaint)) { ui.MouseGui = e.mousePosition; ui.MouseKnown = true; }
            if (newUi && e.type == EventType.MouseDown) UI.Tooltip.OnClick();
            // step 10.1: in the start menu only the menu's own keys do anything (no camera, shortcuts or world clicks)
            if (_runner.InMenu)
            {
                if (newUi && e.type == EventType.KeyDown && !ui.TextFocused) ui.Menu.HandleKey(e);
                return;
            }
            // step 13.4: during the ending only its own keys do anything
            if (newUi && ui.Ending.On)
            {
                if (e.type == EventType.KeyDown) ui.Ending.HandleKey(e);
                return;
            }
            bool overUi = newUi && e.isMouse && ui.IsPointerOverUi(e.mousePosition);
            if (newUi && e.type == EventType.ScrollWheel && ui.IsPointerOverUi(e.mousePosition)) return;
            if (overUi && (e.type == EventType.MouseDrag || e.type == EventType.MouseDown)) return;

            bool typing = newUi && ui.TextFocused;
            if (typing && e.type == EventType.KeyDown) return;

            // step 3.1: the Shop takes its keys and clicks first
            if (newUi && ShopMode.Active && ShopMode.Instance.HandleEvent(e, overUi)) return;

            bool repeat = e.type == EventType.KeyDown && InputRouter.IsHeld(e.keyCode);   // a held key sends KeyDown again and again
            InputRouter.Feed(e);
            if (newUi && _runner.Sim.JumpInRunning && HandleRushKeys(e, ui, repeat)) return;   // step 11.1
            HandleKeys(e, ui, newUi);

            if (newUi && e.type == EventType.MouseDown && e.button == 0 && !PhotoMode.Active && !ShopMode.Active) ui.WorldClick(e.mousePosition);
        }

        /// <summary>Step 11.1: during a rush Space and 1 to 4 play the timing games and do nothing else.</summary>
        private bool HandleRushKeys(Event e, UiRoot ui, bool repeat)
        {
            if (e.type == EventType.MouseUp && e.button == 0) { ui.Rush.Release(); return false; }
            if (e.type != EventType.KeyDown && e.type != EventType.KeyUp) return false;
            bool down = e.type == EventType.KeyDown && !repeat, up = e.type == EventType.KeyUp;
            switch (e.keyCode == KeyCode.Space ? KeyCode.Space : KeyBinds.CanonGame(e.keyCode))
            {
                case KeyCode.Space: if (down) ui.Rush.Press(); else if (up) ui.Rush.Release(); break;
                case KeyCode.Alpha1: case KeyCode.Keypad1: if (down) ui.Rush.Pick(0); break;
                case KeyCode.Alpha2: case KeyCode.Keypad2: if (down) ui.Rush.Pick(1); break;
                case KeyCode.Alpha3: case KeyCode.Keypad3: if (down) ui.Rush.Pick(2); break;
                case KeyCode.Alpha4: case KeyCode.Keypad4: if (down) ui.Rush.Pick(3); break;
                case KeyCode.B: case KeyCode.P: break;   // no building or photos in the middle of a rush
                default: return false;
            }
            e.Use();
            return true;
        }

        private void HandleKeys(Event e, UiRoot ui, bool newUi)
        {
            if (e.type != EventType.KeyDown) return;
            if (PhotoMode.Active) { PhotoMode.Instance.HandleKey(e); return; }   // photo mode has its own keys
            KeyCode key = KeyBinds.CanonGame(e.keyCode);
            if (ShopMode.Active && (KeyBinds.Canon(e.keyCode, KeyAction.TurnFurniture) == KeyCode.T || key == KeyCode.P || key == KeyCode.Space)) return;   // the Shop owns these while it is open
            if (newUi && ui.Find.IsOpen && key != KeyCode.Escape) return;
            // step 11.1: a timing key pressed just after the rush ends must not pause the game or change the speed
            if (_runner.Sim != null && _runner.Sim.JumpInResultNow != null && (key == KeyCode.Space || e.keyCode == KeyCode.Space || (e.keyCode >= KeyCode.Alpha1 && e.keyCode <= KeyCode.Alpha5) || (e.keyCode >= KeyCode.Keypad1 && e.keyCode <= KeyCode.Keypad5))) { e.Use(); return; }
            switch (key)
            {
                case KeyCode.G:   // follow the person on the card, else Find anything
                    if (newUi && !ShopMode.Active) { if (ui.CardGuestId >= 0) ui.ToggleFollow(); else ui.Find.Open(); }
                    e.Use(); break;
                case KeyCode.J: if (newUi && _runner.Sim.JumpInOffered) ui.Rush.Start(); e.Use(); break;   // step 11.1: rush hour
                case KeyCode.B: if (newUi && ShopMode.Instance != null && ShopMode.Instance.CanEnter) ShopMode.Instance.Enter(); e.Use(); break;
                case KeyCode.C: if (newUi && !ShopMode.Active) { ui.Windows.Toggle(GameWindows.City); UiRoot.MarkDirty(); } e.Use(); break;   // step 3.2: the City window
                case KeyCode.T:   // step 4.1: the Truck window
                    if (newUi && !ShopMode.Active && _runner.Sim != null)
                    {
                        if (_runner.Sim.TruckUnlocked) { ui.Windows.Toggle(GameWindows.TruckWin); UiRoot.MarkDirty(); }
                        else _runner.AddToast("Truck: " + Simulation.TruckLockedText + ".");
                    }
                    e.Use(); break;
                case KeyCode.H: if (newUi && _runner.Sim != null && _runner.Sim.AtRestaurant) { HeatMapView.Toggle(); UiRoot.MarkDirty(); } e.Use(); break;   // step 3.3: the kitchen heat map (restaurant only)
                case KeyCode.P: if (newUi && PhotoMode.Instance != null && PhotoMode.Instance.CanEnter) { PhotoMode.Instance.Enter(); } e.Use(); break;
                case KeyCode.Alpha1: case KeyCode.Keypad1: _runner.SetSpeed(1); e.Use(); break;
                case KeyCode.Alpha2: case KeyCode.Keypad2: _runner.SetSpeed(2); e.Use(); break;
                case KeyCode.Alpha3: case KeyCode.Keypad3: _runner.SetSpeed(3); e.Use(); break;
                case KeyCode.Alpha4: case KeyCode.Keypad4: _runner.SetSpeed(4); e.Use(); break;
                case KeyCode.Alpha5: case KeyCode.Keypad5: _runner.SetSpeed(5); e.Use(); break;
                case KeyCode.Space: _runner.TogglePause(); e.Use(); break;
                case KeyCode.X: ViewToggles.ToggleRoof(); UiRoot.MarkDirty(); e.Use(); break;   // step 4.7c (the key is X since 6.15: R and F tilt)
                case KeyCode.V: ViewToggles.ToggleWalls(); UiRoot.MarkDirty(); e.Use(); break;   // step 4.7c: also in the Shop
                case KeyCode.M: if (AudioDirector.Instance != null) AudioDirector.Instance.ToggleMute(); e.Use(); break;
                case KeyCode.F12: if (ui != null) ui.ToggleLegacy(); e.Use(); break;
                case KeyCode.Escape:
                    if (newUi) ui.Escape();
                    else if (_legacy != null) _legacy.ClosePanel();
                    e.Use();
                    break;
                case KeyCode.Backspace:
                    if (newUi)
                    {
                        if (e.shift) ui.Windows.Forward();
                        else ui.Windows.Back();
                        UiRoot.MarkDirty();
                        e.Use();
                    }
                    break;
            }
        }
    }
}
