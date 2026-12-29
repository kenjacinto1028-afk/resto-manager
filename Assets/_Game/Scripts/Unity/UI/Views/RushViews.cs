using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    /// <summary>
    /// Step 11.1 and 12.4: the rush hour panel at the bottom: the guest, a stage with big food, the timing control, and streak, tips,
    /// time and Stop. The brain (Simulation.JumpIn) runs and judges the games; this only draws them and passes on the button. Every
    /// element is made once and only moved afterwards. The result card is in FloatingView.
    /// </summary>
    public sealed class RushView
    {
        public const string EasyKey = "rush_easy";
        private const int Dots = 24, Flames = 5, Puffs = 7, Drops = 6, Bubbles = 6, Stars = 12, Smokes = 6;
        private const float RingSize = 76f, DotSize = 8f;
        // where things are on the stage, in pixels from its top (the stylesheet uses the same numbers)
        private const float SpoutY = 90f, GlassTop = 92f, GlassInside = 127f;
        private const float HeatReach = 0.45f;

        private readonly UiRoot _ui;
        private readonly VisualElement _wrap, _stage, _cookLayer, _pourLayer, _serveLayer, _tool, _food, _cook, _cookGood, _cookPerfect, _cookMarker,
            _face, _order, _time, _shadow, _goal, _tap, _stream, _glass, _fill, _pourGood, _pourPerfect, _pourLine, _pop, _popDish, _flame, _action;
        private readonly Label _name, _orderText, _title, _hint, _actionText, _popWord, _streak, _tips, _seconds;
        private readonly Button _pause;
        private readonly VisualElement[] _dots = new VisualElement[Dots];
        private readonly VisualElement[] _flames = new VisualElement[Flames], _puffs = new VisualElement[Puffs], _drops = new VisualElement[Drops];
        private readonly VisualElement[] _bubbles = new VisualElement[Bubbles], _stars = new VisualElement[Stars], _smokes = new VisualElement[Smokes];
        private readonly VisualElement[] _dishPics = new VisualElement[4];
        private readonly Label[] _dishNames = new Label[4];
        private JumpInGame _shown;
        private JumpInRun _run;
        private bool _shownAny, _cameraMoved;
        private int _ownCount, _generation = -1, _games, _streakShown = -1, _secondsShown = -1;
        private double _tipsShown = -1;
        private float _last, _fx;
        private string _dishId, _popId;
        private JumpInKind _popKind;

        private Simulation Sim { get { return _ui.Sim; } }

        public RushView(UiRoot ui, VisualElement layer)
        {
            _ui = ui;
            _wrap = Ui.El("rush-wrap");
            _wrap.pickingMode = PickingMode.Ignore;
            VisualElement card = Ui.El("side-card", "rush-panel");
            _wrap.Add(card);
            layer.Add(_wrap);

            // left: who is at the window
            VisualElement left = Ui.Col("rush-left");
            _face = Ui.El("rush-face");
            _name = Ui.TitleText("", "rush-name", "t-wrap", "t-center");
            _order = Ui.Row("rush-pics");
            _orderText = Ui.Text("", "t-small", "t-soft", "t-wrap", "t-center");
            left.Add(_face);
            left.Add(_name);
            left.Add(_order);
            left.Add(_orderText);
            card.Add(left);

            // middle: the stage, and the control under it
            VisualElement mid = Ui.Col("rush-mid");
            VisualElement box = Ui.El("rush-box");
            _stage = Decor("rush-stage");
            _stage.pickingMode = PickingMode.Position;
            _stage.Add(Decor("rush-counter"));

            _cookLayer = Decor("rush-layer");
            for (int i = 0; i < Flames; i++)
            {
                _flames[i] = Fx("flame", "rush-flame");
                _flames[i].style.marginLeft = (i - Flames / 2) * 38f - 30f;
            }
            _tool = Decor("rush-tool");
            _food = Decor("rush-food");
            _shadow = Decor("rush-shadow");
            _cookLayer.Add(_tool);
            for (int i = 0; i < Flames; i++) _cookLayer.Add(_flames[i]);
            _cookLayer.Add(_shadow);
            _cookLayer.Add(_food);
            for (int i = 0; i < Drops; i++) _cookLayer.Add(_drops[i] = Fx("drop", "rush-drop"));
            for (int i = 0; i < Puffs; i++) _cookLayer.Add(_puffs[i] = Fx("puff", "rush-puff"));
            _stage.Add(_cookLayer);

            _pourLayer = Decor("rush-layer");
            _goal = Decor("rush-goal");
            _stream = Decor("rush-stream");
            _tap = Decor("rush-tap");
            SetPic(_tap, "food_k_tap");
            _glass = Decor("rush-glass");
            _pourGood = Decor("rush-level-good");
            _pourPerfect = Decor("rush-level-perfect");
            _fill = Decor("rush-fill");
            _fill.Add(Decor("rush-foam"));
            for (int i = 0; i < Bubbles; i++)
            {
                _fill.Add(_bubbles[i] = Decor("rush-bubble"));
                _bubbles[i].style.left = Length.Percent(10f + 78f * Rnd(i, 3));
            }
            _pourLine = Decor("rush-line");
            for (int i = 0; i < 10; i++) _pourLine.Add(Decor("rush-dash"));
            Label tag = Ui.Bold(Ui.Text("Fill to here", "rush-tag"));
            tag.pickingMode = PickingMode.Ignore;
            _pourLine.Add(tag);
            _glass.Add(_pourGood);
            _glass.Add(_pourPerfect);
            _glass.Add(_fill);
            _glass.Add(Decor("rush-shine"));
            _glass.Add(_pourLine);
            _pourLayer.Add(_goal);
            _pourLayer.Add(_stream);
            _pourLayer.Add(_tap);
            _pourLayer.Add(_glass);
            _stage.Add(_pourLayer);

            _serveLayer = Ui.Row("rush-layer", "rush-serve");
            _serveLayer.pickingMode = PickingMode.Ignore;
            for (int i = 0; i < 4; i++)
            {
                int n = i;
                VisualElement tile = Ui.Col("rush-dish");
                _dishPics[i] = Decor("rush-dish-slot");
                _dishNames[i] = Ui.Bold(Ui.Text("", "t-small", "t-wrap", "t-center", "rush-dish-name"));
                _dishNames[i].pickingMode = PickingMode.Ignore;
                Label key = Ui.Bold(Ui.Text((i + 1).ToString(), "key", "rush-key"));
                key.pickingMode = PickingMode.Ignore;
                tile.Add(_dishPics[i]);
                tile.Add(_dishNames[i]);
                tile.Add(key);
                tile.RegisterCallback<PointerDownEvent>(e => Pick(n));
                _serveLayer.Add(tile);
            }
            _stage.Add(_serveLayer);

            VisualElement bar = Decor("rush-time");
            _time = Decor("rush-time-fill");
            bar.Add(_time);
            _stage.Add(bar);
            _title = Ui.TitleText("", "rush-title");
            _title.pickingMode = PickingMode.Ignore;
            _stage.Add(_title);
            box.Add(_stage);

            // the pop lies over the stage and is not clipped, so stars can fly out of it
            _pop = Decor("rush-pop");
            for (int i = 0; i < Smokes; i++) _pop.Add(_smokes[i] = Fx("puff", "rush-smoke"));
            _popDish = Decor("rush-pop-dish");
            _pop.Add(_popDish);
            for (int i = 0; i < Stars; i++) _pop.Add(_stars[i] = Fx("star", "rush-star"));
            _popWord = Ui.Title(Ui.Text("", "rush-word"));
            _popWord.pickingMode = PickingMode.Ignore;
            _pop.Add(_popWord);
            box.Add(_pop);
            mid.Add(box);

            VisualElement controls = Ui.Row("rush-controls");
            _cook = Ui.El("rush-track");
            _cookGood = Decor("rush-good");
            _cookPerfect = Decor("rush-perfect");
            _cookPerfect.Add(Fx("star", "rush-zone-star"));
            _cookMarker = Decor("rush-marker");
            _cookMarker.Add(Decor("rush-marker-dot"));
            _cook.Add(_cookGood);
            _cook.Add(_cookPerfect);
            _cook.Add(_cookMarker);
            _cook.RegisterCallback<PointerDownEvent>(e => Press());
            controls.Add(_cook);

            _action = Ui.El("btn", "btn-primary", "rush-action");
            _actionText = Ui.Bold(new Label(""));   // no "t" class: it takes the button's colour
            _actionText.AddToClassList("btn-label");
            _actionText.pickingMode = PickingMode.Ignore;
            Label space = Ui.Bold(Ui.Text("Space", "key", "rush-space"));
            space.pickingMode = PickingMode.Ignore;
            _action.Add(_actionText);
            _action.Add(space);
            _action.RegisterCallback<PointerDownEvent>(e => Press());
            _action.RegisterCallback<PointerUpEvent>(e => Release());
            controls.Add(_action);
            mid.Add(controls);
            _hint = Ui.Text("", "t-small", "t-wrap", "t-center", "rush-hint");
            mid.Add(_hint);
            card.Add(mid);

            // right: time left, streak, tips
            VisualElement right = Ui.Col("rush-right");
            VisualElement ring = Ui.El("rush-ring");
            for (int i = 0; i < Dots; i++)
            {
                VisualElement dot = Ui.El("rush-dot");
                float a = i * Mathf.PI * 2f / Dots;
                float r = (RingSize - DotSize) / 2f;
                dot.style.left = r + r * Mathf.Sin(a);
                dot.style.top = r - r * Mathf.Cos(a);
                ring.Add(dot);
                _dots[i] = dot;
            }
            _seconds = Ui.Bold(Ui.Text("", "rush-seconds"));
            ring.Add(_seconds);
            right.Add(ring);
            VisualElement streak = Ui.Row("rush-streak");
            VisualElement flameBox = Ui.El("rush-streak-box");
            _flame = Fx("flame", "rush-streak-flame");
            flameBox.Add(_flame);
            _streak = Ui.Title(Ui.Text("", "rush-streak-text"));
            streak.Add(flameBox);
            streak.Add(_streak);
            Tooltip.Add(streak, "Perfect steps in a row. A longer streak means bigger tips.");
            right.Add(streak);
            _tips = Ui.Bold(Ui.Text("", "t-money", "rush-tips"));
            right.Add(_tips);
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
            else if (g.Kind == JumpInKind.Pour) { Sim.JumpInAct(JumpInKind.Pour, -1); Sound("soda_pop", 0.7f); }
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

        /// <summary>The sound and the pop come from <see cref="Tick"/>, which also sees the games the brain judged by itself.</summary>
        private static void Judged(JumpInGrade? grade)
        {
            if (grade != null) UiRoot.MarkDirty();
        }

        /// <summary>Every frame.</summary>
        public void Tick()
        {
            if (_generation != _ui.Runner.Generation) { _generation = _ui.Runner.Generation; _cameraMoved = false; _shown = null; _run = null; }
            bool on = Sim.JumpInRunning;
            Camera(on);
            Ui.Show(_wrap, on && !_ui.Windows.AnyOpen);
            if (!on) { _shown = null; return; }
            Sim.JumpInEasy = PlayerPrefs.GetInt(EasyKey, 0) != 0;
            JumpInRun run = Sim.JumpIn;
            JumpInGame g = Sim.JumpInGameNow;
            if (run != _run) { _run = run; _games = 0; _popId = null; _dishId = null; _shownAny = false; }
            // a game was judged: keep its dish for the pop, before the next one takes the stage
            if (run.Games != _games)
            {
                _games = run.Games;
                StartPop(_shown != null ? _shown.DishId : _dishId, _shown != null ? _shown.Kind : JumpInKind.Cook, run.LastWord, run.LastWordAge);
            }
            if (g != _shown || !_shownAny) Show(g);
            Score(run);

            float t = g != null ? (float)g.Elapsed : (float)run.LastWordAge;
            _fx += Mathf.Max(0f, t - _last) * (g != null && g.Kind == JumpInKind.Cook ? 0.6f + 1.2f * Heat(g) : 0.6f);
            _last = t;
            _time.style.width = Percent(g == null ? 0 : 1.0 - g.Elapsed / System.Math.Max(0.01, g.Window));
            _time.EnableInClassList("low", g != null && g.Elapsed > g.Window * 0.7);

            if (g == null) Cooking(0.12f, t);
            else if (g.Kind == JumpInKind.Cook) { _cookMarker.style.left = Percent(g.Marker); Cooking(Heat(g), t); }
            else if (g.Kind == JumpInKind.Pour) Pouring(g, t);
            Pop(run, g);
        }

        private void Score(JumpInRun run)
        {
            double left = run.MinutesLeft / Balance.Time.GameMinutesPerSimSecond;
            int seconds = Mathf.CeilToInt((float)left);
            if (seconds != _secondsShown) { _secondsShown = seconds; Set(_seconds, seconds + "s"); }
            int lit = Mathf.CeilToInt((float)(Dots * run.MinutesLeft / Balance.JumpIn.Minutes));
            for (int i = 0; i < Dots; i++) _dots[i].EnableInClassList("on", i >= Dots - lit);
            if (run.Tips != _tipsShown) { _tipsShown = run.Tips; Set(_tips, "Tips " + Ui.Money(run.Tips)); }
            if (run.Streak != _streakShown)
            {
                _streakShown = run.Streak;
                Set(_streak, "x" + run.Streak);
                float size = 26f + 3.5f * Mathf.Min(8, run.Streak);
                _flame.style.width = size;
                _flame.style.height = size;
                _flame.style.opacity = run.Streak > 0 ? 1f : 0.35f;
            }
            // a new Perfect makes the flame jump
            float bump = run.LastWord == "Perfect!" && run.LastWordAge < 0.35 ? Mathf.Sin((float)run.LastWordAge / 0.35f * Mathf.PI) : 0f;
            Scale(_flame, 1f + 0.4f * bump);
            Set(_pause, _ui.Runner.Paused ? "Resume" : "Pause");
        }

        private static float Heat(JumpInGame g) { return Mathf.Clamp01(1f - Mathf.Abs((float)(g.Marker - g.Target)) / HeatReach); }

        /// <summary>Flames, steam, jumping drops and the food's wobble: all grow as the marker nears the target.</summary>
        private void Cooking(float heat, float t)
        {
            for (int i = 0; i < Flames; i++)
            {
                float flick = Mathf.Sin(t * 13f + i * 1.9f);
                float s = 0.5f + 0.6f * heat + 0.09f * flick;
                Scale(_flames[i], s * 0.9f, s * (1f + 0.1f * Mathf.Sin(t * 19f + i)));
                Move(_flames[i], 0f, -8f * heat);
            }
            // the hotter, the more and the bigger, rising beside the food and past its top
            int puffs = 2 + Mathf.RoundToInt((Puffs - 2) * heat);
            for (int i = 0; i < Puffs; i++)
            {
                float p = Frac(_fx * 0.55f + Rnd(i, 1) + i / (float)Puffs);
                float beside = (i % 2 == 0 ? -1f : 1f) * (i < 5 ? 62f + 46f * Rnd(i, 2) : 24f * Rnd(i, 2));
                Move(_puffs[i], beside + Mathf.Sin(p * 5f + i) * 8f, -p * (60f + 50f * heat));
                Scale(_puffs[i], (0.45f + 0.62f * p) * (0.6f + 0.55f * heat));
                _puffs[i].style.opacity = i < puffs && heat > 0f ? Mathf.Min(1f, 1.5f * Mathf.Sin(p * Mathf.PI)) * (0.55f + 0.4f * heat) : 0f;
            }
            int drops = _shown == null ? 0 : Mathf.RoundToInt(Drops * heat);
            for (int i = 0; i < Drops; i++)
            {
                float p = Frac(_fx * 1.3f + Rnd(i, 4));
                float side = i % 2 == 0 ? -1f : 1f;
                Move(_drops[i], side * (48f + 40f * Rnd(i, 5) + 30f * p), -Mathf.Sin(p * Mathf.PI) * (28f + 40f * Rnd(i, 6) * heat));
                Turn(_drops[i], side * (p - 0.5f) * 90f);
                _drops[i].style.opacity = i < drops ? 1f - p * p : 0f;
            }
            float wobble = _shown == null ? 0f : heat * heat;
            Move(_food, Mathf.Sin(t * 27f) * 2.5f * wobble, -Mathf.Abs(Mathf.Sin(t * 14f)) * 5f * wobble);
            Turn(_food, Mathf.Sin(t * 19f) * 3f * wobble);
        }

        private void Pouring(JumpInGame g, float t)
        {
            float fill = (float)g.Fill;
            _fill.style.height = Percent(fill);
            Ui.Show(_stream, g.Holding);
            if (g.Holding)
            {
                float surface = GlassTop + GlassInside * (1f - fill);
                _stream.style.height = Mathf.Max(0f, surface - SpoutY + 4f);
                Scale(_stream, 1f + 0.18f * Mathf.Sin(t * 31f), 1f);
            }
            for (int i = 0; i < Bubbles; i++)
            {
                float p = Frac(t * (0.7f + 0.5f * Rnd(i, 7)) + Rnd(i, 8));
                _bubbles[i].style.bottom = Percent(p * 0.9f);
                _bubbles[i].style.opacity = fill > 0.05f ? 0.75f * (1f - p * 0.6f) : 0f;
            }
        }

        private void StartPop(string dishId, JumpInKind kind, string word, double age)
        {
            _popId = dishId;
            _popKind = kind;
            if (age > 0.95) return;
            SetDish(_popDish, dishId, kind == JumpInKind.Cook);
            Set(_popWord, word);
            _popWord.EnableInClassList("good", word == "Good");
            _popWord.EnableInClassList("missed", word == "Missed");
            bool miss = word == "Missed";
            if (miss) Sound("ui_error", 0.45f);
            else if (word == "Good") Sound("serve_plate", 0.6f);
            else { Sound("open_bell", 0.6f); Sound("sale_coins", 0.5f); }
        }

        /// <summary>The show after a game, from its age, so it pauses with the game. It never takes a click.</summary>
        private void Pop(JumpInRun run, JumpInGame g)
        {
            float age = (float)run.LastWordAge;
            bool perfect = run.LastWord == "Perfect!", miss = run.LastWord == "Missed";
            float length = perfect ? 0.95f : 0.8f;
            bool live = run.Games > 0 && age < length;
            Ui.Show(_pop, live);
            _stage.style.translate = new StyleTranslate(new Translate(live && miss && age < 0.3f ? Mathf.Sin(age * 70f) * 9f * (1f - age / 0.3f) : 0f, 0f));
            // the next dish waits while the last one is in the air
            _food.style.opacity = live && !miss && age < length - 0.15f ? 0f : 1f;
            if (!live) return;
            float fade = Mathf.Clamp01((length - age) / 0.2f);

            // the dish jumps over the pan; it stands aside when the next game needs the middle, and is left out over the four cards
            bool dish = !miss && _popId != null && (g == null || g.Kind != JumpInKind.Serve);
            Ui.Show(_popDish, dish);
            if (dish)
            {
                float up = Mathf.Sin(Mathf.Clamp01(age / (perfect ? 0.7f : 0.45f)) * Mathf.PI);
                bool aside = g != null && g.Kind == JumpInKind.Pour;
                Move(_popDish, aside ? 230f : 0f, -up * (perfect ? 46f : 24f) + (aside ? 16f : 0f));
                Turn(_popDish, perfect ? up * 14f : 0f);
                Scale(_popDish, (aside ? 0.75f : 1f) + (perfect ? 0.14f : 0.05f) * up);
                _popDish.style.opacity = fade;
            }

            // over the four cards the word is small and up beside the title, and no star crosses the dishes: they must be read at once
            bool cards = g != null && g.Kind == JumpInKind.Serve;
            int stars = cards ? 0 : perfect ? Stars : miss ? 0 : 5;
            float fly = 1f - Mathf.Pow(1f - Mathf.Clamp01(age / 0.7f), 3f);
            for (int i = 0; i < Stars; i++)
            {
                bool shows = i < stars;
                Ui.Show(_stars[i], shows);
                if (!shows) continue;
                float a = i * Mathf.PI * 2f / stars + 0.26f;
                float far = (perfect ? 1f : 0.65f) * (i % 2 == 0 ? 1f : 0.78f);
                Move(_stars[i], Mathf.Cos(a) * (60f + 190f * fly) * far, Mathf.Sin(a) * (30f + 85f * fly) * far);
                Scale(_stars[i], (perfect ? 1.15f : 0.8f) - 0.35f * fly);
                Turn(_stars[i], age * 200f + i * 23f);
                _stars[i].style.opacity = fade;
            }
            for (int i = 0; i < Smokes; i++)
            {
                Ui.Show(_smokes[i], miss);
                if (!miss) continue;
                float p = Mathf.Clamp01(age / length);
                Move(_smokes[i], (i - (Smokes - 1) / 2f) * (34f + 22f * p), -p * (40f + 45f * Rnd(i, 9)) + 24f * Rnd(i, 10));
                Scale(_smokes[i], 0.8f + 0.9f * p);
                _smokes[i].style.opacity = 0.95f * (1f - p);
            }
            // the word bounces in: small, too big, right
            Move(_popWord, cards ? 170f : 0f, cards ? -31f : 0f);
            Scale(_popWord, (cards ? 0.55f : 1f) * (age < 0.13f ? 0.4f + age / 0.13f * 0.85f : age < 0.26f ? 1.25f - (age - 0.13f) / 0.13f * 0.25f : 1f));
            _popWord.style.opacity = fade;
        }

        private void Show(JumpInGame g)
        {
            _shown = g;
            _shownAny = true;
            _ownCount = Sim.OwnDishes.Count;   // asking binds the catalogue to this game's own dishes, before names and machines are read
            _last = 0f;
            JumpInKind kind = g != null ? g.Kind : JumpInKind.Cook;   // waiting shows the pan on a low flame
            Ui.Show(_cookLayer, kind == JumpInKind.Cook);
            Ui.Show(_pourLayer, kind == JumpInKind.Pour);
            Ui.Show(_serveLayer, kind == JumpInKind.Serve);
            Ui.Show(_cook, g != null && g.Kind == JumpInKind.Cook);
            Ui.Show(_action, g != null && g.Kind != JumpInKind.Serve);
            Ui.Show(_hint, g != null && g.Hint);
            _order.Clear();
            _face.Clear();
            Ui.Show(_face, g != null);
            Ui.Show(_food, g != null);
            Ui.Show(_shadow, g != null && Sits(g.DishId));
            _action.EnableInClassList("rush-pour-button", kind == JumpInKind.Pour);
            if (g == null)
            {
                SetPic(_tool, "food_k_pan");
                _tool.EnableInClassList("plain", !Ui.HasPic("food_k_pan"));
                Set(_name, "Ready");
                Set(_orderText, "The next step is on its way.");
                Set(_title, "Next order coming up");
                return;
            }
            _dishId = g.DishId;
            _face.Add(FloatingView.Portrait(Find(g.GuestId)));
            Set(_name, g.GuestName);
            Set(_orderText, g.OrderText);
            FloatingView.OrderPics(_order, g.OrderText);
            double k = Sim.JumpInEasy ? Balance.JumpIn.EasyFactor : 1.0;
            if (g.Kind == JumpInKind.Cook)
            {
                string tool = "food_k_" + Tool(g.DishId);
                SetPic(_tool, tool);
                _tool.EnableInClassList("plain", !Ui.HasPic(tool));
                SetDish(_food, g.DishId, true);
                Set(_title, "Cook: stop in the green");
                Set(_hint, "Press Space, or click, when the marker is in the green. The middle is perfect.");
                Set(_actionText, "Stop!");
                Zone(_cookGood, g.Target, Balance.JumpIn.CookGood * k);
                Zone(_cookPerfect, g.Target, Balance.JumpIn.CookPerfect * k);
                Sound("grill_place", 0.5f);
            }
            else if (g.Kind == JumpInKind.Pour)
            {
                SetDish(_goal, g.DishId, false);
                Color colour = DrinkColour(g.DishId);
                _fill.style.backgroundColor = colour;
                _stream.style.backgroundColor = colour;
                Set(_title, "Pour: let go at the line");
                Set(_hint, "Hold Space, or the button, to fill the glass. Let go when it reaches the line.");
                Set(_actionText, "Hold to pour");
                Level(_pourGood, g.Target, Balance.JumpIn.PourGood * k);
                Level(_pourPerfect, g.Target, Balance.JumpIn.PourPerfect * k);
                _pourLine.style.bottom = Percent(g.Target);
                _fill.style.height = Percent(0);
                Ui.Show(_stream, false);
            }
            else
            {
                Set(_title, "Serve: which dish is theirs?");
                Set(_hint, "Click their dish, or press 1 to 4. Fast is perfect.");
                for (int i = 0; i < g.Choices.Length && i < 4; i++)
                {
                    MenuItemDef d = Catalog.Item(g.Choices[i]);
                    SetDish(_dishPics[i], g.Choices[i], false);
                    Set(_dishNames[i], d != null ? d.Name : g.Choices[i]);
                }
            }
        }

        private Guest Find(int id)
        {
            for (int i = 0; i < Sim.Guests.Count; i++) if (Sim.Guests[i].Id == id) return Sim.Guests[i];
            return null;
        }

        /// <summary>What the dish is cooked in: by its machine; the stand's own food has none.</summary>
        private static string Tool(string dishId)
        {
            if (dishId == Catalog.HotDog || dishId == Catalog.Burger) return "grill";
            if (dishId == Catalog.Fries) return "basket";
            MenuItemDef d = Catalog.Item(dishId);
            switch (d != null ? d.Machine : null)
            {
                case "grill": case "kgrill": case "bar": return "grill";
                case "fryer": return "basket";
                case "oven": case "tandoor": return "tray";
                case "wok": return "wok";
                case "pasta": case "noodle": case "stockpot": return "pot";
                case "steamer": case "bamboo": return "steamer";
                default: return "pan";
            }
        }

        /// <summary>The colour of a drink in the glass; amber when we do not know it.</summary>
        private static Color DrinkColour(string id)
        {
            int rgb;
            return CharacterLook.Hex(id != null && Drinks.TryGetValue(id, out rgb) ? rgb : 0xF2A02B);
        }

        private static readonly Dictionary<string, int> Drinks = new Dictionary<string, int>
        {
            { "soda", 0xB4532E }, { "lemonade", 0xF7D348 }, { "cocoa", 0x8A5236 }, { "coffee", 0x6B4026 }, { "iced_coffee", 0xB0825C },
            { "berry_tea", 0xB83C64 }, { "pumpkin_lemonade", 0xF29A3A }, { "peppermint_cocoa", 0x97604E }, { "horchata", 0xE6D2AE },
            { "calamansi", 0xD9D23C }, { "jasmine_tea", 0xD9AE4E }, { "barley_tea", 0xB57530 }, { "mango_lassi", 0xF7B232 },
            { "masala_chai", 0xC08654 }, { "green_tea", 0xA3BC4E }, { "draft_beer", 0xEBA51C }, { "cider", 0xD9892A },
            { "house_brew", 0x9C5524 }, { "thai_iced_tea", 0xE8853E }, { "viet_coffee", 0x7A4A2C }, { "craft_soda", 0xE0603C },
            { "house_wine", 0x8E2343 }, { "mint_tea", 0x86BA6C }, { "matcha_latte", 0x97B75E }, { "root_beer_float", 0x7B432A },
            { "agua_fresca", 0xEF6676 }, { "cocktail", 0xEE628A }
        };

        /// <summary>Puts a dish in a holder: the food alone when there is such a picture and it is wanted, else the dish on its plate.</summary>
        private static void SetDish(VisualElement holder, string dishId, bool bare)
        {
            holder.Clear();
            if (dishId == null) return;
            VisualElement pic = bare && Ui.HasPic("food_c_" + dishId) ? Ui.Pic("food_c_" + dishId) : Ui.DishPic(dishId);
            pic.pickingMode = PickingMode.Ignore;
            pic.AddToClassList("rush-dish-pic");
            if (bare && Sits(dishId)) pic.AddToClassList("sits");
            holder.Add(pic);
        }

        /// <summary>The stand's burger and hot dog fill their whole picture: a little smaller, they sit on the grill.</summary>
        private static bool Sits(string dishId) { return dishId == Catalog.Burger || dishId == Catalog.HotDog; }

        private static VisualElement Decor(string cls)
        {
            VisualElement e = Ui.El(cls);
            e.pickingMode = PickingMode.Ignore;
            return e;
        }

        private static void SetPic(VisualElement e, string name)
        {
            Texture2D t = Ui.PicTexture(name);
            e.style.backgroundImage = t != null ? new StyleBackground(t) : new StyleBackground(StyleKeyword.None);
        }

        /// <summary>One small effect. Without its picture it stays a plain coloured blob (class "plain").</summary>
        private static VisualElement Fx(string name, string cls)
        {
            VisualElement e = Decor(cls);
            SetPic(e, "food_fx_" + name);
            e.EnableInClassList("plain", !Ui.HasPic("food_fx_" + name));
            return e;
        }

        private void Camera(bool on)
        {
            if (on == _cameraMoved || PhotoMode.Active) return;
            IsoCameraRig rig = _ui.Rig;
            if (rig == null) return;
            _cameraMoved = on;
            if (!on) { rig.LookHome(); return; }
            Vec2 window = Layout.QueueSpot(0);
            // toward the camera, so the window stays above the tall panel
            rig.LookAway(Vector3.zero, new Vector3((float)window.X + 1.8f, 0f, (float)window.Z + 1.8f), 6f);
        }

        private static float Frac(float v) { return v - Mathf.Floor(v); }
        /// <summary>A fixed "random" number 0..1 for particle i, so nothing needs dice.</summary>
        private static float Rnd(int i, int salt) { return Frac(Mathf.Sin(i * 12.9898f + salt * 78.233f) * 43758.5453f); }

        private static void Move(VisualElement e, float x, float y) { e.style.translate = new StyleTranslate(new Translate(x, y)); }
        private static void Scale(VisualElement e, float s) { Scale(e, s, s); }
        private static void Scale(VisualElement e, float x, float y) { e.style.scale = new StyleScale(new Scale(new Vector3(x, y, 1f))); }
        private static void Turn(VisualElement e, float degrees) { e.style.rotate = new StyleRotate(new Rotate(new Angle(degrees, AngleUnit.Degree))); }

        private static Length Percent(double v) { return new Length((float)System.Math.Max(0, System.Math.Min(1, v)) * 100f, LengthUnit.Percent); }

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
        private static void Set(Button b, string s) { Ui.SetBtnText(b, s); }
    }

    public sealed partial class FloatingView
    {
        /// <summary>Step 11.1: the grade at the end of a rush hour, as a big round letter and stars (step 12.4).</summary>
        private void BuildRushResult(VisualElement card, JumpInRun r)
        {
            card.style.width = 420;
            card.Add(Ui.Bold(Ui.Text("Rush hour done", "modal-title", "t-wrap", "t-center")));
            VisualElement badge = Ui.El("rush-grade", "rush-grade-" + r.Grade.ToLowerInvariant());
            badge.Add(Ui.Title(Ui.Text(r.Grade, "rush-grade-letter")));
            card.Add(badge);
            VisualElement stars = Ui.Row("rush-stars");
            int n = r.Grade == "A" ? 3 : r.Grade == "B" ? 2 : 1;
            for (int i = 0; i < 3; i++) stars.Add(Ui.Icon("star", i < n ? "" : "off"));
            card.Add(stars);
            card.Add(Ui.Text("Grade " + r.Grade + ". " + (r.Grade == "A" ? "Brilliant. The crew are smiling." : r.Grade == "B" ? "Nice work at the window." : "Every bit helped."), "modal-text", "t-wrap", "t-center"));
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
