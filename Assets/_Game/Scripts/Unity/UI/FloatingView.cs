using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    /// <summary>
    /// Everything that floats over the scene: toasts (short messages), the guest card, the tutorial card,
    /// and the pop-ups that need an answer: manager moments and the game-over screen.
    /// </summary>
    public sealed partial class FloatingView
    {
        private readonly UiRoot _ui;
        private readonly VisualElement _toasts, _modals;
        private readonly UiCtx _cardCtx, _tutCtx, _modalCtx;
        private Simulation Sim { get { return _ui.Sim; } }

        // toasts
        private readonly Dictionary<GameRunner.Toast, Label> _toastViews = new Dictionary<GameRunner.Toast, Label>();
        private readonly List<GameRunner.Toast> _gone = new List<GameRunner.Toast>();

        // guest card
        private int _guestShown = -2;

        // tutorial
        private VisualElement _tut;
        private string _tutShown;
        private bool _tutEndArmed;
        private bool _tutDirty;   // play test 1: redraw even when the key is the same (null once the tutorial is over)
        private float _tutEndArmedUntil;

        // modal
        private VisualElement _modal;
        private object _modalFor;
        private float _next;

        public FloatingView(UiRoot ui, VisualElement cards, VisualElement toasts, VisualElement modals)
        {
            _ui = ui;
            _toasts = toasts;
            _modals = modals;
            _cardCtx = new UiCtx(ui.Runner, ui);
            _tutCtx = new UiCtx(ui.Runner, ui);
            _modalCtx = new UiCtx(ui.Runner, ui);
            _column = Ui.El("side-col");
            _column.pickingMode = PickingMode.Ignore;
            cards.Add(_column);
            _needsSlot = Slot("needs-slot");
            _guestSlot = Slot("guest-slot");
            _tutSlot = Slot("tut-slot");
        }

        public void Tick(bool now)
        {
            TickToasts();
            if (!now && Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.15f;
            TickModal();
            TickColumn();
            TickNeeds();
            TickGuestCard();
            TickTutorial();
            _cardCtx.Refresh();
            _tutCtx.Refresh();
            _modalCtx.Refresh();
        }

        // ------------------------------------------------------------------ toasts

        public void TickToasts()
        {
            List<GameRunner.Toast> list = _ui.Runner.Toasts;
            for (int i = 0; i < list.Count; i++)
            {
                GameRunner.Toast t = list[i];
                Label l;
                if (!_toastViews.TryGetValue(t, out l))
                {
                    VisualElement box = Ui.Row("toast");
                    box.pickingMode = PickingMode.Ignore;
                    l = Ui.Text(t.Text);
                    l.pickingMode = PickingMode.Ignore;
                    box.Add(l);
                    box.AddToClassList("fade");
                    _toasts.Add(box);
                    VisualElement b = box;
                    box.schedule.Execute(() => b.RemoveFromClassList("fade")).StartingIn(20);
                    _toastViews[t] = l;
                }
                // fade out during the last half second
                if (t.ExpiresAt - Time.unscaledTime < 0.5f && l.parent != null) l.parent.AddToClassList("fade");
            }
            _gone.Clear();
            foreach (KeyValuePair<GameRunner.Toast, Label> kv in _toastViews)
            {
                if (!list.Contains(kv.Key)) _gone.Add(kv.Key);
            }
            for (int i = 0; i < _gone.Count; i++)
            {
                Label l = _toastViews[_gone[i]];
                if (l.parent != null) l.parent.RemoveFromHierarchy();
                _toastViews.Remove(_gone[i]);
            }
        }

        // ------------------------------------------------------------------ the right column

        private readonly VisualElement _column, _needsSlot, _guestSlot, _tutSlot;
        private string _needsShown = "";
        private bool _allNeeds;

        private VisualElement Slot(string cls)
        {
            VisualElement e = Ui.El(cls);
            e.pickingMode = PickingMode.Ignore;
            _column.Add(e);
            return e;
        }

        private void TickColumn()
        {
            WindowManager w = _ui.Windows;
            bool centred = w.AnyOpen && w.Def(w.OpenId).Centered;
            Ui.Show(_column, !centred && w.Look != "brand");   // step 6.10: the card beside is too wide to share
            _column.EnableInClassList("beside-detail", w.DetailOpen && !centred);
        }

        private void TickNeeds()
        {
            List<Need> list = _ui.Windows.AnyOpen ? null : NeedsYou.Current(Sim);
            StringBuilder sb = new StringBuilder();
            if (list != null) foreach (Need n in list) sb.Append(n.Title).Append(n.Sub).Append((int)n.Level).Append('|');
            int few = _ui.CardGuestId >= 0 ? 1 : 3;   // one line leaves room for the guest card
            string key = sb.Length == 0 ? "" : sb.Append(_allNeeds).Append(few).ToString();
            if (key == _needsShown) return;
            _needsShown = key;
            _needsSlot.Clear();
            _needsSlot.EnableInClassList("expanded", _allNeeds);
            if (key.Length == 0) return;

            VisualElement card = Ui.El("side-card", "needs-card");
            VisualElement head = Ui.Row();
            head.Add(Ui.TitleText("Needs you", "side-title"));
            head.Add(Ui.Bold(Ui.Text(list.Count.ToString(), "count")));
            card.Add(head);
            ScrollView scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.AddToClassList("needs-list");
            int shown = _allNeeds ? list.Count : Mathf.Min(few, list.Count);
            for (int i = 0; i < shown; i++)
            {
                Need n = list[i];
                VisualElement row = Ui.Row("need");
                VisualElement tile = Ui.El("top-tile", n.Level == Severity.Red ? "tile-red" : n.Level == Severity.Amber ? "tile-amber" : "tile-green");
                tile.Add(Ui.Icon(n.Icon));
                row.Add(tile);
                VisualElement col = Ui.Col();
                col.Add(Ui.Bold(Ui.Text(n.Title, "need-title")));
                col.Add(Ui.Text(n.Sub, "need-sub"));
                row.Add(col);
                Button go = Ui.Btn(n.Button, () => n.Go(_ui));
                go.AddToClassList("btn-small");
                if (n.Dismiss == null) row.Add(go);
                else
                {
                    // a line that can be closed puts its buttons under the words, so the words keep their width
                    row.AddToClassList("need-closable");
                    VisualElement buttons = Ui.Row("need-buttons");
                    Button no = Ui.Btn("Not now", () => n.Dismiss(_ui), "ghost");
                    no.AddToClassList("btn-small");
                    Tooltip.Add(no, "This does not come back. My brand stays in Build, under Style.");
                    buttons.Add(no);
                    buttons.Add(go);
                    row.Add(buttons);
                }
                scroll.Add(row);
            }
            card.Add(scroll);
            if (list.Count > few)
            {
                Button more = Ui.Btn(_allNeeds ? "Show fewer" : "and " + (list.Count - few) + " more", () => { _allNeeds = !_allNeeds; }, "ghost");
                more.AddToClassList("btn-small");
                card.Add(more);
            }
            _needsSlot.Add(card);
        }

        // ------------------------------------------------------------------ guest card

        /// <summary>A guest's picture: a regular's own, else their model's. A guest who is gone gets the plain one.</summary>
        internal static VisualElement Portrait(Guest g)
        {
            string who = g == null ? "guest_short" : g.Regular != null ? g.Regular.Def.Id : CharacterLook.Of(g).Model.ToLowerInvariant();
            return Ui.Pic("person_" + who, "pink", "people");
        }

        /// <summary>The same model the street shows, as a portrait.</summary>
        private static VisualElement Face(Guest g)
        {
            VisualElement face = Ui.El("face");
            VisualElement pic = Portrait(g);
            pic.AddToClassList("face-pic");
            face.Add(pic);
            return face;
        }

        /// <summary>Pictures of the dishes named in the order text.</summary>
        /// <summary>The order names this dish itself, not a longer dish that has the same words in it ("Tea" in "Milk tea").</summary>
        private static bool NamesDish(string order, string dish)
        {
            for (int at = order.IndexOf(dish, StringComparison.Ordinal); at >= 0; at = order.IndexOf(dish, at + 1, StringComparison.Ordinal))
            {
                int end = at + dish.Length;
                if ((at > 0 && char.IsLetter(order[at - 1])) || (end < order.Length && char.IsLetter(order[end]))) continue;
                bool inside = false;
                for (int i = 0; i < Catalog.Items.Length && !inside; i++)
                {
                    string other = Catalog.Items[i].Name.ToLowerInvariant();
                    if (other.Length <= dish.Length) continue;
                    int o = other.IndexOf(dish, StringComparison.Ordinal);
                    inside = o >= 0 && at - o >= 0 && string.CompareOrdinal(order, at - o, other, 0, other.Length) == 0;
                }
                if (!inside) return true;
            }
            return false;
        }

        internal static void OrderPics(VisualElement row, string order)
        {
            row.Clear();
            if (order == null) return;
            string s = order.ToLowerInvariant();
            int n = 0;
            for (int i = 0; i < Catalog.Items.Length && n < 3; i++)
            {
                if (!NamesDish(s, Catalog.Items[i].Name.ToLowerInvariant())) continue;
                VisualElement pic = Ui.DishPic(Catalog.Items[i].Id);
                pic.AddToClassList("pic-small");
                row.Add(pic);
                n++;
            }
        }

        private void TickGuestCard()
        {
            int id = _ui.CardGuestId;
            if (id >= 0 && (Sim.Phase != DayPhase.Open || Sim.InspectGuest(id) == null)) { id = -1; _ui.CardGuestId = -1; }
            if (id == _guestShown) return;
            _guestShown = id;
            _cardCtx.Clear();
            _guestSlot.Clear();
            if (id < 0) return;
            Guest guest = null;
            for (int i = 0; i < Sim.Guests.Count; i++) if (Sim.Guests[i].Id == id) guest = Sim.Guests[i];
            if (guest == null) return;

            VisualElement card = Ui.El("side-card", "guest-card");
            VisualElement head = Ui.Row("card-head");
            head.Add(Face(guest));
            VisualElement names = Ui.Col("guest-names");
            Label title = Ui.TitleText("", "side-title", "t-wrap");
            names.Add(title);
            VisualElement heartsRow = Ui.Row();
            names.Add(heartsRow);
            head.Add(names);
            Button close = Ui.IconBtn("close", () => { _ui.CardGuestId = -1; }, "Close (Esc)", "ghost");
            close.AddToClassList("btn-small");
            close.AddToClassList("guest-close");
            head.Add(close);
            card.Add(head);
            // step 6.11: everything between the title and the buttons scrolls when there is little room
            ScrollView body = new ScrollView(ScrollViewMode.Vertical);
            body.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            body.AddToClassList("guest-body");
            card.Add(body);
            VisualElement orderRow = Ui.Row("guest-order");
            VisualElement orderPics = Ui.Row();
            orderRow.Add(orderPics);
            VisualElement orderText = Ui.Col("grow");
            Label doing = Ui.Text("", "t-small", "t-soft", "t-wrap");
            orderText.Add(doing);
            Label order = Ui.Text("", "t-small", "t-wrap");
            orderText.Add(order);
            orderRow.Add(orderText);
            body.Add(orderRow);
            VisualElement patRow = Ui.Col();
            VisualElement bar = Ui.Bar(1f, "good");
            patRow.Add(bar);
            Label patWords = Ui.Text("", "t-small", "t-soft");
            patRow.Add(patWords);
            body.Add(patRow);
            // step 6.11: what they think (before they rate), why those stars (after)
            VisualElement think = new VisualElement();
            Label thinkTitle = Ui.SectionTitle("What they think");
            think.Add(thinkTitle);
            Label[] thoughtText = new Label[4];
            VisualElement[] thoughtChip = new VisualElement[4];
            Label[] thoughtLabel = new Label[4];
            VisualElement thoughts = new VisualElement();
            for (int i = 0; i < 4; i++)
            {
                VisualElement r = Ui.Row("think-row");
                thoughtLabel[i] = Ui.Text("", "t-small", "t-soft", "think-label");
                thoughtText[i] = Ui.Text("", "t-small", "t-wrap", "grow");
                thoughtChip[i] = Ui.Chip("");
                r.Add(thoughtLabel[i]);
                r.Add(thoughtText[i]);
                r.Add(thoughtChip[i]);
                thoughts.Add(r);
            }
            think.Add(thoughts);
            VisualElement whyRows = new VisualElement();
            think.Add(whyRows);
            body.Add(think);
            Label taste = Ui.Text("", "t-small", "t-soft", "t-wrap");   // step 3.1
            Tooltip.Add(taste, "Decor of this style counts 1.5 times for this guest's rating. See the Shop.");
            body.Add(taste);
            Label need = Ui.BoldText("", "t-small");   // step 5B.3
            body.Add(need);
            VisualElement starsRow = Ui.Row();
            body.Add(starsRow);
            Label note = Ui.Text("", "note");
            body.Add(note);

            VisualElement buttons = Ui.Row("guest-buttons");
            if (guest.Regular != null)
            {
                Button hello = Ui.Btn("Say hello", () => Sim.Greet(id), "primary", "wave");
                hello.AddToClassList("grow");
                _cardCtx.Enabled(hello, () => Sim.GreetBlockReason(id) == null);
                Tooltip.Add(hello, () => Sim.GreetBlockReason(id) ?? "A friendly hello: one heart more.");
                buttons.Add(hello);
            }
            Button follow = Ui.Btn("Follow", () => _ui.ToggleFollow(), "", "eye");   // step 6.11
            follow.AddToClassList("grow");
            Tooltip.Add(follow, () => _ui.Following ? "Stop following (" + KeyBinds.Label(KeyAction.Follow) + "). Moving the view also stops it." : "The camera stays with this person until they leave (" + KeyBinds.Label(KeyAction.Follow) + "). Moving the view stops it.");
            buttons.Add(follow);
            card.Add(buttons);
            int whyShown = -1, heartsShown = -2;
            string orderShown = "";

            Func<GuestCard> get = () => Sim.InspectGuest(id);
            int lastStars = -1;
            _cardCtx.Add(() =>
            {
                GuestCard c = get();
                if (c == null) return;
                if (title.text != c.Title) title.text = c.Title;
                if (doing.text != c.Doing) doing.text = c.Doing;
                int hearts = guest.Regular != null && guest.Regular.Met ? guest.Regular.Hearts : -1;
                if (hearts != heartsShown)
                {
                    heartsShown = hearts;
                    heartsRow.Clear();
                    if (hearts >= 0)
                    {
                        heartsRow.Add(Ui.Hearts(hearts, Balance.Regulars.MaxHearts));
                        heartsRow.Add(Ui.Text("Regular", "t-small", "t-soft", "guest-regular"));
                    }
                }
                Ui.Show(patRow, c.Patience >= 0);
                if (c.Patience >= 0)
                {
                    Ui.SetBar(bar, (float)c.Patience);
                    bar.EnableInClassList("bar-good", c.Patience > 0.35);
                    bar.EnableInClassList("bar-bad", c.Patience <= 0.35);
                    string words = "Patience: " + (c.Patience > 0.66 ? "happy to wait" : c.Patience > 0.35 ? "getting restless" : "about to leave");
                    if (patWords.text != words) patWords.text = words;
                }
                Ui.Show(order, c.Order != null);
                if ((c.Order ?? "") != orderShown) { orderShown = c.Order ?? ""; OrderPics(orderPics, c.Order); order.text = c.Order ?? ""; }
                Ui.Show(need, c.Need != null);
                if (c.Need != null && need.text != c.Need) need.text = c.Need;
                Ui.Show(taste, c.Taste != null);
                if (c.Taste != null && taste.text != c.Taste) taste.text = c.Taste;
                if (c.Stars != lastStars)
                {
                    lastStars = c.Stars;
                    starsRow.Clear();
                    if (c.Stars > 0) { starsRow.Add(Ui.Text("Rated the visit", "t-small", "t-soft")); starsRow.Add(Ui.Stars(c.Stars)); }
                }
                Ui.Show(note, c.Note != null);
                if (c.Note != null && note.text != c.Note) note.text = c.Note;

                // step 6.11
                bool rated = c.Why != null;
                Ui.Show(think, rated || c.Thoughts.Count > 0);
                Ui.Show(thoughts, !rated);
                Ui.Show(whyRows, rated);
                string heading = rated ? "Why " + c.Stars + (c.Stars == 1 ? " star" : " stars") : "What they think";
                if (thinkTitle.text != heading) thinkTitle.text = heading;
                if (!rated)
                {
                    for (int i = 0; i < c.Thoughts.Count && i < 4; i++)
                    {
                        GuestThought t = c.Thoughts[i];
                        if (thoughtLabel[i].text != t.Label) thoughtLabel[i].text = t.Label;
                        if (thoughtText[i].text != t.Text) thoughtText[i].text = t.Text;
                        Ui.SetChipText(thoughtChip[i], t.Mood > 0 ? "Good" : t.Mood < 0 ? "Bad" : "Okay");
                        thoughtChip[i].EnableInClassList("chip-good", t.Mood > 0);
                        thoughtChip[i].EnableInClassList("chip-bad", t.Mood < 0);
                    }
                }
                else if (c.Why.Count != whyShown)
                {
                    whyShown = c.Why.Count;
                    whyRows.Clear();
                    for (int i = 0; i < c.Why.Count; i++)
                    {
                        RatingReason why = c.Why[i];
                        VisualElement r = Ui.Row("think-row");
                        r.Add(Ui.Text(why.Text, "t-small", "t-wrap", "grow"));
                        r.Add(Ui.Text(why.Delta.ToString("+0.0;-0.0", CultureInfo.InvariantCulture), "t-small", why.Delta > 0 ? "t-good" : "t-bad"));
                        whyRows.Add(r);
                    }
                }
                Ui.SetBtnText(follow, _ui.Following ? "Stop following" : "Follow");
            });
            _guestSlot.Add(card);
        }

        // ------------------------------------------------------------------ tutorial

        private void TickTutorial()
        {
            Tutorial t = Sim.Tutorial;
            TutorialStepDef step = t.Current;
            bool show = step != null && Sim.Phase == DayPhase.Open;
            string text = show ? step.TextFor(Sim) : "", target = show ? step.PanelFor(Sim) : null;
            string key = show ? (t.Step + "|" + t.Hidden + "|" + target + "|" + text) : null;
            if (_tutEndArmed && Time.unscaledTime > _tutEndArmedUntil) { _tutEndArmed = false; _tutDirty = true; }
            if (!_tutDirty && key == _tutShown) return;
            _tutDirty = false;
            _tutShown = key;
            _tutCtx.Clear();
            if (_tut != null) _tut.RemoveFromHierarchy();
            _tut = null;
            if (!show) return;

            int n = Tutorial.Steps.Length;
            if (t.Hidden)
            {
                VisualElement mini = Ui.Card("side-card", "tutorial-mini");
                VisualElement r = Ui.Row();
                r.Add(Ui.Icon("help", "icon-mustard"));
                Label l = Ui.Text("Tutorial " + (t.Step + 1) + "/" + n + ": " + step.Title, "t-small");
                l.style.marginLeft = 6;
                l.AddToClassList("grow");
                r.Add(l);
                Button showBtn = Ui.Btn("Show", () => { t.Hidden = false; }, "", null);
                showBtn.AddToClassList("btn-small");
                r.Add(showBtn);
                mini.Add(r);
                _tutSlot.Add(mini);
                _tut = mini;
                return;
            }

            VisualElement card = Ui.Card("side-card", "tutorial-card");
            VisualElement head = Ui.Row();
            head.Add(Ui.Icon("help", "icon-mustard"));
            Label stepL = Ui.Bold(Ui.Text("TUTORIAL  " + (t.Step + 1) + " / " + n, "t-small", "t-soft"));
            stepL.style.marginLeft = 6;
            head.Add(stepL);
            head.Add(Ui.Spacer());
            Button hide = Ui.IconBtn("down", () => { t.Hidden = true; }, "Hide the tutorial card", "ghost");
            hide.AddToClassList("btn-small");
            head.Add(hide);
            card.Add(head);
            card.Add(Ui.Bold(Ui.Text(step.Title, "t-big", "t-wrap")));
            card.Add(Ui.Text(text, "t-soft", "t-wrap"));
            VisualElement bar = Ui.Bar(t.Step / (float)n, "warm");
            bar.style.marginTop = 8;
            bar.style.marginBottom = 8;
            card.Add(bar);
            VisualElement btns = Ui.Row("wrap");
            if (target != null && GameWindows.ForTutorial(target) != null)
            {
                Button go = Ui.Btn("Show me", () => GameWindows.OpenForTutorial(_ui.Windows, target), "primary");
                go.AddToClassList("btn-small");
                _tutCtx.Enabled(go, () => GameWindows.CanOpenForTutorial(Sim, target));
                Tooltip.Add(go, "Opens " + target + ".");
                btns.Add(go);
            }
            Button skip = Ui.Btn("Skip step", () => Sim.SkipTutorialStep());
            skip.AddToClassList("btn-small");
            btns.Add(skip);
            Button end = Ui.Btn(_tutEndArmed ? "Sure?" : "End tutorial", () =>
            {
                if (_tutEndArmed) { Sim.EndTutorial(); _tutEndArmed = false; }
                else { _tutEndArmed = true; _tutEndArmedUntil = Time.unscaledTime + 3f; }
                _tutDirty = true;
            }, _tutEndArmed ? "danger" : "ghost");
            end.AddToClassList("btn-small");
            btns.Add(end);
            card.Add(btns);
            _tutSlot.Add(card);
            _tut = card;
        }

        // ------------------------------------------------------------------ pop-ups: manager moment, game over

        /// <summary>The finished challenge whose result you closed to look at the last day.</summary>
        private static Simulation _resultHidden;
        public static void ShowResultAgain() { _resultHidden = null; UiRoot.MarkDirty(); }

        private void TickModal()
        {
            object want = null;
            Sim.StoryHold = _ui.Windows.AnyOpen || _ui.Find.IsOpen || ShopMode.Active || PhotoMode.Active;   // step 8.1: no story card over a window
            bool choosing = _ui.Windows.IsOpen(GameWindows.NewGame) || _ui.Windows.IsOpen(GameWindows.SandboxSetup) || _ui.Windows.IsOpen(GameWindows.ChallengesWin);
            if (Sim.ChallengeFinished)
            {
                // the result pops up once: after you leave it, only "Show the result" brings it back
                if (choosing && _modalFor is string) _resultHidden = Sim;
                if (!choosing && _resultHidden != Sim) want = "result:" + _ui.Runner.Generation;
            }
            else if (Sim.Phase == DayPhase.GameOver)
            {
                // step 7.1: the pop-up lies over the windows, so it steps aside while you set up a new game
                if (!choosing) want = "gameover";
            }
            else if (Sim.JumpInResultNow != null) want = Sim.JumpInResultNow;   // step 11.1
            else if (Sim.PendingMoment != null) want = Sim.PendingMoment;
            else if (Sim.TripHomeNow != null) want = Sim.TripHomeNow;   // step 11.3
            else if (Sim.PostcardAsking) want = Sim.PostcardNow;
            else if (Sim.CookOffNow != null) want = CookOffKey();   // step 8.7
            else if (Sim.StoryCardNow != null) want = (Sim.StoryCardNow, Sim.StoryCardNow.Reply != null);   // step 8.1: rebuilt for the reply
            else if (Sim.PetNaming) want = "petname:" + _ui.Runner.Generation + Sim.Pet.Kind;   // step 8.8
            if (Equals(want, _modalFor)) return;
            _modalFor = want;
            _modalCtx.Clear();
            if (_modal != null) _modal.RemoveFromHierarchy();
            _modal = null;
            if (want == null) return;

            VisualElement scrim = Ui.El("scrim");
            VisualElement card = Ui.Card("modal");
            if (want is Moment) BuildMoment(card, (Moment)want);
            else if (want is JumpInRun) BuildRushResult(card, (JumpInRun)want);
            else if (want is TripHome) BuildTripHome(card, (TripHome)want);   // step 11.3
            else if (want is TripCard) BuildPostcard(card, (TripCard)want);
            else if (want is ValueTuple<CookOffView, int, bool>) BuildCookOff(card, Sim.CookOffNow);
            else if (want is ValueTuple<StoryCardView, bool>) BuildStory(card, Sim.StoryCardNow);
            else if (want is string && ((string)want).StartsWith("petname:")) BuildPetNaming(_modalCtx, card);   // step 8.8
            else if (Sim.ChallengeFinished) BuildResult(card);
            else BuildGameOver(card);
            scrim.Add(card);
            _modals.Add(scrim);
            _modal = scrim;
        }

        private void BuildMoment(VisualElement card, Moment m)
        {
            card.Add(Ui.Bold(Ui.Text(m.Title, "modal-title", "t-wrap")));
            card.Add(Ui.Text(m.Text, "modal-text"));
            for (int i = 0; i < m.Options.Count; i++)
            {
                int idx = i;
                card.Add(Choice(m.Options[i], i == 0, () => Sim.ChooseMoment(idx)));
            }
        }

        /// <summary>A choice button: what you say, and under it what it costs or why you cannot.</summary>
        private Button Choice(MomentOption o, bool primary, Action pick)
        {
            Button b = new Button();
            b.AddToClassList("btn");
            b.AddToClassList("choice");
            if (primary) b.AddToClassList("btn-primary");
            b.text = "";
            Label l = Ui.Bold(new Label(o.Label));
            l.pickingMode = PickingMode.Ignore;
            l.style.whiteSpace = WhiteSpace.Normal;
            b.Add(l);
            Label d = new Label(o.DisabledReason ?? o.Detail ?? "");
            d.AddToClassList("choice-detail");
            d.pickingMode = PickingMode.Ignore;
            d.style.whiteSpace = WhiteSpace.Normal;
            b.Add(d);
            b.SetEnabled(o.DisabledReason == null);
            b.clicked += () => { Ui.Click(); pick(); UiRoot.MarkDirty(); };
            return b;
        }

        /// <summary>Step 7.3: the end of a challenge.</summary>
        private void BuildResult(VisualElement card)
        {
            Simulation sim = Sim;
            ChallengeDef def = sim.Challenge;
            double score = sim.ChallengeScoreNow();
            int medal = def.MedalFor(score);
            card.Add(Ui.Bold(Ui.Text(def.Name + " is over", "modal-title", "t-wrap")));
            card.Add(Ui.Text(def.ScoreName + ": " + def.ScoreText(score) + ". " + ChallengeDef.MedalName(medal) + ".", "modal-text"));
            VisualElement stats = Ui.El("card-sunken");
            ChallengeRecord best = _ui.Runner.Records.Best(def);
            Ui.KeyValue(stats, "Best so far", best == null ? def.ScoreText(score) : def.ScoreText(best.Score) + " (" + ChallengeDef.MedalName(best.Medal).ToLowerInvariant() + ")");
            if (def.Score == ChallengeScore.AStreak) Ui.KeyValue(stats, "Cash", Ui.Money(sim.Cash));
            card.Add(stats);
            card.Add(Ui.SectionTitle("What helped"));
            VisualElement helped = Ui.El("card-sunken");
            Ui.KeyValue(helped, "Best day", sim.State.BestDayServed + " guests");
            Ui.KeyValue(helped, "Average rating", sim.ChallengeRating.ToString("0.0") + " stars");
            Ui.KeyValue(helped, "Wages paid", Ui.Money(sim.ChallengeWages));
            card.Add(helped);

            VisualElement foot = Ui.Row();
            foot.style.marginTop = 12;
            foot.style.flexWrap = Wrap.Wrap;
            Button look = Ui.Btn("See the last day", () => { _resultHidden = Sim; UiRoot.MarkDirty(); }, "ghost");
            foot.Add(look);
            foot.Add(Ui.Spacer());
            foot.Add(Ui.Btn("Try again", () => _ui.Runner.StartNewGame(), "primary"));
            foot.Add(Ui.Btn("Other challenges", () => _ui.Windows.Open(GameWindows.ChallengesWin)));
            bool armed = false;
            Button keep = null;
            keep = Ui.Btn("Keep playing", () =>
            {
                if (!armed && _ui.Runner.Saves.HasAutosave(Modes.Sandbox)) { armed = true; keep.text = "Replace your sandbox autosave?"; return; }
                _ui.Runner.KeepPlaying();
            });
            Tooltip.Add(keep, "Go on with this game in Sandbox, with the same rules.");
            foot.Add(keep);
            card.Add(foot);
        }

        private void BuildGameOver(VisualElement card)
        {
            Simulation sim = Sim;
            card.Add(Ui.Bold(Ui.Text("Game over", "modal-title")));
            DayReport r = sim.LastReport;
            card.Add(Ui.Text(r != null && r.RedWarning != null ? r.RedWarning : "The bank has closed the stand.", "modal-text"));
            VisualElement stats = Ui.El("card-sunken");
            Ui.KeyValue(stats, "Days open", sim.DaysPlayed.ToString());
            Ui.KeyValue(stats, "Guests served", sim.State.LifetimeServed.ToString());
            Ui.KeyValue(stats, "Best day", sim.State.BestDayServed + " guests");
            GameOverStats go = sim.GameOverInfo();
            Ui.KeyValue(stats, "Money earned in total", Ui.Money(go.TotalEarned));
            Ui.KeyValue(stats, "Achievements", go.Achievements + " of " + sim.Progress.AvailableCount);
            card.Add(stats);
            Button back = Ui.Btn("Restart from last week", () => _ui.Runner.RestartFromLastWeek(), "primary");
            back.style.marginTop = 6;
            back.SetEnabled(_ui.Runner.HasDailySaves);
            card.Add(back);
            card.Add(Ui.Text("Goes back to the morning about 7 days ago, with everything as it was then.", "t-small", "t-soft", "t-wrap"));
            card.Add(Ui.SectionTitle("Load a save"));
            List<SlotInfo> slots = _ui.Runner.Saves.List();
            for (int i = 0; i < slots.Count; i++)
            {
                SlotInfo s = slots[i];
                VisualElement row = Ui.Row("kv");
                row.Add(Ui.Bold(Ui.Text(GameRunner.SlotTitle(s.Name))));
                Label lab = Ui.Text(s.Exists ? (s.BrandName.Length > 0 ? s.BrandName + " \u00b7 " : "") + s.Label : "Empty", "t-soft", "t-small", "t-wrap");
                lab.style.marginLeft = 10;
                lab.AddToClassList("grow");
                row.Add(lab);
                Button load = Ui.Btn("Load", () => _ui.Runner.LoadSlot(s.Name));
                load.AddToClassList("btn-small");
                load.SetEnabled(s.Exists && !s.Damaged);
                row.Add(load);
                card.Add(row);
            }
            VisualElement foot = Ui.Row();
            foot.style.marginTop = 12;
            foot.Add(Ui.Spacer());
            if (sim.Challenge != null) foot.Add(Ui.Btn("Try again", () => _ui.Runner.StartNewGame(), "primary"));   // step 7.3
            foot.Add(Ui.Btn("Start a new stand", () => _ui.Windows.Open(GameWindows.NewGame), ""));
            card.Add(foot);
        }
    }
}
