"""
Paints Arpita's best friends, Diya and Tierra (with her leopard gecko), on the same pixel grid as the family's drawings (200 pixels tall), starting from the bodies in
mac/tools/family-art/ so they stand and move like everybody else. Used by family_art.py; run by itself it only writes a picture to look at.
paint(who, look) -> an RGBA array 1400 tall.
"""
import math
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import binary_dilation, median_filter

SRC = Path(__file__).resolve().parent.parent / "mac" / "tools" / "family-art"
INK = (16, 11, 13); HI = 200; WI = 78

def low(name):
    """A drawing on its own pixel grid, 200 tall."""
    im = Image.open(SRC / f"{name}.png").convert("RGBA"); m = np.array(im)[..., 3] > 128
    ys, xs = np.where(m.sum(1) > 3)[0], np.where(m.sum(0) > 3)[0]; im = im.crop((int(xs[0]), int(ys[0]), int(xs[-1]) + 1, int(ys[-1]) + 1)); w = round(im.width * HI / im.height)
    a = np.array(im.resize((w * 7, HI * 7), Image.LANCZOS)).reshape(HI, 7, w, 7, 4).transpose(0, 2, 1, 3, 4)[:, :, 2:5, 2:5].reshape(HI, w, 9, 4)
    o = np.median(a, 2).astype("uint8"); o[o[..., 3] < 128] = 0; o[o[..., 3] > 0, 3] = 255; return o

def onto(a, dx=0, dy=0):
    o = np.zeros((HI, WI, 4), "uint8"); h, w = a.shape[:2]
    for y in range(h):
        for x in range(w):
            if a[y, x, 3] and 0 <= y + dy < HI and 0 <= x + dx < WI: o[y + dy, x + dx] = a[y, x]
    return o
def over(a, b): m = b[..., 3] > 0; a[m] = b[m]; return a
def poly(pts): im = Image.new("L", (WI, HI)); ImageDraw.Draw(im).polygon(pts, fill=255); return np.array(im) > 0
def line(pts, w=1): im = Image.new("L", (WI, HI)); ImageDraw.Draw(im).line(pts, fill=255, width=w); return np.array(im) > 0
def fill(a, m, c): a[m] = (*c, 255)
def lum(a): return a[..., 0] * .3 + a[..., 1] * .59 + a[..., 2] * .11
def edge(m): return binary_dilation(m, np.ones((3, 3))) & ~m
def toned(a, m, v, lo, hi, stops):
    """These pixels in new colours, as light and dark as they were."""
    t = np.clip((v - lo) / (hi - lo), 0, .999) * len(stops); pick = np.array(stops, "uint8")[t.astype(int)]; a[m, :3] = pick[m]
def is_skin(a): r, g, b = (a[..., i].astype(int) for i in range(3)); return (a[..., 3] > 0) & (r > g + 34) & (g > b + 14) & (r > 118)

def hair(a, left, right, stops, strands, seed=0, wave=0.0, period=17, curl=None):
    """A mass of hair between two edges [(x, y), ...], in strands that follow it. wave: how far it swings; curl: from here down it's ringlets."""
    ys = range(left[0][1], left[-1][1] + 1); m = np.zeros((HI, WI), bool); lx, ly = zip(*left); rx, ry = zip(*right); pic = np.zeros((HI, WI, 4), "uint8")
    for y in ys:
        s = math.sin((y + seed * 5) * 2 * math.pi / period) * wave * min(1, (y - left[0][1]) / 14); x0, x1 = np.interp(y, ly, lx) + s, np.interp(y, ry, rx) + s
        for x in range(math.floor(x0 + .5), math.floor(x1 + .5)):
            if not 0 <= x < WI: continue
            u = (x - x0) / max(1, x1 - x0); k = u * strands; n = math.floor(k); f = k - n; ends = 0 if n % 2 else 4
            if y > ys[-1] - (abs(math.sin(n * 7.3 + seed)) * 9 + ends) + (1 if .3 < f < .8 else -1): continue
            bright = (math.sin(n * 2.4 + seed) + math.sin(y / 6.5 + n * 1.9 + seed)) / 4 + .5
            if curl and y > curl: shade = .5 + .5 * math.sin((y * 1.25 + x * .8) + n * 2.1); c = stops[0] if shade < .22 else stops[1] if shade < .55 else stops[2] if shade < .88 else stops[3]
            else: c = stops[0] if f < .24 else stops[3] if bright > .74 and .45 < f < .85 else stops[2] if bright > .42 else stops[1]
            pic[y, x] = (*c, 255); m[y, x] = True
    e = edge(m); e[:left[0][1]] = False; pic[e] = (*INK, 255); over(a, pic); return m

def head(dx, dy, skin, hairs, wide=0):
    """Antra's head on her own pixels: her face, with other skin and hair (and no hair below the ears)."""
    a = low("antra"); v = lum(a.astype(float)); rows, cols = np.mgrid[:HI, :a.shape[1]]; on = a[..., 3] > 0; s = is_skin(a) & (rows < 50)
    white = on & (a[..., :3].min(-1) > 130); face = s | white | ((cols > 23) & (cols < 44) & (rows > 19) & (rows < 41) & on)
    h = on & ~face & (rows < 42); toned(a, h, v, 14, 84, [INK] + list(hairs)); toned(a, s, v, 88, 172, skin)
    keep = (rows < 41) & on & ~((rows > 27) & (cols < 21)) & ~((rows > 24) & (cols > 44)); a[~keep] = 0
    if wide: a = np.insert(a, [25, 37], a[:, [25, 37]], axis=1)          # a rounder face
    return onto(a, dx, dy)

def put(a, x, y, *rows, **ink):
    for j, r in enumerate(rows):
        for i, ch in enumerate(r):
            if ch != ".": a[y + j, x + i] = (*ink[ch], 255)

# ---------------------------------------------------------------- Diya: long dark waves, a tiny bindi, a brown jacket and a purple plaid scarf

DIYA = {      # the jacket, and the scarf: deep, middle, light, and its pale ends
    "brown": ([(48, 32, 30), (74, 52, 46), (98, 72, 62), (122, 92, 78), (142, 110, 94)], [(74, 34, 82), (134, 82, 148), (186, 134, 196), (226, 212, 228)]),
    "cream": ([(116, 96, 82), (164, 142, 120), (202, 182, 156), (226, 210, 186), (240, 228, 208)], [(92, 26, 40), (156, 48, 62), (206, 104, 104), (242, 218, 204)]),
    "denim": ([(28, 42, 72), (48, 70, 110), (72, 100, 146), (100, 132, 178), (132, 164, 206)], [(26, 72, 70), (52, 124, 112), (124, 182, 158), (228, 236, 220)]),
}
def diya(look):
    jacket, scarf = DIYA[look]; skin = [(142, 80, 52), (178, 106, 68), (212, 138, 92), (226, 154, 106)]; hairs = [(36, 26, 30), (58, 42, 44), (88, 64, 62)]; stops = [INK] + hairs
    b = low("papa"); v = lum(b.astype(float)); rows, cols = np.mgrid[:HI, :b.shape[1]]; r, g, bl = (b[..., i].astype(int) for i in range(3)); warm = (b[..., 3] > 0) & (r > bl + 26)
    hand = warm & (((cols > 55) & (rows > 108)) | ((cols > 14) & (cols < 24) & (rows > 101) & (cols + rows * .5 > 67)))
    watch = warm & (cols > 55) & (rows > 103) & (rows <= 108); coat = warm & (rows < 112) & ~hand & ~watch
    toned(b, coat, v, 44, 186, jacket); toned(b, hand, v, 90, 168, skin); toned(b, watch, v, 60, 190, jacket[:3]); b[:43] = 0
    shoe = (b[..., 3] > 0) & (rows > 184); toned(b, shoe & (v > 24), v, 24, 130, [(120, 112, 112), (196, 188, 186), (236, 230, 224)])
    body = onto(b, 3); a = np.zeros((HI, WI, 4), "uint8")
    hair(a, [(17, 20), (12, 36), (10, 52), (8, 66), (10, 78), (15, 86)], [(52, 20), (56, 34), (57, 50), (56, 60), (55, 72), (52, 80)], stops, 13, 1, 1.3)
    over(a, body); neck = poly([(30, 38), (43, 38), (43, 52), (30, 52)]); fill(a, neck, skin[2]); fill(a, poly([(30, 40), (43, 41), (43, 44), (36, 45), (30, 42)]), skin[1])
    def band(pts, cols4, flip):          # one end of the scarf: broad checks, a pale end and a fringe
        m = poly(pts); e = edge(m); fill(a, e & (rows_ > 50), INK); y0, y1 = min(p[1] for p in pts), max(p[1] for p in pts)
        for y, x in zip(*np.where(m)):
            xl = min(np.where(m[y])[0]); u = (x - xl) / max(1, m[y].sum() - 1); t = (y - y0) / (y1 - y0)
            c = 1 if (u < .5) != flip else 2
            if .30 < t < .42 or .66 < t < .74: c = 0 if c == 1 else 1
            if t > .86: c = 3
            col = scarf[c]; k = .86 if u < .12 or u > .88 else 1.07 if (x * 3 + y * 2) % 7 == 0 else .95 if (x + y) % 3 == 0 else 1
            a[y, x] = (*[min(255, int(q * k)) for q in col], 255)
        for x in range(min(p[0] for p in pts if p[1] == y1), max(p[0] for p in pts if p[1] == y1) + 1, 2): a[y1 + 1:y1 + 4, x] = (*scarf[3], 255); a[y1 + 1:y1 + 4, x + 1] = (*INK, 255)
    rows_ = np.mgrid[:HI, :WI][0]
    band([(43, 46), (51, 52), (53, 74), (52, 106), (43, 106), (42, 70)], scarf, True); band([(28, 46), (39, 50), (41, 74), (40, 111), (27, 111), (26, 72)], scarf, False)
    m = poly([(27, 46), (34, 51), (44, 50), (49, 46), (52, 51), (43, 58), (32, 57), (25, 51)]); fill(a, edge(m), INK); fill(a, m, scarf[1]); fill(a, m & poly([(27, 50), (34, 54), (44, 53), (50, 49), (52, 51), (43, 58), (32, 57), (25, 51)]), scarf[0]); fill(a, line([(28, 48), (35, 52), (43, 51)]), scarf[2])
    over(a, head(6, 1, skin, hairs))
    hair(a, [(13, 26), (12, 38), (10, 52), (11, 64), (12, 78), (15, 96)], [(27, 26), (28, 38), (29, 48), (30, 62), (30, 78), (27, 96)], stops, 6, 2, 1.7, 21)
    hair(a, [(51, 22), (50, 38), (49, 50), (48, 62), (49, 86)], [(53, 22), (56, 34), (57, 50), (56, 62), (54, 86)], stops, 3, 5, 1.2, 19)
    # her own face: a tiny bindi, a wide smile
    a[17, 43] = (*INK, 255); mouth(a, 38, 34, skin, (196, 92, 88)); return a

def mouth(a, x, y, skin, lip):
    a[y:y + 5, x - 1:x + 10] = (*skin[-1], 255)
    put(a, x, y, "k......k.", ".kwwwwwk.", ".lwwwwwl.", "..lllll..", k=(92, 40, 38), w=(255, 252, 246), l=lip)

# ---------------------------------------------------------------- Tierra: black braids half pulled back, a pearl, a big soft hoodie, sweatpants and slippers, and her leopard gecko

GECKO = (
         "...kkkkkk",
         ".kkYYYYYYkk",
         "kYYYsYYYYYYkkkkkkkkk",
         "kYYYYYYsYYsYYYsYYYYYkk",
         "kYeeYYYYYYYYsYYYYsYYYYk",
         "kYewYYYsYYYYYYYsYYYYsYYkk",
         "kYYYYYYYYsYYsYYYYsYYYYsYYk",
         "kLLLLLLLYYYYYYYsYYYYsYYYYYk",
         ".kkLLLLkLYsYYYYYYYsYYYYYWWWk",
         "...kkkkkYYYLLLLLLLYYYYkkWWWk",
         ".......kYYkkLLLLLkkYYYk.ksssk",
         ".......kYYk.kkkkk.kYYk.kWWWWk",
         "......kLLLk......kLLLk.kWWWWk",
         "......kkkkk......kkkkk.kssssk",
         ".......................kWWWWk",
         ".......................kWWWk",
         ".......................kssk",
         "........................kWk",
         ".........................k")
TIERRA = {      # the hoodie, and the sweatpants
    "sky": ([(52, 84, 124), (82, 120, 164), (116, 156, 198), (146, 184, 220), (172, 206, 234)], [(104, 100, 108), (138, 134, 142), (168, 164, 172), (190, 186, 194)]),
    "rose": ([(124, 58, 78), (164, 86, 106), (200, 120, 138), (222, 148, 164), (238, 176, 188)], [(150, 132, 116), (188, 170, 152), (214, 198, 180), (232, 218, 202)]),
    "sage": ([(58, 82, 62), (86, 114, 88), (118, 148, 116), (146, 176, 142), (172, 200, 166)], [(52, 50, 58), (70, 68, 78), (90, 88, 98), (110, 108, 118)]),
}
def gecko():
    """Her leopard gecko by itself, on the shoulder of her waving arm: family_art.py lays it over every pose, so it stays put when the arm moves."""
    a = np.zeros((HI, WI, 4), "uint8"); w = max(map(len, GECKO)); rows = [r.ljust(w, ".")[::-1] for r in GECKO]
    put(a, 42, 51, *rows, k=INK, Y=(248, 200, 78), L=(255, 230, 156), s=(78, 48, 38), W=(250, 240, 222), e=(18, 14, 18), w=(255, 255, 255)); return a

def tierra(look):
    hood, sweats = TIERRA[look]; skin = [(100, 57, 39), (138, 86, 60), (172, 114, 80), (190, 130, 94)]; hairs = [(24, 19, 23), (40, 32, 36), (64, 52, 56)]; stops = [INK] + hairs
    b = low("arpit"); b[:42] = 0; v = lum(b.astype(float)); rows, cols = np.mgrid[:HI, :b.shape[1]]; on = b[..., 3] > 0; r, g = (b[..., i].astype(int) for i in range(2)); rows_, cols_ = np.mgrid[:HI, :WI]
    red = on & (rows < 111) & (r > g + 14) & ~is_skin(b); hand = is_skin(b) & (rows > 106); legs = on & (rows > 109) & (rows < 187) & ~hand & (v > 24) & ~binary_dilation(hand); feet = on & (rows > 184) & (v > 26) & ~legs
    toned(b, red, v, 26, 70, hood); toned(b, hand, v, 90, 168, skin); toned(b, legs, v, 24, 56, sweats); toned(b, feet, v, 26, 170, [(190, 172, 152), (222, 206, 186), (242, 230, 214)]); b[(rows < 52) & is_skin(b)] = 0
    b = np.insert(b, [12, 24, 33, 42], b[:, [12, 24, 33, 42]], axis=1); a = np.zeros((HI, WI, 4), "uint8")          # roomier than his
    hair(a, [(19, 20), (16, 36), (15, 52), (14, 66), (15, 84)], [(54, 20), (58, 34), (59, 50), (59, 62), (57, 80)], stops, 15, 1, .4, 17, 68)
    fill(a, poly([(30, 44), (50, 44), (50, 56), (42, 60), (30, 54)]), hood[0]); over(a, onto(b, 6))
    fill(a, poly([(33, 36), (47, 38), (47, 47), (42, 54), (34, 49)]), skin[2]); fill(a, poly([(33, 40), (46, 42), (45, 45), (38, 45), (33, 42)]), skin[0]); fill(a, line([(34, 50), (42, 55), (48, 48)]), INK)
    for x, y in ((39, 58), (45, 57)): fill(a, line([(x, y), (x, y + 11)]), (246, 240, 232)); fill(a, line([(x, y + 12), (x, y + 13)]), hood[0])          # the hood's strings
    fill(a, line([(35, 46), (41, 50), (46, 46)]), (214, 206, 200)); put(a, 41, 50, "pw", "gp", p=(236, 228, 220), w=(255, 255, 255), g=(188, 176, 172))
    # her head: hair drawn back in rows of braids, a fuller face
    q = head(6, 1, skin, hairs, 1); over(a, q)
    crown = (q[..., 3] > 0) & (rows_ < 36) & (lum(q.astype(float)) < 72) & ~((cols_ > 31) & (rows_ > 17) & (cols_ < 51))
    for y, x in zip(*np.where(crown)):
        k = math.atan2(y - 34, x - 30) * 9 + math.hypot(y - 34, x - 30) * .05; f = k - math.floor(k); knot = (int(math.hypot(y - 34, x - 30)) + math.floor(k)) % 3
        a[y, x] = (*(stops[0] if f < .26 else stops[3] if knot == 0 and f > .45 else stops[2] if knot == 1 else stops[1]), 255)
    e = (q[..., 3] > 0) & ~(np.roll(q[..., 3], 1, 0) & np.roll(q[..., 3], 1, 1) & np.roll(q[..., 3], -1, 1) > 0) & (rows_ < 30); fill(a, e, INK)
    def braid(pts, w=2):
        m = line(pts, w); fill(a, edge(m), INK)
        for y, x in zip(*np.where(m)): a[y, x] = (*(stops[3] if (y + x) % 4 == 0 else stops[1] if (y + x) % 4 < 3 else stops[0]), 255)
    hair(a, [(13, 27), (14, 40), (14, 54), (14, 70), (16, 98)], [(27, 27), (28, 42), (29, 54), (29, 70), (27, 98)], stops, 6, 3, .5, 23, 66)
    braid([(36, 11), (31, 19), (29, 30), (30, 46), (30, 62)]); braid([(52, 13), (54, 24), (55, 38), (55, 54)])
    a[33:35, 27] = (244, 240, 234, 255); mouth(a, 39, 34, skin, (176, 88, 84))
    return a

PAINT = {"diya": (diya, list(DIYA)), "tierra": (tierra, list(TIERRA))}
CROP = {"tierra": (4, 76)}
def cut(a, who, ys): x0, x1 = CROP[who]; a = a[ys[0]:ys[-1] + 1, x0:x1]; return np.array(Image.fromarray(a, "RGBA").resize((a.shape[1] * 7, 1400), 0))
def rider(look): return cut(gecko(), "tierra", np.where(tierra(look)[..., 3].any(1))[0])          # the gecko, lined up with paint("tierra", look)
def paint(who, look):
    a = PAINT[who][0](look); xs = np.where(a[..., 3].any(0))[0]; ys = np.where(a[..., 3].any(1))[0]; x0, x1 = CROP.get(who, (xs[0], xs[-1] + 1)); a = a[ys[0]:ys[-1] + 1, x0:x1]
    return np.array(Image.fromarray(a, "RGBA").resize((a.shape[1] * 7, 1400), 0))

if __name__ == "__main__":
    s = Image.new("RGBA", (WI * 7 * 2 + 20, 1400), (213, 222, 228, 255))
    for i, (w, (f, looks)) in enumerate(PAINT.items()): s.alpha_composite(Image.fromarray(over(f(looks[0]), gecko()) if w == "tierra" else f(looks[0]), "RGBA").resize((WI * 7, 1400), 0), (i * (WI * 7 + 20), 0))
    s.convert("RGB").save("/tmp/f/friends.png")
