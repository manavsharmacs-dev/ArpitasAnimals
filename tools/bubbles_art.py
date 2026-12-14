#!/usr/bin/env python3
"""
Manav (id "bubbles") the bottlenose dolphin (manual pp. 7-8): realistic style like Zorro/Bruno, kept cute.
Streamlined body, rounded melon and short distinct beak, smiling mouth line, small eye,
curved dorsal fin, pectoral flipper, horizontal flukes, countershading (darker back, pale belly).
Leap / flip / dive rotate the same figure (nearest-neighbour, so skins still map exactly).

    python3 tools/bubbles_art.py [--preview]
"""
import math
import sys
from pixelkit import turned, rgb, sparkle, heart, write_character, load_registry, GROUND
from realkit import Figure, poly, ell, capsule, eye

OUT = rgb("#1c3442")
D0, D1, D2, D3 = rgb("#3a7ea4"), rgb("#4f9cc4"), rgb("#6cb6d8"), rgb("#94cfe6")   # back/sides ramp
BL0, BL1, BL2 = rgb("#cfe2e8"), rgb("#e6f1f3"), rgb("#f6fbfb")                   # pale belly
FIN0, FIN1 = rgb("#336f92"), rgb("#4789b0")
EYE, SHINE = rgb("#0c1820"), rgb("#ffffff")
MOUTH = rgb("#2a5068")
WATER, WATD, BUB = rgb("#6CC9D7"), rgb("#348CB4"), rgb("#BDEFF2")


def m(c):
    return "#%02x%02x%02x" % c[:3]


PALETTES = {
    "default": {},
    "sunset_pink": {m(D0): "#c4606a", m(D1): "#dc7a7e", m(D2): "#ec9894", m(D3): "#f6b8ae", m(FIN0): "#b0525c", m(FIN1): "#cc6c72",
                    m(BL0): "#f4d6cc", m(BL1): "#fbe8de", m(BL2): "#fff6ee", m(OUT): "#4a2028", m(MOUTH): "#8a3a46"},
    "arctic_white": {m(D0): "#a8c4d2", m(D1): "#c4dae4", m(D2): "#dceaf0", m(D3): "#eef6f9", m(FIN0): "#94b4c4", m(FIN1): "#b0cad6",
                     m(BL0): "#f2f6f7", m(BL1): "#fafcfc", m(BL2): "#ffffff", m(OUT): "#2c4452", m(MOUTH): "#6a8a9a"},
    "lavender": {m(D0): "#7a62a6", m(D1): "#947cc0", m(D2): "#ae98d6", m(D3): "#c8b6e6", m(FIN0): "#6a5494", m(FIN1): "#8670b0",
                 m(BL0): "#e2daf0", m(BL1): "#efeaf7", m(BL2): "#faf8fd", m(OUT): "#2e2442", m(MOUTH): "#4e3e6e"},
}

BODY = [D0, D1, D2, D3]
BELLY = [BL0, BL1, BL2]
FIN = [FIN0, FIN1, FIN1]


def figure(eyes="open", tail=0, flipper=0, mouth=False, cy=30):
    """Dolphin facing right. tail: fluke beat (-1..1); flipper: pectoral angle (0 rest, 1 out)."""
    fig = Figure(OUT)
    # spine from the tail stock to the beak tip; thickness profile gives the streamlined shape
    x0, x1 = 9, 45
    top, bot = [], []
    for i in range(29):
        t = i / 28
        x = x0 + (x1 - x0) * t
        bend = tail * 2.0 * (1 - t) ** 2.2
        th = 1.4 + 6.6 * math.sin(min(1.0, t * 1.08) * math.pi) ** 0.8
        top.append((x, cy - th * 0.95 + bend))
        bot.append((x, cy + th * 0.72 + bend))
    body = poly(top + bot[::-1])
    # rounded melon (forehead) and a short, distinct beak below it
    body |= ell(42.5, cy - 1.0, 5.0, 4.6)
    body |= poly([(45, cy + 0.2), (52.5, cy + 0.9), (52.5, cy + 2.4), (45, cy + 3.2)])
    # flukes: horizontal tail, seen edge-on as a forked tip
    fy = cy + tail * 2.0
    flukes = poly([(x0 + 1, fy - 1), (x0 - 5, fy - 4.5 - tail), (x0 - 7, fy - 3.5 - tail), (x0 - 3, fy), (x0 - 7, fy + 3.5 - tail * 0.3), (x0 - 5, fy + 4.5), (x0 + 1, fy + 1)])
    fig.add(flukes, FIN, light=0.2, tex=0, seed=2)
    # dorsal fin: curved, swept back
    dorsal = poly([(24.5, cy - 6), (25.5, cy - 9), (24, cy - 12.5), (27.5, cy - 10.5), (31, cy - 6.5)])
    fig.add(dorsal, FIN, light=0.25, tex=0, seed=3)
    fig.add(body, BODY, light=0.22, dark=0.62, tex=0.0, seed=5)
    # pale belly (countershading): lower part of the body
    belly = {(x, y) for (x, y) in body if y > cy + 1 + (0 if x > 20 else 1)}
    fig.add(belly, BELLY, light=0.15, dark=0.9, tex=0, seed=7)
    # pectoral flipper
    px, py = 35, cy + 3
    flip = poly([(px, py), (px + 3, py), (px - 1 - flipper * 2, py + 5 + flipper), (px - 3 - flipper * 2, py + 4 + flipper)])
    fig.add(flip, FIN, light=0.2, tex=0, seed=9, rim=OUT)
    # melon / beak crease, smiling mouth line, eye, blowhole
    fig.dot(46, cy - 0, D0); fig.dot(47, cy + 0, D0)            # crease where melon meets beak
    if mouth:
        fig.pattern(42, cy + 2, ["MMMMMMMMMM", ".BBBBBBBB.", "..MMMMMMM."], {"M": MOUTH, "B": BL0})
    else:
        fig.pattern(41, cy + 2, ["M..........", ".MMMMMMMMMM"], {"M": MOUTH})
    eye(fig, 40, cy - 1, EYE, SHINE, kind=eyes, size=2)
    fig.dot(33, cy - 7, D0)
    return fig


def draw(rot=0, dy=0, ripple=True, extra=None, **kw):
    cv = figure(cy=30 + dy, **kw).paint()
    if ripple:
        cv.pattern(13, GROUND - 3, ["..WWWW....WWWW..", ".WW....WW....WW.", "WW..........WW"], {"W": WATER})
        cv.pattern(18, GROUND - 1, [".DDDDDDDDDD."], {"D": WATD})
    if extra:
        extra(cv)
    img = cv.image()
    return turned(img, rot, cx=31, cy=30) if rot else img


def bubbles(n):
    def f(cv):
        for x, y in ((51, 22), (55, 15), (57, 8))[:n]:
            cv.pattern(x, y, [".BB.", "B..B", ".BB."], {"B": BUB})
    return f


def splash(n):
    def f(cv):
        cv.pattern(10, 37, ["..WW....WW..", ".W..W..W..W.", "W....WW....W"], {"W": WATER})
        for x, y in ((21, 31), (30, 27), (40, 32))[:n]:
            cv.pattern(x, y, [".B.", "BBB", ".B."], {"B": BUB})
    return f


CLIPS = {
    "idle": [dict(tail=0), dict(tail=1, dy=1), dict(tail=0, dy=1), dict(tail=-1)],
    "blink": [dict(eyes="closed"), dict(eyes="closed"), dict()],
    "sleep": [dict(eyes="closed", extra=bubbles(1)), dict(eyes="closed", dy=1, extra=bubbles(2)), dict(eyes="closed", dy=1, extra=bubbles(3)), dict(eyes="closed", extra=bubbles(2))],
    "happy": [dict(eyes="happy", mouth=True, extra=lambda cv: sparkle(cv, 50, 14)), dict(eyes="happy", mouth=True, rot=8, flipper=1), dict(eyes="happy", mouth=True, rot=14, tail=1, extra=lambda cv: sparkle(cv, 24, 14)),
              dict(eyes="happy", mouth=True, rot=8, flipper=1), dict(eyes="happy", mouth=True), dict(eyes="happy", tail=-1)],
    "curious": [dict(eyes="wide"), dict(eyes="wide", rot=6, extra=bubbles(1)), dict(eyes="wide", rot=8, flipper=1), dict(eyes="wide")],
    "startled": [dict(eyes="wide", flipper=1), dict(eyes="wide", dy=-2, tail=1, extra=splash(1)), dict(eyes="wide", dy=-1, tail=-1), dict(eyes="wide")],
    "pet_reaction": [dict(eyes="happy", mouth=True, extra=lambda cv: heart(cv, 44, 12)), dict(eyes="happy", mouth=True, dy=1, extra=lambda cv: heart(cv, 46, 10)),
                     dict(eyes="happy", mouth=True, tail=1, extra=lambda cv: heart(cv, 48, 8)), dict(eyes="happy")],
    "swim": [dict(tail=1), dict(tail=0.5, dy=1), dict(tail=0, dy=1), dict(tail=-0.5), dict(tail=-1, dy=-1), dict(tail=-0.5, dy=-1), dict(tail=0), dict(tail=0.5)],
    "surface": [dict(dy=-2, eyes="wide", rot=6), dict(dy=-1, eyes="wide", rot=3), dict(eyes="wide"), dict(eyes="happy", mouth=True, extra=bubbles(1))],
    "leap": [dict(rot=15, tail=1), dict(rot=30, ripple=False, eyes="wide", tail=0.5), dict(rot=35, ripple=False, eyes="happy", mouth=True), dict(rot=20, ripple=False, tail=-0.5),
             dict(rot=0, ripple=False, eyes="wide"), dict(rot=-20, ripple=False, tail=0.5), dict(rot=-35, ripple=False), dict(rot=-15, tail=-0.5)],
    "flip": [dict(rot=20), dict(rot=65, ripple=False, eyes="wide"), dict(rot=110, ripple=False, eyes="wide"), dict(rot=160, ripple=False, tail=1),
             dict(rot=205, ripple=False, eyes="wide"), dict(rot=250, ripple=False), dict(rot=300, ripple=False, eyes="happy", mouth=True), dict(rot=345)],
    "dive": [dict(rot=-10, eyes="wide"), dict(rot=-25, ripple=False, tail=1), dict(rot=-40, eyes="closed", ripple=False), dict(rot=-45, eyes="closed", dy=2, ripple=False, tail=-1),
             dict(rot=-35, dy=3, ripple=False), dict(rot=-15, dy=1)],
    "splash": [dict(extra=splash(1), tail=1), dict(extra=splash(2), tail=-1, mouth=True, eyes="happy"), dict(extra=splash(3), tail=1), dict(extra=splash(2), tail=-1),
               dict(extra=splash(1)), dict()],
}

if __name__ == "__main__":
    write_character("bubbles", {n: [draw(**dict(f)) for f in fs] for n, fs in CLIPS.items()}, PALETTES, load_registry(),
                    anchor_x=30.5, preview="--preview" in sys.argv)
