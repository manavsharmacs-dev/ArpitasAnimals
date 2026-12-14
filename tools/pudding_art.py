#!/usr/bin/env python3
"""
Pudding the seal (manual pp. 21-22), redrawn with the shared toolkit: side view facing right.
Signature features: plump teardrop body, round EARLESS head, big dark eyes, whisker dots,
front flipper, split tail flippers, soft spots. Ball is a prop balanced on the nose.

    python3 tools/pudding_art.py [--preview]
"""
import math
import sys
from pixelkit import Canvas, ellipse_mask, interior, rgb, sparkle, heart, write_character, load_registry, GROUND

INK, COAT, LIGHT, SPOT, BELLY = "#4c3940", "#e6d3bc", "#fff1dd", "#a98b82", "#f7e5c8"
BALL, WATER, BUBBLE, FLIPPER = "#d86c72", "#65b6c3", "#c4edf0", "#c19b91"
PALETTES = {
    "default": {},
    "harbor_gray": {COAT: "#9b9da8", LIGHT: "#dedee5", SPOT: "#686b78", BELLY: "#f1eee4", FLIPPER: "#7b7b8c"},
    "snow_white": {COAT: "#f2f0e8", LIGHT: "#ffffff", SPOT: "#c9d1d6", BELLY: "#fffdf1", FLIPPER: "#b9c5ca"},
    "chocolate": {COAT: "#986f5c", LIGHT: "#e0b99e", SPOT: "#66483f", BELLY: "#f3d0ad", FLIPPER: "#795345"},
}
O, C, L, S, B = rgb(INK), rgb(COAT), rgb(LIGHT), rgb(SPOT), rgb(BELLY)
F, BA, W, BU = rgb(FLIPPER), rgb(BALL), rgb(WATER), rgb(BUBBLE)
EYE, WHT, PNK = rgb("#241820"), rgb("#ffffff"), rgb("#f2a0a8")


def draw(head_up=0, stretch=0, dy=0, eyes="open", flip="down", ball=None, water=False, sink=0, mouth=False, tail=0, extra=None):
    """head_up: raise the head (0-4); stretch: body longer (+) or bunched (-) for scooting;
    flip: front flipper down / forward / clap; ball: ball height above nose; water: waterline strip;
    sink: rows hidden below the waterline; tail: tail flipper wiggle."""
    cv = Canvas()
    base = GROUND - 1 + dy
    # ---- split tail flippers (behind) ----
    tx = 13 - stretch
    ty = base - 4 - tail
    cv.pattern(tx - 5, ty - 3, ["OO....", "OFO...", "OFFO..", ".OFFOO", "..OFFF"], {"O": O, "F": F})
    cv.pattern(tx - 5, ty + 1, ["..OFFF", ".OFFOO", "OFFO..", "OO...."], {"O": O, "F": F})
    # ---- body: teardrop rising toward the head ----
    body = ellipse_mask(25.5, base - 6.5, 13 + stretch * 0.6, 7) | ellipse_mask(36.5 + stretch * 0.4, base - 9.5 - head_up * 0.5, 7, 7.5)
    for x in range(tx, 20):
        h = 2 + (x - tx) * 0.5
        for y in range(round(base - 5 - h), round(base - 4 + h * 0.6)):
            body.add((x, y))
    cv.fill(body, C, O)
    bin_ = interior(body)
    for (x, y) in bin_:                                   # belly
        if y >= base - 3:
            cv.set(x, y, B)
    for (x, y) in ((20, base - 11), (24, base - 9), (27, base - 12), (31, base - 10), (17, base - 7)):   # spots
        if (x, y) in bin_:
            cv.pattern(x, y, ["SS", "S."], {"S": S}, clip=bin_)
    for (x, y) in ((22, base - 12), (23, base - 12), (21, base - 11)):     # back shine
        if (x, y) in bin_:
            cv.set(x, y, L)
    # ---- round earless head ----
    hx, hy = 43 + stretch, base - 15 - head_up
    head = ellipse_mask(hx + 0.5, hy + 0.5, 7.5, 6.5)
    cv.fill(head, C, O)
    hin = interior(head)
    cv.pattern(hx - 4, hy - 4, ["LLL", "LL."], {"L": L}, clip=hin)
    cv.pattern(hx + 2, hy + 1, [".LLLL", "LLLLLL", ".LLLL"], {"L": L}, clip=hin)    # muzzle
    if eyes in ("open", "wide"):
        cv.pattern(hx + 1, hy - 3, ["EE", "WE", "EE"] if eyes == "open" else ["EEE", "EWE", "EEE"], {"E": EYE, "W": WHT}, clip=hin)
        cv.pattern(hx - 4, hy - 3, ["EE", "WE", "EE"], {"E": EYE, "W": WHT}, clip=hin)
    elif eyes == "closed":
        cv.pattern(hx + 1, hy - 1, ["EE"], {"E": EYE}, clip=hin)
        cv.pattern(hx - 4, hy - 1, ["EE"], {"E": EYE}, clip=hin)
    elif eyes == "happy":
        cv.pattern(hx + 1, hy - 2, [".E.", "E.E"], {"E": EYE}, clip=hin)
        cv.pattern(hx - 4, hy - 2, [".E", "E."], {"E": EYE}, clip=hin)
    cv.pattern(hx + 6, hy, ["EE"], {"E": EYE})                                       # nose
    cv.pattern(hx + 3, hy + 2, ["S.S.S", ".S.S."], {"S": S}, clip=hin)               # whisker dots
    cv.pattern(hx + 8, hy + 1, ["O.", ".O"], {"O": O})                               # whiskers
    cv.pattern(hx + 8, hy + 4, [".O", "O."], {"O": O})
    cv.pattern(hx - 6, hy + 2, ["PP"], {"P": PNK}, clip=hin)
    if mouth:
        cv.pattern(hx + 4, hy + 4, ["EE", "PP"], {"E": EYE, "P": PNK}, clip=hin)
    else:
        cv.pattern(hx + 4, hy + 4, ["E.E"], {"E": EYE}, clip=hin)
    # ---- front flipper ----
    fx, fy = 33 + stretch, base - 5
    if flip == "down":
        cv.pattern(fx, fy, ["OOO.", "OFFO", "OFFO", ".OFFO", "..OO"], {"O": O, "F": F})
    elif flip == "forward":
        cv.pattern(fx + 2, fy - 1, ["OOOO.", "OFFFO", ".OOFFO", "...OO."], {"O": O, "F": F})
    elif flip == "clap_open":
        cv.pattern(fx + 4, fy - 8, ["OOO.", "OFFO", "OFFO", ".OO."], {"O": O, "F": F})
        cv.pattern(fx + 8, fy - 9, ["OOO.", "OFFO", "OFFO", ".OO."], {"O": O, "F": F})
    elif flip == "clap_shut":
        cv.pattern(fx + 6, fy - 9, ["OOOO", "OFFO", "OFFO", "OFFO", ".OO."], {"O": O, "F": F})
    # ---- ball on the nose ----
    if ball is not None:
        bx, by = hx + 4, hy - 7 - ball
        cv.pattern(bx, by, [".OOOO.", "OBBWBO", "OBBBWO", "OBBBBO", ".OOOO."], {"O": O, "B": BA, "W": WHT})
    # ---- water ----
    if water:
        for y in range(GROUND - sink, GROUND + 1):
            for x in range(60):
                if cv.get(x, y) is not None:
                    cv.set(x, y, None) if False else None
        if sink:
            for y in range(GROUND - sink, GROUND + 1):
                for x in range(60):
                    cv.px[y][x] = None
        cv.pattern(4, GROUND - sink - 1, ["..WWWW....WWWW....WWWW....WWWW....WWWW....", ".WW..WW..WW..WW..WW..WW..WW..WW..WW..WW..W"], {"W": W})
    if extra:
        extra(cv)
    return cv.image()


def drops(n):
    def f(cv):
        for (x, y) in ((24, 30), (48, 28), (18, 34), (54, 32), (36, 24))[:n]:
            cv.pattern(x, y, [".U.", "UUU", ".U."], {"U": BU})
    return f


def zz(n):
    def f(cv):
        for i in range(n):
            cv.pattern(48 + i * 4, 22 - i * 5, ['ZZZ', '.Z.', 'ZZZ'], {'Z': rgb('#6A5A9A')})
    return f


CLIPS = {
    "idle": [dict(), dict(head_up=1), dict(head_up=1, tail=1), dict()],
    "sleep": [dict(eyes="closed", head_up=-2, extra=zz(1)), dict(eyes="closed", head_up=-2, extra=zz(2)), dict(eyes="closed", head_up=-2, extra=zz(3)), dict(eyes="closed", head_up=-2, extra=zz(2))],
    "happy": [dict(eyes="happy", extra=lambda c: sparkle(c, 54, 18)), dict(eyes="happy", head_up=2, flip="forward"), dict(eyes="happy", head_up=3, tail=1, extra=lambda c: sparkle(c, 30, 16)),
              dict(eyes="happy", head_up=2, flip="forward"), dict(eyes="happy", head_up=1), dict(eyes="happy")],
    "curious": [dict(eyes="wide"), dict(eyes="wide", head_up=2), dict(eyes="wide", head_up=3, stretch=1), dict(eyes="wide", head_up=1)],
    "startled": [dict(eyes="wide", head_up=3), dict(eyes="wide", head_up=4, dy=-2, tail=1), dict(eyes="wide", head_up=2), dict(eyes="wide")],
    "pet_reaction": [dict(eyes="happy", head_up=1, extra=lambda c: heart(c, 46, 14)), dict(eyes="happy", head_up=2, extra=lambda c: heart(c, 48, 12)),
                     dict(eyes="happy", head_up=2, tail=1, extra=lambda c: heart(c, 50, 10)), dict(eyes="happy", head_up=1)],
    "blink": [dict(eyes="closed"), dict(eyes="closed"), dict(eyes="closed")],
    "scoot": [dict(stretch=-2, head_up=1, flip="forward"), dict(stretch=-1, head_up=2, flip="forward", dy=-1), dict(stretch=1, head_up=1, flip="down"), dict(stretch=2, flip="down"),
              dict(stretch=-2, head_up=1, flip="forward", tail=1), dict(stretch=-1, head_up=2, flip="forward", dy=-1), dict(stretch=1, head_up=1, flip="down"), dict(stretch=2, flip="down", tail=1)],
    "clap": [dict(head_up=3, flip="clap_open", eyes="happy"), dict(head_up=3, flip="clap_shut", eyes="happy", mouth=True), dict(head_up=3, flip="clap_open", eyes="happy"),
             dict(head_up=3, flip="clap_shut", eyes="happy", mouth=True), dict(head_up=3, flip="clap_open", eyes="happy"), dict(head_up=2, eyes="happy")],
    "balance_ball": [dict(head_up=4, ball=0, eyes="wide"), dict(head_up=4, ball=3, eyes="wide"), dict(head_up=4, ball=6, eyes="happy"),
                     dict(head_up=4, ball=3, eyes="happy"), dict(head_up=4, ball=0, eyes="happy"), dict(head_up=4, ball=1, eyes="happy", tail=1)],
    "surface": [dict(water=True, sink=10, eyes="closed"), dict(water=True, sink=7, eyes="wide"), dict(water=True, sink=4, head_up=1), dict(water=True, sink=3, head_up=2, eyes="happy")],
    "splash": [dict(water=True, sink=4, head_up=2, flip="forward", extra=drops(2)), dict(water=True, sink=4, head_up=3, extra=drops(4)), dict(water=True, sink=3, head_up=3, eyes="happy", extra=drops(5)),
               dict(water=True, sink=3, head_up=2, flip="forward", extra=drops(3)), dict(water=True, sink=4, head_up=1, extra=drops(1)), dict(water=True, sink=4, eyes="happy")],
    "float": [dict(water=True, sink=4, eyes="closed", head_up=1), dict(water=True, sink=3, eyes="closed", head_up=1, tail=1), dict(water=True, sink=4, eyes="closed", head_up=1), dict(water=True, sink=5, eyes="closed", head_up=1)],
}

if __name__ == "__main__":
    write_character("pudding", {n: [draw(**f) for f in fs] for n, fs in CLIPS.items()}, PALETTES, load_registry(),
                    anchor_x=30.5, preview="--preview" in sys.argv)
