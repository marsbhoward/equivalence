import sys, math, json, os
sys.path.insert(0, "/private/tmp/claude-501/s/875898759214/scratchpad/pil")
import png
from pillar import G, PALS, jagfn, SQ

PPU = 75
SIZES = {'Small': 0.45, 'Medium': 0.7, 'Large': 1.05}
TALL = {'Small': 1.6, 'Medium': 1.95, 'Large': 2.3}
BROKEN = {'Small': 0.95, 'Medium': 1.15, 'Large': 1.35}

def tall(opt, size, cracked=False, seed=1):
    R = SIZES[size] * PPU; H = TALL[size] * PPU
    pal = dict(PALS[opt.get('pal', 'slate')])
    if cracked:  # lighter and warmer, as the cracked walls' rule
        pal = {k: (tuple(min(255, int(c*(1.06 if opt.get('pal')=='marble' else 1.25) + (4 if opt.get('pal')=='marble' else 18))) for c in v) if k not in ('rim', 'gold', 'goldD', 'goldL', 'crack') else v) for k, v in pal.items()}
    g = G(pal, seed)
    g.ao_pool(R, 1.5 if opt.get('ao') else 0.01, 150 if opt.get('ao') else 0)
    style = opt['style']
    if style == 'pedestal':
        H = opt.get('ph', 0.8) * PPU
    b1 = max(6, R * 0.13); b2 = b1 + max(7, R * 0.15)
    shaftR = R * (0.74 if style != 'pedestal' else 0.80)
    capH = max(10, R * 0.24); neck = H - capH
    g.drum(R * 1.04, 0, b1, hatch=False)                        # the plinth
    g.underline(R*1.04, b1, 1) if opt.get('lines') else None
    g.torus(R * 0.92, b1, b2)                                    # the torus moulding
    key = None
    if opt.get('key'):
        kh = max(7, R * 0.16)
        key = (neck - kh - 4, neck - 4) if style != 'pedestal' else (neck - kh - 3, neck - 3)
    g.drum(shaftR, b2, neck, flutes=opt.get('flutes', 0), key=key, hatch=opt.get('hatch', True), cast=opt.get('cast', 0),
           ao=opt.get('aoface', 0), seams=() if style == 'pedestal' else (b2 + (neck-b2)/3, b2 + (neck-b2)*2/3) if not key else (b2 + (neck-b2)/2.4,))
    if opt.get('lines'): g.underline(shaftR, b2, 1)
    if opt.get('goldring'):
        g.drum(shaftR * 1.06, neck, neck + 3, gold=True, hatch=False)
        neck += 3
    g.torus(shaftR * 1.12, neck, neck + capH * 0.45)            # the echinus
    g.drum(R * 0.98, neck + capH * 0.45, H, hatch=False)         # the abacus
    if opt.get('lines'): g.underline(R*0.98, neck + capH*0.45, 2); g.underline(shaftR*1.12, neck, 2)
    top = opt.get('top')
    if top == 'brazier': g.brazier(R, H + R * SQ * 0.2)
    if cracked:
        g.chip_top(R * 0.55, R * 0.3); g.rubble(R, 4)
    g.outline(opt.get('ow', 2))
    if cracked:
        g.fissures(3, int(-shaftR*0.7), int(shaftR*0.6), int(neck), int(b2), glow=opt.get('glowcrack'))
    return g

def broken(opt, size, cracked=False, seed=2):
    R = SIZES[size] * PPU; H = BROKEN[size] * PPU * (0.68 if cracked else 1)
    pal = dict(PALS[opt.get('pal', 'slate')])
    if cracked:
        pal = {k: (tuple(min(255, int(c*(1.06 if opt.get('pal')=='marble' else 1.25) + (4 if opt.get('pal')=='marble' else 18))) for c in v) if k not in ('rim', 'gold', 'goldD', 'goldL', 'crack') else v) for k, v in pal.items()}
    g = G(pal, seed)
    g.ao_pool(R, 1.5 if opt.get('ao') else 0.01, 150 if opt.get('ao') else 0)
    b1 = max(6, R * 0.13); b2 = b1 + max(7, R * 0.15); shaftR = R * 0.74
    if opt.get('fallen'):
        g.fallen(R * 1.25, -R * SQ * 0.35, shaftR * 0.62, R * 0.42, flutes=opt.get('flutes', 0))
    g.drum(R * 1.04, 0, b1, hatch=False)
    g.torus(R * 0.92, b1, b2)
    g.drum(shaftR, b2, H, flutes=opt.get('flutes', 0), hatch=opt.get('hatch', True), jag=jagfn(shaftR, cracked, seed),
           seams=(b2 + (H-b2)*0.5,), ao=opt.get('aoface', 0))
    if opt.get('lines'): g.underline(shaftR, b2, 1)
    g.rubble(R, 5 if cracked else 3, seed)
    g.outline(opt.get('ow', 2))
    if cracked: g.fissures(3, int(-shaftR*0.7), int(shaftR*0.6), int(H - 10), int(b2), glow=opt.get('glowcrack'))
    return g

OPTIONS = {
 'today':    dict(style='tall', pal='brown', hatch=False, flutes=4, ow=2),
 'restyle':  dict(style='tall', pal='slate', hatch=True, flutes=4, ow=2, ao=True, cast=6, lines=True),
 'tartarus': dict(style='tall', pal='slate', hatch=True, flutes=0, ow=3, ao=True, cast=7, key=True, goldring=True, lines=True, top='brazier', fallen=True, glowcrack=(255,150,60)),
 'pedestal': dict(style='pedestal', pal='slate', hatch=True, ow=3, ao=True, cast=5, key=True, goldring=True, lines=True, top='brazier', ph=0.85, glowcrack=(255,150,60)),
 'elysium':  dict(style='tall', pal='marble', hatch=True, flutes=4, ow=2, ao=True, cast=6, goldring=True, lines=True, fallen=True),
}

if __name__ == '__main__':
    out = sys.argv[1]
    ims = []
    for name in sys.argv[2:]:
        o = OPTIONS[name]
        for maker, cr in ((tall, False), (broken, False), (tall, True)):
            g = maker(o, 'Medium', cr)
            im, piv = g.image(); ims.append(im)
    W = sum(i.w for i in ims) * 2 + 12 * (len(ims) + 1); Hh = max(i.h for i in ims) * 2 + 24
    sh = png.Img(W, Hh, (46, 44, 54, 255)); x = 12
    for i in ims: sh.paste(i, x, Hh - 12 - i.h * 2, 2); x += i.w * 2 + 12
    png.write(sh, out)
