using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    /// <summary>
    /// Polish: money that floats up when a guest pays, sparkles when a tip comes in, and confetti with a banner for a new
    /// record (best day's profit, challenge score) or a finished chapter. Looks only: it reads the game and changes nothing.
    /// The ending after the last chapter is not celebrated here.
    /// </summary>
    public sealed class SaleFx
    {
        private const int MaxMoney = 14, ConfettiCount = 90, SparkCount = 10;
        private const float MoneyLife = 1.4f, SparkLife = 0.8f, ConfettiLife = 3.2f, BannerLife = 4.5f;

        private sealed class Bit
        {
            public VisualElement E;
            public Vector3 World;           // money and sparks stay with the spot in the street
            public Vector2 Start, Speed;    // pixels from that spot (confetti: from the screen's top left)
            public float Age, Life, Spin;
        }

        private readonly UiRoot _ui;
        private readonly VisualElement _world, _screen;   // under the windows / over everything
        private readonly List<Bit> _money = new List<Bit>(), _sparks = new List<Bit>(), _confetti = new List<Bit>();
        private readonly Queue<KeyValuePair<string, string>> _banners = new Queue<KeyValuePair<string, string>>();
        private VisualElement _banner;
        private float _bannerAge;
        private Camera _cam;

        private GameEvents _events;
        private int _generation = -1, _chapters, _recordsVersion;
        private double _tips, _best;
        private bool _sold;   // a sale was seen since loading, so there is a spot for a tip
        private Vector3 _lastSale, _aboveSale;   // where a tip pops up

        public SaleFx(UiRoot ui, VisualElement world, VisualElement screen)
        {
            _ui = ui;
            _world = world;
            _screen = screen;
        }

        /// <summary>Takes everything off the screen (the start menu).</summary>
        public void Clear()
        {
            Drop(_money);
            Drop(_sparks);
            Drop(_confetti);
            _banners.Clear();
            if (_banner != null) _banner.RemoveFromHierarchy();
            _banner = null;
            _generation = -1;
        }

        public void Tick()
        {
            Simulation sim = _ui.Sim;
            if (sim == null) return;
            if (_cam == null) _cam = Camera.main;
            if (_events != sim.Events || _generation != _ui.Runner.Generation) Bind(sim);
            Watch(sim);
            Ui.Show(_screen, !PhotoMode.Active && !ShopMode.Active);

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            Move(_money, dt, 0f, true);
            Move(_sparks, dt, 160f, true);
            Move(_confetti, dt, 260f, false);
            TickBanner(dt);
        }

        // ------------------------------------------------------------------ what happened

        private void Bind(Simulation sim)
        {
            Clear();
            if (_events != null) _events.Served -= OnServed;
            _events = sim.Events;
            _events.Served += OnServed;
            _sold = false;
            _generation = _ui.Runner.Generation;
            // count from what is true now, so loading a game celebrates nothing
            _chapters = sim.State.ChaptersCompleted;
            _best = sim.State.Progress.BestProfit;
            _tips = sim.State.Ledger.Tips;
            _recordsVersion = _ui.Runner.Records.Version;
        }

        private void OnServed(Guest g, double bill)
        {
            if (_ui.Runner.InMenu || bill < 0.005) return;
            _sold = true;
            _lastSale = GuestView.Over(g, 1.9f);
            _aboveSale = GuestView.Over(g, 2.35f);
            Money("+" + Short(bill), "fx-money", _lastSale);
        }

        private void Watch(Simulation sim)
        {
            double tips = sim.State.Ledger.Tips;
            if (tips > _tips + 0.005 && _sold)
            {
                Money("+" + Short(tips - _tips) + " tip!", "fx-tip", _aboveSale);
                Sparkle(_lastSale);
            }
            _tips = tips;

            // a day's record first counts at midnight; the first day ever has nothing to beat
            double best = sim.State.Progress.BestProfit;
            if (best > _best + 0.005 && _best > 0.005) Celebrate("New record!", "Your best day so far: " + Short(best) + " profit", "achievement");
            _best = best;

            int version = _ui.Runner.Records.Version;
            if (version > _recordsVersion) Celebrate("New record!", "Your best score in this challenge so far", "achievement");
            _recordsVersion = version;

            int chapters = sim.State.ChaptersCompleted;
            if (chapters > _chapters && chapters < ProgressCatalog.Chapters.Length)
            {
                ChapterDef done = ProgressCatalog.Chapters[chapters - 1];
                // AudioDirector already plays the chapter jingle
                Celebrate("Chapter " + chapters + " complete!", done.Name + ". Reward: " + done.RewardText, null);
            }
            _chapters = chapters;
        }

        private static string Short(double v)
        {
            string s = Wallet.Money(v);
            return s.EndsWith(".00") ? s.Substring(0, s.Length - 3) : s;
        }

        // ------------------------------------------------------------------ making things

        private void Money(string text, string cls, Vector3 at)
        {
            if (_money.Count >= MaxMoney) Remove(_money, 0);
            Label l = Ui.Bold(new Label(text));
            l.AddToClassList(cls);
            Add(_world, _money, l, at, Vector2.zero, new Vector2(0f, -55f), MoneyLife, 0f);
        }

        private void Sparkle(Vector3 at)
        {
            for (int i = 0; i < SparkCount; i++)
            {
                if (_sparks.Count >= SparkCount * 3) Remove(_sparks, 0);
                float a = (i + Rand(0f, 0.6f)) / SparkCount * Mathf.PI * 2f;
                VisualElement e = Ui.El("fx-spark");
                if (i % 2 == 1) e.AddToClassList("fx-spark-white");
                Add(_world, _sparks, e, at, Vector2.zero, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Rand(60f, 130f), SparkLife, 260f);
            }
        }

        private void Celebrate(string title, string text, string sound)
        {
            _banners.Enqueue(new KeyValuePair<string, string>(title, text));
            if (sound != null && AudioDirector.Instance != null) AudioDirector.Instance.Play(sound);
        }

        private void Confetti()
        {
            float w = Width(_screen, 1600f), h = Width(_screen, 900f, true);
            for (int i = 0; i < ConfettiCount; i++)
            {
                VisualElement e = Ui.El("fx-confetti");
                e.AddToClassList("fx-c" + i % 4);
                // two bursts from the top corners, falling to the middle
                bool left = i % 2 == 0;
                Vector2 start = new Vector2(left ? w * 0.18f : w * 0.82f, h * 0.22f);
                Vector2 speed = new Vector2((left ? 1f : -1f) * Rand(-160f, 420f), Rand(-380f, 40f));
                Add(_screen, _confetti, e, Vector3.zero, start, speed, ConfettiLife * Rand(0.7f, 1f), Rand(-540f, 540f));
            }
        }

        private readonly System.Random _random = new System.Random();
        private float Rand(float a, float b) { return a + (b - a) * (float)_random.NextDouble(); }

        private static float Width(VisualElement e, float fallback, bool height = false)
        {
            float v = height ? e.layout.height : e.layout.width;
            return float.IsNaN(v) || v <= 0f ? fallback : v;
        }

        private void Add(VisualElement layer, List<Bit> list, VisualElement e, Vector3 world, Vector2 start, Vector2 speed, float life, float spin)
        {
            e.pickingMode = PickingMode.Ignore;
            e.style.position = Position.Absolute;
            e.style.display = DisplayStyle.None;   // until the first Move has placed it
            layer.Add(e);
            list.Add(new Bit { E = e, World = world, Start = start, Speed = speed, Life = life, Spin = spin });
        }

        // ------------------------------------------------------------------ per frame

        private void Move(List<Bit> list, float dt, float gravity, bool inWorld)
        {
            for (int i = list.Count - 1; i >= 0; i--)
            {
                Bit b = list[i];
                b.Age += dt;
                if (b.Age >= b.Life) { Remove(list, i); continue; }
                Vector2 p = b.Start + b.Speed * b.Age;
                p.y += 0.5f * gravity * b.Age * b.Age;
                if (inWorld)
                {
                    VisualElement layer = b.E.parent;
                    if (_cam == null || layer.panel == null || _cam.WorldToViewportPoint(b.World).z <= 0f) { Ui.Show(b.E, false); continue; }
                    p += RuntimePanelUtils.CameraTransformWorldToPanel(layer.panel, b.World, _cam);
                }
                Ui.Show(b.E, true);
                float w = float.IsNaN(b.E.layout.width) ? 0f : b.E.layout.width;
                b.E.style.left = p.x - w * 0.5f;
                b.E.style.top = p.y;
                b.E.style.opacity = Mathf.Clamp01((b.Life - b.Age) / (b.Life * 0.35f));
                if (b.Spin != 0f) b.E.style.rotate = new StyleRotate(new Rotate(new Angle(45f + b.Spin * b.Age, AngleUnit.Degree)));
            }
        }

        private void TickBanner(float dt)
        {
            if (_banner == null)
            {
                if (_banners.Count == 0) return;
                KeyValuePair<string, string> next = _banners.Dequeue();
                _banner = Ui.Col("fx-banner-row");
                _banner.pickingMode = PickingMode.Ignore;
                VisualElement card = Ui.Col("fx-banner");
                card.pickingMode = PickingMode.Ignore;
                card.Add(Ui.TitleText(next.Key, "fx-title"));
                card.Add(Ui.BoldText(next.Value, "fx-text"));
                foreach (VisualElement c in card.Children()) c.pickingMode = PickingMode.Ignore;
                _banner.Add(card);
                _screen.Add(_banner);
                _bannerAge = 0f;
                Confetti();
            }
            _bannerAge += dt;
            if (_bannerAge >= BannerLife)
            {
                _banner.RemoveFromHierarchy();
                _banner = null;
                return;
            }
            // pops in, then fades out
            float pop = Mathf.Clamp01(_bannerAge / 0.25f);
            float size = 0.7f + 0.3f * pop + 0.08f * Mathf.Sin(pop * Mathf.PI);
            _banner.style.scale = new StyleScale(new Scale(new Vector3(size, size, 1f)));
            _banner.style.opacity = Mathf.Min(pop, Mathf.Clamp01((BannerLife - _bannerAge) / 0.6f));
        }

        private static void Remove(List<Bit> list, int i)
        {
            list[i].E.RemoveFromHierarchy();
            list.RemoveAt(i);
        }

        private static void Drop(List<Bit> list)
        {
            for (int i = list.Count - 1; i >= 0; i--) Remove(list, i);
        }
    }
}
