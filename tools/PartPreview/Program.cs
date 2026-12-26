using System;
using System.IO;
using System.Linq;
using FrogTerrarium.Simulation;

// Usage: dotnet run -- <folder> <PartKind>...
// Writes <PartKind>.bin for each: int corners, int indices, then per corner position, normal, tint (3 floats
// each), paint (1) and the four surface numbers, then the indices. Prints each shape's size. With no part
// names it lists how many corners every made part has, to spot heavy ones.
public static class Program
{
    public static void Main(string[] args)
    {
        if (args.Length < 2)
        {
            foreach (PartKind kind in Enum.GetValues(typeof(PartKind)))
                if (MadeShapes.IsMade(kind)) Console.WriteLine(MadeShapes.Part(kind).Positions.Length + " " + kind);
            return;
        }
        Directory.CreateDirectory(args[0]);
        foreach (string name in args.Skip(1))
        {
            var kind = Enum.Parse<PartKind>(name);
            var m = MadeShapes.IsMade(kind) ? MadeShapes.Part(kind) : NatureShapes.Build(kind, 0);
            m.Bounds(out var min, out var max);
            Console.WriteLine($"{name}: {m.Positions.Length} corners, {m.TriangleCount} triangles, ({min.X:F2}, {min.Y:F2}, {min.Z:F2}) to ({max.X:F2}, {max.Y:F2}, {max.Z:F2})");
            using var w = new BinaryWriter(File.Create(Path.Combine(args[0], name + ".bin")));
            w.Write(m.Positions.Length);
            w.Write(m.Triangles.Length);
            for (int k = 0; k < m.Positions.Length; k++)
            {
                var t = m.Tints != null ? m.Tints[k] : new V3(1f, 1f, 1f);
                foreach (var v in new[] { m.Positions[k], m.Normals[k], t }) { w.Write(v.X); w.Write(v.Y); w.Write(v.Z); }
                w.Write(m.Paint != null ? m.Paint[k] : 1f);
                for (int j = 0; j < 4; j++) w.Write(m.Extras[k * 4 + j]);
            }
            foreach (int t in m.Triangles) w.Write(t);
        }
    }
}
