using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    /// <summary>
    /// Step 11.1: the rush hour panel at the bottom: guest and order, the timing game, and streak, tips, time and Stop. The brain
    /// (Simulation.JumpIn) runs and judges the games; this only draws them and passes on the button. The result card is in FloatingView.
    /// </summary>
    public sealed class RushView
    {
        public const string EasyKey = "rush_easy";
        private const int Dots = 24;
        private const float RingSize = 76f, DotSize = 8f;

        private readonly UiRoot _ui;
        private readonly VisualElement _wrap, _cook, _cookGood, _cookPerfect, _cookMarker, _pour, _pourFill, _pourGood, _pourPerfect, _pourLine, _serve, _order;
        private readonly Label _name, _orderText, _title, _hint, _word, _streak, _tips, _seconds;
        private readonly Button _pause;
        private readonly VisualElement _action;
        private readonly Label _actionText;
        private readonly VisualElement[] _dots = new VisualElement[Dots];
        private readonly VisualElement[] _tiles = new VisualElement[4];
        private JumpInGame _shown;
        private bool _shownAny, _cameraMoved;
        private int _generation = -1;

        private Simulation Sim { get { return _ui.Sim; } }

        public RushView(UiRoot ui, VisualElement layer)
        {
            _ui = ui;
            _wrap = Ui.El("rush-wrap");
            _wrap.pickingMode = PickingMode.Ignore;
            VisualElement card = Ui.El("side-card", "rush-panel");
            _wrap.Add(card);
            layer.Add(_wrap);

            VisualElement left = Ui.Col("rush-left");
            _name = Ui.TitleText("", "side-title", "t-wrap");
            _orderText = Ui.Text("", "t-small", "t-soft", "t-wrap");
            _order = Ui.Row("rush-pics");
            left.Add(_name);
            left.Add(_orderText);
            left.Add(_order);
            card.Add(left);

            VisualElement mid = Ui.Col("rush-mid");
            VisualElement head = Ui.Row("rush-head");
            _title = Ui.TitleText("", "rush-title");
            _word = Ui.Bold(Ui.Text("", "rush-word"));
            head.Add(_title);
            head.Add(Ui.Spacer());
            head.Add(_word);
            mid.Add(head);
            _hint = Ui.Text("", "t-small", "t-wrap", "rush-hint");
            mid.Add(_hint);

            VisualElement field = Ui.Row("rush-field");
            _cook = Ui.El("rush-track");
            _cookGood = Ui.El("rush-good");
            _cookPerfect = Ui.El("rush-perfect");
            _cookMarker = Ui.El("rush-marker");
            _cook.Add(_cookGood);
            _cook.Add(_cookPerfect);
            _cook.Add(_cookMarker);
            _cook.RegisterCallback<PointerDownEvent>(e => Press());
            field.Add(_cook);

            _pour = Ui.El("rush-glass");
            _pourGood = Ui.El("rush-level-good");
            _pourPerfect = Ui.El("rush-level-perfect");
            _pourFill = Ui.El("rush-fill");
            _pourLine = Ui.El("rush-line");
            _pour.Add(_pourGood);
            _pour.Add(_pourPerfect);
            _pour.Add(_pourFill);
            _pour.Add(_pourLine);
            field.Add(_pour);

            _serve = Ui.Row("rush-serve");
            field.Add(_serve);

            _action = Ui.El("btn", "btn-primary", "rush-action");
            _actionText = Ui.Bold(Ui.Text(""));
            _actionText.pickingMode = PickingMode.Ignore;
            _action.Add(_actionText);
            _action.RegisterCallback<PointerDownEvent>(e => Press());
            _action.RegisterCallback<PointerUpEvent>(e => Release());
            field.Add(_action);
            mid.Add(field);
            card.Add(mid);

            VisualElement right = Ui.Col("rush-right");
            VisualElement top = Ui.Row("rush-score");
            VisualElement ring = Ui.El("rush-ring");
            for (int i = 0; i < Dots; i++)
            {
                VisualElement dot = Ui.El("rush-dot");
                float a = i * (float)System.Math.PI * 2f / Dots;
                float r = (RingSize - DotSize) / 2f;
                dot.style.left = r + r * (float)System.Math.Sin(a);
                dot.style.top = r - r * (float)System.Math.Cos(a);
                ring.Add(dot);
                _dots[i] = dot;
            }
            _seconds = Ui.Bold(Ui.Text("", "rush-seconds"));
            ring.Add(_seconds);
            top.Add(ring);
            VisualElement words = Ui.Col("rush-words");
            _streak = Ui.Bold(Ui.Text(""));
            _tips = Ui.Bold(Ui.Text("", "t-money"));
            words.Add(_streak);
            words.Add(_tips);
            top.Add(words);
            right.Add(top);
            VisualElement buttons = Ui.Row("rush-buttons");
            _pause = Ui.Btn("Pause", () => _ui.Runner.TogglePause());
            _pause.AddToClassList("btn-small");
            _pause.focusable = false;
            Button stop = Ui.Btn("Stop", () => Sim.StopJumpIn());
            stop.AddToClassList("btn-small");
            stop.focusable = false;
            Tooltip.Add(stop, "End the rush now. You keep what you earned.");
            buttons.Add(_pause);
            buttons.Add(stop);
            right.Add(buttons);
            card.Add(right);
            Ui.Show(_wrap, false);
        }

        /// <summary>The "Jump in" button and the J key.</summary>
        public void Start()
        {
            if (ShopMode.Active || PhotoMode.Active) return;
            Sim.JumpInEasy = PlayerPrefs.GetInt(EasyKey, 0) != 0;
            if (!Sim.StartJumpIn()) return;
            _ui.Windows.Close();
            _shownAny = false;
            UiRoot.MarkDirty();
        }

        /// <summary>A rush is on and nothing lies over it (a paused rush, or one with a window open, waits).</summary>
        private bool Playable { get { return Sim.JumpInRunning && !_ui.Runner.Paused && !_ui.Windows.AnyOpen && !_ui.Find.IsOpen && !ShopMode.Active; } }

        /// <summary>Space or the mouse button went down.</summary>
        public void Press()
        {
            if (!Playable) return;
            JumpInGame g = Sim.JumpInGameNow;
            if (g == null) return;
            if (g.Kind == JumpInKind.Cook) Judged(Sim.JumpInAct(JumpInKind.Cook, g.Marker));
            else if (g.Kind == JumpInKind.Pour) { Sim.JumpInAct(JumpInKind.Pour, -1); Sound("soda_pop", 0.8f); }
        }

        /// <summary>...and came up again: only the pour cares.</summary>
        public void Release()
        {
            if (!Sim.JumpInRunning) return;
            JumpInGame g = Sim.JumpInGameNow;
            if (g != null && g.Kind == JumpInKind.Pour && g.Holding) Judged(Sim.JumpInAct(JumpInKind.Pour, g.Fill));
        }

        /// <summary>A dish of the Serve game, 0 to 3 (keys 1 to 4).</summary>
        public void Pick(int i)
        {
            if (Playable) Judged(Sim.JumpInAct(JumpInKind.Serve, i));
        }

        private static void Sound(string name, float volume)
        {
            if (AudioDirector.Instance != null) AudioDirector.Instance.Play(name, volume);
        }

        private void Judged(JumpInGrade? grade)
        {
            if (grade == null) return;
            if (grade != JumpInGrade.Miss) Sound(grade == JumpInGrade.Perfect ? "open_bell" : "ui_click", 0.7f);
            UiRoot.MarkDirty();
        }

        /// <summary>Every frame.</summary>
        public void Tick()
        {
            if (_generation != _ui.Runner.Generation) { _generation = _ui.Runner.Generation; _cameraMoved = false; _shown = null; }
            bool on = Sim.JumpInRunning;
            Camera(on);
            Ui.Show(_wrap, on && !_ui.Windows.AnyOpen);
            if (!on) { _shown = null; return; }
            Sim.JumpInEasy = PlayerPrefs.GetInt(EasyKey, 0) != 0;
            JumpInRun run = Sim.JumpIn;
            JumpInGame g = Sim.JumpInGameNow;
            if (g != _shown || !_shownAny) Show(g);

            Set(_streak, run.Streak > 0 ? "Streak " + run.Streak : "No streak yet");
            Set(_tips, "Tips " + Ui.Money(run.Tips));
            double left = run.MinutesLeft / Balance.Time.GameMinutesPerSimSecond;
            Set(_seconds, Mathf.CeilToInt((float)left) + "s");
            int lit = Mathf.CeilToInt((float)(Dots * run.MinutesLeft / Balance.JumpIn.Minutes));
            for (int i = 0; i < Dots; i++) _dots[i].EnableInClassList("on", i >= Dots - lit);
            Set(_word, run.LastWordAge < 1.2 ? run.LastWord : "");
            _word.EnableInClassList("t-good", run.LastWord != "Missed");
            _word.EnableInClassList("t-bad", run.LastWord == "Missed");
            Ui.SetBtnText(_pause, _ui.Runner.Paused ? "Resume" : "Pause");

            if (g == null) return;
            if (g.Kind == JumpInKind.Cook) Left(_cookMarker, g.Marker);
            else if (g.Kind == JumpInKind.Pour) _pourFill.style.height = Percent(g.Fill);
        }

        private void Show(JumpInGame g)
        {
            _shown = g;
            _shownAny = true;
            Ui.Show(_cook, g != null && g.Kind == JumpInKind.Cook);
            Ui.Show(_pour, g != null && g.Kind == JumpInKind.Pour);
            Ui.Show(_serve, g != null && g.Kind == JumpInKind.Serve);
            Ui.Show(_action, g != null && g.Kind != JumpInKind.Serve);
            Ui.Show(_hint, g != null && g.Hint);
            _order.Clear();
            if (g == null)
            {
                Set(_name, "Ready");
                Set(_orderText, "The next step is on its way.");
                Set(_title, "Get ready...");
                return;
            }
            Set(_name, g.GuestName);
            Set(_orderText, g.OrderText);
            FloatingView.OrderPics(_order, g.OrderText);
            double k = Sim.JumpInEasy ? Balance.JumpIn.EasyFactor : 1.0;
            if (g.Kind == JumpInKind.Cook)
            {
                Set(_title, "Cook: stop in the green");
                Set(_hint, "Press Space, or click, when the marker is in the green. The middle is perfect.");
                Set(_actionText, "Stop it (Space)");
                Zone(_cookGood, g.Target, Balance.JumpIn.CookGood * k);
                Zone(_cookPerfect, g.Target, Balance.JumpIn.CookPerfect * k);
            }
            else if (g.Kind == JumpInKind.Pour)
            {
                Set(_title, "Pour: let go at the line");
                Set(_hint, "Hold Space, or the button, to fill the glass. Let go when it reaches the line.");
                Set(_actionText, "Hold to pour (Space)");
                Level(_pourGood, g.Target, Balance.JumpIn.PourGood * k);
                Level(_pourPerfect, g.Target, Balance.JumpIn.PourPerfect * k);
                _pourLine.style.bottom = Percent(g.Target);
                _pourFill.style.height = Percent(0);
            }
            else
            {
                Set(_title, "Serve: which dish is theirs?");
                Set(_hint, "Click their dish, or press 1 to 4. Fast is perfect.");
                _serve.Clear();
                for (int i = 0; i < g.Choices.Length; i++)
                {
                    int n = i;
                    MenuItemDef d = Catalog.Item(g.Choices[i]);
                    VisualElement tile = Ui.Col("rush-dish");
                    VisualElement pic = Ui.DishPic(g.Choices[i]);
                    pic.pickingMode = PickingMode.Ignore;
                    pic.AddToClassList("rush-dish-pic");
                    tile.Add(pic);
                    Label l = Ui.Text(d != null ? d.Name : g.Choices[i], "t-small", "t-wrap", "t-center");
                    l.pickingMode = PickingMode.Ignore;
                    tile.Add(l);
                    Label key = Ui.Bold(Ui.Text((i + 1).ToString(), "key", "rush-key"));
                    key.pickingMode = PickingMode.Ignore;
                    tile.Add(key);
                    tile.RegisterCallback<PointerDownEvent>(e => Pick(n));
                    _serve.Add(tile);
                    _tiles[i] = tile;
                }
            }
        }

        private void Camera(bool on)
        {
            if (on == _cameraMoved || PhotoMode.Active) return;
            IsoCameraRig rig = _ui.Rig;
            if (rig == null) return;
            _cameraMoved = on;
            if (!on) { rig.LookHome(); return; }
            Vec2 window = Layout.QueueSpot(0);
            // a little toward the camera, so the window stays above the panel
            rig.LookAway(Vector3.zero, new Vector3((float)window.X + 0.7f, 0f, (float)window.Z + 0.7f), 6f);
        }

        private static Length Percent(double v) { return new Length((float)System.Math.Max(0, System.Math.Min(1, v)) * 100f, LengthUnit.Percent); }
        private static void Left(VisualElement e, double at) { e.style.left = Percent(at); }

        private static void Zone(VisualElement e, double middle, double half)
        {
            double from = System.Math.Max(0, middle - half), to = System.Math.Min(1, middle + half);
            e.style.left = Percent(from);
            e.style.width = Percent(to - from);
        }

        private static void Level(VisualElement e, double middle, double half)
        {
            double from = System.Math.Max(0, middle - half), to = System.Math.Min(1, middle + half);
            e.style.bottom = Percent(from);
            e.style.height = Percent(to - from);
        }

        private static void Set(TextElement l, string s) { if (l.text != s) l.text = s; }
    }

    public sealed partial class FloatingView
    {
        /// <summary>Step 11.1: the grade at the end of a rush hour.</summary>
        private void BuildRushResult(VisualElement card, JumpInRun r)
        {
            card.style.width = 420;
            card.Add(Ui.Bold(Ui.Text("Rush hour: grade " + r.Grade, "modal-title", "t-wrap")));
            card.Add(Ui.Text(r.Grade == "A" ? "Brilliant. The crew are smiling." : r.Grade == "B" ? "Nice work at the window." : "Every bit helped.", "modal-text"));
            VisualElement stats = Ui.El("card-sunken");
            Label helped = Ui.KeyValue(stats, "Guests helped", r.Helped.ToString());
            Label tips = Ui.KeyValue(stats, "Tips", Ui.Money(r.Tips));
            Ui.KeyValue(stats, "Best streak", r.BestStreak.ToString());
            _modalCtx.Text(tips, () => Ui.Money(r.Tips));
            _modalCtx.Text(helped, () => r.Helped.ToString());
            card.Add(stats);
            VisualElement foot = Ui.Row();
            foot.style.marginTop = 12;
            foot.Add(Ui.Spacer());
            foot.Add(Ui.Btn("Continue", () => { Sim.CloseJumpInResult(); UiRoot.MarkDirty(); }, "primary"));
            card.Add(foot);
        }
    }
}
