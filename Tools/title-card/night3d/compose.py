# The title round the sigil door, split: the ring circling the door, EQUIVALENCE with its bar over the lintel,
# its reflection with the other bar under the steps. Placed from each shot's door, so every size matches the
# wide card. Run: python3 compose.py <work_dir> <out_dir>
import json, os, sys
from PIL import Image
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import logo

WD, OUTD = sys.argv[1], sys.argv[2]
logo.COL = (255, 252, 246, 255)
ring = logo.mark(2, word=False)
word = logo.mark(2, ring=False)                        # 984 x 922: two pixels per unit of the 492 x 461 mark
top = word.crop((210, 356, 774, 456)); top = top.crop(top.getbbox())         # the word and the bar under it
bot = word.crop((210, 462, 774, 562)); bot = bot.crop(bot.getbbox())         # the bar over the reflection, and it

# Measured on the wide card, where the door's frame (lintel to sill) is 271 px: the ring 555 px wide on the
# door's middle, the title 270 px wide, 6 px clear of the lintel and 8 px clear of the steps.
SHOTS = (("wide", "epic_offer_wide_2560x1440.png", None),
         ("tall", "epic_offer_tall_1200x1600.png", None),
         ("itch", "itch_cover_630x500.png", (630, 500)))

def fit(im, w):
    return im.resize((round(w), round(w * im.height / im.width)), Image.LANCZOS)

for shot, name, final in SHOTS:
    jp = os.path.join(WD, shot + ".json")
    if not os.path.exists(jp):
        continue
    j = json.load(open(jp))
    bg = Image.open(os.path.join(WD, shot + "_post.png")).convert("RGBA")
    bg.convert("RGB").save(os.path.join(OUTD, f"art_{shot}_notitle.png"), optimize=True)   # for pages that set the title in type
    dx, dy = j["door"]
    t_, b_ = j["door_top"][1], j["door_bot"][1]
    k = (b_ - t_) / 271.0
    r = fit(ring, 555 * k)
    bg.alpha_composite(r, (round(dx - r.width / 2), round(dy - r.height / 2)))
    tw = 270 * k
    t = fit(top, tw); b = fit(bot, tw)
    bg.alpha_composite(t, (round(dx - tw / 2), round(t_ - 6 * k - t.height)))
    bg.alpha_composite(b, (round(dx - tw / 2), round(b_ + 8 * k)))
    out = bg.convert("RGB")
    if final:
        out = out.resize(final, Image.LANCZOS)
    out.save(os.path.join(OUTD, name), optimize=True)
    print(name, out.size)
    if shot == "wide":     # the 1200 x 630 link preview: the wide card scaled to 1200 and cut round the door
        lp = out.resize((1200, 675), Image.LANCZOS)
        top_ = max(0, min(675 - 630, round(dy * 1200 / out.width - 330)))
        lp.crop((0, top_, 1200, top_ + 630)).save(os.path.join(OUTD, "link_preview_1200x630.png"), optimize=True)
