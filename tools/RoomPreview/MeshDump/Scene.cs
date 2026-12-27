using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using FrogTerrarium.Simulation;

// "scene" mode: one of the title screen's real tanks (see Showcase), as the game builds it: the ground,
// every piece, the back wall, the table and the room's furniture, in tank units with the room floor at
// y = -17. scene-N.bin holds int corners, int indices, then 18 floats per corner: position, normal,
// colour (already painted) with paint or wetness, four surface numbers, the position inside the piece,
// and what draws it (0 nature shader, 1 ground shader, 2 water, 3 glass, 4 frame). scene-N.json holds
// the camera and the room's look for a month, day and hour. The frogs are simplified: a body, legs and
// eyes in their species' colours, without the skin shader's patterns.
public static class Scene
{
    private static List<float> V;
    private static List<int> I;
    private const float Floor = -17f;

    private static float Lin(float c) => c <= 0.04045f ? c / 12.92f : (float)Math.Pow((c + 0.055f) / 1.055f, 2.4);
    private static V3 Lin(V3 c) => new V3(Lin(c.X), Lin(c.Y), Lin(c.Z));
    private static V3 Srgb(byte r, byte g, byte b) => Lin(new V3(r / 255f, g / 255f, b / 255f));

    private static void Corner(V3 p, V3 n, V3 c, float a, float e0, float e1, float e2, float e3, V3 os, float kind)
    {
        foreach (float f in new[] { p.X, p.Y, p.Z, n.X, n.Y, n.Z, c.X, c.Y, c.Z, a, e0, e1, e2, e3, os.X, os.Y, os.Z, kind }) V.Add(f);
    }

    /// <summary>Adds a shape, turned (radians), scaled and moved, painted in a linear colour.</summary>
    private static void Put(MeshData m, V3 scale, V3 at, V3 colour, float turn = 0f, float kind = 0f, Surface plain = Surface.Plastic)
    {
        int first = V.Count / 18;
        float c = (float)Math.Cos(turn), s = (float)Math.Sin(turn);
        for (int k = 0; k < m.Positions.Length; k++)
        {
            var os = m.Positions[k];
            var p = new V3(os.X * scale.X, os.Y * scale.Y, os.Z * scale.Z);
            var n = new V3(m.Normals[k].X / scale.X, m.Normals[k].Y / scale.Y, m.Normals[k].Z / scale.Z).Normalised;
            var t = m.Tints != null ? m.Tints[k] : new V3(1f, 1f, 1f);
            float paint = m.Paint != null ? m.Paint[k] : 1f;
            var col = new V3(t.X * (1f + (colour.X - 1f) * paint), t.Y * (1f + (colour.Y - 1f) * paint), t.Z * (1f + (colour.Z - 1f) * paint)) * 0.5f;
            bool has = m.Extras != null;
            Corner(new V3(at.X + p.X * c + p.Z * s, at.Y + p.Y, at.Z - p.X * s + p.Z * c), new V3(n.X * c + n.Z * s, n.Y, -n.X * s + n.Z * c), col, 1f,
                has ? m.Extras[k * 4] : (float)plain, has ? m.Extras[k * 4 + 1] : 0f, has ? m.Extras[k * 4 + 2] : 0f, has ? m.Extras[k * 4 + 3] : 0f, os, kind);
        }
        foreach (int t in m.Triangles) I.Add(first + t);
    }

    private static V3 One(float s) => new V3(s, s, s);

    private static void Quad(V3 a, V3 b, V3 c, V3 d, V3 n, V3 colour, float kind)
    {
        int f = V.Count / 18;
        foreach (var p in new[] { a, b, c, d }) Corner(p, n, colour, 1f, 0f, 0f, 0f, 2f, p, kind);
        I.AddRange(new[] { f, f + 1, f + 2, f, f + 2, f + 3 });
    }

    public static void Write(string dir, int month, int day, float hour)
    {
        for (int k = 0; k < Showcase.All.Length; k++)
        {
            V = new List<float>(); I = new List<int>();
            var w = Showcase.Create(Showcase.All[k]);
            var sim = SimulationFactory.CreateDefault(w);
            for (int t = 0; t < 600; t++) sim.Advance(1f / 30f); // twenty seconds of life, so the frogs have settled somewhere
            Ground(w); Pieces(w); Wall(w); Frogs(w); Furniture(w); Glass(w);
            using (var f = new BinaryWriter(File.Create(Path.Combine(dir, "scene-" + k + ".bin"))))
            {
                f.Write(V.Count / 18); f.Write(I.Count);
                foreach (float v in V) f.Write(v);
                foreach (int t in I) f.Write(t);
            }
            File.WriteAllText(Path.Combine(dir, "scene-" + k + ".json"), Look(w, month, day, hour));
            Console.WriteLine("scene-" + k + ".bin: " + Showcase.All[k].Name + ", " + V.Count / 18 + " corners");
        }
    }

    private static string Look(World w, int month, int day, float hour)
    {
        var kind = RoomLooks.KindFor(w.Room, w.Economy.Enabled).Value;
        var l = RoomLooks.For(kind, month, day, hour, true);
        var shot = TitleArt.ShotFor(w.HalfSizeX, w.HalfSizeZ, TankLooks.GlassHeight(w));
        var s = TankLooks.Styles[w.Style];
        string N(float v) => v.ToString("R", CultureInfo.InvariantCulture);
        string C(V3 v) => "[" + N(v.X) + "," + N(v.Y) + "," + N(v.Z) + "]";
        var accent = new V3(s.Palette[9] / 255f, s.Palette[10] / 255f, s.Palette[11] / 255f);
        accent = accent + (new V3(0.55f, 0.5f, 0.45f) - accent) * 0.3f;
        return "{\"kind\":" + (int)l.Kind + ",\"season\":" + (int)l.Season + ",\"holiday\":" + (int)l.Holiday + ",\"daylight\":" + N(l.Daylight) + ",\"lamps\":" + N(l.Lamps)
            + ",\"busy\":" + N(l.Busy) + ",\"sky\":" + C(l.Sky) + ",\"ground\":" + C(l.Ground) + ",\"trees\":" + C(l.Trees) + ",\"wall\":" + C(RoomLooks.WallColour(kind))
            + ",\"accent\":" + C(accent) + ",\"back\":[" + s.BackR + "," + s.BackG + "," + s.BackB + "],\"yaw\":" + N(shot.Yaw) + ",\"pitch\":" + N(shot.Pitch) + ",\"dist\":" + N(shot.Distance)
            + ",\"shift\":[" + N(shot.ShiftX) + "," + N(shot.ShiftY) + "],\"targetY\":" + N(shot.TargetY) + "}";
    }

    // As TerrainView draws it (without waste, mold and frog prints).
    private static void Ground(World w)
    {
        var t = w.Terrain;
        var s = TankLooks.Styles[w.Style].Ground;
        int first = V.Count / 18;
        float H(int x, int z) => t.Height[t.Index(Math.Max(0, Math.Min(t.CellsX, x)), Math.Max(0, Math.Min(t.CellsZ, z)))];
        for (int pz = 0; pz < t.PointsZ; pz++)
            for (int px = 0; px < t.PointsX; px++)
            {
                float x = t.PointX(px), z = t.PointZ(pz), h = t.Height[t.Index(px, pz)];
                if (t.Round && !t.Contains(x, z)) { t.KeepInside(ref x, ref z); h = t.HeightAt(x, z); }
                var layer = t.Layer[t.Index(px, pz)];
                int k = layer == GroundLayer.Moss ? 3 : layer == GroundLayer.Sand ? 6 : layer == GroundLayer.Rock ? 9 : 0;
                float wet = Math.Max(0f, Math.Min(1f, 1f - (h - t.WaterLevel) / 0.25f));
                var c = new V3(s[k] / 255f, s[k + 1] / 255f, s[k + 2] / 255f) * (1f - 0.45f * wet);
                var n = new V3(H(px - 1, pz) - H(px + 1, pz), 2f * t.CellSize, H(px, pz - 1) - H(px, pz + 1)).Normalised;
                Corner(new V3(x, h, z), n, c, wet, k == 3 ? 1f : 0f, k == 6 ? 1f : 0f, k == 9 ? 1f : 0f, 0f, new V3(x, h, z), 1f);
            }
        for (int pz = 0; pz < t.CellsZ; pz++)
            for (int px = 0; px < t.CellsX; px++)
            {
                int a = first + t.Index(px, pz), b = first + t.Index(px + 1, pz), c = first + t.Index(px, pz + 1), d = first + t.Index(px + 1, pz + 1);
                I.AddRange(new[] { a, c, b, b, c, d });
            }
        // The cut-away sides.
        var rim = new List<V3>();
        const int round = 240;
        if (t.Round) for (int k = 0; k <= round; k++) { double a = 2 * Math.PI * k / round; float x = (float)Math.Sin(a) * t.HalfSizeX, z = (float)Math.Cos(a) * t.HalfSizeX; rim.Add(new V3(x, t.HeightAt(x, z), z)); }
        else
        {
            for (int k = 0; k < t.CellsX; k++) rim.Add(new V3(t.PointX(k), H(k, 0), t.PointZ(0)));
            for (int k = 0; k < t.CellsZ; k++) rim.Add(new V3(t.PointX(t.CellsX), H(t.CellsX, k), t.PointZ(k)));
            for (int k = t.CellsX; k > 0; k--) rim.Add(new V3(t.PointX(k), H(k, t.CellsZ), t.PointZ(t.CellsZ)));
            for (int k = t.CellsZ; k >= 0; k--) rim.Add(new V3(t.PointX(0), H(0, k), t.PointZ(k)));
        }
        for (int k = 0; k + 1 < rim.Count; k++)
        {
            V3 a = rim[k], b = rim[k + 1];
            var n = V3.Cross(new V3(0f, 1f, 0f), b - a).Normalised;
            if (n.X * a.X / t.HalfSizeX + n.Z * a.Z / t.HalfSizeZ < 0f) n = n * -1f;
            Quad(new V3(a.X, 0f, a.Z), a, b, new V3(b.X, 0f, b.Z), n, new V3(0.2f, 0.15f, 0.1f), 1f);
        }
        // The water.
        float y = t.WaterLevel;
        if (t.Round)
            for (int k = 0; k < round; k++) Quad(new V3(0f, y, 0f), new V3(rim[k].X, y, rim[k].Z), new V3(rim[k + 1].X, y, rim[k + 1].Z), new V3(0f, y, 0f), new V3(0f, 1f, 0f), One(0f), 2f);
        else
            Quad(new V3(-t.HalfSizeX, y, -t.HalfSizeZ), new V3(-t.HalfSizeX, y, t.HalfSizeZ), new V3(t.HalfSizeX, y, t.HalfSizeZ), new V3(t.HalfSizeX, y, -t.HalfSizeZ), new V3(0f, 1f, 0f), One(0f), 2f);
    }

    private static void Pieces(World w)
    {
        foreach (var p in w.Parts.All)
        {
            var m = p.Kind == PartKind.Vine ? NatureShapes.Vine((int)Math.Round(p.Growth * NatureShapes.VineSteps), 7)
                : NatureShapes.IsNatural(p.Kind) ? NatureShapes.Build(p.Kind, NatureShapes.VariantFor(p.Id)) : MadeShapes.Part(p.Kind);
            Put(m, One(p.Scale), new V3(p.X, w.Parts.BaseHeight(p, w.Terrain), p.Z), Srgb(p.R, p.G, p.B), p.Rotation * (float)Math.PI / 180f);
        }
        foreach (var d in w.Devices.All)
        {
            var m = d.Kind == DeviceKind.Heater ? MadeShapes.Heater() : d.Kind == DeviceKind.Mister ? MadeShapes.Mister() : MadeShapes.Feeder();
            Put(m, One(1f), new V3(d.X, w.Terrain.HeightAt(d.X, d.Z), d.Z), One(0.5f));
        }
    }

    private static void Wall(World w)
    {
        int kind = TankLooks.BackWallKind(w);
        float gx = w.HalfSizeX + 0.03f, gz = w.HalfSizeZ + 0.03f, half = w.Round ? RoundShapes.WallHalf(gx) : gx;
        var m = BackWallShapes.Build(kind, w.Style, half * 2f, TankLooks.GlassHeight(w) - 0.16f, w.BackWallDeep, w.BackWallLiving, 0, null, w.Round);
        if (w.Round) RoundShapes.Bend(m, 0f, gx + 0.02f);
        Put(m, One(1f), new V3(0f, 0f, w.Round ? 0f : gz + 0.02f), Lin(BackWallShapes.BaseColour(kind, w.Style)));
    }

    private static void Furniture(World w)
    {
        const float unit = TableShapes.UnitsPerMetre;
        float gx = w.HalfSizeX + 0.03f, gz = w.HalfSizeZ + 0.03f;
        Put(TableShapes.Build(w.Table, gx, gz, -Floor, w.TableAddOns), One(unit), One(0f), Lin(TableShapes.BaseColour(w.Table, w.TableFinish)));
        TableShapes.TopHalf(gx, gz, out float tx, out float tz);
        foreach (var p in RoomProps.Build(RoomLooks.KindFor(w.Room, w.Economy.Enabled).Value, tx / unit, tz / unit))
            Put(p.Mesh, One(unit), new V3(0f, Floor, 0f), One(1f));
    }

    private static void Glass(World w)
    {
        float gx = w.HalfSizeX + 0.03f, gz = w.HalfSizeZ + 0.03f, top = TankLooks.GlassHeight(w);
        var dark = Srgb(30, 30, 32);
        var rim = new List<V3>();
        if (w.Round) for (int k = 0; k <= 96; k++) { double a = 2 * Math.PI * k / 96; rim.Add(new V3((float)Math.Sin(a) * gx, 0f, (float)Math.Cos(a) * gx)); }
        else rim.AddRange(new[] { new V3(-gx, 0f, -gz), new V3(gx, 0f, -gz), new V3(gx, 0f, gz), new V3(-gx, 0f, gz), new V3(-gx, 0f, -gz) });
        void Rail(V3 a, V3 b, float y0, float y1)
        {
            var o = V3.Cross(new V3(0f, 1f, 0f), b - a).Normalised;
            if (o.X * (a.X + b.X) + o.Z * (a.Z + b.Z) < 0f) o = o * -1f;
            o = o * 0.07f;
            V3 lo = new V3(0f, y0, 0f), hi = new V3(0f, y1, 0f), up = new V3(0f, 1f, 0f);
            Quad(a + o + lo, a + o + hi, b + o + hi, b + o + lo, o.Normalised, dark, 4f);
            Quad(a - o + lo, a - o + hi, b - o + hi, b - o + lo, o.Normalised * -1f, dark, 4f);
            Quad(a - o + hi, a + o + hi, b + o + hi, b - o + hi, up, dark, 4f);
        }
        for (int k = 0; k + 1 < rim.Count; k++)
        {
            Rail(rim[k], rim[k + 1], 0f, 0.38f);
            Rail(rim[k], rim[k + 1], top - 0.16f, top);
            if (w.Round) continue;
            var c = rim[k];
            Rail(c + new V3(-0.07f, 0f, 0f), c + new V3(0.07f, 0f, 0f), 0f, top);
            Rail(c + new V3(0f, 0f, -0.07f), c + new V3(0f, 0f, 0.07f), 0f, top);
        }
        // The panes go last: they are see-through.
        var up1 = new V3(0f, top, 0f);
        for (int k = 0; k + 1 < rim.Count; k++)
            Quad(rim[k], rim[k] + up1, rim[k + 1] + up1, rim[k + 1], V3.Cross(new V3(0f, 1f, 0f), rim[k + 1] - rim[k]).Normalised, One(1f), 3f);
    }

    private static void Frogs(World w)
    {
        var a = w.Agents;
        for (int i = 0; i < a.Count; i++)
        {
            if (!a.IsLandFrog(i)) continue;
            var sp = SpeciesCatalog.FrogOf(a.Species[i]);
            var look = FrogSkin.For(sp, a.Genes[i], a.Id[i], false);
            float size = sp.AdultSize * a.Genes[i].Size, turn = (a.Id[i] * 137) % 360 * (float)Math.PI / 180f;
            float c = (float)Math.Cos(turn), s = (float)Math.Sin(turn);
            var at = new V3(a.PosX[i], a.PosY[i], a.PosZ[i]);
            V3 In(float x, float y, float z) => at + new V3((x * c + z * s) * size, y * size, (-x * s + z * c) * size);
            var back = Lin(new V3(look.Back.R, look.Back.G, look.Back.B));
            var mark = Lin(new V3(look.Mark.R, look.Mark.G, look.Mark.B));
            var toe = Lin(new V3(look.Toe.R, look.Toe.G, look.Toe.B));
            var ball = FrogShapes.Ball();
            var build = FrogBuild.At(FrogBuild.IndexOf(sp.Genus));
            Put(Tipped(FrogSculpt.Body(build, FrogSculpt.Level.Middle)), One(size), In(0f, Rise, 0f), back, turn);
            if (look.Spots + look.Blotches + look.Bars > 0.1f)
                for (int k = 0; k < 5; k++) Put(ball, new V3(0.3f, 0.06f, 0.18f) * size, In((k % 2 * 2 - 1) * 0.1f, Rise + 0.12f + 0.05f * (2 - k), 0.12f - 0.13f * k), mark, turn);
            for (int side = -1; side <= 1; side += 2)
            {
                V3 Mirrored(V3 p) => new V3(p.X * side, p.Y, p.Z);
                var eye = Tip(Mirrored(build.Eye)) + new V3(0f, Rise, 0f);
                var look1 = Tip(Mirrored(build.Gaze)) * (build.EyeR * 0.75f);
                Put(ball, One(2f * build.EyeR * size), In(eye.X, eye.Y, eye.Z), Lin(new V3(look.Iris.R, look.Iris.G, look.Iris.B)));
                Put(ball, One(0.9f * build.EyeR * size), In(eye.X + look1.X, eye.Y + look1.Y, eye.Z + look1.Z), One(0.005f));
                foreach (bool front in new[] { false, true })
                {
                    // Bent the way the game's shader does it, with the sole on the ground.
                    var top = Tip(Mirrored(front ? build.Shoulder : build.Hip)) + new V3(0f, Rise, 0f);
                    float upper = front ? 0.2f : 0.42f;
                    var down = new V3(top.X + (front ? 0.09f : 0.1f) * side, 0.02f, top.Z + (front ? 0.05f : -0.02f));
                    FrogBody.TwoBone(top, down, upper, upper, front ? new V3(0.7f * side, 0f, -0.7f) : new V3(0.75f * side, 0.55f, 0.6f), out var knee, out var ankle);
                    knee = knee - top; ankle = ankle - top;
                    var toes = ankle + new V3((front ? -0.02f : 0.19f) * side, 0f, front ? 0.2f : 0.41f);
                    var upwards = new V3(0.3f * side, 0.9f, -0.3f);
                    var leg = FrogLimbs.Leg(build, front, side, FrogSculpt.Level.Middle);
                    var m = Moved(leg, p => FrogLimbs.Bend(p, knee, ankle, toes, upwards, new V3(0f, 1f, 0f), 1f));
                    Put(m, One(size), In(top.X, top.Y, top.Z), back * 0.95f, turn);
                    if (look.ToeTint > 0.5f) Put(ball, new V3(0.12f, 0.03f, 0.2f) * size, In(top.X + toes.X, 0.03f, top.Z + toes.Z - 0.1f), toe, turn);
                }
            }
        }
    }

    // A sitting frog holds its body up, with its nose raised (see FrogMoves.Sitting).
    private const float Rise = 0.24f, Pitch = 17f * (float)Math.PI / 180f;

    private static V3 Tip(V3 p) =>
        new V3(p.X, p.Y * (float)Math.Cos(Pitch) + p.Z * (float)Math.Sin(Pitch), p.Z * (float)Math.Cos(Pitch) - p.Y * (float)Math.Sin(Pitch));

    private static MeshData Tipped(MeshData m) => Moved(m, Tip);

    /// <summary>A mesh with every corner moved, and its normals worked out again from the way it moved.</summary>
    private static MeshData Moved(MeshData m, Func<V3, V3> move)
    {
        var o = new MeshData { Positions = new V3[m.Positions.Length], Normals = new V3[m.Positions.Length], Triangles = m.Triangles };
        for (int k = 0; k < m.Positions.Length; k++)
        {
            var p = m.Positions[k]; var n = m.Normals[k];
            var across = V3.Cross(Math.Abs(n.Y) < 0.9f ? new V3(0f, 1f, 0f) : new V3(1f, 0f, 0f), n).Normalised;
            var along = V3.Cross(n, across);
            const float e = 0.002f;
            o.Positions[k] = move(p);
            o.Normals[k] = V3.Cross(move(p + across * e) - o.Positions[k], move(p + along * e) - o.Positions[k]).Normalised;
        }
        return o;
    }
}
