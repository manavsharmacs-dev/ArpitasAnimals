"""Paints the land for the worlds beside the beach (src/App/Art/places/<world>-land.png), one pixel = 2 points, the same
size as the land the apps paint for the beach: 124 rows (52 of room above the grass, then the grass, the shore at row 110,
and the bank under the water). Both apps draw these instead of painting the land themselves.   python3 tools/place_art.py"""
import math, random, numpy as np
from PIL import Image
W, H, SKY, SHORE = 1400, 124, 52, 110
OUT = 'src/App/Art/places/'

def hsh(a, b=0):
    n = (a * 374761393 + b * 668265263 + 1274126177) & 0xFFFFFFFFFFFFFFFF
    n = ((n ^ (n >> 13)) * 1274126177) & 0xFFFFFFFFFFFFFFFF
    n ^= n >> 16
    return (n % 10007) / 10007
def noise(x, seed):
    i = math.floor(x); f = x - i; s = f * f * (3 - 2 * f)
    return hsh(i, seed) * (1 - s) + hsh(i + 1, seed) * s
def fbm(x, seed, oct=3):
    return sum(noise(x * 2 ** k, seed + k) / 2 ** k for k in range(oct)) / sum(1 / 2 ** k for k in range(oct))

def noise2(x, y, seed):
    i, j = math.floor(x), math.floor(y); fx, fy = x - i, y - j
    sx, sy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    a, b = hsh(i * 7919 + j, seed), hsh((i + 1) * 7919 + j, seed)
    c, d = hsh(i * 7919 + j + 1, seed), hsh((i + 1) * 7919 + j + 1, seed)
    return (a * (1 - sx) + b * sx) * (1 - sy) + (c * (1 - sx) + d * sx) * sy
def turf(x, y, seed):
    """Ground texture: broad patches and finer grain."""
    return noise2(x / 34, y / 9, seed) * .55 + noise2(x / 9, y / 3, seed + 1) * .3 + noise2(x / 3, y / 1.5, seed + 2) * .15

def tufts(p, top, bottom, cols, n, seed):
    rnd = random.Random(seed)
    for _ in range(n):
        x = rnd.randrange(W); y = rnd.randrange(top(x) + 3, bottom(x) - 1)
        c = rnd.choice(cols)
        p.set(x, y, c); p.set(x - 1, y - 1, c); p.set(x + 1, y - 1, c); p.set(x, y - 2, c)

class Pic:
    def __init__(s, w=W, h=H): s.a = np.zeros((h, w, 4), np.uint8); s.w = w; s.h = h
    def set(s, x, y, c, a=1.0):
        x, y = int(x), int(y)
        if 0 <= x < s.w and 0 <= y < s.h:
            if a >= 1: s.a[y, x] = (*c, 255)
            else:
                o = s.a[y, x].astype(float); k = 1 - a
                s.a[y, x] = (c[0] * a + o[0] * k, c[1] * a + o[1] * k, c[2] * a + o[2] * k, max(o[3], 255 * a))
    def get(s, x, y): return s.a[y, x] if 0 <= x < s.w and 0 <= y < s.h else None
    def solid(s, x, y): return 0 <= x < s.w and 0 <= y < s.h and s.a[y, x, 3] > 200
    def save(s, p): Image.fromarray(s.a, 'RGBA').save(p)

def mix(a, b, t): return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3))
BAYER = [0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5]
def dith(x, y): return (BAYER[(y & 3) * 4 + (x & 3)] + .5) / 16

def ramp(cols, t, x, y):
    """A colour from a list, by t (0..1), dithered between steps."""
    v = t * (len(cols) - 1) + (dith(x, y) - .5) * .9
    return cols[max(0, min(len(cols) - 1, int(round(v))))]

def back_edge(x, base, amp, seed):      # the back of the grass
    return base + int(fbm(x / 40, seed) * amp)
def shore_edge(x, seed):
    return SHORE - 15 + int(fbm(x / 34, seed) * 7)

def ellipse_fill(p, cx, cy, rx, ry, shade, outline=None, light=(-.6, -.8)):
    """A rounded clump, lit from the top left: shade(t) gives the colour for t 0 (lit) .. 1 (shadow)."""
    for y in range(int(cy - ry - 1), int(cy + ry + 2)):
        for x in range(int(cx - rx - 1), int(cx + rx + 2)):
            dx, dy = (x - cx) / rx, (y - cy) / ry
            d = dx * dx + dy * dy
            if d <= 1:
                t = .5 + (dx * light[0] + dy * light[1]) * -.5 + d * .25
                p.set(x, y, shade(min(1, max(0, t)), x, y))
            elif outline and d <= 1 + 2.4 / min(rx, ry): p.set(x, y, outline)

# ---------------------------------------------------------------- the cherry blossom garden

PINK = [(255, 232, 240), (255, 205, 222), (247, 168, 196), (222, 124, 166), (176, 84, 126)]
def blossom_tree(p, x0, base, h, seed, lean=0):
    """A cherry tree: a dark trunk that forks into branches, clouds of blossom at their ends."""
    rnd = random.Random(seed); ends = []
    bark, bark_l, bark_d = (88, 56, 52), (122, 82, 72), (52, 32, 34)
    def branch(x, y, ang, length, thick, depth):
        for k in range(int(length)):
            x += math.cos(ang); y -= math.sin(ang)
            r = thick * (1 - k / length * .35)
            for d in range(-int(r) - 1, int(r) + 2):
                px = x + d * math.sin(ang); py = y + d * math.cos(ang) * .3
                edge = abs(d) >= r
                p.set(px, py, bark_d if edge else bark_l if d < -r / 3 else bark)
        if depth == 0 or length < 4: ends.append((x, y)); return
        n = 2 if depth > 1 else rnd.choice([2, 3])
        for i in range(n):
            a = ang + (i - (n - 1) / 2) * rnd.uniform(.7, 1.0) + rnd.uniform(-.15, .15)
            a = math.pi / 2 + (a - math.pi / 2) * (1.15 if depth < 3 else 1)          # cherry trees spread wide
            branch(x, y, a, length * rnd.uniform(.66, .8), max(.6, thick * .62), depth - 1)
    branch(x0, base, math.pi / 2 + lean, h * .36, 2.8, 4)
    # Blossom clouds, back to front, lit from the top left.
    clumps = []
    for (ex, ey) in ends:
        for _ in range(3): clumps.append((ex + rnd.uniform(-6, 6), max(6.5, ey + rnd.uniform(-4, 3)), rnd.uniform(4.5, 7.5)))
    clumps.sort(key=lambda c: c[1])
    for cx, cy, r in clumps:
        ellipse_fill(p, cx, cy, r, r * .82, lambda t, x, y: ramp(PINK[1:], t, x, y), outline=PINK[4])
    for cx, cy, r in clumps:          # highlights, little white flowers
        for k in range(3):
            fx, fy = cx + rnd.uniform(-r * .7, r * .2), cy + rnd.uniform(-r * .7, 0)
            p.set(fx, fy, PINK[0]); p.set(fx + 1, fy, (255, 255, 255))

def pagoda(p, cx, base, tiers=5, fade=0.0):
    put = lambda x, y, c: p.set(x, y, mix(c, (204, 200, 228), fade))          # far ones fade into the haze
    wall, wall_d, roof, roof_l, roof_d, trim = (232, 216, 190), (190, 160, 130), (58, 64, 74), (92, 100, 110), (32, 36, 44), (196, 56, 44)
    y = base
    for i in range(3):          # stone base
        for x in range(cx - 13 + i, cx + 14 - i): put(x, y - i, (150, 146, 138) if i else (110, 106, 100))
    y -= 3
    for t in range(tiers):
        ww, hh = 11 - t * 1.4, 5
        ww = int(ww)
        for yy in range(y - hh, y):
            for x in range(cx - ww, cx + ww + 1):
                c = trim if abs(x - cx) >= ww - 1 else wall if x < cx + ww - 3 else wall_d
                put(x, yy, c)
        ww = int(ww)
        for x in range(cx - 1, cx + 2): put(x, y - 2, (60, 40, 36)); put(x, y - 3, (60, 40, 36))
        y -= hh
        rw = ww + 5          # the roof, its eaves curling up at the ends
        for k in range(3):
            for x in range(cx - rw + k * 2, cx + rw - k * 2 + 1):
                c = roof_d if k == 0 else roof_l if k == 2 else roof
                put(x, y - k, c)
        put(cx - rw - 1, y - 1, roof_d); put(cx + rw + 1, y - 1, roof_d); put(cx - rw - 1, y - 2, roof); put(cx + rw + 1, y - 2, roof)
        y -= 3
    for k in range(10):          # the spire
        put(cx, y - k, (210, 170, 60) if k % 3 else (160, 120, 40))
    for k in (2, 5): put(cx - 1, y - k, (210, 170, 60)); put(cx + 1, y - k, (210, 170, 60))

def temple(p, cx, base):
    wall, post, roof, roof_l, roof_d = (238, 226, 204), (170, 52, 42), (62, 68, 78), (96, 104, 114), (34, 38, 46)
    for x in range(cx - 20, cx + 21):
        for y in range(base - 2, base + 1): p.set(x, y, (140, 136, 128))
    for y in range(base - 12, base - 2):
        for x in range(cx - 17, cx + 18):
            p.set(x, y, post if (x - cx) % 7 == 0 else wall if y > base - 10 else (120, 40, 34))
    for k in range(9):
        rw = 25 - k * 2
        for x in range(cx - rw, cx + rw + 1): p.set(x, base - 12 - k, roof_d if k == 0 else roof_l if k > 6 else roof)
    for s in (-1, 1): p.set(cx + s * 26, base - 13, roof_d); p.set(cx + s * 27, base - 14, roof_d)

def torii(p, cx, base, h=34):
    red, red_l, red_d, black = (214, 58, 44), (236, 96, 72), (150, 34, 30), (34, 28, 30)
    for s in (-1, 1):
        px = cx + s * 11
        for y in range(base - h, base + 1):
            for d in range(-1, 2): p.set(px + d, y, red_l if d < 0 else red if d == 0 else red_d)
        p.set(px - 2, base, black); p.set(px + 2, base, black)
    for x in range(cx - 15, cx + 16):          # nuki, the lower beam
        p.set(x, base - h + 8, red); p.set(x, base - h + 9, red_d)
    for x in range(cx - 1, cx + 2):
        for y in range(base - h + 2, base - h + 8): p.set(x, y, red)
    for x in range(cx - 19, cx + 20):          # kasagi, the top beam, curving up at the ends
        lift = int(((x - cx) / 19) ** 4 * 3)
        p.set(x, base - h + 1 - lift, red); p.set(x, base - h - lift, red_d)
        p.set(x, base - h - 1 - lift, black); p.set(x, base - h - 2 - lift, black)

def lantern(p, cx, base):
    st, st_l, st_d = (178, 176, 168), (212, 210, 202), (118, 116, 112)
    for (y0, y1, half) in [(0, 3, 6), (3, 13, 2), (13, 16, 5), (16, 22, 4), (22, 24, 7), (24, 27, 3), (27, 29, 1)]:
        for y in range(y0, y1):
            for d in range(-half, half + 1):
                p.set(cx + d, base - y, st_d if abs(d) == half or y == y0 else st_l if d < 0 else st)
    for y in range(17, 21):
        for d in range(-1, 2): p.set(cx + d, base - y, (255, 214, 120))


def castle(p, cx, base):
    """A Japanese castle: white walls, grey-green roofs in tiers, on a stone base."""
    stone, wall, wall_d, roof, roof_l, roof_d = (130, 126, 120), (240, 238, 232), (206, 204, 198), (92, 112, 110), (124, 146, 142), (58, 72, 72)
    for y in range(base - 8, base + 1):
        half = 26 - (y - (base - 8)) * -.6
        for x in range(int(cx - half), int(cx + half) + 1): p.set(x, y, stone if (x + y // 2 * 3) % 6 else (104, 100, 96))
    y = base - 8
    for t, half in enumerate([20, 16, 12, 8]):
        for yy in range(y - 6, y):
            for x in range(cx - half, cx + half + 1):
                c = wall if x < cx + half - 2 else wall_d
                if yy == y - 4 and (x - cx) % 4 == 0 and abs(x - cx) < half - 1: c = (60, 60, 64)
                p.set(x, yy, c)
        y -= 6; rw = half + 5
        for k in range(3):
            for x in range(cx - rw + k * 2, cx + rw - k * 2 + 1): p.set(x, y - k, roof_d if k == 0 else roof_l if k == 2 else roof)
        p.set(cx - rw - 1, y - 1, roof_d); p.set(cx + rw + 1, y - 1, roof_d)
        for k in range(3): p.set(cx - 2 + k, y - 3, roof)          # the little gable
        y -= 3
    for x in (cx - 2, cx + 2): p.set(x, y, (220, 180, 70)); p.set(x, y - 1, (220, 180, 70))          # the golden fish on top

def city(p, top):
    """An old Japanese town across the back: rows of tiled roofs stepping up the hills, temples, pagodas and a castle."""
    rnd = random.Random(77)
    def roofs(base_up, hmin, hmax, wall_cols, roof_col, haze, lit):
        """One row of old houses: pale or wooden walls under wide, sloping tiled roofs."""
        x = rnd.randrange(-8, 0)
        while x < W:
            w = rnd.randrange(12, 24); h = rnd.randrange(hmin, hmax); base = top(max(0, x)) - base_up
            wall = rnd.choice(wall_cols); rh = 3 + w // 8          # roof height grows with the house
            two = rnd.random() < .35
            for xx in range(x, min(W, x + w)):
                for y in range(base - h, base):
                    c = wall
                    if lit and y == base - h + 2 and (xx - x) % 5 in (2, 3) and rnd.random() < .8: c = (255, 214, 140)          # paper windows glowing
                    if two and y == base - h // 2: c = mix(wall, roof_col, .6)          # the eave between the floors
                    p.set(xx, y, c)
            # a hip roof: wide at the bottom with turned-up eaves, narrowing to a ridge
            for k in range(rh):
                inset = int(k * w / (rh * 2.6))
                for xx in range(x - 2 + inset, x + w + 2 - inset):
                    c = roof_col if k else mix(roof_col, (20, 20, 30), .45)
                    if k == rh - 1: c = mix(roof_col, haze, .2)          # the ridge
                    p.set(xx, base - h - k, c)
            p.set(x - 3, base - h + 1, roof_col); p.set(x + w + 2, base - h + 1, roof_col)          # the eave tips curl up
            x += w + rnd.randrange(-3, 2)
    # Far rows of roofs, hazy, stepping back up the hills; then a nearer row.
    roofs(30, 5, 8, [(214, 208, 228), (206, 200, 224)], (170, 166, 204), (208, 204, 230), False)
    roofs(24, 5, 8, [(206, 198, 222), (196, 190, 216)], (150, 146, 186), (200, 196, 226), False)
    roofs(17, 6, 9, [(210, 202, 216), (198, 190, 208)], (134, 130, 172), (186, 182, 216), True)
    roofs(11, 6, 9, [(222, 212, 214), (204, 192, 200)], (118, 116, 156), (170, 166, 204), True)
    # Landmarks rising out of the town: pagodas, temple halls and the castle on its stone base.
    for cx, t in ((60, 3), (395, 4), (610, 3), (1060, 4), (1215, 5), (1370, 3)): pagoda(p, cx, top(cx) - 22, tiers=t, fade=.5)          # far off in the haze
    for cx, t in ((150, 5), (260, 3), (470, 3), (555, 4), (820, 5), (905, 3), (1290, 3)): pagoda(p, cx, top(cx) - 14, tiers=t)
    for cx in (330, 690, 1140): temple(p, cx, top(cx) - 12)
    castle(p, 980, top(980) - 14)
    roofs(6, 7, 11, [(232, 222, 202), (214, 196, 168), (186, 150, 112)], (96, 98, 120), (150, 150, 180), True)
    # The near row: old houses (machiya) shoulder to shoulder, dark tiled roofs, warm windows and lanterns.
    x = 0
    while x < W:
        w = rnd.randrange(14, 26); h = rnd.randrange(9, 15); base = top(x) - 1
        wall = rnd.choice([(236, 226, 206), (214, 196, 168), (150, 104, 74), (124, 84, 60)])
        roof = rnd.choice([(60, 66, 78), (72, 78, 90), (54, 58, 70)])
        for xx in range(x, min(W, x + w)):
            for y in range(base - h, base):
                c = wall
                if (xx - x) % 2 == 0 and wall[0] < 160: c = mix(wall, (60, 40, 30), .35)          # wooden slats
                if (base - h + 2 <= y <= base - h + 4 or base - 5 <= y <= base - 3) and (xx - x) % 6 in (2, 3): c = (255, 214, 130)          # lit windows, two floors
                if y == base - h // 2: c = mix(wall, (40, 30, 30), .5)          # the little roof between the floors
                p.set(xx, y, c)
            for k in range(3):          # the tiled roof, overhanging
                p.set(xx, base - h - k, roof if k else mix(roof, (20, 20, 30), .5))
        for k in range(3): p.set(x - 1, base - h - 1 + k // 2, roof); p.set(x + w, base - h - 1 + k // 2, roof)
        if rnd.random() < .4:          # a red lantern by the door
            lx = x + w // 2; p.set(lx, base - 4, (230, 60, 50)); p.set(lx, base - 3, (230, 60, 50)); p.set(lx, base - 5, (60, 40, 40))
        x += w + 1

def garden():
    p = Pic()
    top = lambda x: back_edge(x, SKY + 3, 6, 11)
    # Far mountains, hazy, with one snow-capped peak.
    far = [(196, 186, 220), (176, 168, 206), (156, 150, 192)]
    fuji = 900
    for x in range(W):
        m = 16 + int(fbm(x / 80, 3) * 18)
        d = abs(x - fuji)
        peak = 3 + int(d * .42) if d < 110 else 99
        yt = min(m, peak)
        for y in range(yt, top(x)):
            t = (y - yt) / max(1, 56 - yt)
            c = ramp(far, t, x, y)
            if peak <= m and y < 3 + 12 + int(noise(x / 3, 7) * 4) and d < 110: c = (248, 248, 252) if (x - fuji) < 3 else (216, 220, 238)
            p.set(x, y, c)
    city(p, top)
    torii(p, 1180, 58)
    # Cherry trees, behind the grass edge.
    for i, x in enumerate([90, 430, 760, 1010, 1320]):
        blossom_tree(p, x, top(x) + 6, 40 + hsh(i, 2) * 8, i + 4, lean=(hsh(i, 3) - .5) * .4)
    # Trimmed shrubs (azaleas and boxwood) along the back.
    for i in range(40):
        x = int((i + hsh(i, 21) * .8) * W / 40); r = 4 + hsh(i, 22) * 3
        pink = hsh(i, 23) < .35
        cols = [(255, 176, 204), (236, 118, 164), (186, 74, 124)] if pink else [(128, 186, 96), (88, 148, 74), (56, 108, 58)]
        ellipse_fill(p, x, top(x) + 1, r, r * .65, lambda t, x, y, c=cols: ramp(c, t, x, y), outline=(46, 80, 46) if not pink else (150, 60, 100))
    # The grass, a gravel path, and the pond's stone edge.
    g = [(150, 196, 104), (128, 180, 92), (108, 162, 82), (90, 144, 74), (76, 126, 68)]
    for x in range(W):
        t0, b = top(x), shore_edge(x, 13)
        for y in range(t0, b):
            v = turf(x, y, 30) * .85 + (y - t0) / max(1, b - t0) * .3 - .1
            p.set(x, y, ramp(g, min(1, v), x, y))
        p.set(x, t0, (70, 120, 62)); p.set(x, t0 + 1, g[0])
        if hsh(x, 31) > .7: p.set(x, t0 - 1, (70, 120, 62))
        # the edge of the pond: rounded grey stones, then wet stone under the water
        for y in range(b, H):
            if y < SHORE + 1: c = ramp([(214, 212, 204), (186, 184, 176), (148, 148, 144)], (y - b) / max(1, SHORE + 1 - b), x, y)
            else: c = ramp([(120, 150, 144), (96, 128, 124), (80, 110, 110)], (y - SHORE) / 14, x, y)
            p.set(x, y, c)
    for i in range(W // 9):          # the stones themselves
        x = int(i * 9 + hsh(i, 41) * 4); b = shore_edge(x, 13)
        ellipse_fill(p, x, b + 4 + hsh(i, 42) * 3, 4 + hsh(i, 43) * 2, 2.6, lambda t, x, y: ramp([(228, 226, 220), (192, 190, 184), (150, 150, 146)], t, x, y), outline=(98, 98, 100))
    # A raked gravel path wandering down to the water.
    for x0 in (520, 1240):
        for y in range(top(x0) + 2, shore_edge(x0, 13) + 1):
            k = (y - top(x0)) / 50
            cx = x0 + int(math.sin(k * 3) * 26 + k * 40); half = 6 + int(k * 6)
            for x in range(cx - half, cx + half + 1):
                edge = abs(x - cx) >= half - 1
                p.set(x, y, (150, 140, 120) if edge else (226, 218, 196) if (x + y) % 5 else (204, 194, 170))
    tufts(p, top, lambda x: shore_edge(x, 13), [(80, 132, 70), (96, 150, 78)], 900, 8)
    lantern(p, 470, top(470) + 16); lantern(p, 1100, top(1100) + 14)
    # Petals on the grass, and little flowers.
    rnd = random.Random(5)
    for i in range(500):
        x = rnd.randrange(W); y = rnd.randrange(top(x) + 3, shore_edge(x, 13) - 1)
        if p.get(x, y) is not None and p.a[y, x, 1] > 150: p.set(x, y, rnd.choice([PINK[1], PINK[2], (255, 255, 255)]))
    return p

# ---------------------------------------------------------------- the Arctic, under the northern lights

SNOW = [(255, 255, 255), (236, 244, 252), (214, 228, 244), (190, 208, 232), (160, 182, 214)]

def pine(p, cx, base, h, seed, far=False):
    """A spruce with snow lying on its branches."""
    dark = [(44, 84, 70), (30, 64, 56), (20, 46, 42)] if not far else [(120, 150, 158), (104, 136, 146), (92, 122, 134)]
    snow = SNOW[1] if not far else (220, 232, 242)
    for k in range(3): p.set(cx, base - k, (80, 58, 46) if not far else (110, 116, 126))
    tiers = max(3, int(h / 5))
    for t in range(tiers):
        y0 = base - 3 - t * (h - 4) / tiers; half = (tiers - t) * h / tiers * .42 + 1
        rows = int((h - 4) / tiers) + 2
        for r in range(rows):
            y = int(y0 - r); w = half * (r + 1) / rows
            for x in range(int(cx - w), int(cx + w) + 1):
                d = (x - cx) / max(1, w)
                p.set(x, y, dark[0] if d < -.3 else dark[1] if d < .4 else dark[2])
            # snow on the tops of the branches
            if r >= rows - 2:
                for x in range(int(cx - w * .9), int(cx + w * .6) + 1):
                    if hsh(x, y + seed) > .25: p.set(x, y, snow)
    p.set(cx, base - h, snow); p.set(cx, base - h - 1, snow)

def igloo(p, cx, base, r=46):
    """A real one, big enough to walk into: rings of snow blocks that shrink towards the top, a tunnel to the door, light inside."""
    tall = r * 1.12; line = (96, 124, 170); rows = 8
    for x in range(cx - r - 16, cx + r + 34):          # its shadow, and snow banked up against the foot of it
        for y in range(base - 3, base + 6):
            if ((x - cx - 8) / (r + 24)) ** 2 + ((y - base - 1) / 5) ** 2 <= 1: p.set(x, y, mix(SNOW[2], (150, 178, 216), .5))
    for y in range(int(base - tall), base + 1):
        up = min(1, (base - y) / tall); half = r * math.sqrt(max(0, 1 - up * up))
        ang = math.asin(up) / (math.pi / 2); row = int(ang * rows); edge = ang * rows - row
        for x in range(int(cx - half), int(cx + half) + 1):
            u = (x - cx) / max(1, half); lon = math.asin(max(-1, min(1, u))) / math.pi + .5          # round the dome, so the blocks narrow at the sides
            n = max(3, int(13 * math.cos(ang * math.pi / 2)) + 1); b = lon * n + (row % 2) * .5; k = b - math.floor(b); tone = hsh(int(b) + row * 31, 77)
            t = .36 + u * .30 - up * .22 + (tone - .5) * .20
            c = ramp([(255, 255, 255), (238, 245, 253), (212, 228, 246), (178, 202, 232), (144, 174, 214)], min(1, max(0, t)), x, y)
            if edge < .16 or k < .075: c = mix(c, line, .55)
            elif edge > .86 or k > .93: c = mix(c, (255, 255, 255), .5)
            if abs(u) > .975 or up > .985: c = line
            p.set(x, y, c)
    dx0, dr, dh = cx + 21, 19, 30          # the tunnel in front, seen a little from the side
    for y in range(base - dh - 1, base + 4):
        for x in range(dx0 - dr - 1, dx0 + dr + 13):
            for back, q in ((True, (x - dx0 - 8) / dr), (False, (x - dx0) / dr)):
                v = (base + 3 - y) / (dh + 3)
                if q * q + v * v > 1: continue
                if back: c = mix((186, 208, 236), line, .55 if (base - y) % 8 == 0 else .12)
                else:
                    d = math.sqrt(q * q + v * v); a = math.atan2(v, q) * 3.2
                    c = line if d > .96 or abs(a - round(a)) < .07 and d > .68 else ramp([(255, 255, 255), (232, 241, 251), (200, 219, 242)], min(1, max(0, .3 + q * .4)), x, y)
                    if d < .68: c = line if d > .63 else ramp([(255, 226, 150), (246, 176, 92), (176, 104, 74), (92, 62, 84)], min(1, max(0, (1 - v) * -.2 + d * 1.35 - .05)), x, y)          # warm light from inside
                p.set(x, y, c)
    for i in range(6):          # light on the snow by the door
        for x in range(dx0 - 11 - i, dx0 + 12 + i):
            if (x + i) % 2 == 0 and p.solid(x, base + 4 + i): p.set(x, base + 4 + i, mix((255, 222, 160), SNOW[1], i / 6))
    for x in range(cx - r - 8, cx + r + 6):          # drifts
        if dx0 - dr - 2 < x < dx0 + dr + 10: continue
        for k in range(int(2 + 3 * noise(x / 7, 88))): p.set(x, base + 2 - k, SNOW[0] if k > 1 else SNOW[1])

def arctic():
    p = Pic()
    top = lambda x: back_edge(x, SKY + 3, 5, 31)
    # A night sky behind the lights: deep blue, fading out at the top so it melts into the desktop.
    for x in range(W):
        for y in range(0, 48):
            t = y / 47
            p.set(x, y, mix((22, 30, 70), (40, 58, 108), t), min(1, t * 1.6) * .92)
            if hsh(x * 7 + y, 51) > .994 and y > 8: p.set(x, y, (255, 255, 240), .9)          # a few stars
    # The northern lights: bright green curtains with pink tops, rippling across the sky.
    for x in range(W):
        band = fbm(x / 110, 33)
        for layer, (off, amp, per, bright) in enumerate(((4, 6, 64, 1.0), (13, 5, 41, .75))):
            base = off + math.sin(x / per + layer) * amp + (band - .5) * 8          # where the curtain hangs from
            length = 22 + band * 12 + math.sin(x / 23 + layer * 2) * 4
            streak = .45 + .55 * noise(x / 1.6 + layer * 50, 34 + layer) ** 1.3
            for y in range(max(0, int(base)), min(46, int(base + length))):
                k = (y - base) / length          # 0 at the top of the curtain, 1 at the bottom
                a = (1 - k) ** .6 * min(1, k * 6 + .25) * streak * bright
                if k > .82: a *= (1 - k) / .18          # the bottom edge is sharp but soft
                if a <= .05: continue
                c = mix((236, 120, 220), (90, 255, 160), min(1, k * 3)) if k < .33 else mix((90, 255, 160), (190, 255, 210), (k - .33) * 1.2)
                if k > .74: c = (210, 255, 230)          # the glowing lower hem
                p.set(x, y, mix(tuple(int(v) for v in p.a[y, x, :3]), c, min(1, a)), 1.0 if p.a[y, x, 3] > 0 else min(1, a))
    # Snowy mountains.
    for x in range(W):
        def ridge(xx):
            ph = xx / 52 + fbm(xx / 140, 35) * 4          # peaks of different widths
            i = math.floor(ph); tri = abs((ph - i) * 2 - 1)
            return 24 + (1 - (1 - tri) * (.55 + hsh(i, 39) * .6)) * 22 + fbm(xx / 25, 36) * 5          # and heights
        m = int(ridge(x)); slope = ridge(x + 1) - ridge(x - 1)
        for y in range(m, top(x)):
            lit = slope > 0          # the left-facing slopes catch the light
            shade = (.05 if lit else .55) + (y - m) / 70 + (noise2(x / 10, y / 6, 37) - .5) * .25
            c = ramp(SNOW[1:], min(1, max(0, shade)), x, y)
            if not lit and noise2(x / 2, y / 6, 38) > .7 and y > m + 2: c = (96, 110, 140)      # rock showing in the shadow
            p.set(x, y, c)
        p.set(x, m, SNOW[0])
    # A forest of snowy pines: far ones pale, near ones dark.
    for i in range(110):
        x = int(hsh(i, 41) * W); pine(p, x, top(x) - 2, 8 + hsh(i, 42) * 6, i, far=True)
    for i in range(36):
        x = int((i + hsh(i, 43) * .8) * W / 36)
        if 350 < x < 500: continue          # the igloo stands here
        pine(p, x, top(x) + 4, 20 + hsh(i, 44) * 16, i)
    # The snowfield, soft blue in its hollows, sparkling.
    for x in range(W):
        t0, b = top(x), shore_edge(x, 37)
        for y in range(t0, b):
            v = turf(x, y, 50) * .7 + (y - t0) / max(1, b - t0) * .2
            p.set(x, y, ramp(SNOW[:4], min(1, max(0, v - .15)), x, y))
        # The ice shelf: a white lip, a cracked blue face, icicles, then blue ice under the water.
        for y in range(b, H):
            if y <= SHORE:
                k = (y - b) / max(1, SHORE - b)
                c = ramp([(196, 232, 248), (160, 212, 238), (124, 186, 224)], k, x, y)
                if y < b + 2: c = SNOW[0]
                elif y == b + 2: c = (120, 170, 214)
                if (x % 37 == 0 or x % 53 == 0) and y > b + 2: c = (110, 168, 212)      # cracks down the ice face
            else: c = ramp([(100, 160, 206), (80, 136, 186), (64, 116, 170)], (y - SHORE) / 14, x, y)
            p.set(x, y, c)
        if hsh(x, 39) > .8:
            for k in range(1 + int(hsh(x, 40) * 4)): p.set(x, SHORE + 1 + k, (230, 246, 255))
    rnd = random.Random(7)
    for _ in range(160):          # sparkles in the snow
        x = rnd.randrange(W); y = rnd.randrange(top(x) + 2, shore_edge(x, 37) - 1); p.set(x, y, (255, 255, 255))
    for i in range(14):          # blue drifts in the snow
        x0 = hsh(i, 48) * W; y0 = 70 + hsh(i, 49) * 22
        for x in range(int(x0) - 40, int(x0) + 41):
            y = int(y0 + math.sin((x - x0) / 40 * math.pi) * -3)
            if 0 <= x < W and top(x) + 2 < y < shore_edge(x, 37) - 2:
                for k in range(3): p.set(x, y + k, SNOW[3] if k == 0 else SNOW[2])
    for i in range(W // 90):          # rocks peeking out
        x = int((i + hsh(i, 45)) * 90); y = top(x) + 8 + int(hsh(i, 46) * 20)
        ellipse_fill(p, x, y, 3 + hsh(i, 47) * 3, 2, lambda t, x, y: ramp([(120, 126, 140), (90, 96, 112), (66, 70, 86)], t, x, y), outline=(46, 50, 64))
        for xx in range(x - 3, x + 3): p.set(xx, y - 2, SNOW[0])
    igloo(p, 418, top(418) + 33)
    return p

if __name__ == '__main__':
    import os; os.makedirs(OUT, exist_ok=True)
    for name, f in [('garden', garden), ('arctic', arctic)]: f().save(OUT + name + '-land.png'); print(name)
