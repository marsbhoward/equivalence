"""Pixelify Sans's 2 and 5 redrawn so neither reads as an 8 or an S (2026-12-26): python digits.py in.ttf out.ttf
Needs fonttools and skia-pathops. The font is OFL with no reserved name, so a changed copy may keep its own."""
import sys
from fontTools.ttLib import TTFont
from fontTools.pens.ttGlyphPen import TTGlyphPen
import pathops
ROWS = {
    "two":  [".###.", "#...#", "....#", "..##.", ".#...", "#....", "#####"],
    "five": ["#####", "#....", "####.", "....#", "....#", "#...#", ".###."],
}
X0, Y0, STEP, SIZE = 60, -12, 90.9, 101   # the font's own grid: a texel is 101 wide on a step of 91
f = TTFont(sys.argv[1])
for name, rows in ROWS.items():
    path = pathops.Path()
    pen = path.getPen()
    for r, row in enumerate(rows):
        for c, on in enumerate(row):
            if on != "#": continue
            x, y = X0 + c * STEP, Y0 + (6 - r) * STEP
            x, y = round(x), round(y)
            pen.moveTo((x, y)); pen.lineTo((x, y + SIZE)); pen.lineTo((x + SIZE, y + SIZE)); pen.lineTo((x + SIZE, y)); pen.closePath()
    path.simplify(fix_winding=True)
    out = TTGlyphPen(None)
    path.draw(out)
    f["glyf"][name] = out.glyph()
    f["glyf"][name].recalcBounds(f["glyf"])
    f["hmtx"][name] = (f["hmtx"][name][0], f["glyf"][name].xMin)
    f["gvar"].variations[name] = []       # one weight: the game never asks for another
f.save(sys.argv[2])
