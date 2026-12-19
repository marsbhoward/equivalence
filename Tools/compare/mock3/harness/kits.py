# Candidate prop kits for the forest, the sky ruin and the salt flats (round kits1), drawn texel by texel at the
# floor's 37.5 a unit, in the Tower kit's style (cel tones lit from the upper left, a 1-texel ink outline, a soft
# contact pool). y is UP from the piece's foot. Writes one png per piece + meta.json (pivot, flat, light).
import sys, os, math, json, random
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.join(HERE, '..', '..', 'mock2', 'harness'))
import png
from pillar import G, PALS, SQ, INK

def T(*c): return tuple(c)
def ramp(d, s, m, l, **kw):
    p = dict(D=d, S=s, M=m, L=l, rim=kw.get('rim', (150, 170, 210)), top=m, topL=l, topR=s,
             gold=(222, 176, 86), goldD=(146, 100, 42), goldL=(255, 226, 150), crack=d)
    return p

BARK = ramp(T(34, 26, 20), T(62, 46, 32), T(96, 72, 48), T(138, 106, 70))
MOSS = ramp(T(30, 48, 26), T(52, 78, 38), T(86, 116, 52), T(132, 160, 74))
FUNGUS = ramp(T(18, 58, 62), T(36, 118, 116), T(92, 204, 188), T(200, 255, 236))
STEM = ramp(T(92, 96, 88), T(140, 146, 130), T(186, 192, 172), T(226, 230, 212))
BONE = ramp(T(110, 100, 86), T(164, 152, 130), T(210, 200, 178), T(240, 234, 216))
MARBLE = PALS['marble']
SKYCLOTH = ramp(T(40, 56, 100), T(60, 90, 150), T(96, 136, 196), T(150, 186, 230))
TWIG = ramp(T(46, 34, 24), T(84, 62, 40), T(128, 96, 62), T(170, 134, 90))
SALTW = ramp(T(96, 88, 104), T(150, 140, 152), T(200, 190, 196), T(240, 236, 236))
SALTP = ramp(T(100, 64, 84), T(160, 108, 128), T(206, 156, 170), T(240, 204, 212))
CLAY = ramp(T(58, 30, 22), T(98, 52, 34), T(150, 84, 50), T(196, 120, 72))
RAG = ramp(T(70, 24, 20), T(120, 40, 30), T(172, 70, 44), T(214, 120, 70))
OCHRE = ramp(T(84, 60, 20), T(140, 104, 38), T(196, 152, 62), T(232, 200, 110))
WOOD = ramp(T(40, 28, 20), T(70, 50, 34), T(104, 76, 50), T(140, 106, 72))

def k4(l): return 3 if l > 0.6 else 2 if l > 0.22 else 1 if l > -0.18 else 0
def tone(p, k): return [p['D'], p['S'], p['M'], p['L']][max(0, min(3, k))]

def blob(g, p, cx, cy, rx, ry, flat_top=False, shift=0):
    """A rounded mass (an ellipsoid seen from the front), lit from the upper left and the front."""
    for x in range(int(cx - rx) - 1, int(cx + rx) + 2):
        for y in range(int(cy - ry) - 1, int(cy + ry) + 2):
            nx = (x + 0.5 - cx) / rx; ny = (y + 0.5 - cy) / ry
            d = nx * nx + ny * ny
            if d >= 1: continue
            nz = math.sqrt(1 - d)
            l = -0.55 * nx + 0.5 * ny + 0.5 * nz - 0.25
            g.put(x, y, tone(p, k4(l) + shift))

def box(g, p, x0, y0, w, h, d):
    """A block: its front face w x h from (x0, y0), its top d deep (drawn d*SQ high), the right side in shadow."""
    dd = max(1, int(round(d * SQ)))
    for x in range(x0, x0 + w):
        for y in range(y0, y0 + h):
            u = (x - x0) / max(1, w - 1)
            g.put(x, y, tone(p, 2 if u < 0.7 else 1))
        for y in range(y0 + h, y0 + h + dd):
            g.put(x + (y - y0 - h), y, tone(p, 3))
    for y in range(y0, y0 + h + dd):   # the right side face
        for x in range(x0 + w, x0 + w + min(dd, y - y0 + 1)):
            if y - y0 < h + (x - x0 - w): g.put(x, y, tone(p, 0 if (y + x) % 5 else 1))

def line(g, c, x0, y0, x1, y1, w=1, noout=False):
    n = int(max(abs(x1 - x0), abs(y1 - y0))) + 1
    for i in range(n + 1):
        t = i / max(1, n); x = x0 + (x1 - x0) * t; y = y0 + (y1 - y0) * t
        for ox in range(w):
            for oy in range(w):
                g.put(int(round(x)) + ox, int(round(y)) + oy, c)
                if noout: g.noout.add((int(round(x)) + ox, int(round(y)) + oy))

def glowdot(g, x, y, c): g.put(x, y, c); g.noout.add((x, y))

# ------------------------------------------------------------------ the forest

def glowcaps():
    g = G(MOSS, 1); g.ao_pool(9, 1.3, 110)
    for (cx, h, r) in ((-6, 11, 6.5), (4, 7, 4.5), (9, 4, 3.2), (-1, 4, 3)):
        for y in range(0, h):
            for x in range(int(cx - r * 0.28), int(cx + r * 0.28) + 1):
                u = (x - cx) / max(1, r * 0.28)
                g.put(x, y, tone(STEM, 3 if u < -0.2 else 2 if u < 0.5 else 1))
        blob(g, FUNGUS, cx, h + r * 0.35, r, r * 0.62, shift=0)
        for y in range(int(h - 1), int(h + 1)):   # the gills' dark under the cap
            for x in range(int(cx - r * 0.8), int(cx + r * 0.8)): g.put(x, y, FUNGUS['D'])
        rng = random.Random(int(cx * 7 + h))
        for _ in range(int(r)):
            sx = int(cx + rng.uniform(-r * 0.6, r * 0.5)); sy = int(h + r * 0.35 + rng.uniform(-0.1, 0.5) * r * 0.62)
            glowdot(g, sx, sy, (236, 255, 246))
    g.outline(1)
    return g

def log():
    g = G(BARK, 2); g.ao_pool(16, 1.6, 120)
    R = 7
    for x in range(-24, 21):
        for y in range(0, 2 * R):
            ny = (y + 0.5 - R) / R
            nz = math.sqrt(max(0, 1 - ny * ny))
            l = 0.55 * ny + 0.5 * nz - 0.25
            c = tone(BARK, k4(l))
            if (x * 3 + y * 7) % 11 == 0 and k4(l) > 0: c = BARK['S']   # bark grain
            g.put(x, y, c)
        # moss over the top, a ragged edge
        top = 2 * R - 1
        depth = 2 + int(1.5 + 1.5 * math.sin(x * 0.7) + (x % 3 == 0))
        if -20 < x < 16:
            for y in range(top - depth, top + 1): g.put(x, y, tone(MOSS, 3 if y == top else 2 if y > top - 2 else 1))
    # the cut end, rings
    for x in range(20, 25):
        for y in range(0, 2 * R):
            dx = (x - 20) / 4.5; dy = (y + 0.5 - R) / R
            if dx * dx + dy * dy < 1:
                rr = math.sqrt(dx * dx * 0.3 + dy * dy)
                g.put(x, y, (176, 140, 92) if int(rr * 4) % 2 == 0 else (132, 100, 64))
    # a broken branch stub
    line(g, BARK['M'], -10, 2 * R, -13, 2 * R + 6, 2)
    g.outline(1)
    return g

def menhir():
    p = PALS['green']; g = G(p, 3); g.ao_pool(9, 1.4, 130)
    H = 34
    for y in range(0, H):
        f = y / H
        half = 7.5 - 2.2 * f - (3 * (f - 0.85) / 0.15 if f > 0.85 else 0)
        for x in range(int(-half), int(half) + 1):
            u = x / max(1, half)
            g.put(x, y, tone(p, 3 if u < -0.45 else 2 if u < 0.25 else 1 if u < 0.8 else 0))
    # a carved spiral, faintly lit
    for t in range(0, 70):
        a = t * 0.3; r = 0.9 + t * 0.07
        x = int(round(-0.5 + math.cos(a) * r)); y = int(round(17 + math.sin(a) * r))
        glowdot(g, x, y, (110, 200, 170) if t % 3 else (70, 140, 120))
    # moss down the lit shoulder
    for y in range(18, H):
        for x in range(-7, -1):
            if (x + y) % 4 and x < -6 + (H - y) * 0.25 + 2 and (x, y) in g.px: g.put(x, y, tone(MOSS, 2 if y % 3 else 3))
    g.outline(1)
    return g

def lanternpost():
    g = G(WOOD, 4); g.ao_pool(6, 1.5, 110)
    pts = [(0, 0), (1, 12), (-1, 24), (0, 38)]
    for i in range(len(pts) - 1): line(g, WOOD['M'], pts[i][0], pts[i][1], pts[i + 1][0], pts[i + 1][1], 3)
    for y in range(0, 38): g.put(2 + (1 if 12 < y < 24 else 0) - (1 if y >= 24 else 0), y, WOOD['S'])
    line(g, WOOD['M'], 0, 37, 11, 35, 2)               # the arm
    line(g, (40, 34, 30), 10, 34, 10, 30)              # the cord
    for x in range(7, 14):                             # the lantern: a cap, a lit pane, a base
        g.put(x, 29, (60, 52, 46)); g.put(x, 21, (60, 52, 46))
        for y in range(22, 29):
            core = abs(x - 10) <= 1 and 23 <= y <= 27
            c = (255, 236, 170) if core else (255, 176, 80) if 8 <= x <= 12 else (88, 70, 54)
            g.put(x, y, c)
            if core or 8 <= x <= 12: g.noout.add((x, y))
    g.put(10, 30, (60, 52, 46))
    # roots at the foot
    line(g, WOOD['S'], -1, 0, -5, -1); line(g, WOOD['S'], 2, 0, 6, -1)
    g.outline(1)
    return g

def deerskull():
    g = G(BONE, 5); g.ao_pool(10, 1.4, 90)
    blob(g, BONE, 0, 3, 6, 4)                          # the cranium, lying
    blob(g, BONE, 7, 2, 4.5, 2.4)                      # the snout
    for (x, y) in ((1, 3), (2, 3), (1, 4), (2, 4)): g.put(x, y, (40, 32, 28))   # the eye socket
    for (x, y) in ((10, 2), (10, 1)): g.put(x, y, (60, 50, 44))
    for s in (-1, 1):                                   # antlers, branching over the floor
        base = (-3, 5 + s)
        tip = (-14, 10 + s * 5)
        line(g, BONE['M'], base[0], base[1], tip[0], tip[1], 2)
        line(g, BONE['L'], -8, 7 + s * 2, -9, 13 + s * 3)
        line(g, BONE['L'], -12, 9 + s * 4, -17, 9 + s * 5)
    g.outline(1)
    return g

# ------------------------------------------------------------------ the sky ruin

def bust():
    p = MARBLE; g = G(p, 6); g.ao_pool(11, 1.4, 120)
    blob(g, p, 0, 4, 8, 4.5, shift=-1)                 # the broken neck, sunk in the floor
    blob(g, p, 0, 15, 9, 11)                           # the head, upright
    for x in range(-9, 9):                             # hair: curls over the crown
        for y in range(19, 27):
            if (x, y) in g.px and ((x + y) % 3 == 0 or y > 23): g.put(x, y, p['S'] if (x + 2 * y) % 4 else p['M'])
    for x in range(-2, 7): g.put(x, 17, p['D'])         # the brow
    for (x, y) in ((0, 15), (1, 15), (5, 15), (6, 15)): g.put(x, y, p['S'])   # closed eyes
    for y in range(10, 17): g.put(3 + (1 if y < 12 else 0), y, p['L'])        # the nose ridge
    for y in range(10, 12): g.put(5, y, p['S'])
    for x in range(1, 6): g.put(x, 8, p['S'])          # the lips
    for x in range(2, 5): g.put(x, 7, p['M'])
    for y in range(9, 16): g.put(8, y, p['D'])          # the cheek's shadow edge
    for (x, y) in ((-8, 12), (-7, 11), (-9, 13), (7, 22), (8, 21)): g.put(x, y, p['D'])   # chips and a crack
    g.outline(1)
    return g

def capital():
    p = MARBLE; g = G(p, 7); g.ao_pool(13, 1.3, 120)
    box(g, p, -12, 0, 24, 6, 8)                        # the abacus slab
    for cx in (-12, 12):                               # the volutes
        for x in range(cx - 5, cx + 6):
            for y in range(-1, 10):
                d = math.hypot(x + 0.5 - cx, y + 0.5 - 4.5)
                if d < 5.2: g.put(x, y, tone(p, 3 if x < cx - 1 else 2 if x < cx + 2 else 1))
        for t in range(0, 40):
            a = t * 0.32 * (1 if cx < 0 else -1); r = 4.6 - t * 0.11
            g.put(int(round(cx + math.cos(a) * r)), int(round(4.5 + math.sin(a) * r)), p['D'])
    for x in range(-8, 9, 3): g.put(x, 7, p['goldD'])  # the egg-and-dart, a gold line
    g.outline(1)
    return g

def pennant():
    g = G(SKYCLOTH, 8); g.ao_pool(6, 1.4, 110)
    box(g, MARBLE, -4, 0, 8, 4, 6)                     # a stone foot
    line(g, (150, 120, 70), 0, 4, 0, 44, 2)            # the pole
    g.put(0, 45, (226, 180, 84)); g.put(1, 45, (226, 180, 84))
    for x in range(2, 26):                             # the streaming pennant, waving
        f = (x - 2) / 24
        half = 5.5 * (1 - f) + 0.6
        mid = 40 + math.sin(f * 5.5) * 2.2
        for y in range(int(mid - half), int(mid + half) + 1):
            v = (y - mid) / max(1, half)
            k = 3 if v > 0.3 else 2 if v > -0.3 else 1
            if math.cos(f * 5.5) < -0.3: k -= 1
            c = tone(SKYCLOTH, k)
            if abs(abs(v) - 0.85) < 0.2 and f < 0.8: c = (226, 180, 84)
            g.put(x, y, c)
    g.outline(1)
    return g

def nest():
    g = G(TWIG, 9); g.ao_pool(13, 1.3, 120)
    rng = random.Random(9)
    for x in range(-13, 14):                           # a ring of twigs: a torus seen from above-front
        for y in range(0, 12):
            nx = x / 13.5; ny = (y - 5) / 6.5
            d = nx * nx + ny * ny
            if d >= 1: continue
            inner = (x / 8.5) ** 2 + ((y - 6.5) / 3.6) ** 2 < 1
            if inner: g.put(x, y, (40, 30, 22)); continue
            k = 3 if ny > 0.35 else 2 if ny > -0.1 else 1 if ny > -0.6 else 0
            if rng.random() < 0.3: k = max(0, k - 1)
            g.put(x, y, tone(TWIG, k))
    for _ in range(10):                                 # twigs sticking out
        a = rng.uniform(0, math.pi * 2); x0 = int(math.cos(a) * 12); y0 = int(5 + math.sin(a) * 5.5)
        line(g, TWIG['M'], x0, y0, x0 + int(math.cos(a) * 4), y0 + int(math.sin(a) * 2))
    blob(g, ramp(T(150, 150, 170), T(196, 196, 206), T(228, 226, 230), T(248, 246, 244)), 1, 8, 3.2, 3.8)   # an egg
    for (x, y) in ((-6, 9), (6, 10), (-2, 11)):        # feathers
        line(g, (220, 216, 226), x, y, x + 3, y + 3); line(g, (160, 160, 184), x + 1, y, x + 4, y + 3)
    g.outline(1)
    return g

def beacon():
    p = MARBLE; g = G(p, 10); g.ao_pool(9, 1.4, 120)
    g.drum(6.5, 0, 3, hatch=False); g.drum(3.2, 3, 13, hatch=False); g.drum(8.5, 13, 17, hatch=False)   # foot, stem, bowl
    for x in range(-8, 9):                             # the bowl's mouth, cold fire in it
        dy = 8.5 * SQ * math.sqrt(max(0, 1 - ((x + 0.5) / 8.5) ** 2)) - 1
        for y in range(int(17 - dy), int(17 + dy) + 1): g.put(x, y, (40, 60, 90))
    for (ox, hk, wk) in ((-3, 9, 2.6), (1, 14, 3.4), (4, 8, 2.2)):
        for y in range(15, 15 + hk):
            f = (y - 15) / hk; half = wk * math.sin(math.pi * min(1, (f + 0.1) / 1.1)) * (1 - f) ** 0.4
            lean = math.sin(f * 2.4) * wk * 0.4
            for x in range(int(ox + lean - half), int(ox + lean + half) + 1):
                d = abs(x + 0.5 - ox - lean) / max(0.5, half)
                c = (248, 252, 255) if d < 0.35 and f < 0.5 else (170, 220, 255) if d < 0.7 and f < 0.75 else (90, 150, 230)
                g.put(x, y, c); g.noout.add((x, y))
    g.outline(1)
    return g

# ------------------------------------------------------------------ the salt flats

def ribcage():
    g = G(BONE, 11); g.ao_pool(16, 1.3, 110)
    for x in range(-18, 19):                           # the spine along the floor
        g.put(x, 1, BONE['M']); g.put(x, 2, BONE['L'] if x % 3 else BONE['S']); g.put(x, 0, BONE['S'])
    for i, x0 in enumerate((-15, -7, 1, 9)):     # ribs arching up and over, the far side darker
        h = 17 - abs(i - 1.5) * 2.5
        for t in range(0, 34):
            a = math.pi * t / 33
            x = x0 + 3 + math.cos(a) * 5; y = 2 + math.sin(a) * h
            for o in (0, 1, 2):
                g.put(int(round(x)) + o, int(round(y)), (BONE['L'] if o == 0 else BONE['M']) if t < 14 else (BONE['M'] if o == 0 else BONE['S']))
    g.outline(1)
    return g

def cairn():
    g = G(SALTW, 12); g.ao_pool(11, 1.3, 120)
    box(g, SALTP, -10, 0, 12, 8, 8); box(g, SALTW, 2, 0, 9, 7, 7)
    box(g, SALTW, -7, 8, 10, 7, 7); box(g, SALTP, 0, 7, 7, 6, 6)
    box(g, SALTW, -4, 15, 7, 6, 6)
    for (x, y) in ((-2, 22), (0, 23), (1, 22)): g.put(x, y, SALTW['L'])   # a crystal on the top
    g.outline(1)
    return g

def crustedurn():
    g = G(CLAY, 13); g.ao_pool(9, 1.4, 120)
    def prof(f):
        if f < 0.1: return 5
        if f < 0.75: return 4.5 + 5.5 * math.sin(math.pi * (f - 0.1) / 0.65 * 0.95)
        return 4.2 if f < 0.9 else 5.2
    H = 28
    for y in range(0, H): g.drum(prof(y / H), y, y + 1, hatch=False)
    # the salt crust over the shoulders and in drips, its tone taken from the clay's
    clay = [CLAY[k] for k in ('D', 'S', 'M', 'L')]
    for (x, y), c in list(g.px.items()):
        if c[:3] not in clay: continue
        crust = y > 13 + 3 * math.sin(x * 0.9) or (y > 5 and (x * 5 + y * 3) % 11 == 0)
        if crust: g.put(x, y, tone(SALTW, clay.index(c[:3])))
    r = prof(0.99)
    for x in range(-int(r) + 1, int(r) - 1):
        dy = r * SQ * math.sqrt(max(0, 1 - ((x + 0.5) / r) ** 2)) - 1.2
        for y in range(int(H - dy), int(H + dy) + 1): g.put(x, y, (52, 36, 36))
    g.outline(1)
    return g

def prayerpoles():
    g = G(WOOD, 14); g.ao_pool(14, 1.2, 100)
    for px in (-14, 14):
        line(g, WOOD['M'], px, 0, px + (1 if px < 0 else -1), 36, 2)
        box(g, SALTW, px - 3, 0, 6, 3, 5)
    for t in range(0, 29):                             # the sagging cord
        x = -13 + t; y = 34 - 6 * math.sin(math.pi * t / 28)
        g.put(x, int(round(y)), (60, 46, 36))
    rng = random.Random(14)
    for i, x in enumerate(range(-10, 12, 4)):          # tattered flags, alternating rag and ochre
        y = int(round(34 - 6 * math.sin(math.pi * (x + 13) / 28)))
        pal = RAG if i % 2 == 0 else OCHRE
        for yy in range(y - 8, y):
            for xx in range(x, x + 3):
                if yy < y - 6 and rng.random() < 0.4: continue   # the frayed hem
                g.put(xx, yy, tone(pal, 3 if xx == x else 2 if xx == x + 1 else 1))
    g.outline(1)
    return g

def crystallamp():
    g = G(SALTP, 15); g.ao_pool(10, 1.4, 120)
    for (bx, h, w, lean) in ((-5, 18, 3.2, -0.25), (0, 28, 4.2, 0.0), (5, 20, 3.4, 0.22), (-8, 10, 2.4, -0.4), (8, 11, 2.4, 0.4)):
        for y in range(0, h):
            f = y / h; half = w * (1 - f ** 2.2)
            cx = bx + lean * y
            for x in range(int(cx - half), int(cx + half) + 1):
                u = (x + 0.5 - cx) / max(0.5, half)
                if abs(u) > 1: continue
                core = abs(u) < 0.3 and 0.15 < f < 0.8
                c = (255, 244, 248) if core else (246, 190, 206) if u < -0.2 else (214, 130, 162) if u < 0.45 else (150, 80, 116)
                g.put(x, y, c)
                if core: g.noout.add((x, y))
    g.outline(1)
    return g

# name -> (drawer, place, flat, light (radius, (r,g,b), intensity) or None, label)
PIECES = [
    ('forest_glowcaps', glowcaps, 'forest', False, (2.6, (0.42, 0.95, 0.78), 0.8), 'Glowing caps (lit heart)'),
    ('forest_log', log, 'forest', False, None, 'Fallen mossy log'),
    ('forest_menhir', menhir, 'forest', False, None, 'Standing stone with a spiral'),
    ('forest_lantern', lanternpost, 'forest', False, (2.4, (1.0, 0.72, 0.4), 0.8), 'Lantern on a post (lit heart)'),
    ('forest_deerskull', deerskull, 'forest', True, None, 'Antlered skull'),
    ('sky_bust', bust, 'sky', False, None, 'Toppled marble head'),
    ('sky_capital', capital, 'sky', False, None, 'Fallen column capital'),
    ('sky_pennant', pennant, 'sky', False, None, 'Pennant pole'),
    ('sky_nest', nest, 'sky', False, None, 'Great nest with an egg'),
    ('sky_beacon', beacon, 'sky', False, (2.8, (0.62, 0.82, 1.0), 0.85), 'Cold beacon (lit heart)'),
    ('salt_ribcage', ribcage, 'salt', False, None, 'Bleached ribcage'),
    ('salt_cairn', cairn, 'salt', False, None, 'Salt-block cairn'),
    ('salt_urn', crustedurn, 'salt', False, None, 'Salt-crusted urn'),
    ('salt_poles', prayerpoles, 'salt', False, None, 'Prayer poles'),
    ('salt_lamp', crystallamp, 'salt', False, (2.6, (1.0, 0.72, 0.82), 0.8), 'Crystal lamp (lit heart)'),
]

BG = {'forest': (34, 44, 32, 255), 'sky': (92, 96, 110, 255), 'salt': (176, 160, 166, 255)}

if __name__ == '__main__':
    out = sys.argv[1]; os.makedirs(out, exist_ok=True); meta = {}
    for name, fn, place, flat, light, label in PIECES:
        g = fn(); im, piv = g.image()
        png.write(im, os.path.join(out, name + '.png'))
        meta[name] = dict(px=piv[0], py=piv[1], w=im.w, h=im.h, place=place, flat=flat, light=light, label=label)
        # a close-up at 6x on the place's ground tone
        S = 6; pad = 10
        cu = png.Img(im.w * S + pad * 2, im.h * S + pad * 2, BG[place])
        cu.paste(im, pad, pad, S)
        png.write(cu, os.path.join(out, 'close_' + name + '.png'))
    json.dump(meta, open(os.path.join(out, 'meta.json'), 'w'), indent=1)
    print('\n'.join(f"{k}: {v['w']}x{v['h']}" for k, v in meta.items()))
