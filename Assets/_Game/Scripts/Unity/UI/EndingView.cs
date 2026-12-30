using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    /// <summary>
    /// The ending (step 13.4, spec docs/specs/13.4-ending.md): a few pages over your own place at night, turned by the player.
    /// <see cref="UiRoot"/> ticks it; while it is on, the rest of the screen is hidden and keys go to <see cref="HandleKey"/>.
    /// </summary>
    public sealed class EndingView
    {
        private const float Yaw = 225f, Swing = 18f, SwingSpeed = 0.07f, Pitch = 24f, Zoom = 7.5f;
        private const int ConfettiCount = 60;
        private static readonly Vector3 Place = new Vector3(1.5f, 0f, 4.5f);   // the camera's home spot
        private static readonly string[] ConfettiColours = { "c-tomato", "c-amber", "c-good", "c-sky", "c-heart" };

        private sealed class Piece { public VisualElement E; public float X, Y, Speed, Phase; }

        private readonly UiRoot _ui;
        private readonly VisualElement _layer;
        private readonly List<Action<VisualElement>> _pages = new List<Action<VisualElement>>();
        private readonly List<Piece> _confetti = new List<Piece>();
        private readonly System.Random _dice = new System.Random(134);
        private VisualElement _stage, _sky, _foot;
        private EndingData _data;
        private IsoCameraRig _rig;
        private int _page, _generation;
        private bool _replay, _wasPaused;
        private float _time;

        public bool On { get; private set; }

        public EndingView(UiRoot ui, VisualElement layer)
        {
            _ui = ui;
            _layer = layer;
        }

        private IsoCameraRig Rig
        {
            get
            {
                if (_rig == null && Camera.main != null) _rig = Camera.main.GetComponent<IsoCameraRig>();
                return _rig;
            }
        }

        /// <summary>Every frame. True while the ending has the screen.</summary>
        public bool Tick()
        {
            Simulation sim = _ui.Sim;
            if (On && (_ui.Runner.InMenu || _ui.Runner.Generation != _generation)) Shut();   // another game was loaded
            if (!On)
            {
                if (_ui.Runner.InMenu || !sim.EndingDue || ShopMode.Active || PhotoMode.Active) return false;
                Open(false);
            }
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            _time += dt;
            if (Rig != null) Rig.Cinema(Place, Yaw + Swing * Mathf.Sin(_time * SwingSpeed), Pitch, Zoom);
            Fall(dt);
            return true;
        }

        /// <summary>Goals > "Watch the ending".</summary>
        public void Replay()
        {
            Simulation sim = _ui.Sim;
            if (!On && sim.CanReplayEnding && !sim.JumpInRunning) Open(true);
        }

        private void Open(bool replay)
        {
            On = true;
            _replay = replay;
            _generation = _ui.Runner.Generation;
            _wasPaused = _ui.Runner.Paused;
            _ui.Runner.Paused = true;
            _ui.Find.Close();
            _ui.CardGuestId = -1;
            _ui.Windows.ForceClose();
            _ui.Windows.ClearHistory();
            _ui.SetEndingUi(true);
            if (Rig != null) Rig.BeginCinema();
            // at midnight the day's own jingle is already playing
            if (replay && AudioDirector.Instance != null) AudioDirector.Instance.Play("chapter_complete");
            _data = _ui.Sim.EndingStory(PhotoStore.Exists);
            _time = 0f;
            Build();
            Turn(0);
        }

        /// <summary>Keep playing, or Skip: mark it seen and give the screen back.</summary>
        public void Close()
        {
            if (!On) return;
            if (!_replay) _ui.Sim.CloseEnding();
            Shut();
            UiRoot.MarkDirty();
        }

        private void Shut()
        {
            On = false;
            _ui.Runner.Paused = _wasPaused;
            _layer.Clear();
            _confetti.Clear();
            _data = null;
            _ui.SetEndingUi(false);
            if (Rig != null) Rig.EndCinema();
            Tooltip.Hide();
        }

        public void HandleKey(Event e)
        {
            if (!On) return;
            switch (KeyBinds.Canon(e.keyCode, KeyAction.Mute))   // the mute key can be changed
            {
                case KeyCode.Escape: Close(); break;
                case KeyCode.RightArrow: case KeyCode.Space: case KeyCode.Return: case KeyCode.KeypadEnter:
                    if (_page < _pages.Count - 1) Turn(_page + 1);
                    else if (e.keyCode != KeyCode.RightArrow) Close();
                    break;
                case KeyCode.LeftArrow: case KeyCode.Backspace: Turn(_page - 1); break;
                case KeyCode.M: if (AudioDirector.Instance != null) AudioDirector.Instance.ToggleMute(); break;
                default: return;
            }
            e.Use();
        }

        // ------------------------------------------------------------------ the frame

        private void Build()
        {
            _layer.Clear();
            _layer.Add(Ui.El("end-shade"));
            _sky = Ui.El("end-sky");
            _sky.pickingMode = PickingMode.Ignore;
            _layer.Add(_sky);
            _layer.Add(Ui.El("end-bar", "end-bar-top"));
            _layer.Add(Ui.El("end-bar", "end-bar-bottom"));

            _stage = Ui.El("end-stage");
            _stage.pickingMode = PickingMode.Ignore;
            _layer.Add(_stage);
            _foot = Ui.Row("end-foot");
            _foot.pickingMode = PickingMode.Ignore;
            _layer.Add(_foot);

            Button skip = Btn("Skip", Close, "ghost");
            skip.AddToClassList("end-skip");
            _layer.Add(skip);

            _pages.Clear();
            _pages.Add(OpeningPage);
            _pages.Add(StoryPage);
            if (_data.Photos.Count > 0) _pages.Add(PhotosPage);
            if (_data.People.Count > 0) _pages.Add(PeoplePage);
            _pages.Add(NumbersPage);
            _pages.Add(PaperPage);
        }

        private void Turn(int page)
        {
            if (page < 0 || page >= _pages.Count) return;
            _page = page;
            bool last = page == _pages.Count - 1;

            _stage.Clear();
            VisualElement card = Ui.Card("modal", "end-card");
            _pages[page](card);
            _stage.Add(card);
            card.schedule.Execute(() => card.AddToClassList("in")).StartingIn(30);

            _foot.Clear();
            Button back = Btn("Back", () => Turn(_page - 1), "", "arrowleft");
            back.SetEnabled(page > 0);
            back.style.visibility = page > 0 ? Visibility.Visible : Visibility.Hidden;
            _foot.Add(back);
            VisualElement dots = Ui.Row("end-dots");
            for (int i = 0; i < _pages.Count; i++)
            {
                VisualElement dot = Ui.El("end-dot");
                dot.EnableInClassList("on", i == page);
                dots.Add(dot);
            }
            _foot.Add(dots);
            if (!last) _foot.Add(Btn("Next", () => Turn(_page + 1), "primary", "arrowright"));
            else
            {
                _foot.Add(Btn("Watch again", () => Turn(0)));
                _foot.Add(Btn("Keep playing", Close, "primary"));
            }

            _sky.Clear();
            _confetti.Clear();
            if (last) { Confetti(); if (AudioDirector.Instance != null) AudioDirector.Instance.Play("newspaper"); }
        }

        private void Confetti()
        {
            for (int i = 0; i < ConfettiCount; i++)
            {
                Piece p = new Piece
                {
                    E = Ui.El("end-confetti", ConfettiColours[i % ConfettiColours.Length]),
                    X = (float)_dice.NextDouble() * 1590f, Y = (float)_dice.NextDouble() * 900f - 300f,
                    Speed = 60f + (float)_dice.NextDouble() * 90f, Phase = (float)_dice.NextDouble() * 6f
                };
                p.E.pickingMode = PickingMode.Ignore;
                _sky.Add(p.E);
                _confetti.Add(p);
            }
            Fall(0f);
        }

        private void Fall(float dt)
        {
            for (int i = 0; i < _confetti.Count; i++)
            {
                Piece p = _confetti[i];
                p.Y += p.Speed * dt;
                if (p.Y > 910f) p.Y = -20f;
                p.E.style.left = p.X + 18f * Mathf.Sin(_time * 1.7f + p.Phase);
                p.E.style.top = p.Y;
            }
        }

        private static Button Btn(string text, Action go, string kind = "", string icon = null)
        {
            Button b = Ui.Btn(text, go, kind, icon);
            b.focusable = false;   // Enter and Space come through HandleKey, not twice
            return b;
        }

        // ------------------------------------------------------------------ the pages

        private static void Head(VisualElement card, string kicker, string title)
        {
            card.Add(Ui.BoldText(kicker.ToUpperInvariant(), "end-kicker"));
            card.Add(Ui.TitleText(title, "end-title", "t-wrap"));
        }

        private VisualElement Logo()
        {
            BrandState b = _ui.Sim.Brand;
            if (!b.Set) return Ui.Pic("burger", "red", "trophy");
            VisualElement e = Ui.El("brand-logo", "end-logo");
            e.style.backgroundImage = new StyleBackground(BrandArt.Logo(b));
            return e;
        }

        private void OpeningPage(VisualElement card)
        {
            card.Add(Logo());
            Head(card, "Day " + _data.Day, _data.Title);
            if (_ui.Sim.Brand.Set) card.Add(Ui.Text(_data.Name, "end-name", "t-wrap"));
            card.Add(Ui.Text(_data.Opening, "end-text", "t-wrap"));
        }

        private void StoryPage(VisualElement card)
        {
            Head(card, "Your story", "How you got here");
            for (int i = 0; i < _data.Moments.Count; i++)
            {
                EndingMoment m = _data.Moments[i];
                VisualElement row = Ui.Row("end-moment");
                row.Add(Ui.BoldText("Day " + m.Day, "end-day"));
                VisualElement col = Ui.Col("grow");
                col.Add(Ui.Text(m.Section, "clip-section"));
                col.Add(Ui.BoldText(m.Title, "end-moment-title", "t-wrap"));
                row.Add(col);
                card.Add(row);
            }
        }

        private static VisualElement Print(PhotoRecord p, string cls)
        {
            VisualElement print = Ui.El("end-print", cls);
            Image img = new Image();
            img.AddToClassList("end-photo");
            img.scaleMode = ScaleMode.ScaleAndCrop;
            Texture2D t = PhotoStore.Thumb(p.File);
            if (t != null) img.image = t;
            print.Add(img);
            print.Add(Ui.Text("Day " + p.Day + ", " + GameClock.Format(p.Minute), "t-small", "t-soft"));
            return print;
        }

        private void PhotosPage(VisualElement card)
        {
            Head(card, "Your photos", "The moments you kept");
            VisualElement grid = Ui.Row("end-grid");
            for (int i = 0; i < _data.Photos.Count; i++) grid.Add(Print(_data.Photos[i], "tilt" + (i % 3)));
            card.Add(grid);
        }

        private void PeoplePage(VisualElement card)
        {
            Head(card, "The people", "Who was there");
            for (int i = 0; i < _data.People.Count; i++)
            {
                EndingPerson p = _data.People[i];
                VisualElement row = Ui.Row("end-person");
                row.Add(GameWindows.PersonTile(p.Who, true));
                VisualElement col = Ui.Col("grow");
                VisualElement top = Ui.Row();
                top.Add(Ui.BoldText(p.Who.Name, "end-moment-title"));
                VisualElement hearts = Ui.Hearts(p.Hearts, Balance.Regulars.MaxHearts);
                hearts.style.marginLeft = 10;
                top.Add(hearts);
                col.Add(top);
                col.Add(Ui.Text("\u201C" + p.Line + "\u201D", "t-soft", "t-wrap"));
                row.Add(col);
                card.Add(row);
            }
            if (_data.TeamLine.Length > 0) card.Add(Ui.Text(_data.TeamLine, "end-text", "t-wrap"));
        }

        private void NumbersPage(VisualElement card)
        {
            Head(card, "Your numbers", "All of it, added up");
            VisualElement grid = Ui.Row("end-grid");
            for (int i = 0; i < _data.Stats.Count; i++)
            {
                EndingStat s = _data.Stats[i];
                VisualElement tile = Ui.El("end-stat");
                tile.Add(Ui.Icon(s.Icon, "end-stat-icon"));
                tile.Add(Ui.TitleText(s.Value, "end-stat-value"));
                tile.Add(Ui.Text(s.Label, "t-small", "t-soft", "t-wrap", "t-center"));
                grid.Add(tile);
            }
            card.Add(grid);
        }

        private void PaperPage(VisualElement card)
        {
            card.AddToClassList("end-paper");
            card.Add(Ui.TitleText("The Daily Bite", "end-masthead"));
            card.Add(Ui.BoldText("SPECIAL EDITION  \u00B7  DAY " + _data.Day, "end-kicker"));
            card.Add(Ui.TitleText(_data.Headline, "end-title", "t-wrap"));
            VisualElement row = Ui.Row("end-story");
            row.Add(_data.PaperPhoto != null ? Print(_data.PaperPhoto, "tilt1") : Logo());
            row.Add(Ui.Text(_data.Paper, "end-text", "t-wrap", "grow"));
            card.Add(row);
            card.Add(Ui.TitleText("Thank you for playing", "end-thanks"));
        }
    }
}
