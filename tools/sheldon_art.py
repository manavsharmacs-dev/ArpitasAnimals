#!/usr/bin/env python3
"""
Sheldon the turtle, drawn pixel by pixel from the design manual (page 5).
3/4 side view facing right (mirrored by the app to face left), same grid and scale as Zorro/Bruno.

    python3 tools/sheldon_art.py [--preview]

Every frame comes from draw(): one turtle with parameters for the head, legs and shell, so the
retract and emerge frames share exact geometry (emerge is retract reversed).
"""
import sys
from pixelkit import Canvas, ellipse_mask, interior, rgb, zzz, sparkle, heart, write_character, load_registry, GROUND

# ---- Default palette (manual page 5) ----
OUT   = rgb("#4a2f1f")   # outline
SHELL = rgb("#9a6236")   # shell plates          (skin-mapped)
SHL   = rgb("#c88a50")   # shell highlight       (skin-mapped)
SHD   = rgb("#6c4226")   # shell seams           (skin-mapped)
RIM   = rgb("#e0b070")   # shell rim band        (skin-mapped)
SPECK = rgb("#9a6237")   # marker: looks like SHELL by default, becomes stars in Galaxy
GRN   = rgb("#8fbf4a")   # skin
GRL   = rgb("#b5d877")   # skin highlight
GRD   = rgb("#5f8f30")   # skin shadow
CRM   = rgb("#f4dfb0")   # belly
PNK   = rgb("#f2a39a")   # cheeks
EYE   = rgb("#1e1612")
WHT   = rgb("#ffffff")
LEAF  = rgb("#58a83a")
LEAFD = rgb("#3a7a26")

PALETTES = {
    "default": {"#9a6237": "#9a6236"},
    "moss":    {"#9a6236": "#6f7a34", "#9a6237": "#6f7a34", "#c88a50": "#98a556", "#6c4226": "#4e5824", "#e0b070": "#c3c98a"},
    "desert":  {"#9a6236": "#c99a52", "#9a6237": "#c99a52", "#c88a50": "#e6c587", "#6c4226": "#a1702f", "#e0b070": "#f1dcae"},
    "galaxy":  {"#9a6236": "#3b3f8f", "#9a6237": "#fff3b0", "#c88a50": "#6066c8", "#6c4226": "#262a66", "#e0b070": "#8a8fe0"},
    "pink":    {"#9a6236": "#e07a9c", "#9a6237": "#ffd6e4", "#c88a50": "#f4a9c2", "#6c4226": "#b4537a", "#e0b070": "#fbd0dd"},
}

SHELL_CX, SHELL_TOP, SHELL_BOT = 27, 29, 44     # dome spans rows 29..44 when standing
HEAD_CX, HEAD_CY = 47, 35


def draw(head_dx=0, head_dy=0, legs=4, shell_dy=0, eyes="open", walk=None, mouth=False, opening=False,
         peek_eyes=False, extra=None):
    """legs: visible leg length (0 = tucked in); walk: phase 0..7 for stepping; opening: dark front of an empty shell."""
    cv = Canvas()
    sy = shell_dy
    # --- far legs (behind, darker) ---
    def leg(x, length, color, lift=0):
        if length <= 0:
            return
        top = SHELL_BOT + sy - 1
        for y in range(top, min(GROUND, top + length) + 1 - lift):
            for dx in range(4):
                edge = dx in (0, 3) or y == min(GROUND, top + length) - lift
                cv.set(x + dx, y, OUT if edge else color)
    ph = walk if walk is not None else 0
    swing = [0, 1, 1, 0, 0, -1, -1, 0][ph] if walk is not None else 0
    lift_a = 1 if walk is not None and ph in (1, 2) else 0
    lift_b = 1 if walk is not None and ph in (5, 6) else 0
    leg(19 - swing, legs, GRD, lift_b)
    leg(37 + swing, legs, GRD, lift_a)
    # --- tail ---
    if legs > 0:
        cv.pattern(11, 41 + sy, ["OO.", "OGO", ".OO"], {'O': OUT, 'G': GRN})
    # --- head + neck (drawn before the shell, so it slides in behind it) ---
    if head_dx > -11:
        hx, hy = HEAD_CX + head_dx, HEAD_CY + head_dy + (sy if head_dx < 0 else 0)
        neck = set()
        for y in range(hy + 1, hy + 7):
            for x in range(38, hx):
                neck.add((x, y))
        head = ellipse_mask(hx + 0.5, hy + 0.5, 6.5, 6)
        both = neck | head
        cv.fill(both, GRN, OUT)
        inner = interior(both)
        cv.pattern(hx - 4, hy - 4, ["LLL", "LL.", "L.."], {'L': GRL}, clip=inner)
        for (x, y) in inner:
            if y >= hy + 5:
                cv.set(x, y, GRD)
        # face (3/4 view: both eyes, the near one bigger)
        ey = hy - 2
        if eyes in ("open", "wide"):
            cv.pattern(hx + 1, ey, ["EE", "WE", "EE"] if eyes == "open" else ["EEE", "EWE", "EEE"], {'E': EYE, 'W': WHT}, clip=inner)
            cv.pattern(hx - 4, ey, ["EE", "WE", "EE"], {'E': EYE, 'W': WHT}, clip=inner)
        elif eyes == "half":
            cv.pattern(hx + 1, ey + 1, ["EE", "EE"], {'E': EYE}, clip=inner)
            cv.pattern(hx - 4, ey + 1, ["EE", "EE"], {'E': EYE}, clip=inner)
        elif eyes == "closed":
            cv.pattern(hx + 1, ey + 2, ["EE"], {'E': EYE}, clip=inner)
            cv.pattern(hx - 4, ey + 2, ["EE"], {'E': EYE}, clip=inner)
        elif eyes == "happy":
            cv.pattern(hx + 1, ey + 1, [".E.", "E.E"], {'E': EYE}, clip=inner)
            cv.pattern(hx - 4, ey + 1, [".E.", "E.E"], {'E': EYE}, clip=inner)
        cv.pattern(hx + 3, ey + 4, ["PP"], {'P': PNK}, clip=inner)
        cv.pattern(hx - 5, ey + 4, ["P"], {'P': PNK}, clip=inner)
        cv.pattern(hx, ey + 5, ["EE"] if not mouth else ["EE", "EE"], {'E': EYE}, clip=inner)
    # --- shell (dome over the body) ---
    dome = set()
    for (x, y) in ellipse_mask(SHELL_CX + 0.5, SHELL_BOT + sy + 1, 14.5, 16, top_only=True):
        dome.add((x, y))
    cv.fill(dome, SHELL, OUT)
    din = interior(dome)
    # rim band and belly edge
    for x in range(SHELL_CX - 14, SHELL_CX + 15):
        for y in (SHELL_BOT + sy - 2, SHELL_BOT + sy - 1):
            if (x, y) in din:
                cv.set(x, y, RIM)
        cv.set(x, SHELL_BOT + sy, OUT)
    for x in range(SHELL_CX - 11, SHELL_CX + 12):
        if legs > 0:
            cv.set(x, SHELL_BOT + sy + 1, CRM if SHELL_CX - 10 <= x <= SHELL_CX + 10 else OUT)
    # plate seams (segmented shell)
    top = SHELL_BOT + sy - 15
    seams = [
        [(SHELL_CX - 6, top + 4), (SHELL_CX - 7, top + 5), (SHELL_CX - 8, top + 6), (SHELL_CX - 8, top + 7), (SHELL_CX - 8, top + 8)],
        [(SHELL_CX + 6, top + 4), (SHELL_CX + 7, top + 5), (SHELL_CX + 8, top + 6), (SHELL_CX + 8, top + 7), (SHELL_CX + 8, top + 8)],
    ]
    for line in seams:
        for p in line:
            if p in din:
                cv.set(p[0], p[1], SHD)
    for x in range(SHELL_CX - 12, SHELL_CX + 13):
        if (x, top + 9) in din:
            cv.set(x, top + 9, SHD)
    for x in (SHELL_CX - 12, SHELL_CX - 4, SHELL_CX + 4, SHELL_CX + 12):
        for y in range(top + 10, SHELL_BOT + sy - 2):
            if (x, y) in din:
                cv.set(x, y, SHD)
    for x in range(SHELL_CX - 5, SHELL_CX + 6):
        if (x, top + 3) in din:
            cv.set(x, top + 3, SHD)
    # highlights and the marker specks (stars in Galaxy)
    for (x, y) in ((SHELL_CX - 3, top + 1), (SHELL_CX - 2, top + 1), (SHELL_CX - 4, top + 2), (SHELL_CX - 10, top + 6),
                   (SHELL_CX - 11, top + 7), (SHELL_CX + 2, top + 5), (SHELL_CX - 7, top + 11), (SHELL_CX + 9, top + 11)):
        if (x, y) in din and cv.get(x, y) == SHELL:
            cv.set(x, y, SHL)
    for (x, y) in ((SHELL_CX + 1, top + 2), (SHELL_CX - 5, top + 6), (SHELL_CX + 4, top + 7), (SHELL_CX + 10, top + 7),
                   (SHELL_CX - 1, top + 12), (SHELL_CX + 7, top + 12), (SHELL_CX - 9, top + 12)):
        if (x, y) in din and cv.get(x, y) == SHELL:
            cv.set(x, y, SPECK)
    # dark opening at the front when he's tucked in
    if opening or peek_eyes:
        for y in range(SHELL_BOT + sy - 4, SHELL_BOT + sy):
            for x in (SHELL_CX + 12, SHELL_CX + 13):
                if (x, y) in dome:
                    cv.set(x, y, OUT)
        if peek_eyes:
            cv.set(SHELL_CX + 12, SHELL_BOT + sy - 3, WHT)
            cv.set(SHELL_CX + 13, SHELL_BOT + sy - 3, EYE)
    # --- near legs (in front) ---
    leg(16 + swing, legs, GRN, lift_a)
    leg(34 - swing, legs, GRN, lift_b)
    if extra:
        extra(cv)
    return cv.image()


def leaf(size):
    def f(cv):
        if size == 2:
            cv.pattern(54, 37, [".LL", "LLD", "LDD", ".D."], {'L': LEAF, 'D': LEAFD})
        elif size == 1:
            cv.pattern(54, 38, ["LL", "LD"], {'L': LEAF, 'D': LEAFD})
    return f


def zz(n):
    return lambda cv: zzz(cv, n, 50, 28, rgb("#6a5a9a"))


def bang(cv):
    cv.pattern(52, 21, ["OO", "OO", "OO", "..", "OO"], {'O': OUT})


def sparkles(cv):
    sparkle(cv, 40, 22)
    sparkle(cv, 55, 26)


# Retract: head slides into the shell, legs tuck, shell settles to the ground.
RETRACT = [
    dict(),
    dict(head_dx=-3, legs=3, eyes="half"),
    dict(head_dx=-6, legs=2, shell_dy=1, eyes="closed"),
    dict(head_dx=-9, legs=1, shell_dy=2, eyes="closed"),
    dict(head_dx=-11, legs=0, shell_dy=3, peek_eyes=True),
    dict(head_dx=-11, legs=0, shell_dy=3, opening=True),
]

CLIPS = {
    "idle":    [dict(), dict(head_dy=1), dict(head_dy=1, shell_dy=0), dict()],
    "blink":   [dict(eyes="half"), dict(eyes="closed"), dict(eyes="half")],
    "sleep":   [dict(head_dy=4, eyes="closed", extra=zz(1)), dict(head_dy=4, eyes="closed", extra=zz(2)),
                dict(head_dy=4, eyes="closed", extra=zz(3)), dict(head_dy=4, eyes="closed", extra=zz(2))],
    "walk":    [dict(walk=i, head_dy=(1 if i in (2, 3, 6, 7) else 0)) for i in range(8)],
    "retract": RETRACT,
    "hidden":  [RETRACT[-1]],
    "peek":    [dict(head_dx=-11, legs=0, shell_dy=3, opening=True), dict(head_dx=-11, legs=0, shell_dy=3, peek_eyes=True),
                dict(head_dx=-9, legs=0, shell_dy=3, eyes="open"), dict(head_dx=-7, legs=0, shell_dy=3, eyes="wide")],
    "emerge":  list(reversed(RETRACT)),
    "nibble":  [dict(extra=leaf(2)), dict(head_dx=1, mouth=True, extra=leaf(2)), dict(head_dx=1, extra=leaf(1)),
                dict(head_dx=1, mouth=True, extra=leaf(1)), dict(eyes="happy"), dict(eyes="happy", head_dy=1)],
    "happy":   [dict(eyes="happy"), dict(eyes="happy", head_dy=-1, extra=sparkles), dict(eyes="happy", head_dy=-2),
                dict(eyes="happy", head_dy=-1, extra=sparkles), dict(eyes="happy"), dict(eyes="happy", head_dy=1)],
    "curious": [dict(eyes="wide"), dict(eyes="wide", head_dx=1, extra=bang), dict(eyes="wide", head_dx=1, extra=bang), dict(eyes="wide")],
    "startled": [dict(eyes="wide"), dict(eyes="wide", head_dx=-2, extra=bang), dict(eyes="wide", head_dx=-3, extra=bang), dict(eyes="wide", head_dx=-2)],
    "pet_reaction": [dict(eyes="happy", extra=lambda cv: heart(cv, 48, 22)), dict(eyes="happy", head_dy=-1, extra=lambda cv: heart(cv, 48, 20)),
                     dict(eyes="happy", head_dy=-1, extra=lambda cv: heart(cv, 48, 18)), dict(eyes="happy")],
}

if __name__ == "__main__":
    clips = {name: [draw(**dict(f)) for f in frames] for name, frames in CLIPS.items()}
    write_character("sheldon", clips, PALETTES, load_registry(), anchor_x=SHELL_CX + 3.5, preview="--preview" in sys.argv)
