using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>A point or direction in a mesh (kept here so the shapes can be built and tested without Unity).</summary>
    public struct V3
    {
        public float X, Y, Z;
        public V3(float x, float y, float z) { X = x; Y = y; Z = z; }
        public static V3 operator +(V3 a, V3 b) => new V3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static V3 operator -(V3 a, V3 b) => new V3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static V3 operator *(V3 a, float k) => new V3(a.X * k, a.Y * k, a.Z * k);
        public float Length => (float)Math.Sqrt(X * X + Y * Y + Z * Z);
        public V3 Normalised { get { float l = Length; return l > 1e-9f ? this * (1f / l) : new V3(0f, 1f, 0f); } }
        public static V3 Cross(V3 a, V3 b) => new V3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
        public static float Dot(V3 a, V3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
    }

    /// <summary>A triangle mesh: corner positions, smooth normals and three corner numbers per triangle.</summary>
    public sealed class MeshData
    {
        public V3[] Positions;
        public V3[] Normals;
        public int[] Triangles;
        /// <summary>Optional colour multiplier per corner (1,1,1 = the part's own colour). Natural parts use it.</summary>
        public V3[] Tints;
        /// <summary>
        /// Optional, four numbers per corner for the nature shader: what surface it is (see
        /// <see cref="Surface"/>), two coordinates across that surface, and a last number (how much a
        /// leaf sways, or how much moss or lichen grows on bark and stone).
        /// </summary>
        public float[] Extras;
        /// <summary>Optional, one per corner: 1 = the tint multiplies the part's colour, 0 = the tint is the colour.</summary>
        public float[] Paint;

        public int TriangleCount => Triangles.Length / 3;

        public void Bounds(out V3 min, out V3 max)
        {
            min = new V3(float.MaxValue, float.MaxValue, float.MaxValue);
            max = new V3(float.MinValue, float.MinValue, float.MinValue);
            foreach (var p in Positions)
            {
                min = new V3(Math.Min(min.X, p.X), Math.Min(min.Y, p.Y), Math.Min(min.Z, p.Z));
                max = new V3(Math.Max(max.X, p.X), Math.Max(max.Y, p.Y), Math.Max(max.Z, p.Z));
            }
        }
    }

    /// <summary>
    /// The small round pieces of frogs, eggs and tadpoles (the body is in FrogSculpt and the legs in FrogLimbs), made from numbers rather than downloaded models, so there are no
    /// licences to track and every part can later be reshaped by genes. Each part is built once
    /// and drawn many times (GPU instancing); the game poses them every frame (see FrogPose).
    /// </summary>
    public static class FrogShapes
    {
        /// <summary>A round ball of diameter 1 (eyes, pupils, eggs, the throat sac, toe pads).</summary>
        public static MeshData Ball(int rings = 10, int segments = 14) => Sphere(rings, segments, u => u * 0.5f);

        /// <summary>
        /// One leg bone (thigh, shin, upper arm, forearm, tongue): a rounded tube along +Z from 0 to
        /// 1, 1 thick at the start and <paramref name="taper"/> thick at the end.
        /// </summary>
        public static MeshData Limb(float taper = 0.7f, int segments = 10, int rings = 6)
        {
            return Sphere(rings + 4, segments, u =>
            {
                // A sphere stretched into a capsule: round ends, an even tube in between.
                float z = (u.Z + 1f) * 0.5f; // 0..1 along the bone
                float r = 0.5f * (1f + (taper - 1f) * z);
                float m = (float)Math.Sqrt(Math.Max(0f, 1f - u.Z * u.Z));
                float tube = Math.Min(1f, m * 2.2f);
                float k = m > 1e-5f ? tube / m * r : 0f;
                return new V3(u.X * k, u.Y * k, z);
            });
        }

        /// <summary>
        /// The fleshy point over a horned frog's eye: along +Z from 0 to 1, 1 wide where it grows out of the
        /// lid, narrowing quickly and then slowly to a soft tip.
        /// </summary>
        public static MeshData Horn() => Sphere(14, 14, u =>
        {
            float z = (u.Z + 1f) * 0.5f, m = (float)Math.Sqrt(Math.Max(0f, 1f - u.Z * u.Z));
            float r = 0.5f * (0.16f + 0.84f * (1f - z) * (1f - z)) * Math.Min(1f, (1f - z) * 8f);
            float k = m > 1e-5f ? r / m : 0f;
            return new V3(u.X * k, u.Y * k, z);
        });

        /// <summary>
        /// A tadpole's tail fin: a flat blade along -Z from 0 to -1, tallest near the body and pointed
        /// at the tip. The game bends it in three pieces to make it swish.
        /// </summary>
        public static MeshData TailPiece() => Sphere(8, 12, u =>
        {
            float z = (u.Z - 1f) * 0.5f; // 0 at the body end, -1 at the tip
            float h = 0.5f * (1f + z * 0.55f);
            return new V3(u.X * 0.08f, u.Y * h, z);
        });

        /// <summary>A UV sphere with every point moved by <paramref name="shape"/> (given the unit direction), with smooth normals.</summary>
        public static MeshData Sphere(int rings, int segments, Func<V3, V3> shape)
        {
            if (rings < 2 || segments < 3) throw new ArgumentOutOfRangeException(nameof(rings));
            var pos = new List<V3> { shape(new V3(0f, 1f, 0f)) };
            for (int r = 1; r < rings; r++)
            {
                double th = Math.PI * r / rings;
                for (int s = 0; s < segments; s++)
                {
                    double ph = 2 * Math.PI * s / segments;
                    var u = new V3((float)(Math.Sin(th) * Math.Sin(ph)), (float)Math.Cos(th), (float)(Math.Sin(th) * Math.Cos(ph)));
                    pos.Add(shape(u));
                }
            }
            pos.Add(shape(new V3(0f, -1f, 0f)));
            int bottom = pos.Count - 1;
            var tri = new List<int>();
            int Ring(int r, int s) => 1 + (r - 1) * segments + ((s % segments) + segments) % segments;
            for (int s = 0; s < segments; s++) { tri.Add(0); tri.Add(Ring(1, s)); tri.Add(Ring(1, s + 1)); }
            for (int r = 1; r < rings - 1; r++)
                for (int s = 0; s < segments; s++)
                {
                    int a = Ring(r, s), b = Ring(r, s + 1), c = Ring(r + 1, s), d = Ring(r + 1, s + 1);
                    tri.Add(a); tri.Add(c); tri.Add(b);
                    tri.Add(b); tri.Add(c); tri.Add(d);
                }
            for (int s = 0; s < segments; s++) { tri.Add(bottom); tri.Add(Ring(rings - 1, s + 1)); tri.Add(Ring(rings - 1, s)); }
            var mesh = new MeshData { Positions = pos.ToArray(), Triangles = tri.ToArray() };
            mesh.Normals = SmoothNormals(mesh.Positions, mesh.Triangles);
            return mesh;
        }

        /// <summary>Normals made by averaging the faces around each corner (bigger faces count for more).</summary>
        public static V3[] SmoothNormals(V3[] pos, int[] tri)
        {
            var n = new V3[pos.Length];
            for (int k = 0; k < tri.Length; k += 3)
            {
                var face = V3.Cross(pos[tri[k + 1]] - pos[tri[k]], pos[tri[k + 2]] - pos[tri[k]]);
                n[tri[k]] += face; n[tri[k + 1]] += face; n[tri[k + 2]] += face;
            }
            for (int k = 0; k < n.Length; k++) n[k] = n[k].Normalised;
            return n;
        }

        /// <summary>Puts several shapes into one mesh, each scaled, turned about the vertical (radians) and moved.</summary>
        public static MeshData Combine(List<(MeshData mesh, V3 offset, float yaw, V3 scale)> parts)
        {
            var pos = new List<V3>();
            var nrm = new List<V3>();
            var tri = new List<int>();
            foreach (var (mesh, offset, yaw, scale) in parts)
            {
                float c = (float)Math.Cos(yaw), s = (float)Math.Sin(yaw);
                int start = pos.Count;
                for (int k = 0; k < mesh.Positions.Length; k++)
                {
                    var p = mesh.Positions[k];
                    p = new V3(p.X * scale.X, p.Y * scale.Y, p.Z * scale.Z);
                    pos.Add(new V3(p.X * c + p.Z * s, p.Y, -p.X * s + p.Z * c) + offset);
                    // Normals under a stretch: divide by the scale, then turn.
                    var q = mesh.Normals[k];
                    q = new V3(q.X / scale.X, q.Y / scale.Y, q.Z / scale.Z).Normalised;
                    nrm.Add(new V3(q.X * c + q.Z * s, q.Y, -q.X * s + q.Z * c));
                }
                foreach (int t in mesh.Triangles) tri.Add(start + t);
            }
            return new MeshData { Positions = pos.ToArray(), Normals = nrm.ToArray(), Triangles = tri.ToArray() };
        }
    }
}
