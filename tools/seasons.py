#!/usr/bin/env python3
"""
The seasons and holidays, for both apps:
  src/App/Art/seasons.json               what's on when (worked out to 2060), and how the island looks
  src/App/Art/homes/cottage_<id>.png     what goes up inside the cottage
  src/App/Art/homes/out_<id>.png         what's lying about on the island: 30x30 pictures side by side, feet at the bottom

src/Core/Seasons.cs and mac/Sources/Seasons.swift read the json. To add a holiday: add it to HOLIDAYS, LOOKS and ROOMS.

    pip install ephem pillow; python3 tools/seasons.py
"""
import datetime as D
import json
import math
from PIL import Image, ImageDraw
import cottage_room as room
from cottage_room import LINE, LEAF, HEART, FLOWER, OUT, c, stamp, swags, sheet
import festivals

# ================= little pictures =================

ITEMS = {}
WOODY = "8a5232"
def item(w, h):
    def wrap(f):
        im = Image.new("RGBA", (w, h)); d = ImageDraw.Draw(im)
        f(im, d, lambda x, y, w, h, col: d.rectangle((x, y, x + w - 1, y + h - 1), fill=col if isinstance(col, tuple) else c(col)))
        ITEMS[f.__name__] = im; return f
    return wrap
def ball(d, x0, y0, x1, y1, col, line=LINE): d.ellipse((x0, y0, x1, y1), fill=c(col) if isinstance(col, str) else col, outline=line)
def flame(R, x, y): R(x, y, 3, 4, "ff9a2e"); R(x, y + 1, 3, 2, "ffc24a"); R(x + 1, y - 2, 1, 3, "ffc24a"); R(x + 1, y + 1, 1, 2, "fff3b0")

@item(13, 11)
def diya(im, d, R): flame(R, 5, 2); d.pieslice((0, 0, 12, 10), 0, 180, fill=c("c9704a"), outline=LINE); R(1, 5, 11, 1, "e8a070"); R(3, 7, 2, 1, "ffd34a"); R(8, 7, 2, 1, "ffd34a")
@item(27, 11)
def rangoli(im, d, R):
    ball(d, 0, 0, 26, 10, "d6336c", c("fff6ea")); ball(d, 3, 1, 23, 9, "ffb52e", c("fff6ea")); ball(d, 7, 2, 19, 8, "2fa8a0", c("fff6ea")); ball(d, 10, 3, 16, 7, "fff6ea", c("7a3fb0"))
    for a in range(0, 360, 45): im.putpixel((13 + round(11 * math.cos(math.radians(a))), 5 + round(4 * math.sin(math.radians(a)))), (255, 255, 255, 255))
@item(13, 24)
def kandil(im, d, R): R(6, 0, 1, 5, LINE); d.polygon([(6, 4), (12, 10), (6, 16), (0, 10)], fill=c("ff8a2e"), outline=LINE); d.polygon([(6, 7), (9, 10), (6, 13), (3, 10)], fill=c("ffe27a")); [R(x, 14 + abs(x - 6) // 3, 1, 8, k) for x, k in ((3, "d6336c"), (5, "ffd34a"), (7, "d6336c"), (9, "ffd34a"))]
@item(15, 13)
def sweets(im, d, R): [ball(d, x, y, x + 6, y + 6, "f2a63c") for x, y in ((1, 4), (7, 4), (4, 0))]; R(0, 9, 15, 4, LINE); R(1, 10, 13, 2, "d8dde6")
@item(17, 23)
def rocket(im, d, R): d.polygon([(8, 0), (13, 7), (3, 7)], fill=c("3f66c4"), outline=LINE); R(4, 7, 9, 10, LINE); R(5, 7, 7, 9, "d62a3e"); R(5, 10, 7, 2, "ffffff"); R(5, 14, 7, 1, "ffffff"); R(8, 17, 1, 6, WOODY)
@item(22, 10)
def gulal(im, d, R):
    for x, k, l in ((0, "e8317c", "ff8ab8"), (7, "ffc42e", "ffe88a"), (14, "35a852", "8fdc90")): d.polygon([(x + 3, 0), (x + 7, 6), (x, 6)], fill=c(k)); R(x + 3, 1, 1, 2, l); R(x, 6, 8, 4, LINE); R(x + 1, 6, 6, 3, "c98a5c")
@item(24, 10)
def pichkari(im, d, R): R(0, 3, 4, 4, LINE); R(4, 4, 4, 2, "8d949e"); R(7, 1, 12, 8, LINE); R(8, 2, 10, 6, "3fa0e0"); R(8, 2, 10, 2, "9ad4f5"); R(11, 2, 2, 6, "ffd34a"); R(19, 4, 5, 2, "e8317c")
@item(26, 12)
def splash(im, d, R):
    for x, y, r, k in ((6, 6, 5, "e8317c"), (14, 7, 4, "ffc42e"), (20, 5, 5, "3fa0e0"), (12, 3, 2, "35a852"), (1, 10, 1, "ffc42e"), (24, 11, 1, "e8317c"), (17, 1, 1, "7a3fb0")): d.ellipse((x - r, y - r * 2 // 3, x + r, y + r * 2 // 3), fill=c(k, 225))
@item(27, 28)
def bonfire(im, d, R):
    for k, r, h in (("e8552c", 9, 22), ("ffa23a", 6, 16), ("ffe27a", 3, 9)): d.polygon([(13, 23 - h), (13 + r, 16), (13 + r - 2, 23), (13 - r + 2, 23), (13 - r, 14), (13 - r // 2, 18 - h // 3)], fill=c(k))
    for a, b in (((2, 26), (23, 21)), ((4, 21), (25, 26))): d.line((a, b), fill=LINE, width=5); d.line((a, b), fill=c(WOODY), width=3)
def kite_(a, b):
    def f(im, d, R): d.polygon([(8, 0), (16, 8), (8, 17), (0, 8)], fill=c(a), outline=LINE); d.polygon([(8, 1), (8, 16), (1, 8)], fill=c(b)); d.line((8, 1, 8, 16), fill=LINE); d.line((8, 17, 11, 21, 7, 25, 10, 28), fill=c("fff6ea")); R(9, 20, 3, 2, a); R(7, 24, 3, 2, b)
    return f
for n, a, b in (("kite", "e8317c", "ffc42e"), ("kite2", "3fa0e0", "fff6ea")): g = kite_(a, b); g.__name__ = n; item(17, 29)(g)
@item(19, 11)
def peanuts(im, d, R): [(ball(d, x, y, x + 4, y + 4, "e0b070"), ball(d, x + 3, y, x + 7, y + 4, "e0b070")) for x, y in ((2, 2), (9, 2), (5, 0))]; d.pieslice((0, -2, 18, 10), 0, 180, fill=c("b07a44"), outline=LINE)
@item(21, 13)
def rakhi(im, d, R): R(0, 5, 21, 2, "d62a3e"); R(0, 6, 21, 1, "ffd34a"); ball(d, 4, 0, 16, 12, "ffc42e"); ball(d, 6, 2, 14, 10, "d62a3e", c("fff6ea")); ball(d, 8, 4, 12, 8, "3fa0e0", c("ffd34a"))
@item(19, 20)
def matki(im, d, R): ball(d, 4, -2, 14, 8, "fffaf0"); ball(d, 0, 5, 18, 19, "c9704a"); R(4, 4, 11, 4, LINE); R(5, 5, 9, 2, "e08c62"); [R(x, 12, 2, 2, k) for x, k in ((3, "ffd34a"), (6, "fff6ea"), (9, "ffd34a"), (12, "fff6ea"), (14, "ffd34a"))]; R(6, 7, 2, 4, "fffaf0")
@item(26, 15)
def flute(im, d, R): d.line((1, 13, 24, 8), fill=LINE, width=5); d.line((2, 13, 23, 8), fill=c("d9a04a"), width=3); [R(x, 12 - (x - 2) // 5, 1, 1, LINE) for x in (8, 11, 14, 17)]; ball(d, 1, 0, 9, 9, "2fa870"); ball(d, 3, 2, 7, 7, "2b62c9", c("ffc42e")); d.line((8, 8, 12, 11), fill=c("3d8048"))
@item(21, 13)
def modak(im, d, R):
    for x, y in ((1, 3), (12, 3), (6, 0)): d.polygon([(x + 4, y), (x + 8, y + 7), (x, y + 7)], fill=c("fff3dc"), outline=LINE); R(x + 4, y + 3, 1, 4, "e6cda0")
    R(0, 9, 21, 4, LINE); R(1, 10, 19, 2, "ffc42e")
@item(17, 17)
def marigolds(im, d, R): [ball(d, x, y, x + 6, y + 6, k) for x, y, k in ((0, 4, "ff8a1e"), (10, 4, "ff8a1e"), (5, 0, "ffc42e"), (5, 6, "ff8a1e"))]; R(3, 10, 11, 7, LINE); R(4, 11, 9, 5, "b8863a"); R(4, 11, 9, 1, "ffd34a")
@item(22, 22)
def dandiya(im, d, R):
    for a, b, k in (((2, 20), (19, 2), "e8317c"), ((19, 20), (2, 2), "2fa8a0")):
        d.line((a, b), fill=LINE, width=5); d.line((a, b), fill=c(k), width=3)
        for i in (0.25, 0.5, 0.75): R(round(a[0] + (b[0] - a[0]) * i) - 1, round(a[1] + (b[1] - a[1]) * i) - 1, 3, 2, "ffd34a")
    [R(x, 18, 1, 4, "ffc42e") for x in (1, 3, 18, 20)]
@item(17, 24)
def kalash(im, d, R): [d.polygon([(8, 10), (x, 3), (x + 3, 2)], fill=c("3d8048"), outline=LINE) for x in (0, 13)]; ball(d, 5, 0, 11, 8, "a9713c"); ball(d, 1, 9, 15, 23, "e0a93c"); R(4, 8, 9, 3, LINE); R(5, 9, 7, 1, "fbd876"); R(7, 13, 3, 5, "d62a3e"); R(6, 15, 5, 1, "d62a3e")
@item(19, 24)
def sieve(im, d, R): ball(d, 0, 0, 18, 18, "d62a3e"); ball(d, 3, 3, 15, 15, "fff3c8"); [R(x, 4, 1, 11, c("c9a860", 150)) for x in (6, 9, 12)]; [R(4, y, 11, 1, c("c9a860", 150)) for y in (6, 9, 12)]; R(8, 18, 3, 6, LINE); [R(x, y, 1, 1, "ffd34a") for x, y in ((9, 1), (1, 9), (17, 9), (3, 4), (15, 4), (3, 14), (15, 14), (9, 17))]
@item(19, 15)
def karva(im, d, R): ball(d, 1, 3, 13, 14, "c9704a"); R(4, 1, 7, 3, LINE); R(5, 2, 5, 1, "ffd34a"); d.line((13, 8, 17, 4), fill=LINE, width=3); d.line((13, 8, 17, 4), fill=c("c9704a")); R(3, 8, 9, 1, "ffd34a"); R(6, 6, 2, 5, "fff6ea")
@item(19, 13)
def damaru(im, d, R): d.polygon([(0, 0), (9, 6), (0, 12)], fill=c("c9402c"), outline=LINE); d.polygon([(18, 0), (9, 6), (18, 12)], fill=c("c9402c"), outline=LINE); R(8, 4, 3, 5, "ffd34a"); R(1, 1, 1, 11, "fff6ea"); R(17, 1, 1, 11, "fff6ea")
@item(17, 12)
def bilva(im, d, R): [ball(d, x, y, x + 6, y + 7, "4f9a48", c("2c5c30")) for x, y in ((0, 3), (10, 3), (5, 0))]; R(8, 7, 1, 5, "2c5c30"); R(8, 2, 1, 4, "8fcb74"); R(3, 5, 1, 4, "8fcb74"); R(13, 5, 1, 4, "8fcb74")
@item(13, 14)
def shamrock(im, d, R): [ball(d, x, y, x + 6, y + 5, "3fa84e", c("1f6a34")) for x, y in ((0, 4), (6, 4), (3, 0))]; R(6, 8, 2, 6, "1f6a34"); R(4, 2, 2, 1, "8fdc90")
@item(21, 19)
def gold(im, d, R): [ball(d, x, y, x + 6, y + 6, "ffc42e", c("a06a1e")) for x, y in ((3, 2), (11, 2), (7, 0), (4, 4), (10, 4))]; ball(d, 0, 4, 20, 18, "2e2a38"); d.rectangle((2, 4, 18, 8), fill=(0, 0, 0, 0)); [ball(d, x, 3, x + 6, 9, "ffd34a", c("a06a1e")) for x in (2, 7, 12)]; R(1, 8, 19, 3, LINE); R(2, 9, 17, 1, "5a5468"); R(4, 12, 2, 3, "5a5468")
@item(19, 15)
def leprechaun(im, d, R): R(3, 0, 13, 11, LINE); R(4, 1, 11, 9, "2f8a48"); R(4, 7, 11, 3, "1c1a22"); R(8, 6, 4, 5, "ffc42e"); R(9, 8, 2, 1, "1c1a22"); R(0, 10, 19, 4, LINE); R(1, 11, 17, 2, "2f8a48")
@item(28, 15)
def rainbow(im, d, R):
    for i, k in enumerate(("e8404a", "ff9a2e", "ffd34a", "4fb85a", "3f8fe0", "8f5fd0")): d.arc((2 + i, 1 + i, 25 - i, 24 - i), 180, 360, fill=c(k), width=1)
    ball(d, 0, 9, 8, 14, "ffffff", c("cfd8e6")); ball(d, 19, 9, 27, 14, "ffffff", c("cfd8e6"))
def egg(d, R, x, y, k, l): ball(d, x, y, x + 8, y + 10, k); R(x + 1, y + 4, 7, 1, l); [R(x + 1 + i, y + 6 + i % 2, 1, 1, l) for i in range(7)]; R(x + 3, y + 2, 2, 1, "ffffff")
@item(28, 13)
def eggs(im, d, R): egg(d, R, 0, 2, "ff9dbd", "ffffff"); egg(d, R, 9, 2, "8fc8f5", "ffe27a"); egg(d, R, 18, 2, "c79af0", "ffffff")
@item(23, 24)
def basket(im, d, R): d.arc((3, 2, 19, 24), 180, 360, fill=LINE, width=3); d.arc((4, 3, 18, 23), 180, 360, fill=c("b07a44")); egg(d, R, 2, 7, "ffe27a", "ff9dbd"); egg(d, R, 12, 7, "8fdcb0", "ffffff"); egg(d, R, 7, 5, "ff9dbd", "ffffff"); R(0, 13, 23, 11, LINE); R(1, 14, 21, 9, "c98a4a"); [R(1, y, 21, 1, "9a6430") for y in (16, 19)]; [R(x, 14, 1, 9, "e0ac6c") for x in range(3, 22, 4)]
@item(17, 25)
def bunny(im, d, R):
    for x in (3, 9): ball(d, x, 0, x + 4, 11, "fffaf4"); R(x + 2, 3, 1, 6, "ffb0c0")
    ball(d, 2, 15, 14, 24, "fffaf4"); ball(d, 1, 8, 15, 18, "fffaf4"); R(4, 12, 2, 2, LINE); R(11, 12, 2, 2, LINE); R(8, 14, 1, 1, "ff7f9f"); R(3, 15, 2, 1, "ffc4d2"); R(12, 15, 2, 1, "ffc4d2"); R(5, 22, 3, 2, "ffe4ea"); R(9, 22, 3, 2, "ffe4ea")
@item(19, 24)
def usflag(im, d, R): R(0, 0, 2, 24, LINE); R(2, 1, 17, 12, LINE); [R(2, 2 + i, 16, 1, "d62a3e" if i % 2 == 0 else "ffffff") for i in range(10)]; R(2, 2, 7, 5, "2b4a9c"); [R(x, y, 1, 1, "ffffff") for x, y in ((3, 3), (5, 3), (7, 3), (4, 5), (6, 5))]
@item(21, 13)
def melon(im, d, R): d.pieslice((0, -11, 20, 12), 0, 180, fill=c("3d8048"), outline=LINE); d.pieslice((2, -8, 18, 9), 0, 180, fill=c("ff5f6e")); R(1, 1, 19, 1, "ffb0b8"); [R(x, y, 1, 2, LINE) for x, y in ((6, 3), (10, 5), (14, 3), (10, 2))]
@item(11, 20)
def popsicle(im, d, R): R(4, 13, 3, 7, "e0b070"); d.rounded_rectangle((0, 0, 10, 14), 4, fill=c("d62a3e"), outline=LINE); R(1, 5, 9, 4, "ffffff"); R(1, 9, 9, 4, "3f66c4"); R(2, 2, 1, 4, "ff9dad")
@item(19, 19)
def jack(im, d, R): room.pumpkin(d, lambda *a: R(*a), 9, 18, 9, True)
@item(17, 17)
def gourd(im, d, R): room.pumpkin(d, lambda *a: R(*a), 8, 16, 8)
@item(17, 22)
def ghost(im, d, R): d.pieslice((0, 0, 16, 18), 180, 360, fill=c("fbfaff"), outline=LINE); R(0, 9, 17, 10, LINE); R(1, 9, 15, 10, "fbfaff"); [R(x, 19, 3, 2, "fbfaff") for x in (1, 7, 13)]; R(4, 7, 2, 4, LINE); R(11, 7, 2, 4, LINE); R(7, 12, 3, 2, "d62a3e"); R(2, 11, 2, 1, "ffb0c0"); R(13, 11, 2, 1, "ffb0c0")
@item(15, 16)
def cauldron(im, d, R): [ball(d, x, y, x + r, y + r, "8fe08a", c("3f8a48")) for x, y, r in ((2, 2, 4), (8, 0, 4), (6, 4, 3))]; ball(d, 0, 4, 14, 15, "2e2a38"); R(0, 5, 15, 3, LINE); R(1, 6, 13, 1, "8fe08a")
@item(26, 22)
def turkey(im, d, R):
    for i, k in enumerate(("c9402c", "f0b83c", "e8842c", "c9402c", "e8842c", "f0b83c", "c9402c")): a = math.radians(200 + i * 23); x, y = 13 + 8 * math.cos(a), 13 + 8 * math.sin(a); ball(d, round(x) - 4, round(y) - 4, round(x) + 4, round(y) + 4, k)
    ball(d, 6, 9, 20, 20, "8a5232"); ball(d, 9, 4, 17, 12, "a96a42"); R(11, 7, 1, 2, LINE); R(15, 7, 1, 2, LINE); R(12, 9, 3, 2, "ffc42e"); R(12, 11, 2, 3, "d62a3e"); R(9, 20, 2, 2, "ffa23a"); R(15, 20, 2, 2, "ffa23a")
@item(22, 10)
def pie(im, d, R): ball(d, 1, 0, 20, 8, "c98a4a"); ball(d, 4, 1, 17, 6, "e07a2c", c("f0b060")); R(9, 2, 4, 2, "fffaf0"); R(0, 5, 22, 1, LINE); d.polygon([(0, 5), (21, 5), (18, 9), (3, 9)], fill=c("c9ccd6"), outline=LINE)
@item(26, 17)
def cornucopia(im, d, R): d.polygon([(25, 1), (21, 0), (9, 5), (8, 16), (20, 11)], fill=c("b07a44"), outline=LINE); [d.line((x, 4 + (18 - x) // 5, x + 1, 12 + (18 - x) // 5), fill=c("7a4a26")) for x in (12, 15, 18)]; ball(d, 6, 4, 13, 16, "7a4a26"); ball(d, 5, 9, 11, 15, "d62a3e"); ball(d, 0, 10, 6, 16, "f0b83c"); ball(d, 3, 6, 8, 11, "7a3fb0"); ball(d, 10, 11, 15, 16, "4f9a48")
@item(15, 14)
def gift(im, d, R): R(0, 4, 15, 10, LINE); R(1, 5, 13, 8, "c81e32"); R(6, 5, 3, 8, "fbd876"); R(1, 8, 13, 1, "fbd876"); ball(d, 2, 0, 7, 5, "fbd876"); ball(d, 7, 0, 12, 5, "fbd876")
@item(9, 20)
def cane(im, d, R): d.arc((0, 0, 8, 9), 180, 360, fill=LINE, width=4); R(5, 4, 4, 16, LINE); d.arc((1, 1, 7, 8), 180, 360, fill=c("ffffff"), width=2); R(6, 4, 2, 15, "ffffff"); [R(6, y, 2, 2, "d62a3e") for y in (5, 9, 13, 17)]; R(2, 2, 2, 1, "d62a3e")
@item(19, 28)
def snowman(im, d, R): ball(d, 0, 13, 18, 27, "ffffff", c("8fa8c8")); ball(d, 3, 5, 15, 17, "ffffff", c("8fa8c8")); R(6, 0, 7, 5, "2e2a38"); R(4, 5, 11, 2, "2e2a38"); R(6, 9, 2, 2, LINE); R(11, 9, 2, 2, LINE); R(9, 11, 5, 2, "ff8a2e"); R(4, 14, 11, 3, "c81e32"); R(12, 16, 3, 5, "c81e32"); R(8, 19, 2, 2, LINE); R(8, 23, 2, 2, LINE)
@item(21, 29)
def fir(im, d, R):
    R(9, 24, 3, 5, WOODY)
    for y, w in ((2, 5), (8, 8), (14, 10)): d.polygon([(10, y), (10 - w, y + 11), (10 + w, y + 11)], fill=c("2f6e40"), outline=LINE)
    [R(x, y, 2, 2, k) for x, y, k in ((9, 8, "ff6070"), (6, 14, "ffd24a"), (13, 15, "6fd0ff"), (4, 22, "ff6070"), (10, 21, "8fe08a"), (16, 22, "ffd24a"))]; R(9, 0, 3, 3, "ffd24a")
@item(25, 28)
def balloons(im, d, R):
    for x, y, k, l in ((0, 4, "e8404a", "ffb0b8"), (9, 0, "ffc42e", "fff0a8"), (15, 6, "3fa0e0", "b8e0fa")): d.line((x + 4, y + 10, 12, 27), fill=c("8c645a")); ball(d, x, y, x + 9, y + 11, k); R(x + 2, y + 2, 2, 3, l)
@item(19, 19)
def clock12(im, d, R): ball(d, 0, 0, 18, 18, "e0a93c"); ball(d, 2, 2, 16, 16, "fffaf0"); R(9, 4, 1, 6, LINE); R(10, 5, 1, 4, "d62a3e"); [R(x, y, 1, 1, LINE) for x, y in ((9, 3), (15, 9), (9, 15), (3, 9))]
@item(15, 17)
def popper(im, d, R): d.polygon([(0, 16), (5, 6), (10, 11)], fill=c("7a3fb0"), outline=LINE); [R(x, y, 2, 2, k) for x, y, k in ((8, 3, "ffd34a"), (12, 6, "e8404a"), (10, 0, "3fa0e0"), (5, 1, "8fe08a"), (13, 1, "ff9dbd"), (12, 11, "ffd34a"))]
@item(13, 24)
def tulip(im, d, R): R(6, 8, 1, 16, "3d8048"); R(2, 15, 4, 3, "5fa05a"); R(7, 18, 4, 3, "5fa05a"); R(3, 1, 7, 8, LINE); R(4, 2, 5, 6, "ff7f9f"); R(4, 2, 1, 1, LINE); R(6, 1, 1, 2, LINE); R(4, 3, 2, 3, "ffc4d2")
@item(15, 25)
def sunny(im, d, R): room.sunflower(im, d, lambda x, y, w, h, k: R(x, y, w, h, k), 7, 7, 14)
@item(17, 15)
def mushroom(im, d, R): R(5, 7, 7, 8, LINE); R(6, 7, 5, 7, "fff3dc"); d.pieslice((0, 0, 16, 15), 180, 360, fill=c("d62a3e"), outline=LINE); [R(x, y, 2, 2, "ffffff") for x, y in ((4, 4), (8, 2), (12, 5))]
@item(24, 11)
def leafpile(im, d, R): d.pieslice((0, 0, 23, 20), 180, 360, fill=c("b8642c"), outline=LINE); [stamp(im, x, y, LEAF, {"#": c(k)}) for x, y, k in ((4, 5, "e8842c"), (9, 2, "f0b83c"), (14, 4, "c9402c"), (18, 7, "e8842c"), (11, 7, "c9402c"), (6, 8, "f0b83c"), (15, 8, "f0b83c"))]
@item(24, 19)
def sandcastle(im, d, R):
    for x, y, w, h in ((1, 8, 7, 11), (16, 8, 7, 11), (7, 5, 10, 14)): R(x - 1, y - 1, w + 2, h + 1, LINE); R(x, y, w, h, "ecca86"); [R(x + i, y - 2, 2, 2, "ecca86") for i in range(0, w, 3)]
    R(10, 13, 4, 6, "8a6a34"); R(11, 0, 1, 5, LINE); R(12, 0, 4, 3, "e8404a")
@item(13, 13)
def beachball(im, d, R): ball(d, 0, 0, 12, 12, "fff6ea"); [d.pieslice((1, 1, 11, 11), a, a + 60, fill=c(k)) for a, k in ((200, "ff6b5a"), (320, "4fb8c8"), (80, "ffd34a"))]
@item(17, 21)
def heartsign(im, d, R): R(8, 12, 2, 9, WOODY); [R(x * 2 + i - 1 + 1, y * 2 + j, 3, 3, LINE) for y, r in enumerate(HEART) for x, ch in enumerate(r) if ch == "#" for i in (0, 1) for j in (0, 1)]; [R(x * 2 + 2, y * 2 + 1, 2, 2, "e8404a") for y, r in enumerate(HEART) for x, ch in enumerate(r) if ch == "#"]; R(4, 3, 2, 2, "ffc4d2")
@item(13, 20)
def rose(im, d, R): R(6, 8, 1, 12, "3d8048"); R(2, 12, 4, 2, "5fa05a"); R(7, 15, 4, 2, "5fa05a"); ball(d, 2, 0, 10, 8, "d62a3e"); R(5, 3, 3, 3, "8e1426"); R(4, 2, 2, 1, "ff9dad")

# ================= inside the cottage =================

def put(im, name, x, bottom, big=1):
    s = ITEMS[name]; s = s.resize((s.width * big, s.height * big), 0) if big > 1 else s
    im.alpha_composite(s, (max(0, min(room.W - s.width, x - s.width // 2)), bottom - s.height + 1))
B = ("##", "##")
def bits(shape, *cols): return [(shape, {"#": c(k), "o": c("ffd34a")}) for k in cols]
def garland(stem, light, things, every=6, thick=1): return lambda im, R: swags(im, R, c(stem), c(light), things, every, thick)
GOLDBELL = (".#.", "###", "###")
TORAN = garland("3d8048", "7cc47e", bits(("##", "##", "##"), "ff8a1e", "ffc42e"), 3)      # marigolds and mango leaves
FLAGS = (("#####", "#####", ".###.", "..#.."))
ROOMS = {       # garland, left of the mantel (tall), on it (small), the corner, on the floor
    "newyear": (garland("e0a93c", "fbd876", bits(("#.#", ".#.", "#.#"), "fbd876", "c9ccd6", "ffffff"), 5), "clock12", ["popper"], ("balloons", 1), ["gift"]),
    "lohri": (TORAN, "kite", [], ("kite2", 1), ["sweets", "peanuts"]),
    "shivaratri": (garland("3d8048", "7cc47e", bits((".#.", "###", ".#."), "fffaf0", "c79af0"), 5), "kalash", ["diya"], ("bilva", 1), ["damaru", "diya"]),
    "holi": (garland("fff6ea", "ffffff", bits(FLAGS, "e8317c", "ffc42e", "35a852", "3fa0e0", "7a3fb0"), 6), "kalash", ["gulal"], ("splash", 1), ["gulal", "pichkari"]),
    "stpatrick": (garland("2f8a48", "8fdc90", bits((".##.", "####", ".##."), "3fa84e", "ffc42e"), 6), "leprechaun", ["shamrock"], ("gold", 1), ["shamrock", "leprechaun"]),
    "easter": (garland("8fcb74", "c8e8a8", bits((".##.", "####", "####", ".##."), "ff9dbd", "8fc8f5", "ffe27a", "c79af0"), 7), "bunny", [], ("basket", 1), ["eggs"]),
    "july4": (garland("ffffff", "d8dde6", bits(FLAGS, "d62a3e", "ffffff", "3f66c4"), 6), "usflag", [], ("rocket", 1), ["melon", "popsicle"]),
    "rakhi": (TORAN, "kalash", ["diya"], ("marigolds", 1), ["rakhi", "sweets"]),
    "janmashtami": (garland("2b62c9", "8fb4f5", bits((".#.", "#o#", ".#."), "2fa870", "ffc42e"), 5), "matki", [], ("matki", 1), ["flute", "diya"]),
    "ganesh": (TORAN, "marigolds", ["diya"], ("kalash", 1), ["modak", "diya"]),
    "dussehra": (garland("e8317c", "ffd34a", bits(FLAGS, "e8317c", "ffc42e", "2fa8a0"), 6), "kalash", ["diya"], ("dandiya", 1), ["rangoli", "diya"]),
    "karva": (garland("c81e32", "fbd876", bits(GOLDBELL, "fbd876", "e8404a"), 6), "sieve", [], ("sieve", 1), ["karva", "diya"]),
    "diwali": (TORAN, "kandil", ["diya"], ("kalash", 1), ["rangoli", "sweets"]),
    "thanksgiving": (garland("8a5232", "a96a42", room.leaves(), 4), "gourd", ["pie"], ("turkey", 1), ["cornucopia"]),
}
def inside(name):
    if name in ("winter", "valentine", "spring", "summer", "autumn", "halloween"): return getattr(room, name)()
    if name == "christmas": return room.xmas()
    im, d, R = sheet(); string, tall, small, (corner, big), floor = ROOMS[name]
    string(im, R); put(im, tall, 174, 49)
    for i, n in enumerate(small): put(im, n, 194 + i * 14, 49) if ITEMS[n].height <= 11 else put(im, n, 235, 49)
    put(im, corner, 222, 140, big)
    x = 204 - (6 if big > 1 else 0)
    for n in floor: put(im, n, x - ITEMS[n].width // 2, 141); x -= ITEMS[n].width + 2
    if name == "diwali":        # a row of lights along the hearth and the window sill
        for x in (172, 184, 236): put(im, "diya", x, 112)
        for x in (24, 43): put(im, "diya", x, 60)
        for x in (71, 165): put(im, "kandil", x, 28)
    if name == "dussehra" or name == "ganesh":
        for x in (172, 236): put(im, "diya", x, 112)
    return im

# ================= how the island looks =================

GREEN = ["26542c", "8abe54", "6ca848", "56923e"]
SEASONS = {
    "winter": dict(grass=["2c5440", "94b884", "7aa274", "628c62"], bush=["8fb894", "64906e", "44705a"], flowers=["ffffff", "c8def5"], string=["dff0ff", "8fc8f5"], snow=0.45, hill="eef4ff", out=["snowman", "fir"]),
    "spring": dict(grass=["2f6a34", "a8dc6a", "84c456", "66a848"], bush=["ffc4d8", "f090b4", "c4648e"], flowers=["ff9dbd", "ffffff", "ffd65c", "c79af0"], string=["ff9dbd", "ffffff", "ffd65c", "c79af0"], fall="petal", fallColors=["ffc4d8", "ff9dbd", "ffffff"], hill="8fd468", out=["tulip", "mushroom"]),
    "summer": dict(grass=GREEN, bush=["7eb856", "569242", "3a7036"], flowers=["ffffff", "ffd65c", "ff8a5a", "ff9dbd"], string=["fff3b0", "ffd65c"], fall="firefly", fallColors=["fff08a"], hill="6cb84c", out=["sunny", "beachball", "sandcastle"]),
    "autumn": dict(grass=["543a20", "d6b054", "ba9242", "967438"], bush=["f0a03c", "d0702c", "9a4824"], flowers=["e8842c", "c9402c", "f0b83c"], string=["e8842c", "f0b83c", "c9402c"], fall="leaf", fallColors=["e8842c", "c9402c", "f0b83c", "a8542c"], hill="d09a44", out=["gourd", "leafpile", "mushroom"]),
}
LOOKS = {
    "christmas": dict(string=["ff5f6e", "ffd34a", "5fc8ff", "7cdc6a"], twinkle=True, hat="santa", snow=0, fall="", out=["gift", "cane", "fir"]),
    "newyear": dict(string=["fbd876", "ffffff", "8fc8f5"], twinkle=True, fall="firework", fallColors=["fbd876", "ff5fa2", "5fc8ff", "ffffff"], out=["balloons", "popper"]),
    "lohri": dict(string=["ff8a1e", "ffc42e"], twinkle=True, fall="spark", fallColors=["ffc24a", "ff8a2e"], out=["bonfire", "kite", "peanuts", "kite2"]),
    "valentine": dict(string=["ff5f7e", "ffb0c4", "ffffff"], twinkle=True, fall="heart", fallColors=["ff5f7e", "ff9dbd"], flowers=["ff5f7e", "ffb0c4"], out=["heartsign", "rose"]),
    "shivaratri": dict(string=["c79af0", "fffaf0"], twinkle=True, fall="petal", fallColors=["fffaf0", "c79af0"], out=["diya", "bilva", "damaru"]),
    "holi": dict(string=["e8317c", "ffc42e", "35a852", "3fa0e0", "7a3fb0"], fall="powder", fallColors=["e8317c", "ffc42e", "35a852", "3fa0e0", "7a3fb0"], flowers=["e8317c", "ffc42e", "3fa0e0", "7a3fb0"], out=["gulal", "splash", "pichkari", "splash"]),
    "stpatrick": dict(string=["3fa84e", "ffc42e", "8fdc90"], twinkle=True, fall="leaf", fallColors=["3fa84e", "8fdc90"], bush=["8fdc6a", "4fa848", "2f7a3a"], out=["shamrock", "gold", "rainbow", "shamrock"]),
    "easter": dict(string=["ff9dbd", "8fc8f5", "ffe27a", "c79af0"], out=["eggs", "bunny", "basket"]),
    "july4": dict(string=["ff4a5a", "ffffff", "4f7ae8"], twinkle=True, fall="firework", fallColors=["ff4a5a", "ffffff", "6f9aff"], out=["usflag", "rocket", "melon"]),
    "rakhi": dict(string=["ff8a1e", "ffc42e", "e8317c"], fall="petal", fallColors=["ff8a1e", "ffc42e"], out=["rakhi", "marigolds", "sweets"]),
    "janmashtami": dict(string=["2b8ae0", "ffc42e", "2fa870"], twinkle=True, fall="petal", fallColors=["8fb4f5", "ffc42e"], out=["matki", "flute", "diya"]),
    "ganesh": dict(string=["ff8a1e", "ffc42e", "e8404a"], twinkle=True, fall="petal", fallColors=["ff8a1e", "ffc42e", "e8404a"], out=["modak", "marigolds", "diya"]),
    "dussehra": dict(string=["e8317c", "ffc42e", "2fa8a0"], twinkle=True, fall="petal", fallColors=["ff8a1e", "ffc42e"], out=["dandiya", "rangoli", "kalash"]),
    "karva": dict(string=["e8404a", "fbd876"], twinkle=True, fall="petal", fallColors=["e8404a", "ffb0c4"], out=["karva", "sieve", "diya"]),
    "diwali": dict(string=["ffc42e", "ff8a1e", "ffe9a0"], twinkle=True, fall="firework", fallColors=["ffc42e", "ff8a1e", "ff5fa2", "8fe08a"], out=["diya", "rangoli", "kandil", "diya"]),
    "halloween": dict(string=["ff9a2e", "b06af0", "8fe08a"], twinkle=True, hat="witch", out=["jack", "ghost", "cauldron"]),
    "thanksgiving": dict(out=["turkey", "gourd", "cornucopia", "leafpile"]),
}
MONTHS = ["winter"] * 2 + ["spring"] * 3 + ["summer"] * 3 + ["autumn"] * 3 + ["winter"]

# ================= when =================

def easter(y):
    a, b, e = y % 19, y // 100, y % 100; f = (b + 8) // 25; g = (b - f + 1) // 3; h = (19 * a + b - b // 4 - g + 15) % 30
    i = (32 + 2 * (b % 4) + 2 * (e // 4) - h - e % 4) % 7; k = (a + 11 * h + 22 * i) // 451; n = h + i - 7 * k + 114
    return D.date(y, n // 31, n % 31 + 1)
def thanksgiving(y): d = D.date(y, 11, 1); return d + D.timedelta((3 - d.weekday()) % 7 + 21)
def fixed(m, day): return lambda y: D.date(y, m, day)
MOON = {y: festivals.year(y) for y in range(2026, 2061)}
def moon(k): return lambda y: MOON[y][k]
HOLIDAYS = [    # id, days before and after it stays up, what they say on the day, a parade?, when. If two meet, the nearest day wins, then the first here.
    ("newyear", 1, 0, "Happy New Year!", True, fixed(1, 1)), ("lohri", 1, 1, "Happy Lohri and Makar Sankranti!", True, fixed(1, 13)),
    ("shivaratri", 1, 0, "Happy Maha Shivaratri!", False, moon("shivaratri")), ("valentine", 8, 0, "Happy Valentine's Day!", True, fixed(2, 14)),
    ("holi", 3, 1, "Happy Holi!", True, moon("holi")), ("stpatrick", 3, 0, "Happy St. Patrick's Day!", True, fixed(3, 17)), ("easter", 7, 0, "Happy Easter!", True, easter),
    ("july4", 4, 0, "Happy Fourth of July!", True, fixed(7, 4)), ("rakhi", 3, 0, "Happy Raksha Bandhan!", True, moon("rakhi")), ("janmashtami", 2, 1, "Happy Janmashtami!", True, moon("janmashtami")),
    ("ganesh", 1, 9, "Happy Ganesh Chaturthi!", True, moon("ganesh")), ("dussehra", 9, 0, "Happy Dussehra!", True, moon("dussehra")), ("karva", 2, 0, "Happy Karva Chauth!", False, moon("karva")),
    ("diwali", 5, 2, "Happy Diwali!", True, moon("diwali")), ("halloween", 16, 0, "Happy Halloween!", True, fixed(10, 31)), ("thanksgiving", 8, 1, "Happy Thanksgiving!", False, thanksgiving),
    ("christmas", 24, 5, "Merry Christmas!", True, fixed(12, 25)),
]

WITCH = ("......kk..", ".....kvvk.", "....kvvk..", "...kvvvk..", "...kvvvvk.", "..koooook.", "..kvvvvvk.", "kvvvvvvvvk", ".kkkkkkkk.")      # also in WorldViews.cs

if __name__ == "__main__":
    hat = Image.new("RGBA", (10, 9)); stamp(hat, 0, 0, WITCH, {"k": LINE, "v": c("5e3a8c"), "o": c("f08a3c")}); hat.save(OUT / "hat_witch.png")
    looks = {}
    for n, l in {**SEASONS, **LOOKS}.items():
        out = [ITEMS[i] for i in l["out"]]; strip = Image.new("RGBA", (30 * len(out), 30))
        for i, s in enumerate(out): strip.alpha_composite(s, (i * 30 + (30 - s.width) // 2, 30 - s.height))
        strip.save(OUT / f"out_{n}.png"); inside(n).save(OUT / f"cottage_{n}.png")
        looks[n] = {k: v for k, v in l.items() if k != "out"}
    days = [dict(id=i, before=b, after=a, say=s, party=p, days=[when(y).isoformat() for y in range(2026, 2061)]) for i, b, a, s, p, when in HOLIDAYS]
    text = json.dumps({"_": "Made by tools/seasons.py", "months": MONTHS, "holidays": days, "looks": looks}, separators=(",", ":")).replace('{"id"', '\n{"id"').replace('"looks":', '\n"looks":')
    (OUT.parent / "seasons.json").write_text(text + "\n")
