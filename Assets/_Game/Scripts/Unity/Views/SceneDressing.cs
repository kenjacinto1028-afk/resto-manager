using System.Collections.Generic;
using UnityEngine;
using Newtonsoft.Json.Linq;

namespace Cafe.Unity
{
    /// <summary>
    /// Builds the whole static scene (street, buildings, stand, tables, props) from Art/scene_dressing.json.
    /// Each entry is a KayKit model or a plain box. Entries with a "when" tag (roof, sign, fryer, nofryer,
    /// lemonade, table2, specials, rival) are only shown while that flag is on: the views call
    /// <see cref="SetFlag"/> every frame from the game state. Entries with a "layer" (roof, wall, city) can also be hidden
    /// by the view switches in <see cref="ViewToggles"/> (step 4.7c); a layer only ever hides further. Edit the layout with tools/ScenePreview.
    /// </summary>
    public sealed class SceneDressing : MonoBehaviour
    {
        private sealed class Item
        {
            public GameObject Root;
            public string[] When;     // null = always shown
            public string Layer;      // step 4.7c: "roof", "wall", "city" or null
            public Vector3 Pos;
            public bool Big;          // a large floor or ground box: never hidden by a hide rectangle
            public bool Hidden;
            public JObject Src;       // step 9.3: its row, to put a city's own tree or ground there
        }

        // step 4.7b: the stripes of the stand's roof, painted by the awning you chose
        private readonly List<Renderer> _stripeA = new List<Renderer>(), _stripeB = new List<Renderer>();

        private Vector4[] _hideRects;   // step 3.2: (x0, z0, x1, z1) areas whose small items are hidden (the stand while you work in a restaurant)

        private readonly List<Item> _items = new List<Item>();
        private readonly Dictionary<string, bool> _flags = new Dictionary<string, bool>();
        private readonly List<Vector3> _lampHeads = new List<Vector3>();
        private bool _dirty = true;
        // step 4.7c: which layers are shown now
        private bool _roofShown = true, _wallsShown = true, _cityShown = true;
        private Camera _cam;

        /// <summary>True once <see cref="Build"/> worked.</summary>
        public bool Loaded { get; private set; }

        /// <summary>Where the light of each street lamp should be (just under the lamp at the end of its arm).</summary>
        public IReadOnlyList<Vector3> StreetlightHeads { get { return _lampHeads; } }

        /// <summary>
        /// Reads the JSON and builds everything. Returns false (and builds nothing) if the file is missing or
        /// most models could not be loaded, so the caller can use the placeholder boxes instead.
        /// </summary>
        public bool Build()
        {
            if (Loaded) return true;
            string text = ArtLibrary.DressingText();
            if (string.IsNullOrEmpty(text)) return false;

            JArray items;
            try
            {
                JObject root = JObject.Parse(text);
                items = root["items"] as JArray;
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("SceneDressing: scene_dressing.json is not valid JSON: " + ex.Message);
                return false;
            }
            if (items == null) return false;

            int models = 0, modelsOk = 0;
            for (int i = 0; i < items.Count; i++)
            {
                JObject it = items[i] as JObject;
                if (it == null) continue;
                try { BuildItem(it, i, ref models, ref modelsOk); }
                catch (System.Exception ex) { Debug.LogWarning("SceneDressing: skipped item " + i + " (" + ex.Message + ")"); }
            }
            FinishBuild(models, modelsOk);
            return Loaded;
        }

        private void BuildItem(JObject it, int i, ref int models, ref int modelsOk)
        {
            {
                string model = (string)it["model"];
                string prim = (string)it["prim"];
                // the street traffic is driven by TrafficView, so the parked cars of the preview are skipped
                if (model != null && model.StartsWith("City/car_")) return;

                Vector3 pos = ReadVector(it["pos"], Vector3.zero);
                GameObject holder = new GameObject("Item " + i + " " + (model ?? prim));
                holder.transform.SetParent(transform, false);

                if (model != null)
                {
                    models++;
                    float yaw = it["yaw"] != null ? (float)it["yaw"] : 0f;
                    Vector3 scale = ReadScale(it["scale"]);
                    string tint = (string)it["tint"];
                    GameObject go = ArtLibrary.Spawn(model, holder.transform, pos, yaw, scale, tint);
                    if (go != null) modelsOk++;
                    if (go != null && model == "Own/Building/stand_awning_a" && tint == null) _stripeA.AddRange(go.GetComponentsInChildren<Renderer>());   // step 6.2
                    if (go != null && model == "Own/Building/stand_awning_b" && tint == null) _stripeB.AddRange(go.GetComponentsInChildren<Renderer>());
                    if (go != null && model == "City/streetlight")   // the lamp hangs at the end of its arm, with a glowing glass under it
                    {
                        Vector3 head = pos + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0.74f, 4.03f, 0f);
                        ArtLibrary.Spawn("Own/Street/lamp_glass", holder.transform, head, yaw, Vector3.one);
                        _lampHeads.Add(head - Vector3.up * 0.25f);
                    }
                }
                else if (prim == "box" || prim == "cyl")
                {
                    BuildPrim(it, holder.transform, pos, prim);
                }

                Item item = new Item();
                item.Root = holder;
                item.Pos = pos;
                if (prim == "box") { Vector3 sz = ReadVector(it["size"], Vector3.one); item.Big = sz.x >= 6f || sz.z >= 6f; }
                string when = (string)it["when"];
                if (!string.IsNullOrEmpty(when)) item.When = when.Split('|');
                item.Layer = (string)it["layer"];
                item.Src = it;
                _items.Add(item);
            }
        }

        private void FinishBuild(int models, int modelsOk)
        {
            if (models == 0 || modelsOk * 2 < models)
            {
                Debug.LogWarning("SceneDressing: only " + modelsOk + " of " + models + " models loaded; using the placeholder scene instead.");
                for (int i = 0; i < _items.Count; i++) Object.Destroy(_items[i].Root);
                _items.Clear();
                _stripeA.Clear();
                _stripeB.Clear();
                _lampHeads.Clear();
                return;
            }
            Loaded = true;
            _dirty = true;
            Refresh();
        }

        /// <summary>Step 4.7b: paint the roof stripes. Materials are swapped, never changed, so other things that share them keep their colour.</summary>
        public void SetAwning(Color a, Color b)
        {
            Material ma = ArtLibrary.OwnPaint(a), mb = ArtLibrary.OwnPaint(b);
            for (int i = 0; i < _stripeA.Count; i++) if (_stripeA[i] != null) _stripeA[i].sharedMaterial = ma;
            for (int i = 0; i < _stripeB.Count; i++) if (_stripeB[i] != null) _stripeB[i].sharedMaterial = mb;
        }

        // ------------------------------------------------------------------ step 9.3: the look of a city

        /// <summary>What a city changes on the street: its trees, its ground, a wash over the houses behind, one big thing and one small thing.</summary>
        private sealed class CityLook { public string Tree, GroundTex, Ground, Houses, Big, Bit; }

        private static readonly Dictionary<string, CityLook> CityLooks = new Dictionary<string, CityLook>
        {
            { "portsol", new CityLook { Tree = "Own/Street/tree_palm", GroundTex = "plaster", Ground = "#F2DDAE", Houses = "#FFF0D2", Big = "Own/Street/city_portsol", Bit = "Own/Street/bit_portsol" } },
            { "kirabashi", new CityLook { Tree = "Own/Street/tree_blossom", GroundTex = "paving", Ground = "#B9B4D2", Houses = "#CDBBFF", Big = "Own/Street/city_kirabashi", Bit = "Own/Street/bit_kirabashi" } },
            { "alpenhof", new CityLook { Tree = "Own/Street/pine_snow", GroundTex = "plaster", Ground = "#F1F7FB", Houses = "#E8F1F8", Big = "Own/Street/city_alpenhof", Bit = "Own/Street/bit_alpenhof" } },
            { "bellacosta", new CityLook { Tree = "Own/Street/tree_cypress", GroundTex = "plaster", Ground = "#E3CB93", Houses = "#FFD9B8", Big = "Own/Street/city_bellacosta", Bit = "Own/Street/bit_bellacosta" } },
            { "rivermouth", new CityLook { Ground = "#A9BFAE", Houses = "#C6CED6", Big = "Own/Street/city_rivermouth", Bit = "Own/Street/bit_rivermouth" } }
        };

        private string _city = "";
        private readonly List<Item> _cityItems = new List<Item>();

        /// <summary>Dress the street for a city ("home" = as it is in scene_dressing.json).</summary>
        public void SetCity(string city)
        {
            if (!Loaded || city == _city) return;
            bool first = _city == "";
            _city = city;
            CityLook look;
            CityLooks.TryGetValue(city, out look);
            if (first && look == null) return;
            for (int i = 0; i < _cityItems.Count; i++) { Destroy(_cityItems[i].Root); _items.Remove(_cityItems[i]); }
            _cityItems.Clear();
            for (int i = 0; i < _items.Count; i++) Redress(_items[i], look);
            if (look != null)
            {
                AddCityItem(look.Big, new Vector3(15.2f, 0f, -5.2f), 0f);
                AddCityItem(look.Big, new Vector3(-13.4f, 0f, -5.2f), 0f);
                AddCityItem(look.Bit, new Vector3(13.9f, 0f, -1.2f), 0f);
                AddCityItem(look.Bit, new Vector3(-12.4f, 0f, 0.4f), 0f);
            }
            _dirty = true;
        }

        private static void Redress(Item it, CityLook look)
        {
            string model = (string)it.Src["model"];
            bool ground = (string)it.Src["tex"] == "grass", tree = model != null && model.StartsWith("Own/Street/tree_"), house = model != null && model.StartsWith("City/building_");
            if (!ground && !tree && !house) return;
            Transform t = it.Root.transform;
            for (int k = t.childCount - 1; k >= 0; k--) { t.GetChild(k).gameObject.SetActive(false); Destroy(t.GetChild(k).gameObject); }
            if (ground)
            {
                JObject row = (JObject)it.Src.DeepClone();
                if (look != null) { row["color"] = look.Ground; if (look.GroundTex != null) row["tex"] = look.GroundTex; }
                BuildPrim(row, t, it.Pos, "box");
                return;
            }
            float yaw = it.Src["yaw"] != null ? (float)it.Src["yaw"] : 0f;
            ArtLibrary.Spawn(tree && look != null && look.Tree != null ? look.Tree : model, t, it.Pos, yaw, ReadScale(it.Src["scale"]), house && look != null ? look.Houses : (string)it.Src["tint"]);
        }

        private void AddCityItem(string model, Vector3 pos, float yaw)
        {
            GameObject holder = new GameObject("City " + model);
            holder.transform.SetParent(transform, false);
            ArtLibrary.Spawn(model, holder.transform, pos, yaw, Vector3.one);
            Item it = new Item { Root = holder, Pos = pos, Src = new JObject() };
            _items.Add(it);
            _cityItems.Add(it);
        }

        private static void BuildPrim(JObject it, Transform parent, Vector3 pos, string prim)
        {
            Vector3 size = ReadVector(it["size"], Vector3.one);
            Color colour = ArtLibrary.ParseHex((string)it["color"], Color.gray);
            bool shadow = it["shadow"] == null || (bool)it["shadow"];
            // "pos" of a prim is its BOTTOM centre, the box itself is centred
            GameObject go;
            string tex = (string)it["tex"];   // step 6.2: a repeating picture from Art/Own/Textures; "metres" = how much ground one picture covers
            if (prim == "box" && tex != null)
            {
                go = PlaceholderFactory.TexBox("Ground", parent, pos + new Vector3(0f, size.y * 0.5f, 0f), size, tex, colour, it["metres"] != null ? (float)it["metres"] : 2f);
            }
            else if (prim == "box")
            {
                go = PlaceholderFactory.Box("Box", parent, pos + new Vector3(0f, size.y * 0.5f, 0f), size, colour);
            }
            else
            {
                // cylinder: size = (radius, height, unused)
                go = PlaceholderFactory.Cylinder("Cylinder", parent, pos + new Vector3(0f, size.y * 0.5f, 0f), size.x, size.y, colour);
            }
            Renderer r = go.GetComponent<Renderer>();
            if (r != null)
            {
                r.receiveShadows = true;
                if (!shadow) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        private static Vector3 ReadVector(JToken t, Vector3 fallback)
        {
            JArray a = t as JArray;
            if (a == null || a.Count < 3) return fallback;
            return new Vector3((float)a[0], (float)a[1], (float)a[2]);
        }

        private static Vector3 ReadScale(JToken t)
        {
            if (t == null) return Vector3.one;
            JArray a = t as JArray;
            if (a != null) return ReadVector(a, Vector3.one);
            float s = (float)t;
            return new Vector3(s, s, s);
        }

        /// <summary>Turn a "when" flag on or off (cheap: nothing happens if it did not change).</summary>
        public void SetFlag(string flag, bool on)
        {
            bool old;
            if (_flags.TryGetValue(flag, out old) && old == on) return;
            _flags[flag] = on;
            _dirty = true;
        }

        /// <summary>Hide every small item whose spot is inside one of these rectangles (x0, z0, x1, z1). Null shows everything again.</summary>
        public void SetHideRects(Vector4[] rects)
        {
            bool had = _hideRects != null, has = rects != null;
            if (!had && !has) return;
            _hideRects = rects;
            _dirty = true;
        }

        private bool IsHidden(Item it)
        {
            if (_hideRects == null || it.Big) return false;
            for (int i = 0; i < _hideRects.Length; i++)
            {
                Vector4 r = _hideRects[i];
                if (it.Pos.x >= r.x && it.Pos.x <= r.z && it.Pos.z >= r.y && it.Pos.z <= r.w) return true;
            }
            return false;
        }

        private bool FlagOn(string flag)
        {
            bool v;
            return _flags.TryGetValue(flag, out v) && v;
        }

        private bool LayerShown(string layer)
        {
            if (layer == "roof") return _roofShown;
            if (layer == "wall") return _wallsShown;
            if (layer == "city") return _cityShown;
            return true;
        }

        private void LateUpdate()
        {
            // step 4.7c, 6.15: the row behind your place goes while the camera is behind or in it, looking toward +z
            if (_cam == null) _cam = Camera.main;
            bool roof = ViewToggles.RoofOn, walls = ViewToggles.WallsOn;
            bool city = _cam == null || _cam.transform.position.z >= -7f || _cam.transform.forward.z <= 0.1f;
            if (roof != _roofShown || walls != _wallsShown || city != _cityShown)
            {
                _roofShown = roof;
                _wallsShown = walls;
                _cityShown = city;
                _dirty = true;
            }
            Refresh();
        }

        private void Refresh()
        {
            if (!_dirty) return;
            _dirty = false;
            for (int i = 0; i < _items.Count; i++)
            {
                Item it = _items[i];
                bool show = it.When == null;
                if (it.When != null) for (int k = 0; k < it.When.Length; k++) if (FlagOn(it.When[k])) { show = true; break; }
                if (show && (IsHidden(it) || !LayerShown(it.Layer))) show = false;
                if (it.Root.activeSelf != show) it.Root.SetActive(show);
            }
        }
    }
}
