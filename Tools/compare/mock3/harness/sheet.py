# Contact sheets: each place's pieces at 6x on its ground tone, alpha-blended (the contact pools are translucent).
import sys, os, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import png
from kits import BG
def blend(dst, src, ox, oy, s):
    for y in range(src.h):
        for x in range(src.w):
            c = src.px[y * src.w + x]
            if c[3] == 0: continue
            a = c[3] / 255
            for sy in range(s):
                for sx in range(s):
                    X, Y = ox + x * s + sx, oy + y * s + sy
                    d = dst.px[Y * dst.w + X]
                    dst.px[Y * dst.w + X] = [int(d[i] * (1 - a) + c[i] * a) for i in range(3)] + [255]
if __name__ == '__main__':
    d = sys.argv[1]; meta = json.load(open(os.path.join(d, 'meta.json')))
    for place in ('forest', 'sky', 'salt'):
        names = [n for n in meta if meta[n]['place'] == place]
        ims = [png.read(os.path.join(d, n + '.png')) for n in names]
        S = 6; pad = 16
        W = sum(i.w * S + pad for i in ims) + pad; H = max(i.h for i in ims) * S + pad * 2
        sh = png.Img(W, H, BG[place]); x = pad
        for n, i in zip(names, ims):
            blend(sh, i, x, H - pad - i.h * S, S); x += i.w * S + pad
        png.write(sh, os.path.join(d, 'sheet_' + place + '.png'))
        # and each close-up again, blended
        for n, i in zip(names, ims):
            cu = png.Img(i.w * S + 20, i.h * S + 20, BG[place]); blend(cu, i, 10, 10, S)
            png.write(cu, os.path.join(d, 'close_' + n + '.png'))
