#!/usr/bin/env python3
"""
Draws Inky the octopus, Boop the sheep and Teddy the deer, in the same pixels as the dogs (1.5 points each) and at the
size they'd really be next to Arpita: Teddy's back comes up to her waist, Boop's to her knees.

    python3 tools/new_animals.py      ->  src/App/Art/{inky,boop,teddy}/<look>-<clip>.png and {inky,boop,teddy}.json

Nothing is drawn frame by frame: each has a body with joints. pose numbers move the joints, legs bend to reach their hooves
(reach()), and part() shades and outlines every piece. SADDLE in teddy.json is where Arpita sits (pixels from the anchor and up).
"""
import json
import math
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw

OUT = Path(__file__).resolve().parent.parent / "src" / "App" / "Art"
S = 4       # shapes are worked out four times as big, then brought down
def c(h): return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (255,)
def lerp(a, b, t): return a + (b - a) * t
def noise(x, y, k=0): v = math.sin(x * 127.1 + y * 311.7 + k * 74.7) * 43758.5453; return v - math.floor(v)

CROWNS = set()
class Pic:
    def __init__(s, w, h): s.w, s.h, s.px = w, h, np.zeros((h, w, 4), "uint8")
    def mask(s, draw):
        im = Image.new("L", (s.w * S, s.h * S)); draw(ImageDraw.Draw(im)); return np.array(im.resize((s.w, s.h), Image.BOX)) > 118
    def dot(s, x, y, col):
        x, y = int(round(x)), int(round(y))
        if 0 <= x < s.w and 0 <= y < s.h: s.px[y, x] = c(col) if isinstance(col, str) else col
    def part(s, m, ramp, shade="top", line=None, grain=0.10, cut=(0.30, 0.74), seed=0):
        """Fills a shape with its light, middle and dark, and puts a line round it: dark against the air, soft against another part."""
        light, mid, dark, seam, edge = [c(x) for x in ramp]
        if not m.any(): return
        pad = np.pad(m, 1); ring = (pad[:-2, 1:-1] | pad[2:, 1:-1] | pad[1:-1, :-2] | pad[1:-1, 2:]) & ~m
        over = s.px[..., 3] > 0
        s.px[ring & ~over] = edge; s.px[ring & over] = seam if line is None else c(line)
        ys, xs = np.nonzero(m); x0, x1, y0, y1 = xs.min(), xs.max(), ys.min(), ys.max()
        for y, x in zip(ys, xs):
            if shade == "ball": u, v = (x - (x0 + x1) / 2) / max(1, (x1 - x0) / 2), (y - (y0 + y1) / 2) / max(1, (y1 - y0) / 2); t = 0.5 + v * 0.46 + u * 0.16
            elif shade == "flat": t = 0.5
            else: col = np.nonzero(m[:, x])[0]; t = (y - col[0]) / max(3, col[-1] - col[0])
            t += (noise(x, y, seed) - 0.5) * grain * 2
            s.px[y, x] = light if t < cut[0] else mid if t < cut[1] else dark
    def limb(s, pts, widths, ramp, **k):
        def draw(d):
            for (a, b, wa, wb) in zip(pts, pts[1:], widths, widths[1:]):
                n = max(2, int(math.dist(a, b) * 3))
                for i in range(n + 1):
                    t = i / n; x, y, r = lerp(a[0], b[0], t) * S, lerp(a[1], b[1], t) * S, lerp(wa, wb, t) / 2 * S; d.ellipse((x - r, y - r, x + r, y + r), fill=255)
        s.part(s.mask(draw), ramp, **k)
    def blob(s, x, y, rx, ry, ramp, turn=0, **k): s.part(s.mask(lambda d: oval(d, x, y, rx, ry, turn)), ramp, **k)
    def poly(s, pts, ramp, **k): s.part(s.mask(lambda d: d.polygon([(x * S, y * S) for x, y in curve(pts)], fill=255)), ramp, **k)
    def crown(s, x, y, edge):
        """Marks where a hat goes: the line at the top of the head, in a colour one step off so the apps can find it ("crowns" in the json)."""
        x, y = int(round(x)), int(round(y)); mark = c(edge)[:2] + (c(edge)[2] + 1, 255); CROWNS.add("%02X%02X%02X" % mark[:3])
        s.px[y, x] = mark
    def zzz(s, x, y, i, n):
        for k in range(1 + i * 3 // n):
            for dx, dy in ((0, 0), (1, 0), (2, 0), (1, 1), (0, 2), (1, 2), (2, 2)): s.dot(x + k * 4 + dx, y - k * 5 + dy, "7a5fae")

def oval(d, x, y, rx, ry, turn=0):
    a = math.radians(turn); d.polygon([((x + rx * math.cos(t) * math.cos(a) - ry * math.sin(t) * math.sin(a)) * S, (y + rx * math.cos(t) * math.sin(a) + ry * math.sin(t) * math.cos(a)) * S) for t in [i * math.pi / 24 for i in range(48)]], fill=255)
def curve(p, n=6):
    """A smooth closed line through the points."""
    out = []
    for i in range(len(p)):
        a, b, q, r = p[i - 1], p[i], p[(i + 1) % len(p)], p[(i + 2) % len(p)]
        for k in range(n):
            t = k / n; out.append(tuple(0.5 * (2 * b[j] + (q[j] - a[j]) * t + (2 * a[j] - 5 * b[j] + 4 * q[j] - r[j]) * t * t + (3 * b[j] - a[j] - 3 * q[j] + r[j]) * t ** 3) for j in (0, 1)))
    return out
def reach(a, b, l1, l2, way):
    """Where the joint goes for a leg from a to b. way: 1 bends backward (hocks), -1 forward (knees)."""
    dx, dy = b[0] - a[0], b[1] - a[1]; d = min(math.hypot(dx, dy), l1 + l2 - 0.05); k = (l1 * l1 - l2 * l2 + d * d) / (2 * d); h = math.sqrt(max(0, l1 * l1 - k * k)); n = math.hypot(dx, dy) or 1
    return a[0] + dx / n * k - way * dy / n * h, a[1] + dy / n * k + way * dx / n * h
def step(t, stride, lift, stance=0.6):
    """A hoof through one stride: along the ground, then up and forward."""
    t %= 1
    if t < stance: return stride / 2 - stride * t / stance, 0
    u = (t - stance) / (1 - stance); return -stride / 2 + stride * (u * u * (3 - 2 * u)), lift * math.sin(u * math.pi)

# ================= Teddy =================

#                  light     mid       dark      seam      edge
COATS = {
    "default": dict(coat=("cf8a4c", "b06c36", "8a4e28", "6e3c20", "3a2418"), far=("8f5428", "7a4522", "65381c", "4e2a16", "3a2418"), cream="f3dcb4", spots="f6dfb6", nose="2e1e1c", horn=("d9bd8c", "b48f5c", "8a6840", "6e5030", "3a2418")),
    "rudolph": dict(coat=("b9774a", "96572f", "744024", "58301c", "33201a"), far=("7a4526", "663820", "542e1a", "42231a", "33201a"), cream="ead0a8", spots=None, nose="e8283c", horn=("d9bd8c", "b48f5c", "8a6840", "6e5030", "33201a")),
    "heart": dict(coat=("f7b2c8", "e88aaa", "c9668a", "a84c70", "5a2440"), far=("cf7496", "b96086", "a05072", "86405e", "5a2440"), cream="fff0f4", spots=None, nose="7a2c4c", horn=("ff9dbb", "e85c8a", "b83c68", "9a2c54", "5a2440")),
    "white_tail": dict(coat=("b89a78", "96785a", "745a42", "5a4432", "2e2420"), far=("7a6048", "69523e", "584434", "46362a", "2e2420"), cream="fbf6ea", spots=None, nose="2a2020", horn=("e4d3ae", "c0a478", "947954", "76603e", "2e2420")),
    "snowy": dict(coat=("ffffff", "e6ebf4", "bcc6da", "97a3bd", "46506a"), far=("bcc6da", "a6b1c8", "8f9bb5", "78849f", "46506a"), cream="ffffff", spots=None, nose="4a4456", horn=("e8fbff", "b4dcf0", "86b4d4", "6a96b8", "46506a")),
}
TW, TH, TG, TX = 98, 88, 83, 42
SADDLE = (-1, 34)

def deer(look, lift=0, pitch=0, feet=None, head=(0, 0), nod=0, tail=0, ear=0, blink=False, breathe=0, lying=False, zz=None, mouth=0, squat=0):
    """feet: for the near hind, near fore, far hind and far fore leg, how far from where it stands (x, up)."""
    k = COATS[look]; p = Pic(TW, TH); coat, far = k["coat"], k["far"]; feet = feet or [(0, 0)] * 4
    cx, cy = 42, TG - 27 - lift + squat + (18 if lying else 0); a = math.radians(-pitch)
    def at(x, y): return cx + x * math.cos(a) - y * math.sin(a), cy + x * math.sin(a) + y * math.cos(a)
    def leg(i, back, pal):
        x = (-13 if back else 12) + ((4.4 if back else 4) if pal is far else 0); hip = at(x, 3 if back else 5); fx, up = feet[i]; foot = (hip[0] + fx + (-1 if back else 0), TG - 2 - up - lift * (0 if lift == 0 else 1) + (0))
        foot = (foot[0], min(foot[1], hip[1] + 22.5)); ankle = (foot[0] - (0.4 if back else 0.2), foot[1] - 3)
        j = reach(hip, ankle, *((9.4, 10.8) if back else (8.4, 9)), 1 if back else -1)
        p.limb([hip, j, ankle, foot], [8.4 if back else 5.4, 3, 2.1, 2.3], pal, cut=(0.14, 0.82))
        p.limb([(foot[0] - 0.2, foot[1] + 0.6), (foot[0] + 1.1, foot[1] + 1)], [2.5, 2.2], ("4a3a38", "352826", "2a1f1e", "2a1f1e", coat[4]), shade="flat")
    def folded(x, w, pal): p.limb([(x, TG - 3), (x + w, TG - 1.8)], [5, 3.4], pal); p.limb([(x + w, TG - 1.6), (x + w + 1.5, TG - 1.6)], [3, 2.6], ("4a3a38", "352826", "2a1f1e", "2a1f1e", coat[4]), shade="flat")
    neck, skull = at(14, -4), None
    hx, hy = at(23 + head[0], -17 + head[1]); na = math.radians(nod)
    def hd(x, y): x, y = x * 1.2, y * 1.2; return hx + x * math.cos(na) - y * math.sin(na), hy + x * math.sin(na) + y * math.cos(na)
    if lying: folded(cx + 6, 9, far)
    else: leg(2, True, far); leg(3, False, far)
    antlers(p, hd, look, k, True); ears(p, hd, k, True, ear)
    # tail: a little flag, white underneath
    tx, ty = at(-19.5, -5); up = tail
    p.limb([(tx + 1, ty), (tx - 2.4, ty + 3.4 - up * 6)], [4.2, 3.2], coat if up < 0.5 else ("ffffff", "f6efe0", "dccfb8", coat[3], coat[4]))
    if up < 0.5 or look == "white_tail": p.dot(tx - 3, ty + 4 - up * 6, k["cream"]); p.dot(tx - 2, ty + 5 - up * 6, k["cream"])
    b = breathe
    body = [at(*q) for q in ((-19, -4), (-15, -8.4 - b * 0.4), (-5, -7.2), (6, -8 - b * 0.4), (14, -8), (18.5, -2), (16, 6), (8, 7.6 + b), (-3, 5.4 + b), (-11, 5.6), (-18, 4))]
    p.poly(body, coat, cut=(0.26, 0.76))
    if not lying: leg(0, True, coat); leg(1, False, coat)
    # the seam where the haunch and shoulder join the body goes: one animal, not a puppet
    for x0, w, h in ((-13, 5, 6), (12, 3.4, 5)):
        for yy in range(-int(h), 6):
            for xx in range(-int(w) - 1, int(w) + 2):
                X, Y = (int(round(v)) for v in at(x0 + xx, yy))
                if not (0 <= X < TW and 0 <= Y < TH) or lying: continue
                if tuple(p.px[Y, X]) == c(coat[3]) and Y < at(x0, 5)[1] - 1: p.px[Y, X] = c(coat[1] if yy < 3 else coat[2])
    for i in range(int(cx - 12), int(cx + 11)):          # a paler belly
        ys = [y for y in range(TH) if tuple(p.px[y, i]) in (c(coat[2]),) and abs(y - at(i - cx, 5)[1]) < 3]
        if ys and not lying: p.dot(i, max(ys), k["cream"] if look != "default" else "e0b98a")
    if k["spots"]:
        for x, y in ((-15, -4.6), (-10, -5.4), (-5, -4.6), (0, -5.2), (5, -4.8), (-12.4, -0.8), (-7.4, 0), (-2.4, -0.6), (2.8, 0), (9, -1.4)): X, Y = at(x, y); [p.dot(X + i, Y + j, k["spots"]) for i in (0, 1) for j in (0, 1)]
    if lying: folded(cx - 12, 11, coat); folded(cx + 9, 11, coat)
    # neck, throat, head
    nx, ny = hd(-3, 3)
    p.poly([at(10, -7), ((at(12, -8)[0] + nx - 3) / 2 + 1, (at(12, -8)[1] + ny - 3) / 2), (nx - 3, ny - 3.4), (nx + 3.4, ny + 0.6), ((at(18, 1)[0] + nx + 3) / 2 - 0.5, (at(18, 1)[1] + ny + 1) / 2), at(18, 0), at(13, 4)], coat, cut=(0.2, 0.86))
    for i in range(7): t = i / 6; X, Y = lerp(nx + 2, at(16.4, 0)[0], t), lerp(ny + 2, at(16, 1)[1], t); p.dot(X, Y, k["cream"]); p.dot(X - 1, Y + 0.4, k["cream"])
    for x in range(-2, 3):                                # no line across the base of the neck
        for y in range(-10, 7):
            X, Y = (int(round(v)) for v in at(11 + x, y))
            if 0 <= X < TW and 0 <= Y < TH and tuple(p.px[Y, X]) == c(coat[3]): p.px[Y, X] = c(coat[1])
    p.poly([hd(-4.6, -2), hd(-1, -4.6), hd(3, -3), hd(8, 0.2), hd(10, 2.4), hd(9, 4.6 + mouth), hd(4, 5), hd(-2, 4.4)], coat, cut=(0.34, 0.8))
    for x, y in ((4, 3), (5, 3), (6, 3), (7, 3.2), (5, 4), (6, 4), (7, 4.2), (3, 4)): p.dot(*hd(x, y + (mouth if y > 3.6 else 0)), k["cream"])
    X, Y = hd(8.8, 1.8)
    if look == "rudolph": p.blob(X + 0.8, Y, 2.5, 2.4, ("ff7a86", k["nose"], "b81828", "b81828", "6a1420"), shade="ball"); p.dot(X, Y - 1, "ffd4d8")
    else: [p.dot(X + i, Y + j, k["nose"]) for i in (0, 1, 2) for j in (-1, 0, 1) if (i, j) != (2, 1)]
    if blink:
        X, Y = (round(v) for v in hd(1.4, 0.2)); [p.dot(X + i, Y + (i == 1), coat[4]) for i in range(3)]
    else:
        X, Y = (round(v) for v in hd(1.4, -0.8))
        for i in range(3):
            for j in range(3): p.dot(X + i, Y + j, "1e1414")
        p.dot(X, Y, "ffffff"); p.dot(X + 1, Y + 3, k["cream"]); p.dot(X + 2, Y + 3, k["cream"]); p.dot(X - 1, Y + 2, k["cream"])
    ears(p, hd, k, False, ear); antlers(p, hd, look, k, False); p.crown(*hd(-0.4, -4.8), coat[4])
    if zz is not None: p.zzz(hx + 15, hy - 4, zz, 6)
    return p.px
def ears(p, hd, k, back, flick):
    coat = k["far"] if back else k["coat"]
    if back: p.limb([hd(-0.5, -3.4), hd(0.4, -7.6)], [3, 1.6], coat); return
    a = hd(-3.4, -2.6); b = hd(-8.4 + flick * 2, -5.6 - flick * 2); p.limb([a, ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2 - 0.4), b], [2.4, 4, 1.4], coat); p.dot((a[0] + b[0]) / 2, (a[1] + b[1]) / 2 + 0.4, k["cream"]); p.dot((a[0] + b[0]) / 2 - 1, (a[1] + b[1]) / 2, k["cream"])
def antlers(p, hd, look, k, back):
    horn = k["horn"]
    if back: horn = (horn[1], horn[2], horn[2], horn[3], horn[4])
    if look == "heart":
        if back: return
        # one big heart, out of both antlers
        for sgn in (-1, 1): p.limb([hd(0.2 + sgn * x, y) for x, y in ((0.6, -4), (3.4, -7.4), (6.6, -11), (6.8, -14), (4.6, -16), (2, -15.4), (0.3, -12.6))], [1.9] * 7, horn, shade="flat")
        return
    d = 1 if back else -1; w = 0.2
    def H(x, y): return hd(w + d * x * 0.83, y * 0.83)
    p.limb([H(1, -4.6), H(3.4, -9), H(7.4, -12.6), H(8.4, -17), H(6.8, -21)], [2, 1.7, 1.6, 1.4, 1], horn, cut=(0.5, 1.1))
    for a, b in (((3, -8.6), (2.6, -13.6)), ((6.6, -12), (11.6, -13.4)), ((8.2, -16), (12.4, -18.6))): p.limb([H(*a), H(*b)], [1.4, 0.9], horn, cut=(0.5, 1.1))

def teddy(look):
    W = lambda i, n, s, l: [step(i / n + q, s, l) for q in (0, 0.28, 0.5, 0.78)]
    bound = [dict(squat=3, pitch=-3, feet=[(3, 0), (2, 0), (2, 0), (3, 0)], head=(0, 3), nod=8), dict(pitch=14, feet=[(-5, 0), (4, 7), (-4, 0), (6, 8)], head=(-1, -2), nod=-8, tail=0.6), dict(pitch=7, feet=[(-11, 3), (9, 8), (-9, 2), (11, 7)], head=(1, -1), tail=1),
             dict(pitch=0, feet=[(-5, 9), (5, 9), (-3, 8), (7, 8)], head=(1, 0), tail=1), dict(pitch=-9, feet=[(3, 9), (6, 2), (5, 8), (8, 1)], head=(2, 1), nod=6, tail=0.8), dict(squat=2, pitch=-5, feet=[(6, 2), (0, 0), (8, 1), (2, 0)], head=(1, 2), nod=6, tail=0.3)]
    graze = dict(head=(5, 31), nod=52)
    f = {
        "idle": (0.3, [dict(breathe=b, ear=e, blink=k, tail=t) for b, e, k, t in ((0, 0, 0, 0), (0.5, 0, 0, 0), (1, 0, 0, 0), (1, 0, 1, 0), (0.5, 1, 0, 0), (0, 0, 0, 0.35), (0, 1, 0, 0), (0, 0, 0, 0.35))]),
        "walk": (0.11, [dict(feet=W(i, 8, 13, 4.5), head=(0.8 * math.sin(i * math.pi / 2), abs(math.sin(i * math.pi / 4)) * 1), squat=-0.4 * (i % 4 == 2)) for i in range(8)]),
        "hop": (0.1, bound),
        "run": (0.08, [dict(b, lift=l) for b, l in zip(bound, (0, 2, 5, 6, 3, 0))]),
        "graze": (0.28, [dict(head=(2, 10), nod=20), dict(head=(4, 22), nod=40), dict(graze), dict(graze, mouth=1), dict(graze, ear=1), dict(graze, mouth=1), dict(graze, tail=0.35), dict(head=(3, 14), nod=26, mouth=1)]),
        "happy": (0.14, [dict(head=(-1, -1), nod=-6, tail=1), dict(head=(-1, -2), nod=-10, tail=0.7, pitch=3, feet=[(0, 0), (3, 6), (0, 0), (0, 0)]), dict(head=(-1, -1), nod=-6, tail=1, ear=1), dict(head=(0, 0), tail=0.7), dict(head=(-1, -2), nod=-10, tail=1, pitch=3, feet=[(0, 0), (0, 0), (0, 0), (3, 6)]), dict(tail=0.7, blink=True)]),
        "sleep": (0.45, [dict(lying=True, head=(1, 13 + (i in (2, 3)) * 0.8), nod=12, blink=True, breathe=b, zz=i) for i, b in enumerate((0, 0.5, 1, 1, 0.5, 0))]),
        "greet": (0.2, [dict(), dict(pitch=-6, head=(1, 6), nod=14, squat=1), dict(pitch=-11, head=(1, 13), nod=26, squat=2, feet=[(0, 0), (5, 0), (0, 0), (2, 0)]), dict(pitch=-11, head=(1, 13), nod=26, squat=2, blink=True, feet=[(0, 0), (5, 0), (0, 0), (2, 0)]), dict(pitch=-5, head=(1, 5), nod=10, squat=1), dict(head=(-1, -1), nod=-5, tail=1)]),
    }
    return {n: (s, [deer(look, **p) for p in ps]) for n, (s, ps) in f.items()}

# ================= Boop =================

WOOL = ("fffdf4", "f3ebda", "d8ccb8", "c2b49e", "4a3c38"); FACE = ("86726a", "665249", "4c3d37", "382c29", "261d1c"); SKIN = ("fbe6d4", "eccfbc", "cfae9c", "b8968a", "4a3c38")
BW, BH, BG, BX = 68, 52, 47, 30
STAGE = {"default": (18.5, 13, 5), "wool_1": (14.5, 8, 0), "wool_2": (15.4, 9.4, 2.6), "wool_3": (16.4, 10.8, 3.6), "wool_4": (17.4, 12, 4.4)}

def lamb(look, up=0, squash=0, feet=None, head=(0, 0), nod=0, blink=False, ear=0, lying=False, zz=None, puff=0, chew=0, clip=None, turn=0):
    p = Pic(BW, BH); rx, ry, curl = STAGE[look]; feet = feet or [(0, 0)] * 4
    cx, cy = 28, BG - 22.6 + (12.4 if lying else 0) - up + squash; rx += squash * 0.5 + puff * 0.4; ry -= squash * 0.5 - puff * 0.5
    if lying: cy = BG - ry - 0.5 - (1 if curl else 0)
    farleg = (FACE[1], FACE[2], FACE[3], FACE[3], FACE[4])
    def leg(i, x, pal):
        fx, l = feet[i]; hip = (cx + x, cy + 5); foot = (cx + x + fx, min(BG - 2 - l - up, hip[1] + 15)); j = reach(hip, (foot[0], foot[1] - 1), 7.4, 7.6, 1 if x < 0 else -1)
        p.limb([hip, j, (foot[0], foot[1] - 1)], [4.6, 3.1, 2.5], pal); p.limb([(foot[0], foot[1] + 0.4), (foot[0] + 1, foot[1] + 0.4)], [2.7, 2.4], ("3a2e2c", "2a2020", "221a1a", "221a1a", "221a1a"), shade="flat")
    if not lying: leg(2, -8, farleg); leg(3, 12, farleg)
    hx, hy = cx + rx + 3.2 + head[0], cy - 4.8 + head[1]; a = math.radians(nod)
    def hd(x, y): x, y = x * 1.14, y * 1.14; return hx + x * math.cos(a) - y * math.sin(a), hy + x * math.sin(a) + y * math.cos(a)
    if not lying: leg(0, -11, FACE); leg(1, 9, FACE)
    if curl:
        # the fleece: big soft curls round the edge, and more of them over the side, each with its own shadow underneath
        n = 11 if rx > 16 else 10; tail = (cx - rx - 1.2, cy + 1)
        def puffs():
            for i in range(n): t = 2 * math.pi * (i + 0.4) / n; r = curl * (0.95 + 0.3 * noise(i, 3)); yield cx + (rx - curl * 0.7) * math.cos(t), cy + (ry - curl * 0.62) * math.sin(t) + (turn * 0.3), r
        def wool(d):
            oval(d, cx, cy, rx - 2.4, ry - 2.2); [oval(d, x, y, r, r) for x, y, r in puffs()]; oval(d, *tail, 3, 3)
        p.part(p.mask(wool), WOOL, grain=0.04, cut=(0.46, 0.84))
        inner = [(-9.6, -4.6), (-2.4, -6.4), (5.4, -5.4), (-12.6, 1.6), (-5.4, 0.2), (2.4, 0.8), (10, -0.2), (-8.4, 6.2), (-0.6, 6.6), (7, 5.8)]
        for x, y in inner:
            x, y = x * rx / 18.5, y * ry / 13; q = curl * 0.84
            for deg in range(10, 171, 9):
                t = math.radians(deg); p.dot(cx + x + q * math.cos(t), cy + y + q * 0.8 * math.sin(t), WOOL[2] if y < ry * 0.3 else WOOL[3])
            for deg in range(205, 300, 16): t = math.radians(deg); p.dot(cx + x + (q - 1.4) * math.cos(t), cy + y + (q - 1.4) * 0.8 * math.sin(t), "ffffff")
    else:
        p.blob(cx - rx - 0.6, cy - 2, 2.2, 1.8, SKIN); p.poly([(cx - rx, cy - 3), (cx - 8, cy - ry + 0.6), (cx + 6, cy - ry + 0.4), (cx + rx, cy - 5), (cx + rx + 0.6, cy + 2), (cx + 8, cy + ry - 1.4), (cx - 6, cy + ry - 0.8), (cx - rx, cy + 4)], SKIN, cut=(0.3, 0.8))
        for i in range(26): x, y = (noise(i, 1) - 0.5) * 2 * (rx - 3), (noise(i, 2) - 0.5) * 2 * (ry - 3); p.dot(cx + x, cy + y, WOOL[0]); p.dot(cx + x + 1, cy + y, SKIN[2])       # short stubble
        p.limb([(cx + rx - 3, cy - 2), hd(-3, 2)], [9, 7], SKIN)
    if lying:
        for x in (-9, 8): p.limb([(cx + x, BG - 2), (cx + x + 6, BG - 1.8)], [3.6, 3.2], FACE)
    # head: a long dark face, ears out to the side, a woolly cap
    p.limb([hd(-2.4, -2.2), hd(-7 + ear, -0.4 - ear * 2)], [3, 2.2], farleg)
    p.poly([hd(-4, -4.4), hd(0, -5), hd(3.6, -2), hd(6.6, 2.4), hd(6, 5.6 + chew), hd(2.6, 6 + chew), hd(-1.6, 4.2), hd(-4.4, 0.4)], FACE, cut=(0.34, 0.82))
    for x, y in ((5, 3), (6, 4)): p.dot(*hd(x, y), "1c1414")
    p.dot(*hd(4, 5 + chew), "8a6c66"); p.dot(*hd(5, 5 + chew), "8a6c66")
    if blink:
        X, Y = (round(v) for v in hd(0.4, 0)); [p.dot(X + i, Y + (i == 1), "1a1212") for i in range(3)]
    else:
        X, Y = (round(v) for v in hd(0.4, -1))
        for i in range(3):
            for j in range(3): p.dot(X + i, Y + j, "140e0e")
        p.dot(X, Y, "ffffff"); p.dot(X + 1, Y + 3, "a8948a"); p.dot(X - 1, Y + 1, "a8948a")
    p.limb([hd(-3.6, -2), hd(-7.6 + ear, 1.4 - ear * 3)], [3, 2.4], FACE); p.dot(*hd(-5.6 + ear / 2, 0.2 - ear), "9a7a72")
    cap = 3.1 if curl else 1.6
    p.part(p.mask(lambda d: [oval(d, *hd(x, y), cap * r, cap * r * 0.86) for x, y, r in ((-3.4, -4.6, 0.8), (-0.6, -6, 0.9), (2, -4.8, 0.62))]), WOOL if curl else SKIN, grain=0.05)
    if curl: p.dot(*hd(-1, -5.6), WOOL[2]); p.dot(*hd(-2, -5), WOOL[2]); p.dot(*hd(1, -5), WOOL[2])
    p.crown(*hd(-0.8, -8.6 if curl else -6.6), WOOL[4])
    if clip is not None:            # tufts flying off
        for i in range(6):
            t = (clip / 6 + i / 6) % 1; x, y = cx - 12 + i * 5 + (noise(i, 9) - 0.5) * 14 * t, cy - ry + 2 - 11 * math.sin(t * math.pi * 0.8) + t * 8
            for dx, dy in ((0, 0), (1, 0), (0, 1), (1, 1), (-1, 1), (1, -1)): p.dot(x + dx, y + dy, WOOL[0] if dy < 1 else WOOL[2])
    if zz is not None: p.zzz(hx + 3, hy - 12, zz, 6)
    return p.px

def boop(look):
    W = lambda i: [step(i / 8 + q, 8, 3) for q in (0, 0.28, 0.5, 0.78)]
    graze = dict(head=(1.5, 14), nod=34)
    f = {
        "idle": (0.3, [dict(puff=p, blink=b, ear=e, chew=ch) for p, b, e, ch in ((0, 0, 0, 0), (0.5, 0, 0, 1), (1, 0, 0, 0), (1, 1, 0, 1), (0.5, 0, 1, 0), (0, 0, 0, 0), (0, 0, 1, 0), (0, 0, 0, 0))]),
        "walk": (0.11, [dict(feet=W(i), up=0.8 * (i % 4 in (1, 2)), head=(0.6 * math.sin(i * math.pi / 2), 0.5 * (i % 4 == 0)), turn=i % 2) for i in range(8)]),
        "hop": (0.1, [dict(squash=3, head=(0, 1)), dict(feet=[(-3, 0), (3, 2), (-2, 0), (4, 2)], head=(0, -1), nod=-6, ear=1, squash=-1), dict(feet=[(-5, 4), (5, 5), (-4, 4), (6, 5)], nod=-6, ear=2, squash=-1), dict(feet=[(-2, 5), (2, 5), (-1, 5), (3, 5)], ear=2), dict(feet=[(2, 3), (3, 0), (3, 3), (4, 0)], head=(0, 1), nod=5, ear=1), dict(squash=2.4, head=(0, 1.4))]),
        "graze": (0.28, [dict(head=(1, 6), nod=16), dict(graze), dict(graze, chew=1), dict(graze, ear=1), dict(graze, chew=1), dict(head=(1, 5), nod=12, chew=1)]),
        "trim": (0.16, [dict(clip=i, head=(0, -0.6 * (i % 2)), blink=i in (2, 3), ear=i % 2, turn=i % 2, puff=0.6 * (i % 2)) for i in range(6)]),
        "happy": (0.11, [dict(squash=2), dict(up=2, feet=[(0, 0)] * 4, nod=-8, ear=1), dict(up=4, nod=-10, ear=2, blink=True), dict(up=4, nod=-10, ear=2, blink=True), dict(up=2, nod=-6, ear=1), dict(squash=1.6, blink=True)]),
        "sleep": (0.45, [dict(lying=True, head=(-1, 6), nod=14, blink=True, puff=p, zz=i) for i, p in enumerate((0, 0.5, 1, 1, 0.5, 0))]),
    }
    return {n: (s, [lamb(look, **p) for p in ps]) for n, (s, ps) in f.items()}

# ================= Inky =================

INKS = {
    "default": (("d79be6", "a860c0", "7a3f98", "5c2c78", "351848"), ("8a4aa6", "733c90", "5e3078", "48245e", "351848"), "f2c8f0", "8a48a4"),
    "camo_coral": (("ffb0a0", "ee7868", "c4504e", "9a3a40", "5a1e28"), ("cf5c56", "b44a4a", "963c40", "7a2e34", "5a1e28"), "ffd8c8", "c9524c"),
    "camo_kelp": (("a8c878", "74a04e", "4c7838", "365a2c", "1c341c"), ("5c8840", "4c7438", "3e6030", "304c26", "1c341c"), "d4e8a8", "4e7a38"),
    "camo_sand": (("f4e0b0", "dcbc84", "b8945c", "94743f", "56401f"), ("c09c62", "ac8852", "967444", "7a5e36", "56401f"), "fff4d4", "b48e54"),
    "camo_rock": (("b0bccb", "808fa2", "5c6a7e", "465264", "262e3c"), ("6a788c", "5a687c", "4c586a", "3c4656", "262e3c"), "d8e0ea", "5e6c80"),
}
IW, IH, IG, IX = 64, 50, 43, 32

def octopus(look, body=(34, 17), turn=0, size=(9, 10.6), arms=None, eye="open", spots=False, puffs=0, zz=None):
    """turn: which way the top of the mantle leans (0 up, 90 forward). arms: eight of (way it sets off, how long, how much it curls, ripple)."""
    ramp, far, pale, spot = INKS[look]; p = Pic(IW, IH); a = math.radians(turn)
    def at(x, y): return body[0] + x * math.cos(a) - y * math.sin(a), body[1] + x * math.sin(a) + y * math.cos(a)
    def arm(i):
        way, long, curl, rip = arms[i]; back = i in (0, 3, 6); x, y = at(-4.6 + i * 1.3, 8.2 + (0.4 if not back else -0.6)); g = math.radians(way); pts = [(x, y)]; n = 9
        for k in range(n): u = (k + 1) / n; g += math.radians(curl) / n * (0.5 + 1.4 * u) + math.sin(rip + u * 5) * 0.13; x += math.cos(g) * long / n; y += math.sin(g) * long / n; pts.append((x, min(y, IG - 0.8)))
        p.limb(pts, [lerp(4.3, 1.1, (k / n) ** 0.8) for k in range(n + 1)], far if back else ramp, cut=(0.34, 0.8))
        if not back:
            for k in range(2, n - 1, 3): q, r = pts[k], pts[k + 1]; d = math.hypot(r[0] - q[0], r[1] - q[1]) or 1; p.dot(q[0] - (r[1] - q[1]) / d * 0.9, q[1] + (r[0] - q[0]) / d * 0.9, pale)
    for i in (0, 3, 6): arm(i)
    for i in (1, 7, 2, 5, 4): arm(i)
    sx, sy = size
    p.part(p.mask(lambda d: (oval(d, *at(-0.6, -1.6), sx, sy, turn), oval(d, *at(0.6, 5.4), sx * 0.76, 4.8, turn))), ramp, shade="ball", cut=(0.32, 0.70))
    for x, y in ((-5, -6), (-2, -9), (2, -7), (-6, -1), (4, -3), (-3, -3.6), (0, -5)) + (((-7, -4), (5, -6), (-1, -1), (2, -10), (-4, 2)) if spots else ()): X, Y = at(x * sx / 9, y * sy / 10.6); p.dot(X, Y, spot); (p.dot(X + 1, Y, spot) if x % 2 else None)
    for x, y in ((-3, -9.6), (-4, -8.6), (-5, -7.4), (-2, -10)): p.dot(*at(x * sx / 9, y * sy / 10.6), pale)
    # the eye sits up on a little brow, with a pupil that goes across like a real octopus's
    ex, ey = at(4.4, 4.2); p.blob(ex, ey + 0.4, 3.1, 3, ramp, shade="flat")
    X, Y = round(ex), round(ey)
    if eye == "shut": [p.dot(X + x, Y + (1 if x in (-1, 0) else 0), ramp[4]) for x in (-2, -1, 0, 1)]
    else:
        for x in (-2, -1, 0, 1):
            for y in ((-1, 0, 1, 2) if eye == "open" else (0, 1)): p.dot(X + x, Y + y, "fff6d8") if not (eye == "open" and x in (-2, 1) and y in (-1, 2)) else None
        for x in (-1, 0):
            for y in ((0, 1) if eye == "open" else (0, 1)): p.dot(X + x + 1, Y + y, "1c1020")
        if eye == "open": p.dot(X, Y, "ffffff")
    X, Y = (int(round(v)) for v in at(0, -3)); ys = [y for y in range(IH) if p.px[y, X, 3]]; p.crown(X, min(ys), ramp[4])
    for i in range(puffs):
        x, y = at(8 + i * 3.4, 8 + (i % 2) * 1.6); r = 1.2 + i * 0.5; p.part(p.mask(lambda d: oval(d, x, y, r, r)), ("6a4a88", "44286a", "321c50", "28163e", "28163e"), shade="flat")
    if zz is not None: p.zzz(body[0] + 9, body[1] - 4, zz, 6)
    return p.px

def inky(look):
    fan = [165, 148, 128, 108, 88, 66, 46, 28]
    def drift(i, n, long=15, wide=1.0, extra=0): return [(90 + (w - 92) * wide, long + (k % 3), (60 if w > 92 else -60) * (0.8 + 0.3 * math.sin(2 * math.pi * i / n + k)) + extra, 2 * math.pi * i / n + k * 0.9) for k, w in enumerate(fan)]
    def jet(i):
        # mantle first: the arms open out behind it, then snap shut and push
        o = (0.25, 0.6, 1, 0.8, 0.35, 0.05, 0, 0.1)[i]
        return dict(body=(40 + (1 - o) * 1.2, 21), turn=62, size=(9 - o * 0.5, 10.6 + (1 - o) * 0.9), arms=[(180 + (k - 3.5) * (4 + o * 17), 17 - o * 3, (k - 3.5) * (-2 - o * 13), i * 0.8 + k * 0.7) for k in range(8)])
    f = {
        "idle": (0.2, [dict(body=(32, 17 + math.sin(i * math.pi / 4) * 1), arms=drift(i, 8), eye="shut" if i == 5 else "open", size=(9 + 0.3 * math.sin(i * math.pi / 4), 10.6 - 0.3 * math.sin(i * math.pi / 4))) for i in range(8)]),
        "swim": (0.11, [jet(i) for i in range(8)]),
        "curious": (0.18, [dict(body=(31, 17), turn=10 + 3 * math.sin(i * math.pi / 3), arms=[(a if k != 7 else (-28 + 16 * math.sin(i * math.pi / 3), 17, 40 * math.sin(i * math.pi / 3 + 1), i)) for k, a in enumerate(drift(i, 6))]) for i in range(6)]),
        "ink": (0.15, [dict(body=(30 - b, 18), turn=-8, size=(9 + s, 10.6 - s), arms=drift(i, 6, 14, 1.15), puffs=q, eye="half" if i in (1, 2) else "open") for i, (b, s, q) in enumerate(((0, 0, 0), (0, 1.2, 0), (2, -0.8, 2), (3, -0.8, 4), (2, 0, 5), (1, 0, 3)))]),
        "latch": (0.22, [dict(body=(28, 16), turn=-24, arms=[(a[0] - 46, 16, -50 + 8 * math.sin(i * math.pi / 2 + k), i * 0.8 + k) for k, a in enumerate(drift(i, 4, 15, 0.9))], eye="open" if i else "half") for i in range(4)]),
        "camouflage": (0.4, [dict(body=(32, 27 - b), size=(11, 7.6 + b), spots=True, eye="half", arms=[((176 if k < 4 else 4) + (k % 4) * (-7 if k < 4 else 7), 17 + (k % 2) * 3, (-40 if k < 4 else 40), k + i * 0.3) for k in range(8)]) for i, b in enumerate((0, 0.4, 0.8, 0.4))]),
        "sleep": (0.45, [dict(body=(31, 25 - b), turn=-16, size=(9.6, 9.4 + b), eye="shut", zz=i, arms=[((178 if k < 4 else 2) + (k % 4) * (-12 if k < 4 else 12), 15 + (k % 3) * 2, (-70 if k < 4 else 70), k + i * 0.2) for k in range(8)]) for i, b in enumerate((0, 0.4, 0.8, 0.8, 0.4, 0))]),
    }
    return {n: (s, [octopus(look, **p) for p in ps]) for n, (s, ps) in f.items()}

ANIMALS = {"inky": (inky, list(INKS), IW, IH, IG, IX), "boop": (boop, list(STAGE), BW, BH, BG, BX), "teddy": (teddy, list(COATS), TW, TH, TG, TX)}

# ================= Where they sleep =================

def flower(p, x, y, col):
    for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)): p.dot(x + dx, y + dy, col)
    p.dot(x, y, "ffe27a"); p.dot(x, y + 2, "3f7a38")
GRASS = ("9ccf6a", "6fa84c", "4d8040", "3a6434", "2a4428"); STRAW = ("ffe9a0", "ecc468", "c4943e", "9a6e2c", "5a3e1c"); WOOD = ("c89058", "a06c3c", "7a4e2a", "5c3a20", "3a2416")
def hay():
    """Boop's: a heap of straw between two little fence posts, with a bucket of clover."""
    p = Pic(70, 22)
    for x in (4, 64): p.limb([(x, 20), (x, 5)], [3.4, 3.4], WOOD)
    p.limb([(4, 9), (64, 9)], [2.4, 2.4], WOOD)
    p.poly([(3, 21), (6, 15), (14, 13), (26, 14.4), (38, 13.4), (52, 14), (60, 16), (64, 21)], STRAW, grain=0.3)
    for i in range(34): x, y = 6 + noise(i, 4) * 56, 14 + noise(i, 5) * 6; d = 1 if noise(i, 6) > 0.5 else -1; [p.dot(x + k, y + k * d * 0.5, STRAW[0] if noise(i, 7) > 0.4 else STRAW[2]) for k in range(3)]
    for x, d in ((8, -2), (20, 1), (47, -1), (59, 2)): p.dot(x, 12, STRAW[1]); p.dot(x + d / 2, 11, STRAW[0])
    return p.px
def glade():
    """Teddy's: a bed of dry leaves in a ring of ferns, with mushrooms and flowers."""
    leaf = ("e8a868", "c07c44", "8e5630", "6c4024", "3e2416"); fern = ("5c9a4a", "3c7638", "2c5a30", "224626", "18321e")
    p = Pic(78, 24)
    for x in (10, 67):              # two ferns, their fronds arching out
        for f, deg in enumerate((-64, -38, -12, 14, 40, 66)):
            X, Y, g = x, 22, math.radians(deg)
            for k in range(15):
                X += math.sin(g); Y -= math.cos(g); g += math.copysign(0.07, deg); p.dot(X, Y, fern[2])
                if k > 2 and k % 2: n = (3 if k < 10 else 2); [p.dot(X + s * math.cos(g) * j, Y + s * math.sin(g) * j - j * 0.4, fern[0] if f % 2 else fern[1]) for s in (-1, 1) for j in range(1, n)]
    p.poly([(3, 23), (9, 18.4), (22, 16.6), (39, 17.4), (56, 16.4), (69, 18.6), (75, 23)], leaf, grain=0.5)
    for i in range(22): x, y = 8 + noise(i, 8) * 62, 18 + noise(i, 9) * 4; col = ("f0c070", "d8643c", "7a4a28")[i % 3]; p.dot(x, y, col); p.dot(x + 1, y, col)
    for x, r in ((15, 3.4), (20, 2.4)): p.limb([(x, 21), (x, 17)], [2.2, 2], ("fff6e6", "f0dfc8", "cdb79c", "a08a70", "4a2420")); p.blob(x, 16, r, r * 0.7, ("f0605a", "d23a3e", "a02630", "7c1c28", "4a1420")); p.dot(x - 1, 15, "ffffff"); p.dot(x + 1, 16, "ffffff")
    flower(p, 60, 18, "f6a8cc"); flower(p, 65, 19, "ffffff"); flower(p, 31, 20, "c8a8f4")
    return p.px

def cave():
    """Inky's, on the seabed (drawn twice as big, like the club): old rock with a dark way in, coral, weed and his shell collection."""
    p = Pic(92, 56); rock = ("a9b4c8", "7f8ca6", "586580", "434e66", "232a3c"); dark = ("22304c", "16203a", "0e1528", "0a1020", "232a3c")
    for x, y, rx, ry in ((46, 30, 33, 25), (18, 42, 16, 15), (74, 41, 17, 16), (32, 20, 17, 14), (60, 22, 18, 15)): p.blob(x, y, rx, ry, rock, shade="ball", grain=0.16)
    for i in range(46):
        x, y = 8 + noise(i, 11) * 76, 8 + noise(i, 12) * 44
        if p.px[int(y), int(x), 3]: [p.dot(x + k, y + (k > 1), rock[0] if i % 3 else rock[3]) for k in range(3)]
    p.part(p.mask(lambda d: (oval(d, 46, 42, 18.5, 18), d.rectangle((28 * S, 42 * S, 64 * S, 56 * S), fill=255))), dark, shade="top", grain=0.05)
    for i in range(9): a = math.pi * (1 + i / 8); X, Y = 46 + 18.6 * math.cos(a), 42 + 18.4 * math.sin(a); p.dot(X, Y, rock[0]); p.dot(X + 1, Y, rock[0])
    for x, y in ((40, 34), (54, 37), (48, 30)): p.dot(x, y, "5c86b4")                                   # something glints in there
    for i, (x, h, col) in enumerate(((8, 13, 0), (13, 9, 1), (83, 12, 1), (78, 8, 0))):                         # coral
        ramp = (("ffb0b8", "f06a80", "c03e5c", "8e2a46", "4a1428"), ("ffd49a", "f4a04c", "c8702c", "94501e", "4a2610"))[col]
        p.limb([(x, 54), (x, 54 - h)], [3, 2], ramp); p.limb([(x, 54 - h * 0.45), (x - 4, 54 - h * 0.85)], [2.2, 1.6], ramp); p.limb([(x, 54 - h * 0.35), (x + 4, 54 - h * 0.75)], [2.2, 1.6], ramp)
    for x, k in ((27, 0), (66, 1), (30, 2)): p.limb([(x, 18 + k * 4), (x - 2, 13 + k * 4), (x + 1, 8 + k * 4)], [2.2, 1.8, 1], ("7cc07a", "4c9460", "2f6e4c", "22543c", "16342a"))
    for x, col in ((70, ("fff4e4", "f6d4c0", "d8a08c", "b07c70", "5a3a38")), (22, ("f4e8ff", "d8c0f0", "a888cc", "8264a8", "3e2c58"))): p.blob(x, 53, 3, 2.2, col); [p.dot(x + d, 53 - (d == 0), col[2]) for d in (-1, 1)]
    return p.px

def firefly():
    """A small warm light with two pale wings."""
    p = Pic(12, 12)
    for y in range(12):
        for x in range(12):
            d = math.hypot(x - 5.5, y - 6.5)
            if d < 5: p.px[y, x] = (255, 214, 90, 46 if d > 3.4 else 110)
    for x in (3, 4, 7, 8): p.dot(x, 3 if x in (3, 8) else 4, "dff2ff")
    for x, y, h in ((5, 4, "4a3a2a"), (6, 4, "4a3a2a"), (5, 5, "ffe27a"), (6, 5, "ffe27a"), (5, 6, "fffbe0"), (6, 6, "fffbe0"), (5, 7, "ffd84a"), (6, 7, "ffd84a")): p.dot(x, y, h)
    return p.px

if __name__ == "__main__":
    Image.fromarray(firefly()).save(OUT / "dogprops" / "firefly.png")
    for name, px in (("hay", hay()), ("glade", glade()), ("inky_cave", cave())): Image.fromarray(px).save(OUT / "homes" / f"{name}.png")
    for name, (make, looks, w, h, ground, anchor) in ANIMALS.items():
        (OUT / name).mkdir(exist_ok=True); [f.unlink() for f in (OUT / name).glob("*.png")]; anims = {}; CROWNS.clear()
        for look in looks:
            for clip, (secs, frames) in make(look).items():
                Image.fromarray(np.concatenate(frames, 1)).save(OUT / name / ((clip if look == "default" else f"{look}-{clip}") + ".png")); anims[clip] = {"frames": len(frames), "seconds": secs, "loop": clip not in ("greet",)}
        meta = {"cellW": w, "cellH": h, "groundY": ground, "anchorX": anchor, "anims": anims, "palettes": {k: {} for k in (looks if name == "teddy" else ["default"])}}
        meta["crowns"] = sorted(CROWNS)
        if name == "teddy": meta["saddle"] = SADDLE
        (OUT / name / ".." / f"{name}.json").resolve().write_text(json.dumps(meta, indent=1) + "\n"); print(name, {k: v["frames"] for k, v in anims.items()})
