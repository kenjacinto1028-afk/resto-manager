using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    /// <summary>
    /// The always-on parts of the screen (step 6.8b): the top bar (time, cash, rating, waiting, and a fifth
    /// card in a sandbox, challenge or with the truck out; Find anything and speed on the right) and the
    /// eight bottom buttons. Everything that is not on a card is in that card's tooltip.
    /// </summary>
    public sealed class HudView
    {
        private readonly UiRoot _ui;
        private readonly UiCtx _ctx;
        private float _next;

        private Simulation Sim { get { return _ui.Sim; } }

        public HudView(UiRoot ui, VisualElement layer)
        {
            _ui = ui;
            _ctx = new UiCtx(ui.Runner, ui);
            VisualElement top = Ui.Col("top-stack");
            top.pickingMode = PickingMode.Ignore;
            top.Add(BuildTopBar());
            layer.Add(top);
            layer.Add(BuildDock());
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
            bar.Add(ClockCard());
            bar.Add(CashCard());
            bar.Add(RatingCard());
            bar.Add(WaitingCard());
            bar.Add(TruckCard());
            bar.Add(ModeCard());
            bar.Add(StreetCard());
            VisualElement gap = Ui.Spacer();
            gap.pickingMode = PickingMode.Ignore;
            bar.Add(gap);
            bar.Add(RushChip());
            bar.Add(NeedsPill());
            bar.Add(FindCard());
            bar.Add(SpeedCard());
            return bar;
        }

        /// <summary>A card: coloured tile, big line, small line.</summary>
        private static void Fill(VisualElement card, string icon, string tile, out Label main, out Label sub)
        {
            VisualElement t = Ui.El("top-tile", tile);
            t.pickingMode = PickingMode.Ignore;
            t.Add(Ui.Icon(icon));
            card.Add(t);
            VisualElement col = Ui.Col();
            col.pickingMode = PickingMode.Ignore;
            main = Ui.TitleText("", "top-main");
            sub = Ui.Text("", "top-sub");
            main.pickingMode = PickingMode.Ignore;
            sub.pickingMode = PickingMode.Ignore;
            col.Add(main);
            col.Add(sub);
            card.Add(col);
        }

        /// <summary>A card that can be clicked.</summary>
        private Button CardButton(Action click, params string[] classes)
        {
            Button b = new Button();
            b.text = "";
            b.AddToClassList("top-card");
            b.AddToClassList("top-click");
            for (int i = 0; i < classes.Length; i++) b.AddToClassList(classes[i]);
            b.clicked += () => { Ui.Click(); click(); UiRoot.MarkDirty(); };
            return b;
        }

        private VisualElement ClockCard()
        {
            VisualElement card = Ui.Row("top-card");
            Label time, day;
            Fill(card, "sun", "tile-sun", out time, out day);
            _ctx.Text(time, () => Sim.Clock.Text);
            _ctx.Text(day, () => Calendar.Name(Sim.Season) + ", day " + Sim.Day + (Sim.SiteCount >= 2 ? " \u00B7 " + Sim.HerePlace.Name : ""));
            VisualElement col = Ui.Col("top-day");
            VisualElement progress = Ui.Bar(0f);
            _ctx.BarValue(progress, () => (float)((Sim.Clock.Minute - Sim.Clock.OpenMinute) / Math.Max(1.0, Sim.Clock.CloseMinute - Sim.Clock.OpenMinute)));
            col.Add(progress);
            Label status = Ui.Text("", "top-sub");
            _ctx.Text(status, StatusText);
            col.Add(status);
            card.Add(col);
            Tooltip.Add(card, ClockTip);
            return card;
        }

        private string StatusText()
        {
            Simulation sim = Sim;
            if (sim.Phase == DayPhase.GameOver) return "Bankrupt";
            if (sim.Phase == DayPhase.Midnight) return "Midnight";
            if (sim.Clock.FastForward) return "Closed for today";
            if (sim.Clock.Closed) return "Last orders";
            return "Closes " + GameClock.Format(sim.Clock.CloseMinute);
        }

        private string ClockTip()
        {
            Simulation sim = Sim;
            StringBuilder sb = new StringBuilder();
            if (sim.Clock.FastForward) sb.Append("Closed, fast-forward to midnight.\n");
            else if (sim.Clock.Closed) sb.Append("Closing: last orders.\n");
            sb.Append("Opens ").Append(GameClock.Format(sim.Clock.OpenMinute)).Append(", closes ").Append(GameClock.Format(sim.Clock.CloseMinute))
              .Append(". After closing the line is still served, then the clock fast-forwards to midnight.\n");
            sb.Append(SeasonTip());
            Line(sb, "Today: " + sim.TodayEvent.TodayTitle + ". " + sim.TodayEvent.Text);
            Line(sb, sim.SpellText);
            if (sim.CityChip.Length > 0) Line(sb, World.Name(sim.CityHere) + ": " + sim.CityChip + ".");   // step 9.2
            else Line(sb, sim.StreetRhythmText(sim.City.Here));   // step 9.1
            if (sim.Raining) Line(sb, (sim.Weather.Shower ? (sim.Weather.Ducking(sim.Clock.Minute) ? "Shower: people duck in." : "Rain shower.") : "Raining.") + " More guests sit down and linger.");
            if (sim.Snowing) Line(sb, "Snowing: fewer people out, but guests sit and stay longer, and hot drinks sell twice as well.");
            if (sim.CandyGiven) Line(sb, "Candy handed out: more passersby stop for the rest of the day.");
            if (sim.Phase == DayPhase.Open && sim.SeasonLaunch && sim.SeasonalOnSale) Line(sb, "Seasonal menu: limited time! Seasonal items are extra popular.");
            if (sim.SingAlongOn) Line(sb, "Sing-along! Better ratings and more guests stop.");
            if (sim.TriviaOn) Line(sb, "Trivia night until 22:00: 30% more people walk by.");
            if (sim.MusicianPlaying) Line(sb, "A street musician is playing and draws more passersby.");
            if (sim.PlannedText.Length > 0) Line(sb, sim.PlannedText + " (Town, Your places)");
            foreach (string todo in sim.SiteToDoLines()) Line(sb, todo);
            Line(sb, sim.TempSuggestion());
            if (sim.SpecialNeedsPick) Line(sb, "Pick the chef's special in Food, Prices.");
            return sb.ToString();
        }

        private static void Line(StringBuilder sb, string s) { if (!string.IsNullOrEmpty(s)) sb.Append('\n').Append(s); }

        /// <summary>Step 1.2: "Spring, day 5 of 14, year 1. Next holiday: Spring street fair in 4 days."</summary>
        private string SeasonTip()
        {
            int until;
            EventDef h = Calendar.NextHoliday(Sim.Day, out until);
            string next = h == null ? "" : until == 0 ? " Today: " + h.HolidayName + "!" : " Next holiday: " + h.HolidayName + " in " + until + (until == 1 ? " day." : " days.");
            return Calendar.Describe(Sim.Day) + ", year " + Sim.Year + "." + next + " See Town, Calendar.";
        }

        private VisualElement CashCard()
        {
            VisualElement card = Ui.Row("top-card");
            Label cash, today;
            Fill(card, "coins", "tile-gold", out cash, out today);
            _ctx.Text(cash, () => Sim.State.Wallet.Unlimited ? "\u221E" : Ui.Money(Sim.Cash));
            _ctx.Class(cash, "t-bad", () => Sim.Cash < 0);
            _ctx.Text(today, () => Ui.Signed(Sim.TotalProfitToday) + " today");
            _ctx.Class(today, "t-good", () => Sim.TotalProfitToday >= 0);
            _ctx.Class(today, "t-bad", () => Sim.TotalProfitToday < 0);
            Tooltip.Add(card, () =>
            {
                Bank b = Sim.State.Bank;
                string s = "Cash on hand: " + (Sim.State.Wallet.Unlimited ? "unlimited" : Ui.Money(Sim.Cash)) + ".\nProfit so far today: " + Ui.Signed(Sim.TotalProfitToday) + ".";
                if (b.HasLoan) s += "\nStill owed to the bank: " + Ui.Money(b.PrincipalLeft) + ".";
                if (b.RedNights > 0) s += "\nIn the red: be above $0 at midnight or the stand goes bankrupt.";
                if (Sim.UseTodayText().Length > 0) s += "\n" + Sim.UseTodayText() + " (thrown out at midnight).";
                return s;
            });
            return card;
        }

        private VisualElement RatingCard()
        {
            VisualElement card = Ui.Row("top-card");
            Label rating, why;
            Fill(card, "star", "tile-orange", out rating, out why);
            _ctx.Text(rating, () => Sim.Reputation.ToString("0.0"));
            _ctx.Text(why, RatingSub);
            _ctx.Class(why, "t-warn", () => LostTopic() != null);
            Tooltip.Add(card, RatingTip);
            return card;
        }

        /// <summary>What has cost the most stars today (a whole star or more), or null.</summary>
        private string LostTopic()
        {
            string top = null;
            double most = 1.0;
            foreach (KeyValuePair<string, double> kv in Sim.Stats.StarsLost)
                if (kv.Value >= most) { most = kv.Value; top = kv.Key; }
            switch (top)
            {
                case RatingReason.Wait: return "long waits";
                case RatingReason.Food: return "the food";
                case RatingReason.Price: return "prices";
                case RatingReason.Clean: return "mess";
                case RatingReason.Place: return "the place";
                case RatingReason.Staff: return "service";
                default: return null;
            }
        }

        private string RatingSub()
        {
            string lost = LostTopic();
            return lost != null ? "Losing stars: " + lost : "Prices: " + Sim.PriceLabel;
        }

        private string RatingTip()
        {
            Simulation sim = Sim;
            StringBuilder sb = new StringBuilder("Your reputation: the average guest rating over the last 3 days. Higher ratings bring more passersby and better job applicants.");
            Line(sb, sim.ReviewsText);   // step 4.4
            Line(sb, "Prices: " + sim.PriceLabel + " (ratio " + sim.State.Prices.LabelRatio(sim.HasFryer).ToString("0.00") + " to fair). Cheaper brings more guests; pricier earns more per sale. Change them in Food.");
            if (sim.KnownAsName.Length > 0) Line(sb, "Known as " + sim.KnownAsName + ". " + sim.CuisineShareText() + ". " + sim.KnownAsEffectText());
            Line(sb, "Cleanliness " + sim.CleanlinessShown + "/100: " + sim.CleanEffectText() + (sim.TablesTidy ? " Tables are tidy." : ""));
            if (sim.MessCount > 0) Line(sb, sim.MessCount + (sim.MessCount == 1 ? " table has" : " tables have") + " a spill: idle staff wipe it first.");
            if (sim.HealthGrade.Length > 0) Line(sb, sim.HealthGradeText());
            return sb.ToString();
        }

        private VisualElement WaitingCard()
        {
            VisualElement card = Ui.Row("top-card");
            Label line, seats;
            Fill(card, "users", "tile-blue", out line, out seats);
            _ctx.Text(line, () => Sim.Queue.Count + " waiting");
            _ctx.Text(seats, () => SeatsTaken() + " of " + Sim.Seats.Count + " seats taken");
            Tooltip.Add(card, () =>
            {
                Simulation sim = Sim;
                StringBuilder sb = new StringBuilder("Line " + sim.Queue.Count + "/" + sim.MaxQueue + ". When the line is full, passersby walk on.");
                Line(sb, "Seats " + SeatsTaken() + "/" + sim.Seats.Count + ". Buy tables and benches in the Shop (" + KeyBinds.Label(KeyAction.Shop) + ").");
                Line(sb, "Served today: " + sim.Stats.Served + ".");
                if (sim.LingeringNow > 0) Line(sb, sim.LingeringNow + " lingering: they make the place look busy and inviting.");
                if (sim.Phase == DayPhase.Open) Line(sb, WindowText() + ".");
                if (sim.OpenDeliveries > 0) Line(sb, "Deliveries: " + sim.OpenDeliveries + " open. See Food, Delivery.");
                return sb.ToString();
            });
            return card;
        }

        /// <summary>Step 4.1: on a trip day, the truck with its live profit; click to watch it, or to come back.</summary>
        private VisualElement TruckCard()
        {
            Button card = CardButton(() => TruckSceneView.ToggleWatch());
            Label profit, what;
            Fill(card, "truck", "tile-red", out profit, out what);
            _ctx.Visible(card, TruckShown);
            _ctx.Text(profit, () => Sim.TruckOut ? "Truck " + Ui.Money(Math.Round(Sim.TruckToday.Profit)) : "Truck");
            _ctx.Text(what, () => TruckSceneView.Watching ? "Click to go back" : "Click to watch");
            Tooltip.Add(card, () =>
            {
                string s = Sim.TruckOut ? Sim.TruckToday.Event.Name + " " + Sim.TruckToday.Event.HoursText + ". Profit so far (crew pay included): " + Ui.Money(Math.Round(Sim.TruckToday.Profit)) + "." : "";
                s += "\n" + (TruckSceneView.Watching ? "Click to go back to the " + (Sim.AtRestaurant ? "restaurant" : "stand") + "." : "Click to watch the truck.");
                if (!Sim.Mode.IsStory) s += "\n\n" + ModeText() + ". " + ModeSub() + "\n" + ModeTip();
                return s;
            });
            return card;
        }

        private bool TruckShown() { return Sim.TruckOut || TruckSceneView.Watching; }

        /// <summary>Step 7.2: a game that is not Story says so; the tooltip lists what differs.</summary>
        /// <summary>Steps 9.1 and 9.2: what is special today or tomorrow where you are ("Match day tomorrow", "Typhoon in 2 days"). Hidden on other days.</summary>
        private VisualElement StreetCard()
        {
            VisualElement card = Ui.Row("top-card");
            Label name, sub;
            Fill(card, "sun", "tile-sun", out name, out sub);
            sub.AddToClassList("top-rule");
            _ctx.Visible(card, () => StreetNews().Length > 0);
            _ctx.Text(name, () => Sim.InCity(Balance.World.Home) ? Sim.HerePlace.Name : World.Name(Sim.CityHere));
            _ctx.Text(sub, StreetNews);
            Tooltip.Add(card, () => StreetNews() + ".\n" + (Sim.InCity(Balance.World.Home) ? Sim.HerePlace.Crowd : World.City(Sim.CityHere).RuleText));
            return card;
        }

        private string StreetNews()
        {
            string s = Sim.CityChip;
            if (s.Length > 0) return s;
            s = Sim.StreetRhythmText(Sim.City.Here);
            return s.Contains(" today") || s.Contains(" tomorrow") ? s : "";
        }

        private VisualElement ModeCard()
        {
            VisualElement card = Ui.Row("top-card");
            Label name, sub;
            Fill(card, "trophy", "tile-purple", out name, out sub);
            _ctx.Visible(card, () => !Sim.Mode.IsStory && !TruckShown());
            _ctx.Text(name, ModeText);
            _ctx.Text(sub, ModeSub);
            Tooltip.Add(card, ModeTip);
            return card;
        }

        private string ModeText() { return Sim.Challenge != null ? Sim.Challenge.Name : Modes.Name(Sim.Mode.Id); }

        private string ModeSub()
        {
            ChallengeDef d = Sim.Challenge;
            if (d == null) return "Your own rules";
            int left = Sim.ChallengeDaysLeft;
            return (Sim.ChallengeFinished ? "Over" : left + (left == 1 ? " day left" : " days left")) + " \u00B7 " + ChallengeDef.MedalName(d.MedalFor(Sim.ChallengeScoreNow()));
        }

        private string ModeTip()
        {
            List<string> d = Sim.Mode.Rules.Differences();
            string text = d.Count == 0 ? "The same rules as Story." : "Different from Story: " + string.Join(", ", d) + ".";
            return Sim.Mode.Pending != null ? text + " Your rule changes count from tomorrow." : text;
        }

        /// <summary>Step 11.1: shows when the line is busy at lunch or dinner.</summary>
        private VisualElement RushChip()
        {
            Button chip = CardButton(() => _ui.Rush.Start(), "rush-chip");
            chip.focusable = false;
            VisualElement pic = Ui.Pic("food_fx_flame", "orange", "fork");
            pic.pickingMode = PickingMode.Ignore;
            chip.Add(pic);
            Label word = Ui.TitleText("Rush hour \u00B7 Jump in", "side-title");
            word.pickingMode = PickingMode.Ignore;
            chip.Add(word);
            Label key = Ui.Bold(Ui.Text(KeyBinds.Label(KeyAction.JumpIn), "key"));
            key.pickingMode = PickingMode.Ignore;
            chip.Add(key);
            _ctx.Text(key, () => KeyBinds.Label(KeyAction.JumpIn));
            _ctx.Visible(chip, () => Sim.JumpInOffered && !TruckShown());
            // beside an open window the top bar has no room for the long chip
            _ctx.Text(word, () => _ui.Windows.AnyOpen || Comfort.TextSize > 0 ? "Jump in" : "Rush hour \u00B7 Jump in");
            _ctx.Add(() => { Ui.Show(pic, _ui.Windows.AnyOpen); Ui.Show(key, !_ui.Windows.AnyOpen); });
            _ctx.Add(() => chip.EnableInClassList("pulse", (int)(Time.unscaledTime / 0.7f) % 2 == 1));
            Tooltip.Add(chip, "Work the window yourself for about a minute: good timing makes orders faster and guests leave tips. Ignore it and nothing changes.");
            return chip;
        }

        private VisualElement NeedsPill()
        {
            Button pill = CardButton(() => _ui.Windows.Close(), "needs-pill");
            Label word = Ui.TitleText("Needs you", "side-title");
            word.pickingMode = PickingMode.Ignore;
            pill.Add(word);
            Label count = Ui.Bold(Ui.Text("", "count"));
            count.pickingMode = PickingMode.Ignore;
            pill.Add(count);
            _ctx.Text(count, () => NeedsYou.Current(Sim).Count.ToString());
            _ctx.Visible(pill, () => _ui.Windows.AnyOpen && _ui.Windows.OpenIsClosable && NeedsYou.Current(Sim).Count > 0);
            Tooltip.Add(pill, () =>
            {
                StringBuilder sb = new StringBuilder("Close this window to act on these:");
                foreach (Need n in NeedsYou.Current(Sim)) Line(sb, n.Title);
                return sb.ToString();
            });
            return pill;
        }

        private VisualElement FindCard()
        {
            Button card = CardButton(() => _ui.Find.Open(), "find-card");
            card.Add(Ui.Icon("search"));
            Label word = Ui.Text("Find anything", "find-word");
            word.pickingMode = PickingMode.Ignore;
            card.Add(word);
            Label key = Ui.Bold(Ui.Text(KeyBinds.Label(KeyAction.Follow), "key"));
            key.pickingMode = PickingMode.Ignore;
            card.Add(key);
            // the words give way when the bar gets full
            _ctx.Text(key, () => KeyBinds.Label(KeyAction.Follow));
            _ctx.Visible(word, () => Comfort.TextSize == 0 && Sim.Mode.IsStory && !TruckShown() && !_ui.Windows.AnyOpen && !Sim.JumpInOffered);
            _ctx.Enabled(card, () => _ui.Find.CanOpen);
            Tooltip.Add(card, () => "Find anything (" + KeyBinds.Label(KeyAction.Follow) + "): screens, dishes, people and products.");
            return card;
        }

        private VisualElement SpeedCard()
        {
            VisualElement card = Ui.Row("top-card", "speed-card");
            GameRunner r = _ui.Runner;
            card.Add(SpeedButton("pause", () => r.TogglePause(), () => r.Paused, "Pause (" + KeyBinds.Label(KeyAction.Pause) + ")"));
            card.Add(SpeedButton("play", () => r.SetSpeed(1), () => !r.Paused && (r.SpeedIndex == 1 || Sim.JumpInRunning), "Normal speed (key 1)"));
            card.Add(SpeedButton("fast", () => r.SetSpeed(r.SpeedIndex < 2 || r.SpeedIndex >= Balance.Time.SpeedSteps.Length - 1 ? 2 : r.SpeedIndex + 1),
                () => !r.Paused && r.SpeedIndex > 1 && !Sim.JumpInRunning, "Faster: 2x, 4x, 8x, 16x (keys 2 to 5)"));
            Label word = Ui.TitleText("", "speed-word");
            _ctx.Text(word, () => Balance.Time.SpeedSteps[Sim.JumpInRunning ? 1 : r.SpeedIndex].ToString("0") + "x");
            card.Add(word);
            Button gear = SpeedButton("gear", () => _ui.Windows.Toggle(GameWindows.Game), () => _ui.Windows.IsOpen(GameWindows.Game), null);
            _ctx.Enabled(gear, () => Sim.Phase == DayPhase.Open);
            Tooltip.Add(gear, () => Sim.Phase == DayPhase.Open ? "Menu (Esc): saves, sound and controls." : "The menu opens during the day. Finish the night first.");
            card.Add(gear);
            return card;
        }

        private Button SpeedButton(string icon, Action click, Func<bool> on, string tip)
        {
            Button b = new Button();
            b.text = "";
            b.AddToClassList("speed-btn");
            b.Add(Ui.Icon(icon));
            b.clicked += () => { Ui.Click(); click(); UiRoot.MarkDirty(); };
            _ctx.Class(b, "on", on);
            if (tip != null) Tooltip.Add(b, tip);
            return b;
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

        // ------------------------------------------------------------------ bottom buttons

        private VisualElement BuildDock()
        {
            VisualElement wrap = Ui.El("dock-wrap");
            wrap.pickingMode = PickingMode.Ignore;
            VisualElement dock = Ui.Row("dock");
            foreach (WindowDef d in GameWindows.DockOrder(_ui.Windows))
            {
                WindowDef def = d;
                Button b = new Button();
                b.text = "";
                b.AddToClassList("dock-btn");
                b.AddToClassList("area-" + def.Color);
                VisualElement pic = Ui.El("dock-pic");
                pic.pickingMode = PickingMode.Ignore;
                VisualElement image = Ui.Pic(def.Pic);
                image.pickingMode = PickingMode.Ignore;
                pic.Add(image);
                b.Add(pic);
                Label l = Ui.TitleText(def.DockLabel ?? def.Title, "dock-label");
                l.pickingMode = PickingMode.Ignore;
                b.Add(l);
                Label badge = Ui.Bold(Ui.Text("", "dock-badge"));
                badge.pickingMode = PickingMode.Ignore;
                b.Add(badge);
                _ctx.Add(() =>
                {
                    int n = 0;
                    foreach (Need need in NeedsYou.Current(Sim)) if (need.Window == def.Id) n++;
                    Ui.Show(badge, n > 0);
                    string s = n.ToString();
                    if (badge.text != s) badge.text = s;
                });
                b.clicked += () => { Ui.Click(); _ui.Windows.Toggle(def.Id); UiRoot.MarkDirty(); };
                _ctx.Class(b, "on", () => _ui.Windows.IsOpen(def.Id));
                if (def.Locked != null)
                {
                    _ctx.Enabled(b, () => def.Locked() == null);
                    Tooltip.Add(b, () => def.Locked() ?? def.Help);
                }
                else if (def.Help != null) Tooltip.Add(b, def.Help);
                dock.Add(b);
            }
            wrap.Add(dock);
            // the buttons are for the working day; at midnight and after a bankruptcy the big windows take over
            _ctx.Visible(wrap, () => Sim.Phase == DayPhase.Open && !Sim.JumpInRunning);   // step 11.1: the rush panel takes its place
            return wrap;
        }
    }
}
