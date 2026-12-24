using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    /// <summary>
    /// Labels that follow people in the 3D street: speech bubbles, name tags over regulars, the critic and the health inspector, the health grade sticker and the CLOSED sign,
    /// and the "Greet (+1)" button while a regular waits in line. Elements are pooled and moved every frame.
    /// </summary>
    public sealed class WorldOverlay
    {
        private readonly UiRoot _ui;
        private readonly VisualElement _layer;
        private readonly List<Label> _bubbles = new List<Label>();
        private readonly List<Tag> _tags = new List<Tag>();
        private Camera _cam;
        private Label _sticker;   // step 2.5: the health grade letter on the stand window
        private Label _doorChip;   // step 3.4: "Group of 3 waiting for a table" above the door
        private Label _closed;    // step 2.5: "CLOSED" while the inspector has shut the stand
        private const int MaxBubbles = 24;

        private sealed class Tag
        {
            public VisualElement Root;
            public Label Name;
            public Button Greet;
            public int GuestId;
        }

        private Button _petTag;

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
                // step 6.15: close up the labels come down, so they stay with the body on screen
                float near = Mathf.InverseLerp(20f, 60f, _cam.fieldOfView);
                float bubbleHigh = Mathf.Lerp(2.0f, 1.6f, near), tagHigh = Mathf.Lerp(2.7f, 1.8f, near);
                IReadOnlyList<Guest> guests = sim.Guests;
                for (int i = 0; i < guests.Count; i++)
                {
                    Guest g = guests[i];
                    if (!string.IsNullOrEmpty(g.Bubble) && b < MaxBubbles)
                    {
                        Vector2 p;
                        if (ToPanel(new Vector3((float)g.Pos.X, bubbleHigh, (float)g.Pos.Z), out p))
                        {
                            Label l = BubbleAt(b++);
                            if (l.text != g.Bubble) l.text = g.Bubble;
                            Place(l, p, true);
                        }
                    }
                    if (g.IsRegular || g.IsCritic || g.IsInspector)
                    {
                        Vector2 p;
                        if (ToPanel(new Vector3((float)g.Pos.X, tagHigh, (float)g.Pos.Z), out p))
                        {
                            Tag tag = TagAt(t++);
                            tag.GuestId = g.Id;
                            string name = g.Name != null ? g.Name : "Regular?";
                            if (tag.Name.text != name) tag.Name.text = name;
                            tag.Name.EnableInClassList("tag-critic", g.IsCritic);
                            tag.Name.EnableInClassList("tag-inspector", g.IsInspector);
                            Ui.Show(tag.Greet, !g.IsInspector && sim.GreetBlockReason(g.Id) == null);
                            Place(tag.Root, p, false);
                        }
                    }
                }
            }
            TickSigns(sim, open);
            TickPetTag(sim, open);
            for (int i = b; i < _bubbles.Count; i++) Ui.Show(_bubbles[i], false);
            for (int i = t; i < _tags.Count; i++) Ui.Show(_tags[i].Root, false);
        }

        /// <summary>Step 8.8: the pet's name over its head; clicking it opens its card (Guests > Pet).</summary>
        private void TickPetTag(Simulation sim, bool open)
        {
            if (_petTag == null)
            {
                _petTag = Ui.Btn("Pet", () => _ui.Windows.Open(GameWindows.PetPage, GameWindows.PetPage));
                _petTag.AddToClassList("btn-small");
                _petTag.style.position = Position.Absolute;
                Tooltip.Add(_petTag, "Your pet: mood, food and a fuss.");
                _layer.Add(_petTag);
            }
            Vector2 p;
            if (open && sim.PetHere && !sim.PetNaming && ToPanel(new Vector3((float)sim.PetBody.Pos.X, sim.PetBody.Seat >= 0 ? 1.35f : 0.9f, (float)sim.PetBody.Pos.Z), out p))
            {
                Ui.SetBtnText(_petTag, sim.PetName);
                Place(_petTag, p, false);
            }
            else Ui.Show(_petTag, false);
        }

        /// <summary>Step 2.5: the grade letter (a coloured square) and the red CLOSED sign at the stand window.</summary>
        private void TickSigns(Simulation sim, bool open)
        {
            if (_sticker == null)
            {
                _sticker = Ui.Bold(new Label());
                _sticker.AddToClassList("sticker");
                _sticker.pickingMode = PickingMode.Ignore;
                _layer.Add(_sticker);
                _closed = Ui.Bold(new Label("CLOSED"));
                _closed.AddToClassList("closed-sign");
                _closed.pickingMode = PickingMode.Ignore;
                _layer.Add(_closed);
            }
            string grade = open ? sim.HealthGrade : "";
            Vector2 p;
            if (grade.Length > 0 && ToPanel(new Vector3(1.2f, 1.15f, 2.4f), out p))
            {
                string letter = InspectorState.GradeText(grade);
                if (_sticker.text != letter) _sticker.text = letter;
                string[] all = { "A", "B", "C", "F" };
                for (int i = 0; i < all.Length; i++) _sticker.EnableInClassList("sticker-" + all[i], all[i] == grade);
                Place(_sticker, p, false);
            }
            else Ui.Show(_sticker, false);
            if (_doorChip == null)
            {
                _doorChip = new Label();
                _doorChip.AddToClassList("bubble");
                _doorChip.pickingMode = PickingMode.Ignore;
                _layer.Add(_doorChip);
            }
            string chip = open ? sim.WaitingGroupText() : "";
            if (chip.Length > 0 && ToPanel(new Vector3((float)Balance.Restaurant.DoorX, 2.4f, (float)Balance.Restaurant.DoorZ), out p))
            {
                if (_doorChip.text != chip) _doorChip.text = chip;
                Place(_doorChip, p, true);
            }
            else Ui.Show(_doorChip, false);
            if (open && sim.ClosedByInspector && (!sim.AtRestaurant || ViewToggles.WallsOn) && ToPanel(sim.AtRestaurant ? new Vector3((float)(Balance.Lot.DoorGapX0 + Balance.Lot.DoorGapX1) * 0.5f, 1.75f, 3.1f) : new Vector3(0f, 1.65f, 2.8f), out p)) Place(_closed, p, false);
            else Ui.Show(_closed, false);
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

        /// <summary>The guest clicked (step 6.15: on their body, else within about 40 reference pixels of it), or -1.</summary>
        public static int PickGuest(Simulation sim, Vector2 guiPos)
        {
            Camera cam = Camera.main;
            if (cam == null) return -1;
            IReadOnlyList<Guest> guests = sim.Guests;
            List<CameraLens.Body> bodies = new List<CameraLens.Body>();
            List<int> ids = new List<int>();
            for (int i = 0; i < guests.Count; i++)
            {
                Guest g = guests[i];
                Vector3 feet = cam.WorldToScreenPoint(new Vector3((float)g.Pos.X, 0.1f, (float)g.Pos.Z));
                Vector3 head = cam.WorldToScreenPoint(new Vector3((float)g.Pos.X, 1.7f, (float)g.Pos.Z));
                if (feet.z <= 0f || head.z <= 0f) continue;
                bodies.Add(new CameraLens.Body(feet.x, Screen.height - feet.y, head.x, Screen.height - head.y, (feet.z + head.z) * 0.5f));
                ids.Add(g.Id);
            }
            int hit = CameraLens.BodyHit(guiPos.x, guiPos.y, bodies, 40f * Mathf.Max(0.6f, Screen.height / 900f));
            return hit < 0 ? -1 : ids[hit];
        }
    }
}
