// A minimal FAKE UnityEngine: only the names our scripts use, with empty bodies, so the Unity scripts can be
// type-checked outside Unity (dotnet build tools/UnityTypeCheck). It never runs. If a script starts using a new
// Unity name, add it here with the same signature as real Unity.
using System;
namespace UnityEngine
{
    public class Object { public string name; public static void Destroy(Object o) { } public static void DontDestroyOnLoad(Object o) { } public static T FindObjectOfType<T>() where T : Object { return null; } public static T FindFirstObjectByType<T>() where T : Object { return null; } public static T Instantiate<T>(T original) where T : Object { return original; } }
    public class Component : Object { public GameObject gameObject; public Transform transform; public T GetComponent<T>() { return default(T); } }
    public class Behaviour : Component { public bool enabled; }
    public class MonoBehaviour : Behaviour { }
    public sealed class GameObject : Object
    {
        public GameObject() { } public GameObject(string n) { }
        public Transform transform; public bool activeSelf; public void SetActive(bool v) { }
        public T AddComponent<T>() where T : Component { return null; } public T GetComponent<T>() { return default(T); }
        public static GameObject CreatePrimitive(PrimitiveType t) { return null; } public T[] GetComponentsInChildren<T>() { return null; } public T GetComponentInChildren<T>() { return default(T); }
        public int layer; public string tag;
    }
    public class Transform : Component, System.Collections.IEnumerable
    {
        public Vector3 position, localPosition, localScale, eulerAngles, localEulerAngles, forward, right, up; public Quaternion rotation, localRotation;
        public Transform parent; public int childCount;
        public void SetParent(Transform p, bool w) { } public void SetParent(Transform p) { } public Transform GetChild(int i) { return null; }
        public void LookAt(Vector3 v) { } public void Rotate(float x, float y, float z) { } public void RotateAround(Vector3 a, Vector3 b, float c) { }
        public System.Collections.IEnumerator GetEnumerator() { return null; }
        public Vector3 TransformDirection(Vector3 v) { return v; }
    }
    public class Renderer : Component { public Material sharedMaterial, material; public Material[] sharedMaterials; public Bounds bounds; public bool enabled; public Rendering.ShadowCastingMode shadowCastingMode; public bool receiveShadows; }
    public class MeshRenderer : Renderer { }
    public class Collider : Component { }
    public class Light : Behaviour { public LightType type; public Color color; public float intensity, shadowStrength, range; public LightShadows shadows; }
    public class AudioListener : Behaviour { }
    public enum LightType { Directional, Point, Spot }
    public enum LightShadows { None, Hard, Soft }
    public class Camera : Behaviour
    {
        public static Camera main; public bool orthographic; public float orthographicSize, fieldOfView, nearClipPlane, farClipPlane; public Color backgroundColor; public CameraClearFlags clearFlags;
        public Vector3 WorldToScreenPoint(Vector3 v) { return v; } public Ray ScreenPointToRay(Vector3 v) { return new Ray(); }
    }
    public enum CameraClearFlags { Skybox, SolidColor, Depth, Nothing }
    public struct Ray { public Vector3 origin, direction; }
    public class Material : Object { public Material(Shader s) { } public Material(Material m) { } public Color color; public Texture mainTexture; public bool HasProperty(string n) { return false; } public void SetColor(string n, Color c) { } public void SetFloat(string n, float f) { } public void EnableKeyword(string k) { } public Shader shader; public int renderQueue; }
    public class Shader : Object { public static Shader Find(string n) { return null; } }
    public class Texture : Object { public int width, height; }
    public class Texture2D : Texture { public static Texture2D whiteTexture; public Texture2D(int w, int h) { } public void SetPixel(int x, int y, Color c) { } public void Apply() { } }
    public struct Bounds { public Vector3 center, size; public Bounds(Vector3 center, Vector3 size) { this.center = center; this.size = size; } public void Encapsulate(Bounds bounds) { } }
    public class TextAsset : Object { public string text; }
    public static class Resources { public static T Load<T>(string path) where T : Object { return null; } public static T[] LoadAll<T>(string path) where T : Object { return null; } }
    public static class ColorUtility { public static bool TryParseHtmlString(string htmlString, out Color color) { color = default(Color); return false; } }
    public static class PlayerPrefs { public static float GetFloat(string key, float defaultValue) { return defaultValue; } public static void SetFloat(string key, float value) { } }
    public class AudioClip : Object { public float length { get { return 0; } } }  // read-only in Unity
    public class AudioSource : Behaviour { public AudioClip clip; public bool loop, playOnAwake; public bool isPlaying { get { return false; } } public float volume, spatialBlend, time; public void Play() { } public void Stop() { } public void PlayOneShot(AudioClip clip, float volumeScale = 1.0F) { } }
    public class Motion : Object { }
    public class AnimationClip : Motion { public float length { get { return 0; } } }  // read-only in Unity
    public class Animator : Behaviour { public bool applyRootMotion; }
    public enum PrimitiveType { Sphere, Capsule, Cylinder, Cube, Plane, Quad }
    public struct Color
    {
        public float r, g, b, a; public Color(float r, float g, float b) { this.r = r; this.g = g; this.b = b; a = 1; } public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white, black, gray, grey, red, green, blue, yellow, clear, cyan, magenta;
        public static Color Lerp(Color a, Color b, float t) { return a; } public static Color HSVToRGB(float h, float s, float v) { return white; }
        public static Color operator *(Color a, float b) { return a; }
    }
    public struct Vector2 { public float x, y; public Vector2(float x, float y) { this.x = x; this.y = y; } public static Vector2 zero; public static float Distance(Vector2 a, Vector2 b) { return 0; } public float magnitude { get { return 0; } } public float sqrMagnitude { get { return 0; } } public static Vector2 operator +(Vector2 a, Vector2 b) { return a; } public static Vector2 operator -(Vector2 a, Vector2 b) { return a; } public static Vector2 operator *(Vector2 a, float b) { return a; } }
    public struct Vector3
    {
        public float x, y, z; public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero, one, up, forward, right, down, back, left; public float magnitude { get { return 0; } } public float sqrMagnitude { get { return 0; } } public Vector3 normalized { get { return this; } }
        public static Vector3 operator +(Vector3 a, Vector3 b) { return a; } public static Vector3 operator -(Vector3 a, Vector3 b) { return a; } public static Vector3 operator -(Vector3 a) { return a; }
        public static Vector3 operator *(Vector3 a, float b) { return a; } public static Vector3 operator *(float b, Vector3 a) { return a; } public static Vector3 operator /(Vector3 a, float b) { return a; }
        public static implicit operator Vector2(Vector3 v) { return new Vector2(v.x, v.y); }
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) { return a; } public static float Distance(Vector3 a, Vector3 b) { return 0; } public static Vector3 ProjectOnPlane(Vector3 a, Vector3 b) { return a; }
        public static Vector3 MoveTowards(Vector3 a, Vector3 b, float d) { return a; } public static Vector3 Scale(Vector3 a, Vector3 b) { return a; }
    }
    public struct Quaternion { public static Quaternion identity; public static Quaternion Euler(float x, float y, float z) { return identity; } public static Quaternion Euler(Vector3 v) { return identity; } public static Vector3 operator *(Quaternion q, Vector3 v) { return v; } public static Quaternion operator *(Quaternion a, Quaternion b) { return a; } public static Quaternion LookRotation(Vector3 f) { return identity; } public static Quaternion Slerp(Quaternion a, Quaternion b, float t) { return a; } public static Quaternion AngleAxis(float a, Vector3 v) { return identity; } public Vector3 eulerAngles { get { return Vector3.zero; } } }
    public struct Rect { public float x, y, width, height, xMin, xMax, yMin, yMax; public Rect(float x, float y, float w, float h) { this.x = x; this.y = y; width = w; height = h; xMin = x; yMin = y; xMax = x + w; yMax = y + h; } public bool Contains(Vector2 p) { return false; } public Vector2 center { get { return Vector2.zero; } } }
    public static class Mathf
    {
        public const float PI = 3.14159f, Deg2Rad = 0.0174f, Rad2Deg = 57.29f, Infinity = float.PositiveInfinity;
        public static float Clamp(float v, float a, float b) { return v; } public static int Clamp(int v, int a, int b) { return v; } public static float Clamp01(float v) { return v; }
        public static float Max(float a, float b) { return a; } public static float Max(params float[] a) { return 0; } public static int Max(int a, int b) { return a; } public static float Min(float a, float b) { return a; } public static int Min(int a, int b) { return a; }
        public static int RoundToInt(float f) { return 0; } public static int FloorToInt(float f) { return 0; } public static int CeilToInt(float f) { return 0; } public static float Round(float f) { return f; } public static float Ceil(float f) { return f; } public static float Floor(float f) { return f; }
        public static float Abs(float f) { return f; } public static int Abs(int f) { return f; } public static float Sin(float f) { return f; } public static float Cos(float f) { return f; } public static float Atan2(float y, float x) { return y; } public static float Sqrt(float f) { return f; } public static float Pow(float a, float b) { return a; }
        public static float SmoothStep(float from, float to, float t) { return from; } public static float Lerp(float a, float b, float t) { return a; } public static float LerpAngle(float a, float b, float t) { return a; } public static float MoveTowards(float a, float b, float d) { return a; } public static float SmoothDamp(float a, float b, ref float v, float t) { return a; } public static float Repeat(float t, float l) { return t; } public static float DeltaAngle(float a, float b) { return a; } public static float Exp(float f) { return f; } public static float PingPong(float t, float l) { return t; } public static float Sign(float f) { return f; } public static bool Approximately(float a, float b) { return true; } public static float InverseLerp(float a, float b, float v) { return a; } public static float Log(float f) { return f; }
    }
    public static class Time { public static float deltaTime, unscaledDeltaTime, time, unscaledTime, timeScale; public static int frameCount; }
    public static class Screen { public static int width, height; }
    public static class Application { public static string persistentDataPath; public static int targetFrameRate; public static bool runInBackground; public static string version; public static void Quit() { } }
    public static class Debug { public static void Log(object o) { } public static void LogWarning(object o) { } public static void LogError(object o) { } public static void LogException(Exception e) { } }
    public static class QualitySettings { public static int vSyncCount; public static float shadowDistance; }
    public static class RenderSettings { public static Color ambientLight, ambientSkyColor, ambientEquatorColor, ambientGroundColor, fogColor; public static Rendering.AmbientMode ambientMode; public static bool fog; public static float fogDensity, fogStartDistance, fogEndDistance; public static FogMode fogMode; }
    public enum FogMode { Linear, Exponential, ExponentialSquared }
    public enum KeyCode { None, Space, Escape, Return, Tab, Backspace, A, B, C, D, E, F, G, H, I, J, K, L, M, N, O, P, Q, R, S, T, U, V, W, X, Y, Z, Alpha0, Alpha1, Alpha2, Alpha3, Alpha4, Alpha5, Alpha6, Alpha7, Alpha8, Alpha9, Keypad0, Keypad1, Keypad2, Keypad3, Keypad4, Keypad5, LeftArrow, RightArrow, UpArrow, DownArrow, LeftShift, RightShift, Plus, Minus, Equals, KeypadPlus, KeypadMinus, PageUp, PageDown, Home, End }
    public enum EventType { MouseDown, MouseUp, MouseMove, MouseDrag, KeyDown, KeyUp, ScrollWheel, Repaint, Layout, DragUpdated, DragPerform, Ignore, Used }
    public class Event { public static Event current; public EventType type; public KeyCode keyCode; public Vector2 mousePosition, delta; public int button; public bool shift, control, alt, command; public char character; public void Use() { } public bool isKey, isMouse; }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum FontStyle { Normal, Bold, Italic, BoldAndItalic }
    public class GUIStyleState { public Color textColor; public Texture2D background; }
    public class RectOffset { public RectOffset() { } public RectOffset(int l, int r, int t, int b) { } public int left, right, top, bottom; }
    public class GUIStyle { public GUIStyle() { } public GUIStyle(GUIStyle s) { } public int fontSize; public FontStyle fontStyle; public TextAnchor alignment; public bool wordWrap, richText, clipping; public GUIStyleState normal, hover, active; public RectOffset padding, margin; public Vector2 CalcSize(GUIContent c) { return Vector2.zero; } public float CalcHeight(GUIContent c, float w) { return 0; } }
    public class GUIContent { public GUIContent(string t) { } public GUIContent() { } }
    public class GUISkin { public GUIStyle label, button, box, textField, toggle, window, horizontalSlider, horizontalSliderThumb, verticalScrollbar; }
    public static class GUI
    {
        public static GUISkin skin; public static Color color, backgroundColor, contentColor; public static bool enabled, changed; public static int depth; public static Matrix4x4 matrix;
        public static void Label(Rect r, string t) { } public static void Label(Rect r, string t, GUIStyle s) { } public static void Label(Rect r, GUIContent t, GUIStyle s) { }
        public static bool Button(Rect r, string t) { return false; } public static bool Button(Rect r, string t, GUIStyle s) { return false; }
        public static void DrawTexture(Rect r, Texture t) { } public static void Box(Rect r, string t) { } public static void Box(Rect r, string t, GUIStyle s) { }
        public static string TextField(Rect r, string t) { return t; } public static string TextField(Rect r, string t, GUIStyle s) { return t; } public static bool Toggle(Rect r, bool v, string t) { return v; }
        public static float HorizontalSlider(Rect r, float v, float a, float b) { return v; }
        public static Vector2 BeginScrollView(Rect p, Vector2 s, Rect v) { return s; } public static void EndScrollView() { }
        public static void BeginGroup(Rect r) { } public static void EndGroup() { } public static void FocusControl(string n) { } public static void SetNextControlName(string n) { }
    }
    public struct Matrix4x4 { public static Matrix4x4 identity; public static Matrix4x4 TRS(Vector3 p, Quaternion q, Vector3 s) { return identity; } }
    public static class GUIUtility { public static int hotControl, keyboardControl; public static void ScaleAroundPivot(Vector2 s, Vector2 p) { } }
    [AttributeUsage(AttributeTargets.All)] public class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute() { } public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { } }
    public enum RuntimeInitializeLoadType { AfterSceneLoad, BeforeSceneLoad, AfterAssembliesLoaded, BeforeSplashScreen, SubsystemRegistration }
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public class RequireComponent : Attribute { public RequireComponent(Type t) { } }
    [AttributeUsage(AttributeTargets.All)] public class DisallowMultipleComponent : Attribute { }
    [AttributeUsage(AttributeTargets.All)] public class SerializeField : Attribute { }
    [AttributeUsage(AttributeTargets.All)] public class DefaultExecutionOrder : Attribute { public DefaultExecutionOrder(int o) { } }
    namespace Rendering { public enum ShadowCastingMode { Off, On, TwoSided, ShadowsOnly } public enum AmbientMode { Skybox, Trilight, Flat, Custom } }
}
namespace UnityEngine.Playables
{
    public interface IPlayable { }
    public interface IPlayableOutput { }
    public enum DirectorUpdateMode { DSPClock, GameTime, UnscaledGameTime, Manual }
    public struct PlayableGraph
    {
        public static PlayableGraph Create(string name) { return default(PlayableGraph); }
        public bool IsValid() { return false; }
        public void Play() { }
        public void Stop() { }
        public void Destroy() { }
        public void SetTimeUpdateMode(DirectorUpdateMode value) { }
        public bool Connect<U, V>(U source, int sourceOutputPort, V destination, int destinationInputPort) where U : struct, IPlayable where V : struct, IPlayable { return true; }
        public void Disconnect<U>(U input, int inputPort) where U : struct, IPlayable { }
        public void DestroyPlayable<U>(U playable) where U : struct, IPlayable { }
    }
    public static class PlayableExtensions
    {
        public static void SetTime<U>(this U playable, double time) where U : struct, IPlayable { }
        public static double GetTime<U>(this U playable) where U : struct, IPlayable { return 0; }
        public static void SetSpeed<U>(this U playable, double value) where U : struct, IPlayable { }
        public static void SetInputWeight<U>(this U playable, int inputIndex, float weight) where U : struct, IPlayable { }
    }
    public static class PlayableOutputExtensions
    {
        public static void SetSourcePlayable<U, V>(this U output, V value) where U : struct, IPlayableOutput where V : struct, IPlayable { }
    }
}
namespace UnityEngine.Animations
{
    using UnityEngine.Playables;
    public struct AnimationPlayableOutput : IPlayableOutput { public static AnimationPlayableOutput Create(PlayableGraph graph, string name, Animator target) { return default(AnimationPlayableOutput); } }
    public struct AnimationClipPlayable : IPlayable { public static AnimationClipPlayable Create(PlayableGraph graph, AnimationClip clip) { return default(AnimationClipPlayable); } }
    public struct AnimationMixerPlayable : IPlayable { public static AnimationMixerPlayable Create(PlayableGraph graph, int inputCount = 0, bool normalizeWeights = false) { return default(AnimationMixerPlayable); } }
}
