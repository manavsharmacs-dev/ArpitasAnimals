"""
Realistic-style helpers on top of pixelkit, matching Zorro and Bruno: real silhouettes built from
parts, each part shaded with a colour ramp (light band along the top, darker underside), a subtle
deterministic fur/skin texture, and one dark outline around the whole silhouette.

Parts are drawn back to front. Every colour used comes from a ramp, so skins stay exact colour maps.
"""
import math
from pixelkit import Canvas, ellipse_mask, interior, rgb


def poly(points):
    """Filled polygon mask (scanline), points as (x, y) floats."""
    m = set()
    ys = [p[1] for p in points]
    for y in range(int(math.floor(min(ys))), int(math.ceil(max(ys))) + 1):
        yc = y + 0.5
        xs = []
        n = len(points)
        for i in range(n):
            (x0, y0), (x1, y1) = points[i], points[(i + 1) % n]
            if (y0 <= yc < y1) or (y1 <= yc < y0):
                xs.append(x0 + (yc - y0) * (x1 - x0) / (y1 - y0))
        xs.sort()
        for a, b in zip(xs[0::2], xs[1::2]):
            for x in range(int(math.floor(a + 0.5)), int(math.floor(b + 0.5))):
                m.add((x, y))
    return m


def ell(cx, cy, rx, ry):
    return ellipse_mask(cx, cy, rx, ry)


def capsule(x0, y0, x1, y1, r0, r1=None):
    """A limb: tapered capsule from (x0,y0) radius r0 to (x1,y1) radius r1."""
    r1 = r0 if r1 is None else r1
    m = set()
    n = max(2, int(max(abs(x1 - x0), abs(y1 - y0)) * 2))
    for i in range(n + 1):
        t = i / n
        m |= ellipse_mask(x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, r0 + (r1 - r0) * t, r0 + (r1 - r0) * t)
    return m


def _hash(x, y, s):
    h = (x * 374761393 + y * 668265263 + s * 2147483647) & 0xFFFFFFFF
    h = (h ^ (h >> 13)) * 1274126177 & 0xFFFFFFFF
    return (h ^ (h >> 16)) / 0xFFFFFFFF


class Figure:
    """Collects shaded parts, then paints them and the silhouette outline."""

    def __init__(self, outline):
        self.parts = []          # (mask, ramp, opts)
        self.outline = outline
        self.marks = []          # (x, y, colour) painted last, on top
        self.no_outline = set()  # pixels whose outline is skipped (e.g. water line)

    def add(self, mask, ramp, light=0.24, dark=0.7, tex=0.12, seed=1, flat=False, rim=None):
        """ramp: [shadow, mid, light(, highlight)] colours. light/dark: fraction of each column's
        height drawn light (top) / shadow (bottom). rim: colour for this part's own outline edge
        where it overlaps other parts (internal line), or None."""
        self.parts.append((set(mask), ramp, dict(light=light, dark=dark, tex=tex, seed=seed, flat=flat, rim=rim)))

    def dot(self, x, y, c):
        self.marks.append((int(round(x)), int(round(y)), c))

    def pattern(self, x0, y0, rows, colors):
        for j, row in enumerate(rows):
            for i, ch in enumerate(row):
                if ch != '.':
                    self.marks.append((int(x0) + i, int(y0) + j, colors[ch]))

    def paint(self, cv=None):
        cv = cv or Canvas()
        sil = set()
        for mask, ramp, o in self.parts:
            sil |= mask
            cols = {}
            for (x, y) in mask:
                lo, hi = cols.get(x, (y, y))
                cols[x] = (min(lo, y), max(hi, y))
            for (x, y) in mask:
                lo, hi = cols[x]
                t = (y - lo) / max(1, hi - lo)
                if o['flat']:
                    k = 1
                else:
                    k = 2 if t < o['light'] else (0 if t > o['dark'] else 1)
                    if len(ramp) > 3 and t < o['light'] * 0.35 and hi - lo > 5:
                        k = 3
                r = _hash(x, y, o['seed'])
                if r < o['tex']:
                    k = max(0, k - 1) if r < o['tex'] / 2 else min(len(ramp) - 1 if len(ramp) <= 3 else 2, k + 1)
                cv.set(x, y, ramp[k])
            if o['rim']:
                for (x, y) in mask:
                    if any((x + dx, y + dy) not in mask and (x + dx, y + dy) in sil for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                        cv.set(x, y, o['rim'])
        # one outline around the whole silhouette (outside pixels), like Zorro/Bruno
        for (x, y) in list(sil):
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                q = (x + dx, y + dy)
                if q not in sil and q not in self.no_outline:
                    cv.set(q[0], q[1], self.outline)
        for (x, y, c) in self.marks:
            cv.set(x, y, c)
        return cv


def eye(fig, x, y, dark, shine, kind="open", size=2):
    """Small realistic eye like Zorro's: a dark 2x2 (or 3x2) with one highlight pixel."""
    if kind == "closed":
        for i in range(size):
            fig.dot(x + i, y + 1, dark)
    elif kind == "happy":
        fig.dot(x, y + 1, dark); fig.dot(x + 1, y, dark); fig.dot(x + 2, y + 1, dark)
    else:
        for i in range(size):
            fig.dot(x + i, y, dark); fig.dot(x + i, y + 1, dark)
        if kind == "wide":
            for i in range(size):
                fig.dot(x + i, y - 1, dark)
        fig.dot(x + size - 1, y, shine)
