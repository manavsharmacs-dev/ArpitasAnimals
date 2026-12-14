#!/usr/bin/env python3
"""
Bandit the raccoon (manual pp. 9-10): realistic style like Zorro/Bruno, kept cute.
Hunched back (rump higher than shoulders), grizzled grey fur, pointed snout, black mask with
white brows and muzzle, white-rimmed ears, dark hand-like paws, bushy ringed tail.
Climb stands up and reaches; rummage/carry/snack use drawn props only (no real files).

    python3 tools/bandit_art.py [--preview]
"""
import sys
from pixelkit import rgb, sparkle, heart, write_character, load_registry, GROUND
from realkit import Figure, poly, ell, capsule, eye

OUT = rgb("#221c22")
F0, F1, F2, F3 = rgb("#5e5a64"), rgb("#7e7a86"), rgb("#9c98a3"), rgb("#b9b5bf")   # grizzled fur
MK = rgb("#26222a")                                                             # mask, rings, paws
WH0, WH1 = rgb("#d8d4d6"), rgb("#f2eff0")                                       # brows, muzzle, ear rims
LG0, LG1 = rgb("#3a3640"), rgb("#4c4852")                                       # lower legs
EYE, SHINE = rgb("#0c0a0e"), rgb("#ffffff")
NOSE = rgb("#141014")
BOX, BOXD, BOXL = rgb("#c58955"), rgb("#8b5737"), rgb("#ddb07a")
APPLE, LEAF, SOCK = rgb("#d85e69"), rgb("#62a85b"), rgb("#f2a7c3")


def m(c):
    return "#%02x%02x%02x" % c[:3]


PALETTES = {
    "default": {},
    "cinnamon": {m(F0): "#7a4632", m(F1): "#9c5e42", m(F2): "#b87654", m(F3): "#cf9270", m(MK): "#4a2a20",
                 m(LG0): "#5a3426", m(LG1): "#6e4232", m(WH0): "#ecd8c0", m(WH1): "#fff0dc"},
    "albino": {m(F0): "#cfc6c6", m(F1): "#e2dbda", m(F2): "#efe9e8", m(F3): "#f8f4f3", m(MK): "#e6b4bc",
               m(LG0): "#d8c4c4", m(LG1): "#e4d4d4", m(EYE): "#b0404e", m(NOSE): "#d88a96"},
    "midnight": {m(F0): "#2a2638", m(F1): "#3c3650", m(F2): "#4e4766", m(F3): "#62597c", m(MK): "#14121c",
                 m(LG0): "#1e1a28", m(LG1): "#2a2536", m(WH0): "#b4a8d0", m(WH1): "#cfc4e6"},
}

FUR = [F0, F1, F2, F3]
LEGS = [LG0, LG1, LG1]
WHITE = [WH0, WH1, WH1]


def tail(fig, base, upright=False, wag=0):
    """Bushy tail with dark rings: a chain of discs from the rump."""
    bx, by = base
    discs = []
    for i in range(10):
        t = i / 9
        if upright:
            x, y = bx - 2 - i * 1.3, by + 1 - i * 0.15 + wag * t
        else:
            x, y = bx - 1 - i * 1.25, by + 1 + i * 0.55 - wag * t * 2 - t * t * 3
        discs.append((x, y, 3.3 - t * 1.1))
    allm = set()
    for (x, y, r) in discs:
        allm |= ell(x, y, r, r)
    fig.add(allm, FUR, light=0.25, dark=0.7, tex=0.08, seed=21)
    # rings: narrow dark bands across the tail, plus a dark tip
    for i, (x, y, r) in enumerate(discs):
        if i in (2, 4, 6, 8):
            band = {(px, py) for (px, py) in allm if abs(px - x) <= 0.6}
            fig.add(band, [MK, MK, MK], flat=True, tex=0)
    tx, ty, tr = discs[-1]
    fig.add(ell(tx, ty, tr, tr) & allm, [MK, MK, MK], flat=True, tex=0)


def head(fig, hx, hy, eyes="open", mouth=False, look_down=False):
    """Raccoon head facing right: rounded skull, pointed snout, mask, brows, ears."""
    skull = ell(hx + 0.5, hy + 0.5, 5.5, 5)
    snout = poly([(hx + 2, hy - 1), (hx + 10, hy + 2.5), (hx + 10, hy + 4), (hx + 2, hy + 5)])
    ears = ell(hx - 2.5, hy - 4.5, 2, 2.2) | ell(hx + 1.5, hy - 5, 2, 2.2)
    fig.add(ears, FUR, light=0.0, dark=0.5, tex=0, seed=31, rim=WH1)
    fig.add(skull, FUR, light=0.3, dark=0.75, tex=0.07, seed=33)
    fig.add(snout, WHITE, light=0.3, dark=0.8, tex=0, seed=35)
    # mask: dark band through the eyes, tapering onto the snout
    mask = poly([(hx - 4, hy - 1), (hx + 2, hy - 1.5), (hx + 6, hy + 0.5), (hx + 6, hy + 2.5), (hx + 1, hy + 3), (hx - 4, hy + 2)])
    fig.add(mask & (skull | snout), [MK, MK, MK], flat=True, tex=0)
    # white brow above the mask
    brow = poly([(hx - 3, hy - 3), (hx + 3, hy - 3.2), (hx + 5, hy - 1.5), (hx - 3, hy - 1.5)])
    fig.add(brow & skull, WHITE, flat=True, tex=0)
    # eye inside the mask (shine shows it), nose at the snout tip
    if eyes == "closed":
        fig.dot(hx + 2, hy + 1, WH0); fig.dot(hx + 3, hy + 1, WH0)
    elif eyes == "happy":
        fig.dot(hx + 2, hy + 1, WH1); fig.dot(hx + 3, hy + 0, WH1); fig.dot(hx + 4, hy + 1, WH1)
    else:
        fig.dot(hx + 2, hy + 0, EYE); fig.dot(hx + 3, hy + 0, EYE); fig.dot(hx + 2, hy + 1, EYE); fig.dot(hx + 3, hy + 1, EYE)
        fig.dot(hx + 3, hy + 0, SHINE)
        if eyes == "wide":
            fig.dot(hx + 2, hy - 1, EYE); fig.dot(hx + 3, hy - 1, EYE)
    fig.dot(hx + 10, hy + 2, NOSE); fig.dot(hx + 10, hy + 3, NOSE); fig.dot(hx + 9, hy + 2, NOSE)
    if mouth:
        fig.dot(hx + 7, hy + 5, rgb("#c06070")); fig.dot(hx + 8, hy + 5, rgb("#c06070"))


def quad(fig, step=None, low=0, head_dy=0, eyes="open", mouth=False, wag=0, box_on_back=False):
    """On all fours, facing right. step: 0..7 walk phase; low: crouch (scurry / rummage)."""
    g = GROUND
    sw = [0, 1, 2, 1, 0, -1, -2, -1][step] if step is not None else 0
    rump_y = 31 + low
    sh_y = 37 + low
    # far legs (darker)
    for (x0, s) in ((16, -sw), (34, sw)):
        fig.add(poly([(x0 + 2, sh_y + 2), (x0 + 5, sh_y + 2), (x0 + 5 + s * 0.5, g), (x0 + 2 + s * 0.5, g)]), LEGS, light=0, dark=0.8, tex=0, seed=41)
    tail(fig, (11, rump_y + 2), wag=wag)
    # body: hunched (rump higher than the shoulders)
    body = ell(18.5, rump_y + 4.5, 8.5, 7) | ell(29, sh_y + 3.5, 8, 5.5) | poly([(14, rump_y - 1), (30, sh_y - 1.5), (34, sh_y + 7), (14, rump_y + 10)])
    fig.add(body, FUR, light=0.22, dark=0.72, tex=0.13, seed=43)
    # near legs with dark hand-like paws
    for (x0, s) in ((14, sw), (32, -sw)):
        leg = poly([(x0, sh_y + 3), (x0 + 4, sh_y + 3), (x0 + 4 + s * 0.5, g), (x0 + s * 0.5, g)])
        fig.add(leg, LEGS, light=0, dark=0.85, tex=0.04, seed=45, rim=OUT)
        fig.add(poly([(x0 + s * 0.5 - 0.5, g - 1), (x0 + 5 + s * 0.5, g - 1), (x0 + 5.5 + s * 0.5, g + 0.5), (x0 - 0.5 + s * 0.5, g + 0.5)]), [MK, MK, MK], flat=True, tex=0)
    head(fig, 38, 34 + low + head_dy, eyes=eyes, mouth=mouth)
    neck = poly([(33, sh_y - 1), (38, 32 + low + head_dy), (40, 38 + low + head_dy), (34, sh_y + 6)])
    fig.add(neck, FUR, light=0.2, dark=0.75, tex=0.1, seed=47)
    head(fig, 38, 34 + low + head_dy, eyes=eyes, mouth=mouth)


def upright(fig, reach=None, eyes="open", mouth=False, paws="front", wag=0, dy=0):
    """Standing on hind legs (climb / peek / snack). reach: 'left' or 'right' arm up."""
    g = GROUND + dy
    tail(fig, (22, g - 3), upright=True, wag=wag)
    fig.add(poly([(23, g - 4), (28, g - 4), (29, g + 0.5), (22, g + 0.5)]), LEGS, light=0, tex=0)       # haunches/feet
    body = ell(27.5, g - 11.5, 6.5, 10) | ell(28.5, g - 19, 5, 6)
    fig.add(body, FUR, light=0.18, dark=0.8, tex=0.13, seed=51)
    belly = ell(30, g - 10, 3.5, 7.5) & body
    fig.add(belly, [F2, F3, F3], light=0, dark=0.9, tex=0.05, seed=53)
    hx, hy = 28, g - 27
    head(fig, hx, hy, eyes=eyes, mouth=mouth)
    # arms with dark hands
    if reach in ("left", "right"):
        ax = 30 if reach == "left" else 25
        arm = capsule(ax, g - 20, ax + (2 if reach == "left" else -1), g - 33, 1.6, 1.3)
        fig.add(arm, FUR, light=0.1, dark=0.8, tex=0.05, seed=55, rim=OUT)
        fig.add(ell(ax + (2 if reach == "left" else -1), g - 34, 1.6, 1.6), [MK, MK, MK], flat=True, tex=0)
        other = capsule(31, g - 18, 34, g - 13, 1.4, 1.2)
        fig.add(other, FUR, light=0.1, dark=0.8, tex=0, seed=57, rim=OUT)
        fig.add(ell(34.5, g - 12.5, 1.4, 1.4), [MK, MK, MK], flat=True, tex=0)
    else:
        arm = capsule(31, g - 19, 35, g - 15, 1.5, 1.3)
        fig.add(arm, FUR, light=0.1, dark=0.8, tex=0.04, seed=55, rim=OUT)
        fig.add(ell(35.5, g - 14.5, 1.6, 1.5), [MK, MK, MK], flat=True, tex=0)


def draw(pose="quad", prop=None, extra=None, **kw):
    fig = Figure(OUT)
    if pose == "quad":
        quad(fig, **kw)
    else:
        upright(fig, **kw)
    cv = fig.paint()
    if prop == "box":           # head-first in a cardboard box (drawn in front of his head)
        cv.pattern(41, 36, ["OOOOOOOOOOOO", "OLLLLLLLLLLO", "OBBBBBBBBBBO", "OBDBBBBBBDBO", "OBBBBBBBBBBO", "OBDBBBBBBDBO", "OBBBBBBBBBBO", "OBBBBBBBBBBO", "OBBBBBBBBBBO", "OOOOOOOOOOOO"],
                   {"O": OUT, "B": BOX, "D": BOXD, "L": BOXL})
    if prop == "carry":         # box carried on his back
        cv.pattern(15, 25, ["OOOOOOOOOO", "OLLLLLLLLO", "OBBBBBBBBO", "OBDBBBBDBO", "OOOOOOOOOO"], {"O": OUT, "B": BOX, "D": BOXD, "L": BOXL})
    if prop == "apple":
        cv.pattern(35, 30, ["..L.", ".AAA", "AAWA", "AAAA", ".AA."], {"A": APPLE, "L": LEAF, "W": rgb("#ffffff")})
    if prop == "bitten":
        cv.pattern(35, 30, ["..L.", ".AA.", "AAW.", "AAA.", ".AA."], {"A": APPLE, "L": LEAF, "W": rgb("#ffffff")})
    if prop == "sock":
        cv.pattern(36, 9, [".SS", "SSS", "SS.", "S.."], {"S": SOCK})
    if extra:
        extra(cv)
    return cv.image()


def zz(n):
    def f(cv):
        for i in range(n):
            cv.pattern(46 + i * 4, 24 - i * 5, ["ZZZ", ".Z.", "ZZZ"], {"Z": rgb("#6a5a9a")})
    return f


def bang(cv):
    cv.pattern(50, 16, ["OO", "OO", "OO", "..", "OO"], {"O": OUT})


CLIPS = {
    "idle": [dict(), dict(wag=1), dict(head_dy=1), dict(wag=-1)],
    "blink": [dict(eyes="closed"), dict(eyes="closed"), dict()],
    "sleep": [dict(low=4, head_dy=3, eyes="closed", extra=zz(1)), dict(low=4, head_dy=3, eyes="closed", extra=zz(2)),
              dict(low=4, head_dy=3, eyes="closed", extra=zz(3)), dict(low=4, head_dy=3, eyes="closed", extra=zz(2))],
    "happy": [dict(pose="up", eyes="happy", extra=lambda c: sparkle(c, 42, 12)), dict(pose="up", eyes="happy", dy=-2, mouth=True), dict(pose="up", eyes="happy", wag=1, extra=lambda c: sparkle(c, 16, 14)),
              dict(pose="up", eyes="happy", dy=-2, mouth=True), dict(pose="up", eyes="happy"), dict(eyes="happy")],
    "curious": [dict(eyes="wide"), dict(pose="up", eyes="wide", extra=bang), dict(pose="up", eyes="wide", extra=bang), dict(eyes="wide")],
    "startled": [dict(eyes="wide", extra=bang), dict(pose="up", eyes="wide", dy=-2), dict(pose="up", eyes="wide"), dict(eyes="wide")],
    "pet_reaction": [dict(pose="up", eyes="happy", extra=lambda c: heart(c, 38, 6)), dict(pose="up", eyes="happy", extra=lambda c: heart(c, 40, 4)),
                     dict(pose="up", eyes="happy", wag=1, extra=lambda c: heart(c, 42, 2)), dict(pose="up", eyes="happy")],
    "scurry": [dict(step=i, low=2, wag=(1 if i % 2 else -1)) for i in range(8)],
    "climb": [dict(pose="up", reach="left"), dict(pose="up", reach="left", dy=-1), dict(pose="up", reach="right"), dict(pose="up", reach="right", dy=-1),
              dict(pose="up", reach="left"), dict(pose="up", reach="left", dy=-1), dict(pose="up", reach="right"), dict(pose="up", reach="right", dy=-1)],
    "peek": [dict(low=4, head_dy=2, eyes="closed"), dict(low=3, head_dy=1), dict(pose="up", eyes="wide"), dict(pose="up")],
    "rummage": [dict(low=2, head_dy=3, prop="box"), dict(low=2, head_dy=4, prop="box", wag=1), dict(low=2, head_dy=3, prop="box", wag=-1), dict(low=2, head_dy=4, prop="box", extra=bang),
                dict(pose="up", eyes="happy", prop="sock"), dict(pose="up", prop="sock", mouth=True), dict(low=2, head_dy=3, prop="box"), dict(low=2, head_dy=4, prop="box", wag=1)],
    "carry": [dict(step=i, prop="carry") for i in (0, 1, 2, 4, 5, 6)],
    "snack": [dict(pose="up", prop="apple", eyes="wide"), dict(pose="up", prop="apple", mouth=True), dict(pose="up", prop="bitten", eyes="happy"),
              dict(pose="up", prop="bitten", mouth=True), dict(pose="up", prop="bitten", eyes="happy"), dict(pose="up", eyes="happy")],
}

if __name__ == "__main__":
    clips = {n: [draw(**dict(f)) for f in fs] for n, fs in CLIPS.items()}
    write_character("bandit", clips, PALETTES, load_registry(), anchor_x=27.5, preview="--preview" in sys.argv)
