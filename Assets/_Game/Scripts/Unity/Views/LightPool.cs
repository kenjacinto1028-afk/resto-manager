using System.Collections.Generic;
using UnityEngine;

namespace Cafe.Unity
{
    /// <summary>
    /// Step 12.1: soft pools of warm light on the ground under lamps, in front of lit windows and before the cars. They are flat glowing
    /// patches (Resources/Shaders/CafeGlow.shader), not real lights: a graphics card can only do a few real lights at once, and a cosy
    /// street needs dozens. <see cref="DayNightLight"/> says how strong they are. Without the shader nothing is drawn.
    /// </summary>
    public static class LightPool
    {
        /// <summary>Lamp: on as long as the street lamps. Window: goes out after midnight, like the windows of the houses.</summary>
        public enum Kind { Lamp, Window }

        private sealed class Paint { public Material Mat; public Color Full; public Kind Kind; }

        private static readonly Dictionary<string, Paint> Paints = new Dictionary<string, Paint>();
        private static readonly List<Renderer> Pools = new List<Renderer>();
        private static Shader _shader;
        private static bool _searched;
        private static Mesh _flat;
        private static float _lamps, _windows;

        /// <summary>One patch of light on the ground: x and z size in metres. Null when it cannot be drawn.</summary>
        public static GameObject Add(Transform parent, Vector3 pos, float width, float depth, Color colour, Kind kind)
        {
            Paint paint = PaintFor(colour, kind);
            if (paint == null) return null;
            GameObject go = new GameObject("Light pool");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(width, 1f, depth);
            go.AddComponent<MeshFilter>().sharedMesh = Flat();
            Renderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = paint.Mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.enabled = Strength(kind) > 0.01f;
            Pools.Add(r);
            return go;
        }

        /// <summary>How strongly they shine now, 0 to 1. Cheap when nothing changed.</summary>
        public static void SetNight(float lamps, float windows)
        {
            if (Mathf.Abs(lamps - _lamps) < 0.005f && Mathf.Abs(windows - _windows) < 0.005f) return;
            _lamps = lamps;
            _windows = windows;
            foreach (Paint p in Paints.Values) if (p.Mat != null) p.Mat.color = p.Full * Strength(p.Kind);
            for (int i = Pools.Count - 1; i >= 0; i--)
            {
                if (Pools[i] == null) { Pools.RemoveAt(i); continue; }
                bool on = false;
                foreach (Paint p in Paints.Values) if (p.Mat == Pools[i].sharedMaterial) { on = Strength(p.Kind) > 0.01f; break; }
                if (Pools[i].enabled != on) Pools[i].enabled = on;
            }
        }

        private static float Strength(Kind kind) { return kind == Kind.Lamp ? _lamps : _windows; }

        private static Paint PaintFor(Color colour, Kind kind)
        {
            if (!_searched)
            {
                _searched = true;
                _shader = Resources.Load<Shader>("Shaders/CafeGlow");
                if (_shader != null && !_shader.isSupported) _shader = null;
            }
            if (_shader == null) return null;
            string key = kind + ColorUtility.ToHtmlStringRGB(colour);
            Paint p;
            if (Paints.TryGetValue(key, out p) && p.Mat != null) return p;
            p = new Paint { Mat = new Material(_shader), Full = colour, Kind = kind };
            p.Mat.color = colour * Strength(kind);
            Paints[key] = p;
            return p;
        }

        /// <summary>A flat square of 1 x 1 m that faces up.</summary>
        private static Mesh Flat()
        {
            if (_flat != null) return _flat;
            _flat = new Mesh { name = "Light pool" };
            _flat.vertices = new[] { new Vector3(-0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, -0.5f) };
            _flat.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            _flat.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
            _flat.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            _flat.RecalculateBounds();
            return _flat;
        }
    }
}
