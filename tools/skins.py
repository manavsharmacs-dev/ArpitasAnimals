"""
Extra looks for the animals, as colour swaps.  Run:  python3 tools/skins.py   ->  src/App/Art/skins.json

Both apps read skins.json on top of the palettes inside each animal's own json, so every animal has its
original look plus four more. To add or change a look, edit LOOKS and run this again; no app code changes.
A look is a list of (colours in the original art, ramp): the original colours are spread over the ramp
from its darkest to its lightest, so shading is kept. Colours not listed (eyes, tongue, collar) stay put.
"""
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent / "src" / "App" / "Art"

def rgb(h): h = h.lstrip("#"); return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))
def lum(h): r, g, b = rgb(h); return .3 * r + .59 * g + .11 * b

def spread(colours, ramp):
    """Map colours (dark to light) over a ramp of two or more hex colours (dark to light)."""
    colours = sorted(colours, key=lum); ramp = [rgb(c) for c in ramp]
    lo, hi = lum(colours[0]), lum(colours[-1]); out = {}
    for c in colours:
        t = (lum(c) - lo) / max(1e-6, hi - lo) * (len(ramp) - 1); i = min(int(t), len(ramp) - 2); f = t - i
        out["#" + c.lstrip("#").upper()] = "#%02X%02X%02X" % tuple(round(ramp[i][k] + (ramp[i + 1][k] - ramp[i][k]) * f) for k in range(3))
    return out

# ---- Zorro, Bruno, Olly and Quacky had no looks yet: which of their colours are what ----
Z_COAT = ["D4CAB8", "DED2BE", "E6DAC8", "EAE2D2", "F6F2E8", "FFFFFC"]; Z_LINE = ["54463A", "604C40"]; Z_EARS = ["E2C89C", "E4CCA2"]
B_COAT = ["1C1C22", "2E2E36", "464652", "5A5A68", "585A68", "6E6E7C"]; B_LINE = ["0A0A0C"]; B_CHEST = ["ECECF0"]
O_COAT = ["3B1A0A", "803010", "B04C1A", "D66C2C", "DE8C50"]; O_FACE = ["60341E", "8C5030", "96603E", "C48254", "E2A670", "F0BE8A"]
Q_HEAD, Q_SHINE, Q_BREAST, Q_BODY, Q_WING = ["1C703E"], ["46AA69"], ["602816", "804226"], ["B2B0A8"], ["68543E"]
Q_LINE, Q_BILL, Q_FEET, Q_PATCH = ["26221C"], ["ECC430"], ["F28422"], ["345CCD"]
WOOL = ["C2B49E", "D8CCB8", "F3EBDA", "FFFDF4"]; BOOP_FACE = ["382C29", "4C3D37", "665249", "86726A"]
INK = ["351848", "48245E", "5C2C78", "5E3078", "733C90", "7A3F98", "8A48A4", "8A4AA6", "A860C0", "D79BE6", "F2C8F0"]
def one(c): return [c, c]

LOOKS = {
    "zorro": {
        "golden":     [(Z_COAT, ["C98F45", "E2AE62", "F4D08E"]), (Z_LINE, ["6A421E", "7A4E26"]), (Z_EARS, ["B87734", "C4833C"])],
        "chocolate":  [(Z_COAT, ["5E3A26", "7C5036", "9A6A4A"]), (Z_LINE, ["2C1810", "3A2216"]), (Z_EARS, ["4A2C1C", "543322"])],
        "panda":      [(Z_LINE, ["2A282C", "343238"]), (Z_EARS, ["38363E", "46444E"])],
        "strawberry": [(Z_COAT, ["EBA4B4", "F7C6D0", "FFE9EE"]), (Z_LINE, ["7E3C50", "8C485C"]), (Z_EARS, ["E07F98", "E68CA2"])],
    },
    "bruno": {
        "fawn":       [(B_COAT, ["9C6E3C", "C8965A", "E6C08A", "F0D2A4"]), (B_LINE, one("3A2412")), (B_CHEST, one("FFF4E0"))],
        "blue":       [(B_COAT, ["46566A", "62768E", "8FA4BA", "A8BACC"]), (B_LINE, one("1E2834")), (B_CHEST, one("EEF4FA"))],
        "chocolate":  [(B_COAT, ["4A2A1C", "683E2A", "946246", "A87656"]), (B_LINE, one("24120A")), (B_CHEST, one("F2E2D0"))],
        "snowy":      [(B_COAT, ["C6C8D4", "E6E8F0", "F8F9FC", "FFFFFF"]), (B_LINE, one("54586A")), (B_CHEST, one("FFFFFF"))],
    },
    "olly": {
        "golden":       [(O_COAT, ["6A4210", "B07A20", "DCA838", "F0C858", "FBE08A"]), (O_FACE, ["70481E", "A87440", "D8A468", "F8DCA8"])],
        "midnight":     [(O_COAT, ["14142A", "282A50", "3C4074", "565C98", "7C84BC"]), (O_FACE, ["4A3A48", "7E6474", "B090A0", "DCC2CC"])],
        "snowy":        [(O_COAT, ["5E6678", "A4AEC0", "D2DAE6", "E8EDF4", "FFFFFF"]), (O_FACE, ["5A4A4A", "947C78", "C8ACA4", "EED8CE"])],
        "cotton_candy": [(O_COAT, ["7A2E5C", "C45A92", "EC8ABA", "F6A8CE", "FFCCE4"]), (O_FACE, ["5E5A8A", "8C94C8", "AECAEC", "D4ECFC"])],
    },
    "quacky": {
        "rubber_ducky": [(Q_HEAD, one("F8CC2C")), (Q_SHINE, one("FFE478")), (Q_BREAST, ["D89A18", "F4C024"]), (Q_BODY, one("FFDC50")), (Q_WING, one("E4A81C")),
                         (Q_LINE, one("8A5A10")), (Q_BILL, one("F47A20")), (Q_FEET, one("F47A20")), (Q_PATCH, one("FFF0A0"))],
        "snow_white":   [(Q_HEAD, one("F4F4F0")), (Q_SHINE, one("FFFFFF")), (Q_BREAST, ["C8CCD4", "E2E6EA"]), (Q_BODY, one("FBFBF8")), (Q_WING, one("D4D8DE")),
                         (Q_LINE, one("6A707C")), (Q_BILL, one("F2A02C")), (Q_PATCH, one("BCD8F0"))],
        "mandarin":     [(Q_HEAD, one("6A3A9A")), (Q_SHINE, one("A070D0")), (Q_BREAST, ["B44A14", "E87828"]), (Q_BODY, one("F4D8A8")), (Q_WING, one("2C7A78")), (Q_BILL, one("E84838"))],
        "blueberry":    [(Q_HEAD, one("2C4AA0")), (Q_SHINE, one("6488DC")), (Q_BREAST, ["3C3470", "5C50A0"]), (Q_BODY, one("B4CCF0")), (Q_WING, one("5A78B8")),
                         (Q_LINE, one("1A2040")), (Q_PATCH, one("F4D24C"))],
    },
    "boop": {       # her fleece, and for the black sheep her face too
        "strawberry":  [(WOOL, ["D888A4", "F4AFC4", "FFD0DC", "FFEAF0"])],
        "lavender":    [(WOOL, ["9C86CC", "C0AEE8", "DDD0FA", "F4EEFF"])],
        "mint":        [(WOOL, ["6CB49C", "98D8C0", "C2F0DE", "ECFFF8"])],
        "black_sheep": [(WOOL, ["2A2730", "3C3944", "524E5C", "747080"]), (BOOP_FACE, ["6A4E40", "8E6C58", "B8937A", "DCBC9E"])],
    },
    "inky": {
        "lagoon":    [(INK, ["0C3A44", "13606A", "1E9098", "4CC4C0", "A4F0E0"])],
        "sunset":    [(INK, ["5A1E20", "A03A2C", "E06A34", "FBA04C", "FFDC94"])],
        "midnight":  [(INK, ["0C1030", "1E2660", "34429A", "5C74D0", "B4C8FF"])],
        "bubblegum": [(INK, ["6A2450", "B04480", "E870AC", "FFA4CC", "FFE0EE"])],
    },
}
# ---- One more for everyone who had three (Sheldon already has four) ----
EXTRA = {
    "atlas":   ("blueberry",  ["1E2A4A", "3C5688", "6E90C4", "B4D0EE", "EAF4FF"]),
    "bubbles": ("midnight",   ["14162E", "262C5A", "404A88", "7480BE", "C6CEF0"]),
    "bandit":  ("strawberry", ["5A2438", "94485E", "C87E94", "ECB4C2", "FFE6EA"]),
    "noodle":  ("emerald",    ["123C28", "1F6A40", "3E9C58", "8CCC74", "E4F2B4"]),
    "mochi":   ("snow",       ["5C6070", "A8AEBC", "D6DAE2", "EFF1F5", "FFFFFF"]),
    "gilly":   ("blueberry",  ["2A2E66", "4C5AA8", "7C92DC", "AEC6F4", "E0EEFF"]),
    "sprout":  ("lavender",   ["33204E", "5C3C88", "8C64BC", "BC9CE0", "EFE2FA"]),
    "pebble":  ("mint",       ["0E3C3A", "1C6A62", "3CA08E", "A4DCC8", "F2FFF8"]),
    "pudding": ("midnight",   ["1C2036", "343C5E", "56628C", "8A98BE", "CCD6EC"]),
    "tater":   ("matcha",     ["3E4A22", "64783A", "8CA258", "B4C67E", "DCE6B0"]),
    "clover":  ("blueberry",  ["1C2858", "34509C", "6484CC", "B8D0F4", "F2F8FF"]),
}
# Colours in those coats that should stay as they are: Pebble's beak and feet, Tater's fruit, Arpa's pink nose.
KEEP = {"pebble": lambda r, g, b: r > g + 50, "tater": lambda r, g, b: max(r, g) - b > .68 * max(r, g) and max(r, g) > 150 or g > r + 30, "clover": lambda r, g, b: r > g + 35}

def main():
    out = {a: {k: {f: t for part in parts for f, t in spread(*part).items()} for k, parts in looks.items()} for a, looks in LOOKS.items()}
    for a, (name, ramp) in EXTRA.items():
        pals = json.loads((ROOT / f"{a}.json").read_text())["palettes"]
        coat = {c.upper() for k, p in pals.items() if k != "default" for c in p
                if not KEEP.get(a, lambda *_: False)(*rgb(c))}      # the coat = whatever the other looks change
        out[a] = {name: spread(coat, ramp)}
    (ROOT / "skins.json").write_text(json.dumps(out, indent=1) + "\n")
    print({a: list(v) for a, v in out.items()})

if __name__ == "__main__":
    main()
