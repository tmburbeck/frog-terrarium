using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using FrogTerrarium.Game;
using FrogTerrarium.Simulation;
using UnityEngine;

// Usage: dotnet run -- <scene.json> <folder>
// Puts frogs in a flat tank the way the scene says, lets the real FrogRenderer draw them, and writes every
// shape (<folder>/meshes.bin) and everything drawn (<folder>/draws.json) for render.js.
public static class Program
{
    /// <summary>Puts a frog in a faction, as its leader (2), an elder (1) or a member (0), to see its stripes.</summary>
    private static void Join(World world, int frog, int role)
    {
        var faction = new Faction { Id = world.Factions.All.Count + 1, Known = true, Hue = 0.08f + 0.3f * role, Leader = role == 2 ? frog : 0 };
        if (role == 1) faction.Elders.Add(frog);
        world.Factions.All.Add(faction);
        world.Factions.FamilyOf[frog] = faction.Id;
    }

    public static void Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        var scene = JsonDocument.Parse(File.ReadAllText(args[0])).RootElement;
        Directory.CreateDirectory(args[1]);
        float Num(JsonElement e, string name, float or) => e.TryGetProperty(name, out var v) ? v.GetSingle() : or;

        var world = new World(1);
        if (scene.TryGetProperty("water", out var water)) world.Terrain.WaterLevel = world.Terrain.HeightAt(0f, 0f) + water.GetSingle();
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var renderer = new FrogRenderer(new Material { name = "Frog" }, new Material { name = "FrogSkin" }, new Material { name = "FrogEye" });
        renderer.Audio = new FrogAudio { Throat = Num(scene, "throat", 0f) };
        ViewCulling.Pixels = Num(scene, "pixels", 1000f);
        var a = world.Agents;
        foreach (var f in scene.GetProperty("frogs").EnumerateArray())
        {
            byte species = (byte)Num(f, "species", 0);
            int i = world.AddFrog(Num(f, "x", 0f), Num(f, "z", 0f), species, Sex.Male);
            a.Stage[i] = LifeStage.Adult;
            a.Growth[i] = 1e6f;
            var g = a.Genes[i];
            g.Size = Num(f, "size", 1f) * (scene.TryGetProperty("same", out _) ? 0.3f / SpeciesCatalog.Frogs[species].AdultSize : 1f); // "same": all as big as each other
            foreach (var m in f.TryGetProperty("mutations", out var ms) ? ms.EnumerateArray().Select(x => x.GetString()) : Enumerable.Empty<string>())
                g.Alleles = Mutations.WithCopies(g.Alleles, Enum.Parse<Mutation>(m), 2);
            a.Genes[i] = g;
            string pose = f.TryGetProperty("pose", out var p) ? p.GetString() : "sit";
            a.Goal[i] = pose == "sleep" ? Goal.Sleep : pose == "eat" ? Goal.Eat : pose == "scared" ? Goal.Hide : Goal.Idle;
            if (pose == "scared") a.Alarm[i] = 60f;
            if (f.TryGetProperty("role", out var role)) Join(world, a.Id[i], role.GetInt32());
            if (pose == "eat") a.Cooldown[i] = SpeciesCatalog.Frogs[species].StrikeCooldown - 0.1f;
            if (f.TryGetProperty("wear", out var wear))
                world.Culture.Dressed[a.Id[i]] = new Outfit { Wear = (Wearable)wear.GetInt32(), R = 190, G = 90, B = 150 };
            // Walk it a moment the way it should face, so that the renderer turns it and hops it.
            float turn = Num(f, "turn", 0f) * Mathf.Deg2Rad, x = a.PosX[i], z = a.PosZ[i];
            a.PosY[i] = a.PrevY[i] = world.Terrain.HeightAt(x, z); a.PrevX[i] = x; a.PrevZ[i] = z;
            a.VelX[i] = 1e-4f * Mathf.Sin(turn); a.VelZ[i] = 1e-4f * Mathf.Cos(turn);
            float hop = Num(f, "hop", 0f);
            if (hop > 0f)
            {
                a.VelX[i] *= 5000f; a.VelZ[i] *= 5000f;
                renderer.Draw(world, 1f, 0f);
                float length = SpeciesCatalog.Frogs[species].AdultSize * g.Size * FrogMoves.HopLength;
                renderer.Draw(world, 1f, hop * length / 0.5f);
            }
        }
        float time = Num(scene, "time", 1.5f);
        // Long enough for a frog to stand up or roll over, when the scene asks for it.
        for (int k = 0; k < (int)Num(scene, "settle", 0f); k++) renderer.Draw(world, time, 0.1f);
        for (int k = 0; k < 3; k++) renderer.Draw(world, time, 0f);
        Graphics.All.Clear();
        renderer.Draw(world, time, 0f);
        Console.WriteLine($"{Graphics.All.Count} things drawn, {Graphics.All.Sum(d => d.Mesh.vertices.Length)} corners (the renderer says {renderer.LastCornerCount}), {clock.ElapsedMilliseconds} ms");

        var meshes = Graphics.All.Select(d => d.Mesh).Distinct().ToList();
        using (var w = new BinaryWriter(File.Create(Path.Combine(args[1], "meshes.bin"))))
        {
            w.Write(meshes.Count);
            foreach (var m in meshes)
            {
                w.Write(m.vertices.Length);
                w.Write(m.triangles.Length);
                int wrong = 0;
                for (int t = 0; t < m.triangles.Length; t += 3)
                {
                    Vector3 p = m.vertices[m.triangles[t]], q = m.vertices[m.triangles[t + 1]], r = m.vertices[m.triangles[t + 2]];
                    if (Vector3.Dot(Vector3.Cross(q - p, r - p), m.normals[m.triangles[t]]) < 0f) wrong++;
                }
                if (wrong > m.triangles.Length / 300) Console.WriteLine($"{m.name}: {wrong} of {m.triangles.Length / 3} triangles face inwards");
                for (int k = 0; k < m.vertices.Length; k++)
                {
                    foreach (var v in new[] { m.vertices[k], m.normals[k] }) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
                    var e = m.Extra != null ? m.Extra[k] : new Vector4(1f, 0f, 0f, 0f);
                    w.Write(e.x); w.Write(e.y); w.Write(e.z); w.Write(e.w);
                }
                foreach (int t in m.triangles) w.Write(t);
            }
        }
        float[] V(Vector4 v) => new[] { v.x, v.y, v.z, v.w };
        File.WriteAllText(Path.Combine(args[1], "draws.json"), JsonSerializer.Serialize(Graphics.All.Select(d => new
        {
            mesh = meshes.IndexOf(d.Mesh),
            material = d.Material,
            at = new[] { d.At.m00, d.At.m10, d.At.m20, 0f, d.At.m01, d.At.m11, d.At.m21, 0f, d.At.m02, d.At.m12, d.At.m22, 0f, d.At.m03, d.At.m13 - world.Terrain.HeightAt(0f, 0f), d.At.m23, 1f },
            numbers = d.Numbers.ToDictionary(n => n.Key, n => V(n.Value)),
        })));
    }
}
