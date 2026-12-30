using System;
using System.Collections.Generic;
using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// The Shop at the stand (step 3.1, spec docs/specs/3.1-build-mode.md section 8). B or the Shop button: the game pauses,
    /// a soft grid shows over the patio and the Shop opens along the bottom. Pick a card and a ghost follows the mouse
    /// (green when it fits, red with the reason when not); click to place, T turns, right-click or Esc lets go. Click a placed
    /// item for its bar: Move, Turn, Colour, Sell. Ctrl+Z / Ctrl+Y undo and redo. This script only asks the game
    /// (<see cref="Simulation"/>) to do things and draws; every rule and every refusal text lives in Core.
    /// Step 5.4: in your own building it also opens at midnight, and the Build tab's floor tools drag a rectangle of floor.
    /// Step 5.4b: the wall tools drag along the grid lines (a door or window is one click), and room names lie on the floor.
    /// Step 6.12: several items can be selected (Shift+click, "Select several" or a box on the ground) and moved, copied or sold
    /// together; a saved layout is shown as ghosts before it is used.
    /// </summary>
    public sealed class ShopMode : MonoBehaviour
    {
        public static ShopMode Instance { get; private set; }
        public static bool Active { get { return Instance != null && Instance._active; } }

        private const string GhostOkHex = "#9ee6a8";
        private const string GhostBadHex = "#f4938c";

        private GameRunner _runner;
        private FurnitureView _furniture;
        private bool _active;
        private bool _prevPaused;
        private int _prevSpeed;
        private int _generation = -1;

        // what the player is holding
        private FurnitureDef _holdDef;      // a card was picked (placing) or an item is being moved
        private int _holdColour;
        private int _holdRot;
        private int _movingUid;             // 0 when placing something new
        private readonly List<int> _selected = new List<int>();   // the items with the bar open (step 6.12: one or several)
        private Transform _ghost;
        private bool _ghostOk;
        private int _ghostKey = int.MinValue;
        private Vector2 _rightDownAt;
        private bool _rightDown;

        // the grid
        private Transform _gridRoot;
        private string _gridAreaId = "";
        private FloorPlan _gridPlan;   // step 5.4: the floor the grid was drawn for

        // step 5.4: the floor tools
        private FloorTool? _tool;
        private bool _dragging;
        private Vec2 _dragFrom;
        private string _previewKey = "";
        private Transform _previewRoot, _lotRoot;
        private readonly List<Renderer> _previewCells = new List<Renderer>();

        // step 6.12: a held group, the selection box and the layout being previewed
        private List<int> _groupUids;
        private bool _groupCopy;
        private Vec2 _groupAnchor;
        private readonly List<Transform> _groupGhosts = new List<Transform>();
        private string _groupReason, _groupKey = "";
        private bool _boxDragging, _boxAdd;
        private int _boxHit;
        private Vec2 _boxFrom;
        private int _planIndex = -1;
        private int _planStamp;
        private readonly List<Transform> _planGhosts = new List<Transform>();

        // step 5.4b: the wall tools and the room names
        private WallTool? _wallTool;
        private Transform _namesRoot;
        private FloorPlan _namesPlan;

        /// <summary>The floor tool in hand, or null.</summary>
        public FloorTool? Tool { get { return _tool; } }
        /// <summary>What the drag (or the cell under the mouse) would do, or null while nothing is shown.</summary>
        public FloorPreview Preview { get; private set; }
        /// <summary>Step 5.4b: the wall tool in hand, or null (never together with a floor tool).</summary>
        public WallTool? WallToolInHand { get { return _wallTool; } }
        /// <summary>What the wall tool would do here, or null while nothing is shown.</summary>
        public WallPreview WallsPreview { get; private set; }
        public bool HasTool { get { return _tool != null || _wallTool != null; } }
        /// <summary>Set by the panel while the Build tab is open: the room names show.</summary>
        public bool BuildOpen;

        // what the panel shows
        public string Hint { get; private set; }
        public bool HintBad { get; private set; }
        public Vec2 CursorWorld { get; private set; }
        private Ray _ray;   // step 6.15: from the camera through the pointer
        public bool CursorOnGround { get; private set; }

        public FurnitureDef HoldDef { get { return _holdDef; } }
        public bool Holding { get { return _holdDef != null || _groupUids != null; } }
        public bool HoldingGroup { get { return _groupUids != null; } }
        public bool Moving { get { return _movingUid != 0; } }
        /// <summary>The one selected item, or 0 when none or several are selected.</summary>
        public int SelectedUid { get { return _selected.Count == 1 ? _selected[0] : 0; } }
        /// <summary>Step 6.12: everything selected.</summary>
        public IList<int> Selected { get { return _selected; } }
        /// <summary>Step 6.12: the "Select several" switch: a click adds or takes away, without Shift.</summary>
        public bool Several;
        /// <summary>Step 6.18: an equipment card was picked and waits for "Confirm purchase" (equipment cannot be undone).</summary>
        public string PickedUpgrade;
        /// <summary>Step 6.18: you tried to leave with something pending: the bar is highlighted.</summary>
        public bool PendingWarn;
        /// <summary>Step 6.12: the layout shown as ghosts (its index), or -1.</summary>
        public int PlanIndex { get { return _planIndex; } }
        public LayoutPlan Plan { get; private set; }
        public bool GhostOk { get { return _ghostOk; } }

        public void Bind(GameRunner runner, FurnitureView furniture)
        {
            _runner = runner;
            _furniture = furniture;
        }

        private void Awake() { Instance = this; }
        private void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>The dock button and the B key.</summary>
        public bool CanEnter
        {
            get
            {
                Simulation sim = _runner != null ? _runner.Sim : null;
                UiRoot ui = UiRoot.Instance;
                return sim != null && ui != null && ui.Active && !_active && !PhotoMode.Active && sim.ShopBlockReason() == null;
            }
        }

        public void Toggle()
        {
            if (_active) TryExit(); else Enter();
        }

        public void Enter()
        {
            if (!CanEnter) return;
            UiRoot ui = UiRoot.Instance;
            Simulation sim = _runner.Sim;
            if (!sim.EnterShop()) return;
            _prevPaused = _runner.Paused;
            _prevSpeed = _runner.SpeedIndex;
            _runner.Paused = true;
            ui.Windows.ForceClose();
            ui.CardGuestId = -1;
            _active = true;
            _holdDef = null; _movingUid = 0; _groupUids = null; _selected.Clear();
            _tool = null; _wallTool = null; _dragging = false; _boxDragging = false; Several = false;
            PickedUpgrade = null; PendingWarn = false;
            BuildGrid();
            _gridRoot.gameObject.SetActive(true);
            ui.SetShopUi(true);
            SetHint(IdleHint(), false);
        }

        /// <summary>Step 5.4: "Change the building": the Shop, open on its Build tab.</summary>
        public void EnterBuild()
        {
            if (!_active) Enter();
            UiRoot ui = UiRoot.Instance;
            if (_active && ui != null && ui.ShopUi != null) ui.ShopUi.ShowBuildTab();
        }

        private string IdleHint()
        {
            Simulation sim = _runner != null ? _runner.Sim : null;
            return sim != null && sim.Phase == DayPhase.Midnight
                ? "The day is over. Change your floor in the Build tab, or move and sell furniture. Done brings back the day report."
                : "Pick something from the list. Esc or Done leaves the Shop.";
        }

        /// <summary>Done, B, Esc and the dock button: they do not leave while something is pending.</summary>
        public void TryExit()
        {
            Simulation sim = _runner != null ? _runner.Sim : null;
            if (_active && sim != null && sim.InShop && sim.ShopPending > 0) { PickedUpgrade = null; PendingWarn = true; SetHint("Confirm or cancel first.", true); UiRoot.MarkDirty(); return; }
            Exit();
        }

        /// <summary>Leaves at once (day over, another game loaded): what is pending stays bought.</summary>
        public void Exit()
        {
            if (!_active) return;
            PickedUpgrade = null; PendingWarn = false;
            if (UiRoot.Instance != null) UiRoot.Instance.DropTextFocus();   // step 5.4b: keep a typed room name
            PickTool(null);
            ClosePlan();
            CancelBox();
            CancelHold();
            Select(0);
            _active = false;
            BuildOpen = false;
            if (_namesRoot != null) _namesRoot.gameObject.SetActive(false);
            if (_gridRoot != null) _gridRoot.gameObject.SetActive(false);
            if (_runner != null)
            {
                if (_runner.Sim != null) _runner.Sim.ExitShop();
                _runner.SpeedIndex = _prevSpeed;
                _runner.Paused = _prevPaused;
            }
            UiRoot ui = UiRoot.Instance;
            if (ui != null) ui.SetShopUi(false);
            UiRoot.MarkDirty();
        }

        private void Update()
        {
            if (_runner == null || _runner.Sim == null) return;
            if (_generation != _runner.Generation)
            {
                _generation = _runner.Generation;
                if (_active) Exit();   // a different game was loaded
            }
            if (!_active) return;
            Simulation sim = _runner.Sim;
            bool night = sim.Phase == DayPhase.Midnight && sim.OwnsHere;   // step 5.4: you can build at midnight
            if (!sim.InShop || (sim.Phase != DayPhase.Open && !night)) { Exit(); return; }   // for example game over
            if (_selected.RemoveAll(uid => sim.State.Furniture.ByUid(uid) == null) > 0) RefreshLift();
            BuildGrid();   // step 5.4: a changed floor is drawn again
            _gridRoot.gameObject.SetActive(true);
            UpdateGhost(sim);
            UpdateGroup(sim);
            UpdateBox();
            UpdatePlan(sim);
            UpdatePreview(sim);
            UpdateWallPreview(sim);
            UpdateNames(sim);
        }

        // ------------------------------------------------------------------ holding things

        /// <summary>A catalogue card was picked: the ghost follows the mouse until you click, turn or cancel.</summary>
        public void BeginPlace(FurnitureDef def, int colour)
        {
            if (!_active || def == null) return;
            PickTool(null);
            ClosePlan();
            Select(0);
            CancelHold();
            _holdDef = def;
            _holdColour = colour;
            _holdRot = 0;
            _movingUid = 0;
            SetHint("Click to place " + def.Name + ". T turns it. Right-click or Esc to let go.", false);
        }

        /// <summary>The Move button of the item bar: the item lifts off and its ghost follows the mouse.</summary>
        public void BeginMove(int uid)
        {
            Simulation sim = _runner.Sim;
            PlacedItem p = sim.State.Furniture.ByUid(uid);
            if (!_active || p == null || p.Def.Fixed || sim.MoveBlockReason(uid, p.X, p.Z) == "Someone is sitting there." || sim.MoveBlockReason(uid, p.X, p.Z) == "Wipe the table first.") return;
            PickTool(null);
            ClosePlan();
            CancelHold();
            _holdDef = p.Def;
            _holdColour = p.Color;
            _holdRot = p.Rot;
            _movingUid = uid;
            _furniture.Hidden.Add(uid);
            Select(0);
            SetHint("Click where " + p.Def.Name + " should go. Right-click or Esc to leave it.", false);
        }

        public void CancelHold()
        {
            _holdDef = null;
            _movingUid = 0;
            _groupUids = null;
            if (_furniture != null) _furniture.Hidden.Clear();
            DestroyGhost();
            DestroyAll(_groupGhosts);
            RefreshLift();
            if (_active) SetHint(_selected.Count > 1 ? SelectedHint() : IdleHint(), false);
        }

        public void Select(int uid)
        {
            _selected.Clear();
            if (uid != 0) { _selected.Add(uid); ClosePlan(); }
            RefreshLift();
        }

        private void RefreshLift()
        {
            if (_furniture == null) return;
            _furniture.Lifted.Clear();
            for (int i = 0; i < _selected.Count; i++) _furniture.Lifted.Add(_selected[i]);
        }

        // ------------------------------------------------------------------ step 6.12: several items

        private string SelectedHint()
        {
            return _selected.Count > 1 ? _selected.Count + " items selected. Use the bar above them; Delete sells them. A group cannot be turned."
                : _selected.Count == 1 ? "1 item selected. Use the bar above it." : IdleHint();
        }

        /// <summary>Add items to the selection. Fixed items (second till, walk-in) never share a selection.</summary>
        private void AddToSelection(Simulation sim, List<int> uids, bool toggle)
        {
            for (int i = 0; i < uids.Count; i++)
            {
                if (_selected.Contains(uids[i])) { if (toggle) _selected.Remove(uids[i]); continue; }
                PlacedItem p = sim.State.Furniture.ByUid(uids[i]);
                if (p == null) continue;
                if (p.Def.Fixed && _selected.Count > 0) { _runner.AddToast("The " + p.Def.Name + " cannot be part of a group."); continue; }
                _selected.RemoveAll(u => { PlacedItem o = sim.State.Furniture.ByUid(u); return o == null || o.Def.Fixed; });
                _selected.Add(uids[i]);
            }
            ClosePlan();
            RefreshLift();
            SetHint(SelectedHint(), false);
        }

        /// <summary>The Move button for several items.</summary>
        public void BeginGroupMove()
        {
            Simulation sim = _runner.Sim;
            if (!_active || _selected.Count == 0) return;
            string r = sim.GroupMoveReason(_selected, 0, 0);
            if (r != null) { _runner.AddToast(r); return; }
            HoldGroup(sim, false);
            for (int i = 0; i < _groupUids.Count; i++) _furniture.Hidden.Add(_groupUids[i]);
        }

        /// <summary>The Copy button: ghosts of the same items follow the mouse, every click buys one more.</summary>
        public void BeginCopy()
        {
            Simulation sim = _runner.Sim;
            if (!_active || _selected.Count == 0) return;
            if (_selected.Count == 1)
            {
                PlacedItem p = sim.State.Furniture.ByUid(_selected[0]);
                if (p == null || p.Def.IsMachine) return;
                string locked = sim.FurnitureLockedReason(p.Def);
                if (locked != null) { _runner.AddToast(locked + "."); return; }
                int rot = p.Rot;
                BeginPlace(p.Def, p.Color);
                _holdRot = rot;
                return;
            }
            for (int i = 0; i < _selected.Count; i++)
            {
                PlacedItem p = sim.State.Furniture.ByUid(_selected[i]);
                if (p != null && p.Def.IsMachine) { _runner.AddToast("Machines cannot be copied."); return; }
            }
            HoldGroup(sim, true);
        }

        private void HoldGroup(Simulation sim, bool copy)
        {
            PickTool(null);
            ClosePlan();
            CancelHold();
            _groupUids = new List<int>(_selected);
            _groupCopy = copy;
            _groupKey = "";
            double x0 = double.MaxValue, z0 = double.MaxValue, x1 = double.MinValue, z1 = double.MinValue;
            foreach (int uid in _groupUids)
            {
                double a0, b0, a1, b1;
                sim.State.Furniture.ByUid(uid).Rect(out a0, out b0, out a1, out b1);
                x0 = Math.Min(x0, a0); z0 = Math.Min(z0, b0); x1 = Math.Max(x1, a1); z1 = Math.Max(z1, b1);
            }
            _groupAnchor = new Vec2((x0 + x1) / 2.0, (z0 + z1) / 2.0);
            SetHint(GroupHint(sim), false);
        }

        private string GroupHint(Simulation sim)
        {
            return _groupCopy
                ? "Click to place " + _groupUids.Count + " items for " + Wallet.Money(sim.GroupPrice(_groupUids)) + ". A group cannot be turned. Right-click or Esc to let go."
                : "Click to put the " + _groupUids.Count + " items here. A group cannot be turned. Right-click or Esc to leave them.";
        }

        /// <summary>How far the held group would go, in whole cells.</summary>
        private void GroupOffset(out double dx, out double dz)
        {
            double c = Balance.Build.CellSize;
            dx = Math.Round((CursorWorld.X - _groupAnchor.X) / c) * c;
            dz = Math.Round((CursorWorld.Z - _groupAnchor.Z) / c) * c;
        }

        private void UpdateGroup(Simulation sim)
        {
            if (_groupUids == null) return;
            if (!CursorOnGround || UiRoot.Instance == null || UiRoot.Instance.IsPointerOverUi(UiRoot.Instance.MouseGui))
            {
                for (int i = 0; i < _groupGhosts.Count; i++) _groupGhosts[i].gameObject.SetActive(false);
                SetHint(GroupHint(sim), false);
                return;
            }
            double dx, dz;
            GroupOffset(out dx, out dz);
            string where = dx + "|" + dz + "|" + Stamp(sim);
            bool was = _groupReason == null;
            if (where != _groupKey)   // the path checks behind it are not free: only when something changes
            {
                _groupKey = where;
                _groupReason = _groupCopy ? sim.GroupCopyReason(_groupUids, dx, dz) : sim.GroupMoveReason(_groupUids, dx, dz);
            }
            bool ok = _groupReason == null;
            if (_groupGhosts.Count == 0 || ok != was)
            {
                DestroyAll(_groupGhosts);
                foreach (int uid in _groupUids)
                {
                    PlacedItem p = sim.State.Furniture.ByUid(uid);
                    _groupGhosts.Add(Ghost(p.Def, p.Rot, p.Color, ok));
                }
            }
            for (int i = 0; i < _groupGhosts.Count && i < _groupUids.Count; i++)
            {
                PlacedItem p = sim.State.Furniture.ByUid(_groupUids[i]);
                if (p == null) continue;
                _groupGhosts[i].gameObject.SetActive(true);
                _groupGhosts[i].position = new Vector3((float)(p.X + dx), 0.12f, (float)(p.Z + dz));
            }
            SetHint(ok ? GroupHint(sim) : _groupReason, !ok);
        }

        private Transform Ghost(FurnitureDef d, int rot, int colour, bool ok)
        {
            Transform t = FurnitureView.Build(d, rot, colour, ok ? GhostOkHex : GhostBadHex, transform);
            t.name = "Ghost";
            return t;
        }

        private void DestroyAll(List<Transform> ghosts)
        {
            for (int i = 0; i < ghosts.Count; i++) if (ghosts[i] != null) Destroy(ghosts[i].gameObject);
            ghosts.Clear();
        }

        private void ClickWithGroup(Simulation sim)
        {
            double dx, dz;
            GroupOffset(out dx, out dz);
            string reason = _groupCopy ? sim.GroupCopyReason(_groupUids, dx, dz) : sim.GroupMoveReason(_groupUids, dx, dz);
            if (reason != null) { SetHint(reason, true); _runner.AddToast(reason); return; }
            if (_groupCopy)
            {
                if (sim.GroupCopy(_groupUids, dx, dz).Count > 0 && AudioDirector.Instance != null) AudioDirector.Instance.Play("ui_click");
                // keep holding the group, like a card
            }
            else
            {
                sim.GroupMove(_groupUids, dx, dz);
                CancelHold();
            }
            _groupKey = "";
            UiRoot.MarkDirty();
        }

        // the box on the ground

        private void CancelBox()
        {
            if (!_boxDragging) return;
            _boxDragging = false;
            HidePreview();
        }

        private bool BoxIsClick()
        {
            double c = Balance.Build.CellSize / 3.0;
            double dx = CursorWorld.X - _boxFrom.X, dz = CursorWorld.Z - _boxFrom.Z;
            return dx * dx + dz * dz < c * c;
        }

        private void UpdateBox()
        {
            if (!_boxDragging) return;
            if (BoxIsClick()) { if (_previewRoot != null) _previewRoot.gameObject.SetActive(false); return; }
            if (_previewRoot == null) _previewRoot = PlaceholderFactory.Group("Floor preview", transform, Vector3.zero);
            _previewRoot.gameObject.SetActive(true);
            float w = Mathf.Abs((float)(CursorWorld.X - _boxFrom.X)), d = Mathf.Abs((float)(CursorWorld.Z - _boxFrom.Z));
            float x = (float)(CursorWorld.X + _boxFrom.X) * 0.5f, z = (float)(CursorWorld.Z + _boxFrom.Z) * 0.5f;
            float y = _runner.Sim.Area.IsRestaurant ? 0.125f : 0.06f;
            if (_boxMaterial == null) _boxMaterial = PlaceholderFactory.MakeMaterial(new Color(0.25f, 0.65f, 0.58f));
            // only the edges, so what is inside stays visible
            PreviewBox(0, new Vector3(x, y, z - d / 2f), new Vector3(w, 0.012f, 0.05f), _boxMaterial);
            PreviewBox(1, new Vector3(x, y, z + d / 2f), new Vector3(w, 0.012f, 0.05f), _boxMaterial);
            PreviewBox(2, new Vector3(x - w / 2f, y, z), new Vector3(0.05f, 0.012f, d), _boxMaterial);
            PreviewBox(3, new Vector3(x + w / 2f, y, z), new Vector3(0.05f, 0.012f, d), _boxMaterial);
            for (int i = 4; i < _previewCells.Count; i++) _previewCells[i].gameObject.SetActive(false);
        }

        private void FinishBox(Simulation sim)
        {
            bool click = BoxIsClick();
            double ax = Math.Min(CursorWorld.X, _boxFrom.X), bx = Math.Max(CursorWorld.X, _boxFrom.X);
            double az = Math.Min(CursorWorld.Z, _boxFrom.Z), bz = Math.Max(CursorWorld.Z, _boxFrom.Z);
            CancelBox();
            if (click)
            {
                if (_boxAdd && _boxHit != 0) AddToSelection(sim, new List<int> { _boxHit }, true);
                else if (!_boxAdd) { Select(0); SetHint(IdleHint(), false); }
                return;
            }
            List<int> touched = new List<int>();
            foreach (PlacedItem p in sim.Furniture)
            {
                double x0, z0, x1, z1;
                p.Rect(out x0, out z0, out x1, out z1);
                if (!p.Def.Fixed && x0 < bx && ax < x1 && z0 < bz && az < z1) touched.Add(p.Uid);
            }
            if (!_boxAdd) Select(0);
            AddToSelection(sim, touched, false);
        }

        // ------------------------------------------------------------------ step 6.12: a layout on the ground

        /// <summary>Changes when the furniture, cash, floor, place, phase or the layouts change (previews are only worked out again then).</summary>
        public int Stamp(Simulation sim)
        {
            unchecked
            {
                int h = _runner.Generation;
                h = h * 31 + sim.Cash.GetHashCode();
                h = h * 31 + (int)sim.Phase;
                h = h * 31 + sim.State.Furniture.AreaId.GetHashCode();
                h = h * 31 + sim.State.City.Here.GetHashCode();
                h = h * 31 + sim.State.UnlockChapters;
                h = h * 31 + (sim.Floor != null ? sim.Floor.GetHashCode() : 0);
                foreach (PlacedItem p in sim.Furniture) h = h * 31 + p.Uid * 397 + p.X.GetHashCode() * 7 + p.Z.GetHashCode() * 13 + p.Rot * 5 + p.Color;
                foreach (SavedLayout l in sim.Layouts)
                {
                    h = h * 31 + l.Name.GetHashCode() + l.Day;
                    foreach (LayoutItem i in l.Items) h = h * 31 + i.Id.GetHashCode() + i.X.GetHashCode() * 7 + i.Z.GetHashCode() * 13 + i.Rot * 5 + i.Color;
                }
                return h;
            }
        }

        /// <summary>The Use button: the room as the layout would leave it, to confirm or cancel.</summary>
        public void ShowPlan(int index)
        {
            if (!_active) return;
            PickTool(null);
            CancelHold();
            Select(0);
            ClosePlan();
            _planIndex = index;
            UpdatePlan(_runner.Sim);
            SetHint("This is how the room would look. Confirm or Cancel below; Esc cancels.", false);
        }

        public void ClosePlan()
        {
            if (_planIndex < 0) return;
            _planIndex = -1;
            Plan = null;
            DestroyAll(_planGhosts);
            if (_furniture != null) _furniture.Hidden.Clear();
            if (_active) SetHint(IdleHint(), false);
        }

        public void ConfirmPlan()
        {
            Simulation sim = _runner.Sim;
            if (_planIndex < 0) return;
            string reason = sim.PreviewLayout(_planIndex).Reason;
            if (reason != null) { _runner.AddToast(reason); return; }
            int index = _planIndex;
            ClosePlan();
            bool had = sim.ShopPending > 0;
            if (sim.UseLayout(index))
            {
                if (!had) sim.ConfirmPending();   // step 6.18: the plan was confirmed already
                if (AudioDirector.Instance != null) AudioDirector.Instance.Play("ui_click");
            }
            UiRoot.MarkDirty();
        }

        private void UpdatePlan(Simulation sim)
        {
            if (_planIndex < 0) return;
            if (_planIndex >= sim.Layouts.Count) { ClosePlan(); return; }
            int stamp = Stamp(sim);
            if (Plan != null && stamp == _planStamp) return;
            _planStamp = stamp;
            Plan = sim.PreviewLayout(_planIndex);
            DestroyAll(_planGhosts);
            _furniture.Hidden.Clear();
            foreach (PlacedItem p in sim.Furniture) if (!p.Def.IsMachine) _furniture.Hidden.Add(p.Uid);
            foreach (PlacedItem p in Plan.Items)
            {
                if (p.Def.IsMachine) continue;
                Transform t = Ghost(p.Def, p.Rot, p.Color, Plan.Reason == null);
                t.position = new Vector3((float)p.X, 0.12f, (float)p.Z);
                _planGhosts.Add(t);
            }
        }

        private Material _boxMaterial;

        private void SetHint(string text, bool bad) { Hint = text; HintBad = bad; }

        // ------------------------------------------------------------------ step 5.4: the floor tools

        private const string ToolHint = "Drag a rectangle over the ground and let go to build. Right-click or Esc to let go of the tool.";

        /// <summary>Take a floor tool in hand, or put down whatever tool is held (null).</summary>
        public void PickTool(FloorTool? tool) { TakeTool(tool, null); }

        /// <summary>Step 5.4b: the same for a wall tool.</summary>
        public void PickWallTool(WallTool? tool) { TakeTool(null, tool); }

        private void TakeTool(FloorTool? floor, WallTool? wall)
        {
            bool take = floor != null || wall != null;
            if (take) { ClosePlan(); CancelBox(); CancelHold(); Select(0); }
            bool had = HasTool;
            _tool = floor;
            _wallTool = wall;
            _dragging = false;
            HidePreview();
            if (_lotRoot != null) _lotRoot.gameObject.SetActive(floor != null);
            if (_active && (take || had)) SetHint(floor != null ? ToolHint : wall != null ? WallHint(wall.Value) : IdleHint(), false);
        }

        private void HidePreview()
        {
            Preview = null;
            WallsPreview = null;
            _previewKey = "";
            if (_previewRoot != null) _previewRoot.gameObject.SetActive(false);
        }

        private static string CellKey(Vec2 v)
        {
            double c = Balance.Build.CellSize;
            return Mathf.FloorToInt((float)((v.X - Balance.Lot.KitchenX0) / c)) + "," + Mathf.FloorToInt((float)((v.Z - Balance.Lot.KitchenZ0) / c));
        }

        private void UpdatePreview(Simulation sim)
        {
            if (_tool == null) return;
            if (_lotRoot == null) BuildLotGrid();
            _lotRoot.gameObject.SetActive(true);
            if (!CursorOnGround) { if (Preview != null) HidePreview(); return; }
            Vec2 from = _dragging ? _dragFrom : CursorWorld;
            string key = _tool.Value + "|" + CellKey(from) + "|" + CellKey(CursorWorld);
            if (key == _previewKey) return;   // the path checks behind it are not free: only when the rectangle changes
            _previewKey = key;
            Preview = sim.PreviewFloor(_tool.Value, from.X, from.Z, CursorWorld.X, CursorWorld.Z);
            DrawPreview(Preview);
            SetHint(Preview.Reason ?? ToolHint, Preview.Reason != null);
        }

        private void DrawPreview(FloorPreview p)
        {
            if (_previewRoot == null) _previewRoot = PlaceholderFactory.Group("Floor preview", transform, Vector3.zero);
            _previewRoot.gameObject.SetActive(true);
            Material ok = PlaceholderFactory.MakeMaterial(p.Tool == FloorTool.Remove ? new Color(0.96f, 0.76f, 0.32f) : new Color(0.41f, 0.73f, 0.47f));
            Material bad = PlaceholderFactory.MakeMaterial(new Color(0.88f, 0.40f, 0.37f));
            int n = 0;
            for (int i = 0; i < p.Cells.Count; i++) PreviewCell(n++, p.Cells[i], p.Reason == null ? ok : bad);
            for (int i = 0; i < p.Refused.Count; i++) PreviewCell(n++, p.Refused[i], bad);
            for (int i = n; i < _previewCells.Count; i++) _previewCells[i].gameObject.SetActive(false);
        }

        private void PreviewCell(int n, FloorCell cell, Material m)
        {
            float size = (float)Balance.Build.CellSize * 0.86f;
            PreviewBox(n, new Vector3((float)cell.X, 0.128f, (float)cell.Z), new Vector3(size, 0.012f, size), m);
        }

        /// <summary>One flat box of the preview, floor cells and wall edges from the same pool.</summary>
        private void PreviewBox(int n, Vector3 pos, Vector3 size, Material m)
        {
            if (n == _previewCells.Count)
            {
                Renderer made = PlaceholderFactory.Box("Preview", _previewRoot, Vector3.zero, size, Color.white).GetComponent<Renderer>();
                made.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _previewCells.Add(made);
            }
            Renderer r = _previewCells[n];
            r.gameObject.SetActive(true);
            r.sharedMaterial = m;
            r.transform.localPosition = pos;
            r.transform.localScale = size;
        }

        // ------------------------------------------------------------------ step 5.4b: the wall tools

        private static bool OneClick(WallTool tool) { return tool == WallTool.Door || tool == WallTool.Window; }

        private static string WallHint(WallTool tool)
        {
            if (tool == WallTool.Door) return "Click between two dining cells to put a door in. Right-click or Esc to let go of the tool.";
            if (tool == WallTool.Window) return "Click an outside wall of the dining room to put a window in. Right-click or Esc to let go of the tool.";
            if (tool == WallTool.Remove) return "Click a wall, door or window, or drag along walls. Right-click or Esc to let go of the tool.";
            return "Click a grid line, or drag along the lines and let go to build. Right-click or Esc to let go of the tool.";
        }

        // edges and corners snap differently than cells, so the preview is asked again after an eighth of a cell
        private static string FineKey(Vec2 v)
        {
            double c = Balance.Build.CellSize / 8.0;
            return Mathf.FloorToInt((float)(v.X / c)) + "," + Mathf.FloorToInt((float)(v.Z / c));
        }

        private void UpdateWallPreview(Simulation sim)
        {
            if (_wallTool == null) return;
            if (!CursorOnGround) { if (WallsPreview != null) HidePreview(); return; }
            Vec2 from = _dragging ? _dragFrom : CursorWorld;
            string key = "w" + _wallTool.Value + "|" + FineKey(from) + "|" + FineKey(CursorWorld);
            if (key == _previewKey) return;
            _previewKey = key;
            WallsPreview = sim.PreviewWall(_wallTool.Value, from.X, from.Z, CursorWorld.X, CursorWorld.Z);
            DrawWallPreview(WallsPreview);
            SetHint(WallsPreview.Reason ?? WallHint(_wallTool.Value), WallsPreview.Reason != null);
        }

        private void DrawWallPreview(WallPreview p)
        {
            if (_previewRoot == null) _previewRoot = PlaceholderFactory.Group("Floor preview", transform, Vector3.zero);
            _previewRoot.gameObject.SetActive(true);
            Material ok = PlaceholderFactory.MakeMaterial(p.Tool == WallTool.Remove ? new Color(0.96f, 0.76f, 0.32f) : new Color(0.41f, 0.73f, 0.47f));
            Material bad = PlaceholderFactory.MakeMaterial(new Color(0.88f, 0.40f, 0.37f));
            int n = 0;
            for (int i = 0; i < p.Edges.Count; i++) PreviewEdge(n++, p.Edges[i], p.Reason == null ? ok : bad);
            for (int i = 0; i < p.Refused.Count; i++) PreviewEdge(n++, p.Refused[i], bad);
            for (int i = n; i < _previewCells.Count; i++) _previewCells[i].gameObject.SetActive(false);
        }

        private void PreviewEdge(int n, WallEdge e, Material m)
        {
            // as high as a wall and a little wider, so it also shows on one that stands there; flat on the ground while walls are off
            float high = ViewToggles.WallsOn ? 1.02f : 0.03f;
            bool alongZ = Math.Abs(e.X1 - e.X0) < 0.01;
            float length = (float)Balance.Build.CellSize * 0.92f;
            PreviewBox(n, new Vector3((float)(e.X0 + e.X1) * 0.5f, 0.125f + high * 0.5f, (float)(e.Z0 + e.Z1) * 0.5f),
                alongZ ? new Vector3(0.26f, high, length) : new Vector3(length, high, 0.26f), m);
        }

        /// <summary>Use the wall tool between two points; says why when it cannot.</summary>
        private void BuildWall(Simulation sim, Vec2 from, Vec2 to)
        {
            _previewKey = "";
            string reason = sim.WallReason(_wallTool.Value, from.X, from.Z, to.X, to.Z);
            if (reason != null) { _runner.AddToast(reason); return; }
            if (sim.PaintWall(_wallTool.Value, from.X, from.Z, to.X, to.Z) && AudioDirector.Instance != null) AudioDirector.Instance.Play("ui_click");
            UiRoot.MarkDirty();
        }

        // ------------------------------------------------------------------ step 5.4b: room names on the floor

        private void UpdateNames(Simulation sim)
        {
            bool show = BuildOpen && sim.OwnsHere;
            if (_namesRoot != null) _namesRoot.gameObject.SetActive(show);
            if (!show) return;
            if (_namesRoot == null || _namesPlan != sim.Floor)
            {
                if (_namesRoot != null) Destroy(_namesRoot.gameObject);
                _namesPlan = sim.Floor;
                _namesRoot = PlaceholderFactory.Group("Room names", transform, Vector3.zero);
                foreach (DiningRoom room in sim.Rooms)
                {
                    GameObject txt = new GameObject("Room name");
                    txt.transform.SetParent(_namesRoot, false);
                    txt.transform.position = new Vector3((float)room.Middle.X, 0.15f, (float)room.Middle.Z);
                    TextMesh m = txt.AddComponent<TextMesh>();
                    m.text = room.Name;
                    m.richText = false;
                    m.anchor = TextAnchor.MiddleCenter;
                    m.alignment = TextAlignment.Center;
                    m.characterSize = 0.06f;
                    m.fontSize = 48;
                    m.color = new Color(0.2f, 0.18f, 0.16f);
                    RestaurantView.UseBuiltinFont(m);
                }
            }
            // flat on the floor, the top of the letters away from the camera
            Camera cam = Camera.main;
            Quaternion flat = Quaternion.Euler(90f, cam != null ? cam.transform.eulerAngles.y : 180f, 0f);
            for (int i = 0; i < _namesRoot.childCount; i++) _namesRoot.GetChild(i).rotation = flat;
        }

        /// <summary>The whole lot, faintly, while a floor tool is in hand: thin pale lines over both sides.</summary>
        private void BuildLotGrid()
        {
            _lotRoot = PlaceholderFactory.Group("Lot grid", transform, Vector3.zero);
            LotSide(Balance.Lot.KitchenX0, Balance.Lot.KitchenZ0, Balance.Lot.KitchenCellsX, Balance.Lot.KitchenCellsZ, new Color(0.62f, 0.76f, 0.82f));
            LotSide(Balance.Lot.DiningX0, Balance.Lot.DiningZ0, Balance.Lot.DiningCellsX, Balance.Lot.DiningCellsZ - 1, new Color(0.84f, 0.76f, 0.56f));
        }

        private void LotSide(double x0, double z0, int cx, int cz, Color colour)
        {
            float cell = (float)Balance.Build.CellSize, w = cx * cell, d = cz * cell, x = (float)x0, z = (float)z0;
            for (int i = 0; i <= cx; i++)
                PlaceholderFactory.Box("Lot line x", _lotRoot, new Vector3(x + i * cell, 0.045f, z + d / 2f), new Vector3(i == 0 || i == cx ? 0.06f : 0.012f, 0.008f, d), colour);
            for (int k = 0; k <= cz; k++)
                PlaceholderFactory.Box("Lot line z", _lotRoot, new Vector3(x + w / 2f, 0.046f, z + k * cell), new Vector3(w, 0.008f, k == 0 || k == cz ? 0.06f : 0.012f), colour);
        }

        private void FinishDrag(Simulation sim, bool cancel)
        {
            if (!_dragging) return;
            _dragging = false;
            _previewKey = "";
            if (cancel || !HasTool) return;
            if (!CursorOnGround) { _runner.AddToast("Let go over the floor to build."); return; }
            if (_wallTool != null) { BuildWall(sim, _dragFrom, CursorWorld); return; }
            string reason = sim.PaintFloorReason(_tool.Value, _dragFrom.X, _dragFrom.Z, CursorWorld.X, CursorWorld.Z);
            if (reason != null) { _runner.AddToast(reason); return; }
            if (sim.PaintFloor(_tool.Value, _dragFrom.X, _dragFrom.Z, CursorWorld.X, CursorWorld.Z) && AudioDirector.Instance != null) AudioDirector.Instance.Play("ui_click");
            UiRoot.MarkDirty();
        }

        // ------------------------------------------------------------------ the ghost

        private void DestroyGhost()
        {
            if (_ghost != null) Destroy(_ghost.gameObject);
            _ghost = null;
            _ghostKey = int.MinValue;
        }

        private string ReasonHere(Simulation sim)
        {
            if (_holdDef == null) return null;
            if (_movingUid != 0) return sim.MoveBlockReason(_movingUid, CursorWorld.X, CursorWorld.Z);
            return sim.PlaceBlockReason(_holdDef.Id, CursorWorld.X, CursorWorld.Z, _holdRot);
        }

        private void UpdateGhost(Simulation sim)
        {
            if (_holdDef == null || !CursorOnGround || UiRoot.Instance == null || UiRoot.Instance.IsPointerOverUi(UiRoot.Instance.MouseGui))
            {
                if (_ghost != null && _ghost.gameObject.activeSelf) _ghost.gameObject.SetActive(false);
                if (_holdDef != null) SetHint(_movingUid != 0 ? "Click where " + _holdDef.Name + " should go. Right-click or Esc to leave it." : "Click to place " + _holdDef.Name + ". T turns it. Right-click or Esc to let go.", false);
                return;
            }
            string reason = ReasonHere(sim);
            bool ok = reason == null;
            Vec2 c = sim.Area.Snap(_holdDef, _holdRot, CursorWorld.X, CursorWorld.Z);
            // outside the patio the ghost still shows where the mouse is (red), kept on the ground
            int key = (ok ? 1 : 0) | (_holdRot << 1) | (_holdColour << 3) | (_holdDef.Id.GetHashCode() << 6);
            if (_ghost == null || key != _ghostKey)
            {
                DestroyGhost();
                _ghost = FurnitureView.Build(_holdDef, _holdRot, _holdColour, ok ? GhostOkHex : GhostBadHex, transform);
                _ghost.name = "Ghost";
                _ghostKey = key;
            }
            if (!_ghost.gameObject.activeSelf) _ghost.gameObject.SetActive(true);
            _ghost.position = new Vector3((float)c.X, 0.12f, (float)c.Z);
            _ghostOk = ok;
            // step 3.3: holding a machine, the live tile count shows next to the green or red reason ("Grill: 3 tiles (+0.3 s)")
            string tiles = _holdDef.IsMachine && _movingUid != 0 ? sim.KitchenTilesText(_movingUid, CursorWorld.X, CursorWorld.Z, _holdRot) : "";
            string lead = tiles.Length > 0 ? tiles + ". " : "";
            SetHint(ok ? (_movingUid != 0 ? lead + "Click to put it here. Right-click or Esc to leave it." : "Click to place it for " + Wallet.Money(_holdDef.Price) + ". T turns it. Right-click or Esc to let go.") : reason, !ok);
        }

        // ------------------------------------------------------------------ input (called by InputFeeder for every IMGUI event)

        /// <summary>Handles the event if the Shop wants it. Returns true when it was used.</summary>
        public bool HandleEvent(Event e, bool overUi)
        {
            if (!_active || _runner == null || _runner.Sim == null) return false;
            Simulation sim = _runner.Sim;
            if (e.isMouse || e.type == EventType.Repaint) UpdateCursor(e.mousePosition, overUi);

            if (e.type == EventType.KeyDown)
            {
                bool ctrl = e.control || e.command;
                switch (KeyBinds.Canon(e.keyCode, KeyAction.TurnFurniture, KeyAction.Shop))
                {
                    case KeyCode.Escape:
                        if (_dragging) FinishDrag(sim, true);
                        else if (_boxDragging) CancelBox();
                        else if (Holding) CancelHold();
                        else if (_planIndex >= 0) ClosePlan();
                        else if (HasTool) PickTool(null);
                        else if (_selected.Count > 0) { Select(0); SetHint(IdleHint(), false); }
                        else if (PickedUpgrade != null) { PickedUpgrade = null; UiRoot.MarkDirty(); }
                        else TryExit();
                        e.Use();
                        return true;
                    case KeyCode.B: TryExit(); e.Use(); return true;
                    case KeyCode.T:
                        if (_holdDef != null && _movingUid == 0) { _holdRot = (_holdRot + 1) & 3; }
                        else if (HoldingGroup || _selected.Count > 1) _runner.AddToast("A group cannot be turned.");
                        else if (SelectedUid != 0 && sim.TurnBlockReason(SelectedUid) == null) { sim.Turn(SelectedUid); UiRoot.MarkDirty(); }
                        e.Use();
                        return true;
                    case KeyCode.Z: if (ctrl) { DoUndo(); e.Use(); return true; } break;
                    case KeyCode.Y: if (ctrl) { DoRedo(); e.Use(); return true; } break;
                    case KeyCode.Delete: case KeyCode.Backspace:
                        if (_selected.Count > 0 && !Holding) { DoSellSelected(); e.Use(); return true; }
                        break;
                }
                return false;   // camera keys (WASD, Q/E, R/F) and the rest pass through
            }

            if (e.type == EventType.MouseDown && e.button == 1) { _rightDown = true; _rightDownAt = e.mousePosition; return false; }
            if (e.type == EventType.MouseUp && e.button == 1)
            {
                bool click = _rightDown && (e.mousePosition - _rightDownAt).sqrMagnitude < 36f;
                _rightDown = false;
                if (click && !overUi)
                {
                    if (_dragging) FinishDrag(sim, true);
                    else if (_boxDragging) CancelBox();
                    else if (Holding) CancelHold();
                    else if (_planIndex >= 0) ClosePlan();
                    else if (HasTool) PickTool(null);
                    else Select(0);
                    return true;
                }
                return false;
            }

            if (e.rawType == EventType.MouseUp && e.button == 0 && _dragging) { FinishDrag(sim, false); return true; }
            if (e.rawType == EventType.MouseUp && e.button == 0 && _boxDragging) { FinishBox(sim); return true; }   // step 6.12

            if (e.type == EventType.MouseDown && e.button == 0 && !overUi)
            {
                if (UiRoot.Instance != null) UiRoot.Instance.DropTextFocus();   // step 5.4b: a click on the ground leaves the name box
                // step 6.15: an item under the pointer counts even where the ray misses the ground (a low view)
                PlacedItem aimed = HasTool || Holding || _planIndex >= 0 ? null : ItemInRay(sim);
                if (!CursorOnGround)
                {
                    if (aimed == null) return true;
                    if (e.shift || Several) AddToSelection(sim, new List<int> { aimed.Uid }, true);
                    else { Select(aimed.Uid); SetHint(aimed.Def.Name + " selected. Use the bar above it.", false); }
                    return true;
                }
                if (_wallTool != null && OneClick(_wallTool.Value)) { BuildWall(sim, CursorWorld, CursorWorld); return true; }
                if (_wallTool != null) { _dragging = true; _dragFrom = CursorWorld; _previewKey = ""; return true; }
                if (_tool != null) { _dragging = true; _dragFrom = CursorWorld; _previewKey = ""; return true; }
                if (_groupUids != null) { ClickWithGroup(sim); return true; }
                if (_holdDef != null) { ClickWithHold(sim); return true; }
                if (_planIndex >= 0) return true;   // step 6.12: answer the plan first
                PlacedItem hit = aimed ?? ItemAt(sim, CursorWorld);
                // step 6.12: with Shift or "Select several", or on empty ground, a click or a box
                bool add = e.shift || Several;
                if (add || hit == null)
                {
                    _boxDragging = true; _boxFrom = CursorWorld; _boxAdd = add; _boxHit = hit != null ? hit.Uid : 0;
                    return true;
                }
                Select(hit.Uid);
                SetHint(hit.Def.Name + " selected. Use the bar above it.", false);
                return true;
            }
            return false;
        }

        private void ClickWithHold(Simulation sim)
        {
            string reason = ReasonHere(sim);
            if (reason != null) { SetHint(reason, true); _runner.AddToast(reason); return; }
            if (_movingUid != 0)
            {
                int uid = _movingUid;
                sim.Move(uid, CursorWorld.X, CursorWorld.Z);
                CancelHold();
                Select(uid);
            }
            else
            {
                FurnitureDef d = _holdDef;
                int uid = sim.Place(d.Id, CursorWorld.X, CursorWorld.Z, _holdRot, _holdColour);
                if (uid != 0 && AudioDirector.Instance != null) AudioDirector.Instance.Play("ui_click");
                // keep holding the same card so several can be placed in a row; the cash check is shown in red when it runs out
            }
            UiRoot.MarkDirty();
        }

        // ------------------------------------------------------------------ actions the panel calls

        public void DoUndo() { _previewKey = ""; ClosePlan(); if (_runner.Sim.Undo()) { Select(0); CancelHold(); UiRoot.MarkDirty(); } else _runner.AddToast(_runner.Sim.UndoBlockReason()); }
        public void DoRedo() { _previewKey = ""; ClosePlan(); if (_runner.Sim.Redo()) { Select(0); CancelHold(); UiRoot.MarkDirty(); } else _runner.AddToast(_runner.Sim.RedoBlockReason()); }

        public void DoTurn(int uid)
        {
            string r = _runner.Sim.TurnBlockReason(uid);
            if (r != null) { _runner.AddToast(r); return; }
            _runner.Sim.Turn(uid);
        }

        public void DoNextColour(int uid)
        {
            Simulation sim = _runner.Sim;
            PlacedItem p = sim.State.Furniture.ByUid(uid);
            if (p == null || p.Def.Colors < 2) return;
            int next = (p.Color + 1) % p.Def.Colors;
            string r = sim.RecolourBlockReason(uid, next);
            if (r != null) { _runner.AddToast(r); return; }
            sim.Recolour(uid, next);
        }

        public void DoSell(int uid)
        {
            string r = _runner.Sim.SellBlockReason(uid);
            if (r != null) { _runner.AddToast(r); return; }
            _runner.Sim.Sell(uid);
            Select(0);
        }

        /// <summary>Step 6.12: sell everything selected.</summary>
        public void DoSellSelected()
        {
            if (_selected.Count == 1) { DoSell(_selected[0]); return; }
            string r = _runner.Sim.GroupSellReason(_selected);
            if (r != null) { _runner.AddToast(r); return; }
            _runner.Sim.GroupSell(_selected);
            Select(0);
            UiRoot.MarkDirty();
        }

        // ------------------------------------------------------------------ the mouse on the ground

        private void UpdateCursor(Vector2 gui, bool overUi)
        {
            Camera cam = Camera.main;
            CursorOnGround = false;
            if (cam == null) return;
            Ray ray = cam.ScreenPointToRay(new Vector3(gui.x, Screen.height - gui.y, 0f));
            _ray = ray;
            // step 5.4: a floor or wall tool aims at the top of the floor, not the street under it
            Plane ground = new Plane(Vector3.up, new Vector3(0f, HasTool ? 0.1f : 0f, 0f));
            float t;
            if (!ground.Raycast(ray, out t)) return;
            Vector3 p = ray.GetPoint(t);
            CursorWorld = new Vec2(p.x, p.z);
            CursorOnGround = !overUi;
        }

        /// <summary>Step 6.15: the nearest item the pointer's ray goes through (its footprint, as high as it is drawn), or null.</summary>
        private PlacedItem ItemInRay(Simulation sim)
        {
            PlacedItem best = null;
            double nearest = double.MaxValue;
            foreach (PlacedItem p in sim.Furniture)
            {
                double x0, z0, x1, z1;
                p.Rect(out x0, out z0, out x1, out z1);
                double at = CameraLens.BoxHit(_ray.origin.x, _ray.origin.y, _ray.origin.z, _ray.direction.x, _ray.direction.y, _ray.direction.z,
                    x0, 0, z0, x1, _furniture.HeightOf(p.Uid), z1);
                if (at >= 0 && at < nearest) { nearest = at; best = p; }
            }
            return best;
        }

        /// <summary>The item under a ground point (the topmost footprint), or null.</summary>
        private static PlacedItem ItemAt(Simulation sim, Vec2 at)
        {
            IReadOnlyList<PlacedItem> list = sim.Furniture;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                double x0, z0, x1, z1;
                list[i].Rect(out x0, out z0, out x1, out z1);
                const double slack = 0.12;
                if (at.X >= x0 - slack && at.X <= x1 + slack && at.Z >= z0 - slack && at.Z <= z1 + slack) return list[i];
            }
            return null;
        }

        /// <summary>Screen position (IMGUI pixels, top-left origin) above a ground point, for the item bar. False if it is behind the camera.</summary>
        public bool ScreenAbove(double x, double z, out Vector2 gui)
        {
            gui = default(Vector2);
            Camera cam = Camera.main;
            if (cam == null) return false;
            Vector3 sp = cam.WorldToScreenPoint(new Vector3((float)x, 1.6f, (float)z));
            if (sp.z <= 0f) return false;
            gui = new Vector2(sp.x, Screen.height - sp.y);
            return true;
        }

        // ------------------------------------------------------------------ the grid over the patio

        private void BuildGrid()
        {
            BuildArea a = _runner.Sim.Area;
            FloorPlan plan = a.Plan;
            if (_gridRoot != null && _gridAreaId == a.Id && _gridPlan == plan) return;
            if (_gridRoot != null) Destroy(_gridRoot.gameObject);   // another area (the dining room after the stand, or back) or floor: draw it again
            _gridAreaId = a.Id;
            _gridPlan = plan;
            _gridRoot = PlaceholderFactory.Group("Build grid", transform, Vector3.zero);
            Color slab = new Color(0.93f, 0.89f, 0.78f);
            Color kitchenSlab = new Color(0.80f, 0.88f, 0.90f);
            Color line = new Color(0.78f, 0.70f, 0.55f);
            Color post = new Color(0.25f, 0.65f, 0.58f);
            float cell = (float)a.Cell;
            float y = a.IsRestaurant ? 0.065f : 0f;   // a restaurant's floor is a little higher than the street
            if (plan != null)   // step 5.4: only the floor you have
            {
                foreach (FloorRect f in plan.FloorRects())
                {
                    if (f.Part != FloorPart.Kitchen && f.Part != FloorPart.Dining) continue;
                    bool kitchen = f.Part == FloorPart.Kitchen;
                    double z1 = kitchen ? Math.Min(f.Z1, a.Zones[0].Z1) : f.Z1;   // nothing is placed in the aisle
                    if (z1 > f.Z0) GridRect(f.X0, f.Z0, f.X1, z1, cell, y, kitchen ? kitchenSlab : slab, line, post, kitchen ? "kitchen" : "dining room", false);
                }
            }
            else if (a.Zones == null) GridRect(a.X0, a.Z0, a.X0 + a.Width, a.Z0 + a.Depth, cell, y, slab, line, post, "Patio");
            else for (int i = 0; i < a.Zones.Length; i++) GridRect(a.Zones[i].X0, a.Zones[i].Z0, a.Zones[i].X1, a.Zones[i].Z1, cell, y, a.Zones[i].Name == "kitchen" ? kitchenSlab : slab, line, post, a.Zones[i].Name);
            _gridRoot.gameObject.SetActive(false);
        }

        /// <summary>One lit rectangle of the grid (the whole patio, or one room of a restaurant: the aisle between the rooms stays dark).</summary>
        private void GridRect(double rx0, double rz0, double rx1, double rz1, float cell, float y, Color slab, Color line, Color post, string label, bool edges = true)
        {
            float x0 = (float)rx0, z0 = (float)rz0, w = (float)(rx1 - rx0), d = (float)(rz1 - rz0);
            int cx = Mathf.RoundToInt(w / cell), cz = Mathf.RoundToInt(d / cell);
            PlaceholderFactory.Box(label + " floor", _gridRoot, new Vector3(x0 + w / 2f, 0.036f + y, z0 + d / 2f), new Vector3(w, 0.01f, d), slab);
            for (int i = 0; i <= cx; i++)
                PlaceholderFactory.Box("Line x" + i, _gridRoot, new Vector3(x0 + i * cell, 0.046f + y, z0 + d / 2f), new Vector3(0.025f, 0.01f, d), line);
            for (int k = 0; k <= cz; k++)
                PlaceholderFactory.Box("Line z" + k, _gridRoot, new Vector3(x0 + w / 2f, 0.047f + y, z0 + k * cell), new Vector3(w, 0.01f, 0.025f), line);
            if (!edges) return;   // step 5.4: the walls of your own building show its limits
            // the edge: a teal border so the limits are clear
            PlaceholderFactory.Box("Edge N", _gridRoot, new Vector3(x0 + w / 2f, 0.05f + y, z0), new Vector3(w + 0.06f, 0.012f, 0.06f), post);
            PlaceholderFactory.Box("Edge S", _gridRoot, new Vector3(x0 + w / 2f, 0.05f + y, z0 + d), new Vector3(w + 0.06f, 0.012f, 0.06f), post);
            PlaceholderFactory.Box("Edge W", _gridRoot, new Vector3(x0, 0.05f + y, z0 + d / 2f), new Vector3(0.06f, 0.012f, d), post);
            PlaceholderFactory.Box("Edge E", _gridRoot, new Vector3(x0 + w, 0.05f + y, z0 + d / 2f), new Vector3(0.06f, 0.012f, d), post);
        }
    }
}
