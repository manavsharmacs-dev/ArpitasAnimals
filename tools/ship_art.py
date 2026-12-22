"""Paints the shipwreck in the Arctic (src/App/Art/wonders/ship.png): an old sailing ship, broken in two on the sea bed.
The hull is worked out plank by plank (shape, light, rot), then brought down to a few colours. Called by tools/wonders_art.py."""
import math
import numpy as np
from PIL import Image
W, H, BED = 350, 200, 190
BAYER = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]) / 16 - .47
ys, xs = np.mgrid[:H, :W].astype(float)
def h2(i, j, k=0): v = np.sin(np.asarray(i) * 127.1 + np.asarray(j) * 311.7 + k * 74.7) * 43758.5453; return v - np.floor(v)
def noise(x, y, k=0):
    i, j = np.floor(x), np.floor(y); u, v = x - i, y - j; u, v = u * u * (3 - 2 * u), v * v * (3 - 2 * v)
    return (h2(i, j, k) * (1 - u) + h2(i + 1, j, k) * u) * (1 - v) + (h2(i, j + 1, k) * (1 - u) + h2(i + 1, j + 1, k) * u) * v
def fbm(x, y, k=0): return noise(x, y, k) * .55 + noise(x * 2.1, y * 2.1, k + 1) * .3 + noise(x * 4.3, y * 4.3, k + 2) * .15
def ss(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)

WOOD = np.array([(14, 20, 34), (24, 30, 44), (38, 40, 52), (54, 51, 58), (72, 64, 64), (93, 80, 73), (116, 99, 84), (141, 122, 101), (168, 150, 126)], float)
WEED = np.array([(14, 26, 34), (22, 42, 44), (32, 60, 54), (46, 80, 64), (66, 102, 76), (92, 128, 92)], float)
SAIL = np.array([(46, 60, 78), (70, 86, 102), (98, 114, 126), (130, 146, 152), (164, 178, 178)], float)
SAND = np.array([(40, 56, 78), (54, 72, 94), (70, 90, 112), (92, 113, 134), (122, 144, 162)], float)
def ramp(r, v): q = np.clip(np.round(v * (len(r) - 1) + BAYER[(ys.astype(int) % 4), (xs.astype(int) % 4)] * .55), 0, len(r) - 1).astype(int); return r[q]

class Layer:
    def __init__(s): s.c = np.zeros((H, W, 3)); s.a = np.zeros((H, W))
    def put(s, m, col, a=1.): m = m.astype(bool); k = (np.broadcast_to(a, (H, W)) * m)[..., None]; s.c = s.c * (1 - k) + np.broadcast_to(col, (H, W, 3)) * k; s.a = np.maximum(s.a, k[..., 0])

def spar(L, x0, y0, x1, y1, w0, w1, dark=0.):
    """A round timber, lit from above."""
    dx, dy = x1 - x0, y1 - y0; n = math.hypot(dx, dy); t = ((xs - x0) * dx + (ys - y0) * dy) / n ** 2; d = ((xs - x0) * -dy + (ys - y0) * dx) / n; d = d if (-dy * -1 + dx * -1) < 0 else -d
    w = w0 + (w1 - w0) * t; jag = fbm(d * 1.3 + 9, d * 0 + x0) * 5 / n
    m = (np.abs(d) <= w) & (t >= 0) & (t <= 1 - jag); v = .62 - .42 * (d / np.maximum(w, .5)) * np.sign(dx - dy + .01) + (fbm(t * n / 9, d * .9, 3) - .5) * .35 - dark
    L.put(m, ramp(WOOD, v))
def rope(L, x0, y0, x1, y1, sag=0, col=(34, 42, 56), upto=1.):
    n = int(max(abs(x1 - x0), abs(y1 - y0)) * 1.5) + 2; t = np.linspace(0, upto, n); X = np.round(x0 + (x1 - x0) * t + 0).astype(int); Y = np.round(y0 + (y1 - y0) * t + sag * 4 * t * (1 - t)).astype(int)
    ok = (X >= 0) & (X < W) & (Y >= 0) & (Y < H); L.c[Y[ok], X[ok]] = col; L.a[Y[ok], X[ok]] = 1

def sheer(x): return 57 + 24 * np.abs((x - 135) / 135) ** 2.2 + np.where(x < 74, 17, 0) + np.where(x < 36, 8, 0) + np.where(x > 216, 9, 0)
def keel(x): return np.where(x > 196, (np.maximum(0, x - 196) / 70) ** 2.3 * 84, 0) + np.where(x < 26, ((26 - x) / 26) ** 2 * 16, 0)
def hull(L, ox, oy, turn, lo, hi, side):
    """One half: local x runs from the stern to the bow and y up from the keel; (ox, oy) is where local (lo or hi, 0) lands."""
    c, s = math.cos(math.radians(turn)), math.sin(math.radians(turn)); px, py = xs - ox, oy - ys; piv = hi if side < 0 else lo
    x, y = px * c + py * s + piv, -px * s + py * c
    top, bot = sheer(x), keel(x); t = (y - bot) / np.maximum(1, top - bot); st = np.floor(t * 21); fr = t * 21 - st
    ragged = (h2(st, 3) * 24 - 6) + (fbm(y / 5, y * 0, 8) - .5) * 14; edge = x < hi - ragged if side < 0 else x > lo + ragged
    shape = (t >= 0) & (t <= 1) & (x > 0) & (x < 268)
    rail = (y > top) & (y < top + 6) & (x > 2) & (x < 262); post = rail & ((np.floor(x) % 9 < 2) & (h2(np.floor(x / 9), 5) > .28)); cap = (y > top + 5) & (y < top + 8) & (x > 2) & (x < 262) & (h2(np.floor(x / 27), 6) > .35)
    # What you see through the hole: the far side, the decks and the ribs.
    inner = shape & ((x < hi + 9) if side < 0 else (x > lo - 9)); L.put(inner & ~edge | False, ramp(WOOD, .10 + .14 * t + (fbm(x / 6, y / 3, 4) - .5) * .12))
    for dk in (.42, .72): L.put(inner & (np.abs(t - dk) < .026), ramp(WOOD, .42 + 0 * t))
    rib = shape & ((x < hi + 20 * h2(np.floor(x / 11), 2) + 6) if side < 0 else (x > lo - 20 * h2(np.floor(x / 11), 2) - 6)) & ((x + 3 * np.sin(t * 2.4)) % 11 < 3.4) & (t < .55 + .45 * h2(np.floor(x / 11), 7)); L.put(rib, ramp(WOOD, .46 + .3 * t - .25 * (((x + 3 * np.sin(t * 2.4)) % 11) / 3.4 - .3)))
    # Planks gone, here and there.
    gone = np.zeros_like(x, bool)
    for hx, hy, rx, ry in ((92, 30, 17, 11), (47, 52, 9, 6), (228, 50, 11, 8), (122, 48, 8, 5)): gone |= ((x - hx) / rx) ** 2 + ((y - hy) / ry) ** 2 + (h2(st, 9 + hx) - .5) * 1.1 + (fbm(x / 4, y / 4, hx) - .5) < .8
    skin = shape & edge & ~gone
    L.put(shape & edge & gone, ramp(WOOD, .05 + .1 * t)); L.put(shape & edge & gone & ((x + 2) % 11 < 3), ramp(WOOD, .34 + .1 * t))
    but = np.floor((x + h2(st, 1) * 60) / 34); u = (x + h2(st, 1) * 60) % 34
    turnin = ss(0, .62, t); round_ = 1 - np.abs((x - 128) / 145) ** 5
    v = .13 + .50 * turnin * np.clip(round_, .25, 1) + .10 * ss(.7, 1, t) + (h2(st, but, 3) - .5) * .17 + (fbm(x / 14, y * .9, 5) - .5) * .30 + (fbm(x / 30, y / 26, 6) - .5) * .34
    v = np.where(fr < .24, v - .20, np.where(fr > .8, v + .05, v)); v = np.where(u < 1, v - .18, v)
    v -= .16 * ss(9, 0, np.abs((hi if side < 0 else lo) - x)); wale = (np.abs(t - .60) < .022) | (np.abs(t - .80) < .022); v = np.where(wale, v + .13, v); v = np.where((np.abs(t - .572) < .008) | (np.abs(t - .772) < .008), v - .25, v)
    col = ramp(WOOD, v); L.put(skin, col)
    L.put(post & edge, ramp(WOOD, .5 + 0 * t)); L.put(cap & edge, ramp(WOOD, .74 + (fbm(x / 7, y, 2) - .5) * .4))
    # Gun ports, some with their lids still on.
    for i, gx in enumerate((62, 84, 106, 128, 150, 206, 226)):
        gy = keel(np.array(gx * 1.)) + .69 * (sheer(np.array(135.)) + 4 + (5 if gx > 200 else 0)); a, b = x - gx, y - gy; q = skin & (np.abs(a) < 5) & (np.abs(b) < 4.5); L.put(skin & (np.abs(a) < 6.2) & (np.abs(b) < 5.7), ramp(WOOD, .68 + 0 * t)); L.put(q, WOOD[0])
        if i % 3 != 1: L.put(skin & (np.abs(a) < 5.5) & (b > 4) & (b < 9), ramp(WOOD, .52 + (b - 4) * .06))
        if i in (1, 3): L.put((np.abs(a - .5) < 2.4) & (b > -3.5) & (b < 1.5), ramp(WOOD, .22 + (b + 3) * .06)); L.put((np.abs(a - .5) < 1.1) & (b > -2.4) & (b < .2), WOOD[0])
    # The captain's windows at the stern, their gold long gone dull.
    for wx in (8, 19, 30):
        a, b = x - wx, y - (sheer(np.array(wx * 1.)) - 14); L.put(skin & (np.abs(a) < 5) & (np.abs(b) < 7), np.array((146, 122, 78.)) * (.8 + .25 * (b[..., None] > 0))); g = skin & (np.abs(a) < 3.6) & (np.abs(b) < 5.6); L.put(g, np.array((30, 52, 74.)) + 26 * ((a + b) % 7 < 2)[..., None]); L.put(g & ((np.abs(a) < .6) | (np.abs(b) < .6)), (112, 96, 72.))
    for k in (.93, .70): L.put(skin & (x < 40) & (np.abs(t - k) < .012), (150, 124, 76.))
    # Weed hanging from the wales, barnacles low down.
    hang = np.maximum.reduce([np.where((t < k) & (t > k - .22 * h2(np.floor(x / 2), 11 + n) ** 2 * 1.4), 1, 0) for n, k in enumerate((1.0, .79, .59))]); wd = skin & (hang > 0) & (fbm(x / 13, y / 40, 12) > .53); L.put(wd, ramp(WEED, v * .95 + .12))
    L.put(skin & (fbm(x / 9, y / 7, 14) > .67) & (t < .62), ramp(WEED, v * .85 + .05), .75)
    L.put(skin & (h2(np.floor(x), np.floor(y), 15) > .93) & (t < .5) & (fbm(x / 12, y / 9, 16) > .45), (150, 160, 158.), .8)
    def at(lx, ly): qx, qy = lx - piv, ly; return ox + qx * c - qy * s, oy - (qx * s + qy * c)
    return at

def rock(L, cx, cy, rx, ry, k):
    d = ((xs - cx) / rx) ** 2 + ((ys - cy) / ry) ** 2 + (fbm(xs / 5, ys / 5, k) - .5) * .7; m = (d < 1) & (ys < cy + ry * .55)
    L.put(m, ramp(SAND, .62 - (ys - cy) / ry * .32 - (xs - cx) / rx * .14 - .12 + (fbm(xs / 4, ys / 3, k + 1) - .5) * .4)); L.put(m & (ys < cy - ry * .35) & (fbm(xs / 5, ys / 4, k + 2) > .56), ramp(WEED, .5 + 0 * xs))

def ship():
    L = Layer()
    # Behind: the mizzen, and the main mast snapped off above the top.
    spar(L, 65, 128, 47, 34, 2.8, 1.6, .1); spar(L, 28, 58, 74, 49, 1.3, .9, .1)
    spar(L, 122, 144, 146, 6, 4.4, 2.8)
    m0 = (239, 112); spar(L, 241, 128, 230, 84, 3.4, 2.9)
    fore = hull(L, 214, BED + 3, 13, 172, 268, 1)
    aft = hull(L, 178, BED + 6, -5, 0, 158, -1)
    # The main yard hangs by one end, with what's left of its sail.
    a = math.radians(17); cx, cy = 140, 44; u = (xs - cx) * math.cos(a) + (ys - cy) * math.sin(a); d = -(xs - cx) * math.sin(a) + (ys - cy) * math.cos(a)
    long = 34 + 17 * np.sin(u / 9) + 20 * (fbm(u / 6, u * 0, 21) - .5) * 2 - 16 * (np.abs(u - 2) < 5); holes = fbm(u / 7, d / 8, 22) > .63 + .1 * (d < 9); L.put((np.abs(u) < 45 - d * .12) & (d > 0) & (d < long) & ~holes, ramp(SAIL, .62 + .22 * np.sin(u / 5.2 + d * .05) - d * .008 + (fbm(u / 12, d / 5, 23) - .5) * .3), .95)
    spar(L, cx - 52, cy - 16, cx + 54, cy + 16.5, 1.4, 1.8)
    q = (np.abs(xs - 142) < 11) & (np.abs(ys - 28) < 1.6) | (np.abs(xs - 142) < 9 - (ys - 28) * .5) & (ys > 28) & (ys < 34); L.put(q, ramp(WOOD, .62 - (ys - 27) * .06))      # the top
    for k in range(5): x0, y0 = aft(96 + k * 9, 62); rope(L, x0, y0, 141 + k * .6, 34)
    for r in range(1, 9): p, z = aft(96, 62), aft(132, 62); t = r / 9.5; rope(L, p[0] + (141 - p[0]) * t, p[1] + (34 - p[1]) * t, z[0] + (143.4 - z[0]) * t, z[1] + (34 - z[1]) * t, 0, (44, 52, 64), 1 if r not in (4, 7) else .55)
    rope(L, 47, 36, 141, 22, 9); rope(L, 146, 8, 176, 96, -3, upto=.8); rope(L, 50, 48, 24, 84, 4)
    # The bowsprit; the foremast lies where it fell.
    b0, b1 = fore(252, 88), fore(312, 112); spar(L, *b0, *b1, 2.6, 1.3); rope(L, *b1, *fore(262, 60), 5); rope(L, *b1, 231, 88, 9)
    # Sand banked up against her, planks and a cannon in it.
    bank = BED - 7 - 11 * np.exp(-((xs - 70) / 46) ** 2) - 8 * np.exp(-((xs - 196) / 26) ** 2) - 9 * np.exp(-((xs - 292) / 30) ** 2) + 3.4 * np.sin(xs / 11) + 13 * np.abs((xs - W / 2) / (W / 2)) ** 6 * 1.7
    spar(L, 332, 182, 236, 171, 2.4, 3.2, .08); sand = (ys > bank) & (xs > 5) & (xs < W - 5) & (ys < BED + 7 - 6 * np.abs((xs - W / 2) / (W / 2)) ** 4 * 1.6); L.put(sand, ramp(SAND, .72 - (ys - bank) * .034 + (fbm(xs / 9, ys / 2.4, 31) - .5) * .5))
    for x0, y0, x1, y1 in ((196, 186, 222, 178), (152, 191, 178, 187), (96, 187, 120, 191)): spar(L, x0, y0, x1, y1, 1.5, 1.2, .05)
    spar(L, 250, 189, 274, 183, 3.4, 2.4, .32); L.put((xs - 274) ** 2 + (ys - 183) ** 2 < 5, WOOD[0])
    # Rocks, and what fell out of her where she broke.
    for i, (x0, y0, x1, y1) in enumerate(((166, 188, 190, 171), (178, 192, 214, 187), (204, 189, 198, 168), (128, 190, 146, 184), (300, 190, 322, 185))): spar(L, x0, y0, x1, y1, 1.8, 1.4, .06 * (i % 3))
    for i, (x, y, r, q) in enumerate(((20, 188, 15, 9), (39, 191, 9, 5), (154, 190, 10, 6), (226, 191, 12, 6), (318, 190, 17, 9), (337, 192, 8, 5))): rock(L, x, y, r, q, 60 + i * 3)
    # Deep water in front of everything: bluer the lower and the further, with light coming down from the top left.
    haze = np.array((44, 92, 138.)); k = (.20 + .10 * ss(0, H, ys))[..., None]; c = L.c * (1 - k) + haze * k
    shaft = ss(.52, .78, fbm((xs + ys * .45) / 26, xs * 0 + 2, 50)) * ss(H, 20, ys); c *= (1 + .26 * shaft)[..., None]
    out = np.dstack([np.clip(np.round(c / 6) * 6, 0, 255), np.where(L.a > .9, 255, L.a * 255)]).astype("uint8")
    return Image.fromarray(out, "RGBA")

if __name__ == "__main__":
    im = ship(); bg = Image.new("RGBA", im.size, (30, 76, 128, 255)); bg.alpha_composite(im); bg.resize((W * 4, H * 4), 0).convert("RGB").save("/tmp/ship.png")
