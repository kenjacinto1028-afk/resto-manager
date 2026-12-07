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
                case "City": return Root + "City/citybits_texture";
                default: return null;   // characters get a plain colour instead
            }
        }

        /// <summary>True if the model can be loaded (and loads it).</summary>
        public static bool Exists(string model) { return LoadPrefab(model) != null; }

        private static GameObject LoadPrefab(string model)
        {
            GameObject prefab;
            if (Prefabs.TryGetValue(model, out prefab)) return prefab;
            prefab = Resources.Load<GameObject>(Root + model);
            if (prefab == null) WarnOnce("model:" + model, "ArtLibrary: model not found: " + Root + model + " (using a placeholder instead).");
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
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            return m;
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
            JToken size = entry != null ? entry["size"] : null;
            JArray arr = size as JArray;
            try { return arr != null && arr.Count > 1 ? (float)arr[1] : 0f; }
            catch (System.Exception) { return 0f; }
        }

        /// <summary>
        /// Puts a model into the scene. Position and yaw are local to the parent; scaleMul multiplies the pack
        /// scale. tintHex ("#rrggbb") colours the model (texture x colour). Returns null if the model is missing.
        /// </summary>
        public static GameObject Spawn(string model, Transform parent, Vector3 localPos, float yawDeg, Vector3 scaleMul, string tintHex = null)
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

            // one shared material per pack (a tint gets its own shared material)
            Material mat = string.IsNullOrEmpty(tintHex) ? PackMaterial(pack) : TintMaterial(pack, tintHex);
            Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                Material[] mats = new Material[r.sharedMaterials.Length > 0 ? r.sharedMaterials.Length : 1];
                for (int k = 0; k < mats.Length; k++) mats[k] = mat;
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
            if (renderers.Length == 0) return;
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
