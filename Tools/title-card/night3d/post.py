# Bloom, the Stone's red light, violet halos on the rifts, the door's spill, vignette and grain.
# Run: python3 post.py <work_dir> <shot>  ->  <work_dir>/<shot>_post.png
import json, sys, os, numpy as np
from PIL import Image, ImageFilter
WD, SHOT = sys.argv[1], sys.argv[2]
def glow(w, h, cx, cy, r):
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    return np.exp(-((xx - cx) ** 2 + (yy - cy) ** 2) / (2 * r * r))[..., None]
j = json.load(open(os.path.join(WD, SHOT + ".json")))
im = Image.open(os.path.join(WD, SHOT + ".png")).convert("RGB")
a = np.asarray(im).astype(np.float32) / 255
h, w = a.shape[:2]
B = j["fpx"] * 1.5          # the wide card's width; glows sized by it read the same in every frame
lum = a.max(axis=2)
bright = np.clip((lum - 0.75) / 0.25, 0, 1)[..., None] * a
b = Image.fromarray((bright * 255).astype(np.uint8))
bloom = sum(k * np.asarray(b.filter(ImageFilter.GaussianBlur(r))).astype(np.float32) / 255
            for r, k in ((B * 0.004, 0.7), (B * 0.015, 0.6), (B * 0.05, 0.5)))
sx, sy = j["stone"]
add = bloom * 0.6
# the Stone's great red light, rings of it like the original's
add += glow(w, h, sx, sy, B * 0.018) * np.array([1.0, 0.35, 0.25]) * 0.55
add += glow(w, h, sx, sy, B * 0.06) * np.array([1.0, 0.16, 0.08]) * 0.38
add += glow(w, h, sx, sy, B * 0.2) * np.array([0.8, 0.08, 0.05]) * 0.3
for rx, ry in j["rifts"]:
    add += glow(w, h, rx, ry, B * 0.07) * np.array([0.48, 0.24, 1.0]) * 0.35
dx, dy = j["door"]
add += glow(w, h, dx, dy + B * 0.034, B * 0.03) * np.array([1.0, 0.97, 0.92]) * 0.35
out = 1 - (1 - a) * (1 - np.clip(add, 0, 1))
# vignette and grain, as the original has
yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
v = 1 - 0.55 * (((xx - w / 2) / (w / 2)) ** 2 + ((yy - h / 2) / (h / 2)) ** 2) / 2
out = out * np.clip(v, 0.3, 1)[..., None]
rng = np.random.default_rng(7)
out = out + rng.normal(0, 0.012, out.shape)
Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8)).save(os.path.join(WD, SHOT + "_post.png"))
print("ok")
