using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    /// <summary>
    /// Step 10.1: the start menu over the show restaurant (docs/specs/10.1-start-menu.md): logo, buttons, the camera moves and
    /// the curtain between them. <see cref="UiRoot"/> ticks it; keys come from <see cref="InputFeeder"/>.
    /// </summary>
    public sealed class MenuView
    {
        private const string LogoPath = "UI/Logo/logo";
        private const float OpenSeconds = 1.2f, LeaveSeconds = 0.8f, PanelFadeSeconds = 0.25f, HoldSeconds = 0.15f;
        private const float MaxStep = 0.05f;   // a long frame (building the show) does not skip a fade
        private const int ShadeWidth = 256;

        private sealed class Item
        {
            public Button Button;
            public Action Go;
        }

        private readonly UiRoot _ui;
        private readonly VisualElement _layer, _curtain;
        private readonly MenuCamera _camera = new MenuCamera();
        private readonly List<Item> _items = new List<Item>();
        private VisualElement _panel, _column;
        private Texture2D _shade;
        private IsoCameraRig _rig;
        private int _on;
        private int _savesSeen;
        private float _panelAlpha = 1f;
        private float _hold;
        private float _curtainAlpha;
        private float _fadeSeconds = OpenSeconds;
        private float _windowAt = -1f;
        private bool _hadWindow;

        /// <summary>True while the menu is the screen being shown.</summary>
        public bool On { get; private set; }

        public MenuView(UiRoot ui, VisualElement layer, VisualElement curtain)
        {
            _ui = ui;
            _layer = layer;
            _curtain = curtain;
            SetCurtain(0f);
        }

        private IsoCameraRig Rig
        {
            get
            {
                if (_rig == null && Camera.main != null) _rig = Camera.main.GetComponent<IsoCameraRig>();
                return _rig;
            }
        }

        public void Open()
        {
            On = true;
            _ui.Find.Close();
            _ui.CardGuestId = -1;
            _ui.SetMenuUi(true);
            Build();
            _camera.Restart();
            _hold = 0f;
            _panelAlpha = 1f;
            _fadeSeconds = OpenSeconds;
            _curtain.BringToFront();   // over everything, buttons too
            SetCurtain(1f);
            if (Rig != null) Rig.BeginCinema();
            _camera.Apply(Rig);
        }

        public void Shut()
        {
            On = false;
            _layer.Clear();
            _items.Clear();
            _ui.SetMenuUi(false);
            if (Rig != null) Rig.EndCinema();
            _fadeSeconds = LeaveSeconds;
            _curtain.BringToFront();   // over everything, buttons too
            SetCurtain(1f);
        }

        /// <summary>Every frame, in the menu or not: the curtain also opens onto the game.</summary>
        public void TickCurtain()
        {
            bool closed = On && (_camera.Closing || _hold > 0f);
            if (!closed && _curtainAlpha <= 0f)
            {
                // between two views only the picture dips to dark, the menu and its windows stay bright
                if (On && _curtain.parent.IndexOf(_curtain) > _curtain.parent.IndexOf(_layer)) _curtain.PlaceBehind(_layer);
                _fadeSeconds = MenuCamera.CurtainLead;
                return;
            }
            float dt = Mathf.Min(Time.unscaledDeltaTime, MaxStep);
            SetCurtain(Mathf.MoveTowards(_curtainAlpha, closed ? 1f : 0f, dt / _fadeSeconds));
        }

        private void SetCurtain(float alpha)
        {
            _curtainAlpha = alpha;
            _curtain.style.opacity = alpha;
            Ui.Show(_curtain, alpha > 0f);
        }

        /// <summary>Only while the game is in the menu.</summary>
        public void Tick()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, MaxStep);
            bool window = _ui.Windows.AnyOpen;
            if (window) { _windowAt = Time.unscaledTime; _hadWindow = true; }
            else if (_hadWindow) { _hadWindow = false; _ui.Windows.ClearHistory(); }   // the back arrow never leads to the last visit
            _panelAlpha = Mathf.MoveTowards(_panelAlpha, window ? 0f : 1f, dt / PanelFadeSeconds);
            _panel.style.opacity = _panelAlpha;
            _panel.style.visibility = _panelAlpha > 0.01f ? Visibility.Visible : Visibility.Hidden;

            if (_savesSeen != GameWindows.SavesVersion) BuildButtons(false);   // a save was deleted

            GameRunner runner = _ui.Runner;
            if (_hold > 0f) _hold -= dt;
            else
            {
                bool done = MenuShow.Done(runner.Sim);
                if (done) _camera.CutShort();
                _camera.Step(dt);
                if (_camera.Over && _curtainAlpha >= 1f)   // only cut behind a closed curtain
                {
                    if (done) { runner.RestartShow(); _camera.Restart(); }   // else the views go round while the evening falls
                    else _camera.Next();
                    _hold = HoldSeconds;
                }
            }
            _camera.Apply(Rig);
        }

        /// <summary>The menu's keys. Everything else does nothing here.</summary>
        public void HandleKey(Event e)
        {
            if (!On) return;
            switch (KeyBinds.Canon(e.keyCode, KeyAction.Mute))
            {
                case KeyCode.Escape:
                    Tooltip.Hide();
                    if (_ui.Windows.AnyOpen && _ui.Windows.OpenIsClosable) { _ui.Windows.Close(); UiRoot.MarkDirty(); }
                    break;
                case KeyCode.M: if (AudioDirector.Instance != null) AudioDirector.Instance.ToggleMute(); break;
                case KeyCode.UpArrow: case KeyCode.W: if (!_ui.Windows.AnyOpen) Select(_on - 1); break;
                case KeyCode.DownArrow: case KeyCode.S: if (!_ui.Windows.AnyOpen) Select(_on + 1); break;
                case KeyCode.Return: case KeyCode.KeypadEnter: case KeyCode.Space: Press(); break;
                default: return;
            }
            e.Use();
        }

        private void Press()
        {
            // not the same key press that just closed a window
            if (_ui.Windows.AnyOpen || Time.unscaledTime - _windowAt < 0.1f || _on < 0 || _on >= _items.Count) return;
            Ui.Click();
            _items[_on].Go();
            UiRoot.MarkDirty();
        }

        private void Select(int i)
        {
            if (_items.Count == 0) return;
            _on = (i + _items.Count) % _items.Count;
            for (int k = 0; k < _items.Count; k++) _items[k].Button.EnableInClassList("hi", k == _on);
        }

        // ------------------------------------------------------------------ building

        private void Build()
        {
            _layer.Clear();

            VisualElement shade = Ui.El("menu-shade");
            shade.pickingMode = PickingMode.Ignore;
            shade.style.backgroundImage = new StyleBackground(Shade());
            _layer.Add(shade);

            _panel = Ui.Col("menu-panel");
            _panel.pickingMode = PickingMode.Ignore;
            _layer.Add(_panel);

            VisualElement logo;
            Texture2D picture = Ui.PictureTexture(LogoPath);
            if (picture != null)
            {
                logo = Ui.El("menu-logo");
                logo.style.backgroundImage = new StyleBackground(picture);
            }
            else logo = Ui.TitleText("Isometric Cafe", "menu-logo", "menu-title");
            logo.pickingMode = PickingMode.Ignore;
            _panel.Add(logo);
            logo.schedule.Execute(() => logo.AddToClassList("in")).StartingIn(250);

            _column = Ui.Col("menu-column");
            _column.pickingMode = PickingMode.Ignore;
            _panel.Add(_column);
            _on = 0;
            BuildButtons(true);
        }

        /// <summary>The column is made when the menu opens and again after a save is deleted.</summary>
        private void BuildButtons(bool slideIn)
        {
            _savesSeen = GameWindows.SavesVersion;
            _column.Clear();
            _items.Clear();
            GameRunner runner = _ui.Runner;
            SlotInfo last = runner.ContinueInfo();
            if (last != null) Add("Continue", ContinueText(last), "play", true, () => { if (!runner.Continue()) runner.AddToast("Could not load: " + runner.Saves.LastError); }, slideIn);
            Add("New game", null, "plus", last == null, () => _ui.Windows.Open(GameWindows.NewGame), slideIn);
            if (runner.Saves.ListAll().Count > 0) Add("Load game", null, "book", false, () => _ui.Windows.Open(GameWindows.LoadGame), slideIn);
            Add("Settings", null, "gear", false, () => _ui.Windows.Open(GameWindows.SettingsWin), slideIn);
            Add("Credits", null, "heart", false, () => _ui.Windows.Open(GameWindows.CreditsWin), slideIn);
            Add("Exit", null, "close", false, GameRunner.Quit, slideIn);
            Select(Mathf.Min(_on, _items.Count - 1));
        }

        private static string ContinueText(SlotInfo s)
        {
            string cash = s.Unlimited ? "Unlimited" : Ui.Money(s.Cash).Replace(".00", "");
            return (s.BrandName.Length > 0 ? s.BrandName + " \u00b7 " : "") + "Day " + s.Day + " \u00b7 " + cash + " \u00b7 " + Modes.Name(s.Mode);
        }

        private void Add(string title, string sub, string icon, bool tomato, Action go, bool slideIn)
        {
            VisualElement slot = Ui.El("menu-slot");   // slides in; the button inside moves when highlighted
            slot.pickingMode = PickingMode.Ignore;
            Button b = Ui.Btn(null, go, tomato ? "primary" : "", icon);
            b.AddToClassList("menu-btn");
            b.focusable = false;   // Enter and Space come through HandleKey, not twice
            VisualElement words = Ui.Col("menu-words");
            words.pickingMode = PickingMode.Ignore;
            Label name = Ui.Title(new Label(title));   // no "t" class: it takes the button's colour
            name.AddToClassList("menu-btn-title");
            name.pickingMode = PickingMode.Ignore;
            words.Add(name);
            if (sub != null)
            {
                Label small = new Label(sub);
                small.AddToClassList("menu-btn-sub");
                small.pickingMode = PickingMode.Ignore;
                words.Add(small);
            }
            b.Add(words);
            int index = _items.Count;
            b.RegisterCallback<PointerEnterEvent>(ev => Select(index));
            slot.Add(b);
            _column.Add(slot);
            _items.Add(new Item { Button = b, Go = go });
            if (slideIn) slot.schedule.Execute(() => slot.AddToClassList("in")).StartingIn(450 + 60 * index);
            else slot.AddToClassList("in");
        }

        /// <summary>The soft dark-to-clear gradient behind the menu (USS has none).</summary>
        private Texture2D Shade()
        {
            if (_shade != null) return _shade;
            _shade = new Texture2D(ShadeWidth, 1, TextureFormat.RGBA32, false);
            _shade.wrapMode = TextureWrapMode.Clamp;
            Color32[] pixels = new Color32[ShadeWidth];
            for (int i = 0; i < ShadeWidth; i++)
            {
                float a = 0.78f * (1f - i / (ShadeWidth - 1f));
                pixels[i] = new Color32(0x24, 0x15, 0x0F, (byte)Mathf.RoundToInt(a * 255f));
            }
            _shade.SetPixels32(pixels);
            _shade.Apply();
            return _shade;
        }

        public void Destroy()
        {
            if (_shade != null) UnityEngine.Object.Destroy(_shade);
            _shade = null;
        }
    }
}
