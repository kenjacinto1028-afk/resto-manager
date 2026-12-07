using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// The temporary on-screen control panel (IMGUI) used until the real window UI of Phase 0.4.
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
        private enum Panel { None, Menu, Restock, Rush, Upgrades, Bank, Game }
        private enum EodTab { Report, Restock, Bank }

        private GameRunner _runner;
        private StandView _stand;
        private Camera _cam;

        private Panel _panel = Panel.None;
        private EodTab _eodTab = EodTab.Report;
        private string _armed = "";
        private List<SlotInfo> _slots = new List<SlotInfo>();
        private int _slotsGeneration = -1;
        private int _lastGeneration = -1;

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
            InputRouter.Feed(e);
            HandleKeys(e);
            EnsureStyles();

            if (_lastGeneration != _runner.Generation)
            {
                _lastGeneration = _runner.Generation;
                _panel = Panel.None;
                _armed = "";
                _eodTab = EodTab.Report;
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
                DrawToolbar();
                DrawPanel();
                DrawBubbles();
            }
            DrawToasts(vw);
            DrawKeyHints();
        }

        private void HandleKeys(Event e)
        {
            if (e == null || e.type != EventType.KeyDown) return;
            switch (e.keyCode)
            {
                case KeyCode.Alpha1: case KeyCode.Keypad1: _runner.SetSpeed(1); e.Use(); break;
                case KeyCode.Alpha2: case KeyCode.Keypad2: _runner.SetSpeed(2); e.Use(); break;
                case KeyCode.Alpha3: case KeyCode.Keypad3: _runner.SetSpeed(3); e.Use(); break;
                case KeyCode.Alpha4: case KeyCode.Keypad4: _runner.SetSpeed(4); e.Use(); break;
                case KeyCode.Alpha5: case KeyCode.Keypad5: _runner.SetSpeed(5); e.Use(); break;
                case KeyCode.Space: _runner.TogglePause(); e.Use(); break;
                case KeyCode.R: if (_stand != null) _stand.ToggleRoof(); e.Use(); break;
                case KeyCode.Escape: _panel = Panel.None; _armed = ""; e.Use(); break;
            }
        }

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
            return clicked && enabled;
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
            LblStyle(90, 4, 330, sim.Clock.Text + "   " + status, _label);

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
            string line2 = "Today: " + ev.Headline;
            if (sim.Phase == DayPhase.Open)
            {
                ServiceLine sl = sim.ServiceLine;
                string window = sl.Phase == ServicePhase.Idle ? "idle" : sl.Phase.ToString().ToLowerInvariant() + " (" + sl.TimeLeft.ToString("0.0") + "s): " + sl.CurrentOrderText;
                int seats = sim.Seats.Count, taken = 0;
                for (int i = 0; i < seats; i++) if (sim.IsSeatTaken(i)) taken++;
                line2 += "   |   Window: " + window + "   |   Line " + sim.Queue.Count + "/" + Balance.Guests.MaxQueue + "   |   Seats " + taken + "/" + seats + "   |   Served " + sim.Stats.Served;
            }
            LblStyle(10, 40, vw - 20, line2, _labelSmall);
        }

        // ------------------------------------------------------------------ toolbar and panels

        private void DrawToolbar()
        {
            string[] names = { "Menu", "Restock", "Rush", "Upgrades", "Bank", "Game" };
            Panel[] panels = { Panel.Menu, Panel.Restock, Panel.Rush, Panel.Upgrades, Panel.Bank, Panel.Game };
            for (int i = 0; i < names.Length; i++)
            {
                if (Btn(10 + i * 106, 78, 100, 34, names[i], true, _panel == panels[i]))
                {
                    _panel = _panel == panels[i] ? Panel.None : panels[i];
                    _armed = "";
                    if (_panel == Panel.Game) RefreshSlots();
                }
            }
            string roof = _stand != null && _stand.RoofVisible ? "Hide roof (R)" : "Show roof (R)";
            if (Btn(10 + 6 * 106, 78, 150, 34, roof, true)) { if (_stand != null) _stand.ToggleRoof(); }
        }

        private void DrawPanel()
        {
            if (_panel == Panel.None) return;
            Rect box = R(10, 118, 500, 590);
            Fill(box, PanelColor);
            float x = 22, w = 476, y = 126;
            switch (_panel)
            {
                case Panel.Menu: DrawMenuPanel(x, y, w); break;
                case Panel.Restock: DrawStockInfo(x, y, w, true); break;
                case Panel.Rush: DrawRushPanel(x, y, w); break;
                case Panel.Upgrades: DrawUpgradesPanel(x, y, w); break;
                case Panel.Bank: DrawBankPanel(x, y, w); break;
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
            Lbl(x, y, w, "Move to a bigger venue (" + M(Balance.Venue.Cost) + ")");
            y += 26;
            Wrap(x, y, w, 50, sim.VenueStatusText());
        }

        private float DrawUpgradeRows(float x, float y, float w, bool recipes)
        {
            Simulation sim = Sim;
            for (int i = 0; i < Catalog.Upgrades.Length; i++)
            {
                UpgradeDef u = Catalog.Upgrades[i];
                if (u.IsRecipe != recipes) continue;
                bool owned = sim.Owns(u.Id);
                string reason = sim.BuyBlockReason(u.Id);
                LblStyle(x, y, 300, u.Name, _labelBold);
                string btnText = owned ? "Owned" : "Buy " + M(u.Price);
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
            LblStyle(x, y, w, "Game", _title); y += 34;
            Wrap(x, y, w, 70, "A save keeps your stand as it was this morning (Day " + sim.Day + "): cash, stock, prices, upgrades. Loading starts that morning again. The autosave updates every morning.");
            y += 76;
            for (int i = 0; i < _slots.Count; i++)
            {
                SlotInfo s = _slots[i];
                LblStyle(x, y, 120, GameRunner.SlotTitle(s.Name), _labelBold);
                Small(x + 120, y + 2, w - 120, s.Exists ? s.Label : "Empty");
                y += 28;
                bool manual = s.Name != Balance.Save.AutoSlot;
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
            string[] tabs = { "Report", "Restock", "Bank" };
            for (int i = 0; i < tabs.Length; i++)
            {
                if (Btn(wx + 16 + i * 130, wy + 46, 124, 32, tabs[i], true, (int)_eodTab == i)) _eodTab = (EodTab)i;
            }

            float cx = wx + 16, cy = wy + 90, cw = ww - 32;
            switch (_eodTab)
            {
                case EodTab.Report: DrawReport(r, cx, cy, cw); break;
                case EodTab.Restock: DrawOrderTab(cx, cy, cw); break;
                case EodTab.Bank: DrawBankPanel(cx, cy, cw); break;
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
            if (r.Wages > 0) ly = Row(lx, ly, colW, "Wages", "-" + M(r.Wages), false);
            if (r.RushDeliveries > 0) ly = Row(lx, ly, colW, "Rush deliveries", "-" + M(r.RushDeliveries), false);
            if (r.AdsAndEquipment > 0) ly = Row(lx, ly, colW, "Ads and equipment", "-" + M(r.AdsAndEquipment), false);
            if (r.Borrowed > 0) ly = Row(lx, ly, colW, "Borrowed", "+" + M(r.Borrowed), false);
            if (r.LoanPayment > 0) ly = Row(lx, ly, colW, "Loan payment", "-" + M(r.LoanPayment), false);
            ly = Row(lx, ly, colW, "Closing cash", M(r.CloseCash), r.CloseCash < 0);
            if (r.RestockPaidLastNight > 0) ly = RowSmall(lx, ly, colW, "(stock bought last night: " + M(r.RestockPaidLastNight) + ", already paid)");
            ly = RowSmall(lx, ly, colW, "Stock used, at cost: " + M(r.StockUsedAtCost));
            if (r.LoanOwed > 0) ly = RowSmall(lx, ly, colW, "Still owed to the bank: " + M(r.LoanOwed));

            LblStyle(rx, ry, colW, "Guests", _labelBold); ry += 28;
            ry = Row(rx, ry, colW, "Served", r.Served + " of " + r.Passersby + " passersby", false);
            ry = Row(rx, ry, colW, "Left the line", r.LeftInLine.ToString(), false);
            ry = Row(rx, ry, colW, "Line too long", r.LineTooLong.ToString(), false);
            ry = Row(rx, ry, colW, "Sold out", r.SoldOut.ToString(), false);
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
            Wrap(x, by, w, 24, sold.ToString()); by += 22;
            Wrap(x, by, w, 24, left.ToString()); by += 28;

            if (r.RedWarning != null)
            {
                Fill(R(x, by, w, 56), new Color(0.45f, 0.1f, 0.1f, 0.92f));
                Wrap(x + 6, by + 2, w - 12, 52, r.RedWarning);
                by += 62;
            }
            LblStyle(x, by, w, "The Daily Bite: " + r.NextEventHeadline, _labelBold); by += 26;
            Wrap(x, by, w, 56, "Tomorrow: " + r.NextEventText);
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
            y = Row(x, y, w, "Days open", sim.Day.ToString(), false);
            y = Row(x, y, w, "Guests served", sim.State.LifetimeServed.ToString(), false);
            y = Row(x, y, w, "Best day", sim.State.BestDayServed + " guests", false);
            y += 14;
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

        private void DrawKeyHints()
        {
            float vw = Screen.width / _u;
            GUI.Label(R(10, VH - 26, vw - 20, 24), "Keys: 1-5 speed | Space pause | R roof | WASD / arrows move camera | mouse wheel zoom | Q/E turn view | Esc close panel", _labelSmall);
        }
    }
}
