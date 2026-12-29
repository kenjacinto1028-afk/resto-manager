using System;
using System.Collections.Generic;
using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// Step 12.9: people who only live on the street: buskers with listeners, children playing, dog walkers and delivery bikes, at home, in
    /// every city and at the food truck's events. Looks only: it READS the game and has its own dice. Where and when: docs/specs/12.9-street-people.md.
    /// Only who is in the picture is switched on.
    /// </summary>
    public sealed class StreetPeople : MonoBehaviour
    {
        /// <summary>Sounds (step 12.8): Spot(name, strength 0..1) every frame while it can be heard, Once(name) for a single one.</summary>
        public static Action<string, float> Spot;
        public static Action<string> Once;

        private const float Away = 26f;        // how far along the sidewalk they come from and go to
        private const float KidSize = (float)Balance.Needs.KidSize;

        private enum Play { Busker, Ball, Tag }

        private sealed class Person
        {
            public CharacterRig Rig;
            public int Seed;
            public float Size = 1f;
        }

        private sealed class Group
        {
            public Play Kind;
            public bool Truck, Extra;          // Extra: left out when the game runs slowly
            public Vector3 Spot;
            public float Face, WalkZ, From, To;   // hours; WalkZ = the sidewalk they come along
            public float Gone = Away;          // metres still to walk before they are there
            public float Clock;
            public int Turn;                   // who has the ball
            public Person[] People;
            public Transform Ball, Case;
            public GameObject Instrument;
            public string Instrumented;
        }

        private sealed class Walker
        {
            public bool Truck, Extra;
            public float Z, A, B, From, To, X, Dir = 1f, Stop, Next, Yaw;
            public Person Owner;
            public PetFigure Dog;
            public Transform Leash;
            public GameObject Umbrella;
            public bool Shown;
        }

        private sealed class Bike
        {
            public bool Extra, Late;
            public float Z, Dir, X, Bell;
            public Transform Root, Front, Back;
            public Person Rider;
        }

        private GameRunner _runner;
        private readonly System.Random _dice = new System.Random(129);
        private readonly List<Group> _groups = new List<Group>();
        private readonly List<Walker> _walkers = new List<Walker>();
        private readonly List<Bike> _bikes = new List<Bike>();
        private Camera _cam;
        private string _city;
        private int _generation = -1;
        private bool _first = true, _lean;
        private float _slow;

        public static StreetPeople Instance { get; private set; }

        public void Bind(GameRunner runner) { _runner = runner; Instance = this; }

        /// <summary>What the person at this spot of the screen is doing (they are no guests, so they have no card), or null.</summary>
        public string At(Vector2 gui)
        {
            if (_cam == null) return null;
            List<CameraLens.Body> bodies = new List<CameraLens.Body>();
            List<string> doing = new List<string>();
            foreach (Group g in _groups)
                for (int i = 0; i < g.People.Length; i++) Body(g.People[i], g.Kind != Play.Busker ? "They are busy playing." : i == 0 ? "They play music here for coins." : "They are listening to the music.", bodies, doing);
            foreach (Walker w in _walkers) Body(w.Owner, "They are walking the dog.", bodies, doing);
            foreach (Bike b in _bikes) if (b.Root != null && b.Root.gameObject.activeSelf) Body(b.Rider, "They are on their way with a delivery.", bodies, doing);
            int hit = CameraLens.BodyHit(gui.x, gui.y, bodies, 0);
            return hit < 0 ? null : doing[hit];
        }

        private void Body(Person p, string what, List<CameraLens.Body> bodies, List<string> doing)
        {
            if (p == null || p.Rig == null || !p.Rig.gameObject.activeInHierarchy) return;
            Vector3 at = p.Rig.transform.position, feet = _cam.WorldToScreenPoint(at + Vector3.up * 0.1f), head = _cam.WorldToScreenPoint(at + Vector3.up * 1.7f * p.Size);
            if (feet.z <= 0f || head.z <= 0f) return;
            bodies.Add(new CameraLens.Body(feet.x, Screen.height - feet.y, head.x, Screen.height - head.y, (feet.z + head.z) * 0.5f));
            doing.Add(what);
        }

        private float Between(float a, float b) { return a + (float)_dice.NextDouble() * (b - a); }

        private void Plan(string city)
        {
            for (int i = transform.childCount - 1; i >= 0; i--) Destroy(transform.GetChild(i).gameObject);
            _groups.Clear(); _walkers.Clear(); _bikes.Clear();

            Add(Play.Busker, 17.2f, 1.4f, 0f, 6.3f, 10f, 22f, false, false, 1);
            Add(Play.Busker, -21.8f, 18.8f, 180f, 17.8f, 11f, 21f, false, true, 2);
            Add(Play.Ball, -21.2f, 2.2f, 0f, 6.3f, 8.5f, 19f, false, false, 3);
            Add(Play.Tag, 25.2f, -0.2f, 0f, 6.3f, 9f, 19.5f, false, true, 4);
            Vector3 t = TruckSceneView.Offset;
            Add(Play.Busker, t.x - 5.0f, t.z + 10.0f, 180f, 12.6f, 10f, 22f, true, false, 5);
            Add(Play.Ball, t.x + 3.6f, t.z + 9.8f, 0f, 12.6f, 8.5f, 19f, true, false, 6);

            Dog(6.9f, -58f, 58f, 6.5f, 22.5f, false, false, 11);
            Dog(16.6f, 3f, 60f, 6f, 23f, false, false, 12);
            Dog(16.6f, -60f, -9f, 6f, 23f, false, true, 13);
            if (city != "portsol" && city != "rivermouth") Dog(24.7f, -60f, 24f, 7f, 21f, false, true, 14);   // water there
            Dog(t.z + 12.6f, t.x - 14f, t.x + 14f, 8f, 22f, true, false, 15);

            float[] x = { -40f, 25f, 12f, -55f };
            for (int i = 0; i < 4; i++)
                _bikes.Add(new Bike { Z = i < 2 ? 8.55f : 14.75f, Dir = i < 2 ? 1f : -1f, X = x[i], Extra = i == 1 || i == 3, Late = i == 1 || i == 3, Bell = Between(5f, 30f) });
        }

        private void Add(Play kind, float x, float z, float face, float walkZ, float from, float to, bool truck, bool extra, int seed)
        {
            Group g = new Group { Kind = kind, Spot = new Vector3(x, 0f, z), Face = face, WalkZ = walkZ, From = from, To = to, Truck = truck, Extra = extra };
            g.People = new Person[3];
            for (int i = 0; i < 3; i++) g.People[i] = new Person { Seed = seed * 17 + i, Size = kind != Play.Busker || i == 2 ? KidSize : 1f };
            _groups.Add(g);
        }

        private void Dog(float z, float a, float b, float from, float to, bool truck, bool extra, int seed)
        {
            _walkers.Add(new Walker { Z = z, A = a, B = b, From = from, To = to, Truck = truck, Extra = extra, X = Between(a, b), Dir = _dice.Next(2) == 0 ? -1f : 1f, Next = Between(6f, 16f), Owner = new Person { Seed = seed * 31 } });
        }

        // ------------------------------------------------------------------ helpers

        private CharacterRig Rig(Person p, bool musician = false)
        {
            if (p.Rig == null)
            {
                int top = p.Seed % 5;
                Color c = CharacterLook.Hex(new[] { 0xF2C46D, 0x8FB8F0, 0xF29A9A, 0xC6A6F0, 0x9EDB8A }[top]);
                CharacterLook look = musician ? CharacterLook.Musician() : CharacterLook.ForGuest(p.Seed * 977 + 3, c);
                look.Bag = null;   // hands and backs are busy: leash, delivery box, instrument
                p.Rig = CharacterRig.Create("Street person", transform, look);
                p.Rig.transform.localScale = Vector3.one * p.Size;
                p.Rig.Offset01 = Mathf.Repeat(p.Seed * 0.618f, 1f);
                p.Rig.Face("happy");
            }
            if (!p.Rig.gameObject.activeSelf) p.Rig.gameObject.SetActive(true);
            p.Rig.Freeze(_runner.Paused);
            return p.Rig;
        }

        private static void Show(Component c, bool on) { if (c != null && c.gameObject.activeSelf != on) c.gameObject.SetActive(on); }

        private static void Place(Component c, Vector3 at, float yaw) { c.transform.position = at; c.transform.rotation = Quaternion.Euler(0f, yaw, 0f); }

        /// <summary>Is this spot in the picture (with a margin in metres)?</summary>
        private bool Seen(Vector3 at, float margin)
        {
            if (_cam == null) return true;
            Vector3 v = _cam.transform.InverseTransformPoint(at);
            if (v.z < -margin) return false;
            float half = Mathf.Max(0f, v.z) * Mathf.Sin(_fov * 0.5f * Mathf.Deg2Rad) / Mathf.Cos(_fov * 0.5f * Mathf.Deg2Rad);
            return Mathf.Abs(v.y) <= half + margin && Mathf.Abs(v.x) <= half * _cam.aspect + margin;
        }

        private float _fov = 25f;

        private void Hear(string name, Vector3 at)
        {
            if (Spot == null || _runner.Paused || _cam == null) return;
            float near = Mathf.InverseLerp(110f, 20f, Vector3.Distance(_cam.transform.position, at));
            if (near > 0f) Spot(name, near);
        }

        private Transform Thing(string model, Transform parent, Vector3 fallbackSize, Color fallback, string tint = null)
        {
            Transform g = PlaceholderFactory.Group(model, parent, Vector3.zero);
            if (ArtLibrary.Spawn("Own/Props/" + model, g, Vector3.zero, 0f, Vector3.one, tint) == null) PlaceholderFactory.Box(model, g, Vector3.zero, fallbackSize, fallback);
            return g;
        }

        // ------------------------------------------------------------------ the frame

        private void Update()
        {
            if (_runner == null || _runner.Sim == null) return;
            Simulation sim = _runner.Sim;
            if (_generation != _runner.Generation || _city != sim.CityHere)
            {
                _generation = _runner.Generation;
                _city = sim.CityHere;
                _first = true; _lean = false; _slow = 0f;
                Plan(_city);
            }
            if (_cam == null) _cam = Camera.main;
            if (_cam != null && _cam.fieldOfView > 1f) _fov = _cam.fieldOfView;

            // under about 28 pictures a second for 5 seconds: half of them go
            _slow = !_runner.Paused && Time.unscaledDeltaTime > 0.036f ? _slow + Time.unscaledDeltaTime : 0f;
            if (_slow > 5f) _lean = true;

            float dt = _runner.Paused ? 0f : Time.deltaTime * Mathf.Min(3f, (float)_runner.SpeedMultiplier);
            float hour = (float)(sim.Clock.Minute % 1440.0 / 60.0);
            float rain = (float)sim.Weather.Intensity;
            GuestView.Strollers.Clear();
            foreach (Group g in _groups) Run(g, dt, hour, rain, sim.TruckOut);
            foreach (Walker w in _walkers) Run(w, dt, hour, rain, sim.TruckOut);
            foreach (Bike b in _bikes) Run(b, dt, hour);
            _first = false;
        }

        /// <summary>On the way there or back: down to the sidewalk, then along it. <paramref name="gone"/> metres from the spot.</summary>
        private static Vector3 Path(Group g, Vector3 home, float gone, out float yaw)
        {
            float down = Mathf.Abs(g.WalkZ - g.Spot.z), side = g.Spot.x - (g.Truck ? TruckSceneView.Offset.x : 0f) < 0f ? -1f : 1f;
            if (gone <= down) { yaw = g.WalkZ > home.z ? 0f : 180f; return new Vector3(home.x, 0f, Mathf.Lerp(home.z, g.WalkZ, gone / Mathf.Max(0.01f, down))); }
            yaw = side > 0f ? 90f : -90f;
            return new Vector3(home.x + side * (gone - down), 0f, g.WalkZ);
        }

        private void Run(Group g, float dt, float hour, float rain, bool truckOut)
        {
            bool want = hour >= g.From && hour < g.To && rain < 0.2f && !(_lean && g.Extra) && (!g.Truck || truckOut);
            if (_first) g.Gone = want ? 0f : Away;
            bool leaving = !want;
            g.Gone = Mathf.MoveTowards(g.Gone, want ? 0f : Away, dt * 2f);
            if (g.Truck && !truckOut) g.Gone = Away;
            bool shown = g.Gone < Away && Seen(g.Spot, g.Gone + 4f);
            if (!shown)
            {
                for (int i = 0; i < 3; i++) Show(g.People[i].Rig, false);
                Show(g.Ball, false); Show(g.Case, false);
                return;
            }
            bool there = g.Gone <= 0f;
            g.Clock += dt;
            if (g.Kind == Play.Busker) Busker(g, there, leaving);
            else if (g.Kind == Play.Ball) Ball(g, there, leaving);
            else Tag(g, there, leaving);
            if (there) Hear(g.Kind == Play.Busker ? Tune(g) : "kids_playing", g.Spot);
        }

        /// <summary>Walks one of a group there or away; true while still on the way.</summary>
        private bool Travel(Group g, Person p, Vector3 home, bool leaving)
        {
            if (g.Gone <= 0f) return false;
            CharacterRig rig = Rig(p, g.Kind == Play.Busker && p == g.People[0]);
            float yaw;
            Vector3 at = Path(g, home, g.Gone, out yaw);
            Place(rig, at, leaving ? yaw : yaw + 180f);
            rig.Walk(2f);
            return true;
        }

        private string Tune(Group g)
        {
            if (g.Truck) return "busker_guitar";
            return _city == "alpenhof" || _city == "bellacosta" ? "busker_accordion" : _city == "kirabashi" ? "busker_shamisen" : "busker_guitar";
        }

        private void Busker(Group g, bool there, bool leaving)
        {
            Vector3 fwd = Quaternion.Euler(0f, g.Face, 0f) * Vector3.forward, right = Quaternion.Euler(0f, g.Face, 0f) * Vector3.right;
            string tune = Tune(g);
            string grip = tune == "busker_accordion" ? "Accordion" : tune == "busker_shamisen" ? "Shamisen" : "Guitar";
            if (g.Instrumented != grip)
            {
                if (g.Instrument != null) Destroy(g.Instrument);
                g.Instrumented = grip;
                g.Instrument = Thing(grip.ToLowerInvariant(), transform, new Vector3(0.5f, 0.3f, 0.1f), new Color(0.85f, 0.56f, 0.27f)).gameObject;
            }
            if (g.Case == null) g.Case = Thing("busker_case", transform, new Vector3(0.9f, 0.1f, 0.36f), new Color(0.23f, 0.17f, 0.17f));
            Show(g.Case, there);
            if (there) Place(g.Case, g.Spot + fwd * 0.75f, g.Face);
            for (int i = 0; i < 3; i++)
            {
                Vector3 home = i == 0 ? g.Spot : g.Spot + fwd * (i == 1 ? 1.6f : 1.45f) + right * (i == 1 ? -0.6f : 0.55f);
                if (_lean && i > 0) { Show(g.People[i].Rig, false); continue; }
                bool travelling = Travel(g, g.People[i], home, leaving);
                CharacterRig rig = Rig(g.People[i], i == 0);
                if (i == 0)
                {
                    rig.Hold(grip, g.Instrument);
                    g.Instrument.SetActive(true);
                }
                if (travelling) continue;
                Vector3 to = g.Spot - home;
                Place(rig, home, i == 0 ? g.Face : Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
                rig.Play(i == 0 ? (grip == "Accordion" ? "Play_Squeeze" : "Play_Strum") : i == 1 ? "Stand_B" : "Stand_Clap");
                if (i == 0 && grip == "Accordion") g.Instrument.transform.localScale = new Vector3(1f + 0.22f * Mathf.Sin(rig.Phase * 2f * Mathf.PI), 1f, 1f) * (1f / Mathf.Max(0.01f, g.Instrument.transform.parent.lossyScale.x));
            }
        }

        private void Ball(Group g, bool there, bool leaving)
        {
            if (g.Ball == null) g.Ball = Thing(_city == "portsol" && !g.Truck ? "beach_ball" : "play_ball", transform, Vector3.one * 0.3f, new Color(0.89f, 0.34f, 0.30f));
            const float Turn = 1.7f, Kick = 0.37f, Flight = 1.0f;
            if (g.Clock >= Turn) { g.Clock = 0f; g.Turn = (g.Turn + 1) % 3; }
            int from = g.Turn, to = (g.Turn + 1) % 3;
            float u = Mathf.Clamp01((g.Clock - Kick) / Flight);
            Vector3 a = Corner(g, from), b = Corner(g, to);
            Vector3 ball = Vector3.Lerp(a + (b - a).normalized * 0.4f, b - (b - a).normalized * 0.4f, u) + new Vector3(0f, 0.15f + Mathf.Sin(u * Mathf.PI) * 0.55f, 0f);
            Show(g.Ball, there);
            if (there)
            {
                g.Ball.position = ball;
                g.Ball.rotation = Quaternion.Euler(u * 500f, from * 120f, 0f);
            }
            for (int i = 0; i < 3; i++)
            {
                Vector3 home = Corner(g, i);
                if (Travel(g, g.People[i], home, leaving)) continue;
                CharacterRig rig = Rig(g.People[i]);
                Vector3 look = (i == from ? b : ball) - home;
                Place(rig, home, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg);
                if (i == from && g.Clock < 0.8f) rig.Play("Kick", false, 0.1f);
                else rig.Play(i == to ? "Stand_A" : "Stand_B");
            }
        }

        private static Vector3 Corner(Group g, int i) { return g.Spot + Quaternion.Euler(0f, i * 120f + 40f, 0f) * new Vector3(0f, 0f, 1.35f); }

        private void Tag(Group g, bool there, bool leaving)
        {
            float t = g.Clock % 12f;
            bool jump = t > 9.5f;
            float ran = Mathf.Floor(g.Clock / 12f) * 9.5f + Mathf.Min(t, 9.5f);   // how long they have been running in all
            for (int i = 0; i < 3; i++)
            {
                float angle = ran * 1.7f + i * 2.094f + 0.35f * Mathf.Sin(ran * 0.9f + i * 2f);
                float r = 1.25f + 0.25f * Mathf.Sin(ran * 1.3f + i);
                Vector3 home = g.Spot + new Vector3(Mathf.Sin(angle) * r, 0f, Mathf.Cos(angle) * r);
                if (Travel(g, g.People[i], home, leaving)) continue;
                CharacterRig rig = Rig(g.People[i]);
                Vector3 to = g.Spot - home;
                Place(rig, home, jump ? Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg : angle * Mathf.Rad2Deg + 90f);
                if (jump) rig.Play("Cheering"); else rig.Walk(1.7f * r);
            }
        }

        private void Run(Walker w, float dt, float hour, float rain, bool truckOut)
        {
            // they walk even when nobody looks: a few numbers
            w.Next -= dt;
            if (w.Stop > 0f) w.Stop -= dt;
            else
            {
                w.X += w.Dir * 1.1f * dt;
                if (w.X > w.B) { w.X = w.B; w.Dir = -1f; }
                if (w.X < w.A) { w.X = w.A; w.Dir = 1f; }
                if (w.Next <= 0f && dt > 0f)
                {
                    w.Stop = Between(2.5f, 5f);
                    w.Next = w.Stop + Between(9f, 16f);
                    if (w.Shown && Once != null && _dice.Next(3) == 0) Once("dog_bark");
                }
            }
            Vector3 at = new Vector3(w.X, 0f, w.Z);
            bool want = hour >= w.From && hour < w.To && !(_lean && w.Extra) && (!w.Truck || truckOut);
            bool inView = Seen(at, 3f);
            // they only come and go where nobody looks, like the cars
            bool here = _first || !inView ? want : w.Shown;
            if (w.Truck && !truckOut) here = false;
            w.Shown = here;
            bool shown = here && inView;
            Show(w.Owner.Rig, shown); Show(w.Dog == null ? null : w.Dog.Root, shown); Show(w.Leash, shown);
            if (!shown) { Show(w.Umbrella == null ? null : w.Umbrella.transform, false); return; }

            CharacterRig rig = Rig(w.Owner);
            if (w.Dog == null)
            {
                int colour = w.Owner.Seed % PetBook.Colours(PetBook.Dog).Length;
                w.Dog = new PetFigure(PetBook.Dog, "#" + PetBook.Colours(PetBook.Dog)[colour].Fur, transform);
                w.Leash = PlaceholderFactory.Box("Leash", transform, Vector3.zero, Vector3.one, new Color(0.89f, 0.34f, 0.30f)).transform;
                w.Yaw = w.Dir > 0f ? 90f : -90f;
            }
            Show(w.Dog.Root, true); Show(w.Leash, true);
            w.Yaw = Mathf.MoveTowardsAngle(w.Yaw, w.Dir > 0f ? 90f : -90f, dt * 240f);
            Place(rig, at, w.Yaw);
            if (w.Stop > 0f) rig.Play("Stand_A"); else rig.Walk(1.1f, "Walk_Leash");

            Vector3 fwd = Quaternion.Euler(0f, w.Yaw, 0f) * Vector3.forward, left = new Vector3(-fwd.z, 0f, fwd.x);
            Vector3 dog = at + fwd * 0.95f + left * 0.4f;
            Place(w.Dog.Root, dog + new Vector3(0f, 0.04f, 0f), w.Yaw);
            w.Dog.Pose(w.Stop <= 0f ? PetPose.Walk : (w.Owner.Seed + (int)w.Next) % 2 == 0 ? PetPose.Sit : PetPose.Eat, dt);

            Transform hand = rig.Bone("hand.l");
            Vector3 h = hand != null ? hand.position : at + new Vector3(0f, 0.65f, 0f) + left * 0.3f;
            Vector3 collar = dog + fwd * 0.2f + new Vector3(0f, 0.34f, 0f), line = collar - h;
            w.Leash.position = (h + collar) * 0.5f;
            if (line.sqrMagnitude > 0.001f) w.Leash.rotation = Quaternion.LookRotation(line);
            w.Leash.localScale = new Vector3(0.018f, 0.018f, line.magnitude);

            bool wet = rain > 0.2f;
            if (wet && w.Umbrella == null)
            {
                w.Umbrella = Thing("umbrella", transform, new Vector3(1f, 0.06f, 1f), new Color(0.18f, 0.44f, 0.71f), "#2E70B5").gameObject;
            }
            if (wet) { rig.Hold("Umbrella", w.Umbrella); w.Umbrella.SetActive(true); }
            else if (w.Umbrella != null && w.Umbrella.activeSelf) rig.Drop();
            if (at.z < 8f && !w.Truck) { GuestView.Strollers.Add(at); GuestView.Strollers.Add(dog); }
        }

        private void Run(Bike b, float dt, float hour)
        {
            b.X += b.Dir * 4.2f * dt;
            if (b.X > 70f) b.X = -70f;
            if (b.X < -70f) b.X = 70f;
            Vector3 at = new Vector3(b.X, 0f, b.Z);
            bool night = hour >= 23f || hour < 6f;
            bool shown = !(_lean && b.Extra) && !(night && b.Late) && Seen(at, 3f);
            Show(b.Root, shown);
            if (!shown) return;
            if (b.Root == null) Build(b);
            b.Root.position = at;
            b.Root.rotation = Quaternion.Euler(0f, b.Dir > 0f ? 90f : -90f, 0f);
            float turn = b.X / 0.285f * Mathf.Rad2Deg * b.Dir;
            b.Front.localRotation = b.Back.localRotation = Quaternion.Euler(Mathf.Repeat(turn, 360f), 0f, 0f);
            CharacterRig rig = b.Rider.Rig;
            rig.Freeze(_runner.Paused);
            rig.Play("Ride_Bike", true, 0.2f, CharacterRig.Rate(_runner.SpeedMultiplier));
            b.Bell -= dt;
            if (b.Bell <= 0f) { b.Bell = Between(18f, 40f); if (Once != null) Once("bike_bell"); }
        }

        private void Build(Bike b)
        {
            string box = _city == "portsol" ? "#3FB0BC" : _city == "kirabashi" ? "#7A5BD0" : _city == "alpenhof" ? "#C8453A" : _city == "bellacosta" ? "#4F8A6A" : _city == "rivermouth" ? "#33507A" : "#2FBF4A";
            b.Root = PlaceholderFactory.Group("Delivery bike", transform, Vector3.zero);
            Thing("delivery_bike", b.Root, new Vector3(0.1f, 0.5f, 1f), new Color(0.95f, 0.65f, 0.23f), box);
            b.Front = Thing("bike_wheel", b.Root, new Vector3(0.07f, 0.5f, 0.5f), new Color(0.18f, 0.2f, 0.25f));
            b.Back = Thing("bike_wheel", b.Root, new Vector3(0.07f, 0.5f, 0.5f), new Color(0.18f, 0.2f, 0.25f));
            b.Front.localPosition = new Vector3(0f, 0.285f, 0.46f);
            b.Back.localPosition = new Vector3(0f, 0.285f, -0.46f);
            LightPool.Add(b.Root, new Vector3(0f, 0.17f, 1.7f), 1.6f, 2.6f, new Color(0.45f, 0.40f, 0.28f), LightPool.Kind.Lamp);
            b.Rider = new Person { Seed = 41 + _bikes.IndexOf(b) };
            CharacterRig rig = Rig(b.Rider);
            rig.transform.SetParent(b.Root, false);
            rig.transform.localPosition = Vector3.zero;
            rig.transform.localRotation = Quaternion.identity;
        }
    }
}
