"""Paints what's at the bottom of the koi pond in the Japanese garden: the gate and its bell, oysters, the tea table, stone lanterns, the water dragon,
the old turtle, single koi and the race flags. Same rules as wonders_art.py (2 points a pixel, frames side by side).   python3 tools/pond_art.py"""
import json, math, sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw
sys.path.insert(0, str(Path(__file__).resolve().parent))
import wonders_art as W
from wonders_art import c, new, shade, glow, save, hsh
INK = (22, 38, 54)
def outline(im): return W.outline(im, INK)
def poly(d, pts, col): d.polygon([(round(x), round(y)) for x, y in pts], fill=c(col))

def torii():
    def post(d, x): poly(d, [(x, 24), (x + 7, 24), (x + 9, 88), (x - 2, 88)], "d8402e"); d.line((x + 1, 25, x, 86), fill=c("f0705a")); d.rectangle((x - 4, 86, x + 11, 93), fill=c("4a5058")); d.rectangle((x - 3, 86, x + 10, 87), fill=c("7a828a"))
    def moss(d, x): [d.point((x + hsh(i, x) * 9 - 1, 60 + hsh(i, x + 1) * 27), fill=c(("3f8a4e", "6ab86a")[i % 2])) for i in range(16)]
    im, d = new(108, 95); post(d, 18); post(d, 82); d.rectangle((12, 27, 96, 32), fill=c("d8402e")); d.line((12, 27, 96, 27), fill=c("f0705a"))
    for x in range(108):
        k = ((x - 53.5) / 53.5) ** 2; y = round(12 - 6 * k); d.line((x, y, x, y + 4), fill=c("2c3440")); d.line((x, y + 5, x, y + 9), fill=c("d8402e")); d.point((x, y), fill=c("5a6674")); d.point((x, y + 5), fill=c("f0705a"))
    d.rectangle((49, 19, 58, 32), fill=c("2c3440")); d.rectangle((51, 21, 56, 30), fill=c("f0c24c"))
    for x in range(24, 84): y = 33 + round(5 * math.sin((x - 24) / 60 * math.pi)); d.rectangle((x, y, x, y + 1), fill=c("e8d8a0" if x // 2 % 2 else "c4a868"))
    for x in (32, 42, 64, 74): d.line([(x, 40), (x + 2, 43), (x, 46), (x + 2, 49)], fill=c("fdfaf0"), width=2)
    moss(d, 18); moss(d, 82); im = shade(outline(im), .14); save("torii", [im])
    a = np.array(im); a[:, :79] = 0; a[:38] = 0; save("torii_post", [Image.fromarray(a, "RGBA")])          # the near post: they swim behind this one
    out = []
    for f in range(3):
        im, d = new(26, 30); s = (0, -4, 4)[f]; d.line((12, 0, 12 + s / 2, 8), fill=c("e8d8a0"), width=2)
        poly(d, [(9 + s / 2, 8), (15 + s / 2, 8), (19 + s, 22), (5 + s, 22)], "e8b440"); d.rectangle((4 + s, 21, 20 + s, 23), fill=c("c48a28")); d.line((10 + s / 2, 10, 7 + s, 20), fill=c("fff0b0")); d.ellipse((10 + s * 1.4, 23, 14 + s * 1.4, 27), fill=c("8a5a20")); out.append(outline(im))
    save("bell", out)
    im, d = new(34, 24); d.rectangle((2, 3, 31, 20), fill=c("fdf6e4")); d.rectangle((0, 2, 3, 21), fill=c("d8402e")); d.rectangle((30, 2, 33, 21), fill=c("d8402e")); [d.line((8, y, 25 - (y * 5) % 7, y), fill=c("8a7a6a")) for y in (7, 11, 15)]; save("fortune", [outline(im)])
def oyster():
    """0 shut and empty, 1 ajar (there's one inside), 2 open with a pearl, 3 open with the pink one, 4 open and empty."""
    out = []
    for f in range(5):
        im, d = new(30, 28); lip = "e8dcea"
        if f >= 2:
            poly(d, [(4, 17), (3, 9), (8, 3), (15, 1), (22, 3), (27, 9), (25, 17)], "7a7290"); poly(d, [(6, 16), (6, 9), (10, 5), (15, 4), (20, 5), (24, 9), (23, 16)], lip); [d.line((15, 16, x, y), fill=c("c8b4d4")) for x, y in ((8, 8), (15, 5), (22, 8))]
        else:
            t = 11 if f == 0 else 8; poly(d, [(3, 19), (5, t + 3), (11, t), (19, t), (25, t + 3), (26, 19)], "8a82a0"); [d.line((15, t + 1, x, 18), fill=c("6a6284")) for x in (6, 11, 19, 24)]
            if f == 1: d.rectangle((4, 18, 25, 19), fill=c("fff4d8"))
        poly(d, [(2, 19), (27, 19), (24, 25), (18, 27), (11, 27), (5, 25)], "7a7290"); [d.line((15, 27, x, 20), fill=c("5a5474")) for x in (6, 11, 19, 24)]
        if f >= 2: d.ellipse((5, 16, 24, 22), fill=c("f4b8c8")); d.ellipse((8, 17, 21, 20), fill=c("fad4dc"))
        im = shade(outline(im), .12); d = ImageDraw.Draw(im)
        if f in (2, 3): p = ("fdfdff", "cfd8ea") if f == 2 else ("ff9cc4", "e0608e"); d.ellipse((11, 11, 18, 18), fill=c(p[1])); d.ellipse((11, 11, 17, 17), fill=c(p[0])); d.rectangle((13, 13, 14, 14), fill=c("ffffff")); im = glow(im, 14.5, 14, 13, (255, 250, 220) if f == 2 else (255, 150, 200), .5)
        out.append(im)
    save("oyster", out); out = []
    for p in (("fdfdff", "cfd8ea", (255, 250, 220)), ("ff9cc4", "e0608e", (255, 150, 200))): im, d = new(20, 20); d.ellipse((6, 6, 13, 13), fill=c(p[1])); d.ellipse((6, 6, 12, 12), fill=c(p[0])); d.rectangle((8, 8, 9, 9), fill=c("ffffff")); out.append(glow(im, 9.5, 9.5, 10, p[2], .6))
    save("pearl", out)
def tea():
    im, d = new(84, 26); d.rounded_rectangle((2, 4, 81, 10), 3, fill=c("7a3a2c")); d.rectangle((4, 4, 79, 5), fill=c("b0604a")); [d.rectangle((x, 10, x + 6, 23), fill=c("5a281e")) for x in (9, 68)]; d.rectangle((15, 12, 68, 14), fill=c("5a281e"))
    d.rectangle((34, 4, 49, 16), fill=c("e8506a")); d.rectangle((34, 13, 49, 14), fill=c("f0c24c")); save("tea_table", [shade(outline(im), .12)])
    out = []
    for f in range(2):
        im, d = new(16, 18); d.rectangle((3, 8, 12, 14), fill=c("f4f0e4")); d.rectangle((4, 15, 11, 15), fill=c("d8cfb8")); d.rectangle((4, 8, 11, 9), fill=c("8ab84e")); d.line((3, 12, 12, 12), fill=c("5a9ac0")); im = outline(im); d = ImageDraw.Draw(im); [d.point((x + (y // 2 + f) % 2, y), fill=c("ffffff", 170)) for x in (5, 9) for y in range(0, 6)]; out.append(im)
    save("cup", out); out = []
    for f in range(2):
        im, d = new(34, 30); d.ellipse((9, 9, 24, 23), fill=c("3a6a8a")); d.rectangle((14, 6, 19, 9), fill=c("3a6a8a")); d.point((16, 5), fill=c("f0c24c")); d.arc((10, 1, 23, 16), 180, 360, fill=c("a07040"), width=2); d.line((9, 17, 3, 11), fill=c("3a6a8a"), width=3); d.ellipse((13, 13, 17, 17), fill=c("f4d0dc")); d.point((15, 15), fill=c("e8506a")); im = outline(im)
        if f: im = im.rotate(28, Image.NEAREST, center=(17, 16))
        out.append(im)
    save("teapot", out)
def lamp():
    out = []
    for f in range(3):
        im, d = new(64, 60); x = 32
        d.rectangle((x - 9, 55, x + 8, 58), fill=c("7a8288")); d.rectangle((x - 4, 40, x + 3, 55), fill=c("8e979c")); d.rectangle((x - 9, 36, x + 8, 40), fill=c("7a8288")); d.rectangle((x - 7, 25, x + 6, 36), fill=c("8e979c")); d.rectangle((x - 4, 27, x + 3, 34), fill=c("ffe27a" if f else "2c3a44"))
        if f: d.rectangle((x - 2, 29 - (f == 2), x + 1, 34), fill=c("fffbe0"))
        else: d.line((x, 27, x, 34), fill=c("4a5a64"))
        poly(d, [(x - 13, 25), (x - 10, 21), (x - 4, 17), (x + 3, 17), (x + 9, 21), (x + 12, 25)], "8e979c"); d.rectangle((x - 2, 13, x + 1, 17), fill=c("7a8288")); [d.point((x - 11 + hsh(i, 3) * 22, 20 + hsh(i, 4) * 5), fill=c("5aa85e")) for i in range(12)]
        im = shade(outline(im), .16)
        if f: d = ImageDraw.Draw(im); d.rectangle((x - 4, 27, x + 3, 34), fill=c("ffe27a")); d.rectangle((x - 2, 29 - (f == 2), x + 1, 34), fill=c("fffbe0")); im = glow(im, x, 31, 29 + f, (255, 206, 110), .5)
        out.append(im)
    save("lamp", out)
def dragon():
    """Jade and gold, a long wavy body; swims to the right. The riders sit in the two dips of its back."""
    out = []; w, h = 176, 74
    for f in range(6):
        ph = f / 6 * 2 * math.pi; im, d = new(w, h)
        def at(k): x = 14 + k * 112; return x, 42 + math.sin(k * 7.2 - ph) * (9 - 4 * k)
        def wide(k): return 2 + 9 * math.sin(min(1, k * 1.25 + .06) * math.pi / 2)
        pts = [(k / 200, *at(k / 200)) for k in range(201)]
        for k, x, y in pts[::8]:                                               # the mane down its back
            if k > .04: r = wide(k); poly(d, [(x - 5, y - r + 2), (x - 6 - 2 * math.sin(ph + k * 9), y - r - 6), (x + 3, y - r + 2)], "f0a84c")
        x, y = at(0); s = math.sin(ph) * 3
        for a in (-9, -2, 6): poly(d, [(x + 5, y - 2), (x - 13, y + a + s), (x + 5, y + 3)], "f0a84c")
        for k, x, y in pts: r = wide(k); d.ellipse((x - r, y - r, x + r, y + r), fill=c("38a88c"))
        for k, x, y in pts: r = wide(k); d.ellipse((x - r * .6, y + r * .15, x + r * .6, y + r * .85), fill=c("f4e2a0"))
        for k, x, y in pts[6::9]: r = wide(k); d.arc((x - 3, y - r * .7, x + 3, y - r * .7 + 6), 180, 330, fill=c("7adcbc"))
        for k, sw in ((.36, 0), (.8, 2)):                                       # little legs
            x, y = at(k); q = math.sin(ph + sw) * 4; y += wide(k) - 2; d.line((x, y, x - 5 + q, y + 8), fill=c("38a88c"), width=5); [d.line((x - 5 + q, y + 8, x - 5 + q + a, y + 12), fill=c("f4e2a0"), width=2) for a in (-3, 0, 3)]
        x, y = at(1); x += 6; y -= 5                                            # its head
        for a, b in ((-20, -13), (-24, -5), (-23, 4), (-17, 11)): poly(d, [(x - 4, y - 8), (x + a, y + b + math.sin(ph + a) * 2), (x - 2, y + 9)], "f0a84c")
        for a in (0, 6): d.line([(x + a, y - 10), (x + a - 6, y - 19), (x + a - 13, y - 23)], fill=c("f4e2a0"), width=2); d.line((x + a - 6, y - 19, x + a - 5, y - 25), fill=c("f4e2a0"), width=2)
        d.ellipse((x - 11, y - 12, x + 12, y + 11), fill=c("38a88c")); d.rounded_rectangle((x + 4, y - 5, x + 27, y + 9), 6, fill=c("38a88c")); d.rounded_rectangle((x + 4, y + 4, x + 24, y + 11), 3, fill=c("f4e2a0")); d.rectangle((x + 22, y - 5, x + 26, y - 2), fill=c("7adcbc"))
        im = outline(shade(im, .13)); d = ImageDraw.Draw(im); d.line([(x + 10, y + 5), (x + 20, y + 5), (x + 24, y + 2)], fill=INK)
        d.ellipse((x + 2, y - 8, x + 9, y), fill=c("ffffff")); d.rectangle((x + 5, y - 7, x + 8, y - 2), fill=INK); d.point((x + 6, y - 6), fill=c("ffffff")); d.ellipse((x + 3, y + 2, x + 7, y + 4), fill=c("f8a8b0")); d.point((x + 24, y - 2), fill=INK)
        d.line([(x + 23, y + 1), (x + 30, y + 5 + s / 2), (x + 37, y + 2 + s)], fill=c("f4e2a0")); d.line([(x + 21, y - 4), (x + 28, y - 10 - s / 2), (x + 36, y - 9 - s)], fill=c("f4e2a0"))
        for q in range(0, 6): xx, yy = at(q / 5); im = glow(im, xx, yy, 24, (130, 255, 214), .34)
        out.append(glow(im, x + 6, y, 30, (130, 255, 214), .34))
    save("dragon", out)
def turtle():
    """0 asleep on the bottom, 1 to 4 swimming to the right."""
    out = []
    for f in range(5):
        im, d = new(128, 62); s = math.sin(f / 4 * 2 * math.pi) if f else 0; skin, dark = "8aa86a", "6a8a50"; cx, by = 56, 47
        up = 0 if not f else 5; by -= up
        if f: poly(d, [(cx + 22, by - 5), (cx + 34, by - 2), (cx + 12 - 4 * s, by + 14 + 6 * s), (cx + 6 - 4 * s, by + 12 + 6 * s)], dark); poly(d, [(cx - 30, by - 5), (cx - 20, by - 1), (cx - 42 - 3 * s, by + 9 - 4 * s), (cx - 46 - 3 * s, by + 5 - 4 * s)], dark)
        else: d.ellipse((cx + 20, by - 3, cx + 40, by + 8), fill=c(dark)); d.ellipse((cx - 42, by - 2, cx - 22, by + 8), fill=c(dark))
        poly(d, [(cx - 40, by - 5), (cx - 52, by), (cx - 40, by + 1)], skin); hx, hy = cx + 50, by - 11 + (0 if f else 7) + round(s)
        poly(d, [(cx + 30, by - 12), (hx, hy - 6), (hx, hy + 8), (cx + 30, by + 2)], skin); d.ellipse((hx - 8, hy - 9, hx + 15, hy + 9), fill=c(skin)); d.ellipse((cx - 44, by - 11, cx + 42, by + 6), fill=c("e4d49a"))
        for x in range(cx - 46, cx + 45): t = (x - cx) / 46; d.line((x, by - 1 - 34 * math.sqrt(max(0, 1 - t * t)), x, by - 1), fill=c("5a7a4a"))
        for x, w in ((-31, 9), (-11, 11), (12, 11), (32, 8)): t = 1 - (x / 46) ** 2; y = by - 5 - 13 * math.sqrt(t); poly(d, [(cx + x - w, y), (cx + x - w * .5, y - 9 * t), (cx + x + w * .5, y - 9 * t), (cx + x + w, y), (cx + x + w * .5, y + 8), (cx + x - w * .5, y + 8)], "84a45e")
        im = shade(outline(im), .16); d = ImageDraw.Draw(im); [d.point((cx - 40 + hsh(i, 21) * 80, by - 4 - hsh(i, 22) * 26 * (1 - abs(hsh(i, 21) - .5) * 1.5)), fill=c(("4f9a56", "7ac474")[i % 2])) for i in range(50)]
        for x, n in ((-26, 5), (-4, 7), (20, 4)): y = by - 1 - 34 * math.sqrt(1 - (x / 46) ** 2); [d.line((cx + x + q * 2, y, cx + x + q * 2 + round(math.sin(q + f)), y - 3 - (q * 3 + n) % 4), fill=c("4f9a56")) for q in range(n // 2 + 1)]
        if f: d.ellipse((hx + 4, hy - 5, hx + 8, hy), fill=c("ffffff")); d.rectangle((hx + 6, hy - 4, hx + 8, hy - 1), fill=INK)
        else: d.line((hx + 3, hy - 2, hx + 8, hy - 2), fill=INK)
        d.line((hx + 2, hy - 8, hx + 8, hy - 7), fill=c("f4f4ea"), width=2); d.line([(hx + 7, hy + 4), (hx + 11, hy + 4), (hx + 14, hy + 2)], fill=INK); [d.line((hx + x, hy + 9, hx + x - 1, hy + 9 + n), fill=c("f4f4ea")) for x, n in ((1, 3), (3, 5), (5, 4), (7, 2))]          # eyebrows and a little beard
        out.append(im)
    save("turtle", out)
def koi():
    """Four of them, four frames each: the tail sways."""
    src = Image.open(W.WIN / "places/koi.png").convert("RGBA"); fw = 30; out = []
    for k in range(4):
        one = src.crop((k * fw, 0, k * fw + fw, src.height)); a = np.array(one)
        for f in range(4):
            q = np.zeros((src.height + 4, fw, 4), "uint8"); s = (0, 1, 0, -1)[f]
            for x in range(fw): o = 2 + (s if x < 7 else 0); q[o:o + src.height, x] = a[:, x]
            out.append(Image.fromarray(q, "RGBA"))
    save("pond_koi", out)
def flags():
    out = []
    for f in range(3):
        im, d = new(44, 84); d.rectangle((4, 4, 6, 82), fill=c("a8b860")); [d.line((4, y, 6, y), fill=c("6a7a38")) for y in range(16, 82, 14)]; d.ellipse((3, 1, 7, 5), fill=c("f0c24c"))
        for y0, a, b in ((9, "3a5a8a", "8ab4e0"), (27, "e0503c", "ffb0a0"), (44, "f0a030", "ffe0a0")):          # carp streamers
            for x in range(8, 38): o = math.sin(x * .32 + f * 2.1) * 2 * (x - 8) / 30; t = 1 if x > 33 and x % 2 else 0; d.line((x, y0 + o + t, x, y0 + 11 + o - t), fill=c(a if (x // 4) % 2 else b))
            d.rectangle((8, y0, 11, y0 + 11), fill=c("fdfaf0")); d.rectangle((10, y0 + 3, 12, y0 + 5), fill=INK)
        out.append(outline(im))
    save("flags", out); im, d = new(14, 110); d.line((6, 0, 6, 109), fill=c("e8d8a0"), width=2); [poly(d, [(7, y), (13, y + 4), (7, y + 8)], ("fdfaf0", "2c3440")[y // 11 % 2]) for y in range(2, 106, 11)]; save("finish", [im])
    im, d = new(5, 5); d.rectangle((1, 1, 3, 3), fill=c("d89a4c")); d.point((1, 1), fill=c("ffd890")); save("flake", [im])

if __name__ == "__main__":
    for f in (torii, oyster, tea, lamp, dragon, turtle, koi, flags): f()
    p = W.WIN / "wonders_sizes.json"; p.write_text(json.dumps({**json.loads(p.read_text()), **W.made}) + "\n"); print(W.made)
