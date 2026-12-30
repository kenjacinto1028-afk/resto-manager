using System.Collections.Generic;
using UnityEngine;
using Newtonsoft.Json.Linq;

namespace Cafe.Unity
{
    /// <summary>
    /// The one place that turns a model name like "Restaurant/chair_A" into a real 3D object in the scene.
    /// Models, atlas pictures and the sizes list all live under Resources/Art (see docs/ARCHITECTURE.md).
    /// If a model cannot be found, <see cref="Spawn"/> returns null (and logs ONE warning), so the caller can
    /// fall back to a placeholder box. Everything is cached, so spawning 100 chairs loads the model once.
    /// </summary>
    public static class ArtLibrary
    {
        private const string Root = "Art/KayKit/";
        // step 6.2: our own models (tools/PropMaker) live in Art/Own and are named "Own/Food/burger", "Own/Machines/oven"...
        private const string OwnPack = "Own";
        private const string OwnPalette = "Art/Own/palette", CityGlow = "Art/Own/city_glow";

        private static readonly Dictionary<string, GameObject> Prefabs = new Dictionary<string, GameObject>();
        private static readonly HashSet<string> Warned = new HashSet<string>();
        private static readonly Dictionary<string, Material> PackMaterials = new Dictionary<string, Material>();
        private static readonly Dictionary<string, Material> TintMaterials = new Dictionary<string, Material>();
        private static readonly Dictionary<string, float> PackScales = new Dictionary<string, float>
        {
            { "Restaurant", 0.8f }, { "Furniture", 0.8f }, { "Characters", 0.8f }, { "City", 4.5f }
        };
        private static bool _dressingRead;
        private static string _dressingText;
        private static JObject _sizes;
        private static bool _sizesRead;

        /// <summary>The text of Art/scene_dressing.json, or null if the file is missing.</summary>
        public static string DressingText()
        {
            if (_dressingRead) return _dressingText;
            _dressingRead = true;
            TextAsset ta = Resources.Load<TextAsset>("Art/scene_dressing");
            if (ta == null)
            {
                WarnOnce("dressing", "ArtLibrary: Art/scene_dressing.json not found in Resources.");
                return null;
            }
            _dressingText = ta.text;
            try
            {
                JObject o = JObject.Parse(_dressingText);
                JObject ps = o["packScale"] as JObject;
                if (ps != null)
                {
                    foreach (KeyValuePair<string, JToken> kv in ps) PackScales[kv.Key] = (float)kv.Value;
                }
            }
            catch (System.Exception ex)
            {
                WarnOnce("dressingparse", "ArtLibrary: could not read packScale from scene_dressing.json: " + ex.Message);
            }
            return _dressingText;
        }

        /// <summary>Scale for every model of a pack (Restaurant 0.8, City 4.5 ...). Comes from scene_dressing.json.</summary>
        public static float PackScale(string pack)
        {
            DressingText();
            float s;
            return PackScales.TryGetValue(pack, out s) ? s : 1f;
        }

        /// <summary>Colour from "#rrggbb" (falls back to the given colour if the text is not a colour).</summary>
        public static Color ParseHex(string hex, Color fallback)
        {
            Color c;
            if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out c)) return c;
            return fallback;
        }

        private static void WarnOnce(string key, string message)
        {
            if (Warned.Add(key)) Debug.LogWarning(message);
        }

        private static string PackOf(string model)
        {
            int slash = model.IndexOf('/');
            return slash > 0 ? model.Substring(0, slash) : "";
        }

        private static string AtlasPath(string pack)
        {
            switch (pack)
            {
                case "Restaurant": return Root + "Restaurant/restaurantbits_texture";
                case "Furniture": return Root + "Furniture/furniturebits_texture";
                case "City": case "CityNight": return Root + "City/citybits_texture";
                case OwnPack: case "OwnGlow": case "OwnWindow": case SeasonLook.Nature: case SeasonLook.Street: case SeasonLook.Awning: return OwnPalette;
                default: return null;   // characters get a plain colour instead
            }
        }

        /// <summary>True if the model can be loaded (and loads it).</summary>
        public static bool Exists(string model) { return LoadPrefab(model) != null; }

        private static GameObject LoadPrefab(string model)
        {
            GameObject prefab;
            if (Prefabs.TryGetValue(model, out prefab)) return prefab;
            string path = model.StartsWith("Own/") ? "Art/" + model : Root + model;
            prefab = Resources.Load<GameObject>(path);
            if (prefab == null) WarnOnce("model:" + model, "ArtLibrary: model not found: " + path + " (using a placeholder instead).");
            Prefabs[model] = prefab;
            return prefab;
        }

        private static Material PackMaterial(string pack)
        {
            Material m;
            if (PackMaterials.TryGetValue(pack, out m) && m != null) return m;
            m = NewMaterial(pack, Color.white);
            PackMaterials[pack] = m;
            return m;
        }

        private static Material TintMaterial(string pack, string hex)
        {
            string key = pack + "|" + hex;
            Material m;
            if (TintMaterials.TryGetValue(key, out m) && m != null) return m;
            m = NewMaterial(pack, ParseHex(hex, Color.white));
            TintMaterials[key] = m;
            return m;
        }

        /// <summary>The material for one part of our own model, by the name of its slot in the file: "Tint" takes the colour choice, "Glow" shines at night, the rest is plain.</summary>
        private static Material OwnPart(Material slot, Material tinted, string plain)
        {
            string name = slot != null ? slot.name : "";
            if (name.StartsWith("Tint")) return tinted;
            return PackMaterial(name.StartsWith("Glow") ? "OwnGlow" : name.StartsWith("Window") ? "OwnWindow" : plain);   // Window (step 12.1): warm after dark
        }

        /// <summary>The shared material of a painted part in this colour (awning stripes and the like).</summary>
        public static Material OwnPaint(Color colour) { return TintMaterial(OwnPack, "#" + ColorUtility.ToHtmlStringRGB(colour)); }

        /// <summary>The paint of the stand's own awning: like <see cref="OwnPaint"/>, but snow lies on it in winter.</summary>
        public static Material AwningPaint(Color colour) { return TintMaterial(SeasonLook.Awning, "#" + ColorUtility.ToHtmlStringRGB(colour)); }

        /// <summary>A bench or the like that stands on the street: its plain parts carry snow, unlike the same model indoors.</summary>
        public static void Outdoors(GameObject go)
        {
            Material indoors = PackMaterial(OwnPack), outdoors = PackMaterial(SeasonLook.Street);
            Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                Material[] mats = renderers[i].sharedMaterials;
                for (int k = 0; k < mats.Length; k++) if (mats[k] == indoors) mats[k] = outdoors;
                renderers[i].sharedMaterials = mats;
            }
        }

        private static readonly Color LitGlass = new Color(0.45f, 0.32f, 0.18f);   // the blue of the glass goes when the light behind it is on
        private static float _glow = -1f, _windows = -1f;

        /// <summary>What <see cref="SetNight"/> was last told (0 before the first time): for who turns it down for a moment and back.</summary>
        internal static Vector2 Night { get { return new Vector2(Mathf.Max(0f, _glow), Mathf.Max(0f, _windows)); } }

        /// <summary>Step 6.4: how strongly our lamps, fires and screens shine, and the windows of the houses (0 = off, 1 = night). Cheap when nothing changed.</summary>
        public static void SetNight(float lamps, float windows)
        {
            BrandArt.SetNight(lamps);   // step 6.10: light box menu boards
            if (Mathf.Abs(lamps - _glow) > 0.01f) { _glow = lamps; Shine("OwnGlow", OwnPalette, new Color(lamps, lamps, lamps)); }
            if (Mathf.Abs(windows - _windows) > 0.01f) { _windows = windows; Shine("CityNight", CityGlow, new Color(windows, windows * 0.92f, windows * 0.8f)); Shine("OwnWindow", null, new Color(windows, windows * 0.72f, windows * 0.30f)); PlaceholderFactory.ApplyColor(PackMaterial("OwnWindow"), Color.Lerp(Color.white, LitGlass, windows)); }
        }

        private static void Shine(string pack, string map, Color strength)
        {
            Material m = PackMaterial(pack);
            if (!m.HasProperty("_EmissionColor")) return;
            if (map != null && m.GetTexture("_EmissionMap") == null) m.SetTexture("_EmissionMap", Resources.Load<Texture2D>(map));
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", strength);
        }

        private static readonly Dictionary<string, Material> Textured = new Dictionary<string, Material>();

        /// <summary>Step 6.2: a repeating picture from Art/Own/Textures (brick, planks, paving...) times a colour. Falls back to the plain colour.</summary>
        public static Material TextureMaterial(string texture, Color colour)
        {
            string key = texture + "|" + ColorUtility.ToHtmlStringRGB(colour);
            Material m;
            if (Textured.TryGetValue(key, out m) && m != null) return m;
            m = NewMaterial("", colour);
            Texture2D tex = Resources.Load<Texture2D>("Art/Own/Textures/" + texture);
            if (tex == null) WarnOnce("tex:" + texture, "ArtLibrary: texture not found: Art/Own/Textures/" + texture);
            else { tex.wrapMode = TextureWrapMode.Repeat; tex.anisoLevel = 4; m.mainTexture = tex; }
            Textured[key] = m;
            return m;
        }

        private static Material NewMaterial(string pack, Color colour)
        {
            Material m = new Material(PlaceholderFactory.FindShader());
            PlaceholderFactory.ApplyColor(m, colour);
            string atlas = AtlasPath(pack);
            if (atlas != null)
            {
                Texture2D tex = Resources.Load<Texture2D>(atlas);
                if (tex == null) WarnOnce("atlas:" + pack, "ArtLibrary: atlas texture not found: " + atlas);
                else m.mainTexture = tex;
            }
            // matte look: the Standard shader is shiny by default
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.1f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.1f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            SeasonLook.Track(m, pack);
            return m;
        }

        private static JObject _ownSizes;
        private static bool _ownSizesRead;

        private static JObject OwnSize(string model)
        {
            if (!_ownSizesRead)
            {
                _ownSizesRead = true;
                TextAsset ta = Resources.Load<TextAsset>("Art/Own/sizes");
                if (ta != null)
                {
                    try { _ownSizes = JObject.Parse(ta.text); }
                    catch (System.Exception ex) { WarnOnce("ownsizes", "ArtLibrary: could not read Own/sizes.json: " + ex.Message); }
                }
            }
            return _ownSizes != null ? _ownSizes[model] as JObject : null;
        }

        private static float ExpectedHeight(string model)
        {
            if (!_sizesRead)
            {
                _sizesRead = true;
                TextAsset ta = Resources.Load<TextAsset>("Art/model_sizes");
                if (ta != null)
                {
                    try { _sizes = JObject.Parse(ta.text); }
                    catch (System.Exception ex) { WarnOnce("sizesparse", "ArtLibrary: could not read model_sizes.json: " + ex.Message); }
                }
            }
            if (_sizes == null) return 0f;
            JObject all = _sizes["models"] as JObject;
            JObject entry = all != null ? all[model] as JObject : null;
            if (entry == null) entry = OwnSize(model);
            JToken size = entry != null ? entry["size"] : null;
            JArray arr = size as JArray;
            try { return arr != null && arr.Count > 1 ? (float)arr[1] : 0f; }
            catch (System.Exception) { return 0f; }
        }

        /// <summary>
        /// Puts a model into the scene. Position and yaw are local to the parent; scaleMul multiplies the pack
        /// scale. tintHex ("#rrggbb") colours the model (texture x colour); on our own models only the part made for it,
        /// unless ghost is set (the green or red shape while placing). Returns null if the model is missing.
        /// </summary>
        public static GameObject Spawn(string model, Transform parent, Vector3 localPos, float yawDeg, Vector3 scaleMul, string tintHex = null, bool ghost = false)
        {
            GameObject prefab = LoadPrefab(model);
            if (prefab == null) return null;
            string pack = PackOf(model);

            GameObject go = Object.Instantiate(prefab);
            go.name = model.Substring(model.IndexOf('/') + 1);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
            float ps = PackScale(pack);
            Vector3 scale = new Vector3(ps * scaleMul.x, ps * scaleMul.y, ps * scaleMul.z);
            go.transform.localScale = scale;

            // one shared material per pack (a tint gets its own shared material); our own models have up to three parts, see OwnPart
            string matPack = pack == "City" && model.StartsWith("City/building_") ? "CityNight" : pack == OwnPack && !ghost ? SeasonLook.PackFor(model) : pack;
            Material mat = string.IsNullOrEmpty(tintHex) ? PackMaterial(matPack) : TintMaterial(matPack, tintHex);
            Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                Material[] src = r.sharedMaterials;
                Material[] mats = new Material[src.Length > 0 ? src.Length : 1];
                for (int k = 0; k < mats.Length; k++) mats[k] = pack == OwnPack && !ghost ? OwnPart(k < src.Length ? src[k] : null, mat, matPack) : mat;
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.receiveShadows = true;
            }

            // models are decoration only: no physics
            Collider[] colliders = go.GetComponentsInChildren<Collider>();
            for (int i = 0; i < colliders.Length; i++) Object.Destroy(colliders[i]);

            UnitGuard(go, model, scale, renderers);
            return go;
        }

        /// <summary>
        /// Checks the model came in at the size model_sizes.json says. A wrong "unit" import setting on the FBX
        /// would make it 100x too big or small; if it is off by more than 5x we rescale it and warn once.
        /// </summary>
        private static void UnitGuard(GameObject go, string model, Vector3 scale, Renderer[] renderers)
        {
            if (renderers.Length == 0 || !go.activeInHierarchy) return;   // switched off (a house under the landmark): Unity gives no true bounds, it would grow 100x
            float expected = ExpectedHeight(model) * scale.y;
            if (expected <= 0.0001f) return;
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            float actual = b.size.y;
            if (actual <= 0.00001f) return;
            float ratio = actual / expected;
            if (ratio > 5f || ratio < 0.2f)
            {
                go.transform.localScale = scale * (expected / actual);
                WarnOnce("unit:" + model, "ArtLibrary: " + model + " imported " + ratio.ToString("0.##") + "x the expected size (FBX unit setting?). Rescaled it to match model_sizes.json.");
            }
        }
    }
}
