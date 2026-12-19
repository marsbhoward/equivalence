import sys
sys.path.insert(0, "/private/tmp/claude-501/s/875898759214/scratchpad/pil")
import png
from options import OPTIONS, tall, broken
out, name = sys.argv[1], sys.argv[2]
o = OPTIONS[name]
gs = [tall(o, 'Small'), tall(o, 'Medium'), broken(o, 'Medium'), tall(o, 'Medium', True), broken(o, 'Medium', True, seed=9), tall(o, 'Large')]
ims = [g.image()[0] for g in gs]
s = 2; W = sum(i.w for i in ims) * s + 16 * (len(ims) + 1); H = 300 * s // 1 + 30
H = max(i.h for i in ims) * s + 32
sh = png.Img(W, H, (48, 34, 30, 255)); x = 16
for i in ims: sh.paste(i, x, H - 16 - i.h * s, s); x += i.w * s + 16
png.write(sh, out)
