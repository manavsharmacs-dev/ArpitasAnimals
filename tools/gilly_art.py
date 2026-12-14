#!/usr/bin/env python3
"""Gilly the axolotl, drawn as original pastel pixel art on the shared 60x50 grid."""
import sys

from pixelkit import Canvas, ellipse_mask, interior, rgb, sparkle, heart, write_character, load_registry, GROUND

OUT = rgb("#4B2944")
PINK = rgb("#F0A6B8")
HI = rgb("#FFD4DF")
SHD = rgb("#C76D91")
CRM = rgb("#FFF0D5")
EYE = rgb("#35253B")
WHT = rgb("#FFFFFF")
WATER = rgb("#75C9D0")
BUB = rgb("#C8F5EF")

PALETTES = {
    "default": {},
    "golden": {"#f0a6b8": "#F2C85B", "#ffd4df": "#FFF0A5", "#c76d91": "#C38B2D", "#fff0d5": "#FFF4D0"},
    "wild_type": {"#f0a6b8": "#8C9B62", "#ffd4df": "#C8D19A", "#c76d91": "#55633D", "#fff0d5": "#E8E1BC"},
    "melanoid": {"#f0a6b8": "#4F4B5B", "#ffd4df": "#858093", "#c76d91": "#302D3A", "#fff0d5": "#D6D2C8"},
}


def draw(dy=0, lean=0, eyes="open", gills=0, bubbles=0, extra=None):
    cv = Canvas()
    cx, cy = 30 + lean, 29 + dy
    body = ellipse_mask(cx, cy, 15, 8)
    cv.fill(body, PINK, OUT)
    inner = interior(body)
    cv.fill(ellipse_mask(cx + 1, cy + 3, 10, 4) & inner, CRM)
    cv.pattern(cx - 10, cy - 4, [".HHH.", "HHHHH", ".HHH."], {"H": HI}, clip=inner)
    # Finned tail and feet.
    cv.pattern(cx - 15, cy - 5, ["..OOO", ".OPPP", "OPPPP", ".OPP."], {"O": OUT, "P": SHD})
    cv.pattern(cx - 4, cy + 7, [".OO.", "OPPO", ".PP."], {"O": OUT, "P": SHD})
    cv.pattern(cx + 4, cy + 7, [".OO.", "OPPO", ".PP."], {"O": OUT, "P": SHD})
    # Three external gill fans on each side.
    for side in (-1, 1):
        x = cx + side * 13
        cv.pattern(x - 2, cy - 5, [".PP.", "PPPP", ".PP."], {"P": SHD})
        cv.pattern(x - 3, cy - 1, [".HH.", "HHHH", ".HH."], {"H": HI})
    if eyes == "closed":
        cv.pattern(cx + 5, cy - 4, ["EEE"], {"E": EYE})
    elif eyes == "wide":
        cv.pattern(cx + 5, cy - 5, ["EEE", "EWE", "EEE"], {"E": EYE, "W": WHT})
    else:
        cv.pattern(cx + 5, cy - 5, ["EEE", "EWE", "EEE"], {"E": EYE, "W": WHT})
    cv.pattern(cx + 9, cy + 1, ["EE", ".E"], {"E": EYE})
    cv.pattern(11, GROUND - 3, ["..WWWW....WWWW..", ".WW....WW....WW.", "WW..........WW"], {"W": WATER})
    for i, (x, y) in enumerate(((48, 19), (53, 13), (57, 8))[:bubbles]):
        cv.pattern(x, y, [".BB.", "B..B", ".BB."], {"B": BUB})
    if extra:
        extra(cv)
    return cv.image()


def bubble(n):
    return lambda cv: cv.pattern(47, 18, [".BB.", "B..B", ".BB."], {"B": BUB})


CLIPS = {
    "idle": [dict(), dict(dy=1), dict(lean=1), dict()],
    "sleep": [dict(eyes="closed", bubbles=1), dict(eyes="closed", bubbles=2), dict(eyes="closed", bubbles=3), dict(eyes="closed", bubbles=2)],
    "happy": [dict(eyes="wide", extra=lambda cv: sparkle(cv, 48, 14)), dict(dy=1, eyes="wide"), dict(eyes="wide", extra=lambda cv: sparkle(cv, 48, 14)), dict(dy=1, eyes="wide"), dict(eyes="wide"), dict(dy=-1, eyes="wide")],
    "curious": [dict(eyes="wide"), dict(eyes="wide", lean=1, bubbles=1), dict(eyes="wide", lean=1), dict(eyes="wide")],
    "startled": [dict(eyes="wide", dy=1), dict(eyes="wide", dy=2, bubbles=2), dict(eyes="wide", dy=1), dict(eyes="wide")],
    "pet_reaction": [dict(eyes="wide", extra=lambda cv: heart(cv, 45, 15)), dict(eyes="wide", dy=1, extra=lambda cv: heart(cv, 48, 13)), dict(eyes="wide", extra=lambda cv: heart(cv, 51, 15)), dict()],
    "blink": [dict(eyes="closed"), dict(eyes="closed"), dict(eyes="closed")],
    "swim": [dict(), dict(lean=1), dict(dy=1), dict(lean=-1), dict(), dict(lean=1), dict(dy=1), dict(lean=-1)],
    "float": [dict(dy=-1, bubbles=1), dict(dy=0, bubbles=2), dict(dy=1, bubbles=3), dict(dy=0, bubbles=2)],
    "gill_wiggle": [dict(gills=1, lean=-1), dict(gills=2, lean=1), dict(gills=1), dict()],
    "rest": [dict(eyes="closed"), dict(eyes="closed", dy=1), dict(eyes="closed"), dict(eyes="closed")],
    "bubble": [dict(bubbles=1), dict(bubbles=2), dict(bubbles=3), dict(bubbles=2), dict(bubbles=1), dict()],
}


if __name__ == "__main__":
    clips = {name: [draw(**dict(frame)) for frame in frames] for name, frames in CLIPS.items()}
    write_character("gilly", clips, PALETTES, load_registry(), anchor_x=30.5, preview="--preview" in sys.argv)
