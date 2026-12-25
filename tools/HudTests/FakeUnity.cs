// The parts of Unity (other than menu drawing, see FakeGui.cs) that the menus touch, just real enough
// to run them with plain .NET. Nothing here ships with the game.
using System;
using System.Collections.Generic;

namespace UnityEngine
{
    public static class Mathf
    {
        public const float PI = (float)Math.PI, Deg2Rad = PI / 180f, Rad2Deg = 180f / PI, Epsilon = float.Epsilon, Infinity = float.PositiveInfinity;
        public static float Min(float a, float b) => a < b ? a : b;
        public static float Max(float a, float b) => a > b ? a : b;
        public static float Max(params float[] v) { float m = v[0]; foreach (var x in v) if (x > m) m = x; return m; }
        public static float Min(params float[] v) { float m = v[0]; foreach (var x in v) if (x < m) m = x; return m; }
        public static int Min(int a, int b) => a < b ? a : b;
        public static int Max(int a, int b) => a > b ? a : b;
        public static float Abs(float a) => Math.Abs(a);
        public static int Abs(int a) => Math.Abs(a);
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
        public static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float LerpUnclamped(float a, float b, float t) => a + (b - a) * t;
        public static float InverseLerp(float a, float b, float v) => a == b ? 0f : Clamp01((v - a) / (b - a));
        public static float MoveTowards(float a, float b, float d) => Abs(b - a) <= d ? b : a + Sign(b - a) * d;
        public static float Sign(float a) => a >= 0f ? 1f : -1f;
        public static float Sin(float a) => (float)Math.Sin(a);
        public static float Cos(float a) => (float)Math.Cos(a);
        public static float Tan(float a) => (float)Math.Tan(a);
        public static float Asin(float a) => (float)Math.Asin(a);
        public static float Atan2(float a, float b) => (float)Math.Atan2(a, b);
        public static float Sqrt(float a) => (float)Math.Sqrt(a);
        public static float Exp(float a) => (float)Math.Exp(a);
        public static float Pow(float a, float b) => (float)Math.Pow(a, b);
        public static float Log(float a) => (float)Math.Log(a);
        public static float Floor(float a) => (float)Math.Floor(a);
        public static float Ceil(float a) => (float)Math.Ceiling(a);
        public static float Round(float a) => (float)Math.Round(a);
        public static int FloorToInt(float a) => (int)Math.Floor(a);
        public static int CeilToInt(float a) => (int)Math.Ceiling(a);
        public static int RoundToInt(float a) => (int)Math.Round(a);
        public static float Repeat(float t, float l) => Clamp(t - Floor(t / l) * l, 0f, l);
        public static float PingPong(float t, float l) { t = Repeat(t, l * 2f); return l - Abs(t - l); }
        public static float DeltaAngle(float a, float b) { float d = Repeat(b - a, 360f); return d > 180f ? d - 360f : d; }
        public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); t = -2f * t * t * t + 3f * t * t; return b * t + a * (1f - t); }
        public static bool Approximately(float a, float b) => Abs(b - a) < Max(1e-6f * Max(Abs(a), Abs(b)), 1e-37f);
    }

    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => default;
        public static Vector2 one => new Vector2(1f, 1f);
        public float sqrMagnitude => x * x + y * y;
        public float magnitude => Mathf.Sqrt(sqrMagnitude);
        public Vector2 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : zero; } }
        public static float Distance(Vector2 a, Vector2 b) => (a - b).magnitude;
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator *(Vector2 a, float k) => new Vector2(a.x * k, a.y * k);
        public static Vector2 operator *(float k, Vector2 a) => a * k;
        public static Vector2 operator /(Vector2 a, float k) => new Vector2(a.x / k, a.y / k);
        public static bool operator ==(Vector2 a, Vector2 b) => (a - b).sqrMagnitude < 1e-10f;
        public static bool operator !=(Vector2 a, Vector2 b) => !(a == b);
        public static implicit operator Vector2(Vector3 v) => new Vector2(v.x, v.y);
        public static implicit operator Vector3(Vector2 v) => new Vector3(v.x, v.y, 0f);
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z = 0f) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero => default;
        public static Vector3 one => new Vector3(1f, 1f, 1f);
        public static Vector3 up => new Vector3(0f, 1f, 0f);
        public static Vector3 down => new Vector3(0f, -1f, 0f);
        public static Vector3 forward => new Vector3(0f, 0f, 1f);
        public static Vector3 right => new Vector3(1f, 0f, 0f);
        public float sqrMagnitude => x * x + y * y + z * z;
        public float magnitude => Mathf.Sqrt(sqrMagnitude);
        public Vector3 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : zero; } }
        public void Normalize() => this = normalized;
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float k) => new Vector3(a.x * k, a.y * k, a.z * k);
        public static Vector3 operator *(float k, Vector3 a) => a * k;
        public static Vector3 operator /(Vector3 a, float k) => new Vector3(a.x / k, a.y / k, a.z / k);
        public static bool operator ==(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 1e-10f;
        public static bool operator !=(Vector3 a, Vector3 b) => !(a == b);
    }

    public struct Quaternion
    {
        public float x, y, z, w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Quaternion identity => new Quaternion(0f, 0f, 0f, 1f);
        public static Quaternion AngleAxis(float deg, Vector3 axis)
        {
            float h = deg * Mathf.Deg2Rad * 0.5f, s = Mathf.Sin(h);
            axis = axis.normalized;
            return new Quaternion(axis.x * s, axis.y * s, axis.z * s, Mathf.Cos(h));
        }
        public static Quaternion Euler(float x, float y, float z) => AngleAxis(y, Vector3.up) * AngleAxis(x, Vector3.right) * AngleAxis(z, Vector3.forward);
        public static Quaternion LookRotation(Vector3 f) => Euler(-Mathf.Asin(f.normalized.y) * Mathf.Rad2Deg, Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, 0f);
        public static float Angle(Quaternion a, Quaternion b) =>
            2f * (float)Math.Acos(Math.Min(1.0, Math.Abs(a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w))) * Mathf.Rad2Deg;
        public static Quaternion Inverse(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, q.w);
        public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion(
            a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y, a.w * b.y + a.y * b.w + a.z * b.x - a.x * b.z,
            a.w * b.z + a.z * b.w + a.x * b.y - a.y * b.x, a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
        public static Vector3 operator *(Quaternion q, Vector3 v)
        {
            var u = new Vector3(q.x, q.y, q.z);
            return 2f * Vector3.Dot(u, v) * u + (q.w * q.w - Vector3.Dot(u, u)) * v + 2f * q.w * Vector3.Cross(u, v);
        }
    }

    /// <summary>Only scales and moves, which is all the menus use it for.</summary>
    public struct Matrix4x4
    {
        public Vector3 Move, Size;
        public static Matrix4x4 identity => new Matrix4x4 { Size = Vector3.one };
        public static Matrix4x4 Scale(Vector3 s) => new Matrix4x4 { Size = s };
        public static Matrix4x4 TRS(Vector3 p, Quaternion q, Vector3 s) => new Matrix4x4 { Move = p, Size = s };
        public static Matrix4x4 operator *(Matrix4x4 a, Matrix4x4 b) => new Matrix4x4
        {
            Size = new Vector3(a.Size.x * b.Size.x, a.Size.y * b.Size.y, a.Size.z * b.Size.z),
            Move = new Vector3(a.Move.x + a.Size.x * b.Move.x, a.Move.y + a.Size.y * b.Move.y, a.Move.z + a.Size.z * b.Move.z),
        };
    }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1f, 1f, 1f);
        public static Color black => new Color(0f, 0f, 0f);
        public static Color clear => default;
        public static Color red => new Color(1f, 0f, 0f);
        public static Color yellow => new Color(1f, 0.92f, 0.016f);
        public static Color gray => new Color(0.5f, 0.5f, 0.5f);
        public static Color grey => gray;
        public static Color Lerp(Color x, Color y, float t) { t = Mathf.Clamp01(t); return x + (y - x) * t; }
        public static Color operator +(Color x, Color y) => new Color(x.r + y.r, x.g + y.g, x.b + y.b, x.a + y.a);
        public static Color operator -(Color x, Color y) => new Color(x.r - y.r, x.g - y.g, x.b - y.b, x.a - y.a);
        public static Color operator *(Color x, float k) => new Color(x.r * k, x.g * k, x.b * k, x.a * k);
        public static Color operator *(Color x, Color y) => new Color(x.r * y.r, x.g * y.g, x.b * y.b, x.a * y.a);
        public static bool operator ==(Color x, Color y) => x.Equals(y);
        public static bool operator !=(Color x, Color y) => !x.Equals(y);
        public static void RGBToHSV(Color c, out float h, out float s, out float v)
        {
            float max = Mathf.Max(c.r, c.g, c.b), min = Mathf.Min(c.r, c.g, c.b), d = max - min;
            v = max; s = max > 0f ? d / max : 0f;
            h = d <= 0f ? 0f : max == c.r ? (c.g - c.b) / d : max == c.g ? 2f + (c.b - c.r) / d : 4f + (c.r - c.g) / d;
            h = Mathf.Repeat(h / 6f, 1f);
        }
        public static Color HSVToRGB(float h, float s, float v)
        {
            float C(float n) { float k = (n + h * 6f) % 6f; return v - v * s * Mathf.Max(0f, Mathf.Min(k, 4f - k, 1f)); }
            return new Color(C(5f), C(3f), C(1f));
        }
    }

    public struct Color32
    {
        public byte r, g, b, a;
        public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        private static byte B(float v) => (byte)Mathf.RoundToInt(Mathf.Clamp01(v) * 255f);
        public static implicit operator Color32(Color c) => new Color32(B(c.r), B(c.g), B(c.b), B(c.a));
        public static implicit operator Color(Color32 c) => new Color(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f);
    }

    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float w, float h) { this.x = x; this.y = y; width = w; height = h; }
        public static Rect MinMaxRect(float a, float b, float c, float d) => new Rect(a, b, c - a, d - b);
        public float xMin { get => x; set { width += x - value; x = value; } }
        public float yMin { get => y; set { height += y - value; y = value; } }
        public float xMax { get => x + width; set => width = value - x; }
        public float yMax { get => y + height; set => height = value - y; }
        public Vector2 center => new Vector2(x + width * 0.5f, y + height * 0.5f);
        public Vector2 position => new Vector2(x, y);
        public Vector2 size => new Vector2(width, height);
        public bool Contains(Vector2 p) => p.x >= x && p.x < xMax && p.y >= y && p.y < yMax;
        public bool Contains(Vector3 p) => Contains((Vector2)p);
        public bool Overlaps(Rect o) => o.xMax > x && o.x < xMax && o.yMax > y && o.y < yMax;
        public static bool operator ==(Rect a, Rect b) => a.Equals(b);
        public static bool operator !=(Rect a, Rect b) => !a.Equals(b);
        public override string ToString() => string.Format("({0:0},{1:0} {2:0}x{3:0})", x, y, width, height);
    }

    public struct Ray
    {
        public Vector3 origin, direction;
        public Ray(Vector3 o, Vector3 d) { origin = o; direction = d.normalized; }
        public Vector3 GetPoint(float d) => origin + direction * d;
    }

    [Flags] public enum HideFlags { None, HideInHierarchy, HideAndDontSave = 61 }

    public class Object
    {
        public string name;
        public HideFlags hideFlags;
        public bool Destroyed;
        public static void Destroy(Object o) { if (o is object) o.Destroyed = true; }
        public static void Destroy(Object o, float delay) => Destroy(o);
        public static void DestroyImmediate(Object o) => Destroy(o);
        public static T Instantiate<T>(T o) where T : Object => o is GUISkin s ? (T)(Object)s.Copy() : throw new NotSupportedException("Instantiate " + typeof(T).Name);
        public static implicit operator bool(Object o) => o != null;
        public static bool operator ==(Object a, Object b) => ReferenceEquals(Alive(a), Alive(b));
        public static bool operator !=(Object a, Object b) => !(a == b);
        private static object Alive(Object o) => o is object && !o.Destroyed ? o : null;
    }

    public class Component : Object
    {
        public GameObject gameObject;
        public Transform transform => gameObject.transform;
        public T GetComponent<T>() where T : class => gameObject.GetComponent<T>();
    }
    public class Behaviour : Component { public bool enabled = true; }
    public class MonoBehaviour : Behaviour
    {
        public static readonly List<System.Collections.IEnumerator> Routines = new List<System.Collections.IEnumerator>();
        public Coroutine StartCoroutine(System.Collections.IEnumerator r) { if (r.MoveNext()) Routines.Add(r); return new Coroutine(); }
        public static void StepRoutines() { for (int k = Routines.Count - 1; k >= 0; k--) if (!Routines[k].MoveNext()) Routines.RemoveAt(k); }
    }
    public class Coroutine { }
    public class WaitForEndOfFrame { }
    public static class Random
    {
        private static System.Random _r = new System.Random(1);
        public static void InitState(int seed) => _r = new System.Random(seed);
        public static int Range(int a, int b) => _r.Next(a, Math.Max(a + 1, b));
        public static float Range(float a, float b) => a + (b - a) * value;
        public static float value => (float)_r.NextDouble();
    }

    public class Transform : Component
    {
        public Vector3 position;
        public Quaternion rotation = Quaternion.identity;
        public Vector3 forward => rotation * Vector3.forward;
        public Vector3 right => rotation * Vector3.right;
        public Vector3 up => rotation * Vector3.up;
        public void SetPositionAndRotation(Vector3 p, Quaternion q) { position = p; rotation = q; }
    }

    public enum PrimitiveType { Cube }

    public class GameObject : Object
    {
        private readonly List<Component> _all = new List<Component>();
        public Transform transform;
        public string tag = "";
        public GameObject(string name = "") { this.name = name; transform = new Transform { gameObject = this }; }
        public T AddComponent<T>() where T : Component, new()
        {
            var c = new T { gameObject = this };
            _all.Add(c);
            Call(c, "Awake");
            Call(c, "OnEnable");
            return c;
        }
        public T GetComponent<T>() where T : class { foreach (var c in _all) if (c is T t) return t; return null; }
        public static GameObject CreatePrimitive(PrimitiveType t) { var g = new GameObject("Cube"); g.AddComponent<MeshFilter>().sharedMesh = new Mesh(); return g; }
        /// <summary>Runs one of Unity's own messages (Update, OnGUI...) on a component, as Unity would.</summary>
        public static void Call(Component c, string message)
        {
            var m = c.GetType().GetMethod(message, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public, null, Type.EmptyTypes, null);
            if (m == null) return;
            try { m.Invoke(c, null); }
            catch (System.Reflection.TargetInvocationException e) { System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e.InnerException).Throw(); }
        }
    }

    public class Mesh : Object { }
    public class MeshFilter : Component { public Mesh sharedMesh; }
    public class Material : Object { }
    public class RenderParams { public RenderParams(Material m) { } }
    public static class Graphics { public static void RenderMeshInstanced(RenderParams p, Mesh m, int sub, Matrix4x4[] at, int count) { } }

    /// <summary>A real enough camera: a pinhole with a 50 degree view, so frogs can be found in the viewfinder.</summary>
    public class Camera : Behaviour
    {
        public static Camera main;
        public float nearClipPlane = 0.05f, farClipPlane = 200f, fieldOfView = 50f;
        public Rect pixelRect => new Rect(0f, 0f, Screen.width, Screen.height);
        private float Tan => Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad);
        private static float Aspect => Screen.width / (float)Screen.height;
        public Vector3 WorldToViewportPoint(Vector3 p)
        {
            var v = Quaternion.Inverse(transform.rotation) * (p - transform.position);
            float z = Mathf.Abs(v.z) < 1e-5f ? 1e-5f : v.z;
            return new Vector3(0.5f + v.x / (2f * z * Tan * Aspect), 0.5f + v.y / (2f * z * Tan), v.z);
        }
        public Vector3 WorldToScreenPoint(Vector3 p) { var v = WorldToViewportPoint(p); return new Vector3(v.x * Screen.width, v.y * Screen.height, v.z); }
        public Ray ViewportPointToRay(Vector3 p) => new Ray(transform.position,
            transform.rotation * new Vector3((p.x - 0.5f) * 2f * Tan * Aspect, (p.y - 0.5f) * 2f * Tan, 1f));
        public Ray ScreenPointToRay(Vector3 p) => ViewportPointToRay(new Vector3(p.x / Screen.width, p.y / Screen.height));
    }

    public class AudioClip : Object { }
    public class AudioSource : Behaviour { public bool playOnAwake; public float spatialBlend, volume; public void PlayOneShot(AudioClip c) { } }
    public static class AudioListener { public static float volume = 1f; }

    public static class Screen { public static int width = 1920, height = 1200; }
    public static class SystemInfo
    {
        public static string operatingSystem = "test", graphicsDeviceName = "none", processorType = "test";
        public static int graphicsMemorySize = 1, systemMemorySize = 1;
        public static Rendering.GraphicsDeviceType graphicsDeviceType = Rendering.GraphicsDeviceType.Null;
    }
    public static class Time
    {
        public static float unscaledTime, time, deltaTime, unscaledDeltaTime;
        public static int frameCount;
        public static void Next(float dt) { frameCount++; time += dt; unscaledTime += dt; deltaTime = unscaledDeltaTime = dt; }
    }

    public enum LogType { Error, Assert, Warning, Log, Exception }
    public static class Application
    {
        public delegate void LogCallback(string message, string stack, LogType type);
        public static event LogCallback logMessageReceived;
        public static string persistentDataPath, version = "test", unityVersion = "test";
        public static bool isBatchMode, isFocused = true, HasQuit;
        public static readonly List<string> Opened = new List<string>();
        public static void OpenURL(string url) => Opened.Add(url);
        public static void Quit() => HasQuit = true;
        internal static void Log(string m, string stack, LogType t) => logMessageReceived?.Invoke(m, stack, t);
    }
    public static class Debug
    {
        public static void Log(object m) => Application.Log("" + m, "", LogType.Log);
        public static void LogWarning(object m) => Application.Log("" + m, "", LogType.Warning);
        public static void LogError(object m) => Application.Log("" + m, Environment.StackTrace, LogType.Error);
        public static void LogException(Exception e) => Application.Log(e.GetType().Name + ": " + e.Message, e.StackTrace, LogType.Exception);
    }

    public static class PlayerPrefs
    {
        private static readonly Dictionary<string, object> All = new Dictionary<string, object>();
        private static T Get<T>(string k, T d) => All.TryGetValue(k, out var v) && v is T t ? t : d;
        public static int GetInt(string k, int d = 0) => Get(k, d);
        public static float GetFloat(string k, float d = 0f) => Get(k, d);
        public static string GetString(string k, string d = "") => Get(k, d);
        public static void SetInt(string k, int v) => All[k] = v;
        public static void SetFloat(string k, float v) => All[k] = v;
        public static void SetString(string k, string v) => All[k] = v;
        public static bool HasKey(string k) => All.ContainsKey(k);
        public static void DeleteKey(string k) => All.Remove(k);
        public static void DeleteAll() => All.Clear();
        public static void Save() { }
    }

    public static class Resources
    {
        public static T Load<T>(string path) where T : Object => typeof(T) == typeof(Font) ? (T)(Object)Font.Find(path) : null;
    }

    public enum CursorLockMode { None, Locked, Confined }
    public static class Cursor { public static CursorLockMode lockState; public static bool visible = true; }

    public static class Input
    {
        public static Vector3 mousePosition;
        public static Vector2 mouseScrollDelta;
        public static bool GetMouseButton(int b) => false;
        public static bool GetMouseButtonDown(int b) => false;
        public static bool GetMouseButtonUp(int b) => false;
        public static bool GetKey(KeyCode k) => false;
        public static bool GetKeyDown(KeyCode k) => false;
        public static bool GetKeyUp(KeyCode k) => false;
        public static float GetAxis(string a) => 0f;
        public static float GetAxisRaw(string a) => 0f;
    }

    [AttributeUsage(AttributeTargets.All)] public class TooltipAttribute : Attribute { public TooltipAttribute(string s) { } }
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public class RequireComponent : Attribute { public RequireComponent(Type t) { } }
    [AttributeUsage(AttributeTargets.All)] public class SerializeField : Attribute { }
}

namespace UnityEngine.Rendering { public enum GraphicsDeviceType { Null, Direct3D11 } }
