using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>One piece of furniture in the room: its shape (in metres), and a ball round it so the game can fade it when the camera comes close.</summary>
    public sealed class RoomProp
    {
        public string Name;
        public MeshData Mesh;
        /// <summary>The middle of the ball round it, in metres from the floor under the tank's middle.</summary>
        public V3 Centre;
        public float Radius;
    }

    /// <summary>
    /// The furniture standing on the room's floor round the tank's table, so the room feels lived in
    /// and the camera has things in front of and behind the tank (title screen and game):
    ///   a rug under the table, a big leafy plant in a pot, a floor lamp, a low cabinet with books, a
    ///   plant and a frog figure, a stool with a cricket tub and a frog care book, and a sack of
    ///   substrate with a watering can.
    /// Only the furnished rooms get them (living room, cabin, beach house, greenhouse, library and
    /// ship's cabin; see <see cref="RoomLooks.IsFurnished"/>); the others draw their own furniture on the
    /// walls. The greenhouse has a second plant instead of a lamp, and no rug or book cabinet. Pieces that would not fit between a big table and the walls are left
    /// out. Built in metres like <see cref="TableShapes"/> (draw it <see cref="TableShapes.UnitsPerMetre"/>
    /// times bigger), with the room's floor at y = 0 and the front of the tank facing -z.
    /// Drawing only: nothing here changes the simulation.
    /// </summary>
    public static class RoomProps
    {
        /// <summary>The room's half size in metres (see <see cref="RoomLooks.RoomHalfX"/>).</summary>
        public const float RoomX = RoomLooks.RoomHalfX / TableShapes.UnitsPerMetre, RoomZ = RoomLooks.RoomHalfZ / TableShapes.UnitsPerMetre;
        /// <summary>How close to a wall a piece may stand (metres).</summary>
        private const float WallGap = 0.12f;

        private static readonly V3 White = new V3(1f, 1f, 1f);

        /// <summary>The furniture for this room round a table whose top is <paramref name="topX"/> by <paramref name="topZ"/> metres (half sizes).</summary>
        public static List<RoomProp> Build(RoomKind kind, float topX, float topZ)
        {
            var list = new List<RoomProp>();
            if (!RoomLooks.IsFurnished(kind)) return list;
            var look = Palette(kind);

            if (kind == RoomKind.Greenhouse)
            {
                Add(list, "Leafy plant", new V3(-topX - 0.42f, 0f, -topZ + 0.05f), 0.32f, 0.32f, b => BigPlant(b, look));
                Add(list, "Leafy plant", new V3(topX + 0.52f, 0f, topZ + 0.1f), 0.32f, 0.32f, b => BigPlant(b, look));
                Add(list, "Stool", new V3(topX + 0.34f, 0f, -topZ - 0.22f), 0.2f, 0.2f, Stool);
                Add(list, "Supplies", new V3(-topX - 0.2f, 0f, -topZ - 0.42f), 0.24f, 0.18f, Supplies);
                return list;
            }

            Add(list, "Rug", new V3(0f, 0f, 0f), topX + 0.55f, topZ + 0.5f, b => Rug(b, topX + 0.55f, topZ + 0.5f, look));
            Add(list, "Leafy plant", new V3(-topX - 0.42f, 0f, -topZ + 0.05f), 0.32f, 0.32f, b => BigPlant(b, look));
            Add(list, "Floor lamp", new V3(topX + 0.36f, 0f, topZ + 0.12f), 0.22f, 0.22f, b => FloorLamp(b, look));
            Add(list, "Cabinet", new V3(-topX - 0.55f, 0f, topZ + 0.32f), 0.42f, 0.2f, b => Cabinet(b, look));
            Add(list, "Stool", new V3(topX + 0.34f, 0f, -topZ - 0.22f), 0.2f, 0.2f, Stool);
            Add(list, "Supplies", new V3(-topX - 0.2f, 0f, -topZ - 0.42f), 0.24f, 0.18f, Supplies);
            return list;
        }

        /// <summary>The colours that change from room to room: the rug's field and border, and the plant pot.</summary>
        private struct Look { public V3 RugField, RugBorder, RugStripe, Pot, Wood; }

        private static Look Palette(RoomKind kind)
        {
            switch (kind)
            {
                case RoomKind.Cabin:
                    return new Look { RugField = new V3(0.55f, 0.22f, 0.15f), RugBorder = new V3(0.3f, 0.2f, 0.12f), RugStripe = new V3(0.82f, 0.68f, 0.42f), Pot = new V3(0.62f, 0.32f, 0.2f), Wood = new V3(0.42f, 0.27f, 0.16f) };
                case RoomKind.BeachHouse:
                    return new Look { RugField = new V3(0.86f, 0.8f, 0.66f), RugBorder = new V3(0.2f, 0.42f, 0.55f), RugStripe = new V3(0.95f, 0.93f, 0.88f), Pot = new V3(0.93f, 0.91f, 0.86f), Wood = new V3(0.78f, 0.7f, 0.58f) };
                case RoomKind.Greenhouse:
                    return new Look { Pot = new V3(0.66f, 0.33f, 0.2f), Wood = new V3(0.62f, 0.52f, 0.4f) }; // it has no rug
                case RoomKind.Library:
                    return new Look { RugField = new V3(0.42f, 0.09f, 0.1f), RugBorder = new V3(0.1f, 0.14f, 0.26f), RugStripe = new V3(0.8f, 0.62f, 0.3f), Pot = new V3(0.16f, 0.3f, 0.26f), Wood = new V3(0.34f, 0.2f, 0.12f) };
                case RoomKind.ShipCabin:
                    return new Look { RugField = new V3(0.16f, 0.24f, 0.38f), RugBorder = new V3(0.5f, 0.14f, 0.12f), RugStripe = new V3(0.84f, 0.7f, 0.42f), Pot = new V3(0.55f, 0.4f, 0.24f), Wood = new V3(0.4f, 0.25f, 0.15f) };
                default:
                    return new Look { RugField = new V3(0.78f, 0.66f, 0.48f), RugBorder = new V3(0.36f, 0.48f, 0.34f), RugStripe = new V3(0.93f, 0.86f, 0.7f), Pot = new V3(0.9f, 0.86f, 0.78f), Wood = new V3(0.55f, 0.38f, 0.24f) };
            }
        }

        /// <summary>Builds one piece at <paramref name="at"/> if its footprint (half sizes) stays inside the room.</summary>
        private static void Add(List<RoomProp> list, string name, V3 at, float halfX, float halfZ, Action<ShapeBuilder> build)
        {
            if (Math.Abs(at.X) + halfX > RoomX - WallGap || Math.Abs(at.Z) + halfZ > RoomZ - WallGap) return;
            var b = new ShapeBuilder();
            build(b);
            var mesh = b.Build();
            float top = 0f;
            for (int k = 0; k < mesh.Positions.Length; k++)
            {
                mesh.Positions[k] = mesh.Positions[k] + at;
                top = Math.Max(top, mesh.Positions[k].Y);
            }
            float r = (float)Math.Sqrt(halfX * halfX + halfZ * halfZ + top * top * 0.25f);
            list.Add(new RoomProp { Name = name, Mesh = mesh, Centre = at + new V3(0f, top * 0.5f, 0f), Radius = r });
        }

        private static void Cylinder(ShapeBuilder b, V3 bottom, float height, float r0, float r1, Surface surface, V3 tint, int seed, bool capTop = true, int segs = 20)
        {
            var line = new List<V3> { bottom, bottom + new V3(0f, height, 0f) };
            NatureShapes.Tube(b, line, new List<float> { r0, r1 }, segs, seed, 0f, 0f, true, capTop, surface, tint, 0f, surface, 0f);
        }

        // ---------------------------------------------------------------- the pieces

        /// <summary>A flat woven rug with rounded corners: a field, a stripe and a darker border.</summary>
        private static void Rug(ShapeBuilder b, float hx, float hz, Look look)
        {
            const int around = 48;
            // Rings from the middle out: (how far out 0..1, colour).
            var rings = new List<(float, V3)>
            {
                (0f, look.RugField), (0.8f, look.RugField), (0.8f, look.RugStripe), (0.86f, look.RugStripe),
                (0.86f, look.RugBorder), (1f, look.RugBorder),
            };
            const float thick = 0.012f;
            b.BeginPiece();
            int first = b.Count;
            foreach (var (t, colour) in rings)
                for (int j = 0; j <= around; j++)
                {
                    double a = 2 * Math.PI * (j % around) / around;
                    var p = RoundedRect((float)Math.Cos(a), (float)Math.Sin(a), hx * t, hz * t, Math.Min(hx, hz) * 0.25f * t);
                    p = new V3(p.X, thick, p.Z);
                    b.Add(p, new V3(0f, 1f, 0f), colour, Surface.Stone, p.X * 3f, p.Z * 3f, 0f, 0f);
                }
            b.Grid(first, rings.Count, around + 1);
            // The rug's edge, so it has a little thickness.
            b.BeginPiece();
            int edge = b.Count;
            for (int i = 0; i < 2; i++)
                for (int j = 0; j <= around; j++)
                {
                    double a = 2 * Math.PI * (j % around) / around;
                    var p = RoundedRect((float)Math.Cos(a), (float)Math.Sin(a), hx, hz, Math.Min(hx, hz) * 0.25f);
                    b.Add(new V3(p.X, i == 0 ? thick : 0.001f, p.Z), new V3(p.X, 0f, p.Z), look.RugBorder * 0.85f, Surface.Stone, j * 0.05f, i * thick, 0f, 0f);
                }
            b.Grid(edge, 2, around + 1);
        }

        /// <summary>A point on a rounded rectangle in the direction (cx, cz).</summary>
        private static V3 RoundedRect(float cx, float cz, float hx, float hz, float r)
        {
            // March out along the direction until outside the rounded box (cheap and exact enough for a rug).
            float lo = 0f, hi = Math.Max(hx, hz) * 1.5f + 0.01f;
            for (int k = 0; k < 24; k++)
            {
                float m = (lo + hi) * 0.5f;
                float px = Math.Abs(cx * m) - (hx - r), pz = Math.Abs(cz * m) - (hz - r);
                float d = (float)Math.Sqrt(Math.Max(px, 0f) * Math.Max(px, 0f) + Math.Max(pz, 0f) * Math.Max(pz, 0f)) + Math.Min(Math.Max(px, pz), 0f) - r;
                if (d < 0f) lo = m; else hi = m;
            }
            return new V3(cx * lo, 0f, cz * lo);
        }

        /// <summary>A big leafy plant in a ceramic pot: long stalks with broad, drooping heart-shaped leaves, about 1.2 m tall.</summary>
        private static void BigPlant(ShapeBuilder b, Look look)
        {
            Cylinder(b, new V3(0f, 0f, 0f), 0.36f, 0.17f, 0.21f, Surface.Plastic, look.Pot, 31);
            // A darker band near the top of the pot and the soil.
            Cylinder(b, new V3(0f, 0.3f, 0f), 0.062f, 0.204f, 0.212f, Surface.Plastic, look.Pot * 0.78f, 32, false);
            Cylinder(b, new V3(0f, 0.34f, 0f), 0.005f, 0.195f, 0.195f, Surface.Stone, new V3(0.2f, 0.14f, 0.1f), 33);
            for (int k = 0; k < 11; k++)
            {
                double a = k * 2.39996 + 0.4;
                float h1 = NatureShapes.Hash(41, k, 1), h2 = NatureShapes.Hash(41, k, 2), h3 = NatureShapes.Hash(41, k, 3);
                var outDir = new V3((float)Math.Cos(a), 0f, (float)Math.Sin(a));
                float reach = 0.18f + 0.22f * h1, height = 0.45f + 0.5f * h2;
                var start = new V3(outDir.X * 0.03f, 0.34f, outDir.Z * 0.03f);
                var end = start + outDir * reach + new V3(0f, height, 0f);
                var stalk = new List<V3>();
                var radii = new List<float>();
                for (int i = 0; i <= 6; i++)
                {
                    float t = i / 6f;
                    stalk.Add(NatureShapes.Bezier(start, start + new V3(0f, height * 0.5f, 0f), end - outDir * (reach * 0.3f), end, t));
                    radii.Add(0.009f - 0.003f * t);
                }
                NatureShapes.Tube(b, stalk, radii, 6, 42 + k, 0f, 0f, false, false, Surface.Stem, new V3(0.32f, 0.48f, 0.2f), 0.1f, Surface.Stem, 0f);
                // The leaf hangs from the end of its stalk, pointing outwards and down.
                var along = (outDir * 0.75f + new V3(0f, 0.1f - 0.5f * h3, 0f)).Normalised;
                var across = V3.Cross(new V3(0f, 1f, 0f), outDir).Normalised;
                var up = V3.Cross(along, across).Normalised;
                if (up.Y < 0f) up = up * -1f;
                int before = b.Count;
                float len = 0.26f + 0.14f * h1;
                NatureShapes.Blade(b, end, along, across, up, len, len * 0.85f, 0.35f, 0.08f, White, Surface.Leaf, 0.1f, 0.4f, true);
                float g = 0.8f + 0.35f * h3;
                b.TintLast(b.Count - before, new V3(0.16f * g, 0.38f * g, 0.13f * g), 0f);
            }
        }

        /// <summary>A floor lamp: a round base, a thin brass pole and a cream drum shade with a warm bulb, 1.55 m tall.</summary>
        private static void FloorLamp(ShapeBuilder b, Look look)
        {
            var brass = new V3(0.72f, 0.56f, 0.3f);
            Cylinder(b, new V3(0f, 0f, 0f), 0.03f, 0.16f, 0.15f, Surface.Metal, brass * 0.6f, 51);
            Cylinder(b, new V3(0f, 0.03f, 0f), 1.32f, 0.012f, 0.012f, Surface.Metal, brass, 52, true, 10);
            // The shade: an open drum, and the bulb glowing inside.
            var shade = new List<V3> { new V3(0f, 1.28f, 0f), new V3(0f, 1.55f, 0f) };
            NatureShapes.Tube(b, shade, new List<float> { 0.22f, 0.17f }, 28, 53, 0f, 0f, false, false, Surface.Plastic, new V3(0.95f, 0.9f, 0.78f), 0f, Surface.Plastic, 0f);
            Cylinder(b, new V3(0f, 1.36f, 0f), 0.09f, 0.05f, 0.04f, Surface.Glow, new V3(1f, 0.82f, 0.5f), 54);
        }

        /// <summary>A low wooden cabinet with two shelves of books, a small potted plant and a little frog figure on top.</summary>
        private static void Cabinet(ShapeBuilder b, Look look)
        {
            const float w = 0.8f, d = 0.36f, h = 0.78f, board = 0.022f;
            var wood = look.Wood;
            b.Box(new V3(0f, h - board * 0.5f, 0f), new V3(w, board, d), Surface.Planks, wood, 0f, 0, 0f);
            b.Box(new V3(0f, 0.06f + board * 0.5f, 0f), new V3(w - board * 2f, board, d - 0.02f), Surface.Planks, wood, 0f, 0, 0f);
            b.Box(new V3(0f, 0.42f, 0f), new V3(w - board * 2f, board, d - 0.02f), Surface.Planks, wood, 0f, 0, 0f);
            for (int s = -1; s <= 1; s += 2)
                b.Box(new V3(s * (w - board) * 0.5f, h * 0.5f, 0f), new V3(board, h, d), Surface.Planks, wood, 0f, 1, 0f);
            b.Box(new V3(0f, h * 0.5f, d * 0.5f - 0.006f), new V3(w, h, 0.012f), Surface.Planks, wood * 0.75f, 0f, 1, 0f);
            b.Box(new V3(0f, 0.03f, 0f), new V3(w - 0.04f, 0.06f, d - 0.04f), Surface.Planks, wood * 0.6f, 0f, 0, 0f);
            // Books on both shelves, leaning a little at the ends of each row.
            for (int shelf = 0; shelf < 2; shelf++)
            {
                float y = shelf == 0 ? 0.06f + board : 0.42f + board * 0.5f;
                float room = shelf == 0 ? 0.34f : 0.32f;
                float x = -w * 0.5f + board + 0.02f;
                int k = 0;
                while (x < w * 0.5f - board - 0.06f && k < 40)
                {
                    float r1 = NatureShapes.Hash(61 + shelf, k, 1), r2 = NatureShapes.Hash(61 + shelf, k, 2), r3 = NatureShapes.Hash(61 + shelf, k, 3);
                    float thick = 0.025f + 0.03f * r1, tall = room * (0.62f + 0.3f * r2), depth = 0.2f + 0.08f * r3;
                    if (shelf == 1 && k == 6) { x += 0.16f; k++; continue; } // a gap for the frog figure's friend: a small plant
                    var cover = Books[(int)(NatureShapes.Hash(61 + shelf, k, 4) * Books.Length) % Books.Length];
                    b.Box(new V3(x + thick * 0.5f, y + tall * 0.5f, -0.02f), new V3(thick, tall, depth), Surface.Plastic, cover, 0f, 1, 0f);
                    x += thick + 0.002f;
                    k++;
                }
            }
            // On top: a small succulent pot and a frog figure.
            Cylinder(b, new V3(0.24f, h, -0.02f), 0.09f, 0.055f, 0.065f, Surface.Plastic, new V3(0.62f, 0.32f, 0.2f), 62);
            for (int k = 0; k < 7; k++)
            {
                double a = k * 2.39996;
                var outDir = new V3((float)Math.Cos(a), 0f, (float)Math.Sin(a));
                var along = (outDir * 0.55f + new V3(0f, 0.8f, 0f)).Normalised;
                var across = V3.Cross(new V3(0f, 1f, 0f), outDir).Normalised;
                var up = V3.Cross(along, across).Normalised;
                if (up.Y < 0f) up = up * -1f;
                int before = b.Count;
                NatureShapes.Blade(b, new V3(0.24f, h + 0.085f, -0.02f), along, across, up, 0.07f, 0.035f, 0.1f, 0.2f, White, Surface.Leaf, 0f, 0.1f, false);
                b.TintLast(b.Count - before, new V3(0.38f, 0.56f, 0.4f), 0f);
            }
            FrogFigure(b, new V3(-0.18f, h, -0.04f), 0.09f);
            // A stack of two books lying flat at the other end.
            b.Box(new V3(-0.3f, h + 0.02f, 0f), new V3(0.2f, 0.04f, 0.15f), Surface.Plastic, Books[1], 0f, 0, 0f);
            b.Box(new V3(-0.3f, h + 0.055f, 0.005f), new V3(0.17f, 0.03f, 0.13f), Surface.Plastic, Books[3], 0f, 0, 0f);
        }

        /// <summary>A sitting frog ornament, <paramref name="size"/> metres tall: a body, a head and two big eyes, glazed green.</summary>
        private static void FrogFigure(ShapeBuilder b, V3 at, float size)
        {
            var green = new V3(0.36f, 0.62f, 0.28f);
            int before = b.Count;
            NatureShapes.Ball(b, 8, 14, u => at + new V3(u.X * size * 0.5f, size * 0.38f + u.Y * size * 0.38f, u.Z * size * 0.42f), Surface.Plastic, 0f, 71);
            NatureShapes.Ball(b, 8, 14, u => at + new V3(u.X * size * 0.42f, size * 0.78f + u.Y * size * 0.22f, -size * 0.12f + u.Z * size * 0.34f), Surface.Plastic, 0f, 72);
            b.TintLast(b.Count - before, green, 0f);
            for (int s = -1; s <= 1; s += 2)
            {
                int e = b.Count;
                NatureShapes.Ball(b, 6, 10, u => at + new V3(s * size * 0.22f + u.X * size * 0.14f, size * 0.98f + u.Y * size * 0.14f, -size * 0.2f + u.Z * size * 0.14f), Surface.Plastic, 0f, 73);
                b.TintLast(b.Count - e, new V3(0.95f, 0.8f, 0.25f), 0f);
                e = b.Count;
                NatureShapes.Ball(b, 5, 8, u => at + new V3(s * size * 0.22f + u.X * size * 0.07f, size * 0.99f + u.Y * size * 0.07f, -size * 0.31f + u.Z * size * 0.05f), Surface.Plastic, 0f, 74);
                b.TintLast(b.Count - e, new V3(0.05f, 0.05f, 0.05f), 0f);
            }
        }

        /// <summary>A round wooden stool with a cricket tub and a frog care book on it.</summary>
        private static void Stool(ShapeBuilder b)
        {
            var wood = new V3(0.62f, 0.45f, 0.28f);
            Cylinder(b, new V3(0f, 0.43f, 0f), 0.035f, 0.17f, 0.17f, Surface.Planks, wood, 81);
            for (int k = 0; k < 3; k++)
            {
                double a = k * 2 * Math.PI / 3 + 0.3;
                var foot = new V3(0.15f * (float)Math.Cos(a), 0f, 0.15f * (float)Math.Sin(a));
                var top = new V3(0.09f * (float)Math.Cos(a), 0.43f, 0.09f * (float)Math.Sin(a));
                NatureShapes.Tube(b, new List<V3> { foot, top }, new List<float> { 0.016f, 0.02f }, 8, 82 + k, 0f, 0f, true, false, Surface.Planks, wood * 0.9f, 0f, Surface.Planks, 0f);
            }
            // The cricket tub: clear with a green lid and a few crickets inside.
            var at = new V3(-0.04f, 0.465f, 0.03f);
            b.Box(at + new V3(0f, 0.045f, 0f), new V3(0.13f, 0.09f, 0.09f), Surface.Plastic, new V3(0.78f, 0.82f, 0.8f), 0f);
            b.Box(at + new V3(0f, 0.094f, 0f), new V3(0.135f, 0.012f, 0.095f), Surface.Plastic, new V3(0.18f, 0.5f, 0.28f), 0f);
            for (int k = 0; k < 4; k++)
                b.Box(at + new V3(-0.04f + 0.025f * k, 0.02f, -0.048f), new V3(0.014f, 0.007f, 0.008f), Surface.Chitin, new V3(0.35f, 0.25f, 0.15f), 0f);
            // The care book, lying at an angle.
            double turn = 0.4;
            var ax = new V3((float)Math.Cos(turn), 0f, (float)Math.Sin(turn));
            var az = new V3(-(float)Math.Sin(turn), 0f, (float)Math.Cos(turn));
            b.Box(new V3(0.06f, 0.478f, -0.06f), ax, new V3(0f, 1f, 0f), az, new V3(0.08f, 0.012f, 0.06f), Surface.Plastic, new V3(0.2f, 0.45f, 0.3f), 0f, 0);
            b.Box(new V3(0.062f, 0.478f, -0.06f), ax, new V3(0f, 1f, 0f), az, new V3(0.078f, 0.009f, 0.062f), Surface.Planks, new V3(0.9f, 0.86f, 0.74f), 0f, 0);
        }

        /// <summary>A sack of tank substrate slumped on the floor, and a green watering can beside it.</summary>
        private static void Supplies(ShapeBuilder b)
        {
            // The sack: a squashed ball, kraft brown with a green label band.
            int before = b.Count;
            NatureShapes.Ball(b, 10, 16, u => new V3(-0.06f + u.X * 0.16f, 0.14f + u.Y * (u.Y < 0f ? 0.14f : 0.126f), u.Z * 0.11f), Surface.Plastic, 0f, 91);
            b.TintLast(b.Count - before, new V3(0.66f, 0.5f, 0.32f), 0f);
            b.Box(new V3(-0.06f, 0.16f, -0.105f), new V3(0.2f, 0.08f, 0.012f), Surface.Plastic, new V3(0.25f, 0.5f, 0.3f), 0f, 0);
            // The watering can: a body, a long spout and a handle on top.
            var green = new V3(0.32f, 0.55f, 0.42f);
            var at = new V3(0.14f, 0f, 0.02f);
            Cylinder(b, at, 0.17f, 0.075f, 0.065f, Surface.Metal, green, 92);
            var spout = new List<V3> { at + new V3(0.05f, 0.05f, 0f), at + new V3(0.13f, 0.14f, 0f), at + new V3(0.2f, 0.22f, 0f) };
            NatureShapes.Tube(b, spout, new List<float> { 0.016f, 0.012f, 0.01f }, 8, 93, 0f, 0f, false, true, Surface.Metal, green, 0f, Surface.Metal, 0f);
            var handle = new List<V3>();
            var radii = new List<float>();
            for (int k = 0; k <= 8; k++)
            {
                double a = Math.PI * k / 8;
                handle.Add(at + new V3(-0.05f * (float)Math.Cos(a), 0.17f + 0.07f * (float)Math.Sin(a), 0f));
                radii.Add(0.009f);
            }
            NatureShapes.Tube(b, handle, radii, 8, 94, 0f, 0f, false, false, Surface.Metal, green * 0.85f, 0f, Surface.Metal, 0f);
        }

        /// <summary>Cloth and leather book covers.</summary>
        private static readonly V3[] Books =
        {
            new V3(0.55f, 0.16f, 0.12f), new V3(0.16f, 0.28f, 0.45f), new V3(0.2f, 0.38f, 0.24f), new V3(0.68f, 0.52f, 0.26f),
            new V3(0.35f, 0.2f, 0.14f), new V3(0.75f, 0.68f, 0.52f), new V3(0.25f, 0.25f, 0.28f), new V3(0.55f, 0.3f, 0.4f),
        };
    }
}
