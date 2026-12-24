using System.Collections.Generic;
using Cafe.Core;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Cafe.Unity
{
    /// <summary>
    /// Step 6.10: the brand on things in the 3D world. Everything here FRONTS ITS LOCAL +Z: a viewer standing at +z and looking back reads it
    /// the right way round (not mirrored). Our own models front the same way. The flat parts have their origin on their BACK, so put them
    /// right on a surface. Materials are ordinary opaque ones; the logo's shape is the mesh itself. To change a brand, destroy what was
    /// spawned and spawn again.
    /// </summary>
    public static partial class BrandArt
    {
        // the flat face of Own/Street/menu_board, in the board's own space (tools/PropMaker/street.py)
        public static readonly Vector3 MenuFaceCentre = new Vector3(0f, 0.5347f, 0.125f);
        public const float MenuFaceWidth = 0.50f, MenuFaceHeight = 0.75f, MenuFaceLeanDegrees = 9.74f;

        private const float CupHeight = 0.32f, BagHeight = 0.32f;   // the models as made

        private static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();
        private static readonly List<Material> Lightboxes = new List<Material>();
        private static JObject _outlines;
        private static float _night;

        internal static float Night { get { return _night; } }

        /// <summary>How strongly a light box menu board shines (0 by day, 1 at night). Called with the other lamps.</summary>
        public static void SetNight(float lamps)
        {
            if (Mathf.Abs(lamps - _night) < 0.01f) return;
            _night = lamps;
            Lightboxes.RemoveAll(m => m == null);
            foreach (Material m in Lightboxes) Shine(m);
        }

        private static void Shine(Material m)
        {
            float v = _night * 0.75f;
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", new Color(v, v, v));
        }

        private static Material MaterialFor(Item item)
        {
            Material m = item.Material as Material;
            if (m != null) return m;
            m = new Material(PlaceholderFactory.FindShader());
            PlaceholderFactory.ApplyColor(m, Color.white);
            m.mainTexture = item.Texture;
            // matte look: the Standard shader is shiny by default
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.1f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.1f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            item.Material = m;
            return m;
        }

        private static GameObject Show(string name, Transform parent, Vector3 localPos, Quaternion localRot, Mesh mesh, Item item)
        {
            GameObject go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = MaterialFor(item);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            item.Users.RemoveAll(g => g == null);
            item.Users.Add(go);
            return go;
        }

        // ---- the logo badge ------------------------------------------------------------------------------------------------------

        /// <summary>
        /// The logo as a flat badge cut to its shape, <paramref name="size"/> metres for the whole 512 picture (the shape nearly fills it).
        /// The middle of its back is at localPos and it is <paramref name="depth"/> thick (default: 7% of the size).
        /// </summary>
        public static GameObject SpawnLogo(BrandState b, Transform parent, Vector3 localPos, Quaternion localRot, float size, string name = "Brand logo", float depth = -1f)
        {
            return Show(name, parent, localPos, localRot, LogoMesh(b.Shape, size, depth < 0f ? size * 0.07f : depth, 0f), LogoItem(b));
        }

        /// <summary>The badge on a uniform: the whole 512 picture is this wide.</summary>
        public const float BadgeSize = 0.2f;

        /// <summary>
        /// Where the badge sits on a model (the person's own space, metres, at rest): the flat part of the chest or apron, beside bows and
        /// neckerchiefs, measured on the FBX files (front of the cloth, and how far the badge must be thick to clear what sticks out).
        /// </summary>
        public static void BadgeSpot(string model, out Vector3 back, out float depth)
        {
            // x, height, the cloth's surface and the highest thing under the badge, in the model's own units (game size is 0.8 of them)
            float x = 0f, y = 1.07f, cloth = 0.187f, top = 0.188f;
            switch (model)
            {
                case "Cook": case "Crew_Cat": case "Crew_Spooky": cloth = 0.204f; top = 0.205f; break;
                case "Crew_Street": y = 1.04f; break;
                case "Crew_Diner": y = 1.03f; break;
                case "Crew_Barista": x = 0.07f; y = 1.01f; cloth = 0.204f; top = 0.205f; break;
                case "Crew_Trattoria": x = 0.10f; y = 1.02f; top = 0.196f; break;
                case "Crew_Taqueria": x = 0.10f; y = 0.99f; cloth = 0.204f; top = 0.224f; break;
                case "Crew_Teahouse": x = 0.10f; break;
                case "Crew_Izakaya": y = 1.04f; cloth = 0.205f; top = 0.207f; break;
                case "Crew_Farm": cloth = 0.219f; top = 0.230f; break;
                case "Crew_Bistro": x = 0.10f; y = 1.03f; cloth = 0.198f; top = 0.204f; break;
                case "Crew_Winter": top = 0.206f; break;
            }
            const float s = 0.8f;
            back = new Vector3(x * s, y * s, cloth * s - 0.001f);
            depth = (top - cloth) * s + 0.008f;
        }

        /// <summary>curve: 0 = flat, otherwise the radius of the upright cylinder the badge is bent around (its axis is that far behind).</summary>
        private static Mesh LogoMesh(string shape, float size, float depth, float curve)
        {
            string key = shape + "|" + Mathf.RoundToInt(size * 1000f) + "|" + Mathf.RoundToInt(depth * 1000f) + "|" + Mathf.RoundToInt(curve * 1000f);
            Mesh mesh;
            if (Meshes.TryGetValue(key, out mesh) && mesh != null) return mesh;
            if (_outlines == null)
            {
                TextAsset file = Resources.Load<TextAsset>(Dir + "outlines");
                _outlines = file != null ? JObject.Parse(file.text) : new JObject();
            }
            List<Vector2> rim = new List<Vector2>();   // in the logo's 200 x 200 space, y downwards
            JArray flat = _outlines[shape] as JArray;
            if (flat != null)
                for (int i = 0; i + 1 < flat.Count; i += 2) rim.Add(new Vector2((float)flat[i], (float)flat[i + 1]));
            else rim.AddRange(new[] { new Vector2(8f, 8f), new Vector2(192f, 8f), new Vector2(192f, 192f), new Vector2(8f, 192f) });
            int n = rim.Count;
            float area = 0f;
            for (int i = 0; i < n; i++) area += rim[i].x * rim[(i + 1) % n].y - rim[(i + 1) % n].x * rim[i].y;
            if (area < 0f) rim.Reverse();   // clockwise as the viewer sees it: that is Unity's front

            List<Vector3> v = new List<Vector3>(), normals = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> tri = new List<int>();
            System.Func<Vector2, float, int> add = (p, z) =>
            {
                float x = (0.5f - p.x / 200f) * size, y = (0.5f - p.y / 200f) * size;
                v.Add(Bend(x, y, z, curve));
                uv.Add(new Vector2(p.x / 200f, 1f - p.y / 200f));
                float a = curve > 0f ? x / curve : 0f;
                normals.Add(new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)));
                return v.Count - 1;
            };

            // the front: rings from the middle out, so that a bent badge follows the curve
            Vector2 middle = new Vector2(100f, 100f);
            int rings = curve > 0f ? 5 : 1;
            int centre = add(middle, depth), inner = -1;
            for (int r = 1; r <= rings; r++)
            {
                int first = v.Count;
                for (int i = 0; i < n; i++) add(middle + (rim[i] - middle) * (r / (float)rings), depth);
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    if (inner < 0) { tri.Add(centre); tri.Add(first + i); tri.Add(first + j); }
                    else
                    {
                        tri.Add(inner + i); tri.Add(first + i); tri.Add(first + j);
                        tri.Add(inner + i); tri.Add(first + j); tri.Add(inner + j);
                    }
                }
                inner = first;
            }

            // the edge and the back are plain main colour: a corner of the picture, outside the shape, has it
            Vector2 plain = new Vector2(0.004f, 0.004f);
            for (int i = 0; i < n; i++)
            {
                Vector2 p = rim[i], q = rim[(i + 1) % n];
                float px = (0.5f - p.x / 200f) * size, py = (0.5f - p.y / 200f) * size, qx = (0.5f - q.x / 200f) * size, qy = (0.5f - q.y / 200f) * size;
                int s = v.Count;
                v.Add(Bend(px, py, depth, curve)); v.Add(Bend(px, py, 0f, curve)); v.Add(Bend(qx, qy, 0f, curve)); v.Add(Bend(qx, qy, depth, curve));
                Vector3 nor = Vector3.Cross(v[s + 1] - v[s], v[s + 2] - v[s]).normalized;
                for (int c = 0; c < 4; c++) { normals.Add(nor); uv.Add(plain); }
                tri.Add(s); tri.Add(s + 1); tri.Add(s + 2); tri.Add(s); tri.Add(s + 2); tri.Add(s + 3);
            }
            if (curve <= 0f)
            {
                int back = v.Count;
                v.Add(Vector3.zero); normals.Add(Vector3.back); uv.Add(plain);
                for (int i = 0; i < n; i++)
                {
                    v.Add(Bend((0.5f - rim[i].x / 200f) * size, (0.5f - rim[i].y / 200f) * size, 0f, 0f));
                    normals.Add(Vector3.back); uv.Add(plain);
                }
                for (int i = 0; i < n; i++) { tri.Add(back); tri.Add(back + 1 + (i + 1) % n); tri.Add(back + 1 + i); }
            }

            mesh = new Mesh { name = "Brand logo " + shape };
            mesh.vertices = v.ToArray(); mesh.normals = normals.ToArray(); mesh.uv = uv.ToArray(); mesh.triangles = tri.ToArray();
            mesh.RecalculateBounds();
            Meshes[key] = mesh;
            return mesh;
        }

        private static Vector3 Bend(float x, float y, float z, float radius)
        {
            if (radius <= 0f) return new Vector3(x, y, z);
            float a = x / radius;
            return new Vector3((radius + z) * Mathf.Sin(a), y, (radius + z) * Mathf.Cos(a) - radius);
        }

        private static Mesh Quad(float width, float height)
        {
            string key = "quad|" + Mathf.RoundToInt(width * 1000f) + "|" + Mathf.RoundToInt(height * 1000f);
            Mesh mesh;
            if (Meshes.TryGetValue(key, out mesh) && mesh != null) return mesh;
            float w = width * 0.5f, h = height * 0.5f;
            mesh = new Mesh { name = "Brand face" };
            // the viewer's left is +x
            mesh.vertices = new[] { new Vector3(w, h, 0f), new Vector3(-w, h, 0f), new Vector3(-w, -h, 0f), new Vector3(w, -h, 0f) };
            mesh.normals = new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward };
            mesh.uv = new[] { new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f), new Vector2(0f, 0f) };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            Meshes[key] = mesh;
            return mesh;
        }

        // ---- the name plate ------------------------------------------------------------------------------------------------------

        /// <summary>
        /// The name on a flat plate, width x height metres, with a frame of the main colour around it when frame is more than 0 (metres it sticks
        /// out on each side). The middle of the plate's back is at localPos. Returns a group holding the face (and the frame).
        /// </summary>
        public static GameObject SpawnName(BrandState b, Transform parent, Vector3 localPos, Quaternion localRot, float width, float height, Color ink, Color paper, float frame)
        {
            Transform root = PlaceholderFactory.Group("Brand name", parent, localPos);
            root.localRotation = localRot;
            float depth = frame > 0f ? 0.03f : 0f;
            if (frame > 0f)
                PlaceholderFactory.Box("Frame", root, new Vector3(0f, 0f, depth * 0.5f), new Vector3(width + 2f * frame, height + 2f * frame, depth), Main(b));
            int h = height > 0.5f ? 192 : 128;
            int w = Mathf.Clamp(Mathf.RoundToInt(h * width / Mathf.Max(0.01f, height) / 32f) * 32, 64, 1024);
            Show("Face", root, new Vector3(0f, 0f, depth + 0.004f), Quaternion.identity, Quad(width, height), NameItem(b, w, h, ink, paper));
            return root.gameObject;
        }

        // ---- the props -----------------------------------------------------------------------------------------------------------

        private static string TintOf(BrandState b) { return "#" + ColorUtility.ToHtmlStringRGB(Main(b)); }

        /// <summary>The standing menu board, its frame in the main colour. pos = the floor under its middle; yaw 0 faces +z.</summary>
        public static GameObject SpawnMenuBoard(BrandState b, IList<string> names, IList<string> prices, Transform parent, Vector3 pos, float yaw)
        {
            GameObject go = ArtLibrary.Spawn("Own/Street/menu_board", parent, pos, yaw, Vector3.one, TintOf(b));
            if (go == null)
            {
                go = PlaceholderFactory.Group("menu_board", parent, pos).gameObject;
                go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            }
            Item item = BoardItem(b, names, prices);
            GameObject face = Show("Menu face", go.transform, MenuFaceCentre, Quaternion.Euler(-MenuFaceLeanDegrees, 0f, 0f), Quad(MenuFaceWidth, MenuFaceHeight), item);
            if (b.Board == BrandCatalog.Lightbox)
            {
                Material m = MaterialFor(item);
                if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", item.Texture);
                Lightboxes.RemoveAll(x => x == null);
                if (!Lightboxes.Contains(m)) Lightboxes.Add(m);
                Shine(m);
            }
            face.GetComponent<Renderer>().receiveShadows = true;
            return go;
        }

        /// <summary>A take-away cup, <paramref name="size"/> metres tall with its straw, the logo on its sleeve. pos = under its middle.</summary>
        public static GameObject SpawnCup(BrandState b, Transform parent, Vector3 pos, float size, float yaw = 0f)
        {
            float k = size / CupHeight;
            GameObject go = ArtLibrary.Spawn("Own/Props/brand_cup", parent, pos, yaw, new Vector3(k, k, k), TintOf(b));
            if (go == null) return null;
            const float radius = 0.0755f;
            Show("Badge", go.transform, new Vector3(0f, 0.118f, radius), Quaternion.identity, LogoMesh(b.Shape, 0.088f, 0.003f, radius), LogoItem(b));
            return go;
        }

        /// <summary>A paper bag, <paramref name="size"/> metres tall with its handles, the logo on its front. pos = under its middle.</summary>
        public static GameObject SpawnBag(BrandState b, Transform parent, Vector3 pos, float size, float yaw = 0f)
        {
            float k = size / BagHeight;
            GameObject go = ArtLibrary.Spawn("Own/Props/brand_bag", parent, pos, yaw, new Vector3(k, k, k), TintOf(b));
            if (go == null) return null;
            SpawnLogo(b, go.transform, new Vector3(0f, 0.137f, 0.0765f), Quaternion.identity, 0.14f, "Badge", 0.004f);
            return go;
        }
    }
}
