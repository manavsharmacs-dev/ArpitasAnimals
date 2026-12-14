#!/usr/bin/env python3
"""Tater the capybara. The near feet meet row 47, just above the ground anchor."""
import sys

from PIL import Image, ImageDraw
from pixelkit import load_registry, write_character

INK, SHADOW, COAT, LIGHT, MUZZLE = "#50382e", "#ad7651", "#d5a069", "#eac28d", "#986747"
FRUIT, GLEAM, LEAF = "#ef983e", "#ffe29c", "#689350"
PALETTES = {"default": {}}
for skin, colors in {
    "yuzu": ("#5a422a", "#bc8d43", "#e7b958", "#ffdb84", "#a37542", "#efc92d", "#fff4aa"),
    "cocoa": ("#382725", "#744c40", "#986951", "#bd9274", "#69473c", "#cf793a", "#ffd38a"),
    "strawberry": ("#58383c", "#bb8078", "#e5ac97", "#f6cabb", "#aa7268", "#dc5163", "#ffe0a2"),
}.items():
    PALETTES[skin] = dict(zip((INK, SHADOW, COAT, LIGHT, MUZZLE, FRUIT, GLEAM), colors))

# Each track is a short loop or expression with an explicit anticipation and release.
TRACKS = {
    "idle": [0, 0, 1, 0], "sleep": [0, 1, 1, 0],
    "happy": [0, 1, 3, 2, 1, 0], "curious": [0, 1, 2, 1],
    "startled": [0, 3, 2, 0], "pet_reaction": [0, 1, 2, 3],
    "blink": [0, 1, 2], "waddle": [0, 1, 2, 3, 4, 5, 6, 7],
    "lounge": [0, 1, 2, 1], "nibble": [0, 1, 2, 3, 4, 5],
    "social_perch": [0, 1, 2, 1], "wake": [0, 1, 2, 3, 4, 5],
}


def frame(clip, phase):
    image = Image.new("RGBA", (60, 50))
    pen = ImageDraw.Draw(image)
    resting = clip in ("sleep", "lounge") or (clip == "wake" and phase < 3)
    rear = clip == "social_perch"
    stride = (0, 1, 2, 1, 0, -1, -2, -1)[phase] if clip == "waddle" else 0
    lift = phase if clip in ("happy", "startled") else 0
    bottom = 47 - lift
    top = 30 if resting else 24
    if clip == "idle" or clip == "sleep":
        top += phase
    if clip == "waddle":
        top += abs(stride) // 2
    top -= lift

    def oval(box, fill, edge=None):
        pen.ellipse(box, fill=fill, outline=edge)

    for x, step, near in ((18, -stride, False), (35, stride, False),
                          (14, stride, True), (32, -stride, True)):
        x += step
        y = bottom - (0 if near else 2)
        oval((x, y - 7, x + (8 if resting else 6), y), SHADOW if near else MUZZLE, INK)
    oval((6, top, 41, bottom - (1 if resting else 4)), COAT, INK)
    pen.arc((7, top + 1, 40, bottom - (2 if resting else 5)), 20, 135, SHADOW, width=2)
    pen.line([(11, top + 6), (14, top + 4), (19, top + 3)], fill=LIGHT)
    # The broad rump faces the viewer in the perch loop. Its crown stays fixed at (22,24).
    if rear:
        oval((7, 25, 31, 45), COAT)
        pen.arc((7, 26, 31, 44), 42, 138, SHADOW, width=2)

    hx = 31 + (phase if clip == "curious" else 0)
    hy = top - (3 if resting else 6)
    if clip in ("lounge", "social_perch", "pet_reaction"):
        hy += phase // 2
    if clip == "nibble":
        hy += (3, 5, 4, 5, 3, 2)[phase]
    if clip == "wake" and phase < 3:
        hy -= phase
    if clip == "wake" and phase in (3, 4):
        hy -= 5 - phase

    def head_oval(box, fill, edge=None):
        x, y, r, b = box
        oval((hx + x, hy + y, hx + r, hy + b), fill, edge)

    head_oval((7, -2, 12, 4), SHADOW, INK)
    head_oval((-4, 0, 16, 19), COAT, INK)
    head_oval((-3, -2, 3, 5), SHADOW, INK)
    pen.point((hx, hy), fill=LIGHT)
    # A little mandarin doubles as a seeded berry through the strawberry palette.
    head_oval((2, -7, 10, 0), FRUIT, INK)
    pen.line((hx + 6, hy - 7, hx + 9, hy - 9), fill=LEAF, width=2)
    pen.point([(hx + 4, hy - 4), (hx + 7, hy - 2)], fill=GLEAM)

    if rear:
        head_oval((10, 8, 17, 15), MUZZLE, INK)
        pen.point((hx + 16, hy + 10), fill=INK)
        head_oval((-3, 2, 13, 17), COAT)
        pen.arc((hx - 2, hy + 2, hx + 14, hy + 18), 32, 135, SHADOW)
    else:
        jaw = int(clip == "nibble" and phase % 2 == 1)
        head_oval((7, 8, 20, 17 + jaw), MUZZLE, INK)
        pen.line((hx + 17, hy + 10, hx + 19, hy + 10), fill=INK)
        pen.line((hx + 15, hy + 15 + jaw, hx + 19, hy + 14 + jaw), fill=INK)
        closed = resting or clip == "pet_reaction" or (clip == "blink" and phase == 1)
        if closed:
            pen.line([(hx + 6, hy + 6), (hx + 7, hy + 7), (hx + 9, hy + 6)], fill=INK)
        else:
            head_oval((7, 5, 9, 8 if clip == "startled" else 7), INK)
            if clip in ("startled", "curious"):
                pen.point((hx + 8, hy + 5), fill="white")

    if clip == "nibble":
        x, y = hx + 18, hy + 15 + jaw
        length = 7 - phase
        pen.line((x, y, x + length, y - length), fill=LEAF)
        oval((x + length - 2, y - length - 1, x + length, y - length + 1), LEAF)
    if clip == "sleep":
        x, y = 49 + phase, 18 - phase * 2
        pen.line([(x, y), (x+3, y), (x, y+3), (x+3, y+3)], fill=MUZZLE)
    if clip == "pet_reaction":
        x, y = 48 + phase, 17 - phase * 2
        pen.polygon([(x, y), (x+2,y+1), (x+4,y), (x+5,y+2), (x+2,y+5), (x-1,y+2)], fill="#cf6266")
    return image


if __name__ == "__main__":
    clips = {name: [frame(name, p) for p in phases] for name, phases in TRACKS.items()}
    write_character("tater", clips, PALETTES, load_registry(), anchor_x=30.5,
                    preview="--preview" in sys.argv)
