#!/usr/bin/env python3
"""
Manny the cow (id "clover") the swimming cow (Manny's own addition): realistic style like Zorro/Bruno, kept cute.
White Holstein with black patches, long head with a pink muzzle and nostrils, little horns,
sideways ears, tufted tail; legs paddle under a band of water. Leap brings the whole cow out
of the water (the figure is rotated, the water stays put). Skins are colour maps:
Highland (shaggy ginger), Strawberry (pink with white spots), Chocolate (brown and white).

    python3 tools/clover_art.py [--preview]
"""
import sys
from PIL import Image
from pixelkit import turned, rgb, sparkle, heart, write_character, load_registry, GROUND, Canvas
from realkit import Figure, poly, ell, capsule, eye

OUT = rgb("#2a2224")
W0, W1, W2, W3 = rgb("#c9c3bb"), rgb("#e6e1d9"), rgb("#f4f1ea"), rgb("#fcfbf7")   # white coat
K0, K1, K2 = rgb("#1c1a1c"), rgb("#2c292c"), rgb("#3e3a3e")                       # patches
MZ0, MZ1, MZ2 = rgb("#d88e98"), rgb("#ecaab2"), rgb("#f6c4ca")                    # muzzle
HORN, HOOF = rgb("#efe2c0"), rgb("#3a3034")
EYE, SHINE = rgb("#120e10"), rgb("#ffffff")
NOSTRIL = rgb("#8a4a56")
BLUSH = rgb("#f2a2ae")
WT0, WT1, WT2 = rgb("#3f9fc0"), rgb("#62bcd6"), rgb("#9ad8e8")                    # water
DROP = rgb("#c4edf0")
SOUND = rgb("#7a6a86")


def m(c):
    return "#%02x%02x%02x" % c[:3]


PALETTES = {
    "default": {},
    "highland": {m(W0): "#a8602e", m(W1): "#c47a3e", m(W2): "#d6904e", m(W3): "#e4a460",
                 m(K0): "#7e4420", m(K1): "#965428", m(K2): "#ac6634", m(MZ0): "#b87a70", m(MZ1): "#cc928a", m(MZ2): "#dcaaa2"},
    "strawberry": {m(W0): "#e08ea4", m(W1): "#f0aabd", m(W2): "#f8c2d0", m(W3): "#fdd8e2",
                   m(K0): "#f8eef0", m(K1): "#fff6f8", m(K2): "#ffffff", m(MZ0): "#e06a82", m(MZ1): "#f08298", m(MZ2): "#f89cb0"},
    "chocolate": {m(K0): "#4a2e20", m(K1): "#5e3c2a", m(K2): "#734a34"},
}

COAT = [W0, W1, W2, W3]
PATCH = [K0, K1, K2]
MUZZLE = [MZ0, MZ1, MZ2]
WATERLINE = 41


def cow(eyes="open", paddle=0, head_dy=0, mouth=False, legs_out=False, tail=0):
    """The cow alone (facing right), as a Figure. paddle: 0..3 leg stroke phase."""
    fig = Figure(OUT)
    by = 35
    sw = [0, 1, 0, -1][paddle % 4]
    # far legs (darker), then tail
    leg_len = 9 if legs_out else 8
    for (x, s) in ((20, -sw), (35, sw)):
        fig.add(capsule(x, by + 4, x - 1 + s * 1.5, by + 4 + leg_len, 1.6, 1.3), [W0, W0, W1], light=0, tex=0, seed=2)
    fig.add(capsule(14, by - 3, 11 - tail, by + 5, 0.8, 0.7), COAT, light=0, tex=0, seed=3)
    fig.add(ell(11 - tail, by + 6, 1.5, 2), PATCH, flat=True, tex=0)                              # tail tuft
    # body (barrel) with Holstein patches
    body = ell(26.5, by + 0.5, 12.5, 7)
    fig.add(body, COAT, light=0.22, dark=0.72, tex=0.03, seed=5)
    for (cx, cy, rx, ry) in ((20, by - 2, 4.5, 3.5), (30, by - 3.5, 3.5, 2.5), (27, by + 3, 3, 2.2), (35, by + 1, 2.2, 2.5)):
        fig.add(ell(cx, cy, rx, ry) & body, PATCH, light=0.2, dark=0.8, tex=0, seed=7)
    # near legs with hooves (paddling)
    for (x, s) in ((17, sw), (32, -sw)):
        leg = capsule(x, by + 4, x + 1 + s * 1.5, by + 4 + leg_len, 1.7, 1.4)
        fig.add(leg, COAT, light=0, dark=0.85, tex=0, seed=9, rim=OUT)
        fig.add(ell(x + 1 + s * 1.5, by + 4 + leg_len + 0.5, 1.5, 1.1), [HOOF, HOOF, HOOF], flat=True, tex=0)
    # neck + head: long cow head with a pink muzzle
    hy = by - 7 + head_dy
    neck = poly([(34, by - 5), (39, hy - 1), (42, hy + 6), (37, by + 4)])
    fig.add(neck, COAT, light=0.2, dark=0.75, tex=0.02, seed=11)
    skull = ell(42.5, hy + 0.5, 4.6, 4.3)
    face = poly([(40, hy - 2), (46, hy + 1), (49, hy + 5), (47, hy + 9), (42, hy + 8), (39, hy + 3)])
    fig.add(skull | face, COAT, light=0.3, dark=0.8, tex=0.02, seed=13)
    fig.add(ell(41.5, hy - 0.5, 2.6, 2.4) & (skull | face), PATCH, light=0.3, dark=0.8, tex=0)   # patch round the eye
    muzzle = ell(47, hy + 6.5, 3.2, 2.8)
    fig.add(muzzle, MUZZLE, light=0.3, dark=0.8, tex=0, seed=15)
    fig.dot(48, hy + 5, NOSTRIL); fig.dot(49, hy + 6, NOSTRIL)
    if mouth:
        fig.pattern(46, hy + 8, ["OOO", ".O."], {"O": OUT})
    # horns, ear sticking out sideways
    fig.add(poly([(40, hy - 3.5), (41, hy - 6.5), (42, hy - 3.5)]), [HORN, HORN, HORN], flat=True, tex=0)
    fig.add(poly([(43, hy - 3), (44.5, hy - 6), (45, hy - 2.5)]), [HORN, HORN, HORN], flat=True, tex=0)
    ear = poly([(38.5, hy - 1), (34, hy - 3), (33.5, hy - 1), (38, hy + 1)])
    fig.add(ear, COAT, light=0, dark=0.6, tex=0, seed=17, rim=OUT)
    fig.dot(35, hy - 2, MZ1); fig.dot(36, hy - 2, MZ1)
    eye(fig, 42, hy, EYE, SHINE, kind=eyes, size=2)
    if eyes in ("open", "wide"):
        fig.dot(44, hy - 1, OUT)                                                                  # little lash
    fig.dot(44, hy + 3, BLUSH); fig.dot(45, hy + 3, BLUSH)
    return fig


def water(cv, phase=0, level=WATERLINE, splash=0):
    """A slim wavy strip of water at her waterline; everything of hers below it is hidden,
    so she looks like she's swimming. Ends taper so it doesn't read as a box."""
    for y in range(level + 3, 50):
        for x in range(60):
            cv.px[y][x] = None
    for x in range(8, 54):
        edge = min(x - 8, 53 - x)
        top = level + (0 if edge > 3 else 1)
        for y in range(top, level + 3):
            if y == top:
                c = WT2 if (x + phase) % 6 < 4 else WT1
            else:
                c = WT1 if (x + phase) % 5 else WT0
            cv.set(x, y, c)
        if edge > 2 and (x + phase) % 7 == 0:
            cv.set(x, level - 1, WT2)
    for (x, y) in ((44, level - 4), (16, level - 3), (50, level - 6), (10, level - 5), (30, level - 8))[:splash]:
        cv.pattern(x, y, [".D.", "DDD", ".D."], {"D": DROP})


def draw(rot=0, lift=0, sink=0, wave=0, splash=0, in_water=True, extra=None, **kw):
    """lift: rise above the water (leap); sink: lower into the water (dive / float)."""
    layer = cow(**kw).paint().image()
    if rot or lift or sink:
        layer = turned(layer, rot, cx=30, cy=34, dy=sink - lift)
    cv = Canvas()
    for y in range(50):
        for x in range(60):
            p = layer.getpixel((x, y))
            if p[3]:
                cv.set(x, y, p)
    if in_water:
        water(cv, phase=wave, splash=splash)
    if extra:
        extra(cv)
    return cv.image()


def zz(n):
    def f(cv):
        for i in range(n):
            cv.pattern(50 + i * 3, 18 - i * 5, ["ZZZ", ".Z.", "ZZZ"], {"Z": rgb("#6a5a9a")})
    return f


def moo(n):
    """Sound arcs from her mouth."""
    def f(cv):
        arcs = [["S.", ".S", ".S", "S."], ["S..", ".S.", "..S", "..S", ".S.", "S.."]]
        if n >= 1:
            cv.pattern(52, 30, arcs[0], {"S": SOUND})
        if n >= 2:
            cv.pattern(55, 28, arcs[1], {"S": SOUND})
    return f


def bang(cv):
    cv.pattern(52, 12, ["OO", "OO", "OO", "..", "OO"], {"O": OUT})


CLIPS = {
    "idle": [dict(wave=0), dict(wave=1, head_dy=1), dict(wave=2, head_dy=1, tail=1), dict(wave=3)],
    "blink": [dict(eyes="closed"), dict(eyes="closed", wave=1), dict(wave=2)],
    "sleep": [dict(eyes="closed", sink=2, head_dy=2, extra=zz(1)), dict(eyes="closed", sink=2, head_dy=2, wave=1, extra=zz(2)),
              dict(eyes="closed", sink=2, head_dy=2, wave=2, extra=zz(3)), dict(eyes="closed", sink=2, head_dy=2, wave=3, extra=zz(2))],
    "happy": [dict(eyes="happy", splash=1), dict(eyes="happy", lift=2, splash=2, extra=lambda c: sparkle(c, 52, 12)), dict(eyes="happy", lift=3, splash=3, tail=1),
              dict(eyes="happy", lift=2, splash=2, extra=lambda c: sparkle(c, 12, 16)), dict(eyes="happy", splash=1), dict(eyes="happy", wave=1)],
    "curious": [dict(eyes="wide"), dict(eyes="wide", head_dy=-2, extra=bang), dict(eyes="wide", head_dy=-2, wave=1, extra=bang), dict(eyes="wide", head_dy=-1)],
    "startled": [dict(eyes="wide", extra=bang), dict(eyes="wide", lift=4, splash=3), dict(eyes="wide", lift=2, splash=2), dict(eyes="wide", splash=1)],
    "pet_reaction": [dict(eyes="happy", extra=lambda c: heart(c, 46, 10)), dict(eyes="happy", wave=1, extra=lambda c: heart(c, 48, 8)),
                     dict(eyes="happy", wave=2, tail=1, extra=lambda c: heart(c, 50, 6)), dict(eyes="happy", wave=3)],
    # paddling: legs stroke, head bobs, water moves
    "swim": [dict(paddle=i % 4, wave=i, head_dy=(1 if i % 4 in (1, 2) else 0), tail=(1 if i % 2 else 0)) for i in range(8)],
    "surface": [dict(sink=9, eyes="closed", splash=1), dict(sink=6, eyes="wide", splash=2), dict(sink=3, splash=1), dict(eyes="happy")],
    # leaping out of the water: the whole cow arcs up, legs tucked out, water stays below
    "leap": [dict(lift=2, rot=10, splash=2, legs_out=True), dict(lift=8, rot=20, legs_out=True, eyes="wide", splash=3), dict(lift=13, rot=12, legs_out=True, eyes="happy", mouth=True),
             dict(lift=15, rot=0, legs_out=True, eyes="happy", mouth=True, tail=1), dict(lift=13, rot=-12, legs_out=True, eyes="happy"),
             dict(lift=8, rot=-20, legs_out=True, eyes="wide"), dict(lift=3, rot=-15, legs_out=True, splash=3), dict(rot=-5, splash=4)],
    "dive": [dict(rot=-10, eyes="wide"), dict(rot=-25, sink=3, eyes="closed"), dict(rot=-35, sink=7, eyes="closed", splash=1),
             dict(rot=-40, sink=11, eyes="closed", splash=2), dict(rot=-40, sink=15, splash=1), dict(rot=-30, sink=18)],
    "splash": [dict(splash=2, wave=0), dict(splash=4, wave=1, eyes="happy"), dict(splash=5, wave=2, eyes="happy", mouth=True), dict(splash=4, wave=3),
               dict(splash=2, wave=4), dict(splash=1, wave=5)],
    "float": [dict(sink=3, eyes="closed", wave=0), dict(sink=3, eyes="closed", wave=1, tail=1), dict(sink=4, eyes="closed", wave=2), dict(sink=3, eyes="closed", wave=3)],
    # UFO mode: floating in the tractor beam (no water around her), then tumbling back down
    "abducted": [dict(in_water=False, legs_out=True, rot=6, eyes="wide"), dict(in_water=False, legs_out=True, rot=3, eyes="wide", tail=1),
                 dict(in_water=False, legs_out=True, rot=-3, eyes="happy"), dict(in_water=False, legs_out=True, rot=-6, eyes="happy", tail=1),
                 dict(in_water=False, legs_out=True, rot=-3, eyes="wide", mouth=True), dict(in_water=False, legs_out=True, rot=3, eyes="wide", tail=1)],
    "drop": [dict(in_water=False, legs_out=True, rot=160, eyes="wide"), dict(in_water=False, legs_out=True, rot=195, eyes="wide", mouth=True),
             dict(in_water=False, legs_out=True, rot=165, eyes="wide"), dict(in_water=False, legs_out=True, rot=200, eyes="wide", mouth=True)],
    "moo": [dict(head_dy=-1, mouth=True, eyes="closed", extra=moo(1)), dict(head_dy=-2, mouth=True, eyes="closed", extra=moo(2)),
            dict(head_dy=-2, mouth=True, eyes="closed", extra=moo(2)), dict(eyes="happy")],
}

if __name__ == "__main__":
    write_character("clover", {n: [draw(**dict(f)) for f in fs] for n, fs in CLIPS.items()}, PALETTES, load_registry(),
                    anchor_x=29.5, preview="--preview" in sys.argv)
