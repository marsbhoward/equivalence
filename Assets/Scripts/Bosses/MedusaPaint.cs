using System;
using System.Collections.Generic;
using UnityEngine;
using T = Convergence.Core.Tuning.MedusaLook;
using WP = Convergence.Bosses.WreathePainter;

namespace Convergence.Bosses
{
    /// <summary>
    /// Medusa painted at the player's density (the Oracle, slender: the user's redesign signed off 2026-12-07; the mock's
    /// painter, scratchpad medusa-look/medusa.js, ported). Every part is a height field (h &gt; 0 inside) lit from the upper
    /// left; a tube's field is its nearest segment, worked out segment by segment over each one's own box.
    ///
    /// Local coordinates are the old figure's body texels: lx right of her centre line, ly DOWN from the top of her head
    /// (0) to the foot of her coil (50); the coil's middle (<see cref="Base"/>) is her root. Four texels to each: 112.5 a
    /// unit. The frame is the Wreathe's (<see cref="WreathePainter"/>), so its plane and ramps are shared.
    ///
    /// Painted ONCE and cached, as the Wreathe is: the coil (its back loops, the tail down from her waist, its front
    /// loops), the torso, the gem (dark, gold, bright), the arms (at rest, the scales held high or hanging, the free hand
    /// rising to the blindfold), the scales at each step of their tilt and lying on the floor, the tail's tip, and her head
    /// and crown as whole frames - calm, hissing or limp, the third eye shut or open, the blindfold over her eyes or torn
    /// down - through one loop of the crown's sway. What she needs first is painted when she spawns; the rest one piece
    /// a frame after (<see cref="PaintAhead"/>). Every sprite shares one pivot: her root.
    ///
    /// The mock outlines her whole silhouette and draws contact lines only between the parts of one group (the coil, her
    /// upper body, her head). Here each piece is outlined on its own, except where it lies over a piece drawn beneath it
    /// in her resting pose (<see cref="Finish"/>): the same lines, and none missing when a piece moves.
    /// </summary>
    public static class MedusaPainter
    {
        public const int S = WP.S, W = WP.W, H = WP.H, CX = WP.CX, TOP = WP.TOP;
        /// <summary>The coil's middle (her root), and the foot of the coil.</summary>
        public const int Base = 45, Height = 50;
        public const int Frames = T.LoopFrames;
        const int AnchorUp = H - (TOP + Base * S);   // her root, in rows from the frame's bottom (40)

        static float PX(float lx) => WP.PX(lx);
        static float PY(float ly) => WP.PY(ly);
        static float LX(int x) => (x + 0.5f - CX) / S;
        static float LY(int y) => (y + 0.5f - TOP) / S;
        /// <summary>Old body texels to world units (28.125 a unit).</summary>
        public static float Units(float texels) => texels * S / T.Ppu;
        /// <summary>Old body texels to world units, on whole pixels of the frame.</summary>
        public static float Snap(float texels) => Mathf.Round(texels * S) / T.Ppu;
        static float Sm(float t) => WP.Sm(t);
        static float Cl(float v) => Mathf.Clamp01(v);

        // ------------------------------------------------------------------ colour (the Oracle)

        static Color Hex(string h) => new(Convert.ToByte(h.Substring(0, 2), 16) / 255f, Convert.ToByte(h.Substring(2, 2), 16) / 255f, Convert.ToByte(h.Substring(4, 2), 16) / 255f, 1f);
        static readonly WP.Ramp Skin = new("eef2e6", "c6d4c2", "98ac9a", "6a8070", "40544a");
        static readonly WP.Ramp Scale = new("b6dcc4", "80b49a", "548a74", "34604f", "1a3a2e");
        static readonly WP.Ramp Belly = new("f2eed8", "d2caa8", "a49c7c", "6e6852");
        static readonly WP.Ramp Hair = new("b4dcbc", "7cae8e", "4e7c64", "2c4c3c", "16281f");
        static readonly WP.Ramp Scalp = new("4a5e52", "2e3e34", "1a241e");
        static readonly WP.Ramp Linen = new("ffffff", "f0ebe0", "cfc6b4", "9c927e");
        static readonly WP.Ramp Bronze = new("fff0c0", "f2c66a", "c08a30", "7a5418", "3a260a");
        static readonly Color Out = Hex("0d0b0e"), Mouth = Hex("6e2a34"), TearC = Hex("120c10"), SnakeEye = Hex("e04040"), GlowC = Hex("ffd65a");
        static readonly Color EyeHi = Hex("ffffff"), EyeMid = Hex("e6ecef"), EyeLo = Hex("b9c3c8");
        static readonly Color RimC = new(140 / 255f, 150 / 255f, 196 / 255f, 1f);
        static readonly Color[] Reds = { Hex("ffe9e4"), Hex("ff9a8a"), Hex("ff4a3a"), Hex("c02020"), Hex("701010") };
        static readonly Vector3 Light = new Vector3(-0.55f, 0.65f, 0.55f).normalized;

        // ------------------------------------------------------------------ a lit mass

        public struct Info { public float Lx, Ly, H, Val; public int X, Y; }
        struct Q { public float S, V, R; }

        static float[] _f = new float[0];
        static readonly List<int> _painted = new();

        /// <summary>The mock's grid round a box: frame pixels gx.. gx + gw - 1, gy.. gy + gh - 1.</summary>
        static void Grid(float bx0, float by0, float bx1, float by1, out int gx, out int gy, out int gw, out int gh)
        {
            int x0 = Mathf.Clamp(Mathf.FloorToInt(PX(bx0)) - 3, 2, W - 3), x1 = Mathf.Clamp(Mathf.CeilToInt(PX(bx1)) + 3, 2, W - 3);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(PY(by0)) - 3, 2, H - 3), y1 = Mathf.Clamp(Mathf.CeilToInt(PY(by1)) + 3, 2, H - 3);
            gx = x0 - 2; gy = y0 - 2; gw = x1 - x0 + 5; gh = y1 - y0 + 5;
        }

        /// <summary>A part: <paramref name="field"/> its height at a frame pixel (h &gt; 0 inside), <paramref name="shade"/> its
        /// colour. A contact line where it lies over a part painted before it (a lower id).</summary>
        static void Mass(WP.Plane B, byte id, float bx0, float by0, float bx1, float by1, Func<int, int, float> field, Func<Info, Color> shade, float k = 1f, float contact = 0.55f)
        {
            Grid(bx0, by0, bx1, by1, out int gx, out int gy, out int w, out int hh);
            if (_f.Length < w * hh) _f = new float[w * hh];
            var F = _f;
            for (int y = 0; y < hh; y++) for (int x = 0; x < w; x++) F[y * w + x] = field(gx + x, gy + y);
            float Hc(int i) => Mathf.Max(0f, F[i]);
            _painted.Clear();
            for (int y = 2; y < hh - 2; y++)
                for (int x = 2; x < w - 2; x++)
                {
                    int i = y * w + x; float h = F[i]; if (h <= 0f) continue;
                    float gxv = (Hc(i + 2) + Hc(i + 1) - Hc(i - 1) - Hc(i - 2)) / 1.5f, gyv = (Hc(i + 2 * w) + Hc(i + w) - Hc(i - w) - Hc(i - 2 * w)) / 1.5f;
                    var n = new Vector3(-gxv * k, gyv * k, 1f).normalized;
                    float lam = Vector3.Dot(n, Light);
                    int X = gx + x, Y = gy + y;
                    var info = new Info { Lx = LX(X), Ly = LY(Y), H = h, Val = 1.12f - lam * 1.1f, X = X, Y = Y };
                    B.Put(X, Y, shade(info), 1f, id); _painted.Add(Y * B.Wd + X - B.X0);
                }
            if (contact > 0f)
                foreach (int i in _painted)
                {
                    if (B.L[i] != id) continue;
                    bool Under(int j) => j >= 0 && j < B.A.Length && B.A[j] > 0.5f && B.L[j] != 0 && B.L[j] != id && B.L[j] < id;
                    if (Under(i - 1) || Under(i + 1) || Under(i - B.Wd) || Under(i + B.Wd)) B.C[i] = Color.LerpUnclamped(B.C[i], Out, contact);
                }
        }

        static Func<int, int, float> Analytic(Func<float, float, float> f) => (X, Y) => f(LX(X), LY(Y));

        static float[] _tb = new float[0], _ts = new float[0], _tv = new float[0], _tr = new float[0];

        /// <summary>A tube through (x, y, r) points: each pixel's nearest segment (by how deep inside it it lies), its
        /// length along and its side across (-1 .. 1). The mock asked every segment at every pixel; each segment here
        /// visits only its own box, the same answer.</summary>
        static void Tube(WP.Plane B, byte id, IList<Vector3> tp, Func<Info, Q, Color> shade, float k = 1f, float contact = 0.55f)
        {
            float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f;
            foreach (var p in tp) { x0 = Mathf.Min(x0, p.x - p.z); x1 = Mathf.Max(x1, p.x + p.z); y0 = Mathf.Min(y0, p.y - p.z); y1 = Mathf.Max(y1, p.y + p.z); }
            float bx0 = x0 - 1f, by0 = y0 - 1f, bx1 = x1 + 1f, by1 = y1 + 1f;
            Grid(bx0, by0, bx1, by1, out int gx, out int gy, out int gw, out int gh);
            int n = gw * gh;
            if (_tb.Length < n) { _tb = new float[n]; _ts = new float[n]; _tv = new float[n]; _tr = new float[n]; }
            var best = _tb; var ss = _ts; var vv = _tv; var rr = _tr;
            for (int i = 0; i < n; i++) { best[i] = -1e9f; ss[i] = 0f; vv[i] = 0f; rr[i] = 1f; }
            float acc = 0f;
            for (int s = 0; s < tp.Count - 1; s++)
            {
                float ax = tp[s].x, ay = tp[s].y, ar = tp[s].z, bx = tp[s + 1].x, by = tp[s + 1].y, rb = tp[s + 1].z;
                float vx = bx - ax, vy = by - ay, L2 = vx * vx + vy * vy; if (L2 == 0f) L2 = 1e-6f;
                float L = Mathf.Sqrt(L2), m = Mathf.Max(ar, rb) + 1f;
                float lo = Mathf.Min(ax, bx) - m, hi = Mathf.Max(ax, bx) + m, top = Mathf.Min(ay, by) - m, bot = Mathf.Max(ay, by) + m;
                int X0 = Mathf.Max(gx, Mathf.CeilToInt(lo * S + CX - 0.5f) - 1), X1 = Mathf.Min(gx + gw - 1, Mathf.FloorToInt(hi * S + CX - 0.5f) + 1);
                int Y0 = Mathf.Max(gy, Mathf.CeilToInt(top * S + TOP - 0.5f) - 1), Y1 = Mathf.Min(gy + gh - 1, Mathf.FloorToInt(bot * S + TOP - 0.5f) + 1);
                for (int Y = Y0; Y <= Y1; Y++)
                {
                    float ly = LY(Y); if (ly < top || ly > bot) continue;
                    for (int X = X0; X <= X1; X++)
                    {
                        float lx = LX(X); if (lx < lo || lx > hi) continue;
                        float t = Mathf.Clamp01(((lx - ax) * vx + (ly - ay) * vy) / L2), qx = ax + vx * t, qy = ay + vy * t, r = ar + (rb - ar) * t;
                        float d2 = (lx - qx) * (lx - qx) + (ly - qy) * (ly - qy), sc = r * r - d2;
                        int i = (Y - gy) * gw + (X - gx);
                        if (sc > best[i]) { best[i] = sc; ss[i] = acc + t * L; vv[i] = ((lx - qx) * (-vy) + (ly - qy) * vx) / L / r; rr[i] = r; }
                    }
                }
                acc += L;
            }
            Mass(B, id, bx0, by0, bx1, by1,
                (X, Y) => { float b = best[(Y - gy) * gw + (X - gx)]; return b > 0f ? Mathf.Sqrt(b) : -1f; },
                info => { int i = (info.Y - gy) * gw + (info.X - gx); return shade(info, new Q { S = ss[i], V = vv[i], R = rr[i] }); }, k, contact);
        }

        /// <summary>A stroke through body points, <paramref name="w"/> texels wide (the mock's, with a part id).</summary>
        static void Stroke(WP.Plane B, IList<Vector2> pts, Func<float, float> w, Func<float, Color> col, Func<float, float> alpha, byte id = 0)
        {
            for (int k = 0; k < pts.Count - 1; k++)
            {
                Vector2 p = pts[k], q = pts[k + 1];
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(p, q) * S * 1.5f));
                for (int j = 0; j < n; j++)
                {
                    float u = (k + j / (float)n) / (pts.Count - 1), x = p.x + (q.x - p.x) * j / n, y = p.y + (q.y - p.y) * j / n;
                    float R = Mathf.Max(0.5f, w(u) * S / 2f), a = alpha(u); var c = col(u);
                    for (float dy = -R; dy <= R; dy += 1f) for (float dx = -R; dx <= R; dx += 1f)
                            if (dx * dx + dy * dy <= R * R + 0.3f) B.Put(PX(x) + dx - 0.5f, PY(y) + dy - 0.5f, c, a, id);
                }
            }
        }

        /// <summary>Scales along a tube: rows across its length, each lit at its top and shaded at its lower edge.</summary>
        static float ScaleAdj(Q q, float size = 1.3f)
        {
            int a = Mathf.FloorToInt(q.S / size); float fs = q.S / size - a, b = (q.V * q.R + (a % 2) * size * 0.5f) / size, fb = b - Mathf.Floor(b);
            return (fs > 0.78f || fb < 0.08f ? 0.2f : 0f) + (fs < 0.18f ? -0.12f : 0f);
        }
        static Color TailShade(Info i, Q q) => Scale.At(i.Val + ScaleAdj(q));
        static Color SnakeShade(Info i, Q q)
        {
            var c = Hair.At(i.Val + ScaleAdj(q, 0.7f) * 0.6f);
            return q.V > 0.55f ? Color.LerpUnclamped(c, Belly.At(i.Val), 0.6f) : c;
        }
        static Color Metal(Info i)
        {
            var c = Bronze.At(i.Val);
            return i.Val < 0.15f ? Color.LerpUnclamped(c, Color.white, (0.15f - i.Val) * 4f) : c;
        }

        // ------------------------------------------------------------------ the coil

        const int CoilN = 70;
        static Vector4 CoilPt(int i)
        {
            float u = i / (float)CoilN, a = Mathf.PI / 2f + u * 2f * 6.283f, rx = 8.5f + u * 7.5f, ry = 2.6f + u * 1.8f, cy = 40.5f + u * 5.5f;
            return new Vector4(Mathf.Cos(a) * rx, cy + Mathf.Sin(a) * ry, 3.4f - u * 0.8f, Mathf.Sin(a));
        }
        /// <summary>The coil's runs on one side (its front loops, or its back), each a tube.</summary>
        static List<List<Vector3>> Runs(bool frontSide)
        {
            var outR = new List<List<Vector3>>(); var cur = new List<Vector3>();
            for (int i = 0; i <= CoilN; i++)
            {
                var p = CoilPt(i);
                if ((p.w >= 0f) == frontSide) cur.Add(new Vector3(p.x, p.y, p.z));
                else if (cur.Count > 0) { outR.Add(cur); cur = new List<Vector3>(); }
            }
            if (cur.Count > 0) outR.Add(cur);
            outR.RemoveAll(r => r.Count < 2);
            return outR;
        }

        const byte CoilBackId = 10, TipId = 38, FloorId = 39;
        static byte _tailDownId, _frontFirst, _frontLast;

        /// <summary>Two loops on the floor (the back arcs first), the tail down from her waist with its pale banded belly,
        /// then the front arcs.</summary>
        static void Coil(WP.Plane B)
        {
            byte id = CoilBackId;
            foreach (var r in Runs(false)) Tube(B, id++, r, TailShade);
            var down = new List<Vector3>();
            for (int i = 0; i <= 10; i++) down.Add(new Vector3(Mathf.Sin(i * 0.3f) * 1.2f, 29f + i * 1.1f, 4.4f - i * 0.06f));
            _tailDownId = id;
            Tube(B, id++, down, (info, q) =>
            {
                if (Mathf.Abs(q.V) < 0.5f) { bool band = (q.S / 1.05f) % 1f > 0.8f; return Belly.At(info.Val * 0.8f + (band ? 0.28f : 0f) - 0.05f); }
                return TailShade(info, q);
            });
            _frontFirst = id;
            foreach (var r in Runs(true)) Tube(B, id++, r, TailShade);
            _frontLast = (byte)(id - 1);
        }

        /// <summary>The tip, flicking out from the end of the coil (one loop of the sway, <paramref name="t"/> its clock).</summary>
        static void Tip(WP.Plane B, float t)
        {
            var e = CoilPt(CoilN); var tb = new List<Vector3>();
            for (int i = 0; i <= 12; i++) { float u = i / 12f; tb.Add(new Vector3(e.x + i * 0.95f, e.y + Mathf.Sin(i * 0.5f - t * 3.2f) * u * 1.5f - u * u * 4f, 2.6f * (1f - u) + 0.4f)); }
            Tube(B, TipId, tb, TailShade);
        }

        /// <summary>Open: the scales on the floor, the beam lying askew, both pans upturned.</summary>
        static void FloorScales(WP.Plane B)
        {
            Tube(B, FloorId, new[] { new Vector3(-25, 44, 0.45f), new Vector3(-19, 45, 0.55f), new Vector3(-13, 46, 0.45f) }, (i, _) => Metal(i));
            byte id = FloorId + 1;
            foreach (var (cx, cy) in new[] { (-27.5f, 46.6f), (-11f, 48.2f) })
                Mass(B, id++, cx - 4, cy - 3, cx + 4, cy + 1, Analytic((lx, ly) =>
                {
                    float u = (lx - cx) / 3.3f, v = (ly - cy) / 1.6f; if (v > 0.15f || u * u + v * v >= 1f) return -1f;
                    return 1.3f * Mathf.Sqrt(1f - u * u - v * v);
                }), Metal);
        }

        // ------------------------------------------------------------------ the torso (slender)

        const float Sh = 5.1f, Chest = 4.7f, Waist = 3.0f, Hip = 4.2f, Bust = 1.0f, CupS = 0.88f, ArmK = 0.85f;
        const float Bcx = 2.35f * CupS, Bcy = 20f + (CupS - 1f) * 1.2f, Brx = 2.35f * CupS, Bup = 2.9f * CupS, Bdn = 2.05f * CupS;
        static float Lerp(float a, float b, float k) => a + (b - a) * k;
        static float HwT(float ly) => ly < 15f ? 1.7f : ly < 17.2f ? 1.7f + (Sh - 1.7f) * Sm((ly - 15f) / 2.2f) : ly < 21f ? Lerp(Sh, Chest, (ly - 17.2f) / 3.8f)
                                    : ly < 25.5f ? Lerp(Chest, Waist, Sm((ly - 21f) / 4.5f)) : Lerp(Waist, Hip, Sm((ly - 25.5f) / 3.5f));
        static float Cup(float lx, float ly, float s) { float dy = ly - Bcy, a = (lx - s * Bcx) / Brx, b = dy / (dy < 0f ? Bup : Bdn); return a * a + b * b; }
        static float CupD(float lx, float ly) => Mathf.Min(Cup(lx, ly, -1f), Cup(lx, ly, 1f));
        static float Knot(float lx, float ly) { float a = lx / 0.68f, b = (ly - Bcy - 0.75f) / 0.66f; return a * a + b * b; }
        static float Bump(float lx) => Mathf.Max(0f, Mathf.Cos(Mathf.Clamp((Mathf.Abs(lx) - Bcx) / (Brx * 1.25f), -1f, 1f) * Mathf.PI / 2f));
        static float WrapTop(float lx) => Bcy + 0.15f - 1.3f * Bump(lx) + 1.1f * Mathf.Exp(-lx * lx / 0.9f);
        static float WrapBot(float lx) => Bcy + 1.55f + 0.55f * Bump(lx);
        static bool InWrap(float lx, float ly) => (ly > WrapTop(lx) && ly < WrapBot(lx) && Mathf.Abs(lx) < HwT(ly) + 0.1f) || Knot(lx, ly) < 1f;
        /// <summary>The halter's ties: from the band's top edge over the outer side of each breast up to the sides of her
        /// neck, and round behind it.</summary>
        static float TieD(float lx, float ly)
        {
            float s = lx < 0f ? -1f : 1f, ax = s * (Bcx + Brx * 0.45f), ay = WrapTop(ax) + 0.35f, bx = s * 1.98f, by = 14.9f, vx = bx - ax, vy = by - ay;
            float u = Mathf.Clamp01(((lx - ax) * vx + (ly - ay) * vy) / (vx * vx + vy * vy)), dx = lx - ax - vx * u, dy = ly - ay - vy * u;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        const byte TorsoId = 60, ArmFreeId = 70, ArmScalesId = 72, ScalesId = 80, ChainId = 99, HeadId = 100, RaisedId = 200;

        /// <summary>Bare shoulders, the linen halter (one band across her bust, twisted low between her breasts, its ties up
        /// round her neck), the bronze girdle, scales from the hips.</summary>
        static void Torso(WP.Plane B)
        {
            Mass(B, TorsoId, -8, 12.5f, 8, 31.5f, Analytic((lx, ly) =>
            {
                if (ly < 12.8f || ly > 31.2f) return -1f;
                float hw = HwT(ly), sd = Mathf.Abs(lx) - hw; if (sd >= 0f) return -sd;
                float h = Mathf.Sqrt(Cl(1f - (lx / (hw + 0.4f)) * (lx / (hw + 0.4f)))) * 2.6f;
                for (int s = -1; s <= 1; s += 2) { float d = Cup(lx, ly, s); if (d < 1f) h += Bust * Mathf.Sqrt(1f - d) * (ly > Bcy ? 1.1f : 0.85f); }
                if (InWrap(lx, ly)) h += 0.22f;
                if (ly < WrapTop(lx) + 0.4f && TieD(lx, ly) < 0.32f && !(ly < 15.6f && Mathf.Abs(lx) < HwT(ly) - 0.1f && Mathf.Abs(lx) < 1.9f)) h += 0.18f;
                h -= 0.35f * Mathf.Exp(-((lx * lx) + (ly - 25.2f) * (ly - 25.2f)) / 0.25f);   // the navel
                h += 0.3f * Mathf.Exp(-((Mathf.Abs(lx) - 3.6f) * (Mathf.Abs(lx) - 3.6f)) / 1.2f - ((ly - 16.6f) * (ly - 16.6f)) / 0.6f);   // the collarbones' ends
                return h * Mathf.Sqrt(Cl(-sd / 1.2f)) + 0.01f;
            }), info =>
            {
                float lx = info.Lx, ly = info.Ly;
                if (ly >= 28.6f) return Scale.At(info.Val + ScaleAdj(new Q { S = ly, V = lx / 4.5f, R = 4.5f }));
                if (ly >= 27f && ly < 28.6f) { bool stud = Mathf.Abs(((lx + 20f) % 1.6f) - 0.8f) < 0.22f && ly > 27.4f && ly < 28.2f; return Bronze.At(info.Val - (stud ? 0.35f : 0.05f)); }
                if (InWrap(lx, ly))
                {
                    if (Knot(lx, ly) < 1f) { float kk = Knot(lx, ly); return Linen.At(info.Val * 0.7f + (kk > 0.55f ? 0.28f : 0f) + (Mathf.Sin(Mathf.Atan2(ly - Bcy, lx) * 3f) > 0.6f ? 0.12f : 0f)); }
                    // folds fanning out from the knot across each breast, a hemmed edge
                    float r = Mathf.Sqrt(lx * lx + (ly - Bcy) * (ly - Bcy)), ang = Mathf.Atan2(ly - Bcy, Mathf.Abs(lx)), fold = Mathf.Sin(ang * 4.5f + r * 0.35f) * (r < 4.5f ? 1f : 0.4f);
                    bool edge = (ly - WrapTop(lx) < 0.35f || WrapBot(lx) - ly < 0.3f) && Knot(lx, ly) > 1.2f;
                    return Linen.At(info.Val * 0.75f + (fold > 0.72f ? 0.16f : fold < -0.85f ? -0.06f : 0f) + (edge ? 0.18f : 0f) - 0.04f);
                }
                if (ly < WrapTop(lx) + 0.4f && TieD(lx, ly) < 0.32f && !(ly < 15.6f && Mathf.Abs(lx) < 1.9f)) return Linen.At(info.Val * 0.75f + (TieD(lx, ly) > 0.2f ? 0.15f : 0f));   // never across her throat
                if (Mathf.Abs(lx) < 0.28f && ly > Bcy - 1.8f && ly < WrapTop(lx)) return Skin.At(info.Val + 0.22f);   // the cleavage
                // the crease under each breast, and the shadow the wrap and ties cast on her skin
                float dd = CupD(lx, ly), shade = dd > 1f && dd < 1.35f && ly > Bcy + 0.8f ? 0.2f * (1.35f - dd) / 0.35f : 0f;
                if (ly < WrapTop(lx) + 0.4f && TieD(lx, ly) < 0.6f) shade += 0.12f;
                return Skin.At(info.Val + shade);
            }, 1.1f);
        }

        /// <summary>The gem at her girdle: 0 dark, 1 gold (its light round it), 2 gold and bright (the beat while open).</summary>
        static void Gem(WP.Plane B, int state)
        {
            for (float y = -0.9f; y <= 0.9f; y += 0.25f)
                for (float x = -0.9f; x <= 0.9f; x += 0.25f)
                {
                    float m = Mathf.Abs(x) + Mathf.Abs(y); if (m >= 0.95f) continue;
                    var c = m > 0.7f ? Out : state == 0 ? Scale.At(0.6f + (x + y) * 0.2f) : state == 1 ? Bronze.At(0.05f + (x + y) * 0.15f) : Color.LerpUnclamped(Bronze.At((x + y) * 0.1f), Color.white, 0.3f);
                    B.At(x, 27.8f + y, c);
                }
            if (state > 0) B.Glow(0f, 27.8f, 4f, GlowC, state == 1 ? 0.3f : 0.55f);
        }

        // ------------------------------------------------------------------ the arms and the scales

        const float Sx = Sh * 0.88f, DX = Sx - 5.3f;
        static Vector3 J(float x, float y, float r) => new(x, y, r * ArmK);
        static readonly Vector3[] FreeRest = { J(Sx, 16.8f, 1.5f), J(6.6f + DX, 19.2f, 1.25f), J(7.6f + DX, 22.4f, 1.05f), J(6.9f + DX, 25.3f, 0.95f), J(5.7f + DX * 0.6f, 27.6f, 0.8f) };
        static readonly Vector2 FreeRestHand = new(5.4f + DX * 0.6f, 28.2f);
        static readonly Vector3[] ScalesUp = { J(-Sx, 16.8f, 1.5f), J(-8f - DX * 0.5f, 15.4f, 1.25f), J(-11.2f, 13.6f, 1.05f), J(-13.4f, 9.8f, 0.95f), J(-14.8f, 6.2f, 0.8f) };
        static readonly Vector2 ScalesUpHand = new(-14.9f, 5.3f);
        static readonly Vector3[] ScalesDown = { J(-Sx, 16.8f, 1.5f), J(-6.8f - DX, 19.5f, 1.2f), J(-7.8f - DX, 22.6f, 1.05f), J(-8.4f - DX, 25.5f, 0.95f), J(-8.7f - DX, 27.8f, 0.8f) };
        static readonly Vector2 ScalesDownHand = new(-8.8f - DX, 28.6f);
        /// <summary>The free hand rising to the blindfold through the gaze's tell: halfway, gripping it over her eyes,
        /// holding it torn down at her neck.</summary>
        static readonly Vector3[][] Raised =
        {
            new[] { J(Sx, 16.8f, 1.5f), J(6.9f, 17.6f, 1.25f), J(8.4f, 18.0f, 1.05f), J(8.0f, 15.0f, 0.95f), J(7.0f, 12.6f, 0.8f) },
            new[] { J(Sx, 16.8f, 1.5f), J(6.9f, 15.4f, 1.25f), J(8.6f, 13.2f, 1.05f), J(6.9f, 11.0f, 0.95f), J(5.2f, 9.6f, 0.8f) },
            new[] { J(Sx, 16.8f, 1.5f), J(6.6f, 17.9f, 1.25f), J(7.8f, 18.8f, 1.05f), J(5.8f, 17.0f, 0.95f), J(4.0f, 15.4f, 0.8f) },
        };
        static readonly Vector2[] RaisedHand = { new(6.6f, 11.8f), new(4.6f, 9.1f), new(3.4f, 14.8f) };

        /// <summary>An arm (gold armlets on the upper arm) and its hand.</summary>
        static void Arm(WP.Plane B, byte id, Vector3[] pts, Vector2 hand)
        {
            Tube(B, id, pts, (info, q) => q.S > 1.6f && q.S < 2.3f ? Bronze.At(info.Val - 0.1f) : Skin.At(info.Val), 1f, 0.45f);
            float x = hand.x, y = hand.y;
            Mass(B, (byte)(id + 1), x - 2, y - 2, x + 2, y + 2, Analytic((lx, ly) =>
            {
                float a = (lx - x) / 1.15f, b = (ly - y) / 1.0f, d = a * a + b * b;
                return d < 1f ? 1.4f * Mathf.Sqrt(1f - d) : -1f;
            }), info => Skin.At(info.Val), 1f, 0.5f);
        }

        /// <summary>The scales of justice from her fist: a post, the beam (tipped <paramref name="tilt"/> radians as her
        /// gaze fills), its pivot, two pans on chains.</summary>
        static void HeldScales(WP.Plane B, float tilt)
        {
            const float px = -15f, py = 7f, L = 7f;
            float dx = Mathf.Cos(tilt) * L, dy = Mathf.Sin(tilt) * L;
            byte id = ScalesId;
            Tube(B, id++, new[] { new Vector3(px, 3.6f, 0.42f), new Vector3(px, py, 0.42f) }, (i, _) => Metal(i));
            Tube(B, id++, new[] { new Vector3(px - dx, py - dy, 0.45f), new Vector3(px, py, 0.55f), new Vector3(px + dx, py + dy, 0.45f) }, (i, _) => Metal(i));
            Mass(B, id++, px - 1.3f, py - 1.3f, px + 1.3f, py + 1.3f, Analytic((lx, ly) => { float d = Mathf.Abs(lx - px) + Mathf.Abs(ly - py); return d < 1.1f ? 1.2f * (1.1f - d) : -1f; }), Metal);
            for (int s = -1; s <= 1; s += 2)
            {
                float ex = px + s * dx, ey = py + s * dy;
                for (int k = -1; k <= 1; k++)
                    Stroke(B, new[] { new Vector2(ex, ey), new Vector2(ex + k * 2.7f, ey + 6.6f) }, _ => 0.2f, u => Bronze.At(0.55f + (Mathf.FloorToInt(u * 12f) % 2) * 0.15f), _ => 1f, ChainId);
                Mass(B, id++, ex - 4, ey + 5.5f, ex + 4, ey + 9.5f, Analytic((lx, ly) =>
                {
                    float u = (lx - ex) / 3.3f, v = (ly - ey - 7f) / 1.5f; if (v < -0.2f || u * u + v * v >= 1f) return -1f;
                    return 1.3f * Mathf.Sqrt(1f - u * u - v * v);
                }), info => info.Ly < ey + 7.1f ? Bronze.At(0.15f) : Metal(info));
            }
        }

        // ------------------------------------------------------------------ the head and crown

        /// <summary>Her head as one frame: the crown's ring behind it, her scalp and the serpents of her hair, a face with
        /// no light in its eyes, the blindfold (over her eyes, or torn down round her neck with her blank eyes bare) and
        /// its trailing ends, the six heads breaking out of the crown (reared and hissing, or limp), the two across her
        /// brow and the third eye between them. <paramref name="crown"/>: 0 calm, 1 hissing, 2 limp. <paramref name="t"/>:
        /// the loop's clock.</summary>
        static void Head(WP.Plane B, int crown, bool third, bool down, float t)
        {
            float hiss = crown == 1 ? 0.6f : 0f, limp = crown == 2 ? 0.6f : 0f, th = third ? 1f : 0f, wob = t * 3.2f * (crown == 1 ? 2f : 1f);
            Vector2 RingPt(float a) { float w = Mathf.Sin(a * 5f + wob) * (0.35f + hiss * 0.3f); return new Vector2(Mathf.Cos(a) * (5.1f + w), 5.2f + Mathf.Sin(a) * (2.4f + w * 0.6f)); }
            byte id = HeadId;

            // the crown's back: the ring of serpents behind her head
            var ring = new List<Vector3>();
            for (float a = Mathf.PI * 0.95f; a <= Mathf.PI * 2.05f; a += 0.06f) { var p = RingPt(a); ring.Add(new Vector3(p.x, p.y, 0.8f)); }
            Tube(B, id++, ring, SnakeShade);

            // her scalp and the crown's roots; the face
            Mass(B, id++, -5.5f, 2.5f, 5.5f, 14.5f, Analytic((lx, ly) =>
            {
                float rx = 4.3f * (1f - 0.3f * Sm((ly - 9.5f) / 4.3f)), a = lx / rx, b = (ly - 8.6f) / 5.1f, d = a * a + b * b;
                if (d >= 1f) return -(Mathf.Sqrt(d) - 1f) * 4f;
                return 2.6f * Mathf.Sqrt(1f - d) + (ly > 9.5f && ly < 11f && Mathf.Abs(lx - 0.3f) < 0.5f ? 0.5f : 0f);   // a nose
            }), info => info.Ly < 6.2f || (Mathf.Abs(info.Lx) > 3.2f && info.Ly < 11.2f) ? Scalp.At(info.Val * 0.9f) : Skin.At(info.Val), 1.2f);
            // her hair is serpents: bodies looping over her scalp
            for (int k = 0; k < 4; k++)
            {
                var tb = new List<Vector3>(); float y0 = 3.8f + k * 0.6f, a0 = -3.6f + k * 0.5f;
                for (int i = 0; i <= 10; i++) { float u = i / 10f; tb.Add(new Vector3(a0 + u * (7.2f - k), y0 + Mathf.Sin(u * 3.14f * 1.5f + k) * 0.55f - Mathf.Sin(u * 3.14f) * (0.9f - k * 0.15f), 0.62f - k * 0.04f)); }
                Tube(B, id++, tb, SnakeShade, 1f, 0.5f);
            }
            // brows, eyes (blank white, bare at the look), lips, the nostril's shadow
            for (int s = -1; s <= 1; s += 2) for (float x = 0.8f; x <= 2.9f; x += 0.25f) B.At(s * x + 0.1f, 7.5f + (x - 1.8f) * (x - 1.8f) * 0.12f, Skin.At(0.82f), 0.8f);
            if (down)
                for (int s = -1; s <= 1; s += 2)
                    for (float y = -0.7f; y <= 0.7f; y += 0.25f)
                        for (float x = -1.1f; x <= 1.1f; x += 0.25f)
                        {
                            float a = x / 0.95f, b = y / (0.48f - Mathf.Abs(x) * 0.12f), d = a * a + b * b, X = s * 1.75f + x, Y = 9f + y - x * s * 0.08f;
                            if (d < 1f) B.At(X, Y, y > 0.15f ? EyeLo : d > 0.6f ? EyeMid : EyeHi);
                            else if (d < 1.9f && y < 0f) B.At(X, Y, Scalp[2]);
                        }
            for (float x = -1.4f; x <= 1.1f; x += 0.25f) B.At(x, 12f, Mathf.Abs(x + 0.15f) < 0.9f ? Mouth : Skin.At(0.75f));
            for (float x = -1f; x <= 0.6f; x += 0.25f) B.At(x, 12.4f, Color.LerpUnclamped(Mouth, Skin[1], 0.5f));
            B.At(0.5f, 11.1f, Skin.At(0.85f)); B.At(-0.3f, 11.1f, Skin.At(0.7f)); B.At(1f, 11.1f, Skin.At(0.9f));

            // the blindfold: white linen over her eyes; torn down, it lies round her neck. Its ends trail
            float fy = down ? 14.7f : 8.9f, fw = down ? 2.5f : 4.8f;
            Mass(B, id++, -6, fy - 2, 6, fy + 2, Analytic((lx, ly) =>
            {
                float yc = fy + Mathf.Abs(lx) * (down ? 0.05f : 0.1f) + Mathf.Sin(lx * 1.2f) * 0.15f;
                float sd = Mathf.Max(Mathf.Abs(lx) - fw, Mathf.Abs(ly - yc) - 0.85f); if (sd >= 0f) return -sd;
                return (Mathf.Sqrt(Cl(1f - (lx / (fw + 1f)) * (lx / (fw + 1f)))) * 2f + 0.25f * Mathf.Sin((lx + ly) * 2.4f)) * Mathf.Sqrt(Cl(-sd / 0.5f)) + 0.01f;
            }), info => Linen.At(info.Val * 0.75f + 0.02f));
            for (int s2 = 0; s2 < 2; s2++)
            {
                var tb = new List<Vector3>();
                for (int i = 0; i <= 8; i++) { float u = i / 8f; tb.Add(new Vector3(fw + 0.5f + i * 0.85f, fy - 0.3f + s2 * 0.9f + Mathf.Sin(t * 6.4f + i * 0.8f + s2 * 2f) * u * 1.6f + i * 0.25f, 0.5f - u * 0.15f)); }
                float lift = 0.1f + s2 * 0.15f;
                Tube(B, id++, tb, (info, _) => Linen.At(info.Val * 0.75f + lift));
            }

            // the crown's front: six heads breaking out of it (reared when it hisses, limp when she is open), and the two
            // across her brow, parting when the third eye opens
            for (int k = 0; k < 6; k++)
            {
                float a = Mathf.PI * (1.06f + k * (0.88f / 5f)); var p0 = RingPt(a);
                int len = 3 + Mathf.RoundToInt(hiss * 3f);
                float outA = a * 0.8f + (-Mathf.PI / 2f) * 0.2f + Mathf.Cos(a) * 0.35f, curl = (k % 2 == 1 ? 1f : -1f) * (0.9f + hiss * 0.4f);
                var pts = new List<Vector2> { p0 };
                for (int i = 1; i <= len; i++)
                {
                    float u = i / (float)len, aa = outA + Mathf.Sin(t * 3.2f + k + u * 5f) * 0.55f * (1f - hiss * 0.5f) * (1f - limp) + curl * u * u * (1f - hiss * 0.6f) + limp * 1.6f * u * (Mathf.Cos(a) > 0f ? 1f : -1f);
                    pts.Add(pts[i - 1] + new Vector2(Mathf.Cos(aa), Mathf.Sin(aa)));
                }
                Snake(B, ref id, pts, 0.62f, hiss);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                var pts = new List<Vector2>();
                for (int i = 0; i <= 9; i++)
                {
                    float u = i / 9f, part = th * 4.5f;
                    pts.Add(new Vector2(-s * 5f + s * u * 9.5f - s * part * u, 6f + Mathf.Sin(u * 3.14f) * 0.7f + (s < 0 ? 0f : 0.35f) - th * u * 1.6f + Mathf.Sin(t * 3.2f + u * 5f) * 0.2f));
                }
                Snake(B, ref id, pts, 0.62f * 0.85f, hiss);
            }
            // the third eye: red, upright, between the brow serpents
            if (third)
                for (float y = -1.6f; y <= 1.6f; y += 0.25f)
                    for (float x = -0.9f; x <= 0.9f; x += 0.25f)
                    {
                        float d = (x / 0.9f) * (x / 0.9f) + (y / 1.6f) * (y / 1.6f); if (d > 1f) continue;
                        B.At(x, 6.2f + y, d > 0.75f ? Out : Mathf.Abs(x) < 0.2f && Mathf.Abs(y) < 1f ? Reds[4] : Reds[d < 0.3f ? 1 : 2]);
                    }
        }

        /// <summary>A serpent: its body tapering along the points, a wedge head with a red eye; hissing, a forked tongue.</summary>
        static void Snake(WP.Plane B, ref byte id, List<Vector2> pts, float r, float hiss)
        {
            var tb = new List<Vector3>(pts.Count);
            for (int i = 0; i < pts.Count; i++) tb.Add(new Vector3(pts[i].x, pts[i].y, r * (1f - 0.25f * i / pts.Count)));
            Tube(B, id++, tb, SnakeShade, 1f, 0.4f);
            Vector2 p = pts[pts.Count - 1], q = pts[pts.Count - 2];
            float ang = Mathf.Atan2(p.y - q.y, p.x - q.x), ca = Mathf.Cos(ang), sa = Mathf.Sin(ang), hl = 1.7f * r / 0.62f, hw = 0.85f * r / 0.62f;
            Mass(B, id++, p.x - 3, p.y - 3, p.x + 3, p.y + 3, Analytic((lx, ly) =>
            {
                float u = (lx - p.x) * ca + (ly - p.y) * sa, v = -(lx - p.x) * sa + (ly - p.y) * ca; if (u < -0.6f || u > hl) return -1f;
                float w = u < 0.3f ? hw : hw * (1f - (u - 0.3f) / (hl - 0.3f) * 0.75f), sd = Mathf.Abs(v) - w;
                return sd >= 0f ? -sd : 1.2f * Mathf.Sqrt(Cl(-sd / 0.4f));
            }), info => Hair.At(info.Val), 1f, 0.5f);
            float side = ca > 0f ? 1f : -1f, ex = p.x + ca * hl * 0.35f - sa * hw * 0.45f * side, ey = p.y + sa * hl * 0.35f + ca * hw * 0.45f * side;
            B.At(ex, ey, SnakeEye); B.At(ex + 0.25f, ey, SnakeEye);
            if (hiss > 0.3f)
            {
                for (float u = 0f; u < 1.6f; u += 0.25f) B.At(p.x + ca * (hl + u), p.y + sa * (hl + u) + 0.2f, Reds[2]);
                B.At(p.x + ca * (hl + 1.8f) - sa * 0.25f, p.y + sa * (hl + 1.8f) + ca * 0.25f, Reds[1]);
                B.At(p.x + ca * (hl + 1.8f) + sa * 0.25f, p.y + sa * (hl + 1.8f) - ca * 0.25f, Reds[1]);
            }
        }

        /// <summary>Black tears run from her bare eyes, <paramref name="share"/> of their length.</summary>
        static void Tears(WP.Plane B, float share)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                float x0 = s * 2.4f;
                Stroke(B, new[] { new Vector2(x0, 9.4f), new Vector2(x0 + s * 0.15f, 10.8f), new Vector2(x0 - s * 0.1f, 12.2f), new Vector2(x0 + s * 0.1f, 13.4f) },
                    u => 0.45f * (1f - u * 0.4f), _ => TearC, u => u <= share + 0.001f ? 1f : 0f);
            }
        }

        static void Shadow(WP.Plane B)
        {
            for (float y = -3f; y <= 3f; y += 0.25f) for (float x = -19f; x <= 19f; x += 0.25f) if (x * x / 324f + y * y / 6.25f <= 1f) B.At(x, Height + y, Out, 0.45f);
        }

        // ------------------------------------------------------------------ pieces: cropped, rimmed, outlined

        /// <summary>Which pieces of her resting pose cover a frame pixel, one bit per group.</summary>
        [Flags] enum M : byte { None = 0, Tail = 1, Tip = 2, Torso = 4, Arms = 8, Scales = 16, Head = 32, All = 63 }
        static byte[] _rest;

        sealed class Crop { public int X0, Y0, Wd, Ht; public Color[] C; public float[] A; public bool[] Own; public string Name; }

        /// <summary>The pixels <paramref name="take"/> keeps, with a margin for the outline.</summary>
        static Crop Take(WP.Plane B, Func<int, bool> take, string name)
        {
            int minX = int.MaxValue, maxX = -1, minY = int.MaxValue, maxY = -1;
            for (int i = 0; i < B.A.Length; i++)
            {
                if (B.A[i] <= 0f || !take(i)) continue;
                int x = i % B.Wd, y = i / B.Wd;
                if (x < minX) minX = x; if (x > maxX) maxX = x; if (y < minY) minY = y; if (y > maxY) maxY = y;
            }
            if (maxX < 0) return null;
            var c = new Crop { X0 = minX - 2, Y0 = minY - 2, Wd = maxX - minX + 5, Ht = maxY - minY + 5, Name = name };
            c.C = new Color[c.Wd * c.Ht]; c.A = new float[c.Wd * c.Ht]; c.Own = new bool[c.Wd * c.Ht];
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                {
                    int i = y * B.Wd + x; if (B.A[i] <= 0f || !take(i)) continue;
                    int j = (y - c.Y0) * c.Wd + (x - c.X0);
                    c.C[j] = B.C[i]; c.A[j] = B.A[i]; c.Own[j] = B.A[i] >= 0.5f;
                }
            return c;
        }

        /// <summary>Marks the crop's solid pixels in the resting pose's map.</summary>
        static void Mark(Crop c, M m)
        {
            if (c == null) return;
            _rest ??= new byte[W * H];
            for (int y = 0; y < c.Ht; y++) for (int x = 0; x < c.Wd; x++)
                    if (c.Own[y * c.Wd + x]) { int fx = c.X0 + x, fy = c.Y0 + y; if (fx >= 0 && fy >= 0 && fx < W && fy < H) _rest[fy * W + fx] |= (byte)m; }
        }

        static readonly List<int> _ring = new();
        /// <summary>A piece made a sprite: a cool rim on its solid edges turned from the light (right and below) where the
        /// figure ends there (<paramref name="rimOf"/>: what else of the resting pose counts as figure), and a dark outline
        /// round it - except where it lies over <paramref name="below"/>, pieces drawn beneath it (the mock has no line
        /// there; the parts of one group have their contact lines already).</summary>
        static Sprite Finish(Crop c, M below, M rimOf, bool outline = true)
        {
            if (c == null) return null;
            int w = c.Wd, h = c.Ht;
            bool Rest(int fx, int fy, M m) => _rest != null && fx >= 0 && fy >= 0 && fx < W && fy < H && (_rest[fy * W + fx] & (byte)m) != 0;
            bool Own(int x, int y) => x >= 0 && y >= 0 && x < w && y < h && c.Own[y * w + x];
            if (rimOf != (M)255)
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int j = y * w + x; if (!c.Own[j]) continue;
                        bool R = Own(x + 1, y) || Rest(c.X0 + x + 1, c.Y0 + y, rimOf), D = Own(x, y + 1) || Rest(c.X0 + x, c.Y0 + y + 1, rimOf);
                        if (!R || !D) c.C[j] = Color.LerpUnclamped(c.C[j], RimC, 0.2f);
                    }
            if (outline)
            {
                _ring.Clear();
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        if (Own(x, y)) continue;
                        if ((Own(x - 1, y) || Own(x + 1, y) || Own(x, y - 1) || Own(x, y + 1)) && !Rest(c.X0 + x, c.Y0 + y, below)) _ring.Add(y * w + x);
                    }
                foreach (int j in _ring)
                {
                    float o = c.A[j], a = 0.95f;
                    if (o <= 0f) { c.C[j] = Out; c.A[j] = a; }
                    else { float na = o + a * (1f - o); c.C[j] = Color.LerpUnclamped(c.C[j], Out, a / na); c.A[j] = na; }
                }
            }
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int j = y * w + x; if (c.A[j] <= 0f) continue;
                    var col = c.C[j]; col.a = c.A[j];
                    px[(h - 1 - y) * w + x] = col;   // rows bottom up
                }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave, name = "medusa." + c.Name };
            tex.SetPixels32(px); tex.Apply(false);
            float bottomRow = H - (c.Y0 + h);
            var s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2((CX - c.X0) / (float)w, (AnchorUp - bottomRow) / h), T.Ppu, 0, SpriteMeshType.FullRect);
            s.name = "medusa." + c.Name;
            return s;
        }

        // ------------------------------------------------------------------ the cache

        public sealed class Set
        {
            public Sprite Shadow, CoilBack, TailDown, CoilFront, FloorScales, Torso, ArmFree, ArmScalesUp, ArmScalesDown;
            public Sprite[] Gem = new Sprite[3], Tip = new Sprite[Frames], Scales = new Sprite[T.TiltSteps + 1], Raised = new Sprite[3], Tears = new Sprite[4];
            /// <summary>[crown 0 calm 1 hissing 2 limp, third eye shut/open, blindfold over/down, loop frame].</summary>
            public Sprite[,,,] Head = new Sprite[3, 2, 2, Frames];

            public Sprite TipAt(int f) => Tip[f] ?? Tip[0];
            public Sprite ScalesAt(int k) { while (k > 0 && Scales[k] == null) k--; return Scales[k]; }
            public Sprite RaisedAt(int k) { if (Raised[k] == null) PaintRaised(this, k); return Raised[k]; }
            public Sprite TearsAt(int k) { if (Tears[k - 1] == null) PaintTears(this, k); return Tears[k - 1]; }
            /// <summary>Her head for a look: hissing with the blindfold down reads as calm; limp is one still frame.</summary>
            public Sprite HeadAt(int crown, bool third, bool down, int f)
            {
                if (down && crown == 1) crown = 0;
                if (crown == 2) { down = false; f = 0; }
                int e = third ? 1 : 0, d = down ? 1 : 0;
                var s = Head[crown, e, d, f] ?? Head[crown, e, d, 0];
                if (s == null) { PaintHead(this, crown, e, d, 0); s = Head[crown, e, d, 0]; }
                return s;
            }
        }

        static Set _set;            // non-readonly: re-made after a domain reload
        static WP.Plane _p;
        static float[] _tailA, _torsoA, _upA; static byte[] _tailL, _torsoL, _upL;
        static readonly List<Action<Set>> _jobs = new();
        static int _job, _paintedFrame = -1;
        /// <summary>How long the first paint took, step by step (ms).</summary>
        public static string Timings = "";

        static WP.Plane P() => _p ??= new WP.Plane(0, W, H);
        static float LoopClock(int f) => f * T.LoopSeconds / Frames;
        static void Save(WP.Plane B, out float[] a, out byte[] l) { a = (float[])B.A.Clone(); l = (byte[])B.L.Clone(); }
        static void Restore(WP.Plane B, float[] a, byte[] l) { B.Clear(); Array.Copy(a, B.A, a.Length); Array.Copy(l, B.L, l.Length); }
        static bool Between(byte v, byte lo, byte hi) => v >= lo && v <= hi;

        /// <summary>What she needs the moment she appears, painted now; the rest is queued for <see cref="PaintAhead"/>.</summary>
        public static Set Pieces()
        {
            if (_set != null && _set.Torso != null && _set.Head[0, 0, 0, 0] != null) return _set;
            var set = new Set(); var B = P(); _rest = new byte[W * H];
            var sw = System.Diagnostics.Stopwatch.StartNew(); var log = new System.Text.StringBuilder();
            void Lap(string what) { log.Append(what).Append(' ').Append(sw.ElapsedMilliseconds).Append("; "); sw.Restart(); }

            // the coil: back loops, the tail down, front loops, together (their contact lines land here)
            B.Clear(); Coil(B); Save(B, out _tailA, out _tailL); Lap("coil");
            var coilBack = Take(B, i => Between(B.L[i], CoilBackId, (byte)(_tailDownId - 1)), "coil.back");
            var tailDown = Take(B, i => B.L[i] == _tailDownId, "tail.down");
            var coilFront = Take(B, i => Between(B.L[i], _frontFirst, _frontLast), "coil.front");
            Restore(B, _tailA, _tailL); Tip(B, 0f); var tip0 = Take(B, i => B.L[i] == TipId, "tip0");
            Restore(B, _tailA, _tailL); FloorScales(B); var floor = Take(B, i => B.L[i] >= FloorId && B.L[i] < TorsoId, "scales.floor"); Lap("tip, floor");

            // her upper body: the torso, then the arms over it, then the scales over those
            B.Clear(); Torso(B); Save(B, out _torsoA, out _torsoL); var torso = Take(B, i => B.L[i] == TorsoId, "torso"); Lap("torso");
            Arm(B, ArmFreeId, FreeRest, FreeRestHand); Arm(B, ArmScalesId, ScalesUp, ScalesUpHand); Save(B, out _upA, out _upL);
            var armFree = Take(B, i => Between(B.L[i], ArmFreeId, ArmFreeId + 1), "arm.free");
            var armUp = Take(B, i => Between(B.L[i], ArmScalesId, ArmScalesId + 1), "arm.scales");
            Restore(B, _torsoA, _torsoL); Arm(B, ArmFreeId, FreeRest, FreeRestHand); Arm(B, ArmScalesId, ScalesDown, ScalesDownHand);
            var armDown = Take(B, i => Between(B.L[i], ArmScalesId, ArmScalesId + 1), "arm.scales.down"); Lap("arms");
            Restore(B, _upA, _upL); HeldScales(B, 0f); var scales0 = Take(B, i => Between(B.L[i], ScalesId, ChainId), "scales0"); Lap("scales");

            // her head, calm, blindfolded, the loop's first frame
            B.Clear(); Head(B, 0, false, false, 0f); var head0 = Take(B, _ => true, "head0"); Lap("head");

            Mark(coilBack, M.Tail); Mark(tailDown, M.Tail); Mark(coilFront, M.Tail); Mark(tip0, M.Tip); Mark(torso, M.Torso);
            Mark(armFree, M.Arms); Mark(armUp, M.Arms); Mark(scales0, M.Scales); Mark(head0, M.Head);

            set.CoilBack = Finish(coilBack, M.None, M.All);
            set.TailDown = Finish(tailDown, M.Tail, M.All);
            set.CoilFront = Finish(coilFront, M.Tail, M.All);
            set.Tip[0] = Finish(tip0, M.Tail, M.All & ~M.Tip);
            set.FloorScales = Finish(floor, M.Tail | M.Tip, M.All & ~M.Scales);
            set.Torso = Finish(torso, M.Tail | M.Tip, M.All);
            set.ArmFree = Finish(armFree, M.Tail | M.Tip | M.Torso, M.All & ~M.Arms);
            set.ArmScalesUp = Finish(armUp, M.Tail | M.Tip | M.Torso, M.All & ~M.Arms);
            set.ArmScalesDown = Finish(armDown, M.Tail | M.Tip | M.Torso, M.All & ~M.Arms);
            set.Scales[0] = Finish(scales0, M.Tail | M.Tip | M.Torso | M.Arms, M.All & ~M.Scales);
            set.Head[0, 0, 0, 0] = Finish(head0, M.Tail | M.Tip | M.Torso | M.Arms | M.Scales, M.All & ~M.Head);
            for (int g = 0; g < 3; g++) { B.Clear(); Gem(B, g); set.Gem[g] = Finish(Take(B, _ => true, "gem" + g), M.None, (M)255, false); }
            B.Clear(); Shadow(B); set.Shadow = Finish(Take(B, _ => true, "shadow"), M.None, (M)255, false); Lap("finish");

            _set = set;
            Queue();
            Timings = log.ToString();
            return set;
        }

        /// <summary>The rest of her, in the order she is likely to need it: the idle loop, the gaze (the scales tipping,
        /// her hand rising, the blindfold torn down, her tears), the hiss, her open slump, then everything again with the
        /// third eye open.</summary>
        static void Queue()
        {
            _jobs.Clear(); _job = 0;
            for (int f = 1; f < Frames; f++) { int ff = f; _jobs.Add(s => PaintTip(s, ff)); }
            for (int f = 1; f < Frames; f++) { int ff = f; _jobs.Add(s => PaintHead(s, 0, 0, 0, ff)); }
            for (int k = 1; k <= T.TiltSteps; k++) { int kk = k; _jobs.Add(s => PaintScales(s, kk)); }
            for (int k = 0; k < 3; k++) { int kk = k; _jobs.Add(s => PaintRaised(s, kk)); }
            for (int f = 0; f < Frames; f++) { int ff = f; _jobs.Add(s => PaintHead(s, 0, 0, 1, ff)); }
            for (int k = 1; k <= 4; k++) { int kk = k; _jobs.Add(s => PaintTears(s, kk)); }
            for (int f = 0; f < Frames; f++) { int ff = f; _jobs.Add(s => PaintHead(s, 1, 0, 0, ff)); }
            _jobs.Add(s => PaintHead(s, 2, 0, 0, 0));
            for (int f = 0; f < Frames; f++) { int ff = f; _jobs.Add(s => PaintHead(s, 0, 1, 0, ff)); }
            for (int f = 0; f < Frames; f++) { int ff = f; _jobs.Add(s => PaintHead(s, 0, 1, 1, ff)); }
            for (int f = 0; f < Frames; f++) { int ff = f; _jobs.Add(s => PaintHead(s, 1, 1, 0, ff)); }
            _jobs.Add(s => PaintHead(s, 2, 1, 0, 0));
        }

        /// <summary>Paints the next queued piece - at most one a frame, whoever asks.</summary>
        public static void PaintAhead()
        {
            if (_set == null || Time.frameCount == _paintedFrame) return;
            _paintedFrame = Time.frameCount;
            while (_job < _jobs.Count)
            {
                var job = _jobs[_job++];
                int before = Painted(_set);
                job(_set);
                if (Painted(_set) != before) return;   // already painted on demand: take the next one
            }
        }

        /// <summary>DEV/tests: everything PaintAhead would paint over the coming frames, now.</summary>
        public static void PaintAllNow() { Pieces(); while (_job < _jobs.Count) _jobs[_job++](_set); }
        public static int Remaining => _jobs.Count - _job;

        static int Painted(Set s)
        {
            int n = 0;
            foreach (var x in s.Head) if (x != null) n++;
            foreach (var x in s.Tip) if (x != null) n++;
            foreach (var x in s.Scales) if (x != null) n++;
            foreach (var x in s.Raised) if (x != null) n++;
            foreach (var x in s.Tears) if (x != null) n++;
            return n;
        }

        static void PaintTip(Set set, int f)
        {
            if (set.Tip[f] != null) return;
            var B = P(); Restore(B, _tailA, _tailL); Tip(B, LoopClock(f));
            set.Tip[f] = Finish(Take(B, i => B.L[i] == TipId, "tip" + f), M.Tail, M.All & ~M.Tip);
        }

        static void PaintScales(Set set, int k)
        {
            if (set.Scales[k] != null) return;
            var B = P(); Restore(B, _upA, _upL); HeldScales(B, k / (float)T.TiltSteps * T.TiltMax);
            set.Scales[k] = Finish(Take(B, i => Between(B.L[i], ScalesId, ChainId), "scales" + k), M.Tail | M.Tip | M.Torso | M.Arms, M.All & ~M.Scales);
        }

        static void PaintHead(Set set, int crown, int third, int down, int f)
        {
            if (set.Head[crown, third, down, f] != null) return;
            var B = P(); B.Clear(); Head(B, crown, third == 1, down == 1, crown == 2 ? 0f : LoopClock(f));
            set.Head[crown, third, down, f] = Finish(Take(B, _ => true, $"head{crown}{third}{down}.{f}"), M.Tail | M.Tip | M.Torso | M.Arms | M.Scales, M.All & ~M.Head);
        }

        /// <summary>Her free hand rising (0 halfway, 1 gripping the blindfold over her eyes, 2 holding it torn down at her
        /// neck): painted over her torso and her head, so its contact lines fall on both; drawn over her head.</summary>
        static void PaintRaised(Set set, int k)
        {
            if (set.Raised[k] != null) return;
            var B = P(); Restore(B, _torsoA, _torsoL); Head(B, 0, false, k == 2, 0f);
            Arm(B, RaisedId, Raised[k], RaisedHand[k]);
            set.Raised[k] = Finish(Take(B, i => Between(B.L[i], RaisedId, RaisedId + 1), "arm.raised" + k), M.Tail | M.Tip | M.Torso | M.Scales | M.Head, M.All & ~M.Arms);
        }

        static void PaintTears(Set set, int k)
        {
            if (set.Tears[k - 1] != null) return;
            var B = P(); B.Clear(); Tears(B, k / 4f);
            set.Tears[k - 1] = Finish(Take(B, _ => true, "tears" + k), M.None, (M)255, false);
        }
    }
}
