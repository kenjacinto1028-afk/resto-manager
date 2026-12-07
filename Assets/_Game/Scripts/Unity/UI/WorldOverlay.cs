using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    /// <summary>
    /// Labels that follow people in the 3D street: speech bubbles, name tags over regulars and the critic,
    /// and the "Greet (+1)" button while a regular waits in line. Elements are pooled and moved every frame.
    /// </summary>
    public sealed class WorldOverlay
    {
        private readonly UiRoot _ui;
        private readonly VisualElement _layer;
        private readonly List<Label> _bubbles = new List<Label>();
        private readonly List<Tag> _tags = new List<Tag>();
        private Camera _cam;
        private const int MaxBubbles = 24;

        private sealed class Tag
        {
            public VisualElement Root;
            public Label Name;
            public Button Greet;
            public int GuestId;
        }

        public WorldOverlay(UiRoot ui, VisualElement layer)
        {
            _ui = ui;
            _layer = layer;
        }

        public void Tick()
        {
            if (_cam == null) _cam = Camera.main;
            Simulation sim = _ui.Sim;
            bool open = sim != null && sim.Phase == DayPhase.Open && _cam != null && _layer.panel != null;
            int b = 0, t = 0;
            if (open)
            {
                IReadOnlyList<Guest> guests = sim.Guests;
                for (int i = 0; i < guests.Count; i++)
                {
                    Guest g = guests[i];
                    if (!string.IsNullOrEmpty(g.Bubble) && b < MaxBubbles)
                    {
                        Vector2 p;
                        if (ToPanel(new Vector3((float)g.Pos.X, 2.0f, (float)g.Pos.Z), out p))
                        {
                            Label l = BubbleAt(b++);
                            if (l.text != g.Bubble) l.text = g.Bubble;
                            Place(l, p, true);
                        }
                    }
                    if (g.IsRegular || g.IsCritic)
                    {
                        Vector2 p;
                        if (ToPanel(new Vector3((float)g.Pos.X, 2.7f, (float)g.Pos.Z), out p))
                        {
                            Tag tag = TagAt(t++);
                            tag.GuestId = g.Id;
                            string name = g.Name != null ? g.Name : "Regular?";
                            if (tag.Name.text != name) tag.Name.text = name;
                            tag.Name.EnableInClassList("tag-critic", g.IsCritic);
                            Ui.Show(tag.Greet, sim.GreetBlockReason(g.Id) == null);
                            Place(tag.Root, p, false);
                        }
                    }
                }
            }
            for (int i = b; i < _bubbles.Count; i++) Ui.Show(_bubbles[i], false);
            for (int i = t; i < _tags.Count; i++) Ui.Show(_tags[i].Root, false);
        }

        private bool ToPanel(Vector3 world, out Vector2 p)
        {
            p = Vector2.zero;
            Vector3 vp = _cam.WorldToViewportPoint(world);
            if (vp.z <= 0f || vp.x < -0.1f || vp.x > 1.1f || vp.y < -0.1f || vp.y > 1.1f) return false;
            p = RuntimePanelUtils.CameraTransformWorldToPanel(_layer.panel, world, _cam);
            return true;
        }

        private static void Place(VisualElement e, Vector2 p, bool above)
        {
            Ui.Show(e, true);
            float w = float.IsNaN(e.layout.width) ? 0f : e.layout.width;
            float h = float.IsNaN(e.layout.height) ? 0f : e.layout.height;
            e.style.left = p.x - w * 0.5f;
            e.style.top = above ? p.y - h : p.y - h * 0.5f;
        }

        private Label BubbleAt(int i)
        {
            while (_bubbles.Count <= i)
            {
                Label l = new Label();
                l.AddToClassList("bubble");
                l.pickingMode = PickingMode.Ignore;
                _layer.Add(l);
                _bubbles.Add(l);
            }
            return _bubbles[i];
        }

        private Tag TagAt(int i)
        {
            while (_tags.Count <= i)
            {
                Tag tag = new Tag();
                tag.Root = Ui.Col("tag");
                tag.Root.pickingMode = PickingMode.Ignore;
                tag.Name = Ui.Bold(new Label());
                tag.Name.AddToClassList("tag-name");
                tag.Name.pickingMode = PickingMode.Ignore;
                tag.Root.Add(tag.Name);
                Tag captured = tag;
                tag.Greet = Ui.Btn("Greet +1", () =>
                {
                    Simulation sim = _ui.Sim;
                    if (sim != null && sim.Greet(captured.GuestId) && AudioDirector.Instance != null) AudioDirector.Instance.Play("greet");
                }, "warm", "heart");
                tag.Greet.AddToClassList("btn-small");
                Tooltip.Add(tag.Greet, "Say hello while they wait: +1 heart of friendship (once per visit).");
                tag.Root.Add(tag.Greet);
                _layer.Add(tag.Root);
                _tags.Add(tag);
            }
            return _tags[i];
        }

        /// <summary>The guest nearest to a click (within about 40 reference pixels of their body), or -1.</summary>
        public static int PickGuest(Simulation sim, Vector2 guiPos)
        {
            Camera cam = Camera.main;
            if (cam == null) return -1;
            IReadOnlyList<Guest> guests = sim.Guests;
            int best = -1;
            float bestD = 40f * Mathf.Max(0.6f, Screen.height / 900f);
            for (int i = 0; i < guests.Count; i++)
            {
                Guest g = guests[i];
                Vector3 sp = cam.WorldToScreenPoint(new Vector3((float)g.Pos.X, 0.9f, (float)g.Pos.Z));
                if (sp.z <= 0f) continue;
                float d = Vector2.Distance(guiPos, new Vector2(sp.x, Screen.height - sp.y));
                if (d < bestD) { bestD = d; best = g.Id; }
            }
            return best;
        }
    }
}
