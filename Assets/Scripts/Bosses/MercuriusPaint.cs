using System;
using System.Collections.Generic;
using UnityEngine;
using T = Convergence.Core.Tuning.MercuriusLook;
using WP = Convergence.Bosses.WreathePainter;

namespace Convergence.Bosses
{
    /// <summary>
    /// Mercurius painted at the player's density (the user's redesign signed off 2026-12-09, rounds 1-12; the mock's
    /// painter, scratchpad mercurius-look/: engine.inc, mercurius.js, skulls.js skullMix, hybrid.js relic2, moments.js,
    /// ported). A2: the Relic's coil of water and its tail, the Wyrm's torso and near-straight neck and raised bronze
    /// forelegs, the Relic's halo, bat wings of water on bronze spars and belly scales; the mixed skull (the Relic's with
    /// hollow sockets lit by water, the viper's jaw bones, the fossil's horns). Abyss water; heavily worn bronze (tarnish,
    /// patina in the hollows, worn edges, cracks, scratches, pits) with green patina in bloom; azure eyes.
    ///
    /// Local coordinates are the mock's body texels: lx right of its centre line, ly DOWN; shapes are written in u, the
    /// height above the floor's water (<see cref="G"/> - ly). Four frame pixels to a texel: 112.5 a unit.
    ///
    /// Painted ONCE and cached: each part of its resting pose (both wings, the halo, the coil's back, the tail, the body
    /// - torso, the coil's front and the neck - the belly scales, both forelegs, the skull), the same with its water
    /// pale (open, in the recovery), the forelegs lifted, the four stumps sealed with patina, each limb as water (the
    /// recovery's see-through limb) and in six bronze pieces, the pattern's spout through a turn, the coil's foam, the
    /// sequence's shapes, the burst of a hit, the ring of a regrown limb, the waterline, and its death (the water drained
    /// in steps, the skull dark-eyed and tipping over). Every sprite shares one pivot: its root, under the coil.
    ///
    /// The parts of one pose are painted in the mock's order on one plane, so each lies over what it lay over there and
    /// its contact lines land as they did; each is taken whole by its group tag. Each is outlined on its own, except
    /// where it lies over a part drawn beneath it in the resting pose (<see cref="Finish"/>).
    /// </summary>
    public static class MercuriusPainter
    {
        public const int S = 4, W = 460, H = 440, CX = 230, TOP = 40, G = 95;
        /// <summary>Its root, in rows from the frame's bottom.</summary>
        public const int AnchorUp = H - (TOP + G * S);
        public const int PieceCount = Core.Tuning.Mercurius.Pieces, Limbs = Mercurius.LimbCount;

        /// <summary>The parts of its resting pose, back to front (as the mock paints them).</summary>
        public enum Part { WingL, WingR, Halo, CoilBack, Tail, Body, Armour, ClawL, ClawR, Skull, Count }
        /// <summary>The stumps: the forelegs', the wings'.</summary>
        public const int StumpClawL = 0, StumpClawR = 1, StumpWingL = 2, StumpWingR = 3;

        public static float PX(float lx) => CX + lx * S;
        public static float PY(float ly) => TOP + ly * S;
        static float LX(int x) => (x + 0.5f - CX) / S;
        static float LY(int y) => (y + 0.5f - TOP) / S;
        static float Y(float u) => G - u;
        static float U(float ly) => G - ly;
        /// <summary>Texels to world units, on whole pixels of the frame.</summary>
        public static float Snap(float texels) => Mathf.Round(texels * S) / T.Ppu;
        static float Hash(int x, int y, int s = 0) => WP.Hash(x, y, s);
        static float Vn(float x, float y, int s = 0) => WP.Vn(x, y, s);
        static float Fbm(float x, float y, int s = 0) => Vn(x, y, s) * 0.6f + Vn(x * 2.1f, y * 2.1f, s + 7) * 0.28f + Vn(x * 4.3f, y * 4.3f, s + 13) * 0.12f;
        static float Hyp(float a, float b) => Mathf.Sqrt(a * a + b * b);
        static Color Mix(Color a, Color b, float k) => Color.LerpUnclamped(a, b, k);
        static Vector3 V3(float x, float u, float r) => new(x, Y(u), r);

        // ------------------------------------------------------------------ colour

        static Color Hex(string h) => new(Convert.ToByte(h.Substring(0, 2), 16) / 255f, Convert.ToByte(h.Substring(2, 2), 16) / 255f, Convert.ToByte(h.Substring(4, 2), 16) / 255f, 1f);
        static Color Rgb(int r, int g, int b) => new(r / 255f, g / 255f, b / 255f, 1f);
        /// <summary>Key colours light to dark; <see cref="At"/> a tone between them in 12 steps (the mock's ramp).</summary>
        sealed class Ramp
        {
            readonly Color[] _k;
            public Ramp(params string[] hs) { _k = new Color[hs.Length]; for (int i = 0; i < hs.Length; i++) _k[i] = Hex(hs[i]); }
            public Ramp(Ramp r, Color toward, float k) { _k = new Color[r._k.Length]; for (int i = 0; i < _k.Length; i++) _k[i] = Mix(r._k[i], toward, k); }
            public Color this[int i] => _k[i];
            public Color At(float v)
            {
                v = Mathf.Floor(Mathf.Clamp(v, 0f, 0.999f) * 12f + 0.5f) / 12f * (_k.Length - 1);
                int i = Mathf.Min(_k.Length - 2, Mathf.FloorToInt(v));
                return Mix(_k[i], _k[i + 1], v - i);
            }
        }
        static readonly Color White = Color.white, Out = Hex("0d0b0e"), RimC = Rgb(140, 150, 196), SockDark = Rgb(16, 20, 24), None = new(0f, 0f, 0f, 0f);
        static readonly Color GlossC = Rgb(255, 246, 220), GhostRim = Rgb(236, 244, 255), Ivory = Rgb(246, 240, 226);
        static readonly Ramp Bronze = new("ffe6b0", "f2b066", "cf8240", "98552a", "5c3018", "2c160c");
        static readonly Ramp Verd = new("a8e6c8", "5fae90", "33705e");
        static readonly Ramp Bloom = new("d4f8e4", "96e0c0", "5cb898", "3a8a74", "245c50", "123430");
        static readonly Ramp Abyss = new("dce8ff", "8ea8e8", "5470c4", "34489a", "222e70", "141c48", "0a0e28");
        static readonly Ramp AbyssPale = new(Abyss, Rgb(196, 212, 246), T.Pale);
        static readonly Color EyeC = Hex("f2f6ff"), EyeGlowC = Hex("6f9cff"), DarkEye = Rgb(22, 26, 44), DarkGlow = Rgb(8, 10, 18);
        const float Gloss = 0.18f, GlossP = 18f, Wear = 1f, BloomAmt = 2f;
        static readonly Vector3 Light = new Vector3(-0.55f, 0.65f, 0.55f).normalized;
        static readonly Vector3 HV = (new Vector3(-0.55f, 0.65f, 0.55f).normalized + Vector3.forward).normalized;
        static float Spec(Vector3 n, float p) => Mathf.Pow(Mathf.Max(0f, Vector3.Dot(n, HV)), p);

        // what is being painted: pale water, the water drained above a level, a see-through limb of water, the bronze
        // alone, the eyes out
        static Ramp _water = Abyss;
        static float _drainU = float.PositiveInfinity, _ghost;
        static bool _bronzeOnly, _dark;
        static void Plain() { _water = Abyss; _drainU = float.PositiveInfinity; _ghost = 0f; _bronzeOnly = false; _dark = false; }

        // ------------------------------------------------------------------ a plane to paint on

        /// <summary>Straight colour + alpha, a part id per pixel (contact lines) and a group tag (which piece it is).</summary>
        sealed class Plane
        {
            public readonly Color[] C = new Color[W * H];
            public readonly float[] A = new float[W * H];
            public readonly byte[] L = new byte[W * H], Gp = new byte[W * H];
            public byte Cur;
            public void Clear() { Array.Clear(A, 0, A.Length); Array.Clear(L, 0, L.Length); Array.Clear(Gp, 0, Gp.Length); }
            public void Put(float fx, float fy, Color c, float a = 1f, byte l = 0)
            {
                int x = Mathf.FloorToInt(fx + 0.5f), y = Mathf.FloorToInt(fy + 0.5f);
                if (x < 0 || y < 0 || x >= W || y >= H || a <= 0.004f) return;
                int i = y * W + x; float o = A[i];
                if (a >= 1f || o <= 0f) { C[i] = c; A[i] = a >= 1f ? 1f : a; }
                else { float na = o + a * (1f - o); C[i] = Color.LerpUnclamped(C[i], c, a / na); A[i] = na; }
                if (l != 0) L[i] = l;
                Gp[i] = Cur;
            }
            public void At(float lx, float ly, Color c, float a = 1f) => Put(PX(lx) - 0.5f, PY(ly) - 0.5f, c, a);
        }

        // ------------------------------------------------------------------ a lit mass

        struct Info { public float Lx, Ly, H, Val; public Vector3 N; public int X, Y; }
        struct Q { public float S, V, R; }

        static float[] _f = new float[0];
        static readonly List<int> _painted = new();
        static byte _next = 10;
        static byte Next() => _next < 250 ? _next++ : _next;

        static void Grid(float bx0, float by0, float bx1, float by1, out int gx, out int gy, out int gw, out int gh)
        {
            int x0 = Mathf.Clamp(Mathf.FloorToInt(PX(bx0)) - 3, 2, W - 3), x1 = Mathf.Clamp(Mathf.CeilToInt(PX(bx1)) + 3, 2, W - 3);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(PY(by0)) - 3, 2, H - 3), y1 = Mathf.Clamp(Mathf.CeilToInt(PY(by1)) + 3, 2, H - 3);
            gx = x0 - 2; gy = y0 - 2; gw = x1 - x0 + 5; gh = y1 - y0 + 5;
        }

        /// <summary>A part: <paramref name="field"/> its height at a frame pixel, <paramref name="shade"/> its colour (clear:
        /// nothing there); a contact line where it lies over a part painted before it (a lower id). See-through as the
        /// water limb is.</summary>
        static void Mass(Plane B, float bx0, float by0, float bx1, float by1, Func<int, int, float> field, Func<Info, Color> shade, float k = 1f, float contact = 0.55f)
        {
            byte id = Next();
            Grid(bx0, by0, bx1, by1, out int gx, out int gy, out int w, out int hh);
            if (_f.Length < w * hh) _f = new float[w * hh];
            var F = _f;
            for (int y = 0; y < hh; y++) for (int x = 0; x < w; x++) F[y * w + x] = field(gx + x, gy + y);
            float Hc(int i) => Mathf.Max(0f, F[i]);
            float alpha = _ghost > 0f ? _ghost : 1f;
            _painted.Clear();
            for (int y = 2; y < hh - 2; y++)
                for (int x = 2; x < w - 2; x++)
                {
                    int i = y * w + x; float h = F[i]; if (h <= 0f) continue;
                    float gxv = (Hc(i + 2) + Hc(i + 1) - Hc(i - 1) - Hc(i - 2)) / 1.5f, gyv = (Hc(i + 2 * w) + Hc(i + w) - Hc(i - w) - Hc(i - 2 * w)) / 1.5f;
                    var n = new Vector3(-gxv * k, gyv * k, 1f).normalized;
                    float lam = Vector3.Dot(n, Light);
                    int X = gx + x, Yp = gy + y;
                    var c = shade(new Info { Lx = LX(X), Ly = LY(Yp), H = h, Val = 1.12f - lam * 1.1f, N = n, X = X, Y = Yp });
                    if (c.a <= 0f) continue;
                    c.a = 1f;
                    B.Put(X, Yp, c, alpha, id); _painted.Add(Yp * W + X);
                }
            foreach (int i in _painted)
            {
                if (B.L[i] != id) continue;
                bool Under(int j) => j >= 0 && j < B.A.Length && B.A[j] > 0.5f && B.L[j] != 0 && B.L[j] != id && B.L[j] < id;
                if (Under(i - 1) || Under(i + 1) || Under(i - W) || Under(i + W)) B.C[i] = Color.LerpUnclamped(B.C[i], Out, contact);
            }
        }

        static Func<int, int, float> Analytic(Func<float, float, float> f) => (X, Yp) => f(LX(X), LY(Yp));
        /// <summary>An ellipse's dome at (cx, cu) (the mock's ell).</summary>
        static Func<int, int, float> Ell(float cx, float cu, float rx, float ru, float top = 1.4f) => Analytic((lx, ly) =>
        {
            float d = ((lx - cx) / rx) * ((lx - cx) / rx) + ((U(ly) - cu) / ru) * ((U(ly) - cu) / ru);
            return d < 1f ? top * Mathf.Sqrt(1f - d) + 0.03f : -1f;
        });
        static void Box(float cx, float cu, float rx, float ru, out float x0, out float y0, out float x1, out float y1)
        { x0 = cx - rx - 1f; y0 = Y(cu + ru + 1f); x1 = cx + rx + 1f; y1 = Y(cu - ru - 1f); }
        static void MassAt(Plane B, float cx, float cu, float bx, float bu, Func<int, int, float> field, Func<Info, Color> shade, float contact = 0.55f)
        { Box(cx, cu, bx, bu, out float x0, out float y0, out float x1, out float y1); Mass(B, x0, y0, x1, y1, field, shade, 1f, contact); }

        static float[] _tb = new float[0], _ts = new float[0], _tv = new float[0], _tr = new float[0];

        /// <summary>A tube through (x, y, r) points: each pixel's nearest segment (by how deep inside it it lies), its
        /// length along and its side across (-1 .. 1). Each segment visits only its own box.</summary>
        static void Tube(Plane B, IList<Vector3> tp, Func<Info, Q, Color> shade, float contact = 0.55f)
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
                for (int Yp = Y0; Yp <= Y1; Yp++)
                {
                    float ly = LY(Yp); if (ly < top || ly > bot) continue;
                    for (int X = X0; X <= X1; X++)
                    {
                        float lx = LX(X); if (lx < lo || lx > hi) continue;
                        float t = Mathf.Clamp01(((lx - ax) * vx + (ly - ay) * vy) / L2), qx = ax + vx * t, qy = ay + vy * t, r = ar + (rb - ar) * t;
                        float d2 = (lx - qx) * (lx - qx) + (ly - qy) * (ly - qy), sc = r * r - d2;
                        int i = (Yp - gy) * gw + (X - gx);
                        if (sc > best[i]) { best[i] = sc; ss[i] = acc + t * L; vv[i] = ((lx - qx) * (-vy) + (ly - qy) * vx) / L / r; rr[i] = r; }
                    }
                }
                acc += L;
            }
            Mass(B, bx0, by0, bx1, by1,
                (X, Yp) => { float b = best[(Yp - gy) * gw + (X - gx)]; return b > 0f ? Mathf.Sqrt(b) : -1f; },
                info => { int i = (info.Y - gy) * gw + (info.X - gx); return shade(info, new Q { S = ss[i], V = vv[i], R = rr[i] }); }, 1f, contact);
        }

        /// <summary>A stroke through body points (x, ly), <paramref name="w"/> texels wide; its colour and alpha along it.
        /// No part id: it keeps whatever part lies under it.</summary>
        static void Stroke(Plane B, IList<Vector2> pts, float w, Func<float, Color> col, Func<float, float> alpha)
        {
            for (int k = 0; k < pts.Count - 1; k++)
            {
                Vector2 p = pts[k], q = pts[k + 1];
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(p, q) * S * 1.5f));
                for (int j = 0; j < n; j++)
                {
                    float u = (k + j / (float)n) / (pts.Count - 1), x = p.x + (q.x - p.x) * j / n, y = p.y + (q.y - p.y) * j / n;
                    float R = Mathf.Max(0.5f, w * S / 2f); var c = col(u); float a = alpha(u);
                    for (float dy = -R; dy <= R; dy += 1f) for (float dx = -R; dx <= R; dx += 1f)
                            if (dx * dx + dy * dy <= R * R + 0.3f) B.Put(PX(x) + dx - 0.5f, PY(y) + dy - 0.5f, c, a);
                }
            }
        }

        static void GlowAt(Plane B, float lx, float ly, float r, Color c, float a)
        {
            float R = r * S, px = PX(lx), py = PY(ly);
            for (int y = Mathf.FloorToInt(py - R); y <= py + R; y++)
                for (int x = Mathf.FloorToInt(px - R); x <= px + R; x++)
                {
                    float d = Hyp(x + 0.5f - px, y + 0.5f - py) / R;
                    if (d < 1f) B.Put(x, y, c, a * (1f - d) * (1f - d));
                }
        }

        /// <summary>A Catmull-Rom curve through (x, u, r) points, n steps a span (the mock's smooth).</summary>
        static List<Vector3> Smooth(Vector3[] P, int n)
        {
            var o = new List<Vector3>();
            for (int i = 0; i < P.Length - 1; i++)
            {
                Vector3 p0 = P[Mathf.Max(0, i - 1)], p1 = P[i], p2 = P[i + 1], p3 = P[Mathf.Min(P.Length - 1, i + 2)];
                for (int j = 0; j < n; j++)
                {
                    float t = j / (float)n, t2 = t * t, t3 = t2 * t;
                    o.Add(0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
                }
            }
            o.Add(P[P.Length - 1]);
            return o;
        }
        /// <summary>(x, u, r) points to (x, ly, r).</summary>
        static List<Vector3> Tu(IEnumerable<Vector3> pts) { var o = new List<Vector3>(); foreach (var p in pts) o.Add(V3(p.x, p.y, p.z)); return o; }

        // ------------------------------------------------------------------ tones

        /// <summary>The water: volume, a flow of light, a net of caustics. Drained above <see cref="_drainU"/>; pale in the
        /// recovery; the water limb's see-through water with a light rim.</summary>
        static Color LiquidTone(Info info, float k = 0f)
        {
            if (U(info.Ly) > _drainU || _bronzeOnly) return None;
            if (_ghost > 0f) return GhostTone(info);
            return Water(info, k);
        }
        static Color Water(Info info, float k)
        {
            float lx = info.Lx, ly = info.Ly;
            float v = info.Val * 0.78f + 0.12f + k;
            float f = Mathf.Sin(ly * 0.35f - lx * 0.18f + 1.3f) + (Vn(lx * 0.23f + 40f, ly * 0.23f) - 0.5f) * 2.4f;
            if (f > 1.3f) v -= 0.22f; else if (f < -0.9f) v += 0.14f;
            var c = _water.At(v);
            float n1 = Vn(lx * 0.5f + 7f, ly * 0.5f), n2 = Vn(lx * 0.5f + 51f, ly * 0.5f + 3f), d = Mathf.Abs(n1 - n2);
            if (d < 0.025f) c = Mix(c, _water[0], 0.7f); else if (d < 0.055f) c = Mix(c, _water[1], 0.42f);
            float g = Spec(info.N, 30f) * 0.9f; if (g > 0.1f) c = Mix(c, White, Mathf.Min(0.9f, g));
            return c;
        }
        static Color GhostTone(Info info)
        {
            var c = Water(info, -0.22f);
            if (info.N.z < 0.6f) c = Mix(c, GhostRim, 0.6f);
            return c;
        }

        /// <summary>The bronze, worn: tarnish, patina, worn edges, the bloom, cracks, scratches and pits; a dull gloss.</summary>
        static Color MetalTone(Info info, float k = 0f)
        {
            if (_ghost > 0f) return GhostTone(info);
            float u = U(info.Ly);
            var c = Bronze.At(info.Val * 0.85f + 0.04f + k);
            c = Aged(info, c, u);
            float g = Spec(info.N, GlossP) * Gloss; if (g > 0.05f) c = Mix(c, GlossC, Mathf.Min(0.92f, g * 1.1f));
            return c;
        }

        static float Crack(float lx, float u, float fq, int seed)
        {
            float F(float x, float y) => Fbm(x * fq + 11f, y * fq, seed);
            const float e = 0.12f; float k = F(lx, u);
            float g = Hyp(F(lx + e, u) - F(lx - e, u), F(lx, u + e) - F(lx, u - e)) / (2f * e); if (g == 0f) g = 1e-3f;
            return (k - 0.5f) / g;
        }
        static float BloomAt(float lx, float u2) => Fbm(lx * 0.15f + 70f, u2 * 0.15f, 71) + (Vn(lx * 0.9f, u2 * 0.9f, 72) - 0.5f) * 0.12f;

        static Color Aged(Info info, Color c, float u)
        {
            float lx = info.Lx, val = info.Val, w = Wear;
            float t = Vn(lx * 0.2f + 31f, u * 0.2f, 41) - 0.5f;
            c = Bronze.At(Mathf.Clamp(val * 0.85f + 0.06f + t * 0.4f * w + 0.08f * w, 0f, 1f));   // tarnish
            float hol = Mathf.Clamp01((val - 0.62f) / 0.22f), pn = Vn(lx * 0.26f + 7f, u * 0.26f, 43);
            float pat = Mathf.Clamp01((pn - 0.5f + hol * 0.4f) * 3f) * hol * w; if (pat > 0.05f) c = Mix(c, Verd.At(0.62f + val * 0.38f), Mathf.Min(0.75f, pat));   // patina in the hollows
            float edge = 1f - info.N.z, wn = Vn(lx * 0.5f + 3f, u * 0.5f, 47);
            if (edge > 0.6f && val < 0.5f && wn > 0.62f - 0.15f * w) c = Mix(c, Bronze.At(0.1f), 0.42f * w);   // worn bright edges
            // the patina in bloom: crusty blue-green patches with a darker rim, green stains running down beneath them
            float th = 0.7f - 0.05f * BloomAmt, r = BloomAt(lx, u);
            if (r > th)
            {
                float kk = Vn(lx * 1.1f + 5f, u * 1.1f, 74), k2 = Vn(lx * 0.45f, u * 0.45f, 75);
                var rc = Bloom.At(Mathf.Clamp(val * 0.6f + 0.1f + (kk - 0.5f) * 0.45f + (k2 - 0.5f) * 0.3f, 0f, 1f));
                if (r < th + 0.025f) rc = Bloom.At(0.88f);
                return rc;
            }
            if (Vn(lx * 1.3f + 5f, 3f, 73) > 0.5f)
                foreach (float dd in DownRun) if (BloomAt(lx, u + dd) > th) { c = Mix(c, Bloom.At(0.35f + val * 0.35f), 0.55f * (1f - dd / 4.4f)); break; }
            if (Vn(lx * 0.11f + 9f, u * 0.11f, 53) > 0.62f - 0.42f * w)
            {
                float d = Crack(lx, u, 0.3f, 57);
                if (Mathf.Abs(d) < 0.15f) return Bronze.At(0.97f);
                if (d > 0.15f && d < 0.4f) c = Mix(c, Bronze.At(0.2f), 0.3f);
            }
            if (w > 0.5f && Vn(lx * 0.2f + 19f, u * 0.2f, 54) > 0.58f) { float d = Crack(lx, u, 0.62f, 58); if (Mathf.Abs(d) < 0.12f) return Bronze.At(0.92f); }
            {   // scratches: short straight strokes
                int cx = Mathf.FloorToInt(lx / 2.4f), cu = Mathf.FloorToInt(u / 2.4f);
                if (Hash(cx, cu, 61) > 1f - 0.36f * w)
                {
                    float a = Hash(cx, cu, 62) * Mathf.PI, ox = (cx + 0.5f) * 2.4f, ou = (cu + 0.5f) * 2.4f, dx = lx - ox, du = u - ou;
                    float al = dx * Mathf.Cos(a) + du * Mathf.Sin(a), ac = -dx * Mathf.Sin(a) + du * Mathf.Cos(a);
                    if (Mathf.Abs(al) < 1.1f && Mathf.Abs(ac) < 0.09f) c = Mix(c, Bronze.At(0.1f), 0.6f);
                }
            }
            {   // pits: small dark dents with a lit rim
                int cx = Mathf.FloorToInt(lx / 1.6f), cu = Mathf.FloorToInt(u / 1.6f);
                if (Hash(cx, cu, 66) > 1f - 0.14f * w)
                {
                    float d = Hyp(lx - (cx + 0.5f) * 1.6f, u - (cu + 0.5f) * 1.6f);
                    if (d < 0.32f) return Bronze.At(0.8f);
                    if (d < 0.5f) c = Mix(c, Bronze.At(0.15f), 0.4f);
                }
            }
            return c;
        }
        static readonly float[] DownRun = { 0.8f, 1.6f, 2.6f, 3.6f };

        // ------------------------------------------------------------------ the figure

        /// <summary>The contact shadow on the floor's water and two rings round the coil.</summary>
        static void Pool(Plane B, float w = 30f)
        {
            for (float y = -3f; y <= 3f; y += 0.25f) for (float x = -w; x <= w; x += 0.25f) if (x * x / (w * w) + y * y / 9f <= 1f) B.At(x, G + y, Out, 0.35f);
            foreach (var (r, a) in new[] { (w * 0.85f, 0.3f), (w * 1.08f, 0.16f) })
                for (int i = 0; i < 400; i++) { float t = i / 400f * Mathf.PI * 2f; B.At(Mathf.Cos(t) * r, G - Mathf.Sin(t) * r * 0.3f, Abyss[3], a); }
        }

        /// <summary>A wing: bronze spars from its back, a water membrane between them bitten in from the trailing edge.</summary>
        static void Wing(Plane B, int s)
        {
            const float o = -10f;
            Vector2 root = new(s * 5f, 48f + o), wrist = new(s * 17f, 65f + o);
            Vector2[] tips = { new(s * 26f, 79f + o), new(s * 42f, 70f + o), new(s * 49.5f, 51f + o), new(s * 37.5f, 35f + o) };
            var poly = new List<Vector2> { root, wrist }; poly.AddRange(tips);
            bool InPoly(float x, float u)
            {
                bool ins = false;
                for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
                {
                    float xi = poly[i].x, ui = poly[i].y, xj = poly[j].x, uj = poly[j].y;
                    if ((ui > u) != (uj > u) && x < (xj - xi) * (u - ui) / (uj - ui) + xi) ins = !ins;
                }
                return ins;
            }
            var bites = new List<Vector3>();
            for (int i = 0; i < tips.Length - 1; i++)
            {
                Vector2 a = tips[i], b = tips[i + 1]; float mx = (a.x + b.x) / 2f, mu = (a.y + b.y) / 2f, dl = Vector2.Distance(a, b);
                float tx = mx - root.x, tuu = mu - root.y, tl = Hyp(tx, tuu); const float depth = 0.3f;
                bites.Add(new Vector3(mx + tx / tl * dl * (0.62f - depth), mu + tuu / tl * dl * (0.62f - depth), dl * 0.62f));
            }
            { var a = tips[tips.Length - 1]; bites.Add(new Vector3((a.x + root.x) / 2f + s * 2f, (a.y + root.y) / 2f - 7f, 8f)); }
            Mass(B, Mathf.Min(0f, s * 52f), Y(81f + o), Mathf.Max(0f, s * 52f), Y(32f + o), Analytic((lx, ly) =>
            {
                float u = U(ly);
                if (!InPoly(lx, u)) return -1f;
                float m = 9f;
                foreach (var bt in bites) { float d = Hyp(lx - bt.x, u - bt.y) - bt.z; if (d < 0f) return d; m = Mathf.Min(m, d); }
                return 0.9f * Mathf.Min(1f, m / 1.5f) + 0.03f;
            }), info =>
            {
                if (!float.IsPositiveInfinity(_drainU)) return None;   // the membranes go first when it drains
                float d = Hyp(info.Lx - root.x, U(info.Ly) - root.y) / 48f;
                var c = LiquidTone(info, -0.18f + d * 0.3f); if (c.a <= 0f || _ghost > 0f) return c;
                return Mix(c, _water[2], 0.18f);
            }, 1f, 0.3f);
            Tube(B, new[] { V3(root.x, root.y, 1.7f), V3((root.x + wrist.x) / 2f, (root.y + wrist.y) / 2f + 1f, 1.4f), V3(wrist.x, wrist.y, 1.3f) }, (info, q) => MetalTone(info, -0.04f), 0.45f);
            foreach (var tp in tips)
            {
                float mx = (wrist.x + tp.x) / 2f + s * 0.8f, mu = (wrist.y + tp.y) / 2f + 1.2f;
                Tube(B, new[] { V3(wrist.x, wrist.y, 1.0f), V3(mx, mu, 0.7f), V3(tp.x, tp.y, 0.25f) }, (info, q) => MetalTone(info, -0.04f), 0.45f);
            }
            foreach (var (jx, ju, jr) in new[] { (root.x, root.y, 2.1f), (wrist.x, wrist.y, 1.8f) })
                Mass(B, jx - 3f, Y(ju + 3f), jx + 3f, Y(ju - 3f), Analytic((lx, ly) => { float d = ((lx - jx) / jr) * ((lx - jx) / jr) + ((U(ly) - ju) / jr) * ((U(ly) - ju) / jr); return d < 1f ? 1.4f * Mathf.Sqrt(1f - d) + 0.02f : -1f; }), info => MetalTone(info), 1f, 0.5f);
        }

        /// <summary>The halo: a rayed bronze sunburst ring behind its head, a fine groove round it and a finer ring inside.</summary>
        public const float HaloU = 61.5f;
        static void Halo(Plane B)
        {
            const float hx = 0f, hu = HaloU, rin = 10.4f, rout = 13.5f;
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2f + 0.13f, ca = Mathf.Cos(a), sa = Mathf.Sin(a), r0 = rout - 1f, len = 6.5f;
                Tube(B, new[] { new Vector3(hx + ca * r0, Y(hu + sa * r0), 1.4f), new Vector3(hx + ca * (r0 + len), Y(hu + sa * (r0 + len)), 0.15f) }, (info, q) => MetalTone(info, -0.04f), 0.45f);
            }
            Mass(B, hx - rout - 1f, Y(hu + rout + 1f), hx + rout + 1f, Y(hu - rout - 1f), Analytic((lx, ly) =>
            {
                float d = Hyp(lx - hx, U(ly) - hu); if (d < rin || d > rout) return -Mathf.Min(Mathf.Abs(d - rin), Mathf.Abs(d - rout));
                return 1.7f * Mathf.Sin(Mathf.PI * (d - rin) / (rout - rin)) + 0.03f;
            }), info =>
            {
                float d = Hyp(info.Lx - hx, U(info.Ly) - hu);
                var c = MetalTone(info);
                if (_ghost <= 0f && Mathf.Abs(d - (rin + rout) / 2f) < 0.3f) c = Bronze.At(0.68f);   // a fine groove round it
                return c;
            }, 1f, 0.5f);
            const float r1 = rin - 2.2f, r2 = rin - 1.3f;
            Mass(B, hx - r2 - 1f, Y(hu + r2 + 1f), hx + r2 + 1f, Y(hu - r2 - 1f), Analytic((lx, ly) =>
            {
                float d = Hyp(lx - hx, U(ly) - hu); if (d < r1 || d > r2) return -1f; return 0.8f * Mathf.Sin(Mathf.PI * (d - r1) / (r2 - r1)) + 0.03f;
            }), info => MetalTone(info, 0.06f), 1f, 0.45f);
        }

        /// <summary>The coil: a ring of water on the floor, the back arc first, the front arc over the torso.</summary>
        static void Coil(Plane B, bool front)
        {
            var T0 = new List<Vector3>();
            for (int i = 0; i <= 40; i++)
            {
                float a = (front ? 0f : Mathf.PI) + i / 40f * Mathf.PI, x = Mathf.Cos(a) * 19.5f, u = 4.5f - Mathf.Sin(a) * 5.25f;
                T0.Add(V3(x, u, 3.6f + Mathf.Sin(a * 3f + 1f) * 0.25f));
            }
            Tube(B, T0, (info, q) => LiquidTone(info, front ? 0f : 0.08f), 0.45f);
        }

        /// <summary>The tail: water from the coil's right side, bronze vertebrae along its upper side, a bronze leaf blade.</summary>
        static readonly Vector3[] TailPts = { new(18f, 4.5f, 3.3f), new(27f, 3f, 2.9f), new(34.5f, 5.5f, 2.4f), new(39.5f, 11.5f, 1.9f), new(40f, 18f, 1.35f), new(38.6f, 21.5f, 1.1f) };
        static void Tail(Plane B)
        {
            var Tp = TailPts;
            Tube(B, Tu(Tp), (info, q) => LiquidTone(info), 0.45f);
            float acc = 0f;
            for (int i = 0; i < Tp.Length - 1; i++)
            {
                float ax = Tp[i].x, au = Tp[i].y, ar = Tp[i].z, bx = Tp[i + 1].x, bu = Tp[i + 1].y, br = Tp[i + 1].z;
                float L2 = Hyp(bx - ax, bu - au), tx = (bx - ax) / L2, tuu = (bu - au) / L2;
                for (float s = (3f - acc % 3f) % 3f; s < L2; s += 3f)
                {
                    float g = s / L2, px = ax + (bx - ax) * g, pu = au + (bu - au) * g, r = ar + (br - ar) * g;
                    float nx = -tuu, nu = tx, sg = nu > 0f ? 1f : -1f, ox = px + nx * r * 0.45f * sg, ou = pu + nu * r * 0.45f * sg, w = r * 0.55f, h = r * 0.42f;
                    Mass(B, ox - 3f, Y(ou + 3f), ox + 3f, Y(ou - 3f), Analytic((lx, ly) =>
                    {
                        float dx = lx - ox, du = U(ly) - ou, al = dx * tx + du * tuu, ac = dx * nx + du * nu, d = (al / h) * (al / h) + (ac / w) * (ac / w);
                        return d < 1f ? 1.1f * Mathf.Sqrt(1f - d) + 0.02f : -1f;
                    }), info => MetalTone(info, -0.05f), 1f, 0.5f);
                }
                acc += L2;
            }
            const float tx0 = 38.6f, tu0 = 21.5f, len = 13f, half = 4.2f;
            float m = Hyp(-0.2f, 1f), ddx = -0.2f / m, ddu = 1f / m;
            Mass(B, tx0 - 8f, Y(tu0 + len + 1f), tx0 + 8f, Y(tu0 - 1f), Analytic((lx, ly) =>
            {
                float px = lx - tx0, pu = U(ly) - tu0, al = px * ddx + pu * ddu, ac = px * ddu - pu * ddx, v = al / len;
                if (v < 0f || v > 1f) return -1f;
                float w = half * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Min(1f, v * 1.15f))), 0.8f) * (v > 0.85f ? (1f - v) / 0.15f : 1f);
                float sd = Mathf.Abs(ac) - w; if (sd >= 0f) return -sd;
                return 0.9f * (w - Mathf.Abs(ac)) / half * 2f + 0.4f * Mathf.Exp(-(ac * ac) / 0.3f) + 0.03f;
            }), info =>
            {
                float px = info.Lx - tx0, pu = U(info.Ly) - tu0, ac = px * ddu - pu * ddx;
                return MetalTone(info, ac > 0f ? 0.08f : -0.06f);
            }, 1f, 0.5f);
        }

        /// <summary>The torso: the Wyrm's, pouring up out of the coil, broad at the belly, narrowing to the chest (its upper
        /// part shortened to 0.8).</summary>
        static void Torso(Plane B)
        {
            Mass(B, -14f, Y(46f), 14f, Y(0f), Analytic((lx, ly) =>
            {
                float u0 = U(ly), u = u0 <= 13f ? u0 : 13f + (u0 - 13f) / 0.8f; if (u < 2f || u > 44f) return -1f;
                float hw = u < 16f ? 11.5f * Mathf.Sqrt(Mathf.Max(0f, 1f - ((16f - u) / 20f) * ((16f - u) / 20f)))
                    : (11.5f - (u - 16f) * 0.14f) * (u > 34f ? Mathf.Sqrt(Mathf.Max(0f, 1f - ((u - 34f) / 10.5f) * ((u - 34f) / 10.5f))) * 0.5f + 0.5f : 1f);
                float ax = Mathf.Abs(lx); if (ax >= hw) return -(ax - hw);
                return 4.6f * Mathf.Sqrt(1f - (ax / hw) * (ax / hw)) + 0.03f;
            }), info => LiquidTone(info), 1f, 0.45f);
        }

        static readonly Vector3[] NeckPts = { new(0f, 32f, 4.4f), new(0.25f, 40f, 3.8f), new(-0.2f, 47f, 3.4f), new(0f, 54f, 3.1f) };
        static void Neck(Plane B) => Tube(B, Tu(Smooth(NeckPts, 6)), (info, q) => LiquidTone(info, 0.02f), 0.45f);
        static float NeckX(float u) => u < 32f ? 0f : u < 40f ? (u - 32f) / 8f * 0.25f : u < 47f ? 0.25f - (u - 40f) / 7f * 0.45f : -0.2f + (u - 47f) / 7f * 0.2f;

        /// <summary>The belly scales: the Relic's, down the torso and up the neck, the upper over the lower.</summary>
        static void Scales(Plane B)
        {
            for (float u = 7.5f; u <= 50f; u += 2.5f)
            {
                float uu = u, uo = u <= 13f ? u : 13f + (u - 13f) / 0.8f, cx = NeckX(u), hw = u < 32f ? 6.4f - Mathf.Abs(uo - 17f) * 0.07f : 3.6f - (u - 32f) * 0.05f;
                Mass(B, cx - hw - 1f, Y(u + 2.4f), cx + hw + 1f, Y(u - 2.4f), Analytic((lx, ly) =>
                {
                    float dx = (lx - cx) / hw, du = (U(ly) - uu) / 1.9f, d = dx * dx + (du < 0f ? du * du : du * du * 0.35f);
                    if (d >= 1f || du > 1.1f) return -1f;
                    return 1.5f * Mathf.Sqrt(1f - d) * (0.75f + 0.25f * (1f - du)) + 0.03f;
                }), info => MetalTone(info, U(info.Ly) - uu < -1.2f ? -0.12f : 0f), 1f, 0.55f);
            }
        }

        /// <summary>A foreleg's shoulder, elbow and hand (u up), raised further as it gathers.</summary>
        static void Leg(int s, bool lifted, out Vector2 s0, out Vector2 e, out Vector2 hd)
        {
            s0 = new Vector2(s * 7f, 31.5f);
            e = lifted ? new Vector2(s * 15.5f, 36f) : new Vector2(s * 16f, 26f);
            hd = lifted ? new Vector2(s * 17f, 48.5f) : new Vector2(s * 20f, 38f);
        }
        /// <summary>A foreleg: the Wyrm's, raised, in bronze; three hooked talons.</summary>
        static void Foreleg(Plane B, int s, bool lifted)
        {
            Leg(s, lifted, out var S0, out var E, out var Hd);
            Tube(B, new[] { V3(S0.x, S0.y, 2.8f), V3(E.x, E.y, 2.2f) }, (info, q) => MetalTone(info), 0.55f);
            Tube(B, new[] { V3(E.x, E.y, 2.1f), V3(Hd.x, Hd.y, 1.6f) }, (info, q) => MetalTone(info, (q.S * 0.9f) % 1f < 0.12f ? 0.2f : 0f), 0.55f);
            MassAt(B, Hd.x, Hd.y, 2.6f, 2.6f, Ell(Hd.x, Hd.y, 2.4f, 2.2f, 1.5f), info => MetalTone(info), 0.55f);
            foreach (float f in new[] { -0.7f, 0f, 0.7f })
            {
                float a0 = Mathf.PI / 2f + s * -0.4f + f, x = Hd.x + Mathf.Cos(a0) * 1.6f, u = Hd.y + Mathf.Sin(a0) * 1.6f, a = a0;
                var pts = new List<Vector3>();
                for (int k = 0; k <= 3; k++)
                {
                    pts.Add(V3(x, u, 0.95f - k * 0.22f));
                    a += (Mathf.Cos(a0) * s > 0f ? -1f : 1f) * s * 0.5f; x += Mathf.Cos(a) * 1.7f; u += Mathf.Sin(a) * 1.7f;
                }
                Tube(B, pts, (info, q) => MetalTone(info, -0.1f), 0.5f);
            }
        }

        /// <summary>A stump of water where a limb was, its end crusted over with patina (the user's "kept gone").</summary>
        static void Stump(Plane B, float x, float u, int s, bool wing)
        {
            var T0 = wing ? new[] { V3(x, u, 1.6f), V3(x + s * 2.2f, u + 2.5f, 1.1f), V3(x + s * 3f, u + 3.4f, 0.6f) }
                          : new[] { V3(x, u, 2.2f), V3(x + s * 3.2f, u - 0.8f, 1.7f), V3(x + s * 4.4f, u - 1.6f, 1.0f) };
            Tube(B, T0, (info, q) => LiquidTone(info, -0.05f), 0.45f);
            if (_ghost > 0f || _bronzeOnly) return;
            float cx = wing ? x + s * 2.9f : x + s * 4.2f, cu = wing ? u + 3.2f : u - 1.5f, rx = wing ? 1.3f : 2.1f, ru = wing ? 1.5f : 2.4f;
            MassAt(B, cx, cu, rx + 0.5f, ru + 0.5f, Ell(cx, cu, rx, ru, 1.6f), info =>
            {
                if (U(info.Ly) > _drainU) return None;
                float k = Vn(info.Lx * 1.2f, info.Ly * 1.2f, 77);
                return Bloom.At(Mathf.Clamp(info.Val * 0.6f + 0.15f + (k - 0.5f) * 0.4f, 0f, 1f));
            }, 0.55f);
        }

        // ---- the skull: the Relic's with hollow sockets lit by water, the viper's jaw bones, the fossil's horns
        static readonly Vector2[] SK = { new(68.2f, 2.6f), new(67f, 5.2f), new(64.5f, 7.4f), new(61.5f, 8.1f), new(59f, 7.2f), new(56.5f, 5.4f), new(54f, 4f), new(52f, 2.8f), new(51.2f, 2.2f) };
        static float SkullHw(float u)
        {
            for (int k = 0; k < SK.Length - 1; k++) { var a = SK[k]; var b = SK[k + 1]; if (u <= a.x && u >= b.x) return a.y + (b.y - a.y) * (a.x - u) / (a.x - b.x); }
            return -1f;
        }
        static readonly Vector2 Eye = new(4.1f, 61.4f);
        static float SlantEll(float x, float u, float cx, float cu, float rx, float ru, float sl) { float dx = x - cx, du = u - cu - dx * sl; return (dx / rx) * (dx / rx) + (du / ru) * (du / ru); }
        static Color IvoryTone(Info info) => Mix(Bronze.At(0.05f), Ivory, 0.55f - info.Val * 0.3f);
        /// <summary>The skull's jaw tip, where it rests when it falls (u).</summary>
        public const float JawU = 47.4f;

        static void Skull(Plane B)
        {
            Color eye = _dark ? DarkEye : EyeC, glow = _dark ? DarkGlow : EyeGlowC;
            for (int s = -1; s <= 1; s += 2)
            {
                Tube(B, Tu(Smooth(new[] { new Vector3(s * 3.6f, 66.6f, 1.6f), new Vector3(s * 7.6f, 71.4f, 1.15f), new Vector3(s * 12.3f, 74.6f, 0.7f), new Vector3(s * 15.4f, 75.1f, 0.2f) }, 5)),
                    (info, q) => MetalTone(info, (q.S * 1.2f) % 1f < 0.18f ? 0.22f : 0f), 0.5f);   // the fossil's horns
                Tube(B, Tu(new[] { new Vector3(s * 7.6f, 62.2f, 0.95f), new Vector3(s * 9.4f, 56f, 0.8f), new Vector3(s * 6f, 51.2f, 0.65f), new Vector3(s * 2.7f, 47.4f, 0.5f) }),
                    (info, q) => MetalTone(info, 0.08f + ((q.S * 1.1f) % 1f < 0.1f ? 0.2f : 0f)), 0.5f);   // the viper's jaw bones
                MassAt(B, s * 7.6f, 62.2f, 1.6f, 1.6f, Ell(s * 7.6f, 62.2f, 1.35f, 1.35f, 1.2f), info => MetalTone(info), 0.5f);
            }
            for (int s = -1; s <= 1; s += 2)
                Tube(B, new[] { V3(s * 1.5f, 52.2f, 0.62f), V3(s * 1.6f, 50.4f, 0.42f), V3(s * 1.35f, 48.8f, 0.12f) }, (info, q) => _ghost > 0f ? GhostTone(info) : IvoryTone(info), 0.5f);   // the fangs
            float Sock(float ax, float u) => SlantEll(ax, u, Eye.x, Eye.y, 2.3f, 1.3f, 0.3f);
            Mass(B, -10f, Y(70f), 10f, Y(50f), Analytic((lx, ly) =>
            {
                float u = U(ly), hw = SkullHw(u); if (hw <= 0f) return -1f;
                float ax = Mathf.Abs(lx); if (ax >= hw) return -(ax - hw);
                float h = 3.6f * Mathf.Sqrt(1f - (ax / hw) * (ax / hw));
                h += 0.9f * Mathf.Exp(-((u - (62.9f - (ax - 1f) * 0.42f)) * (u - (62.9f - (ax - 1f) * 0.42f))) / 0.45f) * (ax < 6.6f ? 1f : 0f);
                h += 0.7f * Mathf.Exp(-(ax * ax) / 1.4f) * (u < 60f && u > 52f ? 1f : 0f);
                h += 0.5f * Mathf.Exp(-((ax - 6.6f) * (ax - 6.6f)) / 1.2f - ((u - 60.5f) * (u - 60.5f)) / 4f);
                float e = Sock(ax, u); if (e < 1f) h -= 2f * (1f - e);
                return h + 0.03f;
            }), info =>
            {
                if (_ghost > 0f) return GhostTone(info);
                float u = U(info.Ly), ax = Mathf.Abs(info.Lx), e = Sock(ax, u);
                if (e < 0.78f) return Mix(SockDark, glow, 0.18f * (1f - e));
                var c = MetalTone(info, u > 65.5f ? -0.06f : 0f);
                if (u < 52.4f) c = Bronze.At(info.Val * 0.8f + 0.15f);
                if (Mathf.Abs(u - (52.9f + ax * 0.12f)) < 0.25f && ax < 3.6f) c = Bronze.At(0.9f);
                if (Mathf.Abs(u - 53.9f) < 0.42f && Mathf.Abs(ax - 1.1f) < 0.32f) c = SockDark;
                return c;
            }, 1f, 0.55f);
            if (_ghost > 0f) return;
            for (int s = -1; s <= 1; s += 2)
            {   // a point of lit water deep in each socket
                float x = s * (Eye.x + 0.2f), u = Eye.y + 0.1f; const float r = 1.1f;
                GlowAt(B, x, Y(u), 3.2f * r, glow, 0.5f);
                for (float y = -0.75f; y <= 0.75f; y += 0.25f) for (float dx = -0.75f; dx <= 0.75f; dx += 0.25f)
                        if (dx * dx + y * y <= 0.6f * r) B.At(x + dx, Y(u) + y, dx * dx + y * y < 0.2f ? eye : glow, 1f);
            }
        }

        // group tags: each resting part 1..10 (Part + 1), the stumps 11..14
        static byte GOf(Part p) => (byte)((int)p + 1);
        const byte GStump0 = 11, GAll = 30;

        static bool Has(int lost, int limb) => (lost & (1 << limb)) == 0;
        /// <summary>The figure, as the mock paints it, a group a step, each handed to `took` the moment it is painted: the wings, the halo, the coil's back, the tail, the torso, the coil's
        /// front and the neck, the belly scales, the forelegs (or their stumps), the wings' stumps, the skull.</summary>
        static IEnumerable<bool> Figure(Plane B, int lost, bool lifted, bool stumps, Action<byte> took)
        {
            _next = 10;
            foreach (var (g, paint) in Groups(B, lost, lifted, stumps)) { B.Cur = g; paint(); took(g); yield return true; }
        }
        static List<(byte, Action)> Groups(Plane B, int lost, bool lifted, bool stumps)
        {
            const int all = (1 << Limbs) - 1;
            var to = new List<(byte, Action)>();
            if (Has(lost, Mercurius.Wings)) { to.Add((GOf(Part.WingL), () => Wing(B, -1))); to.Add((GOf(Part.WingR), () => Wing(B, 1))); }
            if (Has(lost, Mercurius.Halo)) to.Add((GOf(Part.Halo), () => Halo(B)));
            to.Add((GOf(Part.CoilBack), () => Coil(B, false)));
            if (Has(lost, Mercurius.Tail)) to.Add((GOf(Part.Tail), () => Tail(B)));
            to.Add((GOf(Part.Body), () => { Torso(B); Coil(B, true); Neck(B); }));
            if (Has(lost, Mercurius.Armour)) to.Add((GOf(Part.Armour), () => Scales(B)));
            for (int s = -1; s <= 1; s += 2)
            {
                int limb = s < 0 ? Mercurius.ClawL : Mercurius.ClawR, ss = s;
                if (Has(lost, limb)) to.Add((GOf(s < 0 ? Part.ClawL : Part.ClawR), () => Foreleg(B, ss, lifted)));
                else if (stumps && lost != all) to.Add(((byte)(GStump0 + (s < 0 ? StumpClawL : StumpClawR)), () => Stump(B, ss * 7f, 31.5f, ss, false)));
            }
            if (!Has(lost, Mercurius.Wings) && stumps && lost != all)
                for (int s = -1; s <= 1; s += 2) { int ss = s; to.Add(((byte)(GStump0 + (s < 0 ? StumpWingL : StumpWingR)), () => Stump(B, ss * 4.5f, 37f, ss, true))); }
            to.Add((GOf(Part.Skull), () => Skull(B)));
            return to;
        }
        /// <summary>Runs a painter's steps to the end, now.</summary>
        static void Now(IEnumerable<bool> steps) { foreach (var _ in steps) { } }

        /// <summary>One limb alone on a clear plane (the water limb, or its bronze to break into pieces).</summary>
        static void Limb(Plane B, int limb)
        {
            _next = 10; B.Cur = GAll;
            switch (limb)
            {
                case Mercurius.ClawL: Foreleg(B, -1, false); break;
                case Mercurius.ClawR: Foreleg(B, 1, false); break;
                case Mercurius.Wings: Wing(B, -1); Wing(B, 1); break;
                case Mercurius.Halo: Halo(B); break;
                case Mercurius.Armour: Scales(B); break;
                default: Tail(B); break;
            }
        }

        // ------------------------------------------------------------------ the moments

        /// <summary>A bead of water (the BEADS sequence's shot, and the drops of a hit): a dark rim, lit upper left, a glint.</summary>
        static void Bead(Plane B, float lx, float u, float r, Ramp w = null)
        {
            w ??= Abyss;
            float cx = PX(lx), cy = PY(Y(u)), R = r * S;
            for (int y = Mathf.FloorToInt(cy - R - 1f); y <= cy + R + 1f; y++)
                for (int x = Mathf.FloorToInt(cx - R - 1f); x <= cx + R + 1f; x++)
                {
                    float dx = (x + 0.5f - cx) / R, dy = (y + 0.5f - cy) / R, d = Hyp(dx, dy);
                    if (d > 1f + 1f / R) continue;
                    if (d > 1f) { B.Put(x, y, Out, 0.95f); continue; }
                    float lit = Mathf.Clamp01(0.5f - dx * 0.45f - dy * 0.45f + (1f - d) * 0.3f);
                    var c = w.At(0.85f - lit * 0.75f);
                    if (Hyp(dx + 0.38f, dy + 0.38f) < 0.22f) c = Rgb(240, 246, 255);
                    B.Put(x, y, c, 1f);
                }
        }

        /// <summary>The pattern's spout: a spiral of water climbing round the body from the coil (t 0 .. 1 along it), turned
        /// by <paramref name="phase"/>: (x, u, angle); in front where the sine of its angle is below zero.</summary>
        public static Vector3 SpoutAt(float t, float phase)
        {
            float a = t * Mathf.PI * 2f * 2.2f + 0.6f + phase, u = 6f + t * 27f, r = 17f - t * 5f;
            return new Vector3(Mathf.Cos(a) * r, u + Mathf.Sin(a) * r * 0.22f, a);
        }
        static void Spout(Plane B, float phase, bool front)
        {
            var runs = new List<List<Vector3>> { new() };
            for (int i = 0; i <= 160; i++)
            {
                float t = i / 160f; var p = SpoutAt(t, phase); var run = runs[runs.Count - 1];
                if ((Mathf.Sin(p.z) < 0f) == front) run.Add(V3(p.x, p.y, 1.6f - t * 0.5f));
                else if (run.Count > 0) runs.Add(new List<Vector3>());
            }
            foreach (var run in runs) if (run.Count > 1) Tube(B, run, (info, q) => LiquidTone(info, -0.1f), 0.4f);
        }

        /// <summary>Foam turning on the coil's front and ripples curling on the floor's water, turned by a frame.</summary>
        static void Foam(Plane B, int f)
        {
            float ph = f / (float)T.FoamFrames * Mathf.PI * 2f / 9f;
            var pts = new List<Vector2>();
            for (int k = 0; k < 9; k++)
            {
                float a0 = k / 9f * Mathf.PI * 2f + 0.3f + ph; if (Mathf.Sin(a0) > 0.1f) continue;   // behind the body
                pts.Clear();
                for (int j = 0; j <= 6; j++) { float a = a0 + j * 0.06f * 1.3f; pts.Add(new Vector2(Mathf.Cos(a) * 20.7f, Y(4.5f - Mathf.Sin(a) * 5.25f + 1.6f))); }
                Stroke(B, pts, 0.5f, _ => Mix(Abyss[0], White, 0.5f), u => 0.85f * Mathf.Sin(Mathf.PI * u));
            }
        }
        static void Ripples(Plane B, int f)
        {
            float ph = f / (float)T.FoamFrames * Mathf.PI * 2f / 5f;
            var pts = new List<Vector2>();
            foreach (var (r, a) in new[] { (24f, 0.5f), (27.5f, 0.3f) })
                for (int k = 0; k < 5; k++)
                {
                    float a0 = k / 5f * Mathf.PI * 2f + ph; pts.Clear();
                    for (int j = 0; j <= 10; j++) { float t = a0 + j * 0.06f; pts.Add(new Vector2(Mathf.Cos(t) * r, G - Mathf.Sin(t) * r * 0.3f)); }
                    Stroke(B, pts, 0.4f, _ => Abyss[1], u => a * Mathf.Sin(Mathf.PI * u));
                }
        }

        /// <summary>The sequence's shape, small, at (0, IconU): beads, shards, hoops, crescents, bones.</summary>
        static void Icon(Plane B, int shape)
        {
            const float u = T.IconU;
            switch (shape)
            {
                case 0: Bead(B, 0f, u, 1.2f); break;
                case 1:
                    Mass(B, -3f, Y(u + 3f), 3f, Y(u - 3f), Analytic((lx, ly) =>
                    {
                        float px = lx, pu = U(ly) - u, al = (px * 0.6f + pu * 0.8f) / 3.4f + 0.5f, ac = -px * 0.8f + pu * 0.6f;
                        if (al < 0f || al > 1f) return -1f;
                        float w = 0.95f * Mathf.Sin(Mathf.PI * al); return Mathf.Abs(ac) < w ? (w - Mathf.Abs(ac)) * 1.4f + 0.03f : -1f;
                    }), info => MetalTone(info), 1f, 0.5f);
                    break;
                case 2:
                    Mass(B, -2.5f, Y(u + 2.5f), 2.5f, Y(u - 2.5f), Analytic((lx, ly) =>
                    {
                        float d = Hyp(lx, U(ly) - u); if (d < 0.9f || d > 1.9f) return -1f; return 0.9f * Mathf.Sin(Mathf.PI * (d - 0.9f)) + 0.03f;
                    }), info => LiquidTone(info, -0.1f), 1f, 0.5f);
                    break;
                case 3:
                {
                    var pts = new List<Vector3>();
                    for (int i = 0; i <= 8; i++) { float a = -1.2f + i / 8f * 2.4f; pts.Add(V3(Mathf.Cos(a) * 1.9f - 0.8f, u + Mathf.Sin(a) * 1.9f, 0.62f - Mathf.Abs(i - 4) / 4f * 0.42f)); }
                    Tube(B, pts, (info, q) => LiquidTone(info, -0.12f), 0.5f);
                    break;
                }
                default:
                    Tube(B, new[] { V3(-1.5f, u, 0.45f), V3(1.5f, u, 0.45f) }, (info, q) => MetalTone(info), 0.5f);
                    foreach (float x in new[] { -1.7f, 1.7f }) foreach (float du in new[] { -0.45f, 0.45f }) MassAt(B, x, u + du, 0.8f, 0.8f, Ell(x, u + du, 0.6f, 0.6f, 1f), info => MetalTone(info, -0.05f), 0.5f);
                    break;
            }
        }

        /// <summary>A hit on the water limb: pale drops and a white star, at (0, 30).</summary>
        static void Spray(Plane B)
        {
            var pale = new Ramp(_water, Rgb(196, 212, 246), 0.4f);
            for (int k = 0; k < 10; k++) { float a = Hash(k, 1, 61) * Mathf.PI * 2f, r = 1.5f + Hash(k, 2, 62) * 4.5f; Bead(B, Mathf.Cos(a) * r, 30f + Mathf.Sin(a) * r * 0.8f, 0.35f + Hash(k, 3, 63) * 0.4f, pale); }
            var pts = new List<Vector2>();
            for (int k = 0; k < 8; k++)
            {
                float a = k / 8f * Mathf.PI * 2f + 0.2f, r = k % 2 == 1 ? 2.4f : 4.4f; pts.Clear();
                pts.Add(new Vector2(0f, Y(30f))); pts.Add(new Vector2(Mathf.Cos(a) * r, Y(30f + Mathf.Sin(a) * r)));
                Stroke(B, pts, 0.5f, _ => White, t => 1f - t * 0.5f);
            }
        }
        /// <summary>A regrown limb's ring of spray, round (0, 30).</summary>
        static void Ring(Plane B)
        {
            for (int k = 0; k < 10; k++) { float a = k / 10f * Mathf.PI * 2f; Bead(B, Mathf.Cos(a) * 9f, 30f + Mathf.Sin(a) * 6f, 0.55f); }
            GlowAt(B, 0f, Y(30f), 5f, Rgb(210, 226, 255), 0.4f);
        }
        /// <summary>White water where its body meets the floor's water (the sink), and rings spreading from it.</summary>
        static void Waterline(Plane B)
        {
            float row = PY(Y(T.WaterU));
            for (float x = -16f; x <= 16f; x += 0.25f)
            {
                float edge = 1f - Mathf.Abs(x) / 16f;
                B.Put(PX(x) - 0.5f, row - 1f, Abyss[0], Mathf.Min(1f, edge * 3f));
                B.Put(PX(x) - 0.5f, row, Abyss[1], Mathf.Min(1f, edge * 3f));
                B.Put(PX(x) - 0.5f, row - 2f, White, 0.55f * Mathf.Min(1f, edge * 3f));
            }
            foreach (var (r, a) in new[] { (16f, 0.55f), (22f, 0.3f) })
                for (int i = 0; i < 300; i++) { float t = i / 300f * Mathf.PI * 2f; B.At(Mathf.Cos(t) * r, Y(T.WaterU) - Mathf.Sin(t) * r * 0.3f, Abyss[1], a); }
        }
        /// <summary>Its death's puddle on the floor's water, <paramref name="w"/> texels across each way.</summary>
        static void Puddle(Plane B, float w)
        {
            for (float y = -4f; y <= 4f; y += 0.25f) for (float x = -w; x <= w; x += 0.25f)
                {
                    float d = x * x / (w * w) + y * y / 16f;
                    if (d <= 1f) B.At(x, G + y, Abyss.At(0.6f + d * 0.3f + (Vn(x * 0.4f, y * 0.4f, 9) - 0.5f) * 0.2f), 0.85f);
                }
            for (int i = 0; i < 400; i++) { float t = i / 400f * Mathf.PI * 2f; B.At(Mathf.Cos(t) * w * 0.7f, G - Mathf.Sin(t) * w * 0.7f * 0.13f, Abyss[1], 0.5f); }
        }

        // ------------------------------------------------------------------ pieces: cropped, rimmed, outlined

        sealed class Crop { public int X0, Y0, Wd, Ht; public Color[] C; public float[] A; public bool[] Own; public string Name; }

        static Crop Take(Plane B, Func<int, bool> take, string name)
        {
            int minX = int.MaxValue, maxX = -1, minY = int.MaxValue, maxY = -1;
            for (int i = 0; i < B.A.Length; i++)
            {
                if (B.A[i] <= 0f || !take(i)) continue;
                int x = i % W, y = i / W;
                if (x < minX) minX = x; if (x > maxX) maxX = x; if (y < minY) minY = y; if (y > maxY) maxY = y;
            }
            if (maxX < 0) return null;
            var c = new Crop { X0 = minX - 2, Y0 = minY - 2, Wd = maxX - minX + 5, Ht = maxY - minY + 5, Name = name };
            c.C = new Color[c.Wd * c.Ht]; c.A = new float[c.Wd * c.Ht]; c.Own = new bool[c.Wd * c.Ht];
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                {
                    int i = y * W + x; if (B.A[i] <= 0f || !take(i)) continue;
                    int j = (y - c.Y0) * c.Wd + (x - c.X0);
                    c.C[j] = B.C[i]; c.A[j] = B.A[i]; c.Own[j] = B.A[i] >= 0.5f;
                }
            return c;
        }
        static Crop Take(Plane B, byte group, string name) => Take(B, i => B.Gp[i] == group, name);

        /// <summary>A crop turned by <paramref name="th"/> about frame pixel (px, py) (nearest pixel).</summary>
        static Crop Turn(Crop c, float px, float py, float th, string name)
        {
            if (c == null) return null;
            float ca = Mathf.Cos(th), sa = Mathf.Sin(th);
            float minX = 1e9f, maxX = -1e9f, minY = 1e9f, maxY = -1e9f;
            foreach (var (x, y) in new[] { (c.X0, c.Y0), (c.X0 + c.Wd, c.Y0), (c.X0, c.Y0 + c.Ht), (c.X0 + c.Wd, c.Y0 + c.Ht) })
            {
                float dx = x - px, dy = y - py, rx = px + dx * ca - dy * sa, ry = py + dx * sa + dy * ca;
                minX = Mathf.Min(minX, rx); maxX = Mathf.Max(maxX, rx); minY = Mathf.Min(minY, ry); maxY = Mathf.Max(maxY, ry);
            }
            var o = new Crop { X0 = Mathf.FloorToInt(minX) - 2, Y0 = Mathf.FloorToInt(minY) - 2, Name = name };
            o.Wd = Mathf.CeilToInt(maxX) - o.X0 + 3; o.Ht = Mathf.CeilToInt(maxY) - o.Y0 + 3;
            o.C = new Color[o.Wd * o.Ht]; o.A = new float[o.Wd * o.Ht]; o.Own = new bool[o.Wd * o.Ht];
            for (int y = 0; y < o.Ht; y++)
                for (int x = 0; x < o.Wd; x++)
                {
                    float fx = o.X0 + x + 0.5f - px, fy = o.Y0 + y + 0.5f - py;
                    int sx = Mathf.FloorToInt(px + fx * ca + fy * sa) - c.X0, sy = Mathf.FloorToInt(py - fx * sa + fy * ca) - c.Y0;
                    if (sx < 0 || sy < 0 || sx >= c.Wd || sy >= c.Ht) continue;
                    int j = sy * c.Wd + sx, i = y * o.Wd + x; if (c.A[j] <= 0f) continue;
                    o.C[i] = c.C[j]; o.A[i] = c.A[j]; o.Own[i] = c.Own[j];
                }
            return o;
        }

        static void Mark(Set set, Crop c, int bits)
        {
            if (c == null) return;
            for (int y = 0; y < c.Ht; y++) for (int x = 0; x < c.Wd; x++)
                    if (c.Own[y * c.Wd + x]) { int fx = c.X0 + x, fy = c.Y0 + y; if (fx >= 0 && fy >= 0 && fx < W && fy < H) set.Rest[fy * W + fx] |= (ushort)bits; }
        }
        static int Bit(Part p) => 1 << (int)p;
        /// <summary>Every part drawn before <paramref name="p"/> in the resting pose.</summary>
        static int Below(Part p) => Bit(p) - 1;
        const int AllParts = (1 << (int)Part.Count) - 1, NoRim = -1;

        static readonly List<int> _ring = new();
        /// <summary>A piece made a sprite: a cool rim on its solid edges turned from the light (right and below) where the
        /// figure ends there (<paramref name="rimOf"/>: what else of the resting pose counts as figure; NoRim, none), and a
        /// dark outline round it - except where it lies over <paramref name="below"/>, parts drawn beneath it in the
        /// resting pose. Its pivot is its root.</summary>
        static Sprite Finish(Set set, Crop c, int below, int rimOf, bool outline = true)
        {
            if (c == null) return null;
            int w = c.Wd, h = c.Ht; var rest = set.Rest;
            bool Rest(int fx, int fy, int m) => m > 0 && fx >= 0 && fy >= 0 && fx < W && fy < H && (rest[fy * W + fx] & m) != 0;
            bool Own(int x, int y) => x >= 0 && y >= 0 && x < w && y < h && c.Own[y * w + x];
            if (rimOf != NoRim)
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
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave, name = "mercurius." + c.Name };
            tex.SetPixels32(px); tex.Apply(false);
            float bottomRow = H - (c.Y0 + h);
            var s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2((CX - c.X0) / (float)w, (AnchorUp - bottomRow) / h), T.Ppu, 0, SpriteMeshType.FullRect);
            s.name = "mercurius." + c.Name;
            return s;
        }

        // ------------------------------------------------------------------ the cache

        public sealed class Set
        {
            internal ushort[] Rest;
            public Sprite Shadow, SprayPic, RingPic, WaterlinePic, DarkSkull;
            public readonly Sprite[] Parts = new Sprite[(int)Part.Count], PaleParts = new Sprite[(int)Part.Count], Lifted = new Sprite[2];
            public readonly Sprite[] Stumps = new Sprite[4], PaleStumps = new Sprite[4], Ghost = new Sprite[Limbs], Icons = new Sprite[5];
            public readonly Sprite[,] Chips = new Sprite[Limbs, PieceCount];
            /// <summary>Where each piece sits in its limb (its centre: lx, u).</summary>
            public readonly Vector2[,] ChipAt = new Vector2[Limbs, PieceCount];
            public readonly Sprite[,] SpoutPic = new Sprite[T.SpoutFrames, 2];
            public readonly Sprite[] FoamPic = new Sprite[T.FoamFrames], RipplePic = new Sprite[T.FoamFrames];
            /// <summary>Its death: [level, coil's back / body], the puddle at each level, the skull tipping over.</summary>
            public readonly Sprite[,] Drained = new Sprite[T.DrainSteps + 1, 2];
            public readonly Sprite[] PuddlePic = new Sprite[T.DrainSteps + 1], Topple = new Sprite[T.ToppleSteps + 1];
            internal bool PaleDone, StumpsDone, LiftedDone, BitsDone, DeathDone;
            internal readonly bool[] GhostDone = new bool[Limbs], ChipsDone = new bool[Limbs], SpoutDone = new bool[T.SpoutFrames], FoamDone = new bool[T.FoamFrames];

            public Sprite PartAt(Part p, bool pale) { if (pale && !PaleDone) PaintPale(this); return pale && PaleParts[(int)p] != null ? PaleParts[(int)p] : Parts[(int)p]; }
            public Sprite LiftedAt(int s) { if (!LiftedDone) PaintLifted(this); return Lifted[s < 0 ? 0 : 1]; }
            public Sprite StumpAt(int k, bool pale) { if (!StumpsDone) PaintStumps(this); return pale && PaleStumps[k] != null ? PaleStumps[k] : Stumps[k]; }
            public Sprite GhostOf(int limb) { if (!GhostDone[limb]) PaintGhost(this, limb); return Ghost[limb]; }
            public Sprite ChipOf(int limb, int i) { if (!ChipsDone[limb]) PaintChips(this, limb); return Chips[limb, i]; }
            public Vector2 ChipCentre(int limb, int i) { if (!ChipsDone[limb]) PaintChips(this, limb); return ChipAt[limb, i]; }
            public Sprite SpoutAt(int f, bool front) { if (!SpoutDone[f]) PaintSpout(this, f); return SpoutPic[f, front ? 1 : 0]; }
            public Sprite FoamAt(int f) { if (!FoamDone[f]) PaintFoam(this, f); return FoamPic[f]; }
            public Sprite RippleAt(int f) { if (!FoamDone[f]) PaintFoam(this, f); return RipplePic[f]; }
            public Sprite IconOf(int shape) { if (!BitsDone) PaintBits(this); return Icons[Mathf.Clamp(shape, 0, 4)]; }
            public Sprite Spray { get { if (!BitsDone) PaintBits(this); return SprayPic; } }
            public Sprite RegrowRing { get { if (!BitsDone) PaintBits(this); return RingPic; } }
            public Sprite Waterline { get { if (!BitsDone) PaintBits(this); return WaterlinePic; } }
            public Sprite DrainedAt(int k, bool body) { if (!DeathDone) PaintDeath(this); return Drained[k, body ? 1 : 0]; }
            public Sprite PuddleAt(int k) { if (!DeathDone) PaintDeath(this); return PuddlePic[k]; }
            public Sprite ToppleAt(int k) { if (!DeathDone) PaintDeath(this); return Topple[k]; }
        }

        static Set _set;             // non-readonly: re-made after a domain reload
        static Plane _p;
        static readonly List<(Func<Set, bool> Done, Func<Set, Plane, IEnumerable<bool>> Steps)> _jobs = new();
        static Plane _q;                        // the queue's own plane: its painters run across frames
        static IEnumerator<bool> _cur;          // the queued painter part-way through, its done check and its state
        static Func<Set, bool> _curDone;
        static State _curState;
        static int _job, _paintedFrame = -1;
        /// <summary>How long the first paint took, step by step (ms).</summary>
        public static string Timings = "";

        static Plane Pl() => _p ??= new Plane();

        /// <summary>What it needs the moment it appears, painted now (its resting pose and shadow); the rest is queued
        /// for <see cref="PaintAhead"/>.</summary>
        public static Set Pieces()
        {
            if (_set != null && _set.Parts[(int)Part.Skull] != null) return _set;
            var set = new Set { Rest = new ushort[W * H] };
            var sw = System.Diagnostics.Stopwatch.StartNew();
            Plain(); var B = Pl(); B.Clear();
            var crops = new Crop[(int)Part.Count];
            Now(Figure(B, 0, false, false, g => { int p = g - 1; crops[p] = Take(B, g, ((Part)p).ToString().ToLowerInvariant()); }));
            for (int p = 0; p < crops.Length; p++) Mark(set, crops[p], Bit((Part)p));
            for (int p = 0; p < crops.Length; p++) set.Parts[p] = Finish(set, crops[p], Below((Part)p), AllParts);
            long fig = sw.ElapsedMilliseconds; sw.Restart();
            B.Clear(); B.Cur = GAll; Pool(B); set.Shadow = Finish(set, Take(B, _ => true, "shadow"), 0, NoRim, false);
            Timings = $"figure {fig}; shadow {sw.ElapsedMilliseconds}";
            _set = set;
            Queue();
            return set;
        }

        /// <summary>The rest, in the order it is likely to need it: the shapes and bursts, the coil's foam, the lifted
        /// forelegs, the spout, the pale water, the stumps, each limb as water and in pieces, its death.</summary>
        static void Queue()
        {
            _jobs.Clear(); _job = 0; _cur = null;
            void One(Func<Set, bool> done, Action<Set> paint) => _jobs.Add((done, (s, _) => Once(() => paint(s))));
            One(s => s.BitsDone, PaintBits);
            for (int f = 0; f < T.FoamFrames; f++) { int ff = f; One(s => s.FoamDone[ff], s => PaintFoam(s, ff)); }
            _jobs.Add((s => s.LiftedDone, LiftedSteps));
            for (int f = 0; f < T.SpoutFrames; f++) { int ff = f; One(s => s.SpoutDone[ff], s => PaintSpout(s, ff)); }
            _jobs.Add((s => s.PaleDone, PaleSteps));
            _jobs.Add((s => s.StumpsDone, StumpsSteps));
            for (int l = 0; l < Limbs; l++)
            {
                int ll = l;
                One(s => s.GhostDone[ll], s => PaintGhost(s, ll));
                One(s => s.ChipsDone[ll], s => PaintChips(s, ll));
            }
            _jobs.Add((s => s.DeathDone, DeathSteps));
        }
        static IEnumerable<bool> Once(Action paint) { paint(); yield return true; }

        // what is being painted, saved across a queued painter's steps (anything painted between them sets its own)
        struct State { public Ramp Water; public float DrainU, Ghost; public bool BronzeOnly, Dark; public byte Next; }
        static State Save() => new() { Water = _water, DrainU = _drainU, Ghost = _ghost, BronzeOnly = _bronzeOnly, Dark = _dark, Next = _next };
        static void Restore(State s) { _water = s.Water; _drainU = s.DrainU; _ghost = s.Ghost; _bronzeOnly = s.BronzeOnly; _dark = s.Dark; _next = s.Next; }

        /// <summary>Paints the next queued step - at most one a frame, whoever asks. A painter of several figures runs a
        /// group a step on its own plane, so no frame paints more than about one part.</summary>
        public static void PaintAhead()
        {
            if (_set == null || Time.frameCount == _paintedFrame) return;
            _paintedFrame = Time.frameCount;
            Step();
        }

        /// <summary>The slowest queued step so far (ms) and which job it was: what one frame of PaintAhead can cost.</summary>
        public static float Slowest; public static int SlowestJob = -1;
        static bool Step()
        {
            while (true)
            {
                if (_cur == null)
                {
                    if (_job >= _jobs.Count) return false;
                    var (done, steps) = _jobs[_job++];
                    if (done(_set)) continue;   // already painted on demand
                    var outer0 = Save(); Plain(); _curState = Save(); Restore(outer0);
                    _cur = steps(_set, _q ??= new Plane()).GetEnumerator(); _curDone = done;
                }
                if (_curDone(_set)) { _cur = null; continue; }   // painted on demand since it began: drop it
                var outer = Save(); Restore(_curState);
                var sw = System.Diagnostics.Stopwatch.StartNew();
                bool more = _cur.MoveNext();
                float ms = (float)sw.Elapsed.TotalMilliseconds;
                _curState = Save(); Restore(outer);
                if (ms > Slowest) { Slowest = ms; SlowestJob = _job - 1; }
                if (!more) _cur = null;
                return true;
            }
        }

        /// <summary>DEV/tests: everything PaintAhead would paint over the coming frames, now.</summary>
        public static void PaintAllNow() { Pieces(); while (Step()) { } }
        public static int Remaining => _jobs.Count - _job + (_cur != null ? 1 : 0);

        /// <summary>Its water pale (open, in the recovery): the parts with water in them.</summary>
        static void PaintPale(Set set) => Now(PaleSteps(set, Pl()));
        static IEnumerable<bool> PaleSteps(Set set, Plane B)
        {
            Plain(); _water = AbyssPale; B.Clear();
            var crops = new Crop[(int)Part.Count];
            foreach (var _ in Figure(B, 0, false, false, g => { var p = (Part)(g - 1); if (p is Part.WingL or Part.WingR or Part.CoilBack or Part.Tail or Part.Body) crops[(int)p] = Take(B, g, "pale." + p.ToString().ToLowerInvariant()); }))
                yield return true;
            for (int p = 0; p < crops.Length; p++) if (crops[p] != null) set.PaleParts[p] = Finish(set, crops[p], Below((Part)p), AllParts);
            set.PaleDone = true;
            Plain();
        }

        /// <summary>The forelegs lifted as it gathers.</summary>
        static void PaintLifted(Set set) => Now(LiftedSteps(set, Pl()));
        static IEnumerable<bool> LiftedSteps(Set set, Plane B)
        {
            Plain(); B.Clear();
            Crop l = null, r = null;
            foreach (var _ in Figure(B, 0, true, false, g => { if (g == GOf(Part.ClawL)) l = Take(B, g, "clawl.lifted"); else if (g == GOf(Part.ClawR)) r = Take(B, g, "clawr.lifted"); }))
                yield return true;
            set.Lifted[0] = Finish(set, l, Below(Part.ClawL), AllParts);
            set.Lifted[1] = Finish(set, r, Below(Part.ClawR), AllParts);
            set.LiftedDone = true;
        }

        /// <summary>The four stumps, sealed with patina; and pale.</summary>
        static void PaintStumps(Set set) => Now(StumpsSteps(set, Pl()));
        static IEnumerable<bool> StumpsSteps(Set set, Plane B)
        {
            const int lost = (1 << Mercurius.ClawL) | (1 << Mercurius.ClawR) | (1 << Mercurius.Wings);
            int below = Below(Part.ClawL);
            for (int pale = 0; pale < 2; pale++)
            {
                Plain(); if (pale == 1) _water = AbyssPale;
                B.Clear();
                var to = pale == 1 ? set.PaleStumps : set.Stumps; var cs = new Crop[4]; string pre = pale == 1 ? "pale." : "";
                foreach (var _ in Figure(B, lost, false, true, g => { if (g >= GStump0 && g < GStump0 + 4) cs[g - GStump0] = Take(B, g, pre + "stump" + (g - GStump0)); }))
                    yield return true;
                for (int k = 0; k < 4; k++) to[k] = Finish(set, cs[k], below, AllParts);
            }
            set.StumpsDone = true;
            Plain();
        }

        /// <summary>A limb as see-through pale water (the recovery's limb of water, the user's pick).</summary>
        static void PaintGhost(Set set, int limb)
        {
            set.GhostDone[limb] = true;
            Plain(); _water = AbyssPale; _ghost = T.GhostAlpha;
            var B = Pl(); B.Clear(); Limb(B, limb);
            set.Ghost[limb] = Finish(set, Take(B, _ => true, "ghost" + limb), 0, 0);
            Plain();
        }

        /// <summary>A limb's bronze in six pieces, in the order they fit back: nearest its root first (the halo round its
        /// ring, the scales from the bottom up, the wings a piece a side in turn).</summary>
        static void PaintChips(Set set, int limb)
        {
            set.ChipsDone[limb] = true;
            Plain(); _bronzeOnly = true;
            var B = Pl(); B.Clear(); Limb(B, limb);
            Plain();
            var idx = new List<int>(); var key = new List<float>();
            float Key(float lx, float u) => limb switch
            {
                Mercurius.ClawL => Hyp(lx + 7f, u - 31.5f),
                Mercurius.ClawR => Hyp(lx - 7f, u - 31.5f),
                Mercurius.Wings => Hyp(Mathf.Abs(lx) - 5f, u - 38f),
                Mercurius.Halo => Mathf.Repeat(Mathf.Atan2(u - HaloU, lx) + Mathf.PI / 2f, Mathf.PI * 2f),
                Mercurius.Armour => u,
                _ => Hyp(lx - 18f, u - 4.5f),
            };
            for (int i = 0; i < B.A.Length; i++) if (B.A[i] > 0f) { idx.Add(i); key.Add(Key(LX(i % W), U(LY(i / W)))); }
            var order = new int[idx.Count]; for (int i = 0; i < order.Length; i++) order[i] = i;
            Array.Sort(order, (a, b) => key[a].CompareTo(key[b]));
            var chip = new byte[W * H];
            bool wings = limb == Mercurius.Wings;
            for (int r = 0; r < order.Length; r++)
            {
                int i = idx[order[r]];
                int k;
                if (wings)
                {   // three a side, the sides in turn: left near, right near, left middle ...
                    int side = LX(i % W) < 0f ? 0 : 1;
                    k = Mathf.Min(2, r * 3 / Mathf.Max(1, order.Length)) * 2 + side;
                }
                else k = Mathf.Min(PieceCount - 1, r * PieceCount / Mathf.Max(1, order.Length));
                chip[i] = (byte)(k + 1);
            }
            for (int k = 0; k < PieceCount; k++)
            {
                var c = Take(B, i => chip[i] == k + 1, $"chip{limb}.{k}");
                float sx = 0f, su = 0f; int n = 0;
                for (int i = 0; i < chip.Length; i++) if (chip[i] == k + 1) { sx += LX(i % W); su += U(LY(i / W)); n++; }
                set.ChipAt[limb, k] = n > 0 ? new Vector2(sx / n, su / n) : Vector2.zero;
                set.Chips[limb, k] = Finish(set, c, 0, 0);
            }
        }

        static void PaintSpout(Set set, int f)
        {
            set.SpoutDone[f] = true;
            Plain(); var B = Pl();
            float ph = f / (float)T.SpoutFrames * Mathf.PI * 2f;
            for (int k = 0; k < 2; k++)
            {
                B.Clear(); _next = 10; B.Cur = GAll; Spout(B, ph, k == 1);
                set.SpoutPic[f, k] = Finish(set, Take(B, _ => true, $"spout{f}.{k}"), 0, 0);
            }
        }

        static void PaintFoam(Set set, int f)
        {
            set.FoamDone[f] = true;
            Plain(); var B = Pl();
            B.Clear(); B.Cur = GAll; Foam(B, f); set.FoamPic[f] = Finish(set, Take(B, _ => true, "foam" + f), 0, NoRim, false);
            B.Clear(); B.Cur = GAll; Ripples(B, f); set.RipplePic[f] = Finish(set, Take(B, _ => true, "ripple" + f), 0, NoRim, false);
        }

        /// <summary>The sequence's shapes, the burst of a hit, a regrown limb's ring, the waterline.</summary>
        static void PaintBits(Set set)
        {
            set.BitsDone = true;
            Plain(); var B = Pl();
            for (int k = 0; k < 5; k++) { B.Clear(); _next = 10; B.Cur = GAll; Icon(B, k); set.Icons[k] = Finish(set, Take(B, _ => true, "icon" + k), 0, 0); }
            B.Clear(); B.Cur = GAll; Spray(B); set.SprayPic = Finish(set, Take(B, _ => true, "spray"), 0, NoRim, false);
            B.Clear(); B.Cur = GAll; Ring(B); set.RingPic = Finish(set, Take(B, _ => true, "ring"), 0, NoRim, false);
            B.Clear(); B.Cur = GAll; Waterline(B); set.WaterlinePic = Finish(set, Take(B, _ => true, "waterline"), 0, NoRim, false);
        }

        /// <summary>The water level a death step drains to (u): from over its head down past the coil.</summary>
        public static float DrainLevel(int k) => 80f - k * 86f / T.DrainSteps;

        /// <summary>Its death, always the skull alone: the coil's back and the body drained to each level, the puddle
        /// growing, the skull dark-eyed and tipping onto its side about its jaw.</summary>
        static void PaintDeath(Set set) => Now(DeathSteps(set, Pl()));
        static IEnumerable<bool> DeathSteps(Set set, Plane B)
        {
            const int lost = (1 << Limbs) - 1;
            for (int k = 0; k <= T.DrainSteps; k++)
            {
                Plain(); _drainU = DrainLevel(k); _dark = k == T.DrainSteps;
                Crop coil = null, body = null, skull = null; int kk = k;
                B.Clear();
                foreach (var _ in Figure(B, lost, false, false, g =>
                {
                    if (g == GOf(Part.CoilBack)) coil = Take(B, g, "drain" + kk + ".coil");
                    else if (g == GOf(Part.Body)) body = Take(B, g, "drain" + kk + ".body");
                    else if (g == GOf(Part.Skull) && kk == T.DrainSteps) skull = Take(B, g, "skull.dark");
                })) yield return true;
                set.Drained[k, 0] = Finish(set, coil, Below(Part.CoilBack), AllParts);
                set.Drained[k, 1] = Finish(set, body, Below(Part.Body), AllParts);
                if (k == T.DrainSteps)
                {
                    float px = PX(0f), py = PY(Y(JawU));
                    for (int t = 0; t <= T.ToppleSteps; t++)
                        set.Topple[t] = Finish(set, Turn(skull, px, py, -T.ToppleAngle * t / T.ToppleSteps, "skull.topple" + t), 0, 0);
                    set.DarkSkull = set.Topple[0];
                }
                B.Clear(); B.Cur = GAll; Puddle(B, 10f + k * 26f / T.DrainSteps);
                set.PuddlePic[k] = Finish(set, Take(B, _ => true, "puddle" + k), 0, NoRim, false);
                yield return true;
            }
            set.DeathDone = true;
            Plain();
        }
    }
}
