#!/usr/bin/env python3
"""Cut the Whack-a-Papa busts (papa, papa-bonked, mama, mama-bonked) straight from the
original Papa/Mama sprite sheets so the characters look exactly like they do in the app.

usage: python3 -I tools/mancade_busts_from_family.py <dir containing papa/ and mama/>
       (the `family` branch keeps them at src/App/Art)
Writes 40x50 PNGs to src/App/Art/mancade/. Frame 0 of each 120x112 strip is used.
"""
import os, sys, zlib, struct
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mancade_art import Img, png

def read(path):
    d = open(path, 'rb').read(); p = 8; idat = b''
    while p < len(d):
        n, t = struct.unpack('>I4s', d[p:p+8]); c = d[p+8:p+8+n]; p += 12 + n
        if t == b'IHDR': w, h, _, ct = struct.unpack('>IIBB', c[:10])
        if t == b'IDAT': idat += c
    raw = zlib.decompress(idat); bpp = {6: 4, 2: 3}[ct]; st = w * bpp; prev = bytearray(st); i = 0; im = Img(w, h)
    for y in range(h):
        f = raw[i]; ln = bytearray(raw[i+1:i+1+st]); i += 1 + st
        for x in range(st):
            a = ln[x-bpp] if x >= bpp else 0; b = prev[x]; c_ = prev[x-bpp] if x >= bpp else 0
            if f == 1: ln[x] = (ln[x] + a) & 255
            elif f == 2: ln[x] = (ln[x] + b) & 255
            elif f == 3: ln[x] = (ln[x] + (a + b) // 2) & 255
            elif f == 4:
                pa, pb, pc = abs(b-c_), abs(a-c_), abs(a+b-2*c_); pr = a if pa <= pb and pa <= pc else (b if pb <= pc else c_)
                ln[x] = (ln[x] + pr) & 255
        prev = ln
        for x in range(w): r = ln[x*bpp:x*bpp+bpp]; im.p[y][x] = (r[0], r[1], r[2], r[3] if bpp == 4 else 255)
    return im

def crop(im, x0, y0, w=40, h=50):
    o = Img(w, h)
    for y in range(h):
        for x in range(w):
            if 0 <= y0+y < im.h and 0 <= x0+x < im.w: o.p[y][x] = im.p[y0+y][x0+x]
    return o

STAR = (255, 226, 90, 255); BUMP = (200, 70, 80, 255)
def stars(im, pts):
    for x, y in pts:
        for dx, dy in ((0, 0), (-1, 0), (1, 0), (0, -1), (0, 1)): im.px(x+dx, y+dy, STAR)

def velna(im):  # rolling pin held upright at the right edge (game prop that tells Mama apart)
    for y in range(24, 48): im.px(38, y, (181, 118, 74, 255)); im.px(39, y, (138, 82, 50, 255))
    for y in (22, 23, 48, 49):
        for x in (37, 38, 39): im.px(x, y, (138, 82, 50, 255))

if __name__ == '__main__':
    root = sys.argv[1]; out = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'src', 'App', 'Art', 'mancade')
    P = lambda n: read(os.path.join(root, 'papa', n)); M = lambda n: read(os.path.join(root, 'mama', n))
    papa = crop(P('tan-idle.png'), 37, 4)
    pb = crop(P('tan-smile.png'), 37, 4); stars(pb, [(8, 5), (20, 2), (32, 5)])
    mama = crop(M('pink-idle.png'), 36, 10); velna(mama)
    mb = crop(M('pink-mad.png'), 36, 10)
    for y in range(0, 50):                      # drop the raised arm of the "mad" frame so the bust stays inside the hole
        for x in range(37, 40): mb.p[y][x] = (0, 0, 0, 0)
    velna(mb)
    for n, im in (('papa', papa), ('papa-bonked', pb), ('mama', mama), ('mama-bonked', mb)): png(im, os.path.join(out, n + '.png'))
    print('wrote 4 busts')
