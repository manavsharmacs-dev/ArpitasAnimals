#!/usr/bin/env python3
"""
Pebble the penguin (manual pp. 19-20): realistic style like Zorro/Bruno, kept cute.
Upright stance, round dark head and back, white front from the chin down, wing-flippers at the
sides, pointed beak, orange webbed feet, small stiff tail. Belly slide tips the same figure onto
his tummy. Emperor skin adds a gold neck patch (marker colour).

    python3 tools/pebble_art.py [--preview]
"""
import sys
from pixelkit import turned, rgb, sparkle, heart, write_character, load_registry, GROUND
from realkit import Figure, poly, ell, capsule, eye

OUT = rgb("#1a2234")
B0, B1, B2, B3 = rgb("#2c3a55"), rgb("#3e5172"), rgb("#53698c"), rgb("#6c84a6")   # back ramp
W0, W1, W2 = rgb("#d9d2be"), rgb("#efe8d6"), rgb("#fff9ea")                       # front ramp
NECK = rgb("#efe8d7")      # marker: looks like the front by default, gold in Emperor
BK0, BK1 = rgb("#c9702a"), rgb("#ec9640")                                          # beak / feet
EYE, SHINE = rgb("#0e1320"), rgb("#ffffff")
SNOW, SNOWD = rgb("#e6f4fa"), rgb("#b8d8e6")


def m(c):
    return "#%02x%02x%02x" % c[:3]


PALETTES = {
    "default": {m(NECK): m(W1)},
    "emperor": {m(B0): "#26262e", m(B1): "#383841", m(B2): "#4c4c56", m(B3): "#62626c", m(NECK): "#f0c040", m(BK0): "#b06a2e", m(BK1): "#d98a3a"},
    "snow": {m(B0): "#9fbccb", m(B1): "#bcd5e1", m(B2): "#d4e6ee", m(B3): "#e7f2f6", m(NECK): m(W1), m(W0): "#e8eef0", m(W1): "#f6fafb", m(W2): "#ffffff"},
    "cherry": {m(B0): "#a05470", m(B1): "#c06f8c", m(B2): "#d88ca5", m(B3): "#e8a8bc", m(NECK): m(W1), m(W0): "#ead6c6", m(W1): "#f8e8da", m(W2): "#fff6ec"},
}

BACK = [B0, B1, B2, B3]
FRONT = [W0, W1, W2]
BEAK = [BK0, BK1, BK1]


def figure(wing="down", crouch=0, step=0, eyes="open", head_dy=0, head_dx=0, mouth=False):
    """Standing penguin facing right, feet on the ground. crouch squashes 0-3 rows."""
    fig = Figure(OUT)
    g = GROUND
    top = 21 + crouch
    cx = 28
    # feet (orange, webbed), one forward when stepping
    fx = [cx - 3 + (1 if step == 1 else 0), cx + 1 + (1 if step == 2 else 0)]
    for i, x in enumerate(fx):
        lift = 1 if (step == 1 and i == 0) or (step == 2 and i == 1) else 0
        fig.add(poly([(x - 1, g - 1 - lift), (x + 4, g - 1 - lift), (x + 5, g + 0.5 - lift), (x - 1, g + 0.5 - lift)]), BEAK, light=0, tex=0, seed=2)
    # tail
    fig.add(poly([(cx - 6, g - 5), (cx - 10, g - 1), (cx - 6, g - 1.5)]), BACK, light=0, tex=0, seed=3)
    # body: tall teardrop
    body = ell(cx + 0.5, g - 9.5, 7.5, 9.0 - crouch * 0.5) | ell(cx + 0.5, top + 11, 6.2, 8)
    fig.add(body, BACK, light=0.18, dark=0.8, tex=0.04, seed=5)
    # white front: chin down the belly (right side of the body)
    front = (ell(cx + 3, g - 9, 5.2, 8.2 - crouch * 0.4) | ell(cx + 4, top + 12, 3.6, 6)) & body
    fig.add(front, FRONT, light=0.15, dark=0.82, tex=0.03, seed=7)
    neck = (ell(cx + 2.5, top + 9, 2.2, 2.2)) & body
    fig.add(neck, [NECK, NECK, NECK], flat=True, tex=0)
    # head
    hx, hy = cx + 2 + head_dx, top + 4 + head_dy
    head = ell(hx + 0.5, hy + 0.5, 5.5, 5)
    fig.add(head, BACK, light=0.3, dark=0.85, tex=0.03, seed=9)
    # white cheek patch / chin
    fig.add(ell(hx + 3, hy + 3.5, 2.5, 2) & head, FRONT, light=0, dark=1, tex=0)
    # beak: pointed, slightly open when calling
    bx, by = hx + 5, hy + 1
    if mouth:
        fig.add(poly([(bx, by - 0.5), (bx + 5, by), (bx, by + 1)]), BEAK, light=0, tex=0)
        fig.add(poly([(bx, by + 1.5), (bx + 4, by + 2.5), (bx, by + 3)]), BEAK, light=0, tex=0)
    else:
        fig.add(poly([(bx - 0.5, by - 0.5), (bx + 5, by + 1), (bx - 0.5, by + 2.5)]), BEAK, light=0.4, tex=0)
    eye(fig, hx + 2, hy - 1, EYE, SHINE, kind=eyes, size=2)
    # wing-flipper on the near side
    wx, wy = cx - 2, top + 9
    if wing == "down":
        w = poly([(wx, wy), (wx + 3, wy - 0.5), (wx + 3.5, wy + 9), (wx + 1, wy + 12), (wx - 1, wy + 8)])
    elif wing == "out":
        w = poly([(wx, wy), (wx + 2, wy - 1), (wx - 5, wy + 7), (wx - 7, wy + 6)])
    elif wing == "up":
        w = poly([(wx, wy + 1), (wx + 2, wy), (wx - 4, wy - 8), (wx - 6, wy - 6)])
    else:  # "back" (sliding)
        w = poly([(wx, wy), (wx + 2, wy), (wx - 4, wy + 9), (wx - 6, wy + 8)])
    fig.add(w, [B0, B1, B2], light=0.2, dark=0.8, tex=0, seed=11, rim=OUT)
    return fig


def draw(rot=0, shift=0, mirror=False, snow=0, extra=None, **kw):
    fig = figure(**kw)
    cv = fig.paint()
    if snow:
        for (x, y) in ((10, 40), (6, 36), (14, 34), (8, 44), (3, 41))[:snow + 1]:
            cv.pattern(x, y, [".S.", "SDS", ".S."], {"S": SNOW, "D": SNOWD})
    if extra:
        extra(cv)
    img = cv.image()
    if rot:
        img = turned(img, rot, cx=29, cy=36, dy=shift)
    if mirror:
        from PIL import Image as _I
        img = img.transpose(_I.FLIP_LEFT_RIGHT)
    return img


def snowball(x, y):
    return lambda cv: cv.pattern(x, y, [".SS.", "SSSD", "SSDD", ".DD."], {"S": SNOW, "D": SNOWD})


def zz(n):
    def f(cv):
        for i in range(n):
            cv.pattern(40 + i * 4, 18 - i * 5, ["ZZZ", ".Z.", "ZZZ"], {"Z": rgb("#6a5a9a")})
    return f


CLIPS = {
    "idle": [dict(), dict(head_dy=0), dict(head_dx=0, head_dy=1), dict()],
    "blink": [dict(eyes="closed"), dict(eyes="closed"), dict()],
    "sleep": [dict(eyes="closed", head_dy=2, crouch=1, extra=zz(1)), dict(eyes="closed", head_dy=2, crouch=1, extra=zz(2)),
              dict(eyes="closed", head_dy=2, crouch=1, extra=zz(3)), dict(eyes="closed", head_dy=2, crouch=1, extra=zz(2))],
    "happy": [dict(wing="out", eyes="happy"), dict(wing="up", eyes="happy", mouth=True, extra=lambda c: sparkle(c, 44, 12)), dict(wing="out", eyes="happy", crouch=1),
              dict(wing="up", eyes="happy", mouth=True, extra=lambda c: sparkle(c, 14, 16)), dict(wing="out", eyes="happy"), dict(eyes="happy")],
    "curious": [dict(head_dx=1), dict(head_dx=2, eyes="wide"), dict(head_dx=2, head_dy=1, eyes="wide"), dict(head_dx=1)],
    "startled": [dict(wing="out", eyes="wide"), dict(wing="up", eyes="wide", rot=4), dict(wing="out", eyes="wide", rot=-3), dict(eyes="wide")],
    "pet_reaction": [dict(eyes="happy", extra=lambda c: heart(c, 40, 10)), dict(eyes="happy", wing="out", extra=lambda c: heart(c, 42, 8)),
                     dict(eyes="happy", extra=lambda c: heart(c, 44, 6)), dict(eyes="happy")],
    # waddle: rock side to side with alternating steps
    "waddle": [dict(step=1, rot=5), dict(step=0, rot=2), dict(step=2, rot=-5), dict(step=0, rot=-2),
               dict(step=1, rot=5), dict(step=0, rot=2), dict(step=2, rot=-5), dict(step=0, rot=-2)],
    "hop": [dict(crouch=2), dict(crouch=3, wing="out"), dict(shift=-6, wing="up"), dict(shift=-8, wing="up", eyes="happy"), dict(shift=-4, wing="out"), dict(crouch=2)],
    # belly slide: tips forward onto his tummy and glides, snow spraying behind
    "belly_slide": [dict(rot=-35, shift=1, wing="back"), dict(rot=-80, shift=4, wing="back", eyes="happy", snow=1), dict(rot=-85, shift=4, wing="back", eyes="happy", snow=2),
                    dict(rot=-85, shift=4, wing="back", eyes="happy", snow=3), dict(rot=-85, shift=4, wing="back", snow=2), dict(rot=-80, shift=4, wing="back", snow=1)],
    # spin: turn around on the spot (profile, mirrored profile, wobble)
    "spin": [dict(), dict(rot=6, wing="out"), dict(mirror=True, wing="out"), dict(mirror=True, rot=-6), dict(), dict(rot=6, wing="out"),
             dict(mirror=True, wing="out", eyes="happy"), dict(eyes="happy")],
    "flap": [dict(wing="out", mouth=True), dict(wing="up", mouth=True), dict(wing="out"), dict(wing="up", mouth=True)],
    "snow_play": [dict(head_dy=1, extra=snowball(42, 42)), dict(wing="out", head_dy=1, extra=snowball(43, 38)), dict(wing="up", eyes="happy", extra=snowball(44, 30)),
                  dict(wing="up", eyes="happy", mouth=True, extra=snowball(45, 22)), dict(wing="out", eyes="happy", extra=snowball(46, 30)), dict(eyes="happy", extra=snowball(47, 42))],
}

if __name__ == "__main__":
    write_character("pebble", {n: [draw(**f) for f in fs] for n, fs in CLIPS.items()}, PALETTES, load_registry(),
                    anchor_x=29.5, preview="--preview" in sys.argv)
