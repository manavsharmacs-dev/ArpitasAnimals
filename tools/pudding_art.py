#!/usr/bin/env python3
"""Pudding the seal, original pixel art on the shared 60x50 grid."""
import sys
from PIL import Image, ImageDraw
from pixelkit import load_registry, write_character

INK, COAT, LIGHT, SPOT, BELLY = "#4c3940", "#e6d3bc", "#fff1dd", "#a98b82", "#f7e5c8"
BALL, WATER, BUBBLE, FLIPPER = "#d86c72", "#65b6c3", "#c4edf0", "#c19b91"
PALETTES = {
    "default": {},
    "harbor_gray": {COAT: "#9b9da8", LIGHT: "#dedee5", SPOT: "#686b78", BELLY: "#f1eee4", FLIPPER: "#7b7b8c"},
    "snow_white": {COAT: "#f2f0e8", LIGHT: "#ffffff", SPOT: "#c9d1d6", BELLY: "#fffdf1", FLIPPER: "#b9c5ca"},
    "chocolate": {COAT: "#986f5c", LIGHT: "#e0b99e", SPOT: "#66483f", BELLY: "#f3d0ad", FLIPPER: "#795345"},
}
TRACKS = {
    "idle": [0, 1, 2, 1], "sleep": [0, 1, 1, 0], "happy": [0, 1, 2, 3, 2, 0],
    "curious": [0, 1, 2, 1], "startled": [0, 2, 1, 0], "pet_reaction": [0, 1, 2, 3],
    "blink": [0, 1, 2], "scoot": [0, 1, 2, 3, 2, 1, 0, 1], "clap": [0, 1, 2, 3, 2, 0],
    "balance_ball": [0, 1, 2, 3, 2, 1], "surface": [0, 1, 2, 1], "splash": [0, 1, 2, 3, 2, 1],
    "float": [0, 1, 2, 1],
}


def frame(clip, phase):
    im = Image.new("RGBA", (60, 50)); d = ImageDraw.Draw(im)
    bob = (0, 1, 0, -1)[phase % 4] if clip in ("idle", "float") else 0
    if clip == "scoot": bob = phase % 2
    y = 29 + bob
    d.ellipse((6, y, 43, 46), fill=COAT, outline=INK)
    d.ellipse((12, y+7, 35, 45), fill=BELLY)
    d.ellipse((30, y-8, 52, y+12), fill=COAT, outline=INK)
    d.ellipse((37, y-2, 50, y+8), fill=LIGHT)
    d.polygon([(31, y-7), (28, y-12), (36, y-9)], fill=COAT, outline=INK)
    d.polygon([(47, y-7), (53, y-12), (52, y-3)], fill=COAT, outline=INK)
    d.ellipse((42, y-1, 44, y+1), fill=INK)
    d.line((49, y+4, 53, y+4), fill=INK, width=1)
    d.ellipse((10, y+28, 19, y+37), fill=FLIPPER, outline=INK)
    d.ellipse((34, y+27, 43, y+36), fill=FLIPPER, outline=INK)
    d.ellipse((20, y+11, 25, y+16), fill=SPOT)
    d.ellipse((29, y+18, 34, y+23), fill=SPOT)
    if clip == "blink" or clip == "sleep": d.line((41, y-1, 44, y-1), fill=INK)
    if clip == "clap":
        d.ellipse((28 + phase, y+18, 36 + phase, y+25), fill=FLIPPER, outline=INK)
    if clip == "balance_ball":
        d.ellipse((45, y-14-phase//2, 51, y-8-phase//2), fill=BALL, outline=INK)
    if clip == "splash":
        for x, h in ((18, 3), (27, 5), (38, 3)):
            d.line((x, 43, x, 43-h), fill=WATER, width=1)
    if clip in ("float", "surface"):
        d.line((8, 46, 50, 46), fill=WATER, width=1)
        if phase % 2: d.ellipse((48, 16, 52, 20), outline=BUBBLE)
    if clip == "happy": d.arc((45, y+1, 51, y+7), 0, 180, fill=INK)
    return im


if __name__ == "__main__":
    clips = {name: [frame(name, phase) for phase in phases] for name, phases in TRACKS.items()}
    write_character("pudding", clips, PALETTES, load_registry(), anchor_x=30.5, preview="--preview" in sys.argv)
