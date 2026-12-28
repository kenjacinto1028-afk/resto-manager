using System.Collections.Generic;
using UnityEngine;

namespace Cafe.Unity
{
    /// <summary>
    /// The ONE place that makes placeholder art: boxes, capsules, cylinders with a plain colour.
    /// When real models arrive, only this file (and the views that call it) needs to change; the game
    /// rules never know what things look like.
    /// </summary>
    public static class PlaceholderFactory
    {
        private static readonly Dictionary<int, Material> Cache = new Dictionary<int, Material>();
        private static Shader _shader;
        private static bool _shaderSearched;

        public static Shader FindShader()
        {
            if (_shaderSearched) return _shader;
            _shaderSearched = true;
            _shader = Shader.Find("Universal Render Pipeline/Lit");
            if (_shader == null) _shader = Shader.Find("Standard");
            if (_shader == null) _shader = Shader.Find("Unlit/Color");
            if (_shader == null) _shader = Shader.Find("Sprites/Default");
            if (_shader == null) Debug.LogError("PlaceholderFactory: no usable shader found (Standard / URP Lit / Unlit). Boxes will be pink.");
            if (_shader == null) _shader = Shader.Find("Hidden/InternalErrorShader");
            return _shader;
        }

        private static int Key(Color c)
        {
            int r = Mathf.RoundToInt(c.r * 255f), g = Mathf.RoundToInt(c.g * 255f), b = Mathf.RoundToInt(c.b * 255f), a = Mathf.RoundToInt(c.a * 255f);
            return (r << 24) ^ (g << 16) ^ (b << 8) ^ a;
        }

        /// <summary>A simple coloured material (cached, so 100 grey boxes share one).</summary>
        public static Material MakeMaterial(Color color)
        {
            Material m;
            int key = Key(color);
            if (Cache.TryGetValue(key, out m) && m != null) return m;
            m = new Material(FindShader());
            ApplyColor(m, color);
            Cache[key] = m;
            return m;
        }

        /// <summary>Make a private copy of a colour material (for things that change colour, like guests).</summary>
        public static Material MakeUniqueMaterial(Color color)
        {
            Material m = new Material(FindShader());
            ApplyColor(m, color);
            return m;
        }

        public static void ApplyColor(Material m, Color color)
        {
            if (m == null) return;
            m.color = color;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        }

        private static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Color color, bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (!keepCollider)
            {
                Collider c = go.GetComponent<Collider>();
                if (c != null) Object.Destroy(c);
            }
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            Renderer r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = MakeMaterial(color);
            return go;
        }

        /// <summary>A box (cube) of the given size centred at localPos.</summary>
        public static GameObject Box(string name, Transform parent, Vector3 localPos, Vector3 size, Color color)
        {
            return Primitive(PrimitiveType.Cube, name, parent, localPos, size, color, false);
        }

        /// <summary>
        /// Step 6.2: a box with a repeating picture on it (brick, planks, paving...). The picture is laid out in metres from the world's corner,
        /// so neighbouring boxes join up. <paramref name="metres"/> = how many metres one picture covers. The box must not be turned or scaled.
        /// </summary>
        public static GameObject TexBox(string name, Transform parent, Vector3 localPos, Vector3 size, string texture, Color colour, float metres)
        {
            GameObject go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            Mesh mesh = BoxMesh(localPos, size, 1f / metres);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = ArtLibrary.TextureMaterial(texture, colour);
            go.AddComponent<OwnMesh>().Mesh = mesh;
            return go;
        }

        private static Mesh BoxMesh(Vector3 at, Vector3 size, float k)
        {
            Vector3 h = size * 0.5f;
            Vector3[] v = new Vector3[24], n = new Vector3[24];
            Vector2[] uv = new Vector2[24];
            int[] tri = new int[36];
            for (int f = 0; f < 6; f++)
            {
                int axis = f / 2;
                float sign = (f & 1) == 0 ? 1f : -1f;
                Vector3 nor = axis == 0 ? new Vector3(sign, 0f, 0f) : axis == 1 ? new Vector3(0f, sign, 0f) : new Vector3(0f, 0f, sign);
                Vector3 up = axis == 1 ? new Vector3(0f, 0f, 1f) : new Vector3(0f, 1f, 0f);
                Vector3 side = Vector3.Cross(up, nor);
                for (int c = 0; c < 4; c++)
                {
                    float a = c == 0 || c == 3 ? -1f : 1f, b = c < 2 ? -1f : 1f;
                    Vector3 p = Vector3.Scale(nor + side * a + up * b, h);
                    int i = f * 4 + c;
                    v[i] = p;
                    n[i] = nor;
                    Vector3 w = p + at;
                    uv[i] = (axis == 0 ? new Vector2(w.z, w.y) : axis == 1 ? new Vector2(w.x, w.z) : new Vector2(w.x, w.y)) * k;
                }
                int t = f * 6, q = f * 4;
                tri[t] = q; tri[t + 1] = q + 1; tri[t + 2] = q + 2; tri[t + 3] = q; tri[t + 4] = q + 2; tri[t + 5] = q + 3;   // clockwise seen from outside
            }
            Mesh m = new Mesh { name = "Textured box" };
            m.vertices = v; m.normals = n; m.uv = uv; m.triangles = tri;
            m.RecalculateBounds();
            return m;
        }

        /// <summary>A cylinder with the given radius and height, centred at localPos.</summary>
        public static GameObject Cylinder(string name, Transform parent, Vector3 localPos, float radius, float height, Color color)
        {
            // Unity's cylinder is 2 units tall and 1 unit wide at scale 1.
            return Primitive(PrimitiveType.Cylinder, name, parent, localPos, new Vector3(radius * 2f, height * 0.5f, radius * 2f), color, false);
        }

        /// <summary>A capsule person-shape of a given height and width, standing on the ground at localPos (feet).</summary>
        public static GameObject Capsule(string name, Transform parent, Vector3 feetPos, float height, float width, Color color)
        {
            // Unity's capsule is 2 units tall and 1 unit wide at scale 1; its centre is the middle.
            GameObject go = Primitive(PrimitiveType.Capsule, name, parent, feetPos + new Vector3(0f, height * 0.5f, 0f), new Vector3(width, height * 0.5f, width), color, false);
            return go;
        }

        /// <summary>A big flat ground plane (Unity's Plane is 10 x 10 metres at scale 1).</summary>
        public static GameObject Ground(string name, Transform parent, Vector3 centre, float sizeX, float sizeZ, Color color)
        {
            return Primitive(PrimitiveType.Plane, name, parent, centre, new Vector3(sizeX / 10f, 1f, sizeZ / 10f), color, false);
        }

        /// <summary>An empty named object to group things.</summary>
        public static Transform Group(string name, Transform parent, Vector3 localPos)
        {
            GameObject go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }
    }

    /// <summary>Throws a mesh made in code away together with its object.</summary>
    public sealed class OwnMesh : MonoBehaviour
    {
        public Mesh Mesh;
        private void OnDestroy() { if (Mesh != null) Destroy(Mesh); }
    }
}
