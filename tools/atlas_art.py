#!/usr/bin/env python3
"""
Draws Atlas the owl, pixel by pixel, from the concept sheet.

Output (same format as Zorro & Bruno): src/App/Art/atlas.json and
src/App/Art/atlas/<clip>.png, a strip of 60x50 cells, feet on row 48.

Every frame is built from the same parts (body, face, eyes, wings, feet, book), so
changing a colour or a part here updates every animation. Run:
    python3 tools/atlas_art.py            (writes the art)
    python3 tools/atlas_art.py --preview  (also writes a big contact sheet to /tmp)
"""
import json, os, sys
from PIL import Image

CELL_W, CELL_H, GROUND = 60, 50, 48
CX = 30            # owl's centre column

# ---- Palette (from the concept sheet) ----
T = None
O = (62, 34, 24, 255)      # outline, darkest brown
D = (110, 62, 36, 255)     # dark brown (wing shading)
B = (150, 90, 52, 255)     # brown (main feathers)
L = (205, 146, 88, 255)    # tan (wing highlights, chevrons)
C = (248, 226, 190, 255)   # cream (face, belly)
P = (244, 166, 160, 255)   # pink cheeks
E = (30, 18, 16, 255)      # eyes
W = (255, 255, 255, 255)   # eye shine
K = (82, 44, 28, 255)      # beak
F = (92, 52, 30, 255)      # feet
BL = (62, 102, 168, 255)   # book cover
BD = (38, 64, 118, 255)    # book cover shadow / outline
PG = (250, 246, 234, 255)  # pages


def rgb_hex(c):
    """Return the six-digit colour form consumed by SpriteLibrary."""
    return "#{:02X}{:02X}{:02X}".format(c[0], c[1], c[2])


# Atlas predates the registry skin system, but his existing pixels already use
# named flat colours. Recolouring those exact colours keeps every animation's
# geometry, timing and anchors identical across skins.
PALETTES = {
    "default": {},
    "snowy": {
        rgb_hex(O): "#4A4F5A", rgb_hex(D): "#737A88", rgb_hex(B): "#BFC6D2",
        rgb_hex(L): "#E3E7ED", rgb_hex(C): "#FFF7E8", rgb_hex(P): "#F3A9B8",
        rgb_hex(K): "#6B526B", rgb_hex(F): "#8A6A55", rgb_hex(BL): "#6C83B0",
        rgb_hex(BD): "#4D6088",
    },
    "midnight": {
        rgb_hex(O): "#241C2B", rgb_hex(D): "#392C4A", rgb_hex(B): "#4D3D69",
        rgb_hex(L): "#75618E", rgb_hex(C): "#DED7E9", rgb_hex(P): "#E09AAE",
        rgb_hex(K): "#8B5E76", rgb_hex(F): "#65495B", rgb_hex(BL): "#5F4B85",
        rgb_hex(BD): "#342A52",
    },
    "sakura": {
        rgb_hex(O): "#4A2930", rgb_hex(D): "#7B4A58", rgb_hex(B): "#B76C83",
        rgb_hex(L): "#E8A6AB", rgb_hex(C): "#FFF0D0", rgb_hex(P): "#FFB0B8",
        rgb_hex(K): "#8A5660", rgb_hex(F): "#A9736A", rgb_hex(BL): "#8A6F9E",
        rgb_hex(BD): "#5E4C70",
    },
}


class Canvas:
    def __init__(self):
        self.px = [[T] * CELL_W for _ in range(CELL_H)]

    def set(self, x, y, c):
        if 0 <= x < CELL_W and 0 <= y < CELL_H and c is not None:
            self.px[y][x] = c

    def get(self, x, y):
        if 0 <= x < CELL_W and 0 <= y < CELL_H:
            return self.px[y][x]
        return T

    def pattern(self, x0, y0, rows, colors, mirror=False, clip=None):
        """Paint a text pattern; '.' is transparent. clip: only paint inside this set of pixels."""
        for j, row in enumerate(rows):
            if mirror:
                row = row[::-1]
            for i, ch in enumerate(row):
                if ch != '.':
                    if clip is not None and (x0 + i, y0 + j) not in clip:
                        continue
                    self.set(x0 + i, y0 + j, colors[ch])

    def image(self):
        img = Image.new("RGBA", (CELL_W, CELL_H))
        for y in range(CELL_H):
            for x in range(CELL_W):
                if self.px[y][x] is not None:
                    img.putpixel((x, y), self.px[y][x])
        return img


def fill_shape(cv, mask, fill, outline=O):
    """mask: set of (x,y). Edge pixels get the outline colour."""
    for (x, y) in mask:
        edge = any((x + dx, y + dy) not in mask for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
        cv.set(x, y, outline if edge else fill)


def body_mask(top, half_widths, shift=0):
    """Rows of a symmetric blob centred between columns CX-1 and CX (even width)."""
    m = set()
    for j, hw in enumerate(half_widths):
        if hw <= 0:
            continue
        for x in range(CX - hw, CX + hw):
            m.add((x + shift, top + j))
    return m


# Egg-shaped owl: head (rows 0-10) flows into a round body. Half-widths per row.
BODY_HW = [9, 10, 11, 11, 11, 11, 11, 11, 11, 11, 10, 10, 10, 11, 11, 11, 12, 12, 12, 11, 11, 10, 8]
BODY_H = len(BODY_HW)        # 23 rows; feet add 2 more


def draw_owl(cv, *, dy=0, eyes="open", wings="folded", tilt=0, feet="stand", side=False,
             book=False, squash=0, beak_open=False, flap_y=0, lean=0):
    """
    dy: move the whole owl up (negative) or down; squash: rows taken off the body (breathing / landing);
    eyes: open | half | closed | happy | look | wide ; wings: folded | half | up | spread | down | hug ;
    tilt: -1/0/1 head tilt; feet: stand | stepL | stepR | tucked ; side: 3/4 view facing right.
    """
    foot_rows = 2
    bottom = GROUND - (foot_rows if feet != "tucked" else 0) + dy
    hw = BODY_HW[:]
    if squash > 0:
        # Breathing/landing: drop a middle row, the owl gets a touch shorter and rounder.
        for _ in range(squash):
            hw.pop(14)
    top = bottom - len(hw) + 1
    sx = lean
    m = body_mask(top, hw, sx)
    fill_shape(cv, m, B)
    inner = {(x, y) for (x, y) in m
             if all((x + dx, y + dy) in m for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))}

    # --- Ear tufts (move with the head tilt) ---
    tl, tr = (-tilt, tilt)
    tuft = ["O....", "OO...", "OBO..", "OBBO.", "OBBBO"]
    cv.pattern(CX - 10 + sx, top - 3 + tl, tuft, {'O': O, 'B': B})
    cv.pattern(CX + 5 + sx, top - 3 + tr, tuft, {'O': O, 'B': B}, mirror=True)
    for x in range(CX - 6, CX + 6):      # flat brow between the tufts
        cv.set(x + sx, top + 1, B)

    # --- Face disc: two cream circles ---
    fx = 3 if side else 0
    face_l = ["..CCCC..", ".CCCCCC.", "CCCCCCCC", "CCCCCCCC", "CCCCCCCC", ".CCCCCC.", "..CCCC.."]
    hy = top + 2
    if not side:
        cv.pattern(CX - 9 + sx, hy + tl, face_l, {'C': C}, clip=inner)
        cv.pattern(CX + 1 + sx, hy + tr, face_l, {'C': C}, clip=inner)
    else:
        # 3/4 view facing right: the near disc is full, the far one is half hidden
        cv.pattern(CX - 6 + sx, hy, face_l, {'C': C}, clip=inner)
        cv.pattern(CX + 2 + sx, hy, face_l, {'C': C}, clip=inner)
        for y in range(hy, hy + 7):
            for x in range(CX - 11 + sx, CX - 4 + sx):
                if cv.get(x, y) == C:
                    cv.set(x, y, B)

    # --- Eyes ---
    def eye(x, y):
        if eyes in ("open", "wide", "look"):
            pat = [".EE.", "EWEE", "EEEE", ".EE."]
            if eyes == "look":
                pat = [".EE.", "EEWE", "EEEE", ".EE."]
            cv.pattern(x, y, pat, {'E': E, 'W': W})
            if eyes == "wide":
                cv.set(x + 1, y + 2, W)
        elif eyes == "half":
            cv.pattern(x, y + 1, ["EEEE", ".EE."], {'E': E})
        elif eyes == "closed":
            cv.pattern(x, y + 2, ["EEEE"], {'E': E})
        elif eyes == "happy":
            cv.pattern(x, y + 1, [".EE.", "E..E"], {'E': E})
    ex = 3 if side else 0
    eye(CX - 7 + sx + ex, hy + 1 + tl)
    eye(CX + 3 + sx + ex, hy + 1 + tr)

    # --- Cheeks ---
    if not side:
        cv.pattern(CX - 8 + sx, hy + 5 + tl, ["PP"], {'P': P}, clip=inner)
        cv.pattern(CX + 6 + sx, hy + 5 + tr, ["PP"], {'P': P}, clip=inner)
    else:
        cv.pattern(CX + 6 + sx + 1, hy + 5, ["PP"], {'P': P}, clip=inner)

    # --- Beak ---
    bx = CX - 1 + sx + ex
    by = hy + 4 + (tl + tr) // 2
    if beak_open:
        cv.pattern(bx, by, ["KK", "..", "KK"], {'K': K})
        cv.set(bx, by + 1, (180, 70, 70, 255)); cv.set(bx + 1, by + 1, (180, 70, 70, 255))
    else:
        cv.pattern(bx, by, ["KK", "KK", ".K" if side else "KK"], {'K': K})

    # --- Belly: cream oval with tan chevrons ---
    belly_top = top + 11
    belly = ["..CCCCCC..", ".CCCCCCCC.", "CCCCCCCCCC", "CCCCCCCCCC", "CCCCCCCCCC", "CCCCCCCCCC",
             ".CCCCCCCC.", "..CCCCCC.."]
    belly = belly[: max(4, len(belly) - squash)]
    bxo = CX - 5 + sx + (2 if side else 0)
    cv.pattern(bxo, belly_top, belly, {'C': C})
    cv.pattern(bxo + 1, belly_top + 2, ["L.L..L.L", ".L....L."], {'L': L})
    if len(belly) >= 7:
        cv.pattern(bxo + 3, belly_top + 4, ["L..L", ".LL."], {'L': L})

    # --- Wings ---
    wy = top + 11
    if wings in ("folded", "hug"):
        wing = [".OO..", "OBBO.", "OBLBO", "OBLBO", "OBLDO", "OBDDO", "OBDDO", "OBDDO", ".ODDO", "..ODO", "...OO"]
        if squash:
            wing = wing[: len(wing) - squash]
        cols = {'O': O, 'B': B, 'L': L, 'D': D}
        if not side:
            cv.pattern(CX - 13 + sx, wy, wing, cols)
            cv.pattern(CX + 8 + sx, wy, wing, cols, mirror=True)
        else:
            # near wing lies along the body's side, a little behind the face
            cv.pattern(CX - 9 + sx, wy, wing, cols)
    else:
        # Left wing; the right end of each row joins the shoulder. Mirrored for the right wing.
        spans = {
            "up":     (["OO..........", "OBOO........", "OBBBOO......", ".OBLLBBOO...", ".OBLLLDBBOOO", "..OBDDDDDDBO", "..OODDDDDDO.", "....OOOOOO.."], -7),
            "half":   (["....OOO.....", "...OBBBOO...", "..OBBLLBBOO.", "...OODDLLBBO", ".....OODDDBO", ".......OOOO."], -4),
            "spread": (["......OOOOOO", "..OOOOBBBBBO", ".OBBBBLLLBBO", "OBBLLLLLDDBO", "OODDDDDDDDO.", ".O.O.O.OOO.."], -2),
            "down":   ([".........OOO", ".......OOBBO", ".....OOBLLBO", "...OOBLLDDO.", ".OOBLDDDOO..", "OBDDOOO.....", ".OO........."], 0),
        }
        rows, oy = spans[wings]
        cols = {'O': O, 'B': B, 'L': L, 'D': D}
        cv.pattern(CX - 21 + sx, wy + oy + flap_y, rows, cols)
        cv.pattern(CX + 9 + sx, wy + oy + flap_y, rows, cols, mirror=True)
        # shoulders: keep a brown edge where wing meets body
        pass

    # --- Book (study) held in front of the belly ---
    if book:
        bk = ["OOOOOOO.OOOOOOO", "OPPPPPPOPPPPPPO", "OPLLLPPOPLLLPPO", "OPPPPPPOPPPPPPO",
              "OPLLLLPOPLLLLPO", "OPPPPPPOPPPPPPO", "OBBBBBBOBBBBBBO", "OOOOOOOOOOOOOOO"]
        cv.pattern(CX - 8 + sx, top + 12, bk, {'O': BD, 'B': BL, 'P': PG, 'L': (190, 176, 160, 255)})
        # wing tips holding the book
        cv.pattern(CX - 10 + sx, top + 15, [".OO", "OBO", "OOO"], {'O': O, 'B': B})
        cv.pattern(CX + 6 + sx, top + 15, ["OO.", "OBO", "OOO"], {'O': O, 'B': B})

    # --- Feet ---
    if feet != "tucked":
        fy = bottom + 1
        left, right = (CX - 5 + sx, CX + 2 + sx)
        if side:
            left, right = left + 2, right + 1
        lft = ["FFF", "F.F"]
        if feet == "stepL":
            cv.pattern(left - 1, fy - 1, lft, {'F': F}); cv.pattern(right, fy, lft, {'F': F})
        elif feet == "stepR":
            cv.pattern(left, fy, lft, {'F': F}); cv.pattern(right + 1, fy - 1, lft, {'F': F})
        else:
            cv.pattern(left, fy, lft, {'F': F}); cv.pattern(right, fy, lft, {'F': F})
    else:
        cv.pattern(CX - 3 + sx, bottom + 1 - 1, ["F..F"], {'F': F})


def frame(**kw):
    cv = Canvas()
    extra = kw.pop("extra", None)
    draw_owl(cv, **kw)
    if extra:
        extra(cv)
    return cv.image()


def zzz(n):
    big = ["ZZZZ", "..Z.", ".Z..", "ZZZZ"]
    small = ["ZZZ", ".Z.", "ZZZ"]
    def f(cv):
        spots = [(CX + 11, 22, small), (CX + 15, 16, big), (CX + 20, 9, big)]
        for i in range(n):
            x, y, g = spots[i]
            cv.pattern(x, y, g, {'Z': (96, 74, 140, 255)})
    return f


def mark(symbol):
    pats = {
        "?": [".OOO.", "O...O", "...O.", "..O..", ".....", "..O.."],
        "!": ["OO", "OO", "OO", "OO", "..", "OO"],
    }
    def f(cv):
        cv.pattern(CX + 13, 14, pats[symbol], {'O': O})
    return f


def sparkles(cv):
    for (x, y) in ((CX - 16, 18), (CX + 15, 16)):
        cv.pattern(x, y, [".Y.", "YYY", ".Y."], {'Y': (247, 196, 64, 255)})


CLIPS = {
    # name: (seconds per frame, [frames])
    "idle":    (0.45, [dict(), dict(squash=1), dict(squash=1), dict()]),
    "blink":   (0.12, [dict(eyes="half"), dict(eyes="closed"), dict(eyes="half")]),
    "sit":     (0.6,  [dict(squash=2, feet="tucked", dy=0), dict(squash=2, feet="tucked", eyes="half")]),
    "sleep":   (0.7,  [dict(squash=2, feet="tucked", eyes="closed", extra=zzz(1)),
                       dict(squash=3, feet="tucked", eyes="closed", extra=zzz(2)),
                       dict(squash=3, feet="tucked", eyes="closed", extra=zzz(3)),
                       dict(squash=2, feet="tucked", eyes="closed", extra=zzz(2))]),
    "walk":    (0.13, [dict(eyes="look", feet="stepL", lean=-1), dict(eyes="look", dy=-1),
                       dict(eyes="look", feet="stepR", lean=1), dict(eyes="look", dy=-1),
                       dict(eyes="look", feet="stepL", lean=-1), dict(eyes="look", dy=-1)]),
    "fly":     (0.09, [dict(wings="up", feet="tucked", dy=-3), dict(wings="half", feet="tucked", dy=-3),
                       dict(wings="spread", feet="tucked", dy=-2), dict(wings="down", feet="tucked", dy=-1),
                       dict(wings="spread", feet="tucked", dy=-2), dict(wings="half", feet="tucked", dy=-3)]),
    "land":    (0.12, [dict(wings="spread", feet="stand", dy=-2), dict(wings="half", feet="stand", dy=-1),
                       dict(wings="folded", squash=2), dict(wings="folded", squash=1)]),
    "hop":     (0.1,  [dict(squash=2), dict(dy=-5, wings="half"), dict(dy=-3), dict(squash=1)]),
    "tilt":    (0.25, [dict(tilt=1), dict(tilt=1, eyes="look", extra=mark("?")), dict(tilt=1, eyes="look")]),
    "happy":   (0.2,  [dict(eyes="happy", extra=sparkles), dict(eyes="happy", dy=-1), dict(eyes="happy", extra=sparkles)]),
    "curious": (0.25, [dict(eyes="wide"), dict(eyes="wide", dy=-1, extra=mark("!")), dict(eyes="wide", extra=mark("!"))]),
    "study":   (0.5,  [dict(book=True, eyes="look"), dict(book=True, eyes="look", squash=1),
                       dict(book=True, eyes="half"), dict(book=True, eyes="look", squash=1)]),
    "talk":    (0.16, [dict(beak_open=True), dict(), dict(beak_open=True, dy=-1), dict()]),
}


def main():
    root = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "src", "App", "Art")
    out_dir = os.path.join(root, "atlas")
    os.makedirs(out_dir, exist_ok=True)
    meta = {"cellW": CELL_W, "cellH": CELL_H, "groundY": GROUND, "anchorX": CX - 0.5,
            "palettes": PALETTES, "anims": {}}
    sheets = []
    for name, (spf, frames) in CLIPS.items():
        imgs = [frame(**dict(f)) for f in frames]
        strip = Image.new("RGBA", (CELL_W * len(imgs), CELL_H))
        for i, im in enumerate(imgs):
            strip.paste(im, (i * CELL_W, 0))
        strip.save(os.path.join(out_dir, name + ".png"))
        meta["anims"][name] = {"frames": len(imgs), "seconds": spf}
        sheets.append((name, strip))
    with open(os.path.join(root, "atlas.json"), "w") as f:
        json.dump(meta, f, indent=1)
    print("wrote", len(CLIPS), "clips to", out_dir)

    if "--preview" in sys.argv:
        scale = 5
        rows = len(sheets)
        maxw = max(s.width for _, s in sheets)
        sheet = Image.new("RGBA", (maxw * scale, rows * CELL_H * scale), (252, 228, 222, 255))
        for r, (name, s) in enumerate(sheets):
            big = s.resize((s.width * scale, s.height * scale), Image.NEAREST)
            sheet.alpha_composite(big, (0, r * CELL_H * scale))
        sheet.save("/tmp/atlas_preview.png")
        print("preview: /tmp/atlas_preview.png")


if __name__ == "__main__":
    main()
