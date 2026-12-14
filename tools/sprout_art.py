#!/usr/bin/env python3
"""Sprout the frog, drawn as original pixel art on the shared 60x50 grid."""
import sys

from pixelkit import Canvas, ellipse_mask, interior, rgb, sparkle, heart, write_character, load_registry, GROUND

OUT = rgb("#263A32")
GREEN = rgb("#8FCB78")
HI = rgb("#C7ED9C")
SHD = rgb("#4F925C")
CRM = rgb("#FFF0C8")
EYE = rgb("#182B25")
WHT = rgb("#FFFFFF")
RED = rgb("#E7767F")
WING = rgb("#F2A6B8")

PALETTES = {
    "default": {},
    "strawberry": {"#8fcb78": "#E58B86", "#c7ed9c": "#FFC8B5", "#4f925c": "#B95A5C", "#fff0c8": "#FFF0D4"},
    "blueberry": {"#8fcb78": "#86A9D8", "#c7ed9c": "#C4D7F2", "#4f925c": "#4E6DAD", "#fff0c8": "#FFF0D4"},
    "golden": {"#8fcb78": "#E8C45B", "#c7ed9c": "#FFF0A1", "#4f925c": "#B38A2C", "#fff0c8": "#FFF4D8"},
}


def draw(dy=0, lean=0, eyes="open", mouth=False, tongue=False, extra=None):
    cv = Canvas()
    cx, cy = 30 + lean, 29 + dy
    body = ellipse_mask(cx, cy, 14, 8)
    cv.fill(body, GREEN, OUT)
    inner = interior(body)
    cv.fill(ellipse_mask(cx + 2, cy + 3, 9, 4) & inner, CRM)
    cv.pattern(cx - 9, cy - 4, [".HHH.", "HHHHH", ".HHH."], {"H": HI}, clip=inner)
    # Wide feet and the optional head sprout.
    cv.pattern(cx - 11, cy + 6, [".OOO.", "OGGGO", ".GGG."], {"O": OUT, "G": SHD})
    cv.pattern(cx + 7, cy + 6, [".OOO.", "OGGGO", ".GGG."], {"O": OUT, "G": SHD})
    cv.pattern(cx - 2, cy - 10, ["..OO..", ".OGGO.", "OGGGGO", "..GG.."], {"O": OUT, "G": GREEN})
    if eyes == "closed":
        cv.pattern(cx + 5, cy - 5, ["EEE"], {"E": EYE})
    elif eyes == "wide":
        cv.pattern(cx + 5, cy - 6, ["EEE", "EWE", "EEE"], {"E": EYE, "W": WHT})
    else:
        cv.pattern(cx + 5, cy - 5, ["EEE", "EWE", "EEE"], {"E": EYE, "W": WHT})
    if mouth:
        cv.pattern(cx + 8, cy + 1, ["EEE", ".E."], {"E": EYE})
    if tongue:
        cv.pattern(cx + 10, cy + 1, ["RRRR", "...R"], {"R": RED})
    if extra:
        extra(cv)
    return cv.image()


CLIPS = {
    "idle": [dict(), dict(dy=1), dict(lean=1), dict()],
    "sleep": [dict(eyes="closed"), dict(eyes="closed", dy=1), dict(eyes="closed"), dict(eyes="closed")],
    "happy": [dict(eyes="wide", extra=lambda cv: sparkle(cv, 48, 14)), dict(dy=1, eyes="wide"), dict(eyes="wide", extra=lambda cv: sparkle(cv, 48, 14)), dict(dy=1, eyes="wide"), dict(eyes="wide"), dict(dy=-1, eyes="wide")],
    "curious": [dict(eyes="wide"), dict(eyes="wide", lean=1), dict(eyes="wide", lean=1), dict(eyes="wide")],
    "startled": [dict(eyes="wide", dy=1), dict(eyes="wide", dy=2), dict(eyes="wide", dy=1), dict(eyes="wide")],
    "pet_reaction": [dict(eyes="wide", extra=lambda cv: heart(cv, 45, 15)), dict(eyes="wide", dy=1, extra=lambda cv: heart(cv, 48, 13)), dict(eyes="wide", extra=lambda cv: heart(cv, 51, 15)), dict()],
    "blink": [dict(eyes="closed"), dict(eyes="closed"), dict(eyes="closed")],
    "crouch": [dict(dy=2), dict(dy=1), dict(dy=2)],
    "hop": [dict(dy=0, eyes="wide"), dict(dy=1, eyes="wide"), dict(dy=1, eyes="wide"), dict(dy=0), dict(dy=-1), dict()],
    "land": [dict(dy=-1), dict(dy=1), dict()],
    "croak": [dict(mouth=True), dict(mouth=True, dy=1), dict(mouth=True), dict()],
    "tongue_catch": [dict(eyes="wide"), dict(eyes="wide", tongue=True), dict(eyes="wide", tongue=True), dict(eyes="wide", tongue=True), dict(eyes="wide"), dict()],
    "peek": [dict(eyes="wide", dy=1), dict(eyes="wide", lean=1), dict(eyes="wide"), dict()],
}


if __name__ == "__main__":
    clips = {name: [draw(**dict(frame)) for frame in frames] for name, frames in CLIPS.items()}
    write_character("sprout", clips, PALETTES, load_registry(), anchor_x=30.5, preview="--preview" in sys.argv)
