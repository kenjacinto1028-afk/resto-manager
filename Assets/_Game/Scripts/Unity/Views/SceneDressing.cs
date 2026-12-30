using System.Collections.Generic;
using UnityEngine;
using Newtonsoft.Json.Linq;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// Builds the whole static scene (street, buildings, stand, tables, props) from Art/scene_dressing.json.
    /// Each entry is a KayKit model or a plain box. Entries with a "when" tag (roof, sign, fryer, nofryer,
    /// lemonade, table2, specials, rival) are only shown while that flag is on: the views call
    /// <see cref="SetFlag"/> every frame from the game state. Entries with a "layer" (roof, wall, city) can also be hidden
    /// by the view switches in <see cref="ViewToggles"/> (step 4.7c); a layer only ever hides further. Step 12.7: around it stands the town of <see cref="TownAround"/>. Edit the layout with tools/ScenePreview.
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
            public bool Festoon, Replaced;   // the bulbs between the lamps, and whether a holiday string hangs there instead
            public JObject Src;       // step 9.3: its row, to put a city's own tree or ground there
            public string Dressed;    // step 12.2: what stands there now
            public Transform Sway;    // step 12.6: a tree or bush that moves in the wind
            public bool Sways;
            public float Yaw;
            public float Bob;         // step 12.7: a boat on the water
            public bool Shown = true;
            public float Up = 1f;     // step 12.7: 0 = sunk in the ground, 1 = stands; a row of houses or gardens rises and sinks when the camera goes round
        }

        // step 4.7b: the stripes of the stand's roof, painted by the awning you chose
        private readonly List<Renderer> _stripeA = new List<Renderer>(), _stripeB = new List<Renderer>();

        private Vector4[] _hideRects;   // step 3.2: (x0, z0, x1, z1) areas whose small items are hidden (the stand while you work in a restaurant)

        private readonly List<Item> _items = new List<Item>();
        private readonly Dictionary<string, bool> _flags = new Dictionary<string, bool>();
        private readonly List<Vector3> _lampHeads = new List<Vector3>();
        private bool _dirty = true;
        // step 4.7c: which layers are shown now
        private bool _roofShown = true, _wallsShown = true, _cityShown = true, _southShown = true, _low;
        private bool _rising, _placed;   // step 12.7: rows are on their way up or down; false until the first picture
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
                Transform sway = null;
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
                    if (go != null && (model.StartsWith("Own/Street/tree_") || model.StartsWith("Own/Street/bush_"))) sway = go.transform;
                    if (go != null && model == "Own/Furniture/bench") ArtLibrary.Outdoors(go);
                    if (go != null && model == "Own/Building/stand_awning_a" && tint == null) _stripeA.AddRange(go.GetComponentsInChildren<Renderer>());   // step 6.2
                    if (go != null && model == "Own/Building/stand_awning_b" && tint == null) _stripeB.AddRange(go.GetComponentsInChildren<Renderer>());
                    if (go != null && model == "City/streetlight")   // the lamp hangs at the end of its arm, with a glowing glass under it
                    {
                        Vector3 head = pos + Quaternion.Euler(0f, yaw, 0f) * LampArm;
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
                item.Sway = sway;
                item.Sways = sway != null;
                item.Yaw = it["yaw"] != null ? (float)it["yaw"] : 0f;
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
            Material ma = ArtLibrary.AwningPaint(a), mb = ArtLibrary.AwningPaint(b);
            for (int i = 0; i < _stripeA.Count; i++) if (_stripeA[i] != null) _stripeA[i].sharedMaterial = ma;
            for (int i = 0; i < _stripeB.Count; i++) if (_stripeB[i] != null) _stripeB[i].sharedMaterial = mb;
        }

        // ------------------------------------------------------------------ step 9.3: the look of a city

        private string _city;
        private readonly List<Item> _cityItems = new List<Item>();

        /// <summary>Dress the street for a city ("home" = as it is in scene_dressing.json, with the stalls and flower beds of <see cref="StreetLife"/>).</summary>
        public void SetCity(string city)
        {
            if (!Loaded || city == _city) return;
            _city = city;
            StreetLife.Look look = StreetLife.For(city);
            for (int i = 0; i < _cityItems.Count; i++) { Destroy(_cityItems[i].Root); _items.Remove(_cityItems[i]); }
            _cityItems.Clear();
            int house = 0;
            for (int i = 0; i < _items.Count; i++) Redress(_items[i], look, ref house);
            for (int i = 0; i < look.Things.Length; i++) AddCityItem(look.Things[i]);
            BuildTown(city, look);
            _decorKey = -1;   // the decorations are put up again round the new things
            _dirty = true;
            _placed = false;
        }

        private void Redress(Item it, StreetLife.Look look, ref int houses)
        {
            string model = (string)it.Src["model"], tex = (string)it.Src["tex"];
            bool house = model != null && model.StartsWith("City/building_"), lamp = model == "City/streetlight";
            string swap = model != null && model.StartsWith("Own/Street/tree_") ? look.Tree : lamp ? look.Lamp : house && look.Houses != null ? look.Houses[houses++ % look.Houses.Length] : null;
            string colour = tex == "grass" ? look.Ground : tex == "paving" ? look.Paving : tex == "patio" ? look.Patio : null;
            string want = (swap ?? model) + "|" + colour + "|" + (tex == "grass" ? look.GroundTex : null) + "|" + (lamp ? ColorUtility.ToHtmlStringRGB(look.LampLight) : null);
            if (it.Dressed == want || it.Dressed == null && swap == null && colour == null && !lamp && !house) return;
            it.Dressed = want;
            Transform t = it.Root.transform;
            for (int k = t.childCount - 1; k >= 0; k--) { t.GetChild(k).gameObject.SetActive(false); Destroy(t.GetChild(k).gameObject); }
            if (tex != null)
            {
                JObject row = (JObject)it.Src.DeepClone();
                if (colour != null) row["color"] = colour;
                if (tex == "grass" && look.GroundTex != null) { row["tex"] = look.GroundTex; row["ground"] = "grass"; }   // still the lawn, for the seasons
                BuildPrim(row, t, it.Pos, "box");
                return;
            }
            float yaw = it.Src["yaw"] != null ? (float)it.Src["yaw"] : 0f;
            GameObject go = ArtLibrary.Spawn(swap ?? model, t, it.Pos, yaw, ReadScale(it.Src["scale"]), (string)it.Src["tint"]);
            if (go != null && model == "Own/Furniture/bench") ArtLibrary.Outdoors(go);
            it.Sway = go != null && it.Sways ? go.transform : null;
            if (lamp)
            {
                Vector3 head = it.Pos + Quaternion.Euler(0f, yaw, 0f) * LampArm;
                if (swap == null) ArtLibrary.Spawn("Own/Street/lamp_glass", t, head, yaw, Vector3.one);   // a city's own lamp has its glass in the model
                LightPool.Add(t, new Vector3(head.x, PoolHeight, head.z), 9.5f, 8.5f, look.LampLight * 0.42f, LightPool.Kind.Lamp);
            }
            if (house)   // the light of its windows and shops falls on the pavement and the lawn in front
                LightPool.Add(t, it.Pos + new Vector3(0f, PoolHeight, 5.3f), 11f, 7.5f, new Color(0.40f, 0.25f, 0.11f), LightPool.Kind.Window);
        }

        private static readonly Vector3 LampArm = new Vector3(0.74f, 4.03f, 0f);   // from the foot of a lamp to its glass
        private const float PoolHeight = 0.17f;   // just above the kerbs and the pavement of the houses

        private void AddCityItem(StreetLife.Thing thing)
        {
            Vector3 pos = new Vector3(thing.X, 0f, thing.Z);
            GameObject holder = new GameObject("Street " + thing.Model);
            holder.transform.SetParent(transform, false);
            ArtLibrary.Spawn(thing.Model, holder.transform, pos, thing.Yaw, Vector3.one, thing.Tint);
            if (thing.Model.Contains("/stall_") || thing.Model.Contains("/life_") || thing.Model.Contains("/news_"))
                LightPool.Add(holder.transform, pos + new Vector3(0f, 0.06f, 0f) + Quaternion.Euler(0f, thing.Yaw, 0f) * new Vector3(0f, 0f, 0.7f), 4.6f, 4.2f, new Color(0.42f, 0.27f, 0.12f), LightPool.Kind.Lamp);
            Item it = new Item { Root = holder, Pos = pos, Src = new JObject(), Festoon = thing.Model.EndsWith("/festoon") };
            _items.Add(it);
            _cityItems.Add(it);
        }

        // ------------------------------------------------------------------ step 14.0: the landmark, on your side of the home street

        private const float LandmarkX = 27f, LandmarkZ = -9.5f;
        private static readonly Vector4 LandmarkPlot = new Vector4(19f, -15f, 35.5f, -1f);   // what stands here makes room
        private static readonly Vector4 SalePlot = new Vector4(23.5f, -5f, 30.5f, -1.5f);   // the same for the board: no tree in front of it
        private readonly List<Item> _landmark = new List<Item>();
        private int _landmarkKey = -1;
        private Vector4? _plot;   // the ground the landmark needs now

        /// <summary>Stages finished, one being built, and whether the plot is on offer. Nothing shows outside the home town.</summary>
        public void SetLandmark(int stage, bool building, bool forSale)
        {
            if (!Loaded) return;
            bool home = _city == null || _city == Balance.World.Home;
            bool sale = home && forSale && stage == 0 && !building;
            int key = !home ? 0 : stage * 4 + (building ? 2 : 0) + (sale ? 1 : 0);
            if (key == _landmarkKey) return;
            _landmarkKey = key;
            for (int i = 0; i < _landmark.Count; i++) { Destroy(_landmark[i].Root); _items.Remove(_landmark[i]); }
            _landmark.Clear();
            _plot = sale ? SalePlot : home && (stage > 0 || building) ? LandmarkPlot : (Vector4?)null;
            if (home)
            {
                for (int i = 1; i <= stage; i++) AddLandmark("landmark_" + i, LandmarkX, LandmarkZ);
                if (building) AddLandmark("landmark_scaffold", LandmarkX, LandmarkZ);
                if (sale) AddLandmark("landmark_sale", LandmarkX, -3.4f);
            }
            _dirty = true;
        }

        private void AddLandmark(string model, float x, float z)
        {
            Vector3 pos = new Vector3(x, 0f, z);
            GameObject holder = Holder("Landmark " + model);
            if (ArtLibrary.Spawn("Own/Street/" + model, holder.transform, pos, 0f, model == "landmark_sale" ? Vector3.one * 1.7f : Vector3.one) == null) { Destroy(holder); return; }
            if (model == "landmark_1") LightPool.Add(holder.transform, pos + new Vector3(0f, PoolHeight, 6f), 16f, 9f, new Color(0.46f, 0.30f, 0.12f), LightPool.Kind.Window);
            Item it = new Item { Root = holder, Pos = pos, Src = new JObject(), Layer = TownAround.Side.North };
            _items.Add(it);
            _landmark.Add(it);
        }

        // fireworks over the golden roof on a gala night: three bursts of glowing balls, out and falling, again and again
        private const int Bursts = 3, Sparks = 16;
        private GameObject _fireworks;

        public void SetFireworks(bool on)
        {
            if (!Loaded) return;
            on &= _city == null || _city == Balance.World.Home;
            if (on && _fireworks == null)
            {
                _fireworks = Holder("Fireworks");
                string[] colours = { "#FFD25E", "#FF7A8A", "#7FD8DC" };
                for (int b = 0; b < Bursts; b++)
                {
                    Color colour = ArtLibrary.ParseHex(colours[b], Color.white);
                    Material glow = PlaceholderFactory.MakeUniqueMaterial(colour);   // its own: the shared one also paints other things
                    glow.EnableKeyword("_EMISSION");
                    if (glow.HasProperty("_EmissionColor")) glow.SetColor("_EmissionColor", colour);
                    for (int k = 0; k < Sparks; k++)
                    {
                        GameObject go = PlaceholderFactory.Box("Spark", _fireworks.transform, Vector3.zero, Vector3.one * 0.22f, colour);
                        Renderer r = go.GetComponent<Renderer>();
                        if (r != null) { r.sharedMaterial = glow; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; }
                    }
                }
            }
            if (_fireworks != null && _fireworks.activeSelf != on) _fireworks.SetActive(on);
        }

        private void Burst()
        {
            if (_fireworks == null || !_fireworks.activeSelf) return;
            for (int i = 0; i < _fireworks.transform.childCount; i++)
            {
                int b = i / Sparks, k = i % Sparks;
                float t = Mathf.Repeat(Time.unscaledTime * 0.55f + b / (float)Bursts, 1f);
                float around = k * Mathf.PI * 2f / Sparks, reach = (k % 2 == 0 ? 3.4f : 2.2f) * Mathf.Sqrt(t);
                Vector3 middle = new Vector3(LandmarkX + (b - 1) * 6f, 17f + (b % 2) * 2f, LandmarkZ);
                Transform s = _fireworks.transform.GetChild(i);
                s.localPosition = middle + new Vector3(Mathf.Cos(around) * reach, Mathf.Sin(around) * reach - 2.2f * t * t, 0f);
                s.localScale = Vector3.one * (0.3f * (1f - t * t));
            }
        }

        // ------------------------------------------------------------------ holiday and season decorations (data in HolidayDecor)

        private int _decorKey = -1;
        private readonly List<Item> _decorItems = new List<Item>();

        /// <summary>Puts up what belongs to today: the holiday's strings, lamp things and lawn pieces, leaf piles or snowmen. Call after <see cref="SetCity"/>; cheap when nothing changed.</summary>
        public void SetDecor(Simulation sim)
        {
            if (!Loaded) return;
            EventDef holiday = Calendar.HolidayDecorOn(sim.Day);
            bool snowmen = sim.Season == Season.Winter && SeasonLook.Snow > 0.6f;
            int key = (holiday == null ? 0 : holiday.HolidayDay) * 8 + (int)sim.Season * 2 + (snowmen ? 1 : 0);
            if (key == _decorKey) return;
            _decorKey = key;
            for (int i = 0; i < _decorItems.Count; i++) { Destroy(_decorItems[i].Root); _items.Remove(_decorItems[i]); }
            _decorItems.Clear();

            HolidayDecor.Set set = holiday == null ? null : HolidayDecor.For(holiday.Id);
            bool hang = set != null && ArtLibrary.Exists(set.String);
            for (int i = 0; i < _cityItems.Count; i++) if (_cityItems[i].Festoon) { _cityItems[i].Replaced = hang; if (hang) AddDecor(set.String, _cityItems[i].Pos, 0f); }
            if (set != null)
            {
                int count = _items.Count;
                for (int i = 0; i < count; i++)
                {
                    Item lamp = _items[i];
                    if ((string)lamp.Src["model"] == "City/streetlight" && Mathf.Abs(lamp.Pos.x) <= HolidayDecor.LampReach) AddDecor(set.Lamp, lamp.Pos, lamp.Yaw);
                }
                foreach (StreetLife.Thing t in set.Pieces) AddPiece(t);
            }
            foreach (StreetLife.Thing t in HolidayDecor.SeasonPieces(sim.Season, sim.CityHere, snowmen)) AddPiece(t);
            _dirty = true;
        }

        private void AddPiece(StreetLife.Thing t)
        {
            Vector3 pos = new Vector3(t.X, 0f, t.Z);
            Item it = AddDecor(t.Model, pos, t.Yaw);
            if (it != null && HolidayDecor.Glows(t.Model))
                LightPool.Add(it.Root.transform, pos + new Vector3(0f, 0.06f, 0f), 3.6f, 3.6f, new Color(0.40f, 0.26f, 0.12f), LightPool.Kind.Lamp);
        }

        private Item AddDecor(string model, Vector3 pos, float yaw)
        {
            GameObject holder = Holder("Decor " + model);
            if (ArtLibrary.Spawn(model, holder.transform, pos, yaw, Vector3.one) == null) { Destroy(holder); return null; }
            Item it = new Item { Root = holder, Pos = pos, Src = new JObject(), Yaw = yaw };
            _items.Add(it);
            _decorItems.Add(it);
            return it;
        }

        // ------------------------------------------------------------------ step 12.7: the town around the street

        private void BuildTown(string city, StreetLife.Look look)
        {
            List<TownAround.Strip> strips = TownAround.Strips(city);
            for (int i = 0; i < strips.Count; i++)
            {
                TownAround.Strip s = strips[i];
                JObject row = new JObject { ["size"] = new JArray(TownAround.Width, s.Top, s.Depth), ["color"] = s.Colour ?? look.Paving ?? "#ffffff", ["shadow"] = false };
                if (s.Tex != null) { row["tex"] = s.Tex; row["metres"] = 2f; }
                GameObject holder = Holder("Town strip");
                BuildPrim(row, holder.transform, new Vector3(0f, 0f, s.Z), "box");
                Keep(new Item { Root = holder, Pos = new Vector3(0f, 0f, s.Z), Src = row, Big = true });
            }
            List<TownAround.Piece> town = TownAround.For(city);
            for (int i = 0; i < town.Count; i++)
            {
                TownAround.Piece p = town[i];
                Vector3 pos = new Vector3(p.X, p.Bob > 0f ? 0.03f : 0f, p.Z);
                GameObject holder = Holder("Town " + p.Model);
                GameObject go = ArtLibrary.Spawn(p.Model, holder.transform, pos, p.Yaw, Vector3.one);
                // shadows cost a second drawing of everything: only what stands close to the street has one
                if (go != null && (Mathf.Abs(p.X) > 46f || p.Z < -20f || p.Z > 36f))
                {
                    Renderer[] rs = go.GetComponentsInChildren<Renderer>();
                    for (int k = 0; k < rs.Length; k++) rs[k].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                if (p.Glow.x == 2f) LightPool.Add(holder.transform, pos + new Vector3(0f, 0.07f, 0f), 9.5f, 9.5f, look.LampLight * 0.28f, LightPool.Kind.Lamp);
                else if (p.Glow.x > 0f) LightPool.Add(holder.transform, pos + new Vector3(0f, PoolHeight, 5.3f * p.Glow.y), 11f, 7.5f, new Color(0.40f, 0.25f, 0.11f), LightPool.Kind.Window);
                bool tree = p.Model.StartsWith("Own/Street/tree_") || p.Model.StartsWith("Own/Street/bush_");
                Keep(new Item { Root = holder, Pos = pos, Src = new JObject(), Layer = p.Layer, Yaw = p.Yaw, Bob = p.Bob, Sway = go != null && (tree || p.Bob > 0f) ? go.transform : null });
            }
        }

        private GameObject Holder(string name)
        {
            GameObject holder = new GameObject(name);
            holder.transform.SetParent(transform, false);
            return holder;
        }

        private void Keep(Item it) { _items.Add(it); _cityItems.Add(it); }

        // ------------------------------------------------------------------ step 12.6: trees and bushes move in the wind

        /// <summary>How hard it blows: 1 on a normal day, more in the rain. Set by <see cref="RestaurantView"/>.</summary>
        public float Wind = 1f;

        private void Update()
        {
            Burst();
            float t = Time.time;
            for (int i = 0; i < _items.Count; i++)
            {
                Item it = _items[i];
                if (it.Sway == null || !it.Root.activeSelf) continue;
                if (it.Bob > 0f)   // a boat rocks and rises on the water
                {
                    float w = t * 1.1f + it.Pos.x * 0.7f + it.Pos.z;
                    it.Sway.localPosition = it.Pos + new Vector3(0f, 0.05f * it.Bob * Mathf.Sin(w), 0f);
                    it.Sway.localRotation = Quaternion.Euler(1.5f * it.Bob * Mathf.Sin(w * 0.8f), it.Yaw + 2f * it.Bob * Mathf.Sin(w * 0.3f), 2.5f * it.Bob * Mathf.Sin(w * 0.9f + 1f));
                    continue;
                }
                float at = it.Pos.x * 0.35f + it.Pos.z * 0.2f, gust = 0.6f + 0.4f * Mathf.Sin(t * 0.37f - at);   // a gust runs along the street
                float lean = Wind * gust * (1.5f * Mathf.Sin(t * 1.25f - at) + 0.5f * Mathf.Sin(t * 2.9f + at * 3f));
                it.Sway.localRotation = Quaternion.Euler(lean * 0.5f, 0f, lean) * Quaternion.Euler(0f, it.Yaw, 0f);
            }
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
                string ground = (string)it["ground"] ?? tex;
                if (ground == "grass" || ground == "paving") r.sharedMaterial = SeasonLook.Ground(tex, colour, ground == "grass");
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
            if (it.Big) return false;
            if (_plot != null && !_landmark.Contains(it))
            {
                Vector4 p = _plot.Value;
                if (it.Pos.x >= p.x && it.Pos.x <= p.z && it.Pos.z >= p.y && it.Pos.z <= p.w) return true;
            }
            if (_hideRects == null) return false;
            for (int i = 0; i < _hideRects.Length; i++)
            {
                Vector4 r = _hideRects[i];
                if (it.Pos.x >= r.x && it.Pos.x <= r.z && it.Pos.z >= r.y && it.Pos.z <= r.w) return true;
            }
            return false;
        }

        /// <summary>The camera looks from less than about 14 degrees above the ground when its forward.y is above this.</summary>
        public const float LowView = -0.25f;

        private bool FlagOn(string flag)
        {
            bool v;
            return _flags.TryGetValue(flag, out v) && v;
        }

        private bool LayerShown(string layer)
        {
            if (layer == "roof") return _roofShown;
            if (layer == "wall") return _wallsShown;
            if (layer == TownAround.Side.North) return _cityShown;
            if (layer == TownAround.Side.NorthYard) return !_cityShown && !_low;
            if (layer == TownAround.Side.South) return _southShown;
            if (layer == TownAround.Side.SouthYard) return !_southShown && !_low;
            if (layer == TownAround.Side.Park) return !_low || _southShown;
            if (layer == TownAround.Side.Back) return !_low || _cityShown;
            if (layer == TownAround.Side.LowSouth) return _low && !_southShown;
            if (layer == TownAround.Side.LowNorth) return _low && !_cityShown;
            return true;
        }

        private void LateUpdate()
        {
            // step 4.7c, 6.15: the row behind your place goes while the camera is behind or in it, looking toward +z
            if (_cam == null) _cam = Camera.main;
            bool roof = ViewToggles.RoofOn, walls = ViewToggles.WallsOn;
            bool city = _cam == null || _cam.transform.position.z >= -7f || _cam.transform.forward.z <= 0.1f;
            bool south = _cam == null || _cam.transform.position.z <= 32f || _cam.transform.forward.z >= -0.1f;   // step 12.7: the same for the houses across the road
            bool low = _cam != null && _cam.transform.forward.y > LowView;
            if (low != _low || roof != _roofShown || walls != _wallsShown || city != _cityShown || south != _southShown)
            {
                _roofShown = roof;
                _wallsShown = walls;
                _cityShown = city;
                _southShown = south;
                _low = low;
                _dirty = true;
            }
            Refresh();
            Rise();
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
                if (show && (it.Replaced || IsHidden(it) || !LayerShown(it.Layer))) show = false;
                bool row = it.Layer != null && it.Layer != "roof" && it.Layer != "wall";
                if (!row) { if (it.Root.activeSelf != show) it.Root.SetActive(show); continue; }
                it.Shown = show;
                if (it.Up == (show ? 1f : 0f)) continue;
                if (_placed) { if (show) it.Root.SetActive(true); _rising = true; }   // it glides, see Rise
                else { Raise(it, show ? 1f : 0f); it.Root.SetActive(show); }
            }
            _placed = _cam != null;
        }

        /// <summary>Step 12.7: rows that come or go rise out of the ground or sink into it, instead of jumping.</summary>
        private void Rise()
        {
            if (!_rising) return;
            _rising = false;
            float step = Time.unscaledDeltaTime / 0.3f;
            for (int i = 0; i < _items.Count; i++)
            {
                Item it = _items[i];
                float want = it.Shown ? 1f : 0f;
                if (it.Up == want) continue;
                Raise(it, Mathf.MoveTowards(it.Up, want, step));
                if (it.Up != want) _rising = true;
                else if (!it.Shown) it.Root.SetActive(false);
            }
        }

        private static void Raise(Item it, float up)
        {
            it.Up = up;
            it.Root.transform.localScale = new Vector3(1f, Mathf.Max(0.01f, up), 1f);
        }
    }
}
