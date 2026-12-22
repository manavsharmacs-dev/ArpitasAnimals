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
ORG=C('#b04c1a'); ORGD=C('#803010'); ORGH=C('#d66c2c'); TAN=C('#f0be8a'); TANS=C('#e2a670'); FOOT=C('#60341e'); OLLYL=C('#3b1a0a')
BAN=C('#f6d24a'); BANL=C('#fff0a0'); BAND=C('#d8a820'); BANT=C('#6a4a20')
COC=C('#7a4a2e'); COCL=C('#a06a44'); COCD=C('#4e2e1c')
SKIN=C('#d9955a'); SKIND=C('#b5743e'); HAIRP=C('#201615'); SHIRT=C('#c9a064'); SHIRTD=C('#9c7a46'); SHIRTL=C('#e0c088'); TEE=C('#302b31'); AMBER=C('#f0c878'); AMBF=C('#6a4020'); PL=C('#201615'); BEARD=C('#251a18')
HAIRM=C('#3a2018'); HAIRML=C('#8a5030'); HAIRMH=C('#a8683c'); PINK=C('#ad535c'); PINKD=C('#8a3c48'); PINKL=C('#e28288'); PINKM=C('#ca6b72'); LIP=C('#b8404a'); PINKT=C('#e87a8a'); GOLD=C('#e0a93c'); RED=C('#d8384c')
WOODP=C('#d9b878'); WOODD=C('#a07a40'); FRAME=C('#3a2a30')

def quacky(v='up'):  # 24x20, faces right. v: up (wing raised), down (wing lowered), hit (stunned)
    im = Img(24, 20)
    ell(im, 10, 13, 8, 4.5, GRY); ell(im, 16, 13, 4.5, 4, CHEST); ell(im, 8, 15, 6, 2.5, GRYD)
    line(im, [(1,11),(2,10),(2,11),(3,11),(2,12),(3,12)], TAILD)                       # tail
    if v == 'down':
        ell(im, 9, 15, 5.5, 3, GRYD); ell(im, 8, 14.5, 3, 1.6, GRY)                     # wing swept down
        for x, y in [(4,17),(5,18),(6,18)]: im.px(x, y, WHT)
    else:
        ell(im, 8, 7, 4.5, 4.5, GRYD); ell(im, 7, 6, 2.5, 2.5, GRY)                     # raised wing
        for x, y in [(4,9),(5,10),(6,10),(10,10),(11,9)]: im.px(x, y, WHT)
    ell(im, 17, 6, 4, 4, GRN); im.px(16, 4, GRNL); im.px(17, 3, GRNL)                   # head
    for x in range(15, 20): im.px(x, 10, WHT)                                           # neck ring
    for x in range(20, 24):                                                             # bill
        im.px(x, 6, BILL); im.px(x, 7, BILL if x < 23 else BILLD); im.px(x, 8, BILLD) if x < 22 else None
    if v == 'hit':
        for x, y in [(18,4),(20,4),(19,5),(18,6),(20,6)]: im.px(x, y, BLK)                # X eyes
        for x in range(20, 24): im.px(x, 9, BILLD)                                        # beak open
        for x, y in [(2,3),(5,1),(21,16),(13,0),(0,8)]: im.px(x, y, WHT); im.px(x+1, y, GRY)  # loose feathers
    else:
        im.px(19, 5, BLK); im.px(18, 4, WHT)
    outline(im); return im

def olly(v='idle'):  # 28x32, arms up to catch. v: idle, catch (happy), hurt (bonked). Shaggy red-brown fur like the original.
    im = Img(28, 32)
    ell(im, 4.5, 10, 3, 8, ORG); ell(im, 23.5, 10, 3, 8, ORG)                           # raised arms
    for x, y in [(3,3),(4,3),(23,3),(24,3)]: im.px(x, y, TANS)                          # hands
    ell(im, 14, 22, 10.5, 9, ORG); ell(im, 14, 24, 6.5, 6, TANS)                         # body, belly
    for x, y in [(7,18),(8,22),(6,25),(20,19),(21,23),(19,27),(10,29),(17,29),(3,8),(24,12)]: im.px(x, y, ORGD)   # fur shading
    ell(im, 8, 30, 4, 2, FOOT); ell(im, 20, 30, 4, 2, FOOT)                             # feet
    ell(im, 14, 11, 8, 7.5, ORG)                                                        # head
    for x in range(7, 22, 2): im.px(x, 3, ORGH); im.px(x, 2, ORGD) if x % 4 == 1 else None   # shaggy crown
    for x, y in [(6,6),(7,5),(21,5),(22,6),(5,11),(23,11)]: im.px(x, y, ORGH)           # fur tufts at the sides
    ell(im, 14, 13, 5.8, 4.8, TAN)                                                      # face disc
    for x, y in [(9,10),(10,9),(11,9),(17,9),(18,9),(19,10)]: im.px(x, y, ORGD)         # brow ridge
    for ex in (11, 17): im.px(ex, 11, BLK); im.px(ex, 12, BLK); im.px(ex+1, 11, WHT) if ex == 17 else im.px(ex-1, 11, WHT)
    line(im, [(12,15),(13,16),(14,16),(15,16),(16,15)], ORGD); line(im, [(13,13),(15,13)], ORGD)
    if v == 'catch':
        for x, y in [(10,10),(11,11),(12,10),(16,10),(17,11),(18,10)]: im.px(x, y, BLK)
        for x in range(12, 17): im.px(x, 15, TAN)
        ell(im, 14, 16, 2.6, 1.8, ORGD); im.px(14, 17, PINKT)
        for x, y in [(2,1),(25,1),(1,4),(26,4)]: im.px(x, y, BAN)
    elif v == 'hurt':
        for x, y in [(10,10),(12,10),(11,11),(10,12),(12,12),(16,10),(18,10),(17,11),(16,12),(18,12)]: im.px(x, y, BLK)
        for x in range(12, 17): im.px(x, 16, TAN)
        line(im, [(12,16),(13,15),(14,16),(15,15),(16,16)], ORGD)
        for x, y in [(6,0),(14,0),(21,0),(10,1),(18,1)]: im.px(x, y, BAN)
    outline(im, OLLYL); return im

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

def papa(v='idle'):  # 40x50 bust: styled short hair, trimmed beard, amber glasses, tan jacket over a dark tee, cheeky smirk
    im = Img(40, 50)
    ell(im, 20, 44, 17, 10, SHIRT); im.rect(3, 44, 34, 6, SHIRT)                          # jacket shoulders
    im.rect(15, 33, 10, 17, TEE)                                                           # dark tee under the open jacket
    for y in range(33, 50):                                                                # jacket fronts open in a V
        o = max(0, (y - 33) // 5)
        im.rect(12 + 0, y, 3 - 0, 1, SHIRT); im.rect(25, y, 3, 1, SHIRT)
    for x, y in [(13,34),(14,35),(15,36),(25,34),(26,35),(24,36)]: im.px(x, y, SHIRTL)    # collar flaps
    for x in range(9, 15): im.px(x, 43, SHIRTD)                                            # pocket flaps
    for x in range(26, 32): im.px(x, 43, SHIRTD)
    im.rect(17, 30, 6, 4, SKIN)                                                            # neck
    ell(im, 20, 17, 8.8, 10.2, SKIN); ell(im, 10.5, 18, 1.6, 2.4, SKIN); ell(im, 29.5, 18, 1.6, 2.4, SKIN)  # head, ears
    for y in range(20, 30):                                                                # trimmed beard hugging the jaw
        for x in range(10, 31):
            inner = ((x + .5 - 20) / 6.4) ** 2 + ((y + .5 - 19) / 8.2) ** 2 <= 1
            outer = ((x + .5 - 20) / 9.4) ** 2 + ((y + .5 - 19) / 11) ** 2 <= 1
            if outer and not inner: im.px(x, y, BEARD)
    for x in range(15, 26): im.px(x, 22, BEARD)                                            # moustache
    ell(im, 20, 8, 9.2, 4.6, HAIRP); im.rect(11, 8, 2, 4, HAIRP); im.rect(27, 8, 2, 4, HAIRP)   # short sides
    for x, y in [(19,3),(20,3),(21,3),(22,3),(23,4),(18,4)]: im.px(x, y, HAIRP)           # quiff
    for fx in (12, 23):                                                                    # amber round glasses
        for dx in range(5): im.px(fx+dx, 12, AMBF); im.px(fx+dx, 16, AMBF)
        for dy in range(5): im.px(fx, 12+dy, AMBF); im.px(fx+4, 12+dy, AMBF)
        for dx in range(1, 4):
            for dy in range(1, 4): im.px(fx+dx, 12+dy, AMBER)
        im.px(fx+1, 13, WHT)
    for x in range(17, 23): im.px(x, 13, AMBF)
    im.px(14, 14, BLK); im.px(14, 15, BLK); im.px(25, 14, BLK); im.px(25, 15, BLK)          # eyes behind the lenses
    line(im, [(12,10),(13,10),(14,10)], HAIRP); line(im, [(24,9),(25,9),(26,9),(27,8)], HAIRP)   # one brow raised
    for x in range(16, 25): im.px(x, 24, WHT)                                              # grin
    for x in range(15, 26): im.px(x, 23, BLK) if x in (15, 25) else None
    for x in range(16, 25): im.px(x, 25, SKIND)
    im.px(26, 23, BLK); im.px(27, 22, BLK)                                                 # smirk lifts on one side
    im.px(20, 19, SKIND); im.px(21, 19, SKIND); im.px(20, 20, SKIND)                       # nose
    if v == 'bonked':
        for ex in (13, 24):
            for x, y in [(ex,14),(ex+1,14),(ex+2,15),(ex+1,16),(ex,16),(ex,15)]: im.px(x, y, BLK)
        for x in range(16, 25): im.px(x, 24, BLK); im.px(x, 25, C('#b83a4a')) if 17 <= x <= 23 else None
        for x, y in [(8,2),(20,0),(32,2),(14,1),(26,1)]: im.px(x, y, BAN); im.px(x, y+1, BAN)
    outline(im, PL); return im

def mama(v='idle'):  # 40x50 bust: long wavy hair with highlights, side part, big jhumkas, red lips, rose kurta with gold embroidery, velna
    import math
    im = Img(40, 50)
    ell(im, 20, 46, 14, 9, PINK); im.rect(7, 46, 26, 4, PINK)                                         # kurta
    for x in range(13, 28): im.px(x, 38, GOLD)
    for y in range(38, 47): im.px(20, y, GOLD)
    for x, y in [(10,44),(12,47),(28,44),(30,47),(15,42),(25,42),(17,45),(23,45),(14,48),(26,48)]: im.px(x, y, GOLD)   # embroidery dots
    for x, y in [(9,42),(31,42),(13,45),(27,45)]: im.px(x, y, PINKL)                              # kurta highlights
    for y in range(8, 50):                                                                         # long wavy hair: wide on the left, over the shoulder on the right
        wl = 2 + int(round(1.6 * math.sin(y / 2.6)))
        wr = 36 - int(round(1.6 * math.sin(y / 2.6 + 1)))
        t = max(0.0, min(1.0, (y - 14) / 34.0))                                                 # dark roots fading to caramel ends, smooth
        col = tuple(int(HAIRM[k] + (HAIRMH[k] - HAIRM[k]) * t * 0.85) for k in range(3)) + (255,)
        for x in range(wl, 13): im.px(x, y, col)
        for x in range(27, min(wr, 33) + 1): im.px(x, y, col) if y < 30 else None
    ell(im, 20, 10, 10.5, 7, HAIRM)
    for y in range(12, 50, 3):                                                                     # wave highlights
        wl = 2 + int(round(1.6 * math.sin(y / 2.6)))
        im.px(wl + 2, y, HAIRMH); im.px(wl + 3, y + 1, HAIRMH); im.px(wl + 1, y + 1, HAIRMH); im.px(wl + 4, y + 2, HAIRML)
    for y in range(12, 30, 3): im.px(31, y, HAIRMH); im.px(32, y + 1, HAIRML)
    ell(im, 20, 22, 8.2, 9.6, SKIN)                                                                # face
    ell(im, 17, 8, 7, 4.5, HAIRM); ell(im, 25, 9.5, 7, 5, HAIRM)                                    # side-parted fringe sweeping right
    for x in range(14, 27): im.px(x, 6, HAIRML) if x % 3 == 0 else None
    for fx in (12, 22):                                                                            # gold-brown glasses
        for dx in range(6): im.px(fx+dx, 16, AMBF); im.px(fx+dx, 20, AMBF)
        for dy in range(5): im.px(fx, 16+dy, AMBF); im.px(fx+5, 16+dy, AMBF)
        for dx in range(1, 5):
            for dy in range(1, 4): im.px(fx+dx, 16+dy, C('#f4dcc0'))
    for x in range(18, 22): im.px(x, 17, AMBF)
    im.px(14, 18, BLK); im.px(15, 18, BLK); im.px(25, 18, BLK); im.px(26, 18, BLK)
    im.px(20, 13, RED)                                                                             # bindi
    for x in (13, 14, 26, 27): im.px(x, 23, PINKL)                                                 # blush
    line(im, [(17,26),(18,27),(19,27),(20,27),(21,27),(22,27),(23,26)], LIP)                       # warm smile, red lips
    for x in range(18, 23): im.px(x, 28, LIP) if x in (19, 20, 21) else None
    for ex in (10, 30):                                                                            # large gold jhumkas
        im.px(ex, 24, GOLD); im.rect(ex - 1, 25, 3, 2, GOLD); im.rect(ex - 1, 27, 3, 2, GOLD); im.px(ex, 29, GOLD)
        im.px(ex, 26, C('#f4d070'))
    if v == 'bonked':
        for x, y in [(14,18),(15,18),(13,17),(14,17),(25,18),(26,18),(27,17),(26,17)]: im.px(x, y, BLK)
        for x, y in [(12,15),(13,14),(14,14),(15,13),(24,13),(25,14),(26,14),(27,15)]: im.px(x, y, BLK)   # angry brows
        line(im, [(17,28),(18,27),(19,27),(20,27),(21,27),(22,27),(23,28)], LIP)                        # frown
        for x in (13, 14, 26, 27): im.px(x, 23, RED)
    for dy in range(18): im.px(34, 28 + dy, WOODP); im.px(35, 28 + dy, WOODD)                      # velna, held upright (game prop)
    im.rect(33, 26, 4, 2, WOODD); im.rect(33, 46, 4, 2, WOODD)
    outline(im, PL); return im

REEDD=C('#1f5a35'); REED=C('#2f7a45'); REEDL=C('#5ab06a'); REEDLIP=C('#3a9a52')
def reed_body():  # 30x8, tiles vertically (period 8): three stalks with a leaf node
    im = Img(30, 8); im.rect(0, 0, 30, 8, REED)
    for x in (0, 29): im.rect(x, 0, 1, 8, LINE)
    for x in (1, 10, 19): im.rect(x, 0, 1, 8, REEDL)             # highlight stripe per stalk
    for x in (9, 18, 28): im.rect(x, 0, 1, 8, REEDD)             # shade stripe per stalk
    for x, y in [(4,3),(5,3),(13,6),(14,6),(23,1),(24,1)]: im.px(x, y, REEDD)   # leaf nodes
    return im
def reed_cap(top):  # 32x10 (64 logical, 2 px overhang each side); wide lip faces the gap
    im = Img(32, 10)
    body = Img(32, 10); body.rect(1, 0, 30, 10, REED)
    lip_y = 6 if top else 0
    for y in range(lip_y, lip_y + 4):
        for x in range(0, 32): body.px(x, y, REEDLIP)
    for x in range(32): body.px(x, lip_y + (3 if top else 0), REEDD if top else REEDL)
    for x in (4, 13, 22): body.rect(x, (0 if top else 4), 1, 6, REEDL)
    for x in (12, 21, 30): body.rect(x, (0 if top else 4), 1, 6, REEDD)
    im.blit(body, 0, 0); outline(im); return im
def hole_back():  # 60x35 = the 120x70 ellipse the game draws; dark, soft rim
    im = Img(60, 35); ell(im, 30, 17.5, 30, 17.5, C('#78583c')); ell(im, 30, 17.5, 28, 15.5, C('#46322a')); ell(im, 30, 19, 22, 11, C('#2a1d18'))
    for x in range(8, 24): im.px(x, 3, C('#9a7850'))
    return im
def hole_front():  # 60x18 front lip, drawn after the sprite to hide the cut edge (the lower half of the hole)
    im = Img(60, 18)
    for y in range(18):
        for x in range(60):
            e = ((x + .5 - 30) / 30.0) ** 2 + ((y + .5 - 0) / 17.5) ** 2
            if e <= 1: im.px(x, y, C('#78583c'))
            if e <= .78: im.px(x, y, T)
    for x in range(10, 50): im.px(x, 16, C('#9a7850')) if False else None
    return im

COW=C('#e6e1d9'); COWD=C('#c9c3bb'); COWB=C('#2a2224'); COWP=C('#ecaab2'); COWPL=C('#f6c4ca'); HORN=C('#d8c090'); WING=C('#fcfbf7')
def arpa(v='up'):  # 24x20, faces right: Arpa the cow, long low Holstein body, slim legs, floppy ear, little wings. v: up, down, hit
    im = Img(24, 20); OL = C('#1c1a1c')
    ell(im, 11.5, 10, 9.5, 4, COW)
    for x in range(5, 19): im.px(x, 13, COWD)                                        # long body, thin shade along the belly
    ell(im, 8, 8, 3, 2.2, COWB); ell(im, 14, 11, 2.8, 1.8, COWB); ell(im, 4.5, 11, 1.6, 1.5, COWB); ell(im, 12, 7.5, 2, 1.2, COWB)   # big patches
    for x, y in [(5,13),(8,14),(14,14),(17,13)]: im.rect(x, y, 1, 4, COWD); im.px(x, y + 4, COWB); im.px(x + 1, y + 4, COWB)       # slim legs, dark hooves
    line(im, [(2,8),(1,9),(1,10),(2,11),(2,12)], COWD); line(im, [(2,13),(1,13),(2,14),(1,14)], COWB)       # tail with black tuft
    ell(im, 19.5, 8, 3.6, 3.2, COW); ell(im, 18.5, 6.6, 1.8, 1.4, COWB)             # head with an eye patch
    ell(im, 22, 9.8, 2.2, 1.8, COWP); im.px(22, 9, COWB); im.px(22, 10, COWPL)       # pink muzzle, nostril
    line(im, [(18,4),(18,3)], HORN); line(im, [(21,4),(21,3)], HORN)                  # horns
    ell(im, 16.4, 7.8, 1.5, 1.0, COWP); im.px(15, 8, COWP); im.px(15, 9, COWPL)       # floppy ear
    if v == 'hit':
        for x, y in [(19,5),(21,5),(20,6),(19,7),(21,7)]: im.px(x, y, COWB)
        im.px(22, 11, COWP); im.px(22, 12, COWP); im.px(23, 12, COWPL)
        for x, y in [(2,3),(6,1),(21,16),(12,0),(0,8)]: im.px(x, y, WING); im.px(x + 1, y, COWD)
    else:
        im.px(20, 6, COWB); im.px(21, 6, COWB); im.px(20, 5, WING)
    if v == 'down':
        ell(im, 8.5, 12.5, 4.2, 2.0, WING)
        for x, y in [(4,14),(6,15),(8,15),(10,15)]: im.px(x, y, COWD)
    else:
        ell(im, 8, 4.5, 3.2, 3.6, WING); ell(im, 6.5, 5.5, 1.6, 2.4, WING)
        for x, y in [(6,7),(8,8),(10,7),(7,4),(9,4)]: im.px(x, y, COWD)
        for x, y in [(5,2),(10,3)]: im.px(x, y, T)
    outline(im, OL); return im

# ---------------- backgrounds and menu thumbnails (320x180 art px = 640x360 logical) ----------------
import random
def band(im, x0, y0, x1, y1, colors):
    n = len(colors); h = y1 - y0
    for i, c in enumerate(colors): im.rect(x0, y0 + h * i // n, x1 - x0, h * (i + 1) // n - h * i // n, c)
def cloud(im, cx, cy, sc=1.0):
    W = C('#f7fbff'); SH = C('#d3e6f2')
    for dx, dy, rx, ry in [(0, 0, 9, 4), (-7, 1, 6, 3), (7, 1, 7, 3), (-2, -3, 5, 4), (4, -2, 4, 3)]:
        ell(im, cx + dx * sc, cy + dy * sc, rx * sc, ry * sc, W)
    for x in range(int(cx - 12 * sc), int(cx + 13 * sc)):
        if im.p[int(cy + 3 * sc)][x][3] if 0 <= int(cy + 3 * sc) < im.h and 0 <= x < im.w else False: im.px(x, int(cy + 3 * sc), SH)
def bg_floppy():
    im = Img(320, 180)
    band(im, 0, 0, 320, 150, [C(h) for h in ('#62b0e0', '#6cb7e4', '#78bee6', '#86c6ea', '#96cfee', '#a8d9f1', '#b9e2f3', '#c8e9f5')])
    for cx, cy, sc in [(40, 24, 1.0), (140, 14, 0.8), (230, 34, 1.2), (290, 16, 0.7), (95, 52, 0.7)]: cloud(im, cx, cy, sc)
    for x in range(320):                                                                  # far hills
        h1 = 120 + int(5 * math.sin(x / 23.0) + 3 * math.sin(x / 9.0)); im.rect(x, h1, 1, 162 - h1, C('#9ccfa8'))
        h2 = 134 + int(4 * math.sin(x / 17.0 + 2) + 2 * math.sin(x / 6.0)); im.rect(x, h2, 1, 162 - h2, C('#78b894'))
    rnd = random.Random(7)
    for _ in range(60):                                                                   # distant reed tufts along the bank
        x = rnd.randrange(320); h = rnd.randrange(5, 11)
        im.rect(x, 156 - h, 1, h, C('#4f8f60')); im.px(x, 155 - h, C('#6a4a30')) if rnd.random() < .3 else None
    band(im, 0, 156, 320, 162, [C('#5aa0b0')])
    band(im, 0, 162, 320, 180, [C('#4696be'), C('#4696be'), C('#3f8cb4'), C('#3f8cb4'), C('#3a84ac'), C('#3a84ac')])
    for _ in range(70):                                                                   # ripples
        x = rnd.randrange(320); y = rnd.randrange(164, 180); L = rnd.randrange(3, 8)
        im.rect(x, y, L, 1, C('#6bb6d6'))
    return im
def bg_banana():
    im = Img(320, 180)
    band(im, 0, 0, 320, 159, [C(h) for h in ('#3f7a4c', '#4a8554', '#559160', '#609d68', '#6ca870', '#78b378', '#84bd80', '#90c688')])
    for x0, w in [(30, 9), (118, 7), (206, 10), (286, 8)]:                                # trunks
        im.rect(x0, 8, w, 151, C('#3a6a44')); im.rect(x0 + 1, 8, 2, 151, C('#4f8556')); im.rect(x0 + w - 2, 8, 2, 151, C('#2f5a3a'))
    for k in range(3):                                                                    # light shafts (few, so falling items stay easy to read)
        for y in range(0, 159):
            x = 50 + k * 100 + y // 3
            for dx in range(7):
                if 0 <= x + dx < 320 and (y + dx) % 2 == 0: im.px(x + dx, y, C('#a8d494'))
    for x in range(0, 320, 6):                                                            # canopy
        ell(im, x + 3, 5 + 3 * math.sin(x / 11.0), 8, 9, C('#2f6a40')); ell(im, x + 6, 2 + 2 * math.sin(x / 7.0), 6, 6, C('#3b7f4a'))
    for x in (14, 100, 190, 262, 308):                                                    # hanging vines
        for y in range(10, 40 + (x % 5) * 6): im.px(x + int(math.sin(y / 4.0)), y, C('#2f6a40'))
    rnd = random.Random(3)
    for _ in range(30):                                                                   # ferns near the floor
        x = rnd.randrange(320); y = rnd.randrange(146, 158)
        for d in range(-3, 4): im.px(x + d, y - abs(d) // 2, C('#3b7f4a'))
    im.rect(0, 159, 320, 21, C('#785a32')); im.rect(0, 159, 320, 3, C('#5a9a48'))  # ground top = OllyY + 8 = 318 logical
    for x in range(0, 320, 3): im.px(x, 162, C('#7bb35a'))
    for _ in range(40): im.px(rnd.randrange(320), rnd.randrange(164, 180), C('#60441f'))
    return im
def bg_whack():
    im = Img(320, 180)
    band(im, 0, 0, 320, 70, [C(h) for h in ('#cfe8f0', '#d9edf0', '#e4f2ee', '#eef5ea', '#f5f3e4')])
    cloud(im, 60, 20, 0.8); cloud(im, 220, 30, 0.7)
    for x in range(320):                                                                  # hedge
        top = 52 + int(2 * math.sin(x / 5.0)); im.rect(x, top, 1, 90 - top, C('#7fb078'))
        if x % 4 == 0: im.px(x, top + 1, C('#9ccb8c')); im.px(x + 2, top + 4, C('#6a9c66'))
    for x in range(6, 320, 24):                                                           # fence posts and rails
        im.rect(x, 58, 4, 34, C('#f0e2c0')); im.rect(x, 58, 1, 34, C('#fff6dc')); im.rect(x + 3, 58, 1, 34, C('#c8b488'))
    im.rect(0, 66, 320, 3, C('#f0e2c0')); im.rect(0, 80, 320, 3, C('#f0e2c0')); im.rect(0, 68, 320, 1, C('#c8b488')); im.rect(0, 82, 320, 1, C('#c8b488'))
    for i, y in enumerate(range(92, 180, 8)):                                             # mown lawn stripes
        im.rect(0, y, 320, 8, C('#8ccb78') if i % 2 == 0 else C('#7dbf6e'))
    rnd = random.Random(11)
    for _ in range(46):                                                                   # flowers
        x = rnd.randrange(320); y = rnd.randrange(94, 178)
        if 104 <= y <= 146 and any(60 <= x - o <= 100 for o in (35, 130, 225)): continue
        c = rnd.choice(['#fff6dc', '#f6d24a', '#f0a0b4', '#fff6dc']); im.px(x, y, C(c)); im.px(x + 1, y, C(c)); im.px(x, y + 1, C('#5a9a48'))
    return im
def thumb(kind):
    """80x30 card art (drawn 2x into the 160x60 area at the top of a menu card)."""
    t = Img(80, 30)
    if kind == 'floppy':
        src = bg_floppy(); ox, oy = 100, 110
    elif kind == 'banana':
        src = bg_banana(); ox, oy = 100, 120
    else:
        src = bg_whack(); ox, oy = 100, 100
    for y in range(30):
        for x in range(80): t.p[y][x] = src.p[oy + y][ox + x]
    if kind == 'floppy':
        for x, top in [(6, 14), (66, 8)]:
            t.rect(x, 0, 12, top, C('#2f7a45')); t.rect(x - 1, top - 3, 14, 3, C('#3a9a52')); t.rect(x, 0, 1, top, C('#5ab06a'))
            t.rect(x, top + 11, 12, 30, C('#2f7a45')); t.rect(x - 1, top + 11, 14, 3, C('#3a9a52'))
        t.blit(arpa('up'), 28, 5)
    elif kind == 'banana':
        t.blit(banana(), 8, 3); t.blit(coconut(), 56, 6); t.blit(banana(), 60, 1) if False else None
        t.blit(olly('catch'), 26, -2)
    else:
        for x in (4, 44): ell(t, x + 15, 29, 16, 5, C('#46322a'))
        pa, ma = papa('idle'), mama('idle')
        for spr, x in ((pa, 0), (ma, 40)):
            c = Img(40, 24)
            for y in range(24):
                for xx in range(40): c.p[y][xx] = spr.p[y + 3][xx]
            t.blit(c, x, 3)
        for x in (4, 44): ell(t, x + 15, 31, 16, 4, C('#46322a'))
    return t

SPRITES = {
    'quacky': lambda: quacky('up'), 'quacky-down': lambda: quacky('down'), 'quacky-hit': lambda: quacky('hit'),
    'arpa': lambda: arpa('up'), 'arpa-down': lambda: arpa('down'), 'arpa-hit': lambda: arpa('hit'),
    'reed-body': reed_body, 'reed-cap-top': lambda: reed_cap(True), 'reed-cap-bottom': lambda: reed_cap(False),
    'olly': lambda: olly('idle'), 'olly-catch': lambda: olly('catch'), 'olly-hurt': lambda: olly('hurt'),
    'banana': banana, 'coconut': coconut,
    'papa': lambda: papa('idle'), 'papa-bonked': lambda: papa('bonked'),
    'mama': lambda: mama('idle'), 'mama-bonked': lambda: mama('bonked'),
    'hole-back': hole_back, 'hole-front': hole_front,
    'floppy-bg': bg_floppy, 'banana-bg': bg_banana, 'whack-bg': bg_whack,
    'thumb-floppy-cow': lambda: thumb('floppy'), 'thumb-banana-drop': lambda: thumb('banana'), 'thumb-whack-a-papa': lambda: thumb('whack'),
}

def scale(im, s):
    o = Img(im.w * s, im.h * s)
    for y in range(im.h):
        for x in range(im.w):
            if im.p[y][x][3]: o.rect(x*s, y*s, s, s, im.p[y][x])
    return o

def mock_scenes():
    """640x360 (the real logical play area) mock-ups with the final sprites, placed exactly as the renderers place them.
    Scene names: flappy-up/down/hit (Floppy Cow), banana, whack-rise (clipped), whack-full, whack-bonked."""
    out = {}
    def blank(c):
        im = Img(640, 360); im.rect(0, 0, 640, 360, C(c)); return im
    def put(im, spr, x, y): im.blit(scale(spr, 2), int(x), int(y))
    def tile(im, spr, x, y0, y1):
        h = spr.h * 2
        for y in range(y0, y1, h):
            if y + h <= y1: put(im, spr, x, y)
            else:
                part = Img(spr.w, (y1 - y) // 2)
                for j in range(part.h):
                    for i in range(spr.w): part.p[j][i] = spr.p[j][i]
                if part.h: put(im, part, x, y)
    def flip(spr):
        o = Img(spr.w, spr.h)
        for y in range(spr.h): o.p[spr.h - 1 - y] = list(spr.p[y])
        return o
    def flappy(q, gaps):
        f = blank('#78bee6'); f.blit(scale(bg_floppy(), 2), 0, 0)
        for px, gc, gh in gaps:
            gt, gb = gc - gh // 2, gc + gh // 2
            tile(f, reed_body(), px, 0, gt - 20); put(f, reed_cap(True), px - 2, gt - 20)
            put(f, reed_cap(False), px - 2, gb); tile(f, reed_body(), px, gb + 20, 360)
        qx, qy = 160, 170
        put(f, q, qx - 18 - 6, qy - 14 - 6); return f
    out['flappy-up'] = flappy(arpa('up'), [(320, 170, 130), (540, 230, 120)])
    out['flappy-down'] = flappy(arpa('down'), [(320, 170, 130), (540, 230, 120)])
    out['flappy-hit'] = flappy(arpa('hit'), [(200, 170, 130), (420, 230, 120)])
    def banana_scene(o):
        b = blank('#d2aa5f'); b.blit(scale(bg_banana(), 2), 0, 0)
        put(b, o, 320 - 28, 310 - 56)
        for x, y, k in [(200, 90, banana), (400, 150, coconut), (470, 240, banana), (120, 200, coconut), (560, 60, banana)]:
            r = 16 if k is banana else 18; put(b, k(), x - r, y - r)
        return b
    out['banana-idle'] = banana_scene(olly('idle')); out['banana-catch'] = banana_scene(olly('catch')); out['banana-hurt'] = banana_scene(olly('hurt'))
    def whack(states):
        w = blank('#f5dcbe'); w.blit(scale(bg_whack(), 2), 0, 0)
        for i, x in enumerate((70, 260, 450)):
            put(w, hole_back(), x, 210)
            if i == 1:
                for t in range(3):
                    for xx in range(x - 8, x + 128): w.px(xx, 100 + t, C('#c89628')); w.px(xx, 290 + t, C('#c89628'))
                    for yy in range(100, 293): w.px(x - 8 + t, yy, C('#c89628')); w.px(x + 127 - t, yy, C('#c89628'))
            who, rise = states[i]
            if who is None: continue
            by = int(250 - rise * 105)   # recommended; the renderer's 230 - rise*110 leaves a 25-unit gap at full rise
            spr = who
            # the renderer should clip the sprite at the hole centreline (y 245) and draw hole-front after it
            full = scale(spr, 2); clipped = Img(full.w, max(0, min(full.h, 245 - by)))
            for j in range(clipped.h):
                for ii in range(full.w): clipped.p[j][ii] = full.p[j][ii]
            if clipped.h: w.blit(clipped, x + 20, by)
            put(w, hole_front(), x, 245)
        return w
    out['whack-rise'] = whack([(papa('idle'), 0.35), (mama('idle'), 0.5), (papa('idle'), 0.8)])
    out['whack-full'] = whack([(papa('idle'), 1), (mama('idle'), 1), (None, 0)])
    out['whack-bonked'] = whack([(papa('bonked'), 1), (mama('bonked'), 1), (papa('idle'), 1)])
    return out

if __name__ == '__main__':
    os.makedirs(PREV, exist_ok=True); os.makedirs(ART, exist_ok=True)
    for f in os.listdir(PREV):
        if f.endswith('-preview.png') or f == 'sprites-6x.png': os.remove(os.path.join(PREV, f))
    for k, im in mock_scenes().items(): png(im, os.path.join(PREV, k + '-preview.png'))
    for n, f in SPRITES.items():
        im = f(); png(im, os.path.join(ART, n + '.png')); print(n, im.w, im.h)
    names = [n for n in SPRITES if not n.startswith(('hole', 'reed'))]
    sheet = [SPRITES[n]() for n in names]
    S = 5; W = sum(i.w * S + 12 for i in sheet); H = max(i.h * S for i in sheet) + 12
    pv = Img(W, H); pv.rect(0, 0, W, H, C('#f5dcbe')); x = 6
    for im in sheet: pv.blit(scale(im, S), x, 6); x += im.w * S + 12
    png(pv, os.path.join(PREV, 'sprites-5x.png'))
    th = [thumb(k) for k in ('floppy', 'banana', 'whack')]
    tv = Img(3 * 160 + 40, 60 + 20); tv.rect(0, 0, tv.w, tv.h, C('#4a2850'))
    for i, t in enumerate(th): tv.blit(scale(t, 2), 10 + i * 170, 10)
    png(tv, os.path.join(PREV, 'menu-thumbs-preview.png'))
