#!/usr/bin/env python3
"""
Noodle the ball python (manual pp. 11-12), redrawn: a thick round snake whose body follows a spine.
Signature features: golden blotches with dark rims, cream jaw, round head, tongue flick.
The spine always has the same number of points at the same spacing, so his length never changes:
slither is a travelling S-wave, coil winds the same spine into a pile. No legs, no blinking.

    python3 tools/noodle_art.py [--preview]
"""
import math
import sys
from pixelkit import Canvas, ellipse_mask, interior, rgb, sparkle, heart, write_character, load_registry, GROUND

OUT = rgb("#38251F")
BODY = rgb("#B98252")     # (skin-mapped)
MARK = rgb("#B98253")     # blotch marker: golden by default, white patches in Piebald
HI = rgb("#D5A36C")       # (skin-mapped)
SHD = rgb("#7B4C32")      # blotch rims / shade (skin-mapped)
CRM = rgb("#F1D9B0")      # jaw / belly
EYE = rgb("#20171A")
WHT = rgb("#FFFFFF")
PNK = rgb("#E99B9D")
TONGUE = rgb("#D86E83")

PALETTES = {
    "default": {"#b98253": "#E2B567"},
    "banana": {"#b98252": "#D9B64D", "#b98253": "#FFF1B0", "#d5a36c": "#F0D879", "#7b4c32": "#9B7A2E"},
    "piebald": {"#b98252": "#B98252", "#b98253": "#FBF6E9", "#d5a36c": "#D5A36C", "#7b4c32": "#7B4C32"},
    "lavender": {"#b98252": "#9E83B8", "#b98253": "#E6C77A", "#d5a36c": "#C7B4D8", "#7b4c32": "#67527F"},
}

N = 44            # spine points (constant length)
STEP = 0.95       # spacing in pixels
BASE = GROUND - 3


def spine(phase=0.0, coil=0.0, lift=0.0):
    """Points tail -> head. phase moves the S-wave; coil 0..1 winds it into a pile; lift raises the head."""
    straight = []
    for i in range(N):
        x = 8 + i * STEP * 0.98
        amp = 2.2 * min(1, i / 8) * (1 - i / (N * 1.6))
        straight.append((x, BASE - amp * math.sin(i * 0.42 - phase * math.pi / 2)))
    wound = []
    cx, cy = 28, BASE - 3
    for i in range(N):
        t = i / (N - 1)
        a = -math.pi * 0.2 + t * math.pi * 3.0
        r = 10 - t * 7
        wound.append((cx + r * math.cos(a), cy + r * math.sin(a) * 0.5 - t * 5))
    pts = [(s[0] * (1 - coil) + w[0] * coil, s[1] * (1 - coil) + w[1] * coil) for s, w in zip(straight, wound)]
    # raise the neck (last 9 points) for curious / raise_head / peek
    out = []
    for i, (x, y) in enumerate(pts):
        k = max(0.0, (i - (N - 10)) / 9.0)
        out.append((x + k * lift * 0.5, y - k * k * lift))
    return out


def draw(phase=0.0, coil=0.0, lift=0.0, eyes="open", tongue=0, dy=0, extra=None):
    cv = Canvas()
    lift = lift + 7 * coil            # coiled: his head pokes up out of the top of the pile
    pts = [(x, y + dy) for (x, y) in spine(phase, coil, lift)]
    # ---- body: stamp circles along the spine (tail tapers) ----
    body = set()
    layers = []
    for i, (x, y) in enumerate(pts):
        r = 1.4 + min(1.0, i / 12) * 2.4
        disc = ellipse_mask(x + 0.5, y + 0.5, r, r)
        body |= disc
        layers.append(disc)
    cv.fill(body, BODY, OUT)
    inner = interior(body)
    # belly shading on the lower edge, highlight on top
    for (x, y) in inner:
        below = (x, y + 1) not in inner
        above = (x, y - 2) not in body
        if below:
            cv.set(x, y, CRM if coil < 0.5 else SHD)
        elif above:
            cv.set(x, y, HI)
    # ---- blotches: golden patches with dark rims, evenly along the body ----
    for i in range(6, N - 9, 6):
        x, y = pts[i]
        rim = ellipse_mask(x + 0.5, y - 0.5, 2.2, 1.6) & inner
        for (px, py) in rim:
            cv.set(px, py, SHD)
        for (px, py) in ellipse_mask(x + 0.5, y - 0.5, 1.3, 0.9) & inner:
            cv.set(px, py, MARK)
    # ---- head: rounded wedge past the last spine point ----
    (x1, y1), (x0, y0) = pts[-1], pts[-4]
    ang = math.atan2(y1 - y0, x1 - x0)
    hx, hy = x1 + math.cos(ang) * 3, y1 + math.sin(ang) * 3
    head = ellipse_mask(hx + 0.5, hy + 0.5, 6.2, 4.8)
    cv.fill(head, BODY, OUT)
    hin = interior(head)
    for (x, y) in hin:
        if y >= round(hy) + 2:
            cv.set(x, y, CRM)                                 # cream jaw
    cv.pattern(round(hx) - 3, round(hy) - 3, ["HH.", "H.."], {"H": HI}, clip=hin)
    ex, ey = round(hx) + 1, round(hy) - 2
    if eyes == "happy":
        cv.pattern(ex, ey, [".E.", "E.E"], {"E": EYE}, clip=hin)
    elif eyes == "wide":
        cv.pattern(ex, ey - 1, ["EEE", "EWE", "EEE"], {"E": EYE, "W": WHT}, clip=hin)
    else:
        cv.pattern(ex, ey, ["EE", "WE"], {"E": EYE, "W": WHT}, clip=hin)   # snakes don't blink
    cv.pattern(ex - 3, ey + 3, ["P"], {"P": PNK}, clip=hin)
    cv.set(round(hx) + 5, round(hy), OUT)                     # nostril
    if tongue:
        tx, ty = round(hx) + 6, round(hy) + 1
        cv.pattern(tx, ty, ["TTT.", "...T"] if tongue == 1 else ["TTTTT.", "....T.", ".....T"], {"T": TONGUE})
    if extra:
        extra(cv)
    return cv.image()


def zz(n):
    def f(cv):
        for i in range(n):
            cv.pattern(40 + i * 4, 24 - i * 5, ["ZZZ", ".Z.", "ZZZ"], {"Z": rgb("#806A9A")})
    return f


CLIPS = {
    "idle": [dict(phase=0), dict(phase=0.15), dict(phase=0.3, tongue=1), dict(phase=0.15)],
    "sleep": [dict(coil=1, extra=zz(1)), dict(coil=1, dy=1, extra=zz(2)), dict(coil=1, extra=zz(3)), dict(coil=1, dy=1, extra=zz(2))],
    "happy": [dict(lift=3, eyes="happy", extra=lambda cv: sparkle(cv, 50, 18)), dict(lift=5, eyes="happy", phase=0.5), dict(lift=6, eyes="happy", phase=1, extra=lambda cv: sparkle(cv, 54, 14)),
              dict(lift=5, eyes="happy", phase=1.5), dict(lift=3, eyes="happy", phase=2), dict(lift=1, eyes="happy")],
    "curious": [dict(lift=2, eyes="wide"), dict(lift=5, eyes="wide", tongue=1), dict(lift=6, eyes="wide", tongue=2), dict(lift=4, eyes="wide")],
    "startled": [dict(lift=3, eyes="wide", coil=0.3), dict(lift=4, eyes="wide", coil=0.6), dict(lift=4, eyes="wide", coil=0.7), dict(lift=3, eyes="wide", coil=0.5)],
    "pet_reaction": [dict(lift=3, eyes="happy", extra=lambda cv: heart(cv, 46, 12)), dict(lift=4, eyes="happy", extra=lambda cv: heart(cv, 48, 10)),
                     dict(lift=4, eyes="happy", extra=lambda cv: heart(cv, 50, 8)), dict(lift=2, eyes="happy")],
    "slither": [dict(phase=i * 0.5) for i in range(8)],
    "coil": [dict(coil=0.0), dict(coil=0.2), dict(coil=0.4), dict(coil=0.6), dict(coil=0.8), dict(coil=1.0)],
    "uncoil": [dict(coil=1.0), dict(coil=0.8), dict(coil=0.6), dict(coil=0.4), dict(coil=0.2), dict(coil=0.0)],
    "tongue_flick": [dict(lift=1), dict(lift=1, tongue=1), dict(lift=1, tongue=2), dict(lift=1, tongue=1)],
    "raise_head": [dict(lift=2), dict(lift=4), dict(lift=6, eyes="wide"), dict(lift=5)],
    "peek": [dict(coil=1, lift=0), dict(coil=1, lift=3), dict(coil=1, lift=5, eyes="wide"), dict(coil=1, lift=4, tongue=1)],
}


if __name__ == "__main__":
    clips = {name: [draw(**dict(frame)) for frame in frames] for name, frames in CLIPS.items()}
    write_character("noodle", clips, PALETTES, load_registry(), anchor_x=30.5, preview="--preview" in sys.argv)
