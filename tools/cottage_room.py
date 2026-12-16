#!/usr/bin/env python3
"""
The inside of Arpita's cottage (240x150 pixels, shown four times as big): src/App/Art/homes/cottage_room.png, and what
goes up in December: cottage_xmas.png. The photo, its date, the calendar's numbers and everyone in the room are put in
by the app: the numbers in src/App/CottageUi.cs and mac/Sources/CottageView.swift must match FRAME, PLAQUE, CALENDAR,
LETTER and WINDOW below.

    python3 tools/cottage_room.py
"""
import math
import random
from pathlib import Path
from PIL import Image, ImageDraw

OUT = Path(__file__).resolve().parent.parent / "src" / "App" / "Art" / "homes"
W, H, FLOOR = 240, 150, 108
FRAME, PLAQUE, CALENDAR, LETTER, WINDOW = (80, 13, 76, 57), (92, 79, 52, 8), (181, 9, 38, 33), (24, 73, 24, 15), (15, 18, 38, 40)
def c(h, a=255): return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (a,)
LINE, GOLD, GOLD_L, GOLD_D = c("3a2630"), c("e0a93c"), c("fbd876"), c("a06a1e")
WOOD, WOOD_L, WOOD_D = c("8a5232"), c("a96a42"), c("643822")

def room():
    im = Image.new("RGBA", (W, H)); d = ImageDraw.Draw(im); R = lambda x, y, w, h, col: d.rectangle((x, y, x + w - 1, y + h - 1), fill=col)
    def box(x, y, w, h, col, line=LINE): R(x - 1, y - 1, w + 2, h + 2, line); R(x, y, w, h, col)
    # wallpaper: cream with blush stripes and tiny hearts
    for x in range(W): d.line((x, 0, x, FLOOR), fill=c("fbeadb") if (x // 10) % 2 else c("f7dcd3"))
    for j, y in enumerate(range(10, 86, 15)):
        for x in range(4 + (j % 2) * 10, W, 20):
            for dx, dy in ((0, 0), (2, 0), (0, 1), (1, 1), (2, 1), (1, 2)): im.putpixel((min(W - 1, x + dx), y + dy), c("eebcb6"))
    R(0, 0, W, 4, WOOD); R(0, 4, W, 1, WOOD_D); R(0, 0, W, 1, WOOD_L)
    # panelling
    R(0, 92, W, 17, c("f6ebdc")); R(0, 91, W, 1, c("c8a98c")); R(0, 92, W, 2, c("fffaf0"))
    for x in range(0, W, 16): R(x, 94, 1, 13, c("dcc6ac")); R(x + 1, 94, 1, 13, c("fffaf0"))
    R(0, 106, W, 2, c("d8bc9c")); R(0, 108, W, 1, LINE)
    # floorboards
    rnd = random.Random(4)
    for k, y in enumerate(range(109, H, 7)):
        R(0, y, W, 7, (c("b87a4a"), c("ad7044"), c("b5764a"))[k % 3]); R(0, y, W, 1, c("cb8f5c")); R(0, y + 6, W, 1, c("8d5734"))
        for x in range(rnd.randrange(10, 40), W, 46): R(x, y, 1, 7, c("8d5734"))
        for _ in range(9): x = rnd.randrange(W - 8); R(x, y + rnd.randrange(2, 5), rnd.randrange(3, 8), 1, c("a2663c"))
    # window (the sky shows through) and curtains
    x, y, w, h = WINDOW; box(x - 3, y - 3, w + 6, h + 6, WOOD); R(x - 3, y - 3, w + 6, 1, WOOD_L)
    for yy in range(y, y + h):
        for xx in range(x, x + w): im.putpixel((xx, yy), (0, 0, 0, 0))
    R(x + w // 2 - 1, y, 2, h, WOOD); R(x, y + h // 2 - 1, w, 2, WOOD); R(x - 6, y + h + 3, w + 12, 3, WOOD_L); R(x - 6, y + h + 6, w + 12, 1, LINE)
    R(x - 9, y - 7, w + 18, 2, GOLD_D); R(x - 10, y - 8, 2, 4, GOLD); R(x + w + 8, y - 8, 2, 4, GOLD)
    for side in (0, 1):
        for i in range(10):
            xx = x - 8 + i if side == 0 else x + w + 7 - i
            for yy in range(y - 5, y + h + 4):
                pinch = 3 if y + 22 < yy < y + 26 else 0
                if i < 10 - pinch - max(0, (yy - y) // 14 if yy < y + 24 else 1): im.putpixel((xx, yy), (c("c9304a"), c("b02540"), c("d84860"))[i % 3])
        R(x - 8 if side == 0 else x + w + 1, y + 23, 7, 2, GOLD)
    # fireplace
    fx, fy, fw = 172, 50, 56
    box(fx, fy + 6, fw, FLOOR - fy - 2, c("b4584a"))
    for j, yy in enumerate(range(fy + 6, FLOOR + 4, 5)):
        R(fx, yy + 4, fw, 1, c("8c4038"))
        for xx in range(fx + (j % 2) * 5, fx + fw, 10): R(xx, yy, 1, 4, c("8c4038"))
        for xx in range(fx + (j % 2) * 5 + 1, fx + fw - 4, 30): R(xx, yy, 9, 4, c("c56a58"))
    box(fx - 5, fy, fw + 10, 6, WOOD); R(fx - 5, fy, fw + 10, 1, WOOD_L); R(fx - 5, fy + 5, fw + 10, 1, WOOD_D)
    ox, oy, ow = fx + 12, fy + 24, 32
    d.pieslice((ox - 1, oy - 9, ox + ow, oy + 11), 180, 360, fill=LINE); R(ox - 1, oy, ow + 2, FLOOR - oy + 3, LINE)
    d.pieslice((ox + 1, oy - 7, ox + ow - 2, oy + 11), 180, 360, fill=c("2a1a1e")); R(ox + 1, oy, ow - 2, FLOOR - oy + 3, c("2a1a1e"))
    R(ox + 5, FLOOR - 1, 22, 3, WOOD_D); R(ox + 7, FLOOR - 4, 18, 3, WOOD); R(ox + 7, FLOOR - 4, 18, 1, WOOD_L)
    box(fx - 6, FLOOR + 3, fw + 12, 5, c("a89a94")); R(fx - 6, FLOOR + 3, fw + 12, 1, c("cabfb8"))
    # on the mantel: a candle each side and a plant
    for xx in (fx - 1, fx + fw - 3): R(xx, fy - 8, 3, 8, c("fff6e6")); R(xx, fy - 1, 4, 1, GOLD_D); R(xx + 1, fy - 11, 1, 3, c("ffc24a")); R(xx + 1, fy - 12, 1, 1, c("fff0a8"))
    # calendar
    x, y, w, h = CALENDAR; box(x, y, w, h, c("fffaf2")); R(x, y, w, 9, c("c81e32")); R(x, y + 8, w, 1, c("96182a")); R(x + 1, y + h - 1, w - 2, 1, c("e6d6c6"))
    for xx in (x + 8, x + w - 10): R(xx, y - 3, 2, 5, c("8d949e"))
    # the big frame
    x, y, w, h = FRAME
    for i, col in enumerate((LINE, GOLD_D, GOLD, GOLD_L, GOLD, GOLD_D)): d.rectangle((x - 6 + i, y - 6 + i, x + w + 5 - i, y + h + 5 - i), outline=col)
    R(x, y, w, h, c("fff7ea"))
    for xx, yy in ((x - 6, y - 6), (x + w + 1, y - 6), (x - 6, y + h + 1), (x + w + 1, y + h + 1)): R(xx, yy, 5, 5, GOLD); d.rectangle((xx, yy, xx + 4, yy + 4), outline=GOLD_D); im.putpixel((xx + 2, yy + 2), c("c81e32"))
    x, y, w, h = PLAQUE; box(x, y, w, h, GOLD); R(x, y, w, 1, GOLD_L); R(x, y + h - 1, w, 1, GOLD_D)
    # side table with a lamp, her letter and a little plant
    box(10, 88, 52, 4, WOOD_L); R(10, 91, 52, 1, WOOD_D); box(14, 92, 44, 8, WOOD); R(34, 95, 4, 2, GOLD)
    for xx in (14, 55): box(xx, 100, 3, 22, WOOD)
    R(52, 76, 2, 12, GOLD_D); R(49, 86, 8, 2, GOLD); d.polygon([(48, 76), (58, 76), (55, 66), (51, 66)], fill=c("ffe9a8"), outline=LINE)
    x, y, w, h = LETTER; box(x, y, w, h, c("fff8ea")); d.line((x, y, x + w // 2, y + 8), fill=c("cdb59a")); d.line((x + w - 1, y, x + w // 2, y + 8), fill=c("cdb59a"))
    for dx, dy in ((0, 0), (1, 0), (3, 0), (4, 0), (0, 1), (1, 1), (2, 1), (3, 1), (4, 1), (1, 2), (2, 2), (3, 2), (2, 3)): im.putpixel((x + w // 2 - 2 + dx, y + 6 + dy), c("d62a3e"))
    R(13, 82, 7, 6, c("c9704a")); R(13, 82, 7, 1, c("e08c62"))
    for dx, dy in ((0, -3), (2, -5), (4, -4), (6, -3), (1, -2), (3, -2), (5, -2), (3, -7), (6, -6)): R(13 + dx - 1, 82 + dy, 2, 2, c("4f9a58")); im.putpixel((13 + dx, 82 + dy), c("7cc47e"))
    # rug
    for k, col in enumerate((LINE, c("a82238"), c("f6dcc6"), c("c9304a"), c("c9304a"), c("e4697a"))):
        d.ellipse((58 + k * 3, 120 + k, 182 - k * 3, 147 - k), fill=col)
    return im

def xmas():
    im = Image.new("RGBA", (W, H)); d = ImageDraw.Draw(im); R = lambda x, y, w, h, col: d.rectangle((x, y, x + w - 1, y + h - 1), fill=col)
    lights = (c("ffd24a"), c("ff6070"), c("6fd0ff"), c("8fe08a"))
    # garland along the mantel and over the frame, with lights
    for x0, x1, y0, sag, n in ((166, 233, 50, 4, 3), (74, 162, 5, 5, 2)):
        for x in range(x0, x1):
            t = ((x - x0) / (x1 - x0) * n) % 1; y = y0 + round(sag * 4 * t * (1 - t))
            R(x, y, 1, 3, c("3d8048")); im.putpixel((x, y + (x % 3)), c("66b06c"))
            if x % 7 == 3: R(x, y + 3, 2, 2, lights[(x // 7) % 4])
    # two stockings: A and M
    for x, col, rows in ((178, c("c81e32"), ("010", "101", "111", "101", "101")), (213, c("2f7a4a"), ("101", "111", "111", "101", "101"))):
        d.polygon([(x, 59), (x + 8, 59), (x + 8, 70), (x + 12, 73), (x + 12, 77), (x + 4, 77), (x, 73)], fill=col, outline=LINE); R(x - 1, 57, 11, 4, c("fff6ea")); R(x - 1, 60, 11, 1, c("dccdbd"))
        for j, r in enumerate(rows):
            for i, ch in enumerate(r):
                if ch == "1": im.putpixel((x + 3 + i, 63 + j), c("fff6ea"))
    # a tree in the corner, by the window
    tx = 227
    d.rectangle((tx - 6, 132, tx + 6, 139), fill=c("c81e32"), outline=LINE)
    for k, (yy, w) in enumerate(((98, 6), (107, 9), (117, 12))):
        d.polygon([(tx, yy - 8), (tx - w, yy + 14), (tx + w, yy + 14)], fill=c("2f6e40"), outline=LINE); d.polygon([(tx, yy - 6), (tx - w + 3, yy + 12), (tx - 1, yy + 12)], fill=c("3f8a50"))
        for i in range(-w + 4, w - 3, 5): R(tx + i, yy + 8 + abs(i) // 3, 2, 2, lights[(k + i // 5) % 4])
    for dx, dy in ((0, -3), (-1, -2), (0, -2), (1, -2), (-3, -1), (-2, -1), (-1, -1), (0, -1), (1, -1), (2, -1), (3, -1), (-1, 0), (0, 0), (1, 0), (-2, 1), (2, 1)): im.putpixel((tx + dx, 89 + dy), c("ffd24a"))
    for x, w, col in ((198, 10, c("d8a83c")), (209, 8, c("6a8fd0"))): d.rectangle((x, 130, x + w, 139), fill=col, outline=LINE); R(x + w // 2, 131, 2, 8, c("fff6ea")); R(x + w // 2 - 2, 128, 6, 2, c("fff6ea"))
    return im

if __name__ == "__main__":
    room().save(OUT / "cottage_room.png"); xmas().save(OUT / "cottage_xmas.png")
