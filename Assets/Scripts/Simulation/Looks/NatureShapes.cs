using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Which surface the nature shader paints on a corner of a natural part. Stored in
    /// <see cref="MeshData.Extras"/>; the shader rounds it to pick the look. Never renumber.
    /// </summary>
    public enum Surface
    {
        /// <summary>Stone: grain, specks, fine cracks and lichen on top. Extra w = how much lichen.</summary>
        Stone = 0,
        /// <summary>Bark: furrows along the wood. u = metres around, v = metres along, w = how much moss.</summary>
        Bark = 1,
        /// <summary>The cut end of a log or branch: growth rings. u = 0 at the heart, 1 at the bark.</summary>
        CutWood = 2,
        /// <summary>A broad leaf: midrib and side veins. u = -1..1 across, v = 0 at the stalk to 1 at the tip, w = sway.</summary>
        Leaf = 3,
        /// <summary>A green stalk. w = sway.</summary>
        Stem = 4,
        /// <summary>Live moss: soft cushions of fuzz.</summary>
        Moss = 5,
        /// <summary>A fern leaflet: like a leaf, but matt with simple veins. w = sway.</summary>
        Fern = 6,
        /// <summary>Smooth shiny plastic (slides, the air tunnel, gadgets).</summary>
        Plastic = 7,
        /// <summary>Brushed metal: rails, posts, grilles. v runs along the brushing.</summary>
        Metal = 8,
        /// <summary>Sawn wood with grain along v. w = plank width in metres (0 = one solid board).</summary>
        Planks = 9,
        /// <summary>Stone blocks laid in courses with mortar between: u along, v up, in metres.</summary>
        Blocks = 10,
        /// <summary>Lights: glows in the colour it is given (heater element, teleporter pads, screens).</summary>
        Glow = 11,
        /// <summary>An insect's hard shell: glossy, with darker bands along v (0 tail to 1 head).</summary>
        Chitin = 12,
        /// <summary>A thin insect wing: glossy, veined and see-through looking. u across, v along.</summary>
        Wing = 13,
        /// <summary>A picture (see BackWallPictures). u and v 0 to 1 across and up it, w = how much it shines by itself, so it shows at night.</summary>
        Picture = 14,
        /// <summary>Twisted rope. u = metres around, v = metres along, w = the rope's radius in metres.</summary>
        Rope = 15,
        /// <summary>Smooth young wood. u = metres around, v = metres along, w = 0 bamboo, 1 a hazel rod.</summary>
        Cane = 16,
    }

    /// <summary>
    /// The natural parts (rocks, slabs, logs, branches, the cork hide, plants, ferns and moss pads)
    /// made from numbers, like the frog: no downloaded models, so no licences to track. Each kind
    /// has a few <see cref="Variants"/>; the game picks one from the part's id, so two rocks in the
    /// same tank are rarely the same shape. Shapes are in metres at scale 1, sitting on the ground
    /// (y = 0) and centred on the part's middle, filling the part's size box from <see cref="Parts"/>.
    /// </summary>
    public static class NatureShapes
    {
        /// <summary>How many different shapes each natural part comes in.</summary>
        public const int Variants = 4;

        /// <summary>True for the parts drawn with these shapes; the rest are built pieces.</summary>
        public static bool IsNatural(PartKind kind)
        {
            switch (kind)
            {
                case PartKind.Rock: case PartKind.Slab: case PartKind.Log: case PartKind.Branch:
                case PartKind.Hide: case PartKind.Plant: case PartKind.Fern: case PartKind.MossPad: case PartKind.Vine:
                case PartKind.LeafLitter: case PartKind.CorkBark: case PartKind.FruitDish:
                case PartKind.PebbleStack: case PartKind.PebbleSpiral: case PartKind.ShellRing: case PartKind.LeafFan: case PartKind.InsectDish:
                case PartKind.Bromeliad:
                case PartKind.Amber:
                case PartKind.LivingStones:
                case PartKind.DesertRose:
                case PartKind.PitcherPlant:
                case PartKind.Ammonite:
                case PartKind.BeachOrchid:
                case PartKind.ClamShell:
                case PartKind.GlowFungus:
                case PartKind.Geode:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>True for the parts with thin leaves that must be drawn from both sides.</summary>
        public static bool HasLeaves(PartKind kind) => kind == PartKind.Plant || kind == PartKind.Fern || kind == PartKind.LeafLitter || kind == PartKind.LeafFan
            || kind == PartKind.Bromeliad || kind == PartKind.PitcherPlant || kind == PartKind.BeachOrchid || kind == PartKind.LivingStones;

        /// <summary>Which shape a placed part uses: the same part always gets the same one.</summary>
        public static int VariantFor(int partId)
        {
            unchecked
            {
                uint h = (uint)partId;
                h ^= h >> 16; h *= 0x7feb352du;
                h ^= h >> 15; h *= 0x846ca68bu;
                h ^= h >> 16;
                return (int)(h % Variants);
            }
        }

        /// <summary>The shape of a natural part, or null for a built piece (wall, slide and so on).</summary>
        public static MeshData Build(PartKind kind, int variant)
        {
            var info = Parts.Info(kind);
            int seed = 1013 * (int)kind + 7919 * (variant % Variants) + 17;
            switch (kind)
            {
                case PartKind.Rock: return Rock(seed, info.SizeX, info.SizeY, info.SizeZ);
                case PartKind.Slab: return Slab(seed, info.SizeX, info.SizeY, info.SizeZ);
                case PartKind.Log: return Log(seed, info.SizeY, info.SizeZ);
                case PartKind.Branch: return Branch(seed, info.SizeY, info.SizeZ);
                case PartKind.Hide: return Hide(seed, info.SizeX, info.SizeY, info.SizeZ);
                case PartKind.Plant: return Plant(seed, info.SizeX, info.SizeY);
                case PartKind.Fern: return Fern(seed, info.SizeX, info.SizeY);
                case PartKind.MossPad: return MossPad(seed, info.SizeX, info.SizeY);
                case PartKind.Vine: return Vine(VineSteps, seed);
                case PartKind.LeafLitter: return LeafLitter(seed, info.SizeX, info.SizeZ);
                case PartKind.CorkBark: return Hide(seed, info.SizeX, info.SizeY, info.SizeZ);
                case PartKind.FruitDish: return FruitDish(0, seed);
                case PartKind.PebbleStack: return FrogArtShapes.PebbleStack(seed, info.SizeX, info.SizeY);
                case PartKind.PebbleSpiral: return FrogArtShapes.PebbleSpiral(seed, info.SizeX);
                case PartKind.ShellRing: return FrogArtShapes.ShellRing(seed, info.SizeX);
                case PartKind.LeafFan: return FrogArtShapes.LeafFan(seed, info.SizeX);
                case PartKind.InsectDish: return FrogArtShapes.InsectDish(seed, info.SizeX, info.SizeY);
                case PartKind.Bromeliad: return FindShapes.Bromeliad(seed, info.SizeX, info.SizeY);
                case PartKind.Amber: return FindShapes.Amber(seed, info.SizeX, info.SizeY);
                case PartKind.LivingStones: return FindShapes.LivingStones(seed, info.SizeX, info.SizeY);
                case PartKind.DesertRose: return FindShapes.DesertRose(seed, info.SizeX, info.SizeY);
                case PartKind.PitcherPlant: return FindShapes.PitcherPlant(seed, info.SizeX, info.SizeY);
                case PartKind.Ammonite: return FindShapes.Ammonite(seed, info.SizeX, info.SizeY);
                case PartKind.BeachOrchid: return FindShapes.BeachOrchid(seed, info.SizeX, info.SizeY);
                case PartKind.ClamShell: return FindShapes.ClamShell(seed, info.SizeX, info.SizeY);
                case PartKind.GlowFungus: return FindShapes.GlowFungus(seed, info.SizeX, info.SizeY);
                case PartKind.Geode: return FindShapes.Geode(seed, info.SizeX, info.SizeY);
                default: return null;
            }
        }

        // ---- The shapes ----

        /// <summary>A rounded stone with a few flat broken faces, a flat bottom and faint layers.</summary>
        public static MeshData Rock(int seed, float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            var planes = new List<(V3 n, float d)>();
            int facets = 3 + (int)(Hash(seed, 1, 0) * 3f);
            for (int k = 0; k < facets; k++)
            {
                var n = new V3(Hash(seed, k, 2) * 2f - 1f, Hash(seed, k, 3) * 1.4f - 0.2f, Hash(seed, k, 4) * 2f - 1f).Normalised;
                planes.Add((n, 0.72f + 0.18f * Hash(seed, k, 5)));
            }
            float turn = Hash(seed, 6, 1) * 6.283f, lean = (Hash(seed, 6, 2) - 0.5f) * 0.9f;
            float power = 2.2f + 1.2f * Hash(seed, 6, 3);
            Ball(b, 16, 24, u =>
            {
                var p = SuperEllipse(u, power);
                float lump = 1f + 0.5f * (Noise3(u * 1.6f + new V3(seed % 97, 0f, 0f), seed) - 0.5f) + 0.15f * (Noise3(u * 3.7f, seed + 1) - 0.5f);
                p = p * lump;
                // Turn and tip the stone, so each one sits differently once squeezed into its box.
                float c = (float)Math.Cos(turn), sn = (float)Math.Sin(turn);
                p = new V3(p.X * c + p.Z * sn, p.Y, -p.X * sn + p.Z * c);
                float cl = (float)Math.Cos(lean), sl = (float)Math.Sin(lean);
                p = new V3(p.X * cl - p.Y * sl, p.X * sl + p.Y * cl, p.Z);
                foreach (var (n, d) in planes)
                {
                    float o = V3.Dot(p, n);
                    if (o > d) p = p - n * ((o - d) * 0.9f);
                }
                if (p.Y < -0.5f) p.Y = -0.5f + (p.Y + 0.5f) * 0.15f;
                return p;
            }, Surface.Stone, 0.7f, seed);
            var mesh = b.Build();
            FitBox(mesh, sx, sz, -0.06f * sy, sy);
            StoneTints(mesh, seed, sy);
            return mesh;
        }

        /// <summary>A flat stone with a flat top (so parts stack on it) and slightly ragged edges.</summary>
        public static MeshData Slab(int seed, float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            Ball(b, 14, 28, u =>
            {
                var p = SuperEllipse(u, 7f);
                float side = 1f - Math.Abs(u.Y);
                float edge = 1f + side * (0.09f * (Noise3(u * 2.3f, seed) - 0.5f) + 0.04f * (Noise3(u * 6f, seed + 3) - 0.5f));
                return new V3(p.X * edge, p.Y, p.Z * edge);
            }, Surface.Stone, 0.35f, seed);
            var mesh = b.Build();
            FitBox(mesh, sx, sz, 0f, sy);
            StoneTints(mesh, seed, sy);
            return mesh;
        }

        /// <summary>A fallen log lying along Z: furrowed bark, a gentle bend, cut ends and sometimes a broken-off stub.</summary>
        public static MeshData Log(int seed, float diameter, float length)
        {
            var b = new ShapeBuilder();
            float r = diameter * 0.5f;
            float bendX = (Hash(seed, 1, 1) - 0.5f) * 0.05f, bendY = Hash(seed, 1, 2) * 0.03f;
            var centre = new List<V3>();
            var radius = new List<float>();
            const int rows = 14;
            for (int i = 0; i <= rows; i++)
            {
                float t = i / (float)rows;
                float z = (t - 0.5f) * length * 0.97f;
                float arc = (float)Math.Sin(Math.PI * t);
                centre.Add(new V3(bendX * arc, r * 0.92f - bendY * arc, z));
                radius.Add(r * (0.94f + 0.06f * (1f - t)) * (0.97f + 0.06f * Noise1(t * 3f, seed)));
            }
            Tube(b, centre, radius, 20, seed, 0.07f, 0.8f, true, true);
            // A stub where a side branch broke off, on most logs.
            if (Hash(seed, 2, 0) < 0.75f)
            {
                float along = (Hash(seed, 2, 1) - 0.5f) * length * 0.5f;
                float side = Hash(seed, 2, 2) < 0.5f ? -1f : 1f;
                var root = new V3(side * r * 0.35f, r * 1.4f, along);
                var dir = new V3(side * 0.55f, 0.75f, 0.25f).Normalised;
                var c2 = new List<V3> { root, root + dir * (r * 0.5f), root + dir * (r * 0.85f) };
                var r2 = new List<float> { r * 0.3f, r * 0.26f, r * 0.24f };
                Tube(b, c2, r2, 10, seed + 5, 0.05f, 0.6f, false, true);
            }
            return b.Build();
        }

        /// <summary>A climbing branch leaning from the ground at the back up to the top at the front, with a side twig.</summary>
        public static MeshData Branch(int seed, float height, float length)
        {
            var b = new ShapeBuilder();
            float half = length * 0.47f;
            float bx = (Hash(seed, 1, 1) - 0.5f) * 0.05f;
            float r0 = 0.05f, r1 = 0.028f;
            var p0 = new V3(0f, -0.02f, -half);
            var p1 = new V3(bx, height * 0.5f, -half * 0.4f);
            var p2 = new V3(-bx, height * 0.85f, half * 0.35f);
            var p3 = new V3(0f, height - r1 - 0.01f, half);
            var centre = new List<V3>();
            var radius = new List<float>();
            const int rows = 18;
            for (int i = 0; i <= rows; i++)
            {
                float t = i / (float)rows;
                centre.Add(Bezier(p0, p1, p2, p3, t));
                radius.Add(r0 + (r1 - r0) * t);
            }
            Tube(b, centre, radius, 10, seed, 0.1f, 0.35f, false, true);
            // A twig forking off two thirds of the way up.
            float ft = 0.55f + 0.15f * Hash(seed, 3, 1);
            var fork = Bezier(p0, p1, p2, p3, ft);
            float side = Hash(seed, 3, 2) < 0.5f ? -1f : 1f;
            var tw = new List<V3>();
            var tr = new List<float>();
            for (int i = 0; i <= 6; i++)
            {
                float t = i / 6f;
                tw.Add(fork + new V3(side * 0.025f * t, 0.22f * t - 0.06f * t * t, 0.16f * t));
                tr.Add(0.02f - 0.011f * t);
            }
            Tube(b, tw, tr, 7, seed + 9, 0.05f, 0.2f, false, true);
            return b.Build();
        }

        /// <summary>A curved piece of cork bark making a little tunnel along Z: rough outside, darker inside.</summary>
        public static MeshData Hide(int seed, float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float a = sx * 0.5f, h = sy * 0.97f, half = sz * 0.5f, thick = 0.035f;
            const int around = 18, along = 8;
            V3 Point(int i, int j, bool outer)
            {
                float th = (float)Math.PI * i / around;
                float z = (j / (float)along - 0.5f) * 2f * half;
                float bump = 1f + 0.07f * (Noise3(new V3(th * 1.3f, z * 6f, 0f), seed) - 0.5f) * 2f;
                float ra = outer ? a * bump : (a - thick) * bump;
                float rh = outer ? h * bump : (h - thick) * bump;
                return new V3((float)Math.Cos(th) * ra, (float)Math.Sin(th) * rh, z);
            }
            V3 Out(int i) { float th = (float)Math.PI * i / around; return new V3((float)Math.Cos(th), (float)Math.Sin(th), 0f); }
            foreach (bool outer in new[] { true, false })
            {
                b.BeginPiece();
                int first = b.Count;
                for (int i = 0; i <= around; i++)
                    for (int j = 0; j <= along; j++)
                    {
                        var p = Point(i, j, outer);
                        var n = outer ? Out(i) : Out(i) * -1f;
                        float th = (float)Math.PI * i / around;
                        b.Add(p, n, outer ? new V3(1f, 1f, 1f) : new V3(0.55f, 0.5f, 0.48f), Surface.Bark, th * a, p.Z, outer ? 0.45f : 0f);
                    }
                b.Grid(first, around + 1, along + 1);
            }
            // The two cut rims at the open ends.
            foreach (int j in new[] { 0, along })
            {
                b.BeginPiece();
                int first = b.Count;
                var face = new V3(0f, 0f, j == 0 ? -1f : 1f);
                for (int i = 0; i <= around; i++)
                {
                    b.Add(Point(i, j, true), face, new V3(0.85f, 0.8f, 0.75f), Surface.CutWood, 0.97f, 0f, 0f);
                    b.Add(Point(i, j, false), face, new V3(0.85f, 0.8f, 0.75f), Surface.CutWood, 0.8f, 0f, 0f);
                }
                b.Grid(first, around + 1, 2);
            }
            return b.Build();
        }

        /// <summary>
        /// A broad-leaved plant (like a philodendron): heart-shaped leaves on long stalks, spiralling
        /// out from the middle, the youngest leaves in the centre lighter green.
        /// </summary>
        public static MeshData Plant(int seed, float sx, float sy)
        {
            var b = new ShapeBuilder();
            int leaves = 6 + (int)(Hash(seed, 1, 0) * 5f);
            float reach = sx * 0.5f;
            float spin = Hash(seed, 1, 5) * 6.283f;
            for (int k = 0; k < leaves; k++)
            {
                float age = 1f - k / (float)(leaves - 1);            // 1 = oldest, outermost
                float az = spin + k * 2.39996f + (Hash(seed, k, 1) - 0.5f) * 0.6f;
                var outDir = new V3((float)Math.Cos(az), 0f, (float)Math.Sin(az));
                float stalkTop = sy * (0.38f + 0.45f * (1f - age)) * (0.9f + 0.15f * Hash(seed, k, 2));
                float stalkOut = reach * (0.12f + 0.25f * age);
                var top = outDir * stalkOut + new V3(0f, stalkTop, 0f);
                // The stalk: up from the soil, curving outwards.
                var c = new List<V3>();
                var r = new List<float>();
                for (int i = 0; i <= 5; i++)
                {
                    float t = i / 5f;
                    c.Add(outDir * (stalkOut * t * t + 0.015f) + new V3(0f, stalkTop * t - 0.01f, 0f));
                    r.Add(0.009f - 0.003f * t);
                }
                Tube(b, c, r, 6, seed + k, 0f, 0f, false, false, Surface.Stem, new V3(0.8f, 0.92f, 0.6f), 0.45f);

                // The blade: tilted up a little, drooping to the tip, folded along the midrib.
                float len = reach * (0.5f + 0.2f * age) * (0.8f + 0.35f * Hash(seed, k, 3));
                float width = len * 0.62f;
                float tilt = 0.45f - 0.3f * age;
                float droop = 0.25f + 0.25f * age;
                var along = (outDir * (float)Math.Cos(tilt) + new V3(0f, (float)Math.Sin(tilt), 0f)).Normalised;
                var across = V3.Cross(new V3(0f, 1f, 0f), outDir).Normalised;
                var up = V3.Cross(along, across).Normalised;
                if (up.Y < 0f) up = up * -1f;
                float shade = 0.85f + 0.25f * Hash(seed, k, 4);
                var tint = k == leaves - 1 ? new V3(1.15f, 1.2f, 0.8f) : new V3(shade, shade, shade * 0.95f);
                Blade(b, top, along, across, up, len, width, droop, 0.14f, tint, Surface.Leaf, 0.45f, 0.55f, true);
            }
            return b.Build();
        }

        /// <summary>A fern: arching feathery fronds, each a stalk lined with pairs of narrow leaflets.</summary>
        public static MeshData Fern(int seed, float sx, float sy)
        {
            var b = new ShapeBuilder();
            int fronds = 8 + (int)(Hash(seed, 1, 0) * 6f);
            float reach = sx * 0.5f;
            float spin = Hash(seed, 1, 5) * 6.283f;
            for (int f = 0; f < fronds; f++)
            {
                float az = spin + f * (float)(2 * Math.PI) / fronds + (Hash(seed, f, 1) - 0.5f) * 0.5f;
                var outDir = new V3((float)Math.Cos(az), 0f, (float)Math.Sin(az));
                bool inner = f % 2 == 1;
                float len = reach * (inner ? 0.8f : 0.95f) * (0.9f + 0.1f * Hash(seed, f, 2));
                float rise = sy * (inner ? 1.55f : 1.3f) * (0.85f + 0.15f * Hash(seed, f, 3));
                V3 At(float t) => outDir * (len * t * 0.88f + 0.01f) + new V3(0f, rise * (1.9f * t - 1.75f * t * t), 0f);
                var c = new List<V3>();
                var r = new List<float>();
                for (int i = 0; i <= 8; i++) { c.Add(At(i / 8f)); r.Add(0.0045f - 0.003f * i / 8f); }
                Tube(b, c, r, 4, seed + f, 0f, 0f, false, false, Surface.Stem, new V3(0.75f, 0.85f, 0.55f), 0.9f);

                const int pairs = 13;
                for (int i = 0; i < pairs; i++)
                {
                    float t = 0.12f + 0.84f * i / (pairs - 1);
                    var at = At(t);
                    var tangent = (At(t + 0.01f) - At(t - 0.01f)).Normalised;
                    var side = V3.Cross(new V3(0f, 1f, 0f), tangent).Normalised;
                    float pl = reach * 0.27f * (1f - 0.7f * t) * Math.Min(1f, (t - 0.05f) * 6f);
                    float shade = 0.9f + 0.2f * Hash(seed, f * 31 + i, 5);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var dir = (side * s + tangent * 0.45f + new V3(0f, 0.15f, 0f)).Normalised;
                        var across = V3.Cross(new V3(0f, 1f, 0f), dir).Normalised;
                        var up = V3.Cross(dir, across).Normalised;
                        if (up.Y < 0f) up = up * -1f;
                        Blade(b, at, dir, across, up, pl, pl * 0.4f, 0.06f, 0.05f, new V3(shade, shade, shade), Surface.Fern, 0.1f + 0.9f * t, 0f, false);
                    }
                }
            }
            return b.Build();
        }

        /// <summary>Growth steps a climbing vine is drawn in (see <see cref="Vine"/>).</summary>
        public const int VineSteps = 8;

        /// <summary>
        /// A climbing vine (Phase 8 part 3) at a growth step from 0 (a sprout) to <see cref="VineSteps"/>
        /// (full length): a thin stem rising from the soil and arching forward (+Z, toward the lamp it
        /// faces), with heart-shaped leaves in turn along it, the newest at the tip still small.
        /// </summary>
        public static MeshData Vine(int step, int seed)
        {
            var b = new ShapeBuilder();
            float grown = 0.1f + 0.9f * Math.Max(0, Math.Min(VineSteps, step)) / VineSteps;
            float length = 1.4f * grown;
            float wobble = 0.04f + 0.03f * Hash(seed, 1, 1);
            V3 At(float t)
            {
                float y = length * 0.8f * (1f - (1f - t) * (1f - t) * 0.35f) * t;
                float z = length * 0.55f * t * t;
                float x = wobble * (float)Math.Sin(t * 9f + seed % 7);
                return new V3(x, y, z);
            }
            var c = new List<V3>();
            var r = new List<float>();
            int segments = 6 + step * 2;
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                c.Add(At(t));
                r.Add(0.008f - 0.005f * t);
            }
            Tube(b, c, r, 5, seed, 0f, 0f, false, false, Surface.Stem, new V3(0.7f, 0.85f, 0.5f), 0.6f);
            int leaves = Math.Max(2, (int)(length / 0.075f));
            for (int k = 0; k < leaves; k++)
            {
                float t = (k + 0.6f) / leaves;
                var at = At(t);
                var tangent = (At(Math.Min(1f, t + 0.01f)) - At(Math.Max(0f, t - 0.01f))).Normalised;
                float side = k % 2 == 0 ? 1f : -1f;
                var across = V3.Cross(new V3(0f, 1f, 0f), tangent).Normalised;
                var outDir = (across * side + new V3(0f, 0.25f, 0f) + tangent * 0.2f).Normalised;
                var leafAcross = V3.Cross(new V3(0f, 1f, 0f), outDir).Normalised;
                var up = V3.Cross(outDir, leafAcross).Normalised;
                if (up.Y < 0f) up = up * -1f;
                float young = t > 0.85f ? 0.5f + 0.5f * (1f - t) / 0.15f : 1f;
                float size = (0.055f + 0.02f * Hash(seed, k, 3)) * young;
                float shade = 0.85f + 0.25f * Hash(seed, k, 4);
                Blade(b, at, outDir, leafAcross, up, size, size * 0.8f, 0.3f, 0.12f, new V3(shade, shade, shade * 0.95f), Surface.Leaf, 0.3f + 0.5f * t, 0.5f + 0.5f * t, true);
            }
            return b.Build();
        }

        /// <summary>A low, lumpy cushion of moss, rolling down to the ground at its edge.</summary>
        public static MeshData MossPad(int seed, float sx, float sy)
        {
            var b = new ShapeBuilder();
            const int rings = 8, around = 28;
            float rad = sx * 0.5f;
            b.BeginPiece();
            int first = b.Count;
            for (int i = 0; i <= rings; i++)
                for (int j = 0; j <= around; j++)
                {
                    float rr = i / (float)rings;
                    float az = (float)(2 * Math.PI) * j / around;
                    var dir = new V3((float)Math.Cos(az), 0f, (float)Math.Sin(az));
                    float edge = rad * (1f + 0.09f * (Noise3(dir * 1.7f, seed) - 0.5f) * 2f);
                    var flat = dir * (edge * rr);
                    float lumps = 0.7f + 0.6f * Noise3(new V3(flat.X * 9f, 0f, flat.Z * 9f), seed + 2);
                    float y = sy * (float)Math.Pow(Math.Max(0.0, Math.Cos(rr * Math.PI * 0.5)), 0.6) * lumps - 0.01f * rr * rr;
                    var p = new V3(flat.X, y, flat.Z);
                    float patch = 0.85f + 0.3f * Noise3(new V3(flat.X * 4f, 1f, flat.Z * 4f), seed + 4);
                    b.Add(p, new V3(0f, 1f, 0f), new V3(patch, patch * 1.03f, patch * 0.9f), Surface.Moss, p.X, p.Z, 0f);
                }
            b.Grid(first, rings + 1, around + 1);
            return b.Build();
        }

        /// <summary>
        /// Leaf litter (Phase 8 part 7): a loose scatter of dry, curled leaves lying on the ground,
        /// a few overlapping, in shades of tan and brown.
        /// </summary>
        public static MeshData LeafLitter(int seed, float sx, float sz)
        {
            var b = new ShapeBuilder();
            int leaves = 22 + (int)(Hash(seed, 1, 0) * 10f);
            for (int k = 0; k < leaves; k++)
            {
                // Scattered inside an oval, more in the middle than at the edge.
                float r = (float)Math.Sqrt(Hash(seed, k, 1)) * 0.46f, az = Hash(seed, k, 2) * 6.283f;
                var at = new V3((float)Math.Cos(az) * r * sx, 0.004f + 0.006f * (k % 4), (float)Math.Sin(az) * r * sz);
                float turn = Hash(seed, k, 3) * 6.283f;
                var along = new V3((float)Math.Cos(turn), 0.12f * (Hash(seed, k, 4) - 0.3f), (float)Math.Sin(turn)).Normalised;
                var across = V3.Cross(new V3(0f, 1f, 0f), along).Normalised;
                var up = V3.Cross(along, across).Normalised;
                if (up.Y < 0f) up = up * -1f;
                float len = 0.07f + 0.06f * Hash(seed, k, 5);
                float shade = 0.7f + 0.45f * Hash(seed, k, 6);
                var tint = new V3(shade, shade * (0.9f + 0.1f * Hash(seed, k, 7)), shade * 0.85f);
                // Curled up a little at the edges (negative fold), lying flat otherwise.
                Blade(b, at - along * (len * 0.5f), along, across, up, len, len * 0.55f, -0.08f, -0.25f, tint, Surface.Leaf, 0f, 0f, false);
            }
            return b.Build();
        }

        /// <summary>Steps a fruit dish's fruit is drawn in, from fresh (0) to spent (see <see cref="FruitFlies"/>).</summary>
        public const int FruitSteps = 4;

        /// <summary>
        /// A fruit dish (Phase 8 part 7): a shallow dish in the part's colour holding slices of banana
        /// and cubes of mango. The fruit darkens and shrinks as it rots, from step 0 (fresh) to
        /// <see cref="FruitSteps"/> (spent).
        /// </summary>
        public static MeshData FruitDish(int step, int seed)
        {
            var b = new ShapeBuilder();
            var info = Parts.Info(PartKind.FruitDish);
            float rad = info.SizeX * 0.5f, rim = info.SizeY * 0.45f;
            // The dish: a lathe of a shallow bowl, outside then inside.
            const int around = 24;
            var profile = new[] { (0f, 0f), (0.8f, 0f), (1f, 1f), (0.92f, 1f), (0.75f, 0.25f), (0f, 0.25f) };
            b.BeginPiece();
            int first = b.Count;
            for (int i = 0; i < profile.Length; i++)
                for (int j = 0; j <= around; j++)
                {
                    float az = (float)(2 * Math.PI) * j / around;
                    var dir = new V3((float)Math.Cos(az), 0f, (float)Math.Sin(az));
                    var p = dir * (profile[i].Item1 * rad) + new V3(0f, profile[i].Item2 * rim, 0f);
                    var outward = i < 3 ? dir + new V3(0f, i == 0 ? -1f : 0.2f, 0f) : new V3(0f, 1f, 0f) - dir * 0.3f;
                    b.Add(p, outward, new V3(1f, 1f, 1f), Surface.Plastic, az, profile[i].Item2, 0f);
                }
            b.Grid(first, profile.Length, around + 1);

            // The fruit: rot darkens it towards brown and sinks it a little.
            float rot = Math.Max(0, Math.Min(FruitSteps, step)) / (float)FruitSteps;
            V3 Rotten(V3 fresh) => fresh * (1f - 0.6f * rot) + new V3(0.32f, 0.2f, 0.1f) * (0.6f * rot);
            var banana = Rotten(new V3(0.96f, 0.9f, 0.62f));
            var mango = Rotten(new V3(1f, 0.62f, 0.16f));
            float squash = 1f - 0.35f * rot, floor = rim * 0.25f;
            int pieces = 5;
            for (int k = 0; k < pieces; k++)
            {
                bool slice = k % 2 == 0;
                float az = k * 2.4f + Hash(seed, k, 1);
                float r = k == 0 ? 0f : rad * (0.35f + 0.15f * Hash(seed, k, 2));
                var centre = new V3((float)Math.Cos(az) * r, floor, (float)Math.Sin(az) * r);
                float size = slice ? rad * 0.36f : rad * 0.26f;
                float height = (slice ? size * 0.35f : size * 0.9f) * squash;
                var tint = slice ? banana : mango;
                float power = slice ? 2f : 4f; // round slices, cubes with soft corners
                b.BeginPiece();
                int f0 = b.Count;
                const int rows = 6, cols = 10;
                for (int i = 0; i <= rows; i++)
                {
                    double th = Math.PI * i / rows;
                    for (int j = 0; j <= cols; j++)
                    {
                        double ph = 2 * Math.PI * (j % cols) / cols;
                        var u = new V3((float)(Math.Sin(th) * Math.Cos(ph)), (float)Math.Cos(th), (float)(Math.Sin(th) * Math.Sin(ph)));
                        var e = SuperEllipse(u, power);
                        var p = centre + new V3(e.X * size * 0.5f, (e.Y * 0.5f + 0.5f) * height, e.Z * size * 0.5f);
                        b.Add(p, u, tint, Surface.Plastic, 0f, 0f, 0f, 0f);
                    }
                }
                b.Grid(f0, rows + 1, cols + 1);
            }
            return b.Build();
        }

        // ---- Building blocks ----

        /// <summary>A ball of rows (top to bottom) and columns (around, with the seam repeated), shaped by a function of the unit direction.</summary>
        internal static void Ball(ShapeBuilder b, int rows, int cols, Func<V3, V3> shape, Surface surface, float extraW, int seed)
        {
            b.BeginPiece();
            int first = b.Count;
            // "Out" is away from the middle of the shape (half way between its top and bottom points).
            var middle = (shape(new V3(0f, 1f, 0f)) + shape(new V3(0f, -1f, 0f))) * 0.5f;
            for (int i = 0; i <= rows; i++)
            {
                double th = Math.PI * i / rows;
                for (int j = 0; j <= cols; j++)
                {
                    double ph = 2 * Math.PI * (j % cols) / cols;
                    var u = new V3((float)(Math.Sin(th) * Math.Sin(ph)), (float)Math.Cos(th), (float)(Math.Sin(th) * Math.Cos(ph)));
                    var p = shape(u);
                    b.Add(p, p - middle, new V3(1f, 1f, 1f), surface, 0f, 0f, extraW);
                }
            }
            b.Grid(first, rows + 1, cols + 1);
        }

        /// <summary>
        /// A tube along a line of centre points (bark by default), with ends optionally capped by cut
        /// wood. The seam is repeated so the bark pattern wraps cleanly.
        /// </summary>
        internal static void Tube(ShapeBuilder b, List<V3> centre, List<float> radius, int segs, int seed, float roughness, float moss,
            bool capStart, bool capEnd, Surface surface = Surface.Bark, V3? tint = null, float sway = 0f,
            Surface capSurface = Surface.CutWood, float paint = 1f, float extraW = -1f)
        {
            int rows = centre.Count;
            var tangents = new V3[rows];
            for (int i = 0; i < rows; i++)
                tangents[i] = (centre[Math.Min(i + 1, rows - 1)] - centre[Math.Max(i - 1, 0)]).Normalised;
            // Frames that twist as little as possible along the line.
            var n0 = Math.Abs(tangents[0].Y) < 0.9f ? new V3(0f, 1f, 0f) : new V3(1f, 0f, 0f);
            var normals = new V3[rows];
            var prev = (n0 - tangents[0] * V3.Dot(n0, tangents[0])).Normalised;
            float along = 0f;
            var col = tint ?? new V3(1f, 1f, 1f);
            var rings = new V3[rows][];
            b.BeginPiece();
            int first = b.Count;
            for (int i = 0; i < rows; i++)
            {
                var t = tangents[i];
                var n = (prev - t * V3.Dot(prev, t)).Normalised;
                prev = n;
                normals[i] = n;
                var bi = V3.Cross(t, n);
                if (i > 0) along += (centre[i] - centre[i - 1]).Length;
                rings[i] = new V3[segs + 1];
                float swayHere = sway * i / Math.Max(1, rows - 1);
                for (int j = 0; j <= segs; j++)
                {
                    float a = (float)(2 * Math.PI) * (j % segs) / segs;
                    var dir = n * (float)Math.Cos(a) + bi * (float)Math.Sin(a);
                    float rough = 1f + roughness * ((Noise3(dir * 2f + new V3(0f, 0f, along * 4f), seed) - 0.5f) * 2f);
                    var p = centre[i] + dir * (radius[i] * rough);
                    rings[i][j] = p;
                    float aroundMetres = (float)(2 * Math.PI) * j / segs * radius[i];
                    // Moss grows on the upper side.
                    float mossHere = moss * Clamp01(dir.Y * 1.5f + 0.2f);
                    float w = extraW >= 0f ? extraW : surface == Surface.Bark ? mossHere : swayHere;
                    b.Add(p, dir, col, surface, aroundMetres, along, w, paint);
                }
            }
            b.Grid(first, rows, segs + 1);
            for (int end = 0; end < 2; end++)
            {
                if (end == 0 ? !capStart : !capEnd) continue;
                int i = end == 0 ? 0 : rows - 1;
                var face = end == 0 ? tangents[0] * -1f : tangents[rows - 1];
                b.BeginPiece();
                var capTint = capSurface == Surface.CutWood ? new V3(1f, 1f, 1f) : col;
                var e1 = V3.Cross(face, Math.Abs(face.Y) < 0.9f ? new V3(0f, 1f, 0f) : new V3(1f, 0f, 0f)).Normalised;
                var e2 = V3.Cross(face, e1);
                float capW = capSurface == Surface.CutWood ? 0f : Math.Max(0f, extraW);
                int mid = b.Add(centre[i], face, capTint, capSurface, capSurface == Surface.CutWood ? 0f : V3.Dot(centre[i], e1),
                    capSurface == Surface.CutWood ? 0f : V3.Dot(centre[i], e2), capW, paint);
                int ring = b.Count;
                for (int j = 0; j <= segs; j++)
                {
                    var r = rings[i][j];
                    // Cut wood rings use 0..1 from the heart; other caps get flat metres across the face.
                    if (capSurface == Surface.CutWood) b.Add(r, face, capTint, capSurface, 1f, 0f, capW, paint);
                    else b.Add(r, face, capTint, capSurface, V3.Dot(r, e1), V3.Dot(r, e2), capW, paint);
                }
                for (int j = 0; j < segs; j++) b.Tri(mid, ring + j, ring + j + 1);
            }
        }

        /// <summary>
        /// One leaf blade from its base: shaped like a long heart (or a narrow leaflet), folded a
        /// little along the midrib and drooping towards the tip.
        /// </summary>
        internal static void Blade(ShapeBuilder b, V3 basePoint, V3 along, V3 across, V3 up, float length, float width, float droop, float fold,
            V3 tint, Surface surface, float swayBase, float swayTip, bool heart)
        {
            int rows = heart ? 9 : 4, cols = heart ? 5 : 3;
            b.BeginPiece();
            int first = b.Count;
            for (int i = 0; i < rows; i++)
            {
                float t = i / (float)(rows - 1);
                float w = heart
                    ? 0.5f * width * (float)Math.Pow(Math.Sin(Math.PI * (0.12f + 0.88f * t)), 0.7) * (1f - 0.2f * t)
                    : 0.5f * width * (float)Math.Sin(Math.PI * (0.15f + 0.85f * t));
                for (int j = 0; j < cols; j++)
                {
                    float s = cols == 1 ? 0f : -1f + 2f * j / (cols - 1);
                    var p = basePoint + along * (length * t) + across * (s * w) + up * (-fold * width * s * s - droop * length * t * t);
                    b.Add(p, up, tint, surface, s, t, swayBase + (swayTip - swayBase) * t);
                }
            }
            b.Grid(first, rows, cols);
        }

        /// <summary>A point on a smooth curve through four control points.</summary>
        internal static V3 Bezier(V3 a, V3 b, V3 c, V3 d, float t)
        {
            float u = 1f - t;
            return a * (u * u * u) + b * (3f * u * u * t) + c * (3f * u * t * t) + d * (t * t * t);
        }

        /// <summary>A unit direction pushed out towards a rounded box (bigger power = boxier).</summary>
        private static V3 SuperEllipse(V3 u, float power)
        {
            double sum = Math.Pow(Math.Abs(u.X), power) + Math.Pow(Math.Abs(u.Y), power) + Math.Pow(Math.Abs(u.Z), power);
            float k = (float)Math.Pow(sum, -1.0 / power);
            return u * k;
        }

        /// <summary>Stretches a shape so it fills its footprint exactly and runs from bottom to top.</summary>
        private static void FitBox(MeshData m, float sx, float sz, float bottom, float top)
        {
            m.Bounds(out var min, out var max);
            float kx = sx / Math.Max(1e-5f, max.X - min.X), kz = sz / Math.Max(1e-5f, max.Z - min.Z);
            float ky = (top - bottom) / Math.Max(1e-5f, max.Y - min.Y);
            float cx = (min.X + max.X) * 0.5f, cz = (min.Z + max.Z) * 0.5f;
            for (int k = 0; k < m.Positions.Length; k++)
            {
                var p = m.Positions[k];
                m.Positions[k] = new V3((p.X - cx) * kx, bottom + (p.Y - min.Y) * ky, (p.Z - cz) * kz);
                // Normals under a stretch: divide by the stretch.
                var n = m.Normals[k];
                m.Normals[k] = new V3(n.X / kx, n.Y / ky, n.Z / kz).Normalised;
            }
        }

        /// <summary>Faint layers in the stone and a slight warm or cool cast for each rock.</summary>
        private static void StoneTints(MeshData m, int seed, float height)
        {
            float warm = (Hash(seed, 9, 9) - 0.5f) * 0.08f;
            for (int k = 0; k < m.Positions.Length; k++)
            {
                var p = m.Positions[k];
                float band = 1f + 0.07f * (float)Math.Sin(p.Y / Math.Max(0.01f, height) * 17f + Noise3(p * 3f, seed) * 5f);
                float blot = 0.92f + 0.16f * Noise3(p * 4.5f, seed + 7);
                float v = band * blot;
                m.Tints[k] = new V3(v * (1f + warm), v, v * (1f - warm));
            }
        }

        // ---- Numbers that look random but are always the same for the same inputs ----

        internal static float Hash(int seed, int a, int b)
        {
            unchecked
            {
                uint h = (uint)seed * 374761393u + (uint)a * 668265263u + (uint)b * 2246822519u + 3266489917u;
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }

        private static float Lattice(int x, int y, int z, int seed) => Hash(seed + x * 73856093, y * 19349663, z * 83492791);

        /// <summary>Smooth noise in 3D, 0..1.</summary>
        internal static float Noise3(V3 p, int seed)
        {
            int x0 = (int)Math.Floor(p.X), y0 = (int)Math.Floor(p.Y), z0 = (int)Math.Floor(p.Z);
            float fx = p.X - x0, fy = p.Y - y0, fz = p.Z - z0;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy); fz = fz * fz * (3f - 2f * fz);
            float L(float a, float b, float t) => a + (b - a) * t;
            float c00 = L(Lattice(x0, y0, z0, seed), Lattice(x0 + 1, y0, z0, seed), fx);
            float c10 = L(Lattice(x0, y0 + 1, z0, seed), Lattice(x0 + 1, y0 + 1, z0, seed), fx);
            float c01 = L(Lattice(x0, y0, z0 + 1, seed), Lattice(x0 + 1, y0, z0 + 1, seed), fx);
            float c11 = L(Lattice(x0, y0 + 1, z0 + 1, seed), Lattice(x0 + 1, y0 + 1, z0 + 1, seed), fx);
            return L(L(c00, c10, fy), L(c01, c11, fy), fz);
        }

        internal static float Noise1(float t, int seed) => Noise3(new V3(t, 0.5f, 0.5f), seed) * 2f - 1f;

        internal static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    }
}
