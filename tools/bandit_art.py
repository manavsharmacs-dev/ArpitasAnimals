#!/usr/bin/env python3
"""
Bandit the raccoon (manual pp. 9-10), redrawn: chubby side view facing right on the shared grid.
Signature features: black eye mask on a light face, round ears with light rims, big bushy ringed
tail, dark "glove" paws. Climb stands up and reaches (the engine moves him up the screen edge).
Rummage, carry and snack use drawn props only (no real files).

    python3 tools/bandit_art.py [--preview]
"""
import sys
from pixelkit import Canvas, ellipse_mask, interior, rgb, sparkle, heart, write_character, load_registry, GROUND

OUT = rgb("#2B2430")
FUR = rgb("#8A8796")      # (skin-mapped)
HI = rgb("#B9B3C0")       # face / light fur  (skin-mapped)
SHD = rgb("#5F5A6C")      # far legs          (skin-mapped)
CRM = rgb("#F1E4C7")      # muzzle / belly    (skin-mapped)
MASK = rgb("#4B4658")     # mask, paws        (skin-mapped)
PNK = rgb("#E9A5B3")
EYE = rgb("#211A24")
WHT = rgb("#FFFFFF")
TAIL = rgb("#706B7D")     # tail rings        (skin-mapped)
BOX = rgb("#C58955")
BOXD = rgb("#8B5737")
APPLE = rgb("#D85E69")
LEAF = rgb("#62A85B")
SOCK = rgb("#F2A7C3")     # a "found" sock popping out of the box

PALETTES = {
    "default": {},
    "cinnamon": {"#8a8796": "#b27862", "#b9b3c0": "#d8a18a", "#5f5a6c": "#824c3c", "#4b4658": "#653b35", "#706b7d": "#945746", "#f1e4c7": "#ffe6be"},
    "albino": {"#8a8796": "#eee8e6", "#b9b3c0": "#fffafa", "#5f5a6c": "#cbbec2", "#4b4658": "#b7a1aa", "#706b7d": "#d7c8ca", "#f1e4c7": "#fff4db", "#e9a5b3": "#f19aa8"},
    "midnight": {"#8a8796": "#3f3a58", "#b9b3c0": "#655d82", "#5f5a6c": "#28253e", "#4b4658": "#211d35", "#706b7d": "#36304d", "#f1e4c7": "#d8d0e1", "#e9a5b3": "#d58aa9"},
}

# Quadruped poses (feet on GROUND) and upright poses.
POSES = {
    'stand':  dict(body=(25, 39, 11, 7), head=(41, 31), legs=[(17, 0), (32, 0)], tail=(0, 0), up=False),
    'step1':  dict(body=(25, 39, 11, 7), head=(41, 31), legs=[(16, 1), (34, 0)], tail=(0, -1), up=False),
    'step2':  dict(body=(25, 39, 11, 7), head=(41, 31), legs=[(18, 0), (31, 1)], tail=(0, 1), up=False),
    'low1':   dict(body=(25, 41, 12, 6), head=(42, 35), legs=[(14, 1), (36, 1)], tail=(-1, 0), up=False),
    'low2':   dict(body=(25, 41, 12, 6), head=(42, 36), legs=[(20, 0), (30, 0)], tail=(-1, 1), up=False),
    'dig':    dict(body=(23, 38, 11, 7), head=(39, 40), legs=[(16, 0), (32, 0)], tail=(1, -1), up=False),
    'situp':  dict(body=(27, 36, 8, 10), head=(30, 22), legs=[], tail=(0, 0), up=True),
    'climb1': dict(body=(27, 34, 7, 11), head=(28, 20), legs=[], tail=(0, 1), up=True, arms='left'),
    'climb2': dict(body=(27, 33, 7, 11), head=(28, 19), legs=[], tail=(0, -1), up=True, arms='right'),
}


def draw(p='stand', dy=0, eyes='open', prop=None, mouth=False, arms=None, extra=None):
    P = POSES[p]
    cv = Canvas()
    bx, by, bw, bh = P['body']
    by += dy
    hx, hy = P['head']
    hy += dy
    up = P['up']

    # ---- bushy ringed tail (behind) ----
    tx0, ty0 = (bx - bw + 1, by - 1) if not up else (bx - 5, by + 6)
    wag_x, wag_y = P['tail']
    tail = set()
    centres = []
    for i in range(9):
        t = i / 8.0
        if up:
            cx, cy = tx0 - 3 - i * 1.2 + wag_y * t, ty0 + 2 - i * 0.2
        else:
            cx, cy = tx0 - 2 - i * 1.4 + wag_x * t, ty0 - 1 - i * 1.0 + wag_y * t * 2
        centres.append((cx, cy))
        tail |= ellipse_mask(cx, cy, 3.2 - t * 0.8, 3.2 - t * 0.8)
    cv.fill(tail, FUR, OUT)
    tin = interior(tail)
    for (x, y) in tin:                               # alternating dark rings along the tail
        i = min(range(len(centres)), key=lambda k: (centres[k][0] - x) ** 2 + (centres[k][1] - y) ** 2)
        if i in (2, 3, 6, 7) or i == 8:
            cv.set(x, y, MASK)

    # ---- legs ----
    def leg(x, lift, color, top):
        foot = GROUND - lift
        for y in range(top, foot + 1):
            for d in range(4):
                edge = d in (0, 3) or y == foot
                cv.set(x + d, y, OUT if edge else (MASK if y >= foot - 2 else color))
    if not up:
        for (x, lift) in P['legs']:
            leg(x + 2, lift, SHD, by + 2)

    # ---- body ----
    body = ellipse_mask(bx + 0.5, by + 0.5, bw, bh)
    if up:   # hind feet under an upright body
        by = GROUND - 2 - bh + (by - P['body'][1])
        cv.pattern(bx - 6, GROUND - 3, ['OOOOO', 'OMMMO', 'OMMMO', 'OOOOO'], {'O': OUT, 'M': MASK})
        cv.pattern(bx + 2, GROUND - 3, ['OOOOO', 'OMMMO', 'OMMMO', 'OOOOO'], {'O': OUT, 'M': MASK})
    cv.fill(body, FUR, OUT)
    bin_ = interior(body)
    for (x, y) in ellipse_mask(bx + (2 if not up else 1), by + (3 if not up else 1), bw - 4, bh - 3) & bin_:
        if (not up and y >= by + 2) or up:
            cv.set(x, y, CRM)
    if not up:
        for (x, lift) in P['legs']:
            leg(x, lift, FUR, by + 2)

    # ---- props behind the head ----
    if prop == 'box' and p == 'dig':
        cv.pattern(41, 37, ["OOOOOOOOOOOO", "OBBBBBBBBBBO", "OBDBBBBBBDBO", "OBBBBBBBBBBO", "OBDBBBBBBDBO", "OBBBBBBBBBBO", "OBBBBBBBBBBO", "OBBBBBBBBBBO", "OOOOOOOOOOOO"],
                   {'O': OUT, 'B': BOX, 'D': BOXD})

    # ---- head ----
    head = ellipse_mask(hx + 0.5, hy + 0.5, 8, 7)
    ear = ['.OOO.', 'OHHHO', 'OFFFO']
    cv.pattern(hx - 7, hy - 8, ear, {'O': OUT, 'H': HI, 'F': FUR})
    cv.pattern(hx + 1, hy - 8, ear, {'O': OUT, 'H': HI, 'F': FUR})
    cv.fill(head, FUR, OUT)
    hin = interior(head)
    # light face, then the dark bandit mask band across the eyes
    for (x, y) in hin:
        if y >= hy - 3:
            cv.set(x, y, HI)
    cv.pattern(hx - 1, hy - 6, ['M', 'M'], {'M': MASK}, clip=hin)                      # forehead stripe
    cv.pattern(hx - 6, hy - 2, ['MMMM..MMMMMM', 'MMMMMMMMMMMM', '.MMM....MMM.'], {'M': MASK}, clip=hin)
    cv.pattern(hx + 2, hy + 2, ['.CCCCCC', 'CCCCCCC', '.CCCCC.'], {'C': CRM}, clip=hin)  # muzzle
    if eyes in ('open', 'wide', 'sly'):
        e = {'open': ['WE', 'EE'], 'wide': ['WEE', 'EEE'], 'sly': ['EE', 'WE']}[eyes]
        cv.pattern(hx + 3, hy - 2, e, {'E': EYE, 'W': WHT}, clip=hin)
        cv.pattern(hx - 3, hy - 2, ['WE', 'EE'] if eyes != 'sly' else ['EE', 'WE'], {'E': EYE, 'W': WHT}, clip=hin)
    elif eyes == 'closed':
        cv.pattern(hx + 3, hy - 1, ['WW'], {'W': HI}, clip=hin)
        cv.pattern(hx - 3, hy - 1, ['WW'], {'W': HI}, clip=hin)
    elif eyes == 'happy':
        cv.pattern(hx + 3, hy - 2, ['.W.', 'W.W'], {'W': WHT}, clip=hin)
        cv.pattern(hx - 3, hy - 2, ['.W', 'W.'], {'W': WHT}, clip=hin)
    cv.pattern(hx + 7, hy + 1, ['EE', 'EE'], {'E': EYE})                               # nose
    cv.pattern(hx + 4, hy + 4, ['E.E', '.E.'] if not mouth else ['EEE', 'EPE'], {'E': EYE, 'P': PNK}, clip=hin)
    cv.pattern(hx - 5, hy + 2, ['P'], {'P': PNK}, clip=hin)

    # ---- arms (upright poses): dark glove paws ----
    which = arms or P.get('arms')
    if up:
        reach = ['.OOO.', 'OMMMO', 'OMMMO', 'OFFFO', 'OFFFO', 'OFFFO', 'OFFFO', 'OFFFO', '.OFO.']
        bent = ['OOOOO', 'OFFMO', 'OOOOO']
        if which == 'left':
            cv.pattern(hx + 6, hy - 9, reach, {'O': OUT, 'M': MASK, 'F': FUR})
            cv.pattern(hx + 4, hy + 9, bent, {'O': OUT, 'F': FUR, 'M': MASK})
        elif which == 'right':
            cv.pattern(hx - 9, hy - 9, reach, {'O': OUT, 'M': MASK, 'F': FUR})
            cv.pattern(hx + 4, hy + 7, bent, {'O': OUT, 'F': FUR, 'M': MASK})
        else:   # paws held together in front (peek / snack)
            cv.pattern(hx + 5, hy + 9, ['OOOO', 'OMMO', 'OOOO'], {'O': OUT, 'M': MASK})

    # ---- props in front ----
    if prop == 'apple':
        cv.pattern(hx + 7, hy + 5, ['..L.', '.AAA', 'AAWA', 'AAAA', '.AA.'], {'A': APPLE, 'L': LEAF, 'W': WHT})
    if prop == 'bitten':
        cv.pattern(hx + 7, hy + 5, ['..L.', '.AA.', 'AAW.', 'AAA.', '.AA.'], {'A': APPLE, 'L': LEAF, 'W': WHT})
    if prop == 'box' and p != 'dig':      # carried on his back
        cv.pattern(bx - 6, by - bh - 6, ["OOOOOOOOOO", "OBBBBBBBBO", "OBDBBBBDBO", "OBBBBBBBBO", "OOOOOOOOOO"], {'O': OUT, 'B': BOX, 'D': BOXD})
    if prop == 'sock':
        cv.pattern(45, 30, ['.SS', 'SSS', 'SS.', 'S..'], {'S': SOCK})
    if extra:
        extra(cv)
    return cv.image()


def zz(n):
    def f(cv):
        for i in range(n):
            cv.pattern(48 + i * 4, 24 - i * 5, ['ZZZ', '.Z.', 'ZZZ'], {'Z': rgb('#6A5A9A')})
    return f


def bang(cv):
    cv.pattern(52, 14, ['OO', 'OO', 'OO', '..', 'OO'], {'O': OUT})


CLIPS = {
    "idle": [dict(), dict(eyes='sly'), dict(), dict(eyes='sly')],
    "sleep": [dict(p='low2', eyes='closed', extra=zz(1)), dict(p='low2', eyes='closed', extra=zz(2)), dict(p='low2', eyes='closed', extra=zz(3)), dict(p='low2', eyes='closed', extra=zz(2))],
    "happy": [dict(p='situp', eyes='happy', extra=lambda cv: sparkle(cv, 44, 10)), dict(p='situp', eyes='happy', dy=-2), dict(p='situp', eyes='happy', extra=lambda cv: sparkle(cv, 20, 12)),
              dict(p='situp', eyes='happy', dy=-2), dict(p='situp', eyes='happy'), dict(eyes='happy')],
    "curious": [dict(eyes='wide'), dict(p='situp', eyes='wide', extra=bang), dict(p='situp', eyes='wide', extra=bang), dict(eyes='wide')],
    "startled": [dict(eyes='wide', extra=bang), dict(p='situp', eyes='wide', dy=-2), dict(p='situp', eyes='wide'), dict(eyes='wide')],
    "pet_reaction": [dict(p='situp', eyes='happy', extra=lambda cv: heart(cv, 40, 6)), dict(p='situp', eyes='happy', extra=lambda cv: heart(cv, 42, 4)),
                     dict(p='situp', eyes='happy', extra=lambda cv: heart(cv, 44, 2)), dict(p='situp', eyes='happy')],
    "blink": [dict(eyes='sly'), dict(eyes='closed'), dict(eyes='sly')],
    "scurry": [dict(p='low1'), dict(p='low2', dy=-1), dict(p='low1'), dict(p='low2', dy=-1),
               dict(p='low1'), dict(p='low2', dy=-1), dict(p='low1'), dict(p='low2', dy=-1)],
    "climb": [dict(p='climb1'), dict(p='climb1', dy=-1), dict(p='climb2'), dict(p='climb2', dy=-1),
              dict(p='climb1'), dict(p='climb1', dy=-1), dict(p='climb2'), dict(p='climb2', dy=-1)],
    "peek": [dict(p='low2', eyes='closed'), dict(p='low2', eyes='sly'), dict(p='situp', eyes='wide'), dict(p='situp', eyes='sly')],
    "rummage": [dict(p='dig', prop='box'), dict(p='dig', prop='box', dy=1), dict(p='dig', prop='box'), dict(p='dig', prop='box', dy=1, extra=bang),
                dict(p='situp', eyes='happy', prop='sock'), dict(p='situp', eyes='sly', prop='sock'), dict(p='dig', prop='box'), dict(p='dig', prop='box', dy=1)],
    "carry": [dict(p='step1', prop='box', eyes='sly'), dict(p='stand', prop='box', dy=-1, eyes='sly'), dict(p='step2', prop='box', eyes='sly'),
              dict(p='stand', prop='box', eyes='sly'), dict(p='step1', prop='box', eyes='sly'), dict(p='stand', prop='box', dy=-1, eyes='sly')],
    "snack": [dict(p='situp', prop='apple', eyes='wide'), dict(p='situp', prop='apple', mouth=True), dict(p='situp', prop='bitten', eyes='happy'),
              dict(p='situp', prop='bitten', mouth=True), dict(p='situp', prop='bitten', eyes='happy'), dict(p='situp', eyes='happy')],
}


if __name__ == "__main__":
    clips = {name: [draw(**dict(frame)) for frame in frames] for name, frames in CLIPS.items()}
    write_character("bandit", clips, PALETTES, load_registry(), anchor_x=30.5, preview="--preview" in sys.argv)
