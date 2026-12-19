# Far sight candidates (round places2) on their void, 2x, one strip per place.
import sys, os
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import png
D = os.path.join(HERE, '..', 'img')
BG = {'Caves': (14, 13, 18, 255), 'SnowyPeaks': (199, 209, 229, 255)}
for place in BG:
    ims = [png.read(os.path.join(D, f'fs_{place}_{i}.png')) for i in range(5)]
    S = 2; sh = png.Img(5 * 200 * S + 60, 200 * S + 20, BG[place])
    for k, im in enumerate(ims):
        for y in range(70, 270):
            for x in range(im.w):
                c = im.px[y * im.w + x]
                if c[3] == 0: continue
                for j in range(S):
                    for i in range(S): sh.put(10 + k * (200 * S + 10) + x * S + i, 10 + (y - 70) * S + j, c)
    png.write(sh, os.path.join(D, f'fssheet_{place}.png')); print(place, sh.w, sh.h)
