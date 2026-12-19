# Contact sheet of the natural pillar candidates dumped from the game (round places2): per place, a row per
# candidate (0 = today's worked column), feet on one line under each footprint's centre.
import sys, os
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import png
D = os.path.join(HERE, '..', 'img', 'pil')
BG = {'Caves': (40, 38, 46, 255), 'SnowyPeaks': (176, 188, 210, 255)}
COLS = [('Tall', 'Small', ''), ('Tall', 'Medium', ''), ('Tall', 'Large', ''), ('Tall', 'Medium', '_cr'),
        ('Broken', 'Small', ''), ('Broken', 'Medium', ''), ('Broken', 'Large', ''), ('Broken', 'Medium', '_cr')]
PIV = {}
for line in open(os.path.join(D, 'piv.txt')):
    p = line.split()
    if len(p) >= 4: PIV[p[0]] = tuple(float(v) for v in p[3].split(','))
def blend(dst, im, ox, oy, s):
    for y in range(im.h):
        for x in range(im.w):
            c = im.px[(im.h - 1 - y) * im.w + x]   # png rows top-down; the dump is bottom-up flipped? keep as read
            if c[3] == 0: continue
            for j in range(s):
                for i in range(s): dst.put(ox + x * s + i, oy + y * s + j, c)
S = int(sys.argv[2]) if len(sys.argv) > 2 else 2
for place in ('Caves', 'SnowyPeaks'):
    rows = [w for w in (sys.argv[1].split(',') if len(sys.argv) > 1 else '0,1,2,3'.split(','))]
    cw = 230 * S; rh = 280 * S
    sh = png.Img(cw * len(COLS) + 20, rh * len(rows) + 20, BG[place])
    for r, w in enumerate(rows):
        base = 10 + rh * (r + 1) - 40 * S
        for c, (st, sz, cr) in enumerate(COLS):
            n = f'{place}_{w}_{st}_{sz}{cr}'
            im = png.read(os.path.join(D, n + '.png')); px, py = PIV[n]
            ox = 10 + cw * c + cw // 2 - int(px * S); oy = base - (im.h - int(py)) * S
            for y in range(im.h):
                for x in range(im.w):
                    col = im.px[y * im.w + x]
                    if col[3] == 0: continue
                    for j in range(S):
                        for i in range(S): sh.put(ox + x * S + i, oy + y * S + j, col)
    png.write(sh, os.path.join(HERE, '..', 'img', f'pilsheet_{place}' + (sys.argv[3] if len(sys.argv) > 3 else '') + '.png'))
    print(place, sh.w, sh.h)
