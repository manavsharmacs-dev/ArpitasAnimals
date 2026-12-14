#!/usr/bin/env python3
"""
Twix (id "mochi") the cat (manual pp. 13-14), redrawn: side view facing right, Zorro-like proportions.
Gray tabby with stripes, pointed ears, cream muzzle and chest, red bell collar, upright tail.
Poses (stand / walk / run / sit / loaf / stretch / swipe / pounce) are genuinely different shapes.

    python3 tools/mochi_art.py [--preview]
"""
import sys
from pixelkit import Canvas, ellipse_mask, interior, rgb, sparkle, heart, write_character, load_registry, GROUND

OUT = rgb('#30252A')
FUR = rgb('#9A8D8D')      # (skin-mapped)
HI = rgb('#C8BABA')       # paws / light fur   (skin-mapped)
SHD = rgb('#6E5B62')      # far legs / shade   (skin-mapped)
CRM = rgb('#F3E1C3')      # muzzle / chest     (skin-mapped)
EYE = rgb('#211822')      # (gold in Void)
WHT = rgb('#FFFFFF')
PNK = rgb('#E99AA5')
STRIPE = rgb('#5B4650')   # tabby stripes      (skin-mapped)
YARN = rgb('#D96A82')
COLLAR = rgb('#D2363F')
BELL = rgb('#F2C444')

PALETTES = {
    'default': {},
    'tuxedo': {'#9a8d8d': '#3F3A43', '#c8baba': '#F2EFF0', '#6e5b62': '#24212A', '#f3e1c3': '#FFF9E8', '#5b4650': '#3F3A43'},
    'orange_tabby': {'#9a8d8d': '#C77B49', '#c8baba': '#E4A56B', '#6e5b62': '#8A4D32', '#5b4650': '#7B452F'},
    'void': {'#9a8d8d': '#302D3D', '#c8baba': '#4B465B', '#6e5b62': '#211E2C', '#f3e1c3': '#AFA6C2', '#211822': '#D6B85A', '#5b4650': '#302D3D'},
}

# Pose = where the body parts go. Coordinates are for the standing cat, feet on GROUND (48).
STAND = dict(rear=(25, 39, 10, 7), front=(32, 38, 8, 7), head=(41, 28), legs=[(18, 0), (33, 0)], tail='up', air=0)


def pose(**kw):
    p = dict(STAND)
    p.update(kw)
    return p


POSES = {
    'stand':   pose(),
    'step1':   pose(legs=[(17, 1), (35, 0)]),
    'step2':   pose(legs=[(19, 0), (32, 1)]),
    'run1':    pose(rear=(24, 38, 11, 6), front=(33, 37, 9, 6), head=(43, 29), legs=[(14, 2), (39, 2)], tail='back'),
    'run2':    pose(rear=(24, 39, 10, 7), front=(32, 39, 8, 7), head=(42, 30), legs=[(22, 1), (29, 1)], tail='back'),
    'sit':     pose(rear=(24, 40, 8, 7), front=(31, 34, 6, 8), head=(35, 24), legs=[(None, 0), (31, 0)], tail='curl'),
    'loaf':    pose(rear=(25, 41, 11, 6), front=(33, 41, 8, 6), head=(41, 35), legs=[], tail='curl'),
    'stretch': pose(rear=(22, 33, 9, 6), front=(34, 40, 9, 4), head=(45, 37), legs=[(19, 0), (40, 0)], tail='up'),
    'crouch':  pose(rear=(23, 40, 10, 5), front=(32, 41, 9, 5), head=(42, 35), legs=[], tail='back'),
    'leap':    pose(rear=(24, 31, 11, 5), front=(34, 30, 9, 5), head=(44, 23), legs=[(15, 2), (42, 2)], tail='back', air=1),
}


def draw(p='stand', dy=0, eyes='open', paw=False, yarn=None, mouth=False, extra=None):
    P = POSES[p]
    cv = Canvas()
    oy = dy
    rx, ry, rw, rh = P['rear']
    fx, fy, fw, fh = P['front']
    hx, hy = P['head']
    ry += oy; fy += oy; hy += oy

    # ---- tail (behind body) ----
    tails = {
        'up':   [(rx - rw + 1, ry - 1), (rx - rw - 1, ry - 3), (rx - rw - 2, ry - 6), (rx - rw - 2, ry - 9), (rx - rw - 1, ry - 12), (rx - rw + 1, ry - 13)],
        'back': [(rx - rw + 1, ry - 1), (rx - rw - 2, ry - 2), (rx - rw - 5, ry - 3), (rx - rw - 8, ry - 4), (rx - rw - 10, ry - 6)],
        'curl': [(rx - rw + 2, ry + 1), (rx - rw - 1, ry + 3), (rx - rw - 1, min(GROUND - 2, ry + 5)), (rx - rw + 2, min(GROUND - 2, ry + 6))],
    }
    tail = set()
    pts = tails[P['tail']]
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        n = max(abs(x1 - x0), abs(y1 - y0), 1)
        for i in range(n + 1):
            x, y = round(x0 + (x1 - x0) * i / n), round(y0 + (y1 - y0) * i / n)
            tail |= {(x, y), (x + 1, y), (x, y + 1), (x + 1, y + 1)}
    cv.fill(tail, FUR, OUT)
    for i, (x, y) in enumerate(pts[1:-1]):
        if i % 2 == 0 and (x, y) in interior(tail):
            cv.set(x, y, STRIPE)

    # ---- far legs (darker, behind) ----
    def leg(x, lift, color, top):
        if x is None:
            return
        foot = min(GROUND - lift, top + 4) if P['air'] else GROUND - lift
        for y in range(top, foot + 1):
            for d in range(3):
                edge = d in (0, 2) or y == foot
                cv.set(x + d, y, OUT if edge else color)
        cv.set(x + 3, foot, OUT)                       # little toe
        if color == FUR:
            cv.set(x + 1, foot - 1, HI)                # light paw
    legs = P['legs']
    for (x, lift) in legs:
        if x is not None:
            leg(x + 2, lift, SHD, ry + 2)

    # ---- body ----
    body = ellipse_mask(rx + 0.5, ry + 0.5, rw, rh) | ellipse_mask(fx + 0.5, fy + 0.5, fw, fh)
    cv.fill(body, FUR, OUT)
    bin_ = interior(body)
    for (x, y) in bin_:                                 # cream chest / belly underside
        if y >= max(ry, fy) + 2 and x >= fx - 3:
            cv.set(x, y, CRM)
    for k in range(3):                                  # back stripes
        sx = rx - 5 + k * 5
        top = min(y for (x, y) in body if x == sx) if any(x == sx for (x, y) in body) else ry
        cv.pattern(sx, top + 1, ['S', 'S', 'S'], {'S': STRIPE}, clip=bin_)

    # ---- near legs ----
    for (x, lift) in legs:
        if x is not None:
            leg(x, lift, FUR, fy + 1 if x > rx else ry + 1)
    if paw:                                             # raised swiping paw
        cv.pattern(hx + 5, hy + 4, ['.OO', 'OHO', 'OHO', 'OO.'], {'O': OUT, 'H': HI})

    # ---- head ----
    head = ellipse_mask(hx + 0.5, hy + 0.5, 8, 7)
    ear = ['O...', 'OO..', 'OPO.', 'OPPO', 'OFFF']
    cv.pattern(hx - 6, hy - 9, ear, {'O': OUT, 'P': PNK, 'F': FUR})
    cv.pattern(hx + 2, hy - 9, ear, {'O': OUT, 'P': PNK, 'F': FUR})
    cv.fill(head, FUR, OUT)
    hin = interior(head)
    cv.pattern(hx - 2, hy - 5, ['S.S.S', 'S.S.S'], {'S': STRIPE}, clip=hin)   # forehead stripes
    cv.pattern(hx + 1, hy + 2, ['.CCCCC', 'CCCCCC', '.CCCC.'], {'C': CRM}, clip=hin)  # muzzle
    if eyes in ('open', 'wide'):
        e = ['EE', 'WE', 'EE'] if eyes == 'open' else ['EEE', 'EWE', 'EEE']
        cv.pattern(hx + 3, hy - 2, e, {'E': EYE, 'W': WHT}, clip=hin)
        cv.pattern(hx - 2, hy - 2, ['EE', 'WE', 'EE'], {'E': EYE, 'W': WHT}, clip=hin)
    elif eyes == 'closed':
        cv.pattern(hx + 3, hy, ['EE'], {'E': EYE}, clip=hin)
        cv.pattern(hx - 2, hy, ['EE'], {'E': EYE}, clip=hin)
    elif eyes == 'happy':
        cv.pattern(hx + 3, hy - 1, ['.E.', 'E.E'], {'E': EYE}, clip=hin)
        cv.pattern(hx - 2, hy - 1, ['.E', 'E.'], {'E': EYE}, clip=hin)
    elif eyes == 'sassy':                               # half-lidded, unimpressed
        cv.pattern(hx + 3, hy - 1, ['EE', 'WE'], {'E': EYE, 'W': WHT}, clip=hin)
        cv.pattern(hx - 2, hy - 1, ['EE', 'WE'], {'E': EYE, 'W': WHT}, clip=hin)
    cv.pattern(hx + 6, hy + 2, ['PP'], {'P': PNK}, clip=hin)                 # nose
    cv.pattern(hx + 4, hy + 4, ['E.E', '.E.'] if not mouth else ['EEE', 'EPE'], {'E': EYE, 'P': PNK}, clip=hin)
    cv.pattern(hx - 4, hy + 3, ['P'], {'P': PNK}, clip=hin)                  # cheek
    # whiskers
    cv.pattern(hx + 8, hy + 2, ['OO', '..', 'OO'], {'O': OUT})
    # red bell collar (accessory)
    cy0 = hy + 6
    for x in range(hx - 4, hx + 3):
        if cv.get(x, cy0) is not None:
            cv.set(x, cy0, COLLAR)
    cv.pattern(hx - 1, cy0 + 1, ['BB', 'BB'], {'B': BELL})

    if yarn:
        x, y = yarn
        cv.pattern(x, y, ['.YYY.', 'YOYYY', 'YYOYY', 'YYYOY', '.YYY.'], {'Y': YARN, 'O': rgb('#A84860')})
    if extra:
        extra(cv)
    return cv.image()


def zz(n):
    def f(cv):
        for i in range(n):
            cv.pattern(46 + i * 4, 22 - i * 5, ['ZZZ', '.Z.', 'ZZZ'], {'Z': rgb('#6A5A9A')})
    return f


def bang(cv):
    cv.pattern(52, 12, ['OO', 'OO', 'OO', '..', 'OO'], {'O': OUT})


CLIPS = {
    'idle':    [dict(), dict(dy=0, eyes='sassy'), dict(), dict(eyes='open')],
    'sleep':   [dict(p='loaf', eyes='closed', extra=zz(1)), dict(p='loaf', eyes='closed', extra=zz(2)),
                dict(p='loaf', eyes='closed', extra=zz(3)), dict(p='loaf', eyes='closed', extra=zz(2))],
    'happy':   [dict(eyes='happy', extra=lambda c: sparkle(c, 52, 14)), dict(p='sit', eyes='happy'), dict(p='sit', eyes='happy', extra=lambda c: sparkle(c, 46, 10)),
                dict(p='sit', eyes='happy'), dict(eyes='happy'), dict(eyes='happy', extra=lambda c: sparkle(c, 52, 14))],
    'curious': [dict(eyes='wide'), dict(eyes='wide', extra=bang), dict(p='crouch', eyes='wide', extra=bang), dict(eyes='wide')],
    'startled': [dict(eyes='wide', dy=-2, extra=bang), dict(p='leap', eyes='wide'), dict(eyes='wide', dy=-1), dict(eyes='wide')],
    'pet_reaction': [dict(p='sit', eyes='happy', extra=lambda c: heart(c, 44, 8)), dict(p='sit', eyes='happy', extra=lambda c: heart(c, 46, 6)),
                     dict(p='sit', eyes='happy', extra=lambda c: heart(c, 48, 4)), dict(p='sit', eyes='happy')],
    'blink':   [dict(eyes='sassy'), dict(eyes='closed'), dict(eyes='sassy')],
    'walk':    [dict(p='step1'), dict(p='stand', dy=-1), dict(p='step2'), dict(p='stand'),
                dict(p='step1'), dict(p='stand', dy=-1), dict(p='step2'), dict(p='stand')],
    'run':     [dict(p='run1'), dict(p='run2', dy=-1), dict(p='run1', dy=-2), dict(p='run2'),
                dict(p='run1'), dict(p='run2', dy=-1), dict(p='run1', dy=-2), dict(p='run2')],
    'sit':     [dict(p='sit'), dict(p='sit', eyes='sassy'), dict(p='sit'), dict(p='sit', eyes='closed')],
    'loaf':    [dict(p='loaf'), dict(p='loaf', eyes='sassy'), dict(p='loaf', eyes='closed'), dict(p='loaf', eyes='sassy')],
    'stretch': [dict(p='stand'), dict(p='stretch', eyes='closed'), dict(p='stretch', eyes='closed', mouth=True),
                dict(p='stretch', eyes='closed', mouth=True), dict(p='stretch', eyes='closed'), dict(p='stand', eyes='happy')],
    'swipe':   [dict(p='sit', eyes='sassy'), dict(p='sit', paw=True, eyes='wide'), dict(p='sit', paw=True, eyes='sassy'), dict(p='sit')],
    'pounce':  [dict(p='crouch', eyes='wide', yarn=(52, 42)), dict(p='crouch', eyes='wide', dy=1, yarn=(52, 42)),
                dict(p='leap', eyes='wide', yarn=(52, 42)), dict(p='leap', eyes='happy', dy=-2, yarn=(53, 42)),
                dict(p='crouch', eyes='happy', yarn=(50, 42)), dict(eyes='happy', yarn=(50, 42))],
}

if __name__ == '__main__':
    write_character('mochi', {n: [draw(**f) for f in fs] for n, fs in CLIPS.items()}, PALETTES, load_registry(),
                    anchor_x=30.5, preview='--preview' in sys.argv)
