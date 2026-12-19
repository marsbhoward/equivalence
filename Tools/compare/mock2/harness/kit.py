# New Tower props at the floor's 37.5 a unit: urns, a tripod brazier, an altar block with candles, a toppled urn.
import sys, math, json, os, random
sys.path.insert(0, "/private/tmp/claude-501/s/875898759214/scratchpad/pil")
import png
from pillar import G, PALS, SQ, INK

CLAY = dict(L=(196,120,72), M=(150,84,50), S=(98,52,34), D=(58,30,22), rim=(128,70,44), top=(170,100,60), topL=(206,136,88),
            topR=(120,66,40), gold=(222,176,86), goldD=(146,100,42), goldL=(255,226,150), crack=(30,16,10))
BLACKFIG = dict(CLAY)   # black-figure band colour
BRONZE = dict(L=(226,170,90), M=(170,116,52), S=(110,70,32), D=(62,38,20), rim=(150,160,210), top=(150,100,46), topL=(206,150,80),
              topR=(110,70,32), gold=(222,176,86), goldD=(146,100,42), goldL=(255,226,150), crack=(30,16,10))

def lathe(g, profile, y0, y1, band=None):
    """Stack thin drums from y0 to y1, radius = profile(f) with f 0..1 up the piece. band=(f0,f1) painted black-figure."""
    y = y0
    while y < y1:
        f = (y - y0) / (y1 - y0)
        r = profile(f)
        g.drum(r, y, y + 1, hatch=False)
        if band and band[0] <= f < band[1]:
            # repaint this row's face in the ink-black band with a simple meander-ish dot rhythm
            n = int(math.ceil(r))
            for tx in range(-n, n):
                u = (tx + 0.5) / r
                if abs(u) >= 1: continue
                dy = r * SQ * math.sqrt(1 - u*u)
                ty = int(math.floor(y - dy))
                c = (30, 20, 18) if u > -0.55 else (58, 40, 34)
                mid = (band[0] + band[1]) / 2
                if abs(f - mid) < 0.025: c = (214, 140, 84) if u < 0.3 else (140, 80, 48)
                g.put(tx, ty, c)
        y += 1
    return y

def urn(variant):
    g = G(CLAY, variant)
    g.ao_pool(9, 1.4, 120)
    H = 30 if variant == 0 else 24
    def amphora(f):
        if f < 0.08: return 5.5                       # foot
        if f < 0.16: return 4.2
        if f < 0.72: return 4.2 + 6.4 * math.sin(math.pi * (f - 0.16) / 0.62 * 0.92)
        if f < 0.86: return 4.6
        return 5.6                                    # the lip
    def krater(f):
        if f < 0.12: return 5
        if f < 0.25: return 4
        return 4 + 7 * min(1, (f - 0.25) / 0.6)
    lathe(g, amphora if variant == 0 else krater, 0, H, band=(0.42, 0.58) if variant == 0 else (0.5, 0.75))
    # the dark mouth
    r = (amphora if variant == 0 else krater)(0.99)
    n = int(r)
    for tx in range(-n + 1, n - 1):
        u = (tx + 0.5) / r; dy = r * SQ * math.sqrt(max(0, 1 - u*u)) - 1.4
        for ty in range(int(H - dy), int(H + dy)):
            g.put(tx, ty, (40, 22, 16))
    g.outline(1)
    return g

def tripod():
    g = G(BRONZE, 4)
    g.ao_pool(10, 1.3, 110)
    g.brazier(16, 21)
    g.outline(1)
    for lx, ly in ((-7, -1), (7, -1), (0, 1)):
        for t in range(0, 23):
            x = int(round(lx * (1 - t / 34))); y = ly + t
            if (x, y) in g.px and g.px[(x, y)] != INK and t > 18: continue
            g.put(x - 1, y, INK); g.put(x + 2, y, INK)
            g.put(x, y, BRONZE['L'] if lx <= 0 else BRONZE['M']); g.put(x + 1, y, BRONZE['S'])
        g.put(x, ly - 1, INK); g.put(x + 1, ly - 1, INK)
    return g

def altar():
    g = G(PALS['slate'], 9)
    g.ao_pool(13, 1.3, 130)
    # a block: front face + top, 26 wide, 12 high, 10 deep
    W, Hh, D = 13, 12, 9
    for x in range(-W, W):
        for y in range(-D//2, Hh - D//2):
            u = x / W
            c = PALS['slate']['M'] if u < 0.55 else PALS['slate']['S']
            if y == Hh - D//2 - 3 and u < 0.9: c = PALS['slate']['gold']
            g.put(x, y, c)
        for y in range(Hh - D//2, Hh - D//2 + D):
            g.put(x, y, PALS['slate']['topL'] if y < Hh - D//2 + 2 else PALS['slate']['top'])
    # wax drips and candles on top
    g.outline(1)
    rng = random.Random(3)
    for cx in (-8, -3, 4, 9):
        h = rng.randint(4, 8); base = Hh - D//2 + rng.randint(2, 6)
        for t in range(h):
            g.put(cx, base + t, (236, 226, 196)); g.put(cx + 1, base + t, (200, 186, 150))
        g.put(cx, base + h, (255, 220, 120)); g.put(cx, base + h + 1, (255, 170, 60)); g.noout.update({(cx, base+h), (cx, base+h+1)})
        g.put(cx - 1, base, (236, 226, 196)); g.put(cx + 2, base, (200, 186, 150))
        g.put(cx + 2, base + 1, INK); g.put(cx - 1, base + 1, INK)
    return g

def toppled():
    g = G(CLAY, 11)
    g.ao_pool(10, 1.3, 100)
    # an amphora on its side: an ellipse body with a neck to the left, the mouth dark
    for x in range(-11, 9):
        hw = 6.5 * math.sin(math.pi * min(1, (x + 11) / 20) * 0.98) if x > -6 else 3.2
        for y in range(0, int(hw * 2) + 1):
            v = y / max(1, hw * 2)
            k = 3 if v > 0.75 else 2 if v > 0.45 else 1 if v > 0.2 else 0
            c = [CLAY['D'], CLAY['S'], CLAY['M'], CLAY['L']][k]
            if -1 <= x <= 3 and 0.15 < v < 0.85: c = (34, 22, 18) if k < 3 else (64, 44, 36)
            g.put(x, y, c)
    for y in range(1, 6): g.put(-12, y, (40, 22, 16))
    # shards
    for (x, y) in ((11, 1), (12, 3), (13, 0), (-14, 0)):
        g.put(x, y, CLAY['M']); g.put(x + 1, y, CLAY['S'])
    g.outline(1)
    return g

if __name__ == '__main__':
    out = sys.argv[1]; os.makedirs(out, exist_ok=True); meta = {}
    for fn, g in (('kit_urn_0.png', urn(0)), ('kit_urn_1.png', urn(1)), ('kit_tripod.png', tripod()), ('kit_altar.png', altar())):
        im, piv = g.image(); png.write(im, os.path.join(out, fn)); meta[fn] = [piv[0], piv[1], im.w, im.h]
    json.dump(meta, open(os.path.join(out, 'kitmeta.json'), 'w'))
    ims = [png.read(os.path.join(out, f)) for f in meta]
    W = sum(i.w for i in ims) * 6 + 12 * (len(ims) + 1); Hh = max(i.h for i in ims) * 6 + 24
    sh = png.Img(W, Hh, (46, 44, 54, 255)); x = 12
    for i in ims: sh.paste(i, x, Hh - 12 - i.h * 6, 6); x += i.w * 6 + 12
    png.write(sh, os.path.join(out, '..', 'kit_sheet.png'))
