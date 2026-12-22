"""Game sprites for Mancade (quacky, olly, banana, coconut, papa, mama) plus review previews.
Pure standard library. From the repo root: python3 -I tools/mancade_game_art.py
Each sprite is authored at 1 art px = 2 logical units (the games stretch it to the sizes in asset-manifest.md)."""
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mancade_art import Img, png, C, T, LINE
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
ART = os.path.join(ROOT, 'src', 'App', 'Art', 'mancade')
PREV = os.path.join(ROOT, 'docs', 'mancade', 'design', 'previews')

def ell(im, cx, cy, rx, ry, c):
    for y in range(im.h):
        for x in range(im.w):
            if ((x + .5 - cx) / rx) ** 2 + ((y + .5 - cy) / ry) ** 2 <= 1: im.px(x, y, c)
def outline(im, c=LINE):
    f = [[im.p[y][x][3] > 0 for x in range(im.w)] for y in range(im.h)]
    for y in range(im.h):
        for x in range(im.w):
            if not f[y][x] and any(0 <= x+a < im.w and 0 <= y+b < im.h and f[y+b][x+a] for a, b in [(1,0),(-1,0),(0,1),(0,-1)]): im.px(x, y, c)
def line(im, pts, c):
    for x, y in pts: im.px(x, y, c)

# ---- palette: sampled from the existing Quacky / Olly / Mama / Papa / banana art ----
GRN=C('#1f8a50'); GRNL=C('#46b878'); WHT=C('#f4f2ea'); GRY=C('#b8b8b0'); GRYD=C('#8c8c86'); CHEST=C('#8a4a2a'); TAILD=C('#4a3a38')
BILL=C('#f0b820'); BILLD=C('#c98a10'); BLK=C('#2a1a1e')
ORG=C('#c8601c'); ORGD=C('#a04a14'); ORGH=C('#e07a30'); TAN=C('#e8b27c'); FOOT=C('#6a3a1c')
BAN=C('#f6d24a'); BANL=C('#fff0a0'); BAND=C('#d8a820'); BANT=C('#6a4a20')
COC=C('#7a4a2e'); COCL=C('#a06a44'); COCD=C('#4e2e1c')
SKIN=C('#d9a070'); SKIND=C('#b8805a'); HAIRP=C('#2a2024'); SHIRT=C('#b8935a'); SHIRTD=C('#8f6f3c'); SHIRTL=C('#d2b078')
HAIRM=C('#6a3c26'); HAIRML=C('#8e5a3a'); PINK=C('#d8708a'); PINKD=C('#b04a6a'); PINKL=C('#f0a0b4'); GOLD=C('#e0a93c'); RED=C('#d8384c')
WOODP=C('#d9b878'); WOODD=C('#a07a40'); FRAME=C('#3a2a30')

def quacky():  # 24x20, faces right, wing up (mid-flap)
    im = Img(24, 20)
    ell(im, 10, 13, 8, 4.5, GRY); ell(im, 16, 13, 4.5, 4, CHEST); ell(im, 8, 15, 6, 2.5, GRYD)
    line(im, [(1,11),(2,10),(2,11),(3,11),(2,12),(3,12)], TAILD)                       # tail
    ell(im, 8, 7, 4.5, 4.5, GRYD); ell(im, 7, 6, 2.5, 2.5, GRY)                         # raised wing
    for x, y in [(4,9),(5,10),(6,10),(10,10),(11,9)]: im.px(x, y, WHT)
    ell(im, 17, 6, 4, 4, GRN); im.px(16, 4, GRNL); im.px(17, 3, GRNL)                   # head
    for x in range(15, 20): im.px(x, 10, WHT)                                           # neck ring
    for x in range(20, 24):                                                             # bill
        im.px(x, 6, BILL); im.px(x, 7, BILL if x < 23 else BILLD); im.px(x, 8, BILLD) if x < 22 else None
    im.px(19, 5, WHT); im.px(20, 5, BLK) if False else im.px(19, 5, BLK); im.px(18, 4, WHT)
    outline(im); return im

def olly():  # 28x32, arms up to catch, sits on his own feet
    im = Img(28, 32)
    ell(im, 4.5, 10, 3, 8, ORG); ell(im, 23.5, 10, 3, 8, ORG)                           # raised arms
    for x, y in [(3,3),(4,3),(23,3),(24,3)]: im.px(x, y, TAN)                          # hands
    ell(im, 14, 22, 10.5, 9, ORG); ell(im, 14, 24, 6.5, 6, TAN)                         # body, belly
    ell(im, 8, 30, 4, 2, FOOT); ell(im, 20, 30, 4, 2, FOOT)                             # feet
    ell(im, 14, 11, 8, 7.5, ORG)                                                        # head
    for x in range(8, 21, 3): im.px(x, 3, ORGD); im.px(x, 2, ORGH)                      # hair tufts
    ell(im, 14, 13, 5.8, 4.8, TAN)                                                      # face
    for ex in (11, 17): im.px(ex, 11, BLK); im.px(ex, 12, BLK); im.px(ex+1 if ex==11 else ex-1, 11, WHT) if False else None
    im.px(11, 11, BLK); im.px(17, 11, BLK); im.px(11, 12, BLK); im.px(17, 12, BLK)
    line(im, [(12,15),(13,16),(14,16),(15,16),(16,15)], ORGD)                          # smile
    line(im, [(13,13),(15,13)], ORGD)
    for y in range(4, 16): im.px(7, y, ORGH) if y % 3 == 0 else None
    outline(im); return im

def banana():  # 16x16: fat crescent, stem top-right; bright yellow so it never reads as a coconut
    im = Img(16, 16)
    ell(im, 8, 9, 7.5, 7, BAN)
    ell(im, 11, 6, 6.2, 5.6, T)                      # carve the inside of the curve
    for y in range(16):
        for x in range(16):
            if im.p[y][x][3] and ((x-7.5)**2 + (y-9)**2) > 40: im.px(x, y, BAND)     # shaded outer edge
    for x, y in [(3,8),(3,9),(4,11),(5,12)]: im.px(x, y, BANL) if im.p[y][x][3] else None
    for x, y in [(4,0),(5,0),(5,1),(4,1)]: im.px(x, y, BANT)                          # stem on the upper tip
    outline(im); return im

def coconut():  # 18x18: round, dark brown, three "eyes" arranged as a triangle
    im = Img(18, 18)
    ell(im, 9, 9, 8, 8, COC); ell(im, 6.5, 6.5, 3.5, 3, COCL)
    for x, y in [(6,5),(7,4),(5,6)]: im.px(x, y, COCL)
    for y in range(18):
        for x in range(18):
            if im.p[y][x][3] and ((x-9)**2 + (y-9)**2) > 50: im.px(x, y, COCD)
    for x, y in [(7,10),(11,10),(9,13)]: im.px(x, y, BLK); im.px(x+1, y, BLK) if False else None
    for x, y in [(4,12),(13,13),(6,15),(12,6),(14,9)]: im.px(x, y, COCD)                # husk fibres
    outline(im); return im

def glasses(im, y, x0=11, x1=23):
    for x in (x0, x1):
        for dx in range(4): im.px(x+dx, y, FRAME); im.px(x+dx, y+3, FRAME)
        im.px(x, y+1, FRAME); im.px(x, y+2, FRAME); im.px(x+3, y+1, FRAME); im.px(x+3, y+2, FRAME)
        for dx in (1, 2): im.px(x+dx, y+1, WHT); im.px(x+dx, y+2, WHT)
        im.px(x+2, y+2, BLK) if False else im.px(x+1, y+2, BLK) if False else None
    for x in range(x0+4, x1): im.px(x, y+1, FRAME)

def papa():  # 40x50 bust: short dark hair, full beard, glasses, tan shirt, cheeky lopsided grin
    im = Img(40, 50)
    ell(im, 20, 44, 17, 10, SHIRT); im.rect(3, 44, 34, 6, SHIRT)                          # shoulders
    im.rect(17, 31, 7, 6, SKIN)                                                           # neck
    for x in range(15, 26): im.px(x, 35, SHIRTL)                                          # collar
    im.rect(17, 36, 1, 6, SHIRTD); im.rect(22, 36, 1, 6, SHIRTD)
    for x, y in [(8,44),(9,44),(30,44),(31,44)]: im.px(x, y, SHIRTD)
    ell(im, 20, 17, 9.5, 11, SKIN); ell(im, 10, 18, 1.8, 2.6, SKIN); ell(im, 30, 18, 1.8, 2.6, SKIN)   # head, ears
    ell(im, 20, 8, 10, 5.5, HAIRP); im.rect(10, 8, 2, 7, HAIRP); im.rect(28, 8, 2, 7, HAIRP)           # hair
    ell(im, 20, 26, 9.5, 6, HAIRP)                                                                      # beard
    for x in range(11, 29): im.px(x, 21, HAIRP) if x < 13 or x > 26 else None                         # sideburns
    glasses(im, 13, 11, 22)
    im.px(13, 15, BLK); im.px(14, 15, BLK); im.px(24, 15, BLK); im.px(25, 15, BLK)                     # eyes
    line(im, [(12,11),(13,11),(14,11)], HAIRP); line(im, [(23,10),(24,10),(25,10),(26,9)], HAIRP)    # one brow raised
    for x in range(16, 25): im.px(x, 25, WHT)                                                           # big grin
    for x in range(15, 26): im.px(x, 24, BLK)
    for x in range(16, 25): im.px(x, 26, BLK)
    im.px(26, 23, BLK); im.px(27, 22, BLK)                                                              # smirk lifts on one side
    im.px(20, 19, SKIND); im.px(21, 19, SKIND); im.px(20, 20, SKIND)                                    # nose
    outline(im); return im

def mama():  # 40x50 bust: long wavy hair, pink kurta, jhumka, bindi, heart badge, velna (rolling pin)
    im = Img(40, 50)
    ell(im, 19, 14, 17, 13, HAIRM); im.rect(2, 14, 7, 36, HAIRM); im.rect(30, 14, 7, 36, HAIRM)    # long hair frame
    for y in range(20, 50, 4): im.px(3, y, HAIRML); im.px(4, y+1, HAIRML); im.px(34, y, HAIRML); im.px(35, y+1, HAIRML)
    ell(im, 20, 46, 14, 9, PINK); im.rect(7, 46, 26, 4, PINK)                                        # kurta
    for x in range(14, 27): im.px(x, 38, GOLD)                                                       # gold neckline trim
    for y in range(38, 46): im.px(20, y, GOLD)
    for x, y in [(11,44),(30,44),(14,48),(26,48)]: im.px(x, y, PINKD)
    ell(im, 20, 22, 8.5, 10, SKIN)                                                                   # face
    ell(im, 20, 9, 10.5, 4.5, HAIRM); im.rect(9, 9, 3, 15, HAIRM); im.rect(28, 9, 3, 15, HAIRM)          # fringe and sides
    for x in range(13, 24): im.px(x, 12, HAIRML) if x % 3 == 0 else None
    glasses(im, 16, 12, 23)
    im.px(14, 18, BLK); im.px(15, 18, BLK); im.px(25, 18, BLK); im.px(26, 18, BLK)
    im.px(20, 13, RED)                                                                               # bindi
    for x in (13, 14, 26, 27): im.px(x, 23, PINKL)                                                   # blush
    line(im, [(17,26),(18,27),(19,27),(20,27),(21,27),(22,27),(23,26)], PINKD)                      # warm smile
    for y in (26, 27, 28): im.px(8, y, GOLD); im.px(32, y, GOLD)                                     # jhumka earrings
    im.px(8, 29, GOLD); im.px(32, 29, GOLD)
    for dy in range(18):                                                                             # velna (rolling pin), held upright
        im.px(34, 28 + dy, WOODP); im.px(35, 28 + dy, WOODD)
    im.rect(33, 26, 4, 2, WOODD); im.rect(33, 46, 4, 2, WOODD)
    for dx, dy in [(0,0),(2,0),(0,1),(1,1),(2,1),(3,1),(1,2),(2,2)]: pass
    outline(im)
    # floating heart badge so Mama is identifiable even in silhouette-blind situations; drawn after outline, sits above the hair
    for dx, dy in [(0,1),(1,0),(2,0),(3,1),(4,0),(5,0),(6,1),(0,2),(1,2),(2,2),(3,2),(4,2),(5,2),(6,2),(1,3),(2,3),(3,3),(4,3),(5,3),(2,4),(3,4),(4,4),(3,5)]:
        pass
    return im

SPRITES = {'quacky': quacky, 'olly': olly, 'banana': banana, 'coconut': coconut, 'papa': papa, 'mama': mama}

def scale(im, s):
    o = Img(im.w * s, im.h * s)
    for y in range(im.h):
        for x in range(im.w):
            if im.p[y][x][3]: o.rect(x*s, y*s, s, s, im.p[y][x])
    return o

def mock_scenes():
    """640x360 mock-ups of what the games draw with these sprites in place (placeholders replaced one-for-one)."""
    out = {}
    def blank(c):
        im = Img(640, 360); im.rect(0, 0, 640, 360, C(c)); return im
    def put(im, spr, x, y): im.blit(scale(spr, 2), int(x), int(y))
    f = blank('#78bee6'); f.rect(0, 324, 640, 36, C('#4696be'))
    for px, gc in [(300, 150), (540, 210)]:
        f.rect(px, 0, 60, gc - 55, C('#286e37')); f.rect(px, gc + 55, 60, 360 - gc - 55, C('#286e37'))
    put(f, quacky(), 160 - 18 - 6, 170 - 14 - 6); out['flappy'] = f
    b = blank('#d2aa5f'); b.rect(0, 336, 640, 24, C('#785a32'))
    put(b, olly(), 320 - 28, 310 - 56)
    for x, y, k in [(200, 90, banana), (400, 150, coconut), (470, 240, banana), (120, 200, coconut)]:
        r = 16 if k is banana else 18; put(b, k(), x - r, y - r)
    out['banana'] = b
    w = blank('#f5dcbe')
    for i, x in enumerate((70, 260, 450)):
        for y in range(70):
            for xx in range(120):
                if ((xx - 60) / 60.0) ** 2 + ((y - 35) / 35.0) ** 2 <= 1: w.px(x + xx, 210 + y, C('#46322a'))
        if i == 1:
            for t in range(3):
                for xx in range(x - 8, x + 128): w.px(xx, 100 + t, C('#c89628')); w.px(xx, 290 + t, C('#c89628'))
                for yy in range(100, 293): w.px(x - 8 + t, yy, C('#c89628')); w.px(x + 127 - t, yy, C('#c89628'))
    put(w, papa(), 70 + 20, 120); put(w, mama(), 260 + 20, 120); put(w, papa(), 450 + 20, 230 - 40)
    out['whack'] = w
    return out

if __name__ == '__main__':
    os.makedirs(PREV, exist_ok=True)
    for k, im in mock_scenes().items(): png(im, os.path.join(PREV, k + '-preview.png'))
    sheet = [SPRITES[k]() for k in ('quacky', 'olly', 'banana', 'coconut', 'papa', 'mama')]
    S = 6; W = sum(i.w * S + 12 for i in sheet); H = max(i.h * S for i in sheet) + 12
    pv = Img(W, H); pv.rect(0, 0, W, H, C('#f5dcbe')); x = 6
    for im in sheet: pv.blit(scale(im, S), x, 6); x += im.w * S + 12
    png(pv, os.path.join(PREV, 'sprites-6x.png'))
    os.makedirs(ART, exist_ok=True)
    for n, f in SPRITES.items():
        im = f(); png(im, os.path.join(ART, n + '.png')); print(n, im.w, im.h)
