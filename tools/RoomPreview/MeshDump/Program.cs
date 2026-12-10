using System;
using System.IO;
using FrogTerrarium.Simulation;

// Usage: dotnet run -- <output folder>
// Writes backwall-<style>.bin for every style set, for the Standard tank size:
// int vertexCount, int indexCount, then per vertex x y z nx ny nz r g b (floats), then the indices,
// then the panel's base colour (3 floats).
public static class Program
{
    public static void Main(string[] args)
    {
        string dir = args.Length > 0 ? args[0] : ".";
        Directory.CreateDirectory(dir);
        float width = (TankLooks.Sizes[0].HalfX + 0.03f) * 2f;
        for (int style = 0; style < TankLooks.Styles.Length; style++)
        {
            var m = BackWallShapes.Build(style, width, 5.2f - 0.16f);
            using var w = new BinaryWriter(File.Create(Path.Combine(dir, "backwall-" + style + ".bin")));
            w.Write(m.Positions.Length);
            w.Write(m.Triangles.Length);
            for (int k = 0; k < m.Positions.Length; k++)
            {
                w.Write(m.Positions[k].X); w.Write(m.Positions[k].Y); w.Write(m.Positions[k].Z);
                w.Write(m.Normals[k].X); w.Write(m.Normals[k].Y); w.Write(m.Normals[k].Z);
                w.Write(m.Tints[k].X); w.Write(m.Tints[k].Y); w.Write(m.Tints[k].Z);
            }
            foreach (int t in m.Triangles) w.Write(t);
            var c = BackWallShapes.BaseColour(style);
            w.Write(c.X); w.Write(c.Y); w.Write(c.Z);
            Console.WriteLine(TankLooks.Styles[style].Name + ": " + BackWallShapes.Name(style) + ", " + m.Positions.Length + " corners");
        }
    }
}
