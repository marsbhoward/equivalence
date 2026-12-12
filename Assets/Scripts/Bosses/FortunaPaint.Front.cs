using System;
using System.Collections.Generic;
using UnityEngine;
using WP = Convergence.Bosses.WreathePainter;

namespace Convergence.Bosses
{
    public static partial class FortunaPainter
    {
        static bool _fake;

        /// <summary>The standing pose every view starts from (the mock's figure head): the idle sway at the hips.</summary>
        static Pose Stand(Pose P0, View view = View.Front)
        {
            var P = P0.Copy();
            P.HipX = (float.IsNaN(P.Sway) ? Mathf.Sin(P.T * 1.1f) : P.Sway) * 0.4f;
            P.Hip = new[] { V(-3.9f * Hp + P.HipX, -24f), V(3.9f * Hp + P.HipX, -24f) };
            P.Knee = new[] { V(-3.6f * Hp, -13f), V(2.1f * Hp, -13.3f) };
            P.Foot = new[] { V(-3.4f * Hp, -1f), V(1.8f * Hp, -1f) };
            if (Walking(P)) WalkPose(P, view);
            else if (P.Kneel > 0f) KneelLegs(P, P.Kneel);
            return P;
        }
        static void Begin(Pose P)
        {
            ClearAll();
            Tat = P.Tatter;   // the mock's P.crack ?? P.tatter
            _fake = P.Fake;
            BeginDrape(P);
        }
        static void Shadow()
        {
            for (float y = -1.6f; y <= 1.6001f; y += 0.25f) for (float x = -16f; x <= 16.0001f; x += 0.25f) if (x * x / 256f + y * y / 2.6f <= 1f) At(Back, x, y, Out, 0.3f);
        }
        static bool Tailbone(Design D) => D.Kind != Outfit.Court;

        /// <summary>The figure's layers, back to front: the rig caches each on its own and lays them in this order
        /// (the shadow and cape; the tail; the legs, which sway; the body; the head; the arms; the band and mask).</summary>
        public enum Layer { Back, Tail, Legs, Body, Head, Arms, Band, All }

        /// <summary>Face on (the mock's figure()): the whole figure, one moment - or one layer of it, painted over the layers
        /// beneath it as they stand in this pose and lifted out (<see cref="LiftOut"/>).</summary>
        public static Plane PaintFront(Design D, Pose P0, Layer only = Layer.All)
        {
            var P = Stand(P0);
            Begin(P);
            Stages(D, P, Layer.Back, only == Layer.All ? Layer.Band : only);
            var comp = Finish();
            return only == Layer.All ? comp : LiftOut(comp, (byte)(only + 1));
        }

        /// <summary>The figure's stages from layer <paramref name="from"/> to <paramref name="to"/>, in the mock's order, each
        /// texel marked with its layer.</summary>
        static void Stages(Design D, Pose P, Layer from, Layer to)
        {
            MirX = 1f;
            bool Has(Layer l) { if (l < from || l > to) return false; Owner = (byte)(l + 1); return true; }
            if (Has(Layer.Back))
            {
                Shadow();
                if (P.Floor != null && P.Floor.Count > 0) FloorPieces(D, P);
                if (!D.NoCape) { if (P.CapeDrop <= 0f) Cape(D, P); else if (P.CapeDrop >= 1f) CapeFloor(D, P); }   // between: falling (the rig's own sprite)
            }
            if (Has(Layer.Tail)) { bool bw = WarpOn; var pts = TailPts(P, Tailbone(D) ? 0f : float.NaN, float.NaN, false); WarpOn = false; TailDraw(D, P, pts); WarpOn = bw; }
            if (Has(Layer.Body)) HairBack(D, P);
            if (Has(Layer.Legs)) Legs(D, P);
            if (Has(Layer.Body))
            {
                Torso(D, P);
                if (D.IsMail) { Skirt(D, P); Corset(D, P); Cuirass(D, P); if (D.Collar && !IsOff(P, "collar")) BroadCollar(D); }
                else if (D.IsDrape) { BriefR(D, P); DrapeBodice(D, P); if (!IsOff(P, "corset")) CorsetR(D, P); DrapeTopR(D, P); PanelR(D, P); if (!IsOff(P, "cord")) CordR(D, P); }
                else { Waist(D, P); TopWear(D, P); }
            }
            if (Has(Layer.Head)) { Head(D, P); if (D.HighCollar) HighCollar(D, P); }
            if (Has(Layer.Arms)) { bool bw = WarpOn; WarpOn = false; Arms(D, P); WarpOn = bw; }
            if (Has(Layer.Band))
            {
                Band(D, P);
                MaskCrown(D, P);
                if (P.Fall >= 1f) BandFloor(D, P);   // between: falling (the rig's own sprite)
                if (P.Tell == Tell.Slip) Glint(Front, 4.9f, -54.4f, 1f, 6);
            }
            Owner = 0;
        }

        /// <summary>The texels a layer owns in the finished picture: where it is the highest layer painted (a glint of a
        /// lower layer's over it goes with it), and the outline round it.</summary>
        static Plane LiftOut(Plane comp, byte k)
        {
            var o = Lift; o.Clear();
            var back = Back; var body = Body; var front = Front;
            var hole = Hole;
            int Own(int i) { int m = 0; if (back.A[i] > 0f) m = back.O[i]; if (body.A[i] > 0f && body.O[i] > m) m = body.O[i]; if (front.A[i] > 0f && front.O[i] > m) m = front.O[i]; return m; }
            bool Solid(int i) => body.A[i] >= 0.5f || front.A[i] >= 0.5f;
            bool Edge(int j) => Solid(j) && Own(j) == k;
            for (int i = W; i < NPX - W; i++)
            {
                if (comp.A[i] <= 0f) continue;
                bool outline = !Solid(i) && !hole[i] && (Edge(i - 1) || Edge(i + 1) || Edge(i - W) || Edge(i + W));   // over whatever lies beneath
                if (outline || Own(i) == k) { o.C[i] = comp.C[i]; o.A[i] = comp.A[i]; }
            }
            return o;
        }

        // ------------------------------------------------------------------ the glint: every REAL tell's honest sign

        static readonly Color GlintA = Rgb(255, 250, 220), GlintB = Rgb(255, 214, 96), GlintC = Rgb(240, 170, 50), GlintD = Rgb(255, 236, 160);
        static void Glint(Plane B, float lx, float ly, float g, int n = 5)
        {
            if (_fake) return;
            int x = PXi(lx), y = PYi(ly);
            B.Put(x, y, White, g);
            for (int k = 1; k <= n; k++)
            {
                var c = k < 2 ? GlintA : k < n - 1 ? GlintB : GlintC; float a = g * (1f - k / (n + 1f) * 0.5f);
                B.Put(x + k, y, c, a); B.Put(x - k, y, c, a); B.Put(x, y + k, c, a); B.Put(x, y - k, c, a);
            }
            B.Put(x + 1, y + 1, GlintD, g * 0.8f); B.Put(x - 1, y + 1, GlintD, g * 0.8f); B.Put(x + 1, y - 1, GlintD, g * 0.8f); B.Put(x - 1, y - 1, GlintD, g * 0.8f);
        }

        // ------------------------------------------------------------------ the cape (the Court): white, gold edges, a crimson hem

        static float CapeHem(float x) => -1.4f - 0.7f * Mathf.Sin(x * 0.55f + 1.3f);
        static void Cape(Design D, Pose P)
        {
            const float top = -44.5f;
            float HwAt(float y) => Lerp(6.6f * Sh, 14f, Mathf.Pow(Cl01((y - top) / 43.5f), 0.8f));
            Part(-15f, top - 1f, 15f, 0f, (x, y) =>
            {
                float hw = HwAt(y), hb = CapeHem(x); if (y > hb || y < top) return -1f;
                float e = hw - Mathf.Abs(x); if (e < 0f) return e;
                float h = 2.2f + Mathf.Cos(x / hw * 1.5f) * 1.2f, f = 0.55f * Mathf.Abs(Mathf.Sin(x * 1.35f));   // the pleats
                return h + f + Mathf.Min(e, 0.8f) * 0.8f;
            }, info =>
            {
                float lx = info.Lx, ly = info.Ly, hb = CapeHem(lx), hw = HwAt(ly);
                if (ly > hb - 0.9f) return GoldTone(D, info, 0.05f);
                if (ly > hb - 2.2f) return Ribbon(D, info);
                if (ly > hb - 2.7f) return GoldTone(D, info, 0.2f);
                if (hw - Mathf.Abs(lx) < 0.45f) return Ribbon(D, info);
                return LinenTone(D, info, 0.06f);
            }, 2.2f);
        }
        /// <summary>The enrage: the cape slips off and crumples on the floor behind her, and stays.</summary>
        static void CapeFloor(Design D, Pose P)
        {
            Part(-14f, -5f, 14f, 0.6f, (x, y) =>
            {
                float top = -2.2f - 1.6f * Exp(-Sq((x + 2f) / 6f)) - 0.8f * Sq(Mathf.Sin(x * 0.7f + 1f));
                if (y < top || y > 0.4f || Mathf.Abs(x) > 13.5f - (y - top) * 0.2f) return -1f;
                return 1f + Mathf.Sin(x * 0.9f) * 0.7f + Mathf.Cos(x * 0.45f + y) * 0.5f;
            }, info =>
            {
                if (info.Ly > 0f) return GoldTone(D, info, 0.1f);
                if (Mathf.Sin(info.Lx * 0.9f + info.Ly * 0.4f) > 0.86f) return Crim.At(0.4f);
                return LinenTone(D, info, 0.12f);
            }, 2.5f);
        }

        // ------------------------------------------------------------------ the tail: a cat's, bent link by link, a gold cobra at its tip

        struct MoodK { public float L, Base, Turn, Curl, Amp, Cyc, Lag, Tf, Swing, Puff; public bool Floor; public Func<float, float> Tip; }
        static float Snap(float ph, float p0) { float d = ph - p0; return d < 0f ? G(d, 0.022f) : Exp(-d / 0.075f); }
        static MoodK[] _moods;
        /// <summary>How long a mood's tail loop runs (s).</summary>
        public static float MoodLoop(Mood m) => MoodOf(m).L;
        static MoodK MoodOf(Mood m)
        {
            _moods ??= new[]
            {
                new MoodK { L = 3.2f, Base = 0.45f, Turn = -2.25f, Curl = -0.25f, Amp = 0.13f, Cyc = 1f, Lag = 0.28f, Tf = 0.22f, Tip = ph => -1.0f * (G(ph - 0.62f, 0.028f) - 0.35f * G(ph - 0.68f, 0.035f)) },
                new MoodK { L = 3.2f, Base = 0.1f, Turn = -1.95f, Curl = -2.3f, Amp = 0.035f, Cyc = 1f, Lag = 0.2f, Tf = 0.3f, Tip = ph => -0.55f * (G(ph - 0.3f, 0.025f) + G(ph - 0.4f, 0.025f)) },
                new MoodK { L = 1.6f, Base = 0.45f, Turn = -2.25f, Curl = -0.5f, Amp = 0.05f, Cyc = 1f, Lag = 0.28f, Tf = 0.38f, Tip = ph => 1.5f * Snap(ph, 0.14f) - 1.1f * Snap(ph, 0.6f) },
                new MoodK { L = 1.2f, Base = 0.2f, Turn = -1.8f, Curl = -0.3f, Amp = 0.46f, Cyc = 1f, Lag = 0.34f, Swing = 0.5f, Tf = 0f, Tip = _ => 0f },
                new MoodK { L = 3.2f, Base = 0.55f, Turn = 1.1f, Curl = -1.6f, Amp = 0.04f, Cyc = 1f, Lag = 0.25f, Floor = true, Tf = 0.25f, Tip = ph => 0.45f * Mathf.Sin(ph * 2f * Mathf.PI) },
                new MoodK { L = 1.6f, Base = -0.15f, Turn = -1.85f, Curl = 1.7f, Amp = 0.014f, Cyc = 9f, Lag = 0.12f, Puff = 1.95f, Tf = 0f, Tip = _ => 0f },
            };
            return _moods[(int)m];
        }
        /// <summary>The tail's 25 points (the mock's tailPts): its root at (tailX, tailY) - NaN for the defaults (her cat hip,
        /// face on: 3, -24) - mirrored back along x for the profile (tailFlip).</summary>
        static Vector2[] TailPts(Pose P, float tailX, float tailY, bool flip)
        {
            var M = MoodOf(P.Mood);
            const int n = 24; const float len = 45f, seg = len / n;
            var pts = new Vector2[n + 1];
            float t = P.TailClock, ph = (((t / M.L) % 1f) + 1f) % 1f, w = 2f * Mathf.PI * M.Cyc / M.L, tipA = M.Tip(ph), by = Wy(float.IsNaN(tailY) ? -24f : tailY);
            float a = M.Base + M.Swing * Mathf.Sin(ph * 2f * Mathf.PI), x = 0f, y = 0f;
            pts[0] = V(0f, 0f);
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n;
                a += M.Turn / n + (u > 0.62f ? M.Curl / (n * 0.38f) : 0f);
                a += M.Amp * Mathf.Sin(t * w - i * M.Lag) * (0.4f + u) / n * 6f;
                if (Walking(P)) a += WalkTail * Mathf.Sin(2f * Mathf.PI * P.Walk - i * 0.2f) * (0.3f + u) / n * 6f;   // swaying with her steps, down to the tip
                if (M.Tf > 0f && u > 1f - M.Tf) a += tipA / (n * M.Tf);
                if (M.Floor && by + y + Mathf.Sin(a) * seg > -1.0f) a = Mathf.Cos(a) >= 0f ? Mathf.Min(a, 0f) : Mathf.Max(a, Mathf.PI);   // lies along the floor
                x += Mathf.Cos(a) * seg; y += Mathf.Sin(a) * seg; pts[i + 1] = V(x, y);
            }
            float tx = float.IsNaN(tailX) ? 3f : tailX;
            for (int i = 0; i <= n; i++) pts[i] = V(tx + (flip ? -pts[i].x : pts[i].x), by + pts[i].y);
            return pts;
        }
        static void TailDraw(Design D, Pose P, Vector2[] pts0)
        {
            float PF = MoodOf(P.Mood).Puff;
            var pts = new List<Vector2>();
            if (PF > 0f) { for (int i = 0; i < pts0.Length - 1; i++) for (int j = 0; j < 3; j++) pts.Add(Lerp2(pts0[i], pts0[i + 1], j / 3f)); pts.Add(pts0[pts0.Length - 1]); }
            else pts.AddRange(pts0);
            int n = pts.Count - 1; var T = new Vector3[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n, w = Lerp(1.05f, 0.85f, u);   // round 5: the thin, even tail (t3)
                T[i] = V3(pts[i].x, pts[i].y, PF > 0f ? w * Lerp(PF * 0.8f, PF, Mathf.Sin(Mathf.Min(1f, u * 1.6f) * Mathf.PI / 2f)) : w);
            }
            if (PF > 0f)
                for (int i = 2; i < n - 3; i += 2)   // round 25, PUFF: the fur stands on end, tapered tufts all along both edges
                {
                    float ax = pts[i].x, ay = pts[i].y, bx = pts[i + 1].x, by = pts[i + 1].y, l = Hyp(bx - ax, by - ay); if (l == 0f) l = 1f;
                    float ux = (bx - ax) / l, uy = (by - ay) / l;
                    foreach (int sd in new[] { -1, 1 })
                    {
                        float h = Hash(i, sd + 7, 9), r = T[i].z * 0.45f, ln = 1.6f + h * 1.1f, sw = 0.75f + Hash(i, sd, 11) * 0.45f, ox = -uy * sd, oy = ux * sd, o = ((i >> 1) & 1) * 0.6f;
                        float x0 = ax + ux * o + ox * r, y0 = ay + uy * o + oy * r;
                        Tube(Body, new[] { V3(x0, y0, 1.0f), V3(x0 + ox * ln * 0.5f + ux * ln * sw * 0.45f, y0 + oy * ln * 0.5f + uy * ln * sw * 0.45f, 0.62f), V3(x0 + ox * ln + ux * ln * sw, y0 + oy * ln + uy * ln * sw, 0.1f) },
                            (info, q) => { var c = FurTone(D, info, 0.04f + h * 0.05f + q.S * 0.08f, 0f); return oy > 0f ? Mix(c, D.Fur.At(0.5f), 0.55f) : c; });
                    }
                }
            Tube(Body, T, (info, q) => FurTone(D, info, 0.04f, 0f));
            Serpent(D, pts, P);
        }
        static readonly Color SerpEye = Rgb(255, 70, 40), SerpEyeHi = Rgb(255, 236, 200), SerpEyeC = Rgb(255, 50, 36), Tongue1 = Rgb(214, 40, 60), Tongue2 = Rgb(190, 30, 52);
        static void Serpent(Design D, List<Vector2> pts, Pose P)
        {
            const float SK = 0.7f;   // the t3 tail's head
            int n = pts.Count - 1; float ax = pts[n - 1].x, ay = pts[n - 1].y, bx = pts[n].x, by = pts[n].y, l = Hyp(bx - ax, by - ay); if (l == 0f) l = 1f;
            float ux = (bx - ax) / l, uy = (by - ay) / l, nx = -uy, ny = ux;
            float hx = bx + ux * 0.4f * SK, hy = by + uy * 0.4f * SK;
            // a hooded cobra, the uraeus: a gold hood banded with lapis
            Tube(Body, new[] { V3(hx - ux * 1.2f * SK, hy - uy * 1.2f * SK, 1.5f * SK), V3(hx + ux * 0.8f * SK, hy + uy * 0.8f * SK, 2.4f * SK), V3(hx + ux * 2.6f * SK, hy + uy * 2.6f * SK, 1.8f * SK), V3(hx + ux * 4.2f * SK, hy + uy * 4.2f * SK, 1.0f * SK) },
                (info, q) => { bool bnd = Fl(q.S * 1.4f) % 2 == 1 && Mathf.Abs(q.V) < 0.7f; return bnd ? Lapis.At(info.Val * 0.7f + 0.1f) : GoldTone(D, info); });
            Tube(Body, new[] { V3(hx + ux * 3.4f * SK, hy + uy * 3.4f * SK, 1.0f * SK), V3(hx + ux * 5.4f * SK, hy + uy * 5.4f * SK, 0.7f * SK) }, (info, q) => GoldTone(D, info, 0.05f));
            float ex = hx + ux * 2.4f * SK + nx * 0.7f * SK, ey = hy + uy * 2.4f * SK + ny * 0.7f * SK;
            if (P.Tell == Tell.Serpent)
            {   // round 24: the eye burns red, a glow round it; the forked tongue flicks out
                for (float r = 1.6f; r > 0.6f; r -= 0.25f) FillEll(Front, ex, ey, r * SK, r * SK, (u, v) => SerpEye, 0.12f);
                FillEll(Front, ex, ey, 0.62f * SK, 0.62f * SK, (u, v) => u + v < -0.3f ? SerpEyeHi : SerpEyeC);
                float mx0 = hx + ux * 4.9f * SK, my0 = hy + uy * 4.9f * SK, tl = 2.2f * P.Tongue, fx = mx0 + ux * tl, fy = my0 + uy * tl;
                Line(Front, Pts(mx0, my0, fx, fy), 1.1f, () => Tongue1);
                foreach (int s in new[] { -1, 1 }) Line(Front, Pts(fx, fy, fx + ux * 0.8f + nx * s * 0.55f, fy + uy * 0.8f + ny * s * 0.55f), 0.9f, () => Tongue2);
                Glint(Front, ex + 0.5f, ey - 0.6f, 1f, 5);
            }
            else FillEll(Front, ex, ey, 0.42f * 0.75f, 0.42f * 0.75f, (u, v) => Crim.At(0.3f));
        }

        // ------------------------------------------------------------------ hair: the bob, the fur's own black

        static readonly Vector2[] HairBob = Pts(-5.7f, -56.4f, -5.0f, -58.2f, -3.4f, -59.3f, -1.2f, -59.75f, 1.2f, -59.75f, 3.4f, -59.3f, 5.0f, -58.2f,
            5.7f, -56.4f, 6.15f, -52f, 6.0f, -48.4f, 5.2f, -47f, -5.2f, -47f, -6.0f, -48.4f, -6.15f, -52f);
        static void HairBack(Design D, Pose P)
        {
            var shape = HairBob;
            Part(PolyBox(shape), (x, y) => Up(Pillow(PolySd(shape, x, y), 2.2f, 2.4f), Mathf.Sin(x * 2.2f + Mathf.Sin(y * 0.5f) * 1.5f) * 0.12f), info =>
            {
                float ang = Mathf.Atan2(info.Lx, -(info.Ly + 49f)), str = Mathf.Sin(ang * 46f + Vn(ang * 8f, 0f, 4) * 3f);
                var c = FurTone(D, info, 0.1f + str * 0.07f, Mathf.PI / 2f);
                float sh = Exp(-Sq((info.Ly + 55.2f + 0.05f * info.Lx * info.Lx) / 0.5f)) * (info.Lx < 0f ? 1f : 0.5f);
                if (sh > 0.1f) c = Mix(c, D.Sheen, sh * 0.35f);
                return c;
            }, 1.4f);
        }

        // ------------------------------------------------------------------ legs: the Court's plated thigh-high boots, garters

        static float LegW(int i, Pose P, float y)
        {
            Vector2 h = P.Hip[i], k = P.Knee[i], f = P.Foot[i];
            return (y <= k.y ? Lerp(3.6f, 2.1f, Cl01((y - h.y) / (k.y - h.y))) : Lerp(2.2f, 1.0f, Cl01((y - k.y) / (f.y - k.y)))) * Limb;
        }
        static float LegAt(int i, Pose P, float y)
        {
            Vector2 h = P.Hip[i], k = P.Knee[i], f = P.Foot[i];
            return y <= k.y ? Lerp(h.x, k.x, Cl01((y - h.y) / (k.y - h.y))) : Lerp(k.x, f.x, Cl01((y - k.y) / (f.y - k.y)));
        }
        const float Boot = -19.4f;
        static readonly Color GarterHi = Rgb(168, 114, 74), GarterLo = Rgb(78, 46, 26), GarterMid = Rgb(122, 74, 42);
        static Vector3[] LegTube(Pose P, int i)
        {
            Vector2 h = P.Hip[i], k = P.Knee[i], f = P.Foot[i];
            var T = new List<Vector3>();
            for (int j = 0; j <= 6; j++) { float u = j / 6f; T.Add(V3(Lerp(h.x, k.x, u), Lerp(h.y, k.y, u), (Lerp(3.6f, 2.1f, u) + Mathf.Sin(u * Mathf.PI) * 0.25f) * Limb)); }
            for (int j = 1; j <= 8; j++) { float u = j / 8f; T.Add(V3(Lerp(k.x, f.x, u), Lerp(k.y, f.y, u), (1.9f + Mathf.Sin(Cl01(u * 1.4f) * Mathf.PI) * 0.55f - u * 0.95f) * Limb)); }
            return T.ToArray();
        }
        static void Legs(Design D, Pose P)
        {
            for (int i = 0; i < 2; i++)
            {
                int ii = i; Vector2 k = P.Knee[i], f = P.Foot[i];
                var T = LegTube(P, i);
                if (D.Metal) { Tube(Body, T, (info, q) => MailLegShade(D, P, ii, info)); MailBoot(D, P, i); continue; }
                bool legOff = IsOff(P, i == 1 ? "legL" : "legR");   // round 19: the leg's plate broken off whole
                Tube(Body, T, (info, q) =>
                {
                    float ly = info.Ly;
                    if (!legOff && ly > Boot + (Fl((info.Lx - LegAt(ii, P, Boot)) * 1.6f) % 2 != 0 ? 0.5f : 0f))
                    {
                        var c = PlateTone(D, info, 0.04f);
                        if (ly > k.y + 1.5f && Mathf.Abs(((ly - k.y) % 3.2f) - 0.1f) < 0.18f) c = D.Plate.At(0.95f);   // the plates' joins round the shin
                        if (ly > Boot && ly < Boot + 0.7f) c = GoldTone(D, info, 0.1f);
                        return c;
                    }
                    return SkinTone(D, info, 0.04f);
                });
                // the knee cop, a pointed plate
                float kx = k.x, ky = k.y;
                var cop = Pts(kx, ky - 3.4f, kx + 1.6f, ky - 0.6f, kx + 0.9f, ky + 2.4f, kx, ky + 1.5f, kx - 0.9f, ky + 2.4f, kx - 1.6f, ky - 0.6f);
                if (!legOff) Part(PolyBox(cop), (x, y) => Up(Pillow(PolySd(cop, x, y), 1.4f, 1.6f), Mathf.Abs(x - kx) < 0.25f ? 0.25f : 0f), info => PlateTone(D, info, -0.02f), 1.6f);
                // the garter: a leather strap round the thigh above the boot top, a gold buckle
                float bx = LegAt(i, P, -20.8f), bw = LegW(i, P, -20.8f) + 0.2f;
                Line(Body, Pts(bx - bw, -20.8f, bx + bw, -20.8f), 2.2f, (u, sx, sy) => sy < -0.3f ? GarterHi : sy > 0.4f ? GarterLo : GarterMid);
                FillEll(Body, bx + (i == 1 ? 0.6f : -0.6f), -20.8f, 0.5f, 0.42f, (u, v) => u + v < 0f ? D.Gold[1] : D.Gold[3]);
                // the foot: a pointed sabaton, face on
                float fy = f.y + 1f; var fp = Pts(f.x - 1.2f, -1.4f + fy, f.x + 1.2f, -1.4f + fy, f.x + 0.9f, fy, f.x, 0.5f + fy, f.x - 0.9f, fy);
                Part(PolyBox(fp), (x, y) => Pillow(PolySd(fp, x, y), 0.9f, 1.2f), info => PlateTone(D, info, 0.06f), 1.6f);
            }
        }

        // ------------------------------------------------------------------ the torso: skin, the abdomen's lines (d2), the bust in the body

        static void Torso(Design D, Pose P)
        {
            Part(-10f, -48f, 10f, -22.5f, (x, y) =>
            {
                float hw = Prof(y) + BustWiden(y); if (y < -47.2f) return -1f;
                float e = hw - Mathf.Abs(x); if (e < 0f) return e;
                float r = x / hw, h = 3.2f * Mathf.Sqrt(Mathf.Max(0f, 1f - r * r)) + 0.4f;
                if (y > -35f && y < -27.5f)
                {   // the abdomen (round 5, d2): a centre line from the navel up, the obliques
                    float ax = Mathf.Abs(x);
                    h -= 0.08f * Exp(-Sq(x / 0.42f)) * Sm((-29.5f - y) / 2f);
                    h -= 0.06f * Exp(-Sq((ax - (3.3f - (y + 33.5f) * 0.17f)) / 0.35f));
                }
                for (int s = -1; s <= 1; s += 2)
                {   // round 14: the abdominal V, a groove from the hip toward the groin
                    float ax = s * 4.4f, ay = -30.0f, bx = s * 1.3f, byy = -24.6f, vx = bx - ax, vy = byy - ay, t = Cl01(((x - ax) * vx + (y - ay) * vy) / (vx * vx + vy * vy));
                    float dd = Hyp(x - ax - vx * t, y - ay - vy * t); h -= D.AbV * Exp(-Sq(dd / 0.38f)) * (0.5f + t * 0.5f);
                    if ((x - ax - vx * t) * s < 0f) h += D.AbV * 0.35f * Exp(-Sq(dd / 0.9f)) * (0.5f + t * 0.5f);   // the plane above it
                }
                h -= 0.35f * Exp(-(Sq(x / 0.5f) + Sq((y + 28.4f) / 0.55f)));   // the navel
                if (y < -40.5f) h += 0.25f * Exp(-Sq((Mathf.Abs(x) - 2.6f) / 1.4f) - Sq((y + 43.6f) / 1.2f));   // collarbones
                h += BustFrontH(x, y, P);   // round 33: the bust is part of her body
                return h;
            }, info => SkinTone(D, info, 0.02f + BustFrontCrease(info.Lx, info.Ly, P)), 2.4f);
        }

        // ------------------------------------------------------------------ the Court's waist: the white bottom, the gold strings, the long panel

        static void Waist(Design D, Pose P)
        {
            var br = Pts(-5.6f * Hp, -26.3f, 5.6f * Hp, -26.3f, 1.2f, -22.4f, -1.2f, -22.4f);
            Part(PolyBox(br), (x, y) => Up(Pillow(PolySd(br, x, y), 1f, 1.2f), 2.6f * Mathf.Sqrt(Mathf.Max(0f, 1f - Sq(x / 7f)))), info => info.Ly < -25.8f ? GoldTone(D, info, 0.04f) : LinenTone(D, info, 0.02f), 2.2f);
            for (int s = -1; s <= 1; s += 2) Line(Body, Pts(s * 5.6f * Hp, -26.3f, s * 6.3f * Hp, -28.4f), 1.6f, () => D.Gold[2]);
            if (P.Bikini) return;
            float tat = P.Tatter, pend = Lerp(-3.5f, -11f, P.Tear > 0f ? P.Tear : tat);
            float Pw(float y) => 1.8f + (y + 25f) / 21.5f * 0.5f;
            Part(-3f, -25.5f, 3f, pend + 0.5f, (x, y) =>
            {
                if (y < -25.2f || y > pend) return -1f;
                if (tat > 0f && y > pend - 2.6f * tat * Hash(Fl(x * 4f), 7) - 0.3f) return -1f;
                float e = Pw(y) - Mathf.Abs(x); if (e < 0f) return e;
                return 1.2f + Mathf.Min(e, 0.5f) + 0.18f * Mathf.Abs(Mathf.Sin(x * 3.2f)) + 0.25f * Mathf.Sin(y * 0.35f);
            }, info =>
            {
                float lx = info.Lx, ly = info.Ly, hw = Pw(ly);
                if (Mathf.Abs(Mathf.Abs(lx) - hw) < 0.35f) return Ribbon(D, info);
                if (ly > -7f && ly < -5.6f) return Ribbon(D, info);
                if (ly >= -5.6f && ly < -5f) return GoldTone(D, info);
                if (Mathf.Abs(lx) < hw - 0.6f && ly > -18f && ly < -8f)
                {   // the gold work: a lattice
                    float z2 = (((lx * 1.4f + ly * 0.9f) % 2f) + 2f) % 2f - 1f, z3 = (((-lx * 1.4f + ly * 0.9f) % 2f) + 2f) % 2f - 1f;
                    return GoldTone(D, info, Mathf.Abs(z2) < 0.22f || Mathf.Abs(z3) < 0.22f ? 0.25f : 0f);
                }
                return LinenTone(D, info, 0.02f);
            }, 2f);
        }

        // ------------------------------------------------------------------ the broad collar; the Court's cups on the bust

        static void TopWear(Design D, Pose P) { BroadCollar(D); TopCupsBZ(D, P); }
        static void BroadCollar(Design D)
        {
            Part(-8.5f, -48.6f, 8.5f, -39.5f, (x, y) =>
            {
                float d = Hyp(x, (y + 47.6f) * 1.18f); if (d < 2.4f || d > 6.95f || Mathf.Abs(x) > Prof(y) + 0.6f || y > -39.8f) return -1f;
                if (d > 6.2f) { int kk = Fl(Mathf.Atan2(y + 47.6f, x) * 14f / Mathf.PI); if (((kk + 40) % 2) != 0) return -1f; }
                float ring = (d - 2.4f) / 0.75f, f = ring - Mathf.Floor(ring);
                return 1.8f + 0.35f * Mathf.Sin(f * Mathf.PI) + 1.6f * Mathf.Sqrt(Mathf.Max(0f, 1f - Sq(x / 8f)));
            }, info =>
            {
                float d = Hyp(info.Lx, (info.Ly + 47.6f) * 1.18f); int k = Fl((d - 2.4f) / 0.75f);
                if (d > 6.2f) return GoldTone(D, info, 0.1f);
                switch (((k % 6) + 6) % 6)
                {
                    case 0: case 4: return GoldTone(D, info);
                    case 1: return Tone(Lapis, info, 0f, 0.6f, 20f);
                    case 2: return GoldTone(D, info, -0.04f);
                    case 3: return Tone(Turq, info, 0f, 0.6f, 20f);
                    default: return Tone(Carn, info, 0f, 0.6f, 20f);
                }
            }, 2f);
        }

        // ------------------------------------------------------------------ arms: the plate, the pauldrons; the deal and the Bluff

        static void Arms(Design D, Pose P)
        {
            const float ly = -28.5f;
            float hp = Sm(P.Hand), rz = Sm(P.Raise);
            var handR = V(Lerp(-8.6f * Wa, -6.4f, hp), Lerp(ly, -56.2f, hp));
            var handL = V(Lerp(8.6f * Wa, 7.6f, rz), Lerp(ly - 1f, -57.5f, rz));
            if (P.Asw != null) { handR.y += P.Asw[0] * 0.8f * (1f - hp); handL.y += P.Asw[1] * 0.8f * (1f - rz); }   // walking toward us, each hand swings out and back
            Arm(D, P, -1, V(-7.4f * Sh, -43.5f), handR, hp < 0.2f, 0f, 0f);
            Arm(D, P, 1, V(7.4f * Sh, -43.5f), handL, false, P.Claws, rz);
            // the card in flight from hand to hand (dealing)
            if (P.Hand <= 0f && P.Raise <= 0f && P.Fall <= 0f) Card(D, Lerp(-7.5f, 8.2f, 0.45f), ly - 2f - Mathf.Sin(0.45f * Mathf.PI) * 4.5f, true, 0.4f);
        }
        static readonly Color ClawLo = Rgb(220, 206, 196);
        static void Arm(Design D, Pose P, int side, Vector2 sh, Vector2 hand, bool holding, float claws, float raised)
        {
            var el = Ik(sh, hand, 8f, 7.6f);
            Tube(Body, new[] { V3(sh.x, sh.y, 2.0f * Limb), V3(Lerp(sh.x, el.x, 0.5f), Lerp(sh.y, el.y, 0.5f), 1.8f * Limb), V3(el.x, el.y, 1.45f * Limb), V3(Lerp(el.x, hand.x, 0.5f), Lerp(el.y, hand.y, 0.5f), 1.3f * Limb), V3(hand.x, hand.y, 1.05f * Limb) },
                (info, q) => SkinTone(D, info, 0.04f));
            bool armOff = IsOff(P, side < 0 ? "armR" : "armL");   // round 19: the arm's plate broken off whole
            void Seg(Vector2 a, Vector2 b, float r0, float r1, float n)
            {
                float len = Hyp(b.x - a.x, b.y - a.y);
                Tube(Body, new[] { V3(a.x, a.y, r0), V3(b.x, b.y, r1) }, (info, q) =>
                {
                    float s = q.S / len, f = (s * n) % 1f;
                    var c = PlateTone(D, info, 0f);
                    if (f > 0.88f) c = D.Plate.At(0.97f);
                    if (D.GoldTrim && f < 0.1f && Mathf.Abs(q.V) > 0.2f) c = GoldTone(D, info, 0.15f);
                    return c;
                });
            }
            if (!armOff) { Seg(sh, Lerp2(sh, el, 0.92f), 2.1f, 1.75f, 4f); Seg(Lerp2(el, hand, 0.08f), Lerp2(el, hand, 0.86f), 1.75f, 1.4f, 4f); }
            if (!armOff && D.Metal)
            {   // ref 1's gauntlet: a flared cuff over the wrist
                var c0 = Lerp2(el, hand, 0.6f); var c1 = Lerp2(el, hand, 0.88f); float cl = Hyp(c1.x - c0.x, c1.y - c0.y);
                Tube(Body, new[] { V3(c0.x, c0.y, 1.5f), V3(c1.x, c1.y, 1.85f) }, (info, q) => Mathf.Abs(q.V) > 0.8f || q.S > cl - 0.35f ? TrimTone(D, info) : PlateTone(D, info, -0.04f));
            }
            // the elbow cop
            if (!armOff) FillEll(Body, el.x, el.y, 1.15f, 1.15f, (u, v) => D.Plate.At(Cl01(0.35f + (u + v) * 0.3f - (u * u + v * v < 0.15f ? 0.25f : 0f))));
            // the hand: a mitt, the fingers a row of pads; claws out for the Bluff
            bool up = raised > 0.5f, plated = D.Accurate && !armOff;
            var handC = plated ? D.Plate : SkinR;   // ref 3: plated gauntlet hands
            FillEll(Body, hand.x, hand.y, 1.35f, 1.4f, (u, v) => handC.At(Cl01(0.45f + (u + v) * 0.25f - (plated && u + v < -0.9f ? 0.35f : 0f))));
            for (int k = -1; k <= 1; k++) Dot(Body, hand.x + k * 0.6f, hand.y + (up ? -1.0f : 1.0f), handC.At(plated ? 0.95f : 0.2f));
            if (claws > 0f)
                for (int k = -1; k <= 1; k++)
                {
                    float dy = up ? -1f : 1f, x0 = hand.x + k * 0.7f, y0 = hand.y + dy * 0.9f;
                    Line(Front, Pts(x0, y0, x0 + k * 0.35f, y0 + dy * 2.6f * claws, x0 + k * 0.35f + 0.35f, y0 + dy * 3.1f * claws), 1.4f, (u, sx, sy) => u > 0.55f ? White : ClawLo);
                }
            if (!_noPauldron && !IsOff(P, side < 0 ? "plR" : "plL")) Pauldron(D, P, side);
            // the deck in her right hand: three cards fanned
            if (holding) for (int i = 0; i < 3; i++) Card(D, hand.x + i * 0.7f - 0.6f, hand.y - 1.8f - i * 0.4f, false, 0f);
            if (side > 0 && P.Tell == Tell.Sleeve) { float wx = Lerp(el.x, hand.x, 0.72f) + 1.4f, wy = Lerp(el.y, hand.y, 0.72f) - 0.6f; Card(D, wx, wy, true, 0f); Glint(Front, wx + 0.6f, wy - 1.2f, 1f, 4); }
        }
        static void Pauldron(Design D, Pose P, int s)
        {
            if (D.Accurate) { BigPauldron(D, P, s); return; }
            for (int k = 2; k >= 0; k--)
            {
                float cx = s * (7.4f * Sh + 0.2f + k * 0.35f), cy = -44.2f + k * 1.35f, rx = 2.75f - k * 0.15f, ry = 1.75f; int kk = k;
                Part(cx - rx - 0.3f, cy - ry - 0.3f, cx + rx + 0.3f, cy + ry * 0.6f + 0.3f, (x, y) =>
                {
                    float u = (x - cx) / rx, v = (y - cy) / ry, d = Hyp(u, v); if (y > cy + ry * 0.55f) return -1f;
                    return d > 1f ? -(d - 1f) * 2f : 1.6f * Mathf.Sqrt(1f - d * d) + 4.5f - kk * 0.4f;
                }, info =>
                {
                    float v = (info.Ly - cy) / ry;
                    if (v > 0.38f) return D.GoldTrim ? GoldTone(D, info, 0.15f) : D.Plate.At(0.95f);
                    return PlateTone(D, info, 0f);
                }, 1.6f);
            }
            float tat = P.Tatter; int spikes = tat > 0.75f ? (s < 0 ? 1 : 0) : tat > 0.4f ? 1 : 2;
            if (!D.NoSpikes)
                for (int k = 0; k < 2; k++)
                {
                    float dx = k == 0 ? 1.2f : 2.6f, dy = k == 0 ? 0f : 1.4f, len = 2.6f;
                    var a = V(s * (7.4f * Sh + dx), -45f + dy);
                    if (k >= spikes) { Tube(Body, new[] { V3(a.x, a.y, 0.55f), V3(a.x + s * 0.5f, a.y - 0.6f, 0.45f) }, (info, q) => PlateTone(D, info, 0.2f)); continue; }   // broken off
                    var b = V(a.x + s * len * 0.66f, a.y - len);
                    Tube(Body, new[] { V3(a.x, a.y, 0.6f), V3(Lerp(a.x, b.x, 0.6f), Lerp(a.y, b.y, 0.6f), 0.32f), V3(b.x, b.y, 0.06f) }, (info, q) => D.GoldTrim && info.Ly < b.y + 0.6f ? GoldTone(D, info) : PlateTone(D, info, -0.05f));
                }
        }

        // ------------------------------------------------------------------ a tarot card: the cat-and-moon back, or its face

        static bool _noPauldron;   // from behind the pauldrons go on after the cape
        static bool _noCard;   // round 26: the deck hidden (her hands under the cape, seen from behind)
        static void Card(Design D, float cx, float cy, bool faceUp, float tilt)
        {
            if (_noCard) return;
            const float w = 1.05f, h = 1.55f; float ca = Mathf.Cos(tilt), sa = Mathf.Sin(tilt);
            float xa = Mathf.Min(PX(cx - 2f), PX(cx + 2f)), xb = Mathf.Max(PX(cx - 2f), PX(cx + 2f));
            for (int y = Fl(PY(cy - 2f)); y <= PY(cy + 2f); y++)
                for (int x = Fl(xa); x <= xb; x++)
                {
                    float dx = LX(x) - cx, dy = LY(y) - cy, u = dx * ca + dy * sa, v = -dx * sa + dy * ca;
                    if (Mathf.Abs(u) > w || Mathf.Abs(v) > h) continue;
                    bool rim = Mathf.Abs(u) > w - 0.28f || Mathf.Abs(v) > h - 0.28f;
                    var c = faceUp ? (rim ? CardF[2] : CardF[0]) : (rim ? D.Gold[2] : Viol[1]);
                    if (!faceUp && !rim && Hyp(u, v + 0.25f) < 0.42f && Hyp(u + 0.18f, v + 0.33f) > 0.36f) c = D.Gold[1];   // the moon
                    if (faceUp && !rim && Hyp(u, v) < 0.35f) c = Crim[2];
                    Front.Put(x, y, c);
                }
        }

        // ------------------------------------------------------------------ the band over the cat eye; the mask worn as a crown

        static void Band(Design D, Pose P)
        {
            if (P.Fall > 0f) return;
            float slip = P.Slip;
            float Shf(float x) => slip * 3.4f * Sm((x + 2.4f) / 5.2f);   // it slips down off the cat eye, pivoting at her human brow
            const float BW = 1.45f;
            float Yc(float x) => -53.1f - 0.07f * (x - 2.8f) - 0.43f * Mathf.Pow(Mathf.Max(0f, 1.2f - x), 1.2f) + Shf(x);
            Part(-7.2f, -60.5f, 8.5f, -48f, (x, y) =>
            {
                if (x < -6.9f || x > 7.2f) return -1f;
                float d = Mathf.Abs(y - Yc(x)); if (d > BW) return -(d - BW) * 2f;
                return 6f + 0.5f * Mathf.Cos(d / BW * Mathf.PI / 2f) + 1.6f * Mathf.Sqrt(Mathf.Max(0f, 1f - Sq(x / 7.4f)));
            }, info => Tone(Crim, info, 0.02f, 0.3f, 10f, RibbonTint), 1.6f);
            // the knot at her cat-side temple, two tails hanging
            float kx = 6.8f, ky = -53.0f + Shf(6.8f);
            FillEll(Body, kx, ky, 1.15f, 0.95f, (u, v) => Crim.At(Cl01(0.3f + (u + v) * 0.3f)));
            for (int j = 0; j < 2; j++)
            {
                var tp = new Vector2[8];
                for (int i = 0; i <= 7; i++) tp[i] = V(kx + 0.6f + i * 0.5f + j * 0.7f, ky + 0.8f + i * 1.05f + Mathf.Sin(P.T * 3f + i * 0.7f + j * 1.6f) * i * 0.18f + j * 0.5f);
                Stroke(Body, tp, u => Lerp(1.6f, 1.0f, u), (u, sx, sy) => Crim.At(u > 0.86f ? 0.8f : sx > 0f ? 0.55f : 0.3f));
            }
        }
        static void BandFloor(Design D, Pose P)
        {
            var pts = new Vector2[13]; for (int i = 0; i <= 12; i++) pts[i] = V(-6f + i * 1.1f, -0.2f + Mathf.Sin(i * 1.3f) * 0.45f);
            Stroke(Front, pts, 1.3f, (u, sx, sy) => Crim.At(sy < -0.3f ? 0.25f : 0.55f));
            Stroke(Front, Pts(6.6f, 0f, 8.4f, 0.5f, 10f, 0.2f), 0.9f, (u, sx, sy) => Crim.At(0.5f));
        }
        static readonly Color MaskFrown = Rgb(160, 156, 176), MaskTear = Rgb(154, 208, 255);
        static void MaskCrown(Design D, Pose P)
        {
            const float cx = 0f, cy = -60.6f, size = 2.55f;
            // the coin-flip: turned about its upright, as wide as the cosine of the turn (never quite nothing), the faces swapped past halfway
            float turn = P.Tell == Tell.Mask ? (float.IsNaN(P.MaskTurn) ? 1f : Mathf.Clamp01(P.MaskTurn)) : 0f;
            float swap = turn > 0.5f ? -1f : 1f, wide = Mathf.Max(Convergence.Core.Tuning.Fortuna.MaskEdge, Mathf.Abs(Mathf.Cos(Mathf.PI * turn)));
            Part(cx - size - 0.3f, cy - size - 0.3f, cx + size + 0.3f, cy + size + 0.3f, (x, y) =>
            {
                float u = (x - cx) / size / wide, v = (y - cy) / size, d = u * u + v * v * 1.1f; if (d > 1f) return -(Mathf.Sqrt(d) - 1f) * 3f * wide;
                float h = 1.4f * Mathf.Sqrt(1f - d) + 7f;
                h -= 0.6f * Exp(-Sq((Mathf.Abs(u) - 0.45f) / 0.18f) - Sq((v + 0.2f) / 0.12f));   // the mock's s loop: once, s > 0
                return h;
            }, info =>
            {
                float u = (info.Lx - cx) / size / wide * swap, v = (info.Ly - cy) / size; bool L2 = u < 0f;
                if (wide < 0.3f) return GoldTone(D, info, 0.05f);   // edge on: only its gilt edge shows
                if (wide < 0.6f && Mathf.Abs(u) > 0.75f) return D.Gold[1];   // turning: the rim catches
                if (Sq(Mathf.Abs(u) - 0.45f) / 0.03f + Sq(v + 0.2f) / 0.012f < 1f) return Out;   // the eye holes
                if (Mathf.Abs(u) < 0.07f) return D.Gold[2];
                if (L2 && u < -0.12f && u > -0.8f && Mathf.Abs(v - (0.55f - 1.5f * Sq(u + 0.45f))) < 0.09f) return D.Gold[3];   // the smile
                if (!L2 && u > 0.12f && u < 0.8f && Mathf.Abs(v - (0.42f + 1.5f * Sq(u - 0.45f))) < 0.09f) return MaskFrown;   // the frown
                if (!L2 && Sq(u - 0.52f) / 0.008f + Sq(v - 0.12f) / 0.02f < 1f) return MaskTear;   // the tear
                return L2 ? Tone(PorcW, info, 0f, 0.8f, 20f) : Tone(PorcD, info, 0f, 1f, 30f);
            }, 1.4f);
            for (int s = -1; s <= 1; s += 2) Line(Body, Pts(s * 2.2f, -59f, s * 3.6f, -57.6f), 1.4f, () => Crim.At(0.5f));   // the ties into her hair
            if (swap < 0f) Glint(Front, cx + 1.6f, cy - 1.7f, 1f, 5);
        }
    }
}
