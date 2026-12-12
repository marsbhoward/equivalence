using UnityEngine;

namespace Convergence.Bosses
{
    public static partial class FortunaPainter
    {
        // ------------------------------------------------------------------ the Mail turned (mailviews.js, rounds 29-30). No cape. The
        // cuirass is a shell (a backplate behind), the corset buckles in front and laces behind, the open-ring skirt is closed
        // round her human side and the back and slit across her cat thigh.

        /// <summary>The tail from the side: from the tailbone where no cape covers her back (rounds 39-41), else the cat hip.</summary>
        static void TailSideOf(Design D, Pose P, bool human)
        {
            Plain();
            bool tb = Tailbone(D);
            TailAt(D, P, (tb ? -3.45f : human ? -0.9f : -0.3f) * SideW, tb ? -25.6f : -25.4f, true);
            Wide();
        }

        static void SideViewMail(Design D, Pose P, int s)
        {
            bool human = s < 0, skirtOn = !IsOff(P, "mail"); _sg = Mathf.Sign(MirX);
            Wide();
            NoWarp(() => ArmSide(D, P, false, s));
            MailLegSide(D, P, false, s);
            if (human) TailSideOf(D, P, human);
            TorsoSide(D, P, s);
            BriefSide(D, P, s);   // under the open rings, and bare once the skirt has gone
            if (human) { MailLegSide(D, P, true, s); if (skirtOn) SkirtSide(D, P, s); }
            else { if (skirtOn) SkirtSide(D, P, s); MailLegSide(D, P, true, s); TailSideOf(D, P, human); }
            CorsetSide(D, P, s);
            CuirassSideBZ(D, P, s);
            if (!IsOff(P, "gorget")) GorgetSide(D, P);
            if (D.Collar && !IsOff(P, "collar")) CollarSide(D, P, s);
            Plain(); HeadSide(D, P, s); Wide();
            NoWarp(() => ArmSide(D, P, true, s));
            Plain();
        }

        /// <summary>The greave, the winged knee cop and the cop (the Mail's and the Drape's boots from the side).</summary>
        static void SideGreave(Design D, bool near, float dk, float kx, float ky, float ax, float ay, WalkLeg? W)
        {
            var G = new[] { V3(kx + 0.05f, ky + 0.6f, 2.05f), V3(Lerp(kx, ax, 0.45f), Lerp(ky, ay, 0.45f), 1.6f), V3(ax - 0.05f, ay, 1.35f) };
            Tube(Body, G, (info, q) =>
            {
                var c = PlateTone(D, info, 0.04f + dk);
                if (Mathf.Abs(q.V) > 0.82f) c = TrimTone(D, info, 0.1f + dk);
                if (info.Ly > ky + 3.5f && Mathf.Abs(((info.Ly - ky) % 3.4f) - 0.1f) < 0.16f) c = D.Plate.At(0.95f);
                return c;
            });
            float cx = kx + 0.1f + 1.0f * Limb;
            var cop = CopXf(Pts(cx - 0.4f, ky - 3.3f, cx + 1.1f, ky - 1.0f, cx + 1.0f, ky + 1.9f, cx - 0.2f, ky + 2.3f, cx - 1.2f, ky + 0.4f), W);
            if (near)
            {
                var wg = CopXf(Pts(cx - 0.9f, ky - 1.7f, cx - 3.0f, ky - 0.6f, cx - 1.3f, ky + 1.6f), W);
                Part(PolyBox(wg), (x, y) => Up(Pillow(PolySd(wg, x, y), 0.9f, 1.1f), 3.8f), info => PolySd(wg, info.Lx, info.Ly) > -0.3f ? TrimTone(D, info, dk) : PlateTone(D, info, 0.06f + dk), 1.6f);
            }
            Part(PolyBox(cop), (x, y) => Up(Pillow(PolySd(cop, x, y), 1.4f, 1.7f), 4.5f), info => PolySd(cop, info.Lx, info.Ly) > -0.35f ? TrimTone(D, info, dk) : PlateTone(D, info, -0.04f + dk), 1.6f);
        }

        /// <summary>A leg from the side in the Mail: the bare thigh, the red strap, ref 1's boot from the knee.</summary>
        static void MailLegSide(Design D, Pose P, bool near, int s)
        {
            float dk = near ? 0f : 0.14f; int i = (near ? s < 0 : s > 0) ? 0 : 1; bool lo = IsOff(P, i == 1 ? "legL" : "legR");
            SideLegBones(P, i, out var W, out float hx, out float kx, out float ax, out float ky, out float ay);
            Tube(Body, SideLegTube(W, hx, kx, ax, 3.6f * Limb), (info, q) => SkinTone(D, info, 0.04f + dk));
            var GB = W != null ? ThighBand(W.Value, StockY + 0.5f) : null;
            float gc = GB != null ? GB[2].x : Lerp(hx, Lerp(hx, kx, 0.45f) + 0.4f, 0.72f), gy = GB != null ? GB[2].y : StockY + 0.5f;
            Line(Body, GB != null ? new[] { GB[0], GB[1] } : Pts(gc - 2.4f * Limb - 0.1f, gy + 0.2f, gc + 2.4f * Limb + 0.2f, gy - 0.3f), 2.2f,
                (u, sx, sy) => Mix(D.Strap.At(sy < -0.3f ? 0.25f : sy > 0.4f ? 0.75f : 0.5f), Black, dk * 2f));
            if (near) { var bc = BuckleR(D); FillEll(Body, gc - 0.15f, gy, 0.5f, 0.42f, (u, v) => bc[u + v < 0f ? 1 : 3]); }
            if (!lo) SideGreave(D, near, dk, kx, ky, ax, ay, W);
            float fx = ax - 0.1f;   // the sabaton: broad, its toe blunt-pointed, two lames over the instep
            var fp = FootXf(Pts(fx - 1.25f, -2.7f, fx + 0.9f, -2.9f, fx + 1.9f, -1.7f, fx + 3.5f, -0.5f, fx + 3.6f, 0.1f, fx + 1.2f, 0.35f, fx - 1.3f, 0.25f), W);
            Part(PolyBox(fp), (x, y) => Up(Pillow(PolySd(fp, x, y), 0.8f, 1.1f), 4f), info =>
            {
                if (!lo && (Mathf.Abs(info.Lx - (fx + 1.3f)) < 0.13f || Mathf.Abs(info.Lx - (fx + 2.3f)) < 0.13f) && info.Ly < -0.4f) return D.Plate.At(0.92f);
                return PlateTone(D, info, 0.06f + dk);
            }, 1.6f);
        }

        /// <summary>The open-ring skirt from the side: facing right closed round to the front of her thigh; facing left only
        /// the back half, its edge falling behind her cat thigh from the slit's top at the hip.</summary>
        static void SkirtSide(Design D, Pose P, int s)
        {
            bool human = s < 0; const float top = -26.4f; float tat = P.Tear > 0f ? P.Tear : P.Tatter;
            float Hem(float x) => -0.8f + 0.25f * Mathf.Sin(x * 0.9f) - (tat > 0f ? tat * (6f + 6f * Hash(Fl(x * 1.4f), 3, 41)) : 0f);
            float Bk(float y) => Lerp(-4.4f, -8.2f, Mathf.Pow(Cl01((y - top) / 26f), 1.2f));
            float Fr(float y) => human ? Lerp(3.0f, 2.0f, Cl01((y - top) / 26f))
                : y < -22.6f ? Lerp(3.0f, -0.6f, Sm((y - top) / 3.8f)) : Lerp(-0.6f, -1.9f, Cl01((y + 22.6f) / 22f));
            Part(-8f, top - 0.5f, 3.6f, 0.5f, (x, y) =>
            {
                if (y < top || y > Hem(x)) return -1f;
                float e = Mathf.Min(x - Bk(y), Fr(y) - x); if (e < 0f) return e * 2f;
                float u = (x - Bk(y)) / (Fr(y) - Bk(y));
                return 4.4f + 1.6f * Mathf.Sin(u * Mathf.PI * 0.85f + 0.2f) + 0.5f * Mathf.Sin(x * 1.3f + y * 0.06f) * (0.3f + Cl01((y + 22f) / 20f)) + Mathf.Min(e, 0.5f) * 0.9f;
            }, info =>
            {
                float lx = info.Lx, ly = info.Ly;
                if (ly > Hem(lx) - 1.1f && D.MailHemGold && tat <= 0f) return MailTone(D, info, -0.05f, D.Gold, true);
                float edge = Mathf.Min(Mathf.Min(lx - Bk(ly), Fr(ly) - lx), Hem(lx) - ly);
                return MailTone(D, info, edge < 0.5f ? 0.12f : 0f, D.Mail, edge < 0.55f || ly < top + 0.9f);
            }, 1.8f);
        }

        /// <summary>The corset from the side: steel panels round the waist, three straps buckled at the front, the lacing behind.</summary>
        static void CorsetSide(Design D, Pose P, int s)
        {
            bool human = s < 0; const float yT = -33.5f;
            float YB(float x) => -25.4f + 0.9f * Sm((x - 0.6f) / 2.2f);
            Part(-5f, yT - 0.5f, 4.2f, -24f, (x, y) =>
            {
                if (y < yT || y > YB(x)) return -1f;
                float f = ProfAt(ProfF, y) + 0.3f, b = ProfAt(ProfB, y) - 0.3f; if (x > f) return -(x - f) * 2f; if (x < b) return -(b - x) * 2f;
                float r = (x - (f + b) / 2f) / ((f - b) / 2f);
                return 3.4f * Mathf.Sqrt(Mathf.Max(0f, 1f - r * r)) + 4.6f + 0.2f * Mathf.Abs(Mathf.Sin(x * 1.45f));
            }, info =>
            {
                float lx = info.Lx, ly = info.Ly, b = ProfAt(ProfB, ly) - 0.3f; bool seam = Mathf.Abs(Mathf.Sin(lx * 1.45f + Mathf.PI / 2f)) < 0.13f;
                if (ly < yT + 0.45f || ly > YB(lx) - 0.45f) return TrimTone(D, info);
                if (lx < b + 0.5f) return TrimTone(D, info, 0.08f);   // the lacing's edge behind
                if (seam) return D.Plate.At(Cl01(info.Val * 0.4f + 0.55f));
                return PlateTone(D, info, -0.02f);
            }, 2.2f);
            for (int k = 0; k < 4; k++) { float y = yT + 1.2f + k * 1.9f, b = ProfAt(ProfB, y) - 0.3f; Line(Body, Pts(b + 0.15f, y, b - 0.25f, y + 0.9f), 1f, () => D.Strap.At(0.4f)); }   // the laces at the back edge
            var bcR = BuckleR(D);
            for (int n = 0; n < 3; n++)
            {   // the straps: from the human side's rivet round the front to the buckle on the cat side
                float ys = -31.9f + n * 2f, f = ProfAt(ProfF, ys) + 0.3f, x0 = human ? f - 2.4f : f - 1.3f;
                Part(x0 - 0.3f, ys - 0.8f, f + 0.5f, ys + 0.8f, (x, y) => (x < x0 || x > f + 0.15f || Mathf.Abs(y - ys) > 0.45f) ? -1f : 9.6f + 0.3f * Mathf.Cos((y - ys) * 3f), info => StrapTone(D, info), 2f);
                if (human) Dot(Body, x0 + 0.3f, ys, D.Plate[1]);   // the rivet at the strap's root
                else
                {
                    float bx = f - 0.9f;
                    for (float y = ys - 0.62f; y <= ys + 0.62f + 1e-4f; y += 0.25f) { Dot(Front, bx - 0.35f, y, bcR[1]); Dot(Front, bx + 0.35f, y, bcR[3]); }
                    Dot(Front, bx, ys - 0.62f, bcR[1]); Dot(Front, bx, ys + 0.62f, bcR[3]);
                }
            }
        }

        /// <summary>The Mail in profile: the plate shell on the chest and the bust's upper part, its edge just under the fullest point.</summary>
        static void CuirassSideBZ(Design D, Pose P, int s)
        {
            float yCut = BustYN + (BustYF - BustYN) * 0.15f;
            float YBot(float x) => x < 1.2f ? Lerp(-38.6f, -39.6f, Sm((x + 2.2f) / 3.4f)) : Lerp(-39.6f, yCut, Sm((x - 1.2f) / 1.4f));
            Part(-5f, -45.8f, 7.8f, -34.5f, (x, y) =>
            {
                if (y < -45.3f || y > YBot(x)) return -1f;
                float hS = ChestSideH(x - 0.22f, y, 0f); if (hS < 0f) return hS;
                return hS + 6.4f;
            }, info =>
            {
                float lx = info.Lx, ly = info.Ly, b = ProfAt(ProfB, ly) - 0.3f;
                if (ly > YBot(lx) - 0.45f || ly < -44.9f || lx < b + 0.4f) return TrimTone(D, info);
                return PlateTone(D, info, -0.04f);
            }, 2.2f);
        }
        static void GorgetSide(Design D, Pose P)
        {
            Part(-2.8f, -48f, 3.2f, -44.2f, (x, y) =>
            {
                if (y < -47.6f || y > -44.6f) return -1f;
                float hw = Lerp(2.5f, 2.05f, Cl01((y + 47.6f) / 1.4f)), cx = 0.25f + (y + 46f) * -0.12f, e = hw - Mathf.Abs(x - cx); if (e < 0f) return e;
                return 2f * Mathf.Sqrt(Mathf.Max(0f, 1f - Sq((x - cx) / hw))) + 10.6f + (Mathf.Abs(y + 46.1f) < 0.15f ? -0.3f : 0f);
            }, info => Mathf.Abs(info.Ly + 46.1f) < 0.2f ? D.Plate.At(0.95f) : info.Ly < -47.2f ? TrimTone(D, info) : PlateTone(D, info), 2f);
        }

        // the Mail from behind
        static void BackViewMail(Design D, Pose P)
        {
            MailLegsBack(D, P);
            TorsoBack(D, P);
            BriefBack(D, P);
            if (!IsOff(P, "mail")) SkirtBack(D, P);
            TailAt(D, P, 0f, -27.6f, false);
            CorsetBack(D, P);
            Backplate(D, P);
            NoWarp(() => ArmsBack(D, P));
            if (!IsOff(P, "gorget")) GorgetBack(D, P);
            if (D.Collar && !IsOff(P, "collar")) CollarBack(D, P);
            for (int s = -1; s <= 1; s += 2) if (!IsOff(P, s < 0 ? "plR" : "plL")) Pauldron(D, P, s);
            HeadBack(D, P);
        }
        static void MailLegsBack(Design D, Pose P)
        {
            for (int i = 0; i < 2; i++)
            {
                Vector2 k = P.Knee[i], f = P.Foot[i]; bool lo = IsOff(P, i == 1 ? "legL" : "legR");
                Tube(Body, BackLegTube(P, i), (info, q) => SkinTone(D, info, 0.04f));
                float bx = LegAt(i, P, StockY + 0.5f), bw = LegW(i, P, StockY + 0.5f) + 0.2f;
                Line(Body, Pts(bx - bw, StockY + 0.5f, bx + bw, StockY + 0.5f), 2.2f, (u, sx, sy) => D.Strap.At(sy < -0.3f ? 0.25f : sy > 0.4f ? 0.75f : 0.5f));
                if (lo) { FillEll(Body, f.x, f.y + 0.4f, 1.25f, 1.0f, (u, v) => D.Plate.At(Cl01(0.4f + (u + v) * 0.28f))); continue; }
                // the greave from behind: it closes round the calf, its seam down the back; the knee's back bare above it
                var G = new[] { V3(k.x, k.y + 1.4f, 2.0f), V3(Lerp(k.x, f.x, 0.4f), Lerp(k.y, f.y, 0.4f), 2.05f), V3(f.x, f.y - 1.4f, 1.35f) };
                Tube(Body, G, (info, q) =>
                {
                    var c = PlateTone(D, info, 0.04f);
                    if (Mathf.Abs(q.V) < 0.09f) c = D.Plate.At(0.9f);
                    if (q.S < 0.45f) c = TrimTone(D, info, 0.08f);
                    if (info.Ly > k.y + 3.5f && Mathf.Abs(((info.Ly - k.y) % 3.4f) - 0.1f) < 0.16f) c = D.Plate.At(0.95f);
                    return c;
                });
                BackCopWing(D, i, k);
                FillEll(Body, f.x, f.y + 0.4f, 1.45f, 1.05f, (u, v) => D.Plate.At(Cl01(0.4f + (u + v) * 0.28f)));
            }
        }
        static void BackCopWing(Design D, int i, Vector2 k)
        {   // the cop's wing shows past the knee on the outside
            float o = i == 1 ? 1f : -1f; var wg = Pts(k.x + o * 1.4f, k.y - 1.6f, k.x + o * 3.2f, k.y - 0.4f, k.x + o * 1.6f, k.y + 1.4f);
            Part(PolyBox(wg), (x, y) => Up(Pillow(PolySd(wg, x, y), 0.9f, 1.1f), 2.5f), info => PlateTone(D, info, 0.1f), 1.6f);
        }
        /// <summary>The skirt from behind: whole across the back, flaring to the floor; the slit's top shows at her cat hip.</summary>
        static void SkirtBack(Design D, Pose P)
        {
            const float top = -26.4f; float tat = P.Tear > 0f ? P.Tear : P.Tatter;
            float Hem(float x) => -0.8f + 0.25f * Mathf.Sin(x * 0.9f) - (tat > 0f ? tat * (6f + 6f * Hash(Fl(x * 1.4f), 3, 41)) : 0f);
            float Xr(float y) => Lerp(7.3f, 8.8f, Mathf.Pow(Cl01((y - top) / 26f), 1.6f));
            float Xc(float y) => y < -22.6f ? Xr(y) : Lerp(Xr(-22.6f), 4.6f, Cl01((y + 22.6f) / 4f)) + 0.6f * Cl01((y + 18.6f) / 18f);
            Part(-9.5f, top - 0.5f, 9.5f, 0.5f, (x, y) =>
            {
                if (y < top || y > Hem(x)) return -1f;
                float e = Mathf.Min(x + Xr(y), Xc(y) - x); if (e < 0f) return e * 2f;
                return 1.4f + Mathf.Cos(x / 8f * 1.4f) * 0.9f + 0.75f * Mathf.Sin(x * 1.1f + y * 0.05f) * (0.3f + Cl01((y + 22f) / 20f))
                    + 1.0f * Exp(-Sq((Mathf.Abs(x) - 2.55f * Hp) / 2.2f)) * Sm((-y - 20f) / 3f) + Mathf.Min(e, 0.5f) * 0.9f + 6f;
            }, info =>
            {
                float lx = info.Lx, ly = info.Ly;
                if (ly > Hem(lx) - 1.1f && D.MailHemGold && tat <= 0f) return MailTone(D, info, -0.05f, D.Gold, true);
                float edge = Mathf.Min(Mathf.Min(lx + Xr(ly), Xc(ly) - lx), Hem(lx) - ly);
                return MailTone(D, info, edge < 0.5f ? 0.12f : 0f, D.Mail, edge < 0.55f || ly < top + 0.9f);
            }, 1.8f);
        }
        /// <summary>The corset from behind: the steel panels, laced up the middle over a gap of skin.</summary>
        static void CorsetBack(Design D, Pose P)
        {
            float YT(float x) => -33.5f + 0.22f * Sq(x / 4f); float YB(float x) => -25.4f + 0.3f * Mathf.Max(0f, 1f - Mathf.Abs(x) / 3.4f);
            Part(-9f, -34.5f, 9f, -24f, (x, y) =>
            {
                if (y < YT(x) || y > YB(x) || Mathf.Abs(x) < 0.55f) return -1f;
                float h = CorsetH(x, y); return h > 0f ? h + 6f : h;
            }, info =>
            {
                float lx = info.Lx, ly = info.Ly; bool seam = Mathf.Abs(Mathf.Sin(lx * 1.45f + Mathf.PI / 2f)) < 0.13f;
                if (ly < YT(lx) + 0.45f || ly > YB(lx) - 0.45f || Mathf.Abs(lx) < 1.0f) return TrimTone(D, info, Mathf.Abs(lx) < 1.0f ? 0.05f : 0f);
                if (seam) return D.Plate.At(Cl01(info.Val * 0.4f + 0.55f));
                return PlateTone(D, info, -0.02f);
            }, 2.2f);
            for (int k = 0; k < 6; k++)
            {   // the eyelets and the laces crossing
                float y = -32.6f + k * 1.25f;
                for (int s = -1; s <= 1; s += 2) Dot(Front, s * 0.8f, y, SteelR[1]);
                if (k < 5) { Line(Front, Pts(-0.8f, y, 0.8f, y + 1.25f), 0.9f, () => D.Strap.At(0.35f)); Line(Front, Pts(0.8f, y, -0.8f, y + 1.25f), 0.9f, () => D.Strap.At(0.55f)); }
            }
        }
        /// <summary>The backplate: the cuirass's back half, over the shoulder blades to a level edge, a ridge down the spine.</summary>
        static void Backplate(Design D, Pose P)
        {
            float YB(float x) => -38.6f + 0.12f * Sq(x / 3f);
            Part(-8f, -46f, 8f, -37f, (x, y) =>
            {
                if (y < -45.0f + Mathf.Max(0f, Mathf.Abs(x) - 2.4f) * 0.5f || y > YB(x)) return -1f;
                float hw = Prof(y) + 0.3f, e = hw - Mathf.Abs(x); if (e < 0f) return e;
                float r = x / hw, h = 3.2f * Mathf.Sqrt(Mathf.Max(0f, 1f - r * r)) + 6.8f + Mathf.Min(e, 0.35f);
                h += 0.4f * Exp(-Sq((Mathf.Abs(x) - 2.5f) / 1.4f) - Sq((y + 40.8f) / 2.0f));
                h += 0.3f * Exp(-Sq(x / 0.4f));
                return h;
            }, info =>
            {
                float lx = info.Lx, ly = info.Ly, hw = Prof(ly) + 0.3f;
                if (ly > YB(lx) - 0.45f || hw - Mathf.Abs(lx) < 0.4f || ly < -44.6f + Mathf.Max(0f, Mathf.Abs(lx) - 2.4f) * 0.5f) return TrimTone(D, info);
                return PlateTone(D, info, -0.02f);
            }, 2.2f);
        }
        static void GorgetBack(Design D, Pose P)
        {
            Part(-3f, -47.8f, 3f, -44.4f, (x, y) =>
            {
                if (y < -47.6f || y > -44.6f) return -1f;
                float hw = Lerp(2.75f, 2.25f, Cl01((y + 47.6f) / 1.4f)), e = hw - Mathf.Abs(x); if (e < 0f) return e;
                return 2f * Mathf.Sqrt(Mathf.Max(0f, 1f - Sq(x / hw))) + 8.2f + (Mathf.Abs(y + 46.1f) < 0.15f ? -0.3f : 0f);
            }, info => Mathf.Abs(info.Ly + 46.1f) < 0.2f ? D.Plate.At(0.95f) : info.Ly < -47.2f ? TrimTone(D, info) : PlateTone(D, info), 2f);
        }

        // ------------------------------------------------------------------ the Drape turned (drapeviews.js, rounds 31-41). No cape. The
        // sheer top is one piece from the high collar to the panel's point; the black corset laces in front and is plain
        // behind; the panel hangs from the corset's point and trails to her cat side.

        static void SideViewDrape(Design D, Pose P, int s)
        {
            bool human = s < 0; _sg = Mathf.Sign(MirX);
            Wide();
            NoWarp(() => ArmSide(D, P, false, s));
            DrapeLegSide(D, P, false, s);
            if (human) TailSideOf(D, P, human);
            DrapeLegSide(D, P, true, s);
            TorsoSide(D, P, s);
            DrapeBriefSide(D, P, s);
            DrapeTopSideBZ(D, P, s);
            if (!IsOff(P, "corset")) DrapeCorsetSide(D, P, s);
            if (!human) TailSideOf(D, P, human);
            DrapePanelSide(D, P, s);
            if (human) DrapeCordSide(D, P);
            DrapeCollarSide(D, P, s);
            Plain(); HeadSide(D, P, s); Wide();
            NoWarp(() => ArmSide(D, P, true, s));
            Plain();
        }

        static Color StockTone(Info info, float dk, float ly) => ly < StockY + 0.6f ? Tone(StockR, info, -0.12f + dk, 0.3f, 10f) : Tone(StockR, info, 0.02f + dk, 0.5f, 10f, StockTint);
        /// <summary>The Drape's leg from the side: the dark stocking to the thigh, ref 3's plate over it from mid-thigh.</summary>
        static void DrapeLegSide(Design D, Pose P, bool near, int s)
        {
            float dk = near ? 0f : 0.14f; int i = (near ? s < 0 : s > 0) ? 0 : 1; bool lo = IsOff(P, i == 1 ? "legL" : "legR");
            SideLegBones(P, i, out var W, out float hx, out float kx, out float ax, out float ky, out float ay);
            Tube(Body, SideLegTube(W, hx, kx, ax, 3.6f * Limb), (info, q) =>
            {
                float ly = info.Ly;
                if (!lo && ly > StockYR) return ly < StockYR + 0.6f ? D.Plate.At(Cl01(info.Val * 0.4f + 0.45f)) : PlateTone(D, info, 0.02f + dk);
                if (ly > StockY) return StockTone(info, dk, ly);
                return SkinTone(D, info, 0.04f + dk);
            });
            if (!lo) SideGreave(D, near, dk, kx, ky, ax, ay, W);
            float fx = ax - 0.1f;
            var fp = FootXf(Pts(fx - 1.25f, -2.7f, fx + 0.9f, -2.9f, fx + 1.9f, -1.7f, fx + 3.5f, -0.5f, fx + 3.6f, 0.1f, fx + 1.2f, 0.35f, fx - 1.3f, 0.25f), W);
            Part(PolyBox(fp), (x, y) => Up(Pillow(PolySd(fp, x, y), 0.8f, 1.1f), 4f), info => PlateTone(D, info, 0.06f + dk), 1.6f);
            Line(Body, FootXf(Pts(fx + 0.9f, -2.75f, fx + 1.6f, -0.1f), W), 0.7f, () => D.Plate.At(0.85f));   // the strap over the instep
        }
        static readonly Vector2[] DBriefFr = Pts(1.8f, -26.9f, 3.0f, -26.8f, 2.45f, -22.9f, 1.0f, -21.9f), DBriefBk = Pts(-3.7f, -26.6f, -2.3f, -26.7f, -1.6f, -23.2f, -3.4f, -23.6f);
        static void DrapeBriefSide(Design D, Pose P, int s)
        {
            foreach (var q in new[] { DBriefFr, DBriefBk }) Part(PolyBox(q), (x, y) => Up(Pillow(PolySd(q, x, y), 0.6f, 0.8f), 5.2f), info => LeatherTone(D, info, 0.08f), 2f);
            Line(Body, Pts(2.0f, -26.8f, 0.2f, -28.6f, -2.4f, -26.6f), 1.4f, () => D.CorsetL.At(0.3f));   // the string over the hip bone
        }
        /// <summary>The sheer top from the side, the bust its own shape beneath; the areola at its fullest point, the cloth clinging over it.</summary>
        static void DrapeTopSideBZ(Design D, Pose P, int s)
        {
            float jy = P.JigOf(s).y, yN = BustYN + jy, nx = ProfAt(ProfF, yN) + BustP - 0.12f, ny = yN + 0.05f, ar = D.AreolaR; bool A = ar > 0f;
            var rose = Rgb(112, 50, 50);
            if (A)
                for (int Y = PYi(ny - ar) - 1; Y <= PYi(ny + ar) + 1; Y++)
                    for (int X = Mathf.Min(PXi(nx - 0.8f), PXi(nx + 0.5f)); X <= Mathf.Max(PXi(nx - 0.8f), PXi(nx + 0.5f)); X++)
                    {
                        int i = Y * W + X; if (Body.A[i] < 0.5f) continue;
                        float lx = LX(X), ly = LY(Y); if (lx > ProfAt(ProfF, ly) + BustSideP(ly, jy)) continue;
                        float rr = Hyp((lx - nx) / 0.5f, (ly - ny) / (ar * 0.92f)); if (rr > 1f) continue;
                        var c = Body.C[i]; float k = D.AreolaK * (1f - Sm((rr - 0.72f) / 0.28f));
                        var o = Mix(c, Mix(Mul(c, 0.34f), rose, D.AreolaRose), k); o.a = c.a; Body.C[i] = o;
                    }
            const float fbot = -22.9f;
            float Cling(float x, float y) => A ? Exp(-Sq((x - nx) / 0.6f) - Sq((y - ny) / ar)) : 0f;
            Part(-4.8f, -46f, 7.8f, -22f, (x, y) =>
            {
                if (y < -45.6f) return -1f;
                float bot = Lerp(-27.6f, fbot, Sm((x - 0.4f) / 2.2f)); if (y > bot) return -(y - bot) * 2f;
                float hS = ChestSideH(x - 0.15f, y, jy); if (hS < 0f) return hS;
                return hS + 7.6f + 0.22f * Mathf.Sin(x * 1.6f + y * 0.5f) + 0.15f * Mathf.Sin(y * 2.1f - x * 0.7f);
            }, info =>
            {
                float cl = Cling(info.Lx, info.Ly), op = cl > 0.05f ? Lerp(D.Sheer, 0.18f, cl * D.AreolaCling) : D.Sheer;
                return SheerTone(D, info, LinenTone(D, info, 0.02f), op, Vector4.zero);
            }, 2.4f, noContact: D.Sheer < 1f);
        }
        /// <summary>The corset from the side: under the bust to a deep point in front, cut high over the hip; the front lacing; a rosette.</summary>
        static void DrapeCorsetSide(Design D, Pose P, int s)
        {
            const float yT = -36.9f, F = 2.95f, B = -3.6f;
            float YB(float x) { float u = Cl01((x - B) / (F - B)); return u > 0.55f ? Lerp(-28.0f, -22.6f, Mathf.Pow((u - 0.55f) / 0.45f, 1.6f)) : Lerp(-26.5f, -28.0f, Sm(u / 0.55f)); }
            Part(-5f, yT - 0.5f, 4.2f, -22f, (x, y) =>
            {
                if (y < yT || y > YB(x)) return -1f;
                float f = ProfAt(ProfF, y) + 0.35f, b = ProfAt(ProfB, y) - 0.35f; if (x > f) return -(x - f) * 2f; if (x < b) return -(b - x) * 2f;
                float r = (x - (f + b) / 2f) / ((f - b) / 2f);
                return 3.4f * Mathf.Sqrt(Mathf.Max(0f, 1f - r * r)) + 9.4f + 0.2f * Mathf.Abs(Mathf.Sin(x * 1.3f));
            }, info =>
            {
                float lx = info.Lx, ly = info.Ly, f = ProfAt(ProfF, ly) + 0.35f; bool seam = Mathf.Abs(Mathf.Sin(lx * 1.3f + Mathf.PI / 2f)) < 0.1f;
                if (ly < yT + 0.35f || ly > YB(lx) - 0.35f) return D.CorsetL.At(0.9f);
                if (f - lx < 0.45f) return Mix(LeatherTone(D, info), D.Lace.At(0.7f), 0.5f);   // the lacing at the front edge
                if (seam) return Mix(LeatherTone(D, info), D.CorsetL[1], 0.35f);
                return LeatherTone(D, info);
            }, 2.4f);
            for (float y = -35.2f; y < -24.6f; y += 1.2f) { float f = ProfAt(ProfF, y) + 0.35f; Line(Front, Pts(f - 0.35f, y, f + 0.05f, y + 1.2f), 0.9f, () => D.Lace.At(0.7f)); }
            float rx = 0.6f, ry = YB(0.6f) + 0.1f;   // the rosette on the hip edge
            for (int k = 0; k < 7; k++) { float a = k / 7f * Mathf.PI * 2f; FillEll(Front, rx + Mathf.Cos(a) * 0.62f, ry + Mathf.Sin(a) * 0.58f, 0.45f, 0.42f, (u, v) => D.Rosette.At(Cl01(0.3f + (u + v) * 0.3f))); }
            FillEll(Front, rx, ry, 0.42f, 0.4f, (u, v) => D.Rosette.At(Cl01(0.1f + (u + v) * 0.35f)));
        }
        /// <summary>The panel from the side: from the corset's point to the floor, trailing out to her cat side (broad facing left).</summary>
        static void DrapePanelSide(Design D, Pose P, int s)
        {
            bool human = s < 0; float tat = P.Tear > 0f ? P.Tear : P.Tatter; const float top = -24.2f;
            float Fr(float y) { float u = Cl01((y - top) / 24.2f); return 2.9f + 1.7f * Sm(u / 0.45f) + 0.5f * u; }
            float Bk(float y) { float u = Cl01((y - top) / 24.2f); return Fr(y) - (human ? 1.1f + 0.9f * u : 0.9f + 4.8f * Mathf.Pow(u, 1.6f)); }
            float Hem(float x) => 0.4f + 0.18f * Mathf.Sin(x * 1.9f) - (tat > 0f ? tat * (8f + 7f * Hash(Fl(x * 1.5f), 9, 43)) : 0f);
            Part(-2.5f, top - 0.5f, 6f, 1.2f, (x, y) =>
            {
                if (y < top || y > Hem(x)) return -1f;
                float e = Mathf.Min(x - Bk(y), Fr(y) - x); if (e < 0f) return e * 2f;
                float u = Cl01((y - top) / 24.2f);
                return 13f + 0.9f * Mathf.Sin(x * 1.4f + u * 3f) * (0.3f + u) + Mathf.Min(e, 0.5f) * 0.8f;
            }, info =>
            {
                float lx = info.Lx, ly = info.Ly;
                if (!human && lx - Bk(ly) < 0.5f && ly > top + 6f) return SheerTone(D, info, D.Linen.At(Cl01(info.Val * 0.5f + 0.45f)), D.Sheer, Vector4.zero);   // the lining at the turned edge
                return SheerTone(D, info, LinenTone(D, info, 0f), D.Sheer, Vector4.zero);
            }, 2.8f);
        }
        static Vector2[] _cordSide;
        /// <summary>The braid from her right hip, swagged across the front of the thigh into the panel's top.</summary>
        static void DrapeCordSide(Design D, Pose P)
        {
            if (_cordSide == null) { _cordSide = new Vector2[21]; for (int j = 0; j <= 20; j++) { float u = j / 20f; _cordSide[j] = V(Lerp(-0.4f, 3.0f, u), Lerp(-27.6f, -24.2f, u) + Mathf.Sin(u * Mathf.PI) * 3.6f); } }
            var pts = _cordSide;
            for (int j = 0; j < pts.Length - 1; j++)
            {
                int jj = j;
                Line(Front, new[] { pts[j], pts[j + 1] }, 1.45f, (u, sx, sy) => { bool k = (jj + u) % 2f < 1f; return D.CordC.At(Cl01((k ? 0.12f : 0.4f) + (sx + sy) * 0.3f * (k ? 1f : -1f))); });
            }
        }
        /// <summary>The high collar from the side, its folds onto the chest; the bar across the collarbones, end on.</summary>
        static void DrapeCollarSide(Design D, Pose P, int s)
        {
            float op = Mathf.Min(1f, D.Sheer + 0.15f);
            Part(-2.6f, -48.2f, 3.8f, -40.4f, (x, y) =>
            {
                if (y < -47.4f + Mathf.Max(0f, x - 1.4f) * 0.3f || y > -40.8f) return -1f;
                float b = y < -45f ? -1.9f : Lerp(-1.9f, 0.6f, Sm((y + 45f) / 4f)), f = (y < -45.6f ? 2.3f : Lerp(2.3f, 3.2f, Sm((y + 45.6f) / 2f))) - Mathf.Max(0f, y + 42.4f) * 0.9f;
                float e = Mathf.Min(x - b, f - x); if (e < 0f) return e * 2f;
                return 10.8f + 0.45f * Mathf.Sin(y * 3.2f + x * 0.8f) + 0.35f * Mathf.Sin(x * 2.3f - y * 1.2f) + Mathf.Min(e, 0.5f);
            }, info => SheerTone(D, info, LinenTone(D, info, -0.02f), op, Vector4.zero), 2.7f, noContact: true);
            if (D.Bar && !IsOff(P, "bar"))
                Part(-1.2f, -44.6f, 3.6f, -42.4f, (x, y) =>
                {
                    float yc = -43.5f + 0.1f * x; if (Mathf.Abs(y - yc) > 0.5f || x < -0.8f || x > 3.0f) return -1f;
                    return 12f + 0.4f * Mathf.Sqrt(Mathf.Max(0f, 1f - Sq((y - yc) / 0.5f)));
                }, info => PlateTone(D, info, -0.02f), 2f);
        }
        /// <summary>Ref 3's pauldron from the side: four broad lames down the upper arm, the rosette at its front.</summary>
        static void BigPauldronSide(Design D, Pose P, int side, float dk)
        {
            for (int k = 3; k >= 0; k--)
            {
                float cx = -0.5f + k * 0.08f, cy = -44.0f + k * 1.45f, rx = 2.45f - k * 0.12f; const float ry = 1.75f; int kk = k;
                Part(cx - rx - 0.3f, cy - ry - 0.3f, cx + rx + 0.3f, cy + ry * 0.7f + 0.3f, (x, y) =>
                {
                    float d = Hyp((x - cx) / rx, (y - cy) / ry); if (y > cy + ry * 0.62f + 1e-4f) return -1f;
                    return d > 1f ? -(d - 1f) * 2f : 1.8f * Mathf.Sqrt(1f - d * d) + 14f - kk * 0.45f;
                }, info => { float v = (info.Ly - cy) / ry; return v > 0.42f ? D.Plate.At(0.97f) : v > 0.3f + 1e-4f ? D.Plate.At(0.55f) : PlateTone(D, info, -0.02f + dk); }, 1.8f);
            }
            const float px = 1.45f, py = -43.6f;
            for (int k = 0; k < 7; k++) { float a = k / 7f * Mathf.PI * 2f; FillEll(Front, px + Mathf.Cos(a) * 0.5f, py + Mathf.Sin(a) * 0.58f, 0.38f, 0.42f, (u, v) => D.Plate.At(Cl01(0.3f + (u + v) * 0.3f))); }
            FillEll(Front, px, py, 0.36f, 0.4f, (u, v) => D.Plate.At(Cl01(0.1f + (u + v) * 0.35f)));
        }

        // the Drape from behind
        static bool _viewNoHole;   // the turned views open no hole over the areola (the mock clears HOLEAT for them)
        static void BackViewDrape(Design D, Pose P)
        {
            float keep = HolesK; PanelR(D, P); HolesK = keep;   // the panel's trailing hem shows past her cat leg and between her legs
            DrapeLegsBack(D, P);
            TorsoBack(D, P);
            DrapeBriefBack(D, P);
            DrapeBackBodice(D, P);
            TailAt(D, P, 0f, -27.6f, false);
            if (!IsOff(P, "corset")) DrapeCorsetBack(D, P);
            NoWarp(() => ArmsBack(D, P));
            for (int s = -1; s <= 1; s += 2) if (!IsOff(P, s < 0 ? "plR" : "plL")) Pauldron(D, P, s);
            DrapeCollarBack(D, P);
            HeadBack(D, P);
        }
        static void DrapeLegsBack(Design D, Pose P)
        {
            for (int i = 0; i < 2; i++)
            {
                Vector2 k = P.Knee[i], f = P.Foot[i]; bool lo = IsOff(P, i == 1 ? "legL" : "legR");
                Tube(Body, BackLegTube(P, i), (info, q) =>
                {
                    float ly = info.Ly;
                    if (!lo && ly > StockYR)
                    {
                        var c = ly < StockYR + 0.6f ? D.Plate.At(Cl01(info.Val * 0.4f + 0.45f)) : PlateTone(D, info, 0.02f);
                        if (Mathf.Abs(q.V) < 0.09f && ly > k.y - 1f) c = D.Plate.At(0.9f);
                        if (Mathf.Abs(ly - k.y) < 1.1f && Mathf.Abs(q.V) < 0.55f) c = D.Plate.At(0.85f - (Mathf.Abs(((ly - k.y) * 2.2f) % 1f) < 0.2f ? 0f : 0.2f));
                        return c;
                    }
                    if (ly > StockY) return StockTone(info, 0f, ly);
                    return SkinTone(D, info, 0.04f);
                });
                if (!lo) BackCopWing(D, i, k);
                FillEll(Body, f.x, f.y + 0.4f, 1.45f, 1.05f, (u, v) => D.Plate.At(Cl01(0.4f + (u + v) * 0.28f)));
            }
        }
        static void DrapeBriefBack(Design D, Pose P)
        {
            var br = Pts(-5.5f * Hp, -26.9f, 5.5f * Hp, -26.9f, 3.0f, -25.4f, 0.9f, -22.4f, -0.9f, -22.4f, -3.0f, -25.4f);
            Part(PolyBox(br), (x, y) => Up(Pillow(PolySd(br, x, y), 0.8f, 1f), 5.4f + 0.9f * Mathf.Sqrt(Mathf.Max(0f, 1f - Sq((Mathf.Abs(x) - 2.45f) / 3f)))), info => LeatherTone(D, info, 0.08f), 2f);
            for (int s = -1; s <= 1; s += 2) Line(Body, Pts(s * 5.6f * Hp, -26.9f, s * 6.6f * Hp, -28.6f), 1.4f, () => D.CorsetL.At(0.3f));
        }
        static void DrapeBackBodice(Design D, Pose P)
        {
            Part(-9f, -46f, 9f, -27f, (x, y) =>
            {
                if (y < -45.2f + Mathf.Max(0f, Mathf.Abs(x) - 2.6f) * 0.55f || y > -27.6f + 0.02f * x * x) return -1f;
                float hw = Prof(y) + 0.25f, e = hw - Mathf.Abs(x); if (e < 0f) return e;
                float r = x / hw;
                return 3.2f * Mathf.Sqrt(Mathf.Max(0f, 1f - r * r)) + 6.6f + Mathf.Min(e, 0.35f) + 0.22f * Mathf.Sin(x * 1.6f + y * 0.5f) + 0.15f * Mathf.Sin(y * 2.1f - x * 0.7f)
                    + 0.4f * Exp(-Sq((Mathf.Abs(x) - 2.5f) / 1.3f) - Sq((y + 40.6f) / 2.0f));
            }, info => SheerTone(D, info, LinenTone(D, info, 0.02f), D.Sheer, Vector4.zero), 2.4f, noContact: D.Sheer < 1f);
        }
        static void DrapeCorsetBack(Design D, Pose P)
        {
            float YT(float x) => -36.9f + 0.15f * Sq(x / 4f);
            float YB(float x) => Lerp(-26.4f, -28.0f, Mathf.Pow(Cl01(Mathf.Abs(x) / 6.2f), 0.7f));
            Part(-9f, -37.6f, 9f, -25f, (x, y) => { if (y < YT(x) || y > YB(x)) return -1f; float h = CorsetH(x, y); return h > 0f ? h + 7f : h; }, info =>
            {
                float lx = info.Lx, ly = info.Ly; bool seam = Mathf.Abs(Mathf.Sin(lx * 1.3f + Mathf.PI / 2f)) < 0.1f;
                if (ly < YT(lx) + 0.35f || ly > YB(lx) - 0.35f) return D.CorsetL.At(0.9f);
                if (seam && Mathf.Abs(lx) > 0.4f) return Mix(LeatherTone(D, info), D.CorsetL[1], 0.35f);
                return LeatherTone(D, info);
            }, 2.4f);
        }
        static void DrapeCollarBack(Design D, Pose P)
        {
            float op = Mathf.Min(1f, D.Sheer + 0.15f);
            Part(-3.6f, -48.2f, 3.6f, -44f, (x, y) =>
            {
                if (y < -47.4f || y > -44.4f + 0.25f * x * x / 4f) return -1f;
                float w = Lerp(2.15f, 2.85f, Sm((y + 47.6f) / 2.2f)), e = w - Mathf.Abs(x); if (e < 0f) return e;
                return 2.4f * Mathf.Sqrt(Mathf.Max(0f, 1f - Sq(x / w))) + 8.6f + 0.45f * Mathf.Sin(y * 3.2f + x * 0.8f) + Mathf.Min(e, 0.5f);
            }, info => SheerTone(D, info, LinenTone(D, info, -0.02f), op, Vector4.zero), 2.7f, noContact: true);
        }
    }
}
