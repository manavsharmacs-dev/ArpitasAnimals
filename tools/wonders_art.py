"""Paints the little wonders (src/App/Art/wonders/<name>.png, 2 points a pixel, frames side by side; their sizes are in wonders_sizes.json), in
the order wonders_sizes.json gives), Zorro and Bruno pulling the sled, the snowball and the marshmallow.   python3 tools/wonders_art.py"""
import json, math
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw
import sys; sys.path.insert(0, str(Path(__file__).resolve().parent))
from place_art import mix, hsh
WIN = Path(__file__).resolve().parent.parent / "src/App/Art"; OUT = WIN / "wonders"; INK = (58, 36, 34); made = {}
def c(h, a=255): return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)
def new(w, h): im = Image.new("RGBA", (w, h)); return im, ImageDraw.Draw(im)
def outline(im, col=INK):
    a = np.array(im); on = a[..., 3] > 120; pad = np.pad(on, 1); grow = np.zeros_like(pad)
    for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)): grow |= np.roll(np.roll(pad, dy, 0), dx, 1)
    grow = grow[1:-1, 1:-1]
    a[grow & ~on] = (*col, 255); return Image.fromarray(a, "RGBA")
def shade(im, k=.22):
    """Light from the top left, dithered a little."""
    a = np.array(im).astype(float); h, w = a.shape[:2]; ys, xs = np.mgrid[:h, :w]; on = a[..., 3] > 0; t = xs / w * .6 + ys / h * .4 + ((xs + ys) % 2 - .5) * .12
    for n, (lo, hi, col, s) in enumerate(((-1, .3, 255, k * .8), (.66, 2, 20, k))): m = on & (t > lo) & (t <= hi); a[m, :3] = a[m, :3] * (1 - s) + col * s
    return Image.fromarray(a.astype("uint8"), "RGBA")
def save(name, frames): w, h = frames[0].size; s = Image.new("RGBA", (w * len(frames), h)); [s.paste(f, (i * w, 0)) for i, f in enumerate(frames)]; s.save(OUT / f"{name}.png"); made[name] = [w, h, len(frames)]
def glow(im, x, y, r, col, a):
    g = np.array(im).astype(float); ys, xs = np.mgrid[:im.height, :im.width]; d = np.hypot(xs - x, (ys - y)) / r; q = np.round(np.clip(1 - d, 0, 1) * 5) / 5 * a; under = g[..., 3] < 10
    for i in range(3): g[..., i][under & (q > 0)] = col[i]
    g[..., 3][under] = q[under] * 255; return Image.fromarray(g.astype("uint8"), "RGBA")

def bottle():
    out = []
    for f in range(2):
        im, d = new(18, 14); d.ellipse((2, 4, 11, 10), fill=c("9fe0d2")); d.rectangle((10, 6, 14, 8), fill=c("9fe0d2")); d.rectangle((14, 6, 15, 8), fill=c("b07a44")); d.rectangle((4, 6, 9, 8), fill=c("fff4d6")); d.point([(5, 7), (7, 7)], fill=c("c8a070")); d.line((4, 5, 8, 5), fill=c("e8fffa")); out.append(outline(im).rotate(12 if f else -4, 0))
    save("bottle", out)
def fire():
    out = []
    for f in range(4):
        im, d = new(30, 34); [d.line((x0, 31, x1, 25), fill=c("8a5a38"), width=3) for x0, x1 in ((7, 20), (22, 9))]; d.line((6, 29, 23, 29), fill=c("6e4428"), width=3)
        [d.ellipse((x, 28 + (x % 3 == 0), x + 5, 32), fill=c("a8a4a0")) for x in (3, 8, 13, 18, 23)]; im = shade(outline(im)); d = ImageDraw.Draw(im)
        if f:
            for hw, tall, col in ((8, 23, "f0602c"), (6, 18, "ff9c34"), (4, 12, "ffd65a"), (2, 6, "fff6c8")):
                for y in range(tall):
                    k = y / tall; w = hw * (1 - k) ** .8 * (1 + .15 * math.sin(y * .8 + f * 2.1)); o = math.sin(y * .35 + f * 2.1) * 2 * k
                    for x in range(round(14.5 + o - w), round(14.5 + o + w) + 1): d.point((x, 27 - y), fill=c(col))
            im = glow(im, 14.5, 18, 17, (255, 170, 70), .30)
        out.append(im)
    save("fire", out)
def castle():
    s, s2 = "ecca86", "cfa35e"; out = []
    for f in range(5):
        im, d = new(40, 34)
        if f == 0: d.polygon([(8, 20), (19, 20), (17, 32), (10, 32)], fill=c("e8506a")); d.ellipse((8, 18, 19, 22), fill=c(s)); d.line((25, 18, 25, 28), fill=c("5a9ae0"), width=2); d.rectangle((23, 27, 28, 32), fill=c("7ab8f4")); d.arc((8, 12, 19, 26), 180, 360, fill=c("fff4e8"))
        if f == 1: d.ellipse((6, 22, 34, 44), fill=c(s))
        if f in (2, 3):
            d.rectangle((6, 22, 33, 32), fill=c(s)); [d.rectangle((x, 15 if f == 3 else 19, x + 7, 32), fill=c(s)) for x in (4, 28)]; d.rectangle((15, 9 if f == 3 else 17, 24, 32), fill=c(s))
            for x0, x1, y in ((4, 11, 14 if f == 3 else 18), (28, 35, 14 if f == 3 else 18), (15, 24, 8 if f == 3 else 16)): [d.rectangle((x, y - 1, x + 1, y), fill=c(s)) for x in range(x0, x1, 3)]
            d.rectangle((18, 25, 21, 32), fill=c("8a5a38")); [d.rectangle((x, 20, x + 1, 22), fill=c("8a5a38")) for x in (7, 31)]; [d.point((hsh(i, 5) * 28 + 6, 23 + hsh(i, 6) * 8), fill=c(s2)) for i in range(16)]
            if f == 3: d.line((19, 0, 19, 8), fill=c("8a5a38")); d.polygon([(20, 0), (27, 2), (20, 5)], fill=c("e8506a")); d.rectangle((18, 14, 21, 17), fill=c("8a5a38")); [d.point(q, fill=c("ffb8cc")) for q in ((12, 28), (13, 28), (26, 29), (27, 29))]
        if f == 4: d.ellipse((2, 27, 22, 42), fill=c(s)); d.ellipse((16, 25, 38, 42), fill=c(s2)); d.line((12, 24, 20, 28), fill=c("8a5a38")); d.polygon([(8, 22), (13, 24), (8, 27)], fill=c("e8506a"))
        out.append(shade(outline(im)))
    save("castle", out)
def garden():
    out = []; cols = ["ff7a9c", "ffd34a", "ffffff", "b88cf0", "ff9a4a"]
    for f in range(7):
        im, d = new(60, 32); d.rounded_rectangle((2, 24, 57, 30), 2, fill=c("7a5034")); d.rectangle((2, 28, 57, 30), fill=c("b88456")); [d.line((x, 28, x, 30), fill=c("8a5c3a")) for x in range(8, 57, 8)]; [d.point((4 + hsh(i, 8) * 50, 25 + hsh(i, 9) * 2), fill=c("5a3824")) for i in range(14)]
        for i in range(8):
            x = 7 + i * 6.6; tall = [0, 3, 6, 10, 13, 15, 16][f] * (.8 + hsh(i, 10) * .3)
            if f: d.line((x, 24, x, 24 - tall), fill=c("4a9a4c")); [d.line((x, 24 - q, x + s * 3, 22 - q), fill=c("6abc5a")) for q, s in ((2, 1), (6, -1), (9, 1)) if q < tall - 1]
            if f == 3 or f == 4 and i % 2: d.rectangle((x - 1, 22 - tall, x + 1, 24 - tall), fill=c("8ad068"))
            if f >= 5 or f == 4 and i % 2 == 0:
                y = 23 - tall; col = c(cols[i % 5]); [d.rectangle((x + a, y + b, x + a + 1, y + b + 1), fill=col) for a, b in ((-3, 0), (2, 0), (0, -3), (0, 2), (-2, -2), (1, -2), (-2, 1), (1, 1))]; d.rectangle((x - 1, y - 1, x + 1, y + 1), fill=c("ffe27a" if i % 5 != 1 else "c07038"))
        im = outline(im)
        if f == 6: d = ImageDraw.Draw(im); [(d.polygon([(x, y), (x - 3, y - 3), (x - 3, y + 1)], fill=c("7ad0f0")), d.polygon([(x, y), (x + 3, y - 3), (x + 3, y + 1)], fill=c("7ad0f0")), d.point((x, y), fill=INK + (255,))) for x, y in ((18, 3), (44, 2))]
        out.append(im)
    save("garden", out)
def can(): im, d = new(20, 16); d.rectangle((6, 5, 14, 13), fill=c("6ab0e8")); d.line((6, 11, 1, 5), fill=c("6ab0e8"), width=2); d.rectangle((0, 3, 2, 5), fill=c("a8d4f4")); d.arc((10, 3, 18, 12), 270, 90, fill=c("4a88c0"), width=1); d.arc((7, 1, 13, 9), 180, 360, fill=c("4a88c0")); save("can", [shade(outline(im)), shade(outline(im)).rotate(28, 0)])
def record():
    out = []
    for f in range(3):
        im, d = new(34, 38); d.rectangle((5, 27, 28, 36), fill=c("a05c34")); d.rectangle((7, 30, 26, 34), fill=c("c07a48")); d.ellipse((6, 23, 27, 29), fill=c("2e2a38")); d.ellipse((14, 25, 19, 27), fill=c("e8506a")); d.point([(9 + f * 6, 24 + (f == 1)), (24 - f * 6, 27)], fill=c("8a84a0"))
        d.line((22, 26, 24, 18), fill=c("d8a83c"), width=2); d.polygon([(24, 19), (22, 14), (8, 2), (28, 0), (32, 12), (26, 19)], fill=c("f0c24c")); d.ellipse((6, 0, 29, 10), fill=c("ffe08a")); d.ellipse((11, 2, 25, 8), fill=c("a8722c")); im = shade(outline(im), .16)
        if f: d = ImageDraw.Draw(im); y = 4 - f; d.rectangle((2, y + 6, 3, y + 7), fill=c("8a5fc0")); d.line((4, y + 1, 4, y + 7), fill=c("8a5fc0")); d.point((5, y + 2), fill=c("8a5fc0"))
        out.append(im)
    save("record", out)
def star():
    out = []
    for f in range(2):
        im, d = new(56, 26)
        for x in range(40):
            k = x / 40; hw = 2.6 * k
            for y in range(26):
                q = abs(y - (6 + x * .3)); 
                if q <= hw: im.putpixel((x, y), (255, 246, 190, int(210 * k * (1 - q / (hw + 1)))))
        cx, cy = 43, 18
        for a, r, col in ((0, 7, "ffe27a"), (45, 4 + f, "fff6c8")):
            for s in range(4):
                t = math.radians(a + s * 90)
                for q in range(r): d.point((cx + math.cos(t) * q, cy + math.sin(t) * q), fill=c(col))
        d.rectangle((cx - 2, cy - 2, cx + 2, cy + 2), fill=c("fffbe0")); out.append(im)
    save("star", out)
def balloon():
    W, H = 104, 186; im, d = new(W, H); cx = 52; cols = [(232, 80, 106), (255, 214, 92), (95, 190, 240), (255, 250, 240)]; top = 92
    for y in range(top):
        t = y / (top - 1); hw = 46 * (math.sqrt(max(0, 1 - ((.42 - t) / .42) ** 2)) if t < .42 else 1 - ((t - .42) / .58) ** 1.9 * .76)
        for x in range(round(cx - hw), round(cx + hw) + 1):
            u = (x - cx) / max(1, hw); g = int((math.asin(max(-1, min(1, u))) / math.pi + .5) * 8 * .999); col = cols[g % 4]
            if y in range(36, 42): col = (255, 250, 240) if (x + y) % 6 < 3 else (232, 80, 106)
            col = mix(col, (255, 255, 255), .25) if -.8 < u < -.5 else mix(col, (60, 20, 60), .25) if u > .6 else col; d.point((x, y), fill=(*col, 255))
    for a, b in ((-10, -21), (9, 20)): d.line((cx + a, top, cx + b, 154), fill=c("8a6a48"), width=2)
    d.rectangle((cx - 24, 154, cx + 23, 183), fill=c("b07a44")); d.rectangle((cx - 26, 152, cx + 25, 155), fill=c("d8a468")); [d.line((cx - 24, y, cx + 23, y), fill=c("8e5c30")) for y in range(159, 183, 5)]; [d.line((x, 156, x, 183), fill=c("8e5c30")) for x in range(cx - 20, cx + 24, 6)]
    im = outline(im); save("balloon", [im]); far = im.resize((26, 46), Image.BOX); a = np.array(far); a[..., 3] = np.where(a[..., 3] > 110, 255, 0); save("balloon_far", [Image.fromarray(a, "RGBA")])
def rainbow():
    im, d = new(280, 142); a = np.zeros((142, 280, 4), "uint8"); ys, xs = np.mgrid[:142, :280]; r = np.hypot(xs - 140, ys - 141)
    for i, h in enumerate(("e8566a", "f49a4c", "f8dc62", "74c876", "5aa8ec", "7a7ae0", "b07ad8")): m = (r <= 138 - i * 5) & (r > 133 - i * 5); a[m] = (*c(h)[:3], 118)
    fade = np.clip((142 - ys) / 60, 0, 1); a[..., 3] = (a[..., 3] * np.round(fade * 6) / 6).astype("uint8"); save("rainbow", [Image.fromarray(a, "RGBA")])
def puddle():
    out = []
    for f in range(2): im, d = new(34, 9); d.ellipse((1, 1, 32, 7), fill=c("6eb4dc")); d.ellipse((4, 2, 28, 6), fill=c("96d2f0")); d.line((9 + f * 5, 3, 15 + f * 5, 3), fill=c("e8faff")); out.append(outline(im, (74, 126, 160)))
    save("puddle", out)
def lantern():
    out = []
    for f in range(2): im, d = new(26, 28); d.rounded_rectangle((8, 7, 17, 18), 2, fill=c("ffd68a" if f else "ffc870")); d.rectangle((8, 7, 17, 8), fill=c("e8506a")); d.rectangle((6, 19, 19, 20), fill=c("a86a3c")); d.line((12, 9, 12, 17), fill=c("e89a4c")); d.rectangle((11, 12, 14, 16), fill=c("fff6d0")); out.append(glow(outline(im), 12.5, 13, 13 + f, (255, 190, 96), .42))
    save("lantern", out)
def bridge():
    y = lambda x: 40 - 18 * math.sin((x - 14) / 112 * math.pi)
    def rail(d):
        for x in range(14, 127): d.line((x, y(x) - 11, x, y(x) - 10), fill=c("e04a34")); d.line((x, y(x) - 6, x, y(x) - 6), fill=c("c8402c"))
        for x in (15, 32, 51, 70, 89, 108, 125): d.rectangle((x - 1, y(x) - 13, x + 1, y(x)), fill=c("c8402c")); d.rectangle((x - 1, y(x) - 15, x + 1, y(x) - 14), fill=c("3a3a48"))
    im, d = new(140, 60); d.ellipse((20, 44, 120, 58), fill=c("5ab4a0")); d.ellipse((24, 46, 114, 56), fill=c("7ed0bc")); [(d.ellipse((x, z, x + 7, z + 2), fill=c(k)), d.point((x - 1, z), fill=c(k))) for x, z, k in ((46, 51, "f4793c"), (66, 53, "ffffff"), (84, 50, "f4793c"))]; [d.ellipse((x, 49, x + 6, 51), fill=c("4a9a4c")) for x in (34, 100)]
    im = outline(im, (120, 116, 112)); d = ImageDraw.Draw(im); up, e = new(140, 60)
    for x in (24, 46, 70, 94, 116): e.rectangle((x - 1, y(x) + 5, x + 1, 52), fill=c("9a2c24"))
    for x in range(14, 127): t = y(x); e.line((x, t - 3, x, t), fill=c("e0a068")); e.line((x, t, x, t + 5), fill=c("c8402c")); e.point((x, t + 1), fill=c("8a4a30"))
    for x in range(14, 127, 5): e.line((x, y(x) - 3, x, y(x)), fill=c("a86a40"))
    im.alpha_composite(outline(up)); save("bridge", [im]); im, d = new(140, 60); rail(d); save("bridge_rail", [outline(im)])
def snowman():
    w, b = "fafdff", "d2e4f6"; out = []
    def ball(d, x, y, r): d.ellipse((x - r, y - r, x + r, y + r), fill=c(b)); d.ellipse((x - r, y - r, x + r - 2, y + r - 3), fill=c(w))
    for f in range(5):
        im, d = new(40, 50)
        if f == 0: d.ellipse((6, 36, 34, 60), fill=c(b)); d.ellipse((7, 36, 30, 58), fill=c(w)); [ball(d, x, 46, 3) for x in (6, 34)]; d.rectangle((0, 48, 39, 49), fill=(0, 0, 0, 0))
        if f >= 1: ball(d, 20, 38, 10 if f > 1 else 8)
        if f >= 2: ball(d, 20, 24, 8)
        if f >= 3: ball(d, 20, 12, 6)
        im = outline(im, (120, 146, 184)); d = ImageDraw.Draw(im)
        if f == 4:
            d.rectangle((14, 5, 26, 6), fill=c("2e2a38")); d.rectangle((16, 0, 24, 5), fill=c("2e2a38")); d.rectangle((16, 4, 24, 4), fill=c("e8506a")); [d.rectangle((x, 10, x + 1, 11), fill=INK + (255,)) for x in (17, 22)]; d.polygon([(20, 12), (28, 14), (20, 14)], fill=c("ff9434")); d.rectangle((14, 17, 26, 19), fill=c("e8506a")); d.rectangle((24, 19, 26, 25), fill=c("c83a56")); [d.point((20, y), fill=INK + (255,)) for y in (23, 27)]; [d.line(q, fill=c("7a5034")) for q in ((12, 23, 3, 16), (6, 19, 3, 20), (28, 23, 37, 16), (34, 19, 37, 20))]
        out.append(im)
    save("snowman", out)
def ice():
    im, d = new(170, 24); d.ellipse((1, 1, 168, 22), fill=c("b4dcf2")); d.ellipse((5, 2, 162, 19), fill=c("d2eefa")); [d.line((x, y, x + 14, y - 3), fill=c("f6fdff")) for x, y in ((24, 10), (60, 15), (104, 8), (128, 16), (82, 6))]; [d.arc((x, 5, x + 34, 17), 10, 190, fill=c("9ccae6")) for x in (30, 88)]; save("ice", [outline(im, (128, 176, 212))])
def sled():
    im, d = new(44, 22); d.line((2, 19, 38, 19), fill=c("8a5a38"), width=2); d.arc((32, 9, 42, 20), 270, 90, fill=c("8a5a38"), width=2); d.rectangle((4, 11, 34, 13), fill=c("e8506a")); [d.line((x, 13, x, 18), fill=c("8a5a38"), width=2) for x in (9, 20, 31)]; d.line((5, 1, 5, 12), fill=c("8a5a38"), width=2); d.line((2, 1, 8, 1), fill=c("8a5a38"), width=2); empty = shade(outline(im)); save("sled", [empty]); out = []
    dogs = []
    for who in ("zorro", "bruno"):
        m = json.loads((WIN / f"{who}.json").read_text()); a = m["anims"]; clip = "run" if "run" in a else "walk"; p = next(q for q in (WIN / who / f"{clip}.png", WIN / f"{who}/{who}-{clip}.png") if q.exists()) if (WIN / who).is_dir() else None; s = Image.open(p).convert("RGBA"); cw, n = m["cellW"], a[clip]["frames"]; dogs.append([s.crop((i * cw, 0, i * cw + cw, s.height)) for i in range(n)])
    for f in range(4):
        im = Image.new("RGBA", (150, 50)); im.alpha_composite(empty, (2, 28)); d = ImageDraw.Draw(im); d.line((42, 40, 136, 33), fill=c("8a5a38"))
        for i, fr in enumerate(dogs): g = fr[(f * len(fr) // 4 + i) % len(fr)]; g = g.crop(g.getbbox()); im.alpha_composite(g, (54 + i * 44, 49 - g.height))
        out.append(im)
    save("sledding", out)
def cocoa():
    out = []
    for f in range(3):
        im, d = new(76, 62); d.rectangle((8, 34, 67, 59), fill=c("b87a4a")); [d.line((x, 36, x, 59), fill=c("94592f")) for x in range(14, 68, 7)]; d.rectangle((5, 31, 70, 35), fill=c("e0ae74")); [d.rectangle((x, 14, x + 2, 32), fill=c("94592f")) for x in (10, 63)]
        for i in range(8): x = 4 + i * 8.5; d.rectangle((x, 6, x + 8, 15), fill=c("e8506a" if i % 2 == 0 else "fffaf0")); d.pieslice((x, 11, x + 8, 19), 0, 180, fill=c("e8506a" if i % 2 == 0 else "fffaf0"))
        d.rectangle((4, 2, 71, 6), fill=c("ffffff")); d.rectangle((24, 41, 51, 53), fill=c("fff4d6")); d.rectangle((33, 45, 40, 50), fill=c("8a4a2c")); d.arc((39, 45, 44, 50), 270, 90, fill=c("8a4a2c")); d.rectangle((34, 44, 39, 45), fill=c("ffffff"))
        d.ellipse((42, 19, 57, 32), fill=c("5a5668")); d.rectangle((41, 21, 58, 22), fill=c("7a7690")); [(d.rectangle((x, 26, x + 4, 30), fill=c(k)), d.rectangle((x + 1, 25, x + 3, 25), fill=c("ffffff"))) for x, k in ((18, "7ab8f4"), (26, "e8506a"), (34, "ffd34a"))]; im = shade(outline(im), .12); d = ImageDraw.Draw(im)
        for x, p in ((46, 0), (52, 2)): [d.point((x + math.sin((y + f * 2 + p) * .9) * 1.5, 18 - y), fill=(255, 255, 255, 220 - y * 22)) for y in range(8)]
        out.append(im)
    save("cocoa", out)
def jelly():
    for n, (col, lit) in enumerate(((("c890f4"), "f0d8ff"), ("7ad8f4", "d8faff"), ("ff9ec8", "ffe0f0"))):
        out = []
        for f in range(6):
            im, d = new(34, 52); sq = math.sin(f / 6 * 2 * math.pi); hw, tall = 9 + sq * 1.6, 10 - sq * 1.4
            for y in range(int(tall) + 1):
                w = hw * math.sqrt(max(0, 1 - ((tall - y) / tall) ** 2)); d.line((17 - w, 10 + y, 17 + w, 10 + y), fill=c(col, 205))
            d.line((17 - hw * .5, 13, 17 - hw * .2, 11), fill=c(lit)); d.ellipse((14, 14, 20, 18), fill=c(lit, 220)); [d.point((17 + k * hw / 4, 11 + tall), fill=c(lit)) for k in range(-4, 5, 2)]
            for k in range(5):
                for y in range(14 + (k % 2) * 6): d.point((17 + (k - 2) * hw * .38 + math.sin(y * .42 - f * 1.05 + k) * (1 + y * .09), 12 + tall + y), fill=c(col, max(40, 210 - y * 9)))
            out.append(glow(im, 17, 16, 17, c(col)[:3], .34))
        save(f"jelly{n}", out)
def ship():
    im, d = new(190, 100); hull = c("6e4a34")
    d.polygon([(26, 52), (40, 80), (128, 88), (156, 64), (166, 44), (150, 50), (120, 58), (60, 56), (44, 46)], fill=hull); d.polygon([(26, 52), (22, 34), (44, 40), (46, 50)], fill=c("7e5840")); d.rectangle((24, 40, 30, 45), fill=c("ffd68a"))
    for k in range(4): d.line((36 + k * 2, 60 + k * 6, 150 - k * 6, 62 + k * 6), fill=c("523424"))
    for x, y in ((62, 66), (80, 67), (98, 68), (116, 67)): d.ellipse((x, y, x + 6, y + 6), fill=c("2a1c20"))
    d.polygon([(100, 74), (114, 72), (118, 84), (104, 85)], fill=c("241820")); d.line((74, 56, 66, 8), fill=c("5a3c2a"), width=3); d.line((112, 58, 112, 26), fill=c("5a3c2a"), width=3); d.line((112, 26, 122, 18), fill=c("5a3c2a"), width=3); d.line((52, 22, 88, 18), fill=c("5a3c2a"), width=2); d.polygon([(54, 24), (86, 20), (84, 40), (74, 36), (68, 44), (58, 38)], fill=c("d8d0c0")); d.line((160, 48, 178, 34), fill=c("5a3c2a"), width=2)
    im = shade(outline(im, (34, 24, 34)), .2); a = np.array(im).astype(float); on = a[..., 3] > 0; a[on, :3] = a[on, :3] * .72 + np.array((90, 150, 200)) * .28; im = Image.fromarray(a.astype("uint8"), "RGBA")
    ov = Image.new("RGBA", im.size); d = ImageDraw.Draw(ov)          # the ice it's caught in
    for q, col in (([(4, 98), (12, 62), (34, 48), (60, 60), (92, 54), (130, 62), (158, 50), (180, 70), (187, 98)], "a8dcf4"), ([(12, 98), (18, 74), (40, 62), (52, 98)], "d4f2fc"), ([(120, 98), (140, 66), (162, 60), (172, 98)], "c8ecfa")): d.polygon(q, fill=c(col, 118))
    for q in ((12, 62, 34, 48), (34, 48, 60, 60), (60, 60, 92, 54), (92, 54, 130, 62), (130, 62, 158, 50), (158, 50, 180, 70), (18, 74, 28, 96), (70, 70, 84, 96), (140, 66, 134, 96)): d.line(q, fill=c("f0fcff", 220))
    im.alpha_composite(ov); save("ship", [im])
    out = []
    for f in range(2):
        im, d = new(30, 28); d.rectangle((3, 16, 26, 26), fill=c("8a5430")); [d.line((3, y, 26, y), fill=c("6a3c20")) for y in (20, 24)]
        if f: d.polygon([(3, 15), (5, 3), (24, 3), (26, 15)], fill=c("6a3c20")); d.polygon([(5, 14), (7, 5), (22, 5), (24, 14)], fill=c("3a2218")); [d.ellipse((x, y, x + 4, y + 4), fill=c(k)) for x, y, k in ((5, 12, "ffd34a"), (10, 10, "ffe27a"), (15, 12, "ffd34a"), (20, 11, "7ad8f4"), (8, 9, "ff7a9c"), (17, 9, "ffe27a"))]
        else: d.pieslice((3, 8, 26, 25), 180, 360, fill=c("a0683c"))
        [d.rectangle((x, 8 if not f else 16, x + 2, 26), fill=c("f0c24c")) for x in (3, 24)]; d.rectangle((13, 15, 16, 19), fill=c("f0c24c")); im = shade(outline(im), .14); out.append(glow(im, 15, 12, 18, (255, 220, 110), .4) if f else im)
    save("chest", out)
def snowball(): im, d = new(5, 5); d.ellipse((0, 0, 4, 4), fill=c("ffffff")); d.point([(3, 3), (3, 2), (2, 3)], fill=c("c4daf0")); im.save(WIN / "dogprops/snowball.png"); im, d = new(9, 11); d.line((1, 10, 5, 4), fill=c("8a5a38")); d.rectangle((4, 1, 7, 4), fill=c("fffaf0")); d.rectangle((6, 3, 7, 4), fill=c("e0b078")); outline(im).save(WIN / "dogprops/marshmallow.png"); im, d = new(9, 9); d.rectangle((1, 2, 5, 7), fill=c("e8506a")); d.rectangle((1, 2, 5, 3), fill=c("fffaf0")); d.arc((4, 3, 8, 7), 270, 90, fill=c("e8506a")); outline(im).save(WIN / "dogprops/cocoa.png"); im, d = new(4, 5); d.rectangle((1, 0, 2, 4), fill=c("7ac4f0")); d.rectangle((0, 2, 3, 3), fill=c("7ac4f0")); d.point((1, 2), fill=c("ffffff")); im.save(WIN / "dogprops/splash.png")

def firework():
    for n, (col, lit) in enumerate((("ff7a9c", "ffe0ea"), ("ffd34a", "fffbe0"), ("7ad8f4", "e8fcff"))):
        out = []
        for f in range(8):
            im, d = new(72, 72); k = 1 - (1 - (f + 1) / 8) ** 2; a = 255 if f < 5 else 255 - (f - 4) * 65
            for ring, m in ((1, 18), (.58, 11)):
                for i in range(m):
                    t = i / m * 2 * math.pi + ring; r = 33 * k * ring
                    for q in range(3): x, y = 36 + math.cos(t) * (r - q * 3 * k), 36 + math.sin(t) * (r - q * 3 * k) + f * f * .06; d.rectangle((x, y, x + (q == 0), y + (q == 0)), fill=c(lit if q == 0 and (i + f) % 2 else col, max(0, a - q * 70)))
            out.append(im)
        save(f"firework{n}", out)
def surf():
    out = []
    for f in range(2):
        im, d = new(110, 26); xs = range(110)
        for x in xs: t = 5 + 9 * (abs(x - 55) / 55) ** 2 + math.sin(x * .3 + f * 2) * 1.5; d.line((x, t, x, 25), fill=c("7cc8e8", 215)); d.line((x, t, x, t + 2 + (x * 7 + f * 3) % 3), fill=c("ffffff"))
        out.append(im)
    save("surf", out)
def bits():
    out = []
    def b(fn): im, d = new(9, 9); fn(d); out.append(im)
    b(lambda d: (d.line((4, 0, 4, 8), fill=c("fff2b0")), d.line((0, 4, 8, 4), fill=c("fff2b0")), d.rectangle((3, 3, 5, 5), fill=c("ffffff"))))
    b(lambda d: (d.polygon([(0, 2), (4, 8), (8, 2)], fill=c("ff5f8c")), d.rectangle((1, 1, 3, 3), fill=c("ff5f8c")), d.rectangle((5, 1, 7, 3), fill=c("ff5f8c")), d.point((2, 2), fill=c("ffd0de"))))
    b(lambda d: (d.ellipse((1, 1, 7, 7), fill=c("f0b83c")), d.rectangle((3, 3, 5, 5), fill=c("ffe27a"))))
    b(lambda d: (d.polygon([(4, 0), (8, 4), (4, 8), (0, 4)], fill=c("5ad0f0")), d.rectangle((3, 2, 4, 3), fill=c("ffffff"))))
    b(lambda d: (d.rectangle((3, 1, 5, 6), fill=c("7ac4f0")), d.point((3, 3), fill=c("ffffff"))))
    b(lambda d: (d.rectangle((1, 6, 3, 8), fill=c("8a5fc0")), d.line((4, 0, 4, 7), fill=c("8a5fc0")), d.line((5, 1, 7, 3), fill=c("8a5fc0"))))
    save("bits", out)
def snowballs(): im, d = new(24, 14); [(d.ellipse((x, y, x + 6, y + 6), fill=c("d2e4f6")), d.ellipse((x, y, x + 5, y + 4), fill=c("fafdff"))) for x, y in ((1, 7), (8, 7), (15, 7), (4, 2), (11, 2))]; save("snowballs", [outline(im, (120, 146, 184))])

if __name__ == "__main__":
    for f in (bottle, fire, castle, garden, can, record, star, balloon, rainbow, puddle, lantern, bridge, snowman, ice, sled, cocoa, jelly, ship, snowball, firework, surf, bits, snowballs): f()
    (WIN / "wonders_sizes.json").write_text(json.dumps(made) + "\n")
    print(made)
