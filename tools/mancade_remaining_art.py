#!/usr/bin/env python3
"""Art for Fetch Frenzy, Memory Paws and Cow Conga. Pure stdlib. From the repo root: python3 -I tools/mancade_remaining_art.py
Reuses the real Bruno / ball / Arpa sprites (cropped or palette-swapped), never redraws the characters."""
import os, sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mancade_art import Img, png, C, T, LINE
from mancade_busts_from_family import read, crop
from mancade_game_art import ell, band, cloud, outline
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
APP = os.path.join(ROOT, 'src', 'App', 'Art'); ART = os.path.join(APP, 'mancade')

def fliph(im):
    o = Img(im.w, im.h)
    for y in range(im.h): o.p[y] = list(reversed(im.p[y]))
    return o
def swap(im, table):
    o = Img(im.w, im.h)
    for y in range(im.h):
        for x in range(im.w):
            p = im.p[y][x]; o.p[y][x] = table.get(p[:3], p[:3]) + (p[3],) if p[3] else p
    return o
def rgb(h): return C(h)[:3]
def trim(im):
    ys = [y for y in range(im.h) for x in range(im.w) if im.p[y][x][3]]; xs = [x for y in range(im.h) for x in range(im.w) if im.p[y][x][3]]
    return crop(im, min(xs), min(ys), max(xs) - min(xs) + 1, max(ys) - min(ys) + 1)

def bg_fetch():  # sunny yard: sky, tree line, dirt path, lawn stripes
    im = Img(320, 180)
    band(im, 0, 0, 320, 60, [C(h) for h in ('#bfe3f2', '#cde9f2', '#dcf0f0', '#e9f4ea')]); cloud(im, 70, 18, .8); cloud(im, 230, 28, .7)
    for x in range(0, 320, 5): ell(im, x + 2, 58 + 3 * math.sin(x / 9.0), 7, 9, C('#5f9a63')); ell(im, x + 4, 62, 6, 5, C('#6fae6e'))
    for i, y in enumerate(range(66, 180, 8)): im.rect(0, y, 320, 8, C('#8ccb78') if i % 2 == 0 else C('#7dbf6e'))
    rnd = random.Random(5)
    for _ in range(50):
        x = rnd.randrange(320); y = rnd.randrange(70, 178); c = rnd.choice(['#fff6dc', '#f6d24a', '#f0a0b4'])
        im.px(x, y, C(c)); im.px(x + 1, y, C(c)); im.px(x, y + 1, C('#5a9a48'))
    return im
def bg_memory():  # cosy arcade-night floor with a soft spotlight and star dots
    im = Img(320, 180); rnd = random.Random(8)
    band(im, 0, 0, 320, 180, [C(h) for h in ('#2a1830', '#2f1b36', '#35203d', '#3b2444', '#41284b')])
    for y in range(0, 180):
        for x in range(0, 320):
            d = ((x - 160) / 150.0) ** 2 + ((y - 90) / 85.0) ** 2
            if d < 1 and (x + y) % 2 == 0: im.p[y][x] = tuple(min(255, v + int(14 * (1 - d))) for v in im.p[y][x][:3]) + (255,)
    for _ in range(40): im.px(rnd.randrange(320), rnd.randrange(180), C(rnd.choice(['#8a6aa0', '#b08ac0', '#ffe9a8'])))
    return im
def bg_conga():  # grid lawn: 20x11 checker of 16-art-px cells, origin (0,2)
    im = Img(320, 180); im.rect(0, 0, 320, 180, C('#5f9a63'))
    for r in range(11):
        for c in range(20): im.rect(c * 16, 2 + r * 16, 16, 16, C('#8ccb78') if (r + c) % 2 == 0 else C('#7dbf6e'))
    rnd = random.Random(4)
    for _ in range(40):
        c = rnd.randrange(20); r = rnd.randrange(11); x = c * 16 + rnd.randrange(3, 12); y = 2 + r * 16 + rnd.randrange(3, 12)
        im.px(x, y, C('#fff6dc')); im.px(x + 1, y, C('#fff6dc'))
    im.rect(0, 0, 320, 2, C('#3a6a44')); im.rect(0, 178, 320, 2, C('#3a6a44'))
    return im

PADS = {'up': '#e4697a', 'left': '#4aa3c8', 'right': '#e0a93c', 'down': '#6bbf6a'}
def pad(d, lit):  # 40x40: rounded pad with a paw print; lit = bright with glow ring
    im = Img(40, 40); base = C(PADS[d]); dark = tuple(int(v * .45) for v in base[:3]) + (255,)
    col = base if lit else dark; rim = C('#fff7ea') if lit else C('#5a3a50')
    ell(im, 20, 20, 19, 19, rim); ell(im, 20, 20, 17, 17, col)
    ink = C('#fff7ea') if lit else tuple(int(v * .7) for v in base[:3]) + (255,)
    ell(im, 20, 25, 6, 5, ink)
    for x, y in ((12, 17), (17, 13), (23, 13), (28, 17)): ell(im, x, y, 2.4, 3, ink)
    if lit:
        for a in range(0, 360, 20): im.px(int(20 + 19 * math.cos(math.radians(a))), int(20 + 19 * math.sin(math.radians(a))), C('#ffffff'))
    outline(im, LINE); return im

def thumbs(bruno, ball, arpa, cow, calf):
    t = Img(80, 30); src = bg_fetch()
    for y in range(30):
        for x in range(80): t.p[y][x] = src.p[100 + y][100 + x]
    t.blit(bruno, 8, 4); t.blit(ball, 58, 12); out = {'fetch': t}
    m = Img(80, 30); src = bg_memory()
    for y in range(30):
        for x in range(80): m.p[y][x] = src.p[75 + y][120 + x]
    for i, d in enumerate(('left', 'up', 'down', 'right')):
        p = pad(d, i == 1); s = Img(18, 18)
        for y in range(18):
            for x in range(18): s.p[y][x] = p.p[int(y * 40 / 18)][int(x * 40 / 18)]
        m.blit(s, 4 + i * 19, 6)
    out['memory'] = m
    c = Img(80, 30); src = bg_conga()
    for y in range(30):
        for x in range(80): c.p[y][x] = src.p[60 + y][100 + x]
    c.blit(calf, 6, 10); c.blit(cow, 22, 5); c.blit(cow, 40, 5); c.blit(arpa, 57, 5); out['conga'] = c
    return out

if __name__ == '__main__':
    bruno = trim(crop(read(os.path.join(APP, 'bruno', 'run.png')), 0, 0, 60, 50))
    carry = trim(crop(read(os.path.join(APP, 'bruno', 'carry_run.png')), 0, 0, 60, 50))
    ball = trim(read(os.path.join(APP, 'dogprops', 'ball.png')))
    arpa = read(os.path.join(ART, 'arpa.png'))
    cow = swap(arpa, {rgb('#e6e1d9'): rgb('#e2b07a'), rgb('#2a2224'): rgb('#7a4a2a')})   # Jersey cows for the line
    calf = swap(arpa, {rgb('#e6e1d9'): rgb('#f3d58a'), rgb('#2a2224'): rgb('#b98a3e')})  # golden calf pickup
    sm = Img(16, 14)
    for y in range(14):
        for x in range(16): sm.p[y][x] = calf.p[min(19, int(y * 20 / 14))][min(23, int(x * 24 / 16))]
    out = {'fetch-bruno': bruno, 'fetch-bruno-carry': carry, 'fetch-ball': ball, 'conga-cow': cow, 'conga-calf': sm,
           'fetch-bg': bg_fetch(), 'memory-bg': bg_memory(), 'conga-bg': bg_conga()}
    for d in PADS: out['pad-' + d] = pad(d, False); out['pad-' + d + '-lit'] = pad(d, True)
    th = thumbs(bruno, ball, arpa, cow, sm)
    out['thumb-fetch-frenzy'] = th['fetch']; out['thumb-memory-paws'] = th['memory']; out['thumb-cow-conga'] = th['conga']
    for n, im in out.items(): png(im, os.path.join(ART, n + '.png')); print(n, im.w, im.h)
