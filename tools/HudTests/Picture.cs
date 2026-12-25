using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Text;
using UnityEngine;

namespace FrogTerrarium.HudTests
{
    /// <summary>Writes the last frame's menus as a web page, to look at them without Unity (see README.md).</summary>
    public static class Picture
    {
        private static string N(float v) => v.ToString("0.##", CultureInfo.InvariantCulture);
        private static string Css(Color c) => "rgba(" + N(c.r * 255f) + "," + N(c.g * 255f) + "," + N(c.b * 255f) + "," + N(c.a) + ")";

        public static void Save(string path)
        {
            var urls = new Dictionary<(Texture2D, Color32), string>();
            string Url(Texture2D t, Color tint)
            {
                var key = (t, (Color32)tint);
                return urls.TryGetValue(key, out var u) ? u : urls[key] = "data:image/png;base64," + Convert.ToBase64String(Png(t, tint));
            }
            var fonts = new Dictionary<string, string>();
            var sb = new StringBuilder();
            foreach (var i in GuiLog.Items)
            {
                if (i.Clip.width <= 0f || i.Clip.height <= 0f) continue;
                var r = new Rect(i.Rect.x - i.Clip.x, i.Rect.y - i.Clip.y, i.Rect.width, i.Rect.height);
                sb.Append("<div class=c style='left:" + N(i.Clip.x) + "px;top:" + N(i.Clip.y) + "px;width:" + N(i.Clip.width) + "px;height:" + N(i.Clip.height) + "px'>");
                void Box(Rect b, string more, string inside = "") => sb.Append("<div style='left:" + N(b.x) + "px;top:" + N(b.y) + "px;width:" + N(b.width) + "px;height:" + N(b.height) + "px;" + more + "'>" + inside + "</div>");
                string fit = i.Fit == ScaleMode.ScaleToFit ? "contain" : i.Fit == ScaleMode.ScaleAndCrop ? "cover" : "100% 100%";
                if (i.Kind == "picture") Box(r, "background:url(" + Url((Texture2D)i.Image, i.Tint) + ") center/" + fit + " no-repeat");
                else
                {
                    var s = i.Style;
                    float dim = i.Enabled ? 1f : 0.5f;
                    if (i.Back != null)
                    {
                        var o = s.border;
                        Box(s.overflow.Add(r), "opacity:" + N(dim) + ";border-style:solid;border-color:transparent;border-width:" + o.top + "px " + o.right + "px " + o.bottom + "px " + o.left + "px;border-image:url(" + Url(i.Back, i.BackTint) + ") "
                            + o.top + " " + o.right + " " + o.bottom + " " + o.left + " fill / " + o.top + "px " + o.right + "px " + o.bottom + "px " + o.left + "px stretch");
                    }
                    var p = s.padding.Remove(r);
                    if (i.Image != null) Box(p, "background:url(" + Url((Texture2D)i.Image, i.Tint) + ") center/contain no-repeat");
                    if (i.Text.Length > 0 && s.imagePosition != ImagePosition.ImageOnly)
                    {
                        string font = s.FontUsed?.name ?? "sans-serif";
                        if (s.FontUsed != null) fonts[font] = s.FontUsed.File;
                        int a = (int)s.alignment;
                        var lines = s.Lines(s.Plain(i.Text), p.width);
                        float high = lines.Count * s.lineHeight, top = p.y + s.contentOffset.y + (a / 3 == 0 ? 0f : a / 3 == 1 ? (p.height - high) * 0.5f : p.height - high);
                        if (a / 3 == 1 && s.clipping == TextClipping.Clip) top = Mathf.Max(top, p.y - (high > p.height ? (high - p.height) * 0.5f : 0f));
                        string clip = s.clipping == TextClipping.Clip ? "clip-path:inset(" + N(r.y - top) + "px " + N(-p.width) + "px " + N(-(r.yMax - top - high)) + "px " + N(-p.width) + "px);" : "";
                        Box(new Rect(p.x + s.contentOffset.x, top, p.width, high), "opacity:" + N(dim) + ";white-space:pre;" + clip + "font:" + s.SizeUsed + "px/" + N(s.lineHeight) + "px " + font + ";color:" + Css(i.Ink)
                            + ";display:flex;flex-direction:column;align-items:" + (a % 3 == 0 ? "flex-start" : a % 3 == 1 ? "center" : "flex-end"), "<span>" + string.Join("</span><span>", lines.ConvertAll(WebUtility.HtmlEncode)) + "</span>");
                    }
                }
                sb.Append("</div>\n");
            }
            var css = new StringBuilder("body{margin:0;background:#6b7a5a;zoom:" + N(GameTable.Scale) + "}div{position:absolute;box-sizing:border-box}.c{overflow:hidden}span{display:block;min-height:1em}");
            foreach (var f in fonts) css.Append("@font-face{font-family:" + f.Key + ";src:url(data:font/ttf;base64," + Convert.ToBase64String(File.ReadAllBytes(f.Value)) + ")}");
            File.WriteAllText(path, "<!doctype html><meta charset=utf-8><style>" + css + "</style>" + sb);
        }

        private static byte[] Png(Texture2D t, Color tint)
        {
            var raw = new MemoryStream();
            using (var z = new ZLibStream(raw, CompressionLevel.Fastest, true))
                for (int y = t.height - 1; y >= 0; y--)
                {
                    z.WriteByte(0);
                    for (int x = 0; x < t.width; x++)
                    {
                        Color32 c = (Color)t.Pixels[y * t.width + x] * tint;
                        z.Write(new[] { c.r, c.g, c.b, c.a });
                    }
                }
            var o = new MemoryStream();
            o.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
            void Chunk(string kind, byte[] data)
            {
                var b = new byte[data.Length + 4];
                Encoding.ASCII.GetBytes(kind).CopyTo(b, 0); data.CopyTo(b, 4);
                o.Write(Big(data.Length)); o.Write(b);
                uint crc = 0xFFFFFFFF;
                foreach (byte v in b) { crc ^= v; for (int k = 0; k < 8; k++) crc = (crc & 1) != 0 ? crc >> 1 ^ 0xEDB88320 : crc >> 1; }
                o.Write(Big((int)~crc));
            }
            var head = new MemoryStream();
            head.Write(Big(t.width)); head.Write(Big(t.height)); head.Write(new byte[] { 8, 6, 0, 0, 0 });
            Chunk("IHDR", head.ToArray()); Chunk("IDAT", raw.ToArray()); Chunk("IEND", new byte[0]);
            return o.ToArray();
        }
        private static byte[] Big(int v) => new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v };
    }
}
