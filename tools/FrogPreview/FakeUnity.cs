// The parts of Unity and the game that FrogRenderer touches, just real enough to run it with plain .NET and
// write down what it draws. Nothing here ships with the game.
using System;
using System.Collections.Generic;
using FrogTerrarium.Simulation;

namespace UnityEngine
{
    public static class Mathf
    {
        public const float PI = (float)Math.PI, Deg2Rad = PI / 180f, Rad2Deg = 180f / PI;
        public static float Min(float a, float b) => Math.Min(a, b);
        public static float Max(float a, float b) => Math.Max(a, b);
        public static int Min(int a, int b) => Math.Min(a, b);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static float Abs(float a) => Math.Abs(a);
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
        public static float Clamp01(float v) => Clamp(v, 0f, 1f);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float MoveTowards(float a, float b, float d) => Abs(b - a) <= d ? b : a + Math.Sign(b - a) * d;
        public static float Sin(float a) => (float)Math.Sin(a);
        public static float Cos(float a) => (float)Math.Cos(a);
        public static float Sqrt(float a) => (float)Math.Sqrt(a);
        public static float Pow(float a, float b) => (float)Math.Pow(a, b);
        public static float Floor(float a) => (float)Math.Floor(a);
        public static int RoundToInt(float a) => (int)Math.Round(a);
        public static float Repeat(float t, float l) => Clamp(t - Floor(t / l) * l, 0f, l);
        public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); t = t * t * (3f - 2f * t); return b * t + a * (1f - t); }
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero => default;
        public static Vector3 one => new Vector3(1f, 1f, 1f);
        public static Vector3 up => new Vector3(0f, 1f, 0f);
        public static Vector3 forward => new Vector3(0f, 0f, 1f);
        public static Vector3 right => new Vector3(1f, 0f, 0f);
        public float this[int k] => k == 0 ? x : k == 1 ? y : z;
        public float sqrMagnitude => x * x + y * y + z * z;
        public float magnitude => Mathf.Sqrt(sqrMagnitude);
        public Vector3 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : zero; } }
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static Vector3 Slerp(Vector3 a, Vector3 b, float t)
        {
            t = Mathf.Clamp01(t);
            float la = a.magnitude, lb = b.magnitude;
            if (la < 1e-6f || lb < 1e-6f) return Lerp(a, b, t);
            Vector3 na = a / la, nb = b / lb;
            float dot = Mathf.Clamp(Dot(na, nb), -1f, 1f), ang = (float)Math.Acos(dot);
            if (ang < 1e-3f || ang > 3.1405f) return Lerp(a, b, t);
            float s = Mathf.Sin(ang);
            return (na * (Mathf.Sin((1f - t) * ang) / s) + nb * (Mathf.Sin(t * ang) / s)) * Mathf.Lerp(la, lb, t);
        }
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float k) => new Vector3(a.x * k, a.y * k, a.z * k);
        public static Vector3 operator *(float k, Vector3 a) => a * k;
        public static Vector3 operator /(Vector3 a, float k) => new Vector3(a.x / k, a.y / k, a.z / k);
    }

    public struct Vector4
    {
        public float x, y, z, w;
        public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
    }

    public struct Quaternion
    {
        public float x, y, z, w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Quaternion identity => new Quaternion(0f, 0f, 0f, 1f);
        private static Quaternion About(float deg, Vector3 axis)
        {
            float h = deg * Mathf.Deg2Rad * 0.5f, s = Mathf.Sin(h);
            return new Quaternion(axis.x * s, axis.y * s, axis.z * s, Mathf.Cos(h));
        }
        public static Quaternion Euler(float x, float y, float z) => About(y, Vector3.up) * About(x, Vector3.right) * About(z, Vector3.forward);
        public static Quaternion LookRotation(Vector3 f) => LookRotation(f, Vector3.up);
        public static Quaternion LookRotation(Vector3 f, Vector3 up)
        {
            f = f.normalized;
            var r = Vector3.Cross(up, f).normalized;
            if (r.sqrMagnitude < 0.5f) r = Vector3.right;
            var u = Vector3.Cross(f, r);
            // From a turn matrix with columns r, u, f.
            float t = r.x + u.y + f.z;
            if (t > 0f) { float s = Mathf.Sqrt(t + 1f) * 2f; return new Quaternion((u.z - f.y) / s, (f.x - r.z) / s, (r.y - u.x) / s, 0.25f * s); }
            if (r.x > u.y && r.x > f.z) { float s = Mathf.Sqrt(1f + r.x - u.y - f.z) * 2f; return new Quaternion(0.25f * s, (u.x + r.y) / s, (f.x + r.z) / s, (u.z - f.y) / s); }
            if (u.y > f.z) { float s = Mathf.Sqrt(1f + u.y - r.x - f.z) * 2f; return new Quaternion((u.x + r.y) / s, 0.25f * s, (f.y + u.z) / s, (f.x - r.z) / s); }
            { float s = Mathf.Sqrt(1f + f.z - r.x - u.y) * 2f; return new Quaternion((f.x + r.z) / s, (f.y + u.z) / s, 0.25f * s, (r.y - u.x) / s); }
        }
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t)
        {
            t = Mathf.Clamp01(t);
            float d = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w;
            if (d < 0f) { b = new Quaternion(-b.x, -b.y, -b.z, -b.w); d = -d; }
            float ka = 1f - t, kb = t;
            if (d < 0.9995f) { float g = (float)Math.Acos(d), s = Mathf.Sin(g); ka = Mathf.Sin(ka * g) / s; kb = Mathf.Sin(kb * g) / s; }
            var q = new Quaternion(a.x * ka + b.x * kb, a.y * ka + b.y * kb, a.z * ka + b.z * kb, a.w * ka + b.w * kb);
            float l = Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
            return new Quaternion(q.x / l, q.y / l, q.z / l, q.w / l);
        }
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

    /// <summary>Rows of numbers, m[row, column], as in Unity.</summary>
    public struct Matrix4x4
    {
        public float m00, m01, m02, m03, m10, m11, m12, m13, m20, m21, m22, m23;
        public float this[int r, int c]
        {
            get => r == 3 ? (c == 3 ? 1f : 0f) : (r * 4 + c) switch { 0 => m00, 1 => m01, 2 => m02, 3 => m03, 4 => m10, 5 => m11, 6 => m12, 7 => m13, 8 => m20, 9 => m21, 10 => m22, _ => m23 };
            set
            {
                switch (r * 4 + c)
                {
                    case 0: m00 = value; break; case 1: m01 = value; break; case 2: m02 = value; break; case 3: m03 = value; break;
                    case 4: m10 = value; break; case 5: m11 = value; break; case 6: m12 = value; break; case 7: m13 = value; break;
                    case 8: m20 = value; break; case 9: m21 = value; break; case 10: m22 = value; break; case 11: m23 = value; break;
                }
            }
        }
        public static Matrix4x4 identity => new Matrix4x4 { m00 = 1f, m11 = 1f, m22 = 1f };
        public static Matrix4x4 TRS(Vector3 p, Quaternion q, Vector3 s)
        {
            Vector3 a = q * Vector3.right * s.x, b = q * Vector3.up * s.y, c = q * Vector3.forward * s.z;
            return new Matrix4x4 { m00 = a.x, m10 = a.y, m20 = a.z, m01 = b.x, m11 = b.y, m21 = b.z, m02 = c.x, m12 = c.y, m22 = c.z, m03 = p.x, m13 = p.y, m23 = p.z };
        }
        public static Matrix4x4 Translate(Vector3 p) => TRS(p, Quaternion.identity, Vector3.one);
        public static Matrix4x4 Rotate(Quaternion q) => TRS(Vector3.zero, q, Vector3.one);
        public static Matrix4x4 Scale(Vector3 s) => TRS(Vector3.zero, Quaternion.identity, s);
        public static Matrix4x4 operator *(Matrix4x4 a, Matrix4x4 b)
        {
            var m = new Matrix4x4();
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 4; c++)
                    m[r, c] = a[r, 0] * b[0, c] + a[r, 1] * b[1, c] + a[r, 2] * b[2, c] + (c == 3 ? a[r, 3] : 0f);
            return m;
        }
        public Vector3 MultiplyPoint3x4(Vector3 p) => new Vector3(m00 * p.x + m01 * p.y + m02 * p.z + m03, m10 * p.x + m11 * p.y + m12 * p.z + m13, m20 * p.x + m21 * p.y + m22 * p.z + m23);
        public Matrix4x4 inverse
        {
            get
            {
                Vector3 a = new Vector3(m00, m10, m20), b = new Vector3(m01, m11, m21), c = new Vector3(m02, m12, m22), t = new Vector3(m03, m13, m23);
                float det = Vector3.Dot(a, Vector3.Cross(b, c));
                Vector3 x = Vector3.Cross(b, c) / det, y = Vector3.Cross(c, a) / det, z = Vector3.Cross(a, b) / det;
                return new Matrix4x4 { m00 = x.x, m01 = x.y, m02 = x.z, m03 = -Vector3.Dot(x, t), m10 = y.x, m11 = y.y, m12 = y.z, m13 = -Vector3.Dot(y, t), m20 = z.x, m21 = z.y, m22 = z.z, m23 = -Vector3.Dot(z, t) };
            }
        }
    }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1f, 1f, 1f);
        public static Color black => new Color(0f, 0f, 0f);
        public static Color Lerp(Color x, Color y, float t) => new Color(Mathf.Lerp(x.r, y.r, t), Mathf.Lerp(x.g, y.g, t), Mathf.Lerp(x.b, y.b, t));
        public static Color operator *(Color x, float k) => new Color(x.r * k, x.g * k, x.b * k, x.a * k);
        private static float L(float v) => v <= 0.04045f ? v / 12.92f : (float)Math.Pow((v + 0.055) / 1.055, 2.4);
        public Color linear => new Color(L(r), L(g), L(b), a);
    }

    public class Object { public string name; }
    public class Material : Object { }
    public struct Bounds { public Bounds(Vector3 c, Vector3 s) { } }
    public class Mesh : Object
    {
        public Vector3[] vertices, normals;
        public int[] triangles;
        public int vertexCount => vertices.Length;
        public Bounds bounds;
        public List<Vector4> Extra;
        public void SetUVs(int channel, List<Vector4> uv) => Extra = uv;
        public void RecalculateBounds() { }
    }
    public enum ColorSpace { Gamma, Linear }
    public static class QualitySettings { public static ColorSpace activeColorSpace = ColorSpace.Linear; }
    public static class Shader
    {
        public static readonly List<string> Names = new List<string>();
        public static int PropertyToID(string n) { if (!Names.Contains(n)) Names.Add(n); return Names.IndexOf(n); }
    }
    public class MaterialPropertyBlock
    {
        public readonly Dictionary<string, Vector4[]> Arrays = new Dictionary<string, Vector4[]>();
        public readonly Dictionary<string, Vector4> Single = new Dictionary<string, Vector4>();
        public void SetColor(int id, Color c) { c = c.linear; Single[Shader.Names[id]] = new Vector4(c.r, c.g, c.b, c.a); }
        public void SetVector(int id, Vector4 v) => Single[Shader.Names[id]] = v;
        public void SetVectorArray(int id, Vector4[] v) => Arrays[Shader.Names[id]] = (Vector4[])v.Clone();
    }
    public struct RenderParams { public Material Material; public MaterialPropertyBlock matProps; public RenderParams(Material m) { Material = m; matProps = null; } }

    /// <summary>One thing the renderer asked Unity to draw.</summary>
    public sealed class Drawn { public string Material; public Mesh Mesh; public Matrix4x4 At; public readonly Dictionary<string, Vector4> Numbers = new Dictionary<string, Vector4>(); }
    public static class Graphics
    {
        public static readonly List<Drawn> All = new List<Drawn>();
        public static void RenderMeshInstanced(RenderParams p, Mesh m, int sub, Matrix4x4[] at, int count)
        {
            for (int k = 0; k < count; k++)
            {
                var d = new Drawn { Material = p.Material.name, Mesh = m, At = at[k] };
                foreach (var v in p.matProps.Single) d.Numbers[v.Key] = v.Value;
                foreach (var v in p.matProps.Arrays) d.Numbers[v.Key] = v.Value[k];
                All.Add(d);
            }
        }
    }
    public class Transform { public Vector3 position; }
    public class Camera { public static Camera main; public Transform transform = new Transform(); }
}

namespace FrogTerrarium.Game
{
    using UnityEngine;
    public static class GameMaterials { public static readonly int ColourProperty = Shader.PropertyToID("_BaseColor"); }
    public static class GameSettings { public static bool FactionBorders = false, ShowHush = false; }
    public static class GameHud { public static Color FactionColour(Faction f) => new Color(0.9f, 0.3f, 0.2f); }
    public static class ViewCulling
    {
        public static float Pixels = 1000f;
        public static bool Visible(Vector3 c, float r) => true;
        public static float PixelsAcross(Vector3 c, float size) => Pixels;
    }
    public sealed class FrogAudio { public float Throat; public float ThroatOf(int id) => Throat; }
    public static class Gatherings
    {
        public static bool PlayingAt(World w, int i, out PlacedPart p, out Playground.SessionState s) { p = null; s = default; return false; }
        public static float Pulse(Playground.SessionState s, out Song song, out int beat) { song = null; beat = 0; return 0f; }
    }
}
