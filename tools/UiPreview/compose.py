"""Draws a rough picture of the game's menus in each menu style, without opening Unity.

It uses the real menu pictures (written by SkinDump from Assets/Scripts/Simulation/Looks/UiLooks.cs)
and the game's real fonts, laid out by hand like the tool bar, top bar, a device inspector and the
Settings window. Spacing is close to the game's but not exact. See README.md.

    python3 compose.py <dump folder> <background.png> <out folder>
"""
import colorsys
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
        self.tiny = ImageFont.truetype(os.path.join(FONTS, "Nunito-Medium.ttf"), 11)
        self.caption = ImageFont.truetype(os.path.join(FONTS, "Nunito-ExtraBold.ttf"), 10)
        self.bold14 = ImageFont.truetype(os.path.join(FONTS, "Nunito-ExtraBold.ttf"), 14)
        self.icons = {n: d["img"] for (k, n), d in pics.items() if k == "icon"}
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

    def icon(self, name, x, y, size):
        im = self.icons[name].resize((int(size), int(size)), Image.LANCZOS)
        self.c.alpha_composite(im, (int(x), int(y)))

    def small_button(self, x, y, w, label, icon=None, on=False, hover=False, h=22):
        name = ("buttonOn" if on else "button") + ("Hover" if hover else "")
        self.nine(name, x, y, w, h)
        c = col(self.pal["onText"]) if on else col(self.pal["text"])
        if label:
            if icon:
                self.icon(icon, x + 5, y + 3, 16)
            self.text(x + 24, y - 1, label, self.body, c, h=h)
        elif icon:
            self.icon(icon, x + (w - 16) / 2, y + 3, 16)

    def big_button(self, x, y, w, h, label, icon, on=False, compact=False, hover=False):
        name = ("buttonOn" if on else "button") + ("Hover" if hover else "")
        self.nine(name, x, y, w, h)
        c = col(self.pal["onText"]) if on else col(self.pal["text"])
        if compact:
            self.icon(icon, x + (w - 26) / 2, y + (h - 26) / 2, 26)
            return
        if h < 45:  # folded, wide: words only
            self.text(x, y, label, self.tiny, c, centre_w=w, h=h)
            return
        size = 22 if w > 60 else 28
        self.icon(icon, x + (w - size) / 2, y + 4, size)
        self.text(x, y + h - 17, label, self.tiny, c, centre_w=w)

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


def hud(p, W, H, folded=False):
    pal = p.pal
    muted = col(pal["muted"])
    # Top bar (money, stats, speed, menus).
    tw = min(690, W - 24) if folded else 1100
    th = 66 if folded else 36
    p.nine("panel", 12, 10, tw, th)
    x = 20
    p.icon("Coin", x, 19, 16)
    p.text(x + 20, 14, "$2,480", p.round if pal["roundTitles"] else p.bold, col(pal["money"]))
    x += 118
    for ic, t, wd in [("Star", "72", 56), ("Visitors", "3.4/min", 84), (None, "-$12/min", 84), ("Research", "14", 56)]:
        if ic:
            p.icon(ic, x, 19, 16)
            p.text(x + 20, 18, t, p.body14)
        else:
            p.text(x, 19, t, p.small, muted)
        x += wd + 8
    if folded:
        x, y = 20, 46
    else:
        x, y = 12 + tw - 8 - (4 * 42 + 34 + 92 + 138 + 126 + 106 + 8), 16
    p.small_button(x, y, 34, "", "Pause"); x += 42
    for lab, on in [("1x", True), ("2x", False), ("4x", False)]:
        p.button(x, y, 34, lab, on); x += 42
    x += 8
    p.button(x, y, 26, "?"); x += 34
    for ic, lab, w in [("Album", "Album", 84), ("Requests", "Requests (2)", 130), ("Mastery", "Mastery", 118), ("Coin", "Money", 98)]:
        p.small_button(x, y, w, lab, ic, hover=(lab == "Requests (2)"))
        x += w + 8

    # Tool bar.
    bw, bh = (W - 24, 190) if folded else (1370, 140)
    bx0, by0 = (W - bw) / 2, H - bh - 8
    # Cursor readout above the tool bar.
    p.nine("panel", 12, by0 - 8 - 28, 380, 28)
    p.text(20, by0 - 8 - 28 + 4, "24.0 °C   80% humidity   Moss", p.body14)
    p.nine("panel", bx0, by0, bw, bh)
    groups = [("Pick", [("Select", "Select", False)]),
              ("Shape ground", [("Raise", "Raise", False), ("Lower", "Lower", True), ("Smooth", "Smooth", False), ("Lower", "Dig", False), ("Smooth", "Pack", False)]),
              ("Paint", [("Soil", "Soil", False), ("Moss", "Moss", False), ("Sand", "Sand", False), ("Rock", "Rock", False)]),
              ("Devices", [("Heater", "Heater", False), ("Mister", "Mister", False), ("Feeder", "Feeder", False), ("Controller", "Smart", False)]),
              ("Life", [("Frog", "Frog", False), ("Species", "Green tree $25", False), ("Crickets", "Crickets", False)]),
              ("Tools", [("Remove", "Remove", False), ("Build", "Build", False), ("Walk", "Walk in", False)])]
    x, y = bx0 + 12, by0 + 8
    bwid, bhgt = (40, 38) if folded else (54, 52)
    hover_pos = None
    for gi, (cap, items) in enumerate(groups):
        if folded and gi == 3:
            x, y = bx0 + 12, y + bhgt + 8
        if not folded:
            p.text(x + 3, y, cap.upper(), p.caption, muted)
        yy = y if folded else y + 14
        for ic, lab, on in items:
            w = 92 if ic == "Species" else bwid
            p.big_button(x, yy, w, bhgt, lab, ic, on, compact=folded and ic != "Species", hover=(lab == "Mister"))
            if lab == "Mister":
                hover_pos = (x + w / 2, yy + 10)
            x += w + 8
        x += 10 if not folded else 6
    y = (y + bhgt + 12) if folded else (y + 14 + bhgt + 8)
    x = bx0 + 12
    p.text(x, y + 3, "Brush", p.small, muted); x += 46
    p.slider(x, y + 2, 90, 0.4); x += 98
    p.text(x, y + 3, "Strength", p.small, muted); x += 60
    p.slider(x, y + 2, 90, 0.7); x += 106
    p.small_button(x, y, 34, "", "Undo"); x += 42
    p.small_button(x, y, 34, "", "Redo"); x += 50
    for ic, lab, w, on in [("Ground", "Ground", 74, True), ("Heat", "Heat", 74, False), ("Humidity", "Humidity", 90, False)]:
        p.small_button(x, y, w, lab, ic, on); x += w + 8
    if folded:
        x, y = bx0 + 12, y + 30
    else:
        x += 8
    for ic, lab, w in [("Save", "Save", 66), ("Load", "Load", 66), (None, None, 8), ("Frogs", "Frogs", 74), ("Health", "Health", 78), ("Species", "Species", 86), (None, None, 8), ("Menu", "Menu", 74), ("Quit", "Quit", 66)]:
        if ic is None:
            x += w; continue
        p.small_button(x, y, w, lab, ic, on=(lab == "Menu" and not folded))
        if lab == "Menu":
            menu_at = (x, y)
        x += w + 8
    p.text(bx0 + 12, y + 30, "Click to place a mister. It sprays on a timer and raises humidity.", p.small, muted)
    return hover_pos, (menu_at[0], by0)


def menu_popup(p, mx, bar_top):
    rows = [("NewGame", "New game"), ("Files", "Files"), ("Settings", "Settings (F1)"), ("Album", "Take a photo (K)"), ("Stats", "Stats (F3)"), ("SpeedTest", "Speed test (F8)"), ("Quit", "Quit")]
    ph = 16 + len(rows) * 28
    x0, y0 = mx, bar_top - ph - 8
    p.nine("panel", x0, y0, 190, ph)
    for i, (ic, lab) in enumerate(rows):
        p.small_button(x0 + 8, y0 + 8 + i * 28 + 3, 174, lab, ic, hover=(i == 2))


def tooltip(p, mx, my, title, body):
    tw = 250
    lines, cur = [], ""
    for word in body.split():
        if p.small.getlength((cur + " " + word).strip()) > tw - 20:
            lines.append(cur)
            cur = word
        else:
            cur = (cur + " " + word).strip()
    lines.append(cur)
    th = 14 + 18 + 16 * len(lines)
    x, y = mx + 14, my - th - 12
    p.nine("panel", x, y, tw, th)
    p.text(x + 10, y + 7, title, p.bold14, col(p.pal["text"]))
    for i, l in enumerate(lines):
        p.text(x + 10, y + 7 + 18 + i * 16, l.strip(), p.small, col(p.pal["muted"]))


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


GOOD, WARN, BAD, INFO = (0.5, 0.95, 0.5), (1.0, 0.85, 0.4), (1.0, 0.45, 0.4), (0.75, 0.9, 1.0)


def ink(p, c):
    """Like HudSkin.Ink: on the paper-coloured menus a colour becomes a deeper ink, not a tint."""
    if not p.pal["text"][0] + p.pal["text"][1] + p.pal["text"][2] < 1.5:
        return col(c, 1)
    h, s, v = colorsys.rgb_to_hsv(*c)
    return col(colorsys.hsv_to_rgb(h, max(s, 0.75), min(v, 0.55)), 1)


def stripe(p, x, y, h, c):
    ImageDraw.Draw(p.c).rectangle([x, y, x + 3, y + h], fill=col(c, 1))


def feedback(p, W, H, bar_top):
    """Part 3: notes above the tool bar, money floating off the counter, alert cards with icons."""
    pal = p.pal
    # Notes after actions, newest at the bottom, just above the tool bar.
    notes = [("Done", GOOD, "Placed a mister. It sprays every 2 minutes."),
             ("Info", INFO, "12 pieces, $36. Let go to build."),
             ("Warning", BAD, "Not enough money for a heater: it costs $60 and you have $48.")]
    tw = 520
    y = bar_top - 8
    for i, (ic, c, text) in enumerate(reversed(notes)):
        th = 44
        y -= th
        x = (W - tw) / 2
        p.nine("panel", x, y, tw, th)
        stripe(p, x + 6, y + 8, th - 16, c)
        p.icon(ic, x + 16, y + 7, 30)
        p.text(x + 54, y, text, p.body14, h=th)
        y -= 6
    # Money pops just under the money counter.
    for i, (amt, c, yy) in enumerate([("+$25", GOOD, 50), ("\u2212$60", BAD, 72)]):
        f = p.bold14
        wd = f.getlength(amt) + 16
        p.nine("pill", 30, yy, wd, 22)
        p.text(30, yy - 1, amt, f, ink(p, c), centre_w=wd, h=22)
    # Alert cards: an icon and a coloured edge per alert.
    alerts = [("Critical", BAD, "Pickles is too cold (14 \u00b0C).", "Add a heater near the pond.", "Show"),
              ("Warning", WARN, "The feeder is nearly empty.", "Refill it from its menu.", "Show"),
              ("Info", INFO, "A new hybrid is ready to name.", "", "Name it")]
    aw = 520
    ax = max((W - aw) / 2, 12 + 1100 + 8)  # centred, but beside the top bar (as DrawAlerts)
    ah = 14 + len(alerts) * 44
    p.nine("panel", ax, 10, aw, ah)
    for i, (ic, c, text, fix, btn) in enumerate(alerts):
        ry = 16 + i * 44
        stripe(p, ax + 8, ry + 3, 36, c)
        p.icon(ic, ax + 20, ry + 6, 28)
        p.text(ax + 56, ry + 2, text, p.body14, ink(p, c))
        if fix:
            p.text(ax + 56, ry + 22, fix, p.small, col(pal["muted"]))
        bw = 70 if btn == "Name it" else 52
        p.button(ax + aw - 16 - bw, ry + 8, bw, btn)


CHIP_PLAIN, CHIP_GENE, CHIP_GOOD = (0.96, 0.93, 0.84), (1.0, 0.85, 0.55), (0.72, 0.9, 0.62)
INK = (59, 40, 20, 255)


def chip(p, x, y, text, c):
    f = p.caption if False else ImageFont.truetype(os.path.join(FONTS, "Nunito-ExtraBold.ttf"), 12)
    w = f.getlength(text) + 16
    p.nine("pill", x, y, w, 20, tint=col(c, 1))
    p.text(x, y - 1, text, f, INK, centre_w=w, h=20)
    return w + 4


def need_row(p, x, y, w, icon, label, frac, bad):
    p.icon(icon, x, y, 20)
    p.text(x + 26, y + 1, label, p.body14)
    good = 1 - frac if bad else frac
    fill = (0.9, 0.35, 0.3) if good < 0.35 else (0.95, 0.75, 0.3) if good < 0.65 else (0.4, 0.75, 0.35)
    p.bar(x + 100, y + 5, w - 100 - 50, frac, col(fill, 1))
    p.text(x + w - 42, y + 3, "%d%%" % round(frac * 100), p.small, col(p.pal["muted"]))


def frog_card(p, x0, y0, portrait, name="Pickles"):
    pal = p.pal
    w, h = 340, 462
    p.nine("panel", x0, y0, w, h)
    p.title(x0 + 12, y0 + 8, name)
    p.cross(x0 + w - 34, y0 + 9)
    y = y0 + 42
    p.nine("pill", x0 + 10, y, 92, 92, tint=col(CHIP_PLAIN, 1))
    im = p.pics[("portrait", portrait)]["img"].resize((88, 88), Image.LANCZOS)
    p.c.alpha_composite(im, (x0 + 12, y + 2))
    tx = x0 + 110
    p.text(tx, y + 2, "Green tree frog (Ranoidea caerulea)", p.small, col(pal["muted"]))
    p.text(tx, y + 20, "34 min old", p.small, col(pal["muted"]))
    p.text(tx, y + 40, "Stalking a cricket", p.bold14)
    y += 100
    x = x0 + 10
    for t, c in [("Female", CHIP_PLAIN), ("Adult", CHIP_PLAIN), ("Teeth", CHIP_GENE), ("Claws", CHIP_GENE), ("Territory", CHIP_GOOD)]:
        x += chip(p, x, y, t, c)
    y += 28
    tw = (w - 20) / 3
    for i, t in enumerate(["Needs", "Family", "Mind"]):
        p.button(x0 + 10 + i * tw, y, tw - 2, t, on=(i == 0))
    y += 32
    for icon, label, frac, bad in [("Crickets", "Hunger", 0.62, True), ("Humidity", "Thirst", 0.2, True), ("Sleep", "Tiredness", 0.35, True),
                                   ("Health", "Comfort", 0.82, False), ("Stress", "Stress", 0.12, True), ("Frogs", "Lonely", 0.4, True), ("Play", "Bored", 0.7, True)]:
        need_row(p, x0 + 10, y, w - 20, icon, label, frac, bad)
        y += 24
    y += 4
    p.text(x0 + 10, y, "Here: 24.0 °C, 80% humidity. Likes 20–30 °C, 60–90%.", p.small, col(pal["muted"]))
    y = y0 + h - 40
    p.toggle(x0 + 10, y + 3, "Follow", False)
    p.button(x0 + w - 90, y, 80, "Rehome")


def device_card(p, x0, y0):
    pal = p.pal
    w, h = 320, 262
    p.nine("panel", x0, y0, w, h)
    p.title(x0 + 12, y0 + 8, "Mister 2")
    p.cross(x0 + w - 34, y0 + 9)
    y = y0 + 42
    p.icon("Mister", x0 + 10, y, 40)
    chip(p, x0 + 58, y + 10, "Spraying", CHIP_GOOD)
    y += 48
    p.text(x0 + 10, y, "Mode", p.body14)
    for i, t in enumerate(["Basic", "Sensor", "Smart"]):
        p.button(x0 + 70 + i * 78, y - 2, 74, t, on=(i == 1))
    y += 30
    p.text(x0 + 10, y, "Keep air at", p.body14)
    p.button(x0 + 110, y - 2, 28, "-")
    p.text(x0 + 150, y, "80%", p.body14)
    p.button(x0 + 210, y - 2, 28, "+")
    y = y0 + h - 40
    p.toggle(x0 + 10, y + 3, "On", True)
    p.button(x0 + w - 90, y, 80, "Remove")


BOOK = [("White's tree frog", "Litoria caerulea", 3, "22–30 °C, 45–75%"),
        ("Red-eyed tree frog", "Agalychnis callidryas", 2, "24–28 °C, 70–90%"),
        ("Oriental fire-bellied toad", "Bombina orientalis", 0, "18–24 °C, 55–85%"),
        ("White-lipped tree frog", "Litoria infrafrenata", 1, "24–31 °C, 60–85%"),
        ("Morelet's tree frog", "Agalychnis moreletii", 0, "20–26 °C, 70–92%"),
        ("Yellow-bellied toad", "Bombina variegata", 4, "16–24 °C, 60–90%")]


def book_card(p, x, y, face, title, l1, l2):
    w, h = 262, 76
    p.nine("pill", x, y, w, h, tint=col(CHIP_PLAIN, 1))
    im = p.pics[("portrait", face)]["img"].resize((64, 64), Image.LANCZOS)
    p.c.alpha_composite(im, (int(x + 6), int(y + 6)))
    p.text(x + 76, y + 6, title, ImageFont.truetype(os.path.join(FONTS, "Nunito-ExtraBold.ttf"), 13), INK)
    f = ImageFont.truetype(os.path.join(FONTS, "Nunito-Medium.ttf"), 12)
    for i, l in enumerate([l1] + l2.split("\n")):
        p.text(x + 76, y + 24 + i * 15, l, f, (59, 40, 20, 200))


def species_book(p, x0, y0):
    w, h = 584, 430
    p.nine("panel", x0, y0, w, h)
    p.title(x0 + 12, y0 + 8, "Species book")
    p.cross(x0 + w - 34, y0 + 9)
    y = y0 + 42
    tabs = ["Species", "Hybrids (1)", "Mutations (3/9)", "Yours (1 to name)"]
    tw = (w - 20) / 4
    for i, t in enumerate(tabs):
        p.button(x0 + 10 + i * tw, y, tw - 2, t, on=(i == 0))
    y += 34
    for k, (name, latin, n, likes) in enumerate(BOOK):
        cx = x0 + 10 + (k % 2) * 270
        cy = y + (k // 2) * 84
        book_card(p, cx, cy, str(k), name, latin, "%d in the tank\nLikes %s" % (n, likes))
    p.text(x0 + 10, y + 3 * 84 + 4, "Species in the same genus can make hybrids: White's with White-lipped, red-eyed with Morelet's,", p.small, col(p.pal["muted"]))
    p.text(x0 + 10, y + 3 * 84 + 20, "fire-bellied with yellow-bellied.", p.small, col(p.pal["muted"]))


def mutation_page(p, x0, y0):
    w, h = 584, 330
    p.nine("panel", x0, y0, w, h)
    p.title(x0 + 12, y0 + 8, "Species book")
    p.cross(x0 + w - 34, y0 + 9)
    y = y0 + 42
    tabs = ["Species", "Hybrids (1)", "Mutations (3/9)", "Yours (1 to name)"]
    tw = (w - 20) / 4
    for i, t in enumerate(tabs):
        p.button(x0 + 10 + i * tw, y, tw - 2, t, on=(i == 2))
    y += 34
    cards = [("teeth", "Teeth", "Dominant: one copy shows", "Bites harder: catches prey faster."),
             ("giant", "Giant eyes", "Recessive: needs two copies", "Spots insects from further away."),
             ("albino", "Albino", "Recessive: needs two copies", "No dark colour at all."),
             ("blue", "Blue", "Recessive: needs two copies", "Missing yellow: green turns blue."),
             ("unknown", "???", "Not found yet", "Keep breeding and watch the eggs."),
             ("unknown", "???", "Not found yet", "Keep breeding and watch the eggs.")]
    for k, (face, t, l1, l2) in enumerate(cards):
        book_card(p, x0 + 10 + (k % 2) * 270, y + (k // 2) * 84, face, t, l1, l2)


def settings_tabs(p, x0, y0):
    pal = p.pal
    w, h = 640, 330
    p.nine("panel", x0, y0, w, h)
    p.title(x0 + 12, y0 + 8, "Settings")
    p.cross(x0 + w - 34, y0 + 9)
    y = y0 + 42
    tabs = ["Look", "Camera", "Sound", "Keys", "Help and testing"]
    tw = (w - 24) / 5
    for i, t in enumerate(tabs):
        p.button(x0 + 12 + i * tw, y, tw - 2, t, on=(i == 0))
    y += 38
    p.text(x0 + 14, y, "Menu style", p.small, col(pal["muted"]))
    y += 18
    for i, n in enumerate(["Moss glass", "Field journal", "Lab console"]):
        p.button(x0 + 14 + i * 140, y, 136, n, on=(i == 1))
    y += 34
    p.text(x0 + 14, y, "Menu and text size", p.small, col(pal["muted"]))
    p.slider(x0 + 150, y, 150, 0.2)
    p.text(x0 + 310, y, "100%", p.small, col(pal["muted"]))
    y += 26
    for label, on, note in [("Colour-blind friendly colours", False, "Good and bad show as blue and orange instead of green and red."),
                            ("High-contrast menus", False, "Solid dark menus with brighter, bolder text."),
                            ("Menus slide in", True, "Menus glide into place as they open.")]:
        p.toggle(x0 + 14, y, label, on)
        p.text(x0 + 14, y + 20, note, p.small, col(pal["muted"]))
        y += 44
    p.text(x0 + 14, y0 + h - 30, "Settings are kept on this computer, not in your saves.", p.small, col(pal["muted"]))
    p.button(x0 + w - 232, y0 + h - 34, 220, "Reset look, camera and sound")


def viewfinder(p, W, H):
    """Snap mode: dark edges, corner marks, centre cross, a box round the frog, stars and a caption."""
    dr = ImageDraw.Draw(p.c, "RGBA")
    m = min(W, H) * 0.06
    shade = (0, 0, 0, 72)
    dr.rectangle([0, 0, W, m], fill=shade)
    dr.rectangle([0, H - m, W, H], fill=shade)
    dr.rectangle([0, m, m, H - m], fill=shade)
    dr.rectangle([W - m, m, W, H - m], fill=shade)
    L, t = min(W, H) * 0.07, 3
    white = (255, 255, 255, 230)
    for (cx, cy, sx, sy) in [(m, m, 1, 1), (W - m, m, -1, 1), (m, H - m, 1, -1), (W - m, H - m, -1, -1)]:
        dr.rectangle([min(cx, cx + sx * L), min(cy, cy + sy * t), max(cx, cx + sx * L), max(cy, cy + sy * t)], fill=white)
        dr.rectangle([min(cx, cx + sx * t), min(cy, cy + sy * L), max(cx, cx + sx * t), max(cy, cy + sy * L)], fill=white)
    cx, cy = W / 2, H / 2
    dr.rectangle([cx - 14, cy - 1, cx + 14, cy + 1], fill=white)
    dr.rectangle([cx - 1, cy - 14, cx + 1, cy + 14], fill=white)
    # The frog's box (where the judge found the star of the shot).
    bx, by, bw, bh = cx - 120, cy + 20, 220, 180
    dr.rectangle([bx, by, bx + bw, by + bh], outline=(255, 230, 128, 230), width=2)
    sy0 = H - m - 96
    for k in range(3):
        im = p.icons["Star"].resize((30, 30), Image.LANCZOS)
        if k == 2:
            a = im.split()[3].point(lambda v: v * 0.3)
            im.putalpha(a)
        p.c.alpha_composite(im, (int(cx - 51 + k * 36), int(sy0)))
    f = ImageFont.truetype(os.path.join(FONTS, "Nunito-ExtraBold.ttf"), 16)
    cap = "A white's tree frog in mid-leap"
    tw = f.getlength(cap)
    dr.text((cx - tw / 2 + 1.5, sy0 + 38 + 1.5), cap, font=f, fill=(0, 0, 0, 200))
    dr.text((cx - tw / 2, sy0 + 38), cap, font=f, fill=(255, 255, 255, 255))
    hint = "Click or press K to snap.   Right mouse turns the camera.   Esc to put the camera away."
    tw = p.small.getlength(hint)
    dr.text((cx - tw / 2 + 1, sy0 + 64 + 1), hint, font=p.small, fill=(0, 0, 0, 200))
    dr.text((cx - tw / 2, sy0 + 64), hint, font=p.small, fill=(255, 255, 255, 220))


def journal(p, x0, y0, bg):
    pal = p.pal
    w, h = 900, 640
    p.nine("panel", x0, y0, w, h)
    p.title(x0 + 12, y0 + 8, "Frog album")
    p.button(x0 + w - 180, y0 + 9, 130, "Camera (K)")
    p.cross(x0 + w - 40, y0 + 9)
    y = y0 + 42
    tabs = ["Photos", "Photo journal", "Collection", "Star frogs"]
    tw = (w - 24) / 4
    for i, t in enumerate(tabs):
        p.button(x0 + 12 + i * tw, y, tw - 2, t, on=(i == 1))
    y += 34
    p.text(x0 + 12, y, "Wanted shots", p.body14)
    s = "7 of 25 pages filled.   Wanted shots finished: 2"
    p.text(x0 + w - 12 - p.small.getlength(s), y + 2, s, p.small, col(pal["muted"]))
    y += 20
    p.text(x0 + 12, y, "Get one of these with at least 2 stars for $40 each.", p.small, col(pal["muted"]))
    y += 20
    bold = ImageFont.truetype(os.path.join(FONTS, "Nunito-ExtraBold.ttf"), 13)
    f12 = ImageFont.truetype(os.path.join(FONTS, "Nunito-Medium.ttf"), 12)
    for k, (t, hnt) in enumerate([("Mid-leap", "Snap a frog in the air, mid-hop."), ("Under the lights", "A frog by a lamp after dark."),
                                  ("Red-eyed tree frog", "A good, close shot of a red-eyed tree frog.")]):
        x = x0 + 12 + k * 280
        p.nine("pill", x, y, 272, 54, tint=col(CHIP_PLAIN, 1))
        p.text(x + 8, y + 6, t, bold, INK)
        p.text(x + 8, y + 26, hnt, f12, (59, 40, 20, 200))
    y += 66
    crops = [(300, 200), (700, 350), (900, 500), (500, 420), (1100, 300), (400, 600)]
    def section(title, items, y):
        p.text(x0 + 12, y, title, p.body14)
        y += 22
        for k, (name, stars, crop) in enumerate(items):
            x = x0 + 12 + k * 210
            if crop is None:
                p.nine("pill", x, y, 196, 110, tint=col((0.9, 0.88, 0.82), 1))
                p.text(x, y, "?", ImageFont.truetype(os.path.join(FONTS, "Fredoka-SemiBold.ttf"), 34), (59, 40, 20, 120), centre_w=196, h=110)
            else:
                cx, cy = crops[crop]
                im = bg.crop((cx, cy, cx + 392, cy + 220)).resize((196, 110), Image.LANCZOS)
                p.c.alpha_composite(im, (int(x), int(y)))
                for s in range(3):
                    st = p.icons["Star"].resize((16, 16), Image.LANCZOS)
                    if s >= stars:
                        st.putalpha(st.split()[3].point(lambda v: v * 0.3))
                    p.c.alpha_composite(st, (int(x + 6 + s * 18), int(y + 88)))
            p.text(x, y + 114, name, p.small, col(pal["text"]))
        return y + 140
    y = section("Species", [("White's tree frog", 3, 0), ("Red-eyed tree frog", 0, None), ("Oriental fire-bellied toad", 2, 1), ("White-lipped tree frog", 1, 2)], y)
    y = section("Moments", [("Snack time", 2, 3), ("Mid-leap", 0, None), ("Fast asleep", 3, 4), ("Two's company", 2, 5)], y)


def depth_of_field(scene, depth_png, focus):
    """A rough stand-in for the game's depth of field: blur grows with distance from the focus."""
    import numpy as np
    from PIL import ImageFilter
    d = np.asarray(Image.open(depth_png).convert("RGB")).astype(np.float32)
    dist = (d[..., 0] * 256 + d[..., 1]) / 65535.0 * 400.0
    dist[(d[..., 0] == 255) & (d[..., 1] == 255)] = 400.0
    coc = np.clip(np.abs(dist - focus) / np.maximum(dist, 1.0) * 13.0, 0, 9)
    levels = [scene] + [scene.filter(ImageFilter.GaussianBlur(r)) for r in (2, 4.5, 9)]
    arrs = [np.asarray(l.convert("RGB")).astype(np.float32) for l in levels]
    marks = [0, 2, 4.5, 9]
    out = np.zeros_like(arrs[0])
    for i in range(3):
        lo, hi = marks[i], marks[i + 1]
        t = np.clip((coc - lo) / (hi - lo), 0, 1)[..., None]
        sel = ((coc >= lo) & (coc < hi))[..., None] if i < 2 else (coc >= lo)[..., None]
        out = np.where(sel, arrs[i] * (1 - t) + arrs[i + 1] * t, out)
    return Image.fromarray(out.astype(np.uint8)).convert("RGBA")


def title_screen(p, W, H):
    """The title screen as GameHud.Title.cs lays it out (positions in menu units at 1920x1080)."""
    import math
    from PIL import ImageFilter
    c = p.c
    cream, ink, lime, light, green, deep = (255, 244, 218), (59, 40, 20), (140, 198, 63), (196, 230, 122), (76, 138, 51), (36, 66, 31)
    logo = lambda n: ImageFont.truetype(os.path.join(FONTS, "LilitaOne-Regular.ttf"), n)
    bold = lambda n: ImageFont.truetype(os.path.join(FONTS, "Nunito-ExtraBold.ttf"), n)
    body = lambda n: ImageFont.truetype(os.path.join(FONTS, "Nunito-Medium.ttf"), n)
    # The fade behind the menu.
    scrim = p.pics[("title", "scrim")]["img"].resize((int(W * 0.62), H), Image.BILINEAR)
    c.alpha_composite(scrim, (0, 0))
    # Dust in the light.
    speck = p.pics[("title", "speck")]["img"]
    for k in range(40):
        hx, hy, hs = [((k * 374761393 + b * 668265263) * 2654435761 % 2**32) / 2**32 for b in (1, 2, 3)]
        s = int(3 + 6 * hs * hs)
        x, y = int(W * (0.42 + 0.58 * hx)), int(H * 0.9 * hy)
        sp = speck.resize((max(2, s), max(2, s)))
        a = sp.split()[3].point(lambda v: int(v * (0.12 + 0.3 * hs)))
        tint = Image.new("RGBA", sp.size, (255, 237, 194, 0)); tint.putalpha(a)
        c.alpha_composite(tint, (x, y))
    d = ImageDraw.Draw(c)

    lx = round(W * 0.065)
    y = round(H * 0.1)
    size = 204
    big = logo(size)
    ribbon = (lx - 14, y, 370, 84)
    letters_y = y + 84 - 34
    line_h = size * 1.2
    cap_mid = letters_y + line_h * 0.55
    fr = d.textlength("FR", font=big)
    g = d.textlength("G", font=big)
    clock = size * 0.86
    clock_x, g_x = lx + fr + 2, lx + fr + 2 + clock + 2
    # Where Pillow puts the caps: shift so their middle lands on cap_mid.
    bb = big.getbbox("FRG")
    top = cap_mid - (bb[1] + bb[3]) / 2

    frog = p.pics[("title", "frog")]["img"].resize((132, 132), Image.LANCZOS)
    c.alpha_composite(frog, (int(g_x + g / 2 - 66), int(cap_mid - size * 0.36 - 112)))

    def letters(fill, stroke, sw, dx=0, dy=0, layer=None):
        dd = ImageDraw.Draw(layer or c)
        for txt, px in (("FR", lx), ("G", g_x)):
            dd.text((px + dx, top + dy), txt, font=big, fill=fill, stroke_width=sw, stroke_fill=stroke)

    clk = p.pics[("title", "clock")]["img"]
    def clock_at(grow, dy, colour=None):
        sz = int(clock + grow * 2)
        im = clk.resize((sz, sz), Image.LANCZOS).rotate(2, resample=Image.BICUBIC)
        if colour is not None:
            solid = Image.new("RGBA", im.size, colour + (0,)); solid.putalpha(im.split()[3]); im = solid
        c.alpha_composite(im, (int(clock_x - grow), int(cap_mid - clock / 2 - grow + dy)))
    letters(deep, deep, 11, 0, 11); clock_at(11, 11, deep)
    letters(cream, cream, 10); clock_at(9, 0, cream)
    letters(ink, ink, 5)
    letters(lime, None, 0)
    # Lighter top and darker bottom bands, clipped to the letters.
    mask = Image.new("L", c.size, 0)
    md = ImageDraw.Draw(mask)
    for txt, px in (("FR", lx), ("G", g_x)):
        md.text((px, top), txt, font=big, fill=255)
    for y0, y1, colour in ((cap_mid - size * 0.36, cap_mid - size * 0.12, light), (cap_mid + size * 0.14, cap_mid + size * 0.5, green)):
        band = Image.new("L", c.size, 0)
        ImageDraw.Draw(band).rectangle((0, y0, W, y1), fill=255)
        from PIL import ImageChops
        m = ImageChops.multiply(mask, band)
        layer = Image.new("RGBA", c.size, colour + (0,)); layer.putalpha(m)
        c.alpha_composite(layer)
    clock_at(0, 0)
    # The ribbon, tilted a touch.
    rib = p.pics[("title", "ribbon")]["img"].resize((ribbon[2], ribbon[3]), Image.LANCZOS)
    rd = ImageDraw.Draw(rib)
    rf = logo(42)
    tw = rd.textlength("TIME FOR", font=rf)
    rbb = rf.getbbox("TIME FOR")
    ty = ribbon[3] * 0.84 / 2 + 2 - (rbb[1] + rbb[3]) / 2
    rd.text(((ribbon[2] - tw) / 2, ty + 3), "TIME FOR", font=rf, fill=ink)
    rd.text(((ribbon[2] - tw) / 2, ty), "TIME FOR", font=rf, fill=cream)
    rib = rib.rotate(3, resample=Image.BICUBIC, expand=True)
    c.alpha_composite(rib, (int(ribbon[0] + ribbon[2] / 2 - rib.width / 2), int(ribbon[1] + ribbon[3] / 2 - rib.height / 2)))
    logo_bottom = cap_mid + size * 0.42 + 12

    # The line under the name.
    tag = bold(28)
    d = ImageDraw.Draw(c)
    d.text((lx + 6, logo_bottom + 6 + 3 + 4), "No more tears, only frog now.", font=tag, fill=ink)
    d.text((lx + 6, logo_bottom + 6 + 4), "No more tears, only frog now.", font=tag, fill=cream)

    # The menu.
    item = logo(34)
    sub = bold(16)
    row = max(logo_bottom + 70, H * 0.5)
    for i, (label, s2) in enumerate([("Continue", "Saved 2 hours ago"), ("New game", None), ("Play this tank", None), ("Settings", None), ("Quit", None)]):
        h = 74 if s2 else 58
        focus = i == 0
        x = lx + (14 if focus else 0)
        if focus:
            band = Image.new("RGBA", (400, h - 8), (255, 245, 219, 41))
            c.alpha_composite(band, (lx - 18, int(row + 4)))
            ImageDraw.Draw(c).rectangle((lx - 18, row + 10, lx - 13, row + h - 10), fill=lime)
        d = ImageDraw.Draw(c)
        ibb = item.getbbox(label)
        yy = row + 6 + 23 - (ibb[1] + ibb[3]) / 2
        d.text((x, yy + 3), label, font=item, fill=ink)
        d.text((x, yy), label, font=item, fill=light if focus else cream)
        if s2:
            d.text((x + 2, row + 48), s2, font=sub, fill=cream + (178,))
        row += h

    # Version, bottom left.
    d.text((lx, H - 44), "Time for Frog  ·  version 0.6  ·  early build", font=bold(15), fill=cream + (150,))
    # The frog fact card, bottom right.
    cw, ch = 420, 112
    cx, cy = W - cw - 40, H - ch - 40
    d.rectangle((cx + 6, cy + 6, cx + cw + 6, cy + ch + 6), fill=ink + (216,))
    d.rectangle((cx - 2.5, cy - 2.5, cx + cw + 2.5, cy + ch + 2.5), fill=ink)
    d.rectangle((cx, cy, cx + cw, cy + ch), fill=cream)
    d.rectangle((cx + 16 - 2.5, cy - 16 - 2.5, cx + 140 + 2.5, cy + 14 + 2.5), fill=ink)
    d.rectangle((cx + 16, cy - 16, cx + 140, cy + 14), fill=green)
    tf = logo(17)
    d.text((cx + 16 + (124 - d.textlength("FROG FACT", font=tf)) / 2, cy - 12), "FROG FACT", font=tf, fill=cream)
    c.alpha_composite(p.pics[("title", "frog")]["img"].resize((76, 76), Image.LANCZOS), (cx + 12, cy + 22))
    ff = body(18)
    words, lines, cur = "Glass frogs have see-through bellies. You can watch their hearts beat.".split(), [], ""
    for w_ in words:
        t = (cur + " " + w_).strip()
        if d.textlength(t, font=ff) > cw - 112:
            lines.append(cur); cur = w_
        else:
            cur = t
    lines.append(cur)
    for k, ln in enumerate(lines):
        d.text((cx + 98, cy + 24 + k * 24), ln, font=ff, fill=ink)


def main():
    dump, bg_path, out = sys.argv[1], sys.argv[2], sys.argv[3]
    os.makedirs(out, exist_ok=True)
    pics, pals = load(dump)
    bg = Image.open(bg_path).convert("RGBA").resize((1920, 1080))
    for key, name in [("1", "field-journal"), ("0", "moss-glass"), ("2", "lab-console")]:
        canvas = bg.copy()
        p = Painter(canvas, pics, pals[key], key)
        hover, menu = hud(p, 1920, 1080)
        menu_popup(p, *menu)
        tooltip(p, hover[0], hover[1], "Mister", "Sprays water on a timer and raises the humidity.")
        canvas.convert("RGB").save(os.path.join(out, "toolbar-" + name + ".png"))
    for key, name in [("1", "field-journal"), ("2", "lab-console")]:
        canvas = bg.copy()
        p = Painter(canvas, pics, pals[key], key)
        _, menu = hud(p, 1920, 1080)
        feedback(p, 1920, 1080, menu[1])
        canvas.convert("RGB").save(os.path.join(out, "feedback-" + name + ".png"))
    for key, name in [("1", "field-journal"), ("0", "moss-glass")]:
        canvas = bg.copy()
        p = Painter(canvas, pics, pals[key], key)
        _, menu = hud(p, 1920, 1080)
        frog_card(p, 1920 - 340 - 12, 58, "teeth")
        device_card(p, 1920 - 340 - 12 - 320 - 12, 58)
        canvas.convert("RGB").save(os.path.join(out, "cards-" + name + ".png"))
    for key, name in [("1", "field-journal"), ("2", "lab-console")]:
        canvas = bg.copy()
        p = Painter(canvas, pics, pals[key], key)
        species_book(p, 120, 70)
        mutation_page(p, 120, 530)
        settings_tabs(p, 760, 70)
        canvas.convert("RGB").save(os.path.join(out, "windows-" + name + ".png"))
    canvas = bg.copy()
    p = Painter(canvas, pics, pals["1"], "1")
    viewfinder(p, 1920, 1080)
    canvas.convert("RGB").save(os.path.join(out, "snap-viewfinder.png"))
    canvas = bg.copy()
    p = Painter(canvas, pics, pals["1"], "1")
    journal(p, 510, 140, bg)
    canvas.convert("RGB").save(os.path.join(out, "photo-journal.png"))
    title_bg = os.environ.get("TITLE_BG")
    if title_bg:
        canvas = depth_of_field(Image.open(title_bg).convert("RGBA").resize((1920, 1080)), title_bg.replace(".png", "-depth.png"), float(os.environ.get("TITLE_FOCUS", "41")))
        p = Painter(canvas, pics, pals["1"], "1")
        title_screen(p, 1920, 1080)
        canvas.convert("RGB").save(os.path.join(out, "title-screen.png"))
    # Portrait sheet.
    names = [n for (k, n) in pics if k == "portrait"]
    sheet = Image.new("RGBA", (7 * 136 + 8, ((len(names) + 6) // 7) * 136 + 8), (245, 236, 214, 255))
    for i, n in enumerate(names):
        sheet.alpha_composite(pics[("portrait", n)]["img"], (8 + (i % 7) * 136, 8 + (i // 7) * 136))
    sheet.convert("RGB").save(os.path.join(out, "portraits.png"))
    # A narrow screen (or a big menu size): 1920x1080 at 200% is 960x540 in menu units.
    canvas = bg.resize((960, 540))
    p = Painter(canvas, pics, pals["1"], "1")
    hud(p, 960, 540, folded=True)
    canvas.resize((1920, 1080), Image.LANCZOS).convert("RGB").save(os.path.join(out, "toolbar-field-journal-200.png"))


if __name__ == "__main__":
    main()
