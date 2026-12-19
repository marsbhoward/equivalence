# Hades-direction round pillars, drawn texel by texel at the walls' 75 a unit. y is UP from the footprint centre.
import sys, math, random
sys.path.insert(0, "/private/tmp/claude-501/s/875898759214/scratchpad/pil")
import png

SQ = 0.5   # ground squash, as ColumnArt.Squash
INK = (18, 13, 22, 255)

PALS = {
 'slate': dict(L=(116,108,120), M=(76,70,88), S=(46,41,58), D=(27,23,36), rim=(112,146,196), top=(104,97,110), topL=(136,128,138),
               topR=(80,74,90), gold=(222,176,86), goldD=(146,100,42), goldL=(255,226,150), crack=(20,15,24)),
 'marble': dict(L=(212,204,186), M=(166,160,150), S=(112,108,116), D=(74,70,86), rim=(156,200,240), top=(214,208,194), topL=(232,226,212),
               topR=(184,178,168), gold=(226,180,84), goldD=(150,104,44), goldL=(255,232,160), crack=(70,62,70)),
 'brown': dict(L=(120,98,74), M=(88,70,52), S=(58,45,34), D=(36,28,22), rim=(150,140,170), top=(130,108,82), topL=(152,128,98),
               topR=(104,86,64), gold=(222,176,86), goldD=(146,100,42), goldL=(255,226,150), crack=(20,15,12)),
 'green': dict(L=(104,124,112), M=(70,88,80), S=(42,56,54), D=(26,36,38), rim=(150,220,190), top=(116,136,122), topL=(140,160,144),
               topR=(90,108,98), gold=(222,176,86), goldD=(146,100,42), goldL=(255,226,150), crack=(14,20,18)),
}

# A Greek key (meander) tile, 8 wide x 6 high, '#' = gold line. Row 0 is the TOP.
KEY = ["########",
       "#......#",
       "#.####.#",
       "#.#..#.#",
       "#.#.##.#",
       "#.#....#"]
KEY = ["#######.",
       "......#.",
       "####..#.",
       "#..#..#.",
       "#.##..#.",
       "#.....#."]

class G:
    def __init__(s, pal, seed=1):
        s.px = {}; s.pal = pal; s.rng = random.Random(seed); s.noout = set(); s.ao = {}
    def put(s, x, y, c): s.px[(x, y)] = tuple(c[:3]) + (255,)
    def has(s, x, y): return (x, y) in s.px

    def band(s, u, shift=0):
        """Cel tone across a vertical face: lit left, hard terminator, shadow right, cool rim on the far right edge."""
        p = s.pal
        n = math.sqrt(max(0.0, 1 - u*u))
        l = -0.85*u + 0.5*n
        k = 3 if l > 0.66 else 2 if l > 0.30 else 1 if l > -0.12 else 0
        k = max(0, min(3, k + shift))
        return [p['D'], p['S'], p['M'], p['L']][k], k

    def drum(s, r, y0, y1, flutes=0, key=None, gold=False, hatch=True, jag=None, cast=0, ao=0, seams=()):
        """Upright drum y0..y1 (texels above ground). key = (yBottom, yTop) of a meander band; gold = a gold ring face.
        cast = rows of the part above's shadow cast down onto this face; ao = rows darkened at its foot."""
        p = s.pal; n = int(math.ceil(r))
        for tx in range(-n, n):
            u = (tx + 0.5) / r
            if abs(u) >= 1: continue
            dy = r * SQ * math.sqrt(1 - u*u)
            top = y1 + (jag(u) if jag else 0)
            bottom = int(math.floor(y0 - dy))
            for ty in range(bottom, int(math.ceil(top - dy))):
                h = ty + dy   # height up the face at this column, 0 at y0's rim
                shift = 0
                if flutes and abs(u) < 0.9 and (tx + 400) % flutes == 0: shift -= 1
                if cast and h > (top - y0) - cast - 2*(1-abs(u)) : shift -= 1      # the overhang's shadow
                if ao and h - (y0 - y0) < ao and ty < y0 - dy + ao: shift -= 1
                for sm in seams:
                    if abs(ty - (sm - dy)) < 0.5: shift -= 1
                c, k = s.band(u, shift)
                if gold:
                    c = p['goldL'] if k >= 3 else p['gold'] if k == 2 else p['goldD'] if k == 1 else (90, 60, 26)
                if key and key[0] - dy <= ty < key[1] - dy:
                    # the meander follows the curve: its column comes from the arc length round the drum
                    arc = math.asin(max(-1, min(1, u))) * r
                    kx = int(math.floor(arc + 400)) % 8
                    ky = int(math.floor(key[1] - dy - 1 - ty)) * 6 // max(1, int(key[1] - key[0]))
                    ky = max(0, min(5, ky))
                    on = KEY[ky][kx] == '#'
                    if on: c = p['goldL'] if k >= 3 else p['gold'] if k >= 2 else p['goldD']
                    else: c = s.band(u, shift - 1)[0]
                if hatch and k == 1 and not gold and not (key and key[0]-dy <= ty < key[1]-dy):
                    # dry-brush ink strokes in the shadow, near the terminator
                    if (tx * 5 + (ty // 4) * 3) % 7 == 0 and (ty % 6) < 3: c = p['D']
                if k == 0 and u > 0.80 and not gold: c = p['rim'] if u > 0.86 else c   # the cool rim light
                s.put(tx, ty, c)
            # the top ellipse
            for ty in range(int(math.floor(top - dy)), int(math.ceil(top + dy))):
                yy = ty + 0.5 - top
                if abs(yy) > dy: continue
                c = p['top']
                if yy < -dy + 2.2: c = p['topL']
                elif yy > dy - 2.2: c = p['topR']
                if gold: c = p['gold'] if yy < -dy + 2.2 else p['goldD']
                s.put(tx, ty, c)

    def underline(s, r, y, w=1):
        """An ink line along the front of a drum's bottom edge (where it meets what's below)."""
        n = int(math.ceil(r))
        for tx in range(-n, n):
            u = (tx + 0.5) / r
            if abs(u) >= 1: continue
            dy = r * SQ * math.sqrt(1 - u*u)
            for k in range(w): s.put(tx, int(math.floor(y - dy)) + k, INK)

    def torus(s, r, y0, y1):
        """A rounded ring (a torus moulding): shading runs top-lit as well as left-lit."""
        p = s.pal; n = int(math.ceil(r))
        for tx in range(-n, n):
            u = (tx + 0.5) / r
            if abs(u) >= 1: continue
            dy = r * SQ * math.sqrt(1 - u*u)
            for ty in range(int(math.floor(y0 - dy)), int(math.ceil(y1 - dy))):
                v = (ty + dy - y0) / max(1, y1 - y0)         # 0 bottom .. 1 top
                c, k = s.band(u, 1 if v > 0.6 else (-1 if v < 0.3 else 0))
                if k == 0 and u > 0.86: c = p['rim']
                s.put(tx, ty, c)
            for ty in range(int(math.floor(y1 - dy)), int(math.ceil(y1 + dy))):
                yy = ty + 0.5 - y1
                if abs(yy) > dy: continue
                s.put(tx, ty, p['topL'] if yy < -dy + 2.2 else p['top'] if yy < dy - 2.2 else p['topR'])

    def brazier(s, r, y0, lit=True):
        """A bronze bowl standing on the cap, with fire in tongues."""
        p = s.pal; br = r * 0.46; bh = max(6, r * 0.22)
        bronze = [(70, 44, 24), (128, 84, 38), (186, 128, 56), (236, 184, 98)]
        sr = max(3, r * 0.12)
        for tx in range(-int(sr), int(sr)):
            for ty in range(int(y0 - 2), int(y0 + bh * 0.6)):
                u = (tx + 0.5) / sr
                s.put(tx, ty, bronze[3 if u < -0.4 else 2 if u < 0.2 else 1])
        yb = y0 + bh * 0.6; top = yb + bh
        n = int(math.ceil(br))
        for tx in range(-n, n):
            u = (tx + 0.5) / br
            if abs(u) >= 1: continue
            dy = br * SQ * math.sqrt(1 - u*u)
            depth = bh * (0.35 + 0.65 * math.sqrt(1 - u*u))
            for ty in range(int(math.floor(top - dy - depth)), int(math.ceil(top - dy))):
                c, k = s.band(u)
                s.put(tx, ty, bronze[k])
            for ty in range(int(math.floor(top - dy)), int(math.ceil(top + dy))):
                yy = ty + 0.5 - top
                if abs(yy) > dy: continue
                s.put(tx, ty, bronze[3] if yy < -dy + 1.5 else (60, 30, 18) if yy > dy - 1.5 else (255, 140, 40) if lit else (40, 30, 30))
        if lit:
            # three to five tongues: each a tapering lens, white core, yellow, orange, a red tip
            tongues = [(-0.45, 0.75, 0.42), (0.0, 1.25, 0.55), (0.42, 0.9, 0.4), (-0.15, 0.6, 0.3), (0.25, 0.55, 0.28)]
            for (ox, hk, wk) in tongues:
                cx = ox * br; hgt = br * hk * 1.15; w = br * wk
                for ty in range(int(top - 2), int(top + hgt)):
                    f = (ty - top) / hgt
                    half = w * math.sin(math.pi * min(1, max(0, (f + 0.15) / 1.15))) * (1 - f) ** 0.4
                    lean = math.sin(f * 2.4) * w * 0.35
                    for tx in range(int(cx + lean - half), int(cx + lean + half) + 1):
                        d = abs(tx + 0.5 - cx - lean) / max(0.5, half)
                        c = (255, 248, 214) if d < 0.35 and f < 0.45 else (255, 204, 80) if d < 0.7 and f < 0.7 else (244, 118, 34) if f < 0.88 else (176, 52, 22)
                        old = s.px.get((tx, ty))
                        if old and (tx, ty) in s.noout and old[0] == 255 and c[1] < old[1]: continue
                        s.put(tx, ty, c); s.noout.add((tx, ty))

    def fallen(s, cx, cy, r, h, flutes=0, key=None):
        """A fallen drum segment beside the foot: a short round drum sitting on the floor, its top a cut face."""
        p = s.pal; n = int(math.ceil(r))
        save = dict(s.px); s.px = {}
        s.drum(r, 0, h, flutes=flutes, hatch=False, jag=lambda u: -u * h * 0.35)
        piece = s.px; s.px = save
        for (x, y), c in piece.items():
            k = (int(x + cx), int(y + cy))
            if k not in s.px: s.px[k] = c

    def chip_top(s, x, rad):
        top = max((y for (xx, y) in s.px if xx == int(x)), default=None)
        if top is None: return
        cx, cy = x, top + rad * 0.3
        for k in list(s.px):
            if (k[0]-cx)**2 + (k[1]-cy)**2 < rad*rad * (0.7 + 0.5*s.rng.random()): del s.px[k]

    def rubble(s, r, count, seed=3):
        rng = random.Random(seed); p = s.pal
        for i in range(count):
            a = rng.uniform(math.pi*1.05, math.pi*1.95); d = r * rng.uniform(1.0, 1.35)
            cx, cy = d*math.cos(a), d*SQ*math.sin(a); sz = rng.uniform(3, 6.5)
            for x in range(int(cx-sz), int(cx+sz)+1):
                for y in range(int(cy-sz), int(cy+sz)+1):
                    ex, ey = (x-cx)/sz, (y-cy)/(sz*0.75)
                    if ex*ex+ey*ey >= 1 or s.has(x, y): continue
                    s.put(x, y, p['topL'] if y > cy + sz*0.15 else p['S'])

    def fissures(s, count, xmin, xmax, yhi, ylo, glow=None, seed=5):
        rng = random.Random(seed); p = s.pal
        for i in range(count):
            x = rng.randint(xmin, xmax)
            for y in range(yhi, ylo, -1):
                if (x, y) in s.px and s.px[(x, y)][:3] != INK[:3]:
                    s.put(x, y, glow if glow else p['crack'])
                    if glow and (x-1, y) in s.px and rng.random() < 0.5: s.put(x-1, y, (255, 200, 120))
                x += {0: -1, 3: 1}.get(rng.randint(0, 3), 0)

    def outline(s, w=2):
        for _ in range(w):
            edge = [k for k in s.px if k not in s.noout and any((k[0]+dx, k[1]+dy) not in s.px for dx, dy in ((1,0),(-1,0),(0,1),(0,-1)))]
            new = {}
            for (x, y) in edge:
                for dx, dy in ((1,0),(-1,0),(0,1),(0,-1)):
                    if (x+dx, y+dy) not in s.px: new[(x+dx, y+dy)] = INK
            if _ == 0:
                # first ring drawn OUTSIDE so the silhouette keeps its size... then the inner one replaces the edge
                for k in edge: s.px[k] = INK
            else:
                s.px.update(new)

    def ao_pool(s, r, k=1.45, a=150):
        """Ambient occlusion: a soft dark pool on the ground round the foot (semi-transparent, drawn first)."""
        n = int(r * k) + 2
        for x in range(-n, n+1):
            for y in range(-int(n*SQ)-1, int(n*SQ)+2):
                d = math.sqrt((x/(r*k))**2 + (y/(r*k*SQ))**2)
                if d >= 1: continue
                al = int(a * (1 - d) ** 0.8 / 1)
                s.ao[(x, y)] = al

    def image(s):
        allk = list(s.px) + list(s.ao)
        minx = min(k[0] for k in allk); maxx = max(k[0] for k in allk)
        miny = min(k[1] for k in allk); maxy = max(k[1] for k in allk)
        w, h = maxx - minx + 1, maxy - miny + 1
        im = png.Img(w, h)
        for (x, y), a in s.ao.items():
            if (x, y) not in s.px: im.put(x - minx, maxy - y, (8, 6, 12, a))
        for (x, y), c in s.px.items(): im.put(x - minx, maxy - y, c)
        return im, (-minx, -miny)   # pivot in texels from the bottom-left

def jagfn(r, cracked, seed, side=1):
    rng = random.Random(seed); n = int(r) + 2; noise = []; v = 0
    for i in range(2*n+1):
        v = max(-3, min(3, v + rng.uniform(-1.6, 1.6))); noise.append(v * (2 if cracked else 1))
    slope = r * (0.55 if cracked else 0.32) * side
    return lambda u: slope*u + noise[max(0, min(len(noise)-1, int(round(u*r)) + n))]
