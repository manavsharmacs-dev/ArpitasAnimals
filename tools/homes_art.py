#!/usr/bin/env python3
"""
Homes for the animals, drawn at art-pixel size (the app scales them like the animals):
doggie bed (Zorro & Bruno), cat tree (Twix), Club Arpita (the swimmers' underwater club),
hot spring (Tater), igloo (Pebble), sunny rock (Sheldon & Noodle), lily pond (Sprout),
trash can (Bandit), hammock (Olly), nest (Quacky). Plus Arpita's cottage and the birdhouse on its wall.

Sizes must match HomeKinds in src/Core/World.cs (a test checks).

    python3 tools/homes_art.py [--preview]
"""
import math
import os
import sys
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT_DIR = os.path.join(ROOT, "src", "App", "Art", "homes")


def rgb(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


LINE = rgb("#3a2630")


def outline(img, color=LINE, skip=None):
    """Dark 1px outline around everything opaque (skip: colours that don't get one, like steam)."""
    px = img.load()
    w, h = img.size
    solid = [[px[x, y][3] > 200 and (skip is None or px[x, y] not in skip) for y in range(h)] for x in range(w)]
    out = img.copy()
    op = out.load()
    for x in range(w):
        for y in range(h):
            if solid[x][y] or px[x, y][3] > 0:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < w and 0 <= ny < h and solid[nx][ny]:
                    op[x, y] = color
                    break
    return out


def line_inside(im, xy, color, inside):
    """Draws a line only over pixels that are already `inside` (keeps details within a shape)."""
    tmp = Image.new("RGBA", im.size)
    ImageDraw.Draw(tmp).line(xy, fill=color)
    tp, px = tmp.load(), im.load()
    for x in range(im.width):
        for y in range(im.height):
            if tp[x, y][3] and px[x, y] == inside:
                px[x, y] = color


def shade_rows(img, box, top, mid, low):
    """Simple 3-band vertical shading of the pixels inside box that are `mid`."""
    px = img.load()
    x0, y0, x1, y1 = box
    for x in range(x0, x1 + 1):
        ys = [y for y in range(y0, y1 + 1) if px[x, y] == mid]
        if not ys:
            continue
        for y in ys[:1]:
            px[x, y] = top
        for y in ys[-2:]:
            px[x, y] = low


def dog_bed():
    W, H = 76, 16
    im = Image.new("RGBA", (W, H))
    d = ImageDraw.Draw(im)
    RIM, RIMD, RIML = rgb("#c8283e"), rgb("#951c2e"), rgb("#e65468")
    CUSH, CUSHD = rgb("#f6e6cf"), rgb("#dcc4a6")
    d.rounded_rectangle((1, 3, W - 2, H - 1), radius=6, fill=RIM)
    d.ellipse((6, 4, W - 7, 11), fill=CUSH)
    d.ellipse((8, 7, W - 9, 11), fill=CUSHD)
    shade_rows(im, (1, 3, W - 2, H - 1), RIML, RIM, RIMD)
    # a little white bone on the front
    BONE = rgb("#fbf4e8")
    for (x, y) in [(35, 12), (36, 12), (37, 12), (38, 12), (39, 12), (40, 12), (34, 11), (34, 13), (41, 11), (41, 13)]:
        im.putpixel((x, y), BONE)
    return outline(im)


def cat_tree():
    W, H = 34, 60
    im = Image.new("RGBA", (W, H))
    d = ImageDraw.Draw(im)
    CARPET, CARPETD, CARPETL = rgb("#b98fd1"), rgb("#8e66a8"), rgb("#d6b4ea")
    POST, POSTD = rgb("#d8b27a"), rgb("#a9824e")
    # post (sisal rope stripes)
    d.rectangle((14, 9, 19, 56), fill=POST)
    for y in range(10, 56, 3):
        d.line((14, y, 19, y), fill=POSTD)
    # base
    d.rounded_rectangle((2, 54, 31, 59), radius=2, fill=CARPET)
    # middle shelf (left) with a dangling ball
    d.rounded_rectangle((3, 30, 17, 33), radius=1, fill=CARPET)
    d.line((6, 34, 6, 39), fill=rgb("#f0e2c8"))
    d.ellipse((4, 39, 8, 43), fill=rgb("#ff7a9a"))
    # top bed (Twix sits here: surface 52 px up = row 8)
    d.rounded_rectangle((4, 8, 29, 12), radius=2, fill=CARPET)
    d.rectangle((6, 6, 27, 8), fill=CARPET)
    d.line((7, 7, 26, 7), fill=CARPETD)
    for box in ((2, 54, 31, 59), (3, 30, 17, 33), (4, 6, 29, 12)):
        shade_rows(im, box, CARPETL, CARPET, CARPETD)
    return outline(im)


FONT = {  # 3x5 pixel letters
    "C": ["111", "100", "100", "100", "111"], "L": ["100", "100", "100", "100", "111"],
    "U": ["101", "101", "101", "101", "111"], "B": ["110", "101", "110", "101", "110"],
    "A": ["010", "101", "111", "101", "101"], "R": ["110", "101", "110", "101", "101"],
    "P": ["110", "101", "110", "100", "100"], "I": ["111", "010", "010", "010", "111"],
    "T": ["111", "010", "010", "010", "010"],
}


def text(im, s, x, y, color):
    for ch in s:
        if ch == " ":
            x += 2
            continue
        for r, row in enumerate(FONT[ch]):
            for c, bit in enumerate(row):
                if bit == "1":
                    im.putpixel((x + c, y + r), color)
        x += 4


def club():
    W, H = 70, 50
    im = Image.new("RGBA", (W, H))
    d = ImageDraw.Draw(im)
    SHELL, SHELLD, SHELLL = rgb("#f39bb4"), rgb("#cf6f8e"), rgb("#ffc6d6")
    TEAL, TEALD = rgb("#4fb8c0"), rgb("#2f8790")
    SAND, SANDD = rgb("#f0d9a8"), rgb("#d4b47c")
    GLASS = rgb("#bff0ff")
    # sand bed
    d.rounded_rectangle((3, 44, W - 4, H - 1), radius=3, fill=SAND)
    for x in range(6, W - 6, 5):
        im.putpixel((x, 47), SANDD)
    # scallop-shell dome
    d.pieslice((9, 12, W - 10, 76), 180, 360, fill=SHELL)
    d.rectangle((9, 44, W - 10, 45), fill=SHELL)
    for i in range(-3, 4):   # the shell's ribs, fanning out from the door
        x = 35 + i * 8
        line_inside(im, (35, 44, x, 12), SHELLD, SHELL)
    # round door with a teal frame, porthole windows
    d.ellipse((28, 27, 42, 45), fill=TEAL)
    d.ellipse((30, 29, 40, 45), fill=TEALD)
    d.rectangle((30, 40, 40, 45), fill=TEALD)
    for cx in (18, 52):
        d.ellipse((cx - 4, 27, cx + 4, 35), fill=TEAL)
        d.ellipse((cx - 2, 29, cx + 2, 33), fill=GLASS)
    # the sign: CLUB ARPITA in neon pink on a dark board
    BOARD, NEON, NEONG = rgb("#2b1d38"), rgb("#ff5fa2"), rgb("#ffd1e6")
    d.rounded_rectangle((12, 1, W - 13, 10), radius=2, fill=BOARD)
    text(im, "CLUB ARPITA", 15, 3, NEON)
    im.putpixel((13, 2), NEONG)
    im.putpixel((W - 14, 9), NEONG)
    # seaweed both sides
    KELP, KELPD = rgb("#3fae6a"), rgb("#2a7d4a")
    for base, sway in ((4, 1), (W - 6, -1)):
        for y in range(18, 46):
            x = base + int(round(math.sin(y * 0.45) * 1.5 * sway))
            im.putpixel((x, y), KELP)
            im.putpixel((x + 1, y), KELPD if y % 3 else KELP)
    out = outline(im)
    # bubbles (no outline): little rings floating up
    BUB = rgb("#dff8ff")
    for (x, y) in ((8, 12), (9, 6), (62, 14), (63, 8), (61, 3)):
        out.putpixel((x, y), BUB)
    return out


def hot_spring():
    W, H = 56, 16
    im = Image.new("RGBA", (W, H))
    d = ImageDraw.Draw(im)
    STONE, STONED, STONEL = rgb("#9a9aa6"), rgb("#6f6f7c"), rgb("#c4c4ce")
    WATER, WATERL = rgb("#7cc7c9"), rgb("#bfeee8")
    d.ellipse((1, 6, W - 2, H - 1), fill=STONE)
    d.ellipse((5, 8, W - 6, H - 3), fill=WATER)
    for x in range(8, W - 8, 6):
        im.putpixel((x, 10), WATERL)
        im.putpixel((x + 1, 10), WATERL)
    # stones along the rim
    for x in range(3, W - 3, 7):
        d.ellipse((x, 12, x + 5, 15), fill=STONEL)
        im.putpixel((x + 2, 15), STONED)
    out = outline(im)
    STEAM = rgb("#ffffff", 150)
    for i, x in enumerate((14, 28, 42)):
        for y in range(0, 6):
            xx = x + int(round(math.sin(y * 0.9 + i) * 1.5))
            out.putpixel((xx, y), STEAM)
    return out


def igloo():
    W, H = 46, 28
    im = Image.new("RGBA", (W, H))
    d = ImageDraw.Draw(im)
    SNOW, SNOWD, SNOWL = rgb("#eaf4ff"), rgb("#b8cde4"), rgb("#ffffff")
    d.pieslice((2, 3, W - 3, 2 * H + 1), 180, 360, fill=SNOW)
    d.rectangle((2, H - 2, W - 3, H - 1), fill=SNOW)
    for y in (10, 16, 22):     # block lines
        line_inside(im, (0, y, W, y), SNOWD, SNOW)
    for row, y0 in enumerate((10, 16, 22)):
        for x in range(8 + (row % 2) * 4, W - 6, 8):
            line_inside(im, (x, y0 - 5, x, y0), SNOWD, SNOW)
    # doorway (Pebble stands by it)
    d.pieslice((27, 15, 43, 41), 180, 360, fill=rgb("#24324a"))
    d.rectangle((27, 27, 43, 27), fill=rgb("#24324a"))
    return outline(im)


def sunny_rock():
    W, H = 50, 13
    im = Image.new("RGBA", (W, H))
    d = ImageDraw.Draw(im)
    ROCK, ROCKD, ROCKL = rgb("#b5a593"), rgb("#857565"), rgb("#d9cbb8")
    d.rounded_rectangle((1, 2, W - 2, H - 1), radius=5, fill=ROCK)
    d.line((6, 3, W - 8, 3), fill=ROCKL)
    d.line((4, H - 2, W - 5, H - 2), fill=ROCKD)
    for (x, y) in ((12, 7), (30, 9), (40, 6)):
        im.putpixel((x, y), ROCKD)
    MOSS = rgb("#7fae55")
    for x in (3, 4, 5, 44, 45):
        im.putpixel((x, H - 3), MOSS)
    return outline(im)


def lily_pond():
    W, H = 42, 9
    im = Image.new("RGBA", (W, H))
    d = ImageDraw.Draw(im)
    WATER, WATERL = rgb("#6fb7d6"), rgb("#b4e2f2")
    PAD, PADD = rgb("#5fae4a"), rgb("#3e8433")
    d.ellipse((1, 2, W - 2, H - 1), fill=WATER)
    for x in (7, 8, 32, 33):
        im.putpixel((x, 5), WATERL)
    d.ellipse((12, 3, 30, 7), fill=PAD)        # the lily pad (Sprout sits on it)
    d.line((21, 5, 26, 3), fill=PADD)
    FLOWER, FLOWERC = rgb("#ff9ec4"), rgb("#ffe27a")
    for (x, y) in ((33, 2), (34, 1), (35, 2), (34, 3)):
        im.putpixel((x, y), FLOWER)
    im.putpixel((34, 2), FLOWERC)
    return outline(im)


def trash_can():
    W, H = 24, 30
    im = Image.new("RGBA", (W, H))
    d = ImageDraw.Draw(im)
    TIN, TIND, TINL = rgb("#9fb0bf"), rgb("#6d7e8e"), rgb("#d2dde6")
    d.rectangle((3, 5, W - 4, H - 1), fill=TIN)
    for x in range(6, W - 4, 4):
        d.line((x, 7, x, H - 3), fill=TIND)
    d.line((4, 6, 4, H - 2), fill=TINL)
    d.rounded_rectangle((1, 1, W - 2, 4), radius=1, fill=TIN)     # lid (Bandit sits on it)
    d.line((2, 1, W - 3, 1), fill=TINL)
    d.rectangle((10, 0, 13, 0), fill=TIND)
    # a banana peel hanging over the side
    PEEL, PEELD = rgb("#f6d04a"), rgb("#c79e22")
    for (x, y) in ((20, 5), (21, 6), (21, 7), (22, 8), (20, 6), (19, 5)):
        im.putpixel((x, y), PEEL)
    im.putpixel((22, 9), PEELD)
    return outline(im)


def hammock():
    W, H = 66, 36
    im = Image.new("RGBA", (W, H))
    d = ImageDraw.Draw(im)
    WOOD, WOODD = rgb("#a8743f"), rgb("#7a5128")
    d.rectangle((2, 1, 5, H - 1), fill=WOOD)
    d.rectangle((W - 6, 1, W - 3, H - 1), fill=WOOD)
    d.line((5, 2, 5, H - 1), fill=WOODD)
    d.line((W - 3, 2, W - 3, H - 1), fill=WOODD)
    # ropes and the striped hammock sagging between the posts (lowest point 10 px up = row 26)
    ROPE = rgb("#e9d9b8")
    RED, CREAM = rgb("#d8384c"), rgb("#f8ecd6")
    for x in range(6, W - 6):
        t = (x - 6) / (W - 13)
        sag = int(round(4 * t * (1 - t) * 20))
        y = 6 + sag
        if x < 14 or x > W - 15:
            im.putpixel((x, y), ROPE)
        else:
            for k in range(3):
                im.putpixel((x, y + k), RED if (x // 4) % 2 == 0 else CREAM)
    return outline(im)


def nest():
    W, H = 32, 10
    im = Image.new("RGBA", (W, H))
    d = ImageDraw.Draw(im)
    TWIG, TWIGD, TWIGL = rgb("#a7793f"), rgb("#76522a"), rgb("#cfa265")
    d.ellipse((1, 2, W - 2, H - 1), fill=TWIG)
    d.ellipse((5, 2, W - 6, 6), fill=TWIGD)
    for x in range(3, W - 3, 3):
        im.putpixel((x, 7 + (x % 2)), TWIGL)
        im.putpixel((x + 1, 4 + (x % 3 == 0)), TWIGL)
    FEATHER = rgb("#2f8a52")
    for (x, y) in ((25, 1), (26, 0), (27, 0)):
        im.putpixel((x, y), FEATHER)
    return outline(im)


def cottage():
    """Arpita's cottage, drawn at her scale (2 points a pixel): the door is a little taller than she is.
    The birdhouse hangs on either side wall."""
    W, H = 132, 104
    im = Image.new("RGBA", (W, H))
    d = ImageDraw.Draw(im)
    WALL, WALLD, WALLL = rgb("#fbe9d2"), rgb("#e6cba8"), rgb("#fff6e6")
    ROOF, ROOFD, ROOFL = rgb("#b8283e"), rgb("#8e1a2d"), rgb("#d9495c")
    WOOD, WOODD, WOODL = rgb("#8a5a38"), rgb("#5f3a24"), rgb("#a8744c")
    GLASS, GLASSL = rgb("#ffe08a"), rgb("#fff3c4")
    LEAF, LEAFD, LEAFL = rgb("#5f9e46"), rgb("#3f7a36"), rgb("#8cc763")
    STONE, STONED, STONEL = rgb("#b5a394"), rgb("#8f7d70"), rgb("#cdbdae")
    import random
    R = random.Random(7)

    # stone chimney
    d.rectangle((92, 6, 103, 34), fill=STONE)
    for r, y in enumerate(range(8, 34, 4)):
        d.line((92, y, 103, y), fill=STONED)
        for x in (95 + (r % 2) * 4, 102 + (r % 2) * 0):
            d.line((x, y - 3, x, y), fill=STONED)
    d.rectangle((90, 3, 105, 6), fill=STONED)
    d.line((91, 3, 104, 3), fill=STONEL)

    # walls: cream plaster, timber frame, stone footing
    d.rectangle((18, 48, 113, H - 2), fill=WALL)
    for _ in range(70):
        x, y = R.randint(19, 112), R.randint(52, 90)
        im.putpixel((x, y), R.choice((WALLD, WALLL)))
    d.rectangle((18, 48, 113, 53), fill=WALLD)                      # the eaves' shadow
    for x in (18, 111):
        d.rectangle((x, 48, x + 2, H - 2), fill=WOOD)
        d.line((x, 48, x, H - 2), fill=WOODL)
    d.rectangle((18, H - 11, 113, H - 2), fill=STONE)
    for r, y in enumerate(range(H - 11, H - 1, 4)):
        d.line((18, y, 113, y), fill=STONED)
        for x in range(20 + (r % 2) * 5, 113, 10):
            d.line((x, y, x, min(H - 2, y + 3)), fill=STONED)
    for _ in range(26):
        im.putpixel((R.randint(19, 112), R.randint(H - 10, H - 3)), STONEL)

    # big sweeping roof with scalloped tiles; the edges flick up a little
    d.polygon([(32, 10), (99, 10), (120, 44), (129, 51), (129, 54), (2, 54), (2, 51), (11, 44)], fill=ROOF)
    for r, y in enumerate(range(14, 52, 5)):
        for x in range(0, W, 8):
            q = x + (r % 2) * 4
            line_inside(im, (q, y, q + 4, y), ROOFD, ROOF)
            line_inside(im, (q + 5, y - 1, q + 7, y - 1), ROOFL, ROOF)
            line_inside(im, (q + 4, y - 3, q + 4, y - 1), ROOFD, ROOF)
    d.rectangle((32, 9, 99, 11), fill=ROOFL)
    d.line((2, 54, 129, 54), fill=ROOFD)

    # the front gable over the door
    d.polygon([(65, 20), (66, 20), (93, 56), (38, 56)], fill=WALL)
    for i in range(4):                                              # its own little roof, two thick lines
        d.line((65 - i // 2, 16 + i, 35 - i // 2, 56 + i // 2), fill=(ROOFL, ROOF, ROOF, ROOFD)[i], width=2)
        d.line((66 + i // 2, 16 + i, 96 + i // 2, 56 + i // 2), fill=(ROOFL, ROOF, ROOF, ROOFD)[i], width=2)
    d.rectangle((40, 54, 91, 93), fill=WALL)
    d.line((40, 56, 40, 93), fill=WOODL); d.line((41, 56, 41, 93), fill=WOOD)
    d.line((90, 56, 90, 93), fill=WOOD); d.line((91, 56, 91, 93), fill=WOODD)
    d.rectangle((40, 93, 91, H - 2), fill=STONE)
    for r, y in enumerate((93, 97, 101)):
        d.line((40, y, 91, y), fill=STONED)
        for x in range(44 + (r % 2) * 5, 91, 10):
            d.line((x, y, x, min(H - 2, y + 3)), fill=STONED)
    # a heart in the gable
    heart = ("01100110", "11111111", "11111111", "01111110", "00111100", "00011000")
    for yy, row in enumerate(heart):
        for xx, c in enumerate(row):
            if c == "1":
                im.putpixel((62 + xx, 33 + yy), rgb("#e0415a") if yy > 1 or xx > 2 else rgb("#ff8fa3"))

    # round-topped door, taller than she is, with a step
    d.rectangle((52, 60, 79, H - 4), fill=WOODD); d.ellipse((52, 46, 79, 74), fill=WOODD)
    d.rectangle((54, 60, 77, H - 4), fill=rgb("#3f8f86")); d.ellipse((54, 48, 77, 72), fill=rgb("#3f8f86"))
    for x in (59, 65, 71):
        line_inside(im, (x, 48, x, H - 4), rgb("#2f6f69"), rgb("#3f8f86"))
    line_inside(im, (55, 58, 55, H - 5), rgb("#62b3a8"), rgb("#3f8f86"))
    d.ellipse((60, 55, 71, 66), fill=WOODD); d.ellipse((61, 56, 70, 65), fill=GLASS)
    d.line((65, 56, 65, 65), fill=WOODD); d.line((61, 60, 70, 60), fill=WOODD)
    d.rectangle((73, 78, 74, 80), fill=rgb("#f6d04a")); im.putpixel((73, 78), GLASSL)
    d.rectangle((48, H - 4, 83, H - 2), fill=STONEL); d.line((48, H - 2, 83, H - 2), fill=STONED)
    # lantern by the door
    d.line((84, 64, 86, 64), fill=WOODD); d.rectangle((84, 66, 88, 72), fill=WOODD); d.rectangle((85, 67, 87, 71), fill=GLASS)

    # lit windows with shutters and flower boxes
    for cx in (29, 102):
        lo, hi = cx - 5, cx + 5
        d.rectangle((lo - 1, 61, hi + 1, 79), fill=WOODD)
        d.rectangle((lo, 62, hi, 78), fill=GLASS)
        d.line((lo + 1, 68, cx - 1, 63), fill=GLASSL); d.line((cx + 1, 77, hi - 1, 72), fill=GLASSL)
        d.line((cx, 62, cx, 78), fill=WOODD); d.line((lo, 70, hi, 70), fill=WOODD)
        d.rectangle((lo - 3, 82, hi + 3, 85), fill=WOOD); d.line((lo - 3, 82, hi + 3, 82), fill=WOODL)
        for i, x in enumerate(range(lo - 3, hi + 4)):
            im.putpixel((x, 81), LEAFD if i % 3 else LEAF)
            im.putpixel((x, 80), (rgb("#ff7a9a"), LEAFL, rgb("#ffd34a"), LEAF, rgb("#fff6e6"))[i % 5])
            if i % 4 == 1:
                im.putpixel((x, 79), rgb("#ff7a9a"))

    # roses climbing the corner and bushes by the wall
    for i in range(150):
        t = R.random()
        x, y = int(44 - 5 * t + R.gauss(0, 1.6)), int(96 - 46 * t)
        if 38 <= x <= 49 and 46 <= y < H - 2:
            im.putpixel((x, y), R.choice((LEAF, LEAFD, LEAFL, LEAF)))
    for (x, y) in ((42, 60), (45, 68), (41, 75), (46, 82), (43, 89), (40, 52)):
        d.rectangle((x, y, x + 1, y + 1), fill=rgb("#ff7a9a")); im.putpixel((x, y), rgb("#ffc6d6"))
    for (x0, x1) in ((20, 37), (94, 112)):
        for x in range(x0, x1 + 1):
            top = H - 9 - int(3 * math.sin((x - x0) / 2.6) ** 2) - (1 if x % 3 == 0 else 0)
            for y in range(top, H - 1):
                im.putpixel((x, y), LEAFL if y <= top + 1 and x % 2 else LEAFD if y > H - 5 else LEAF)
        for x in range(x0 + 2, x1, 5):
            im.putpixel((x, H - 8), rgb("#fff6e6")); im.putpixel((x + 2, H - 6), rgb("#ffb0c4"))
    return outline(im)


def birdhouse():
    """Hangs on the side wall of Arpita's house; facing right (the app mirrors it for the left side).
    A bracket at its left edge fixes it to the wall; the bird sits on the porch."""
    W, H = 30, 34
    im = Image.new("RGBA", (W, H))
    d = ImageDraw.Draw(im)
    BLUE, BLUED, BLUEL = rgb("#7cc0de"), rgb("#4f93b5"), rgb("#b0e0f2")
    ROOF, ROOFD = rgb("#ffd34a"), rgb("#d9a526")
    WOOD = rgb("#8a5a38")
    # bracket to the wall
    d.rectangle((1, 22, 7, 23), fill=WOOD)
    d.line((1, 30, 6, 25), fill=WOOD)
    # box with a round door
    d.rectangle((7, 10, 22, 25), fill=BLUE)
    d.rectangle((7, 10, 8, 25), fill=BLUEL)
    d.rectangle((20, 10, 22, 25), fill=BLUED)
    d.ellipse((11, 13, 18, 20), fill=rgb("#3a2630"))
    # pitched roof
    d.polygon([(14, 1), (15, 1), (26, 11), (3, 11)], fill=ROOF)
    d.line((4, 11, 26, 11), fill=ROOFD)
    d.line((15, 2, 25, 10), fill=ROOFD)
    # porch to sit on
    d.rectangle((6, 26, 28, 28), fill=WOOD)
    d.line((6, 26, 28, 26), fill=rgb("#b07a48"))
    return outline(im)


HOMES = {
    "cottage": cottage, "birdhouse": birdhouse,
    "dog_bed": dog_bed, "cat_tree": cat_tree, "club": club, "hot_spring": hot_spring, "igloo": igloo,
    "sunny_rock": sunny_rock, "lily_pond": lily_pond, "trash_can": trash_can, "hammock": hammock, "nest": nest,
}

if __name__ == "__main__":
    os.makedirs(OUT_DIR, exist_ok=True)
    imgs = {}
    for name, fn in HOMES.items():
        im = fn()
        im.save(os.path.join(OUT_DIR, name + ".png"))
        imgs[name] = im
        print(name, im.size)
    if "--preview" in sys.argv:
        s = 5
        W = sum(im.width + 6 for im in imgs.values()) * s
        sheet = Image.new("RGBA", (W, 64 * s), (120, 170, 220, 255))
        x = 0
        for im in imgs.values():
            sheet.alpha_composite(im.resize((im.width * s, im.height * s), Image.NEAREST), (x, (62 - im.height) * s))
            x += (im.width + 6) * s
        sheet.save("/tmp/homes.png")
        print("preview: /tmp/homes.png")
