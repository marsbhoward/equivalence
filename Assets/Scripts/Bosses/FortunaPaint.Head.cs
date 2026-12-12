using UnityEngine;
using WP = Convergence.Bosses.WreathePainter;

namespace Convergence.Bosses
{
    public static partial class FortunaPainter
    {
        // ------------------------------------------------------------------ the head face on: split down the middle, human on
        // her right (the viewer's left), cat on her left; the player's drawn eyes, the mixed nose and mouth (rounds 3-4)

        const float HX = 0f, HY = -52.5f;
        static float SplitAt(float y) => Round(Mathf.Sin(y * 1.7f) * 0.6f * 2f) / 2f * 0.5f;
        static readonly Color WarmCheek = Rgb(214, 120, 104);

        static void Head(Design D, Pose P)
        {
            // the neck, skin (every settled outfit has her skin down the front)
            Tube(Body, new[] { V3(0f, -45.5f, 1.7f), V3(0f, -49.5f, 1.55f) }, (info, q) => SkinTone(D, info, 0.12f));
            Part(-5.6f, -57.6f, 6.4f, -46.8f, (x, y) =>
            {
                float by = y - HY, u = x / 4.8f, v = by / (by > 0f ? 5.2f : 4.6f), d = u * u + v * v;
                if (x < SplitAt(y) && by > 1.6f && -x > 4.7f - (by - 1.6f) * 1.3f) return -0.3f;   // the human jaw, trimmed to a chin
                if (x > 0f && by > 1.2f) d = u * u * 0.86f + v * v * 1.04f;                     // the cat cheek, rounder
                if (d > 1f) return -(Mathf.Sqrt(d) - 1f) * 4f;
                float h = 3.4f * Mathf.Sqrt(1f - d) + 0.5f;
                if (x < 0f) h += 0.3f * Exp(-Sq((x + 3f) / 1f) - Sq((by - 0.6f) / 0.9f));   // the human cheekbone
                if (x > 0f) h += 0.4f * Exp(-Sq((x - 1.4f) / 1.3f) - Sq((by - 2.1f) / 0.9f));   // the whisker pad
                return h;
            }, info =>
            {
                float lx = info.Lx, ly = info.Ly;
                if (lx < SplitAt(ly))
                {
                    var c = SkinTone(D, info, -0.02f);
                    float bl = Exp(-Sq((lx + 3.1f) / 1.1f) - Sq((ly + 51.4f) / 0.8f)); if (bl > 0.1f) c = Mix(c, WarmCheek, bl * 0.28f);   // a warm cheek
                    return c;
                }
                float pad = Exp(-Sq((lx - 1.4f) / 1.25f) - Sq((ly + 50.4f) / 0.85f));
                return FurTone(D, info, -0.2f - pad * 0.16f, Mathf.PI / 2f);
            }, 2.2f);
            // the cat cheek's ruff
            Line(Body, Pts(HX + 4.2f, HY + 0.8f, HX + 4.2f + 1.6f, HY + 1.2f), 1.8f, () => D.Fur.At(0.4f));
            Line(Body, Pts(HX + 4.2f, HY + 1.6f, HX + 4.2f + 1.2f, HY + 2.2f), 1.8f, () => D.Fur.At(0.4f));
            Ears(D, P);
            FacePlayer(D, P);
            Fringe(D, P);
        }

        static void Ears(Design D, Pose P)
        {
            float ea = P.Tell == Tell.Ear ? P.EarK : 0f;   // round 24: the cat ear PINS BACK - swung out flat to the side, its pink turned away
            for (int s = -1; s <= 1; s += 2)
            {
                float e = s > 0 ? ea : 0f; var tip = V(s * Lerp(4.8f, 8.9f, e), Lerp(-62.4f, -57.6f, e));
                var E = new[] { V(s * 1.6f, Lerp(-56.3f, -56.9f, e)), V(s * Lerp(5.7f, 5.2f, e), Lerp(-54.9f, -55.0f, e)), tip };
                var I = new[] { V(s * Lerp(2.6f, 3.0f, e), -56.4f), V(s * Lerp(4.9f, 4.8f, e), -55.7f), V(s * Lerp(4.5f, 7.0f, e), Lerp(-60.4f, -57.0f, e)) };
                Part(PolyBox(E), (x, y) => Pillow(PolySd(E, x, y), 1.4f, 1.6f), info =>
                {
                    float di = PolySd(I, info.Lx, info.Ly);
                    if (di < 0f && e < 0.5f)
                    {
                        var c = Pink.At(0.2f + info.Val * 0.4f + (info.Ly > -57.4f ? 0.3f : 0f));
                        return Hash(Fl(info.Lx * 4f), Fl(info.Ly * 4f), 3) > 0.8f - D.Tuft * 0.1f ? Mix(c, D.Fur.At(0.3f), 0.5f) : c;
                    }
                    return FurTone(D, info, 0.04f, 0f);
                }, 1.4f);
                if (e > 0.5f) Glint(Front, tip.x - 0.6f, tip.y - 0.3f, 1f, 5);
            }
        }

        static readonly Vector2[] FringeBob = Pts(-4.9f, -57.4f, -3.4f, -58.9f, -1.2f, -59.45f, 1.2f, -59.45f, 3.4f, -58.9f, 4.9f, -57.4f, 5.0f, -56.3f, -5.0f, -56.3f);
        static void Fringe(Design D, Pose P)
        {
            // the fringe across the brow, a lock past the human cheek
            var fr = FringeBob;
            Part(PolyBox(fr), (x, y) => Up(Pillow(PolySd(fr, x, y), 1f, 1.2f), 3.6f), info =>
            {
                float ang = Mathf.Atan2(info.Lx, -(info.Ly + 49f)), str = Mathf.Sin(ang * 46f + Vn(ang * 8f, 0f, 4) * 3f);
                var c = FurTone(D, info, -0.02f + str * 0.08f, Mathf.PI / 2f);
                float sh = Exp(-Sq((info.Ly + 58.3f + 0.03f * info.Lx * info.Lx) / 0.45f)) * (info.Lx < 1f ? 1f : 0.4f);
                if (sh > 0.1f) c = Mix(c, D.Sheen, sh * 0.45f);
                return c;
            }, 1.2f);
            Stroke(Body, Pts(-5.0f, -57f, -5.5f, -52f, -5.3f, -47.8f), u => 1.6f * (1f - u * 0.4f), (u, sx, sy) => D.Fur.At(sx < -0.2f ? 0.45f : 0.75f));
        }

        static readonly Color Lash = Rgb(22, 12, 16), EyeWhite = Rgb(244, 238, 230), Slit = Rgb(14, 8, 6), Pupil = Rgb(26, 12, 8);
        static readonly Color CatI0 = Rgb(214, 150, 36), CatI1 = Rgb(250, 200, 70), CatI2 = Rgb(255, 234, 140);
        static readonly Color HumI0 = Rgb(150, 84, 22), HumI1 = Rgb(214, 140, 40), HumI2 = Rgb(244, 178, 70), Whisker = Rgb(214, 210, 226);
        /// <summary>The face in the player's language: the eyes carry it (wide-set, low, the lash block across the top, the
        /// iris dark under it and light below, a glint inside); the human eye on her right, the cat's on her left, gold, slit.</summary>
        static void FacePlayer(Design D, Pose P)
        {
            var B = Body; const float EY = -52.9f;
            void Eye(float cx, bool cat)
            {
                float s = cat ? 1f : -1f; const float hw = 1.75f, top = EY - 1.15f, bot = EY + 0.95f, tilt = -0.22f;
                float Tl(float x) => top + (x - cx) * s * tilt + 0.25f * Sq((x - cx) / hw);
                float Bl(float x) => bot + (x - cx) * s * tilt - 0.55f * Sq((x - cx) / hw);
                Between(B, cx - hw, cx + hw, Tl, Bl, (x, y, t) =>
                {
                    float u = (x - cx) / hw;
                    if (t < 0.3f) return Lash;
                    if (!cat && Mathf.Abs(u) > 0.8f) return EyeWhite;
                    if (cat && Mathf.Abs(x - cx - 0.1f) < 0.17f && t < 0.95f) return Slit;
                    if (!cat && Mathf.Abs(u) < 0.22f && t < 0.62f) return Pupil;
                    return t < 0.55f ? (cat ? CatI0 : HumI0) : t < 0.8f ? (cat ? CatI1 : HumI1) : (cat ? CatI2 : HumI2);
                });
                Pl(B, Pts(cx + s * hw - s * 0.1f, Tl(cx + s * hw) + 0.1f, cx + s * (hw + 0.55f), Tl(cx + s * hw) - 0.35f), Lash);   // the flick at the outer corner
                Pl(B, Pts(cx - s * hw * 0.55f, EY - 0.45f, cx - s * hw * 0.55f, EY - 0.2f), White);   // the glint, on the inner side
            }
            Eye(-2.75f, false);
            Eye(2.85f, true);
            Pl(B, Pts(-4.5f, -54.75f, -3.4f, -55.15f, -2.2f, -55.1f, -1.5f, -54.85f), D.Fur.At(0.85f));   // the brow, under the band's edge
            Pl(B, Pts(-4.2f, -54.9f, -3.1f, -55.25f, -2.1f, -55.2f), D.Fur.At(0.85f));
            // whiskers: the cat's one feature below the eyes, from the cheek outward
            float[,] wh = { { -51.1f, -0.55f }, { -50.55f, 0f }, { -50.0f, 0.5f } };
            for (int i = 0; i < 3; i++) { float y0 = wh[i, 0], sl = wh[i, 1]; Pl(B, Pts(2.3f, y0, 4.0f, y0 + sl * 0.5f, 6.2f, y0 + sl * 1.2f - 0.15f), u => Mix(Whisker, D.Fur[1], u * 0.6f), u => 0.75f - u * 0.4f); }
            NoseMouth(D, P);
        }

        static readonly Color NoseHi = Rgb(238, 160, 178), NoseLo = Rgb(196, 104, 130), Philtrum = Rgb(120, 54, 70);
        static readonly Color LipU0 = Rgb(160, 76, 86), LipU1 = Rgb(132, 58, 70), LipHi = Rgb(226, 150, 148), LipMid = Rgb(194, 112, 116), LipLo = Rgb(160, 80, 92);
        static readonly Color LipLine = Rgb(92, 36, 48), CatLip = Rgb(10, 8, 14), FangLo = Rgb(226, 218, 206);
        /// <summary>Round 4 (the user's mix): the feline nose; the mouth centred on the split - its human half in lips, its cat
        /// half a lip line on the fur; one fang on the cat half (0.7 long); the smirk lifts her human corner (round 24).</summary>
        static void NoseMouth(Design D, Pose P)
        {
            var B = Body; const float mx = 0.05f;
            Between(B, -0.62f, 0.86f, x => -51.7f, x => -51.7f + 0.8f * (1f - Mathf.Abs(x - 0.12f) / 0.74f), (x, y, t) => t < 0.35f ? NoseHi : NoseLo);
            Pl(B, Pts(0.12f, -50.9f, mx, -50.25f), Philtrum);   // the philtrum, down to the mouth's centre
            float sk = P.Tell == Tell.Smirk ? P.SmirkK : 0f;
            float Lift(float x) => sk * 0.75f * Sm((mx - 0.35f - x) / 0.95f);
            float UpT(float x) { float ax = Mathf.Abs(x - mx); return -50.18f + 0.12f * Exp(-Sq(ax / 0.16f)) - 0.06f * Exp(-Sq((ax - 0.36f) / 0.18f)) + Mathf.Max(0f, ax - 0.85f) * 0.55f - Lift(x); }
            float LoB(float x) => -49.85f + 0.48f * Mathf.Sqrt(Mathf.Max(0f, 1f - Sq((x - mx) / 1.12f))) - Lift(x) * 0.8f;
            Between(B, mx - 1.3f, mx, UpT, x => -49.85f - Lift(x), (x, y, t) => t < 0.5f ? LipU0 : LipU1);          // the human upper lip, half the bow
            Between(B, mx - 1.12f, mx, x => -49.85f - Lift(x), LoB, (x, y, t) => x < mx - 0.45f && x > mx - 0.85f && t < 0.45f ? LipHi : t < 0.55f ? LipMid : LipLo);   // the human lower lip
            Pl(B, Pts(mx - 1.35f, -49.8f - Lift(mx - 1.35f), mx - 0.5f, -49.86f - Lift(mx - 0.5f), mx, -49.85f), LipLine);
            if (sk > 0.5f)
            {   // the long fang under the lifted corner, a crease in her cheek, the glint on its tip
                float fx = mx - 0.85f, top = -49.85f - Lift(fx) + 0.1f, len = 1.35f * sk;
                Between(B, fx - 0.26f, fx + 0.26f, x => top, x => top + len - Mathf.Abs(x - fx) * 2.6f, (x, y, t) => t > 0.65f ? FangLo : White);
                Pl(B, Pts(mx - 1.55f, -50.75f, mx - 1.75f, -50.2f), SkinR.At(0.7f), 0.7f);
                Glint(Front, fx - 0.55f, top + len + 0.15f, 1f, 3);
            }
            Pl(B, Pts(mx + 0.15f, -50.1f, mx + 0.6f, -50.05f, mx + 1.05f, -50.13f, mx + 1.3f, -50.35f), D.Fur.At(0.38f), 0.75f);   // the whisker pad's light
            Pl(B, Pts(mx, -49.85f, mx + 0.55f, -49.8f, mx + 1.0f, -49.88f, mx + 1.35f, -50.12f), CatLip);   // the cat half: a lip line on the fur
            Pl(B, Pts(mx + 0.2f, -49.5f, mx + 0.85f, -49.55f), D.Fur.At(0.42f), 0.8f);                       // the cat's lower lip
            { const float fx = mx + 0.6f, w = 0.24f, FANG = 0.7f; Between(B, fx - w, fx + w, x => -49.8f, x => -49.8f + FANG - Mathf.Abs(x - fx) * 2.2f, (x, y, t) => t > 0.65f ? FangLo : White); }
        }
    }
}
