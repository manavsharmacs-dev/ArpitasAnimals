"""
Makes Arpita the same person in every outfit and every pose.
Run: python3 tools/arpita_art.py [--preview out.png]   ->  src/App/Art/arpita/<outfit>-<clip>.png and arpita.json
(strips of 120x100 cells, used by both apps)

One drawing is the master: mac/art/arpita-traditional-detail.png. Her face, hair, earrings, necklace, height and
build come from it and are copied pixel for pixel into every outfit; only the clothes differ. The walk, petting,
swimming and riding frames are made from the same picture. The check at the end fails if she changed anywhere.

To add an outfit, either
  - save a small drawing (60x50, 46 tall, feet on row 47) as mac/art/arpita-<name>.png and add it to OUTFITS
    (its own head is thrown away, only the clothes are used), or
  - save a detailed one (120x100) drawn on top of the master and add it to DETAILED;
then add its name to ArpitaArt.looks in mac/Sources/ArpitaArt.swift.
"""
import json
import sys
from pathlib import Path
from PIL import Image

ART = Path(__file__).resolve().parent.parent / "mac" / "art"
OUT = ART.parent.parent / "src" / "App" / "Art" / "arpita"
W, H, FEET = 120, 100, 95
MASTER = "traditional-detail"
DETAILED = {"traditional": "traditional-detail"}
# small drawings: how far right (in detailed pixels) puts their shoulders under her head
OUTFITS = {"red-heart": 2, "denim-tank": 0, "slate-hoodie": 0, "charcoal-hoodie": 2, "gray-sweats": 2, "lavender-hoodie": 0}
CHIN = 35                       # last row that is all head
SQUEEZE = (33, 36, 39, 42)      # rows left out of the trousers: the small drawings have longer legs than she does
LINE = (35, 17, 11, 255)
SLEEVE = {"red-heart": "b81c2b", "slate-hoodie": "5f7f92", "lavender-hoodie": "8f6f92", "gray-sweats": "a59a9c", "charcoal-hoodie": "3a2d2f"}

def load(n): return Image.open(ART / f"arpita-{n}.png").convert("RGBA")
def empty(): return Image.new("RGBA", (W, H))
def is_hair(p): return p[3] > 0 and p[0] < 72 and p[1] < 52 and p[2] < 56
def is_skin(p): return p[3] > 0 and p[0] > 140 and 60 < p[1] < 190 and p[2] < 130

def master_parts():
    """(her neck and necklace, her head with all her hair)"""
    src, neck, head = load(MASTER), empty(), empty()
    hair = set()
    for y in range(CHIN + 1, 64):
        for x in range(W):
            p = src.getpixel((x, y))
            side = x <= 56 or x >= 73
            if is_hair(p) and (side or y < 40): hair.add((x, y))
            elif y < 44 and 57 <= x <= 69 and (is_skin(p) or y < 40): neck.putpixel((x, y), p)
    # earrings hang just below the chin line
    for y in range(CHIN + 1, 38):
        for x in list(range(49, 56)) + list(range(73, 78)):
            if src.getpixel((x, y))[3]: hair.add((x, y))
    for y in range(CHIN + 1):
        for x in range(W):
            if src.getpixel((x, y))[3]: head.putpixel((x, y), src.getpixel((x, y)))
    # only hair that hangs from the head (not the outline of a sleeve)
    todo = [(x, CHIN + 1) for x in range(W) if (x, CHIN + 1) in hair]; seen = set(todo)
    while todo:
        x, y = todo.pop()
        for q in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if q in hair and q not in seen: seen.add(q); todo.append(q)
    for q in seen: head.putpixel(q, src.getpixel(q))
    return neck, head

def scale2x(im):
    """Twice the size with smooth diagonals (EPX), so small drawings match the detailed head."""
    w, h = im.size; out = Image.new("RGBA", (w * 2, h * 2)); g = lambda x, y: im.getpixel((x, y)) if 0 <= x < w and 0 <= y < h else (0, 0, 0, 0)
    for y in range(h):
        for x in range(w):
            p, a, b, c, d = g(x, y), g(x, y - 1), g(x + 1, y), g(x - 1, y), g(x, y + 1)
            q = [p] * 4
            if c == a and c != d and a != b: q[0] = a
            if a == b and a != c and b != d: q[1] = b
            if d == c and d != b and c != a: q[2] = c
            if b == d and b != a and d != c: q[3] = d
            for i, v in enumerate(q): out.putpixel((x * 2 + i % 2, y * 2 + i // 2), v)
    return out

def clothes(name):
    src = load(name)
    for y in range(50):
        for x in range(60):
            # its own head and hair go; a dark jacket stays (it's on the body, not beside it)
            if y < 16 or (y < 27 and is_hair(src.getpixel((x, y))) and name != "charcoal-hoodie" and (x <= 26 or x >= 36)):
                src.putpixel((x, y), (0, 0, 0, 0))
    rows = [y for y in range(16, 48) if y not in SQUEEZE]
    small = Image.new("RGBA", (60, len(rows)))
    for i, y in enumerate(rows): small.paste(src.crop((0, y, 60, y + 1)), (0, i))
    big, out = scale2x(small), empty()
    out.alpha_composite(big.crop((0, 0, 118, big.height)), (OUTFITS[name], FEET + 1 - big.height))
    return out

def standing(name, neck, head):
    if name in DETAILED: return load(DETAILED[name])
    out = neck.copy()
    out.alpha_composite(clothes(name))
    out.alpha_composite(head)
    # her signature: the gold necklace always shows, over whatever she's wearing
    m = load(MASTER)
    for y in range(37, 45):
        for x in range(58, 68):
            p = m.getpixel((x, y))
            if p[3] and p[0] > 170 and p[1] > 115 and p[2] < 90: out.putpixel((x, y), p)
    return out

# ---------- Faces (nothing outside her face changes) ----------

FACE = (55, 19, 77, 36)
SKIN, BLUSH = (238, 150, 93, 255), (240, 128, 112, 255)

def stamp(im, x, y, rows, colors):
    for j, row in enumerate(rows):
        for i, c in enumerate(row):
            if c in colors: im.putpixel((x + i, y + j), colors[c])

def face(im, mood):
    im = im.copy()
    for x0, x1, y0 in ((57, 63, 22), (69, 73, 21)):             # her eyes make way
        for y in range(y0, 29):
            for x in range(x0, x1 + 1): im.putpixel((x, y), SKIN)
    if mood == "blink":
        stamp(im, 57, 25, ("k.....k", ".kkkkk."), {"k": LINE}); stamp(im, 69, 25, ("k...k", ".kkk."), {"k": LINE}); return im
    if mood == "love":
        red = {"r": (226, 38, 66, 255), "h": (255, 178, 190, 255), "d": (158, 16, 42, 255)}
        stamp(im, 56, 21, (".rr.rr..", "rhhrrrr.", "rhrrrrd.", ".rrrrd..", "..rrd...", "...d...."), red)
        stamp(im, 68, 21, (".rr.rr.", "rhhrrrr", "rhrrrrd", ".rrrrd.", "..rrd..", "...d..."), red)
    else:                                                       # laughing: eyes squeezed shut
        stamp(im, 57, 23, ("..kkk..", ".k...k.", "k.....k"), {"k": LINE}); stamp(im, 69, 23, (".kkk.", "k...k"), {"k": LINE})
    stamp(im, 62, 29, ("mwwwwwwm", "mmmmmmmm", ".mttttm.", "..mttm.."), {"m": (110, 22, 30, 255), "w": (255, 250, 240, 255), "t": (226, 92, 100, 255)})
    for x, y in ((57, 29), (58, 29), (57, 30), (58, 30), (72, 28), (73, 28), (72, 29), (73, 29)): im.putpixel((x, y), BLUSH)
    return im

def moved(im, dx, dy):
    o = empty(); o.paste(im, (dx, dy)); return o

def fists(im, name, up):
    """Both fists up by her cheeks: she can't take how cute it is."""
    sleeve, edge, skin = SLEEVE.get(name, "ee965d"), "24110b", "ee965d"
    for x, d in ((50, 1), (73, -1)):
        rect(im, x - 1, 43 - up, 8, 12, edge); rect(im, x, 47 - up, 6, 8, sleeve); rect(im, x - 1, 37 - up, 8, 8, edge); rect(im, x, 38 - up, 6, 6, skin)
        rect(im, x + 1, 40 - up, 5, 1, "c87545"); rect(im, x, 45 - up, 6, 2, "e2a644")
    return im

# ---------- Poses: all from the standing picture, all below the head ----------

def legs(im, phase):
    if phase == 0: return im.copy()
    top, amount = 70, [0, 3, 0, -3][phase]
    out = im.copy(); out.paste((0, 0, 0, 0), (0, top, W, H))
    for side in (1, -1):
        for y in range(top, H):
            for x in (range(0, 60) if side > 0 else range(60, W)):
                p = im.getpixel((x, y))
                if not p[3]: continue
                a = amount * side; dx = x + round(a * (y - top) / 26); dy = y - (1 if a > 0 and y > 84 else 0)
                if 0 <= dx < W: out.putpixel((dx, dy), p)
    return out

def rect(im, x, y, w, h, c):
    c = (int(c[:2], 16), int(c[2:4], 16), int(c[4:], 16), 255)
    for yy in range(y, y + h):
        for xx in range(x, x + w):
            if 0 <= xx < W and 0 <= yy < H: im.putpixel((xx, yy), c)

def scuba(im):
    edge, rim = "24110b", "197c87"
    # the tank sits behind her, peeking out beside her hair
    tank = empty()
    rect(tank, 39, 46, 12, 27, edge); rect(tank, 40, 48, 10, 23, "d8a943"); rect(tank, 41, 50, 2, 18, "f6d979"); rect(tank, 42, 43, 6, 4, edge); rect(tank, 39, 56, 12, 2, edge)
    tank.alpha_composite(im); im = tank
    # mask: tinted glass, so they're still her eyes behind it
    for y in range(20, 30):
        for x in range(55, 77):
            r, g, bl, _ = im.getpixel((x, y)); t = 0.42
            im.putpixel((x, y), (round(r * (1 - t) + 120 * t), round(g * (1 - t) + 222 * t), round(bl * (1 - t) + 228 * t), 255))
    for x, y, w, h in ((54, 18, 24, 2), (54, 30, 24, 2), (53, 19, 2, 12), (77, 19, 2, 12)): rect(im, x, y, w, h, edge)
    for x, y, w, h in ((55, 19, 22, 1), (55, 30, 22, 1), (54, 20, 1, 10), (77, 20, 1, 10)): rect(im, x, y, w, h, rim)
    rect(im, 57, 21, 5, 1, "d9f5eb"); rect(im, 57, 22, 2, 1, "d9f5eb"); rect(im, 47, 23, 6, 3, edge)
    # mouthpiece, with the hose going round to the tank
    rect(im, 64, 32, 7, 4, edge); rect(im, 65, 33, 5, 2, rim)
    for x, y in ((71, 34), (72, 35), (73, 36), (73, 37), (73, 38), (72, 39), (71, 40)): rect(im, x, y, 2, 2, edge)
    # fins over her feet
    im.paste((0, 0, 0, 0), (36, 91, 90, H))
    for x in (46, 63):
        rect(im, x + 2, 88, 10, 4, edge); rect(im, x + 3, 89, 8, 2, rim)
        rect(im, x - 1, 91, 16, 5, edge); rect(im, x, 92, 14, 3, "42b9bd"); rect(im, x + 4, 92, 1, 3, rim); rect(im, x + 9, 92, 1, 3, rim)
    return im

def reach(im, name):
    """Her arm held out in front, to pet someone or hold on to Manav's fin (instead of hanging by her side)."""
    edge, skin, light = "24110b", "ee965d", "ffb27c"
    sleeve = SLEEVE.get(name, skin)
    if name not in DETAILED:                                    # the arm that was hanging there
        for y in range(52, 72):
            for x in range(75, 90): im.putpixel((x, y), (0, 0, 0, 0))
            if im.getpixel((74, y))[3]: im.putpixel((74, y), LINE)
        for y in range(58, 78):
            for x in range(68, 76):
                if is_skin(im.getpixel((x, y))) or (y > 66 and x > 71): im.putpixel((x, y), (0, 0, 0, 0))
    rect(im, 71, 47, 11, 8, edge); rect(im, 71, 48, 10, 6, sleeve); rect(im, 81, 49, 10, 6, edge); rect(im, 81, 50, 9, 4, skin); rect(im, 83, 50, 6, 1, light); rect(im, 80, 49, 2, 5, "e2a644")
    return im

def strip(frames):
    s = Image.new("RGBA", (W * len(frames), H))
    for i, f in enumerate(frames): s.paste(f, (i * W, 0))
    return s

def main():
    neck, head = master_parts()
    OUT.mkdir(exist_ok=True)
    pics = {n: standing(n, neck, head) for n in [*DETAILED, *OUTFITS]}
    for n, im in pics.items():
        walk = [legs(im, i) for i in range(4)]
        love = [moved(fists(face(im, "love"), n, i % 2), dx, dy) for i, (dx, dy) in enumerate(((0, 0), (1, 0), (0, 0), (-1, 0)))]
        laugh = [moved(face(im, "laugh"), 0, d) for d in (0, -1, 0, -1)]
        clips = {"idle": [im] * 9 + [face(im, "blink")], "walk": walk, "pet": [reach(im.copy(), n), face(reach(im.copy(), n), "laugh")], "carry": [reach(face(w, "laugh"), n) for w in walk],
                 "love": love, "laugh": laugh, "swim": [scuba(legs(im, i)) for i in range(4)], "ride": [reach(scuba(im.copy()), n)]}
        for c, frames in clips.items(): strip(frames).save(OUT / f"{n}-{c}.png")
        # Is she still herself? Same head and hair, pixel for pixel, the same height, about the same width.
        for f in (im, *walk, *clips["idle"], *clips["pet"], *clips["carry"], laugh[0]):
            for y in range(H):
                for x in range(W):
                    h = head.getpixel((x, y))
                    assert not h[3] or f.getpixel((x, y)) == h or (y > 46 and x > 70) or (FACE[0] <= x <= FACE[2] and FACE[1] <= y <= FACE[3] and f is not im), f"{n}: her head changed at {x},{y}"
        b = im.getbbox()
        assert (b[1], b[3]) == (4, 96) and 34 <= b[2] - b[0] <= 48, f"{n}: wrong size {b}"
        gold = sum(1 for y in range(36, 46) for x in range(57, 70) if (lambda p: p[0] > 170 and p[1] > 115 and p[2] < 90)(im.getpixel((x, y))))
        assert gold > 12, f"{n}: where's her necklace?"
    secs = {"idle": 0.35, "walk": 0.15, "pet": 0.3, "carry": 0.15, "love": 0.07, "laugh": 0.14, "swim": 0.17, "ride": 0.3}
    frames = {"idle": 10, "walk": 4, "pet": 2, "carry": 4, "love": 4, "laugh": 4, "swim": 4, "ride": 1}
    # groundY, anchor: as for every animal; "fine": drawn twice as fine, so shown at half the points per pixel
    (OUT.parent / "arpita.json").write_text(json.dumps({"cellW": W, "cellH": H, "groundY": FEET, "anchorX": 60, "fine": 2,
        "outfits": {"default": "red-heart", **{n.replace("-", "_"): n for n in pics if n != "red-heart"}}, "anims": {c: {"frames": frames[c], "seconds": t} for c, t in secs.items()}}, indent=1) + "\n")
    if "--preview" in sys.argv:
        k, o = 3, Image.new("RGB", (180 * len(pics), 620), (150, 200, 150))
        for i, n in enumerate(pics):
            for r, (c, j) in enumerate((("idle", 0), ("love", 1))):
                im = Image.open(OUT / f"{n}-{c}.png").crop((j * W + 30, 0, j * W + 90, H)).resize((180, 300), Image.NEAREST); o.paste(im, (i * 180, 5 + r * 305), im)
        o.save(sys.argv[sys.argv.index("--preview") + 1])
    print("Same face, hair, height and build in:", ", ".join(pics))

if __name__ == "__main__":
    main()
