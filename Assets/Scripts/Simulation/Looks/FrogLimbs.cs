using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// A frog's legs, each in one piece from the body to the tips of its toes, so nothing shows a join.
    /// The mesh is laid out straight: Z counts the bones (0 to 1 thigh, 1 to 2 shin, 2 to 3 foot; or upper
    /// arm, forearm and hand), X goes across and Y is the upper side. The frog skin shader bends it along
    /// the three bones it is given (see FrogLegBend in FrogSkin.shader; <see cref="Bend"/> is the same sum).
    /// Extras per corner: x how open to the light, y 1 on a toe pad, z how thin it is (webs let light through).
    /// </summary>
    public static class FrogLimbs
    {
        /// <summary>One leg. <paramref name="side"/> is +1 for the right, -1 for the left (its toes are mirrored).</summary>
        public static MeshData Leg(FrogBuild b, bool front, int side, FrogSculpt.Level level)
        {
            var o = new FrogSculpt.Builder();
            bool far = level == FrogSculpt.Level.Far, close = level == FrogSculpt.Level.Close;
            int around = close ? 18 : far ? 5 : 9;
            // Thickness along the leg: a thick thigh, a narrow knee, a calf, a thin ankle and a flat palm.
            float r0 = front ? b.ArmR : b.ThighR;
            float[] at, wide, high;
            if (front)
            {
                at = new[] { -0.3f, 0f, 0.3f, 0.6f, 0.85f, 1f, 1.2f, 1.45f, 1.75f, 1.92f, 2.02f, 2.15f, 2.3f, 2.38f };
                wide = new[] { 0.1f, 0.95f, 0.98f, 0.82f, 0.74f, 0.76f, 0.88f, 0.9f, 0.68f, 0.58f, 0.62f, 0.85f, 0.8f, 0.3f };
                high = new[] { 0.1f, 0.95f, 0.98f, 0.84f, 0.76f, 0.78f, 0.84f, 0.82f, 0.62f, 0.5f, 0.46f, 0.36f, 0.24f, 0.1f };
            }
            else
            {
                at = new[] { -0.25f, 0f, 0.25f, 0.5f, 0.78f, 0.93f, 1.05f, 1.2f, 1.42f, 1.7f, 1.88f, 2f, 2.1f, 2.22f, 2.35f, 2.47f, 2.55f };
                wide = new[] { 0.1f, 0.9f, 1.08f, 0.98f, 0.72f, 0.58f, 0.54f, 0.6f, 0.68f, 0.5f, 0.38f, 0.37f, 0.36f, 0.33f, 0.43f, 0.42f, 0.16f };
                high = new[] { 0.1f, 0.9f, 1.02f, 0.94f, 0.7f, 0.58f, 0.54f, 0.6f, 0.66f, 0.48f, 0.36f, 0.34f, 0.31f, 0.24f, 0.2f, 0.14f, 0.05f };
            }
            int rings = close ? 54 : far ? 9 : 22;
            float start = at[0], end = at[at.Length - 1];
            for (int r = 0; r <= rings; r++)
            {
                float s = Spread(start, end, r / (float)rings);
                float w = Curve(at, wide, s) * r0, h = Curve(at, high, s) * r0;
                float slope = (Curve(at, wide, s + 0.02f) - Curve(at, wide, s - 0.02f)) * r0 / 0.04f / 0.44f;
                for (int k = 0; k < around; k++)
                {
                    double a = 2.0 * Math.PI * k / around;
                    float sin = (float)Math.Sin(a), cos = (float)Math.Cos(a);
                    o.Corner(new V3(sin * w, cos * h, s), new V3(sin / Math.Max(w, 1e-4f), cos / Math.Max(h, 1e-4f), 0f).Normalised + new V3(0f, 0f, -slope),
                        s < 0.35f ? 0.45f + 0.55f * Math.Max(0f, s) / 0.35f : 1f, 0f);
                }
            }
            for (int r = 0; r < rings; r++)
                for (int k = 0; k < around; k++)
                {
                    int p = r * around + k, q = r * around + (k + 1) % around;
                    o.Triangle(p, q + around, q);
                    o.Triangle(p, p + around, q + around);
                }
            Foot(b, front, side, level, r0, o);
            var m = o.Mesh();
            for (int k = 0; k < m.Normals.Length; k++) m.Normals[k] = m.Normals[k].Normalised;
            return m;
        }

        // Each toe from the inner side out: how far along the foot it starts, its angle (degrees, + outwards) and length (feet long).
        private static readonly float[] ToeFrom = { 2.32f, 2.36f, 2.39f, 2.4f, 2.37f }, ToeTurn = { -58f, -34f, -12f, 10f, 38f }, ToeLong = { 0.28f, 0.4f, 0.52f, 0.64f, 0.5f };
        private static readonly float[] FingerFrom = { 2.1f, 2.2f, 2.22f, 2.16f }, FingerTurn = { -66f, -24f, 14f, 54f }, FingerLong = { 0.62f, 0.72f, 0.95f, 0.76f };
        /// <summary>How long a foot and a hand are in frog units, for the shape of the toes (the pose sets the real length).</summary>
        public const float FootLong = 0.46f, HandLong = 0.2f;

        private static void Foot(FrogBuild b, bool front, int side, FrogSculpt.Level level, float r0, FrogSculpt.Builder o)
        {
            bool far = level == FrogSculpt.Level.Far, close = level == FrogSculpt.Level.Close;
            float unit = front ? HandLong : FootLong;
            var from = front ? FingerFrom : ToeFrom;
            var turn = front ? FingerTurn : ToeTurn;
            var length = front ? FingerLong : ToeLong;
            int toes = from.Length;
            float palm = (front ? 0.3f : 0.22f) * r0;
            // Where a toe is, t along it (0 at the palm, 1 at the tip), in frog units past the ankle: slightly bowed and arched.
            V3 Toe(int k, float t)
            {
                float spread = turn[k] * (1f - 0.22f * t) * (float)Math.PI / 180f, len = length[k] * unit;
                float x0 = ((k / (toes - 1f)) - 0.5f) * 1.1f * palm * (front ? 2.2f : 1.7f);
                float arch = 0.018f * 4f * t * (1f - t) * (front ? 0.8f : 1f);
                return new V3((x0 + (float)Math.Sin(spread) * len * t) * side, arch - 0.004f, (from[k] - 2f) * unit + (float)Math.Cos(spread) * len * t);
            }
            V3 Out(V3 p) => new V3(p.X, p.Y, 2f + p.Z / unit);

            int seg = close ? 10 : far ? 3 : 5, steps = close ? 13 : far ? 2 : 5;
            for (int k = 0; k < toes; k++)
            {
                if (far && k % 2 == 1) continue;
                int first = o.Count;
                for (int s = 0; s <= steps; s++)
                {
                    float t = Along(s / (float)steps);
                    var p = Toe(k, t);
                    var ahead = (Toe(k, Math.Min(1f, t + 0.05f)) - Toe(k, Math.Max(0f, t - 0.05f))).Normalised;
                    var across = V3.Cross(new V3(0f, 1f, 0f), ahead).Normalised;
                    var up = V3.Cross(ahead, across);
                    // Thin, with little swellings at the joints, and a disc at the end of a climbing frog's toes.
                    float w = b.ToeR * (front ? 1.05f : 1f) * (1.25f - 0.5f * t) * (1f + 0.16f * Bump(t, 0.36f, 0.1f) + 0.16f * Bump(t, 0.68f, 0.09f));
                    float h = w * 0.85f, round = b.ToeR * (0.9f + 0.95f * b.Pads), padAt = 1f - round / (length[k] * unit), disc = (t - padAt) / (1f - padAt);
                    // The pad is a flat round disc: a circle seen from above, drawn round the last part of the toe.
                    float across0 = disc > -1f ? (float)Math.Sqrt(Math.Max(0f, 1f - disc * disc)) : 0f, pad = across0 * b.Pads;
                    float wide = b.Pads > 0f ? round * across0 : 0f;
                    float close1 = disc > 0f ? across0 : 1f;
                    if (far) { w *= 1.6f; h *= 1.4f; }
                    w = Math.Max(w * close1, wide * (far ? 1.4f : 1f)); h *= close1;
                    float tip = disc > 0f ? 1.5f * disc * disc : 0f;
                    for (int j = 0; j < seg; j++)
                    {
                        double a = 2.0 * Math.PI * j / seg;
                        float sin = (float)Math.Sin(a), cos = (float)Math.Cos(a);
                        var n = (across * sin + up * (cos * 1.2f) + ahead * tip).Normalised;
                        o.Corner(Out(p + across * (sin * w) + up * (cos * h)), n, 1f, Math.Min(1f, pad), 0.35f);
                    }
                }
                for (int s = 0; s < steps; s++)
                    for (int j = 0; j < seg; j++)
                    {
                        int p = first + s * seg + j, q = first + s * seg + (j + 1) % seg;
                        o.Triangle(p, q + seg, q);
                        o.Triangle(p, p + seg, q + seg);
                    }
            }
            // The web: a thin sheet between neighbouring toes, scalloped at its edge.
            float web = front ? b.HandWeb : b.Web;
            if (web <= 0f || far) return;
            int m = close ? 7 : 3, l = close ? 9 : 3;
            for (int k = 0; k + 1 < toes; k++)
                for (int face = 1; face >= -1; face -= 2)
                {
                    int first = o.Count;
                    for (int i = 0; i <= l; i++)
                        for (int j = 0; j <= m; j++)
                        {
                            float u = j / (float)m, v = i / (float)l * web * (1f - 0.42f * 4f * u * (1f - u));
                            // Each side reaches as far along its own toe.
                            float la = length[k], lb = length[k + 1], shorter = Math.Min(la, lb);
                            var p = Toe(k, v * shorter / la * 1.15f) * (1f - u) + Toe(k + 1, v * shorter / lb * 1.15f) * u;
                            p += new V3(0f, 0.0012f * face - 0.009f * 4f * u * (1f - u) * v, 0f);
                            o.Corner(Out(p), new V3(0f, face, 0f), 0.92f, 0f, 1f);
                        }
                    for (int i = 0; i < l; i++)
                        for (int j = 0; j < m; j++)
                        {
                            int p = first + i * (m + 1) + j, q = p + 1, r = p + m + 1, s = r + 1;
                            if (face * side > 0) { o.Triangle(p, r, s); o.Triangle(p, s, q); }
                            else { o.Triangle(p, s, r); o.Triangle(p, q, s); }
                        }
                }
        }

        /// <summary>Spreads the rings along a leg: three times as many round the knee and ankle, where it bends sharply.</summary>
        private static float Spread(float start, float end, float share)
        {
            const float zone = 2f * Rounding, extra = 2f;
            float total = end - start + 2f * zone * extra, left = share * total, s = start;
            for (int joint = 1; joint <= 2; joint++)
            {
                float straight = joint - Rounding - s;
                if (left <= straight) return s + left;
                left -= straight;
                s = joint - Rounding;
                if (left <= zone * (1f + extra)) return s + left / (1f + extra);
                left -= zone * (1f + extra);
                s = joint + Rounding;
            }
            return Math.Min(end, s + left);
        }

        /// <summary>Spreads the rings along a toe, closer together towards the tip.</summary>
        private static float Along(float s) => s < 0.45f ? s * 1.65f : 0.7425f + (1f - 0.7425f) * (float)Math.Sin((s - 0.45f) / 0.55f * Math.PI * 0.5);

        /// <summary>
        /// Where a corner of a leg mesh ends up: along the bones (their ends given from the hip or
        /// shoulder), rounding the joints. The shader does the same; this copy is for tests.
        /// </summary>
        public static V3 Bend(V3 p, V3 knee, V3 ankle, V3 toe, V3 up, V3 footUp, float thick)
        {
            bool second = p.Z > 1.5f;
            V3 a = second ? knee : new V3(0f, 0f, 0f), j = second ? ankle : knee, c = second ? toe : ankle;
            float at = p.Z - (second ? 2f : 1f);
            const float w = Rounding;
            float t = Math.Max(0f, Math.Min(1f, (at + w) / (2f * w)));
            V3 d1 = j - a, d2 = c - j;
            var way = d1 * (1f - t) + d2 * t;
            // A smooth curve through the joint, straight on either side of it.
            var middle = j + d1 * (-w * (1f - t) * (1f - t)) + d2 * (w * t * t);
            if (at < -w) middle = j + d1 * at;
            if (at > w) middle = j + d2 * at;
            float f = Math.Max(0f, Math.Min(1f, (p.Z - 1.7f) / 0.4f));
            f = f * f * (3f - 2f * f);
            var ahead = way.Normalised;
            var side = V3.Cross(up * (1f - f) + footUp * f, ahead).Normalised;
            return middle + (side * p.X + V3.Cross(ahead, side) * p.Y) * thick;
        }

        /// <summary>How far each side of a joint the bend is rounded, in bones.</summary>
        public const float Rounding = 0.2f;

        private static float Bump(float v, float centre, float width)
        {
            float d = (v - centre) / width;
            return (float)Math.Exp(-d * d);
        }

        /// <summary>A smooth line through some points.</summary>
        private static float Curve(float[] at, float[] value, float s)
        {
            int n = at.Length;
            if (s <= at[0]) return value[0];
            if (s >= at[n - 1]) return value[n - 1];
            int k = 0;
            while (s > at[k + 1]) k++;
            float h = at[k + 1] - at[k], t = (s - at[k]) / h;
            float Slope(int i)
            {
                if (i == 0 || i == n - 1) return 0f;
                float l = (value[i] - value[i - 1]) / (at[i] - at[i - 1]), r = (value[i + 1] - value[i]) / (at[i + 1] - at[i]);
                return l * r <= 0f ? 0f : 2f * l * r / (l + r);
            }
            float m0 = Slope(k) * h, m1 = Slope(k + 1) * h, t2 = t * t, t3 = t2 * t;
            return (2f * t3 - 3f * t2 + 1f) * value[k] + (t3 - 2f * t2 + t) * m0 + (-2f * t3 + 3f * t2) * value[k + 1] + (t3 - t2) * m1;
        }
    }
}
