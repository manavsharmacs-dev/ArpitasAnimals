#!/usr/bin/env python3
"""Bandit the raccoon, original pixel art on the shared 60x50 companion grid."""
import sys

from pixelkit import Canvas, ellipse_mask, interior, rgb, sparkle, heart, write_character, load_registry, GROUND

OUT = rgb("#2B2430")
FUR = rgb("#8A8796")
HI = rgb("#B9B3C0")
SHD = rgb("#5F5A6C")
CRM = rgb("#F1E4C7")
MASK = rgb("#4B4658")
PNK = rgb("#E9A5B3")
EYE = rgb("#211A24")
WHT = rgb("#FFFFFF")
TAIL = rgb("#706B7D")
BOX = rgb("#C58955")
BOXD = rgb("#8B5737")
APPLE = rgb("#D85E69")
LEAF = rgb("#62A85B")

PALETTES = {
    "default": {},
    "cinnamon": {
        "#8a8796": "#b27862", "#b9b3c0": "#d8a18a", "#5f5a6c": "#824c3c",
        "#4b4658": "#653b35", "#706b7d": "#945746", "#f1e4c7": "#ffe6be",
    },
    "albino": {
        "#8a8796": "#eee8e6", "#b9b3c0": "#fffafa", "#5f5a6c": "#cbbec2",
        "#4b4658": "#b7a1aa", "#706b7d": "#d7c8ca", "#f1e4c7": "#fff4db",
        "#e9a5b3": "#f19aa8",
    },
    "midnight": {
        "#8a8796": "#3f3a58", "#b9b3c0": "#655d82", "#5f5a6c": "#28253e",
        "#4b4658": "#211d35", "#706b7d": "#36304d", "#f1e4c7": "#d8d0e1",
        "#e9a5b3": "#d58aa9",
    },
}


def draw(dy=0, lean=0, eyes="open", tail_phase=0, prop=None, extra=None):
    cv = Canvas()
    cx, cy = 31 + lean, 30 + dy

    # Ringed tail behind the body.
    tail_rows = ["...OOO", "..OTTO", ".OTTTOO", "OTTTTOO", ".OTTTO.", "..OTTO."]
    cv.pattern(10 + lean, cy - 3 + tail_phase, tail_rows,
               {"O": OUT, "T": TAIL})
    cv.pattern(13 + lean, cy - 1 + tail_phase, ["..DD.", ".DD..", "DD..."], {"D": SHD})

    body = ellipse_mask(cx - 2, cy + 4, 13, 9)
    cv.fill(body, FUR, OUT)
    inner = interior(body)
    belly = ellipse_mask(cx + 1, cy + 7, 8, 5)
    cv.fill(belly & inner, CRM)
    cv.pattern(cx - 8, cy - 3, [".HHH.", "HHHHH", ".HHH."], {"H": HI}, clip=inner)

    # Head, mask and ears.
    head = ellipse_mask(cx + 7, cy - 3, 10, 9)
    cv.fill(head, FUR, OUT)
    hin = interior(head)
    cv.pattern(cx, cy - 10, ["OO...OO", "OB...BO", ".OO.OO."], {"O": OUT, "B": FUR})
    cv.pattern(cx - 1, cy - 6, ["..MMMM..", ".MMMMMM.", "MMMMMMMM"], {"M": MASK}, clip=hin)
    if eyes == "closed":
        cv.pattern(cx + 3, cy - 4, ["EE"], {"E": EYE}, clip=hin)
        cv.pattern(cx + 10, cy - 4, ["EE"], {"E": EYE}, clip=hin)
    elif eyes == "half":
        cv.pattern(cx + 3, cy - 5, ["EE", ".E"], {"E": EYE}, clip=hin)
        cv.pattern(cx + 10, cy - 5, ["EE", ".E"], {"E": EYE}, clip=hin)
    elif eyes == "wide":
        cv.pattern(cx + 3, cy - 6, ["EEE", "EWE", "EEE"], {"E": EYE, "W": WHT}, clip=hin)
        cv.pattern(cx + 10, cy - 6, ["EEE", "EWE", "EEE"], {"E": EYE, "W": WHT}, clip=hin)
    else:
        cv.pattern(cx + 4, cy - 6, ["EE", "WE", "EE"], {"E": EYE, "W": WHT}, clip=hin)
        cv.pattern(cx + 11, cy - 6, ["EE", "WE", "EE"], {"E": EYE, "W": WHT}, clip=hin)
    cv.pattern(cx + 5, cy + 1, ["PP"], {"P": PNK}, clip=hin)
    cv.pattern(cx + 13, cy - 1, ["OOO", ".OO"], {"O": OUT})

    # Little paws, with an optional drawn-only prop.
    cv.pattern(cx - 7, GROUND - 5, ["OOO", "O.O", "OOO"], {"O": OUT})
    cv.pattern(cx + 6, GROUND - 5, ["OOO", "O.O", "OOO"], {"O": OUT})
    if prop == "box":
        cv.pattern(46, 34, ["OOOOOO", "OBBBBO", "OBDDBO", "OBBBBO", "OOOOOO"], {"O": BOXD, "B": BOX, "D": BOXD})
    elif prop == "apple":
        cv.pattern(50, 33, [".OO.", "OAAO", "AAAA", ".AA."], {"O": LEAF, "A": APPLE})
    if extra:
        extra(cv)
    return cv.image()


CLIPS = {
    "idle": [dict(), dict(dy=1), dict(dy=1, eyes="half"), dict()],
    "sleep": [dict(eyes="closed"), dict(eyes="closed", dy=1), dict(eyes="closed", dy=1), dict(eyes="closed")],
    "happy": [dict(eyes="wide", extra=lambda cv: sparkle(cv, 47, 13)), dict(eyes="wide", dy=-1),
              dict(eyes="wide", extra=lambda cv: sparkle(cv, 47, 13)), dict(eyes="wide", dy=1), dict(eyes="wide"), dict()],
    "curious": [dict(eyes="wide"), dict(eyes="wide", lean=1), dict(eyes="wide", lean=1, extra=lambda cv: sparkle(cv, 49, 12)), dict(eyes="wide")],
    "startled": [dict(eyes="wide", dy=1), dict(eyes="wide", dy=2), dict(eyes="wide", dy=1), dict(eyes="wide")],
    "pet_reaction": [dict(eyes="wide", extra=lambda cv: heart(cv, 47, 13)), dict(eyes="wide", dy=-1, extra=lambda cv: heart(cv, 50, 11)), dict(eyes="wide", extra=lambda cv: heart(cv, 53, 13)), dict()],
    "blink": [dict(eyes="half"), dict(eyes="closed"), dict(eyes="half")],
    "scurry": [dict(tail_phase=0, lean=-1), dict(tail_phase=1, lean=1), dict(tail_phase=0, lean=-1), dict(tail_phase=-1, lean=1),
               dict(tail_phase=0, lean=-1), dict(tail_phase=1, lean=1), dict(tail_phase=0, lean=-1), dict(tail_phase=-1, lean=1)],
    "climb": [dict(tail_phase=0), dict(tail_phase=-1, dy=1), dict(tail_phase=0), dict(tail_phase=1), dict(tail_phase=0), dict(tail_phase=-1), dict(tail_phase=0), dict(tail_phase=1)],
    "peek": [dict(eyes="closed"), dict(eyes="wide"), dict(eyes="wide", lean=1), dict(eyes="wide")],
    "rummage": [dict(prop="box", eyes="wide"), dict(prop="box", eyes="wide", dy=-1), dict(prop="box"), dict(prop="box", eyes="wide"),
                dict(prop="box", dy=1), dict(prop="box"), dict(prop="box", eyes="wide"), dict(prop="box")],
    "carry": [dict(prop="box", lean=-1), dict(prop="box", lean=1), dict(prop="box", lean=-1), dict(prop="box", lean=1), dict(prop="box"), dict(prop="box")],
    "snack": [dict(prop="apple"), dict(prop="apple", eyes="wide"), dict(prop="apple", dy=-1), dict(prop="apple"), dict(prop="apple", eyes="wide"), dict()],
}


if __name__ == "__main__":
    clips = {name: [draw(**dict(frame)) for frame in frames] for name, frames in CLIPS.items()}
    write_character("bandit", clips, PALETTES, load_registry(), anchor_x=30.5, preview="--preview" in sys.argv)
