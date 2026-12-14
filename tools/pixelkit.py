"""
Shared pixel-art toolkit for the companions (Sheldon onward). Same native grid as Zorro, Bruno and
Atlas: 60x50 cells, feet on row 48, hard pixels, no anti-aliasing.

A character script defines its palette, draws frames with these helpers and calls write_character().
Skins are exact colour maps over the same frames (palette swaps). "Marker" colours that look
identical in the default skin can be mapped differently per skin to act as pattern masks
(e.g. Sheldon's Galaxy stars), so no animation is ever drawn twice.
"""
import json
import os
from PIL import Image

CELL_W, CELL_H, GROUND = 60, 50, 48
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")


def rgb(hexstr):
    h = hexstr.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), 255)


def hexa(c):
    return "#%02x%02x%02x" % c[:3]


class Canvas:
    def __init__(self):
        self.px = [[None] * CELL_W for _ in range(CELL_H)]

    def set(self, x, y, c):
        if 0 <= x < CELL_W and 0 <= y < CELL_H and c is not None:
            self.px[y][x] = c

    def get(self, x, y):
        return self.px[y][x] if 0 <= x < CELL_W and 0 <= y < CELL_H else None

    def pattern(self, x0, y0, rows, colors, mirror=False, clip=None):
        """Paint text rows; '.' is transparent. clip: only paint inside this set of (x, y)."""
        for j, row in enumerate(rows):
            if mirror:
                row = row[::-1]
            for i, ch in enumerate(row):
                if ch == '.':
                    continue
                if clip is not None and (x0 + i, y0 + j) not in clip:
                    continue
                self.set(x0 + i, y0 + j, colors[ch])

    def fill(self, mask, color, outline=None):
        """Fill a set of pixels; with outline, edge pixels get the outline colour."""
        for (x, y) in mask:
            edge = outline is not None and any((x + dx, y + dy) not in mask for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            self.set(x, y, outline if edge else color)

    def image(self):
        img = Image.new("RGBA", (CELL_W, CELL_H))
        for y in range(CELL_H):
            for x in range(CELL_W):
                if self.px[y][x] is not None:
                    img.putpixel((x, y), self.px[y][x])
        return img


def ellipse_mask(cx, cy, rx, ry, top_only=False):
    m = set()
    for y in range(int(cy - ry) - 1, int(cy + ry) + 2):
        for x in range(int(cx - rx) - 1, int(cx + rx) + 2):
            dx, dy = (x + 0.5 - cx) / rx, (y + 0.5 - cy) / ry
            if dx * dx + dy * dy <= 1.0 and (not top_only or y + 0.5 <= cy):
                m.add((x, y))
    return m


def interior(mask):
    return {(x, y) for (x, y) in mask if all((x + dx, y + dy) in mask for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))}


def zzz(cv, n, x0, y0, color):
    small, big = ["ZZZ", ".Z.", "ZZZ"], ["ZZZZ", "..Z.", ".Z..", "ZZZZ"]
    spots = [(x0, y0, small), (x0 + 4, y0 - 6, big), (x0 + 9, y0 - 13, big)]
    for i in range(min(n, 3)):
        x, y, g = spots[i]
        cv.pattern(x, y, g, {'Z': color})


def sparkle(cv, x, y, color=(247, 196, 64, 255)):
    cv.pattern(x, y, [".Y.", "YYY", ".Y."], {'Y': color})


def heart(cv, x, y, fill=(232, 72, 96, 255), line=(140, 30, 50, 255)):
    cv.pattern(x, y, [".LL.LL.", "LFFLFFL", "LFFFFFL", ".LFFFL.", "..LFL..", "...L..."], {'L': line, 'F': fill})


def write_character(cid, clips, palettes, registry, anchor_x, preview=False):
    """clips: {name: [Image]} ; palettes: {skin: {hex_from: hex_to}} (default included).
    Checks every clip against the registry (frame counts) and writes the strips + json."""
    spec = registry[cid]
    anims = spec["animations"]
    out_dir = os.path.join(ROOT, "src", "App", "Art", cid)
    os.makedirs(out_dir, exist_ok=True)
    meta = {"cellW": CELL_W, "cellH": CELL_H, "groundY": GROUND, "anchorX": anchor_x,
            "anims": {}, "palettes": palettes}
    problems = []
    for name, frames in clips.items():
        if name not in anims:
            problems.append("clip not in registry: " + name)
            continue
        want = anims[name]["frames"]
        if len(frames) != want:
            problems.append("%s: %d frames, registry wants %d" % (name, len(frames), want))
        strip = Image.new("RGBA", (CELL_W * len(frames), CELL_H))
        for i, im in enumerate(frames):
            strip.paste(im, (i * CELL_W, 0))
        strip.save(os.path.join(out_dir, name + ".png"))
        meta["anims"][name] = {"frames": len(frames), "seconds": anims[name]["frame_ms"] / 1000.0,
                               "loop": anims[name]["loop"]}
    for name in anims:
        if name not in clips:
            problems.append("registry clip not drawn: " + name)
    for skin in spec["skins"]:
        if skin not in palettes:
            problems.append("no palette for skin: " + skin)
    with open(os.path.join(ROOT, "src", "App", "Art", cid + ".json"), "w") as f:
        json.dump(meta, f, indent=1)
    if problems:
        raise SystemExit("Art problems for %s:\n  %s" % (cid, "\n  ".join(problems)))
    print("wrote %d clips for %s" % (len(clips), cid))

    if preview:
        scale = 5
        rows = []
        for skin, pal in palettes.items():
            for name, frames in clips.items():
                rows.append((skin, name, [recolor(f, pal) for f in frames]))
        maxn = max(len(f) for _, _, f in rows)
        sheet = Image.new("RGBA", (maxn * CELL_W * scale, len(rows) * CELL_H * scale), (252, 228, 222, 255))
        for r, (_, _, frames) in enumerate(rows):
            for i, f in enumerate(frames):
                sheet.alpha_composite(f.resize((CELL_W * scale, CELL_H * scale), Image.NEAREST), (i * CELL_W * scale, r * CELL_H * scale))
        path = "/tmp/%s_preview.png" % cid
        sheet.save(path)
        print("preview:", path)


def recolor(img, pal):
    m = {rgb(k)[:3]: rgb(v) for k, v in pal.items()}
    out = img.copy()
    px = out.load()
    for y in range(out.height):
        for x in range(out.width):
            c = px[x, y]
            if c[3] and c[:3] in m:
                px[x, y] = m[c[:3]]
    return out


def load_registry():
    with open(os.path.join(ROOT, "src", "Registry", "characters.json")) as f:
        return json.load(f)


def turned(img, degrees, cx=30, cy=29, dx=0, dy=0):
    """Rotate a finished frame (positive = nose up for a right-facing animal) with nearest-neighbour
    sampling, so pixels stay crisp and colours exact (skins still map), then shift it."""
    from PIL import Image as _I
    r = img.rotate(degrees, resample=_I.NEAREST, center=(cx, cy), translate=(dx, dy))
    return r
