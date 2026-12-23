using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    /// <summary>
    /// The always-on parts of the screen: the top bar (day and clock, cash, rating, price label, speed) with a
    /// row of status chips under it (today's event, weather, what the window is doing, line, seats, served),
    /// and the dock at the bottom with one button per window plus the roof and wall switches.
    /// </summary>
    public sealed class HudView
    {
        private readonly UiRoot _ui;
        private readonly UiCtx _ctx;
        private readonly VisualElement _dockWrap;
        private readonly VisualElement _chips;
        private readonly List<KeyValuePair<string, VisualElement>> _dockButtons = new List<KeyValuePair<string, VisualElement>>();
        private float _next;

        private Simulation Sim { get { return _ui.Sim; } }

        public HudView(UiRoot ui, VisualElement layer)
        {
            _ui = ui;
            _ctx = new UiCtx(ui.Runner, ui);
            VisualElement top = Ui.Col("top-stack");   // play test 1: one column, so a tall bar never covers the chips
            top.pickingMode = PickingMode.Ignore;
            top.Add(BuildTopBar());
            _chips = BuildChips();
            top.Add(_chips);
            layer.Add(top);
            _dockWrap = BuildDock();
            layer.Add(_dockWrap);
            _ctx.Refresh();
        }

        public void Refresh() { _ctx.Refresh(); }

        public void Tick(bool now)
        {
            if (!now && Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.15f;
            _ctx.Refresh();
        }

        // ------------------------------------------------------------------ top bar

        private VisualElement BuildTopBar()
        {
            VisualElement bar = Ui.Row("topbar");
            bar.pickingMode = PickingMode.Ignore;

            // day + clock + status
            VisualElement clock = Ui.Row("top-card");
            VisualElement dayCol = Ui.Col();
            Label day = Ui.Bold(Ui.Text("", "top-day"));
            Label status = Ui.Text("", "top-status");
            dayCol.Add(day);
            dayCol.Add(status);
            Label time = Ui.Bold(Ui.Text("", "top-clock"));
            clock.Add(Ui.Icon("clock", "icon-teal"));
            clock.Add(time);
            clock.Add(dayCol);
            _ctx.Text(day, () => Calendar.Name(Sim.Season).ToUpperInvariant() + " · DAY " + Sim.Day + (Sim.SiteCount >= 2 ? " · " + Sim.HerePlace.Name : ""));
            _ctx.Text(time, () => Sim.Clock.Text);
            _ctx.Text(status, StatusText);
            Tooltip.Add(clock, () => "Opens " + GameClock.Format(Sim.Clock.OpenMinute) + ", closes " + GameClock.Format(Sim.Clock.CloseMinute) + ".\nAfter closing the line is still served, then the clock fast-forwards to midnight.\n\n" + SeasonTip());
            bar.Add(clock);

            // cash
            VisualElement cash = Stat("coins", "icon-mustard", "CASH", () => Sim.State.Wallet.Unlimited ? "\u221E" : Ui.Money(Sim.Cash), out Label cashVal);
            _ctx.Class(cashVal, "t-bad", () => Sim.Cash < 0);
            Tooltip.Add(cash, () =>
            {
                Bank b = Sim.State.Bank;
                string s = "Cash on hand: " + Ui.Money(Sim.Cash) + ".";
                if (b.HasLoan) s += "\nStill owed to the bank: " + Ui.Money(b.PrincipalLeft) + ".";
                if (b.RedNights > 0) s += "\nIn the red: be above $0 at midnight or the stand goes bankrupt.";
                return s;
            });
            bar.Add(cash);

            // rating
            VisualElement rep = Stat("star", "icon-mustard", "RATING", () => Sim.Reputation.ToString("0.0"), out Label repVal);
            Tooltip.Add(rep, () => "Your reputation: the average guest rating over the last 3 days. Higher ratings bring more passersby and better job applicants."
                + (Sim.ReviewsText.Length > 0 ? "\n" + Sim.ReviewsText : ""));   // step 4.4
            bar.Add(rep);

            // step 1.3: cleanliness
            VisualElement cleanCard = Stat("sun", "icon-teal", "CLEAN", () => Sim.CleanlinessShown.ToString(), out Label cleanVal);
            _ctx.Class(cleanVal, "t-good", () => Simulation.CleanBand(Sim.Cleanliness) == 0);
            _ctx.Class(cleanVal, "t-warn", () => Simulation.CleanBand(Sim.Cleanliness) == 1);
            _ctx.Class(cleanVal, "t-orange", () => Simulation.CleanBand(Sim.Cleanliness) == 2);
            _ctx.Class(cleanVal, "t-bad", () => Simulation.CleanBand(Sim.Cleanliness) == 3);
            Tooltip.Add(cleanCard, () => "Cleanliness " + Sim.CleanlinessShown + "/100. Idle staff clean +1 every 2 minutes. 80+: no effect.\nNow: " + Sim.CleanEffectText()
                + (Sim.MessCount > 0 ? "\n" + Sim.MessCount + (Sim.MessCount == 1 ? " table has" : " tables have") + " a spill: idle staff wipe it first." : "")
                + "\nThe kid with the broom, the closing clean-up and a litter bin all help."
                + (Sim.HealthGrade.Length > 0 ? "\n" + Sim.HealthGradeText() : ""));
            bar.Add(cleanCard);

            // price label
            VisualElement price = Stat("menu", "icon-teal", "PRICES", () => Sim.PriceLabel.ToString(), out Label priceVal);
            Tooltip.Add(price, () => "How guests see your prices compared with fair prices (ratio " + Sim.State.Prices.LabelRatio(Sim.HasFryer).ToString("0.00") + "). Cheaper brings more guests; pricier earns more per sale. Change prices in Menu.");
            bar.Add(price);

            VisualElement known = Stat("menu", "icon-teal", "KNOWN AS", () => Sim.KnownAsName, out Label knownVal);   // step 3.7
            _ctx.Visible(known, () => Sim.KnownAsName.Length > 0);
            Tooltip.Add(known, () => Sim.CuisineShareText() + ". " + Sim.KnownAsEffectText());
            bar.Add(known);

            bar.Add(Ui.Spacer());

            // speed
            VisualElement speedCard = Ui.Row("top-card");
            VisualElement seg = Ui.Row("seg", "speed");
            Button pause = new Button();
            pause.AddToClassList("seg-item");
            pause.text = "";
            pause.Add(Ui.Icon("pause"));
            pause.clicked += () => { Ui.Click(); _ui.Runner.TogglePause(); UiRoot.MarkDirty(); };
            _ctx.Class(pause, "on", () => _ui.Runner.Paused);
            Tooltip.Add(pause, "Pause (Space)");
            seg.Add(pause);
            string[] names = { "1x", "2x", "4x", "8x", "16x" };
            for (int i = 0; i < names.Length; i++)
            {
                int idx = i + 1;
                Button b = new Button();
                b.AddToClassList("seg-item");
                b.text = names[i];
                b.clicked += () => { Ui.Click(); _ui.Runner.SetSpeed(idx); UiRoot.MarkDirty(); };
                _ctx.Class(b, "on", () => !_ui.Runner.Paused && _ui.Runner.SpeedIndex == idx);
                Tooltip.Add(b, "Speed " + names[i] + " (key " + idx + ")");
                seg.Add(b);
            }
            speedCard.Add(seg);
            bar.Add(speedCard);
            return bar;
        }

        private VisualElement Stat(string icon, string iconClass, string key, Func<string> value, out Label valueLabel)
        {
            VisualElement card = Ui.Row("top-card");
            card.Add(Ui.Icon(icon, iconClass));
            VisualElement col = Ui.Col("top-stat");
            col.Add(Ui.Bold(Ui.Text(key, "top-stat-key")));
            Label v = Ui.Bold(Ui.Text(value(), "top-stat-val"));
            col.Add(v);
            card.Add(col);
            _ctx.Text(v, value);
            valueLabel = v;
            return card;
        }

        /// <summary>Step 1.2: "Spring, day 5 of 14, year 1. Next holiday: Spring street fair in 4 days."</summary>
        private string SeasonTip()
        {
            int until;
            EventDef h = Calendar.NextHoliday(Sim.Day, out until);
            string next = h == null ? "" : until == 0 ? " Today: " + h.HolidayName + "!" : " Next holiday: " + h.HolidayName + " in " + until + (until == 1 ? " day." : " days.");
            return Calendar.Describe(Sim.Day) + ", year " + Sim.Year + "." + next + "\nSee Goals, Calendar.";
        }

        private string StatusText()
        {
            Simulation sim = Sim;
            if (sim.Phase == DayPhase.GameOver) return "Bankrupt";
            if (sim.Phase == DayPhase.Midnight) return "Midnight";
            if (sim.Clock.FastForward) return "Closed, fast-forward";
            if (sim.Clock.Closed) return "Closing: last orders";
            return "Open until " + GameClock.Format(sim.Clock.CloseMinute);
        }

        // ------------------------------------------------------------------ status chips

        private string ModeTip()
        {
            List<string> d = Sim.Mode.Rules.Differences();
            string text = d.Count == 0 ? "The same rules as Story." : "Different from Story: " + string.Join(", ", d) + ".";
            return Sim.Mode.Pending != null ? text + " Your rule changes count from tomorrow." : text;
        }

        /// <summary>"Sandbox", or for a challenge "Survive winter · 5 days left · Silver".</summary>
        private string ModeText()
        {
            ChallengeDef d = Sim.Challenge;
            if (d == null) return Modes.Name(Sim.Mode.Id);
            string medal = ChallengeDef.MedalName(d.MedalFor(Sim.ChallengeScoreNow()));
            int left = Sim.ChallengeDaysLeft;
            return d.Name + " \u00B7 " + (Sim.ChallengeFinished ? "over" : left + (left == 1 ? " day left" : " days left")) + " \u00B7 " + medal;
        }

        private VisualElement BuildChips()
        {
            VisualElement row = Ui.El("top-chips");
            row.pickingMode = PickingMode.Ignore;

            // step 7.2: a game that is not Story says so; the tooltip lists what differs
            VisualElement mode = Ui.Chip("", "game", "cool");
            _ctx.Visible(mode, () => !Sim.Mode.IsStory);
            _ctx.Add(() => Ui.SetChipText(mode, ModeText()));
            Tooltip.Add(mode, ModeTip);
            row.Add(mode);

            VisualElement ev = Ui.Chip("", "news");
            _ctx.Add(() => Ui.SetChipText(ev, "Today: " + Sim.TodayEvent.TodayTitle));
            Tooltip.Add(ev, () => Sim.TodayEvent.Text);
            row.Add(ev);

            // step 4.5: a multi-day event counts down (its tooltip is the paper's text)
            VisualElement spell = Ui.Chip("", "news", "warm");
            _ctx.Visible(spell, () => Sim.SpellText.Length > 0);
            _ctx.Add(() => Ui.SetChipText(spell, Sim.SpellText));
            Tooltip.Add(spell, () => Sim.TodayEvent.Text);
            row.Add(spell);

            AddSiteChips(row);   // step 5.1
            AddSpecialChip(row);   // step 5.3

            AddChip(row, "rain", "cool", () => Sim.Raining ? (Sim.Weather.Shower ? (Sim.Weather.Ducking(Sim.Clock.Minute) ? "Shower: people duck in" : "Rain shower") : "Raining") : null,
                "Rain: more guests sit down and linger. During the first minutes of a shower, people duck in.");
            AddChip(row, "rain", "cool", () => Sim.Snowing ? "Snowing" : null, "Snow day: fewer people out, but guests sit and stay longer, and hot drinks sell twice as well.");
            AddChip(row, "goals", "warm", () => Sim.CandyGiven ? "Candy handed out" : null, "You gave the trick-or-treaters candy: more passersby stop for the rest of the day.");
            AddChip(row, "sun", "warm", () => Sim.Phase == DayPhase.Open && Sim.SeasonLaunch && Sim.SeasonalOnSale ? "Seasonal menu: limited time!" : null, "The first 3 days of a season: seasonal items are extra popular.");
            AddChip(row, "sound", "warm", () => Sim.SingAlongOn ? "Sing-along!" : null, "Evening sing-along: better ratings and more guests stop.");
            AddChip(row, "people", "warm", () => Sim.TriviaOn ? "Trivia night until 22:00" : null, "Quiz night: 30% more people walk by. See Menu, Deals.");   // step 4.8
            AddChip(row, "sound", "warm", () => Sim.MusicianPlaying ? "Musician playing" : null, "A street musician draws more passersby for a while.");
            AddChip(row, "info", "bad", () => Sim.Cleanliness < Balance.Clean.MessyChipBelow ? "Messy tables" : null, "Cleanliness is under 60: ratings suffer (and under 40, fewer passersby stop). Keep someone idle to wipe up, or hire help.");
            AddChip(row, "check", "good", () => Sim.TablesTidy ? "Tables tidy" : null, "Tidy tables: a small rating bonus for the rest of the day.");
            AddChip(row, "people", "", () => Sim.Phase == DayPhase.Open && Sim.LingeringNow > 0 ? Sim.LingeringNow + " lingering" : null, "Guests staying at the tables a little longer. They make the stand look busy and inviting.");
            AddChip(row, "info", "warm", () => Sim.Phase == DayPhase.Open && Sim.UseTodayText().Length > 0 ? Sim.UseTodayText() : null, "Food on its last night in the fridge: it is thrown out at midnight. Sell it or use it today.");   // step 2.4
            AddChip(row, "news", "warm", () => Sim.Phase == DayPhase.Open && Sim.OpenDeliveries > 0 ? "Delivery \u00B7 " + Sim.OpenDeliveries + " open" : null, "App orders being cooked or waiting for their courier. See Menu, Delivery.");   // step 4.3
            AddChip(row, "kitchen", "", () => Sim.Phase == DayPhase.Open ? WindowText() : null, "What the serving window is doing right now.");
            AddChip(row, "staff", "", () => Sim.Phase == DayPhase.Open ? "Line " + Sim.Queue.Count + "/" + Sim.MaxQueue : null, "People waiting in line. When the line is full, passersby walk on.");
            AddChip(row, "people", "", () => Sim.Phase == DayPhase.Open ? "Seats " + SeatsTaken() + "/" + Sim.Seats.Count : null, "Seats taken. Buy more tables and benches in the Shop (B) to let more guests sit and stay.");
            AddChip(row, "check", "good", () => Sim.Phase == DayPhase.Open ? "Served " + Sim.Stats.Served : null, "Guests served today.");
            AddTruckChips(row);   // step 4.1
            return row;
        }

        /// <summary>Step 5.3: the chef's special waits for a pick: an amber button that opens Menu.</summary>
        private void AddSpecialChip(VisualElement row)
        {
            Button pick = Ui.Btn("Pick the chef's special", () => _ctx.Root.Windows.Open(GameWindows.Menu, "prices"), "warm", "menu");
            _ctx.Visible(pick, () => Sim.SpecialNeedsPick);
            Tooltip.Add(pick, "This week's choices are in Menu, Prices. Without a pick the first one is used.");
            row.Add(pick);
        }

        /// <summary>Step 5.1: what is planned for tonight, and what your other restaurants need.</summary>
        private void AddSiteChips(VisualElement row)
        {
            AddChip(row, "clock", "cool", () => Sim.PlannedText.Length > 0 ? Sim.PlannedText : null, "Happens at the end of tonight. Press C, Your places, to change your mind.");
            VisualElement chip = Ui.Chip("", "info", "bad");
            _ctx.Add(() =>
            {
                List<string> l = Sim.SiteToDoLines();
                Ui.Show(chip, l.Count > 0);
                if (l.Count > 0) Ui.SetChipText(chip, l[0] + (l.Count > 1 ? " (+" + (l.Count - 1) + " more)" : ""));
            });
            Tooltip.Add(chip, () => string.Join("\n", Sim.SiteToDoLines().ToArray()) + "\nPress C, Your places or Franchises.");
            row.Add(chip);
            // step 5.2: nobody can cover: a link to the agency
            Button temp = Ui.Btn("Book a temp?", () => _ctx.Root.Windows.Open(GameWindows.Staff, "hire"), "warm", "staff");
            _ctx.Visible(temp, () => Sim.TempSuggestion().Length > 0);
            Tooltip.Add(temp, () => Sim.TempSuggestion() + "\nClick to open Staff, Hire.");
            row.Add(temp);
        }

        /// <summary>Step 4.1: on a trip day, the truck with its live profit (click to watch it), and a way back while watching.</summary>
        private void AddTruckChips(VisualElement row)
        {
            Button chip = Ui.Btn("Truck", () => TruckSceneView.ToggleWatch(), "warm", "truck");
            _ctx.Add(() =>
            {
                TruckDay t = Sim.TruckOut ? Sim.TruckToday : null;
                Ui.Show(chip, t != null);
                if (t != null) Ui.SetBtnText(chip, "Truck \u00B7 " + t.Event.Name + " " + t.Event.HoursText + " \u00B7 " + Ui.Money(Math.Round(t.Profit)));
            });
            Tooltip.Add(chip, "Profit of today's trip so far (crew pay included). Click to watch the truck.");
            row.Add(chip);
            Button back = Ui.Btn("Back", () => TruckSceneView.ToggleWatch(), "primary");
            _ctx.Add(() => Ui.Show(back, TruckSceneView.Watching));
            _ctx.BtnText(back, () => "Back to the " + (Sim.AtRestaurant ? "restaurant" : "stand"));
            row.Add(back);
        }

        private void AddChip(VisualElement row, string icon, string kind, Func<string> text, string tip)
        {
            VisualElement chip = Ui.Chip("", icon, kind);
            _ctx.Add(() =>
            {
                string s = text();
                Ui.Show(chip, s != null);
                if (s != null) Ui.SetChipText(chip, s);
            });
            Tooltip.Add(chip, tip);
            row.Add(chip);
        }

        private string WindowText()
        {
            ServiceLine sl = Sim.ServiceLine;
            if (sl.Phase == ServicePhase.Idle) return "Window idle";
            if (sl.Phase == ServicePhase.Pack) return "Packing a delivery";   // step 4.3
            return sl.Phase.ToString() + " " + sl.TimeLeft.ToString("0.0") + "s: " + sl.CurrentOrderText;
        }

        private int SeatsTaken()
        {
            int n = 0;
            for (int i = 0; i < Sim.Seats.Count; i++) if (Sim.IsSeatTaken(i)) n++;
            return n;
        }

        // ------------------------------------------------------------------ dock

        /// <summary>Step 4.7c: a dock button that switches part of the world on and off, dimmed while off.</summary>
        private void AddViewSwitch(VisualElement dock, string icon, string name, Func<bool> on, Action toggle, string tip)
        {
            Button b = new Button();
            b.AddToClassList("dock-btn");
            b.text = "";
            b.Add(Ui.Icon(icon));
            Label l = Ui.Bold(new Label(name));
            l.AddToClassList("dock-label");
            l.pickingMode = PickingMode.Ignore;
            b.Add(l);
            b.clicked += () => { Ui.Click(); toggle(); UiRoot.MarkDirty(); };
            _ctx.Text(l, () => on() ? name : name + " off");
            _ctx.Class(b, "off", () => !on());
            Tooltip.Add(b, tip);
            dock.Add(b);
        }

        private VisualElement BuildDock()
        {
            VisualElement wrap = Ui.El("dock-wrap");
            wrap.pickingMode = PickingMode.Ignore;
            VisualElement dock = Ui.Row("dock");
            foreach (WindowDef d in GameWindows.DockOrder(_ui.Windows))
            {
                WindowDef def = d;
                Button b = new Button();
                b.AddToClassList("dock-btn");
                b.text = "";
                b.Add(Ui.Icon(def.Icon));
                Label l = Ui.Bold(new Label(def.DockLabel ?? def.Title));
                l.AddToClassList("dock-label");
                l.pickingMode = PickingMode.Ignore;
                b.Add(l);
                if (def.Badge != null)
                {
                    Label badge = Ui.Bold(new Label(""));
                    badge.AddToClassList("dock-badge");
                    badge.pickingMode = PickingMode.Ignore;
                    b.Add(badge);
                    _ctx.Add(() =>
                    {
                        int n = 0;
                        try { n = def.Badge(); } catch (Exception) { }
                        Ui.Show(badge, n > 0);
                        string s = n.ToString();
                        if (badge.text != s) badge.text = s;
                    });
                }
                b.clicked += () => { Ui.Click(); _ui.Windows.Toggle(def.Id); UiRoot.MarkDirty(); };
                _ctx.Class(b, "on", () => _ui.Windows.IsOpen(def.Id));
                if (def.Locked != null)
                {
                    _ctx.Enabled(b, () => def.Locked() == null);
                    Tooltip.Add(b, () => def.Locked() ?? def.Help);
                }
                else if (def.Help != null) Tooltip.Add(b, def.Help);
                dock.Add(b);
                _dockButtons.Add(new KeyValuePair<string, VisualElement>(def.Id, b));
            }
            dock.Add(Ui.El("dock-sep"));
            // step 4.7c: the view switches
            AddViewSwitch(dock, "roof", "Roof", () => ViewToggles.RoofOn, ViewToggles.ToggleRoof, "Show or hide roofs and awnings so you can see inside (R).");
            AddViewSwitch(dock, "wall", "Walls", () => ViewToggles.WallsOn, ViewToggles.ToggleWalls, "Show or hide walls so you can see inside (V).");
            // step 3.1: the Shop
            Button shop = new Button();
            shop.AddToClassList("dock-btn");
            shop.text = "";
            shop.Add(Ui.Icon("plus"));
            Label bl = Ui.Bold(new Label("Shop"));
            bl.AddToClassList("dock-label");
            bl.pickingMode = PickingMode.Ignore;
            shop.Add(bl);
            shop.clicked += () => { Ui.Click(); if (ShopMode.Instance != null) ShopMode.Instance.Toggle(); UiRoot.MarkDirty(); };
            _ctx.Enabled(shop, () => ShopMode.Instance != null && ShopMode.Instance.CanEnter);
            Tooltip.Add(shop, () => Sim.ShopBlockReason() ?? "The Shop (B): the game pauses and you buy equipment, tables, seats and decor, and place, move, turn, recolour and sell furniture on the patio.");
            dock.Add(shop);
            // step 1.4: photo mode (hidden until it unlocks)
            Button cam = new Button();
            cam.AddToClassList("dock-btn");
            cam.text = "";
            cam.Add(Ui.Icon("camera"));
            Label cl = Ui.Bold(new Label("Photo"));
            cl.AddToClassList("dock-label");
            cl.pickingMode = PickingMode.Ignore;
            cam.Add(cl);
            cam.clicked += () => { Ui.Click(); if (PhotoMode.Instance != null) PhotoMode.Instance.Enter(); UiRoot.MarkDirty(); };
            _ctx.Visible(cam, () => Sim.PhotoModeUnlocked);
            Tooltip.Add(cam, "Photo mode (P): the game pauses, the screen clears and you can move the camera freely and take pictures. They go in the Scrapbook.");
            dock.Add(cam);
            wrap.Add(dock);
            // the dock is for the working day; at midnight and after a bankruptcy the big windows take over
            _ctx.Visible(wrap, () => Sim.Phase == DayPhase.Open);
            return wrap;
        }
    }
}
