#!/usr/bin/env python3
"""Noodle the ball python: a constant-length, side-view pixel noodle."""
import math
import sys
from pixelkit import Canvas, ellipse_mask, interior, rgb, sparkle, heart, write_character, load_registry, GROUND

OUT = rgb("#38251F")
BODY = rgb("#B98252")
MARK = rgb("#B98253")  # marker: piebald skin turns these patches cream
HI = rgb("#D5A36C")
SHD = rgb("#7B4C32")
CRM = rgb("#F1D9B0")
EYE = rgb("#20171A")
WHT = rgb("#FFFFFF")
PNK = rgb("#E99B9D")
TONGUE = rgb("#D86E83")

PALETTES = {
    "default": {"#b98253": "#b98252"},
    "banana": {"#b98252": "#D9B64D", "#b98253": "#D9B64D", "#d5a36c": "#F0D879", "#7b4c32": "#9B7A2E"},
    "piebald": {"#b98252": "#F1D9B0", "#b98253": "#F8F2DF", "#d5a36c": "#FFF9EC", "#7b4c32": "#C7B58F"},
    "lavender": {"#b98252": "#9E83B8", "#b98253": "#9E83B9", "#d5a36c": "#C7B4D8", "#7b4c32": "#67527F"},
}


def draw(dy=0, head_dy=0, eyes="open", tongue=False, phase=0, extra=None):
    cv = Canvas()
    # The body always occupies the same x span; only the head rises and the belly shading moves.
    body = set()
    for x in range(12, 47):
        bend = round(1.5 * math.sin((x - 12) / 4.2 + phase * 0.55))
        center = 38 + bend
        for y in range(center - 4 + dy, center + 5 + dy):
            body.add((x, y))
    cv.fill(body, BODY, OUT)
    inner = interior(body)
    for x, y in ((18, 36), (19, 37), (27, 36), (28, 37), (36, 36), (37, 37), (42, 39)):
        if (x, y + dy) in inner: cv.set(x, y + dy, MARK)
    for x in range(15, 44):
        if (x, 41 + dy) in inner: cv.set(x, 41 + dy, CRM)
    # Head and jaw, with no eyelid blink animation by design.
    hx, hy = 46, 31 + dy + head_dy
    head = ellipse_mask(hx, hy, 8, 7)
    cv.fill(head, BODY, OUT)
    hin = interior(head)
    cv.pattern(hx - 4, hy - 4, [".HHH.", "HHHHH", ".HHH."], {"H": HI}, clip=hin)
    cv.pattern(hx + 1, hy - 3, ["EE", "WE", "EE"] if eyes == "open" else ["EEE", "EWE", "EEE"], {"E": EYE, "W": WHT}, clip=hin)
    cv.pattern(hx + 5, hy + 1, ["PP"], {"P": PNK}, clip=hin)
    cv.pattern(hx + 6, hy + 2, ["OO", ".O"], {"O": OUT})
    if tongue:
        cv.pattern(hx + 8, hy + 3, ["TTTT", "..T.T"], {"T": TONGUE})
    if extra: extra(cv)
    return cv.image()


CLIPS = {
    "idle": [dict(), dict(dy=1), dict(dy=1), dict()],
    "sleep": [dict(eyes="open", extra=lambda cv: cv.pattern(51, 21, ["ZZZ", ".Z.", "ZZZ"], {"Z": rgb("#806A9A")})), dict(eyes="open"), dict(eyes="open"), dict(eyes="open")],
    "happy": [dict(extra=lambda cv: sparkle(cv, 51, 19)), dict(dy=-1), dict(extra=lambda cv: sparkle(cv, 51, 19)), dict(dy=1), dict(), dict()],
    "curious": [dict(head_dy=-1), dict(head_dy=-2, extra=lambda cv: sparkle(cv, 52, 18)), dict(head_dy=-1), dict()],
    "startled": [dict(head_dy=1), dict(head_dy=2), dict(head_dy=1), dict()],
    "pet_reaction": [dict(extra=lambda cv: heart(cv, 49, 17)), dict(head_dy=-1, extra=lambda cv: heart(cv, 52, 15)), dict(extra=lambda cv: heart(cv, 55, 17)), dict()],
    "slither": [dict(phase=0), dict(phase=1, dy=1), dict(phase=0), dict(phase=-1), dict(phase=0), dict(phase=1), dict(phase=0), dict(phase=-1)],
    "coil": [dict(phase=0), dict(dy=1), dict(dy=1), dict(head_dy=1), dict(head_dy=1), dict()],
    "uncoil": [dict(head_dy=1), dict(head_dy=1), dict(dy=1), dict(dy=1), dict(phase=-1), dict()],
    "tongue_flick": [dict(), dict(tongue=True), dict(tongue=True, head_dy=-1), dict()],
    "raise_head": [dict(head_dy=0), dict(head_dy=-2), dict(head_dy=-3), dict(head_dy=-2)],
    "peek": [dict(head_dy=-1), dict(head_dy=-2), dict(head_dy=-1), dict()],
}


if __name__ == "__main__":
    clips = {name: [draw(**dict(frame)) for frame in frames] for name, frames in CLIPS.items()}
    write_character("noodle", clips, PALETTES, load_registry(), anchor_x=30.5, preview="--preview" in sys.argv)
