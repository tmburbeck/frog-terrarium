using System;
using System.Globalization;
using System.IO;
using System.Text;
using FrogTerrarium.Simulation;

// Writes every menu picture for each style (and high contrast) as raw RGBA bytes plus a JSON line
// with its size, nine-slice edges and colours, mirroring what Game/HudSkin.cs builds in Unity.
public static class Program
{
    public static void Main(string[] args)
    {
        string dir = args.Length > 0 ? args[0] : "uiprev";
        Directory.CreateDirectory(dir);
        var index = new StringBuilder();
        for (int t = 0; t < UiPalette.Count; t++)
        foreach (bool hc in new[] { false, true })
        {
            var p = UiPalette.For((UiTheme)t, hc);
            string key = t + (hc ? "hc" : "");
            bool lip = p.ButtonLipHeight > 0f;
            Write(dir, index, key, "panel", UiShapes.Box(UiShapes.PanelLook(p)));
            Write(dir, index, key, "button", UiShapes.Box(UiShapes.ButtonLook(p, p.Button, p.ButtonBottom, p.ButtonEdge, lip)));
            Write(dir, index, key, "buttonHover", UiShapes.Box(UiShapes.ButtonLook(p, p.ButtonHover, p.ButtonHover, p.ButtonEdge, lip)));
            Write(dir, index, key, "buttonOn", UiShapes.Box(UiShapes.ButtonLook(p, p.OnTop, p.OnBottom, p.OnEdge, lip)));
            Write(dir, index, key, "buttonOnHover", UiShapes.Box(UiShapes.ButtonLook(p, p.OnHover, p.OnBottom, p.OnEdge, lip)));
            Write(dir, index, key, "field", UiShapes.Box(new BoxLook { Top = p.Field, Bottom = p.Field, Edge = p.FieldEdge, Radius = Math.Max(3f, p.ButtonRadius - 2f), EdgeWidth = 1f }));
            Write(dir, index, key, "checkOff", UiShapes.Box(new BoxLook { Top = p.Field, Bottom = p.Field, Edge = p.FieldEdge, Radius = Math.Max(3f, p.ButtonRadius - 3f), EdgeWidth = 1.2f }));
            Write(dir, index, key, "checkOn", UiShapes.Box(new BoxLook { Top = p.OnTop, Bottom = p.OnBottom, Edge = p.OnEdge, Radius = Math.Max(3f, p.ButtonRadius - 3f), EdgeWidth = 1.2f }));
            Write(dir, index, key, "tick", UiShapes.Tick(18, p.OnText));
            Write(dir, index, key, "track", UiShapes.Track(18, 6f, p.Track, p.FieldEdge.WithAlpha(p.FieldEdge.A * 0.6f)));
            Write(dir, index, key, "knob", UiShapes.Knob(18, p.Knob, p.OnEdge.WithAlpha(0.9f), new Rgba(0f, 0f, 0f, 0.45f)));
            Write(dir, index, key, "cross", UiShapes.Cross(22, p.Text, 2.2f));
            Write(dir, index, key, "scrollTrack", UiShapes.Box(new BoxLook { Top = p.Track, Bottom = p.Track, Radius = 5f }));
            Write(dir, index, key, "scrollThumb", UiShapes.Box(new BoxLook { Top = p.Knob.WithAlpha(0.55f), Bottom = p.Knob.WithAlpha(0.45f), Radius = 4f }));
            Write(dir, index, key, "pill", UiShapes.Box(new BoxLook { Top = new Rgba(1f, 1f, 1f), Bottom = new Rgba(0.86f, 0.86f, 0.86f), Radius = 5f }));
            index.Append("{\"key\":\"").Append(key).Append("\",\"palette\":{")
                 .Append("\"name\":\"").Append(p.Name).Append("\",")
                 .Append(C("text", p.Text)).Append(',').Append(C("muted", p.Muted)).Append(',').Append(C("title", p.Title)).Append(',')
                 .Append(C("money", p.Money)).Append(',').Append(C("onText", p.OnText)).Append(',').Append(C("track", p.Track)).Append(',')
                 .Append(C("separator", p.Separator)).Append(',')
                 .Append("\"roundTitles\":").Append(p.RoundTitles ? "true" : "false").Append(',')
                 .Append("\"lip\":").Append(F(p.ButtonLipHeight)).Append("}}\n");
        }
        foreach (UiIcon icon in Enum.GetValues(typeof(UiIcon)))
            Write(dir, index, "icon", icon.ToString(), UiIcons.Draw(icon, 56));
        // Frog card portraits: every species, then a few mutations, stages and closed eyes.
        for (int k = 0; k < SpeciesCatalog.Frogs.Length; k++)
        {
            var g = new Genome();
            Write(dir, index, "portrait", k.ToString(), FrogPortrait.Draw(FrogSkin.For(SpeciesCatalog.Frogs[k], g, 7 + k, false),
                new PortraitPose { Stage = LifeStage.Adult }, 128));
        }
        var sp0 = SpeciesCatalog.Frogs[0];
        void Extra(string name, int id, LifeStage stage, bool shut, params Mutation[] muts)
        {
            ushort m = 0;
            foreach (var mu in muts) m |= (ushort)(1 << (int)mu);
            var look = stage == LifeStage.Tadpole || stage == LifeStage.Egg ? FrogSkin.Tadpole(id) : FrogSkin.For(sp0, new Genome(), id, false);
            if (Array.IndexOf(muts, Mutation.Albino) >= 0) { look.Back = new Rgb(0.96f, 0.92f, 0.86f); look.Iris = new Rgb(0.95f, 0.35f, 0.4f); }
            if (Array.IndexOf(muts, Mutation.Blue) >= 0) look.Back = new Rgb(0.27f, 0.56f, 0.92f);
            Write(dir, index, "portrait", name, FrogPortrait.Draw(look, new PortraitPose { Stage = stage, EyesShut = shut, Mutations = m }, 128));
        }
        Extra("teeth", 3, LifeStage.Adult, false, Mutation.Teeth, Mutation.Claws);
        Extra("giant", 4, LifeStage.Adult, false, Mutation.GiantEyes, Mutation.LongLegs);
        Extra("albino", 5, LifeStage.Adult, false, Mutation.Albino);
        Extra("blue", 6, LifeStage.Adult, false, Mutation.Blue, Mutation.StubbyLegs);
        Extra("sleep", 7, LifeStage.Adult, true);
        Extra("froglet", 8, LifeStage.Froglet, false);
        Extra("tadpole", 9, LifeStage.Tadpole, false);
        Extra("eggs", 10, LifeStage.Egg, false);
        var grey = new Rgb(0.72f, 0.72f, 0.7f);
        Write(dir, index, "portrait", "unknown", FrogPortrait.Draw(new SkinLook { Back = grey, Mark = grey, Belly = new Rgb(0.82f, 0.82f, 0.8f), Toe = grey, Iris = grey },
            new PortraitPose { Stage = LifeStage.Adult, EyesShut = true }, 128));
        // The title screen's pictures.
        Write(dir, index, "title", "clock", TitleArt.LilyPadClock(256));
        Write(dir, index, "title", "ribbon", TitleArt.Ribbon(400, 88));
        Write(dir, index, "title", "speck", TitleArt.Speck(32));
        Write(dir, index, "title", "scrim", TitleArt.Scrim(256));
        var titleLook = FrogSkin.For(SpeciesCatalog.FrogFor(0, new Genome()), new Genome(), 11, false);
        Write(dir, index, "title", "frog", FrogPortrait.Draw(titleLook, new PortraitPose { Stage = LifeStage.Adult }, 160));
        File.WriteAllText(Path.Combine(dir, "index.jsonl"), index.ToString());
    }

    private static string F(float v) => v.ToString("0.####", CultureInfo.InvariantCulture);
    private static string C(string name, Rgba c) => "\"" + name + "\":[" + F(c.R) + "," + F(c.G) + "," + F(c.B) + "," + F(c.A) + "]";

    private static void Write(string dir, StringBuilder index, string key, string name, UiImage img)
    {
        var bytes = new byte[img.Width * img.Height * 4];
        for (int i = 0; i < bytes.Length; i++) bytes[i] = (byte)Math.Round(Math.Clamp(img.Pixels[i], 0f, 1f) * 255f);
        File.WriteAllBytes(Path.Combine(dir, key + "_" + name + ".rgba"), bytes);
        index.Append("{\"key\":\"").Append(key).Append("\",\"name\":\"").Append(name).Append("\",\"w\":").Append(img.Width).Append(",\"h\":").Append(img.Height)
             .Append(",\"border\":[").Append(img.Left).Append(',').Append(img.Right).Append(',').Append(img.Top).Append(',').Append(img.Bottom).Append(']')
             .Append(",\"out\":[").Append(img.OutLeft).Append(',').Append(img.OutRight).Append(',').Append(img.OutTop).Append(',').Append(img.OutBottom).Append("]}\n");
    }
}
