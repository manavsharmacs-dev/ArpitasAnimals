"""
Makes Manav's pictures (id "manny") from the drawings in mac/tools/manny-art/ (one per outfit).
Run: python3 tools/manav_art.py   ->  mac/art/manny/<outfit>-<clip>.png (strips of 240x224 cells, the Mac),
     src/App/Art/manny/ and manny.json (the same at 120x112, Windows) and manny-art/preview.png
     (The Mac build copies both folders, its own last, so it always gets the fine ones.)

The drawings keep their own proportions: never stretch them to a fixed width (that once made him look 40% wider).
Every outfit has the same face. His hair is made jet black, the dot on his jaw is removed, and his soul patch stays
apart from his chin beard. Poses move the drawn arm and legs themselves; only the diving gear is drawn here.
Cells are twice as fine as the 120x112 canvas the app uses (MannyArt.swift).
"""
import json
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw

MAC = Path(__file__).resolve().parent.parent / "mac"
SRC, OUT = MAC / "tools" / "manny-art", MAC / "art" / "manny"
WIN = MAC.parent / "src" / "App" / "Art" / "manny"        # the same pictures for Windows, at half the size
W, H, TOP, TALL = 240, 224, 8, 208        # a cell, and where he stands in it
N = 1400                                  # every drawing is first brought to this height
PAD = 300                                 # room at the sides, so a lifted arm fits
BOX = {"kurta": (282, 70, 684, 1479), "casual": (292, 99, 686, 1465), "blue-zip": (250, 70, 705, 1480), "black-zip": (249, 72, 706, 1476)}
# The arm on the right: the line between it and his body (top to bottom), and the shoulder it turns on.
ARM = {"kurta": ([(335, 420), (326, 520), (326, 600), (334, 700), (339, 765), (345, 790), (347, 885)], (345, 462)),
       "casual": ([(338, 430), (338, 540), (329, 600), (334, 700), (342, 785)], (357, 480)),
       "blue-zip": ([(362, 450), (359, 600), (361, 700), (369, 790), (376, 880)], (380, 492)),
       "black-zip": ([(360, 440), (358, 600), (362, 700), (374, 800), (380, 880)], (378, 492))}
# The arm nearer to us, which is drawn whole: a mirrored copy of it is the one he lifts. Its outline, and its shoulder.
NEAR = {"kurta": ([(50, 400), (108, 408), (122, 470), (118, 560), (92, 600), (96, 690), (106, 760), (122, 800), (122, 890), (-20, 890), (-20, 400)], (70, 462)),
        "casual": ([(55, 400), (138, 420), (145, 520), (122, 585), (112, 620), (143, 740), (139, 775), (105, 818), (-20, 818), (-20, 400)], (85, 480)),
        "blue-zip": ([(60, 430), (140, 450), (150, 560), (147, 700), (149, 790), (146, 855), (115, 890), (60, 895), (-20, 895), (-20, 430)], (92, 492)),
        "black-zip": ([(60, 430), (140, 450), (148, 560), (145, 700), (149, 790), (146, 855), (115, 890), (60, 895), (-20, 895), (-20, 430)], (92, 492))}
LEGS = {"kurta": (1078, 900, 190, 1078), "casual": (800, 800, 213, 1030), "blue-zip": (818, 818, 226, 1118), "black-zip": (880, 880, 230, 1120)}   # cut, hip, middle, crotch
EYES = {"kurta": (247, 222), "casual": (267, 237), "blue-zip": (277, 222), "black-zip": (277, 222)}
MOLE = {"kurta": (172, 323), "blue-zip": (208, 325), "black-zip": (211, 324)}
LINE = (22, 14, 16, 255)

def lum(a): return (a[..., 0] * 3 + a[..., 1] * 6 + a[..., 2]) / 10
def ramp(v, lo, hi, dark, light):
    t = np.clip((v - lo) / (hi - lo), 0, 1)[..., None]
    return np.array(dark) * (1 - t) + np.array(light) * t

def load(name):
    im = Image.open(SRC / f"{name}.png").convert("RGBA").crop(BOX[name])
    im = im.resize((round(im.width * N / im.height), N), Image.LANCZOS)
    a = np.array(im).astype(float); a[a[..., 3] < 128] = 0; a[a[..., 3] >= 128, 3] = 255
    return a

def tidy_head(a, name):
    x, y = MOLE[name]; box = a[y - 13:y + 13, x - 15:x + 15]; dark = (lum(box) < 120) & (box[..., 3] > 0)
    box[dark] = a[y - 24, x + 4]
    h = a[:352]; v = lum(h); hair = (h[..., 3] > 0) & (h[..., 0:3].max(-1) < 82)
    h[hair, :3] = ramp(v, 8, 62, (7, 7, 10), (40, 42, 52))[hair]
    return a

def casual():
    """The T-shirt drawing, with the same head as the others."""
    body, head = load("casual"), tidy_head(load("kurta"), "kurta"); w = max(body.shape[1], head.shape[1]) + 30
    out = np.zeros((N, w, 4)); out[:, :body.shape[1]] = body
    neck = out[352:400, 180:264].copy(); skin = np.array((176, 104, 62, 255.0))
    out[:388] = 0
    for yy in range(352, 400):
        for xx in range(180, 264):
            p = neck[yy - 352, xx - 180]
            out[yy, xx] = p if p[0] > 130 and p[3] else skin
    dx, dy = 20, 15; keep = np.zeros(head.shape[:2], bool); keep[:345] = True; keep[345:364, 190:310] = True
    keep &= head[..., 3] > 0
    ys, xs = np.where(keep); out[ys + dy, xs + dx] = head[ys, xs]
    return out

def outfit(name):
    a = casual() if name == "casual" else tidy_head(load(name), name)
    v = lum(a); rgb = a[..., :3]; grey = (a[..., 3] > 0) & (rgb.max(-1) - rgb.min(-1) < 34); rows = np.arange(N)[:, None]
    skin = (a[..., 0] > a[..., 2] + 60) & (a[..., 0] > 110)
    if name == "blue-zip":
        beard = (rows < 364) & (np.arange(a.shape[1])[None] > 225) & (np.arange(a.shape[1])[None] < 345)
        hood = grey & ~beard & (rows > 338) & (rows < 818) & (v > 27) & (v < 132); a[hood, :3] = ramp(v, 27, 84, (66, 122, 168), (160, 210, 240))[hood]
        jeans = (a[..., 3] > 0) & ~skin & (rows >= 812) & (rows < 1318) & (v > 34) & (rgb[..., 2] > rgb[..., 0] - 14)
        a[jeans, :3] = ramp(v, 34, 165, (92, 136, 180), (214, 234, 248))[jeans]
    else:   # black clothes: cooler, with lighter folds, so they don't turn into one dark patch when small
        lo = {"kurta": N, "casual": 388, "black-zip": 338}[name]
        cloth = (a[..., 3] > 0) & ~skin & (rows > lo) & (rows < 1290) & (v < 120) & (rgb.max(-1) - rgb.min(-1) < 46) & (v > 17)
        a[cloth, :3] = ramp(v, 17, 78 if name == "black-zip" else 52, (20, 21, 26), (74, 77, 90) if name == "black-zip" else (58, 60, 71))[cloth]
    out = np.zeros((N, a.shape[1] + 2 * PAD, 4)); out[:, PAD:PAD + a.shape[1]] = a
    return Image.fromarray(np.clip(out, 0, 255).astype("uint8"), "RGBA")

def lift(im, name, angle):
    """Takes away the arm on the right and gives him a whole one there, lifted this many degrees."""
    edge, (px, py) = ARM[name]; e = [(x + PAD, y) for x, y in edge]; m = Image.new("L", im.size); d = ImageDraw.Draw(m)
    d.polygon(e + [(im.width, e[-1][1]), (im.width, e[0][1])], fill=255)
    body = im.copy(); body.paste((0, 0, 0, 0), (0, 0), m)
    hole = Image.new("L", im.size); ImageDraw.Draw(hole).line(e, fill=255, width=12); body.paste(LINE, (0, 0), hole)
    shape, (qx, qy) = NEAR[name]; m = Image.new("L", im.size); ImageDraw.Draw(m).polygon([(x + PAD, y) for x, y in shape], fill=255)
    arm = Image.new("RGBA", im.size); arm.paste(im, (0, 0), m)
    if name == "casual":      # his hand was in his pocket: give the arm one
        d = ImageDraw.Draw(arm); x, y = PAD + 112, 806; tone = im.getpixel((PAD + 80, 690))
        d.ellipse((x - 42, y - 44, x + 34, y + 48), fill=LINE); d.ellipse((x - 33, y - 52, x + 25, y + 39), fill=tone); d.line([(x + 2, y + 2), (x + 2, y + 32)], fill=(150, 84, 48, 255), width=8)
    narrow = 0.86 if "zip" in name else 1.0
    # mirrored, slimmer, and moved so its shoulder is on his other shoulder
    tx, ty = px - 14 + PAD, py + 4; arm = arm.transform(im.size, Image.AFFINE, (-1 / narrow, 0, qx + PAD + tx / narrow, 0, 1 / 0.9, qy - ty / 0.9), Image.BICUBIC)
    arm = arm.rotate(angle, Image.BICUBIC, center=(tx, ty))
    a = np.array(arm)[..., 3] > 128; ring = a.copy()
    for k in range(6): ring[1:] |= ring[:-1].copy(); ring[:-1] |= ring[1:].copy(); ring[:, 1:] |= ring[:, :-1].copy(); ring[:, :-1] |= ring[:, 1:].copy()
    body.paste(LINE, (0, 0), Image.fromarray((ring * 255).astype("uint8"))); body.alpha_composite(arm)
    return body

def step(im, name, left, right, up_l=0, up_r=0):
    """Swings each leg from the hip; `left` and `right` are how far its foot goes forward."""
    cut, hip, mid, crotch = LEGS[name]; a = np.array(im); out = a.copy(); out[cut:] = 0; mid += PAD
    for shift, up, lo, hi in ((right, up_r, mid, a.shape[1]), (left, up_l, 0, mid)):
        for y in range(cut, N):
            s = round(shift * (y - hip) / (N - hip)); yy = y - round(up * max(0, (y - crotch) / (N - crotch)))
            xs = np.where(a[y, lo:hi, 3] > 0)[0] + lo
            t = xs + s; ok = (t >= 0) & (t < a.shape[1]); out[yy, t[ok]] = a[y, xs[ok]]
    # close the gap that opens between the legs above the knees
    for y in range(cut, crotch):
        s = [round(v * (y - hip) / (N - hip)) for v in (left, right)]
        if s[1] > s[0]: out[y, mid + s[0]:mid + s[1]] = a[y, mid - 8]
    return Image.fromarray(out, "RGBA")

def small(im):
    """Down to the cell, averaging each block of the drawing, with crisp edges."""
    h = TALL; w = round(im.width * TALL / N); a = np.array(im).astype(float); a[..., :3] *= a[..., 3:] / 255
    p = np.stack([np.array(Image.fromarray(a[..., k].astype("float32"), "F").resize((w, h), Image.BOX)) for k in range(4)], -1)
    on = p[..., 3] > 120; p[..., :3] = np.where(on[..., None], p[..., :3] / np.maximum(p[..., 3:], 1) * 255, 0); p[..., 3] = on * 255
    out = Image.new("RGBA", (W, H)); s = Image.fromarray(np.clip(p, 0, 255).astype("uint8"), "RGBA")
    out.paste(s, (W // 2 - w // 2, TOP)); return out

def at(name, im, x, y):
    """Where a point of the drawing ends up in the cell."""
    w = round(im.width * TALL / N); return (x + PAD) * TALL / N + W // 2 - w // 2, y * TALL / N + TOP

def eyes(cell, name, im, kind):
    if kind == "open": return cell
    d = ImageDraw.Draw(cell); cx, cy = at(name, im, *EYES[name]); skin = cell.getpixel((round(cx - 3), round(cy + 6))); ink = (18, 13, 16, 255)
    for x0, w in ((cx - 12, 11), (cx + 5, 7)):
        x0, y0 = round(x0), round(cy); d.rectangle((x0, y0 - 3, x0 + w - 1, y0 + 3), fill=skin)
        if kind == "shut": d.line((x0 + 1, y0 + 1, x0 + w - 2, y0 + 1), fill=ink, width=2)
        else: d.line([(x0 + 1, y0 + 2), (x0 + 2, y0), (x0 + w // 2, y0 - 1), (x0 + w - 3, y0), (x0 + w - 2, y0 + 2)], fill=ink, width=2)
    return cell

def breathe(cell):
    """His chest and head sink by half a point."""
    a = np.array(cell); out = a.copy(); out[TOP - 2:122] = a[TOP - 3:121]; return Image.fromarray(out, "RGBA")

def dive_gear(cell, cx, cy, half, shoe, bottom, mouth, tank_row, strap=22, tank_x=None):
    """Mask, regulator, hose, tank and fins on a finished picture. (cx, cy): between the eyes; shoe: first row of the shoes."""
    w, h = cell.size; dark, rim, glass = (14, 42, 50, 255), (32, 138, 150, 255), (166, 230, 236)
    back = Image.new("RGBA", (w, h)); d = ImageDraw.Draw(back); a = np.array(cell)
    t = tank_row; x = tank_x if tank_x is not None else int(np.where(a[t + 36, :, 3] > 0)[0][0]) - 7          # the tank on the back
    d.rounded_rectangle((x, t, x + 19, t + 58), 7, fill=LINE); d.rounded_rectangle((x + 2, t + 2, x + 17, t + 56), 5, fill=(214, 166, 62, 255)); d.rectangle((x + 4, t + 6, x + 6, t + 52), fill=(246, 216, 122, 255))
    d.rectangle((x + 2, t + 20, x + 17, t + 22), fill=(120, 84, 30, 255)); d.rectangle((x + 6, t - 7, x + 13, t + 1), fill=LINE); d.rectangle((x + 8, t - 5, x + 11, t + 1), fill=(130, 140, 150, 255))
    # fins instead of shoes
    cols = np.where(a[shoe - 3, :, 3] > 0)[0]; runs = np.split(cols, np.where(np.diff(cols) > 1)[0] + 1)
    runs = sorted((r for r in runs if len(r) > 5), key=len)[-2:]
    if len(runs) == 1: r = runs[0]; runs = [r[:len(r) // 2], r[len(r) // 2:]]
    a[shoe - 1:] = 0; cell = Image.fromarray(a, "RGBA"); f = ImageDraw.Draw(cell); b = bottom
    for r in sorted(runs, key=lambda r: -r[0]):
        l, e = int(r[0]), int(r[-1]); y = shoe - 3
        f.polygon([(l - 1, y), (e + 1, y), (e + 18, b - 2), (e + 16, b), (l - 3, b), (l - 3, b - 7)], fill=LINE)
        f.polygon([(l + 1, y + 2), (e, y + 2), (e + 14, b - 2), (l - 1, b - 2), (l - 1, b - 7)], fill=(42, 163, 173, 255)); f.rectangle((l + 1, y + 2, e - 1, y + 5), fill=(20, 92, 104, 255))
        for k in (3, 8): f.line([(e - 4 + k, b - 8), (e + k + 1, b - 3)], fill=(128, 222, 226, 255))
    # the mask: the eyes show through it
    g = cell.load(); x0, x1, y0, y1 = cx - half, cx + half, cy - 6, cy + 6
    for yy in range(cy - 2, cy + 1):                                             # strap round the back of the head
        for xx in range(x0 - strap, x0):
            if g[xx, yy][3]: g[xx, yy] = dark if yy != cy - 1 else rim
    for yy in range(y0, y1 + 1):
        for xx in range(x0, x1 + 1):
            ex, ey = min(xx - x0, x1 - xx), min(yy - y0, y1 - yy)
            if ex + ey < 2: continue
            if ex == 0 or ey == 0 or ex + ey == 2: g[xx, yy] = dark
            elif ex == 1 or ey == 1 or ex + ey == 3: g[xx, yy] = rim
            elif g[xx, yy][3]: g[xx, yy] = tuple((g[xx, yy][i] * 62 + glass[i] * 38) // 100 for i in range(3)) + (255,)
            else: g[xx, yy] = glass + (255,)
    for xx in range(cx + 2, cx + 6): g[xx, y1 - 2] = rim
    for k in range(4): g[x0 + 4 + k, y0 + 5 - k] = (240, 253, 253, 255); g[x0 + 5 + k, y0 + 5 - k] = (240, 253, 253, 255)
    # the regulator in the mouth and its hose, over the shoulder to the tank
    mx, my = mouth; f = ImageDraw.Draw(cell)
    hose = [(x + 10, t - 4), (x + 14, t - 7), (cx - 18, t - 2), (cx - 8, t - 3), (mx - 4, my + 2)]
    f.line(hose, fill=LINE, width=5, joint="curve"); f.line(hose, fill=(70, 80, 90, 255), width=2, joint="curve")
    f.rounded_rectangle((mx - 6, my - 4, mx + 5, my + 4), 3, fill=LINE); f.rounded_rectangle((mx - 5, my - 3, mx + 4, my + 3), 2, fill=(58, 68, 78, 255)); f.rectangle((mx - 2, my - 1, mx + 1, my + 1), fill=(92, 204, 212, 255))
    back.alpha_composite(cell); return back

def dive(cell, name, im):
    cx, cy = (round(v) for v in at(name, im, *EYES[name]))
    return dive_gear(cell, cx, cy, 15, 203 if name == "kurta" else 202, 216, (cx + 5, cy + 12), 64)

def clips(name):
    im = outfit(name); still = small(im); P = lambda pic, e="open": eyes(small(pic), name, im, e)
    calm, sunk, blink = still, breathe(still.copy()), breathe(P(im, "shut"))
    s = 34 if name == "kurta" else 58
    walk = [step(im, name, s, -s, 0, 14), step(im, name, 8, 0, 0, 34), step(im, name, -s, s, 14, 0), step(im, name, 0, 8, 34, 0)]
    walking = [small(w) for w in walk]
    k = s // 2; swim = [dive(small(step(im, name, a, b)), name, im) for a, b in ((k, -k), (0, 0), (-k, k), (0, 0))]
    return {"idle": [calm, calm, calm, sunk, sunk, blink, calm, calm, sunk, sunk], "walk": walking, "run": walking,
            "pet": [P(lift(im, name, 78)), P(lift(im, name, 70))], "hug": [P(lift(im, name, 27), "happy")],
            "laugh": [P(lift(im, name, a), "happy") for a in (128, 142, 128, 114)], "love": [P(lift(im, name, 46)), P(lift(im, name, 54), "happy")],
            "swim": swim, "ride": [dive(small(lift(im, name, 76)), name, im)]}

def half(im):
    """The same picture at 120x100 a cell, for Windows."""
    a = np.array(im).astype(float); h, w = a.shape[0] // 2, a.shape[1] // 2; a[..., :3] *= a[..., 3:] / 255; p = a.reshape(h, 2, w, 2, 4).mean((1, 3)); on = p[..., 3] > 110
    p[..., :3] = np.where(on[..., None], p[..., :3] / np.maximum(p[..., 3:], 1) * 255, 0); p[..., 3] = on * 255; return Image.fromarray(np.clip(p, 0, 255).astype("uint8"), "RGBA")

SECONDS = {"idle": 0.35, "walk": 0.15, "pet": 0.3, "hug": 0.3, "laugh": 0.16, "love": 0.45, "swim": 0.17, "ride": 0.3}      # as in MannyArt.swift
def main():
    OUT.mkdir(parents=True, exist_ok=True); WIN.mkdir(parents=True, exist_ok=True); counts = {}; look = Image.new("RGBA", (W * 2 * 4, H * 2), (213, 222, 228, 255))
    for i, name in enumerate(BOX):
        for clip, frames in clips(name).items():
            s = Image.new("RGBA", (W * len(frames), H))
            for k, f in enumerate(frames): s.paste(f, (k * W, 0))
            s.save(OUT / f"{name}-{clip}.png"); counts[clip] = len(frames)
            if clip != "run": half(s).save(WIN / f"{name}-{clip}.png")        # on Windows running is walking, faster
            if clip == "idle": look.alpha_composite(frames[0].resize((W * 2, H * 2), 0), (i * W * 2, 0))
    look.save(SRC / "preview.png")
    (WIN.parent / "manny.json").write_text(json.dumps({"cellW": W // 2, "cellH": H // 2, "groundY": 107, "anchorX": 60, "fine": 2,
        "outfits": {"default": "kurta", "casual": "casual", "blue_zip": "blue-zip", "black_zip": "black-zip"}, "anims": {c: {"frames": counts[c], "seconds": t} for c, t in SECONDS.items()}}, indent=1) + "\n")

if __name__ == "__main__": main()
