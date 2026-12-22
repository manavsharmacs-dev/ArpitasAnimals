"""Paints the bigger things: the Christmas and winter trees (homes/tree_*.png, 2 points a pixel), the koi and the whales far off
underwater (places/koi.png, places/whale.png, 2 points a pixel), Tierra's rocketship (bus/rocket.png, a point a pixel: standing,
then three frames of flames) and the pictures Diya takes (dogprops/snap_*.png).   python3 tools/extras_art.py   (after family_art.py)"""
import math, random
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw
import sys; sys.path.insert(0, str(Path(__file__).resolve().parent))
from place_art import Pic, ramp, mix, hsh
ROOT = Path(__file__).resolve().parent.parent; WIN = ROOT / "src/App/Art"; MAC = ROOT / "mac/art"; INK = (40, 28, 34)

def tree(lit):
    """A full fir, taller than Manav: 50 x 68 pixels, feet at the bottom."""
    w, h = 50, 68; p = Pic(w, h); cx = 25; rnd = random.Random(5)
    for y in range(h - 8, h):
        for x in range(cx - 3, cx + 4): p.set(x, y, INK if abs(x - cx) == 3 else ramp([(140, 94, 58), (110, 70, 44), (84, 52, 34)], (x - cx + 3) / 6, x, y))
    greens = [(112, 172, 104), (70, 138, 80), (44, 104, 66), (28, 74, 54)]; tiers = [(5, 20, 9), (13, 32, 14), (24, 46, 19), (37, 61, 24)]
    for t0, t1, half in reversed(tiers):          # each skirt of branches, the lower ones behind, with drooping tips
        for y in range(t0, t1 + 1):
            k = (y - t0) / (t1 - t0); hw = 1 + (half - 1) * k ** .85
            for x in range(cx - 25, cx + 25):
                dx = x - cx; tip = 2.2 * abs(math.sin(dx * .75 + t0)) if y > t1 - 4 else 0
                if abs(dx) > hw or y > t1 - tip: continue
                shade = .30 + dx / hw * .30 + (y - t0) / (t1 - t0) * .22 + (.24 if (x * 2 + y * 3 + t0) % 7 < 2 else 0) + (.3 if y < t0 + 3 and t0 > 6 else 0)
                p.set(x, y, INK if abs(dx) > hw - 1 or y >= t1 - tip - .9 else ramp(greens, min(1, max(0, shade)), x, y))
    if lit:
        for j, (y0, half) in enumerate(((17, 6), (28, 10), (41, 14), (55, 19))):          # a gold garland, then baubles and lights
            for x in range(cx - half, cx + half + 1):
                y = y0 + int(3 * (1 - ((x - cx) / half) ** 2)); p.set(x, y, (255, 214, 96) if x % 2 else (214, 160, 52))
        for x, y, c in ((20, 23, "r"), (29, 21, "b"), (16, 36, "g"), (25, 36, "r"), (33, 35, "p"), (12, 50, "b"), (20, 51, "p"), (29, 50, "g"), (37, 49, "r"), (7, 58, "r"), (24, 60, "b"), (42, 58, "g")):
            col = {"r": (226, 52, 66), "b": (84, 176, 240), "g": (250, 206, 74), "p": (240, 130, 190)}[c]
            for a, b in ((0, 0), (1, 0), (2, 0), (0, 1), (1, 1), (2, 1), (0, 2), (1, 2), (2, 2)): p.set(x + a, y + b, mix(col, (40, 20, 40), .35) if (a, b) in ((2, 2), (1, 2), (2, 1)) else col)
            p.set(x, y, (255, 255, 255))
        for i in range(26):
            y = rnd.randrange(12, 60); x = cx + int((rnd.random() * 2 - 1) * (y - 4) * .33)
            if p.solid(x, y): p.set(x, y, rnd.choice([(255, 244, 190), (255, 170, 170), (170, 226, 255)]))
        for dx, dy in [(0, d) for d in range(-4, 5)] + [(d, -1) for d in range(-4, 5)] + [(a, b) for a in (-2, -1, 1, 2) for b in (-2, 0, 1)]: p.set(cx + dx, 5 + dy, (255, 222, 90))
        p.set(cx, 3, (255, 255, 230)); p.set(cx, 4, (255, 255, 230))
    else:
        for x in range(w):
            run = 0
            for y in range(h - 8):
                if p.solid(x, y) and (not p.solid(x, y - 1) or any(abs(y - t0 - (t1 - t0) * .92 + 1) < 1.2 for t0, t1, _ in tiers) and hsh(x, y) > .35):
                    for k in range(2): p.set(x, y + k, (255, 255, 255) if k == 0 else (214, 230, 246))
    return Image.fromarray(p.a, "RGBA")

def koi():
    """Four of them side by side, 30 x 15 each, facing right."""
    s = Image.new("RGBA", (120, 15)); far = (60, 150, 146)
    white, orange, red, gold, ink = (250, 246, 238), (246, 128, 44), (222, 62, 46), (250, 196, 70), (46, 44, 60)
    for n, (body, patch, spots) in enumerate(((white, orange, 0), (white, red, 1), (orange, white, 0), (gold, (240, 150, 40), 0))):
        p = Pic(30, 15)
        for x in range(30):
            t = (x - 7) / 21
            if 0 <= t <= 1:
                hw = 4.3 * math.sin(math.pi * min(1, .12 + t * .86)) ** .7; mid = 7 + math.sin(t * 3) * .5
                for y in range(15):
                    if abs(y - mid) > hw: continue
                    c = patch if hsh(int(x / 4) + n * 7, 3 + n) > .5 and y < mid + 1.5 else body
                    if spots and hsh(x // 2, y // 2 + 9) > .86: c = ink
                    c = mix(c, (255, 255, 255), .25) if y < mid - hw * .45 else mix(c, (90, 90, 130), .22) if y > mid + hw * .45 else c
                    p.set(x, y, c)
        for x, y, c in [(6 - k, 7 + d, body) for k in range(7) for d in range(-k // 2 - 1, k // 2 + 2) if not (k > 3 and abs(d) < k - 3)]: p.set(x, y, mix(c, (255, 255, 255), .15))
        for x, y in ((15, 1), (16, 1), (14, 2), (15, 2), (16, 2), (17, 2), (19, 12), (18, 12), (17, 13), (18, 13), (11, 12), (10, 12)): p.set(x, y, mix(body, patch, .4))
        p.set(24, 6, ink); p.set(28, 9, (200, 150, 130))
        a = p.a; on = a[..., 3] > 0; a[on, :3] = (a[on, :3] * .84 + np.array(far) * .16).astype("uint8"); s.paste(Image.fromarray(a, "RGBA"), (n * 30, 0))
    return s

def whale():
    """A humpback a long way off, two frames of 128 x 48 (the tail up, the tail down), facing right."""
    s = Image.new("RGBA", (256, 48)); back, side, belly, dark = (44, 84, 132), (58, 102, 150), (110, 152, 190), (30, 62, 106)
    for f in range(2):
        p = Pic(128, 48); lift = -1 if f == 0 else 1
        cy = lambda t: 22 + lift * (1 - t) ** 3 * 7 - math.sin(t * math.pi) * 2
        for x in range(12, 124):
            t = (x - 12) / 111; hw = 1.8 + 10.5 * math.sin(math.pi * min(1, t ** 1.25 * .93)) ** .8 if t > .02 else 1.8
            if t > .9: hw *= 1 - ((t - .9) / .1) ** 3 * .75
            c0 = cy(t)
            for y in range(48):
                v = (y - c0) / (hw + 1.5)
                if not -1 <= v <= 1: continue
                low = v > .25 + (1 - t) * .7
                c = belly if low else back if v < -.35 else side
                if low and t > .48 and (y + int(t * 4)) % 2 == 0: c = mix(belly, dark, .35)          # the grooves under its chin
                if abs(v) > .93: c = dark
                p.set(x, y, c)
        for k in range(14):          # flukes
            for side_ in (-1, 1):
                for w in range(max(1, 5 - k // 3)): p.set(14 - k * .75 + w, cy(0) + side_ * k * .62 + lift * k * .25, dark if w == 0 else back)
        for k in range(26):          # the long flipper, sweeping back
            for w in range(max(2, 6 - k // 6)): p.set(84 - k * .75 + w, 30 + k * (.52 if f == 0 else .3), mix(side, belly, .3) if w else dark)
        for k in range(7): [p.set(52 - k + w, cy(.36) - 11 + k * .5 - (3 - abs(k - 3)) * .5, back) for w in range(5)]          # a small fin on its back
        for x, y in ((106, 23), (107, 23), (106, 24)): p.set(x, y, (14, 28, 54))
        p.set(107, 22, (190, 214, 236)); [p.set(x, 27 + (x - 104) // 7, dark) for x in range(104, 121)]          # its eye and its mouth
        for i in range(9): p.set(111 + hsh(i, 5) * 9, 16 + hsh(i, 6) * 5, mix(side, belly, .5))
        s.paste(Image.fromarray(p.a, "RGBA"), (f * 128, 0))
    return s

def head(who, look, frame=0, clip="idle"):
    """Somebody's head and shoulders from their own art (a point a pixel)."""
    a = Image.open(sorted((WIN / who).glob(f"{look}-{clip}.png"))[0]).convert("RGBA").crop((frame * 120, 0, frame * 120 + 120, 112)); b = np.array(a)[..., 3] > 0; y = np.where(b.any(1))[0][0]; xs = np.where(b[y:y + 20].any(0))[0]; cx = (xs[0] + xs[-1]) // 2
    return a.crop((cx - 18, y - 1, cx + 18, y + 35))

RW, RH, BODY = 96, 220, 160
def rocket():
    s = Image.new("RGBA", (RW * 4, RH)); her = head("tierra", "sky", 0, "smile"); cx = 48
    for f in range(4):
        p = Pic(RW, RH)
        def hw(y): return 30 * math.sin(min(1, (y + 1) / 92) * math.pi / 2) ** .75 if y < 92 else 30 - ((y - 92) / 56) ** 2 * 7
        for side in (-1, 1):          # fins
            for y in range(98, BODY):
                k = (y - 98) / (BODY - 98); out = 24 + 20 * k ** .8
                if y > BODY - 14: out -= 0
                inner = 14 if y < BODY - 16 else 14 + (y - BODY + 16) * 1.3
                for d in range(int(inner), int(out) + 1): p.set(cx + side * d, y, INK if d >= int(out) - 1 or y == BODY - 1 or (d <= inner + 1 and y > BODY - 16) else ramp([(255, 130, 140), (228, 62, 82), (170, 34, 60)], .5 + side * .3 + k * .1, cx + side * d, y))
        for y in range(146, 153):          # the engine bell
            for x in range(cx - 15 - (y - 146) // 2, cx + 16 + (y - 146) // 2): p.set(x, y, INK if y == 152 or abs(x - cx) > 13 + (y - 146) // 2 else ramp([(160, 168, 184), (110, 118, 138), (74, 80, 100)], (x - cx + 17) / 34, x, y))
        for y in range(2, 147):
            h = hw(y - 2)
            for x in range(int(cx - h), int(cx + h) + 1):
                u = (x - cx) / max(1, h); red = y < 40 or 118 <= y < 126
                c = ramp([(255, 150, 158), (232, 70, 90), (196, 44, 70), (150, 28, 54)] if red else [(255, 255, 255), (240, 242, 250), (212, 218, 234), (170, 178, 204)], min(1, max(0, .5 + u * .5)), x, y)
                if abs(x - cx) > h - 1.6 or y in (40, 118, 125, 146): c = INK
                p.set(x, y, c)
        im = Image.fromarray(p.a, "RGBA"); d = ImageDraw.Draw(im); wy = 74
        d.ellipse((cx - 23, wy - 23, cx + 23, wy + 23), fill=INK + (255,)); d.ellipse((cx - 21, wy - 21, cx + 21, wy + 21), fill=(250, 206, 86, 255)); d.ellipse((cx - 18, wy - 18, cx + 18, wy + 18), fill=(66, 110, 170, 255))
        m = Image.new("L", im.size); ImageDraw.Draw(m).ellipse((cx - 17, wy - 17, cx + 17, wy + 17), fill=255); g = Image.new("RGBA", im.size); g.paste(her, (cx - 18, wy - 15)); g.putalpha(Image.fromarray(np.minimum(np.array(g)[..., 3], np.array(m)))); im.alpha_composite(g)
        for k in range(8): im.putpixel((cx - 13 + k, wy - 8 - k // 2), (255, 255, 255, 255)); im.putpixel((cx - 13 + k, wy - 7 - k // 2), (220, 240, 255, 255))
        hx = [".oo.oo.", "ooooooo", "ooooooo", ".ooooo.", "..ooo..", "...o..."]          # a heart on its side
        for y, r in enumerate(hx):
            for x, ch in enumerate(r):
                if ch == "o": d.rectangle((cx - 7 + x * 2, 101 + y * 2, cx - 6 + x * 2, 102 + y * 2), fill=(236, 74, 104, 255))
        if f:
            n = (46, 60, 52)[f - 1]
            for y in range(n):
                k = y / n; w = 15 * (1 - k) ** .7 * (1 + .12 * math.sin(y * .9 + f * 2))
                for x in range(int(cx - w), int(cx + w) + 1):
                    u = abs(x - cx) / max(1, w); im.putpixel((x, 153 + y), (*((255, 252, 220) if u < .35 and k < .55 else (255, 214, 80) if u < .65 and k < .8 else (255, 140, 40) if u < .88 else (232, 74, 40)), 255))
        s.paste(im, (f * RW, 0))
    return s

def snap(*who):
    """A print of whoever she took: 46 x 50."""
    im = Image.new("RGBA", (46, 50), INK + (255,)); d = ImageDraw.Draw(im); d.rectangle((1, 1, 44, 48), fill=(255, 253, 246, 255)); d.rectangle((4, 4, 41, 38), fill=(150, 212, 236, 255)); d.rectangle((4, 30, 41, 38), fill=(126, 190, 104, 255))
    pic = Image.new("RGBA", (38, 35))
    for i, w in enumerate(who): h = head(*w); pic.alpha_composite(h, (1, 2)) if len(who) == 1 else pic.alpha_composite(h.crop((6, 0, 30, 36)), (-3 + 0 if i == 0 else 15, 3 - i)) if i else pic.alpha_composite(h.crop((8, 0, 32, 36)), (0, 3))
    im.alpha_composite(pic, (4, 4)); d.rectangle((4, 39, 41, 47), fill=(255, 253, 246, 255))
    for y, r in enumerate((".o.o.", "ooooo", "ooooo", ".ooo.", "..o..")):
        for x, ch in enumerate(r):
            if ch == "o": im.putpixel((21 + x, 41 + y), (232, 80, 106, 255))
    return im

if __name__ == "__main__":
    tree(True).save(WIN / "homes/tree_christmas.png"); tree(False).save(WIN / "homes/tree_winter.png"); koi().save(WIN / "places/koi.png"); whale().save(WIN / "places/whale.png")
    r = rocket(); r.save(WIN / "bus/rocket.png"); r.save(MAC / "bus/rocket.png")
    a, t = ("arpita", "red-heart", 0, "laugh"), ("tierra", "sky", 0, "smile")
    snap(a).save(WIN / "dogprops/snap_arpita.png"); snap(t).save(WIN / "dogprops/snap_tierra.png"); snap(a, t).save(WIN / "dogprops/snap_both.png")
