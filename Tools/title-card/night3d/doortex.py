# The sigil door's two leaves as textures: the four marks drawn as if the door were shut, split at the seam.
from PIL import Image, ImageDraw, ImageFilter
# Run: python3 doortex.py <out_dir> [lit]  - "lit" lights all four marks in their element colours (the card's)
import sys, os
OUTD = sys.argv[1] if len(sys.argv) > 1 else "out"
ALL_LIT = "lit" in sys.argv[2:]
SUFFIX = "_lit" if ALL_LIT else ""
W, H = 512, 1100
def hexc(h, a=255): return tuple(int(h[i:i+2], 16) for i in (1, 3, 5)) + (a,)
col = Image.new("RGBA", (W, H), hexc("#4d505c"))
d = ImageDraw.Draw(col)
for x in range(W):   # leaves darken toward their outer edges
    t = abs(x - W / 2) / (W / 2)
    d.line([(x, 0), (x, H)], fill=hexc("#5a5d6b") if t < 0.0 else tuple(int(a * (1 - 0.25 * t) + b * 0.25 * t) for a, b in zip(hexc("#5a5d6b")[:3], hexc("#3a3c46")[:3])) + (255,))
d.rectangle([0, 0, W, 10], fill=hexc("#5d6070"))
emi = Image.new("RGBA", (W, H), (0, 0, 0, 255))
de = ImageDraw.Draw(emi)
ms = min(H / 4 * 0.62, W * 0.62)
sw = int(ms * 0.11)
cx = W / 2
for k, el in enumerate(("fire", "water", "air", "earth")):
    my = H * (k + 0.5) / 4
    hw, hh = ms * 0.5, ms * 0.45
    up = el in ("fire", "air")
    tri = [(cx, my - hh), (cx + hw, my + hh), (cx - hw, my + hh)] if up else [(cx, my + hh), (cx + hw, my - hh), (cx - hw, my - hh)]
    bar = None
    if el == "air": bar = [(cx - hw * 0.62, my + hh * 0.2), (cx + hw * 0.62, my + hh * 0.2)]
    if el == "earth": bar = [(cx - hw * 0.62, my - hh * 0.2), (cx + hw * 0.62, my - hh * 0.2)]
    def stroke(dr, c, off=0):
        p = [(x + off, y + off) for x, y in tri]
        dr.line(p + [p[0], p[1]], fill=c, width=sw, joint="curve")
        if bar: dr.line([(x + off, y + off) for x, y in bar], fill=c, width=sw)
    lit = {"fire": ("#ffb070", "#ff6b2e"), "water": ("#9fd8ff", "#409eff"),
           "air": ("#e6e2ff", "#9f98ff"), "earth": ("#d8f0a0", "#8cc75c")}
    if ALL_LIT or el == "fire":
        core, glowc = lit[el] if ALL_LIT else ("#ff7a2a", "#ff5a18")
        stroke(d, hexc(core))
        stroke(de, hexc(glowc))
    else:
        stroke(d, hexc("#757887"), 5)
        stroke(d, hexc("#1d1f26"))
emi = Image.alpha_composite(emi.filter(ImageFilter.GaussianBlur(10)), emi)
for name, im in (("door_col", col), ("door_emi", emi)):
    im.crop((0, 0, W // 2, H)).save(os.path.join(OUTD, f"{name}{SUFFIX}_L.png"))
    im.crop((W // 2, 0, W, H)).save(os.path.join(OUTD, f"{name}{SUFFIX}_R.png"))
