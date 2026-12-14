#!/usr/bin/env python3
"""Pebble the penguin, drawn as original pixel art on the shared 60x50 grid."""
import sys

from pixelkit import turned, Canvas, ellipse_mask, interior, rgb, sparkle, heart, write_character, load_registry, GROUND

OUT = rgb("#202A43")
NAVY = rgb("#536B86")
HI = rgb("#91A8BC")
CRM = rgb("#FFF3D1")
ORANGE = rgb("#E99A4A")
SHD = rgb("#324560")
EYE = rgb("#162032")
WHT = rgb("#FFFFFF")
SNOW = rgb("#CBE8F2")

PALETTES = {
    "default": {},
    "emperor": {"#536b86": "#4A4A52", "#91a8bc": "#98939A", "#324560": "#303039", "#fff3d1": "#F7E8B4", "#e99a4a": "#D89A39"},
    "snow": {"#536b86": "#DCEAF0", "#91a8bc": "#FFFFFF", "#324560": "#A7C6D2", "#fff3d1": "#FFFDF2", "#e99a4a": "#E9A35B"},
    "cherry": {"#536b86": "#D88CA5", "#91a8bc": "#F2BBCB", "#324560": "#A95778", "#fff3d1": "#FFF0D4", "#e99a4a": "#D77B53"},
}


def draw(dy=0, lean=0, eyes="open", feet=True, snow=0, extra=None):
    cv = Canvas()
    cx, cy = 30 + lean, 29 + dy
    body = ellipse_mask(cx, cy, 13, 10)
    cv.fill(body, NAVY, OUT)
    inner = interior(body)
    cv.fill(ellipse_mask(cx + 4, cy + 2, 8, 8) & inner, CRM)
    cv.pattern(cx - 9, cy - 6, [".HHH.", "HHHHH", ".HHH."], {"H": HI}, clip=inner)
    cv.pattern(cx + 11, cy - 1, [".OOO.", "OOOOO", ".OOO."], {"O": ORANGE})
    if feet:
        cv.pattern(cx - 9, cy + 8, [".OOO.", "OOOOO"], {"O": ORANGE})
        cv.pattern(cx + 5, cy + 8, [".OOO.", "OOOOO"], {"O": ORANGE})
    cv.pattern(cx + 3, cy - 7, ["EEE", "EWE", "EEE"], {"E": EYE, "W": WHT})
    if eyes == "closed":
        cv.pattern(cx + 3, cy - 6, ["EEE"], {"E": EYE})
    if snow:
        for x, y in ((12, 19), (19, 12), (47, 18), (53, 10))[:snow]:
            cv.pattern(x, y, [".SS.", "SSSS", ".SS."], {"S": SNOW})
    if extra:
        extra(cv)
    return cv.image()


CLIPS = {
    "idle": [dict(), dict(dy=1), dict(lean=1), dict()],
    "sleep": [dict(eyes="closed"), dict(eyes="closed", dy=1), dict(eyes="closed"), dict(eyes="closed")],
    "happy": [dict(dy=-1, extra=lambda cv: heart(cv, 47, 14)), dict(dy=1), dict(extra=lambda cv: sparkle(cv, 48, 14)), dict(dy=1), dict(), dict(dy=-1)],
    "curious": [dict(), dict(lean=1), dict(lean=1), dict()],
    "startled": [dict(dy=1), dict(dy=2), dict(dy=1), dict()],
    "pet_reaction": [dict(extra=lambda cv: heart(cv, 46, 14)), dict(dy=1), dict(extra=lambda cv: heart(cv, 50, 13)), dict()],
    "blink": [dict(eyes="closed"), dict(eyes="closed"), dict(eyes="closed")],
    "waddle": [dict(lean=-1), dict(lean=1), dict(lean=-1), dict(lean=1), dict(), dict(lean=-1), dict(lean=1), dict()],
    "hop": [dict(dy=0), dict(dy=1), dict(dy=1), dict(dy=0), dict(dy=-1), dict()],
    "belly_slide": [dict(rot=-8, shift=2, eyes="wide"), dict(feet=False, rot=-14, shift=4, snow=1), dict(feet=False, rot=-16, shift=4, snow=2),
                    dict(feet=False, rot=-14, shift=4, snow=3), dict(feet=False, rot=-16, shift=4, snow=2), dict(feet=False, rot=-12, shift=4, snow=1)],
    "spin": [dict(), dict(squash=True), dict(mirror=True), dict(mirror=True, squash=True), dict(), dict(squash=True), dict(mirror=True), dict()],
    "flap": [dict(dy=1, extra=lambda cv: sparkle(cv, 48, 15)), dict(dy=-1), dict(dy=1), dict()],
    "snow_play": [dict(snow=1), dict(snow=2), dict(snow=3), dict(snow=4), dict(snow=2), dict(snow=1)],
}


def build(f):
    from PIL import Image as _I
    rot, shift = f.pop("rot", 0), f.pop("shift", 0)
    mirror, squash = f.pop("mirror", False), f.pop("squash", False)
    img = draw(**f)
    if rot:
        img = turned(img, rot, cx=30, cy=29, dy=shift)
    if squash:   # side-on moment of the spin: narrower
        w = img.resize((40, 50), _I.NEAREST)
        img = _I.new("RGBA", (60, 50)); img.paste(w, (10, 0))
    if mirror:
        img = img.transpose(_I.FLIP_LEFT_RIGHT)
    return img


if __name__ == "__main__":
    clips = {n: [build(dict(f)) for f in fs] for n, fs in CLIPS.items()}
    write_character("pebble", clips, PALETTES, load_registry(), anchor_x=30.5, preview="--preview" in sys.argv)
