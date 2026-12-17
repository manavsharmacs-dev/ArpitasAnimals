"""
Makes Arpita's pictures from the drawings in mac/tools/arpita-art/, in the same style as Manav's.
Run: python3 tools/arpita_art.py   ->  mac/art/arpita-fine/<outfit>-<clip>.png (240x200 cells, the Mac),
     src/App/Art/arpita/<outfit>-<clip>.png and arpita.json (the same at 120x100, Windows), arpita-art/preview.png

She is the same person in every outfit: the head, face, hair and earrings always come from one drawing (MASTER), every
drawing is brought to the same head size and height, and her gold necklace is always there. The check at the end fails
if she changed anywhere. The drawings have big square pixels; smooth() rounds them off so her lines are as fine as his.
To add an outfit: put its drawing in arpita-art/, add it to RAW (where her chin and neck are, and her arms), then add
its name to ArpitaArt.looks in mac/Sources/ArpitaArt.swift. RECOLORED outfits are other ones in new colours.
"""
import json
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import gaussian_filter, binary_dilation, binary_erosion
from manav_art import dive_gear, half, ramp, lum

ROOT = Path(__file__).resolve().parent.parent
SRC, OUT = ROOT / "mac" / "tools" / "arpita-art", ROOT / "src" / "App" / "Art" / "arpita"
FINE = ROOT / "mac" / "art" / "arpita-fine"
W, H, TOP, TALL, FEET = 240, 200, 8, 184, 191
N, CHIN, WIDE, NECK = 1400, 340, 1100, 560        # the space everything is brought to: height, her chin, width, middle of her neck
SLIM = 0.86                                       # how much narrower her body is than in the drawings
MASTER = "denim-tank"
LINE = (30, 16, 14, 255); SKIN = (240, 158, 100, 255); SKIN_D = (204, 112, 66, 255); GOLD = (250, 192, 56, 255)
# box in the drawing; then, with the drawing 1400 tall: chin, middle of the neck, her arm on the right, its shoulder, her arm on the left, its shoulder
RAW = {
    "denim-tank": ((240, 95, 726, 1488), 335, 287, [(375, 395), (410, 400), (418, 470), (430, 520), (440, 600), (455, 650), (495, 690), (495, 860), (400, 860), (400, 720), (382, 640), (364, 560), (366, 470)], (392, 430),
                   [(148, 482), (175, 540), (178, 600), (156, 700), (160, 780), (156, 862), (66, 862), (66, 700), (95, 655), (110, 600), (130, 520)], (160, 470)),
    "gray-sweats": ((229, 48, 776, 1500), 360, 307, [(400, 430), (430, 480), (445, 550), (480, 590), (535, 650), (535, 810), (490, 900), (418, 900), (410, 810), (425, 690), (405, 600), (398, 470)], (425, 500),
                    [(140, 545), (172, 610), (182, 680), (174, 800), (152, 898), (85, 898), (60, 800), (60, 690), (95, 640), (118, 590)], (165, 520)),
    "lavender-hoodie": ((234, 111, 760, 1486), 370, 312, [(412, 480), (445, 470), (470, 560), (515, 630), (535, 690), (512, 915), (434, 915), (434, 765), (447, 715), (432, 590)], (438, 530),
                        [(170, 490), (205, 550), (203, 735), (190, 775), (182, 912), (80, 912), (80, 690), (98, 615), (130, 550)], (175, 530)),
    "charcoal-hoodie": ((252, 110, 756, 1466), 340, 285, [(395, 480), (440, 480), (470, 590), (525, 660), (525, 750), (508, 820), (492, 915), (410, 915), (408, 780), (425, 740), (403, 640)], (425, 530),
                        [(110, 590), (158, 600), (163, 700), (158, 790), (160, 935), (80, 935), (38, 740), (38, 655), (62, 600)], (145, 530)),
    "traditional": ((437, 141, 899, 1047), 475, 411, None, (540, 640), [(215, 665), (235, 735), (262, 770), (242, 870), (235, 930), (220, 1025), (115, 1025), (130, 855), (155, 800), (178, 745)], (235, 660)),
}
RECOLORED = {"red-heart": "gray-sweats", "slate-hoodie": "lavender-hoodie"}
LOOKS = ["red-heart", "denim-tank", "slate-hoodie", "charcoal-hoodie", "gray-sweats", "lavender-hoodie", "traditional"]
# sleeve: base and light (bare arms have none)
SLEEVE = {"red-heart": ((190, 30, 48, 255), (224, 62, 78, 255)), "slate-hoodie": ((96, 128, 148, 255), (134, 164, 182, 255)), "lavender-hoodie": ((165, 128, 160, 255), (192, 158, 186, 255)),
          "gray-sweats": ((182, 172, 176, 255), (208, 200, 202, 255)), "charcoal-hoodie": ((56, 46, 52, 255), (88, 76, 84, 255))}

def warp(name, x, y):
    """Where a point of the drawing goes: same head size for all, the body slimmer below her chin."""
    _, chin, neck, *_ = RAW[name]; k = CHIN / chin
    yy = y * k if y < chin else CHIN + (y - chin) * (N - CHIN) / (N - chin)
    return NECK + (x - neck) * k * slim(name, yy), yy

def slim(name, yy):
    t = min(max((yy - CHIN) / 130, 0), 1); t = t * t * (3 - 2 * t)
    return 1 + t * ((SLIM if name != "traditional" else 0.94) - 1)

def load(name):
    box, chin, neck, *_ = RAW[name]; im = Image.open(SRC / f"{name}.png").convert("RGBA").crop(box)
    a = np.array(im.resize((round(im.width * N / im.height), N), Image.BICUBIC)); out = np.zeros((N, WIDE, 4), "uint8"); k = CHIN / chin
    for yy in range(N):
        y = yy / k if yy < CHIN else chin + (yy - CHIN) * (N - chin) / (N - CHIN)
        xs = np.round(neck + (np.arange(WIDE) - NECK) / (k * slim(name, yy))).astype(int); ok = (xs >= 0) & (xs < a.shape[1])
        out[yy, ok] = a[min(int(round(y)), N - 1), xs[ok]]
    out[out[..., 3] < 128] = 0; out[out[..., 3] > 0, 3] = 255
    return out

def recolor(a, name):
    """The same clothes in other colours."""
    v = lum(a.astype(float)); rows = np.arange(N)[:, None]; r, g, b = (a[..., i].astype(int) for i in range(3)); on = a[..., 3] > 0
    skin = (r > b + 55) & (r > 110); cream = v > 222
    if name == "red-heart":
        waist = round(warp("gray-sweats", 0, 792)[1]); grey = on & ~skin & ~cream & (np.maximum(np.maximum(r, g), b) - np.minimum(np.minimum(r, g), b) < 34) & (v > 46) & (rows > CHIN + 45) & ~((r - g > 9) & (v < 82))
        top = grey & (rows < waist); a[top, :3] = ramp(v, 60, 190, (110, 10, 28), (214, 40, 58))[top]
        low = grey & (rows >= waist) & (rows < round(warp("gray-sweats", 0, 1285)[1])); a[low, :3] = ramp(v, 60, 190, (30, 30, 36), (72, 72, 82))[low]
        im = Image.fromarray(a, "RGBA"); d = ImageDraw.Draw(im); cx, cy, s = NECK + 8, 590, 62
        pts = [(cx + s * 16 * np.sin(t) ** 3 / 16, cy - s * (13 * np.cos(t) - 5 * np.cos(2 * t) - 2 * np.cos(3 * t) - np.cos(4 * t)) / 15) for t in np.linspace(0, 2 * np.pi, 80)]
        d.polygon(pts, fill=(252, 244, 238, 255)); return np.array(im)
    purple = on & ~skin & (r > g + 8) & (b > g + 8) & (v > 60); a[purple, :3] = ramp(v, 70, 160, (50, 72, 90), (124, 158, 180))[purple]
    return a

KEEP = [(250, 192, 56), (196, 134, 24), (146, 40, 28), (240, 158, 100), (204, 112, 66), (252, 248, 242), (30, 16, 14)]     # gold, lips, skin, whites of her eyes, lines
def smooth(a):
    """Rounds off the drawing's square pixels: every colour becomes a soft blob and the strongest one wins."""
    on = a[..., 3] > 0; flat = Image.fromarray(np.where(on[..., None], a[..., :3], 255).astype("uint8"), "RGB").quantize(26, Image.MEDIANCUT, dither=0)
    pal = np.vstack([np.array(flat.getpalette()[:78]).reshape(-1, 3), KEEP]).astype("float32")
    idx = np.zeros(on.shape, int); near = np.full(on.shape, 1e9, "float32")
    for i, p in enumerate(pal):
        d = ((a[..., :3].astype("float32") - p) ** 2).sum(-1)
        if tuple(p) == KEEP[2]: d[CHIN:] = 1e9        # the colour of her lips is for her lips
        up = d < near; near[up] = d[up]; idx[up] = i
    best = gaussian_filter((~on).astype("float32"), 8); who = np.full(on.shape, -1)
    for i in range(len(pal)):
        m = on & (idx == i)
        if not m.any(): continue
        g = gaussian_filter(m.astype("float32"), 6.5); red, green, blue = pal[i]
        if (red > 170 and green > 110 and blue < 90) or (green < 60 and 100 < red < 190): g *= 1.35      # her jewellery and lips are small: don't lose them
        up = g > best; best[up] = g[up]; who[up] = i
    ok = (gaussian_filter(on.astype("float32"), 8) > 0.5) & (who >= 0)
    out = np.zeros_like(a); out[ok, :3] = pal[who[ok]].astype("uint8"); out[ok, 3] = 255
    out[~binary_erosion(ok, iterations=2)] = 0
    return out

def standing(name):
    base = RECOLORED.get(name, name); a = load(base)
    if name in RECOLORED: a = recolor(a, name)
    a[:CHIN + 8] = load(MASTER)[:CHIN + 8]
    return Image.fromarray(smooth(a), "RGBA")

# ---------------------------------------------------------------- poses

def without(im, name, shape, edge):
    """Takes an arm away and closes her side with a line."""
    m = Image.new("L", im.size); ImageDraw.Draw(m).polygon(shape, fill=255); body = im.copy(); body.paste((0, 0, 0, 0), (0, 0), m)
    if not edge: return body
    hole = Image.new("L", im.size); ImageDraw.Draw(hole).line(edge, fill=255, width=13, joint="curve")
    near = np.array(im)[..., 3] > 0; body.paste(LINE, (0, 0), Image.fromarray((np.array(hole) * near).astype("uint8"))); return body

def outlined(pic, n=6):
    a = np.array(pic)[..., 3] > 128; out = Image.new("RGBA", pic.size); out.paste(LINE, (0, 0), Image.fromarray((binary_dilation(a, iterations=n) * 255).astype("uint8"))); out.alpha_composite(pic); return out

def limb(size, pts, widths, colors):
    """Round-ended pieces of arm: between each two points, this wide, (base, light)."""
    im = Image.new("RGBA", size); d = ImageDraw.Draw(im)
    for (p, q), w, (c, l) in zip(zip(pts, pts[1:]), widths, colors):
        d.line([p, q], fill=c, width=w)
        for x, y in (p, q): d.ellipse((x - w / 2, y - w / 2, x + w / 2, y + w / 2), fill=c)
        d.line([(p[0] + w * .2, p[1] - w * .12), (q[0] + w * .2, q[1] - w * .12)], fill=l, width=max(6, w // 5))
    return im

def arms(name):
    base = RECOLORED.get(name, name); _, _, _, far, fs, near, ns = RAW[base]; w = lambda ps: [warp(base, *p) for p in ps]
    return base, w(far) if far else None, warp(base, *fs), w(near), warp(base, *ns)

BARE = ((240, 158, 100, 255), (252, 186, 132, 255))
def reach(im, name, angle=74):
    """Her arm out in front: to pet someone, carry them, or hold on to a fin."""
    base, far, (px, py), _, _ = arms(name)
    if far is None:          # under her dupatta: a bare arm with bangles
        t = np.radians(90 - angle); q = (px + np.cos(t) * 300, py + np.sin(t) * 300); u = lambda k: (px + (q[0] - px) * k, py + (q[1] - py) * k)
        arm = limb(im.size, [(px, py), u(.55), u(1)], [58, 48], [BARE, BARE]); d = ImageDraw.Draw(arm); n = (-np.sin(t), np.cos(t))
        for k in (.72, .8): x, y = u(k); d.line([(x - n[0] * 28, y - n[1] * 28), (x + n[0] * 28, y + n[1] * 28)], fill=GOLD, width=13)
        out = im.copy(); out.alpha_composite(outlined(arm)); return out
    m = Image.new("L", im.size); ImageDraw.Draw(m).polygon(far, fill=255); arm = Image.new("RGBA", im.size); arm.paste(im, (0, 0), m)
    k = {"denim-tank": 8}.get(base, {"gray-sweats": 6, "lavender-hoodie": 5, "charcoal-hoodie": 7}.get(base)); side = far[k:] + far[:1]
    out = without(im, name, far, side); arm = arm.transform(im.size, Image.AFFINE, (1, 0, 0, 0, 1 / .92, py - py / .92), Image.BICUBIC).rotate(angle, Image.BICUBIC, center=(px + 8, py + 6))
    out.alpha_composite(outlined(arm, 5)); return out

def cuddle(im, name, up=0):
    """Both fists by her cheeks: she can't take how cute it is."""
    base, far, (fx, fy), near, (nx, ny) = arms(name); out = im
    if far: out = without(out, name, far, [])
    out = without(out, name, near, []); s = SLEEVE.get(name, BARE)
    for side, x, y in ((-1, nx, ny), (1, fx, fy)):
        elbow, fist = (NECK + side * 128, 640 - up), (NECK + side * 92, 415 - up); wrist = (NECK + side * 98, 462 - up)
        arm = limb(im.size, [(x, y + 20), elbow, wrist, fist], [60, 56, 46], [s, s, BARE]); d = ImageDraw.Draw(arm)
        d.ellipse((fist[0] - 33, fist[1] - 36, fist[0] + 33, fist[1] + 30), fill=BARE[0]); d.line([(fist[0] - 18, fist[1] - 4), (fist[0] + 18, fist[1] - 4)], fill=SKIN_D, width=8)
        d.line([(wrist[0] - 24, wrist[1]), (wrist[0] + 24, wrist[1])], fill=GOLD, width=14); out = out.copy(); out.alpha_composite(outlined(arm))
    return out

# where each outfit's trousers may start moving, and the line between the legs
LEGS = {"denim-tank": (868, 1040, [(290, 868), (262, 1100), (246, 1300), (246, 1400)]), "gray-sweats": (905, 1150, [(280, 905), (262, 1050), (253, 1200), (256, 1400)]),
        "lavender-hoodie": (918, 1130, [(290, 918), (284, 1130), (287, 1400)]), "charcoal-hoodie": (938, 1060, [(290, 938), (272, 1120), (257, 1400)]), "traditional": (1322, 1322, [(390, 1322), (390, 1400)])}
def step(im, name, left, right, up_l=0, up_r=0):
    """Swings each leg from the hip; `left` and `right` are how far its foot goes forward."""
    base = RECOLORED.get(name, name); cut, crotch, mids = LEGS[base]; pts = [warp(base, *p) for p in mids]; cut, crotch = (round(warp(base, 0, v)[1]) for v in (cut, crotch))
    a = np.array(im); out = a.copy(); out[cut:] = 0
    if base == "traditional": left, right = left // 3, right // 3
    mid = np.interp(np.arange(N), [p[1] for p in pts], [p[0] for p in pts]).round().astype(int); grow = lambda y: 1 if base == "traditional" else (y - cut) / (N - cut)
    for shift, up, far in ((right, up_r, True), (left, up_l, False)):
        for y in range(cut, N):
            s = round(shift * grow(y)); yy = max(cut, y - round(up * max(0, (y - crotch) / max(1, N - crotch))))
            lo, hi = (mid[y], WIDE) if far else (0, mid[y]); xs = np.where(a[y, lo:hi, 3] > 0)[0] + lo; out[yy, xs + s] = a[y, xs]
    for y in range(cut, crotch):          # close the gap that opens above her knees
        l, r = mid[y] + round(left * grow(y)), mid[y] + round(right * grow(y))
        if r > l: out[y, l - 4:r + 4] = LINE if r - l < 14 else a[y, mid[y] - 24]
    if base == "traditional": out[cut - 30:cut][a[cut - 30:cut, :, 3] > 0] = a[cut - 30:cut][a[cut - 30:cut, :, 3] > 0]
    return Image.fromarray(out, "RGBA")

def sit(im, name):
    """On Teddy's back: her legs hang down in front of him, the thigh forward and the knee bent. Her middle stays where it was."""
    base = RECOLORED.get(name, name); cut, _, mids = LEGS[base]; pts = [warp(base, *p) for p in mids]; dress = base == "traditional"
    cut = round(warp(base, 0, 880 if dress else cut)[1]); knee = cut + round((N - cut) * 0.50); a = np.array(im); body = a.copy(); body[cut:] = 0; leg = a.copy(); leg[:cut - 20] = 0
    if not dress:          # only the leg that's nearer to us
        mid = np.interp(np.arange(N), [p[1] for p in pts], [p[0] for p in pts]).round().astype(int)
        for y in range(N): leg[y, mid[y] + 3:] = 0
    hipx = np.where(a[cut + 10, :, 3] > 0)[0]; hx = (hipx.min() + hipx.max()) / 2 + (0 if dress else -8)
    legx = np.where(leg[knee, :, 3] > 0)[0]; kx = (legx.min() + legx.max()) / 2; turn = np.radians(58 if dress else 62); size = im.size
    thigh = leg.copy(); thigh[knee + 26:] = 0; shin = leg.copy(); shin[:knee - 26] = 0; long = (knee - cut) * 0.86; seat = (hx, cut + 18)
    kn = (seat[0] + long * np.sin(turn), seat[1] + long * np.cos(turn)); top = np.where(leg[cut + 4, :, 3] > 0)[0]; tx = (top.min() + top.max()) / 2
    th = Image.fromarray(thigh, "RGBA").rotate(np.degrees(turn), Image.NEAREST, center=(tx, cut), translate=(round(seat[0] - tx), round(seat[1] - cut)))
    sh = Image.fromarray(shin, "RGBA").rotate(-9, Image.NEAREST, center=(kx, knee), translate=(round(kn[0] - kx), round(kn[1] - knee)))
    out = Image.new("RGBA", size)
    for piece in (sh, th): out.alpha_composite(outlined(piece, 5))
    out.alpha_composite(Image.fromarray(body, "RGBA")); return out

# ---------------------------------------------------------------- her face (in the finished cell)

EX, EY, CHIN_ROW = 125, 38, 52       # between her eyes; last row of her head
def stamp(im, x, y, rows, colors):
    for j, row in enumerate(rows):
        for i, ch in enumerate(row):
            if ch in colors: im.putpixel((x + i, y + j), colors[ch])

def face(im, mood):
    if mood == "open": return im
    im = im.copy(); d = ImageDraw.Draw(im); skin = (240, 158, 100, 255); ink = {"k": LINE}
    d.rectangle((111, 33, 122, 43), fill=skin); d.rectangle((129, 33, 138, 42), fill=skin)
    if mood == "blink":
        stamp(im, 111, 39, ("k..........k", ".kkkkkkkkkk.", "..kkkkkkkk.."), ink); stamp(im, 130, 38, ("k.......k", ".kkkkkkk.", "..kkkkk.."), ink); return im
    if mood == "love":
        c = {"r": (226, 38, 66, 255), "h": (255, 190, 200, 255), "d": (158, 16, 42, 255)}
        big = (".rrr...rrr.", "rhhrr.rrrrr", "rhhrrrrrrrr", "rhrrrrrrrrd", ".rrrrrrrrd.", "..rrrrrrd..", "...rrrrd...", "....rrd....", ".....d.....")
        stamp(im, 111, 34, big, c); stamp(im, 128, 33, big, c)
    else: stamp(im, 111, 36, ("...kkkkk...", "..kkkkkkk..", ".kk.....kk.", "kk.......kk"), ink); stamp(im, 129, 35, ("..kkkkk..", ".kkkkkkk.", "kk.....kk", "k.......k"), ink)
    d.rectangle((119, 44, 134, 50), fill=skin)
    stamp(im, 121, 44, ("mwwwwwwwwwm", "mwwwwwwwwwm", "mmmmmmmmmmm", ".mmttttttm.", "..mttttm...", "...mmmm...."), {"m": (110, 22, 30, 255), "w": (255, 250, 240, 255), "t": (226, 92, 100, 255)})
    for x, y in ((113, 43), (115, 43), (114, 44), (116, 44), (112, 44), (135, 42), (137, 42), (136, 43), (134, 43), (138, 43)): im.putpixel((x, y), (238, 120, 100, 255))
    return im

def scuba(im): return dive_gear(im, EX, EY, 16, 177, 192, (126, 49), 60, strap=25, tank_x=90)

def moved(im, dx, dy): o = Image.new("RGBA", im.size); o.paste(im, (dx, dy)); return o

def small(im):
    h = TALL; w = round(WIDE * TALL / N); a = np.array(im).astype(float); a[..., :3] *= a[..., 3:] / 255
    p = np.stack([np.array(Image.fromarray(a[..., k].astype("float32"), "F").resize((w, h), Image.BOX)) for k in range(4)], -1)
    on = p[..., 3] > 120; p[..., :3] = np.where(on[..., None], p[..., :3] / np.maximum(p[..., 3:], 1) * 255, 0); p[..., 3] = on * 255
    out = Image.new("RGBA", (W, H)); out.paste(Image.fromarray(np.clip(p, 0, 255).astype("uint8"), "RGBA"), (122 - round(NECK * TALL / N), TOP)); return out

gold = lambda p: p[0] > 180 and 110 < p[1] < 215 and p[2] < 95 and p[1] - p[2] > 70
def main():
    OUT.mkdir(parents=True, exist_ok=True); FINE.mkdir(parents=True, exist_ok=True); master = small(standing(MASTER)); head = master.crop((0, 0, W, CHIN_ROW)); look = Image.new("RGBA", (180 * 2 * len(LOOKS), H * 2), (213, 222, 228, 255))
    def done(pic, mood="open"):
        c = small(pic); over = c.crop((0, 0, W, CHIN_ROW)); c.paste((0, 0, 0, 0), (0, 0, W, CHIN_ROW)); c.paste(head, (0, 0))
        if n == "charcoal-hoodie":                # her necklace gets lost on this one: the same one again
            for y in range(CHIN_ROW, 72):
                for x in range(110, 136):
                    if gold(master.getpixel((x, y))): c.putpixel((x, y), master.getpixel((x, y)))
        return face(c, mood)
    secs = {"idle": 0.35, "walk": 0.15, "pet": 0.3, "carry": 0.15, "love": 0.07, "laugh": 0.14, "swim": 0.17, "ride": 0.3, "saddle": 0.3}; counts = {}
    for i, n in enumerate(LOOKS):
        im = standing(n); still = done(im); s = 52
        strides = [im, step(im, n, s, -s, 0, 12), step(im, n, 6, 0, 0, 26), step(im, n, -s, s, 12, 0)]
        laugh = face(still, "laugh"); fists = []
        for up in (0, 14):                        # her fists are in front of her hair, so they go over the head
            f = cuddle(im, n, up); c = face(done(f), "love"); p = small(f); q = np.array(p); bare = np.array(small(im)); g = np.array(c)
            diff = (q != bare).any(-1) & (q[..., 3] > 0); diff[:CHIN_ROW] &= True; g[diff] = q[diff]; fists.append(Image.fromarray(g, "RGBA"))
        clips = {"idle": [still] * 9 + [face(still, "blink")], "walk": [done(w) for w in strides], "pet": [done(reach(im, n)), done(reach(im, n, 66), "laugh")],
                 "carry": [done(reach(w, n), "laugh") for w in strides], "love": [moved(fists[k % 2], dx, 0) for k, dx in enumerate((0, 2, 0, -2))],
                 "laugh": [moved(laugh, 0, d) for d in (0, -2, 0, -2)], "swim": [scuba(done(w)) for w in (im, step(im, n, 26, -26), im, step(im, n, -26, 26))], "ride": [scuba(done(reach(im, n)))],
                 "saddle": [done(sit(reach(im, n, 62), n), "laugh"), done(sit(reach(im, n, 70), n), "laugh")]}
        for c, frames in clips.items():
            strip = Image.new("RGBA", (W * len(frames), H)); counts[c] = len(frames)
            for k, f in enumerate(frames): strip.paste(f, (k * W, 0))
            strip.save(FINE / f"{n}-{c}.png"); half(strip).save(OUT / f"{n}-{c}.png")
        look.alpha_composite(still.crop((30, 0, 210, H)).resize((360, H * 2), 0), (i * 360, 0))
        # Is she still herself? The same head, the same height, about the same width, and her necklace on.
        for f in [still, *clips["walk"], clips["pet"][0]]: assert f.crop((0, 0, W, 50)).tobytes() == head.crop((0, 0, W, 50)).tobytes(), n + ": her head changed"
        b = still.getbbox(); assert b[1] <= 10 and 189 <= b[3] <= 193 and 54 <= b[2] - b[0] <= 70, f"{n}: wrong size {b}"
        necklace = sum(gold(still.getpixel((x, y))) for y in range(52, 80) for x in range(112, 134)); assert necklace > 14, f"{n}: where's her necklace? {necklace}"
    look.save(SRC / "preview.png")
    # groundY, anchor: as for every animal; "fine": how many times finer than the canvas it's shown on
    (OUT.parent / "arpita.json").write_text(json.dumps({"cellW": W // 2, "cellH": H // 2, "groundY": FEET // 2, "anchorX": W // 4, "fine": 2,
        "outfits": {"default": "red-heart", **{n.replace("-", "_"): n for n in LOOKS if n != "red-heart"}}, "anims": {c: {"frames": counts[c], "seconds": t} for c, t in secs.items()}}, indent=1) + "\n")
    print("Same head, height and build in:", ", ".join(LOOKS))

if __name__ == "__main__": main()
