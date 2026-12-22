#!/usr/bin/env python3
"""Art for Fetch Frenzy, Memory Paws and Cow Conga. Pure stdlib. From the repo root: python3 -I tools/mancade_remaining_art.py
Characters are cropped from the real sprite sheets (Bruno, Zorro, Arpa, Gilly, ...) - never redrawn.
Only props (crab, sandcastle, driftwood arch, cards) and backdrops are new art."""
import os, sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mancade_art import Img, png, C, T, LINE
from mancade_busts_from_family import read, crop
from mancade_game_art import ell, band, cloud, outline
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
APP = os.path.join(ROOT, 'src', 'App', 'Art'); ART = os.path.join(APP, 'mancade')

def bbox(im):
    ys = [y for y in range(im.h) for x in range(im.w) if im.p[y][x][3]]; xs = [x for y in range(im.h) for x in range(im.w) if im.p[y][x][3]]
    return min(xs), min(ys), max(xs), max(ys)
def trim(im):
    x0, y0, x1, y1 = bbox(im); return crop(im, x0, y0, x1 - x0 + 1, y1 - y0 + 1)
def resize(im, nw, nh):  # alpha-weighted box filter (down) / nearest (up)
    o = Img(nw, nh)
    for y in range(nh):
        for x in range(nw):
            sx0, sx1, sy0, sy1 = x * im.w / nw, (x + 1) * im.w / nw, y * im.h / nh, (y + 1) * im.h / nh
            if sx1 - sx0 <= 1 and sy1 - sy0 <= 1: o.p[y][x] = im.p[min(im.h - 1, int(sy0 + (sy1 - sy0) / 2))][min(im.w - 1, int(sx0 + (sx1 - sx0) / 2))]; continue
            r = g = b = a = n = 0.0
            for j in range(int(sy0), min(im.h, int(math.ceil(sy1)))):
                for i in range(int(sx0), min(im.w, int(math.ceil(sx1)))):
                    p = im.p[j][i]; n += 1; a += p[3]
                    if p[3]: r += p[0] * p[3]; g += p[1] * p[3]; b += p[2] * p[3]
            if a / n >= 128 and a: o.p[y][x] = (int(r / a), int(g / a), int(b / a), 255)
    return o
def fit(im, box):  # trimmed, scaled to fit box x box, centered, bottom-aligned
    im = trim(im); s = min(box / im.w, box / im.h)
    if s >= 2: im = resize(im, im.w * 2, im.h * 2)
    elif s < 1: im = resize(im, max(1, round(im.w * s)), max(1, round(im.h * s)))
    o = Img(box, box); o.blit(im, (box - im.w) // 2, box - im.h); return o
def rows(im, x0, y0, w, h): return crop(im, x0, y0, w, h)

# ---- characters (all from real sprites) ----
def frame0(folder, sheet='idle.png'): return crop(read(os.path.join(APP, folder, sheet)), 0, 0, 60, 50)
def face(name):
    if name == 'olly': return read(os.path.join(ART, 'olly.png'))
    if name == 'quacky': return read(os.path.join(ART, 'quacky.png'))
    if name in ('papa', 'mama'): return crop(read(os.path.join(ART, name + '.png')), 0, 0, 36, 38)   # head and shoulders
    return frame0({'arpa': 'clover'}.get(name, name))
ROSTER = ['bruno', 'zorro', 'arpa', 'olly', 'quacky', 'papa', 'mama', 'gilly', 'sheldon', 'bubbles', 'bandit', 'atlas']

def run_strip(folder, scale_to_h=None):  # 4 run frames, uniform cell = union bbox
    sheet = read(os.path.join(APP, folder, 'run.png')); fr = [crop(sheet, i * 60, 0, 60, 50) for i in range(4)]
    bb = [bbox(f) for f in fr]; x0 = min(b[0] for b in bb); y0 = min(b[1] for b in bb); x1 = max(b[2] for b in bb); y1 = max(b[3] for b in bb)
    w, h = x1 - x0 + 1, y1 - y0 + 1; s = Img(w * 4, h)
    for i, f in enumerate(fr): s.blit(crop(f, x0, y0, w, h), i * w, 0)
    return s, w, h

# ---- new props ----
def crab(step):  # 16x10 art, two walk frames: dome body, raised claws, eye stalks, legs
    im = Img(16, 10); R = C('#d8553a'); RD = C('#a83a2a'); RL = C('#f08a6a'); W = C('#fff7ea'); K = C('#2a1a1e')
    ell(im, 8, 6.5, 5.5, 3.2, R); ell(im, 8, 5.6, 4, 1.6, RL)
    for x in (6, 10): im.px(x, 3, R); im.px(x, 2, W); im.px(x, 1, K)                                   # eye stalks
    lift = 0 if step else 1
    for cx, d in ((2, -1), (13, 1)):                                                                   # arms + open pincers
        im.px(cx + d * -1, 6, R); im.px(cx, 5, R); im.px(cx, 4 - lift, R)
        for dx in (-1, 0, 1): im.px(cx + dx, 3 - lift, R)
        im.px(cx - 1, 2 - lift, R); im.px(cx + 1, 2 - lift, R)
    for x in (4, 6, 9, 11): im.px(x + (step and 1 or 0) - (0 if step else 0), 9, RD); im.px(x, 8, RD)
    outline(im, C('#6a2418')); return im
def castle():  # 20x18 sandcastle
    im = Img(20, 18); S = C('#e6cf8c'); SD = C('#c8ae6a'); SL = C('#f6e8b4')
    im.rect(2, 9, 16, 9, S); im.rect(1, 6, 5, 12, S); im.rect(14, 6, 5, 12, S)
    for x in (1, 3, 5, 14, 16, 18): im.rect(x, 4, 1, 2, S)
    im.rect(8, 3, 4, 6, S); im.px(9, 1, S); im.px(10, 1, S); im.rect(9, 2, 2, 1, S)
    im.rect(9, 12, 3, 6, SD); im.rect(2, 16, 16, 2, SD)
    for x, y in ((3, 10), (6, 11), (15, 9), (16, 14), (11, 6)): im.px(x, y, SL)
    im.px(9, 0, C('#e4697a')); im.px(10, 0, C('#e4697a')); im.px(10, 1, C('#e4697a'))
    outline(im, C('#8a6a30')); return im
def arch():  # 28x30: driftwood beam on two posts; the beam is what hurts (clearance 22 art px = 44 logical)
    im = Img(28, 30); D = C('#8a6a4a'); DL = C('#b08a60'); DD = C('#5e4630')
    im.rect(0, 0, 28, 8, D); im.rect(0, 0, 28, 2, DL); im.rect(0, 6, 28, 2, DD)
    for x in (4, 12, 19, 24): im.px(x, 3, DD); im.px(x + 1, 4, DD)
    im.rect(1, 8, 3, 22, D); im.rect(24, 8, 3, 22, D); im.rect(1, 8, 1, 22, DL); im.rect(24, 8, 1, 22, DL)
    outline(im, C('#3a2630')); return im

def bg_beach():  # 320x180, ground (sand surface) at art y 150 = logical 300
    im = Img(320, 180)
    band(im, 0, 0, 320, 70, [C(h) for h in ('#9fd8f0', '#b4e0f2', '#c8e8f2', '#dcf0f0')]); cloud(im, 60, 18, .9); cloud(im, 200, 30, .7); cloud(im, 290, 14, .6)
    band(im, 0, 70, 320, 112, [C(h) for h in ('#3f9ec8', '#4aaad0', '#58b4d6', '#6cc0dc', '#80cce2')])
    rnd = random.Random(21)
    for _ in range(70): x = rnd.randrange(320); y = rnd.randrange(72, 110); im.rect(x, y, rnd.randrange(3, 8), 1, C('#b4e4f0'))
    im.rect(0, 112, 320, 4, C('#e8f4f0')); band(im, 0, 116, 320, 128, [C('#c8b890'), C('#d2c29a')])                 # foam + wet sand
    band(im, 0, 128, 320, 180, [C(h) for h in ('#ecd9a2', '#e8d49a', '#e4cf92', '#e0ca8a', '#dcc582', '#d8c07a')])
    for _ in range(120): im.px(rnd.randrange(320), rnd.randrange(130, 180), C(rnd.choice(['#d2b872', '#f4e6b8', '#c8aa64'])))
    im.rect(0, 150, 320, 1, C('#cdb272'))
    for x, y in ((40, 168), (150, 172), (260, 166)): im.px(x, y, C('#f08a9a')); im.px(x + 1, y, C('#fff7ea'))        # shells
    return im
def bg_memory():
    im = Img(320, 180); rnd = random.Random(8)
    band(im, 0, 0, 320, 180, [C(h) for h in ('#2a1830', '#2f1b36', '#35203d', '#3b2444', '#41284b')])
    for y in range(180):
        for x in range(320):
            d = ((x - 160) / 150.0) ** 2 + ((y - 90) / 85.0) ** 2
            if d < 1 and (x + y) % 2 == 0: im.p[y][x] = tuple(min(255, v + int(14 * (1 - d))) for v in im.p[y][x][:3]) + (255,)
    for _ in range(40): im.px(rnd.randrange(320), rnd.randrange(180), C(rnd.choice(['#8a6aa0', '#b08ac0', '#ffe9a8'])))
    return im
def bg_conga():
    im = Img(320, 180); im.rect(0, 0, 320, 180, C('#5f9a63'))
    for r in range(11):
        for c in range(20): im.rect(c * 16, 2 + r * 16, 16, 16, C('#8ccb78') if (r + c) % 2 == 0 else C('#7dbf6e'))
    rnd = random.Random(4)
    for _ in range(40):
        c = rnd.randrange(20); r = rnd.randrange(11); x = c * 16 + rnd.randrange(3, 12); y = 2 + r * 16 + rnd.randrange(3, 12)
        im.px(x, y, C('#fff6dc')); im.px(x + 1, y, C('#fff6dc'))
    im.rect(0, 0, 320, 2, C('#3a6a44')); im.rect(0, 178, 320, 2, C('#3a6a44'))
    return im

def card(kind):  # 40x32 card art. back: rose with a white paw; face: cream; match: cream with a gold rim
    im = Img(40, 32)
    rim = C('#e0a93c') if kind == 'match' else C('#3a2630'); fill = C('#e4697a') if kind == 'back' else C('#fff7ea')
    im.rect(1, 0, 38, 32, rim); im.rect(0, 1, 40, 30, rim); im.rect(2, 2, 36, 28, fill)
    if kind == 'back':
        im.rect(2, 2, 36, 2, C('#f08a9a')); ink = C('#fff7ea'); ell(im, 20, 20, 6, 5, ink)
        for x, y in ((12, 14), (17, 10), (23, 10), (28, 14)): ell(im, x, y, 2.3, 3, ink)
    else:
        im.rect(2, 26, 36, 4, C('#f0e2c8'))
    return im

def thumbs(bruno, ball, crabim, faces, run_w):
    out = {}
    t = Img(80, 30); src = bg_beach()
    for y in range(30):
        for x in range(80): t.p[y][x] = src.p[130 + y][100 + x]
    t.blit(resize(crop(bruno, 0, 0, run_w, bruno.h), 30, 24), 6, 5); t.blit(crop(crabim, 0, 0, 16, 10), 50, 19); t.blit(ball, 66, 8); out['fetch'] = t
    m = Img(80, 30); src = bg_memory()
    for y in range(30):
        for x in range(80): m.p[y][x] = src.p[75 + y][120 + x]
    for i, n in enumerate(('arpa', 'back', 'bruno', 'back')):
        c = Img(18, 24)
        for y in range(24):
            for x in range(18): c.p[y][x] = card('back' if n == 'back' else 'face').p[min(31, y * 32 // 24)][min(39, x * 40 // 18)]
        m.blit(c, 4 + i * 19, 3)
        if n != 'back':
            f = resize(faces[n], 14, 14); m.blit(f, 6 + i * 19, 7)
    out['memory'] = m
    c = Img(80, 30); src = bg_conga()
    for y in range(30):
        for x in range(80): c.p[y][x] = src.p[60 + y][100 + x]
    for i, n in enumerate(('quacky', 'bruno', 'olly')): c.blit(resize(faces[n], 18, 18), 6 + i * 17, 10)
    c.blit(read(os.path.join(ART, 'arpa.png')), 56, 5); out['conga'] = c
    return out

if __name__ == '__main__':
    out = {}
    br, bw, bh = run_strip('bruno'); zo, zw, zh = run_strip('zorro')
    out['fetch-bruno-run'] = br; out['fetch-zorro-run'] = zo
    out['fetch-crab'] = Img(32, 10); out['fetch-crab'].blit(crab(0), 0, 0); out['fetch-crab'].blit(crab(1), 16, 0)
    out['fetch-castle'] = castle(); out['fetch-arch'] = arch()
    ball = trim(read(os.path.join(APP, 'dogprops', 'ball.png'))); out['fetch-ball'] = ball
    out['fetch-bg'] = bg_beach(); out['memory-bg'] = bg_memory(); out['conga-bg'] = bg_conga()
    faces = {}
    for n in ROSTER: faces[n] = fit(face(n), 32); out['face-' + n] = faces[n]
    for k in ('back', 'face', 'match'): out['card-' + k] = card(k)
    th = thumbs(br, ball, out['fetch-crab'], faces, bw)
    out['thumb-fetch-frenzy'] = th['fetch']; out['thumb-memory-paws'] = th['memory']; out['thumb-cow-conga'] = th['conga']
    for n, im in out.items(): png(im, os.path.join(ART, n + '.png')); print(n, im.w, im.h)
    print('bruno cell', bw, bh, 'zorro cell', zw, zh)
