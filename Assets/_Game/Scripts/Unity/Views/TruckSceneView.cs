using System.Collections.Generic;
using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// The food truck at its event (step 4.1), built in code far to the side of the street so the two never
    /// overlap: ground and dressing for the scene, the truck with its crew at the hatch, the guests and a sign
    /// with the event's name. Placeholder boxes plus our own characters and a few KayKit street models. It only
    /// READS the game. <see cref="ToggleWatch"/> moves the camera here and back; the venue keeps running.
    /// </summary>
    public sealed class TruckSceneView : MonoBehaviour
    {
        /// <summary>Where the truck area's (0, 0) is in the world.</summary>
        public static readonly Vector3 Offset = new Vector3(200f, 0f, 0f);

        private static TruckSceneView _instance;

        /// <summary>The camera is at the truck.</summary>
        public static bool Watching { get { return _instance != null && _instance._rig != null && _instance._rig.AwayAt(Offset); } }

        public static void ToggleWatch()
        {
            if (_instance == null || _instance._rig == null) return;
            if (Watching) _instance._rig.LookHome();
            else if (_instance._runner.Sim != null && _instance._runner.Sim.TruckOut)
                _instance._rig.LookAway(Offset, Offset + new Vector3(1.5f, 0f, 2.5f), 7f);
        }

        private sealed class Actor
        {
            public CharacterRig Rig;
            public string Model;
            public float Yaw;
            public Pace Pace;
            public TextMesh Bubble;
            public TextMesh Tag;   // step 4.4: the festival critic
        }

        private GameRunner _runner;
        private IsoCameraRig _rig;
        private GameObject _scene;
        private string _builtFor = "";
        private int _generation = -1;
        private Transform _sign, _tinaSign;
        // step 4.7b: what the truck paint and the crew's uniform go on
        private readonly List<Renderer> _bodyParts = new List<Renderer>(), _trimParts = new List<Renderer>();
        private readonly List<CharacterRig> _crewRigs = new List<CharacterRig>();
        private readonly List<CharacterLook> _crewPeople = new List<CharacterLook>();
        private int _styleVersion = -1;
        // step 4.7c: what the view switches hide
        private readonly List<GameObject> _roofParts = new List<GameObject>(), _wallParts = new List<GameObject>();
        private bool _isNewTruck;
        private readonly List<Light> _lamps = new List<Light>();
        private readonly Dictionary<int, Actor> _actors = new Dictionary<int, Actor>();
        private readonly Dictionary<string, Stack<Actor>> _pool = new Dictionary<string, Stack<Actor>>();
        private readonly HashSet<int> _seen = new HashSet<int>();
        private readonly List<int> _gone = new List<int>();

        public void Bind(GameRunner runner, IsoCameraRig rig)
        {
            _runner = runner;
            _rig = rig;
            _instance = this;
        }

        private void OnDestroy() { if (_instance == this) _instance = null; }

        private void Clear()
        {
            if (_scene != null) Destroy(_scene);
            _scene = null;
            _builtFor = "";
            _lamps.Clear();
            _bodyParts.Clear();
            _trimParts.Clear();
            _roofParts.Clear();
            _wallParts.Clear();
            _crewRigs.Clear();
            _crewPeople.Clear();
            _styleVersion = -1;
            _actors.Clear();
            _pool.Clear();
            _sign = null;
            _tinaSign = null;
        }

        private void Update()
        {
            if (_runner == null || _runner.Sim == null) return;
            Simulation sim = _runner.Sim;
            if (_generation != _runner.Generation) { _generation = _runner.Generation; Clear(); }
            if (Watching && (!sim.TruckOut || ShopMode.Active)) _rig.LookHome();
            if (!sim.TruckOut) { if (_scene != null) Clear(); return; }

            TruckDay day = sim.TruckToday;
            string key = day.Event.Id + day.IsNew + day.Day;
            if (_builtFor != key)
            {
                Clear();
                Build(day);
                _builtFor = key;
            }
            if (_styleVersion != StyleView.Version) ApplyStyle();   // step 4.7b
            for (int i = 0; i < _roofParts.Count; i++) _roofParts[i].SetActive(ViewToggles.RoofOn);   // step 4.7c
            for (int i = 0; i < _wallParts.Count; i++) _wallParts[i].SetActive(ViewToggles.WallsOn);

            float hour = (float)(sim.Clock.Minute / 60.0);
            float night = Mathf.Clamp01(hour - 18f);
            for (int i = 0; i < _lamps.Count; i++)
            {
                _lamps[i].enabled = night > 0.01f;
                _lamps[i].intensity = 1.6f * night;
            }
            ShowAround();
            if (_sign != null && Camera.main != null) _sign.rotation = Camera.main.transform.rotation;
            if (_tinaSign != null && Camera.main != null) _tinaSign.rotation = Camera.main.transform.rotation;
            UpdateGuests(day);
        }

        // ------------------------------------------------------------------ people

        private void UpdateGuests(TruckDay day)
        {
            _seen.Clear();
            float dt = _runner.Paused ? 0f : Time.deltaTime;
            float rate = CharacterRig.Rate(_runner.SpeedMultiplier);
            bool atHatch = false;
            Camera cam = Camera.main;
            foreach (TruckGuest g in day.Guests)
            {
                _seen.Add(g.Id);
                Actor a;
                if (!_actors.TryGetValue(g.Id, out a))
                {
                    a = Borrow(g);
                    _actors[g.Id] = a;
                }
                Transform t = a.Rig.transform;
                t.position = Offset + new Vector3((float)g.Pos.X, 0f, (float)g.Pos.Z);
                // walking people face where they go, standing people face the truck
                float dx = g.Moving ? (float)g.Heading.X : (float)(TruckLayout.Hatch.X - g.Pos.X);
                float dz = g.Moving ? (float)g.Heading.Z : (float)(TruckLayout.Hatch.Z - g.Pos.Z);
                if (dx != 0f || dz != 0f) a.Yaw = Mathf.LerpAngle(a.Yaw, Mathf.Atan2(dx, dz) * Mathf.Rad2Deg, Mathf.Clamp01(dt * 12f));
                t.rotation = Quaternion.Euler(0f, a.Yaw, 0f);
                float pace = a.Pace.Measure(t.position, dt);
                a.Rig.Freeze(_runner.Paused);
                if (g.Moving) a.Rig.Walk(pace, g.Id % 3 == 0 ? "Walk_A" : g.Id % 3 == 1 ? "Walk_B" : "Walk_C");
                else a.Rig.Play((g.Id & 1) == 0 ? "Stand_A" : "Stand_B", true, 0.2f, rate);
                float hx = (float)(g.Pos.X - TruckLayout.Hatch.X), hz = (float)(g.Pos.Z - TruckLayout.Hatch.Z);
                if (!g.Moving && hx * hx + hz * hz < 1f) atHatch = true;
                string say = g.Bubble ?? "";
                if (a.Bubble.text != say) a.Bubble.text = say;
                if (cam != null) a.Bubble.transform.rotation = cam.transform.rotation;
                string tag = g.IsCritic ? "Food critic · " + Catalog.Critic(Catalog.CriticFestival).Name : "";
                if (a.Tag.text != tag) a.Tag.text = tag;
                if (cam != null) a.Tag.transform.rotation = cam.transform.rotation;
            }

            // step 9.1: somebody at the hatch: the first of the crew takes the order
            for (int i = 0; i < _crewRigs.Count; i++)
            {
                _crewRigs[i].Freeze(_runner.Paused);
                _crewRigs[i].Play(i == 0 && atHatch ? "Till_Take" : "Cook_Rest", true, 0.2f, rate);
            }

            _gone.Clear();
            foreach (KeyValuePair<int, Actor> kv in _actors) if (!_seen.Contains(kv.Key)) _gone.Add(kv.Key);
            for (int i = 0; i < _gone.Count; i++)
            {
                Actor a = _actors[_gone[i]];
                _actors.Remove(_gone[i]);
                a.Rig.ResetPlayback();
                a.Rig.gameObject.SetActive(false);
                Stack<Actor> s;
                if (!_pool.TryGetValue(a.Model, out s)) _pool[a.Model] = s = new Stack<Actor>();
                s.Push(a);
            }
        }

        private Actor Borrow(TruckGuest g)
        {
            int seed = g.Id * 7 + Mathf.FloorToInt((float)g.Look * 1000f);
            CharacterLook look = CharacterLook.ForGuest(seed, Color.HSVToRGB((float)g.Look, 0.45f, 0.9f));
            Stack<Actor> s;
            if (_pool.TryGetValue(look.Model, out s) && s.Count > 0)
            {
                Actor old = s.Pop();
                old.Rig.gameObject.SetActive(true);
                old.Rig.SetLook(look);
                old.Rig.Offset01 = Mathf.Repeat(g.Id * 0.618f, 1f);
                old.Pace = default(Pace);
                return old;
            }
            Actor a = new Actor { Model = look.Model, Rig = CharacterRig.Create("Truck guest", _scene.transform, look) };
            a.Rig.Offset01 = Mathf.Repeat(g.Id * 0.618f, 1f);
            a.Bubble = Text("Bubble", a.Rig.transform, new Vector3(0f, 2.5f, 0f), 0.07f, new Color(0.15f, 0.12f, 0.1f));
            a.Tag = Text("Tag", a.Rig.transform, new Vector3(0f, 2.9f, 0f), 0.07f, new Color(0.55f, 0.18f, 0.24f));
            return a;
        }

        internal static TextMesh Text(string name, Transform parent, Vector3 localPos, float size, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            TextMesh m = go.AddComponent<TextMesh>();
            m.anchor = TextAnchor.MiddleCenter;
            m.alignment = TextAlignment.Center;
            m.characterSize = size;
            m.fontSize = 48;
            m.color = color;
            Font f = null;   // the built-in font is called Arial.ttf before Unity 2022.2 and LegacyRuntime.ttf after
            try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch (System.Exception) { f = null; }
            if (f == null) { try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch (System.Exception) { f = null; } }
            if (f != null)
            {
                m.font = f;
                MeshRenderer mr = go.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = f.material;
            }
            return m;
        }

        // ------------------------------------------------------------------ the scene

        private Transform _root;

        private GameObject Box(string name, float x, float y, float z, float sx, float sy, float sz, Color c)
        {
            return PlaceholderFactory.Box(name, _root, new Vector3(x, y, z), new Vector3(sx, sy, sz), c);
        }

        /// <summary>Step 4.7b: a box that takes the truck paint.</summary>
        private GameObject Painted(List<Renderer> parts, string name, float x, float y, float z, float sx, float sy, float sz)
        {
            GameObject go = Box(name, x, y, z, sx, sy, sz, Color.white);
            parts.Add(go.GetComponent<Renderer>());
            return go;
        }

        /// <summary>Step 4.7b: the paint (factory paint is the truck's own colours, new or used) and the crew's uniform.</summary>
        private void ApplyStyle()
        {
            _styleVersion = StyleView.Version;
            BrandState brand = StyleView.BrandAt(BrandCatalog.Truck);
            Color main, second;
            Paint(StyleView.Truck, _isNewTruck, brand, out main, out second);
            Material body = PlaceholderFactory.MakeMaterial(main), trim = PlaceholderFactory.MakeMaterial(second);
            PaintOwnTruck(main, second, brand);
            for (int i = 0; i < _bodyParts.Count; i++) _bodyParts[i].sharedMaterial = body;
            for (int i = 0; i < _trimParts.Count; i++) _trimParts[i].sharedMaterial = trim;
            for (int i = 0; i < _crewRigs.Count; i++) _crewRigs[i] = StyleLooks.Redress(_crewRigs[i], StyleLooks.Dress(_crewPeople[i], StyleCrews.Cook));
        }

        /// <summary>The truck's two colours: your brand's (step 6.10), else the paint you use, else its own.</summary>
        internal static void Paint(StylePick paint, bool isNew, BrandState brand, out Color body, out Color trim)
        {
            bool factory = paint.Id == StyleCatalog.TruckFactory;
            body = brand != null ? BrandArt.Main(brand) : factory ? Rgb(isNew ? 0x1FC0C9 : 0x6F9C97) : StyleLooks.Part(paint, 0);
            trim = brand != null ? BrandArt.Second(brand) : factory ? Rgb(isNew ? 0xFFD23F : 0xC9C2A8) : StyleLooks.Part(paint, 1);
        }

        private Transform _ownTruck;

        /// <summary>Step 6.2: our own truck in three parts (body, counter, roof), made again when the paint changes.</summary>
        private void PaintOwnTruck(Color body, Color trim, BrandState brand)
        {
            if (_ownTruck == null) return;
            for (int i = _ownTruck.childCount - 1; i >= 0; i--)
            {
                GameObject old = _ownTruck.GetChild(i).gameObject;
                old.SetActive(false);
                Object.Destroy(old);
            }
            _roofParts.Clear();
            GameObject roof = BrandProps.Truck(brand, _ownTruck, body, trim);
            if (roof != null) _roofParts.Add(roof);
        }

        private void Cylinder(string name, float x, float y, float z, float radius, float height, Color c)
        {
            PlaceholderFactory.Cylinder(name, _root, new Vector3(x, y, z), radius, height, c);
        }

        private void Model(string model, float x, float z, float yaw, Color fallback)
        {
            if (ArtLibrary.Spawn(model, _root, new Vector3(x, 0f, z), yaw, Vector3.one) == null) Box(model, x, 0.5f, z, 0.6f, 1f, 0.6f, fallback);
        }

        /// <summary>Step 6.2: one of our own street models on the ground of the scene; false if it is missing.</summary>
        private bool Own(string model, float x, float z, float yaw, Color? tint)
        {
            return ArtLibrary.Spawn("Own/Street/" + model, _root, new Vector3(x, 0f, z), yaw, Vector3.one, tint == null ? null : Hex(tint.Value)) != null;
        }

        private static string Hex(Color c) { return "#" + ColorUtility.ToHtmlStringRGB(c); }

        private static Color Rgb(int rgb) { return CharacterLook.Hex(rgb); }

        /// <summary>A pole with a lamp that lights up in the evening.</summary>
        private void LampPole(float x, float z, float height)
        {
            GameObject own = ArtLibrary.Spawn("Own/Street/lamp_pole", _root, new Vector3(x, 0f, z), 0f, Vector3.one * (height / 3f));   // step 6.2
            if (own == null) Cylinder("Pole", x, height * 0.5f, z, 0.06f, height, Rgb(0x3A3D45));
            if (own == null) Box("Lamp", x, height, z, 0.3f, 0.2f, 0.3f, Rgb(0xFFE3A8));
            GameObject go = new GameObject("Lamp light");
            go.transform.SetParent(_root, false);
            go.transform.localPosition = new Vector3(x, height - 0.2f, z);
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = Rgb(0xFFD8A0);
            l.range = 8f;
            l.shadows = LightShadows.None;
            l.enabled = false;
            _lamps.Add(l);
        }

        private void Stall(float x, float z, Color awning)
        {
            if (Own("market_stall", x, z, 0f, awning)) return;
            Box("Stall table", x, 0.45f, z, 1.6f, 0.9f, 0.7f, Rgb(0x9C7248));
            Box("Stall post L", x - 0.75f, 1.0f, z - 0.3f, 0.08f, 2.0f, 0.08f, Rgb(0x6B4F35));
            Box("Stall post R", x + 0.75f, 1.0f, z - 0.3f, 0.08f, 2.0f, 0.08f, Rgb(0x6B4F35));
            Box("Stall awning", x, 2.05f, z, 1.9f, 0.1f, 1.1f, awning);
        }

        private void Tree(float x, float z)
        {
            if (Own(((int)(x + 20f)) % 2 == 0 ? "tree_a" : "tree_b", x, z, x * 40f, null)) return;
            Cylinder("Trunk", x, 0.6f, z, 0.15f, 1.2f, Rgb(0x7A5536));
            Box("Leaves", x, 1.8f, z, 1.4f, 1.3f, 1.4f, Rgb(0x5FA35A));
        }

        // ------------------------------------------------------------------ step 12.7: gardens and parks all around, so that the event is not an island

        private static readonly Vector3 GroundSize = new Vector3(118f, 0.2f, 240f);   // it ends before the ground of the street (x 140) begins
        private readonly List<GameObject> _around = new List<GameObject>();

        private void BuildAround(string scene)
        {
            _around.Clear();
            List<TownAround.Piece> town = TownAround.AroundTruck(scene);
            for (int i = 0; i < town.Count; i++)
            {
                TownAround.Piece p = town[i];
                GameObject go = ArtLibrary.Spawn(p.Model, _root, new Vector3(p.X, 0f, p.Z), p.Yaw, Vector3.one);
                if (go == null) continue;
                if (Mathf.Abs(p.X) > 20f || p.Z < -15f || p.Z > 20f)
                {
                    Renderer[] rs = go.GetComponentsInChildren<Renderer>();
                    for (int k = 0; k < rs.Length; k++) rs[k].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                _around.Add(go);
            }
        }

        /// <summary>From low above the ground, the trees between the camera and the truck would hide it: those pieces go.</summary>
        private void ShowAround()
        {
            Camera cam = Camera.main;
            if (cam == null || _around.Count == 0) return;
            Vector3 f = cam.transform.forward;
            bool low = f.y > SceneDressing.LowView;
            for (int i = 0; i < _around.Count; i++)
            {
                Vector3 at = _around[i].transform.localPosition;
                bool show = !low || at.x * f.x + (at.z - 3f) * f.z > -6f;
                if (_around[i].activeSelf != show) _around[i].SetActive(show);
            }
        }

        private void Build(TruckDay day)
        {
            _scene = new GameObject("Truck scene " + day.Event.Id);
            _scene.transform.SetParent(transform, false);
            _scene.transform.position = Offset;
            _root = _scene.transform;

            Color ground;
            switch (day.Event.Scene)
            {
                case "park": ground = Rgb(0x8CC06C); break;
                case "night": ground = Rgb(0x3B3E46); break;
                case "festival": ground = Rgb(0x7FB25E); break;
                case "stadium": ground = Rgb(0x5A5D63); break;
                case "fair": ground = Rgb(0xD9BC6E); break;
                default: ground = Rgb(0xEDF1F6); break;
            }
            string scene = day.Event.Scene;
            bool lawn = scene == "park" || scene == "festival", paved = scene == "night" || scene == "stadium";
            GameObject floor = lawn || paved ? PlaceholderFactory.TexBox("Ground", _root, new Vector3(0f, -0.1f, 3f), GroundSize, lawn ? "grass" : "paving", lawn ? Color.white : Color.Lerp(ground, Color.white, 0.25f), lawn ? 8f : 2f) : null;
            if (lawn) floor.GetComponent<Renderer>().sharedMaterial = SeasonLook.Ground("grass", Color.white, true);   // the season, as in town
            if (floor == null) Box("Ground", 0f, -0.1f, 3f, GroundSize.x, GroundSize.y, GroundSize.z, ground);
            BuildAround(day.Event.Scene);

            switch (day.Event.Scene)
            {
                case "park":
                    for (int i = 0; i < 4; i++) Tree(-9f + i * 6f, -3.5f);
                    Stall(-6f, 1f, Rgb(0xE07A5F)); Stall(-7f, 6f, Rgb(0x81B29A));
                    if (ArtLibrary.Spawn("Own/Furniture/bench", _root, new Vector3(7.5f, 0f, 7f), 200f, Vector3.one) == null) Model("City/bench", 7.5f, 7f, 200f, Rgb(0x9C7248));
                    break;
                case "night":
                    Stall(-6f, 0.5f, Rgb(0xC9544F)); Stall(-6.5f, 5.5f, Rgb(0x8F6AD0)); Stall(7f, -0.5f, Rgb(0xF0C24A));
                    for (int i = 0; i < 4; i++) LampPole(-9f + i * 6f, -2f, 3f);
                    LampPole(-8f, 8f, 3f); LampPole(8f, 8f, 3f);
                    for (float x = -9f; x <= 9f; x += 0.8f) Box("String light", x, 2.8f, -2f, 0.1f, 0.1f, 0.1f, Rgb(0xFFE3A8));
                    break;
                case "festival":
                    if (!Own("festival_stage", -7f, -3f, 0f, null))
                    {
                    Box("Stage", -7f, 0.5f, -3f, 6f, 1f, 3f, Rgb(0x4A3F5E));
                    Box("Stage back", -7f, 2.2f, -4.4f, 6f, 2.4f, 0.2f, Rgb(0x8F6AD0));
                    }
                    for (int i = 0; i < 5; i++)
                    {
                        float x = -2f + i * 2.6f;
                        if (Own("flag_pole", x, -3.5f, 0f, Color.HSVToRGB(i * 0.2f, 0.6f, 0.95f))) continue;
                        Box("Flag pole", x, 1.4f, -3.5f, 0.08f, 2.8f, 0.08f, Rgb(0xEEEEEE));
                        Box("Flag", x + 0.4f, 2.5f, -3.5f, 0.8f, 0.45f, 0.04f, Color.HSVToRGB(i * 0.2f, 0.6f, 0.95f));
                    }
                    LampPole(-9f, 8f, 4f); LampPole(9f, 8f, 4f);
                    break;
                case "stadium":
                    for (int i = 0; i < 8; i++) Box("Parking line", -8f + i * 2.4f, 0.01f, 8.5f, 0.1f, 0.02f, 3f, Rgb(0xEDEDED));
                    Box("Stadium wall", 0f, 1.5f, -5.5f, 22f, 3f, 0.8f, Rgb(0xA9B0BC));
                    LampPole(-9f, -3f, 5f); LampPole(9f, -3f, 5f);
                    Model("City/car_sedan", -7f, 9f, 0f, Rgb(0x5B84C9)); Model("City/car_hatchback", 6f, 9f, 0f, Rgb(0xD9544F));
                    break;
                case "fair":
                    Stall(-6.5f, 1f, Rgb(0xD9773F));
                    if (Own("pumpkins", -8.6f, -3f, 0f, null)) { Own("pumpkins", -6.4f, -2.2f, 140f, null); Own("pumpkins", -4.4f, -3f, 250f, null); }
                    else for (int i = 0; i < 9; i++) Cylinder("Pumpkin", -9f + (i % 5) * 1.1f + (i / 5) * 0.5f, 0.25f, -3f + (i / 5) * 0.9f, 0.3f + 0.05f * (i % 3), 0.45f, Rgb(0xE8791F));
                    for (int i = 0; i < 3; i++) if (!Own("hay", 5f + i * 1.4f, -3f, i * 25f, null)) Box("Hay bale", 5f + i * 1.4f, 0.35f, -3f, 1.2f, 0.7f, 0.7f, Rgb(0xC9A23F));
                    break;
                default:
                    for (int i = 0; i < 4; i++) LampPole(-9f + i * 6f, -2.5f, 3f);
                    LampPole(-8f, 8f, 3f); LampPole(8f, 8f, 3f);
                    for (int i = 0; i < 3; i++)
                    {
                        float x = -7f + i * 7f;
                        if (Own("pine", x, -4f, i * 50f, null)) continue;
                        Box("Pine trunk", x, 0.3f, -4f, 0.3f, 0.6f, 0.3f, Rgb(0x6B4F35));
                        Box("Pine low", x, 1.1f, -4f, 1.6f, 1f, 1.6f, Rgb(0x2F6B4F));
                        Box("Pine top", x, 2.0f, -4f, 0.9f, 0.9f, 0.9f, Rgb(0x2F6B4F));
                    }
                    break;
            }
            BuildTruck(day);
            if (day.TinaHere) BuildTina();

            _sign = PlaceholderFactory.Group("Sign", _root, new Vector3(0f, 4.0f, 0.5f));
            Text("Sign text", _sign, Vector3.zero, 0.12f, Color.white).text = day.Event.Name;
        }

        /// <summary>Step 4.4: Taco Tina's small orange truck at the edge of the event.</summary>
        private void BuildTina()
        {
            float x = (float)TruckLayout.TinaSpot.X + 1.0f, z = (float)TruckLayout.TinaSpot.Z - 0.8f;
            if (ArtLibrary.Spawn("Own/Street/tina_truck", _root, new Vector3(x, 0f, z), 0f, Vector3.one * 0.7f) == null)
            {
            Box("Tina body", x, 1.0f, z, 2.0f, 1.3f, 1.2f, Rgb(0xE8791F));
            Box("Tina cab", x + 1.35f, 0.85f, z, 0.7f, 1.0f, 1.1f, Rgb(0xD9601A));
            Box("Tina hatch", x, 1.15f, z + 0.62f, 1.2f, 0.5f, 0.04f, Rgb(0x3A2A20));
            Box("Tina wheel L", x - 0.6f, 0.25f, z + 0.6f, 0.45f, 0.45f, 0.15f, Rgb(0x2A2A2E));
            Box("Tina wheel R", x + 1.2f, 0.25f, z + 0.6f, 0.45f, 0.45f, 0.15f, Rgb(0x2A2A2E));
            }
            _tinaSign = PlaceholderFactory.Group("Tina sign", _root, new Vector3(x, 2.2f, z));
            Text("Tina sign text", _tinaSign, Vector3.zero, 0.09f, Color.white).text = "Taco Tina";
        }

        /// <summary>Body, cab, hatch, awning and wheels; the crew stand inside the hatch.</summary>
        private void BuildTruck(TruckDay day)
        {
            _isNewTruck = day.IsNew;
            Color dark = Rgb(0x2A2A2E);
            _ownTruck = ArtLibrary.Exists("Own/Street/my_truck") ? PlaceholderFactory.Group("Truck", _root, Vector3.zero) : null;   // step 6.2: made and painted in ApplyStyle
            if (_ownTruck == null)
            {
            // the body is open at the hatch: a floor, a back wall, two ends, a counter and a roof
            Painted(_bodyParts, "Floor", 0f, 0.55f, 0.6f, 3.6f, 0.2f, 1.8f);
            _wallParts.Add(Painted(_bodyParts, "Back wall", 0f, 1.7f, -0.3f, 3.6f, 2.2f, 0.12f));
            _wallParts.Add(Painted(_bodyParts, "End L", -1.75f, 1.7f, 0.6f, 0.12f, 2.2f, 1.8f));
            _wallParts.Add(Painted(_bodyParts, "End R", 1.75f, 1.7f, 0.6f, 0.12f, 2.2f, 1.8f));
            Painted(_bodyParts, "Front low", 0f, 0.95f, 1.45f, 3.6f, 0.7f, 0.12f);
            Painted(_trimParts, "Counter", 0f, 1.32f, 1.55f, 3.2f, 0.08f, 0.35f);
            _roofParts.Add(Painted(_trimParts, "Roof", 0f, 2.85f, 0.6f, 3.7f, 0.14f, 1.9f));
            _roofParts.Add(Painted(_trimParts, "Awning", 0f, 2.6f, 1.9f, 3.4f, 0.08f, 0.9f));
            Painted(_bodyParts, "Cab", -2.45f, 1.2f, 0.6f, 1.2f, 1.5f, 1.7f);
            Box("Windscreen", -2.45f, 1.55f, 1.47f, 0.9f, 0.6f, 0.04f, Rgb(0xBFE3F0));
            float[] wheelX = { -2.45f, -0.9f, 1.1f };
            for (int i = 0; i < wheelX.Length; i++) Box("Wheel", wheelX[i], 0.3f, 1.45f, 0.6f, 0.6f, 0.2f, dark);
            }

            for (int i = 0; i < day.Crew.Count; i++)
            {
                Employee e = day.Crew[i];
                int seed = 0;
                for (int k = 0; k < e.Id.Length; k++) seed = seed * 31 + e.Id[k];
                CharacterLook look = CharacterLook.ForGuest(seed, Rgb(0xFAF8F0));
                look.Pattern = look.Wear = look.Extra = look.Bag = null;   // at work: a plain white shirt
                CharacterRig rig = CharacterRig.Create(e.Name, _root, look);
                rig.transform.localPosition = new Vector3(-0.9f + i * 0.9f, 0.65f, 0.8f);
                rig.transform.localRotation = Quaternion.identity;   // facing out of the hatch
                rig.Offset01 = i * 0.37f;
                rig.Play("Cook_Rest");
                _crewRigs.Add(rig);
                _crewPeople.Add(look);
            }
        }
    }
}
