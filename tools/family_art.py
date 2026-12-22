#!/usr/bin/env python3
"""
Makes Arpita's family (Arpit, Antra, Mama Soni, Papa Soni), her best friends (Diya and Tierra, painted by friends_paint.py) and the flying school bus from the drawings in mac/tools/family-art/.
Run: python3 tools/family_art.py  ->  mac/art/<id>/<outfit>-<clip>.png (240x224 cells, the Mac), src/App/Art/<id>/ and <id>.json
     (the same at 120x112, Windows), mac/art/bus/ and src/App/Art/bus/, and family-art/preview.png

They match Arpita and Manav: everybody's head is brought to the same share of their height as hers (CHIN), bodies are slimmed the
same way, and 'tall' is their height beside hers (184) and Manav's (208): about 3 for every inch. Arpit and Papa are 2 to 3 inches shorter than
Manav, Mama 6 inches, and Antra an inch taller than Mama. Poses move the drawn arm and legs; faces are changed on the
drawing itself, so glasses and beards stay. To change a height, change that and run this again.
"""
import json
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import binary_dilation
from friends_paint import PAINT, paint, rider
from manav_art import dive_gear, half, ramp, lum

ROOT = Path(__file__).resolve().parent.parent
SRC, WIN, MAC = ROOT / "mac" / "tools" / "family-art", ROOT / "src" / "App" / "Art", ROOT / "mac" / "art"
W, H, FLOOR = 240, 224, 216
N, CHIN, WIDE, NECK = 1400, 340, 1500, 640
LINE = (24, 14, 16, 255)

# All in the drawing once it's 1400 tall. arm: its outline (clockwise from the shoulder), how many of those points are its outer side, and the shoulder.
# legs: where they may start moving, where they part, and the line between them. eyes, mouth: boxes. sleeve: to close the gap under long hair.
PEOPLE = {
    "arpit": dict(tall=201, chin=305, neck=245, slim=0.90, skin=(236, 150, 84), stride=56,
        arm=([(345, 400), (374, 440), (398, 560), (418, 650), (418, 740), (403, 785), (403, 852), (345, 852), (345, 775), (360, 740), (356, 645), (336, 590), (332, 500)], 7, (360, 470)),
        legs=(852, 1080, [(246, 852), (236, 950), (215, 1050), (207, 1090), (203, 1200), (206, 1400)]),
        eyes=[(201, 188, 252, 226), (296, 188, 338, 226)], mouth=(270, 262, 25), gear=(268, 203, 15)),
    "antra": dict(tall=193, chin=290, neck=240, slim=0.86, skin=(243, 160, 92), stride=52,
        arm=([(322, 515), (352, 570), (366, 640), (384, 700), (400, 780), (376, 845), (326, 845), (326, 740), (316, 690), (312, 620), (314, 560)], 6, (318, 440)),
        legs=(840, 900, [(205, 840), (197, 900), (180, 1000), (165, 1120), (157, 1250), (173, 1400)]),
        eyes=[(188, 156, 243, 206), (276, 156, 315, 206)], mouth=(262, 250, 25), gear=(262, 182, 15)),
    "mama": dict(tall=190, chin=285, neck=290, slim=0.88, skin=(240, 152, 88), stride=30,
        arm=([(400, 385), (424, 440), (428, 550), (444, 600), (460, 690), (465, 780), (460, 830), (435, 856), (405, 856), (408, 790), (403, 735), (390, 660), (370, 610), (378, 565), (402, 520), (408, 450)], 8, (408, 450)),
        legs=(1104, 1104, [(213, 1104), (213, 1200), (205, 1300), (212, 1400)]),
        eyes=[(232, 148, 296, 192), (322, 148, 366, 192)], mouth=(305, 232, 27), gear=(315, 168, 16)),
    "papa": dict(tall=201, chin=302, neck=285, slim=0.90, skin=(244, 152, 76), stride=54,
        arm=([(398, 400), (418, 425), (438, 560), (454, 640), (464, 700), (467, 770), (460, 872), (384, 872), (388, 820), (402, 782), (396, 740), (386, 690), (378, 640), (392, 560), (392, 480)], 7, (404, 450)),
        legs=(874, 940, [(252, 874), (245, 940), (235, 1000), (222, 1060), (212, 1120), (208, 1250), (214, 1400)]),
        eyes=[(219, 141, 277, 186), (303, 141, 348, 186)], mouth=(290, 229, 27), gear=(292, 165, 15)),
}
PEOPLE["diya"] = dict(PEOPLE["papa"], tall=187, chin=294, neck=275, slim=0.85, skin=(226, 154, 106), stride=50, eyes=[(209, 163, 264, 210), (297, 163, 332, 210)], mouth=(276, 250, 25), gear=(276, 188, 15))
PEOPLE["tierra"] = dict(PEOPLE["arpit"], tall=187, chin=290, neck=271, slim=0.95, skin=(190, 130, 94), stride=44,
    arm=([(x + 42, y) for x, y in PEOPLE["arpit"]["arm"][0]], 7, (402, 470)), legs=(852, 1080, [(281, 852), (271, 950), (248, 1050), (237, 1090), (233, 1200), (236, 1400)]),
    eyes=[(209, 163, 264, 210), (307, 163, 341, 210)], mouth=(277, 250, 26), gear=(273, 188, 15))
# for a raised arm: how much wider than what shows of it, where its colour and its shadow are, how thick it is at the top
FULL = {"arpit": (1.45, (378, 560), (352, 560), 84), "antra": (1.1, (330, 600), (338, 640), 54), "mama": (1.45, (408, 602), (392, 632), 66), "papa": (1.3, (425, 600), (398, 520), 80), "diya": (1.3, (425, 600), (398, 520), 80), "tierra": (1.45, (420, 560), (394, 560), 84)}
LOOKS = {"arpit": ["maroon", "navy", "forest"], "antra": ["black", "wine", "sage"], "mama": ["pink", "teal", "saffron"], "papa": ["shuffle", "tan", "olive", "denim"], **{who: looks for who, (_, looks) in PAINT.items()}}

def load(who):
    im = Image.open(SRC / f"{who}.png").convert("RGBA"); m = np.array(im)[..., 3] > 128
    ys, xs = np.where(m.sum(1) > 3)[0], np.where(m.sum(0) > 3)[0]; im = im.crop((int(xs[0]), int(ys[0]), int(xs[-1]) + 1, int(ys[-1]) + 1))
    a = np.array(im.resize((round(im.width * N / im.height), N), Image.LANCZOS)); a[a[..., 3] < 128] = 0; a[a[..., 3] > 0, 3] = 255; return a

def recolor(a, who, look):
    """The same clothes in another colour, folds and embroidery and all."""
    if look in (LOOKS[who][0], "tan"): return a
    a = a.copy(); r, g, b = (a[..., i].astype(int) for i in range(3)); v = lum(a.astype(float)); on = a[..., 3] > 0; rows, cols = np.mgrid[:N, :a.shape[1]]
    if who == "arpit":
        m = on & (rows > 285) & (rows < 800) & (r > g + 14) & (r < 160); lo, hi = 20, 72; tone = {"navy": ((22, 30, 58), (66, 92, 150)), "forest": ((18, 44, 36), (62, 118, 88))}[look]
    elif who == "antra":
        m = on & (rows > 335) & (rows < 790) & (np.abs(r - b) < 12) & (v < 62) & (v > 19) & ~((rows > 655) & (cols > 95) & (cols < 322)); lo, hi = 20, 44; tone = {"wine": ((64, 14, 34), (140, 42, 70)), "sage": ((70, 92, 74), (146, 172, 142))}[look]
    elif who == "mama":
        m = on & (rows > 345) & (r > g + 40) & (b > g - 4) & (b > 60); lo, hi = 70, 175; tone = {"teal": ((10, 70, 80), (74, 176, 176)), "saffron": ((150, 58, 14), (250, 158, 62))}[look]
    else:
        m = on & (rows > 285) & (rows < 790) & (r > b + 38) & (v > 48)
        hand = (cols > 385) & (rows > 745) | (cols > 95) & (cols < 168) & (rows > 712) & (cols + rows * 0.5 > 462); m &= ~hand & ~((rows < 345) & (cols > 190) & (cols < 292) & (v > 110) & (cols - 190 > (345 - rows) * 0.2))
        lo, hi = 55, 190; tone = {"olive": ((46, 54, 28), (152, 162, 100)), "denim": ((34, 56, 92), (128, 164, 206))}[look]
    a[m, :3] = ramp(v, lo, hi, *tone)[m]; return a

def mood(a, who, kind):
    """Closed, happy or scared eyes, and an open mouth, behind whatever glasses there are."""
    if kind == "open": return a
    p = PEOPLE[who]; im = Image.fromarray(a, "RGBA"); d = ImageDraw.Draw(im); skin = p["skin"] + (255,)
    if kind == "mad":          # brows down, and she is shouting
        (ax0, ay0, ax1, ay1), (bx0, by0, bx1, by1) = p["eyes"]
        d.line([(ax0 - 2, ay0 - 26), (ax1 + 6, ay0 + 4)], fill=LINE, width=20); d.line([(bx1 + 2, by0 - 24), (bx0 - 8, by0 + 4)], fill=LINE, width=18)
        for x, y in ((ax0 + 4, ay1 + 22), (bx1 - 14, by1 + 22)): d.ellipse((x - 14, y - 8, x + 18, y + 12), fill=(226, 96, 72, 255))
    elif kind != "scared":
        for x0, y0, x1, y1 in p["eyes"]:
            d.rectangle((x0, y0, x1, y1), fill=skin); my = (y0 + y1) / 2 + 4; w = 10
            if kind == "shut": d.line([(x0 + 4, my), (x0 + 12, my + 8), (x1 - 12, my + 8), (x1 - 4, my)], fill=LINE, width=w, joint="curve")
            else: d.line([(x0 + 4, my + 8), ((x0 * 2 + x1) / 3, my - 8), ((x0 + x1 * 2) / 3, my - 8), (x1 - 4, my + 8)], fill=LINE, width=w, joint="curve")
    if kind in ("happy", "scared", "mad"):
        x, y, r = p["mouth"]; tall = 32 if kind == "happy" else 38; y -= 6
        d.rectangle((x - r, y - 6, x + r, y + 8), fill=(LINE if who == "papa" else skin)); d.chord((x - r - 4, y - tall, x + r + 4, y + tall), 0, 180, fill=LINE); d.chord((x - r + 3, y - tall + 8, x + r - 3, y + tall - 8), 0, 180, fill=(150, 34, 44, 255))
        d.rectangle((x - r + 5, y, x + r - 5, y + 8), fill=(255, 250, 240, 255))
    return np.array(im)

def warp(who, x, y):
    p = PEOPLE[who]; k = CHIN / p["chin"]; yy = y * k if y < p["chin"] else CHIN + (y - p["chin"]) * (N - CHIN) / (N - p["chin"]); return NECK + (x - p["neck"]) * k * slim(who, yy), yy
def slim(who, yy): t = min(max((yy - CHIN) / 130, 0), 1); t = t * t * (3 - 2 * t); return 1 + t * (PEOPLE[who]["slim"] - 1)
def shaped(a, who):
    p = PEOPLE[who]; k = CHIN / p["chin"]; out = np.zeros((N, WIDE, 4), "uint8")
    for yy in range(N):
        y = yy / k if yy < CHIN else p["chin"] + (yy - CHIN) * (N - p["chin"]) / (N - CHIN); xs = np.round(p["neck"] + (np.arange(WIDE) - NECK) / (k * slim(who, yy))).astype(int); ok = (xs >= 0) & (xs < a.shape[1])
        out[yy, ok] = a[min(int(round(y)), N - 1), xs[ok]]
    return Image.fromarray(out, "RGBA")

def outlined(pic, n=7):
    a = np.array(pic)[..., 3] > 128; out = Image.new("RGBA", pic.size); out.paste(LINE, (0, 0), Image.fromarray((binary_dilation(a, iterations=n) * 255).astype("uint8"))); out.alpha_composite(pic); return out

def lift(im, who, angle, pin=None):
    """The arm on the right, raised this many degrees about its shoulder. pin: she has her velna (rolling pin) in that hand, pointing this way."""
    shape, outer, pivot = PEOPLE[who]["arm"]; pts = [warp(who, *q) for q in shape]; px, py = warp(who, *pivot); m = Image.new("L", im.size); ImageDraw.Draw(m).polygon(pts, fill=255)
    arm = Image.new("RGBA", im.size); arm.paste(im, (0, 0), m); body = im.copy(); body.paste((0, 0, 0, 0), (0, 0), m)
    near = np.array(im)[..., 3] > 0; hole = Image.new("L", im.size); ImageDraw.Draw(hole).line(pts[outer:] + ([] if who == "antra" else pts[:1]), fill=255, width=13, joint="curve"); body.paste(LINE, (0, 0), Image.fromarray((np.array(hole) * near).astype("uint8")))
    top = min(q[1] for q in pts); low = max(q[1] for q in pts); k = (low - py) * 0.9 / (low - top - 20)      # from the shoulder down, a little shorter: it comes towards us
    wide, tone, shade, thick = FULL[who]; ax = np.mean([q[0] for q in pts]); near = 14 if who != "antra" else 4
    arm = arm.transform(im.size, Image.AFFINE, (1 / wide, 0, ax - (px + near) / wide, 0, 1 / k, top + 20 - (py - 10) / k), Image.BICUBIC)
    sleeve = Image.new("RGBA", im.size); d = ImageDraw.Draw(sleeve); x, y, e = px + near, py, (low - py) * 0.5      # half of it was behind them in the drawing: a whole upper arm
    tones = [im.getpixel(tuple(int(v) for v in warp(who, *q))) for q in (tone, shade)]
    for c, w, dx in ((tones[1], thick, 0), (tones[0], thick * 0.62, thick * 0.1)): d.line([(x + dx, y), (x + dx, y + e)], fill=c, width=round(w)); [d.ellipse((x + dx - w / 2, v - w / 2, x + dx + w / 2, v + w / 2), fill=c) for v in (y, y + e)]
    if who == "antra": arm = Image.alpha_composite(arm, sleeve)
    else:           # the line down its side in the drawing isn't its edge any more
        q = np.array(arm); q[(lum(q.astype(float)) < 34) & (np.array(sleeve)[..., 3] > 0)] = 0; q[q[..., 3] < 128] = 0; sleeve.alpha_composite(Image.fromarray(q, "RGBA")); arm = sleeve
    arm = arm.rotate(angle, Image.BICUBIC, center=(px, py)); a = np.array(arm); a[a[..., 3] < 128] = 0; a[a[..., 3] > 0, 3] = 255
    if pin is not None:
        t = np.radians(angle); reach = (low - py) * 0.84; hx, hy = px + np.sin(t) * reach, py + np.cos(t) * reach; u = np.radians(pin); ux, uy = np.sin(u), np.cos(u); P = Image.new("RGBA", im.size); d = ImageDraw.Draw(P); at = lambda k: (hx + ux * k, hy + uy * k)
        for a0, b0, w, col in ((-46, 246, 24, (138, 84, 42)), (30, 192, 58, (186, 122, 66))):
            d.line([at(a0), at(b0)], fill=col + (255,), width=w); [d.ellipse((x - w / 2, y - w / 2, x + w / 2, y + w / 2), fill=col + (255,)) for x, y in (at(a0), at(b0))]
        nx, ny = -uy, ux; d.line([(at(40)[0] + nx * 12, at(40)[1] + ny * 12), (at(182)[0] + nx * 12, at(182)[1] + ny * 12)], fill=(226, 168, 106, 255), width=14)
        body.alpha_composite(outlined(P, 6))
    body.alpha_composite(outlined(Image.fromarray(a, "RGBA"), 4)); return body

def step(im, who, left, right, up_l=0, up_r=0):
    cut, crotch, mids = PEOPLE[who]["legs"]; pts = [warp(who, *q) for q in mids]; cut, crotch = round(warp(who, 0, cut)[1]), round(warp(who, 0, crotch)[1]); a = np.array(im); out = a.copy(); out[cut:] = 0
    mid = np.interp(np.arange(N), [q[1] for q in pts], [q[0] for q in pts]).round().astype(int); grow = lambda y: (y - cut) / (N - cut)
    for shift, up, far in ((right, up_r, True), (left, up_l, False)):
        for y in range(cut, N):
            s = round(shift * grow(y)); yy = max(cut, y - round(up * max(0, (y - crotch) / max(1, N - crotch)))); lo, hi = (mid[y], WIDE) if far else (0, mid[y]); xs = np.where(a[y, lo:hi, 3] > 0)[0] + lo; out[yy, xs + s] = a[y, xs]
    for y in range(cut, crotch):
        l, r = mid[y] + round(left * grow(y)), mid[y] + round(right * grow(y))
        if r > l: out[y, l - 4:r + 4] = LINE if r - l < 14 else a[y, mid[y] - 24]
    if who == "mama": out[cut - 34:cut][a[cut - 34:cut, :, 3] > 0] = a[cut - 34:cut][a[cut - 34:cut, :, 3] > 0]
    return Image.fromarray(out, "RGBA")

def small(im, who):
    h = PEOPLE[who]["tall"]; w = round(WIDE * h / N); a = np.array(im).astype(float); a[..., :3] *= a[..., 3:] / 255
    p = np.stack([np.array(Image.fromarray(a[..., k].astype("float32"), "F").resize((w, h), Image.BOX)) for k in range(4)], -1); on = p[..., 3] > 120
    p[..., :3] = np.where(on[..., None], p[..., :3] / np.maximum(p[..., 3:], 1) * 255, 0); p[..., 3] = on * 255
    out = Image.new("RGBA", (W, H)); out.paste(Image.fromarray(np.clip(p, 0, 255).astype("uint8"), "RGBA"), (W // 2 - round((NECK - 12) * h / N), FLOOR - h)); return out

def cell_at(who, x, y): h = PEOPLE[who]["tall"]; X, Y = warp(who, x, y); return round(X * h / N) + W // 2 - round((NECK - 12) * h / N), round(Y * h / N) + FLOOR - h
def breathe(cell, who): a = np.array(cell); out = a.copy(); t = FLOOR - PEOPLE[who]["tall"]; out[t - 1:124] = a[t - 2:123]; return Image.fromarray(out, "RGBA")
def moved(im, dx, dy): o = Image.new("RGBA", im.size); o.paste(im, (dx, dy)); return o

def dive(cell, who):
    p = PEOPLE[who]; cx, cy = cell_at(who, *p["gear"][:2]); mx, my = cell_at(who, *p["mouth"][:2]); t = FLOOR - p["tall"]
    return dive_gear(cell, cx, cy, p["gear"][2], FLOOR - 14, FLOOR, (mx, my), t + 56, strap=22, tank_x=cell_at(who, 60, 500)[0] - 6)

def clips(who, look):
    raw = paint(who, look) if who in PAINT else recolor(load(who), who, look); f = {k: shaped(mood(raw, who, k), who) for k in ("open", "shut", "happy", "scared", "mad")}; pet = shaped(rider(look), who) if who == "tierra" else None; S = lambda im, dry=True: small(Image.alpha_composite(im, pet) if pet and dry else im, who); s = PEOPLE[who]["stride"]
    calm = S(f["open"]); sunk = breathe(calm, who); blink = breathe(S(f["shut"]), who); laugh = [S(lift(f["happy"], who, a)) for a in (120, 136, 120, 106)]
    # (pet: Tierra's gecko, over everything, except when she swims)
    strides = [(s, -s, 0, 14), (8, 0, 0, 30), (-s, s, 14, 0), (0, 8, 30, 0)]; k = s // 2
    out = {"idle": [calm, calm, calm, sunk, sunk, blink, calm, calm, sunk, sunk], "walk": [S(step(f["open"], who, *q)) for q in strides], "pet": [S(lift(f["open"], who, 76)), S(lift(f["happy"], who, 68))],
           "hug": [S(lift(f["happy"], who, 34))], "laugh": [moved(c, 0, d) for c, d in zip(laugh, (0, -2, 0, -2))], "smile": [S(f["happy"])],
           "swim": [dive(S(step(f["open"], who, a, b), False), who) for a, b in ((k, -k), (0, 0), (-k, k), (0, 0))]}
    if who == "mama":          # look out
        out["mad"] = [S(lift(step(f["mad"], who, a * 2, b * 2, c, e), who, g, 196 - i % 2 * 14)) for i, ((a, b, c, e), g) in enumerate(zip(strides, (126, 130, 126, 120)))]
        out["swing"] = [S(lift(step(f["mad"], who, -s, s), who, g, q)) for g, q in ((150, 222), (84, 110), (52, 62))]
    if who == "arpit": out["hang"] = [S(lift(step(f["scared"], who, a, b), who, 160)) for a, b in ((40, -20), (70, 10), (40, -20), (0, -60))]        # off the ground on the bus's hook
    return out

SECONDS = {"idle": 0.35, "walk": 0.15, "pet": 0.3, "hug": 0.3, "laugh": 0.16, "smile": 0.5, "swim": 0.17, "hang": 0.16, "mad": 0.11, "swing": 0.11}

# ---------------------------------------------------------------- the bus

BUS = 0.376      # so the heads in its windows are as big as everybody else's: half a point a pixel
def bus():
    """Four frames (the jets flicker, the passengers bounce in their seats) without the hook, and the hook by itself."""
    im = Image.open(SRC / "bus.png").convert("RGBA"); a = np.array(im); a[a[..., 3] < 128] = 0; a[a[..., 3] > 0, 3] = 255; hook = a[652:819, 852:972].copy(); a[672:819, 840:980] = 0
    def down(b):
        pic = Image.fromarray(b, "RGBA"); w, h = round(b.shape[1] * BUS) // 2 * 2, round(b.shape[0] * BUS) // 2 * 2; c = b.astype(float); c[..., :3] *= c[..., 3:] / 255
        p = np.stack([np.array(Image.fromarray(c[..., k].astype("float32"), "F").resize((w, h), Image.BOX)) for k in range(4)], -1); on = p[..., 3] > 120; p[..., :3] = np.where(on[..., None], p[..., :3] / np.maximum(p[..., 3:], 1) * 255, 0); p[..., 3] = on * 255
        return np.clip(p, 0, 255).astype("uint8")
    frames = []; seats = [(228, 398), (440, 600), (642, 806), (846, 1012), (1052, 1222), (1432, 1690)]
    for n in range(4):
        b = a.copy()
        for i, (x0, x1) in enumerate(seats):
            if (i + n) % 4 == 0: y0, y1 = 246, 434; b[y0:y1 - 5, x0:x1] = a[y0 + 5:y1, x0:x1]
        for x0, x1 in ((362, 456), (1450, 1542)):           # the jets
            blue = (b[614:712, x0:x1, 2].astype(int) > b[614:712, x0:x1, 0].astype(int) + 40) | (b[614:712, x0:x1, :3].min(-1) > 225); part = b[614:712, x0:x1]
            if n % 2: cutoff = np.zeros_like(blue); cutoff[78:] = True; part[blue & cutoff] = 0
        frames.append(down(b))
    return frames, down(hook)

def props():
    """Small things for what they do together, on the animals' coarser pixels like the dogs' toys."""
    ink = {"k": "3a2420", "w": "ffffff", "y": "ffe27a", "o": "ffb84a", "g": "8a93a3", "d": "4a5263", "b": "7ad0f0", "c": "c07038", "t": "f4e4cc", "r": "e8506a", "p": "8a5fc0", "s": "e8eef4"}
    art = {"camera": ("..kkk...", "kkkdkkkk", "kdkkkkdk", "kkkbbkdk", "kkkbwkdk", "kdkkkkdk", "kkkkkkkk", "...kk...", "..kkkk..", "..k..k..", ".k.kk.k.", ".k....k.", "k......k"),
           "phone": ("kkkkk", "kbbbk", "kbwbk", "kbbbk", "kbbbk", "kkgkk"), "note": ("...kk.", "...kpk", "...k.k", "...k..", ".kkk..", "kppk..", ".kk..."),
           "chai": ("..s..s...", ".s..s....", "..s..s...", "kkkkkkk..", "kcccccksk", "ktttttk.k", "ktttttksk", ".kttttk..", "..kkkk..."),
           "flash": ("......w......", "......w......", "..y...w...y..", "...y..w..y...", "....yyyyy....", "....ywwwy....", "wwwwywwwywwww", "....ywwwy....", "....yyyyy....", "...y..w..y...", "..y...w...y..", "......w......", "......w......")}
    for name, rows in art.items():
        im = Image.new("RGBA", (len(rows[0]), len(rows)))
        for y, row in enumerate(rows):
            for x, ch in enumerate(row):
                if ch != ".": im.putpixel((x, y), tuple(int(ink[ch][i:i + 2], 16) for i in (0, 2, 4)) + (255,))
        im.save(WIN / "dogprops" / f"{name}.png")

def tussle():
    """What you see of Arpit and a sister when they fight: like the dogs' cloud (dogprops/cloud_0..3), with their arms, shoes and glasses sticking out."""
    rng = np.random.default_rng(4); C = lambda h: tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (255,); ink, puff, shade = C("5c5668"), C("e8e6f0"), C("cbc9d6")
    for n in range(4):
        im = Image.new("RGBA", (84, 62)); d = ImageDraw.Draw(im); limbs = [(n * 67 + k * 51 + int(rng.integers(0, 20))) % 360 for k in range(7)]
        for k, a in enumerate(limbs):
            t = np.radians(a); x0, y0 = 42 + np.cos(t) * 18, 33 + np.sin(t) * 13; x1, y1 = 42 + np.cos(t) * (37 if k % 2 else 34), 32 + np.sin(t) * (26 if k % 2 else 25); col = C(("7c2c38", "c8202f", "34343e", "3a4470", "7c2c38", "e8e0dc", "34343e")[k])
            d.line([(x0, y0), (x1, y1)], fill=ink, width=7); d.line([(x0, y0), (x1, y1)], fill=col, width=5); r = 4
            d.ellipse((x1 - r, y1 - r, x1 + r, y1 + r), fill=ink); d.ellipse((x1 - r + 1, y1 - r + 1, x1 + r - 1, y1 + r - 1), fill=C("f0a064") if k in (0, 1, 4, 5) else C("f4efe8"))
        blobs = [(42 + np.cos(i * 0.785 + n) * 14, 33 + np.sin(i * 0.785 + n) * 7, 9 + (i * 7 + n * 5) % 5) for i in range(8)]
        for grow, col in ((1, ink), (0, puff)): [d.ellipse((x - q - grow, y - q * 0.9 - grow, x + q + grow, y + q * 0.9 + grow), fill=col) for x, y, q in blobs]
        d.rectangle((30, 25, 54, 41), fill=puff)
        for i in range(4): x, y = 28 + (i * 13 + n * 9) % 30, 34 + (i * 5 + n * 3) % 10; d.ellipse((x - 5, y - 3, x + 5, y + 3), fill=shade)
        gx, gy = ((22, 8), (56, 6), (60, 12), (30, 5))[n]; d.rectangle((gx, gy, gx + 4, gy + 3), outline=C("2a2024")); d.rectangle((gx + 6, gy, gx + 10, gy + 3), outline=C("2a2024")); d.point((gx + 5, gy + 1), C("2a2024"))       # his glasses
        for i in range(3):
            x, y = 24 + (i * 17 + n * 11) % 38, 20 + (i * 9 + n * 7) % 18; d.line((x - 2, y, x + 2, y), fill=C("ffd21e")); d.line((x, y - 2, x, y + 2), fill=C("ffd21e"))
        x, y = 34 + n * 5, 27 + n % 2 * 4; d.line((x - 3, y - 2, x - 1, y), fill=ink); d.line((x - 3, y + 2, x - 1, y), fill=ink); d.line((x + 5, y - 2, x + 3, y), fill=ink); d.line((x + 5, y + 2, x + 3, y), fill=ink)        # > <
        a = np.array(im); a[a[..., 3] < 255] = 0; Image.fromarray(a, "RGBA").save(WIN / "dogprops" / f"tussle_{n}.png")

def coins():
    """Antra's coin: turning in the air (four frames), and the two sides of it."""
    C = lambda h: tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (255,); ink, g, hi, lo = C("6a4410"), C("f6c43c"), C("ffe99a"), C("c88a1e")
    for n, w in enumerate((10, 6, 2, 6)):
        im = Image.new("RGBA", (12, 12)); d = ImageDraw.Draw(im); x = (12 - w) // 2; d.ellipse((x, 1, x + w - 1, 10), fill=g, outline=ink)
        if w > 4: d.line((x + 2, 3, x + 2, 8), fill=hi)
        im.save(WIN / "dogprops" / f"coin_{n}.png")
    H = ("k...k", "k...k", "kkkkk", "k...k", "k...k"); T = ("kkkkk", "..k..", "..k..", "..k..", "..k..")
    for name, rows in (("heads", H), ("tails", T)):
        im = Image.new("RGBA", (19, 19)); d = ImageDraw.Draw(im); d.ellipse((0, 0, 18, 18), fill=lo, outline=ink); d.ellipse((2, 2, 16, 16), fill=g); d.arc((3, 3, 15, 15), 150, 260, fill=hi)
        for y, row in enumerate(rows):
            for q, ch in enumerate(row):
                if ch == "k": im.putpixel((7 + q, 7 + y), ink)
        im.save(WIN / "dogprops" / f"coin_{name}.png")

def strip(frames): s = Image.new("RGBA", (frames[0].width * len(frames), frames[0].height)); [s.paste(f, (i * f.width, 0)) for i, f in enumerate(frames)]; return s

def shuffled(who, names, rate=0.35):
    """Every outfit in one: they change as he moves, but never more than three times a second (faster flickers). No code in the apps, no extra work for them."""
    sets = [clips(who, n) for n in names]; out = {}
    for c, f in sets[0].items():
        hold = max(1, int(np.ceil(rate / SECONDS[c]))); n = hold * len(names); n *= int(np.lcm(n, len(f)) // n); out[c] = [sets[i // hold % len(names)][c][i % len(f)] for i in range(n)]
    return out

def main():
    look = Image.new("RGBA", (W * 2 * 6, H * 6), (213, 222, 228, 255)); n = 0
    for who, names in LOOKS.items():
        for d in (MAC / who, WIN / who): d.mkdir(parents=True, exist_ok=True); [f.unlink() for f in d.glob("*.png")]
        for name in names:
            made = shuffled(who, names[1:]) if name == "shuffle" else clips(who, name); counts = {c: len(f) for c, f in made.items()}
            hat = lambda im: (lambda a: (lambda ys, xs: xs[ys < ys.min() + 2].mean())(*np.where(a)))(np.array(im)[..., 3] > 0)
            for c, frames in made.items():          # a hat goes on the top of the head: nothing they hold may come up that high
                if c not in ("swim", "hang"): assert all(abs(hat(f) - hat(made["idle"][0])) < 3 for f in frames), (who, name, c)
            for c, frames in made.items(): s = strip(frames); s.save(MAC / who / f"{name}-{c}.png"); half(s).save(WIN / who / f"{name}-{c}.png")
            look.alpha_composite(made["idle"][0].resize((W * 2, H * 2), 0), (n % 6 * W * 2, n // 6 * H * 2)); n += 1
        (WIN / f"{who}.json").write_text(json.dumps({"cellW": W // 2, "cellH": H // 2, "groundY": 107, "anchorX": 60, "fine": 2, "outfits": {("default" if i == 0 else x): x for i, x in enumerate(names)},
            "anims": {c: {"frames": counts[c], "seconds": SECONDS[c]} for c in counts}}, indent=1) + "\n")
    look.save(SRC / "preview.png"); frames, hook = bus(); pics = [Image.fromarray(f, "RGBA") for f in frames]; h = Image.fromarray(hook, "RGBA"); h = h.crop((0, 0, h.width // 2 * 2, h.height // 2 * 2))
    for d, f in ((MAC / "bus", lambda x: x), (WIN / "bus", half)): d.mkdir(exist_ok=True); f(strip(pics)).save(d / "body.png"); f(h).save(d / "hook.png")
    props(); tussle(); coins(); print("bus", pics[0].size, "hook", h.size)

if __name__ == "__main__": main()
