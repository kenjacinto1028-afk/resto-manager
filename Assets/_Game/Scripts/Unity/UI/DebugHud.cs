using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// The OLD on-screen control panel (IMGUI). Since step 0.4b the real window UI is <see cref="UiRoot"/>;
    /// this panel stays as a safety net: it switches on by itself if the new UI fails to start, and F12
    /// swaps between the two. Keys are handled by <see cref="InputFeeder"/> for both.
    /// It shows the top bar (day, clock, cash, price label), speed buttons, and panels for Menu
    /// (prices and hours), Restock, Rush delivery, Upgrades/Research, Bank and Game (save/load).
    /// At midnight the end-of-day window appears with the report, the overnight order and the bank,
    /// and an "Open tomorrow" button. After a bankruptcy the game-over screen appears.
    ///
    /// Everything is drawn with absolute rectangles (no automatic layout) and sizes scale with the
    /// screen height, so text stays readable on any display. Keyboard shortcuts are read from IMGUI
    /// key events, so the game works with any Unity input backend.
    /// </summary>
    public sealed class DebugHud : MonoBehaviour
    {
        private enum Panel { None, Menu, Kitchen, Staff, Hours, Restock, Rush, Upgrades, Bank, Regulars, Goals, Game }
        private enum EodTab { Report, Restock, Kitchen, Staff, Hours, Bank, Regulars, Rival, News }
        private enum StaffTab { Team, Hire }
        private enum GoalsTab { Chapters, Achievements, Rival }
        private enum AchFilter { All, Earned, NotYet }

        private GameRunner _runner;
        private StandView _stand;
        private Camera _cam;

        private Panel _panel = Panel.None;
        private EodTab _eodTab = EodTab.Report;
        private string _armed = "";
        // staff window state
        private StaffTab _staffTab = StaffTab.Team;
        private int _staffSort;            // 0 name, 1 cook, 2 service, 3 charm, 4 wage
        private bool _staffSortDown;
        private string _brush = "";        // the person whose name is "painted" into the schedule grid
        private string _hoursHint = "";
        private List<SlotInfo> _slots = new List<SlotInfo>();
        private GoalsTab _goalsTab = GoalsTab.Chapters;
        private AchFilter _achFilter = AchFilter.All;
        private int _achSort;              // 0 list order, 1 name, 2 day earned
        private bool _achSortDown;
        private int _regSort;             // 0 time, 1 name, 2 hearts, 3 visits
        private bool _regSortDown;
        private int _slotsGeneration = -1;
        private int _lastGeneration = -1;
        // tutorial card and guest card (step 0.3e)
        private bool _tutEndArmed;
        private float _tutEndArmedUntil;
        private int _cardGuestId = -1;

        // drawing helpers
        private float _u = 1f;
        private int _fontSize = -1;
        private GUIStyle _label, _labelRight, _labelRed, _labelBold, _labelSmall, _labelWrap, _title, _button, _bubble;
        private static readonly Color PanelColor = new Color(0.08f, 0.09f, 0.11f, 0.93f);
        private static readonly Color BarColor = new Color(0.05f, 0.06f, 0.08f, 0.92f);
        private static readonly Color Good = new Color(0.45f, 0.95f, 0.55f);
        private static readonly Color Bad = new Color(1.0f, 0.35f, 0.30f);

        private const float VH = 720f; // the design height; everything is multiplied by Screen.height / 720

        public void Bind(GameRunner runner, StandView stand)
        {
            _runner = runner;
            _stand = stand;
        }

        private Simulation Sim { get { return _runner == null ? null : _runner.Sim; } }

        // ------------------------------------------------------------------ OnGUI entry

        private void OnGUI()
        {
            if (_runner == null || Sim == null) return;
            Event e = Event.current;
            // keys and camera input now come from InputFeeder (shared with the new window UI)
            EnsureStyles();

            if (_lastGeneration != _runner.Generation)
            {
                _lastGeneration = _runner.Generation;
                _panel = Panel.None;
                _armed = "";
                _eodTab = EodTab.Report;
                _cardGuestId = -1;
                _tutEndArmed = false;
            }
            if (_runner.GoalsRequested)
            {
                // the tutorial just finished: show the goals (RULES §16)
                _runner.GoalsRequested = false;
                _panel = Panel.Goals;
                _goalsTab = GoalsTab.Chapters;
            }

            float vw = Screen.width / _u;
            DrawTopBar(vw);

            Simulation sim = Sim;
            if (sim.Phase == DayPhase.GameOver)
            {
                DrawGameOver(vw);
            }
            else if (sim.Phase == DayPhase.Midnight)
            {
                DrawEndOfDay(vw);
            }
            else
            {
                DrawRain(vw);
                DrawToolbar();
                DrawPanel();
                DrawBubbles();
                DrawRegularTags();
                DrawTutorial();
                DrawGuestCard(vw);
                DrawMoment(vw);
                DrawStory(vw);   // step 8.1
            }
            DrawToasts(vw);
            DrawKeyHints();
            // a left click that no button used: did it hit a guest? (opens the guest card)
            if (e.type == EventType.MouseDown && e.button == 0 && sim.Phase == DayPhase.Open && !sim.Asking) PickGuest(e.mousePosition);
        }

        /// <summary>Esc: close the open panel (called by InputFeeder while this old panel is in use).</summary>
        public void ClosePanel() { _panel = Panel.None; _armed = ""; }

        // ------------------------------------------------------------------ drawing helpers

        private void EnsureStyles()
        {
            _u = Mathf.Max(0.6f, Screen.height / VH);
            int fs = Mathf.Max(11, Mathf.RoundToInt(17f * _u));
            if (_label != null && fs == _fontSize) return;
            _fontSize = fs;
            _label = new GUIStyle(GUI.skin.label);
            _label.fontSize = fs;
            _label.normal.textColor = Color.white;
            _label.alignment = TextAnchor.MiddleLeft;
            _label.wordWrap = false;
            _labelRight = new GUIStyle(_label);
            _labelRight.alignment = TextAnchor.MiddleRight;
            _labelRed = new GUIStyle(_label);
            _labelRed.normal.textColor = Bad;
            _labelBold = new GUIStyle(_label);
            _labelBold.fontStyle = FontStyle.Bold;
            _labelSmall = new GUIStyle(_label);
            _labelSmall.fontSize = Mathf.Max(10, Mathf.RoundToInt(14f * _u));
            _labelSmall.normal.textColor = new Color(0.75f, 0.78f, 0.82f);
            _labelWrap = new GUIStyle(_labelSmall);
            _labelWrap.wordWrap = true;
            _labelWrap.alignment = TextAnchor.UpperLeft;
            _title = new GUIStyle(_label);
            _title.fontSize = Mathf.RoundToInt(21f * _u);
            _title.fontStyle = FontStyle.Bold;
            _button = new GUIStyle(GUI.skin.button);
            _button.fontSize = fs;
            _button.alignment = TextAnchor.MiddleCenter;
            _bubble = new GUIStyle(GUI.skin.label);
            _bubble.fontSize = Mathf.Max(10, Mathf.RoundToInt(14f * _u));
            _bubble.normal.textColor = Color.black;
            _bubble.alignment = TextAnchor.MiddleCenter;
        }

        private Rect R(float x, float y, float w, float h) { return new Rect(x * _u, y * _u, w * _u, h * _u); }

        private void Fill(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        private void Lbl(float x, float y, float w, string text) { GUI.Label(R(x, y, w, 26f), text, _label); }
        private void LblStyle(float x, float y, float w, string text, GUIStyle style) { GUI.Label(R(x, y, w, 26f), text, style); }
        private void Small(float x, float y, float w, string text) { GUI.Label(R(x, y, w, 22f), text, _labelSmall); }
        private void Wrap(float x, float y, float w, float h, string text) { GUI.Label(R(x, y, w, h), text, _labelWrap); }

        private bool Btn(float x, float y, float w, float h, string text, bool enabled, bool highlight)
        {
            bool prevEnabled = GUI.enabled;
            Color prevBg = GUI.backgroundColor;
            GUI.enabled = prevEnabled && enabled;
            if (highlight) GUI.backgroundColor = new Color(0.45f, 0.95f, 0.55f);
            bool clicked = GUI.Button(R(x, y, w, h), text, _button);
            GUI.enabled = prevEnabled;
            GUI.backgroundColor = prevBg;
            if (clicked && enabled) Snd("ui_click");
            return clicked && enabled;
        }

        /// <summary>Plays a sound effect (does nothing if the audio director is not there).</summary>
        private static void Snd(string name)
        {
            if (AudioDirector.Instance != null) AudioDirector.Instance.Play(name);
        }

        private bool Btn(float x, float y, float w, float h, string text, bool enabled) { return Btn(x, y, w, h, text, enabled, false); }

        private static string M(double v) { return Wallet.Money(v); }

        private static string Stars(double q) { return q.ToString("0.0") + " stars"; }

        // ------------------------------------------------------------------ top bar

        private void DrawTopBar(float vw)
        {
            Simulation sim = Sim;
            Fill(R(0, 0, vw, 74), BarColor);

            LblStyle(10, 4, 80, "Day " + sim.Day, _labelBold);

            string status;
            if (sim.Phase == DayPhase.GameOver) status = "Bankrupt";
            else if (sim.Phase == DayPhase.Midnight) status = "Midnight";
            else if (sim.Clock.FastForward) status = "Closed, fast-forward";
            else if (sim.Clock.Closed) status = "Closing: last orders";
            else status = "Open until " + GameClock.Format(sim.Clock.CloseMinute);
            LblStyle(90, 4, 330, sim.Clock.Text + "   " + Calendar.Name(sim.Season) + "   " + status, _label);

            double cash = sim.Cash;
            LblStyle(430, 4, 150, "Cash " + M(cash), cash < 0 ? _labelRed : _labelBold);
            LblStyle(585, 4, 190, "Prices: " + sim.PriceLabel, _label);
            LblStyle(780, 4, 160, "Reputation " + sim.Reputation.ToString("0.0"), _label);

            // speed buttons (right side)
            float x = vw - 6 * 56 - 8;
            if (Btn(x, 4, 52, 30, "II", true, _runner.Paused)) _runner.TogglePause();
            string[] names = { "1x", "2x", "4x", "8x", "16x" };
            for (int i = 0; i < names.Length; i++)
            {
                bool active = !_runner.Paused && _runner.SpeedIndex == i + 1;
                if (Btn(x + 56 * (i + 1), 4, 52, 30, names[i], true, active)) _runner.SetSpeed(i + 1);
            }

            // second line: event + what the window is doing
            EventDef ev = sim.TodayEvent;
            string line2 = "Today: " + ev.TodayTitle;
            if (sim.Phase == DayPhase.Open)
            {
                ServiceLine sl = sim.ServiceLine;
                string window = sl.Phase == ServicePhase.Idle ? "idle" : sl.Phase.ToString().ToLowerInvariant() + " (" + sl.TimeLeft.ToString("0.0") + "s): " + sl.CurrentOrderText;
                int seats = sim.Seats.Count, taken = 0;
                for (int i = 0; i < seats; i++) if (sim.IsSeatTaken(i)) taken++;
                string cozy = CozyStatus(sim);
                if (cozy.Length > 0) line2 += "   |   " + cozy;
                line2 += "   |   Window: " + window + "   |   Line " + sim.Queue.Count + "/" + sim.MaxQueue + "   |   Seats " + taken + "/" + seats + "   |   Served " + sim.Stats.Served;
            }
            LblStyle(10, 40, vw - 20, line2, _labelSmall);
        }

        // ------------------------------------------------------------------ toolbar and panels

        private void DrawToolbar()
        {
            string[] names = { "Menu", "Kitchen", "Staff", "Hours", "Restock", "Rush", "Upgrades", "Bank", "Regulars", "Goals", "Game" };
            Panel[] panels = { Panel.Menu, Panel.Kitchen, Panel.Staff, Panel.Hours, Panel.Restock, Panel.Rush, Panel.Upgrades, Panel.Bank, Panel.Regulars, Panel.Goals, Panel.Game };
            for (int i = 0; i < names.Length; i++)
            {
                if (Btn(10 + i * 90, 78, 86, 34, names[i], true, _panel == panels[i]))
                {
                    _panel = _panel == panels[i] ? Panel.None : panels[i];
                    _armed = "";
                    if (_panel == Panel.Game) RefreshSlots();
                }
            }
            string roof = ViewToggles.RoofOn ? "Hide roof (X)" : "Show roof (X)";   // step 4.7c
            if (Btn(10 + names.Length * 90, 78, 140, 34, roof, true)) ViewToggles.ToggleRoof();
            string walls = ViewToggles.WallsOn ? "Hide walls (V)" : "Show walls (V)";
            if (Btn(10 + names.Length * 90 + 146, 78, 140, 34, walls, true)) ViewToggles.ToggleWalls();
        }

        private void DrawPanel()
        {
            if (_panel == Panel.None) return;
            float pw = _panel == Panel.Hours ? 780f : 500f;
            Rect box = R(10, 118, pw, 590);
            Fill(box, PanelColor);
            float x = 22, w = pw - 24, y = 126;
            switch (_panel)
            {
                case Panel.Menu: DrawMenuPanel(x, y, w); break;
                case Panel.Kitchen: DrawKitchenPanel(x, y, w); break;
                case Panel.Staff: DrawStaffPanel(x, y, w); break;
                case Panel.Hours: DrawHoursPanel(x, y, w); break;
                case Panel.Restock: DrawStockInfo(x, y, w, true); break;
                case Panel.Rush: DrawRushPanel(x, y, w); break;
                case Panel.Upgrades: DrawUpgradesPanel(x, y, w); break;
                case Panel.Bank: DrawBankPanel(x, y, w); break;
                case Panel.Regulars: DrawRegularsPanel(x, y, w, false); break;
                case Panel.Goals: DrawGoalsPanel(x, y, w); break;
                case Panel.Game: DrawGamePanel(x, y, w); break;
            }
        }

        // ---- menu: prices and hours

        private void DrawMenuPanel(float x, float y, float w)
        {
            Simulation sim = Sim;
            LblStyle(x, y, w, "Menu and prices", _title); y += 34;
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef d = Catalog.Items[i];
                if (!sim.OwnsItem(d.Id)) continue;
                double price = sim.State.Prices.Get(d.Id);
                Lbl(x, y, 170, d.Name);
                LblStyle(x + 170, y, 80, M(price), _labelBold);
                if (Btn(x + 260, y, 44, 28, "-", price > d.MinPrice + 1e-9)) sim.StepPrice(d.Id, -1);
                if (Btn(x + 310, y, 44, 28, "+", price < d.MaxPrice - 1e-9)) sim.StepPrice(d.Id, 1);
                Small(x + 365, y + 2, 110, "fair " + M(d.DefaultPrice));
                y += 30;
                double cost = sim.State.Stock.AvgCost(d.Id);
                Small(x + 12, y, w - 12, "in stock " + sim.State.Stock.Qty(d.Id) + "  |  cost " + M(cost) + " each  |  margin " + M(price - cost));
                y += 28;
            }
            y += 6;
            Lbl(x, y, w, "Price label: " + sim.PriceLabel + "  (ratio " + sim.State.Prices.LabelRatio(sim.HasFryer).ToString("0.00") + ")");
            y += 34;
            LblStyle(x, y, w, "Opening hours", _title); y += 34;
            Lbl(x, y, 170, "Opens");
            LblStyle(x + 170, y, 80, GameClock.Format(sim.Clock.OpenMinute), _labelBold);
            y += 30;
            Lbl(x, y, 170, "Closes at");
            LblStyle(x + 170, y, 80, GameClock.Format(sim.Clock.CloseMinute), _labelBold);
            int cur = sim.Clock.CloseMinute / 60;
            if (Btn(x + 260, y, 44, 28, "-", true)) sim.SetCloseHour(cur - 1);
            if (Btn(x + 310, y, 44, 28, "+", true)) sim.SetCloseHour(cur + 1);
            y += 34;
            Wrap(x, y, w, 80, "Closing time can be from 12:00 up to the last hour someone is scheduled (" + GameClock.Format(sim.MaxCloseHour * 60) + " for your relative). After closing, the line is still served, then the clock fast-forwards to midnight.");
        }

        // ---- kitchen: warmer (prep ahead) and day-old specials

        private void DrawKitchenPanel(float x, float y, float w)
        {
            Simulation sim = Sim;
            LblStyle(x, y, w, "Kitchen: prep ahead", _title); y += 32;
            for (int i = 0; i < Warmer.ItemIds.Length; i++)
            {
                string id = Warmer.ItemIds[i];
                if (!sim.OwnsItem(id)) continue;
                Tray t = sim.Warmer.Get(id);
                MenuItemDef d = Catalog.Item(id);
                LblStyle(x, y, 150, d.Name, _labelBold);
                if (Btn(x + 150, y, 120, 26, "Cook to order", true, !t.PrepAhead)) sim.SetPrepAhead(id, false);
                if (Btn(x + 276, y, 110, 26, "Prep ahead", true, t.PrepAhead)) sim.SetPrepAhead(id, true);
                y += 30;
                if (t.PrepAhead)
                {
                    Lbl(x + 12, y, 150, "Keep in warmer");
                    if (Btn(x + 150, y, 36, 26, "-", t.Target > Balance.Warmer.TargetMin)) sim.StepPrepTarget(id, -1);
                    LblStyle(x + 190, y, 30, t.Target.ToString(), _labelBold);
                    if (Btn(x + 218, y, 36, 26, "+", t.Target < Balance.Warmer.TargetMax)) sim.StepPrepTarget(id, 1);
                    y += 30;
                    Lbl(x + 12, y, 150, "Refill");
                    if (Btn(x + 150, y, 150, 26, "When empty", true, t.Refill == Tray.RefillWhenEmpty)) sim.SetPrepRefill(id, Tray.RefillWhenEmpty);
                    if (Btn(x + 306, y, 150, 26, "Keep topped up", true, t.Refill == Tray.RefillTopUp)) sim.SetPrepRefill(id, Tray.RefillTopUp);
                    y += 30;
                }
                int fresh = 0;
                double fl = sim.FreshLimit(id);
                for (int k = 0; k < t.Items.Count; k++) if (t.Items[k].Age < fl) fresh++;
                string state = t.Count == 0 ? "empty" : (t.Count + " in the warmer: " + fresh + " fresh, " + (t.Count - fresh) + " getting old");
                Small(x + 12, y, w - 12, "Now: " + state + (t.Busy ? "  (cooking one...)" : "") + "  | fresh " + (int)fl + " min");
                y += 26;
            }
            Small(x, y, w, "Prepped food is served at once. Old food tastes worse and is thrown out. No prepping in the last 30 min.");
            y += 28;

            Specials sp = sim.Specials;
            LblStyle(x, y, w, "Specials board", _title); y += 32;
            if (Btn(x, y, 220, 26, "Leftovers become specials", true, sp.On)) sim.SetSpecialsOn(true);
            if (Btn(x + 226, y, 180, 26, "Throw leftovers out", true, !sp.On)) sim.SetSpecialsOn(false);
            y += 32;
            string[] ids = { Catalog.SpecialDog, Catalog.SpecialFries };
            string[] names = { "Chili dog", "Loaded fries" };
            for (int i = 0; i < ids.Length; i++)
            {
                if (ids[i] == Catalog.SpecialFries && !sim.HasFryer) continue;
                int left = ids[i] == Catalog.SpecialFries ? sp.Fries : sp.Dog;
                double price = sp.PriceOf(ids[i]);
                Lbl(x, y, 150, names[i]);
                LblStyle(x + 150, y, 70, M(price), _labelBold);
                if (Btn(x + 224, y, 36, 26, "-", price > Balance.Specials.MinPrice + 1e-9)) sim.StepSpecialPrice(ids[i], -1);
                if (Btn(x + 264, y, 36, 26, "+", price < Balance.Specials.MaxPrice - 1e-9)) sim.StepSpecialPrice(ids[i], 1);
                Small(x + 310, y + 2, w - 310, left + " on the board today");
                y += 30;
            }
            Wrap(x, y, w, 70, "Hot dogs and fries still in the warmer at closing are kept and sold tomorrow as cheap specials (about 4 in 10 guests pick one). Unsold specials are thrown out at the next closing. Burgers are always thrown out.");
        }

        // ---- restock: on hand

        private void DrawStockInfo(float x, float y, float w, bool withHint)
        {
            Simulation sim = Sim;
            LblStyle(x, y, w, "Stock on hand", _title); y += 34;
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef d = Catalog.Items[i];
                if (!sim.OwnsItem(d.Id)) continue;
                StockEntry s = sim.State.Stock.Get(d.Id);
                Lbl(x, y, 150, d.Name);
                LblStyle(x + 150, y, 60, s.Qty.ToString(), _labelBold);
                Small(x + 215, y + 2, w - 215, Stars(s.AvgQuality) + "  |  cost " + M(s.AvgCost) + " each");
                y += 30;
            }
            y += 10;
            if (withHint)
            {
                Wrap(x, y, w, 120, "Overnight orders are placed when the day ends (at midnight): choose 0-10 packs of each product and they arrive next morning. Need something now? Use Rush delivery (about 40 seconds).");
            }
        }

        // ---- rush delivery

        private void DrawRushPanel(float x, float y, float w)
        {
            Simulation sim = Sim;
            LblStyle(x, y, w, "Rush delivery", _title); y += 34;
            Wrap(x, y, w, 44, "A van brings the goods in about 40 seconds. One order of each item at a time.");
            y += 48;
            for (int i = 0; i < Catalog.Rush.Length; i++)
            {
                RushDef d = Catalog.Rush[i];
                if (!sim.OwnsItem(d.ItemId)) continue;
                double left = sim.RushSecondsLeft(d.ItemId);
                string reason = sim.RushBlockReason(d.ItemId);
                string text = left >= 0 ? "Arriving in " + Math.Ceiling(left) + "s" : "+" + d.Portions + " " + d.Label + "  " + M(d.Price);
                if (Btn(x, y, 300, 32, text, reason == null)) sim.RushBuy(d.ItemId);
                Small(x + 310, y + 5, w - 310, "have " + sim.State.Stock.Qty(d.ItemId));
                y += 36;
                if (reason != null && left < 0) { Small(x + 8, y - 2, w, reason); y += 18; }
            }
        }

        // ---- upgrades and recipes

        private void DrawUpgradesPanel(float x, float y, float w)
        {
            Simulation sim = Sim;
            LblStyle(x, y, w, "Upgrades", _title); y += 34;
            y = DrawUpgradeRows(x, y, w, false);
            y += 6;
            LblStyle(x, y, w, "Research (recipes)", _title); y += 34;
            y = DrawUpgradeRows(x, y, w, true);
            y += 6;
            Lbl(x, y, w, "Rent a restaurant (" + M(Balance.City.SignCost) + ", press C for the map)");
            y += 26;
            Wrap(x, y, w, 50, sim.VenueStatusText());
        }

        private float DrawUpgradeRows(float x, float y, float w, bool recipes)
        {
            Simulation sim = Sim;
            for (int i = 0; i < Catalog.Upgrades.Length; i++)
            {
                UpgradeDef u = Catalog.Upgrades[i];
                if (u.IsRecipe != recipes || u.Hidden) continue;
                bool owned = sim.Owns(u.Id);
                string reason = sim.BuyBlockReason(u.Id);
                LblStyle(x, y, 300, u.Name, _labelBold);
                string btnText = owned ? "Owned" : "Buy " + M(sim.UpgradeCost(u));
                if (Btn(x + w - 140, y, 140, 30, btnText, reason == null)) sim.BuyUpgrade(u.Id);
                y += 28;
                Wrap(x + 8, y - 2, w - 16, 40, u.Description + (owned || reason == null ? "" : "  (" + reason + ")"));
                y += 42;
            }
            return y;
        }

        // ---- bank

        private void DrawBankPanel(float x, float y, float w)
        {
            Simulation sim = Sim;
            LblStyle(x, y, w, "Bank", _title); y += 34;
            Bank bank = sim.State.Bank;
            Lbl(x, y, 250, "Cash"); LblStyle(x + 250, y, 200, M(sim.Cash), sim.Cash < 0 ? _labelRed : _labelBold); y += 28;
            Lbl(x, y, 250, "Loan still owed"); LblStyle(x + 250, y, 200, M(bank.PrincipalLeft), _labelBold); y += 28;
            Lbl(x, y, 250, "Cash not counting loans"); LblStyle(x + 250, y, 200, M(sim.CashNotCountingLoans), _labelBold); y += 34;
            if (bank.RedNights > 0)
            {
                Rect warn = R(x, y, w, 56);
                Fill(warn, new Color(0.45f, 0.1f, 0.1f, 0.9f));
                Wrap(x + 6, y + 2, w - 12, 52, "In the red since last night. Be above $0 at midnight tonight or the stand goes bankrupt and the game is over.");
                y += 62;
            }
            if (bank.HasLoan)
            {
                LoanDef l = bank.Loan;
                LblStyle(x, y, w, l.Name + " - " + bank.NightsLeft + " of " + l.Nights + " nights left", _labelBold); y += 26;
                Small(x + 8, y, w, "You pay " + M(l.NightlyPayment) + " every night at midnight."); y += 22;
                double owed = bank.PrincipalLeft;
                if (Btn(x, y, 320, 32, "Pay off " + M(owed) + " (skips the interest left)", sim.State.Wallet.CanAfford(owed))) sim.PayOffLoan();
                y += 44;
            }
            for (int i = 0; i < Catalog.Loans.Length; i++)
            {
                LoanDef l = Catalog.Loans[i];
                string reason = sim.LoanBlockReason(l.Id);
                LblStyle(x, y, 300, l.Name + " " + M(l.Amount), _labelBold);
                if (Btn(x + w - 140, y, 140, 30, "Borrow", reason == null)) sim.TakeLoan(l.Id);
                y += 28;
                Small(x + 8, y - 2, w, M(l.NightlyPayment) + " a night for " + l.Nights + " nights = " + M(l.TotalPaid) + " (" + Mathf.RoundToInt((float)(l.Rate * 100)) + "% interest)");
                y += 20;
                if (reason != null) { Small(x + 8, y - 2, w, reason); y += 20; }
                y += 6;
            }
            Wrap(x, y, w, 70, "One loan at a time. If your cash is below $0 at midnight two nights in a row, the stand goes bankrupt. You cannot buy anything while below $0, but you can borrow.");
        }

        // ---- game: save, load, new game

        private void RefreshSlots()
        {
            _slots = _runner.Saves.List();
            _slotsGeneration = _runner.Generation;
        }

        private void DrawGamePanel(float x, float y, float w)
        {
            Simulation sim = Sim;
            if (_slotsGeneration != _runner.Generation) RefreshSlots();
            LblStyle(x, y, w, "Game", _title); y += 34;
            Wrap(x, y, w, 70, "A save keeps your stand as it was this morning (Day " + sim.Day + "): cash, stock, prices, upgrades. Loading starts that morning again. The autosave updates every morning.");
            y += 76;
            for (int i = 0; i < _slots.Count; i++)
            {
                SlotInfo s = _slots[i];
                LblStyle(x, y, 120, GameRunner.SlotTitle(s.Name), _labelBold);
                Small(x + 120, y + 2, w - 120, s.Exists ? s.Label : "Empty");
                y += 28;
                bool manual = SaveService.BaseOf(s.Name) != Balance.Save.AutoSlot;
                float bx = x;
                if (manual)
                {
                    string key = "save" + s.Name;
                    string text = _armed == key ? "Overwrite?" : "Save here";
                    if (Btn(bx, y, 130, 30, text, true))
                    {
                        if (s.Exists && _armed != key) _armed = key;
                        else { _armed = ""; _runner.SaveSlot(s.Name); RefreshSlots(); }
                    }
                    bx += 140;
                }
                if (Btn(bx, y, 100, 30, "Load", s.Exists && !s.Damaged))
                {
                    _armed = "";
                    if (_runner.LoadSlot(s.Name)) { _panel = Panel.None; return; }
                    RefreshSlots();
                }
                bx += 110;
                if (manual && s.Exists)
                {
                    string key = "del" + s.Name;
                    if (Btn(bx, y, 110, 30, _armed == key ? "Delete?" : "Delete", true))
                    {
                        if (_armed != key) _armed = key;
                        else { _armed = ""; _runner.DeleteSlot(s.Name); RefreshSlots(); }
                    }
                }
                y += 42;
            }
            y += 6;
            if (Btn(x, y, 220, 34, _armed == "new" ? "Start over? (click again)" : "New game", true))
            {
                if (_armed != "new") _armed = "new";
                else { _armed = ""; _runner.StartNewGame(); _panel = Panel.None; }
            }
            y += 40;
            DrawSoundSliders(x, y, w);
        }

        /// <summary>Four volume sliders (Master, Music, Ambience, Effects). The M key mutes everything.</summary>
        private void DrawSoundSliders(float x, float y, float w)
        {
            AudioDirector a = AudioDirector.Instance;
            if (a == null) return;
            LblStyle(x, y, w, a.Muted ? "Sound (muted, press M)" : "Sound (M mutes)", _labelBold);
            y += 26;
            string[] names = { "Master", "Music", "Ambience", "Effects" };
            float[] vals = { a.Master, a.MusicVolume, a.AmbienceVolume, a.EffectsVolume };
            for (int i = 0; i < 4; i++)
            {
                Small(x, y + 2, 90, names[i]);
                float v = GUI.HorizontalSlider(R(x + 96, y + 6, 250, 16), vals[i], 0f, 1f);
                Small(x + 356, y + 2, 50, Mathf.RoundToInt(v * 100f) + "%");
                if (Mathf.Abs(v - vals[i]) > 0.0001f)
                {
                    if (i == 0) a.Master = v;
                    else if (i == 1) a.MusicVolume = v;
                    else if (i == 2) a.AmbienceVolume = v;
                    else a.EffectsVolume = v;
                }
                y += 24;
            }
        }


        // ------------------------------------------------------------------ staff and hours

        // lowest y a list may reach: the panels end at 708, the end-of-day window keeps room for its buttons
        private float _maxListY = 600f;

        private static string[] SortNames = { "Name", "Cook", "Service", "Charm", "Wage" };

        private static double SortKey(Employee e, int sort)
        {
            switch (sort)
            {
                case 1: return e.Cook;
                case 2: return e.Service;
                case 3: return e.Charm;
                case 4: return e.Wage;
                default: return 0;
            }
        }

        private List<Employee> Sorted(List<Employee> src)
        {
            List<Employee> l = new List<Employee>(src);
            int sort = _staffSort;
            bool down = _staffSortDown;
            l.Sort((a, b) =>
            {
                int c = sort == 0 ? string.CompareOrdinal(a.Name, b.Name) : SortKey(a, sort).CompareTo(SortKey(b, sort));
                if (c == 0) c = string.CompareOrdinal(a.Name, b.Name);
                return down ? -c : c;
            });
            return l;
        }

        private void DrawSortButtons(float x, float y)
        {
            Small(x, y + 4, 40, "Sort");
            for (int i = 0; i < SortNames.Length; i++)
            {
                string t = SortNames[i] + (_staffSort == i ? (_staffSortDown ? " v" : " ^") : "");
                if (Btn(x + 44 + i * 86, y, 82, 26, t, true, _staffSort == i))
                {
                    if (_staffSort == i) _staffSortDown = !_staffSortDown;
                    else { _staffSort = i; _staffSortDown = false; }
                }
            }
        }

        // ---- regulars (RULES §12): sortable list (the corner five and the street regulars you have met) + the day's guest comments

        private static readonly string[] RegSortNames = { "Time", "Name", "Hearts", "Visits" };

        private string HeartsText(int n) { return new string('*', n) + new string('-', Balance.Regulars.MaxHearts - n); }

        private void DrawRegularsPanel(float x, float y, float w, bool endOfDay)
        {
            Simulation sim = Sim;
            RegularBook book = sim.State.Regulars;
            LblStyle(x, y, 260, "Regulars", _title);
            Lbl(x + 260, y, w - 260, book.MetCount + " of " + book.All.Count + " met  |  " + book.Friends + " at 4+ hearts");
            y += 34;
            Small(x, y + 4, 40, "Sort");
            for (int i = 0; i < RegSortNames.Length; i++)
            {
                string t = RegSortNames[i] + (_regSort == i ? (_regSortDown ? " v" : " ^") : "");
                if (Btn(x + 44 + i * 86, y, 82, 26, t, true, _regSort == i))
                {
                    if (_regSort == i) _regSortDown = !_regSortDown;
                    else { _regSort = i; _regSortDown = _regSort == 2 || _regSort == 3; }
                }
            }
            y += 34;
            List<Regular> list = book.All.FindAll(r => r.Def.Street == null || r.Met);   // step 4.5b: unmet street people would not fit this old panel
            int sortKey = _regSort;
            bool down = _regSortDown;
            list.Sort(delegate (Regular a, Regular b)
            {
                int c;
                if (sortKey == 1) c = string.CompareOrdinal(a.Name, b.Name);
                else if (sortKey == 2) c = a.Hearts.CompareTo(b.Hearts);
                else if (sortKey == 3) c = a.Visits.CompareTo(b.Visits);
                else c = a.Def.ArriveMinute.CompareTo(b.Def.ArriveMinute);
                return down ? -c : c;
            });
            for (int i = 0; i < list.Count; i++)
            {
                Regular r = list[i];
                string today;
                if (r.Note.Length > 0) today = r.Note;
                else if (r.Plan && !r.Came) today = "Expected about " + GameClock.Format(r.ArriveAt);
                else today = r.Came ? "Here today" : "Not coming today";
                if (endOfDay && r.Note.Length == 0) today = r.Came ? "Came" : (r.Plan ? "Did not make it" : "Not today");
                if (r.Met)
                {
                    LblStyle(x, y, w, r.Name + "   " + HeartsText(r.Hearts) + "  (" + r.Hearts + "/5)   visits " + r.Visits, _labelBold);
                    Small(x, y + 22, w, "Usual: " + sim.UsualText(r.Def) + "  |  about " + GameClock.Format(r.Def.ArriveMinute) + "  |  cares about: " + RegularCatalog.CaresText(r.Def.Cares) + "  |  " + sim.FavSeatText(r.Def));
                }
                else
                {
                    LblStyle(x, y, w, "???   " + HeartsText(0) + "   not met yet", _labelBold);
                    Small(x, y + 22, w, "Comes about " + GameClock.Format(r.Def.ArriveMinute) + ". Serve them or greet them to get to know them.");
                }
                Small(x, y + 40, w, "Today: " + today);
                y += 64;
            }
            Wrap(x, y + 4, w, 90, "They come most days around the same time and order their usual. Leave them happy (4 stars or more) and friendship grows, a bad visit costs a heart. Click Greet over a regular in line: +1 heart per visit. Have their usual ready in the warmer for a bigger bonus. Friends with 4+ hearts bring more passersby.");
            if (endOfDay && sim.LastReport != null)
            {
                float cy = y + 96;
                LblStyle(x, cy, w, "Guest comments", _labelBold);
                cy += 26;
                int shown = 0;
                List<GuestComment> cs = sim.LastReport.Comments;
                for (int pass = 0; pass < 2 && shown < 2; pass++)
                {
                    for (int i = 0; i < cs.Count && shown < 2; i++)
                    {
                        if ((pass == 0) != cs[i].Note) continue;
                        string head = cs[i].Note ? "(note) " : new string('*', cs[i].Stars) + " ";
                        Small(x, cy, w, head + cs[i].Name + ": " + cs[i].Text);
                        cy += 20;
                        shown++;
                    }
                }
                if (shown == 0) Small(x, cy, w, "No guest feedback today.");
            }
        }

        // ---- goals, chapters and achievements (RULES §17, §18)

        private static readonly string[] AchSortNames = { "List", "Name", "Day" };

        private void DrawGoalsPanel(float x, float y, float w)
        {
            Simulation sim = Sim;
            LblStyle(x, y, 200, "Goals", _title);
            string title = sim.PlayerTitle.Length > 0 ? "  |  Title: " + sim.PlayerTitle : "";
            Lbl(x + 200, y, w - 200, "Chapter " + Mathf.Min(ProgressCatalog.Chapters.Length, sim.State.ChaptersCompleted + 1) + " of " + ProgressCatalog.Chapters.Length + title);
            y += 34;
            string[] names = { "Chapters", "Achievements (" + sim.Progress.EarnedCount + "/" + ProgressCatalog.Achievements.Length + ")", "Rival" };
            float[] widths = { 110, 190, 90 };
            float tx = x;
            for (int i = 0; i < names.Length; i++)
            {
                if (Btn(tx, y, widths[i], 28, names[i], true, (int)_goalsTab == i)) _goalsTab = (GoalsTab)i;
                tx += widths[i] + 6;
            }
            y += 36;
            if (_goalsTab == GoalsTab.Chapters) DrawChapters(x, y, w);
            else if (_goalsTab == GoalsTab.Achievements) DrawAchievements(x, y, w);
            else DrawRivalPanel(x, y, w);
        }

        private void DrawChapters(float x, float y, float w)
        {
            Simulation sim = Sim;
            for (int c = 0; c < ProgressCatalog.Chapters.Length; c++)
            {
                ChapterDef ch = ProgressCatalog.Chapters[c];
                bool done = c < sim.State.ChaptersCompleted;
                bool open = c <= sim.State.ChaptersCompleted;
                LblStyle(x, y, w, (done ? "[done] " : open ? "" : "[locked] ") + "Chapter " + (c + 1) + ": " + ch.Name + "   |   Reward: " + ch.RewardText, open ? _labelBold : _labelSmall);
                y += 26;
                for (int i = 0; i < ch.Goals.Length; i++)
                {
                    GoalDef g = ch.Goals[i];
                    string skipped = !done && !sim.Progress.GoalDone(g.Id) ? sim.GoalSkipReason(g.Id) : null;
                    bool ok = done || sim.Progress.GoalDone(g.Id) || skipped != null;
                    double v = ok ? g.Target : Math.Max(0.0, Math.Min(g.Target, open ? g.Value(sim) : 0.0));
                    string amount = open ? (g.Money ? M(v) + " / " + M(g.Target) : Mathf.FloorToInt((float)v) + " / " + g.Target) : "";
                    LblStyle(x + 10, y, w - 150, (ok ? "[x] " : "[ ] ") + g.Text, ok ? _label : _labelSmall);
                    GUI.Label(R(x + w - 140, y, 130, 26), amount, _labelRight);
                    Fill(R(x + 10, y + 24, w - 20, 5), new Color(0.2f, 0.2f, 0.25f, 1f));
                    Fill(R(x + 10, y + 24, (float)((w - 20) * (v / g.Target)), 5), ok ? Good : new Color(0.9f, 0.7f, 0.25f, 1f));
                    y += 34;
                }
                y += 6;
            }
            Wrap(x, y, w, 60, "Chapters unlock one after another. Finish every goal in a chapter to collect its reward. Goals stay ticked once reached. Chapter 2 also brings 5% more guests for good and is what the bigger venue needs.");
        }

        private void DrawAchievements(float x, float y, float w)
        {
            Simulation sim = Sim;
            Small(x, y + 4, 40, "Show");
            string[] fn = { "All", "Earned", "Not yet" };
            for (int i = 0; i < fn.Length; i++) if (Btn(x + 44 + i * 86, y, 82, 26, fn[i], true, (int)_achFilter == i)) _achFilter = (AchFilter)i;
            Small(x + 320, y + 4, 40, "Sort");
            for (int i = 0; i < AchSortNames.Length; i++)
            {
                string t = AchSortNames[i] + (_achSort == i && i > 0 ? (_achSortDown ? " v" : " ^") : "");
                if (Btn(x + 364 + i * 66, y, 62, 26, t, true, _achSort == i))
                {
                    if (_achSort == i) _achSortDown = !_achSortDown;
                    else { _achSort = i; _achSortDown = false; }
                }
            }
            y += 34;
            List<AchievementDef> list = new List<AchievementDef>();
            for (int i = 0; i < ProgressCatalog.Achievements.Length; i++)
            {
                AchievementDef a = ProgressCatalog.Achievements[i];
                bool earned = sim.Progress.Earned(a.Id);
                if (_achFilter == AchFilter.Earned && !earned) continue;
                if (_achFilter == AchFilter.NotYet && earned) continue;
                list.Add(a);
            }
            Progress prog = sim.Progress;
            int sortKey = _achSort;
            bool down = _achSortDown;
            if (sortKey != 0)
            {
                list.Sort(delegate (AchievementDef a, AchievementDef b)
                {
                    int c = sortKey == 1 ? string.CompareOrdinal(a.Name, b.Name) : prog.EarnedDay(a.Id).CompareTo(prog.EarnedDay(b.Id));
                    return down ? -c : c;
                });
            }
            float rowH = 38;
            int maxRows = Mathf.Max(3, (int)((600f - y) / rowH));
            for (int i = 0; i < list.Count && i < maxRows; i++)
            {
                AchievementDef a = list[i];
                int day = prog.EarnedDay(a.Id);
                LblStyle(x, y, w - 100, (day > 0 ? "[x] " : "[ ] ") + a.Name + (a.Available ? "" : "  (coming later)"), day > 0 ? _labelBold : _labelSmall);
                if (day > 0) GUI.Label(R(x + w - 100, y, 96, 22), "Day " + day, _labelRight);
                Small(x + 24, y + 18, w - 24, a.Description);
                y += rowH;
            }
            if (list.Count > maxRows) Small(x, y, w, "and " + (list.Count - maxRows) + " more (use the filters)");
        }

        // ---- the rival (RULES §13)

        private void DrawRivalPanel(float x, float y, float w)
        {
            Simulation sim = Sim;
            Rival rv = sim.State.Rival;
            LblStyle(x, y, w, Rival.ShopName, _title);
            y += 36;
            if (!rv.Active)
            {
                Wrap(x, y, w, 80, rv.Announced
                    ? Rival.ShopName + " opens across the street on day " + rv.OpensDay + "."
                    : "No rival yet. Word is someone wants to open a stand across the street. Expect them within your first week.");
                return;
            }
            bool eod = sim.Phase == DayPhase.Midnight;
            double me = sim.MyAppeal(false);
            double steal = sim.RivalStealChance;
            float colW = w * 0.5f - 10;
            float lx = x, rx = x + colW + 20, ly = y, ry = y;
            LblStyle(lx, ly, colW, "Your stand", _labelBold); ly += 26;
            ly = Row(lx, ly, colW, "Hot dog price", M(sim.State.Prices.Get(Catalog.HotDog)), false);
            ly = Row(lx, ly, colW, "Rating (last 3 days)", sim.Reputation.ToString("0.0") + " stars", false);
            ly = Row(lx, ly, colW, "Appeal", me.ToString("0.00"), false);
            LblStyle(rx, ry, colW, Rival.ShopName, _labelBold); ry += 26;
            ry = Row(rx, ry, colW, "Hot dog price", M(rv.Price), false);
            ry = Row(rx, ry, colW, "Rating", (rv.Known ? "" : "about ") + rv.ShownRating.ToString("0.0") + " stars", false);
            ry = Row(rx, ry, colW, "Signature dish", rv.Signature == null ? "none yet" : rv.Signature + (rv.SignatureToday ? " (on today)" : " (not today)"), false);
            ry = Row(rx, ry, colW, "Shared lunch special", rv.PactDays > 0 ? "on, " + rv.PactDays + " day(s) left" : "no", false);
            ry = Row(rx, ry, colW, "Appeal", rv.Appeal.ToString("0.00"), false);
            y = Mathf.Max(ly, ry) + 8;
            Rect bar = R(x, y, w, 14);
            Fill(bar, new Color(0.2f, 0.2f, 0.25f, 1f));
            Fill(R(x, y, (float)(w * Math.Min(1.0, steal / 0.56)), 14), new Color(0.9f, 0.45f, 0.25f, 1f));
            y += 20;
            y = Row(x, y, w, "Interested guests who go to him right now", Mathf.RoundToInt((float)(steal * 100)) + "%", false);
            y = Row(x, y, w, "Went to " + Rival.ShopName + " today", (eod && sim.LastReport != null ? sim.LastReport.WentToRival : sim.Stats.WentToRival).ToString(), false);
            y = Row(x, y, w, "Days won / lost, streak", rv.Wins + " / " + rv.Losses + ", " + rv.Streak + " in a row (best " + rv.BestStreak + ")", false);
            y = Row(x, y, w, "Marco's mood", HeartsText(rv.Mood), false);
            Wrap(x, y + 6, w, 130, "Each night the stand with the higher appeal wins the day. Your appeal is your rating (today's counts once you have 5 ratings), minus a penalty when your hot dog costs more than his, plus a little for a bigger menu and for specials. His signature dish adds 0.25 on the days it is on. The lunch rush is where he hurts most. Regulars stay loyal unless their friendship drops to 1 heart or less. When you beat him he cuts prices or tries a new dish; when he wins he gets greedy.");
        }

        /// <summary>The end-of-day paper, "The Daily Bite" (RULES §19).</summary>
        private void DrawNewsTab(DayReport r, float x, float y, float w)
        {
            LblStyle(x, y, w, "The Daily Bite", _title);
            y += 38;
            for (int i = 0; i < r.News.Count; i++)
            {
                NewsStory n = r.News[i];
                Small(x, y, w, n.Section.ToUpperInvariant());
                LblStyle(x, y + 18, w, n.Headline, _labelBold);
                float h = Mathf.Max(44f, 20f * Mathf.Ceil(n.Text.Length / 78f));
                Wrap(x, y + 42, w, h, n.Text);
                y += 46 + h;
            }
        }

        /// <summary>The window for a manager moment (the game is paused while it is open).</summary>
        private void DrawMoment(float vw)
        {
            Moment m = Sim.PendingMoment;
            if (m == null) return;
            float ww = 560, wh = 200 + m.Options.Count * 56;
            float wx = (vw - ww) * 0.5f, wy = 150;
            Fill(R(0, 0, vw, VH), new Color(0f, 0f, 0f, 0.35f));
            Fill(R(wx, wy, ww, wh), PanelColor);
            LblStyle(wx + 16, wy + 10, ww - 32, m.Title, _title);
            Wrap(wx + 16, wy + 46, ww - 32, 100, m.Text);
            float by = wy + 150;
            for (int i = 0; i < m.Options.Count; i++)
            {
                MomentOption o = m.Options[i];
                if (Btn(wx + 16, by, ww - 32, 30, o.Label, o.DisabledReason == null)) { Sim.ChooseMoment(i); return; }
                Small(wx + 20, by + 30, ww - 40, o.DisabledReason != null ? o.DisabledReason : o.Detail);
                by += 56;
            }
        }

        /// <summary>Step 8.1: a story card in the old panel (the game is paused while it is up).</summary>
        private void DrawStory(float vw)
        {
            Sim.StoryHold = _panel != Panel.None;
            StoryCardView v = Sim.StoryCardNow;
            if (v == null || Sim.PendingMoment != null) return;
            float ww = 560, wh = 260 + v.Options.Count * 56;
            float wx = (vw - ww) * 0.5f, wy = 150;
            Fill(R(0, 0, vw, VH), new Color(0f, 0f, 0f, 0.35f));
            Fill(R(wx, wy, ww, wh), PanelColor);
            LblStyle(wx + 16, wy + 10, ww - 32, v.Title, _title);
            Wrap(wx + 16, wy + 46, ww - 32, 100, v.Reply ?? v.Text);
            float by = wy + 150;
            if (v.Reply != null) { if (Btn(wx + 16, by, ww - 32, 30, "Nice", true)) Sim.CloseStory(); return; }
            for (int i = 0; i < v.Options.Count; i++)
            {
                MomentOption o = v.Options[i];
                if (Btn(wx + 16, by, ww - 32, 30, o.Label, o.DisabledReason == null)) { Sim.ChooseStory(i); return; }
                Small(wx + 20, by + 30, ww - 40, o.DisabledReason != null ? o.DisabledReason : o.Detail);
                by += 56;
            }
            if (Btn(wx + 16, by, ww - 32, 30, "Not now", true)) Sim.SkipStory();
        }

        private void DrawStaffPanel(float x, float y, float w)
        {
            Simulation sim = Sim;
            LblStyle(x, y, 260, "Staff", _title);
            Lbl(x + 260, y, w - 260, sim.TeamCount + " / " + sim.TeamMax + " on the team");
            y += 34;
            if (Btn(x, y, 130, 28, "Team", true, _staffTab == StaffTab.Team)) _staffTab = StaffTab.Team;
            if (Btn(x + 136, y, 170, 28, "Available to hire" + (sim.Staff.Applicants.Count > 0 ? " (" + sim.Staff.Applicants.Count + ")" : ""), true, _staffTab == StaffTab.Hire)) _staffTab = StaffTab.Hire;
            y += 34;
            DrawSortButtons(x, y);
            y += 34;
            _maxListY = sim.Phase == DayPhase.Midnight ? 560f : 640f;
            if (_staffTab == StaffTab.Team) DrawTeamList(x, y, w);
            else DrawHireList(x, y, w);
        }

        private string StatusText(Employee e)
        {
            Simulation sim = Sim;
            int hour = Mathf.Min(23, (int)Math.Floor(sim.Clock.Hour));
            if (sim.Phase == DayPhase.Open && sim.Staff.IsOnDuty(e, hour, sim.HasFryer)) return e.Tired ? "On duty, tired" : "On duty";
            return "Off";
        }

        private void DrawTeamList(float x, float y, float w)
        {
            Simulation sim = Sim;
            List<Employee> list = Sorted(sim.Staff.People);
            float rowH = 62;
            int maxRows = Mathf.Max(2, (int)((_maxListY - y) / rowH));
            if (list.Count > maxRows) Small(x, _maxListY, w, "and " + (list.Count - maxRows) + " more (sort or let someone go to see them)");
            for (int i = 0; i < list.Count && i < maxRows; i++)
            {
                Employee e = list[i];
                int hrs = sim.Staff.Schedule.HoursOf(e.Id);
                LblStyle(x, y, w - 110, e.Name + "  -  " + e.Role, _labelBold);
                Small(x, y + 22, w, "Cook " + e.Cook + "  Service " + e.Service + "  Charm " + e.Charm + "  |  " + StaffCatalog.QuirkName(e.Quirk));
                Small(x, y + 40, w, (e.Wage > 0 ? M(e.Wage) + "/h" : "Unpaid") + "  |  " + hrs + "/" + Balance.Staff.MaxHoursPerDay + " h  |  " + StatusText(e));
                string reason = sim.LetGoBlockReason(e.Id);
                if (!e.IsRelative && !e.IsTemp && Btn(x + w - 100, y + 6, 96, 30, "Let go", reason == null)) sim.LetGo(e.Id);
                y += rowH;
            }
            y += 6;
            Wrap(x, y, w, 120, "Cooking sets grill speed, Service sets order speed, Charm lifts ratings. Team limit: 1 person per piece of equipment per shift ("
                + sim.StationCount + " stations x " + sim.Shifts + " shift" + (sim.Shifts > 1 ? "s" : "") + " for your planned " + sim.PlannedHours.ToString("0.#")
                + " open hours). Shortening your hours never fires anyone; you just cannot hire until you are under the limit. Put people on the schedule in Hours.");
        }

        private void DrawHireList(float x, float y, float w)
        {
            Simulation sim = Sim;
            // job ads
            Small(x, y, w, "Reputation " + sim.Reputation.ToString("0.0") + " (last 3 days): better ratings bring better applicants.");
            y += 24;
            float aw = Mathf.Min(200f, w / StaffCatalog.Ads.Length);   // step 5.2: four ads
            for (int i = 0; i < StaffCatalog.Ads.Length; i++)
            {
                AdDef ad = StaffCatalog.Ads[i];
                string reason = sim.AdBlockReason(ad.Id);
                if (Btn(x + i * aw, y, aw - 6, 30, ad.Name + (ad.Cost > 0 ? " " + M(ad.Cost) : " (free)"), reason == null)) sim.RunAd(ad.Id);
            }
            y += 34;
            if (sim.Staff.PendingAdId != "") Small(x, y, w, StaffCatalog.Ad(sim.Staff.PendingAdId).Name + " is running. Applicants arrive tomorrow morning.");
            else Small(x, y, w, "One ad at a time. Applicants arrive the next morning and leave after 3 days.");
            y += 28;

            List<Employee> list = Sorted(sim.Staff.Applicants);
            if (list.Count == 0)
            {
                Wrap(x, y, w, 60, "No applicants right now. Run a job ad above.");
                return;
            }
            int maxHire = Mathf.Max(1, (int)((_maxListY - y) / 62f));
            if (list.Count > maxHire) Small(x, _maxListY, w, "and " + (list.Count - maxHire) + " more (sort to see them)");
            for (int i = 0; i < list.Count && i < maxHire; i++)
            {
                Employee e = list[i];
                LblStyle(x, y, w - 110, e.Name + "  -  " + e.Role + "  (" + e.Personality + ")", _labelBold);
                Small(x, y + 22, w, "Cook " + e.Cook + "  Service " + e.Service + "  Charm " + e.Charm + "  |  " + StaffCatalog.QuirkName(e.Quirk));
                Small(x, y + 40, w, M(e.Wage) + "/h (" + M(e.Wage * 8) + " for 8h)  |  leaves in " + e.DaysLeft + "d");
                string reason = sim.HireBlockReason(e.Id);
                if (Btn(x + w - 100, y + 6, 96, 30, "Hire", reason == null, reason == null)) { sim.Hire(e.Id); break; }
                y += 62;
            }
            if (sim.TeamCount >= sim.TeamMax) Wrap(x, y + 4, w, 60, "Team is full (" + sim.TeamMax + "): plan longer hours, buy equipment or move to a bigger venue for more.");
        }

        private static Color PersonColor(string id)
        {
            int h = 17;
            for (int i = 0; i < id.Length; i++) h = h * 31 + id[i];
            float hue = ((h & 0x7fffffff) % 360) / 360f;
            return Color.HSVToRGB(hue, 0.45f, 0.75f);
        }

        private void DrawHoursPanel(float x, float y, float w)
        {
            Simulation sim = Sim;
            Roster roster = sim.Staff;
            LblStyle(x, y, 260, "Hours and schedule", _title);
            y += 34;

            // opening / closing
            Lbl(x, y, 70, "Opens");
            LblStyle(x + 70, y, 70, GameClock.Format(sim.Clock.PlannedOpenMinute), _labelBold);
            int op = sim.Clock.PlannedOpenMinute / 60;
            if (Btn(x + 140, y, 36, 26, "-", op > 0)) sim.SetOpenHour(op - 1);
            if (Btn(x + 180, y, 36, 26, "+", op < 11)) sim.SetOpenHour(op + 1);
            Lbl(x + 240, y, 80, "Closes");
            LblStyle(x + 320, y, 70, GameClock.Format(sim.Clock.WantedCloseMinute), _labelBold);
            int cl = sim.Clock.WantedCloseMinute / 60;
            if (Btn(x + 390, y, 36, 26, "-", cl > Balance.Time.EarliestCloseHour)) sim.SetCloseHour(cl - 1);
            if (Btn(x + 430, y, 36, 26, "+", cl < 24)) sim.SetCloseHour(cl + 1);
            Small(x + 480, y + 2, w - 480, "staff until " + GameClock.Format(sim.MaxCloseHour * 60));
            y += 30;
            Small(x, y, w, "Opening time changes apply tomorrow. Closing is cut back each morning to the hours someone is scheduled.");
            y += 26;

            // who to paint
            Small(x, y + 4, 110, "Pick a person:");
            float bx = x + 112;
            if (_brush != "" && roster.Find(_brush) == null) _brush = "";
            for (int i = 0; i < roster.People.Count; i++)
            {
                Employee e = roster.People[i];
                if (Btn(bx, y, 100, 28, e.Name + " " + roster.Schedule.HoursOf(e.Id) + "h", true, _brush == e.Id)) _brush = _brush == e.Id ? "" : e.Id;
                bx += 104;
                if (bx + 100 > x + w && i < roster.People.Count - 1) { bx = x + 112; y += 32; }
            }
            y += 36;
            if (Btn(x, y, 150, 28, "Auto-fill", true)) { sim.AutoFillSchedule(); _hoursHint = "Filled the empty hours: grill first, then counter, then fryer."; }
            if (Btn(x + 156, y, 200, 28, "Clear picked person", _brush != "")) { sim.ClearShiftsOf(_brush); _hoursHint = ""; }
            y += 38;

            // the grid
            float labelW = 74f;
            float cell = (w - labelW) / Schedule.Hours;
            int now = sim.Phase == DayPhase.Open ? Mathf.Min(23, (int)Math.Floor(sim.Clock.Hour)) : -1;
            for (int h = 0; h < Schedule.Hours; h++)
            {
                Rect hr = R(x + labelW + h * cell, y, cell, 20f);
                GUI.Label(hr, h.ToString("00"), _bubbleWhite());
            }
            y += 22;
            int openH = sim.Clock.OpenMinute / 60, closeH = sim.Clock.CloseMinute / 60;
            Lbl(x, y, labelW, "Open");
            for (int h = 0; h < Schedule.Hours; h++)
            {
                bool isOpen = h >= openH && h < closeH;
                Fill(R(x + labelW + h * cell + 1, y + 3, cell - 2, 18f), isOpen ? new Color(0.35f, 0.75f, 0.45f, 0.9f) : new Color(0.2f, 0.2f, 0.22f, 0.9f));
            }
            y += 28;
            string[] rows = sim.HoursRows();
            for (int s = 0; s < rows.Length; s++)
            {
                string st = rows[s];
                bool exists = st != Stations.Fryer || sim.HasFryer;
                LblStyle(x, y, labelW, Stations.Label(st) + (exists ? "" : " (locked)"), exists ? _label : _labelSmall);
                for (int h = 0; h < Schedule.Hours; h++)
                {
                    Rect r = R(x + labelW + h * cell + 1, y + 1, cell - 2, 30f);
                    string id = roster.Schedule.At(st, h);
                    Employee occ = id == "" ? null : roster.Find(id);
                    Color c = occ != null ? PersonColor(occ.Id) : new Color(0.17f, 0.18f, 0.2f, 1f);
                    if (!exists) c = new Color(0.1f, 0.1f, 0.1f, 1f);
                    Color prevBg = GUI.backgroundColor;
                    GUI.backgroundColor = h == now ? Color.Lerp(c, Color.white, 0.4f) : c;
                    string label = occ == null ? "" : (occ.Name.Length > 2 ? occ.Name.Substring(0, 2) : occ.Name);
                    bool clicked = GUI.Button(r, label, _bubble);
                    GUI.backgroundColor = prevBg;
                    if (clicked && exists) ClickCell(sim, st, h, id);
                }
                y += 34;
            }
            // wages per hour
            Lbl(x, y, labelW, "Wages/h");
            for (int h = 0; h < Schedule.Hours; h++)
            {
                double wg = roster.WagesPerHour(h, sim.HasFryer);
                if (wg > 0) GUI.Label(R(x + labelW + h * cell - 2, y, cell + 4, 22f), wg.ToString(wg % 1 == 0 ? "0" : "0.##"), _bubbleWhite());
            }
            y += 30;
            if (_hoursHint != "") Wrap(x, y, w, 50, _hoursHint);
            else Wrap(x, y, w, 70, "Pick a person, then click an hour to put them on that station. Click a filled hour to empty it. Max 8 hours a day each; after 6 hours people get tired (15% slower). Night hours (00:00-06:00) pay 1.5x and everyone except Night owls works 10% slower. Your relative only works 09:00-17:00 and is unpaid.");
        }

        private GUIStyle _bubbleWhiteStyle;
        private GUIStyle _bubbleWhite()
        {
            if (_bubbleWhiteStyle == null || _bubbleWhiteStyle.fontSize != _bubble.fontSize)
            {
                _bubbleWhiteStyle = new GUIStyle(_bubble);
                _bubbleWhiteStyle.normal.textColor = new Color(0.8f, 0.82f, 0.86f);
            }
            return _bubbleWhiteStyle;
        }

        private void ClickCell(Simulation sim, string station, int hour, string current)
        {
            if (current != "" && current == _brush) { sim.ClearShift(station, hour); _hoursHint = ""; return; }
            if (_brush == "")
            {
                if (current != "") { sim.ClearShift(station, hour); _hoursHint = ""; }
                else _hoursHint = "Pick a person first.";
                return;
            }
            string reason = sim.ShiftBlockReason(station, hour, _brush);
            if (reason != null) { _hoursHint = reason; return; }
            sim.SetShift(station, hour, _brush);
            _hoursHint = "";
        }

        // ------------------------------------------------------------------ end of day

        private void DrawEndOfDay(float vw)
        {
            Simulation sim = Sim;
            DayReport r = sim.LastReport;
            if (r == null) return;
            float ww = 780, wh = 640;
            float wx = Mathf.Max(8f, (vw - ww) * 0.5f), wy = 82;
            Fill(R(wx, wy, ww, wh), PanelColor);
            LblStyle(wx + 16, wy + 8, ww - 32, "Day " + r.Day + " is over", _title);

            // tabs
            string[] tabs = { "Report", "Restock", "Kitchen", "Staff", "Hours", "Bank", "Regulars", "Rival", "News" };
            for (int i = 0; i < tabs.Length; i++)
            {
                if (Btn(wx + 16 + i * 83, wy + 46, 80, 32, tabs[i], true, (int)_eodTab == i)) _eodTab = (EodTab)i;
            }

            float cx = wx + 16, cy = wy + 90, cw = ww - 32;
            switch (_eodTab)
            {
                case EodTab.Report: DrawReport(r, cx, cy, cw); break;
                case EodTab.Restock: DrawOrderTab(cx, cy, cw); break;
                case EodTab.Kitchen: DrawKitchenPanel(cx, cy, cw); break;
                case EodTab.Staff: DrawStaffPanel(cx, cy, cw); break;
                case EodTab.Hours: DrawHoursPanel(cx, cy, cw); break;
                case EodTab.Bank: DrawBankPanel(cx, cy, cw); break;
                case EodTab.Regulars: DrawRegularsPanel(cx, cy, cw, true); break;
                case EodTab.Rival: DrawRivalPanel(cx, cy, cw); break;
                case EodTab.News: DrawNewsTab(r, cx, cy, cw); break;
            }

            // open tomorrow
            bool can = sim.CanStartNextDay;
            if (Btn(wx + ww - 236, wy + wh - 50, 220, 40, "Open tomorrow", can, can))
            {
                _eodTab = EodTab.Report;
                sim.StartNextDay();
            }
            if (!can) LblStyle(wx + 16, wy + wh - 48, ww - 270, "The order costs more than your cash.", _labelRed);
            else if (sim.OrderTotal() <= 0) Small(wx + 16, wy + wh - 44, ww - 270, "Tip: order stock in the Restock tab first.");
        }

        private void DrawReport(DayReport r, float x, float y, float w)
        {
            float colW = w * 0.5f - 10;
            float lx = x, rx = x + colW + 20;
            float ly = y, ry = y;

            LblStyle(lx, ly, colW, "Money", _labelBold); ly += 28;
            ly = Row(lx, ly, colW, "Opening cash", M(r.OpenCash), false);
            ly = Row(lx, ly, colW, "Sales", "+" + M(r.Sales), false);
            if (r.StandSales > 0) ly = Row(lx, ly, colW, "Stand sales", "+" + M(r.StandSales), false);
            if (r.Rent > 0) ly = Row(lx, ly, colW, "Rent", "-" + M(r.Rent), false);
            if (r.Upkeep > 0) ly = Row(lx, ly, colW, "Building upkeep", "-" + M(r.Upkeep), false);
            if (r.Wages > 0) ly = Row(lx, ly, colW, "Wages", "-" + M(r.Wages), false);
            if (r.RushDeliveries > 0) ly = Row(lx, ly, colW, "Rush deliveries", "-" + M(r.RushDeliveries), false);
            if (r.OtherSpending > 0) ly = Row(lx, ly, colW, "Other (moments, rival's hot dog)", "-" + M(r.OtherSpending), false);
            if (r.ExtraIncome > 0) ly = Row(lx, ly, colW, "Tips and fees (moments)", "+" + M(r.ExtraIncome), false);
            if (r.Rewards > 0) ly = Row(lx, ly, colW, "Rewards (chapters, tutorial)", "+" + M(r.Rewards), false);
            if (r.AdsAndEquipment > 0) ly = Row(lx, ly, colW, "Ads and equipment", "-" + M(r.AdsAndEquipment), false);
            if (r.Borrowed > 0) ly = Row(lx, ly, colW, "Borrowed", "+" + M(r.Borrowed), false);
            if (r.LoanPayment > 0) ly = Row(lx, ly, colW, "Loan payment", "-" + M(r.LoanPayment), false);
            if (r.FranchiseFees > 0) ly = Row(lx, ly, colW, "Franchise fees", "+" + M(r.FranchiseFees), false);   // step 5.5
            if (r.FranchiseSigned > 0) ly = Row(lx, ly, colW, "Franchises signed", "+" + M(r.FranchiseSigned), false);
            if (r.Property + r.FranchiseSigned != 0) ly = Row(lx, ly, colW, "Building", (r.Property + r.FranchiseSigned > 0 ? "-" : "+") + M(System.Math.Abs(r.Property + r.FranchiseSigned)), false);
            ly = Row(lx, ly, colW, "Closing cash", M(r.CloseCash), r.CloseCash < 0);
            if (r.FranchiseLine.Length > 0) ly = RowSmall(lx, ly, colW, r.FranchiseLine);
            if (r.RestockPaidLastNight > 0) ly = RowSmall(lx, ly, colW, "(stock bought last night: " + M(r.RestockPaidLastNight) + ", already paid)");
            ly = RowSmall(lx, ly, colW, "Stock used, at cost: " + M(r.StockUsedAtCost));
            if (r.LoanOwed > 0) ly = RowSmall(lx, ly, colW, "Still owed to the bank: " + M(r.LoanOwed));

            LblStyle(rx, ry, colW, "Guests", _labelBold); ry += 28;
            ry = Row(rx, ry, colW, "Served", r.Served + " of " + r.Passersby + " passersby", false);
            ry = Row(rx, ry, colW, "Left the line", r.LeftInLine.ToString(), false);
            ry = Row(rx, ry, colW, "Line too long", r.LineTooLong.ToString(), false);
            ry = Row(rx, ry, colW, "Sold out", r.SoldOut.ToString(), false);
            if (r.RivalActive) ry = Row(rx, ry, colW, "Went to " + Rival.ShopName, r.WentToRival.ToString(), false);
            if (Sim.HasSign) ry = Row(rx, ry, colW, "Noticed the sign", r.SignNoticed.ToString(), false);
            ry = Row(rx, ry, colW, "Rating today", r.AverageRating > 0 ? Stars(r.AverageRating) : "no ratings", false);
            ry = Row(rx, ry, colW, "Reputation", r.Reputation.ToString("0.0") + " (last 3 days)", false);
            StringBuilder sb = new StringBuilder("Stars: ");
            for (int s = 5; s >= 1; s--) sb.Append(s).Append("=").Append(r.StarCounts[s]).Append("  ");
            ry = RowSmall(rx, ry, colW, sb.ToString());
            ry = RowSmall(rx, ry, colW, "Best day so far: " + r.BestDayServed + " served");

            float by = Mathf.Max(ly, ry) + 10;
            // items sold + stock left
            StringBuilder sold = new StringBuilder("Sold: ");
            StringBuilder left = new StringBuilder("Left on shelf: ");
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef d = Catalog.Items[i];
                if (!Sim.OwnsItem(d.Id)) continue;
                int n;
                r.SoldByItem.TryGetValue(d.Id, out n);
                sold.Append(d.Name).Append(" ").Append(n).Append("   ");
                left.Append(d.Name).Append(" ").Append(r.StockLeft[d.Id]).Append("   ");
            }
            int chili, loaded;
            r.SoldByItem.TryGetValue(Catalog.SpecialDog, out chili);
            r.SoldByItem.TryGetValue(Catalog.SpecialFries, out loaded);
            if (chili > 0) sold.Append("Chili dog ").Append(chili).Append("   ");
            if (loaded > 0) sold.Append("Loaded fries ").Append(loaded).Append("   ");
            Wrap(x, by, w, 24, sold.ToString()); by += 22;
            Wrap(x, by, w, 24, left.ToString()); by += 22;
            Wrap(x, by, w, 24, "Kitchen: " + r.FromWarmer + " served from the warmer | " + r.Tossed + " thrown out (" + M(r.TossedCost) + ") | " + r.SavedForTomorrow + " saved for tomorrow's specials"); by += 22;
            string cozyLine = "Cozy: " + r.Lingered + " lingered at the tables (" + r.ExtraSodas + " bought one more soda)";
            if (r.DuckedIn > 0) cozyLine += " | " + r.DuckedIn + " ducked in from the rain";
            if (r.SingAlong) cozyLine += " | evening sing-along";
            if (!string.IsNullOrEmpty(r.PatioLine)) cozyLine += " | " + r.PatioLine;   // step 3.1
            Wrap(x, by, w, 24, cozyLine); by += 22;
            Wrap(x, by, w, 24, r.CleanLine); by += 28;

            if (r.RedWarning != null)
            {
                Fill(R(x, by, w, 56), new Color(0.45f, 0.1f, 0.1f, 0.92f));
                Wrap(x + 6, by + 2, w - 12, 52, r.RedWarning);
                by += 62;
            }
            LblStyle(x, by, w, "The Daily Bite: " + r.NextEventHeadline, _labelBold); by += 26;
            Wrap(x, by, w, 40, "Tomorrow: " + r.NextEventText + (r.ShowerTomorrow ? " " + Newspaper.ShowerHint : "")); by += 40;
            for (int i = 0; i < r.ChaptersDone.Count; i++) { LblStyle(x, by, w, "Chapter complete: " + r.ChaptersDone[i] + "!", _labelBold); by += 22; }
            if (r.GoalsReached.Count > 0) { Small(x, by, w, "Goals reached today: " + string.Join("; ", r.GoalsReached.ToArray())); by += 20; }
            if (r.Achievements.Count > 0)
            {
                List<string> an = new List<string>();
                for (int i = 0; i < r.Achievements.Count; i++) an.Add(ProgressCatalog.Achievement(r.Achievements[i]).Name);
                Small(x, by, w, "Achievements today: " + string.Join(", ", an.ToArray()));
            }
        }

        private float Row(float x, float y, float w, string label, string value, bool red)
        {
            Lbl(x, y, w * 0.55f, label);
            GUI.Label(R(x + w * 0.45f, y, w * 0.55f, 26f), value, red ? _labelRed : _labelRight);
            return y + 26;
        }

        private float RowSmall(float x, float y, float w, string text)
        {
            Small(x, y, w, text);
            return y + 20;
        }

        private void DrawOrderTab(float x, float y, float w)
        {
            Simulation sim = Sim;
            List<ProductDef> products = sim.OrderableProducts();
            for (int i = 0; i < products.Count; i++)
            {
                ProductDef p = products[i];
                int packs = sim.PacksOrdered(p.Id);
                LblStyle(x, y, 330, p.Name, _labelBold);
                Small(x, y + 22, 400, p.Supplier + " | " + p.Portions + " portions | " + M(p.PerPortion) + " each | " + p.Quality + " star quality | pack " + M(p.PackPrice));
                if (Btn(x + w - 230, y + 4, 40, 30, "-", packs > 0)) sim.AddPacks(p.Id, -1);
                LblStyle(x + w - 186, y + 4, 36, packs.ToString(), _labelBold);
                if (Btn(x + w - 150, y + 4, 40, 30, "+", packs < Balance.Stock.MaxPacksPerProduct)) sim.AddPacks(p.Id, 1);
                GUI.Label(R(x + w - 100, y + 4, 100, 30), M(packs * p.PackPrice), _labelRight);
                y += 48;
            }
            y += 4;
            double total = sim.OrderTotal();
            Lbl(x, y, 200, "Cash " + M(sim.Cash));
            Lbl(x + 200, y, 200, "Order " + M(total));
            double rest = sim.Cash - total;
            LblStyle(x + 400, y, 200, "Left " + M(rest), rest < 0 ? _labelRed : _labelBold);
            y += 36;
            if (Btn(x, y, 160, 32, "Reorder last", sim.HasLastOrder)) sim.ReorderLast();
            if (Btn(x + 170, y, 160, 32, "Clear order", total > 0)) sim.ClearOrder();
            y += 40;
            StringBuilder sb = new StringBuilder("On hand: ");
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef d = Catalog.Items[i];
                if (sim.OwnsItem(d.Id)) sb.Append(sim.State.Stock.Qty(d.Id)).Append(" ").Append(d.Name.ToLowerInvariant()).Append("   ");
            }
            Wrap(x, y, w, 40, sb.ToString());
        }

        // ------------------------------------------------------------------ game over

        private void DrawGameOver(float vw)
        {
            Simulation sim = Sim;
            Fill(R(0, 74, vw, VH), new Color(0f, 0f, 0f, 0.55f));
            float ww = 620, wh = 560;
            float wx = Mathf.Max(8f, (vw - ww) * 0.5f), wy = 110;
            Fill(R(wx, wy, ww, wh), PanelColor);
            float x = wx + 20, y = wy + 14, w = ww - 40;
            LblStyle(x, y, w, "Game over", _title); y += 40;
            DayReport r = sim.LastReport;
            Wrap(x, y, w, 64, r != null && r.RedWarning != null ? r.RedWarning : "The bank has closed the stand.");
            y += 70;
            y = Row(x, y, w, "Days open", sim.DaysPlayed.ToString(), false);
            y = Row(x, y, w, "Guests served", sim.State.LifetimeServed.ToString(), false);
            y = Row(x, y, w, "Best day", sim.State.BestDayServed + " guests", false);
            y = Row(x, y, w, "Money earned in total", Wallet.Money(sim.GameOverInfo().TotalEarned), false);
            y += 6;
            if (Btn(x, y, 260, 34, "Restart from last week", _runner.HasDailySaves)) { _runner.RestartFromLastWeek(); return; }
            y += 44;
            LblStyle(x, y, w, "Load a save", _labelBold); y += 30;
            if (_slotsGeneration != _runner.Generation) RefreshSlots();
            for (int i = 0; i < _slots.Count; i++)
            {
                SlotInfo s = _slots[i];
                Lbl(x, y, 110, GameRunner.SlotTitle(s.Name));
                Small(x + 112, y + 2, w - 250, s.Exists ? s.Label : "Empty");
                if (Btn(x + w - 110, y, 110, 28, "Load", s.Exists && !s.Damaged))
                {
                    if (_runner.LoadSlot(s.Name)) return;
                    RefreshSlots();
                }
                y += 34;
            }
            y += 14;
            if (Btn(x, y, 260, 38, "Start a new stand", true)) _runner.StartNewGame();
        }

        // ------------------------------------------------------------------ toasts, bubbles, hints

        private void DrawToasts(float vw)
        {
            List<GameRunner.Toast> toasts = _runner.Toasts;
            float y = 130;
            float x = Mathf.Max(520f, vw * 0.5f - 200f);
            for (int i = 0; i < toasts.Count; i++)
            {
                string text = toasts[i].Text;
                Fill(R(x, y, 520, 28), new Color(0.1f, 0.12f, 0.16f, 0.88f));
                GUI.Label(R(x + 8, y, 504, 28), text, _label);
                y += 32;
            }
        }

        private void DrawBubbles()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;
            Simulation sim = Sim;
            IReadOnlyList<Guest> guests = sim.Guests;
            int shown = 0;
            for (int i = 0; i < guests.Count && shown < 24; i++)
            {
                Guest g = guests[i];
                if (string.IsNullOrEmpty(g.Bubble)) continue;
                Vector3 sp = _cam.WorldToScreenPoint(new Vector3((float)g.Pos.X, 2.0f, (float)g.Pos.Z));
                if (sp.z <= 0f) continue;
                Vector2 size = _bubble.CalcSize(new GUIContent(g.Bubble));
                float bw = size.x + 12f * _u, bh = size.y + 4f * _u;
                Rect rect = new Rect(sp.x - bw * 0.5f, Screen.height - sp.y - bh, bw, bh);
                Fill(rect, new Color(1f, 1f, 1f, 0.9f));
                GUI.Label(rect, g.Bubble, _bubble);
                shown++;
            }
        }

        /// <summary>A name tag over each regular (a question mark until you meet them) and a Greet button while they wait in line.</summary>
        private void DrawRegularTags()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;
            Simulation sim = Sim;
            IReadOnlyList<Guest> guests = sim.Guests;
            for (int i = 0; i < guests.Count; i++)
            {
                Guest g = guests[i];
                if (!g.IsRegular && !g.IsCritic) continue;
                Vector3 sp = _cam.WorldToScreenPoint(new Vector3((float)g.Pos.X, 2.7f, (float)g.Pos.Z));
                if (sp.z <= 0f) continue;
                float sx = sp.x / _u, sy = (Screen.height - sp.y) / _u;
                string tag = g.Name != null ? g.Name : "Regular?";
                Fill(R(sx - 62, sy - 12, 124, 22), new Color(0.15f, 0.1f, 0.2f, 0.85f));
                GUI.Label(R(sx - 62, sy - 12, 124, 22), tag, _labelSmall);
                if (sim.GreetBlockReason(g.Id) == null && Btn(sx - 50, sy + 12, 100, 24, "Greet (+1)", true)) { sim.Greet(g.Id); Snd("greet"); }
            }
        }

        // ------------------------------------------------------------------ cozy (step 0.3e)

        /// <summary>Short status for the top bar: rain, sing-along, musician, tidy tables.</summary>
        private static string CozyStatus(Simulation sim)
        {
            List<string> parts = new List<string>();
            if (sim.Raining) parts.Add(sim.Weather.Shower ? (sim.Weather.Ducking(sim.Clock.Minute) ? "Shower: people duck in" : "Rain shower") : "Raining");
            if (sim.SingAlongOn) parts.Add("Sing-along!");
            if (sim.MusicianPlaying) parts.Add("Musician playing");
            if (sim.TablesTidy) parts.Add("Tables tidy");
            int lingering = sim.LingeringNow;
            if (lingering > 0) parts.Add(lingering + " lingering");
            return string.Join(", ", parts.ToArray());
        }

        /// <summary>A grey-blue tint over the screen while it rains (the falling rain itself is <see cref="RainView"/>).</summary>
        private void DrawRain(float vw)
        {
            double k = Sim.Weather.Intensity;
            if (k < 0.02) return;
            Fill(R(0, 0, vw, VH), new Color(0.35f, 0.42f, 0.52f, 0.18f * (float)k));
        }

        /// <summary>The tutorial card (RULES §16): step, what to do, Skip step / End tutorial (asks twice) / Hide.</summary>
        private void DrawTutorial()
        {
            Tutorial t = Sim.Tutorial;
            TutorialStepDef step = t.Current;
            if (step == null) return;
            float w = 330, h = 190;
            float x = Screen.width / _u - w - 10;
            float y = VH - 32 - (t.Hidden ? 36 : h);   // bottom-right, above the key hints, clear of the panels
            int n = Tutorial.Steps.Length;
            if (t.Hidden)
            {
                Fill(R(x, y, w, 36), new Color(0.12f, 0.10f, 0.05f, 0.92f));
                Small(x + 8, y + 7, w - 90, "Tutorial " + (t.Step + 1) + "/" + n + ": " + step.Title);
                if (Btn(x + w - 74, y + 4, 66, 28, "Show", true)) t.Hidden = false;
                return;
            }
            Fill(R(x, y, w, h), new Color(0.12f, 0.10f, 0.05f, 0.94f));
            Small(x + 10, y + 6, w - 20, "Tutorial, step " + (t.Step + 1) + " of " + n);
            LblStyle(x + 10, y + 28, w - 20, step.Title, _labelBold);
            Wrap(x + 10, y + 56, w - 20, 70, step.Text + (step.Panel != null ? " (" + step.Panel + ")" : ""));
            Fill(R(x + 10, y + 128, w - 20, 5), new Color(1f, 1f, 1f, 0.15f));
            Fill(R(x + 10, y + 128, (w - 20) * t.Step / (float)n, 5), new Color(1f, 0.71f, 0.28f));
            if (_tutEndArmed && Time.unscaledTime > _tutEndArmedUntil) _tutEndArmed = false;
            if (Btn(x + 10, y + 144, 96, 30, "Skip step", true)) Sim.SkipTutorialStep();
            if (Btn(x + 112, y + 144, 130, 30, _tutEndArmed ? "Sure?" : "End tutorial", true, _tutEndArmed))
            {
                if (_tutEndArmed) { Sim.EndTutorial(); _tutEndArmed = false; }
                else { _tutEndArmed = true; _tutEndArmedUntil = Time.unscaledTime + 3f; }
            }
            if (Btn(x + 248, y + 144, 72, 30, "Hide", true)) t.Hidden = true;
        }

        /// <summary>Find the guest nearest to a click (within about 40 pixels of their body) and open their card.</summary>
        private void PickGuest(Vector2 mouse)
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;
            if (_panel != Panel.None)
            {
                float pw = _panel == Panel.Hours ? 780f : 500f;
                if (R(10, 118, pw, 590).Contains(mouse)) return;   // the click was on an open panel
            }
            if (mouse.y < 116f * _u) return;                       // top bar and toolbar
            IReadOnlyList<Guest> guests = Sim.Guests;
            int best = -1;
            float bestD = 40f * _u;
            for (int i = 0; i < guests.Count; i++)
            {
                Guest g = guests[i];
                Vector3 sp = _cam.WorldToScreenPoint(new Vector3((float)g.Pos.X, 0.9f, (float)g.Pos.Z));
                if (sp.z <= 0f) continue;
                float d = Vector2.Distance(mouse, new Vector2(sp.x, Screen.height - sp.y));
                if (d < bestD) { bestD = d; best = g.Id; }
            }
            if (best >= 0) _cardGuestId = best;
        }

        /// <summary>The card of the guest you clicked: who they are, what they are doing, patience, order, rating.</summary>
        private void DrawGuestCard(float vw)
        {
            if (_cardGuestId < 0) return;
            GuestCard c = Sim.InspectGuest(_cardGuestId);
            if (c == null) { _cardGuestId = -1; return; }
            float w = 300, x = vw - w - 10, y = 120, h = 150;
            Fill(R(x, y, w, h), PanelColor);
            LblStyle(x + 10, y + 6, w - 60, c.Title, _labelBold);
            if (Btn(x + w - 40, y + 6, 30, 26, "x", true)) { _cardGuestId = -1; return; }
            Small(x + 10, y + 36, w - 20, c.Doing);
            float ly = y + 58;
            if (c.Patience >= 0)
            {
                Small(x + 10, ly, 80, "Patience");
                Fill(R(x + 90, ly + 7, w - 110, 8), new Color(1f, 1f, 1f, 0.15f));
                Fill(R(x + 90, ly + 7, (w - 110) * (float)c.Patience, 8), c.Patience > 0.35 ? Good : Bad);
                ly += 22;
            }
            if (c.Order != null) { Small(x + 10, ly, w - 20, "Order: " + c.Order); ly += 22; }
            if (c.Stars > 0) { Small(x + 10, ly, w - 20, "Rated the visit " + c.Stars + " of 5"); ly += 22; }
            if (c.Note != null) Wrap(x + 10, ly, w - 20, y + h - ly, c.Note);
        }

        private void DrawKeyHints()
        {
            float vw = Screen.width / _u;
            GUI.Label(R(10, VH - 26, vw - 20, 24), "Keys: 1-5 speed | Space pause | X roof | V walls | M mute | WASD / arrows move camera | mouse wheel zoom | Q/E turn view | R/F tilt | Home reset view | Esc close panel", _labelSmall);
        }
    }
}
