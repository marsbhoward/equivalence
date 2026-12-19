# Floor regions at the floors' 37.5 a unit: a round paving ring for a pillar, the room's round inlay,
# a key-pattern border strip, a slab path, a worn patch. Ground circles squashed 0.5 like the column footprint.
import sys, math, random, json, os
sys.path.insert(0, "/private/tmp/claude-501/s/875898759214/scratchpad/pil")
import png

SQ = 0.5
J = (30, 27, 38, 255)        # joint
ST = [(64, 59, 74), (72, 67, 82), (58, 53, 68), (78, 72, 86)]   # stone faces, varied per stone
LIT = (98, 92, 106)          # a stone's lit near edge
GOLD = (176, 138, 66); GOLDD = (118, 88, 40); DARK = (40, 36, 50)
KEY = ["#######.", "......#.", "####..#.", "#..#..#.", "#.##..#.", "#.....#."]

def rgba(c, a=255): return tuple(c[:3]) + (a,)

def ellipse_d(x, y, rx):   # normalised radius for a ground circle of radius rx (texels)
    return math.sqrt((x / rx) ** 2 + (y / (rx * SQ)) ** 2)

def ring(rin, rout, courses=2, seg=14, seed=1):
    rng = random.Random(seed)
    n = int(rout) + 2; im = png.Img(2 * n, int(2 * n * SQ) + 2)
    cy = im.h // 2
    tone = {}
    for y in range(im.h):
        for x in range(im.w):
            dx, dy = x - n + 0.5, (cy - y) + 0.5
            d = ellipse_d(dx, dy, 1)   # in texels
            r = math.sqrt(dx * dx + (dy / SQ) ** 2)
            if r < rin or r > rout: continue
            f = (r - rin) / (rout - rin)
            course = min(courses - 1, int(f * courses))
            a = (math.atan2(dy / SQ, dx) + math.pi) / (2 * math.pi)
            segs = seg + course * 6
            s = int(a * segs + course * 0.5) % segs
            # joints: between courses and between stones
            fc = f * courses - course
            ja = (a * segs + course * 0.5) % 1
            arc = ja * 2 * math.pi * r / segs     # texels along the arc from the stone's start
            joint = fc < 0.07 or r > rout - 1.2 or arc < 1.0
            key = (course, s)
            if key not in tone: tone[key] = ST[rng.randrange(len(ST))]
            c = J if joint else (LIT if fc < 0.2 and dy < 0 else tone[key])
            if rout - r < 2.2 and not joint: c = GOLDD if r > rout - 1.2 else GOLD   # a bronze rim
            im.put(x, y, rgba(c))
    return im, (n, im.h - cy)

def medallion(R, seed=2):
    """The room's round inlay: an outer key band, radial stones, a ring of gold, a sigil centre."""
    rng = random.Random(seed)
    n = int(R) + 2; im = png.Img(2 * n, int(2 * n * SQ) + 2); cy = im.h // 2
    tone = {}
    for y in range(im.h):
        for x in range(im.w):
            dx, dy = x - n + 0.5, (cy - y) + 0.5
            r = math.sqrt(dx * dx + (dy / SQ) ** 2)
            if r > R: continue
            a = (math.atan2(dy / SQ, dx) + math.pi) / (2 * math.pi)
            f = r / R
            if f > 0.88:                                   # the key band
                arc = a * 2 * math.pi * R
                c = DARK
                if abs(f - 0.905) < 0.008 or abs(f - 0.965) < 0.008: c = GOLD
                elif 0.92 < f < 0.95 and int(arc) % 10 < 3: c = GOLDD
                if f > 0.985 or f < 0.892: c = J
            elif f > 0.52:                                 # radial flagstones, two courses
                course = 0 if f < 0.70 else 1
                segs = 18 + course * 8
                s = int(a * segs + course * 0.5) % segs
                ja = (a * segs + course * 0.5) % 1
                joint = ja * 2 * math.pi * r / segs < 1.0 or abs(f - 0.70) < 0.01 or f > 0.875
                if (course, s) not in tone: tone[(course, s)] = ST[rng.randrange(4)]
                c = J if joint else tone[(course, s)]
            elif f > 0.47: c = GOLD if 0.485 < f < 0.505 else J      # the gold ring
            else:                                          # the sigil: a dark disc with a gold triangle + inner circle
                c = DARK
                if abs(f - 0.33) < 0.012: c = GOLD
                # an upward triangle inscribed at 0.44
                px, py = dx / (R * 0.44), (dy / SQ) / (R * 0.44)
                for k in range(3):
                    ang = math.pi / 2 + k * 2 * math.pi / 3
                    nx, ny = math.cos(ang + math.pi / 3 * 3), math.sin(ang + math.pi / 3 * 3)
                    d = px * math.cos(ang + math.pi) + py * math.sin(ang + math.pi)
                    if abs(d - 0.5) < 0.012 * 2.2 and px * px + py * py < 1: c = GOLD
                if f < 0.06: c = GOLD
            im.put(x, y, rgba(c))
    return im, (n, im.h - cy)

def border(length, width=14, seed=3):
    """A key-pattern strip, length texels long (horizontal)."""
    im = png.Img(length, width)
    for y in range(width):
        for x in range(length):
            if y < 2 or y >= width - 2: c = J
            elif y == 2 or y == width - 3: c = GOLDD
            else:
                ky = int((y - 3) / (width - 6) * 6); ky = max(0, min(5, ky))
                c = GOLD if KEY[ky][x % 8] == '#' else DARK
            im.put(x, y, rgba(c))
    return im, (length // 2, width // 2)

def slabs(w, h, seed=4):
    """Big flagstones laid in running courses: a processional path."""
    rng = random.Random(seed); im = png.Img(w, h)
    rows = []; y = 0
    while y < h: hh = rng.randint(14, 20); rows.append((y, min(h, y + hh))); y += hh
    for (y0, y1) in rows:
        x = -rng.randint(0, 20)
        while x < w:
            ww = rng.randint(22, 34); c0 = ST[rng.randrange(4)]
            for yy in range(y0, y1):
                for xx in range(max(0, x), min(w, x + ww)):
                    joint = yy == y0 or xx == x or xx == x + ww - 1 and False
                    c = J if (yy - y0) < 1 or (xx - x) < 1 else (LIT if (yy - y0) < 3 else c0)
                    if rng.random() < 0.03: c = (c[0] - 8, c[1] - 8, c[2] - 6)
                    im.put(xx, yy, rgba(c))
            x += ww
    for y in range(h):          # bronze edging down both sides
        for x in (0, 1, w - 2, w - 1): im.put(x, y, rgba(GOLDD if x in (1, w - 2) else J))
    return im, (w // 2, h // 2)

def worn(rx, seed=5):
    """A worn patch: the paving gone, dirt and loose stones, a ragged edge."""
    rng = random.Random(seed); n = int(rx) + 2; im = png.Img(2 * n, int(2 * n * SQ) + 2); cy = im.h // 2
    k = [rng.uniform(0.6, 1.1) for _ in range(9)]
    for y in range(im.h):
        for x in range(im.w):
            dx, dy = x - n + 0.5, (cy - y) + 0.5
            a = (math.atan2(dy / SQ, dx) + math.pi) / (2 * math.pi) * 9
            i = int(a) % 9; t = a - int(a); rr = rx * (k[i] * (1 - t) + k[(i + 1) % 9] * t)
            r = math.sqrt(dx * dx + (dy / SQ) ** 2)
            if r > rr: continue
            c = (74, 60, 48) if rng.random() < 0.7 else (88, 72, 56)
            if r > rr - 1.5: c = (52, 42, 38)
            alpha = 255
            im.put(x, y, rgba(c, alpha))
    for i in range(int(rx / 2)):     # loose stones
        sx, sy = rng.uniform(-rx * 0.6, rx * 0.6), rng.uniform(-rx * 0.25, rx * 0.25)
        for x in range(int(sx - 2), int(sx + 3)):
            for y in range(int(sy - 1), int(sy + 2)):
                im.put(n + x, cy - y, rgba(ST[i % 4]))
        im.put(n + int(sx) - 2, cy - int(sy) + 2, rgba(J))
    return im, (n, im.h - cy)

if __name__ == '__main__':
    out = sys.argv[1]; os.makedirs(out, exist_ok=True); meta = {}
    items = {
        'floor_ring_S.png': ring(0.45 * 37.5 * 1.15, 0.45 * 37.5 * 2.0),
        'floor_ring_M.png': ring(0.7 * 37.5 * 1.1, 0.7 * 37.5 * 1.9, seed=6),
        'floor_ring_L.png': ring(1.05 * 37.5 * 1.08, 1.05 * 37.5 * 1.8, courses=3, seed=7),
        'floor_medallion.png': medallion(2.5 * 37.5),
        'floor_border.png': border(int(10 * 37.5)),
        'floor_slabs.png': slabs(int(1.8 * 37.5), int(4.0 * 37.5)),
        'floor_worn_0.png': worn(1.1 * 37.5, 5), 'floor_worn_1.png': worn(0.8 * 37.5, 8),
    }
    for fn, (im, piv) in items.items():
        png.write(im, os.path.join(out, fn)); meta[fn] = [piv[0], piv[1], im.w, im.h]
    json.dump(meta, open(os.path.join(out, 'floormeta.json'), 'w'))
    ims = [png.read(os.path.join(out, f)) for f in meta]
    W = sum(i.w for i in ims) * 2 + 12 * (len(ims) + 1); H = max(i.h for i in ims) * 2 + 24
    sh = png.Img(W, H, (46, 44, 54, 255)); x = 12
    for i in ims: sh.paste(i, x, 12, 2); x += i.w * 2 + 12
    png.write(sh, os.path.join(out, '..', 'floor_sheet.png'))
    print(meta)
