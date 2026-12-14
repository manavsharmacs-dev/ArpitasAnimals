#!/usr/bin/env python3
"""
Pudding the harbor seal (manual pp. 21-22): realistic style like Zorro/Bruno, kept cute.
Long tapering torpedo body, rounded head with a dog-like muzzle, big dark eyes, whisker pads,
no ear flaps (a small ear hole), short clawed fore-flippers, paired hind flippers, mottled spots.

    python3 tools/pudding_art.py [--preview]
"""
import math
import sys
from pixelkit import rgb, sparkle, heart, write_character, load_registry, GROUND
from realkit import Figure, poly, ell, capsule, eye

OUT = rgb("#3d2f2c")
C0, C1, C2, C3 = rgb("#a6927e"), rgb("#cbb79f"), rgb("#e0cfb8"), rgb("#efe2cf")   # coat ramp
SP = rgb("#8c7766")                                                             # spots
FL0, FL1 = rgb("#8a7564"), rgb("#a8917e")                                       # flippers
MZ = rgb("#f3e8d8")                                                             # muzzle
EYE, SHINE = rgb("#140e0e"), rgb("#ffffff")
NOSE = rgb("#2c2020")
PNK = rgb("#e8a2a6")
BALL, BALLD, BALLW = rgb("#d86c72"), rgb("#b04a52"), rgb("#ffffff")
WATER, WATERL, DROP = rgb("#5aaec0"), rgb("#9ad8e2"), rgb("#c4edf0")


def m(c):
    return "#%02x%02x%02x" % c[:3]


PALETTES = {
    "default": {},
    "harbor_gray": {m(C0): "#6f727e", m(C1): "#9799a5", m(C2): "#b6b8c2", m(C3): "#cdcfd6", m(SP): "#555866",
                    m(FL0): "#5c5e6a", m(FL1): "#777a86", m(MZ): "#dcdde3"},
    "snow_white": {m(C0): "#c9c9c2", m(C1): "#e6e5de", m(C2): "#f3f2ec", m(C3): "#fbfaf6", m(SP): "#d4d8d8",
                   m(FL0): "#b8bdbd", m(FL1): "#d0d4d4", m(MZ): "#ffffff"},
    "chocolate": {m(C0): "#5f4234", m(C1): "#7e5a47", m(C2): "#95705a", m(C3): "#a8826a", m(SP): "#4a3328",
                  m(FL0): "#4e3629", m(FL1): "#664737", m(MZ): "#c8a387"},
}

COAT = [C0, C1, C2, C3]
FLIP = [FL0, FL1, FL1]


def draw(raise_=0, stretch=0, eyes="open", fore="down", ball=None, water=False, sink=0, mouth=False, tail=0, bob=0, extra=None):
    """raise_: lift the head and chest (0-6); stretch: body length change for the scoot;
    fore: fore-flipper pose (down / forward / up / clap); sink: rows below the waterline."""
    fig = Figure(OUT)
    g = GROUND - 1 + bob
    # body: torpedo from hind flippers (left) to the chest (right), chest rises with raise_
    pts = []
    tail_x = 9 - stretch
    chest_x = 37 + stretch
    top = []
    for i in range(21):
        t = i / 20
        x = tail_x + (chest_x - tail_x) * t
        thick = 3 + 6.5 * math.sin(min(1, t * 1.15) * math.pi * 0.62)
        lift = raise_ * max(0, t - 0.55) * 2.2
        top.append((x, g - thick - lift))
    bottom = [(chest_x + 1, g - raise_ * 0.6), (tail_x + 3, g - 1.5)]
    body = poly(top + bottom)
    # hind flippers (paired, behind)
    hfy = g - 4 - tail
    fig.add(poly([(tail_x + 2, g - 4), (tail_x - 4, hfy - 4), (tail_x - 6, hfy - 2), (tail_x - 1, g - 2.5)]), FLIP, tex=0.03, seed=4)
    fig.add(poly([(tail_x + 2, g - 3), (tail_x - 5, hfy + 1), (tail_x - 4, g - 0.5), (tail_x + 1, g - 1)]), FLIP, tex=0.03, seed=6)
    fig.add(body, COAT, light=0.24, dark=0.7, tex=0.06, seed=8)
    # head: rounded with a dog-like muzzle, raised with the chest
    hx, hy = chest_x + 2, g - 15 - raise_
    head = ell(hx + 0.5, hy + 0.5, 6, 5.5)
    muzzle = ell(hx + 5.5, hy + 2.5, 3.6, 2.8)
    neck = poly([(chest_x - 6, g - 9 - raise_ * 0.7), (hx - 2, hy - 2), (hx + 3, hy + 4), (chest_x + 1, g - 2 - raise_ * 0.5)])
    fig.add(neck, COAT, light=0.25, dark=0.7, tex=0.05, seed=10)
    fig.add(head, COAT, light=0.3, dark=0.75, tex=0.04, seed=12)
    fig.add(muzzle, [C1, MZ, MZ], light=0.0, dark=0.7, tex=0.0, seed=14)
    # mottled spots on the back (harbor seal pattern)
    for (sx, sy) in ((tail_x + 8, g - 7), (tail_x + 13, g - 9), (tail_x + 18, g - 10), (tail_x + 22, g - 8), (tail_x + 16, g - 6), (hx - 2, hy - 2)):
        fig.dot(sx, sy, SP); fig.dot(sx + 1, sy, SP)
    # face: big dark eyes (seals have large eyes), ear hole, whisker pads, nose
    eye(fig, hx + 1, hy - 1, EYE, SHINE, kind=eyes, size=2 if eyes not in ("open", "wide") else 3)
    fig.dot(hx - 3, hy, C0)                                    # ear hole, no flap
    fig.dot(hx + 8, hy + 1, NOSE); fig.dot(hx + 8, hy + 2, NOSE)
    for (wx, wy) in ((hx + 5, hy + 2), (hx + 7, hy + 3), (hx + 5, hy + 4)):
        fig.dot(wx, wy, C0)
    fig.pattern(hx + 9, hy + 2, ["O.", ".O", "O."], {"O": OUT})   # whiskers
    if mouth:
        fig.pattern(hx + 6, hy + 4, ["PP"], {"P": PNK})
    # fore-flipper with claws
    fx, fy = chest_x - 4, g - 4 - raise_ * 0.6
    if fore == "down":
        fl = poly([(fx, fy - 2), (fx + 3, fy - 2), (fx + 4, fy + 3), (fx + 1, fy + 3)])
    elif fore == "forward":
        fl = poly([(fx, fy - 2), (fx + 3, fy - 3), (fx + 7, fy + 0), (fx + 5, fy + 1.5)])
    elif fore == "up":
        fl = poly([(fx, fy - 1), (fx + 3, fy - 2), (fx + 6, fy - 7), (fx + 4, fy - 8)])
    else:  # clap: both flippers meet in front of the chest
        fl = poly([(fx + 1, fy - 3), (fx + 4, fy - 4), (fx + 8, fy - 8), (fx + 6, fy - 9)])
    fig.add(fl, FLIP, light=0.2, tex=0.0, seed=16, rim=OUT)
    if fore != "clap" and fore != "up":
        fig.dot(fx + (4 if fore == "down" else 6), fy + (3 if fore == "down" else 1), OUT)
    # ball balanced on the nose (prop)
    if ball is not None:
        bx, by = hx + 6, hy - 6 - ball
        fig.pattern(bx, by, [".BBBB.", "BBWBBB", "BBBWBB", "DBBBBD", ".DDDD."], {"B": BALL, "D": BALLD, "W": BALLW})
    cv = fig.paint()
    if water:
        wl = GROUND - sink
        for y in range(wl, 50):
            for x in range(60):
                cv.px[y][x] = None
        for x in range(2, 58):
            cv.set(x, wl, WATER if (x // 3) % 2 else WATERL)
            if x % 5 in (1, 2):
                cv.set(x, wl - 1, WATERL)
    if extra:
        extra(cv)
    return cv.image()


def drops(n):
    def f(cv):
        for (x, y) in ((22, 30), (50, 26), (16, 34), (55, 30), (34, 22))[:n]:
            cv.pattern(x, y, [".U.", "UUU", ".U."], {"U": DROP})
    return f


def zz(n):
    def f(cv):
        for i in range(n):
            cv.pattern(48 + i * 4, 22 - i * 5, ["ZZZ", ".Z.", "ZZZ"], {"Z": rgb("#6a5a9a")})
    return f


CLIPS = {
    "idle": [dict(raise_=2), dict(raise_=3), dict(raise_=3, tail=1), dict(raise_=2)],
    "blink": [dict(raise_=2, eyes="closed"), dict(raise_=2, eyes="closed"), dict(raise_=2)],
    "sleep": [dict(eyes="closed", extra=zz(1)), dict(eyes="closed", bob=0, extra=zz(2)), dict(eyes="closed", extra=zz(3)), dict(eyes="closed", extra=zz(2))],
    "happy": [dict(raise_=3, eyes="happy"), dict(raise_=5, eyes="happy", fore="forward", extra=lambda c: sparkle(c, 54, 14)), dict(raise_=6, eyes="happy", tail=1),
              dict(raise_=5, eyes="happy", fore="forward", extra=lambda c: sparkle(c, 26, 22)), dict(raise_=3, eyes="happy"), dict(raise_=2, eyes="happy")],
    "curious": [dict(raise_=3, eyes="wide"), dict(raise_=5, eyes="wide"), dict(raise_=6, eyes="wide", stretch=1), dict(raise_=4, eyes="wide")],
    "startled": [dict(raise_=5, eyes="wide"), dict(raise_=6, eyes="wide", bob=-2, tail=1), dict(raise_=5, eyes="wide"), dict(raise_=3, eyes="wide")],
    "pet_reaction": [dict(raise_=3, eyes="happy", extra=lambda c: heart(c, 46, 12)), dict(raise_=4, eyes="happy", extra=lambda c: heart(c, 48, 10)),
                     dict(raise_=4, eyes="happy", tail=1, extra=lambda c: heart(c, 50, 8)), dict(raise_=3, eyes="happy")],
    "scoot": [dict(raise_=2, stretch=-2, fore="forward"), dict(raise_=3, stretch=-1, fore="forward", bob=-1), dict(raise_=2, stretch=1), dict(raise_=1, stretch=2),
              dict(raise_=2, stretch=-2, fore="forward", tail=1), dict(raise_=3, stretch=-1, fore="forward", bob=-1), dict(raise_=2, stretch=1), dict(raise_=1, stretch=2, tail=1)],
    "clap": [dict(raise_=6, fore="up", eyes="happy"), dict(raise_=6, fore="clap", eyes="happy", mouth=True), dict(raise_=6, fore="up", eyes="happy"),
             dict(raise_=6, fore="clap", eyes="happy", mouth=True), dict(raise_=6, fore="up", eyes="happy"), dict(raise_=4, eyes="happy")],
    "balance_ball": [dict(raise_=6, ball=0, eyes="wide"), dict(raise_=6, ball=3, eyes="wide"), dict(raise_=6, ball=6, eyes="happy"),
                     dict(raise_=6, ball=3, eyes="happy"), dict(raise_=6, ball=0, eyes="happy"), dict(raise_=6, ball=1, eyes="happy", tail=1)],
    "surface": [dict(water=True, sink=12, raise_=3, eyes="closed"), dict(water=True, sink=8, raise_=4, eyes="wide"), dict(water=True, sink=5, raise_=4), dict(water=True, sink=4, raise_=5, eyes="happy")],
    "splash": [dict(water=True, sink=5, raise_=4, fore="forward", extra=drops(2)), dict(water=True, sink=5, raise_=5, extra=drops(4)), dict(water=True, sink=4, raise_=5, eyes="happy", extra=drops(5)),
               dict(water=True, sink=4, raise_=4, fore="forward", extra=drops(3)), dict(water=True, sink=5, raise_=3, extra=drops(1)), dict(water=True, sink=5, raise_=3, eyes="happy")],
    "float": [dict(water=True, sink=5, raise_=3, eyes="closed"), dict(water=True, sink=4, raise_=3, eyes="closed", tail=1), dict(water=True, sink=5, raise_=3, eyes="closed"), dict(water=True, sink=6, raise_=3, eyes="closed")],
}

if __name__ == "__main__":
    write_character("pudding", {n: [draw(**f) for f in fs] for n, fs in CLIPS.items()}, PALETTES, load_registry(),
                    anchor_x=26.5, preview="--preview" in sys.argv)
