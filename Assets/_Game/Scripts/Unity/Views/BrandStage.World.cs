using System.Collections.Generic;
using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// Step 6.10: a little set far below the street (shop front, truck, two of the crew, a table with a cup and a bag), with its own camera
    /// and light. It is rendered once per change into a picture; nothing else of the game's light or weather reaches it.
    /// </summary>
    public static partial class BrandStage
    {
        private const int Width = 1216, Height = 690, Layer = 30;
        private static readonly Vector3 Home = new Vector3(0f, -500f, 0f);

        // per view: what the camera looks at (stage space), half the height it sees, its turn and tilt
        private static readonly Vector3[] LookAt = { new Vector3(-0.5f, 1.45f, 0.6f), new Vector3(-3.95f, 1.75f, 0.7f), new Vector3(2.45f, 1.0f, 1.55f), new Vector3(-0.75f, 1.02f, 2.1f) };
        private static readonly float[] Half = { 3.9f, 2.45f, 1.3f, 0.68f };
        private static readonly float[] Turn = { 194f, 198f, 188f, 192f };
        private static readonly float[] Tilt = { 22f, 20f, 16f, 22f };

        private static GameObject _root, _set;
        private static Camera _camera;
        private static Light _sun;
        private static RenderTexture _target;
        private static Texture2D _picture;
        private static BrandState _shown;
        private static int _view = -1;

        static partial void Draw(BrandState draft, int view, ref Texture picture)
        {
            if (draft == null) return;
            view = Mathf.Clamp(view, 0, LookAt.Length - 1);
            if (_root == null) Make();
            bool changed = _set == null || !draft.SameAs(_shown);
            picture = _picture;
            if (!changed && view == _view) return;
            if (changed)
            {
                _shown = draft.Copy();
                if (_set != null) { _set.SetActive(false); Object.Destroy(_set); }   // gone before the picture: Destroy only happens later
                _set = PlaceholderFactory.Group("Set", _root.transform, Vector3.zero).gameObject;
                Build(_set.transform, _shown);
                Mark(_set.transform);
            }
            _view = view;
            Render();
        }

        static partial void Drop()
        {
            if (_root != null) { _root.SetActive(false); Object.Destroy(_root); }
            if (_target != null) { _target.Release(); Object.Destroy(_target); }
            if (_picture != null) Object.Destroy(_picture);
            _root = null; _set = null; _camera = null; _sun = null; _target = null; _picture = null; _shown = null; _view = -1;
        }

        private static void Make()
        {
            _root = new GameObject("Brand stage");
            _root.transform.position = Home;
            _set = null;
            _target = new RenderTexture(Width, Height, 24);
            _target.antiAliasing = 4;
            _picture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            _picture.name = "Brand stage";
            _picture.wrapMode = TextureWrapMode.Clamp;

            GameObject eye = new GameObject("Stage camera");
            eye.transform.SetParent(_root.transform, false);
            _camera = eye.AddComponent<Camera>();
            _camera.enabled = false;
            _camera.orthographic = true;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = BrandArt.Rgb(0x9ECDE9);
            _camera.cullingMask = 1 << Layer;
            _camera.nearClipPlane = 0.5f;
            _camera.farClipPlane = 60f;
            _camera.targetTexture = _target;

            GameObject lamp = new GameObject("Stage light");
            lamp.transform.SetParent(_root.transform, false);
            lamp.transform.rotation = Quaternion.Euler(46f, 207f, 0f);   // from the front, a little to one side
            _sun = lamp.AddComponent<Light>();
            _sun.type = LightType.Directional;
            _sun.color = new Color(1f, 0.95f, 0.84f);
            _sun.shadows = LightShadows.Soft;
            _sun.shadowStrength = 0.55f;
            _sun.cullingMask = 1 << Layer;
            _sun.enabled = false;
            Mark(_root.transform);
        }

        private static void Mark(Transform t)
        {
            t.gameObject.layer = Layer;
            for (int i = 0; i < t.childCount; i++) Mark(t.GetChild(i));
        }

        /// <summary>One frame, in daylight whatever the hour: the scene's light and shade are put aside and brought back.</summary>
        private static void Render()
        {
            Quaternion turn = Quaternion.Euler(Tilt[_view], Turn[_view], 0f);
            _camera.transform.position = Home + LookAt[_view] - turn * Vector3.forward * 25f;
            _camera.transform.rotation = turn;
            _camera.orthographicSize = Half[_view];

            List<Light> others = new List<Light>();
            foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l != _sun && l.enabled) { l.enabled = false; others.Add(l); }
            var mode = RenderSettings.ambientMode;
            Color sky = RenderSettings.ambientSkyColor, side = RenderSettings.ambientEquatorColor, ground = RenderSettings.ambientGroundColor;
            bool fog = RenderSettings.fog;
            float reflection = RenderSettings.reflectionIntensity;
            Vector2 lit = ArtLibrary.Night;   // our lamps and screens, and the windows of the houses
            float night = BrandArt.Night;
            try
            {
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.62f, 0.66f, 0.74f);
                RenderSettings.ambientEquatorColor = new Color(0.56f, 0.55f, 0.58f);
                RenderSettings.ambientGroundColor = new Color(0.46f, 0.42f, 0.38f);
                RenderSettings.fog = false;
                RenderSettings.reflectionIntensity = 0f;
                ArtLibrary.SetNight(0f, 0f);
                _sun.intensity = QualitySettings.activeColorSpace == ColorSpace.Gamma ? 0.5f : 0.9f;
                _sun.enabled = true;
                _camera.Render();
                RenderTexture before = RenderTexture.active;
                RenderTexture.active = _target;
                _picture.ReadPixels(new Rect(0f, 0f, Width, Height), 0, 0);   // a plain picture: the window shows it as any other
                _picture.Apply();
                RenderTexture.active = before;
            }
            finally
            {
                _sun.enabled = false;
                ArtLibrary.SetNight(lit.x, lit.y);
                BrandArt.SetNight(night);
                RenderSettings.ambientMode = mode;
                RenderSettings.ambientSkyColor = sky;
                RenderSettings.ambientEquatorColor = side;
                RenderSettings.ambientGroundColor = ground;
                RenderSettings.fog = fog;
                RenderSettings.reflectionIntensity = reflection;
                for (int i = 0; i < others.Count; i++) others[i].enabled = true;
            }
        }

        // ------------------------------------------------------------------ the set

        private static Transform _t;

        private static void Box(float x, float y, float z, float sx, float sy, float sz, Color c) { PlaceholderFactory.Box("Stage box", _t, new Vector3(x, y, z), new Vector3(sx, sy, sz), c); }

        private static GameObject Model(string model, float x, float y, float z, float yaw, Vector3 scale, Color? tint = null)
        {
            return ArtLibrary.Spawn(model, _t, new Vector3(x, y, z), yaw, scale, tint == null ? null : "#" + ColorUtility.ToHtmlStringRGB(tint.Value));
        }

        private static void Build(Transform set, BrandState draft)
        {
            _t = set;
            Simulation sim = StyleView.Current;
            BrandState sign = draft.Shows(BrandCatalog.Sign) ? draft : null, awning = draft.Shows(BrandCatalog.Awning) ? draft : null,
                truck = draft.Shows(BrandCatalog.Truck) ? draft : null, cups = draft.Shows(BrandCatalog.Cups) ? draft : null;
            Color cream = BrandArt.Rgb(0xFBF0DA), pale = BrandArt.Rgb(0xFFF6E4), wood = BrandArt.Rgb(0xB97A47);
            // the front takes the main colour together with the awning, as in the approved picture
            Color trim = awning != null ? BrandArt.Main(draft) : BrandArt.Rgb(0xB4553F);

            // ground: grass, pavement, a strip of street
            PlaceholderFactory.TexBox("Grass", _t, new Vector3(0f, -0.1f, -13f), new Vector3(40f, 0.2f, 26f), "grass", Color.white, 8f);
            PlaceholderFactory.TexBox("Pavement", _t, new Vector3(0f, -0.08f, 2.3f), new Vector3(26f, 0.2f, 4.6f), "paving", Color.white, 2f);
            Box(0f, 0.01f, 4.68f, 26f, 0.16f, 0.16f, BrandArt.Rgb(0xD8D8D4));
            Box(0f, -0.09f, 7.7f, 26f, 0.16f, 6f, BrandArt.Rgb(0x5A6172));
            for (int i = -6; i <= 6; i++) Box(i * 2f, 0f, 6.2f, 1f, 0.01f, 0.12f, BrandArt.Rgb(0xEDEDED));
            Model("Own/Street/tree_a", -8.1f, 0f, -1.6f, 30f, Vector3.one);
            Model("Own/Street/tree_b", 7.6f, 0f, -1.8f, 140f, Vector3.one);

            // the shop front
            Box(2.7f, 1.85f, -1.5f, 5.4f, 3.7f, 3f, cream);
            Box(2.7f, 3.8f, -1.45f, 5.75f, 0.24f, 3.35f, trim);
            Box(2.7f, 0.4f, 0.02f, 5.46f, 0.8f, 0.08f, trim);
            Box(4.65f, 1.05f, 0.05f, 1.0f, 2.1f, 0.08f, trim);                              // door
            Box(4.65f, 1.55f, 0.1f, 0.7f, 0.7f, 0.04f, BrandArt.Rgb(0xBFE3F0));
            Box(4.3f, 1.0f, 0.12f, 0.09f, 0.09f, 0.06f, BrandArt.Rgb(0xE0AE4A));
            Box(2.2f, 1.55f, 0.03f, 3.3f, 1.25f, 0.06f, BrandArt.Rgb(0x6E4A34));             // serving window
            Box(2.2f, 0.93f, 0.16f, 3.5f, 0.09f, 0.34f, wood);
            for (int i = 0; i < 3; i++) Box(0.55f + i * 1.65f, 1.55f, 0.08f, 0.1f, 1.25f, 0.06f, pale);
            for (int i = 0; i < 2; i++)
            {
                float x = 1.2f + i * 1.7f;
                if (Model("Own/Building/window_box", x, 0.42f, 0.2f, 0f, new Vector3(1.6f, 1.2f, 1.2f)) == null) continue;
                for (int k = 0; k < 9; k++)
                    Model("Own/Building/blossom", x - 0.56f + k * 0.14f, 0.72f + (k % 2) * 0.04f, 0.2f + (k % 2 == 0 ? 0.05f : -0.03f), k * 40f, Vector3.one * 1.3f,
                        k % 3 == 0 ? pale : k % 3 == 1 ? BrandArt.Second(draft) : trim);
            }

            Color stripeA = awning != null ? BrandArt.Main(draft) : StyleLooks.Part(StyleView.Awning, 0);
            Color stripeB = awning != null ? BrandArt.Cream : StyleLooks.Part(StyleView.Awning, 1);
            Stripes("Own/Building/stand_awning_a", stripeA);
            Stripes("Own/Building/stand_awning_b", stripeB);

            if (sign != null) BrandProps.ShopSign(sign, _t, new Vector3(2.7f, 3.02f, 0.02f));
            else Model("Own/Building/sign_board", 2.7f, 2.68f, 0.06f, 0f, Vector3.one, BrandArt.Rgb(0x35544A));

            if (draft.Shows(BrandCatalog.MenuBoard))
            {
                List<string> names = new List<string>(), prices = new List<string>();
                BrandProps.Dishes(sim, names, prices);
                BrandArt.SpawnMenuBoard(draft, names, prices, _t, new Vector3(5.35f, 0f, 1.25f), 8f);
            }

            // the truck, parked at the kerb
            Color body, second;
            TruckSceneView.Paint(StyleView.Truck, sim == null || !sim.Truck.Owned || sim.Truck.IsNew, truck, out body, out second);
            BrandProps.Truck(truck, PlaceholderFactory.Group("Stage truck", _t, new Vector3(-3.95f, 0f, -0.2f)), body, second);

            // two of the crew and a guest
            CharacterLook helper = CharacterLook.Cook();
            helper.Skin = CharacterLook.Hex(0xF2C9A0); helper.Hair = CharacterLook.Hex(0x7A4A2B);
            Person("Stage cook", StyleLooks.DraftDress(CharacterLook.Cook(), StyleCrews.Cook, draft), new Vector3(1.95f, 0f, 1.55f), 8f, "Idle_A");
            Person("Stage helper", StyleLooks.DraftDress(helper, StyleCrews.Counter, draft), new Vector3(3.05f, 0f, 1.45f), -10f, "Idle_A");
            Person("Stage guest", CharacterLook.ForGuest(3, BrandArt.Rgb(0x9EDB8A)), new Vector3(4.2f, 0f, 2.35f), -100f, "Idle_B");

            // the table with a drink and a take-away bag
            PlaceholderFactory.Cylinder("Table top", _t, new Vector3(-0.75f, 0.76f, 2.1f), 0.56f, 0.07f, wood);
            PlaceholderFactory.Cylinder("Table leg", _t, new Vector3(-0.75f, 0.38f, 2.1f), 0.05f, 0.76f, BrandArt.Ink);
            PlaceholderFactory.Cylinder("Table foot", _t, new Vector3(-0.75f, 0.03f, 2.1f), 0.28f, 0.05f, BrandArt.Ink);
            if (cups != null)
            {
                BrandArt.SpawnCup(cups, _t, new Vector3(-0.5f, 0.795f, 2.22f), 0.5f, 8f);
                BrandArt.SpawnBag(cups, _t, new Vector3(-1.0f, 0.795f, 2.0f), 0.58f, 14f);
            }
            else
            {
                DishArt.Spawn(Catalog.Soda, _t, new Vector3(-0.5f, 0.795f, 2.22f), 0f, 1.4f);
                Model("Own/Props/paper_bag", -1.0f, 1.02f, 2.0f, 14f, Vector3.one * 1.8f);
            }
        }

        /// <summary>One half of the stand's awning, made shallow and hung over the shop front.</summary>
        private static void Stripes(string model, Color colour)
        {
            GameObject go = Model(model, 2.55f, 0.02f, 0.29f, 0f, new Vector3(1.04f, 1f, 0.27f));
            if (go == null) return;
            Material m = ArtLibrary.OwnPaint(colour);
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = m;
        }

        private static void Person(string name, CharacterLook look, Vector3 at, float yaw, string clip)
        {
            CharacterRig rig = CharacterRig.Create(name, _t, look);
            rig.transform.localPosition = at;
            rig.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            rig.Still(clip);   // standing from the first picture on, not arms out
        }
    }
}
