// A small stand-in for the parts of Unity the view scripts use. Only good enough to write down where everything goes.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection;
namespace UnityEngine
{
    public struct Vector2 { public Vector2 normalized { get { float l = MathF.Sqrt(x * x + y * y); return l < 1e-5f ? default : new Vector2(x / l, y / l); } } public static Vector2 MoveTowards(Vector2 a, Vector2 b, float d) { float x = b.x - a.x, y = b.y - a.y, l = MathF.Sqrt(x * x + y * y); return l <= d || l == 0f ? b : new Vector2(a.x + x / l * d, a.y + y / l * d); } public static Vector2 ClampMagnitude(Vector2 v, float m) { float l = MathF.Sqrt(v.x * v.x + v.y * v.y); return l > m ? new Vector2(v.x / l * m, v.y / l * m) : v; } public float x, y; public Vector2(float a, float b) { x = a; y = b; } public static Vector2 zero => default; public static Vector2 one => new Vector2(1, 1);
        public static Vector2 operator *(Vector2 a, float k) => new Vector2(a.x * k, a.y * k); public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y); public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y); public float magnitude => MathF.Sqrt(x * x + y * y); public float sqrMagnitude => x * x + y * y; }
    public struct Vector4 { public float x, y, z, w; public Vector4(float a, float b, float c, float d) { x = a; y = b; z = c; w = d; } }
    public struct Vector3
    {
        public float x, y, z; public Vector3(float a, float b, float c) { x = a; y = b; z = c; } public Vector3(float a, float b) { x = a; y = b; z = 0; }
        public static Vector3 zero => default; public static Vector3 one => new Vector3(1, 1, 1); public static Vector3 up => new Vector3(0, 1, 0); public static Vector3 down => new Vector3(0, -1, 0); public static Vector3 forward => new Vector3(0, 0, 1); public static Vector3 back => new Vector3(0, 0, -1); public static Vector3 right => new Vector3(1, 0, 0); public static Vector3 left => new Vector3(-1, 0, 0);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z); public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z); public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float k) => new Vector3(a.x * k, a.y * k, a.z * k); public static Vector3 operator *(float k, Vector3 a) => a * k; public static Vector3 operator /(Vector3 a, float k) => a * (1f / k);
        public static bool operator ==(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 1e-10f; public static bool operator !=(Vector3 a, Vector3 b) => !(a == b);
        public float sqrMagnitude => x * x + y * y + z * z; public float magnitude => MathF.Sqrt(sqrMagnitude); public Vector3 normalized => magnitude < 1e-6f ? zero : this / magnitude; public void Normalize() { this = normalized; }
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude; public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z; public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t); public static Vector3 MoveTowards(Vector3 a, Vector3 b, float d) { var v = b - a; return v.magnitude <= d ? b : a + v.normalized * d; } public static Vector3 Scale(Vector3 a, Vector3 b) => new Vector3(a.x * b.x, a.y * b.y, a.z * b.z);
        public static Vector3 SmoothDamp(Vector3 a, Vector3 b, ref Vector3 v, float t) => new Vector3(Mathf.SmoothDamp(a.x, b.x, ref v.x, t), Mathf.SmoothDamp(a.y, b.y, ref v.y, t), Mathf.SmoothDamp(a.z, b.z, ref v.z, t)); public static implicit operator Vector2(Vector3 a) => new Vector2(a.x, a.y); public static implicit operator Vector3(Vector2 a) => new Vector3(a.x, a.y, 0);
    }
    public struct Quaternion
    {
        public float x, y, z, w; public Quaternion(float a, float b, float c, float d) { x = a; y = b; z = c; w = d; } public static Quaternion identity => new Quaternion(0, 0, 0, 1);
        public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion(a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y, a.w * b.y + a.y * b.w + a.z * b.x - a.x * b.z, a.w * b.z + a.z * b.w + a.x * b.y - a.y * b.x, a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
        public static Vector3 operator *(Quaternion q, Vector3 v) { var u = new Vector3(q.x, q.y, q.z); return v + Vector3.Cross(u, Vector3.Cross(u, v) + v * q.w) * 2f; }
        public static Quaternion AngleAxis(float d, Vector3 a) { float h = d * MathF.PI / 360f; a = a.normalized * MathF.Sin(h); return new Quaternion(a.x, a.y, a.z, MathF.Cos(h)); }
        public static Quaternion Euler(float a, float b, float c) => AngleAxis(b, Vector3.up) * AngleAxis(a, Vector3.right) * AngleAxis(c, Vector3.forward); public static Quaternion Euler(Vector3 e) => Euler(e.x, e.y, e.z);
        public static Quaternion Inverse(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, q.w); public static float Dot(Quaternion a, Quaternion b) => a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w;
        public static float Angle(Quaternion a, Quaternion b) => MathF.Acos(Math.Min(MathF.Abs(Dot(a, b)), 1f)) * 360f / MathF.PI;
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t) { t = Mathf.Clamp01(t); float d = Dot(a, b), k = 1; if (d < 0) { d = -d; k = -1; } float p = 1 - t, q = t; if (d < .9995f) { float h = MathF.Acos(d), n = MathF.Sin(h); p = MathF.Sin(p * h) / n; q = MathF.Sin(q * h) / n; } q *= k; return Normalize(new Quaternion(a.x * p + b.x * q, a.y * p + b.y * q, a.z * p + b.z * q, a.w * p + b.w * q)); }
        public static Quaternion Lerp(Quaternion a, Quaternion b, float t) => Slerp(a, b, t);
        public static Quaternion Normalize(Quaternion q) { float n = MathF.Sqrt(Dot(q, q)); return n < 1e-9f ? identity : new Quaternion(q.x / n, q.y / n, q.z / n, q.w / n); }
        public Quaternion normalized => Normalize(this);
        public static Quaternion RotateTowards(Quaternion a, Quaternion b, float degrees) { float g = Angle(a, b); return g <= degrees || g < 1e-4f ? b : Slerp(a, b, degrees / g); }
        public static Quaternion FromToRotation(Vector3 a, Vector3 b) { a = a.normalized; b = b.normalized; var c = Vector3.Cross(a, b); float d = Vector3.Dot(a, b); if (c.magnitude < 1e-6f) return d > 0 ? identity : new Quaternion(1, 0, 0, 0); return AngleAxis(MathF.Atan2(c.magnitude, d) * 180f / MathF.PI, c); }
        public static Quaternion LookRotation(Vector3 f) => LookRotation(f, Vector3.up); public static Quaternion LookRotation(Vector3 f, Vector3 u) { f = f.normalized; return AngleAxis(MathF.Atan2(f.x, f.z) * 180f / MathF.PI, Vector3.up) * AngleAxis(-MathF.Asin(Math.Clamp(f.y, -1, 1)) * 180f / MathF.PI, Vector3.right); }
        public Vector3 eulerAngles { get { var f = this * Vector3.forward; return new Vector3(-MathF.Asin(Math.Clamp(f.y, -1, 1)) * 57.29578f, MathF.Atan2(f.x, f.z) * 57.29578f, 0); } }
    }
    public struct Color
    {
        public float r, g, b, a; public Color(float x, float y, float z) { r = x; g = y; b = z; a = 1; } public Color(float x, float y, float z, float w) { r = x; g = y; b = z; a = w; }
        public static Color white => new Color(1, 1, 1); public static Color black => new Color(0, 0, 0); public static Color red => new Color(1, 0, 0); public static Color green => new Color(0, 1, 0); public static Color gray => new Color(.5f, .5f, .5f); public static Color clear => new Color(0, 0, 0, 0); public static Color yellow => new Color(1, .92f, .016f);
        public static Color Lerp(Color p, Color q, float t) { t = Mathf.Clamp01(t); return new Color(p.r + (q.r - p.r) * t, p.g + (q.g - p.g) * t, p.b + (q.b - p.b) * t, p.a + (q.a - p.a) * t); }
        public static Color operator *(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a * k); public static Color operator *(Color c, Color d) => new Color(c.r * d.r, c.g * d.g, c.b * d.b, c.a * d.a); public static Color operator +(Color c, Color d) => new Color(c.r + d.r, c.g + d.g, c.b + d.b, c.a + d.a); public static bool operator ==(Color c, Color d) => c.Equals(d); public static bool operator !=(Color c, Color d) => !c.Equals(d);
        public static Color HSVToRGB(float h, float s, float v) { float f(float n) { float k = (n + h * 6) % 6; return v - v * s * MathF.Max(0, MathF.Min(MathF.Min(k, 4 - k), 1)); } return new Color(f(5), f(3), f(1)); }
        public static void RGBToHSV(Color c, out float h, out float s, out float v) { float mx = MathF.Max(c.r, MathF.Max(c.g, c.b)), mn = MathF.Min(c.r, MathF.Min(c.g, c.b)), d = mx - mn; v = mx; s = mx <= 0 ? 0 : d / mx; h = d <= 0 ? 0 : (mx == c.r ? ((c.g - c.b) / d + 6) % 6 : mx == c.g ? (c.b - c.r) / d + 2 : (c.r - c.g) / d + 4) / 6; }
    }
    public struct Color32 { public byte r, g, b, a; public Color32(byte x, byte y, byte z, byte w) { r = x; g = y; b = z; a = w; } public static implicit operator Color32(Color c) => new Color32((byte)(Mathf.Clamp01(c.r) * 255 + .5f), (byte)(Mathf.Clamp01(c.g) * 255 + .5f), (byte)(Mathf.Clamp01(c.b) * 255 + .5f), (byte)(Mathf.Clamp01(c.a) * 255 + .5f)); public static implicit operator Color(Color32 c) => new Color(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f); }
    public static class ColorUtility { public static string ToHtmlStringRGB(Color c) { Color32 k = c; return $"{k.r:X2}{k.g:X2}{k.b:X2}"; } public static bool TryParseHtmlString(string s, out Color c) { c = Color.white; s = s.TrimStart('#'); if (s.Length < 6) return false; int v = Convert.ToInt32(s.Substring(0, 6), 16); c = new Color((v >> 16 & 255) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f); return true; } }
    public static class Mathf
    {
        public const float PI = MathF.PI, Deg2Rad = PI / 180, Rad2Deg = 180 / PI, Epsilon = 1e-9f, Infinity = float.PositiveInfinity; public static float Clamp01(float v) => Math.Clamp(v, 0f, 1f); public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v; public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t); public static float InverseLerp(float a, float b, float v) => a == b ? 0 : Clamp01((v - a) / (b - a)); public static float Sin(float v) => MathF.Sin(v); public static float Cos(float v) => MathF.Cos(v); public static float Atan2(float a, float b) => MathF.Atan2(a, b); public static float Sqrt(float v) => MathF.Sqrt(v); public static float Pow(float a, float b) => MathF.Pow(a, b); public static float Exp(float a) => MathF.Exp(a); public static float Sign(float a) => a < 0 ? -1 : 1;
        public static float Abs(float v) => MathF.Abs(v); public static int Abs(int v) => Math.Abs(v); public static float Max(float a, float b) => MathF.Max(a, b); public static float Max(params float[] a) => a.Max(); public static int Max(int a, int b) => Math.Max(a, b); public static float Min(float a, float b) => MathF.Min(a, b); public static float Min(params float[] a) => a.Min(); public static int Min(int a, int b) => Math.Min(a, b); public static float Floor(float v) => MathF.Floor(v); public static float Ceil(float v) => MathF.Ceiling(v); public static float Round(float v) => MathF.Round(v); public static int FloorToInt(float v) => (int)MathF.Floor(v); public static int CeilToInt(float v) => (int)MathF.Ceiling(v); public static int RoundToInt(float v) => (int)MathF.Round(v);
        public static float Repeat(float t, float l) => t - MathF.Floor(t / l) * l; public static float PingPong(float t, float l) { t = Repeat(t, l * 2); return l - Abs(t - l); } public static float DeltaAngle(float a, float b) { float d = Repeat(b - a, 360); return d > 180 ? d - 360 : d; } public static float LerpAngle(float a, float b, float t) => a + DeltaAngle(a, b) * Clamp01(t); public static float MoveTowards(float a, float b, float d) => Abs(b - a) <= d ? b : a + Sign(b - a) * d; public static float MoveTowardsAngle(float a, float b, float d) { float g = DeltaAngle(a, b); return Abs(g) <= d ? b : a + Sign(g) * d; } public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); return a + (b - a) * t * t * (3 - 2 * t); } public static bool Approximately(float a, float b) => Abs(a - b) < 1e-5f; public static float SmoothDampAngle(float a, float b, ref float v, float t) => SmoothDamp(a, a + DeltaAngle(a, b), ref v, t);
        public static float SmoothDamp(float a, float b, ref float v, float t) { float o = 2f / Max(.0001f, t), dt = Time.deltaTime, x = o * dt, e = 1f / (1f + x + .48f * x * x + .235f * x * x * x), c = a - b, k = (v + o * c) * dt; v = (v - o * k) * e; float r = b + (c + k) * e; if (b - a > 0 == r > b) { r = b; v = 0; } return r; } public static float PerlinNoise(float a, float b) => .5f;
    }
    public enum FindObjectsSortMode { None }
    public class RenderTexture : Texture { public static RenderTexture active; public int antiAliasing; public RenderTexture(int w, int h, int d) { width = w; height = h; } public void Release() { } }
    public struct Bounds { public Vector3 size, center; public Vector3 max => center + size * .5f; public void Encapsulate(Bounds b) { } }
    public struct Rect { public float x, y, width, height; public Rect(float a, float b, float c, float d) { x = a; y = b; width = c; height = d; } public static Rect MinMaxRect(float x0, float y0, float x1, float y1) => new Rect(x0, y0, x1 - x0, y1 - y0); public float xMin => x; public float yMin => y; public float xMax => x + width; public float yMax => y + height; public bool Contains(Vector3 p) => p.x >= x && p.x < x + width && p.y >= y && p.y < y + height; public bool Contains(Vector2 p) => Contains(new Vector3(p.x, p.y, 0)); }
    public class Object { public virtual string name { get; set; } = ""; public static implicit operator bool(Object o) => o != null; public static T Instantiate<T>(T o) where T : Object { if (o is GameObject g) return (T)(object)g.Copy(); return o; } public static void Destroy(Object o) { if (o is GameObject g) { g.activeSelf = false; g.transform.SetParent(null, false); g.Forget(); } } public static void Destroy(Object o, float t) => Destroy(o); public static void DestroyImmediate(Object o) => Destroy(o); public static T FindFirstObjectByType<T>() where T : class => null; public static T[] FindObjectsByType<T>(FindObjectsSortMode m) where T : class => GameObject.All.SelectMany(g => g.Parts.OfType<T>()).ToArray(); public int GetInstanceID() => GetHashCode(); }
    public class Component : Object { public GameObject gameObject; public override string name { get => gameObject.name; set => gameObject.name = value; } public T GetComponentInParent<T>() where T : class { for (var t = transform; t != null; t = t.parent) { var c = t.GetComponent<T>(); if (c != null) return c; } return null; } public bool TryGetComponent<T>(out T c) where T : class { c = GetComponent<T>(); return c != null; } public Transform transform => gameObject.transform; public T GetComponent<T>() where T : class => gameObject.GetComponent<T>(); public T GetComponentInChildren<T>() where T : class => gameObject.GetComponentsInChildren<T>().FirstOrDefault(); public T[] GetComponentsInChildren<T>() where T : class => gameObject.GetComponentsInChildren<T>(); public T[] GetComponentsInChildren<T>(bool b) where T : class => gameObject.GetComponentsInChildren<T>(); }
    public class Behaviour : Component { public bool enabled = true; public bool isActiveAndEnabled => enabled && gameObject.activeInHierarchy; }
    public class MonoBehaviour : Behaviour { }
    public class Transform : Component, System.Collections.IEnumerable
    {
        Transform _p; public List<Transform> Kids = new List<Transform>(); public Vector3 localPosition; public Quaternion localRotation = Quaternion.identity; public Vector3 localScale = Vector3.one; public Transform parent { get => _p; set => SetParent(value, true); }
        public void SetParent(Transform t, bool stay = true) { var p = position; var r = rotation; var s = lossyScale; _p?.Kids.Remove(this); _p = t; t?.Kids.Add(this); if (stay) { position = p; rotation = r; var o = t == null ? Vector3.one : t.lossyScale; localScale = new Vector3(s.x / o.x, s.y / o.y, s.z / o.z); } } public void SetParent(Transform t) => SetParent(t, true);
        public Vector3 lossyScale => _p == null ? localScale : Vector3.Scale(_p.lossyScale, localScale); public Quaternion rotation { get => _p == null ? localRotation : _p.rotation * localRotation; set => localRotation = _p == null ? value : Quaternion.Inverse(_p.rotation) * value; }
        public Vector3 position { get => _p == null ? localPosition : _p.TransformPoint(localPosition); set => localPosition = _p == null ? value : _p.InverseTransformPoint(value); } public Vector3 TransformPoint(Vector3 v) => position + rotation * Vector3.Scale(lossyScale, v); public Vector3 InverseTransformPoint(Vector3 v) { var q = Quaternion.Inverse(rotation) * (v - position); var s = lossyScale; return new Vector3(q.x / s.x, q.y / s.y, q.z / s.z); } public Vector3 TransformDirection(Vector3 v) => rotation * v;
        public Vector3 forward { get => rotation * Vector3.forward; set => rotation = Quaternion.LookRotation(value); } public Vector3 right => rotation * Vector3.right; public Vector3 up => rotation * Vector3.up; public Vector3 eulerAngles { get => rotation.eulerAngles; set => rotation = Quaternion.Euler(value); } public Vector3 localEulerAngles { get => localRotation.eulerAngles; set => localRotation = Quaternion.Euler(value); }
        public int childCount => Kids.Count; public Transform GetChild(int i) => Kids[i]; public Transform Find(string n) { var t = this; foreach (var part in n.Split('/')) { t = t.Kids.FirstOrDefault(k => k.gameObject.name == part); if (t == null) break; } return t; } public Transform root => _p == null ? this : _p.root; public bool IsChildOf(Transform o) => this == o || _p != null && _p.IsChildOf(o); public void SetAsLastSibling() { var p = _p; p?.Kids.Remove(this); p?.Kids.Add(this); } public void SetPositionAndRotation(Vector3 p, Quaternion r) { position = p; rotation = r; } public void Rotate(float a, float b, float c) { localRotation = localRotation * Quaternion.Euler(a, b, c); } public System.Collections.IEnumerator GetEnumerator() => Kids.GetEnumerator(); public void LookAt(Vector3 p) => rotation = Quaternion.LookRotation(p - position); public void Translate(Vector3 v) => position += rotation * v;
    }
    public class GameObject : Object
    {
        public static readonly List<GameObject> All = new List<GameObject>(); static int _ids; public readonly int Id = ++_ids; public Transform[] Bones;   // a person's skeleton, in the order of Skeleton.Names
        public void Forget() { foreach (var k in transform.Kids.ToArray()) k.gameObject.Forget(); foreach (var c in Parts.OfType<MonoBehaviour>()) Call(c, "OnDestroy"); All.Remove(this); }
        public List<Component> Parts = new List<Component>(); public Transform transform; public bool activeSelf = true; public string tag = ""; public int layer; public string Model;   // Model: the file this came from
        public GameObject(string n) { name = n; transform = new Transform { gameObject = this }; Parts.Add(transform); All.Add(this); } public GameObject() : this("") { } public GameObject(string n, params Type[] t) : this(n) { }
        public T AddComponent<T>() where T : Component, new() { var c = new T(); c.gameObject = this; c.name = name; Parts.Add(c); if (c is MonoBehaviour) { Call(c, "Awake"); Call(c, "OnEnable"); } return c; }
        public T GetComponent<T>() where T : class => Parts.OfType<T>().FirstOrDefault(); public T[] GetComponentsInChildren<T>() where T : class { var l = new List<T>(); void go(GameObject g) { l.AddRange(g.Parts.OfType<T>()); foreach (var k in g.transform.Kids.ToArray()) go(k.gameObject); } go(this); return l.ToArray(); } public T[] GetComponentsInChildren<T>(bool b) where T : class => GetComponentsInChildren<T>(); public T GetComponentInChildren<T>() where T : class => GetComponentsInChildren<T>().FirstOrDefault();
        public void SetActive(bool on) => activeSelf = on; public bool activeInHierarchy { get { for (var t = transform; t != null; t = t.parent) if (!t.gameObject.activeSelf) return false; return true; } }
        public GameObject Copy()
        {
            var g = new GameObject(name) { Model = Model, activeSelf = activeSelf }; g.transform.localPosition = transform.localPosition; g.transform.localRotation = transform.localRotation; g.transform.localScale = transform.localScale;
            var f = GetComponent<MeshFilter>(); if (f != null) g.AddComponent<MeshFilter>().sharedMesh = f.sharedMesh;
            var r = GetComponent<Renderer>(); if (r != null) { var q = r is SkinnedMeshRenderer ? (Renderer)g.AddComponent<SkinnedMeshRenderer>() : g.AddComponent<MeshRenderer>(); q.sharedMaterials = r.sharedMaterials.ToArray(); q.enabled = r.enabled; q.shadowCastingMode = r.shadowCastingMode; }
            var made = new Dictionary<Transform, Transform> { { transform, g.transform } };
            foreach (var k in transform.Kids) { var c = k.gameObject.Copy(); c.transform.SetParent(g.transform, false); void pair(Transform x, Transform y) { made[x] = y; for (int i = 0; i < x.Kids.Count; i++) pair(x.Kids[i], y.Kids[i]); } pair(k, c.transform); }
            if (Bones != null) g.Bones = Bones.Select(x => made[x]).ToArray();
            return g;
        }
        public static GameObject CreatePrimitive(PrimitiveType t) { var g = new GameObject(t.ToString()) { Model = "*" + t }; g.AddComponent<MeshFilter>(); g.AddComponent<MeshRenderer>(); return g; }
        public static void Call(object c, string m) { for (var t = c.GetType(); t != null; t = t.BaseType) { var f = t.GetMethod(m, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null); if (f != null) { f.Invoke(c, null); return; } } }
    }
    public enum FogMode { Linear, Exponential, ExponentialSquared } public enum PrimitiveType { Cube, Sphere, Cylinder, Capsule, Plane, Quad } public enum LightType { Directional, Point, Spot } public enum LightShadows { None, Hard, Soft } public enum LightRenderMode { Auto, ForcePixel, ForceVertex } public enum ColorSpace { Gamma, Linear } public enum TextureWrapMode { Repeat, Clamp } public enum FilterMode { Point, Bilinear, Trilinear } public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight } public enum TextAlignment { Left, Center, Right } public enum FontStyle { Normal, Bold } public enum CameraClearFlags { Skybox, SolidColor } public enum TextureFormat { RGBA32, RGB24, Alpha8 }
    public class Collider : Component { public bool enabled; public bool isTrigger; } public class BoxCollider : Collider { public Vector3 size, center; }
    public class Mesh : Object { public Vector3[] vertices; public int[] triangles; public Vector2[] uv; public Vector3[] normals; public Color[] colors; public void RecalculateNormals() { } public void RecalculateBounds() { } public void Clear() { } public void MarkDynamic() { } public void SetVertices(List<Vector3> v) => vertices = v.ToArray(); public void SetTriangles(List<int> v, int s) => triangles = v.ToArray(); public void SetNormals(List<Vector3> v) { } public void SetUVs(int c, List<Vector2> v) => uv = v.ToArray(); public void SetColors(List<Color> v) { } }
    public class MeshFilter : Component { public Mesh sharedMesh; public Mesh mesh { get => sharedMesh; set => sharedMesh = value; } }
    public class Renderer : Component { public Material[] sharedMaterials = new Material[1]; public Material sharedMaterial { get => sharedMaterials[0]; set { for (int i = 0; i < sharedMaterials.Length; i++) sharedMaterials[i] = value; } } public Material material { get => sharedMaterial; set => sharedMaterial = value; } public Material[] materials { get => sharedMaterials; set => sharedMaterials = value; } public UnityEngine.Rendering.ShadowCastingMode shadowCastingMode; public bool receiveShadows, enabled = true; public Bounds bounds; public int sortingOrder; public void SetPropertyBlock(MaterialPropertyBlock b) { } }
    public class MeshRenderer : Renderer { } public class SkinnedMeshRenderer : Renderer { } public class MaterialPropertyBlock { public void SetColor(string n, Color c) { } }
    public class Shader : Object { public bool isSupported => true; public static readonly Dictionary<string, float> Globals = new Dictionary<string, float>(); public static void SetGlobalFloat(string n, float v) => Globals[n] = v; public static float Global(string n) => Globals.TryGetValue(n, out var v) ? v : 0f; public static Shader Find(string n) => n == "Standard" ? new Shader { name = n } : null; public static int PropertyToID(string n) => n.GetHashCode(); }
    public class Material : Object
    {
        public Color color = Color.white; public Texture mainTexture; public Color Shine = Color.black; public Texture ShineMap; public bool Glows; public int renderQueue; public Vector2 mainTextureScale, mainTextureOffset; public Shader shader; public bool enableInstancing;
        public Material(Shader s) { shader = s; } public Material(Material m) { color = m.color; mainTexture = m.mainTexture; shader = m.shader; Shine = m.Shine; ShineMap = m.ShineMap; Glows = m.Glows; SnowCover = m.SnowCover; } public bool HasProperty(string n) => n != "_BaseColor" && n != "_Smoothness"; public float SnowCover = 1f; public void SetFloat(string n, float v) { if (n == "_SnowCover") SnowCover = v; } public void SetInt(string n, int v) { } public void SetTexture(string n, Texture t) { if (n == "_EmissionMap") ShineMap = t; } public Texture GetTexture(string n) => n == "_EmissionMap" ? ShineMap : mainTexture; public void SetColor(string n, Color c) { if (n == "_EmissionColor") Shine = c; else color = c; } public void EnableKeyword(string n) { if (n == "_EMISSION") Glows = true; } public void DisableKeyword(string n) { if (n == "_EMISSION") Glows = false; } public void SetOverrideTag(string a, string b) { }
    }
    public class Texture : Object { public TextureWrapMode wrapMode; public int anisoLevel; public FilterMode filterMode; public int width = 1, height = 1; } public class Texture2D : Texture
    {
        public Color32[] Pixels;   // pictures made or read in code; bottom row first, as in Unity
        public Texture2D() { } public Texture2D(int a, int b) { width = a; height = b; } public Texture2D(int a, int b, TextureFormat f, bool m) : this(a, b) { }
        public void ReadPixels(Rect r, int x, int y) { } public void SetPixels(Color[] c) { } public void SetPixel(int x, int y, Color c) { } public void SetPixels32(Color32[] c) { Pixels = (Color32[])c.Clone(); } public Color32[] GetPixels32() => (Color32[])Pixels.Clone(); public void Apply() { } public void Apply(bool a, bool b) { }
        public bool LoadImage(byte[] file)
        {
            byte[] px = Png.Read(file, out int w, out int h); if (px == null) return false; width = w; height = h; Pixels = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int i = (y * w + x) * 4; Pixels[(h - 1 - y) * w + x] = new Color32(px[i], px[i + 1], px[i + 2], px[i + 3]); }
            return true;
        }
        public byte[] ToPng()
        {
            byte[] px = new byte[width * height * 4];
            for (int y = 0; y < height; y++) for (int x = 0; x < width; x++) { Color32 c = Pixels[(height - 1 - y) * width + x]; int i = (y * width + x) * 4; px[i] = c.r; px[i + 1] = c.g; px[i + 2] = c.b; px[i + 3] = c.a; }
            return Png.Write(px, width, height);
        }
        public static Texture2D whiteTexture = new Texture2D();
    }
    public class TextAsset : Object { public string text; public byte[] bytes; } public class Font : Object { public Material material = new Material((Shader)null); }
    public class TextMesh : Component { public string text; public TextAnchor anchor; public TextAlignment alignment; public float characterSize = 1, offsetZ, lineSpacing; public int fontSize; public Color color = Color.white; public Font font; public FontStyle fontStyle; }
    public class Light : Behaviour { public LightType type; public Color color = Color.white; public float intensity = 1, range = 10, spotAngle = 30, shadowStrength = 1, shadowBias, shadowNormalBias, bounceIntensity; public LightShadows shadows; public LightRenderMode renderMode; public int cullingMask; }
    public class Camera : Behaviour { public static Camera main; public static Action<Camera> OnRender; public void Render() => OnRender?.Invoke(this); public RenderTexture targetTexture; public int cullingMask; public bool orthographic; public float orthographicSize, nearClipPlane, farClipPlane, fieldOfView, aspect = 16f / 9; public CameraClearFlags clearFlags; public Color backgroundColor; public Ray ScreenPointToRay(Vector3 p) => default; public Vector3 WorldToScreenPoint(Vector3 p) => default; public Vector3 WorldToViewportPoint(Vector3 p) => default; }
    public struct Ray { public Vector3 origin, direction; public Vector3 GetPoint(float d) => origin + direction * d; } public class AudioListener : Behaviour { } public class Animator : Behaviour { public bool applyRootMotion; public object cullingMode; } public class AnimationClip : Object { public float length = 1, frameRate = 30; public float[][] Frames;   // per frame, per bone: local position and rotation (7 numbers)
        public void SampleAnimation(GameObject g, float t) { if (g.Bones == null || Frames == null) return; var f = Frames[Math.Min((int)(t * frameRate), Frames.Length - 1)]; for (int i = 0; i < g.Bones.Length; i++) Skeleton.Set(g.Bones[i], f, i * 7); }
    }
    public class ParticleSystem : Component { }
    public static class Debug { public static void Log(object o) => Console.WriteLine(o); public static void LogWarning(object o) => Console.WriteLine("WARNING " + o); public static void LogError(object o) => Console.WriteLine("ERROR " + o); public static void LogException(Exception o) => Console.WriteLine("ERROR " + o); }
    public static class Time { public static float time, deltaTime = .05f, unscaledDeltaTime = .05f, unscaledTime, timeScale = 1; public static int frameCount; }
    public static class Random { static System.Random r = new System.Random(5); public static float value => (float)r.NextDouble(); public static float Range(float a, float b) => a + (b - a) * value; public static int Range(int a, int b) => r.Next(a, b); public static void InitState(int s) => r = new System.Random(s); }
    public enum ShadowQuality { Disable, HardOnly, All } public enum ShadowResolution { Low, Medium, High, VeryHigh }
    public static class QualitySettings { public static float shadowDistance; public static int pixelLightCount, antiAliasing, shadowCascades; public static ColorSpace activeColorSpace = ColorSpace.Linear; public static object shadows, shadowResolution, shadowProjection; }
    public static class RenderSettings { public static UnityEngine.Rendering.AmbientMode ambientMode; public static Color ambientLight { get => ambientSkyColor; set => ambientSkyColor = value; } public static Color ambientSkyColor, ambientEquatorColor, ambientGroundColor, fogColor; public static bool fog; public static FogMode fogMode; public static float fogStartDistance, fogEndDistance; public static Material skybox; public static float ambientIntensity, reflectionIntensity; }
    public static class PlayerPrefs { public static int GetInt(string k, int d) => int.TryParse(Environment.GetEnvironmentVariable(k), out int v) ? v : d;   /* view_roof=0 view_walls=0 in front of the command */ public static void SetInt(string k, int v) { } public static bool HasKey(string k) => false; public static void Save() { } } public static class Application { public static string persistentDataPath = "/tmp"; public static bool isFocused = true, isPlaying = true; public static int targetFrameRate; } public static class Screen { public static int width = 1920, height = 1080; }
    public static class Input { public static bool GetKey(KeyCode k) => false; public static bool GetKeyDown(KeyCode k) => false; public static bool GetMouseButton(int i) => false; public static bool GetMouseButtonDown(int i) => false; public static bool GetMouseButtonUp(int i) => false; public static Vector3 mousePosition; public static Vector2 mouseScrollDelta; public static float GetAxis(string s) => 0; public static int touchCount = 0; } public enum KeyCode { None, Q, E, W, A, S, D, R, F, H, Home, UpArrow, DownArrow, LeftArrow, RightArrow, LeftShift, RightShift, Space, Escape, Plus, Minus, Equals, KeypadPlus, KeypadMinus }
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public class HeaderAttribute : Attribute { public HeaderAttribute(string s) { } } [AttributeUsage(AttributeTargets.All)] public class SerializeField : Attribute { } [AttributeUsage(AttributeTargets.All)] public class RangeAttribute : Attribute { public RangeAttribute(float a, float b) { } } [AttributeUsage(AttributeTargets.All)] public class TooltipAttribute : Attribute { public TooltipAttribute(string s) { } } [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public class RequireComponent : Attribute { public RequireComponent(Type t) { } } [AttributeUsage(AttributeTargets.All)] public class DefaultExecutionOrder : Attribute { public DefaultExecutionOrder(int t) { } }
    public static class Resources
    {
        public static string Root; static readonly Dictionary<string, Object> Seen = new Dictionary<string, Object>();
        public static T Load<T>(string p) where T : Object
        {
            string key = typeof(T).Name + p; if (Seen.TryGetValue(key, out var o)) return (T)o; string f = Path.Combine(Root, p); Object r = null; if (typeof(T) == typeof(Shader) && File.Exists(f + ".shader")) r = new Shader { name = p };
            if (typeof(T) == typeof(GameObject) && File.Exists(f + ".fbx")) { var g = new GameObject(Path.GetFileName(p)) { Model = p }; GameObject.All.Remove(g); var m = g.AddComponent<MeshRenderer>(); m.sharedMaterials = (p.StartsWith("Art/Own/") ? new[] { "Own", "Tint", "Glow", "Window" } : p.StartsWith("Art/People/") ? new[] { "Skin", "Hair", "Top", "Bottom", "Shoes", "Hat", "Apron", "Accent", "Eyes", "Cheek", "Frame" } : new[] { "x" }).Select(n => new Material((Shader)null) { name = n }).ToArray(); if (p.StartsWith("Art/People/")) Skeleton.Give(g); r = g; }
            else if (typeof(T) == typeof(Texture2D) && File.Exists(f + ".png")) r = new Texture2D { name = p }; else if (typeof(T) == typeof(TextAsset)) foreach (var e in new[] { ".json", ".txt", ".bytes" }) if (File.Exists(f + e)) r = new TextAsset { text = e == ".bytes" ? "" : File.ReadAllText(f + e), bytes = File.ReadAllBytes(f + e) };
            Seen[key] = r; return (T)r;
        }
        public static T[] LoadAll<T>(string p) where T : Object => typeof(T) != typeof(AnimationClip) ? new T[0] : Skeleton.Clips(Path.GetFileName(p)).Cast<T>().ToArray(); public static T GetBuiltinResource<T>(string p) where T : Object, new() => new T();
    }
}
namespace UnityEngine.Rendering { public enum ShadowCastingMode { Off, On, TwoSided, ShadowsOnly } public enum AmbientMode { Skybox, Trilight, Flat = 3 } public static class GraphicsSettings { public static object currentRenderPipeline, defaultRenderPipeline, renderPipelineAsset; } public enum CompareFunction { Always, LessEqual } public enum IndexFormat { UInt16, UInt32 } }
namespace UnityEngine.EventSystems { public class EventSystem { public static EventSystem current; public bool IsPointerOverGameObject() => false; } }
namespace UnityEngine
{
    /// <summary>The skeleton and the clips, from the cache bones.py wrote.</summary>
    public static class Skeleton
    {
        public static string Cache; public static string[] Names; static int[] _parents; static float[][] _rest; static Newtonsoft.Json.Linq.JObject _data;
        static Newtonsoft.Json.Linq.JObject Data
        {
            get
            {
                if (_data != null) return _data;
                _data = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(Cache)); Names = _data["bones"].ToObject<string[]>(); _parents = _data["parents"].ToObject<int[]>(); _rest = _data["rest"].ToObject<float[][]>(); return _data;
            }
        }
        public static void Set(Transform t, float[] v, int at) { t.localPosition = new Vector3(v[at], v[at + 1], v[at + 2]); t.localRotation = new Quaternion(v[at + 3], v[at + 4], v[at + 5], v[at + 6]); }
        public static void Give(GameObject model)
        {
            _ = Data; var arm = new GameObject("Rig_Medium"); arm.transform.SetParent(model.transform, false); GameObject.All.Remove(arm); model.Bones = new Transform[Names.Length];
            for (int i = 0; i < Names.Length; i++) { var b = new GameObject(Names[i]); GameObject.All.Remove(b); b.transform.SetParent(_parents[i] < 0 ? arm.transform : model.Bones[_parents[i]], false); Set(b.transform, _rest[i], 0); model.Bones[i] = b.transform; }
        }
        public static IEnumerable<AnimationClip> Clips(string file)
        {
            var list = Data["files"][file]; if (list == null) return new AnimationClip[0];
            return list.Select(n => { var c = Data["clips"][file + "/" + (string)n]; return new AnimationClip { name = (string)n, length = (float)c["length"], Frames = c["frames"].ToObject<float[][]>() }; }).ToArray();
        }
    }
}
namespace UnityEngine.Playables
{
    public enum DirectorUpdateMode { DSPClock, GameTime, UnscaledGameTime, Manual } public enum PlayState { Paused, Playing }
    public sealed class Node { public double Time, Speed = 1, Duration = double.MaxValue; public bool Playing = true, Gone; public AnimationClip Clip; public Node[] In = new Node[0]; public float[] Weight = new float[0]; }
    public interface IPlayable { Node Node { get; } }
    public struct Playable : IPlayable { public Node Node { get; set; } public bool IsValid() => Node != null && !Node.Gone; }
    public static class PlayableExtensions
    {
        public static bool IsValid<T>(this T p) where T : struct, IPlayable => p.Node != null && !p.Node.Gone;
        public static void SetSpeed<T>(this T p, double v) where T : struct, IPlayable => p.Node.Speed = v; public static double GetSpeed<T>(this T p) where T : struct, IPlayable => p.Node.Speed;
        public static void SetTime<T>(this T p, double v) where T : struct, IPlayable => p.Node.Time = v; public static double GetTime<T>(this T p) where T : struct, IPlayable => p.Node.Time;
        public static void SetDuration<T>(this T p, double v) where T : struct, IPlayable => p.Node.Duration = v; public static double GetDuration<T>(this T p) where T : struct, IPlayable => p.Node.Duration;
        public static void Play<T>(this T p) where T : struct, IPlayable => p.Node.Playing = true; public static void Pause<T>(this T p) where T : struct, IPlayable => p.Node.Playing = false; public static PlayState GetPlayState<T>(this T p) where T : struct, IPlayable => p.Node.Playing ? PlayState.Playing : PlayState.Paused;
        public static void SetInputWeight<T>(this T p, int i, float w) where T : struct, IPlayable => p.Node.Weight[i] = w; public static float GetInputWeight<T>(this T p, int i) where T : struct, IPlayable => p.Node.Weight[i];
        public static int GetInputCount<T>(this T p) where T : struct, IPlayable => p.Node.In.Length; public static Playable GetInput<T>(this T p, int i) where T : struct, IPlayable => new Playable { Node = p.Node.In[i] };
        public static void Destroy<T>(this T p) where T : struct, IPlayable => p.Node.Gone = true;
    }
    public sealed class Graph { public bool Playing, Gone; public Animator Target; public Node Source; }
    public struct PlayableGraph
    {
        public static readonly List<Graph> All = new List<Graph>(); public Graph G;
        public static PlayableGraph Create(string n = null) { var g = new PlayableGraph { G = new Graph() }; All.Add(g.G); return g; }
        public bool IsValid() => G != null && !G.Gone; public void SetTimeUpdateMode(DirectorUpdateMode m) { } public void Play() => G.Playing = true; public void Stop() => G.Playing = false; public bool IsPlaying() => G.Playing;
        public void Destroy() { G.Gone = true; All.Remove(G); } public void DestroyPlayable<T>(T p) where T : struct, IPlayable => p.Node.Gone = true; public void DestroySubgraph<T>(T p) where T : struct, IPlayable => p.Node.Gone = true;
        public bool Connect<T, U>(T from, int fromPort, U to, int port) where T : struct, IPlayable where U : struct, IPlayable { to.Node.In[port] = from.Node; return true; }
        public void Disconnect<T>(T p, int port) where T : struct, IPlayable => p.Node.In[port] = null;
        public void Evaluate() => Evaluate(0f); public void Evaluate(float dt) => Step(G, dt);
        /// <summary>What Unity does between Update and LateUpdate: every playing graph moves on and poses its bones.</summary>
        public static void RunAll(float dt) { foreach (Graph g in All) if (g.Playing && g.Target != null && g.Target.gameObject.activeInHierarchy) Step(g, dt); }
        static readonly List<(Node, float)> Mix = new List<(Node, float)>();
        static void Step(Graph g, float dt)
        {
            Mix.Clear(); Walk(g.Source, dt, 1f); Transform[] bones = g.Target?.gameObject.Bones; float total = 0; foreach (var (_, w) in Mix) total += w; if (bones == null || total <= 1e-5f) return;
            float[] v = new float[bones.Length * 7];
            foreach (var (n, weight) in Mix)
            {
                float w = weight / total; AnimationClip c = n.Clip; float f = (float)Math.Clamp(n.Time, 0, c.length) * c.frameRate; int i = Math.Min((int)f, c.Frames.Length - 1), j = Math.Min(i + 1, c.Frames.Length - 1); float k = Mathf.Clamp01(f - i); float[] a = c.Frames[i], b = c.Frames[j];
                for (int o = 0; o < v.Length; o += 7)
                {
                    for (int q = 0; q < 3; q++) v[o + q] += Mathf.Lerp(a[o + q], b[o + q], k) * w;
                    Quaternion r = Quaternion.Slerp(new Quaternion(a[o + 3], a[o + 4], a[o + 5], a[o + 6]), new Quaternion(b[o + 3], b[o + 4], b[o + 5], b[o + 6]), k);
                    float s = r.x * v[o + 3] + r.y * v[o + 4] + r.z * v[o + 5] + r.w * v[o + 6] < 0 ? -w : w; v[o + 3] += r.x * s; v[o + 4] += r.y * s; v[o + 5] += r.z * s; v[o + 6] += r.w * s;
                }
            }
            for (int i = 0; i < bones.Length; i++) { int o = i * 7; Quaternion r = Quaternion.Normalize(new Quaternion(v[o + 3], v[o + 4], v[o + 5], v[o + 6])); bones[i].localPosition = new Vector3(v[o], v[o + 1], v[o + 2]); bones[i].localRotation = r; }
        }
        static void Walk(Node n, float dt, float weight)
        {
            if (n == null || n.Gone) return;
            if (n.Playing) n.Time += dt * n.Speed; else dt = 0;
            dt *= (float)n.Speed;
            if (n.Clip != null) { if (weight > 0) Mix.Add((n, weight)); return; }
            for (int i = 0; i < n.In.Length; i++) Walk(n.In[i], dt, weight * n.Weight[i]);
        }
    }
}
namespace UnityEngine.Animations
{
    using UnityEngine.Playables;
    public struct AnimationPlayableOutput
    {
        Graph _g; public static AnimationPlayableOutput Create(PlayableGraph g, string n, Animator a) { g.G.Target = a; return new AnimationPlayableOutput { _g = g.G }; }
        public void SetSourcePlayable<T>(T p) where T : struct, IPlayable => _g.Source = p.Node;
    }
    public struct AnimationMixerPlayable : IPlayable
    {
        public Node Node { get; private set; } public static implicit operator Playable(AnimationMixerPlayable p) => new Playable { Node = p.Node };
        public static AnimationMixerPlayable Create(PlayableGraph g, int n = 0, bool normalize = false) => new AnimationMixerPlayable { Node = new Node { In = new Node[n], Weight = new float[n] } };
    }
    public struct AnimationClipPlayable : IPlayable
    {
        public Node Node { get; private set; } public static implicit operator Playable(AnimationClipPlayable p) => new Playable { Node = p.Node };
        public static AnimationClipPlayable Create(PlayableGraph g, AnimationClip c) => new AnimationClipPlayable { Node = new Node { Clip = c } };
        public AnimationClip GetAnimationClip() => Node.Clip; public void SetApplyFootIK(bool on) { } public void SetApplyPlayableIK(bool on) { }
    }
}
