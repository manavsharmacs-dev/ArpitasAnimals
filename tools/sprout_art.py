#!/usr/bin/env python3
"""
Sprout the frog (manual pp. 17-18): realistic style like Zorro/Bruno, kept cute.
Crouched sitting posture, wide flat head with bulging eyes on top, eardrum, long mouth line,
big folded back legs with long webbed feet, slim front legs, pale throat that balloons when he
croaks, darker back blotches. The little sprout on his head is an accessory.

    python3 tools/sprout_art.py [--preview]
"""
import sys
from pixelkit import turned, rgb, sparkle, heart, write_character, load_registry, GROUND
from realkit import Figure, poly, ell, capsule, eye

OUT = rgb("#1f3018")
G0, G1, G2, G3 = rgb("#3c6a28"), rgb("#5a933a"), rgb("#78b24e"), rgb("#9ccd6c")   # skin ramp
SPOT = rgb("#3a6024")
T0, T1, T2 = rgb("#d6d2a2"), rgb("#ebe8bd"), rgb("#f6f3d6")                       # throat / belly
IRIS, PUPIL, SHINE = rgb("#d9b23e"), rgb("#141a10"), rgb("#ffffff")
TONGUE = rgb("#e07a8a")
SPRL, SPRD = rgb("#8fd65a"), rgb("#5ea83a")                                        # head sprout
FLY, WING = rgb("#30303a"), rgb("#cfe6f2")


def m(c):
    return "#%02x%02x%02x" % c[:3]


PALETTES = {
    "default": {},
    "strawberry": {m(G0): "#962a34", m(G1): "#c03c46", m(G2): "#d8585c", m(G3): "#ec7e7c", m(SPOT): "#7a1e2a", m(OUT): "#3a1418"},
    "blueberry": {m(G0): "#2a4a8a", m(G1): "#3c64b0", m(G2): "#5682cc", m(G3): "#7ea2de", m(SPOT): "#22396c", m(OUT): "#141e3a"},
    "golden": {m(G0): "#a8821e", m(G1): "#cca232", m(G2): "#e2bc48", m(G3): "#f2d46c", m(SPOT): "#8a6a18", m(OUT): "#3a2a10"},
}

SKIN = [G0, G1, G2, G3]
THROAT = [T0, T1, T2]


def figure(pose="sit", eyes="open", throat=0, tongue=0, sprout=True, head_dy=0):
    """pose: sit / crouch / leap / land / low. throat: 0-2 croak pouch. tongue: 0-3 reach."""
    fig = Figure(OUT)
    g = GROUND
    if pose == "leap":
        # stretched out in the air: body level, back legs trailing, front legs reaching
        fig.add(capsule(16, 34, 4, 37, 2.2, 1.2), [G0, G1, G1], light=0.1, tex=0.02, seed=3)          # back leg
        fig.add(poly([(2, 36), (6, 35.5), (6, 39), (1, 39)]), [G0, G1, G1], light=0, tex=0)         # webbed foot
        body = poly([(14, 31), (24, 28.5), (34, 29), (38, 32), (34, 36), (20, 37), (13, 35)])
        fig.add(body, SKIN, light=0.25, dark=0.7, tex=0.03, seed=5)
        fig.add(capsule(33, 34, 41, 38, 1.1, 0.9), SKIN, light=0, tex=0, seed=6)                     # front leg
        hx, hy = 38, 30 + head_dy
    else:
        crouch = {"sit": 0, "crouch": 2, "land": 1, "low": 4}[pose]
        # big folded back leg: thigh + shin + long webbed foot along the ground
        fig.add(poly([(9, g - 1), (25, g - 1), (26, g + 0.5), (8, g + 0.5)]), [G0, G1, G1], light=0, tex=0, seed=2)
        thigh = ell(19, g - 6 + crouch * 0.3, 7, 5 - crouch * 0.3)
        fig.add(thigh, SKIN, light=0.25, dark=0.7, tex=0.03, seed=3, rim=OUT)
        # body slopes up from the rump to the shoulders
        sh = 32 + crouch
        body = poly([(11, g - 2), (12, g - 8), (18, sh + 2), (27, sh - 1), (34, sh - 1), (37, sh + 3), (35, g - 4), (27, g - 1)])
        fig.add(body, SKIN, light=0.22, dark=0.72, tex=0.03, seed=5)
        fig.add(thigh, SKIN, light=0.25, dark=0.7, tex=0.03, seed=3, rim=OUT)
        # front leg (slim), toes forward; reaching down when landing
        fx = 34 if pose != "land" else 37
        fig.add(poly([(fx - 1, sh + 5), (fx + 1.5, sh + 5), (fx + 2.5, g - 1), (fx + 0.5, g - 1)]), SKIN, light=0, dark=0.6, tex=0, seed=6, rim=OUT)
        fig.add(poly([(fx, g - 1), (fx + 5, g - 1), (fx + 5, g + 0.5), (fx, g + 0.5)]), [G0, G1, G1], light=0, tex=0)
        hx, hy = 37, sh - 2 + head_dy
    # back blotches
    for (sx, sy) in ((hx - 17, hy + 5), (hx - 12, hy + 3), (hx - 7, hy + 2)):
        fig.dot(sx, sy, SPOT); fig.dot(sx + 1, sy, SPOT); fig.dot(sx, sy + 1, SPOT)
    # head: wide and flat
    head = ell(hx + 0.5, hy + 1.5, 7, 4.2)
    fig.add(head, SKIN, light=0.3, dark=0.75, tex=0.02, seed=7)
    # throat pouch (pale; balloons when croaking)
    pouch = ell(hx + 2, hy + 5 + throat * 0.6, 3.5 + throat * 1.6, 1.8 + throat * 1.6)
    fig.add(pouch, THROAT, light=0.3, dark=0.8, tex=0, seed=8, rim=OUT if throat else None)
    # bulging eye on top of the head: golden iris, dark pupil, shine
    ex, ey = hx + 1, hy - 3
    bump = ell(ex + 0.5, ey + 1.5, 3, 2.8)
    fig.add(bump, SKIN, light=0.4, dark=0.9, tex=0, seed=9)
    if eyes in ("open", "wide"):
        fig.pattern(ex - 1, ey, [".II.", "IPPI", "IPSI" if eyes == "open" else "IPPI", ".II."], {"I": IRIS, "P": PUPIL, "S": SHINE})
        if eyes == "wide":
            fig.dot(ex + 1, ey + 1, SHINE)
    elif eyes == "closed":
        fig.pattern(ex - 1, ey + 2, ["OOOO"], {"O": OUT})
    elif eyes == "happy":
        fig.pattern(ex - 1, ey + 1, [".OO.", "O..O"], {"O": OUT})
    # eardrum behind the eye, nostril, long smiling mouth line
    fig.pattern(hx - 4, hy + 1, [".D.", "D.D", ".D."], {"D": G0})
    fig.dot(hx + 6, hy - 0, OUT)
    fig.pattern(hx - 2, hy + 3, ["OOOOOO...", "......OOO"], {"O": OUT})
    # tongue toward a fly
    if tongue:
        reach = [0, 4, 9, 14][tongue]
        for i in range(reach):
            fig.dot(hx + 7 + i, hy + 3 - i // 4, TONGUE)
        fig.dot(hx + 7 + reach, hy + 2 - reach // 4, TONGUE)
    # sprout accessory
    if sprout:
        fig.pattern(hx - 2, hy - 6, ["LL.LL", ".LDL.", "..D.."], {"L": SPRL, "D": SPRD})
    return fig


def draw(shift=0, rot=0, fly=None, extra=None, **kw):
    cv = figure(**kw).paint()
    if fly:
        x, y = fly
        cv.pattern(x, y, ["W.W", ".F.", "FFF"], {"F": FLY, "W": WING})
    if extra:
        extra(cv)
    img = cv.image()
    if rot or shift:
        img = turned(img, rot, cx=26, cy=40, dy=shift)
    return img


def zz(n):
    def f(cv):
        for i in range(n):
            cv.pattern(44 + i * 4, 22 - i * 5, ["ZZZ", ".Z.", "ZZZ"], {"Z": rgb("#6a5a9a")})
    return f


def bang(cv):
    cv.pattern(48, 14, ["OO", "OO", "OO", "..", "OO"], {"O": OUT})


CLIPS = {
    "idle": [dict(), dict(throat=0), dict(throat=1), dict()],
    "blink": [dict(eyes="closed"), dict(eyes="closed"), dict()],
    "sleep": [dict(pose="low", eyes="closed", extra=zz(1)), dict(pose="low", eyes="closed", throat=1, extra=zz(2)),
              dict(pose="low", eyes="closed", extra=zz(3)), dict(pose="low", eyes="closed", throat=1, extra=zz(2))],
    "happy": [dict(eyes="happy"), dict(pose="crouch", eyes="happy"), dict(pose="leap", eyes="happy", shift=-6, extra=lambda c: sparkle(c, 48, 18)),
              dict(pose="land", eyes="happy"), dict(eyes="happy", throat=1), dict(eyes="happy")],
    "curious": [dict(eyes="wide"), dict(eyes="wide", head_dy=-1, extra=bang), dict(eyes="wide", head_dy=-1, extra=bang), dict(eyes="wide")],
    "startled": [dict(eyes="wide", extra=bang), dict(pose="leap", eyes="wide", shift=-4), dict(pose="land", eyes="wide"), dict(eyes="wide")],
    "pet_reaction": [dict(eyes="happy", extra=lambda c: heart(c, 40, 14)), dict(eyes="happy", throat=1, extra=lambda c: heart(c, 42, 12)),
                     dict(eyes="happy", extra=lambda c: heart(c, 44, 10)), dict(eyes="happy")],
    "crouch": [dict(pose="crouch"), dict(pose="crouch", head_dy=1), dict(pose="low")],
    "hop": [dict(pose="leap", shift=-3), dict(pose="leap", shift=-8), dict(pose="leap", shift=-11, rot=4), dict(pose="leap", shift=-11, rot=-2),
            dict(pose="leap", shift=-8, rot=-6), dict(pose="leap", shift=-3, rot=-8)],
    "land": [dict(pose="land"), dict(pose="crouch"), dict()],
    "croak": [dict(throat=1), dict(throat=2), dict(throat=2, eyes="happy"), dict(throat=1)],
    "tongue_catch": [dict(eyes="wide", fly=(54, 30)), dict(tongue=1, fly=(54, 30)), dict(tongue=2, fly=(54, 30)), dict(tongue=3),
                     dict(tongue=1, eyes="happy"), dict(eyes="happy", throat=1)],
    "peek": [dict(pose="low", eyes="closed"), dict(pose="low"), dict(pose="crouch", eyes="wide"), dict(pose="crouch")],
}

if __name__ == "__main__":
    write_character("sprout", {n: [draw(**f) for f in fs] for n, fs in CLIPS.items()}, PALETTES, load_registry(),
                    anchor_x=25.5, preview="--preview" in sys.argv)
