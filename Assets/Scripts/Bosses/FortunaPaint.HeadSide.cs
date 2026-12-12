using UnityEngine;

namespace Convergence.Bosses
{
    public static partial class FortunaPainter
    {
        // ------------------------------------------------------------------ the head from the side (side.js headSide, the signed-off
        // P2: the front's eye in profile, flat planes, the jaw softened by 1 - round 38). The face's silhouette is her middle line,
        // shared by both halves; the near half's colour and features: skin and the human eye, or fur, whiskers and the cat eye.

        const float HeadSoft = 1f;
        static float JawY(float x)
        {
            const float s = HeadSoft; float yA = -49.75f + 0.85f * s, yC = -47.65f + 0.18f * s, xC = 3.9f - 0.1f * s;
            float t = Cl01((xC - x) / (xC - 0.7f)); return yC + (yA - yC) * Mathf.Pow(t, 1f + s);
        }
        static Vector2[] _headP2;
        static Vector2[] HeadP2()
        {
            if (_headP2 != null) return _headP2;
            const float s = HeadSoft; float yA = -49.75f + 0.85f * s, xC = 3.9f - 0.1f * s;
            var L = new System.Collections.Generic.List<Vector2>(Pts(-2.4f, -47.6f, -4.6f, -50.2f, -5.1f, -53.4f, -4.4f, -56.6f, -2.6f, -58.7f, 0f, -59.5f, 2.5f, -58.9f, 3.8f, -57.4f, 4.3f, -55.7f, 4.45f, -54.7f, 4.25f, -54.0f,
                4.4f, -53.3f, 5.2f, -51.95f, 5.05f, -51.5f, 4.6f, -51.3f, 4.72f, -50.65f, 4.82f, -50.25f, 4.58f, -49.95f, 4.7f, -49.6f, 4.45f, -49.15f, 4.22f, -48.9f));
            L.AddRange(Pts(4.4f, -48.35f, 4.41f, -48.1f + 0.05f * s, 4.33f, -47.85f + 0.12f * s, 4.15f, -47.66f + 0.16f * s, 3.95f, -47.62f + 0.15f * s));   // the chin, rounded
            for (int k = 8; k >= 0; k--) { float x = 0.7f + (xC - 0.7f) * k / 8f; L.Add(V(x, JawY(x))); }
            L.Add(V(0.45f, yA - 0.2f * s)); L.Add(V(-0.3f, -50.4f));
            return _headP2 = L.ToArray();
        }
        static readonly Vector2[] CheekWedge = Pts(0.45f, -52.05f, 3.55f, -51.05f, 3.75f, -50.55f, 0.65f, -49.95f);
        static readonly Vector2[] MaskSide = Pts(2.0f, -63.4f, 2.9f, -62.8f, 3.6f, -60.8f, 3.45f, -58.9f, 2.7f, -57.9f, 1.75f, -58.3f, 2.15f, -60.6f, 1.5f, -62.9f);
        static readonly Color NoseTipHi = Rgb(226, 150, 166), NoseTipLo = Rgb(186, 100, 122), LidLine = Rgb(92, 52, 40), LipHiS = Rgb(214, 138, 140), LipLoS = Rgb(170, 88, 98);
        static Vector2[] _hairSide;
        static Vector2[] HairSide()
        {
            if (_hairSide != null) return _hairSide;
            float Bk(float x) => x;   // back 1, not sleek: the bob's depth as drawn
            var L = new System.Collections.Generic.List<Vector2>(Pts(4.1f, -56.35f, 2.4f, -56.05f, 1.15f, -55.25f, 0.55f, -53.1f, 0.4f, -50.6f, 0.25f, -47.6f, Bk(-6.0f), -46.9f, Bk(-6.35f), -50.5f));
            for (int k = 0; k <= 16; k++) { float a = Mathf.PI * (1f - k / 16f * 0.7f); L.Add(V(Bk(-0.6f + Mathf.Cos(a) * 5.75f), -53.2f - Mathf.Sin(a) * 6.75f)); }
            L.Add(V(3.9f, -57.5f));
            return _hairSide = L.ToArray();
        }

        static void HeadSide(Design D, Pose P, int s)
        {
            bool human = s < 0; const float SOFT = HeadSoft;
            Tube(Body, new[] { V3(-0.1f, -45.2f, 1.8f), V3(0.6f, -48.7f, 1.65f) }, (info, q) => SkinTone(D, info, human ? 0.1f : 0.12f), 1f);   // her body is skin: the neck too, on the cat side
            var HP = HeadP2();
            // flat tone planes with crisp edges: the lit band along the cheekbone, the shadow wedge under it, the jaw's underside
            float Pk(float x, float y)
            {
                bool jawE = x > 0.7f && x < 4.2f - 0.5f * SOFT && y < JawY(x) && JawY(x) - y < 0.36f - 0.12f * SOFT;
                if (jawE) return 0.14f - 0.05f * SOFT;
                if (SegD(x, y, 0.5f, -52.55f, 3.6f, -51.55f) < 0.3f) return -0.09f;
                return PolySd(CheekWedge, x, y) < 0f ? 0.07f : 0f;
            }
            Part(PolyBox(HP), (x, y) =>
            {
                float sd = PolySd(HP, x, y); if (sd > 0f) return -sd * 3f;
                return 3.6f * Mathf.Sqrt(Mathf.Min(1f, -sd / 0.9f)) + 6f - 0.35f * (x - 2f) / 3f;   // the side of the head a flat plane, turned a little toward the face
            }, info =>
            {
                float pk = Pk(info.Lx, info.Ly);
                if (human)
                {
                    var c = SkinTone(D, info, -0.02f + pk);
                    float bl = Exp(-Sq((info.Lx - 2.6f) / 1.0f) - Sq((info.Ly + 51.6f) / 0.6f));
                    if (bl > 0.1f) c = Mix(c, WarmCheek, bl * 0.28f);
                    return c;
                }
                float pad = Exp(-Sq((info.Lx - 3.9f) / 0.9f) - Sq((info.Ly + 50.6f) / 0.8f));
                return FurTone(D, info, -0.27f - pad * 0.26f + pk * 1.4f, Mathf.PI / 2f);
            }, 2.2f);
            {   // the jaw's shadow on the throat, on the neck only
                var shade = human ? SkinR.At(0.72f) : D.Fur.At(0.92f);
                Between(Body, 0.7f, 2.6f, x => JawY(x) + 0.05f, x => JawY(x) + 0.75f, (x, y, t) => SegD(x, y, -0.1f, -45.2f, 0.6f, -48.7f) < 1.65f ? shade : Skip);
            }
            Between(Body, 4.7f, 5.2f, x => -51.85f + (x - 4.7f) * 0.1f, x => -51.4f, (x, y, t) => t < 0.4f ? NoseTipHi : NoseTipLo);   // the nose's pink leather
            void BigEye(bool cat)
            {   // the front's eye in profile: the outer corner up and back, the lash block, the iris, the wing past the corner
                const float x0 = 2.2f, x1 = 4.05f; float Tt(float x) => Cl01((x - x0) / (x1 - x0));
                Between(Body, x0, x1, x => { float t = Tt(x); return -53.7f - (1.133f * t - 0.833f * t * t); }, x => { float t = Tt(x); return -53.7f + (1.6f * t - 0.5f * t * t); }, (x, y, t) =>
                {
                    if (t < 0.28f) return Lash;
                    if (cat && Mathf.Abs(x - 3.66f) < 0.09f && t < 0.95f) return Slit;
                    if (!cat && Sq((x - 3.58f) / 0.19f) + Sq((y + 53.05f) / 0.32f) < 1f) return Pupil;
                    if (!cat && x < 3.0f) return EyeWhite;
                    return t < 0.55f ? (cat ? CatI0 : HumI0) : t < 0.8f ? (cat ? CatI1 : HumI1) : (cat ? CatI2 : HumI2);
                });
                Pl(Body, Pts(2.35f, -53.9f, 1.95f, -54.15f, 1.55f, -54.4f), Lash); Pl(Body, Pts(2.3f, -53.68f, 1.95f, -53.9f), Lash);   // the wing
                Pl(Body, Pts(2.3f, -53.6f, 3.0f, -52.85f, 3.7f, -52.5f), LidLine, 0.55f);   // the lower lid
                Dot(Body, 3.85f, -53.35f, White);   // the glint
            }
            if (human)
            {
                BigEye(false);
                Pl(Body, Pts(2.3f, -55.3f, 3.1f, -55.55f, 3.8f, -55.4f), D.Fur.At(0.85f));   // the brow, arched, under the band's edge
                Between(Body, 4.25f, 4.85f, x => -50.65f, x => -49.95f, (x, y, t) => t < 0.5f ? LipU0 : LipU1);
                Between(Body, 4.2f, 4.75f, x => -49.92f, x => -49.35f, (x, y, t) => t < 0.45f ? LipHiS : LipLoS);
                Pl(Body, Pts(3.9f, -49.95f, 4.75f, -49.95f), LipLine);
                float sk = P.Tell == Tell.Smirk ? P.SmirkK : 0f;
                if (sk > 0.5f)
                {
                    Pl(Body, Pts(3.7f, -50.4f, 3.95f, -49.95f), LipLine);
                    Between(Body, 4.1f, 4.45f, x => -49.9f, x => -49.9f + 1.3f * sk - Mathf.Abs(x - 4.27f) * 2.6f, (x, y, t) => t > 0.65f ? FangLo : White);
                    Glint(Front, 4.0f, -48.4f, 1f, 3);
                }
            }
            else
            {
                Pl(Body, Pts(3.9f, -49.95f, 4.7f, -49.95f), CatLip);   // a lip line on the fur
                Pl(Body, Pts(4.0f, -49.6f, 4.55f, -49.6f), D.Fur.At(0.42f), 0.8f);
                Between(Body, 4.1f, 4.5f, x => -49.9f, x => -49.9f + 0.7f - Mathf.Abs(x - 4.3f) * 2.4f, (x, y, t) => t > 0.65f ? FangLo : White);   // the fang
                for (int w = 0; w < 3; w++)
                {
                    float y0 = -51.0f + w * 0.5f, sl = w == 0 ? -0.5f : w == 1 ? 0f : 0.45f;
                    Pl(Body, Pts(3.7f, y0, 5.4f, y0 + sl * 0.5f, 7.3f, y0 + sl * 1.2f - 0.15f), u => Mix(Whisker, D.Fur[1], u * 0.6f), u => 0.75f - u * 0.4f);
                }
                for (int i = 0; i < 2; i++) { float ii = i; Line(Body, Pts(1.7f - ii * 0.6f, -49.55f - ii * 0.15f + 0.25f * SOFT, 1.05f - ii * 0.75f, -48.5f - ii * 0.1f + 0.25f * SOFT), 1.6f, () => D.Fur.At(0.36f + ii * 0.06f)); }   // two tufts at the jaw's angle
            }
            for (int n = 0; n < 2; n++)
            {   // the ears: the far one behind, the near one in front, the pink just showing on the front edge
                bool nearE = n == 1; float o = nearE ? 0f : 0.55f, ea = !human && nearE && P.Tell == Tell.Ear ? P.EarK : 0f;
                var tip = V(Lerp(o + 0.25f, o - 4.8f, ea), Lerp(-64.3f, -59.8f, ea) + (nearE ? 0f : 0.5f));
                var E = new[] { V(o - 2.3f, -59.2f), V(o + 1.9f, -59.6f), tip };
                var I = new[] { V(o + 0.7f, -59.8f), V(o + 1.55f, -59.9f), V(Lerp(o + 0.55f, o - 3.2f, ea), Lerp(-62.9f, -59.8f, ea)) };
                Part(PolyBox(E), (x, y) => Up(Pillow(PolySd(E, x, y), 1.0f, 1.4f), nearE ? 3.4f : 2.6f), info =>
                {
                    if (ea < 0.5f && nearE && PolySd(I, info.Lx, info.Ly) < 0f) return Pink.At(0.25f + info.Val * 0.35f);
                    return FurTone(D, info, 0.04f + (nearE ? 0f : 0.14f), 0f);
                }, 1.4f);
                if (ea > 0.5f) Glint(Front, tip.x - 0.4f, tip.y - 0.3f, 1f, 5);
            }
            var HB = HairSide();   // the bob: over the crown to a blunt cut at the jaw, the fringe over her brow, its edge before the ear
            Part(PolyBox(HB), (x, y) => { float sd = PolySd(HB, x, y); if (sd > 0f) return -sd; return 9f + 2.4f * Mathf.Sqrt(Mathf.Min(1f, -sd / 1.6f)) + 0.08f * Mathf.Sin((x + 0.8f) / (y + 63.5f) * 18f); }, info =>
            {
                float lx = info.Lx, ly = info.Ly, a = Mathf.Atan2(lx + 0.8f, ly + 63f), str = Mathf.Sin(a * 34f + Vn(a * 6f, ly * 0.2f, 4) * 2.4f);
                var c = FurTone(D, info, 0.06f + str * 0.06f, Mathf.PI / 2f);
                float sh = Exp(-Sq((Hyp(lx + 0.6f, (ly + 52.8f) * 0.95f) - 6.4f) / 0.6f)) * (ly < -55f ? 1f : 0.35f);
                if (sh > 0.1f) c = Mix(c, D.Sheen, sh * 0.45f);
                if (ly > -47.7f) c = Mix(c, D.Fur.At(0.9f), 0.4f);
                return c;
            }, 1.5f);
            // the mask worn as a crown, seen edge on: the near half's face (white on her human side, dark on the cat's)
            float swap = P.Tell == Tell.Mask ? -1f : 1f; bool whiteHalf = (human ? 1f : -1f) * swap > 0f;
            Part(PolyBox(MaskSide), (x, y) => Up(Pillow(PolySd(MaskSide, x, y), 0.5f, 0.8f), 12f), info =>
            {
                if (Hyp(info.Lx - 3.2f, info.Ly + 61.0f) < 0.3f) return Out;   // the eye hole's edge
                if (PolySd(MaskSide, info.Lx, info.Ly) > -0.3f && info.Lx < 2.6f) return D.Gold[2];   // the rim
                return whiteHalf ? Tone(PorcW, info, 0f, 0.8f, 20f) : Tone(PorcD, info, 0f, 1f, 30f);
            }, 1.4f);
            Line(Body, Pts(2.1f, -59.6f, 0.4f, -58.9f), 1.4f, () => Crim.At(0.5f));
            if (swap < 0f) Glint(Front, 3.4f, -62.4f, 1f, 5);
            void CatEye() => BigEye(true);
            if (P.Fall <= 0f)
            {   // the band: on the cat side flat across the eye to the knot at her temple; on the human side up over the temple
                float slip = P.Slip; const float BW = 1.2f;
                float Yc(float x) => human ? Lerp(-60.2f, -54.3f, (x + 2.8f) / 7.4f) - 0.75f + slip * 1.2f * Sm((x - 1f) / 3.5f)
                    : (x > -0.9f ? -53.1f : Lerp(-53.2f, -54.9f, (-0.9f - x) / 5.2f)) + slip * 1.7f * Sm((x + 0.5f) / 4f);
                float xf = human ? 4.5f : 4.62f;
                Part(-6.8f, -60.5f, 5f, -50f, (x, y) =>
                {
                    if (x > xf || x < -6.3f) return -1f;
                    float d = Mathf.Abs(y - Yc(x)); if (d > BW) return -(d - BW) * 2f;
                    float ins = Mathf.Min(PolySd(HB, x, y), PolySd(HP, x, y)); if (ins > 0.25f) return -(ins - 0.25f) * 3f;   // round the head, never past it
                    return 13f + 0.5f * Mathf.Cos(d / BW * Mathf.PI / 2f);
                }, info => Ribbon(D, info), 1.6f);
                if (!human)
                {
                    float kx = -0.9f, ky = -53.1f + slip * 1.2f;
                    FillEll(Body, kx, ky, 1.15f, 0.95f, (u, v) => Crim.At(Cl01(0.3f + (u + v) * 0.3f)));
                    for (int j = 0; j < 2; j++)
                    {
                        var tp = new Vector2[7];
                        for (int i = 0; i <= 6; i++) tp[i] = V(kx - 0.5f - i * 0.38f - j * 0.6f, ky + 0.7f + i * 0.85f + Mathf.Sin(P.T * 3f + i * 0.7f + j * 1.6f) * i * 0.18f + j * 0.5f);
                        Stroke(Body, tp, u => Lerp(1.25f, 0.8f, u), (u, sx, sy) => Crim.At(u > 0.86f ? 0.8f : sx > 0f ? 0.55f : 0.3f));
                    }
                    if (slip > 0.5f) { CatEye(); Glint(Front, 3.5f, -53.1f, 1f, 6); }   // the cat eye, uncovered
                }
            }
            if (!human && P.Fall > 0f) CatEye();   // the band gone: the cat eye in the open
        }
    }
}
