using UnityEngine;
using WP = Convergence.Bosses.WreathePainter;

namespace Convergence.Bosses
{
    public static partial class FortunaPainter
    {
        // ------------------------------------------------------------------ the metal outfits' shared trim (mail.js)

        static Color TrimTone(Design D, Info info, float k = 0f) => D.GoldTrim ? GoldTone(D, info, 0.08f + k) : D.Plate.At(Cl(info.Val * 0.4f + 0.5f + k, 0f, 1f));
        static readonly Color LeatherTint = Rgb(230, 236, 255);
        static Color LeatherTone(Design D, Info info, float k = 0f) => Tone(D.CorsetL, info, 0.06f + k, 1.0f, 22f, LeatherTint);

        // ------------------------------------------------------------------ chain mail (mail.js): close rings, or open ones
        // (D.Loose 1) whose gaps show what lies under, or nothing

        struct Ring { public float Dx, Dy, Rx, Ry, T; }
        static readonly Ring Loose1 = new() { Dx = 4f, Dy = 3f, Rx = 2.1f, Ry = 1.75f, T = 0.55f };
        /// <summary>The nearest ring's band distance (&lt;= 1 on the ring) and the pixel's offset from its centre.</summary>
        static Vector3 RingAt(int X, int Y, Ring L)
        {
            int row0 = Round(Y / L.Dy); float bb = float.MaxValue, bu = 0f, bv = 0f; bool any = false;
            for (int r = row0 - 1; r <= row0 + 1; r++)
            {
                float off = (r & 1) * L.Dx / 2f; int c0 = Round((X - off) / L.Dx);
                for (int c = c0 - 1; c <= c0 + 1; c++)
                {
                    float cx = c * L.Dx + off, cy = r * L.Dy, u = (X + 0.5f - cx) / L.Rx, v = (Y + 0.5f - cy) / L.Ry, d = Hyp(u, v), band = Mathf.Abs(d - (1f - L.T / 2f)) / (L.T / 2f);
                    if (!any || band < bb) { any = true; bb = band; bu = u; bv = v; }
                }
            }
            return new Vector3(bb, bu, bv);
        }
        static Color MailTone(Design D, Info info, float k, WP.Ramp ring, bool dense = false)
        {
            int X = info.X, Y = info.Y; float lz = dense ? 0f : D.Loose;
            bool hole, torn = false; float sh;
            if (lz == 0f)
            {
                int row = Fl(Y / 3f), r = ((Y % 3) + 3) % 3, c = (((X + (row & 1) * 2) % 4) + 4) % 4;
                hole = r == 1 && (c == 1 || c == 2);
                if (!hole && r != 1 && (c == 0 || c == 3)) return ring.At(Cl(info.Val * 0.6f + 0.3f + k, 0f, 0.96f));
                sh = r == 0 ? -0.16f : r == 2 ? 0.16f : c == 0 ? -0.06f : 0.1f;
            }
            else { var q = RingAt(X, Y, Loose1); hole = q.x > 1f; sh = q.z * 0.2f - q.y * 0.06f; }
            if (Tat > 0f) torn = Vn(info.Lx * 0.5f + 4f, info.Ly * 0.5f, 61) > 1f - Tat * 0.3f;
            if (hole || torn)
            {
                int i = Y * W + X; bool under = Body.A[i] > 0.5f; var uc = Body.C[i];
                if (lz == 0f && !torn) return under ? Mix(uc, ring.At(0.97f), 0.72f) : ring.At(0.97f);
                if (!under) { Hole[i] = true; return Skip; }
                return Mix(uc, ring.At(0.97f), torn ? 0.25f : 0.18f);
            }
            var col = ring.At(Cl(info.Val * 0.6f + 0.08f + k + sh, 0f, 1f));
            float g = Spec(info.N, 12f) * (sh < 0f ? 0.9f : 0.35f); if (g > 0.05f) col = Mix(col, White, Mathf.Min(0.85f, g));
            return col;
        }

        // ------------------------------------------------------------------ the Mail (mail.js): the slit skirt, the buckled corset,
        // the cuirass cut from below, the gorget; ref 1's boots

        static readonly WP.Ramp StockR = new("7a7890", "4a4858", "2e2c3a", "1c1b26", "0e0d14");
        static readonly WP.Ramp SteelR = new("ffffff", "dfe3ea", "abb1bd", "737a88", "434852", "1c1e24");
        static readonly Color StrapTint = Rgb(255, 236, 226), StockTint = Rgb(190, 196, 240);
        static Color StrapTone(Design D, Info info, float k = 0f) => Tone(D.Strap, info, 0.04f + k, 0.45f, 12f, StrapTint);
        static WP.Ramp BuckleR(Design D) => D.BuckleGold ? D.Gold : SteelR;
        static readonly Pose _still = new();   // the plate holds still: the bust's shape without its spring

        /// <summary>The skirt: from under the corset to the floor, slit up one leg to the hip (D.Slit -1 her right, 1 her left).</summary>
        static void Skirt(Design D, Pose P)
        {
            float s = D.Slit, tat = P.Tear > 0f ? P.Tear : P.Tatter; const float top = -26.4f;
            float Hem(float x) => -0.8f + 0.25f * Mathf.Sin(x * 0.9f) - (tat > 0f ? tat * (6f + 6f * Hash(Fl(x * 1.4f), 3, 41)) : 0f);
            float Xr(float y) => Lerp(7.3f, 8.8f, Mathf.Pow(Cl01((y - top) / 26f), 1.6f));
            float Xl(float y) => y < -22f ? Lerp(-7.2f, -1.4f, Sm((y + 26.4f) / 4.4f)) : Lerp(-1.4f, -0.5f, (y + 22f) / 22f);
            int covered = s < 0f ? 1 : 0;
            if (D.Loose > 0f) { var pb = P.Copy(); pb.Bikini = true; Waist(D, pb); }
            if (IsOff(P, "mail")) return;   // round 19: the chainmail breaks off whole
            Part(-9f, top - 0.5f, 9f, 0.5f, (x, y) =>
            {
                float xx = s < 0f ? x : -x;
                if (y < top || y > Hem(x)) return -1f;
                float e = Mathf.Min(xx - Xl(y), Xr(y) - xx); if (e < 0f) return e;
                float u = Cl01((y + 22f) / 20f);
                return 1.4f + Mathf.Cos(x / 8f * 1.4f) * 0.9f + 0.75f * Mathf.Sin(x * 1.1f + y * 0.05f) * (0.3f + u) + 0.8f * Exp(-Sq((x - LegAt(covered, P, y)) / 1.9f)) * (y < -4f ? 1f : 0.4f) + Mathf.Min(e, 0.5f) * 0.9f;
            }, info =>
            {
                float lx = info.Lx, ly = info.Ly, xx = s < 0f ? lx : -lx;
                if (ly > Hem(lx) - 1.1f && D.MailHemGold && tat <= 0f) return MailTone(D, info, -0.05f, D.Gold, true);
                float edge = Mathf.Min(xx - Xl(ly), Hem(lx) - ly);
                return MailTone(D, info, edge < 0.5f ? 0.12f : 0f, D.Mail, edge < 0.55f || ly < top + 0.9f);
            }, 1.8f);
        }

        /// <summary>The corset's height: steel panels round the waist.</summary>
        static float CorsetH(float x, float y)
        {
            float hw = Prof(y) + 0.35f, e = hw - Mathf.Abs(x); if (e < 0f) return e;
            float r = x / hw; return 3.5f * Mathf.Sqrt(Mathf.Max(0f, 1f - r * r)) + 0.9f + Mathf.Min(e, 0.4f) + 0.2f * Mathf.Abs(Mathf.Sin(x * 1.45f));
        }
        /// <summary>The Mail's corset: steel panels, rivets at each strap's root, three buckled straps across the front.</summary>
        static void Corset(Design D, Pose P)
        {
            float YT(float x) => -33.5f + 0.22f * Sq(x / 4f);
            float YB(float x) => -25.4f + 1.0f * Mathf.Max(0f, 1f - Mathf.Abs(x) / 3.4f);
            Part(-9f, -34.5f, 9f, -24f, (x, y) => (y < YT(x) || y > YB(x)) ? -1f : CorsetH(x, y), info =>
            {
                float lx = info.Lx, ly = info.Ly; bool seam = Mathf.Abs(Mathf.Sin(lx * 1.45f + Mathf.PI / 2f)) < 0.13f;
                if (ly < YT(lx) + 0.45f || ly > YB(lx) - 0.45f) return (seam && Mathf.Abs(Mathf.Cos(lx * 1.45f)) > 0.9f) ? D.Plate.At(0.1f) : TrimTone(D, info);
                if (seam) return D.Plate.At(Cl01(info.Val * 0.4f + 0.55f));
                return PlateTone(D, info, -0.02f);
            }, 2.2f);
            var bc = BuckleR(D);
            foreach (float ys in new[] { -31.9f, -29.9f, -27.9f })
            {
                const float x0 = -3.2f, x1 = 2.9f, bx = 1.0f; float yy = ys;
                Part(x0 - 0.5f, ys - 0.8f, x1 + 0.5f, ys + 0.8f, (x, y) => (x < x0 || x > x1 || Mathf.Abs(y - yy) > 0.45f) ? -1f : CorsetH(x, y) + 0.45f + (x > x1 - 0.6f ? -0.15f : 0f), info => StrapTone(D, info), 2f);
                Dot(Body, x0 + 0.3f, ys, D.Plate[1]);   // the rivet at the strap's root
                // the buckle: a frame, its tongue across the strap
                for (float x = bx - 0.6f; x <= bx + 0.6f + 1e-4f; x += 0.25f) { Dot(Front, x, ys - 0.62f, bc[x < bx ? 1 : 2]); Dot(Front, x, ys + 0.62f, bc[3]); }
                for (float y = ys - 0.62f; y <= ys + 0.62f + 1e-4f; y += 0.25f) { Dot(Front, bx - 0.62f, y, bc[1]); Dot(Front, bx + 0.62f, y, bc[3]); }
                for (float x = bx - 0.5f; x <= bx + 0.3f + 1e-4f; x += 0.25f) Dot(Front, x, ys, bc[2]);
            }
        }

        /// <summary>The cuirass: one moulded plate lying on the bust's own shape, cut from below (D.Under) so its underside is bare;
        /// a gorget at the neck.</summary>
        static void Cuirass(Design D, Pose P)
        {
            float by = BustYN, cx = BustCx, rx = BustRx, ry = BustYF - BustYN, g = D.Under;
            float YTop(float x) => -45.0f + Mathf.Max(0f, Mathf.Abs(x) - 2.4f) * 0.5f;
            float YBot(float x)
            {
                float ax = Mathf.Abs(x), u = (ax - cx) / rx;
                return ax <= cx + rx ? by + ry * g - ry * 0.55f * (1f - Mathf.Sqrt(Mathf.Max(0f, 1f - u * u))) : by + ry * (g - 0.55f) - (ax - cx - rx) * 0.4f;
            }
            Part(-8f, -46f, 8f, -35f, (x, y) =>
            {
                if (y < YTop(x) || y > YBot(x)) return -1f;
                float hw = Prof(y) + 0.3f + BustWiden(y), e = hw - Mathf.Abs(x); if (e < 0f) return e;
                float r = x / hw, h = 3.2f * Mathf.Sqrt(Mathf.Max(0f, 1f - r * r)) + 0.8f + Mathf.Min(e, 0.35f);
                h += BustFrontH(x, y, _still) + 0.15f;   // round 33: the plate lies on the bust's own shape
                if (y > -41.5f) h += 0.3f * Exp(-Sq(x / 0.4f));   // the ridge down the centre
                return h;
            }, info =>
            {
                float lx = info.Lx, ly = info.Ly, hw = Prof(ly) + 0.3f;
                if (ly < YTop(lx) + 0.45f || ly > YBot(lx) - 0.45f || hw - Mathf.Abs(lx) < 0.4f) return TrimTone(D, info);
                return PlateTone(D, info, -0.04f);
            }, 2.2f);
            // the gorget: two lames round the neck, the top one flared
            if (!IsOff(P, "gorget")) Part(-3f, -47.8f, 3f, -44.4f, (x, y) =>
            {
                if (y < -47.6f || y > -44.6f) return -1f;
                float hw = Lerp(2.75f, 2.25f, Cl01((y + 47.6f) / 1.4f)), e = hw - Mathf.Abs(x); if (e < 0f) return e;
                return 2f * Mathf.Sqrt(Mathf.Max(0f, 1f - Sq(x / hw))) + 0.6f + (Mathf.Abs(y + 46.1f) < 0.15f ? -0.3f : 0f);
            }, info => Mathf.Abs(info.Ly + 46.1f) < 0.2f ? D.Plate.At(0.95f) : info.Ly < -47.2f ? TrimTone(D, info) : PlateTone(D, info), 2f);
        }

        // ref 1's boots (the Mail) and ref 3's thigh plate (the Drape)
        const float StockY = -21.6f, StockYR = -20.6f;
        static Color MailLegShade(Design D, Pose P, int i, Info info)
        {
            float ly = info.Ly; var k = P.Knee[i]; bool lo = IsOff(P, i == 1 ? "legL" : "legR");
            if (!lo && ly > k.y - 1.2f) return PlateTone(D, info, 0.04f);
            if (!lo && D.ThighPlate) { float t = D.Accurate ? StockYR : StockY - 0.4f; if (ly > t) return ly < t + 0.6f ? D.Plate.At(Cl01(info.Val * 0.4f + 0.45f)) : PlateTone(D, info, 0.02f); }
            if (ly > StockY && !D.NoStock) return ly < StockY + 0.6f ? Tone(StockR, info, -0.12f, 0.3f, 10f) : Tone(StockR, info, 0.02f, 0.5f, 10f, StockTint);
            return SkinTone(D, info, 0.04f);
        }
        static void MailBoot(Design D, Pose P, int i)
        {
            Vector2 k = P.Knee[i], f = P.Foot[i]; float o = i == 1 ? 1f : -1f; bool lo = IsOff(P, i == 1 ? "legL" : "legR");
            // the greave, flared at the top
            var g = new[] { V3(k.x, k.y + 0.6f, 2.05f), V3(Lerp(k.x, f.x, 0.45f), Lerp(k.y, f.y, 0.45f), 1.6f), V3(f.x, f.y - 1.4f, 1.35f) };
            if (!lo) Tube(Body, g, (info, q) =>
            {
                var c = PlateTone(D, info, 0.04f);
                if (Mathf.Abs(q.V) > 0.82f) c = TrimTone(D, info, 0.1f);
                if (info.Ly > k.y + 3.5f && Mathf.Abs(((info.Ly - k.y) % 3.4f) - 0.1f) < 0.16f) c = D.Plate.At(0.95f);
                return c;
            });
            // the knee cop: a broad shell, a wing to the outside
            float kx = k.x, ky = k.y;
            var cop = Pts(kx, ky - 3.2f, kx + 2.1f, ky - 0.9f, kx + 1.3f, ky + 2.2f, kx, ky + 1.6f, kx - 1.3f, ky + 2.2f, kx - 2.1f, ky - 0.9f);
            var wing = Pts(kx + o * 1.5f, ky - 1.6f, kx + o * 3.3f, ky - 0.4f, kx + o * 1.7f, ky + 1.5f);
            if (!lo) Part(PolyBox(wing), (x, y) => Pillow(PolySd(wing, x, y), 0.9f, 1.1f), info => PlateTone(D, info, 0.06f), 1.6f);
            if (!lo) Part(PolyBox(cop), (x, y) => Up(Pillow(PolySd(cop, x, y), 1.6f, 1.8f), Mathf.Abs(x - kx) < 0.25f ? 0.25f : 0f), info => PolySd(cop, info.Lx, info.Ly) > -0.35f ? TrimTone(D, info) : PlateTone(D, info, -0.04f), 1.6f);
            // the strap round the stocking top
            if (!D.ThighPlate)
            {
                float bx = LegAt(i, P, StockY + 0.5f), bw = LegW(i, P, StockY + 0.5f) + 0.2f;
                Line(Body, Pts(bx - bw, StockY + 0.5f, bx + bw, StockY + 0.5f), 2.2f, (u, sx, sy) => D.Strap.At(sy < -0.3f ? 0.25f : sy > 0.4f ? 0.75f : 0.5f));
                var bc = BuckleR(D);
                FillEll(Body, bx + o * 0.7f, StockY + 0.5f, 0.5f, 0.42f, (u, v) => bc[u + v < 0f ? 1 : 3]);
            }
            // the sabaton: broad, pointed, two lames
            float fy = f.y + 1f; var fp = Pts(f.x - 1.6f, -2.1f + fy, f.x + 1.6f, -2.1f + fy, f.x + 1.35f, fy, f.x, 0.7f + fy, f.x - 1.35f, fy);
            Part(PolyBox(fp), (x, y) => Pillow(PolySd(fp, x, y), 1f, 1.3f), info => Mathf.Abs(info.Ly + 1.3f - fy) < 0.13f || Mathf.Abs(info.Ly + 0.5f - fy) < 0.13f ? D.Plate.At(0.92f) : PlateTone(D, info, 0.06f), 1.6f);
            if (D.ThighPlate) Line(Body, Pts(f.x - 1.3f, -0.9f + fy, f.x + 1.3f, -0.9f + fy), 0.7f, () => D.Plate.At(0.85f));   // the shoe's strap across the instep
        }

        // ------------------------------------------------------------------ the Drape (drape.js, ref 3): sheer white cloth over
        // her skin, an underbust corset, a broad front panel, the high collar and the bar, ref 3's pauldrons and thigh plate

        static float HolesK;   // round 19: the cloth torn open in holes as she is hurt (the mock's HOLES)
        static void BeginDrape(Pose P) { HolesK = P.Holes; }

        /// <summary>Round 22: the one hole that always opens over part of her right areola (the mock's HOLEAT, set by the top and
        /// read by the cloth painted after it; derived here so a layer painted alone gets it too). z = radius, w = strength.</summary>
        static Vector4 DrapeHoleAt(Design D, Pose P)
        {
            if (HolesK <= 0f || D.AreolaR <= 0f || _viewNoHole) return Vector4.zero;
            float B = D.Bust; var n = DrapeNip(D, P, -1);
            return new Vector4(n.x + 0.3f * B, n.y - 0.2f * B, 1.25f * B, Sm((HolesK - 0.25f) / 0.2f) * 0.8f);
        }
        static float DrapeCX(Pose P, int s) => s * BustCx + P.JigOf(s).x;
        static float DrapeBY(Pose P, int s) => BustYN + P.JigOf(s).y;
        static Vector2 DrapeNip(Design D, Pose P, int s) => V(DrapeCX(P, s) + s * 0.2f * D.Bust, DrapeBY(P, s) + 0.02f * D.Bust);

        static readonly Color FrayHi = Rgb(255, 252, 244);
        /// <summary>Sheer cloth (round 10): what lies under shows through, the cloth's light and shadow on it; over nothing the
        /// cloth is part clear. Torn, it opens in holes with frayed edges.</summary>
        static Color SheerTone(Design D, Info info, Color c, float op, Vector4 holeAt)
        {
            int i = info.Y * W + info.X;
            if (HolesK > 0f)
            {
                float n = Vn(info.Lx * 0.62f + 17f, info.Ly * 0.62f, 57) + (Hash(Fl(info.Lx * 3f), Fl(info.Ly * 3f), 58) - 0.5f) * 0.1f;
                if (holeAt.w > 0f) n += holeAt.w * Exp(-(Sq(info.Lx - holeAt.x) + Sq(info.Ly - holeAt.y)) / (holeAt.z * holeAt.z));
                if (n > 1f - HolesK * 0.42f) { if (Body.A[i] > 0.5f) return Body.C[i]; Hole[i] = true; return Skip; }
                if (n > 1f - HolesK * 0.53f) return Mix(D.Linen.At(Cl01(info.Val * 0.4f + 0.02f)), FrayHi, 0.3f);   // the frayed edge
                if (n > 1f - HolesK * 0.58f) { c = Mix(c, D.Linen.At(0.8f), 0.5f); op = Mathf.Min(1f, op + 0.3f); }   // and its shadow
            }
            if (op >= 1f) return c;
            float f = Cl(1.3f - info.Val * 0.62f, 0.5f, 1.2f);   // the cloth's light and shadow fall on what it covers
            if (Body.A[i] > 0.5f) { var u = Body.C[i]; return Mix(new Color(Cl01(u.r * f), Cl01(u.g * f), Cl01(u.b * f), 1f), c, op); }
            info.Alpha = op; return c;
        }
        static Color Mul(Color c, float f) => new(c.r * f, c.g * f, c.b * f, 1f);

        /// <summary>Ref 3's pauldron: four broad lames stepping down the upper arm, a rosette at the front.</summary>
        static void BigPauldron(Design D, Pose P, int s)
        {
            for (int k = 3; k >= 0; k--)
            {
                float cx = s * (7.4f * Sh + 0.5f + k * 0.5f), cy = -44.4f + k * 1.55f, rx = 3.4f - k * 0.22f; const float ry = 1.95f; int kk = k;
                Part(cx - rx - 0.3f, cy - ry - 0.3f, cx + rx + 0.3f, cy + ry * 0.7f + 0.3f, (x, y) =>
                {
                    float u = (x - cx) / rx, v = (y - cy) / ry, dd = Hyp(u, v); if (y > cy + ry * 0.62f) return -1f;
                    return dd > 1f ? -(dd - 1f) * 2f : 1.8f * Mathf.Sqrt(1f - dd * dd) + 5f - kk * 0.45f;
                }, info => { float v = (info.Ly - cy) / ry; return v > 0.42f ? D.Plate.At(0.97f) : v > 0.3f ? D.Plate.At(0.55f) : PlateTone(D, info, -0.02f); }, 1.8f);
            }
            Rosette(D.Plate, s * (7.4f * Sh - 1.3f), -44.0f);
        }
        static void Rosette(WP.Ramp r, float rx, float ry)
        {
            for (int k = 0; k < 7; k++) { float a = k / 7f * Mathf.PI * 2f; FillEll(Front, rx + Mathf.Cos(a) * 0.62f, ry + Mathf.Sin(a) * 0.58f, 0.45f, 0.42f, (u, v) => r.At(Cl01(0.3f + (u + v) * 0.3f))); }
            FillEll(Front, rx, ry, 0.42f, 0.4f, (u, v) => r.At(Cl01(0.1f + (u + v) * 0.35f)));
        }

        /// <summary>The top as drawn: the sheer cloth over the bust (on its spring), the areola under it, shading that rounds it.</summary>
        static void DrapeTopR(Design D, Pose P)
        {
            float B = D.Bust, by = BustYN, ry = BustYF - BustYN;
            float CXs(int s) => DrapeCX(P, s);
            float BYs(int s) => DrapeBY(P, s);
            float RYs(int s) => ry * (1f + P.JigOf(s).z);
            float RXs(int s) => BustRx * (1f - P.JigOf(s).z * 0.5f);
            var holeAt = DrapeHoleAt(D, P);
            float AreolaLit(float x, float y)
            {
                float k = 0f;
                for (int s = -1; s <= 1; s += 2) { var n = DrapeNip(D, P, s); float rr = Hyp(x - n.x, y - n.y) / (D.AreolaR * B * 2f); k = Mathf.Max(k, 1f - Sm((rr - 0.45f) / 0.55f)); }
                return k;
            }
            float AreolaK(float x, float y)
            {
                float k = 0f;
                for (int s = -1; s <= 1; s += 2) { var n = DrapeNip(D, P, s); float rr = Hyp((x - n.x) / (D.AreolaR * B), (y - n.y) / (D.AreolaR * B * 0.92f)); k = Mathf.Max(k, 1f - Sm((rr - 0.6f) / 0.5f)); }
                return k;
            }
            float BustField(float x, float y)
            {
                float yb = -37.0f;
                for (int s = -1; s <= 1; s += 2) { float u = (x - CXs(s)) / RXs(s); if (Mathf.Abs(u) < 1f) yb = Mathf.Max(yb, BYs(s) + RYs(s) * Mathf.Sqrt(1f - u * u) + 0.25f); }
                if (y < -46f || y > yb) return -1f;
                float hw = Prof(y) + 0.3f + BustWiden(y), e = hw - Mathf.Abs(x); if (e < 0f) return e;
                float r = x / hw, h = 3.2f * Mathf.Sqrt(Mathf.Max(0f, 1f - r * r)) + 0.6f + Mathf.Min(e, 0.35f);
                if (D.Nip > 0f) for (int s = -1; s <= 1; s += 2) { var n = DrapeNip(D, P, s); h += (D.Nip > 1f ? 0.8f : 0.5f) * Exp(-Sq((x - n.x) / 0.33f) - Sq((y - n.y) / 0.33f)); }
                h += BustFrontH(x, y, P);   // round 33: the cloth lies on the bust's own shape
                if (y > by - ry * 0.6f && y < by + ry * 0.75f) h -= 0.45f * Exp(-Sq(x / 0.5f));
                h += 0.25f * Mathf.Sin(x * 1.2f - y * 0.8f) * (y > -40.5f ? 1f : 0.3f);
                return h;
            }
            // round 16-17: D.Bshade 2, rounded - the underside in shadow, a crease where it meets the corset, the cleavage
            // darker low and fading up, the upper-outer curve catching the light
            const float bUnder = 0.6f, bCrease = 0.6f, bCleave = 0.45f, bHi = 0.35f;
            float BustShade(float x, float y)
            {
                float k = 0f;
                for (int s = -1; s <= 1; s += 2)
                {
                    float u = (x - CXs(s)) / RXs(s), v = (y - BYs(s)) / RYs(s), dd = u * u + v * v; if (dd >= 1.05f) continue;
                    k += bUnder * Sm((v + 0.1f) / 0.9f) * (1f - Sm((dd - 0.85f) / 0.2f) * 0.3f);
                    k += bCrease * Sm((dd - 0.72f) / 0.28f) * (v > 0.2f ? 1f : 0f);
                    k -= bHi * Exp(-Sq((u - s * 0.35f) / 0.45f) - Sq((v + 0.45f) / 0.35f));
                }
                k += bCleave * Exp(-Sq(x / 0.7f)) * Sm((y - (by - ry * 0.5f)) / (ry * 1.1f));
                return k;
            }
            // round 21: the areola at the front of the bust, darker and rosier; it darkens the shaded skin beneath the cloth
            var rose = Rgb(112, 50, 50); var nipHi = Rgb(255, 236, 220);
            for (int s = -1; s <= 1; s += 2)
            {
                var n = DrapeNip(D, P, s); float ar = D.AreolaR * B;
                for (int Y = PYi(n.y - ar) - 1; Y <= PYi(n.y + ar) + 1; Y++)
                    for (int X = PXi(n.x - ar) - 1; X <= PXi(n.x + ar) + 1; X++)
                    {
                        int i = Y * W + X; if (Body.A[i] < 0.5f) continue;
                        float rr = Hyp((LX(X) - n.x) / ar, (LY(Y) - n.y) / (ar * 0.92f)); if (rr > 1f) continue;
                        var c = Body.C[i]; float k = D.AreolaK * (1f - Sm((rr - 0.72f) / 0.28f));
                        var t = Mix(Mul(c, 0.34f), rose, D.AreolaRose);
                        if (rr < 0.34f) t = rr < 0.18f && LX(X) - n.x < 0f && LY(Y) - n.y < 0f ? Mix(c, nipHi, 0.25f) : Mul(t, 0.82f);   // the nipple, a glint on its lit side
                        var o = Mix(c, t, k); o.a = c.a; Body.C[i] = o;
                    }
            }
            Part(-8.6f, -46.5f, 8.6f, -33.5f, BustField, info =>
            {
                float bs = BustShade(info.Lx, info.Ly) * (1f - 0.65f * AreolaLit(info.Lx, info.Ly)), ak = AreolaK(info.Lx, info.Ly);
                float op = ak > 0f ? Lerp(D.Sheer, 0.18f, ak * D.AreolaCling) : D.Sheer;   // round 21: the cloth clings over the areola
                var c = SheerTone(D, info, LinenTone(D, info, bs), op, holeAt); if (Skipped(c)) return c;
                if (bs > 0f) c = Mul(c, 1f - Mathf.Min(0.42f, bs * 0.6f)); else if (bs < 0f) c = Mix(c, Rgb(255, 252, 246), Mathf.Min(0.6f, -bs * 1.6f));
                return c;
            }, 3.2f, noContact: D.Sheer < 1f);
        }
        /// <summary>The high collar (round 11): one piece of fabric up the neck to under the jaw, falling in bunched folds onto
        /// the chest; painted after the head. The bar over its hem, up at the collarbones.</summary>
        static void HighCollar(Design D, Pose P)
        {
            float YT(float x) => -47.0f - 0.6f * Sq(Mathf.Abs(x) / 2.1f);
            float Sw(float y) => y > -45.4f ? 0.4f * Mathf.Sin(y * 0.9f) * Sm((y + 45.4f) / 1.5f) : 0f;
            float Hw(float y) => y < -45.4f ? Lerp(2.15f, 2.85f, Sm((y + 47.6f) / 2.2f)) : Lerp(2.85f, 1.2f, Cl01((y + 45.4f) / 4.4f));
            float op = Mathf.Min(1f, D.Sheer + 0.15f); var holeAt = DrapeHoleAt(D, P);
            Part(-3.6f, -48.2f, 3.6f, -40.6f, (x, y) =>
            {
                if (y < YT(x) || y > -41f) return -1f;
                float xs = x + Sw(y), w = Hw(y), e = w - Mathf.Abs(xs); if (e < 0f) return e;
                return 2.4f * Mathf.Sqrt(Mathf.Max(0f, 1f - Sq(xs / w))) + 0.6f + 0.45f * Mathf.Sin(y * 3.2f + x * 0.8f) + 0.35f * Mathf.Sin(x * 2.3f - y * 1.2f) * Sm((y + 45.6f) / 1.2f) + Mathf.Min(e, 0.5f);
            }, info => SheerTone(D, info, LinenTone(D, info, -0.02f), op, holeAt), 2.7f, noContact: D.Sheer < 1f);
            if (D.Bar && !IsOff(P, "bar")) Part(-7f, -44.6f, 7f, -42.4f, (x, y) =>
            {   // round 14: up at the collarbones, off the bust
                float yc = -43.5f + 0.2f * (1f - Sq(x / 5.4f)); if (Mathf.Abs(y - yc) > 0.5f || Mathf.Abs(x) > 5.6f) return -1f;
                return 4.6f * Mathf.Sqrt(Mathf.Max(0f, 1f - Sq(x / 7f))) + 1.6f + 0.4f * Mathf.Sqrt(Mathf.Max(0f, 1f - Sq((y - yc) / 0.5f)));
            }, info => PlateTone(D, info, -0.02f), 2f);
        }
        /// <summary>Round 21: the sheer cloth runs on down her abdomen under the corset to the panel's point, one piece with the
        /// top; it shows (and tears) once the corset breaks off. Painted before the top, so the areola's hole is not yet open.</summary>
        static float CorsetYB(float x) => Lerp(-22.6f, -28.0f, Mathf.Pow(Cl01(Mathf.Abs(x) / 6.2f), 0.8f));
        static void DrapeBodice(Design D, Pose P)
        {
            Part(-9f, -40.5f, 9f, -22f, (x, y) =>
            {
                if (y < -40f || y > CorsetYB(x)) return -1f;
                float hw = Prof(y) + 0.3f, e = hw - Mathf.Abs(x); if (e < 0f) return e;
                float r = x / hw; return 3.2f * Mathf.Sqrt(Mathf.Max(0f, 1f - r * r)) + 0.7f + Mathf.Min(e, 0.35f) + 0.22f * Mathf.Sin(x * 1.6f + y * 0.5f) + 0.15f * Mathf.Sin(y * 2.1f - x * 0.7f);
            }, info => SheerTone(D, info, LinenTone(D, info, 0.02f), D.Sheer, Vector4.zero), 2.4f, noContact: D.Sheer < 1f);
        }
        /// <summary>The corset as drawn: under the bust, cut high over the hips, a deep point at the front, rosettes on the hip edge.</summary>
        static void CorsetR(Design D, Pose P)
        {
            float YT(float x) => -36.9f + 0.15f * Sq(x / 4f);
            Part(-9f, -37.6f, 9f, -22f, (x, y) => (y < YT(x) || y > CorsetYB(x)) ? -1f : CorsetH(x, y), info =>
            {
                float lx = info.Lx, ly = info.Ly; bool seam = Mathf.Abs(Mathf.Sin(lx * 1.3f + Mathf.PI / 2f)) < 0.1f;
                if (ly < YT(lx) + 0.35f || ly > CorsetYB(lx) - 0.35f) return D.CorsetL.At(0.9f);
                if (seam && Mathf.Abs(lx) > 1f) return Mix(LeatherTone(D, info), D.CorsetL[1], 0.35f);
                return LeatherTone(D, info);
            }, 2.4f);
            for (float y = D.HighCollar ? -35.2f : -36.2f; y < -24.6f; y += 1.2f)
            {
                Line(Front, Pts(-0.55f, y, 0.55f, y + 1.2f), 0.9f, () => D.Lace.At(0.75f));
                Line(Front, Pts(0.55f, y, -0.55f, y + 1.2f), 0.9f, () => D.Lace.At(0.6f));
            }
            for (int s = -1; s <= 1; s += 2) Rosette(D.Rosette, s * 4.6f, CorsetYB(4.6f) + 0.1f);
        }
        /// <summary>A black brief, its sides cut up over the hip bones.</summary>
        static void BriefR(Design D, Pose P)
        {
            var br = Pts(-3.4f, -27.2f, 3.4f, -27.2f, 1.0f, -22.2f, -1.0f, -22.2f);
            Part(PolyBox(br), (x, y) => Up(Pillow(PolySd(br, x, y), 1f, 1.2f), 2.6f * Mathf.Sqrt(Mathf.Max(0f, 1f - Sq(x / 7f)))), info => LeatherTone(D, info, 0.08f), 2.2f);
            for (int s = -1; s <= 1; s += 2) Line(Body, Pts(s * 3.3f, -27.1f, s * 6.6f * Hp, -28.6f), 1.4f, () => D.CorsetL.At(0.3f));
        }
        /// <summary>The panel as drawn: broad, from the corset's point to the floor, trailing out to her left; its lining turns at the near edge.</summary>
        static void PanelR(Design D, Pose P)
        {
            float tat = P.Tear > 0f ? P.Tear : P.Tatter; const float top = -24.6f; var holeAt = DrapeHoleAt(D, P);
            float Xl(float y) => Lerp(-1.9f, -3.4f, Cl01((y - top) / 24.6f));
            float Xr(float y) => Lerp(2.2f, 9.6f, Mathf.Pow(Cl01((y - top) / 24.6f), 2.2f));
            float Hem(float x) => 0.6f + Mathf.Max(0f, x - 3f) * 0.07f + 0.18f * Mathf.Sin(x * 1.9f) - (tat > 0f ? tat * (8f + 7f * Hash(Fl(x * 1.5f), 9, 43)) : 0f);
            Part(-4.5f, top - 0.5f, 10.5f, 1.6f, (x, y) =>
            {
                if (y < top || y > Hem(x)) return -1f;
                float e = Mathf.Min(x - Xl(y), Xr(y) - x); if (e < 0f) return e;
                float u = Cl01((y - top) / 24.6f);
                return 1.4f + 0.5f * Mathf.Sin(x * 2.8f) * (1f - u) + 1.2f * Mathf.Sin(x * 1.1f + u * 3.0f) * (0.3f + u) + Mathf.Min(e, 0.5f) * 0.8f;
            }, info =>
            {
                if (info.Lx - Xl(info.Ly) < 0.55f && info.Ly > top + 6f) return SheerTone(D, info, D.Linen.At(Cl01(info.Val * 0.5f + 0.45f)), D.Sheer, holeAt);   // the lining at the turned edge
                return SheerTone(D, info, LinenTone(D, info, 0f), D.Sheer, holeAt);
            }, 2.8f);
        }
        /// <summary>The braid as drawn: thick, from her right hip, hanging across the thigh, back up to the panel's top.</summary>
        static void CordR(Design D, Pose P)
        {
            var pts = new Vector2[29];
            for (int j = 0; j <= 28; j++) { float u = j / 28f; pts[j] = V(Lerp(-6.4f, -1.8f, u), Lerp(-27.6f, -24.0f, u) + Mathf.Sin(u * Mathf.PI) * 3.8f); }
            for (int j = 0; j < 28; j++) { int jj = j; Line(Front, new[] { pts[j], pts[j + 1] }, 1.45f, (u, sx, sy) => { bool k = (jj + u) % 2f < 1f; return D.CordC.At(Cl01((k ? 0.12f : 0.4f) + (sx + sy) * 0.3f * (k ? 1f : -1f))); }); }
        }
    }
}
