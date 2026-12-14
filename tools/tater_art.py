#!/usr/bin/env python3
"""
Tater the capybara (manual pp. 23-24): realistic style like Zorro/Bruno, kept cute.
Barrel body, big blocky head with a blunt square snout, tiny round ears and high-set eyes,
short stocky legs, coarse speckled fur. Citrus hat is an accessory (berry in Strawberry).

    python3 tools/tater_art.py [--preview]
"""
import sys
from pixelkit import rgb, sparkle, heart, write_character, load_registry, GROUND
from realkit import Figure, poly, ell, capsule, eye

OUT = rgb("#3b2418")
F0, F1, F2, F3 = rgb("#8a5a34"), rgb("#b07a48"), rgb("#c99662"), rgb("#d9ab78")   # fur ramp
S0, S1, S2 = rgb("#5e4130"), rgb("#76533c"), rgb("#8a654a")                       # snout ramp
L0, L1 = rgb("#6e4a2e"), rgb("#8f623c")                                           # far legs
EYE, SHINE = rgb("#1e1410"), rgb("#f3e6d6")
NOSE = rgb("#2e1d14")
HAT, HATD, LEAF = rgb("#e8892c"), rgb("#c06a1e"), rgb("#5d9a3b")
GRASS, GRASSD = rgb("#7cb04a"), rgb("#5a8a34")
MOUTH = rgb("#a0585a")


def m(c):
    return "#%02x%02x%02x" % c[:3]


PALETTES = {
    "default": {},
    "yuzu": {m(F0): "#a0712a", m(F1): "#c8973e", m(F2): "#ddb458", m(F3): "#ebc872", m(L0): "#86601f", m(L1): "#a87e34",
             m(S0): "#6e4b2a", m(S1): "#8a6236", m(S2): "#9c7444", m(HAT): "#f2cd3a", m(HATD): "#c9a222"},
    "cocoa": {m(F0): "#3f281c", m(F1): "#5c3b2a", m(F2): "#714a35", m(F3): "#835a42", m(L0): "#33211a", m(L1): "#4a3124",
              m(S0): "#2e1e16", m(S1): "#3c281e", m(S2): "#4a3226"},
    "strawberry": {m(F0): "#9c6a5c", m(F1): "#c08a78", m(F2): "#d6a28e", m(F3): "#e4b6a2", m(L0): "#86584c", m(L1): "#a8786a",
                   m(S0): "#704c44", m(S1): "#8a6056", m(S2): "#9c7064", m(HAT): "#d8434f", m(HATD): "#a82a38", m(LEAF): "#4f9a3a"},
}

FUR = [F0, F1, F2, F3]
SNOUT = [S0, S1, S2]
FAR = [L0, L1, L1]


def draw(walk=None, lying=0, head_dy=0, head_dx=0, eyes="open", mouth=False, hat=True, grass=False, bob=0, extra=None):
    """walk: phase 0..7 or None; lying: 0 standing .. 2 lying flat; head_dy/dx: head offset (nibble lowers it)."""
    fig = Figure(OUT)
    drop = [0, 3, 5][lying] + bob
    by = 36 + drop

    # legs (stocky, short). Far pair first, darker.
    def legs(phase):
        swing = [0, 1, 2, 1, 0, -1, -2, -1][phase] if phase is not None else 0
        return [(15 - swing, 0), (35 + swing, 0)], [(18 + swing, 1), (38 - swing, 1)]
    near, far = legs(walk)
    if lying < 2:
        for (x, lift) in far:
            top = by + 4
            foot = GROUND - (1 if walk is not None and lift and walk in (1, 2, 5, 6) else 0)
            fig.add(poly([(x, top), (x + 4, top), (x + 4.5, foot), (x - 0.5, foot)]), FAR, tex=0.05, seed=3)
    # body: barrel + higher, rounder rump
    body = ell(25.5, by + 0.5, 15.5, 8.5) | ell(14, by - 0.5, 7.5, 8.5)
    fig.add(body, FUR, light=0.22, dark=0.72, tex=0.08, seed=7)
    if lying < 2:
        for (x, lift) in near:
            top = by + 4
            foot = GROUND - (1 if walk is not None and walk in (3, 4, 7, 0) and lift == 0 and walk % 4 == 3 else 0)
            fig.add(poly([(x, top), (x + 4.5, top), (x + 5, foot + 0.5), (x - 0.5, foot + 0.5)]), FUR, light=0.0, dark=0.75, tex=0.05, seed=5)
            fig.pattern(x, foot, ["....."], {})
    # head: blocky with a blunt square snout
    hx, hy = 40 + head_dx, 25 + drop + head_dy
    neck = poly([(33, by - 6), (hx + 1, hy + 2), (hx + 3, hy + 11), (35, by + 4)])
    fig.add(neck, FUR, light=0.2, dark=0.75, tex=0.07, seed=9)
    head = poly([(hx - 1, hy + 2), (hx + 2, hy - 0.5), (hx + 8, hy - 0.5), (hx + 11, hy + 2), (hx + 13.5, hy + 4),
                 (hx + 14, hy + 9), (hx + 12, hy + 11.5), (hx + 4, hy + 12), (hx, hy + 10)])
    fig.add(head, FUR, light=0.28, dark=0.75, tex=0.06, seed=11)
    snout = poly([(hx + 8, hy + 3), (hx + 11.5, hy + 2.5), (hx + 14, hy + 4.5), (hx + 14.5, hy + 9.5), (hx + 12.5, hy + 12), (hx + 8, hy + 11.5)])
    fig.add(snout, SNOUT, light=0.3, dark=0.7, tex=0.08, seed=13)
    # tiny round ears
    ear = ell(hx + 2.5, hy - 0.5, 1.8, 1.6)
    fig.add(ear, SNOUT, light=0.0, dark=0.6, tex=0, seed=2)
    # face
    eye(fig, hx + 6, hy + 3, EYE, SHINE, kind=eyes, size=2)
    fig.dot(hx + 13, hy + 5, NOSE); fig.dot(hx + 13, hy + 6, NOSE)
    if mouth:
        fig.pattern(hx + 11, hy + 9, ["MM", ".M"], {"M": MOUTH})
    else:
        fig.dot(hx + 12, hy + 10, S0)
    # citrus hat (accessory)
    if hat:
        fig.pattern(hx + 3, hy - 4, [".LL.", "HHHH", "HHHD", ".DD."], {"H": HAT, "D": HATD, "L": LEAF})
    if grass:
        gx = hx + 13
        fig.pattern(gx, GROUND - 4, ["G..G.", "G.GG.", "GGDGG", "DGDGD"], {"G": GRASS, "D": GRASSD})
    cv = fig.paint()
    if extra:
        extra(cv)
    return cv.image()


def zz(n):
    def f(cv):
        for i in range(n):
            cv.pattern(46 + i * 4, 20 - i * 5, ["ZZZ", ".Z.", "ZZZ"], {"Z": rgb("#6a5a9a")})
    return f


def bird(cv):
    """A tiny friend perched on his back (social perch)."""
    cv.pattern(22, 27, [".OO..", "OYYO.", "OYYYO", ".OOKO"], {"O": rgb("#3a2a20"), "Y": rgb("#f4cf4a"), "K": rgb("#e0883a")})


CLIPS = {
    "idle": [dict(), dict(bob=0, head_dy=0), dict(head_dy=1), dict(head_dy=1)],
    "blink": [dict(eyes="closed"), dict(eyes="closed"), dict(eyes="open")],
    "sleep": [dict(lying=2, eyes="closed", head_dy=2, extra=zz(1)), dict(lying=2, eyes="closed", head_dy=2, extra=zz(2)),
              dict(lying=2, eyes="closed", head_dy=2, extra=zz(3)), dict(lying=2, eyes="closed", head_dy=2, extra=zz(2))],
    "happy": [dict(eyes="happy"), dict(eyes="happy", head_dy=-1, extra=lambda cv: sparkle(cv, 54, 16)), dict(eyes="happy", head_dy=-2),
              dict(eyes="happy", head_dy=-1, extra=lambda cv: sparkle(cv, 30, 18)), dict(eyes="happy"), dict(eyes="happy", head_dy=1)],
    "curious": [dict(head_dy=-1), dict(head_dy=-2, head_dx=1, eyes="wide"), dict(head_dy=-2, head_dx=1, eyes="wide"), dict(head_dy=-1)],
    "startled": [dict(eyes="wide", head_dy=-2), dict(eyes="wide", head_dy=-3, bob=-2), dict(eyes="wide", head_dy=-2, bob=-1), dict(eyes="wide")],
    "pet_reaction": [dict(eyes="closed", extra=lambda cv: heart(cv, 50, 12)), dict(eyes="closed", head_dy=1, extra=lambda cv: heart(cv, 52, 10)),
                     dict(eyes="closed", head_dy=1, extra=lambda cv: heart(cv, 54, 8)), dict(eyes="happy")],
    "waddle": [dict(walk=i, bob=(1 if i % 4 in (1, 2) else 0)) for i in range(8)],
    "lounge": [dict(lying=1, head_dy=1), dict(lying=1, head_dy=1, eyes="closed"), dict(lying=1, head_dy=2), dict(lying=1, head_dy=1)],
    "nibble": [dict(head_dy=4, head_dx=1, grass=True), dict(head_dy=5, head_dx=1, grass=True, mouth=True), dict(head_dy=5, head_dx=1, grass=True),
               dict(head_dy=5, head_dx=1, grass=True, mouth=True), dict(head_dy=4, head_dx=1, grass=True), dict(head_dy=1, eyes="happy")],
    "social_perch": [dict(lying=1, head_dy=1, extra=bird), dict(lying=1, head_dy=1, eyes="closed", extra=bird),
                     dict(lying=1, head_dy=1, extra=bird), dict(lying=1, head_dy=1, eyes="happy", extra=bird)],
    "wake": [dict(lying=2, eyes="closed", head_dy=2), dict(lying=1, eyes="closed", head_dy=1), dict(lying=1, eyes="closed", mouth=True, head_dy=-1),
             dict(lying=1, eyes="closed", mouth=True, head_dy=-2), dict(eyes="open", head_dy=-1), dict()],
}

WATER, WATER2, WATERD, FOAM = rgb("#7cc7c9"), rgb("#9fdcd6"), rgb("#4f9ea6"), rgb("#e4f6f2")


def soak(phase, eyes="closed"):
    """Semiaquatic: up to his chin in warm water, eyes shut, citrus hat on (frame = ripple phase)."""
    from PIL import Image
    body = draw(lying=1, head_dy=0, eyes=eyes)
    out = Image.new("RGBA", body.size)
    sink = 5
    out.paste(body.crop((0, 0, body.width, body.height - sink)), (0, sink))
    level = GROUND - 8                 # the water line
    px = out.load()
    for x in range(out.width):
        for y in range(level, out.height):
            px[x, y] = (0, 0, 0, 0)
    # the water around him: a slim wavy band with a light rim and little ripples
    import math
    for x in range(6, 56):
        top = level + (1 if math.sin((x + phase * 3) * 0.7) > 0.55 else 0)
        for y in range(top, level + 5):
            px[x, y] = WATER2 if y == top else WATERD if y >= level + 3 else WATER
    for x in (12 + phase * 2 % 8, 44 - phase * 2 % 8):
        px[x, level] = FOAM
        px[x + 1, level] = FOAM
    return out


CLIPS["soak"] = [soak(i, "closed" if i != 2 else "open") for i in range(4)]

if __name__ == "__main__":
    write_character("tater", {n: (fs if n == "soak" else [draw(**f) for f in fs]) for n, fs in CLIPS.items()}, PALETTES, load_registry(),
                    anchor_x=28.5, preview="--preview" in sys.argv)
