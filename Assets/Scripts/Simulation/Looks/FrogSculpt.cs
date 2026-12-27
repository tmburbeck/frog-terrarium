using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Sculpts a frog's body from soft, blended lumps: trunk, hips, head, snout, eye sockets, shoulders
    /// and the folds of skin between them. The lumps melt into each other the way clay does (a "signed
    /// distance field"), and the mesh is found by shooting rays out from the frog's spine to its skin.
    /// Corners carry smooth normals taken from the clay itself, and how sheltered each spot is, so folds
    /// and creases look dark. It is all made of numbers, so there is no model file and no licence.
    /// </summary>
    public static class FrogSculpt
    {
        /// <summary>How finely to make the shapes.</summary>
        public enum Level { Close, Middle, Far }

        /// <summary>
        /// The body with its eyelids, in frog units (see <see cref="FrogBuild"/>). Extras per corner: x how
        /// open to the light it is (0 in a deep fold, 1 in the open), y 1 on the rim of an eyelid, w 1 where a leg joins.
        /// </summary>
        public static MeshData Body(FrogBuild b, Level level)
        {
            int around = level == Level.Close ? 72 : level == Level.Middle ? 32 : 14;
            int rear = level == Level.Close ? 14 : level == Level.Middle ? 7 : 3, side = level == Level.Close ? 32 : level == Level.Middle ? 13 : 5,
                front = level == Level.Close ? 40 : level == Level.Middle ? 17 : 5;
            int rows = rear + side + front;
            const float backEnd = -0.36f;
            float frontEnd = b.SnoutZ - 0.32f;
            var o = new Builder();
            for (int r = 0; r <= rows; r++)
            {
                // From the tail end to the snout: a fan of rays at each end, straight out in between.
                float tilt, z;
                if (r <= rear) { z = backEnd; tilt = -90f + 90f * r / rear; }
                else if (r <= rear + side) { z = backEnd + (frontEnd - backEnd) * (r - rear) / side; tilt = 0f; }
                else { z = frontEnd; tilt = 90f * (r - rear - side) / front; }
                var from = new V3(0f, z < 0f ? 0f : 0.03f * z / frontEnd, z);
                float c = Cos(tilt), s = Sin(tilt);
                int count = r == 0 || r == rows ? 1 : around;
                for (int k = 0; k < count; k++)
                {
                    float a = 360f * k / around;
                    Cast(b, from, new V3(Sin(a) * c, Cos(a) * c, s).Normalised, level, o);
                }
            }
            int Ring(int r, int k) => r == 0 ? 0 : 1 + (r - 1) * around + (k % around);
            for (int r = 0; r < rows; r++)
                for (int k = 0; k < around; k++)
                {
                    int p = Ring(r, k), q = Ring(r, k + 1), u = r == rows - 1 ? 1 + (rows - 1) * around : Ring(r + 1, k), v = r == rows - 1 ? u : Ring(r + 1, k + 1);
                    if (r > 0) o.Triangle(p, v, q);
                    if (r < rows - 1) o.Triangle(p, u, v);
                }
            if (level != Level.Far)
                for (int s = -1; s <= 1; s += 2) Lid(b, s, level, o);
            return o.Mesh();
        }

        /// <summary>
        /// The lid that closes over the right eye (+1) or the left (-1) in a blink: half a hollow ball round
        /// the eye's middle, with its edge along X and its hollow towards -Y. Turned about X it wipes over the eye.
        /// </summary>
        public static MeshData Blink(FrogBuild b) => FrogShapes.Sphere(12, 20, u =>
        {
            float r = b.EyeR * (u.Y > 0f ? 1.035f : 1.0f);
            return new V3(u.X * r, Math.Max(u.Y, -0.02f) * r, u.Z * r);
        });

        /// <summary>The way the eye on a side looks (unit).</summary>
        public static V3 Gaze(FrogBuild b, int side) => new V3(b.Gaze.X * side, b.Gaze.Y, b.Gaze.Z).Normalised;

        // ------------------------------------------------------------------ the clay

        /// <summary>Distance from a point to the skin: negative inside the frog.</summary>
        public static float Clay(FrogBuild b, V3 p)
        {
            float x = Math.Abs(p.X);
            var q = new V3(x, p.Y, p.Z);
            // Trunk, flattened below so it sits; hips behind it, with the hump real frogs have over them.
            float d = Ellipsoid(q, 0f, b.TrunkY, -0.1f, b.TrunkW, b.TrunkH, b.TrunkL);
            d = Blend(d, Ellipsoid(q, 0f, -0.01f, -0.4f, b.HipW, b.HipH, 0.24f), 0.1f);
            d = Blend(d, Ellipsoid(q, 0f, b.TrunkY + b.TrunkH * 0.62f + b.Hump, -0.2f, 0.07f, 0.06f, 0.17f), 0.12f);
            // Head: broad at the jaws, narrowing to a rounded snout.
            float head = Ellipsoid(q, 0f, b.HeadY, 0.27f, b.HeadW, b.HeadH, 0.27f);
            head = Blend(head, Ellipsoid(q, 0f, b.SnoutY, b.SnoutZ - 0.17f, b.SnoutW, b.SnoutH, 0.17f), 0.11f);
            // The jaw, a rounded bar down each side to its corner.
            head = Blend(head, Capsule(q, new V3(b.HeadW * 0.8f, b.HeadY - 0.035f, b.MouthEnd), new V3(b.SnoutW * 0.45f, b.SnoutY - 0.02f, b.SnoutZ - 0.09f), 0.062f, 0.055f), 0.06f);
            // The sharp edge from eye to nostril.
            if (b.Canthus > 0f)
                head = Blend(head, Capsule(q, new V3(b.Eye.X * 0.86f, b.Eye.Y - 0.01f, b.Eye.Z + 0.06f), new V3(b.Nose.X, b.Nose.Y - 0.012f, b.Nose.Z - 0.03f), 0.03f, 0.024f), 0.02f + 0.05f * (1f - b.Canthus));
            d = Blend(d, head, 0.09f);
            // The floor of the mouth and the throat.
            d = Blend(d, Ellipsoid(q, 0f, b.HeadY - 0.085f, 0.3f, b.HeadW * 0.78f, 0.075f, 0.24f), 0.07f);
            // The bulge the eye sits in; the eyeball itself comes through it.
            d = Blend(d, Ball(q, b.Eye.X, b.Eye.Y, b.Eye.Z, b.EyeR * 1.1f), 0.075f);
            // Shoulders, and the haunch the thigh comes out of.
            // They reach a little way along the leg, so that body and leg run into each other without a seam.
            d = Blend(d, Capsule(q, b.Shoulder, b.Shoulder + new V3(0.062f, -0.022f, -0.05f), b.ArmR * 1.25f, b.ArmR * 0.95f), 0.1f);
            d = Blend(d, Capsule(q, b.Hip, b.Hip + new V3(0.085f, 0.004f, 0.095f), b.ThighR * 1.05f, b.ThighR * 0.97f), 0.08f);
            // The fold over the eardrum, down to the shoulder.
            if (b.Fold > 0f)
            {
                var top = new V3(b.Eye.X + b.EyeR * 0.45f, b.Eye.Y - 0.005f, b.Eye.Z - b.EyeR * 1.15f);
                var bend = new V3(b.Ear.X - 0.02f, b.Ear.Y + b.EarR + 0.016f, b.Ear.Z - 0.035f);
                var end = new V3(b.Shoulder.X + 0.03f, b.Shoulder.Y + 0.07f, b.Shoulder.Z - 0.01f);
                float r = 0.014f * b.Fold;
                d = Blend(d, Blend(Capsule(q, top, bend, r * 0.6f, r), Capsule(q, bend, end, r, r * 0.6f), 0.03f), 0.06f);
            }
            // The opening the eyeball shows through (its edge is under the lids).
            var g = b.Gaze.Normalised;
            d = -Blend(-d, Ball(q, b.Eye.X + g.X * b.EyeR * 0.82f, b.Eye.Y + g.Y * b.EyeR * 0.82f, b.Eye.Z + g.Z * b.EyeR * 0.82f, b.EyeR), b.EyeR * 0.7f);
            // The lower jaw sits just inside the upper lip.
            if (p.Z > b.MouthEnd - 0.06f)
            {
                float below = Smooth((b.MouthAt(p.Z) - p.Y) / 0.016f), ahead = Smooth((p.Z - b.MouthEnd + 0.06f) / 0.1f);
                float gone = 1f - Smooth((b.MouthAt(p.Z) - p.Y - 0.02f) / 0.09f);
                d += 0.013f * below * gone * ahead;
            }
            return d;
        }

        /// <summary>How far the skin is from a spot inside the frog, in a direction (the outermost skin, looking from outside in).</summary>
        private static float Reach(FrogBuild b, V3 from, V3 dir)
        {
            float t = 0.95f;
            for (int k = 0; k < 40; k++)
            {
                float d = Clay(b, from + dir * t);
                if (d < 0.0004f) break;
                t -= d * 0.85f;
                if (t < 0.01f) return 0.01f;
            }
            return t;
        }

        private static void Cast(FrogBuild b, V3 from, V3 dir, Level level, Builder o)
        {
            var p = from + dir * Reach(b, from, dir);
            var n = Slope(b, p);
            // Round the shoulder and the haunch the back's colour runs down onto the leg.
            float x = Math.Abs(p.X);
            float arm = 1f - Smooth((new V3(x - b.Shoulder.X - 0.05f, p.Y - b.Shoulder.Y + 0.02f, p.Z - b.Shoulder.Z + 0.04f).Length / b.ArmR - 1.2f) / 0.7f);
            float leg = 1f - Smooth((new V3(x - b.Hip.X - 0.07f, p.Y - b.Hip.Y, p.Z - b.Hip.Z - 0.07f).Length / b.ThighR - 1.0f) / 0.7f);
            o.Corner(p, n, level == Level.Far ? 1f : Open(b, p, n), 0f, 0f, Math.Max(arm, leg));
        }

        private static V3 Slope(FrogBuild b, V3 p)
        {
            const float e = 0.004f;
            return new V3(Clay(b, new V3(p.X + e, p.Y, p.Z)) - Clay(b, new V3(p.X - e, p.Y, p.Z)),
                          Clay(b, new V3(p.X, p.Y + e, p.Z)) - Clay(b, new V3(p.X, p.Y - e, p.Z)),
                          Clay(b, new V3(p.X, p.Y, p.Z + e)) - Clay(b, new V3(p.X, p.Y, p.Z - e))).Normalised;
        }

        /// <summary>How open to the light a spot is: in a fold the clay is nearer than the distance stepped away from it.</summary>
        private static float Open(FrogBuild b, V3 p, V3 n)
        {
            float shade = 0f, weight = 1f;
            for (int k = 1; k <= 4; k++)
            {
                float h = 0.018f * k;
                shade += weight * (h - Clay(b, p + n * h)) / h;
                weight *= 0.75f;
            }
            float open = 1f - 0.55f * shade;
            return open < 0f ? 0f : open > 1f ? 1f : open;
        }

        /// <summary>
        /// Lays things a frog wears on the body of a build. They are placed in shares of a plain egg-shaped
        /// body (x, y and z from -0.5 to 0.5): each moves out or in along its own direction until it is as far
        /// from the real skin as it was from the egg's. The result is in frog units.
        /// </summary>
        public static OutfitPiece[] Fit(OutfitPiece[] pieces, FrogBuild b, bool along)
        {
            var all = new OutfitPiece[pieces.Length];
            for (int k = 0; k < pieces.Length; k++)
            {
                var p = pieces[k];
                float round = (float)Math.Sqrt(p.At.X * p.At.X + p.At.Y * p.At.Y) / (float)Math.Sqrt(Math.Max(0.02f, 0.25f - p.At.Z * p.At.Z));
                var from = new V3(0f, 0f, p.At.Z * 1.3f);
                var dir = new V3(p.At.X, p.At.Y * 0.6f, 0f).Normalised;
                float skin = Reach(b, from, dir);
                p.At = from + dir * (skin * round);
                if (along) p.Up = Slope(b, from + dir * skin);
                all[k] = p;
            }
            return all;
        }

        // ------------------------------------------------------------------ eyelids

        /// <summary>
        /// The rim of skin round one eye: a lip that hugs the eyeball and slopes back into the head. The
        /// upper lid hangs over the eye a little; the lower one is thin.
        /// </summary>
        private static void Lid(FrogBuild b, int side, Level level, Builder o)
        {
            int around = level == Level.Close ? 40 : 18, rows = level == Level.Close ? 9 : 5;
            var g = Gaze(b, side);
            var right = V3.Cross(new V3(0f, 1f, 0f), g).Normalised;
            var up = V3.Cross(g, right);
            var c = new V3(b.Eye.X * side, b.Eye.Y, b.Eye.Z);
            int first = o.Count;
            var at = new V3[rows * around];
            for (int r = 0; r < rows; r++)
                for (int k = 0; k < around; k++)
                {
                    float a = 360f * k / around, ca = Cos(a), sa = Sin(a);
                    // How far from the middle of the eye the edge is: less above, by the hood.
                    float top = Math.Max(0f, sa), bottom = Math.Max(0f, -sa);
                    float edge = 63f - (4f + 40f * b.Hood) * top * top - 10f * bottom * bottom;
                    float t = r / (float)(rows - 1);
                    float thick = 0.1f + 0.045f * top;
                    // Round the lip first, then back along the ball and down into the head.
                    float angle = edge + (r == 0 ? 5f : 0f) + 62f * t * t;
                    float high = r == 0 ? 0.97f : 1f + thick * (float)Math.Sqrt(Math.Min(1f, t * 5f)) - (thick - 0.01f) * Smooth((t - 0.42f) / 0.58f);
                    float s = Sin(angle), f = Cos(angle);
                    at[r * around + k] = c + (g * f + right * (ca * s) + up * (sa * s)) * (b.EyeR * high);
                }
            for (int r = 0; r < rows; r++)
                for (int k = 0; k < around; k++)
                {
                    var p = at[r * around + k];
                    var along = at[r * around + (k + 1) % around] - at[r * around + (k + around - 1) % around];
                    var outw = at[Math.Min(rows - 1, r + 1) * around + k] - at[Math.Max(0, r - 1) * around + k];
                    var n = V3.Cross(outw, along).Normalised;
                    // Where the lid melts into the head it takes the head's own slope.
                    float melt = Smooth((r / (float)(rows - 1) - 0.35f) / 0.45f);
                    if (melt > 0f) n = (n * (1f - melt) + Slope(b, p) * melt).Normalised;
                    o.Corner(p, n, r == 0 ? 0.35f : r == 1 ? 0.75f : 1f, r <= 1 ? 1f : 1f - r / (rows - 1f));
                }
            for (int r = 0; r + 1 < rows; r++)
                for (int k = 0; k < around; k++)
                {
                    int p = first + r * around + k, q = first + r * around + (k + 1) % around;
                    o.Triangle(p, p + around, q + around);
                    o.Triangle(p, q + around, q);
                }
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>Collects corners and triangles for a mesh.</summary>
        internal sealed class Builder
        {
            private readonly List<V3> _p = new List<V3>(), _n = new List<V3>();
            private readonly List<float> _e = new List<float>();
            private readonly List<int> _t = new List<int>();
            public int Count => _p.Count;
            public int Corner(V3 p, V3 n, float open, float mark, float thin = 0f, float root = 0f)
            {
                _p.Add(p); _n.Add(n);
                _e.Add(open); _e.Add(mark); _e.Add(thin); _e.Add(root);
                return _p.Count - 1;
            }
            public void Triangle(int a, int b, int c) { _t.Add(a); _t.Add(b); _t.Add(c); }
            public MeshData Mesh() => new MeshData { Positions = _p.ToArray(), Normals = _n.ToArray(), Triangles = _t.ToArray(), Extras = _e.ToArray() };
        }

        private static float Sin(float degrees) => (float)Math.Sin(degrees * Math.PI / 180.0);
        private static float Cos(float degrees) => (float)Math.Cos(degrees * Math.PI / 180.0);
        private static float Smooth(float t) { t = t < 0f ? 0f : t > 1f ? 1f : t; return t * t * (3f - 2f * t); }

        /// <summary>Joins two lumps with a smooth fillet about k wide.</summary>
        private static float Blend(float a, float b, float k)
        {
            float h = Math.Max(k - Math.Abs(a - b), 0f) / k;
            return Math.Min(a, b) - h * h * h * k * (1f / 6f);
        }

        private static float Ball(V3 p, float x, float y, float z, float r)
        {
            float dx = p.X - x, dy = p.Y - y, dz = p.Z - z;
            return (float)Math.Sqrt(dx * dx + dy * dy + dz * dz) - r;
        }

        private static float Ellipsoid(V3 p, float x, float y, float z, float rx, float ry, float rz)
        {
            float dx = (p.X - x) / rx, dy = (p.Y - y) / ry, dz = (p.Z - z) / rz;
            float k0 = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            dx /= rx; dy /= ry; dz /= rz;
            float k1 = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            return k1 < 1e-6f ? -Math.Min(rx, Math.Min(ry, rz)) : k0 * (k0 - 1f) / k1;
        }

        private static float Capsule(V3 p, V3 a, V3 b, float ra, float rb)
        {
            var pa = p - a;
            var ba = b - a;
            float h = V3.Dot(pa, ba) / V3.Dot(ba, ba);
            h = h < 0f ? 0f : h > 1f ? 1f : h;
            return (pa - ba * h).Length - (ra + (rb - ra) * h);
        }
    }
}
