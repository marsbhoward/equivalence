# Contact sheets for round places1: each place's pieces at 6x on its ground tone, alpha-blended.
import sys, os, json
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE); sys.path.insert(0, os.path.join(HERE, '..', '..', 'mock3', 'harness'))
import png
from sheet import blend
from kits2 import BG
if __name__ == '__main__':
    d = sys.argv[1]; meta = json.load(open(os.path.join(d, 'meta.json')))
    for place in ('caves', 'peaks'):
        names = [n for n in meta if meta[n]['place'] == place]
        ims = [png.read(os.path.join(d, n + '.png')) for n in names]
        S = 6; pad = 16
        W = sum(i.w * S + pad for i in ims) + pad; H = max(i.h for i in ims) * S + pad * 2
        sh = png.Img(W, H, BG[place]); x = pad
        for n, i in zip(names, ims):
            blend(sh, i, x, H - pad - i.h * S, S); x += i.w * S + pad
        png.write(sh, os.path.join(d, 'sheet_' + place + '.png'))
        for n, i in zip(names, ims):
            cu = png.Img(i.w * S + 20, i.h * S + 20, BG[place]); blend(cu, i, 10, 10, S)
            png.write(cu, os.path.join(d, 'close_' + n + '.png'))
