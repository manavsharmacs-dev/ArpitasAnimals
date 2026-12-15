"""Copies the little drawings inside src/App/WorldViews.cs (treats, Santa hat) to pictures for the Mac app.
Run: python3 tools/things_art.py  ->  mac/art/things/*.png"""
import re
from pathlib import Path
from PIL import Image
ROOT = Path(__file__).resolve().parent.parent
src = (ROOT / "src/App/WorldViews.cs").read_text()
pal = {m[0]: m[1] for m in re.findall(r"\['(.)'\] = 0x([0-9A-F]{8})", src)}
pal["k"] = re.search(r"Line = 0x([0-9A-F]{8})", src)[1]
out = ROOT / "mac/art/things"; out.mkdir(exist_ok=True)
def save(name, body):
    rows = re.findall(r'"([^"]+)"', body); w = max(map(len, rows)); im = Image.new("RGBA", (w, len(rows)))
    for y, r in enumerate(rows):
        for x, c in enumerate(r):
            if c in pal: v = int(pal[c], 16); im.putpixel((x, y), (v >> 16 & 255, v >> 8 & 255, v & 255, v >> 24))
    im.save(out / f"{name}.png")
for name, body in re.findall(r'\["(\w+)"\] = Map\((.*?)\)', src, re.S): save(name, body)
save("hat", re.search(r"Frame Hat = Map\((.*?)\);", src, re.S)[1])
print(sorted(p.stem for p in out.glob("*.png")))
