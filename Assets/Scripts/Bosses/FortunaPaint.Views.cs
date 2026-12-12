using System;
using UnityEngine;

namespace Convergence.Bosses
{
    public static partial class FortunaPainter
    {
        // ------------------------------------------------------------------ her other views (views.js, side.js; rounds 26-41, the
        // walk rounds 42-43). Drawn in her own coordinates and turned on screen by MirX, so the light stays on the screen's
        // upper left. Right: facing right, her RIGHT (human) side toward us. Left: facing left, the cat half. Back: her right on
        // the screen's right. Used while she walks (the user's call): face on at the table, turned as she moves.

        /// <summary>The whole figure in one view, one moment (the mock's figureView). Face on is <see cref="PaintFront"/>.</summary>
        public static Plane PaintView(Design D, Pose P0, View view)
        {
            if (view == View.Front) return PaintFront(D, P0);
            var P = Stand(P0, view);
            Begin(P);
            Owner = 0;
            float m = view == View.Back || view == View.Left ? -1f : 1f;
            MirX = m;
            _viewNoHole = true;
            try { Shadow(); if (view == View.Back) BackView(D, P); else SideView(D, P, view == View.Right ? -1 : 1); }
            finally { MirX = 1f; WarpOn = true; _viewNoHole = false; }
            MirX = m; var o = Finish(); MirX = 1f;
            return o;
        }

        static void TailAt(Design D, Pose P, float tailX, float tailY, bool flip)
        {
            bool bw = WarpOn; var pts = TailPts(P, tailX, tailY, flip); WarpOn = false; TailDraw(D, P, pts); WarpOn = bw;
        }
        static void NoWarp(Action a) { bool bw = WarpOn; WarpOn = false; try { a(); } finally { WarpOn = bw; } }

        // ------------------------------------------------------------------ from behind (the Court; the shared pieces)

        static void BackView(Design D, Pose P)
        {
            if (D.IsMail) { BackViewMail(D, P); return; }
            if (D.IsDrape) { BackViewDrape(D, P); return; }
            LegsBack(D, P);   // what fell lies in the room as its own pieces: not drawn with her in the turned views
            TorsoBack(D, P);
            BriefBack(D, P);
            NoWarp(() => ArmsBack(D, P));
            TailAt(D, P, 0f, -27.6f, false);
            CollarBack(D, P);
            if (!D.NoCape && P.CapeDrop <= 0f) Cape(D, P);
            for (int s = -1; s <= 1; s += 2) if (!IsOff(P, s < 0 ? "plR" : "plL")) Pauldron(D, P, s);
            HeadBack(D, P);
        }

        static Vector3[] BackLegTube(Pose P, int i)
        {
            Vector2 h = P.Hip[i], k = P.Knee[i], f = P.Foot[i]; var T = new Vector3[15];
            for (int j = 0; j <= 6; j++) { float u = j / 6f; T[j] = V3(Lerp(h.x, k.x, u), Lerp(h.y, k.y, u), (Lerp(3.6f, 2.1f, u) + Mathf.Sin(u * Mathf.PI) * 0.25f) * Limb); }
            for (int j = 1; j <= 8; j++) { float u = j / 8f; T[6 + j] = V3(Lerp(k.x, f.x, u), Lerp(k.y, f.y, u), (1.9f + Mathf.Sin(Cl01(u * 1.4f) * Mathf.PI) * 0.75f - u * 0.95f) * Limb); }   // the calf, fuller from behind
            return T;
        }
        static void LegsBack(Design D, Pose P)
        {
            for (int i = 0; i < 2; i++)
            {
                int ii = i; Vector2 k = P.Knee[i], f = P.Foot[i];
                bool legOff = IsOff(P, i == 1 ? "legL" : "legR");
                Tube(Body, BackLegTube(P, i), (info, q) =>
                {
                    float ly = info.Ly;
                    if (!legOff && ly > Boot + (Fl((info.Lx - LegAt(ii, P, Boot)) * 1.6f) % 2 != 0 ? 0.5f : 0f))
                    {
                        var c = PlateTone(D, info, 0.04f);
                        if (ly > k.y + 1.5f && Mathf.Abs(((ly - k.y) % 3.2f) - 0.1f) < 0.18f) c = D.Plate.At(0.95f);
                        if (Mathf.Abs(q.V) < 0.09f && ly > k.y - 1f) c = D.Plate.At(0.9f);   // the seam down the back of the boot
                        if (D.GoldTrim && ly > Boot && ly < Boot + 0.7f) c = GoldTone(D, info, 0.1f);
                        if (Mathf.Abs(ly - k.y) < 1.1f && Mathf.Abs(q.V) < 0.55f) c = D.Plate.At(0.85f - (Mathf.Abs(((ly - k.y) * 2.2f) % 1f) < 0.2f ? 0f : 0.2f));   // the folded lames behind the knee
                        return c;
                    }
                    return SkinTone(D, info, 0.04f);
                });
                float bx = LegAt(i, P, -20.8f), bw = LegW(i, P, -20.8f) + 0.2f;
                Line(Body, Pts(bx - bw, -20.8f, bx + bw, -20.8f), 2.2f, (u, sx, sy) => sy < -0.3f ? GarterHi : sy > 0.4f ? GarterLo : GarterMid);
                FillEll(Body, f.x, f.y + 0.4f, 1.25f, 1.0f, (u, v) => D.Plate.At(Cl01(0.4f + (u + v) * 0.28f)));   // the heel, its point away from us
            }
        }

        static readonly Color SeatFold = SkinR.At(0.9f), Cleft = SkinR.At(0.95f);
        static void TorsoBack(Design D, Pose P)
        {
            Part(-10f, -48f, 10f, -22.5f, (x, y) =>
            {
                float hw = Prof(y); if (y < -47.2f || y > -24.4f + 0.5f * Sq(Mathf.Abs(x) / hw)) return -1f;
                float e = hw - Mathf.Abs(x); if (e < 0f) return e;
                float r = x / hw, ax = Mathf.Abs(x);
                float h = 3.2f * Mathf.Sqrt(Mathf.Max(0f, 1f - r * r)) + 0.4f;
                h -= 0.42f * Exp(-Sq(x / 0.5f)) * Sm((y + 45f) / 3f) * (0.6f + 0.4f * Sm((y + 36f) / 6f));   // the spine's groove
                h += 0.5f * Exp(-Sq((ax - 2.5f) / 1.3f) - Sq((y + 40.6f) / 2.0f));   // the shoulder blades
                h -= 0.22f * Exp(-Sq((ax - 1.25f) / 0.38f) - Sq((y + 26.6f) / 0.42f));   // the dimples of the lower back
                if (y < -42f) h += 0.3f * Exp(-Sq((ax - 4.4f) / 1.2f) - Sq((y + 44.2f) / 1.1f));   // the tops of the shoulders
                return h;
            }, info => SkinTone(D, info, 0.02f), 2.4f);
            for (int s = -1; s <= 1; s += 2)
            {   // the seat: two rounds under the waist, the fold under each, the cleft between
                float ss = s, cx = s * 2.55f * Hp; const float cy = -24.0f, rt = 3.0f, rb = 2.9f; float rx = 3.25f * Hp;
                Part(cx - rx - 0.5f, cy - rt - 0.5f, cx + rx + 0.5f, cy + rb + 0.5f, (x, y) =>
                {
                    if (x * ss < 0.08f) return -1f;
                    float u = (x - cx) / rx, v = (y - cy) / (y < cy ? rt : rb), d = u * u + v * v; if (d > 1f) return -(Mathf.Sqrt(d) - 1f) * 2f;
                    return 3.0f * Mathf.Sqrt(1f - d) + 3.0f;
                }, info => SkinTone(D, info, 0.02f), 2.4f);
                var fold = new Vector2[7];
                for (int k = 0; k <= 6; k++) { float u = -0.15f + k * 0.17f; fold[k] = V(cx + s * u * rx * 0.9f, cy + rb * Mathf.Sqrt(Mathf.Max(0f, 1f - u * u)) * 0.92f); }
                Pl(Body, fold, SeatFold, 0.7f);
            }
            Pl(Body, Pts(0f, -24.6f, 0f, -21.4f), Cleft, 0.85f);
        }
        static void BriefBack(Design D, Pose P)
        {
            var br = Pts(-5.5f * Hp, -26.3f, 5.5f * Hp, -26.3f, 3.0f, -25.0f, 0.9f, -22.4f, -0.9f, -22.4f, -3.0f, -25.0f);
            Part(PolyBox(br), (x, y) => Up(Pillow(PolySd(br, x, y), 0.8f, 1f), 5.4f + 0.9f * Mathf.Sqrt(Mathf.Max(0f, 1f - Sq((Mathf.Abs(x) - 2.45f) / 3f)))),
                info => info.Ly < -25.8f ? GoldTone(D, info, 0.04f) : LinenTone(D, info, 0.04f), 2f);
            for (int s = -1; s <= 1; s += 2) Line(Body, Pts(s * 5.6f * Hp, -26.3f, s * 6.3f * Hp, -28.4f), 1.6f, () => D.Gold[2]);
        }
        /// <summary>The arms from behind: the same arms; the pauldrons go on after the cape; under the cape, no deck in sight.</summary>
        static void ArmsBack(Design D, Pose P)
        {
            const float ly = -28.5f;
            float hp = Sm(P.Hand), rz = Sm(P.Raise);
            var handR = V(Lerp(-8.6f * Wa, -6.4f, hp), Lerp(ly, -56.2f, hp));
            var handL = V(Lerp(8.6f * Wa, 7.6f, rz), Lerp(ly - 1f, -57.5f, rz));
            bool caped = !D.NoCape && P.CapeDrop <= 0f, cardKeep = _noCard;
            _noPauldron = true; _noCard = caped;
            try { Arm(D, P, -1, V(-7.4f * Sh, -43.5f), handR, hp < 0.2f, 0f, 0f); Arm(D, P, 1, V(7.4f * Sh, -43.5f), handL, false, P.Claws, rz); }
            finally { _noPauldron = false; _noCard = cardKeep; }
        }
        /// <summary>The broad collar from behind: a narrower band round the neck, its counterweight (a menat) down the spine.</summary>
        static void CollarBack(Design D, Pose P)
        {
            Part(-6.5f, -48.6f, 6.5f, -42.5f, (x, y) =>
            {
                float d = Hyp(x, (y + 47.6f) * 1.18f); if (d < 2.2f || d > 4.9f || y > -42.8f || Mathf.Abs(x) > Prof(y) + 0.4f) return -1f;
                if (d > 4.3f) { int k = Fl(Mathf.Atan2(y + 47.6f, x) * 14f / Mathf.PI); if (((k + 40) % 2) != 0) return -1f; }
                float ring = (d - 2.2f) / 0.7f, f = ring - Mathf.Floor(ring);
                return 7.6f + 0.35f * Mathf.Sin(f * Mathf.PI) + 1.2f * Mathf.Sqrt(Mathf.Max(0f, 1f - Sq(x / 6f)));
            }, info =>
            {
                float d = Hyp(info.Lx, (info.Ly + 47.6f) * 1.18f); int k = Fl((d - 2.2f) / 0.7f);
                if (d > 4.3f) return GoldTone(D, info, 0.1f);
                switch (((k % 4) + 4) % 4) { case 0: return GoldTone(D, info); case 1: return Tone(Lapis, info, 0f, 0.6f, 20f); case 2: return Tone(Turq, info, 0f, 0.6f, 20f); default: return Tone(Carn, info, 0f, 0.6f, 20f); }
            }, 2f);
            if (!D.NoCape && P.CapeDrop <= 0f) return;   // the menat lies under the cape
            Stroke(Body, Pts(0f, -43.2f, 0f, -40.4f), 0.32f, (u, sx, sy) => D.Gold.At(sx < 0f ? 0.3f : 0.6f));
            var M = Pts(-0.7f, -40.4f, 0.7f, -40.4f, 0.55f, -38.6f, 1.35f, -37.6f, 1.1f, -36.0f, 0f, -35.4f, -1.1f, -36.0f, -1.35f, -37.6f, -0.55f, -38.6f);
            Part(PolyBox(M), (x, y) => Up(Pillow(PolySd(M, x, y), 0.6f, 0.9f), 7.2f), info => Hyp(info.Lx, info.Ly + 36.9f) < 0.55f ? Tone(Lapis, info, 0f, 0.6f, 20f) : GoldTone(D, info), 1.6f);
        }

        static readonly Vector2[] BackCrown = Pts(-5.85f, -56.4f, -5.2f, -57.9f, -4.1f, -59.0f, -2.4f, -59.65f, 0f, -59.9f, 2.4f, -59.65f, 4.1f, -59.0f, 5.2f, -57.9f,
            5.85f, -56.4f, 6.2f, -53.5f, 6.1f, -50.4f, 5.8f, -47.6f, 5.2f, -46.8f, -5.2f, -46.8f, -5.8f, -47.6f, -6.1f, -50.4f, -6.2f, -53.5f);
        static readonly Color BackBandTint = Rgb(255, 220, 220);
        /// <summary>The head from behind: the mask's back above the crown, the ears' backs, the bob over all, the band round the back.</summary>
        static void HeadBack(Design D, Pose P)
        {
            Tube(Body, new[] { V3(0f, -45.5f, 1.7f), V3(0f, -49.5f, 1.55f) }, (info, q) => SkinTone(D, info, 0.16f));
            const float cx = 0f, cy = -60.6f, size = 2.55f;
            Part(cx - size - 0.3f, cy - size - 0.3f, cx + size + 0.3f, cy + size + 0.3f, (x, y) =>
            {
                float u = (x - cx) / size, v = (y - cy) / size, d = u * u + v * v * 1.1f; if (d > 1f) return -(Mathf.Sqrt(d) - 1f) * 3f;
                return 1.0f * Mathf.Sqrt(1f - d) + 6f;
            }, info => Mathf.Abs(info.Lx - cx) < 0.18f ? D.Gold[2] : Tone(PorcD, info, 0.05f, 0.6f, 20f), 1.2f);
            for (int s = -1; s <= 1; s += 2)
            {   // the ears from behind: all fur
                float e = s > 0 && P.Tell == Tell.Ear ? P.EarK : 0f; var tip = V(s * Lerp(4.8f, 8.9f, e), Lerp(-62.4f, -57.6f, e));
                var E = new[] { V(s * 1.6f, Lerp(-56.3f, -56.9f, e)), V(s * Lerp(5.7f, 5.2f, e), Lerp(-54.9f, -55.0f, e)), tip };
                Part(PolyBox(E), (x, y) => Pillow(PolySd(E, x, y), 1.4f, 1.6f), info => FurTone(D, info, 0.06f, 0f), 1.4f);
                if (e > 0.5f) Glint(Front, tip.x - 0.6f * s, tip.y - 0.3f, 1f, 5);
            }
            var shape = BackCrown;   // the bob from behind: a round back of the head, the strands falling to a blunt cut at the nape
            Part(PolyBox(shape), (x, y) =>
            {
                float sd = PolySd(shape, x, y); if (sd > 0f) return -sd;
                float u = x / 6.3f, v = (y + 51.5f) / 8.6f, dome = Mathf.Sqrt(Mathf.Max(0f, 1f - u * u * 0.9f - (y < -51.5f ? v * v : 0f)));
                return 6.4f + 3.2f * dome * Mathf.Min(1f, -sd / 0.8f) + 0.1f * Mathf.Sin(x * 3.1f + Vn(x, y * 0.2f, 6) * 2f);
            }, info =>
            {
                float lx = info.Lx, ly = info.Ly, str = Mathf.Sin(lx * 3.4f + Vn(lx * 1.2f, ly * 0.15f, 4) * 2.2f);
                var c = FurTone(D, info, 0.06f + str * 0.06f, Mathf.PI / 2f);
                float sh = Exp(-Sq((ly + 56.6f + 0.045f * lx * lx) / 0.6f)) * (lx < 1.5f ? 1f : 0.45f);
                if (sh > 0.1f) c = Mix(c, D.Sheen, sh * 0.45f);
                if (ly > -47.4f) c = Mix(c, D.Fur.At(0.9f), 0.4f);   // the blunt ends, tucked in shadow
                return c;
            }, 1.6f);
            if (P.Fall > 0f) return;
            // the band round the back of her head: up from the knot at her cat-side temple to the human temple
            float slip = P.Slip; const float BW = 1.3f;
            float Yc(float x) => Lerp(-53.2f, -58.4f, Sm((6.4f - x) / 12.8f)) + slip * 1.6f * Sm((x + 2.4f) / 8.8f);
            Part(-6.9f, -60f, 7.2f, -50.5f, (x, y) =>
            {
                if (x < -6.4f || x > 6.9f) return -1f;
                float d = Mathf.Abs(y - Yc(x)); if (d > BW) return -(d - BW) * 2f;
                return 9.4f + 0.5f * Mathf.Cos(d / BW * Mathf.PI / 2f) + 1.4f * Mathf.Sqrt(Mathf.Max(0f, 1f - Sq(x / 7f)));
            }, info => Tone(Crim, info, 0.02f, 0.3f, 10f, BackBandTint), 1.6f);
            float kx = 6.6f, ky = -53.0f + slip * 1.6f;
            FillEll(Body, kx, ky, 1.15f, 0.95f, (u, v) => Crim.At(Cl01(0.3f + (u + v) * 0.3f)));
            for (int j = 0; j < 2; j++)
            {
                var tp = new Vector2[8];
                for (int i = 0; i <= 7; i++) tp[i] = V(kx + 0.2f + i * 0.32f - j * 0.9f, ky + 0.8f + i * 1.05f + Mathf.Sin(P.T * 3f + i * 0.7f + j * 1.6f) * i * 0.18f + j * 0.5f);
                Stroke(Body, tp, u => Lerp(1.6f, 1.0f, u), (u, sx, sy) => Crim.At(u > 0.86f ? 0.8f : sx > 0f ? 0.55f : 0.3f));
            }
        }

        // ------------------------------------------------------------------ the profile (the Court; the shared pieces). s = -1: her
        // RIGHT (human) side toward us; s = 1: her LEFT (cat). Drawn facing +x; MirX turns it to face left.

        static readonly float[] ProfYs = { -47.2f, -46, -45, -44, -42, -40, -38, -36, -34, -32, -30, -28, -26, -24, -22.4f, -21.2f };
        static readonly float[] ProfF = { 1.5f, 1.8f, 2.3f, 2.65f, 2.95f, 3.05f, 3.0f, 2.85f, 2.55f, 2.3f, 2.4f, 2.75f, 2.95f, 2.85f, 2.35f, 1.9f };
        static readonly float[] ProfB = { -1.5f, -1.95f, -2.6f, -2.95f, -3.05f, -2.95f, -2.75f, -2.4f, -2.0f, -1.7f, -1.85f, -2.6f, -3.6f, -4.05f, -3.4f, -2.6f };
        static float ProfAt(float[] T, float y)
        {
            if (y <= ProfYs[0]) return T[0];
            for (int i = 1; i < ProfYs.Length; i++) if (y <= ProfYs[i]) return Lerp(T[i - 1], T[i], (y - ProfYs[i - 1]) / (ProfYs[i] - ProfYs[i - 1]));
            return T[T.Length - 1];
        }
        /// <summary>The elbow behind (a profile arm bends back at the elbow).</summary>
        static Vector2 IkBack(Vector2 a, Vector2 b, float l1, float l2)
        {
            float dx = b.x - a.x, dy = b.y - a.y, m = Hyp(dx, dy), reach = l1 + l2 - 0.01f;
            if (m > reach) { b = V(a.x + dx / m * reach, a.y + dy / m * reach); dx = b.x - a.x; dy = b.y - a.y; m = reach; }
            float ca = (l1 * l1 + m * m - l2 * l2) / (2f * l1 * m), bs = Mathf.Atan2(dy, dx), o = Mathf.Acos(Cl(ca, -1f, 1f));
            var e1 = V(a.x + Mathf.Cos(bs + o) * l1, a.y + Mathf.Sin(bs + o) * l1); var e2 = V(a.x + Mathf.Cos(bs - o) * l1, a.y + Mathf.Sin(bs - o) * l1);
            return e1.x < e2.x ? e1 : e2;
        }
        // the bust in profile (bust.js): how far it stands off the chest, the skin's height over chest and bust, its crease
        static float BustSideP(float y, float jy = 0f) => BustP * BustQ(y - jy, BustYT, BustYN, BustYF);
        static float ChestSideH(float x, float y, float jy = 0f)
        {
            float f0 = ProfAt(ProfF, y), b = ProfAt(ProfB, y), p = BustSideP(y, jy), f = f0 + p;
            if (x > f) return -(x - f) * 2f; if (x < b) return -(b - x) * 2f;
            float m = (f0 + b) / 2f, hw = (f0 - b) / 2f, r = (x - m) / hw;
            float torsoH = 3.0f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Min(1f, r * r))) + 0.4f;
            if (p < 0.03f) return torsoH;
            float xc = f0 + p / 2f - 0.5f, bw = p / 2f + 0.9f, v = (x - xc) / bw, q = BustQ(y - jy, BustYT, BustYN, BustYF);
            return Mathf.Max(torsoH, 2.2f + (1.4f + 0.9f * BZ) * Mathf.Sqrt(Mathf.Max(0f, 1f - v * v)) * Mathf.Pow(q, 0.35f));
        }
        static float BustSideCrease(float x, float y, float jy = 0f)
        {
            float f0 = ProfAt(ProfF, y), yF = BustYF + jy;
            return 0.35f * Exp(-Sq((y - yF + 0.1f) / 0.3f)) * Exp(-Sq((x - f0 - 0.2f) / 0.9f)) + 0.22f * Sm((y - BustYN - jy) / (BustYF - BustYN)) * (x > f0 - 0.3f ? 1f : 0f) * (y < yF ? 1f : 0f);
        }

        const float SideW = 1.25f;   // round 28: the profile body drawn 1.25x deeper; the head and the tail's curl keep their shape
        static float _sg;
        static void Wide() => MirX = _sg * SideW;
        static void Plain() => MirX = _sg;
        static void SideView(Design D, Pose P, int s)
        {
            if (D.IsMail) { SideViewMail(D, P, s); return; }
            if (D.IsDrape) { SideViewDrape(D, P, s); return; }
            bool human = s < 0; _sg = Mathf.Sign(MirX);
            bool capeOn = !D.NoCape && P.CapeDrop <= 0f;
            // the tail leaves her CAT hip: facing right the far hip (showing past the cape's back edge), facing left the near one
            void TailSide() { Plain(); TailAt(D, P, (human ? -0.9f : -0.3f) * SideW, -25.4f, true); Wide(); }
            Wide();
            NoWarp(() => ArmSide(D, P, false, s));
            LegSide(D, P, false, s);
            if (human) TailSide();
            LegSide(D, P, true, s);
            TorsoSide(D, P, s);
            BriefSide(D, P, s);
            if (capeOn) CapeSide(D, P);
            if (!human) TailSide();
            CupsSideBZ(D, P, s);
            CollarSide(D, P, s);
            Plain(); HeadSide(D, P, s); Wide();
            if (!P.Bikini) PanelSide(D, P);
            NoWarp(() => ArmSide(D, P, true, s));
            Plain();
        }

        static void CapeSide(Design D, Pose P)
        {
            float Bk(float y) => Lerp(-2.9f, -9.8f, Mathf.Pow(Cl01((y + 44.5f) / 43f), 0.9f)) - 0.5f * Exp(-Sq((y + 40f) / 3f));
            float FrontE(float y) => Lerp(0.4f, -0.6f, Cl01((y + 44.5f) / 43f));
            Part(-11f, -45.5f, 1.5f, 0f, (x, y) =>
            {
                float hb = CapeHem(x * 1.4f); if (y > hb || y < -44.6f) return -1f;
                float b = Bk(y), f = FrontE(y); if (x < b) return -(b - x) * 2f; if (x > f) return -(x - f) * 2f;
                float u = (x - b) / (f - b);
                return 1.4f + 1.6f * Mathf.Sin(u * Mathf.PI * 0.5f + 0.3f) + 0.35f * Mathf.Abs(Mathf.Sin((x - y * 0.06f) * 1.5f));
            }, info =>
            {
                float lx = info.Lx, ly = info.Ly, hb = CapeHem(lx * 1.4f);
                if (ly > hb - 0.9f) return GoldTone(D, info, 0.05f);
                if (ly > hb - 2.2f) return Ribbon(D, info);
                if (ly > hb - 2.7f) return GoldTone(D, info, 0.2f);
                if (lx - Bk(ly) < 0.4f || FrontE(ly) - lx < 0.5f) return Ribbon(D, info);
                return LinenTone(D, info, 0.1f);
            }, 2.2f);
        }

        /// <summary>A profile leg's standing (or walking) bones: hip, knee, ankle x, and the tube.</summary>
        static void SideLegBones(Pose P, int i, out WalkLeg? W, out float hx, out float kx, out float ax, out float ky, out float ay)
        {
            bool fwd = i == 1;   // her left (cat) leg steps forward, the knee eased; her right carries the weight
            W = WalkLegOf(P, i);
            if (W != null) { var w = W.Value; hx = w.Hx; kx = w.Kx; ax = w.Ax; ky = w.Ky; ay = w.Ay; return; }
            hx = fwd ? 0.85f : -0.05f; kx = fwd ? 2.7f : 0.0f; ax = fwd ? 2.1f : -1.3f; ky = -13.2f; ay = -2.4f;
        }
        static Vector3[] SideLegTube(WalkLeg? W, float hx, float kx, float ax, float r0)
        {
            if (W != null) return SideChain(W.Value);
            return new[] { V3(hx, -24.2f, r0), V3(Lerp(hx, kx, 0.45f) + 0.4f, -19.5f, 2.4f * Limb), V3(kx + 0.1f, -13.2f, 1.6f * Limb), V3(kx - 0.35f, -10.2f, 1.85f * Limb), V3(ax, -5.5f, 1.2f * Limb), V3(ax - 0.1f, -2.4f, 0.85f * Limb) };
        }
        /// <summary>A leg from the side: the thigh's front fuller, the calf behind; the plated boot, the knee cop, the sabaton.</summary>
        static void LegSide(Design D, Pose P, bool near, int s)
        {
            float dk = near ? 0f : 0.14f; int i = (near ? s < 0 : s > 0) ? 0 : 1;
            SideLegBones(P, i, out var W, out float hx, out float kx, out float ax, out float ky, out _);
            bool legOff = IsOff(P, i == 1 ? "legL" : "legR");
            Tube(Body, SideLegTube(W, hx, kx, ax, 3.6f * Limb), (info, q) =>
            {
                float ly = info.Ly;
                if (!legOff && ly > Boot)
                {
                    var c = PlateTone(D, info, 0.04f + dk);
                    if (ly > -11.6f && Mathf.Abs(((ly + 11.6f) % 3.2f) - 0.1f) < 0.18f) c = D.Plate.At(0.95f);
                    if (D.GoldTrim && ly > Boot && ly < Boot + 0.7f) c = GoldTone(D, info, 0.1f + dk);
                    return c;
                }
                return SkinTone(D, info, 0.04f + dk);
            });
            // the garter, its buckle on the outside of the thigh (toward us on the near leg)
            var GB = W != null ? ThighBand(W.Value, -20.8f) : null;
            float gc = GB != null ? GB[2].x : Lerp(hx, Lerp(hx, kx, 0.45f) + 0.4f, 0.72f), gx0 = gc - 2.4f * Limb - 0.2f, gx1 = gc + 2.4f * Limb + 0.2f;
            Line(Body, GB != null ? new[] { GB[0], GB[1] } : Pts(gx0 + 0.1f, -20.5f, gx1, -21.0f), 2.2f, (u, sx, sy) => Mix(sy < -0.3f ? GarterHi : sy > 0.4f ? GarterLo : GarterMid, Black, dk * 2f));
            if (near) FillEll(Body, gc - 0.15f, GB != null ? GB[2].y : -20.8f, 0.5f, 0.42f, (u, v) => u + v < 0f ? D.Gold[1] : D.Gold[3]);
            float cx = kx + 0.1f + 1.25f * Limb, cy = ky;
            var cop = CopXf(Pts(cx - 0.5f, cy - 3.4f, cx + 0.7f, cy - 0.8f, cx + 0.55f, cy + 2.1f, cx - 0.2f, cy + 2.4f, cx - 0.9f, cy + 0.2f), W);
            if (!legOff) Part(PolyBox(cop), (x, y) => Up(Pillow(PolySd(cop, x, y), 1.0f, 1.4f), 4.5f), info => PlateTone(D, info, -0.02f + dk), 1.6f);
            float fx = ax - 0.1f;
            var fp = FootXf(Pts(fx - 1.15f, -2.6f, fx + 0.75f, -2.9f, fx + 1.6f, -1.6f, fx + 3.7f, -0.35f, fx + 3.9f, 0.05f, fx + 1.2f, 0.3f, fx - 1.25f, 0.25f), W);
            Part(PolyBox(fp), (x, y) => Up(Pillow(PolySd(fp, x, y), 0.8f, 1.1f), 4f), info => PlateTone(D, info, 0.06f + dk), 1.6f);
        }
        static readonly Color Black = new(0f, 0f, 0f, 1f);

        static void TorsoSide(Design D, Pose P, int s)
        {
            float jy = P.JigOf(s).y;
            Part(-5f, -48f, 7.6f, -21f, (x, y) =>
            {
                if (y < -47.2f) return -1f;
                float f0 = ProfAt(ProfF, y), p = BustSideP(y, jy), f = f0 + p, b = ProfAt(ProfB, y), bot = -21.6f + 0.9f * Sm((x - 0.3f) / 2.6f) - 0.7f * Sm((-x - 1.2f) / 2.4f);
                if (y > bot) return -(y - bot) * 2f;
                if (x > f) return -(x - f) * 2f; if (x < b) return -(b - x) * 2f;
                float m = (f0 + b) / 2f, hw = (f0 - b) / 2f, r = (x - m) / hw;
                float h = 3.0f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Min(1f, r * r))) + 0.4f;
                if (p > 0.03f) h = Mathf.Max(h, ChestSideH(x, y, jy));   // round 33: the bust is part of her body
                h += 0.35f * Exp(-Sq((x + 1.9f) / 1.3f) - Sq((y + 40.8f) / 2.2f));   // the shoulder blade
                h -= 0.25f * Exp(-Sq((y + 31.5f) / 2f) - Sq((x - 0.3f) / 1.4f));   // the waist's hollow
                h += 0.5f * Exp(-Sq((x + 2.3f) / 1.6f) - Sq((y + 24.2f) / 2.3f));  // the seat
                return h;
            }, info => SkinTone(D, info, 0.02f + BustSideCrease(info.Lx, info.Ly, jy)), 2.2f);
            Pl(Body, Pts(-3.5f, -22.6f, -2.6f, -21.7f, -1.4f, -21.4f), SeatFold, 0.7f);   // the fold under the seat
        }
        static void BriefSide(Design D, Pose P, int s)
        {
            var fr = Pts(1.7f, -26.5f, 3.0f, -26.4f, 2.45f, -22.9f, 1.0f, -21.9f);
            Part(PolyBox(fr), (x, y) => Up(Pillow(PolySd(fr, x, y), 0.6f, 0.8f), 5.2f), info => info.Ly < -25.9f ? GoldTone(D, info, 0.04f) : LinenTone(D, info, 0.04f), 2f);
            var bk = Pts(-3.7f, -26.4f, -2.2f, -26.4f, -1.6f, -23.2f, -3.4f, -23.6f);
            Part(PolyBox(bk), (x, y) => Up(Pillow(PolySd(bk, x, y), 0.6f, 0.8f), 5.2f), info => info.Ly < -25.9f ? GoldTone(D, info, 0.04f) : LinenTone(D, info, 0.08f), 2f);
            Line(Body, Pts(2.0f, -26.4f, 0.2f, -28.2f, -2.4f, -26.4f), 1.6f, () => D.Gold[2]);
        }
        static void PanelSide(Design D, Pose P)
        {
            float pend = Lerp(-3.5f, -11f, P.Tear > 0f ? P.Tear : P.Tatter);
            float XAt(float y) => 2.85f + (y + 25.5f) * 0.028f;
            Part(1.5f, -26f, 4.5f, pend + 0.5f, (x, y) =>
            {
                if (y < -25.6f || y > pend) return -1f;
                float e = 0.42f - Mathf.Abs(x - XAt(y)); if (e < 0f) return e * 2f;
                return 6f + e * 2f;
            }, info =>
            {
                float ly = info.Ly;
                if (ly > -7f && ly < -5.6f) return Ribbon(D, info);
                if (ly >= -5.6f && ly < -5f) return GoldTone(D, info);
                return info.Lx > XAt(ly) + 0.3f ? Ribbon(D, info) : LinenTone(D, info, 0.08f);
            }, 2f);
        }
        /// <summary>The Court in profile: the cup over the bust's lower part, its top edge rising toward the arm; the underband; the strap.</summary>
        static void CupsSideBZ(Design D, Pose P, int s)
        {
            float jy = P.JigOf(s).y, yN = BustYN + jy, yF = BustYF + jy;
            float apex = ProfAt(ProfF, yN) + BustP;
            float YTop(float x) => yN - 1.9f - (apex - x) * 0.32f;
            float Edge(float x, float y) { float f0 = ProfAt(ProfF, y); if (x < f0 - 0.9f) return -1f; return Mathf.Min(Mathf.Min(y - YTop(x), yF + 0.05f - y), x - (f0 - 0.9f)); }
            Part(0.5f, BustYT, 7.6f, yF + 0.6f, (x, y) => { float e = Edge(x, y), hS = ChestSideH(x, y, jy); if (e <= 0f || hS <= -0.3f) return -1f; return Mathf.Max(0f, hS) + 0.4f + Mathf.Min(e, 0.3f); }, info =>
            {
                if (Edge(info.Lx, info.Ly) < 0.4f || ChestSideH(info.Lx, info.Ly, jy) < 0.6f) return GoldTone(D, info, info.Ly > yN ? 0.12f : 0.04f);
                var c = LinenTone(D, info);
                if (D.Pleats > 0f && Mathf.Abs(Mathf.Sin((info.Lx * 0.7f + info.Ly) * 3.4f)) < 0.15f) c = Mix(c, D.Linen.At(0.6f), 0.25f);
                return c;
            }, 1.8f, noContact: true);
            float yc = BustYF + 0.25f + jy * 0.6f;   // the underband round her ribs
            Part(-3.4f, yc - 0.8f, 3.6f, yc + 0.8f, (x, y) => { float f = ProfAt(ProfF, y) + 0.15f, b = ProfAt(ProfB, y) - 0.15f; if (Mathf.Abs(y - yc) > 0.6f || x > f || x < b) return -1f; return 6.4f + 1.2f * Mathf.Sqrt(Mathf.Max(0f, 1f - Sq((x - (f + b) / 2f) / ((f - b) / 2f)))); },
                info => Mathf.Abs(info.Ly - yc) > 0.38f ? GoldTone(D, info, 0.1f) : LinenTone(D, info, 0.1f), 2f);
            Line(Body, Pts(apex - 1.2f, YTop(apex - 1.2f) + 0.2f, 1.2f, -44.6f), 2f, (u, sx, sy) => Mathf.Abs(sx) > 0.6f ? D.Gold[2] : D.Linen[1]);
        }
        static readonly Vector2[] CollarIn = Pts(-1.6f, -46.6f, 0.2f, -46.0f, 1.6f, -45.3f, 2.4f, -44.0f), CollarOut = Pts(3.5f, -41.2f, 2.6f, -42.6f, 1.0f, -43.7f, -1.0f, -44.3f, -2.9f, -44.7f);
        static Vector2[] _collarPoly;
        static float DistTo(Vector2[] L, float x, float y)
        {
            float d = 1e9f;
            for (int i = 0; i < L.Length - 1; i++) { var a = L[i]; var b = L[i + 1]; float vx = b.x - a.x, vy = b.y - a.y, t = Cl01(((x - a.x) * vx + (y - a.y) * vy) / (vx * vx + vy * vy)); d = Mathf.Min(d, Hyp(x - a.x - vx * t, y - a.y - vy * t)); }
            return d;
        }
        /// <summary>The broad collar from the side: rings from the neck out over the shoulder and down the chest.</summary>
        static void CollarSide(Design D, Pose P, int s)
        {
            if (_collarPoly == null) { _collarPoly = new Vector2[CollarIn.Length + CollarOut.Length]; CollarIn.CopyTo(_collarPoly, 0); CollarOut.CopyTo(_collarPoly, CollarIn.Length); }
            var poly = _collarPoly;
            Part(PolyBox(poly), (x, y) =>
            {
                float sd = PolySd(poly, x, y); if (sd > 0f) return -sd;
                float a = DistTo(CollarIn, x, y), w = a / (a + DistTo(CollarOut, x, y)), f = w * 6f - Mathf.Floor(w * 6f);
                if (w > 0.86f) { int k = Fl((x * 1.3f - y * 0.6f) * 1.6f); if (((k + 400) % 2) != 0) return -1f; }
                return 7.2f + 0.35f * Mathf.Sin(f * Mathf.PI) + Mathf.Min(1f, -sd / 0.5f) * 0.6f;
            }, info =>
            {
                float a = DistTo(CollarIn, info.Lx, info.Ly), w = a / (a + DistTo(CollarOut, info.Lx, info.Ly)); int k = Fl(w * 6f);
                if (w > 0.86f) return GoldTone(D, info, 0.1f);
                switch (k % 6) { case 0: case 4: return GoldTone(D, info); case 1: return Tone(Lapis, info, 0f, 0.6f, 20f); case 2: return GoldTone(D, info, -0.04f); case 3: return Tone(Turq, info, 0f, 0.6f, 20f); default: return Tone(Carn, info, 0f, 0.6f, 20f); }
            }, 2f);
        }

        /// <summary>An arm from the side: hanging from the shoulder, bent back at the elbow, the hand forward at her waist; walking, it swings.</summary>
        static void ArmSide(Design D, Pose P, bool near, int s)
        {
            int side = near ? s : -s; float dk = near ? 0f : 0.16f;
            var sh = near ? V(-0.2f, -43.6f) : V(0.3f, -43.9f); var hand = near ? V(4.3f, -30.6f) : V(4.9f, -31.6f);
            if (P.Asw != null) { float a = P.Asw[side < 0 ? 0 : 1]; hand = V(hand.x + a * WalkArm, hand.y - 0.5f * a * a); }   // swung against the leg
            float raise = side > 0 ? Sm(P.Raise) : Sm(P.Hand);
            var hd = side > 0 ? V(Lerp(hand.x, 3.2f, raise), Lerp(hand.y, -57.5f, raise)) : V(Lerp(hand.x, 3.6f, raise), Lerp(hand.y, -55.6f, raise));
            var el = IkBack(sh, hd, 8f, 7.6f);
            Tube(Body, new[] { V3(sh.x, sh.y, 2.0f * Limb), V3(Lerp(sh.x, el.x, 0.5f), Lerp(sh.y, el.y, 0.5f), 1.8f * Limb), V3(el.x, el.y, 1.45f * Limb), V3(Lerp(el.x, hd.x, 0.5f), Lerp(el.y, hd.y, 0.5f), 1.3f * Limb), V3(hd.x, hd.y, 1.05f * Limb) },
                (info, q) => SkinTone(D, info, 0.04f + dk));
            bool armOff = IsOff(P, side < 0 ? "armR" : "armL");
            void Seg(Vector2 a, Vector2 b, float r0, float r1, float n)
            {
                float len = Hyp(b.x - a.x, b.y - a.y);
                Tube(Body, new[] { V3(a.x, a.y, r0), V3(b.x, b.y, r1) }, (info, q) =>
                {
                    float t = q.S / len; var c = PlateTone(D, info, dk);
                    if (((t * n) % 1f) > 0.88f) c = D.Plate.At(0.97f);
                    if (D.GoldTrim && ((t * n) % 1f) < 0.1f && Mathf.Abs(q.V) > 0.2f) c = GoldTone(D, info, 0.15f + dk);
                    return c;
                });
            }
            if (!armOff) { Seg(sh, Lerp2(sh, el, 0.92f), 2.1f, 1.75f, 4f); Seg(Lerp2(el, hd, 0.08f), Lerp2(el, hd, 0.86f), 1.75f, 1.4f, 4f); }
            if (!armOff && D.Metal)
            {   // ref 1's gauntlet: a flared cuff over the wrist
                var c0 = Lerp2(el, hd, 0.6f); var c1 = Lerp2(el, hd, 0.88f); float cl = Hyp(c1.x - c0.x, c1.y - c0.y);
                Tube(Body, new[] { V3(c0.x, c0.y, 1.5f), V3(c1.x, c1.y, 1.85f) }, (info, q) => Mathf.Abs(q.V) > 0.8f || q.S > cl - 0.35f ? TrimTone(D, info, dk) : PlateTone(D, info, -0.04f + dk));
            }
            if (!armOff) FillEll(Body, el.x, el.y, 1.15f, 1.15f, (u, v) => D.Plate.At(Cl01(0.35f + dk + (u + v) * 0.3f - (u * u + v * v < 0.15f ? 0.25f : 0f))));
            bool plated = D.Accurate && !armOff; var handC = plated ? D.Plate : SkinR;   // ref 3: plated gauntlet hands
            FillEll(Body, hd.x, hd.y, 1.3f, 1.35f, (u, v) => handC.At(Cl01(0.45f + dk + (u + v) * 0.25f - (plated && u + v < -0.9f ? 0.35f : 0f))));
            for (int k = -1; k <= 1; k++) Dot(Body, hd.x + 1.0f, hd.y + k * 0.55f, handC.At(plated ? 0.95f : 0.2f + dk));   // the fingers, curled forward
            float clawK = side > 0 ? P.Claws : 0f;
            if (clawK > 0f)
                for (int k = -1; k <= 1; k++)
                    Line(Front, Pts(hd.x + 1.0f, hd.y + k * 0.6f, hd.x + 1.0f + 2.6f * clawK, hd.y + k * 0.6f - 0.5f, hd.x + 1.3f + 3.0f * clawK, hd.y + k * 0.6f - 0.1f), 1.4f, (u, sx, sy) => u > 0.55f ? White : ClawLo);
            if (near && side < 0 && !(P.Hand > 0.2f)) for (int k = 0; k < 3; k++) Card(D, hd.x + 0.9f + k * 0.3f, hd.y - 1.6f - k * 0.35f, false, 0.15f + k * 0.12f);   // the deck, fanned
            if (side > 0 && P.Tell == Tell.Sleeve && near) { var w = Lerp2(el, hd, 0.72f); Card(D, w.x, w.y - 1.3f, true, 0f); Glint(Front, w.x + 0.6f, w.y - 2.5f, 1f, 4); }
            if (near && !IsOff(P, side < 0 ? "plR" : "plL")) PauldronSide(D, P, side, dk);
        }
        static void PauldronSide(Design D, Pose P, int side, float dk)
        {
            if (D.Accurate) { BigPauldronSide(D, P, side, dk); return; }
            for (int k = 2; k >= 0; k--)
            {
                float cx = -0.35f + k * 0.08f, cy = -43.7f + k * 1.15f, rx = 2.55f - k * 0.15f; const float ry = 1.5f; int kk = k;
                Part(cx - rx - 0.3f, cy - ry - 0.3f, cx + rx + 0.3f, cy + ry * 0.6f + 0.3f, (x, y) =>
                {
                    float u = (x - cx) / rx, v = (y - cy) / ry, d = Hyp(u, v); if (y > cy + ry * 0.55f + 1e-4f) return -1f;   // the cut falls on a texel's centre: single floats tip it
                    return d > 1f ? -(d - 1f) * 2f : 1.6f * Mathf.Sqrt(1f - d * d) + 8.5f - kk * 0.4f;
                }, info => { float v = (info.Ly - cy) / ry; if (v > 0.38f) return D.GoldTrim ? GoldTone(D, info, 0.15f) : D.Plate.At(0.95f); return PlateTone(D, info, dk); }, 1.6f);
            }
            if (!D.NoSpikes)
                for (int k = 0; k < 2; k++)
                {
                    var a = V(k == 1 ? -1.3f : 0.5f, -44.9f + k * 0.5f); const float len = 2.4f; var b = V(a.x - 0.5f + k * -0.4f, a.y - len);
                    Tube(Body, new[] { V3(a.x, a.y, 0.6f), V3(Lerp(a.x, b.x, 0.6f), Lerp(a.y, b.y, 0.6f), 0.32f), V3(b.x, b.y, 0.06f) }, (info, q) => D.GoldTrim && info.Ly < b.y + 0.6f ? GoldTone(D, info) : PlateTone(D, info, -0.05f));
                }
        }
    }
}
