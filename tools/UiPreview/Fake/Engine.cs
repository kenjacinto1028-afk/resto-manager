// The few UnityEngine names the UI code touches. Add members here when a build fails.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace UnityEngine
{
    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero { get { return new Vector2(0, 0); } }
        public static Vector2 one { get { return new Vector2(1, 1); } }
        public static Vector2 operator +(Vector2 a, Vector2 b) { return new Vector2(a.x + b.x, a.y + b.y); }
        public static Vector2 operator -(Vector2 a, Vector2 b) { return new Vector2(a.x - b.x, a.y - b.y); }
        public static Vector2 operator *(Vector2 a, float f) { return new Vector2(a.x * f, a.y * f); }
        public float magnitude { get { return (float)Math.Sqrt(x * x + y * y); } }
        public static float Distance(Vector2 a, Vector2 b) { return (a - b).magnitude; }
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero { get { return new Vector3(); } }
        public static Vector3 one { get { return new Vector3(1, 1, 1); } }
    }

    public struct Vector2Int
    {
        public int x, y;
        public Vector2Int(int x, int y) { this.x = x; this.y = y; }
    }

    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float width, float height) { this.x = x; this.y = y; this.width = width; this.height = height; }
        public float xMin { get { return x; } }
        public float yMin { get { return y; } }
        public float xMax { get { return x + width; } }
        public float yMax { get { return y + height; } }
        public Vector2 position { get { return new Vector2(x, y); } }
        public Vector2 size { get { return new Vector2(width, height); } }
        public Vector2 center { get { return new Vector2(x + width / 2, y + height / 2); } }
        public bool Contains(Vector2 p) { return p.x >= x && p.x < xMax && p.y >= y && p.y < yMax; }
    }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white { get { return new Color(1, 1, 1); } }
        public static Color black { get { return new Color(0, 0, 0); } }
        public static Color clear { get { return new Color(0, 0, 0, 0); } }
        public static Color gray { get { return new Color(.5f, .5f, .5f); } }
        public static Color Lerp(Color a, Color b, float t)
        {
            t = Mathf.Clamp01(t);
            return new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a + (b.a - a.a) * t);
        }
        public static Color operator *(Color c, float f) { return new Color(c.r * f, c.g * f, c.b * f, c.a * f); }
        private static int B(float v) { return Mathf.RoundToInt(Mathf.Clamp01(v) * 255); }
        public string Css() { return FormattableString.Invariant($"rgba({B(r)},{B(g)},{B(b)},{Mathf.Clamp01(a):0.###})"); }
        public static Color HSVToRGB(float h, float s, float v)
        {
            Func<float, float> f = n => { float k = (n + h * 6) % 6; return v - v * s * Mathf.Max(0, Mathf.Min(Mathf.Min(k, 4 - k), 1)); };
            return new Color(f(5), f(3), f(1));
        }
        public static implicit operator Color(Color32 c) { return new Color(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f); }
    }

    public struct Color32
    {
        public byte r, g, b, a;
        public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static implicit operator Color32(Color c) { return new Color32((byte)(c.r * 255), (byte)(c.g * 255), (byte)(c.b * 255), (byte)(c.a * 255)); }
    }

    public static class ColorUtility
    {
        public static bool TryParseHtmlString(string s, out Color c)
        {
            c = Color.white;
            if (s == null || s.Length < 7 || s[0] != '#') return false;
            Func<int, float> h = i => Convert.ToInt32(s.Substring(i, 2), 16) / 255f;
            c = new Color(h(1), h(3), h(5), s.Length >= 9 ? h(7) : 1f);
            return true;
        }
    }

    public static class Mathf
    {
        public static float Sqrt(float a) { return (float)System.Math.Sqrt(a); }
        public static float Abs(float v) { return Math.Abs(v); }
        public static float MoveTowards(float a, float b, float d) { return Math.Abs(b - a) <= d ? b : a + Math.Sign(b - a) * d; }
        public static int Abs(int v) { return Math.Abs(v); }
        public static float Min(float a, float b) { return Math.Min(a, b); }
        public static int Min(int a, int b) { return Math.Min(a, b); }
        public static float Max(float a, float b) { return Math.Max(a, b); }
        public static int Max(int a, int b) { return Math.Max(a, b); }
        public static float Clamp(float v, float a, float b) { return v < a ? a : v > b ? b : v; }
        public static int Clamp(int v, int a, int b) { return v < a ? a : v > b ? b : v; }
        public static float Clamp01(float v) { return Clamp(v, 0f, 1f); }
        public static int RoundToInt(float v) { return (int)Math.Round(v); }
        public static int FloorToInt(float v) { return (int)Math.Floor(v); }
        public static int CeilToInt(float v) { return (int)Math.Ceiling(v); }
        public static float Floor(float v) { return (float)Math.Floor(v); }
        public static float Ceil(float v) { return (float)Math.Ceiling(v); }
        public static float Round(float v) { return (float)Math.Round(v); }
        public static float Lerp(float a, float b, float t) { return a + (b - a) * Clamp01(t); }
        public static float InverseLerp(float a, float b, float v) { return a == b ? 0f : Clamp01((v - a) / (b - a)); }
        public static float Sin(float v) { return (float)Math.Sin(v); }
        public static float Cos(float v) { return (float)Math.Cos(v); }
        public static float Pow(float a, float b) { return (float)Math.Pow(a, b); }
        public const float PI = (float)Math.PI;
    }

    /// <summary>Fake clock: the preview moves it by hand.</summary>
    public static class Time
    {
        public static float unscaledTime, unscaledDeltaTime, deltaTime;
        public static float time { get { return unscaledTime; } }
        public static float realtimeSinceStartup { get { return unscaledTime; } }
        public static int frameCount;
    }

    /// <summary>Warnings and errors are remembered: they make the run fail.</summary>
    public static class Debug
    {
        public static readonly List<string> Problems = new List<string>();
        private static void Add(string s) { lock (Problems) { if (!Problems.Contains(s)) { Problems.Add(s); Console.Error.WriteLine(s); } } }
        public static void Log(object o) { Console.WriteLine(o); }
        public static void LogWarning(object o) { Add("WARNING " + o); }
        public static void LogError(object o) { Add("ERROR " + o); }
        public static void LogException(Exception e) { Add("EXCEPTION " + e); }
    }

    public class Object
    {
        public string name = "";
        public static void Destroy(Object o) { }
        public static void DontDestroyOnLoad(Object o) { }
    }

    public class ScriptableObject : Object
    {
        public static T CreateInstance<T>() where T : ScriptableObject, new() { return new T(); }
    }

    public class Component : Object
    {
        public GameObject gameObject;
        public Transform transform { get { return gameObject.transform; } }
        public T GetComponent<T>() where T : class { return gameObject == null ? null : gameObject.GetComponent<T>(); }
    }

    public class Behaviour : Component { public bool enabled = true; }

    public class MonoBehaviour : Behaviour
    {
        /// <summary>Calls a Unity message (Awake, Start, Update...) if the script has it.</summary>
        public void Send(string message)
        {
            MethodInfo m = GetType().GetMethod(message, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
            if (m != null) m.Invoke(this, null);
        }
    }

    public class Transform : Component
    {
        public void SetParent(Transform p, bool keepWorld = true) { }
        public Vector3 position, localPosition, localScale, localRotation;
        public Transform parent;
    }

    public class GameObject : Object
    {
        private readonly List<Component> _parts = new List<Component>();
        private readonly Transform _transform;
        public GameObject(string name = "") { this.name = name; _transform = new Transform { gameObject = this }; }
        public new Transform transform { get { return _transform; } }
        public bool activeSelf { get; private set; } = true;
        public void SetActive(bool on) { activeSelf = on; }
        public T AddComponent<T>() where T : Component, new()
        {
            T c = new T { gameObject = this };
            _parts.Add(c);
            if (c is MonoBehaviour mb) mb.Send("Awake");
            return c;
        }
        public T GetComponent<T>() where T : class
        {
            foreach (Component c in _parts) if (c is T t) return t;
            return null;
        }
    }

    public class Camera : Behaviour
    {
        public static Camera main { get { return null; } }   // no 3D world: name tags and bubbles stay hidden
        public float fieldOfView;
        public Vector3 WorldToViewportPoint(Vector3 v) { return v; }
        public Vector3 WorldToScreenPoint(Vector3 v) { return v; }
    }

    public class Texture : Object { public int width = 64, height = 64; }

    public class Font : Object { public string path; }
    public class TextAsset : Object { public string text; public byte[] bytes; }
    public enum ScaleMode { StretchToFill, ScaleAndCrop, ScaleToFit }

    public static class Resources
    {
        public static string Root;   // Assets/_Game/Resources

        public static T Load<T>(string path) where T : Object
        {
            string file = Find(path, typeof(T) == typeof(Texture2D) ? new[] { ".png", ".jpg" }
                : typeof(T) == typeof(Font) ? new[] { ".ttf", ".otf" }
                : typeof(T) == typeof(UIElements.StyleSheet) ? new[] { ".uss" }
                : typeof(T) == typeof(UIElements.ThemeStyleSheet) ? new[] { ".tss" }
                : typeof(T) == typeof(TextAsset) ? new[] { ".json", ".txt", ".bytes" } : new string[0]);
            if (file == null) return null;
            object o = null;
            if (typeof(T) == typeof(Texture2D)) o = new Texture2D { path = file };
            else if (typeof(T) == typeof(Font)) o = new Font { path = file };
            else if (typeof(T) == typeof(UIElements.StyleSheet)) o = new UIElements.StyleSheet { path = file };
            else if (typeof(T) == typeof(UIElements.ThemeStyleSheet)) o = new UIElements.ThemeStyleSheet { path = file };
            else if (typeof(T) == typeof(TextAsset)) o = new TextAsset { text = File.ReadAllText(file), bytes = File.ReadAllBytes(file) };
            if (o != null) ((Object)o).name = Path.GetFileNameWithoutExtension(file);
            return (T)o;
        }

        private static string Find(string path, string[] ext)
        {
            foreach (string e in ext) { string f = Path.Combine(Root, path + e); if (File.Exists(f)) return f; }
            return null;
        }

        public static T GetBuiltinResource<T>(string path) where T : Object { return null; }
    }

    public static class Application
    {
        public static string persistentDataPath = "";
        public static bool isEditor = false;
        public static void Quit() { }
        public static void OpenURL(string u) { }
    }

    public static class Screen
    {
        public static int width = 1600, height = 900;
        public static bool fullScreen = true;
        public static Resolution currentResolution { get { return new Resolution { width = width, height = height }; } }
        public static void SetResolution(int w, int h, FullScreenMode mode) { fullScreen = mode != FullScreenMode.Windowed; }
    }
    public struct Resolution { public int width, height; }
    public enum FullScreenMode { FullScreenWindow, Windowed }
    public static class QualitySettings { public static int vSyncCount = 1, antiAliasing, shadowCascades; public static ShadowQuality shadows; public static ShadowResolution shadowResolution; }
    public enum ShadowQuality { Disable, All }
    public enum ShadowResolution { Medium, VeryHigh }
    public enum EventType { KeyDown }

    public static class PlayerPrefs
    {
        private static readonly Dictionary<string, object> D = new Dictionary<string, object>();
        public static int GetInt(string k, int d = 0) { return D.TryGetValue(k, out object v) ? (int)v : d; }
        public static float GetFloat(string k, float d = 0) { return D.TryGetValue(k, out object v) ? (float)v : d; }
        public static string GetString(string k, string d = "") { return D.TryGetValue(k, out object v) ? (string)v : d; }
        public static void SetInt(string k, int v) { D[k] = v; }
        public static void SetFloat(string k, float v) { D[k] = v; }
        public static void SetString(string k, string v) { D[k] = v; }
        public static bool HasKey(string k) { return D.ContainsKey(k); }
        public static void Save() { }
    }

    public enum KeyCode { None,Return,KeypadEnter,Escape,Backspace,Space,Tab,UpArrow,DownArrow,LeftArrow,RightArrow,Home,F12,LeftShift,RightShift,LeftControl,RightControl,BackQuote,Minus,Equals,LeftBracket,RightBracket,Semicolon,Quote,Comma,Period,Slash,Backslash,A,B,C,D,E,F,G,H,I,J,K,L,M,N,O,P,Q,R,S,T,U,V,W,X,Y,Z,Alpha0,Alpha1,Alpha2,Alpha3,Alpha4,Alpha5,Alpha6,Alpha7,Alpha8,Alpha9,Keypad0,Keypad1,Keypad2,Keypad3,Keypad4,Keypad5,Keypad6,Keypad7,Keypad8,Keypad9 }
    public class Event { public KeyCode keyCode; public EventType type; public void Use() { } }
}
