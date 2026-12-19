# Candidate prop kits for the CAVES and the SNOWY PEAKS (round places1), drawn texel by texel at the floor's 37.5 a
# unit on the kits1 helper (Tools/compare/mock3/harness/kits.py): cel tones lit from the upper left, ink on the
# edge, a soft contact pool, y UP from the foot. Writes one png per piece + meta.json (pivot, flat, light).
import sys, os, math, json, random
HERE = os.path.dirname(os.path.abspath(__file__))
M3 = os.path.join(HERE, '..', '..', 'mock3', 'harness')
sys.path.insert(0, M3)
sys.path.insert(0, os.path.join(HERE, '..', '..', 'mock2', 'harness'))
import png
from pillar import G, SQ
from kits import T, ramp, tone, k4, blob, box, line, glowdot

ROCK = ramp(T(22, 20, 28), T(40, 37, 48), T(66, 62, 76), T(98, 94, 108))
LIME = ramp(T(68, 64, 70), T(106, 102, 104), T(148, 144, 138), T(188, 182, 170))
TEAL = [(18, 58, 62), (42, 138, 132), (98, 228, 212), (210, 255, 246)]
IRON = ramp(T(26, 24, 28), T(48, 46, 52), T(78, 76, 84), T(120, 118, 126))
PLANK = ramp(T(40, 28, 20), T(70, 50, 34), T(104, 76, 50), T(140, 106, 72))
GRANITE = ramp(T(30, 32, 42), T(50, 54, 68), T(82, 88, 106), T(122, 128, 146))
SNOW = ramp(T(126, 142, 176), T(170, 186, 214), T(214, 224, 240), T(244, 248, 255))
FIR = ramp(T(14, 34, 30), T(24, 56, 46), T(40, 84, 64), T(66, 116, 86))
ICE = ramp(T(70, 110, 160), T(120, 170, 214), T(176, 216, 244), T(232, 248, 255))
ROPE = ramp(T(70, 52, 30), T(118, 90, 52), T(160, 126, 76), T(196, 164, 110))
METALS = [(222, 176, 86), (200, 120, 70), (200, 204, 214)]   # gold, copper, silver glints in the ore

def pole(g, pal, x0, y0, n, run, sy=1):
    """A straight pole at an exact pixel-art slope: one step up (or down, sy=-1) every `run` across - never the
    uneven stairs of a free-angle line. Four texels drawn so the ink outline leaves a clean core two thick, lit
    over shaded."""
    for i in range(n):
        x = x0 + i; y = y0 + sy * (i // run)
        for k, c in enumerate((pal['D'], pal['S'], pal['L'], pal['M'])): g.put(x, y + k, c)   # the outline inks the edge rows

# ------------------------------------------------------------------ the caves

def geode():
    """A geode broken open where it lies: a lumpy rock, its top half gone, the hollow inside lined with teal
    crystal points that glow - the caves' lit heart."""
    g = G(ROCK, 21); g.ao_pool(12, 1.4, 130)
    rng = random.Random(21)
    for x in range(-13, 14):                                   # the lower shell: a lumpy bowl of rock
        f = x / 13.5
        top = int(9 + 3 * math.sqrt(max(0, 1 - f * f)) + rng.choice((0, 0, 1, -1)))   # its broken rim, jagged
        bot = int(2 - 2 * math.sqrt(max(0, 1 - f * f)))
        for y in range(bot, top):
            ny = (y - 5) / 8; l = -0.55 * f + 0.35 * ny + 0.2
            g.put(x, y, tone(ROCK, k4(l)))
    for x in range(-11, 12):                                   # the hollow seen from above-front: crystal points
        f = x / 11.5
        depth = int(6 * math.sqrt(max(0, 1 - f * f)))
        rim = int(9 + 3 * math.sqrt(max(0, 1 - (x / 13.5) ** 2)))
        for y in range(rim - depth, rim + 3):
            if (x, y) not in g.px and y >= rim: pass
            d = abs(f) * 0.7 + (rim + 2 - y) / 14
            k = 3 if d < 0.3 else 2 if ((x + 40) // 3) % 2 == 0 else 1     # crystal faces in bands, the heart brightest
            g.put(x, y, TEAL[k]); g.noout.add((x, y))
        if x % 3 == 0 and abs(x) < 10:                          # points standing up out of the hollow
            h = 3 + (abs(x) < 5) * 2
            for y in range(rim + 3, rim + 3 + h):
                g.put(x, y, TEAL[3] if y < rim + 3 + h - 1 else TEAL[2]); g.noout.add((x, y))
    for x in range(-13, 14):                                   # the rind: a pale cut line round the rim
        rim = int(9 + 3 * math.sqrt(max(0, 1 - (x / 13.5) ** 2)))
        if (x, rim - 1) in g.px and abs(x) > 10: g.put(x, rim - 1, LIME['L'])
    for (x, y) in ((-2, 13), (3, 12), (0, 14)): glowdot(g, x, y, (236, 255, 250))
    g.outline(1)
    return g

def stalagmites():
    g = G(LIME, 22); g.ao_pool(10, 1.4, 130)
    for (bx, h, w) in ((-6, 22, 5.5), (2, 34, 6.5), (8, 15, 4.2), (-11, 10, 3.4)):
        for y in range(0, h):
            f = y / h; half = w * (1 - f) ** 0.9 + 0.4
            for x in range(int(bx - half), int(bx + half) + 1):
                u = (x + 0.5 - bx) / max(0.5, half)
                if abs(u) > 1: continue
                k = 3 if u < -0.45 else 2 if u < 0.3 else 1 if u < 0.8 else 0
                if (y + int(bx)) % 7 == 0 and k > 0: k -= 1                         # the drip rings
                g.put(x, y, tone(LIME, k))
        g.put(int(bx), h, LIME['L'])
    g.outline(1)
    return g

def minecart():
    g = G(IRON, 23); g.ao_pool(15, 1.3, 130)
    for x in range(-20, 21):                                                       # two rails and the sleepers
        g.put(x, 0, IRON['S']); g.put(x, 3, IRON['M'])
    for x in range(-18, 19, 6):
        for y in range(-1, 5): g.put(x, y, PLANK['S']); g.put(x + 1, y, PLANK['M'])
    box(g, PLANK, -12, 4, 22, 12, 7)                                               # the cart's box
    for x in range(-12, 10, 7):                                                    # iron straps
        for y in range(4, 16): g.put(x, y, IRON['M'] if x < 0 else IRON['S'])
    for x in range(-12, 10): g.put(x, 15, IRON['L']); g.put(x, 4, IRON['S'])
    for wx in (-8, 6):                                                             # wheels
        for x in range(wx - 3, wx + 4):
            for y in range(1, 8):
                d = math.hypot(x + 0.5 - wx, y + 0.5 - 4.5)
                if d < 3.6: g.put(x, y, IRON['D'] if d > 2.4 else IRON['M'])
    rng = random.Random(23)
    for _ in range(14):                                                            # ore heaped over the rim
        x = rng.randint(-11, 11); y = 17 + rng.randint(0, 4) - abs(x) // 5
        r = rng.uniform(1.6, 2.8)
        blob(g, ROCK, x, y, r, r * 0.8)
        if rng.random() < 0.6: glowdot(g, int(x), int(y + 1), METALS[rng.randint(0, 2)])
    g.outline(1)
    return g

def oreheap():
    g = G(ROCK, 24); g.ao_pool(13, 1.2, 100)
    rng = random.Random(24)
    for _ in range(16):
        x = rng.uniform(-12, 12); y = rng.uniform(1, 9 - abs(x) * 0.4)
        r = rng.uniform(1.6, 3.2)
        blob(g, ROCK, x, y, r, r * 0.75)
        if rng.random() < 0.55: glowdot(g, int(x), int(y), METALS[rng.randint(0, 2)])
    pole(g, PLANK, -13, 3, 18, 2)                                                   # a pick lying over it: a straight haft
    pole(g, IRON, 1, 16, 8, 1, sy=-1)                                                  # its head, square across the haft's end
    g.outline(1)
    return g

def rimpool():
    g = G(LIME, 25); g.ao_pool(12, 1.2, 90)
    for ring, (rx, ry, c) in enumerate(((12, 6, LIME['M']), (10, 4.8, LIME['L']), (8.4, 3.8, (14, 70, 74)))):
        for x in range(-13, 14):
            for y in range(-1, 14):
                nx = x / rx; ny = (y - 5) / ry
                if nx * nx + ny * ny < 1: g.put(x, y, c)
    for x in range(-12, 13):                                                       # the terraced rims, lit
        y = int(round(5 + 6 * math.sqrt(max(0, 1 - (x / 12) ** 2))))
        if (x, y) in g.px: g.put(x, y, LIME['L'])
    for (x, y) in ((-3, 5), (1, 4), (3, 6)): glowdot(g, x, y, (226, 244, 240))     # cave pearls
    for (x, y) in ((-5, 7), (5, 4)): glowdot(g, x, y, TEAL[2])
    g.outline(1)
    return g

# ------------------------------------------------------------------ the peaks

def campfire():
    g = G(GRANITE, 31); g.ao_pool(10, 1.4, 110)
    for x in range(-11, 12):                                                       # trodden snow round it
        for y in range(-2, 8):
            if (x / 11) ** 2 + ((y - 3) / 5) ** 2 < 1: g.put(x, y, SNOW['M'] if y > 2 else SNOW['S'])
    for (x, y) in ((-8, 3), (-5, 6), (0, 7), (5, 6), (8, 3), (5, 0), (0, -1), (-5, 0)):   # the ring of stones
        blob(g, GRANITE, x, y, 2.2, 1.7)
    line(g, PLANK['S'], -5, 2, 5, 5, 2); line(g, PLANK['M'], -5, 5, 5, 2, 2)       # crossed logs
    for (ox, hk, wk) in ((-2, 9, 2.4), (1, 13, 3.0), (3, 8, 2.0)):
        for y in range(4, 4 + hk):
            f = (y - 4) / hk; half = wk * math.sin(math.pi * min(1, (f + 0.1) / 1.1)) * (1 - f) ** 0.4
            lean = math.sin(f * 2.4) * wk * 0.4
            for x in range(int(ox + lean - half), int(ox + lean + half) + 1):
                d = abs(x + 0.5 - ox - lean) / max(0.5, half)
                c = (255, 248, 214) if d < 0.35 and f < 0.5 else (255, 204, 80) if d < 0.7 and f < 0.75 else (244, 118, 34)
                g.put(x, y, c); g.noout.add((x, y))
    g.outline(1)
    return g

def boulder():
    g = G(GRANITE, 32); g.ao_pool(12, 1.4, 130)
    blob(g, GRANITE, 0, 9, 12, 9)
    blob(g, GRANITE, 8, 6, 6, 5.5)
    for x in range(-12, 13):                                                       # snow lying on the top
        top = max([y for (xx, y) in g.px if xx == x] or [None]) if any(xx == x for (xx, _) in g.px) else None
        if top is None: continue
        depth = 2 + int(1.5 + 1.2 * math.sin(x * 0.6))
        for y in range(top - depth, top + 1):
            if (x, y) in g.px: g.put(x, y, SNOW['L'] if y >= top - 1 else SNOW['M'])
    g.outline(1)
    return g

def firsapling():
    g = G(FIR, 33); g.ao_pool(8, 1.4, 120)
    for y in range(0, 6): g.put(0, y, PLANK['S']); g.put(-1, y, PLANK['M'])
    tiers = ((5, 11), (13, 9), (20, 7), (26, 5), (31, 3))
    for i, (y0, w) in enumerate(tiers):
        for y in range(y0, y0 + 9):
            f = (y - y0) / 9; half = w * (1 - f) + 0.5
            for x in range(int(-half), int(half) + 1):
                u = x / max(1, half)
                g.put(x, y, tone(FIR, 3 if u < -0.4 else 2 if u < 0.3 else 1))
        for x in range(-w, w + 1):                                                 # snow laden on each tier
            y = y0 + 1 + int(abs(x) * 0.25)
            if (x, y) in g.px:
                g.put(x, y, SNOW['L']); g.put(x, y + 1, SNOW['M']) if (x, y + 1) in g.px else None
    g.outline(1)
    return g

def iceaxe():
    g = G(SNOW, 34); g.ao_pool(11, 1.2, 80)
    for t in range(0, 60):                                     # a coil of rope, lying: three loops, two texels thick
        a = t * 0.32; r = 4.2 + (t // 20) * 1.6
        x = -5 + math.cos(a) * r; y = 6 + math.sin(a) * r * 0.55
        c = ROPE['L'] if math.sin(a) > 0.3 else ROPE['M'] if math.sin(a) > -0.4 else ROPE['S']
        g.put(int(round(x)), int(round(y)), c); g.put(int(round(x)) + 1, int(round(y)), c)
    line(g, ROPE['M'], 2, 5, 9, 1, 2)                          # its loose end
    pole(g, PLANK, 3, 3, 12, 2)                                # the axe's shaft, straight
    pole(g, IRON, 11, 12, 7, 1, sy=-1)                         # its head
    g.outline(1)
    return g

def iceshards():
    g = G(ICE, 35); g.ao_pool(10, 1.4, 120)
    for (bx, h, w, lean) in ((-5, 16, 3.0, -0.3), (0, 26, 4.0, 0.05), (5, 18, 3.2, 0.28), (-9, 8, 2.2, -0.5), (9, 9, 2.2, 0.5)):
        for y in range(0, h):
            f = y / h; half = w * (1 - f ** 1.6); cx = bx + lean * y
            for x in range(int(cx - half), int(cx + half) + 1):
                u = (x + 0.5 - cx) / max(0.5, half)
                if abs(u) > 1: continue
                c = ICE['L'] if u < -0.35 else ICE['M'] if u < 0.4 else ICE['S']
                if abs(u) < 0.15 and 0.2 < f < 0.7: c = (250, 254, 255)
                g.put(x, y, c)
    g.outline(1)
    return g

# name -> (drawer, place, flat, light (radius, (r,g,b), intensity) or None, label)
PIECES = [
    ('caves_geode', geode, 'caves', False, (2.8, (0.45, 0.95, 0.86), 0.85), 'Split geode (lit)'),
    ('caves_stalagmites', stalagmites, 'caves', False, None, 'Stalagmites'),
    ('caves_minecart', minecart, 'caves', False, None, 'Ore cart on a rail'),
    ('caves_oreheap', oreheap, 'caves', True, None, 'Ore heap and a pick'),
    ('caves_rimpool', rimpool, 'caves', True, None, 'Rimstone pool with pearls'),
    ('peaks_campfire', campfire, 'peaks', False, (2.8, (1.0, 0.66, 0.32), 0.9), 'Campfire in the snow (lit)'),
    ('peaks_boulder', boulder, 'peaks', False, None, 'Boulder under snow'),
    ('peaks_fir', firsapling, 'peaks', False, None, 'Laden fir sapling'),
    ('peaks_iceaxe', iceaxe, 'peaks', True, None, 'Ice axe and rope'),
    ('peaks_iceshards', iceshards, 'peaks', False, None, 'Ice shards'),
]

BG = {'caves': (40, 38, 46, 255), 'peaks': (190, 204, 228, 255)}

if __name__ == '__main__':
    out = sys.argv[1]; os.makedirs(out, exist_ok=True); meta = {}
    for name, fn, place, flat, light, label in PIECES:
        g = fn(); im, piv = g.image()
        png.write(im, os.path.join(out, name + '.png'))
        meta[name] = dict(px=piv[0], py=piv[1], w=im.w, h=im.h, place=place, flat=flat, light=light, label=label)
    json.dump(meta, open(os.path.join(out, 'meta.json'), 'w'), indent=1)
    print('\n'.join(f"{k}: {v['w']}x{v['h']}" for k, v in meta.items()))
