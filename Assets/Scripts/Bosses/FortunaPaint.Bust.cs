using UnityEngine;

namespace Convergence.Bosses
{
    public static partial class FortunaPainter
    {
        // ------------------------------------------------------------------ the bust (round 33: one bust, part of her body, size B
        // for all three outfits). The torso itself takes the shape: a slope from under the collarbone to a rounded fullness, the
        // lower curve tucking back to a crease; the outfits lie on that surface and add none.

        const float BZ = 0.65f;
        static float BustP => 0.9f + 1.4f * BZ;                 // how far it stands off the chest wall in profile
        const float BustYT = -44.1f;                            // where the slope begins, under the collarbone
        static float BustYN => -38.25f - 0.6f * BZ;             // the fullest point
        static float BustYF => BustYN + 1.9f + 0.9f * BZ;       // the crease under it
        static float BustCx => 2.35f + 0.35f * BZ;              // face on: each one's centre
        static float BustRx => 2.05f + 0.75f * BZ;              // face on: its half-width
        static float BustHF => 1.5f + 1.3f * BZ;                // face on: its height over the chest
        static float BustWid => 0.3f * BZ;                      // face on: how far it passes the ribcage's outline

        /// <summary>The vertical shape, 0..1: a near-straight slope above, rounded at the fullest point, a round lower curve.</summary>
        static float BustQ(float y, float yT, float yN, float yF)
        {
            if (y <= yT || y >= yF) return 0f;
            float lo = yF - yN;
            if (y >= yN) { float s = (y - yN) / lo; return Mathf.Sqrt(Mathf.Max(0f, 1f - s * s)); }
            float t = (y - yT) / (yN - yT), cap = Mathf.Sqrt(Mathf.Max(0f, 1f - Sq((yN - y) / (lo * 1.75f))));
            return Mathf.Min(1.06f * Mathf.Pow(t, 1.12f), cap);
        }

        /// <summary>Face on: the height added at (x, y), the higher of the two (a valley between); each side on its spring.</summary>
        static float BustFrontH(float x, float y, Pose P)
        {
            float h = 0f;
            for (int s = -1; s <= 1; s += 2)
            {
                var j = P.JigOf(s); float cx = s * BustCx + j.x, yN = BustYN + j.y, sq = 1f + j.z;
                float u = (x - cx) / BustRx; if (Mathf.Abs(u) >= 1f) continue;
                float w = Mathf.Sqrt(1f - u * u), yT = yN - (yN - BustYT) * Mathf.Pow(w, 0.5f), yF = yN + (BustYF - BustYN) * sq * Mathf.Pow(w, 0.55f);
                h = Mathf.Max(h, BustHF * BustQ(y, yT, yN, yF) * Mathf.Pow(w, 0.45f));
            }
            return h;
        }

        /// <summary>Face on: the shadow in the crease under each, where the lower curve lies over the ribs.</summary>
        static float BustFrontCrease(float x, float y, Pose P)
        {
            float k = 0f;
            for (int s = -1; s <= 1; s += 2)
            {
                var j = P.JigOf(s); float cx = s * BustCx + j.x, yN = BustYN + j.y, sq = 1f + j.z;
                float u = (x - cx) / BustRx; if (Mathf.Abs(u) >= 1.02f) continue;
                float w = Mathf.Sqrt(Mathf.Max(0f, 1f - u * u)), yF = yN + (BustYF - BustYN) * sq * Mathf.Pow(w, 0.55f), s2 = (y - yN) / Mathf.Max(0.3f, yF - yN);
                k = Mathf.Max(k, 0.32f * Exp(-Sq((y - yF + 0.15f) / 0.32f)) * Mathf.Pow(w, 0.6f) + (s2 > 0f && s2 < 1f ? 0.18f * s2 * s2 * Mathf.Pow(w, 0.5f) : 0f));
            }
            return k;
        }

        /// <summary>Face on: the outline widened where the outer curve passes the ribcage.</summary>
        static float BustWiden(float y) => BustWid * BustQ(y, BustYT, BustYN, BustYF);

        /// <summary>Face on: the chest's height with the bust, for the pieces that lie on it (-1 outside).</summary>
        static float ChestFrontH(float x, float y, Pose P)
        {
            float hw = Prof(y) + BustWiden(y), r = x / hw; if (Mathf.Abs(r) >= 1f) return -1f;
            return 3.2f * Mathf.Sqrt(1f - r * r) + 0.4f + BustFrontH(x, y, P);
        }

        /// <summary>The Court face on: each linen cup over the bust's lower part, the gold rim round it; the underband to the side.</summary>
        static void TopCupsBZ(Design D, Pose P)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                var j = P.JigOf(s); float cxs = s * BustCx + j.x, yN = BustYN + j.y, sq = 1f + j.z; int ss = s;
                float Edge(float x, float y)   // >0 inside the cup, its distance to the rim
                {
                    float u = (x - cxs) / (BustRx * 0.97f); if (Mathf.Abs(u) >= 1f || x * ss < 0.25f) return -1f;
                    float w = Mathf.Sqrt(1f - u * u), yt = yN - (yN - BustYT) * 0.4f * Mathf.Pow(w, 0.8f), yf = yN + (BustYF - BustYN) * sq * Mathf.Pow(w, 0.55f) + 0.05f;
                    return Mathf.Min(y - yt, Mathf.Min(yf - y, (1f - Mathf.Abs(u)) * BustRx));
                }
                Part(cxs - BustRx - 0.5f, BustYT, cxs + BustRx + 0.5f, BustYF + 1.5f, (x, y) => { float e = Edge(x, y); return e <= 0f ? -1f : ChestFrontH(x, y, P) + 0.35f + Mathf.Min(e, 0.3f); }, info =>
                {
                    if (Edge(info.Lx, info.Ly) < 0.42f) return GoldTone(D, info, info.Ly > yN ? 0.12f : 0f);
                    var c = LinenTone(D, info);
                    if (D.Pleats > 0f && Mathf.Abs(Mathf.Sin(((info.Lx - cxs) * 0.6f + info.Ly - yN) * 5f)) < 0.15f) c = Mix(c, D.Linen.At(0.6f), 0.25f);
                    return c;
                }, 1.8f);
                Line(Body, Pts(s * (BustCx + BustRx * 0.3f), yN - (yN - BustYT) * 0.36f, s * 2.5f * Sh + s * 0.4f, -44.6f), 2f, (u, sx, sy) => Mathf.Abs(sx) > 0.6f ? D.Gold[2] : D.Linen[1]);   // the strap to the collar
                float yc = BustYN + (BustYF - BustYN) * 0.78f, x0 = BustCx + BustRx * 0.82f, x1 = Prof(yc) + BustWiden(yc) + 0.15f;   // the underband, round to the side
                Part(Mathf.Min(s * x0, s * x1) - 0.2f, yc - 0.6f, Mathf.Max(s * x0, s * x1) + 0.2f, yc + 0.6f,
                    (x, y) => (x * ss < x0 - 0.1f || x * ss > x1 || Mathf.Abs(y - yc) > 0.48f) ? -1f : ChestFrontH(x, y, P) + 0.5f,
                    info => Mathf.Abs(info.Ly - yc) > 0.3f ? GoldTone(D, info, 0.1f) : LinenTone(D, info, 0.1f), 2f);
            }
            FillEll(Body, 0f, BustYN + 0.4f, 0.65f, 0.75f, (u, v) => u + v < -0.4f ? Lapis[0] : u + v > 0.6f ? Lapis[2] : Lapis[1]);
            Dot(Body, -0.2f, BustYN + 0.1f, White, 0.9f);
        }
    }
}
