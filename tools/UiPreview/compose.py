"""Draws a rough picture of the game's menus in each menu style, without opening Unity.

It uses the real menu pictures (written by SkinDump from Assets/Scripts/Simulation/Looks/UiLooks.cs)
and the game's real fonts, laid out by hand like the tool bar, top bar, a device inspector and the
Settings window. Spacing is close to the game's but not exact. See README.md.

    python3 compose.py <dump folder> <background.png> <out folder>
"""
import json
import os
import sys

from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
FONTS = os.path.join(HERE, "..", "..", "Assets", "Resources", "FrogTerrarium", "Fonts")


def load(dump):
    pics, pals = {}, {}
    with open(os.path.join(dump, "index.jsonl")) as f:
        for line in f:
            d = json.loads(line)
            if "palette" in d:
                pals[d["key"]] = d["palette"]
                continue
            raw = open(os.path.join(dump, d["key"] + "_" + d["name"] + ".rgba"), "rb").read()
            d["img"] = Image.frombytes("RGBA", (d["w"], d["h"]), raw)
            pics[(d["key"], d["name"])] = d
    return pics, pals


def col(c, a=None):
    return tuple(int(round(v * 255)) for v in c[:3]) + (int(round((c[3] if a is None else a) * 255)),)


class Painter:
    def __init__(self, canvas, pics, pal, key):
        self.c, self.pics, self.pal, self.key = canvas, pics, pal, key
        self.body = ImageFont.truetype(os.path.join(FONTS, "Nunito-Medium.ttf"), 13)
        self.body14 = ImageFont.truetype(os.path.join(FONTS, "Nunito-Medium.ttf"), 14)
        self.small = ImageFont.truetype(os.path.join(FONTS, "Nunito-Medium.ttf"), 12)
        self.bold = ImageFont.truetype(os.path.join(FONTS, "Nunito-ExtraBold.ttf"), 15)
        self.round = ImageFont.truetype(os.path.join(FONTS, "Fredoka-SemiBold.ttf"), 18)
        if "hc" in key:
            self.body14 = ImageFont.truetype(os.path.join(FONTS, "Nunito-ExtraBold.ttf"), 14)
            self.body = ImageFont.truetype(os.path.join(FONTS, "Nunito-ExtraBold.ttf"), 13)

    def pic(self, name):
        return self.pics[(self.key, name)]

    def nine(self, name, x, y, w, h, tint=None):
        d = self.pic(name)
        img = d["img"]
        l, r, t, b = d["border"]
        ol, orr, ot, ob = d["out"]
        x, y, w, h = int(x - ol), int(y - ot), int(w + ol + orr), int(h + ot + ob)
        W, H = img.size
        if w < l + r:
            l = r = w // 2
        if h < t + b:
            t = b = h // 2
        xs = [(0, l, 0, l), (l, W - r, l, w - r), (W - r, W, w - r, w)]
        ys = [(0, t, 0, t), (t, H - b, t, h - b), (H - b, H, h - b, h)]
        out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        for sx0, sx1, dx0, dx1 in xs:
            for sy0, sy1, dy0, dy1 in ys:
                if sx1 <= sx0 or sy1 <= sy0 or dx1 <= dx0 or dy1 <= dy0:
                    continue
                part = img.crop((sx0, sy0, sx1, sy1)).resize((dx1 - dx0, dy1 - dy0), Image.BILINEAR)
                out.paste(part, (dx0, dy0))
        if tint is not None:
            r_, g_, b_, a_ = out.split()
            tinted = Image.new("RGBA", out.size, tint[:3] + (255,))
            a_ = a_.point(lambda v: v * tint[3] // 255)
            out = Image.merge("RGBA", tinted.split()[:3] + (a_,))
        self.c.alpha_composite(out, (x, y))

    def text(self, x, y, s, font=None, colour=None, centre_w=None, h=None):
        font = font or self.body
        colour = colour or col(self.pal["text"])
        dr = ImageDraw.Draw(self.c)
        tw = font.getlength(s)
        if centre_w is not None:
            x = x + (centre_w - tw) / 2
        if h is not None:
            asc, desc = font.getmetrics()
            y = y + (h - (asc + desc)) / 2
        dr.text((x, y), s, font=font, fill=colour)
        return tw

    def button(self, x, y, w, label, on=False, hover=False, h=22):
        name = "buttonOn" if on else "button"
        if hover:
            name += "Hover"
        self.nine(name, x, y, w, h)
        c = col(self.pal["onText"]) if on else col(self.pal["text"])
        self.text(x, y - 1, label, self.body, c, centre_w=w, h=h)
        return w

    def toggle(self, x, y, label, on):
        self.c.alpha_composite(self.pic("checkOn" if on else "checkOff")["img"].resize((18, 18)), (int(x), int(y)))
        if on:
            self.c.alpha_composite(self.pic("tick")["img"], (int(x), int(y)))
        self.text(x + 22, y, label, self.body)

    def slider(self, x, y, w, frac):
        self.nine("track", x, y, w, 18)
        k = self.pic("knob")["img"]
        self.c.alpha_composite(k, (int(x + frac * (w - 18)), int(y)))

    def bar(self, x, y, w, frac, fill):
        self.nine("pill", x, y, w, 12, tint=col(self.pal["track"]))
        self.nine("pill", x, y, max(12, w * frac), 12, tint=fill)

    def cross(self, x, y, hover=False):
        self.nine("buttonOnHover" if hover else "button", x, y, 24, 24)
        self.c.alpha_composite(self.pic("cross")["img"], (int(x + 1), int(y + 1)))

    def title(self, x, y, s):
        if self.pal["roundTitles"]:
            self.text(x, y, s, self.round, col(self.pal["title"]))
        else:
            self.text(x, y + 2, s, self.bold, col(self.pal["title"]))


def hud(p, W, H):
    pal = p.pal
    # Top bar (money, speed, menus).
    p.nine("panel", 12, 10, 1080, 36)
    p.text(20, 14, "$2,480", p.round if pal["roundTitles"] else p.bold, col(pal["money"]))
    p.text(110, 20, "Reputation 72   3.4 visitors/min   costs $12/min   14 research pts", p.small, col(pal["muted"]))
    x = 520
    for lab, on in [("||", False), ("1x", True), ("2x", False), ("4x", False)]:
        p.button(x, 16, 34, lab, on)
        x += 40
    x += 8
    p.button(x, 16, 26, "?")
    x += 32
    for lab, w in [("Album", 70), ("Requests (2)", 116), ("Tank build", 104), ("Money", 84)]:
        p.button(x, 16, w, lab, hover=(lab == "Requests (2)"))
        x += w + 6

    # Device inspector (a feeder), top right.
    x0, y0, w = W - 320 - 12, 12, 320
    p.nine("panel", x0, y0, w, 300)
    p.title(x0 + 12, y0 + 8, "Feeder")
    p.cross(x0 + w - 34, y0 + 9, hover=True)
    p.text(x0 + 12, y0 + 40, "Next release in 34 s", p.body14)
    p.text(x0 + 12, y0 + 66, "Supply", p.body14)
    p.bar(x0 + 96, y0 + 70, 140, 0.35, (232, 163, 58, 255))
    p.text(x0 + 244, y0 + 68, "14 / 40", p.small, col(pal["muted"]))
    p.text(x0 + 12, y0 + 96, "Runs on", p.body14)
    bx = x0 + 74
    for lab, on in [("Timer", False), ("Sensor", False), ("Smart", True)]:
        p.button(bx, y0 + 94, 70, lab, on)
        bx += 76
    for i, (lab, val) in enumerate([("Check every", "60 s"), ("Crickets each", "4"), ("Keep per frog", "2.0")]):
        yy = y0 + 126 + i * 28
        p.text(x0 + 12, yy + 2, lab, p.body14)
        p.button(x0 + 114, yy, 28, "-")
        p.text(x0 + 150, yy + 2, val, p.body14)
        p.button(x0 + 218, yy, 28, "+")
    p.text(x0 + 12, y0 + 214, "Refills itself when low ($6 each time).", p.small, col(pal["muted"]))
    p.button(x0 + 12, y0 + 236, w - 24, "Refill to full ($6)")
    p.toggle(x0 + 12, y0 + 272, "On", True)
    p.button(x0 + w - 92, y0 + 268, 80, "Remove")

    # Cursor readout above the tool bar.
    bw, bh = 1400, 96
    bx0, by0 = (W - bw) / 2, H - bh - 8
    p.nine("panel", 12, by0 - 8 - 28 - 8 + 8, 380, 28)
    p.text(20, by0 - 8 - 28 - 8 + 12, "24.0 °C   80% humidity   Moss", p.body14)

    # Tool bar.
    p.nine("panel", bx0, by0, bw, bh)
    x, y = bx0 + 10, by0 + 8

    def tb(label, w, on=False, hover=False, gap=0):
        nonlocal x
        x += gap
        p.button(x, y, w, label, on, hover)
        x += w + 6

    tb("Select", 54)
    tb("Raise", 54, gap=8)
    tb("Lower", 54, on=True)
    tb("Smooth", 58)
    for i, lab in enumerate(["Soil", "Moss", "Sand", "Rock"]):
        tb(lab, 48, gap=8 if i == 0 else 0)
    for i, lab in enumerate(["+ Heater", "+ Mister", "+ Feeder", "+ Controller"]):
        tb(lab, 76 if lab != "+ Controller" else 88, gap=8 if i == 0 else 0, hover=(lab == "+ Mister"))
    tb("+ Frog", 60, gap=8)
    tb("Green tree $25", 110)
    tb("+ 10 Crickets", 96)
    tb("Remove", 62, gap=8)
    tb("Build", 64, gap=8)
    tb("Walk in (F)", 84)
    x, y = bx0 + 10, by0 + 38
    p.text(x, y + 2, "Brush size", p.small, col(pal["muted"]))
    p.slider(x + 66, y + 2, 110, 0.4)
    p.text(x + 184, y + 2, "Strength", p.small, col(pal["muted"]))
    p.slider(x + 242, y + 2, 110, 0.7)
    x += 364
    tb("Undo", 56, gap=10)
    tb("Redo", 56)
    p.text(x + 10, y + 4, "Show", p.small, col(pal["muted"]))
    x += 46
    tb("Ground", 60, on=True)
    tb("Heat", 60)
    tb("Humidity", 66)
    x += 10
    for lab, w in [("Save", 48), ("Load", 48), ("New", 48), ("Files", 48), ("Settings", 64), ("Stats", 48), ("Frogs", 56), ("Health", 60), ("Species", 64), ("Speed test", 80)]:
        tb(lab, w)
    p.text(bx0 + 12, by0 + 68, "Hold left mouse to dig. Dig below the water line to make a pool.", p.small, col(pal["muted"]))


def settings(p, x0, y0, which):
    pal = p.pal
    w, h = 400, 330
    p.nine("panel", x0, y0, w, h)
    p.title(x0 + 12, y0 + 8, "Settings")
    p.cross(x0 + w - 34, y0 + 9)
    y = y0 + 44
    p.text(x0 + 14, y, "Display and accessibility", p.body14)
    y += 24
    p.text(x0 + 14, y, "Menu style", p.small, col(pal["muted"]))
    y += 18
    names = ["Moss glass", "Field journal", "Lab console"]
    bw = (w - 28) / 3
    for i, n in enumerate(names):
        p.button(x0 + 14 + i * bw, y, bw - 2, n, on=(i == which))
    y += 34
    p.text(x0 + 14, y, "Menu and text size", p.body14)
    p.slider(x0 + 160, y, 150, 0.2)
    p.text(x0 + 320, y, "100%", p.body14)
    y += 30
    p.toggle(x0 + 14, y, "Colour-blind friendly colours", False)
    y += 22
    p.text(x0 + 14, y, "Good and bad show as blue and orange instead of green and red.", p.small, col(pal["muted"]))
    y += 24
    p.toggle(x0 + 14, y, "High-contrast menus", "hc" in p.key)
    y += 22
    p.text(x0 + 14, y, "Solid menus with brighter, bolder text.", p.small, col(pal["muted"]))
    y += 24
    p.toggle(x0 + 14, y, "Camera focus blur", True)
    y += 30
    p.text(x0 + 14, y, "Type a name:", p.body14)
    p.nine("field", x0 + 110, y - 3, 200, 24)
    p.text(x0 + 118, y, "Pickles", p.body14)


def main():
    dump, bg_path, out = sys.argv[1], sys.argv[2], sys.argv[3]
    os.makedirs(out, exist_ok=True)
    pics, pals = load(dump)
    bg = Image.open(bg_path).convert("RGBA").resize((1920, 1080))
    for key, name in [("0", "moss-glass"), ("1", "field-journal"), ("2", "lab-console"), ("0hc", "moss-glass-high-contrast")]:
        canvas = bg.copy()
        p = Painter(canvas, pics, pals[key], key)
        hud(p, 1920, 1080)
        settings(p, 760, 330, int(key[0]))
        canvas.convert("RGB").save(os.path.join(out, "part1-" + name + ".png"))


if __name__ == "__main__":
    main()
