import sys, json, os
sys.path.insert(0, "/private/tmp/claude-501/s/875898759214/scratchpad/pil")
import png
from options import OPTIONS, tall, broken
out = sys.argv[1]; os.makedirs(out, exist_ok=True); meta = {}
for name in sys.argv[2:]:
    o = OPTIONS[name]
    for size in ('Small', 'Medium', 'Large'):
        for style, mk in (('Tall', tall), ('Broken', broken)):
            for cr in (False, True):
                for v in range(2):
                    g = mk(o, size, cr, seed=1 + v * 17 + (5 if cr else 0))
                    im, piv = g.image()
                    fn = f"{name}_{style}_{size}_{'c' if cr else 'w'}_{v}.png"
                    png.write(im, os.path.join(out, fn)); meta[fn] = [piv[0], piv[1], im.w, im.h]
json.dump(meta, open(os.path.join(out, 'meta.json'), 'w'))
print(len(meta))
