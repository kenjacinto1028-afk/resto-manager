using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    /// <summary>
    /// The game's window UI (step 0.4b), made with Unity's UI Toolkit entirely in code: no scene or UI
    /// files to set up. It creates its own panel, loads the stylesheet (Resources/UI/Cafe.uss), the
    /// font and icons, and builds these layers, bottom to top:
    ///   rain tint, world overlay (speech bubbles, name tags), top bar + dock, windows, side cards
    ///   (guest card, tutorial), toasts, pop-ups (manager moments, game over), tooltips.
    /// Windows and their tabs are listed in <see cref="GameWindows"/>. Input from the keyboard and the
    /// 3D world comes in through <see cref="InputFeeder"/>.
    ///
    /// If anything here fails to start, the old IMGUI panel (<see cref="DebugHud"/>) takes over so the
    /// game stays playable; F12 switches between the two at any time.
    /// </summary>
    public sealed class UiRoot : MonoBehaviour
    {
        public static UiRoot Instance { get; private set; }
        private static bool _dirty;

        /// <summary>Ask for an immediate refresh of everything on screen (called after every button click).</summary>
        public static void MarkDirty() { _dirty = true; }

        private GameRunner _runner;
        private StandView _stand;
        private DebugHud _legacy;
        private UIDocument _doc;
        private PanelSettings _settings;
        private VisualElement _root;
        private bool _built;
        private bool _failed;

        public VisualElement OverlayLayer { get; private set; }
        public VisualElement HudLayer { get; private set; }
        public VisualElement WindowLayer { get; private set; }
        public VisualElement CenterLayer { get; private set; }
        public VisualElement CardLayer { get; private set; }
        public VisualElement ToastLayer { get; private set; }
        public VisualElement ModalLayer { get; private set; }
        public VisualElement TooltipLayer { get; private set; }
        public VisualElement PhotoLayer { get; private set; }
        public VisualElement HeatLayer { get; private set; }    // step 3.3: the heat map legend
        public VisualElement BuildLayer { get; private set; }   // step 3.1
        public ShopPanel ShopUi { get; private set; }
        public PhotoBar Photo { get; private set; }
        public WindowManager Windows { get; private set; }
        public FindView Find { get; private set; }
        public RushView Rush { get; private set; }   // step 11.1
        public VisualElement MenuLayer { get; private set; }      // step 10.1: the start menu, under the windows
        public VisualElement CurtainLayer { get; private set; }   // step 10.1: over everything
        public MenuView Menu { get; private set; }
        public VisualElement EndingLayer { get; private set; }     // step 13.4: the ending, over the game's own layers
        public EndingView Ending { get; private set; }
        public GameRunner Runner { get { return _runner; } }
        public StandView Stand { get { return _stand; } }
        public Simulation Sim { get { return _runner != null ? _runner.Sim : null; } }

        /// <summary>True while the new UI is the one on screen (false when the old panel is used).</summary>
        public bool Active { get { return _built && !_failed && _root != null && _root.style.display != DisplayStyle.None; } }

        /// <summary>Last mouse position (IMGUI pixels, top-left origin), set by InputFeeder every event.</summary>
        public Vector2 MouseGui;
        public bool MouseKnown;

        /// <summary>The guest whose card is open (-1 = none).</summary>
        public int CardGuestId = -1;

        private HeatLegend _heatLegend;
        private HudView _hud;
        private FloatingView _floating;
        private WorldOverlay _overlay;
        private SaleFx _saleFx;   // floating money and celebrations
        private VisualElement _rainTint;
        private VisualElement _nightScrim;
        private DayPhase _lastPhase = DayPhase.Open;
        private int _lastGeneration = -1;

        public void Bind(GameRunner runner, StandView stand, DebugHud legacy)
        {
            _runner = runner;
            _stand = stand;
            _legacy = legacy;
        }

        private void Awake()
        {
            Instance = this;
        }

        /// <summary>
        /// Builds the UI on the first frame the game exists (GameRunner makes the game in its own Start, and
        /// Unity does not promise which Start runs first).
        /// </summary>
        private void TryBuild()
        {
            try
            {
                Build();
                _built = true;
                if (_legacy != null) _legacy.enabled = false;
            }
            catch (Exception ex)
            {
                _failed = true;
                Debug.LogError("[UI] The new window UI could not start, using the old panel instead. " + ex.Message);
                Debug.LogException(ex);
                if (_root != null) _root.style.display = DisplayStyle.None;
                if (_legacy != null) _legacy.enabled = true;
                if (_runner.InMenu) _runner.StartWithoutMenu();   // the old panel has no menu
            }
        }

        /// <summary>F12: switch between the new UI and the old IMGUI panel (a safety net while we test in Unity).</summary>
        public void ToggleLegacy()
        {
            if (_legacy == null) return;
            bool useLegacy = !_legacy.enabled;
            if (!_built || _failed) useLegacy = true;
            _legacy.enabled = useLegacy;
            if (_root != null) _root.style.display = useLegacy ? DisplayStyle.None : DisplayStyle.Flex;
            Tooltip.Hide();
        }

        /// <summary>Settings, Display: larger text draws the whole window design bigger.</summary>
        public void ApplyTextSize()
        {
            if (_settings == null) return;
            // the brand screen is laid out to fill the window, so it stays at the normal size
            float scale = Windows != null && Windows.AnyOpen && Windows.Look == "brand" ? 1f : Comfort.TextScale;
            Vector2Int size = new Vector2Int(Mathf.RoundToInt(1600f / scale), Mathf.RoundToInt(900f / scale));
            if (_settings.referenceResolution.x != size.x) _settings.referenceResolution = size;
            if (_root != null) _root.EnableInClassList("big-text", scale > 1f);   // the top bar drops its pictures to fit
        }

        // ------------------------------------------------------------------ building

        private void Build()
        {
            _settings = ScriptableObject.CreateInstance<PanelSettings>();
            _settings.name = "CafePanelSettings";
            _settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            ApplyTextSize();
            _settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            _settings.match = 0.5f;
            _settings.sortingOrder = 10;
            ThemeStyleSheet theme = Resources.Load<ThemeStyleSheet>("UI/CafeTheme");
            if (theme != null) _settings.themeStyleSheet = theme;
            else Debug.LogWarning("[UI] Resources/UI/CafeTheme.tss missing; default controls may look plain.");

            // the document goes on its own object that starts switched off, so the panel is set before it wakes up
            GameObject go = new GameObject("WindowUI");
            go.transform.SetParent(transform, false);
            go.SetActive(false);
            _doc = go.AddComponent<UIDocument>();
            _doc.panelSettings = _settings;
            go.SetActive(true);

            VisualElement docRoot = _doc.rootVisualElement;
            if (docRoot == null) throw new InvalidOperationException("UIDocument has no root element.");
            docRoot.pickingMode = PickingMode.Ignore;

            _root = new VisualElement();
            _root.name = "cafe-root";
            _root.AddToClassList("cafe-root");
            _root.AddToClassList("layer");
            _root.pickingMode = PickingMode.Ignore;
            _root.style.position = Position.Absolute;
            _root.style.left = 0; _root.style.top = 0; _root.style.right = 0; _root.style.bottom = 0;
            StyleSheet sheet = Resources.Load<StyleSheet>("UI/Cafe");
            if (sheet != null) _root.styleSheets.Add(sheet);
            else Debug.LogWarning("[UI] Resources/UI/Cafe.uss missing; the UI will look unstyled.");
            Ui.UseRegularFont(_root);
            docRoot.Add(_root);

            _rainTint = Layer("rain-tint");
            OverlayLayer = Layer("overlay");
            HudLayer = Layer("hud");
            _nightScrim = Layer("night-scrim");
            _nightScrim.style.display = DisplayStyle.None;
            MenuLayer = Layer("menu-layer");
            MenuLayer.style.display = DisplayStyle.None;
            WindowLayer = Layer("windows");
            CenterLayer = Layer("center-layer");
            CenterLayer.RemoveFromClassList("layer");
            CardLayer = Layer("cards");
            ToastLayer = Layer("toasts");
            ToastLayer.RemoveFromClassList("layer");
            ModalLayer = Layer("modals");
            VisualElement celebrate = Layer("celebrate");   // confetti and banners, over the windows
            PhotoLayer = Layer("photo-layer");   // step 1.4: the only UI left in photo mode
            PhotoLayer.style.display = DisplayStyle.None;
            BuildLayer = Layer("build-layer");   // step 3.1: the catalogue, only while building
            BuildLayer.style.display = DisplayStyle.None;
            HeatLayer = Layer("heat-layer");     // step 3.3: stays on in the Shop and in play
            TooltipLayer = Layer("tooltips");
            Tooltip.Init(TooltipLayer);
            EndingLayer = Layer("ending-layer");
            EndingLayer.style.display = DisplayStyle.None;
            CurtainLayer = Layer("curtain");

            Windows = new WindowManager(WindowLayer, CenterLayer, _runner, this);
            GameWindows.Register(Windows, this);
            Windows.Changed += () => { if (_hud != null) _hud.Refresh(); };

            _overlay = new WorldOverlay(this, OverlayLayer);
            _saleFx = new SaleFx(this, OverlayLayer, celebrate);
            Find = new FindView(this, ModalLayer);
            _hud = new HudView(this, HudLayer);
            _floating = new FloatingView(this, CardLayer, ToastLayer, ModalLayer);
            Rush = new RushView(this, CardLayer);
            Photo = new PhotoBar(this, PhotoLayer);
            ShopUi = new ShopPanel(this, BuildLayer);
            _heatLegend = new HeatLegend(this, HeatLayer);
            Menu = new MenuView(this, MenuLayer, CurtainLayer);
            Ending = new EndingView(this, EndingLayer);
        }

        /// <summary>Photo mode on: hide every layer but the photo bar. Off: show them again.</summary>
        public void SetPhotoUi(bool on)
        {
            Ui.Show(OverlayLayer, !on);
            Ui.Show(HudLayer, !on);
            Ui.Show(WindowLayer, !on);
            Ui.Show(CenterLayer, !on);
            Ui.Show(CardLayer, !on);
            Ui.Show(ToastLayer, !on);
            Ui.Show(ModalLayer, !on);
            Ui.Show(PhotoLayer, on);
            Ui.Show(HeatLayer, !on);
            Tooltip.Hide();
        }

        /// <summary>Step 10.1. The start menu on: only the menu, windows and toasts. Off: the game's layers again.</summary>
        public void SetMenuUi(bool on)
        {
            Ui.Show(OverlayLayer, !on);
            Ui.Show(HudLayer, !on);
            Ui.Show(CardLayer, !on);
            Ui.Show(ModalLayer, !on);
            Ui.Show(HeatLayer, !on);
            Ui.Show(MenuLayer, on);
            if (on)
            {
                Ui.Show(PhotoLayer, false);
                Ui.Show(BuildLayer, false);
                Ui.Show(_nightScrim, false);
                ToastLayer.EnableInClassList("toasts-night", false);
                ToastLayer.EnableInClassList("toasts-window", false);
                ToastLayer.EnableInClassList("toasts-detail", false);
                ToastLayer.EnableInClassList("toasts-brand", false);
                _rainTint.style.backgroundColor = Color.clear;
            }
            Tooltip.Hide();
        }

        /// <summary>Step 13.4. The ending on: only the ending. Off: the game's layers again.</summary>
        public void SetEndingUi(bool on)
        {
            Ui.Show(OverlayLayer, !on);
            Ui.Show(HudLayer, !on);
            Ui.Show(WindowLayer, !on);
            Ui.Show(CenterLayer, !on);
            Ui.Show(CardLayer, !on);
            Ui.Show(ToastLayer, !on);
            Ui.Show(ModalLayer, !on);
            Ui.Show(HeatLayer, !on);
            Ui.Show(EndingLayer, on);
            if (on) Ui.Show(_nightScrim, false);
            Tooltip.Hide();
        }

        /// <summary>The Shop on: the working-day UI steps aside and the Shop list shows. Off: back again.</summary>
        public void SetShopUi(bool on)
        {
            Ui.Show(OverlayLayer, !on);
            Ui.Show(HudLayer, !on);
            Ui.Show(WindowLayer, !on);
            Ui.Show(CenterLayer, !on);
            Ui.Show(CardLayer, !on);
            Ui.Show(ModalLayer, !on);
            Ui.Show(BuildLayer, on);
            Tooltip.Hide();
        }

        private VisualElement Layer(string cls)
        {
            VisualElement e = new VisualElement();
            e.name = cls;
            e.AddToClassList("layer");
            e.AddToClassList(cls);
            e.pickingMode = PickingMode.Ignore;
            _root.Add(e);
            return e;
        }

        // ------------------------------------------------------------------ every frame

        private void Update()
        {
            if (_failed || _runner == null || Sim == null) return;
            if (!_built) { TryBuild(); if (!_built) return; }
            if (_root.style.display == DisplayStyle.None) { StopFollow(); return; }
            Simulation sim = Sim;

            if (_lastGeneration != _runner.Generation)
            {
                // a different game was loaded or started
                _lastGeneration = _runner.Generation;
                if (!(_runner.InMenu && Menu.On))   // step 10.1: a new show behind the menu leaves the open window alone
                {
                    _menuPaused = false;
                    CardGuestId = -1;
                    StopFollow();   // step 6.11
                    Windows.ForceClose();
                    Windows.ClearHistory();
                    _lastPhase = (DayPhase)(-1);
                }
            }

            // step 10.1: the start menu has no end of day, goals, follow or HUD
            Menu.TickCurtain();
            if (_runner.InMenu)
            {
                if (!Menu.On) Menu.Open();
                Menu.Tick();
                _saleFx.Clear();
                bool refresh = _dirty;
                _dirty = false;
                Windows.Tick(refresh);
                _floating.TickToasts();
                TickTooltip();
                return;
            }
            if (Menu.On) Menu.Shut();

            // step 13.4: the ending comes before the day report and has the screen to itself
            if (Ending.Tick()) { _dirty = false; StopFollow(); return; }

            // midnight: the end-of-day window opens by itself and stays until "Open tomorrow"
            if (sim.Phase != _lastPhase)
            {
                DayPhase was = _lastPhase;
                _lastPhase = sim.Phase;
                if (sim.Phase == DayPhase.Midnight)
                {
                    CardGuestId = -1;
                    Windows.ForceClose();
                    Windows.ClearHistory();
                    Windows.Open(GameWindows.EndOfDay, GameWindows.TabReport);
                }
                else if (was == DayPhase.Midnight || sim.Phase == DayPhase.GameOver)
                {
                    Windows.ForceClose();
                    Windows.ClearHistory();
                }
            }
            // step 5.1: the City window can be opened from the day report; closing it at midnight brings the report back
            if (sim.Phase == DayPhase.Midnight && !Windows.AnyOpen && !ShopMode.Active && !PhotoMode.Active) Windows.Open(GameWindows.EndOfDay);
            if (_runner.GoalsRequested)
            {
                _runner.GoalsRequested = false;   // the tutorial just finished: show the goals (RULES §16)
                Windows.Open(GameWindows.Goals, "chapters");
            }

            TickMenuPause();

            TickFollow();   // step 6.11: before the card, so a goodbye is said before the card closes

            bool now = _dirty;
            _dirty = false;
            Windows.Tick(now);
            GameWindows.TickBrand(this);
            if (now) NeedsYou.Invalidate();
            Find.Tick();
            _hud.Tick(now);
            _floating.Tick(now);
            Rush.Tick();
            if (PhotoMode.Active) Photo.Tick();
            if (ShopMode.Active) ShopUi.Tick();
            _heatLegend.Tick();
            TickTooltip();

            Ui.Show(_nightScrim, sim.Phase == DayPhase.Midnight && !ShopMode.Active);   // step 5.4: not dimmed while you build
            ToastLayer.EnableInClassList("toasts-night", sim.Phase == DayPhase.Midnight);   // play test 1
            // messages go beside a docked window (and its detail card), never over them
            bool docked = sim.Phase != DayPhase.Midnight && Windows.AnyOpen && !Windows.Def(Windows.OpenId).Centered;
            bool brand = docked && Windows.Look == "brand";   // step 6.10: two wide cards, so notices go over the picture
            ToastLayer.EnableInClassList("toasts-window", docked && !brand && !Windows.DetailOpen);
            ToastLayer.EnableInClassList("toasts-detail", docked && !brand && Windows.DetailOpen);
            ToastLayer.EnableInClassList("toasts-brand", brand);
            ApplyTextSize();
            ToastLayer.EnableInClassList("toasts-rush", sim.JumpInRunning && !docked);   // step 11.1: above the rush panel
            double k = sim.Weather.Intensity;
            _rainTint.style.backgroundColor = new Color(0.35f, 0.42f, 0.52f, k < 0.02 ? 0f : 0.16f * (float)k);
        }

        private void TickTooltip()
        {
            if (_root.panel != null) Tooltip.Tick(_root.panel, RuntimePanelUtils.ScreenToPanel(_root.panel, MouseGui), MouseKnown);
        }

        private void LateUpdate()
        {
            if (!_built || _failed || Sim == null || _runner.InMenu || Ending.On || _root.style.display == DisplayStyle.None) return;
            _overlay.Tick();   // after the cameras and people have moved this frame
            _saleFx.Tick();
        }

        // ------------------------------------------------------------------ input helpers (used by InputFeeder)

        /// <summary>Is this IMGUI mouse position (pixels, top-left origin) over a part of the UI you can click?</summary>
        public bool IsPointerOverUi(Vector2 guiPos)
        {
            if (!Active || _root.panel == null) return false;
            Vector2 p = RuntimePanelUtils.ScreenToPanel(_root.panel, guiPos);
            VisualElement hit = _root.panel.Pick(p);
            return hit != null && hit != _root && hit.pickingMode == PickingMode.Position && IsOurs(hit);
        }

        private bool IsOurs(VisualElement e)
        {
            for (VisualElement x = e; x != null; x = x.parent) if (x == _root) return true;
            return false;
        }

        /// <summary>True while the player is typing in a text box (keys then go to the box, not the game).</summary>
        public bool TextFocused
        {
            get
            {
                if (!Active || _root.panel == null || _root.panel.focusController == null) return false;
                Focusable f = _root.panel.focusController.focusedElement;
                VisualElement v = f as VisualElement;
                for (; v != null; v = v.parent) if (v is TextField) return true;
                return false;
            }
        }

        /// <summary>Step 5.4b: leave the text box (a name that waits for Enter is kept), so keys go to the game again.</summary>
        public void DropTextFocus()
        {
            if (TextFocused) _root.panel.focusController.focusedElement.Blur();
        }

        /// <summary>Esc: close Find anything, then the guest card, then the open window, else open the pause menu.</summary>
        public void Escape()
        {
            Tooltip.Hide();
            if (Find.IsOpen) { Find.Close(); return; }
            if (Find.JustClosed) return;   // the same key press, already used by the search box
            if (CardGuestId >= 0) { CardGuestId = -1; return; }
            if (Windows.AnyOpen) { if (Windows.OpenIsClosable) Windows.Close(); return; }
            if (Sim.Phase == DayPhase.Open && !Sim.Asking) { Windows.Open(GameWindows.Game); MarkDirty(); }
        }

        // ------------------------------------------------------------------ the pause menu

        private bool _menuPaused, _pausedBefore;
        private int _speedBefore;

        /// <summary>The pause menu (and the new game screens opened from it) stops the game until it closes.</summary>
        private void TickMenuPause()
        {
            if (Sim.Phase != DayPhase.Open) { _menuPaused = false; return; }
            string open = Windows.OpenId;
            if (!_menuPaused)
            {
                if (open != GameWindows.Game) return;
                _menuPaused = true;
                _pausedBefore = _runner.Paused;
                _speedBefore = _runner.SpeedIndex;
                _runner.Paused = true;
            }
            else if (open != GameWindows.Game && open != GameWindows.NewGame && open != GameWindows.SandboxSetup && open != GameWindows.ChallengesWin
                     && !ShopMode.Active && !PhotoMode.Active)   // they pause too; wait until they give it back
            {
                _menuPaused = false;
                // leave it alone if the player changed the speed meanwhile
                if (_runner.Paused && _runner.SpeedIndex == _speedBefore) _runner.Paused = _pausedBefore;
            }
        }

        // ------------------------------------------------------------------ follow a guest (step 6.11)

        private IsoCameraRig _rig;
        private Guest _followed;

        internal IsoCameraRig Rig
        {
            get
            {
                if (_rig == null && Camera.main != null) _rig = Camera.main.GetComponent<IsoCameraRig>();
                return _rig;
            }
        }

        public bool Following { get { return _followed != null && Rig != null && Rig.Following; } }

        /// <summary>The G key and the card button: follow the person on the card, or stop.</summary>
        public void ToggleFollow()
        {
            if (CardGuestId < 0) return;
            if (Following) StopFollow(); else Follow(CardGuestId);
            MarkDirty();
        }

        private void Follow(int guestId)
        {
            StopFollow();
            Guest g = FindGuest(guestId);
            if (g == null || Rig == null) return;
            _followed = g;
            Rig.Follow(() => Where(g));
        }

        private void StopFollow()
        {
            if (_followed == null) return;
            _followed = null;
            if (Rig != null) Rig.StopFollow();
        }

        private Guest FindGuest(int guestId)
        {
            IReadOnlyList<Guest> list = Sim.Guests;
            for (int i = 0; i < list.Count; i++) if (list[i].Id == guestId) return list[i];
            return null;
        }

        /// <summary>Where they are drawn (else where the game has them), or null once they are gone.</summary>
        private Vector3? Where(Guest g)
        {
            if (FindGuest(g.Id) != g) return null;
            Vector3 p;
            if (GuestView.Instance != null && GuestView.Instance.TryGetPosition(g.Id, out p)) return p;
            return new Vector3((float)g.Pos.X, 0f, (float)g.Pos.Z);
        }

        private void TickFollow()
        {
            if (_followed == null) return;
            // the player panned, photo mode or the truck took the camera; or the day is over
            if (!Following || Sim.Phase != DayPhase.Open) { StopFollow(); return; }
            if (CardGuestId != _followed.Id)
            {
                // another person was clicked: follow them instead. The card was closed: stop.
                if (CardGuestId >= 0) Follow(CardGuestId); else StopFollow();
                return;
            }
            if (FindGuest(_followed.Id) != _followed)
            {
                _runner.AddToast(Simulation.GoneText(_followed));
                StopFollow();
                CardGuestId = -1;
            }
        }

        /// <summary>A left click in the 3D world: open the card of the guest nearest the click (within ~40 px).</summary>
        private float _streetToast;

        public void WorldClick(Vector2 guiPos)
        {
            Simulation sim = Sim;
            if (sim == null || sim.Phase != DayPhase.Open || sim.Asking) return;
            int id = WorldOverlay.PickGuest(sim, guiPos);
            if (id >= 0) { CardGuestId = id; MarkDirty(); return; }
            string street = StreetPeople.Instance != null ? StreetPeople.Instance.At(guiPos) : null;
            if (street == null || Time.unscaledTime < _streetToast) return;
            _streetToast = Time.unscaledTime + 4f;
            _runner.AddToast(street + " Your guests are the people who walk past the stand or wait in line.");
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (Menu != null) Menu.Destroy();
            if (_settings != null) Destroy(_settings);
        }
    }
}
