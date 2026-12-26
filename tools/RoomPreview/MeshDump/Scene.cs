using System;
using System.Collections.Generic;
using System.IO;
using FrogTerrarium.Simulation;

// "scene" mode: one file, scene.bin, holding the basic table, the room's furniture and a stand-in
// planted tank (soil, moss, plants, ferns, a rock, a log and a few frogs), all in tank units with
// the room floor at y = -17. Same layout as the back wall files (x y z nx ny nz r g b, then the
// indices, then a base colour of 1 1 1). Glowing corners get a zero normal and bright colours, so
// the renderer can draw them unlit. A stand-in: the game draws much more detail.
public static class Scene
{
    private static readonly List<float> V = new List<float>();
    private static readonly List<int> I = new List<int>();

    private static void Put(MeshData m, float scale, V3 at, V3 colour, float turn = 0f)
    {
        int first = V.Count / 9;
        float c = (float)Math.Cos(turn), s = (float)Math.Sin(turn);
        for (int k = 0; k < m.Positions.Length; k++)
        {
            var p = m.Positions[k]; var n = m.Normals[k];
            var t = m.Tints != null ? m.Tints[k] : new V3(1f, 1f, 1f);
            float paint = m.Paint != null ? m.Paint[k] : 1f;
            var col = paint > 0.5f ? new V3(t.X * colour.X, t.Y * colour.Y, t.Z * colour.Z) : t;
            bool glow = m.Extras != null && (int)Math.Round(m.Extras[k * 4]) == (int)Surface.Glow;
            float px = p.X * c + p.Z * s, pz = -p.X * s + p.Z * c, nx = n.X * c + n.Z * s, nz = -n.X * s + n.Z * c;
            V.Add(at.X + px * scale); V.Add(at.Y + p.Y * scale); V.Add(at.Z + pz * scale);
            if (glow) { V.Add(0f); V.Add(0f); V.Add(0f); col = col * 3f; }
            else { V.Add(nx); V.Add(n.Y); V.Add(nz); }
            V.Add(col.X); V.Add(col.Y); V.Add(col.Z);
        }
        foreach (int t in m.Triangles) I.Add(first + t);
    }

    public static void Write(string dir)
    {
        const float unit = TableShapes.UnitsPerMetre, floor = -17f;
        float gx = 10.03f, gz = 6.03f;
        Put(TableShapes.Build(0, gx, gz, 17f, 0b00101), unit, new V3(0f, 0f, 0f), TableShapes.BaseColour(0));
        TableShapes.TopHalf(gx, gz, out float tx, out float tz);
        foreach (var p in RoomProps.Build(RoomKind.Home, tx / unit, tz / unit))
            Put(p.Mesh, unit, new V3(0f, floor, 0f), new V3(1f, 1f, 1f));

        // Soil: a gently rolling block, mossy on top.
        var b = new List<(V3, V3)>();
        int nx = 40, nz = 24;
        var soil = new MeshData();
        var pos = new List<V3>(); var nor = new List<V3>(); var tin = new List<V3>(); var tri = new List<int>();
        Func<float, float, float> h = (x, z) => 1.0f + 0.5f * (float)Math.Sin(x * 0.35f) * (float)Math.Cos(z * 0.5f) + 0.7f * Math.Max(0f, (z + 1f) / 7f) + 0.4f * (float)Math.Exp(-((x + 5f) * (x + 5f) + (z - 2f) * (z - 2f)) / 6f);
        for (int i = 0; i <= nz; i++)
            for (int j = 0; j <= nx; j++)
            {
                float x = -gx + 0.2f + (2f * gx - 0.4f) * j / nx, z = -gz + 0.2f + (2f * gz - 0.4f) * i / nz;
                float y = h(x, z);
                float dx = h(x + 0.1f, z) - h(x - 0.1f, z), dz = h(x, z + 0.1f) - h(x, z - 0.1f);
                pos.Add(new V3(x, y, z)); nor.Add(new V3(-dx / 0.2f, 1f, -dz / 0.2f).Normalised);
                float moss = 0.5f + 0.5f * (float)Math.Sin(x * 1.3f + z * 0.7f) * (float)Math.Cos(z * 1.1f - x * 0.4f);
                tin.Add(moss > 0.35f ? new V3(0.24f + 0.08f * moss, 0.36f + 0.1f * moss, 0.12f) : new V3(0.34f, 0.24f, 0.15f));
            }
        for (int i = 0; i < nz; i++) for (int j = 0; j < nx; j++)
            {
                int a = i * (nx + 1) + j;
                tri.AddRange(new[] { a, a + nx + 1, a + 1, a + 1, a + nx + 1, a + nx + 2 });
            }
        soil.Positions = pos.ToArray(); soil.Normals = nor.ToArray(); soil.Tints = tin.ToArray(); soil.Triangles = tri.ToArray();
        Put(soil, 1f, new V3(0f, 0f, 0f), new V3(1f, 1f, 1f));

        // Planting.
        void Part(PartKind k, int v, float x, float z, float turn = 0f, float scale = 1f)
        {
            var m = NatureShapes.Build(k, v);
            var info = Parts.Info(k);
            Put(m, scale, new V3(x, h(x, z) - 0.05f, z), Tint(k), turn);
        }
        Part(PartKind.Plant, 0, -6.5f, 3.2f, 0.3f, 3.2f);
        Part(PartKind.Plant, 2, 6.8f, 3.6f, 1.2f, 2.8f);
        Part(PartKind.Plant, 1, -8.4f, -1.0f, 2.2f, 2.0f);
        Part(PartKind.Fern, 1, -2.5f, 4.2f, 0.1f, 3f);
        Part(PartKind.Fern, 3, 3.0f, 1.0f, 2f, 2.5f);
        Part(PartKind.Fern, 0, 8.2f, -2.5f, 1f, 2.2f);
        Part(PartKind.Rock, 1, 1.5f, 3.8f, 0.5f, 3f);
        Part(PartKind.Rock, 2, -4.2f, -3.2f, 0.5f, 2.2f);
        Part(PartKind.Log, 0, 2.5f, -1.8f, 1.3f, 2.5f);
        Part(PartKind.MossPad, 0, -1f, -3.6f, 0f, 2.5f);
        Part(PartKind.MossPad, 2, 6.5f, 0f, 0f, 3f);
        Part(PartKind.Branch, 1, -4.5f, 1.2f, 0.6f, 3f);

        // A few frogs: bodies with big eyes, sitting about.
        void Frog(float x, float z, float turn, V3 skin, V3 eye, float size)
        {
            var build = FrogBuild.At(0);
            float y = h(x, z) + size * 0.2f;
            Put(FrogSculpt.Body(build, FrogSculpt.Level.Middle), size, new V3(x, y, z), skin, turn);
            for (int s = -1; s <= 1; s += 2)
            {
                var ex = s * size * build.Eye.X; var ez = size * build.Eye.Z;
                float c = (float)Math.Cos(turn), sn = (float)Math.Sin(turn);
                var at = new V3(x + ex * c + ez * sn, y + size * build.Eye.Y, z - ex * sn + ez * c);
                Put(FrogShapes.Ball(), size * 2f * build.EyeR, at, eye);
                Put(FrogShapes.Ball(), size * build.EyeR, at + new V3(s * c * size * 0.055f, 0.01f, -s * sn * size * 0.055f), new V3(0.03f, 0.03f, 0.03f));
            }
        }
        Frog(-1.0f, -1.6f, 0.5f, new V3(0.36f, 0.72f, 0.3f), new V3(0.85f, 0.15f, 0.1f), 0.8f);
        Frog(4.5f, -2.2f, -0.6f, new V3(0.5f, 0.7f, 0.55f), new V3(0.8f, 0.65f, 0.2f), 0.9f);
        Frog(-4.8f, 0.6f, 2.6f, new V3(0.2f, 0.45f, 0.75f), new V3(0.1f, 0.1f, 0.1f), 0.55f);

        using var w = new BinaryWriter(File.Create(Path.Combine(dir, "scene.bin")));
        w.Write(V.Count / 9); w.Write(I.Count);
        foreach (float f in V) w.Write(f);
        foreach (int t in I) w.Write(t);
        w.Write(1f); w.Write(1f); w.Write(1f);
        Console.WriteLine("scene.bin: " + V.Count / 9 + " corners");
    }

    private static MeshData Scale(MeshData m, float sx, float sy, float sz)
    {
        var o = new MeshData { Positions = new V3[m.Positions.Length], Normals = m.Normals, Triangles = m.Triangles };
        for (int k = 0; k < m.Positions.Length; k++) o.Positions[k] = new V3(m.Positions[k].X * sx, m.Positions[k].Y * sy, m.Positions[k].Z * sz);
        return o;
    }

    private static V3 Tint(PartKind k)
    {
        switch (k)
        {
            case PartKind.Plant: case PartKind.Fern: return new V3(0.42f, 0.7f, 0.3f);
            case PartKind.MossPad: return new V3(0.35f, 0.55f, 0.2f);
            case PartKind.Rock: return new V3(0.55f, 0.53f, 0.5f);
            default: return new V3(0.45f, 0.32f, 0.22f);
        }
    }
}
