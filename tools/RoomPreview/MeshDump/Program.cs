using System;
using System.IO;
using FrogTerrarium.Simulation;

// Usage: dotnet run -- <output folder>
// Writes backwall-<style>.bin for every style set (its own panel), then backwall-kind-<kind>.bin for
// every panel kind (coloured for the classic style), for the Standard tank size:
// int vertexCount, int indexCount, then per vertex x y z nx ny nz r g b (floats), then the indices,
// then the panel's base colour (3 floats).
public static class Program
{
    public static void Main(string[] args)
    {
        string dir = args.Length > 0 ? args[0] : ".";
        Directory.CreateDirectory(dir);
        if (args.Length > 1 && args[1] == "scene") { Scene.Write(dir); return; }
        float width = (TankLooks.Sizes[0].HalfX + 0.03f) * 2f;
        for (int style = 0; style < TankLooks.Styles.Length; style++)
        {
            Dump(dir, "backwall-" + style + ".bin", BackWallShapes.ForStyle(style), style, width);
        }
        for (int kind = 0; kind < BackWallShapes.KindCount; kind++)
            Dump(dir, "backwall-kind-" + kind + ".bin", kind, 0, width);
    }

    private static void Dump(string dir, string file, int kind, int style, float width)
    {
        {
            var m = BackWallShapes.Build(kind, style, width, 5.2f - 0.16f);
            using var w = new BinaryWriter(File.Create(Path.Combine(dir, file)));
            w.Write(m.Positions.Length);
            w.Write(m.Triangles.Length);
            for (int k = 0; k < m.Positions.Length; k++)
            {
                w.Write(m.Positions[k].X); w.Write(m.Positions[k].Y); w.Write(m.Positions[k].Z);
                w.Write(m.Normals[k].X); w.Write(m.Normals[k].Y); w.Write(m.Normals[k].Z);
                w.Write(m.Tints[k].X); w.Write(m.Tints[k].Y); w.Write(m.Tints[k].Z);
            }
            foreach (int t in m.Triangles) w.Write(t);
            var c = BackWallShapes.BaseColour(kind, style);
            w.Write(c.X); w.Write(c.Y); w.Write(c.Z);
            Console.WriteLine(file + ": " + BackWallShapes.Name(kind) + ", " + m.Positions.Length + " corners");
        }
    }
}
