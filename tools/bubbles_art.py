#!/usr/bin/env python3
"""Bubbles the dolphin, drawn as original pixel art on the shared 60x50 grid."""
import sys

from pixelkit import turned, Canvas, ellipse_mask, interior, rgb, sparkle, heart, write_character, load_registry, GROUND

OUT = rgb("#213746")
BLUE = rgb("#58B9D7")
HI = rgb("#91DDEA")
SHD = rgb("#2A789D")
CRM = rgb("#F5E8C5")
PNK = rgb("#F3A2B6")
EYE = rgb("#17303B")
WHT = rgb("#FFFFFF")
WATER = rgb("#6CC9D7")
WATD = rgb("#348CB4")
BUB = rgb("#BDEFF2")

PALETTES = {
    "default": {},
    "sunset_pink": {
        "#58b9d7": "#e58caa", "#91ddea": "#f6bdca", "#2a789d": "#b95d7f",
        "#f5e8c5": "#fff0d0", "#6cc9d7": "#ec9eb4", "#348cb4": "#ad5f7c",
    },
    "arctic_white": {
        "#58b9d7": "#d9e8ed", "#91ddea": "#f8ffff", "#2a789d": "#9dbcc8",
        "#f5e8c5": "#fff8e8", "#6cc9d7": "#dceff2", "#348cb4": "#8eafbd",
    },
    "lavender": {
        "#58b9d7": "#a99bd6", "#91ddea": "#d7c9f0", "#2a789d": "#7163a6",
        "#f5e8c5": "#fff0d2", "#6cc9d7": "#b9aadd", "#348cb4": "#685c98",
    },
}


def draw(dy=0, lean=0, eyes="open", ripple=True, flip=False, extra=None):
    cv = Canvas()
    cx, cy = 31 + lean, 29 + dy

    # Tail behind the body: two rounded flukes and a narrow peduncle.
    tail = ellipse_mask(15 + lean, cy, 6, 5)
    cv.fill(tail, BLUE, OUT)
    cv.pattern(9 + lean, cy - 6, ["...OO...", "..OBBO..", ".OBBBBO.", "OOBBBBOO", ".OBBBBO."],
                {"O": OUT, "B": BLUE})
    cv.pattern(15 + lean, cy - 2, ["OOOBB", "OBBBB", "..OBB"], {"O": OUT, "B": SHD})

    # Chubby dolphin body and rounded snout facing right.
    body = ellipse_mask(cx, cy, 15, 8)
    cv.fill(body, BLUE, OUT)
    inner = interior(body)
    belly = ellipse_mask(cx + 4, cy + 3, 10, 5)
    cv.fill(belly & inner, CRM)
    cv.pattern(cx - 8, cy - 5, [".HHH.", "HHHHH", ".HHH."], {"H": HI}, clip=inner)

    # Dorsal fin and near flipper.
    cv.pattern(cx - 2, cy - 10, ["..OO.", ".OBB.", "OBBBB", "..BB."], {"O": OUT, "B": SHD})
    cv.pattern(cx + 1, cy + 5, [".OOO.", "OBBBO", ".OBB."], {"O": OUT, "B": SHD})

    # Beak, eye, cheek and a friendly smile.
    cv.pattern(cx + 11, cy - 3, ["..OOO", ".OBBB", "OBBBB", ".OOO."], {"O": OUT, "B": BLUE})
    if eyes == "closed":
        cv.pattern(cx + 6, cy - 3, ["EEE"], {"E": EYE})
    elif eyes == "half":
        cv.pattern(cx + 6, cy - 4, ["EEE", ".EE."], {"E": EYE})
    elif eyes == "wide":
        cv.pattern(cx + 5, cy - 5, ["EEE", "EWE", "EEE"], {"E": EYE, "W": WHT})
    else:
        cv.pattern(cx + 6, cy - 5, ["EEE", "EWE", "EEE"], {"E": EYE, "W": WHT})
    cv.pattern(cx + 7, cy + 2, ["PP"], {"P": PNK}, clip=inner)
    cv.pattern(cx + 12, cy + 1, ["EE", ".E"], {"E": EYE})

    if ripple:
        cv.pattern(13, GROUND - 3, ["..WWWW....WWWW..", ".WW....WW....WW.", "WW..........WW"],
                   {"W": WATER})
        cv.pattern(18, GROUND - 1, [".DDDDDDDDDD."], {"D": WATD})
    if flip:
        cv.pattern(cx - 3, cy - 13, [".BB.", "BBBB", ".BB."], {"B": HI})
    if extra:
        extra(cv)
    return cv.image()


def bubbles(n):
    def f(cv):
        spots = [(48, 23), (53, 16), (56, 9)]
        for x, y in spots[:n]:
            cv.pattern(x, y, [".BB.", "B..B", ".BB."], {"B": BUB})
    return f


def splash(n):
    def f(cv):
        cv.pattern(10, 37, ["..WW....WW..", ".W..W..W..W.", "W....WW....W"], {"W": WATER})
        for x, y in ((21, 31), (30, 27), (40, 32))[:n]:
            cv.pattern(x, y, [".B.", "BBB", ".B."], {"B": BUB})
    return f


CLIPS = {
    "idle": [dict(), dict(dy=1), dict(dy=1, eyes="half"), dict()],
    "sleep": [dict(eyes="closed", extra=bubbles(1)), dict(eyes="closed", extra=bubbles(2)),
              dict(eyes="closed", extra=bubbles(3)), dict(eyes="closed", extra=bubbles(2))],
    "happy": [dict(eyes="wide", extra=lambda cv: sparkle(cv, 48, 14)), dict(dy=1, eyes="wide"),
              dict(eyes="wide", extra=lambda cv: sparkle(cv, 48, 14)), dict(dy=1, eyes="wide"), dict(eyes="wide"), dict(dy=-1, eyes="wide")],
    "curious": [dict(eyes="wide"), dict(eyes="wide", lean=1, extra=bubbles(1)), dict(eyes="wide", lean=1), dict(eyes="wide")],
    "startled": [dict(eyes="wide", dy=1), dict(eyes="wide", dy=2, extra=splash(1)), dict(eyes="wide", dy=1), dict(eyes="wide")],
    "pet_reaction": [dict(eyes="wide", extra=lambda cv: heart(cv, 45, 15)), dict(eyes="wide", dy=1, extra=lambda cv: heart(cv, 48, 13)), dict(eyes="wide", extra=lambda cv: heart(cv, 51, 15)), dict()],
    "blink": [dict(eyes="half"), dict(eyes="closed"), dict(eyes="half")],
    "swim": [dict(), dict(lean=1), dict(dy=1), dict(lean=-1), dict(), dict(lean=1), dict(dy=1), dict(lean=-1)],
    "surface": [dict(dy=-2, eyes="wide"), dict(dy=-1, eyes="wide"), dict(eyes="wide"), dict(eyes="wide", extra=bubbles(1))],
    "leap": [dict(rot=15), dict(rot=30, ripple=False, eyes="wide"), dict(rot=35, ripple=False, eyes="wide"), dict(rot=20, ripple=False),
             dict(rot=0, ripple=False, eyes="wide"), dict(rot=-20, ripple=False), dict(rot=-35, ripple=False), dict(rot=-15)],
    "flip": [dict(rot=20), dict(rot=65, ripple=False, eyes="wide"), dict(rot=110, ripple=False, eyes="wide"), dict(rot=160, ripple=False),
             dict(rot=205, ripple=False, eyes="wide"), dict(rot=250, ripple=False), dict(rot=300, ripple=False, eyes="wide"), dict(rot=345)],
    "dive": [dict(rot=-10, eyes="wide"), dict(rot=-25, ripple=False), dict(rot=-40, eyes="half", ripple=False), dict(rot=-45, eyes="half", dy=2, ripple=False), dict(rot=-35, dy=3, ripple=False), dict(rot=-15, dy=1)],
    "splash": [dict(ripple=True, extra=splash(1)), dict(ripple=True, extra=splash(2)), dict(ripple=True, extra=splash(3)), dict(ripple=True, extra=splash(2)), dict(ripple=True, extra=splash(1)), dict(ripple=True)],
}


def build(f):
    rot = f.pop("rot", 0)
    img = draw(**f)
    return turned(img, rot, cx=31, cy=29) if rot else img


if __name__ == "__main__":
    clips = {name: [build(dict(frame)) for frame in frames] for name, frames in CLIPS.items()}
    write_character("bubbles", clips, PALETTES, load_registry(), anchor_x=30.5, preview="--preview" in sys.argv)
