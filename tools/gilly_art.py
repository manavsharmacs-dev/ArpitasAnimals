#!/usr/bin/env python3
"""
Gilly the axolotl (manual pp. 15-16), redrawn: side view facing right on the shared 60x50 grid.
Signature features: six feathery external gills (three fronds each side), wide head with a soft
smile, tall finned tail, tiny four-toed legs. Swim undulates the tail and streams the gills back.

    python3 tools/gilly_art.py [--preview]
"""
import math
import sys

from pixelkit import Canvas, ellipse_mask, interior, rgb, sparkle, heart, write_character, load_registry, GROUND

OUT = rgb("#4B2944")
PINK = rgb("#F0A6B8")    # body            (skin-mapped)
HI = rgb("#FFD4DF")      # highlight / fin (skin-mapped)
SHD = rgb("#C76D91")     # gills / shade   (skin-mapped)
CRM = rgb("#FFF0D5")     # belly           (skin-mapped)
EYE = rgb("#35253B")
WHT = rgb("#FFFFFF")
CHK = rgb("#FF8FA8")     # cheeks
WATER = rgb("#75C9D0")
BUB = rgb("#C8F5EF")

PALETTES = {
    "default": {},
    "golden": {"#f0a6b8": "#F2C85B", "#ffd4df": "#FFF0A5", "#c76d91": "#C38B2D", "#fff0d5": "#FFF4D0"},
    "wild_type": {"#f0a6b8": "#8C9B62", "#ffd4df": "#C8D19A", "#c76d91": "#55633D", "#fff0d5": "#E8E1BC"},
    "melanoid": {"#f0a6b8": "#4F4B5B", "#ffd4df": "#858093", "#c76d91": "#302D3A", "#fff0d5": "#D6D2C8"},
}

BASE_Y = 31   # body centre line


def frond(cv, x, y, dx, dy, length, color, tip):
    """One feathery gill branch from (x, y) heading (dx, dy): a 1-px stalk with fringe nubs,
    outlined so it reads clearly against the background."""
    pix = {}
    for i in range(length + 1):
        px, py = round(x + dx * i), round(y + dy * i)
        pix[(px, py)] = tip if i == length else color
        if 1 <= i < length and i % 2 == 0:
            pix[(px - round(dy)), (py + round(dx))] = color      # fringe nub
        if 1 <= i < length and i % 2 == 1:
            pix[(px + round(dy)), (py - round(dx))] = color
    for (px, py), c in pix.items():
        for ox, oy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            q = (px + ox, py + oy)
            if q not in pix and cv.get(*q) is None:
                cv.set(q[0], q[1], OUT)
    for (px, py), c in pix.items():
        cv.set(px, py, c)


def draw(dy=0, lean=0, eyes="open", gills=0, bubbles=0, tail=0, swim=False, mouth=False, extra=None):
    cv = Canvas()
    cy = BASE_Y + dy
    hx = 40 + lean          # head centre
    # ---- tail with fin (undulating) ----
    tail_mask, fin_mask = set(), set()
    for x in range(4, 19):
        t = (18 - x) / 14.0                                   # 0 at body, 1 at tip
        wave = round(math.sin(t * 2.6 + tail * math.pi / 2) * 2.2 * t)
        half = max(1, round(3.2 - t * 2.4))
        fin = round(2 + (1 - abs(t - 0.45) * 1.6) * 3)
        for y in range(cy - half, cy + half + 1):
            tail_mask.add((x + lean, y + wave))
        for y in range(cy - half - fin, cy + half + fin):
            fin_mask.add((x + lean, y + wave))
    cv.fill(fin_mask, HI, OUT)
    # ---- far legs (behind) ----
    legs_y = cy + 5
    if not swim:
        cv.pattern(21 + lean, legs_y, ["OO", "SO", "OO"], {"O": OUT, "S": SHD})
        cv.pattern(33 + lean, legs_y, ["OO", "SO", "OO"], {"O": OUT, "S": SHD})
    # ---- body + head ----
    body = set()
    for x in range(16, 34):
        t = (x - 16) / 17.0
        half = round(3 + t * 2.5)
        for y in range(cy - half + 1, cy + half + 1):
            body.add((x + lean, y))
    for (tx, ty) in tail_mask:
        body.add((tx, ty))
    head = ellipse_mask(hx + 0.5, cy - 0.5, 10, 7.6)
    shape = body | head
    cv.fill(shape, PINK, OUT)
    inner = interior(shape)
    # belly
    for (x, y) in inner:
        if y >= cy + 2 and 18 + lean <= x <= hx + 5:
            cv.set(x, y, CRM)
    # back highlight + head shine
    for x in range(20 + lean, 33 + lean):
        if (x, cy - 3) in inner:
            cv.set(x, cy - 3, HI)
    cv.pattern(hx - 5, cy - 6, [".HHH", "HHH.", "HH.."], {"H": HI}, clip=inner)
    # tail spots (wild type keeps them subtle)
    for (x, y) in ((11 + lean, cy - 1), (8 + lean, cy)):
        if (x, y) in shape and cv.get(x, y) == PINK:
            cv.set(x, y, SHD)
    # ---- gills: three feathery fronds each side, a crown behind the head ----
    g = gills
    stream = 0.45 if swim else 0.0
    bases = ((hx - 3, cy - 8), (hx - 6, cy - 6), (hx - 8, cy - 3))
    dirs = ((-0.25, -1.0), (-0.7, -0.75), (-1.0, -0.3))
    for k in range(3):
        bx, by = bases[k]
        ddx, ddy = dirs[k]
        sway = (0.18 if g == 1 else -0.18 if g == 2 else 0.0) * (k + 1) * 0.6
        frond(cv, bx, by, ddx - stream, ddy + sway + stream * 0.8, 5 + (k == 1), SHD, HI)
    # far side: tips peeking above the head's crown
    frond(cv, hx + 1, cy - 8, 0.3 - stream, -1.0, 3, SHD, HI)
    # ---- face ----
    ex, ey = hx + 2, cy - 3
    if eyes in ("open", "wide"):
        cv.pattern(ex, ey, ["EE", "EW"] if eyes == "open" else ["EEE", "EWE", "EEE"], {"E": EYE, "W": WHT}, clip=inner)
        cv.pattern(ex + 5, ey, ["EE", "EW"] if eyes == "open" else ["EE", "WE"], {"E": EYE, "W": WHT}, clip=inner)
    elif eyes == "closed":
        cv.pattern(ex, ey + 1, ["EE"], {"E": EYE}, clip=inner)
        cv.pattern(ex + 5, ey + 1, ["EE"], {"E": EYE}, clip=inner)
    elif eyes == "happy":
        cv.pattern(ex, ey, [".E.", "E.E"], {"E": EYE}, clip=inner)
        cv.pattern(ex + 5, ey, [".E", "E."], {"E": EYE}, clip=inner)
    cv.pattern(ex - 1, ey + 3, ["CC"], {"C": CHK}, clip=inner)
    cv.pattern(ex + 7, ey + 3, ["C"], {"C": CHK}, clip=inner)
    # wide axolotl smile (or an "o" while blowing a bubble)
    if mouth:
        cv.pattern(ex + 3, ey + 3, [".E.", "E.E", ".E."], {"E": EYE}, clip=inner)
    else:
        cv.pattern(ex + 1, ey + 3, ["E....E", ".EEEE."], {"E": EYE}, clip=inner)
    # ---- near legs (front), tucked back while swimming ----
    if swim:
        cv.pattern(23 + lean, cy + 4, ["OOO", "SSO"], {"O": OUT, "S": SHD})
        cv.pattern(35 + lean, cy + 5, ["OOO", "SSO"], {"O": OUT, "S": SHD})
    else:
        cv.pattern(24 + lean, legs_y, ["OO.", "PO.", "PO.", "OOO", "O.O"], {"O": OUT, "P": PINK})
        cv.pattern(36 + lean, legs_y, ["OO.", "PO.", "PO.", "OOO", "O.O"], {"O": OUT, "P": PINK})
    # ---- water strip (same place as before, the aquatic controller expects it) ----
    cv.pattern(11, GROUND - 3, ["..WWWW....WWWW..", ".WW....WW....WW.", "WW..........WW"], {"W": WATER})
    for (x, y) in ((51, 19), (55, 13), (58, 7))[:bubbles]:
        cv.pattern(x, y, [".BB.", "B..B", ".BB."], {"B": BUB})
    if extra:
        extra(cv)
    return cv.image()


CLIPS = {
    "idle": [dict(), dict(gills=1), dict(dy=1, gills=1), dict(gills=2)],
    "sleep": [dict(eyes="closed", bubbles=1, dy=1), dict(eyes="closed", bubbles=2, dy=1), dict(eyes="closed", bubbles=3, dy=1), dict(eyes="closed", bubbles=2, dy=1)],
    "happy": [dict(eyes="happy", extra=lambda cv: sparkle(cv, 50, 14)), dict(dy=-1, eyes="happy", gills=1), dict(dy=-2, eyes="happy", gills=2, extra=lambda cv: sparkle(cv, 52, 12)),
              dict(dy=-1, eyes="happy", gills=1), dict(eyes="happy"), dict(dy=1, eyes="happy")],
    "curious": [dict(eyes="wide"), dict(eyes="wide", lean=1, gills=1), dict(eyes="wide", lean=1, gills=2), dict(eyes="wide")],
    "startled": [dict(eyes="wide", dy=1, gills=2), dict(eyes="wide", dy=-2, gills=1, bubbles=2), dict(eyes="wide", dy=-1, gills=2), dict(eyes="wide")],
    "pet_reaction": [dict(eyes="happy", extra=lambda cv: heart(cv, 47, 12)), dict(eyes="happy", dy=-1, gills=1, extra=lambda cv: heart(cv, 49, 10)),
                     dict(eyes="happy", gills=2, extra=lambda cv: heart(cv, 51, 8)), dict(eyes="happy")],
    "blink": [dict(eyes="half") if False else dict(eyes="closed"), dict(eyes="closed"), dict(eyes="closed")],
    "swim": [dict(swim=True, tail=i, gills=i % 3, dy=(-1 if i in (2, 3) else 1 if i in (6, 7) else 0)) for i in range(8)],
    "float": [dict(dy=-1, bubbles=1, gills=1), dict(dy=0, bubbles=2, gills=2), dict(dy=1, bubbles=3, gills=1), dict(dy=0, bubbles=2)],
    "gill_wiggle": [dict(gills=1, eyes="happy"), dict(gills=2, eyes="happy"), dict(gills=1, eyes="happy"), dict(gills=2)],
    "rest": [dict(eyes="closed", dy=1), dict(eyes="closed", dy=1, gills=1), dict(eyes="closed", dy=1), dict(eyes="closed", dy=1, gills=2)],
    "bubble": [dict(mouth=True), dict(mouth=True, bubbles=1), dict(bubbles=2), dict(mouth=True, bubbles=2), dict(bubbles=3), dict(eyes="happy", bubbles=3)],
}


if __name__ == "__main__":
    clips = {name: [draw(**dict(frame)) for frame in frames] for name, frames in CLIPS.items()}
    write_character("gilly", clips, PALETTES, load_registry(), anchor_x=30.5, preview="--preview" in sys.argv)
