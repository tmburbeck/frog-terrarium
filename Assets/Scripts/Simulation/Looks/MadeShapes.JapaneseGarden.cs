using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Themed landmarks part 2, the Japanese garden: a five-storey pagoda, a torii gate, an arched
    /// moon bridge, a stone lantern and a tea house. Inspired by real Japanese styles; built from
    /// numbers like the other made shapes. Front at -Z, standing on y = 0.
    /// </summary>
    public static partial class MadeShapes
    {
        private static readonly V3 RoofGrey = new V3(0.24f, 0.25f, 0.27f);
        private static readonly V3 DarkWood = new V3(0.2f, 0.13f, 0.09f);
        private static readonly V3 ShojiPaper = new V3(0.95f, 0.93f, 0.86f);

        // ---- Pagoda ----

        public const int PagodaStoreys = 5;

        /// <summary>The pagoda's storey k: the height of its roof's eaves, the half width of its walls and how far its eaves reach (from the middle to a side), at scale 1.</summary>
        public static void PagodaStorey(float sx, float sy, int k, out float eaveY, out float halfWall, out float eave, out float rise)
        {
            float baseH = 0.08f, spire = sy * 0.2f, storeyH = (sy - baseH - spire) / PagodaStoreys;
            halfWall = sx * (0.24f - k * 0.025f);
            eaveY = baseH + k * storeyH + storeyH * 0.62f;
            eave = halfWall + sx * 0.2f;
            rise = storeyH * 0.32f;
        }

        /// <summary>A spot on the pagoda's roof k, in the middle of a side, t of the way up from the eave (0) to the wall (1): how far out it is and how high.</summary>
        public static void PagodaPerch(float sx, float sy, int k, float t, out float distance, out float y)
        {
            PagodaStorey(sx, sy, k, out float eaveY, out float halfWall, out float eave, out float rise);
            float top = halfWall * 0.95f / eave;
            distance = eave * (1f - t * (1f - top));
            y = eaveY + rise * t * t;
        }

        /// <summary>
        /// A five-storey pagoda (inspired by Japanese temple towers): a stone base, red timber storeys
        /// that step in as they rise, each under a wide curved roof with turned-up corners, and a
        /// bronze spire of rings on top. Frogs hop up it from roof to roof.
        /// </summary>
        public static MeshData Pagoda(float sx, float sy)
        {
            var b = new ShapeBuilder();
            float baseH = 0.08f, spire = sy * 0.2f, storeyH = (sy - baseH - spire) / PagodaStoreys;
            Frustum(b, 0f, 0f, 0f, baseH, sx * 0.42f, sx * 0.42f, sx * 0.4f, sx * 0.4f, Surface.Stone, new V3(0.7f, 0.68f, 0.64f), 0f);
            float y = baseH;
            for (int k = 0; k < PagodaStoreys; k++)
            {
                PagodaStorey(sx, sy, k, out float eaveY, out float hb, out float eave, out float rise);
                float wallH = eaveY - y;
                b.Box(new V3(0f, y + wallH * 0.5f, 0f), new V3(hb * 2f, wallH, hb * 2f), Surface.Planks, White, 1f, 1, 0f);
                // White panels and a dark door or window on each side.
                for (int f = 0; f < 4; f++)
                {
                    double a = Math.PI * 0.5 * f;
                    var n = new V3((float)Math.Sin(a), 0f, -(float)Math.Cos(a));
                    var across = new V3(-n.Z, 0f, n.X);
                    for (int side = -1; side <= 1; side += 2)
                        b.Box(new V3(0f, y + wallH * 0.5f, 0f) + n * (hb + 0.002f) + across * (side * hb * 0.62f), across, new V3(0f, 1f, 0f), n,
                            new V3(hb * 0.22f, wallH * 0.36f, 0.004f), Surface.Stone, ShojiPaper, 0f, 1);
                    b.Box(new V3(0f, y + wallH * (k == 0 ? 0.4f : 0.5f), 0f) + n * (hb + 0.003f), across, new V3(0f, 1f, 0f), n,
                        new V3(hb * 0.26f, wallH * (k == 0 ? 0.4f : 0.3f), 0.004f), Surface.Planks, new V3(0.12f, 0.08f, 0.06f), 0f, 1);
                }
                float r = eave * 1.414f;
                SweptRoof(b, new V3(0f, eaveY, 0f), 4, r, rise, (hb * 0.95f * 1.414f) / r, 0.06f, Math.PI * 0.25, Surface.Blocks, RoofGrey, 0f, 0.04f);
                y += storeyH;
            }
            // The spire: a post with rings and a top jewel.
            PagodaStorey(sx, sy, PagodaStoreys - 1, out float lastEave, out _, out _, out float lastRise);
            float sBase = lastEave + lastRise;
            Frustum(b, 0f, 0f, sBase - 0.01f, sBase + 0.06f, 0.08f, 0.08f, 0.06f, 0.06f, Surface.Metal, new V3(0.36f, 0.3f, 0.22f), 0f);
            Rod(b, new V3(0f, sBase, 0f), new V3(0f, sy - 0.04f, 0f), 0.012f, Surface.Metal, new V3(0.42f, 0.34f, 0.22f), 0f);
            float rings = sy - 0.1f - sBase;
            for (int k = 0; k < 7; k++)
                Disc(b, new V3(0f, sBase + 0.09f + k * (rings - 0.09f) / 7f, 0f), 0.04f - k * 0.002f, 0.012f, Surface.Metal, new V3(0.45f, 0.36f, 0.22f), 0f);
            Lathe(b, new V3(0f, sy - 0.07f, 0f), new[] { 0f, 0.025f, 0.05f, 0.07f }, new[] { 0.012f, 0.025f, 0.018f, 0f }, 12, Surface.Metal, Gold, 0f);
            return b.Build();
        }

        // ---- Torii gate ----

        /// <summary>The torii's opening: half its width and the height of the lower beam, at scale 1. Tall enough for the builder.</summary>
        public const float ToriiHalfWidth = 0.32f, ToriiTop = 0.98f;

        /// <summary>
        /// A torii gate, like those that stand at Japanese shrines: two round posts on black footings,
        /// a straight tie beam with a little name plaque, and a long top beam whose ends sweep up.
        /// Frogs, and you in first person, walk through it.
        /// </summary>
        public static MeshData ToriiGate(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float post = ToriiHalfWidth + 0.05f, r = 0.035f, black = 0.08f;
            var ink = new V3(0.07f, 0.07f, 0.07f);
            for (int side = -1; side <= 1; side += 2)
            {
                // Posts lean in a touch.
                Rod(b, new V3(side * post, 0f, 0f), new V3(side * (post - 0.02f), sy - 0.1f, 0f), r, Surface.Planks, White, 1f, 12);
                Lathe(b, new V3(side * post, 0f, 0f), new[] { 0f, black, black + 0.01f }, new[] { r * 1.35f, r * 1.3f, r * 1.05f }, 12, Surface.Stone, ink, 0f, 0f, true);
            }
            // The tie beam (nuki), poking out past the posts.
            float nuki = ToriiTop + 0.03f;
            b.Box(new V3(0f, nuki, 0f), new V3(sx * 0.84f, 0.05f, 0.04f), Surface.Planks, White, 1f, 0);
            // The plaque between the beams.
            b.Box(new V3(0f, nuki + 0.07f, -0.005f), new V3(0.1f, 0.1f, 0.03f), Surface.Planks, ink, 0f, 1);
            b.Box(new V3(0f, nuki + 0.07f, -0.021f), new V3(0.075f, 0.075f, 0.004f), Surface.Metal, Gold, 0f, 1);
            // The top beams: a red one, then the black capping beam, both curving up at the ends.
            const int segs = 10;
            for (int layer = 0; layer < 2; layer++)
            {
                float y = sy - 0.1f + layer * 0.05f, h = layer == 0 ? 0.05f : 0.05f, half = sx * 0.5f - (layer == 0 ? 0.04f : 0f);
                for (int k = 0; k < segs; k++)
                {
                    float x0 = -half + 2f * half * k / segs, x1 = -half + 2f * half * (k + 1) / segs;
                    float u0 = Math.Abs(x0) / half, u1 = Math.Abs(x1) / half;
                    float lift0 = 0.06f * u0 * u0 * u0, lift1 = 0.06f * u1 * u1 * u1;
                    var p0 = new V3(x0, y + lift0, 0f); var p1 = new V3(x1, y + lift1, 0f);
                    var along = (p1 - p0).Normalised;
                    var up = V3.Cross(new V3(0f, 0f, 1f), along);
                    if (up.Y < 0f) up = up * -1f;
                    b.Box((p0 + p1) * 0.5f, along, up, new V3(0f, 0f, 1f), new V3((p1 - p0).Length * 0.5f + 0.002f, h * 0.5f, (layer == 0 ? 0.03f : 0.04f)),
                        Surface.Planks, layer == 0 ? White : ink, layer == 0 ? 1f : 0f, 0);
                }
            }
            return b.Build();
        }

        // ---- Moon bridge ----

        /// <summary>The moon bridge's deck: how high it is at the ends and how much higher in the middle, at scale 1.</summary>
        public const float MoonEnd = 0.03f, MoonRise = 0.42f;

        /// <summary>Height of the moon bridge's deck at t (0 = one end, 1 = the other), at scale 1: a tall round hump.</summary>
        public static float MoonDeck(float t)
        {
            t = t < 0f ? 0f : (t > 1f ? 1f : t);
            return MoonEnd + MoonRise * (float)Math.Pow(Math.Sin(Math.PI * t), 0.7);
        }

        /// <summary>The bridges frogs walk over the top of (the stone footbridge, the moon bridge, the rope bridge...).</summary>
        public static bool IsBridge(PartKind kind) => kind == PartKind.Bridge || kind == PartKind.MoonBridge || kind == PartKind.ZigzagBridge || kind == PartKind.VenetianBridge || kind == PartKind.RopeBridge;

        /// <summary>A bridge's deck height at t along it, at scale 1.</summary>
        public static float DeckAt(PartKind kind, float t)
            => kind == PartKind.MoonBridge ? MoonDeck(t) : kind == PartKind.ZigzagBridge ? ZigzagDeck : kind == PartKind.VenetianBridge ? VeniceDeck(t) : kind == PartKind.RopeBridge ? RopeDeck(t) : BridgeDeck(t);

        /// <summary>
        /// A moon bridge (a Japanese drum bridge): a thin wooden deck in a tall round arch, so it and its
        /// reflection make a full circle over a pond, with lacquered railings and bronze post caps.
        /// </summary>
        public static MeshData MoonBridge(float sx, float sz)
        {
            var b = new ShapeBuilder();
            const int slices = 20;
            float inner = sx * 0.5f - 0.03f, thick = 0.035f, rail = 0.11f;
            var planks = new V3(0.5f, 0.36f, 0.24f);
            for (int k = 0; k < slices; k++)
            {
                float t0 = k / (float)slices, t1 = (k + 1) / (float)slices;
                float z0 = -sz * 0.5f + sz * t0, z1 = -sz * 0.5f + sz * t1;
                var p0 = new V3(0f, MoonDeck(t0), z0); var p1 = new V3(0f, MoonDeck(t1), z1);
                var along = (p1 - p0).Normalised;
                var up = V3.Cross(along, new V3(1f, 0f, 0f));
                if (up.Y < 0f) up = up * -1f;
                float shade = 0.92f + 0.1f * NatureShapes.Hash(331, k, 1);
                float len = (p1 - p0).Length * 0.5f + 0.003f;
                // The deck, then a beam under each edge.
                b.Box((p0 + p1) * 0.5f - up * (thick * 0.5f), new V3(1f, 0f, 0f), up, along, new V3(inner, thick * 0.5f, len), Surface.Planks, planks * shade, 0f, 0, 0.05f);
                for (int side = -1; side <= 1; side += 2)
                {
                    b.Box((p0 + p1) * 0.5f + new V3(side * (inner + 0.015f), 0f, 0f) - up * (thick * 0.6f), new V3(1f, 0f, 0f), up, along,
                        new V3(0.015f, thick * 0.9f, len), Surface.Planks, White, 1f, 2);
                    // The handrail along the top.
                    b.Box((p0 + p1) * 0.5f + new V3(side * (inner + 0.015f), rail, 0f), new V3(1f, 0f, 0f), up, along,
                        new V3(0.014f, 0.01f, len), Surface.Planks, White, 1f, 2);
                }
            }
            // Railing posts with bronze onion caps at the ends.
            for (int k = 0; k <= slices; k += 4)
            {
                float t = k / (float)slices, z = -sz * 0.5f + sz * t, d = MoonDeck(t);
                bool end = k == 0 || k == slices;
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * (inner + 0.015f);
                    float bottom = end ? 0f : d - thick;
                    b.Box(new V3(x, (bottom + d + rail + 0.01f) * 0.5f, z), new V3(0.026f, d + rail + 0.01f - bottom, 0.026f), Surface.Planks, White, 1f, 1);
                    if (end) Lathe(b, new V3(x, d + rail + 0.01f, z), new[] { 0f, 0.012f, 0.03f, 0.05f, 0.06f }, new[] { 0.018f, 0.022f, 0.02f, 0.008f, 0f }, 10, Surface.Metal, new V3(0.62f, 0.48f, 0.26f), 0f);
                }
            }
            return b.Build();
        }

        // ---- Stone lantern ----

        /// <summary>
        /// A stone garden lantern (a toro): a round foot and post, a six-sided platform, a firebox with
        /// glowing windows, a wide six-sided roof with curled corners and a jewel on top. It lights
        /// the ground round it at night.
        /// </summary>
        public static MeshData StoneLantern(float sx, float sy)
        {
            var b = new ShapeBuilder();
            float r = sx * 0.5f;
            Lathe(b, new V3(0f, 0f, 0f), new[] { 0f, 0.05f, 0.07f }, new[] { r * 0.8f, r * 0.75f, r * 0.45f }, 6, Surface.Stone, White, 1f, 0f, true);
            Lathe(b, new V3(0f, 0.06f, 0f), new[] { 0f, sy * 0.4f }, new[] { r * 0.32f, r * 0.28f }, 14, Surface.Stone, White, 1f);
            float plat = 0.06f + sy * 0.4f;
            Lathe(b, new V3(0f, plat - 0.01f, 0f), new[] { 0f, 0.04f, 0.05f }, new[] { r * 0.4f, r * 0.72f, r * 0.68f }, 6, Surface.Stone, White, 1f, 0f, true);
            Lathe(b, new V3(0f, plat + 0.045f, 0f), new[] { 0f, 0.0005f }, new[] { r * 0.68f, 0.0005f }, 6, Surface.Stone, White, 1f);
            // The firebox: six stone panels with a glowing window in two of them, front and back.
            float fb = plat + 0.05f, fh = sy * 0.2f, fr = r * 0.52f;
            Lathe(b, new V3(0f, fb, 0f), new[] { 0f, fh }, new[] { fr, fr }, 6, Surface.Stone, White, 1f);
            b.Box(new V3(0f, fb + fh * 0.5f, 0f), new V3(fr * 1.5f, fh * 0.92f, fr * 1.5f), Surface.Glow, WarmGlass, 0f, 1, NightGlow + 1f);
            for (int side = -1; side <= 1; side += 2)
            {
                // Glowing windows: a square and a round one.
                b.Box(new V3(0f, fb + fh * 0.5f, side * fr * 0.87f), new V3(fr * 0.6f, fh * 0.55f, 0.012f), Surface.Glow, WarmGlass, 0f, 1, NightGlow + 1f);
                b.Box(new V3(side * fr * 0.87f, fb + fh * 0.5f, 0f), new V3(0.012f, fh * 0.4f, fr * 0.4f), Surface.Glow, WarmGlass, 0f, 1, NightGlow + 1f);
            }
            // The roof and the jewel.
            float roof = fb + fh;
            SweptRoof(b, new V3(0f, roof, 0f), 6, r * 1.0f, sy * 0.1f, 0.2f, 0.03f, Math.PI / 6, Surface.Stone, White, 1f);
            Lathe(b, new V3(0f, roof + sy * 0.1f - 0.005f, 0f), new[] { 0f, 0.015f, 0.035f, 0.055f, 0.07f }, new[] { 0.025f, 0.03f, 0.03f, 0.015f, 0f }, 12, Surface.Stone, White, 1f);
            return b.Build();
        }

        /// <summary>The tea house's veranda floor height, at scale 1.</summary>
        public const float TeaFloor = 0.14f;

        // ---- Tea house ----

        /// <summary>
        /// A little tea house: a raised wooden floor on short posts, a veranda along the front, paper
        /// sliding screens (one slid open) and a curved hip roof. Frogs sit on the veranda.
        /// </summary>
        public static MeshData TeaHouse(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hx = sx * 0.4f, hz = sz * 0.3f, back = sz * 0.08f, wallH = sy * 0.42f;
            var wood = new V3(0.5f, 0.36f, 0.24f);
            // Posts and the floor.
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                    b.Box(new V3(i * (hx - 0.02f), TeaFloor * 0.5f, back + j * (hz - 0.02f)), new V3(0.04f, TeaFloor, 0.04f), Surface.Stone, new V3(0.6f, 0.58f, 0.55f), 0f, 1);
            b.Box(new V3(0f, TeaFloor - 0.015f, back), new V3(hx * 2f, 0.03f, hz * 2f), Surface.Planks, wood, 0f, 0, 0.06f);
            // The veranda.
            float vz0 = back - hz - 0.16f, vz1 = back - hz;
            b.Box(new V3(0f, TeaFloor - 0.012f, (vz0 + vz1) * 0.5f), new V3(hx * 2f + 0.06f, 0.024f, vz1 - vz0), Surface.Planks, wood * 1.1f, 0f, 0, 0.04f);
            for (int i = -1; i <= 1; i += 2)
                b.Box(new V3(i * (hx + 0.01f), TeaFloor * 0.5f, vz0 + 0.02f), new V3(0.035f, TeaFloor, 0.035f), Surface.Planks, DarkWood, 0f, 1);
            // Walls: dark posts at the corners, plaster sides and back, paper screens at the front.
            b.Box(new V3(0f, TeaFloor + wallH * 0.5f, back + 0.01f), new V3(hx * 2f - 0.02f, wallH, hz * 2f - 0.02f), Surface.Stone, White, 1f, 1);
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                    b.Box(new V3(i * (hx - 0.01f), TeaFloor + wallH * 0.5f, back + j * (hz - 0.01f)), new V3(0.035f, wallH, 0.035f), Surface.Planks, DarkWood, 0f, 1);
            const int panels = 4;
            float pw = (hx * 2f - 0.04f) / panels, front = back - hz - 0.002f;
            for (int k = 0; k < panels; k++)
            {
                float x = -hx + 0.02f + pw * (k + 0.5f);
                bool open = k == 1;
                b.Box(new V3(x, TeaFloor + wallH * 0.48f, front), new V3(pw - 0.008f, wallH * 0.92f, 0.006f), Surface.Stone, open ? Doorway : ShojiPaper, 0f, 1);
                if (open) continue;
                // The lattice over the paper.
                for (int g = 1; g < 4; g++)
                    b.Box(new V3(x, TeaFloor + wallH * 0.48f - wallH * 0.46f + wallH * 0.92f * g / 4f, front - 0.004f), new V3(pw - 0.01f, 0.006f, 0.004f), Surface.Planks, DarkWood, 0f, 0);
                b.Box(new V3(x, TeaFloor + wallH * 0.48f, front - 0.004f), new V3(0.006f, wallH * 0.92f, 0.004f), Surface.Planks, DarkWood, 0f, 1);
            }
            b.Box(new V3(0f, TeaFloor + wallH + 0.015f, back), new V3(hx * 2f + 0.03f, 0.03f, hz * 2f + 0.03f), Surface.Planks, DarkWood, 0f, 0);
            // The hip roof, made square and then pressed to fit the house.
            var rb = new ShapeBuilder();
            float half = sx * 0.5f - 0.02f, squeeze = (sz * 0.5f - 0.02f) / half;
            SweptRoof(rb, new V3(0f, TeaFloor + wallH + 0.02f, 0f), 4, half * 1.414f, sy - TeaFloor - wallH - 0.06f, 0.12f, 0.05f, Math.PI * 0.25, Surface.Blocks, RoofGrey, 0f, 0.04f);
            Lathe(rb, new V3(0f, sy - 0.05f, 0f), new[] { 0f, 0.03f, 0.05f }, new[] { 0.04f, 0.03f, 0f }, 8, Surface.Stone, RoofGrey, 0f);
            var roofMesh = rb.Build();
            for (int k = 0; k < roofMesh.Positions.Length; k++)
            {
                var p = roofMesh.Positions[k];
                roofMesh.Positions[k] = new V3(p.X, p.Y, p.Z * squeeze);
                var n = roofMesh.Normals[k];
                roofMesh.Normals[k] = new V3(n.X, n.Y, n.Z / squeeze).Normalised;
            }
            return Join(b.Build(), roofMesh);
        }
    }
}
