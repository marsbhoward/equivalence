using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using T = Convergence.Core.Tuning.ViriditasLook;
using WP = Convergence.Bosses.WreathePainter;

namespace Convergence.Bosses
{
    /// <summary>
    /// Viriditas painted at the player's density (the Conker; the Grove-Old from band 3: the user's redesign signed off
    /// 2026-12-07; the mock's painter, scratchpad viriditas-look/viriditas.js, ported). Every part is a height field
    /// (h &gt; 0 inside) lit from the upper left; a tube's field is its nearest segment.
    ///
    /// Local coordinates are the mock's body texels: lx right of its centre line, ly DOWN; shapes are written in u, the
    /// height above the ground (<see cref="G"/> - ly). Four frame pixels to a texel: 112.5 a unit. Its feet are its root.
    ///
    /// Painted ONCE and cached, as Medusa is: each of the six legs in every pose (level, each step of the stomp's rear,
    /// the grab, a walking step), the two halves of the shell (closed, or split open with the gold light on their inner
    /// edges), the gold body inside and its glow, the head (each rear step, and bowed when split), the lotus at each size
    /// up to Full Bloom, the ward's beetles facing every way, the dazed stars, the blossoms in its seams, the seed through
    /// one turn, and its death. What it needs first is painted when it spawns; the rest one piece a frame after
    /// (<see cref="PaintAhead"/>). Every sprite shares one pivot: its feet.
    ///
    /// The pieces of one moment are painted in the mock's order on one plane, so each lies over what it lay over there
    /// and its contact lines land as they did; each is taken whole the moment it is painted (a group tag on every
    /// pixel), before anything covers it. Each is outlined on its own, except where it lies over a piece drawn beneath it
    /// in the resting pose (<see cref="Finish"/>).
    /// </summary>
    public static class ViriditasPainter
    {
        public const int S = 4, W = 340, H = 340, CX = 170, TOP = 100, G = 54;
        /// <summary>Its feet, in rows from the frame's bottom.</summary>
        public const int AnchorUp = H - (TOP + G * S);
        public const int Legs = 6, Seams = 12;
        /// <summary>A leg's poses: level and each rear step (0..RearSteps), the grab, a walking step.</summary>
        public const int GrabPose = T.RearSteps + 1, StepPose = T.RearSteps + 2, Poses = T.RearSteps + 3;
        /// <summary>The heads: each rear step, then bowed (split open).</summary>
        public const int SplitHead = T.RearSteps + 1;
        /// <summary>The ward's beetles and the dazed stars are painted standing here (u), the rig moves them.</summary>
        public const float BugU = 20f;

        static float _lift;   // the mock's LIFT: the upper body raised for a rear (only the head is painted raised)
        public static float PX(float lx) => CX + lx * S;
        public static float PY(float ly) => TOP + ly * S;
        static float LX(int x) => (x + 0.5f - CX) / S;
        static float LY(int y) => (y + 0.5f - TOP) / S;
        static float Y(float u) => G - _lift - u;
        static float U(float ly) => G - _lift - ly;
        /// <summary>Texels to world units, on whole pixels of the frame.</summary>
        public static float Snap(float texels) => Mathf.Round(texels * S) / T.Ppu;
        static float Sm(float t) => WP.Sm(t);
        static float Hash(int x, int y, int s = 0) => WP.Hash(x, y, s);
        static float Vn(float x, float y, int s = 0) => WP.Vn(x, y, s);
        static int Rnd(double v) => (int)Math.Floor(v + 0.5);   // JS Math.round, never banker's
        static float Hyp(float a, float b) => Mathf.Sqrt(a * a + b * b);
        static Color Mix(Color a, Color b, float k) => Color.LerpUnclamped(a, b, k);
        static Vector2 V(float x, float y) => new(x, y);

        // ------------------------------------------------------------------ colour

        static Color Hex(string h) => new(Convert.ToByte(h.Substring(0, 2), 16) / 255f, Convert.ToByte(h.Substring(2, 2), 16) / 255f, Convert.ToByte(h.Substring(4, 2), 16) / 255f, 1f);
        static Color Rgb(int r, int g, int b) => new(r / 255f, g / 255f, b / 255f, 1f);
        static readonly Color White = Color.white, Out = Hex("0d0b0e"), RimC = Rgb(140, 150, 196), DeadC = Rgb(58, 50, 44), HuskGrey = Rgb(60, 52, 46);
        static readonly WP.Ramp Petal = new("fff6fa", "ffd6e6", "f6a6c8", "d8709e", "9a3c6c"), Pollen = new("fffbe0", "fff0a0", "f2d050", "c49a20");
        static readonly WP.Ramp Plant = new("e0f0a0", "a8cc62", "70a040", "466e2c", "22401a"), PodR = new("fff0b0", "f2c45a", "b8862a", "6e4e14", "3a2808");
        static readonly Vector3 Light = new Vector3(-0.55f, 0.65f, 0.55f).normalized;
        static readonly Vector3 HV = (new Vector3(-0.55f, 0.65f, 0.55f).normalized + Vector3.forward).normalized;
        static float Spec(Vector3 n, float p) => Mathf.Pow(Mathf.Max(0f, Vector3.Dot(n, HV)), p);

        sealed class Design
        {
            public WP.Ramp Husk, Burr, Horn, Plate, Gold, Moss;
            public Color SpineTip, Eye, Lichen;
            public float Gloss, GlossP, HornGloss;
            public bool Grain, MossOn, Sprouts, Gnarled;
        }
        static readonly Design Conker = new()
        {
            Husk = new("f8cfa2", "dc9058", "ac5c2e", "6c3418", "341608"), Gloss = 0.85f, GlossP = 26f,
            Burr = new("d6c88a", "a69456", "786830", "4c4018", "241c0a"), SpineTip = Hex("f2e6b4"),
            Horn = new("d4c4f6", "9a84de", "6650b0", "3c2e76", "1c1440"), HornGloss = 0.6f,
            Plate = new("e2fff4", "aeead8", "74c4ae", "468a7c", "22504a"),
            Gold = new("fffbe6", "fff0a0", "f2d050", "c49a20", "7a5c10"), Eye = Hex("ffe27a"), Grain = true,
        };
        static readonly Design GroveOld = new()
        {
            Husk = new("d8ac7e", "a8744a", "7a4c2c", "4a2c1a", "22140a"), Gloss = 0.18f, GlossP = 10f,
            Burr = new("b8a874", "8a7a48", "605228", "3c3216", "1c1608"), SpineTip = Hex("c8bc8a"),
            Horn = new("c0b2d8", "8a7aac", "5e5080", "3a3054", "1c182c"), HornGloss = 0.12f,
            Plate = new("d4f4dc", "a0d4b2", "6aa88a", "40705e", "1e3c32"),
            Moss = new("e0f0a0", "a8cc62", "70a040", "466e2c", "22401a"), Lichen = Hex("c8d4b8"),
            Gold = new("fffbe6", "fff0a0", "f2d050", "c49a20", "7a5c10"), Eye = Hex("f2b640"),
            MossOn = true, Sprouts = true, Gnarled = true,
        };
        static Design _d = Conker;   // the design being painted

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

        /// <summary>What lies on the plane (no colour: what is painted over it is all that is taken).</summary>
        sealed class State { public float[] A; public byte[] L, Gp; }
        static State Save(Plane B, Func<int, bool> keep = null)
        {
            var s = new State { A = (float[])B.A.Clone(), L = (byte[])B.L.Clone(), Gp = (byte[])B.Gp.Clone() };
            if (keep != null) for (int i = 0; i < s.A.Length; i++) if (!keep(i)) { s.A[i] = 0f; s.L[i] = 0; s.Gp[i] = 0; }
            return s;
        }
        static void Restore(Plane B, State s) { Array.Copy(s.A, B.A, s.A.Length); Array.Copy(s.L, B.L, s.L.Length); Array.Copy(s.Gp, B.Gp, s.Gp.Length); }
        /// <summary>A state's pixels laid over the plane, moved (dx, dy) frame pixels (dy down).</summary>
        static void Blit(Plane B, State s, int dx, int dy)
        {
            for (int y = 0; y < H; y++)
            {
                int ty = y + dy; if (ty < 0 || ty >= H) continue;
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x; if (s.A[i] <= 0f) continue;
                    int tx = x + dx; if (tx < 0 || tx >= W) continue;
                    int j = ty * W + tx; B.A[j] = s.A[i]; B.L[j] = s.L[i]; B.Gp[j] = s.Gp[i];
                }
            }
        }

        // ------------------------------------------------------------------ a lit mass

        public struct Info { public float Lx, Ly, H, Val; public Vector3 N; public int X, Y; }
        struct Q { public float S, V, R; }

        static float[] _f = new float[0];
        static readonly List<int> _painted = new();

        static void Grid(float bx0, float by0, float bx1, float by1, out int gx, out int gy, out int gw, out int gh)
        {
            int x0 = Mathf.Clamp(Mathf.FloorToInt(PX(bx0)) - 3, 2, W - 3), x1 = Mathf.Clamp(Mathf.CeilToInt(PX(bx1)) + 3, 2, W - 3);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(PY(by0)) - 3, 2, H - 3), y1 = Mathf.Clamp(Mathf.CeilToInt(PY(by1)) + 3, 2, H - 3);
            gx = x0 - 2; gy = y0 - 2; gw = x1 - x0 + 5; gh = y1 - y0 + 5;
        }

        /// <summary>A part: <paramref name="field"/> its height at a frame pixel, <paramref name="shade"/> its colour; a
        /// contact line where it lies over a part painted before it (a lower id).</summary>
        static void Mass(Plane B, byte id, float bx0, float by0, float bx1, float by1, Func<int, int, float> field, Func<Info, Color> shade, float k = 1f, float contact = 0.55f)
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
                    int X = gx + x, Yp = gy + y;
                    var info = new Info { Lx = LX(X), Ly = LY(Yp), H = h, Val = 1.12f - lam * 1.1f, N = n, X = X, Y = Yp };
                    B.Put(X, Yp, shade(info), 1f, id); _painted.Add(Yp * W + X);
                }
            foreach (int i in _painted)
            {
                if (B.L[i] != id) continue;
                bool Under(int j) => j >= 0 && j < B.A.Length && B.A[j] > 0.5f && B.L[j] != 0 && B.L[j] != id && B.L[j] < id;
                if (Under(i - 1) || Under(i + 1) || Under(i - W) || Under(i + W)) B.C[i] = Color.LerpUnclamped(B.C[i], Out, contact);
            }
        }

        static Func<int, int, float> Analytic(Func<float, float, float> f) => (X, Yp) => f(LX(X), LY(Yp));

        static float[] _tb = new float[0], _ts = new float[0], _tv = new float[0], _tr = new float[0];

        /// <summary>A tube through (x, y, r) points: each pixel's nearest segment (by how deep inside it it lies), its
        /// length along and its side across (-1 .. 1). Each segment visits only its own box.</summary>
        static void Tube(Plane B, byte id, IList<Vector3> tp, Func<Info, Q, Color> shade, float k = 1f, float contact = 0.55f)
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
            Mass(B, id, bx0, by0, bx1, by1,
                (X, Yp) => { float b = best[(Yp - gy) * gw + (X - gx)]; return b > 0f ? Mathf.Sqrt(b) : -1f; },
                info => { int i = (info.Y - gy) * gw + (info.X - gx); return shade(info, new Q { S = ss[i], V = vv[i], R = rr[i] }); }, k, contact);
        }

        /// <summary>A stroke through body points, <paramref name="w"/> texels wide; its colour along it. No part id (as the
        /// mock's): it keeps whatever part lies under it.</summary>
        static void Stroke(Plane B, IList<Vector2> pts, Func<float, float> w, Func<float, Color> col)
        {
            for (int k = 0; k < pts.Count - 1; k++)
            {
                Vector2 p = pts[k], q = pts[k + 1];
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(p, q) * S * 1.5f));
                for (int j = 0; j < n; j++)
                {
                    float u = (k + j / (float)n) / (pts.Count - 1), x = p.x + (q.x - p.x) * j / n, y = p.y + (q.y - p.y) * j / n;
                    float R = Mathf.Max(0.5f, w(u) * S / 2f); var c = col(u);
                    for (float dy = -R; dy <= R; dy += 1f) for (float dx = -R; dx <= R; dx += 1f)
                            if (dx * dx + dy * dy <= R * R + 0.3f) B.Put(PX(x) + dx - 0.5f, PY(y) + dy - 0.5f, c);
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

        // ------------------------------------------------------------------ the shell

        const float Cu = 22.5f, Rx = 21f, Ry = 15f;
        static float CapLine(float dx) => Cu + Ry * 0.5f + Ry * 0.22f * (dx / Rx) * (dx / Rx);

        /// <summary>One half of the shell, domed, meeting the other at the seam; the top still in its burr, ribbed plates on
        /// the lower flank. <paramref name="ox"/>: moved this far from the seam.</summary>
        static float ShellField(int s, float ox, float lx, float ly)
        {
            float u = U(ly), dx = lx - s * ox, a0 = dx / Rx, b0 = (u - Cu) / Ry, e = a0 * a0 + b0 * b0;
            if (e >= 1f) return -(Mathf.Sqrt(e) - 1f) * Ry;
            float sd = -s * dx; if (sd > -0.05f) return -sd - 0.05f;   // the other half's side
            float h = 7.5f * Mathf.Sqrt(1f - e);
            float hx = (Mathf.Abs(dx) - Rx * 0.5f) / (Rx * 0.52f), hy = (u - Cu - 1f) / Ry, he = hx * hx + hy * hy;
            if (he < 1f) h += 2.2f * Mathf.Sqrt(1f - he);
            h *= Sm(Mathf.Abs(dx) / 0.9f);   // rounds down into the seam
            float r = Mathf.Sqrt(e), a = Mathf.Atan2(b0, Mathf.Abs(dx) / Rx);
            if (r > 0.66f && a < -0.12f && a > -1.15f) { float q = Mathf.Sin((r - 0.66f) / 0.34f * Mathf.PI * 4f); h += 0.35f * q * q; }   // the plates' ribs
            return h + 0.02f;
        }

        enum Zn { Seam, Burr, Plate, Husk }
        static Zn Zone(float dx, float u, out float r, out float f)
        {
            float a0 = dx / Rx, b0 = (u - Cu) / Ry; r = Mathf.Sqrt(a0 * a0 + b0 * b0); f = 0f;
            float a = Mathf.Atan2(b0, Mathf.Abs(dx) / Rx);
            if (Mathf.Abs(dx) < 0.55f) return Zn.Seam;
            if (u > CapLine(dx)) return Zn.Burr;
            if (r > 0.66f && a < -0.12f && a > -1.15f) { f = (r - 0.66f) / 0.34f * 4f % 1f; return Zn.Plate; }
            return Zn.Husk;
        }

        static void ShellMass(Plane B, byte id, int s, float ox, bool split)
        {
            var D = _d;
            Mass(B, id, s < 0 ? -Rx - ox - 1 : -1 + ox, Y(Cu + Ry + 1), s < 0 ? 1 - ox : Rx + ox + 1, Y(Cu - Ry - 1), Analytic((lx, ly) => ShellField(s, ox, lx, ly)), info =>
            {
                float dx = info.Lx - s * ox, u = U(info.Ly); var n = info.N;
                var z = Zone(dx, u, out _, out float f);
                Color c;
                if (z == Zn.Seam) c = D.Husk.At(0.95f);
                else if (z == Zn.Burr) c = BurrTone(info, dx, u);
                else if (z == Zn.Plate)
                {
                    c = D.Plate.At(info.Val * 0.9f + (f > 0.78f ? 0.3f : f < 0.2f ? -0.1f : 0f));
                    if (D.MossOn && Vn(dx * 0.6f + 3f, u * 0.6f, 21) > 0.62f && f < 0.6f) c = D.Moss.At(info.Val * 0.9f + 0.1f);
                }
                else
                {
                    c = D.Husk.At(info.Val);
                    if (D.Grain) { float g = Hyp((Mathf.Abs(dx) - 9f) / 1.4f, (u - Cu - 2f) / 1.0f); if (g * 1.25f % 1f < 0.12f && g > 2f) c = D.Husk.At(info.Val + 0.12f); }   // growth lines round its shoulder
                    if (D.Gnarled) { float kk = Vn(dx * 0.8f, u * 0.8f, 31); if (Mathf.Abs(kk - 0.5f) < 0.03f) c = D.Husk.At(info.Val + 0.35f); if (Vn(dx * 2.5f, u * 2.5f, 33) > 0.82f) c = D.Husk.At(info.Val + 0.18f); }
                    if (D.MossOn) c = MossOn(info, dx, u, c);
                }
                if (z != Zn.Burr && Mathf.Abs(dx) >= 0.55f && Mathf.Abs(dx) < 1.1f) c = D.Husk.At(s < 0 ? 0.55f : 0.75f);   // the seam's lips
                float gl = Spec(n, D.GlossP) * D.Gloss * (z == Zn.Burr ? 0.15f : 1f);
                if (gl > 0.04f) c = Mix(c, White, Mathf.Min(0.9f, gl * 1.1f));
                if (split) { float inner = -s * n.x; if (inner > 0.25f && Mathf.Abs(dx) < 4f) c = Mix(c, D.Gold[1], Mathf.Min(0.7f, inner * (1f - Mathf.Abs(dx) / 4f))); }   // the gold light inside
                return c;
            }, 1f, 0.55f);
        }

        static Color BurrTone(Info info, float dx, float u)
        {
            var D = _d;
            if (D.MossOn && Vn(dx * 0.5f, u * 0.7f, 41) > 0.38f) return MossTone(info, dx, u);
            float v = info.Val * 0.6f + 0.38f;   // the burr's bed, dark under its spines
            if (U(info.Ly) - CapLine(dx) < 0.5f) v += 0.35f;   // the dark line where the burr meets the shell
            return D.Burr.At(v);
        }
        static Color MossTone(Info info, float dx, float u)
        {
            var D = _d; float f = Vn(dx * 2.2f, u * 2.2f, 43);
            var c = D.Moss.At(info.Val * 0.85f + (f > 0.6f ? -0.15f : f < 0.3f ? 0.2f : 0f));
            if (Hash(Mathf.FloorToInt(dx * 4f), Mathf.FloorToInt(u * 4f), 9) > 0.96f) c = D.Moss.At(0f);
            return c;
        }
        /// <summary>Moss on what faces up, lichen rosettes on the sides.</summary>
        static Color MossOn(Info info, float dx, float u, Color c)
        {
            var D = _d;
            float m = Vn(dx * 0.45f + 7f, u * 0.45f, 51) + info.N.y * 0.5f + (u > Cu + 5f ? 0.25f : 0f);
            if (m > 0.95f) return MossTone(info, dx, u);
            int cx = Mathf.FloorToInt(dx / 3.6f), cy = Mathf.FloorToInt(u / 3.6f);
            for (int j = -1; j <= 1; j++)
                for (int i = -1; i <= 1; i++)
                {
                    int X = cx + i, Yc = cy + j; if (Hash(X, Yc, 63) < 0.86f) continue;
                    float px = (X + 0.2f + Hash(X, Yc, 64) * 0.6f) * 3.6f, pu = (Yc + 0.2f + Hash(X, Yc, 65) * 0.6f) * 3.6f, rr = 0.9f + Hash(X, Yc, 66) * 0.9f;
                    float d = Hyp(dx - px, u - pu) / (rr * (0.8f + 0.5f * (Vn(dx * 2.2f, u * 2.2f, 67) - 0.5f)));
                    if (d < 1f) return Mix(c, d > 0.65f ? D.Lichen : D.Moss.At(0.15f), d > 0.65f ? 0.75f : 0.5f);
                }
            return c;
        }

        /// <summary>The burr's spines: a bed of short spines, each leaning out from the surface, pale at its point; drawn
        /// back to front. Points are found on the mock's own grid (in doubles, as its noise was), then moved
        /// <paramref name="offX"/>.</summary>
        static void BurrSpines(Plane B, Func<double, double, bool> inside, Func<float, float, Vector2> normal, double bx0, double by0, double bx1, double by1, float dead, float offX = 0f)
        {
            var D = _d; var pts = new List<(double x, double u)>();
            for (double u = by0; u <= by1; u += 1.2)
                for (double x = bx0; x <= bx1; x += 1.25)
                {
                    int hx = Rnd(x * 10), hu = Rnd(u * 10);
                    double jx = x + ((double)Hash(hx, hu, 11) - 0.5) * 0.9, ju = u + ((double)Hash(hx, hu, 12) - 0.5) * 0.8;
                    if (!inside(jx, ju)) continue;
                    if (D.MossOn && Vn((float)(jx * 0.5), (float)(ju * 0.7), 41) > 0.38f) continue;   // moss there
                    pts.Add((jx, ju));
                }
            foreach (var (x, u) in pts.OrderByDescending(p => p.u))   // stable, as the mock's sort
            {
                float fx = (float)x, fu = (float)u;
                var nv = normal(fx, fu); float m = nv.magnitude; if (m == 0f) m = 1f;
                float nx = nv.x / m * 0.75f + (Hash(Rnd(x * 7), Rnd(u * 7), 13) - 0.5f) * 0.5f, nu = nv.y / m * 0.75f + 0.35f;
                float mm = Hyp(nx, nu), len = 1.3f + Hash(Rnd(x * 5), Rnd(u * 5), 14) * 0.9f; bool tip = Hash(Rnd(x * 3), Rnd(u * 3), 15) > 0.55f;
                Stroke(B, new[] { V(fx + offX, Y(fu)), V(fx + offX + nx / mm * len, Y(fu + nu / mm * len)) }, w => 0.65f * (1f - w * 0.8f),
                    w => Mix(w > 0.8f && tip ? D.SpineTip : D.Burr.At(0.78f - w * 0.5f), DeadC, dead * 0.6f));
            }
        }

        /// <summary>The burr's spines along the crown on one side (moss tufts between them on the Grove-Old), and its
        /// sprouts from the seam's top.</summary>
        static void CrownSpines(Plane B, int side, float ox, ref byte id)
        {
            var D = _d;
            for (int k = -7; k <= 7; k++)
            {
                int s = k < 0 ? -1 : 1; if (s != side) continue;
                float x = k * 2.7f + (k == 0 ? 0.4f : 0f), xx = x / Rx, top = Cu + Ry * Mathf.Sqrt(Mathf.Max(0f, 1f - xx * xx)), lx = x + s * ox;
                float o0 = xx * 0.9f, o1 = Mathf.Sqrt(Mathf.Max(0f, 1f - xx * xx * 0.6f)), m = Hyp(o0, o1), dx = o0 / m, du = o1 / m;
                if (D.MossOn && Hash(k, 3, 3) > 0.45f)
                    for (int j = 0; j < 5; j++)
                    {
                        float a = (j - 2) * 0.45f, len = 1.2f + Hash(k, j, 4) * 0.8f;
                        Stroke(B, new[] { V(lx, Y(top - 0.3f)), V(lx + Mathf.Sin(a) * len, Y(top - 0.3f + Mathf.Cos(a) * len)) }, w => 0.55f * (1f - w * 0.5f), w => D.Moss.At(0.3f + w * 0.2f - Mathf.Cos(a) * 0.1f));
                    }
                for (int j = 0; j < 2; j++)
                {
                    float off = j == 0 ? 0f : 1.2f * (k == 0 ? 1 : s), len = (j == 0 ? 2.8f : 1.7f) * (D.MossOn ? 0.8f : 1f) * (0.85f + Hash(k, j, 2) * 0.3f);
                    float bx = lx + off, bu = top - 0.5f, ex = bx + dx * len, eu = bu + du * len, lift = j != 0 ? 0.1f : 0f;
                    Stroke(B, new[] { V(bx, Y(bu)), V(ex, Y(eu)) }, w => 0.7f * (1f - w * 0.85f), w => w > 0.75f ? D.SpineTip : D.Burr.At(0.75f - w * 0.4f + lift));
                }
            }
            if (!D.Sprouts) return;
            foreach (var (x0, h, lean) in new[] { (-0.3f, 4.5f, -0.25f), (2.5f, 3f, 0.35f), (-8f, 2.6f, -0.4f) })
            {
                if ((x0 < 0f ? -1 : 1) != side) continue;
                float x = x0 + side * ox, top = Cu + Ry * Mathf.Sqrt(Mathf.Max(0f, 1f - (x0 / Rx) * (x0 / Rx))) - 0.6f, tipx = x + lean * h, tipu = top + h;
                Stroke(B, new[] { V(x, Y(top)), V(x + lean * h * 0.4f, Y(top + h * 0.6f)), V(tipx, Y(tipu)) }, _ => 0.45f, _ => D.Moss.At(0.55f));
                for (int sd = -1; sd <= 1; sd += 2) Leaf(B, id++, tipx, Y(tipu), sd, 2.2f, D.Moss);
            }
        }

        /// <summary>A half of the shell whole: its dome, the burr's spines on it, the crown's spines and sprouts.</summary>
        static void Half(Plane B, int s, bool split, ref byte leafId)
        {
            float ox = split ? T.SplitApart : 0f;
            ShellMass(B, s < 0 ? IdShellL : IdShellR, s, ox, split);
            BurrSpines(B, (x, u) =>
            {
                float dx = (float)x;
                return s * dx > 0.6f && Zone(dx, (float)u, out _, out _) == Zn.Burr && (dx / Rx) * (dx / Rx) + ((float)u - Cu) / Ry * (((float)u - Cu) / Ry) < 0.97f;
            }, (x, u) => V(x / (Rx * Rx), (u - Cu) / (Ry * Ry) + 0.02f), -Rx, Cu, Rx, Cu + Ry, 0f, s * ox);
            CrownSpines(B, s, ox, ref leafId);
        }

        static void Leaf(Plane B, byte id, float x, float y, int sd, float len, WP.Ramp R)
        {
            Mass(B, id, x - len - 1, y - len - 1, x + len + 1, y + 1, Analytic((lx, ly) =>
            {
                float ax = (lx - x) * sd, ay = y - ly, along = (ax + ay * 0.55f) / 1.15f, across = (ay - ax * 0.55f) / 1.15f;
                if (along < 0f || along > len) return -1f;
                float w = 0.75f * Mathf.Sin(Mathf.PI * along / len), sd2 = Mathf.Abs(across) - w;
                return sd2 >= 0f ? -sd2 : 0.8f * (w - Mathf.Abs(across)) + 0.05f;
            }), info => R.At(info.Val * 0.8f + 0.05f), 1f, 0.4f);
        }

        /// <summary>Split open: its gold body inside, in soft segments curving down at the sides.</summary>
        static void GoldBody(Plane B)
        {
            const float ox = T.SplitApart; var D = _d;
            float Seg(float lx, float u) { float a = lx / (ox + 2.5f), b = u + a * a * 2.6f; return ((b - 8f) % 3.8f + 3.8f) % 3.8f / 3.8f; }
            Mass(B, IdGold, -ox - 3, Y(36), ox + 3, Y(8), Analytic((lx, ly) =>
            {
                float u = U(ly), a = lx / (ox + 2.5f), b = (u - 21.5f) / 13f, e = a * a + b * b; if (e >= 1f) return -(Mathf.Sqrt(e) - 1f) * 6f;
                return 4f * Mathf.Sqrt(1f - e) + 1.1f * Mathf.Sqrt(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Seg(lx, u))));
            }), info => D.Gold.At(info.Val * 0.75f + 0.02f + (Seg(info.Lx, U(info.Ly)) < 0.1f ? 0.25f : 0f)), 1f, 0.3f);
        }

        // ------------------------------------------------------------------ legs

        static int LegSide(int li) => li % 2 == 0 ? -1 : 1;
        /// <summary>0 the front pair .. 2 the back.</summary>
        static int LegPair(int li) => 2 - li / 2;
        static byte LegId(int li) => (byte)(li < 4 ? 10 + li * 3 : 60 + (li - 4) * 3);

        static readonly Vector2[] HipAt = { new(4.5f, 8.5f), new(7.5f, 9.5f), new(10f, 11f) };
        static readonly Vector2[] KneeAt = { new(11.5f, 11.5f), new(16.5f, 13.5f), new(20.5f, 16f) };
        static readonly Vector2[] FootAt = { new(13f, 0f), new(19.5f, 1.2f), new(24f, 2.6f) };

        /// <summary>A leg's hip, knee and foot (u up): reared, the body rises and the front feet lift and reach out; in the
        /// grab the legs clamp forward and in; a walking step lifts the foot.</summary>
        static void LegPts(int s, int k, float rear, float grab, bool step, out Vector2 h, out Vector2 kn, out Vector2 f)
        {
            float lift = rear * T.Lift;
            float L1 = new[] { 1f, 0.5f, 0.2f }[k] * lift, L2 = new[] { 1.15f, 0.35f, 0.1f }[k] * lift;
            var hip = HipAt[k]; var knee = KneeAt[k]; var foot = FootAt[k];
            h = new Vector2(hip.x, hip.y + L1);
            kn = new Vector2(knee.x - (k < 2 ? grab * (k == 0 ? 2.5f : 2f) : 0f) + (k == 0 ? rear * 5f * (1f - grab) : 0f), knee.y + L2 + (k == 0 ? grab * 5f + rear * 3f : 0f));
            f = k == 0 ? new Vector2(foot.x + rear * 4f * (1f - grab) - grab * 9.5f, rear * 22f * (1f - grab) + grab * 6f)
              : k == 1 ? new Vector2(foot.x - grab * 5f, foot.y + grab * 2.5f) : foot;
            if (step) { f.y += T.WalkLift; kn.y += T.WalkLift * 0.5f; }
            h.x *= s; kn.x *= s; f.x *= s;
        }

        static Color LegShade(Info info, Q q)
        {
            var D = _d;
            var c = D.Horn.At(info.Val + (D.Gnarled ? (Vn(q.S * 1.3f, q.V * 2f, 5) - 0.5f) * 0.35f : 0f));
            float g = Spec(info.N, 18f) * D.HornGloss; if (g > 0.05f) c = Mix(c, White, Mathf.Min(0.85f, g));
            return c;
        }

        /// <summary>A leg: the thigh, the shin (spurs down it), the foot's segments and its hooked claw.</summary>
        static void Leg(Plane B, int li, float rear, float grab, bool step)
        {
            var D = _d; int s = LegSide(li), k = LegPair(li); byte id = LegId(li);
            LegPts(s, k, rear, grab, step, out var h, out var kn, out var f);
            Tube(B, id, new[] { new Vector3(h.x, Y(h.y), 2.0f), new Vector3(kn.x, Y(kn.y), 1.6f) }, LegShade, 1f, 0.5f);
            Tube(B, (byte)(id + 1), new[] { new Vector3(kn.x, Y(kn.y), 1.45f), new Vector3(f.x - s * 0.6f, Y(f.y + 1.2f), 0.85f) }, (info, q) =>
            {
                var c = LegShade(info, q);
                if (D.Gnarled && Vn(q.S * 2.2f, 0f, 9) > 0.62f) c = Mix(c, D.Horn[4], 0.35f);
                return c;
            }, 1f, 0.5f);
            for (int j = 1; j <= 2; j++)
            {
                float u = j / 3f, px = kn.x + (f.x - kn.x) * u, py = kn.y + (f.y + 1.2f - kn.y) * u;
                Stroke(B, new[] { V(px + s * 0.2f, Y(py)), V(px + s * 2.3f, Y(py - 0.8f)) }, w => 0.75f * (1f - w), _ => D.Horn.At(0.75f));
            }
            Tube(B, (byte)(id + 2), new[] { new Vector3(f.x - s * 0.6f, Y(f.y + 1.2f), 0.6f), new Vector3(f.x + s * 0.8f, Y(f.y + 0.3f), 0.5f), new Vector3(f.x + s * 1.9f, Y(f.y), 0.4f) }, LegShade, 1f, 0.6f);
            Stroke(B, new[] { V(f.x + s * 1.9f, Y(f.y)), V(f.x + s * 2.7f, Y(f.y + 0.2f)), V(f.x + s * 3.1f, Y(f.y - 0.5f)) }, w => 0.4f * (1f - w * 0.6f), _ => D.Horn.At(0.85f));
        }

        // ------------------------------------------------------------------ the head

        static Color HornTone(Info info, Q q)
        {
            var D = _d; float v = info.Val;
            if (D.Gnarled) v += (Vn(q.S * 1.1f, q.V * 1.5f, 81) - 0.5f) * 0.5f + (q.S * 0.9f % 1f < 0.1f ? 0.2f : 0f);
            else v += q.S * 1.6f % 1f < 0.12f ? 0.12f : 0f;   // faint rings
            var c = D.Horn.At(v);
            float g = Spec(info.N, 22f) * D.HornGloss; if (g > 0.05f) c = Mix(c, White, Mathf.Min(0.85f, g));
            return c;
        }

        /// <summary>The head, low at the front: two short prongs from its sides, gold eyes in dark sockets, and the horn up
        /// over the shell, curving a little right, longer as it rears. Bowed (split open), it points at you: short.</summary>
        static void Head(Plane B, bool split, float rear)
        {
            var D = _d; byte id = IdHead;
            float bow = split ? 2.5f : 0f, hu = 10.5f - bow; const float rx = 8f, ry = 5f;
            for (int s = -1; s <= 1; s += 2)
                Tube(B, id++, new[] { new Vector3(s * 4.2f, Y(hu + 3.2f), 1.0f), new Vector3(s * 7f, Y(hu + 5.6f), 0.7f), new Vector3(s * 8.6f, Y(hu + 7.4f), 0.25f) }, HornTone, 1f, 0.5f);
            Mass(B, id++, -rx - 1, Y(hu + ry + 1), rx + 1, Y(hu - ry - 1), Analytic((lx, ly) =>
            {
                float u = U(ly), a = lx / rx, b = (u - hu) / ry, d = a * a + b * b; if (d >= 1f) return -(Mathf.Sqrt(d) - 1f) * ry;
                return 3.2f * Mathf.Sqrt(1f - d) + 0.02f;
            }), info =>
            {
                var c = D.Horn.At(info.Val);
                if (D.Gnarled) c = D.Horn.At(info.Val + (Vn(info.Lx * 1.4f, info.Ly * 1.4f, 71) - 0.5f) * 0.3f);
                float g = Spec(info.N, 20f) * D.HornGloss; if (g > 0.05f) c = Mix(c, White, Mathf.Min(0.85f, g));
                return c;
            }, 1f, 0.55f);
            for (int s = -1; s <= 1; s += 2)
                for (float y = -0.9f; y <= 0.9f; y += 0.25f)
                    for (float x = -1.2f; x <= 1.2f; x += 0.25f)
                    {
                        float d = (x / 0.95f) * (x / 0.95f) + (y / 0.75f) * (y / 0.75f), X = s * 5.5f + x, Yl = Y(hu + 1.2f) + y;
                        if (d < 1f) B.At(X, Yl, d < 0.25f && x < 0f && y < 0f ? White : Mix(D.Eye, Out, d > 0.55f ? 0.35f : 0f));
                        else if (d < 1.8f) B.At(X, Yl, D.Horn[4], 0.8f);
                    }
            var tp = new List<Vector3>(); int n = 16; float len = split ? 9f : 24f + rear * 4f;
            for (int i = 0; i <= n; i++)
            {
                float v = i / (float)n, x = Mathf.Sin(v * 2.4f) * 7.5f * v * (split ? 0.3f : 1f), u = hu + 3f + v * len - (split ? v * v * 1.5f : 0f);
                tp.Add(new Vector3(x, Y(u), 1.9f * Mathf.Pow(1f - v, 0.8f) + 0.25f));
            }
            Tube(B, id, tp, HornTone, 1f, 0.5f);
        }

        // ------------------------------------------------------------------ the lotus, the blossoms, the stars

        /// <summary>The LOTUS (the user's call): two rows of pointed petals rising in a cup, white at the base and pink to
        /// the tips, round a gold seed pod. <paramref name="k"/> sizes it (Full Bloom 1). (x, u) is the foot of the cup.</summary>
        static void Lotus(Plane B, byte id, float x, float u, float k)
        {
            float size = 7f + 19f * k;
            void Pt(float ang, float len, float wid, float du, bool zFront)
            {
                float d0 = Mathf.Sin(ang), d1 = Mathf.Cos(ang), bx = x, bu = u + du, ex = bx + d0 * len, eu = bu + d1 * len;
                Mass(B, id++, Mathf.Min(bx, ex) - wid - 1, Y(Mathf.Max(bu, eu) + wid + 1), Mathf.Max(bx, ex) + wid + 1, Y(Mathf.Min(bu, eu) - wid - 1), Analytic((lx, ly) =>
                {
                    float px = lx - bx, pu = U(ly) - bu, al = px * d0 + pu * d1, ac = px * d1 - pu * d0, v = al / len;
                    if (v < 0f || v > 1f) return -1f;
                    float w = wid * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Min(0.999f, 0.1f + v * 0.9f)), 0.75f) * (1f - v * 0.3f), sd = Mathf.Abs(ac) - w;
                    if (sd >= 0f) return -sd;
                    float q = ac / w;
                    return (zFront ? 1.6f * Mathf.Sqrt(Mathf.Max(0f, 1f - q * q)) : 1.2f * (0.55f + 0.45f * q * q)) * (0.6f + 0.4f * Mathf.Sin(Mathf.PI * v)) + 0.03f;   // front petals bulge, back ones cup
                }), info =>
                {
                    float px = info.Lx - bx, pu = U(info.Ly) - bu, al = px * d0 + pu * d1, ac = px * d1 - pu * d0, v = al / len;
                    var c = Petal.At(Mathf.Clamp(v * 0.62f + (info.Val - 0.55f) * 0.45f + (zFront ? 0f : 0.06f), 0f, 0.95f));
                    if (Mathf.Abs(ac) < 0.22f && v > 0.12f && v < 0.88f) c = Mix(c, Petal[3], 0.35f);   // the vein
                    if (v > 0.9f) c = Petal.At(0.8f);
                    return c;
                }, 1f, 0.45f);
            }
            foreach (int i in new[] { 0, -1, 1, -2, 2, -3, 3 }) Pt(i / 3f * 1.05f, size, size * 0.26f, 0f, false);   // the back row, the middle furthest back
            float pr = Mathf.Max(1.6f, size * 0.2f), pcu = u + size * 0.6f;   // the seed pod: a flat-topped gold cup pitted with seeds
            Mass(B, id++, x - pr - 1, Y(pcu + pr), x + pr + 1, Y(pcu - pr), Analytic((lx, ly) =>
            {
                float dx = (lx - x) / pr, du = (U(ly) - pcu) / (pr * 0.62f), d = dx * dx + du * du;
                return d < 1f ? 1.4f * Mathf.Sqrt(1f - d) * (du > 0.2f ? 0.6f : 1f) + 0.03f : -1f;
            }), info =>
            {
                float dx = (info.Lx - x) / pr, du = (U(info.Ly) - pcu) / (pr * 0.62f);
                if (du > -0.1f && dx * dx + (du - 0.35f) * (du - 0.35f) / 0.5f < 0.7f)
                {
                    int sx = Rnd(dx * 3f), sy = Rnd(du * 3f);
                    if (Mathf.Abs(dx * 3f - sx) < 0.28f && Mathf.Abs(du * 3f - sy) < 0.32f && (sx + sy) % 2 == 0) return PodR[3];
                    return PodR.At(0.15f);
                }
                return PodR.At(info.Val * 0.9f);
            }, 1f, 0.4f);
            foreach (float i in new[] { -2.5f, 2.5f, -1.5f, 1.5f, -0.5f, 0.5f }) Pt(i / 3f * 0.95f, size * 0.66f, size * 0.24f, -0.8f, true);   // the front row, the middle nearest
        }

        /// <summary>Flowers in the seams (two for each sapling it rolled into), closed; split open, the ones on the seam
        /// go to alternate halves.</summary>
        public static readonly Vector2[] SeamAt =
        {
            new(0, 33), new(0, 25.5f), new(-13.5f, 21), new(13.5f, 21), new(-7.5f, 30), new(7.5f, 30),
            new(0, 18), new(-18, 15), new(18, 15), new(-4.5f, 37.5f), new(4.5f, 37.5f), new(0, 12),
        };

        /// <summary>Five petals round a pollen eye, a little over a texel each.</summary>
        static void Blossom(Plane B, float x, float y, WP.Ramp R, int i)
        {
            for (int k = 0; k < 5; k++)
            {
                float a = k / 5f * Mathf.PI * 2f + i, px = x + Mathf.Cos(a) * 1.05f, py = y + Mathf.Sin(a) * 1.05f;
                for (float dy = -0.75f; dy <= 0.75f; dy += 0.25f) for (float dx = -0.75f; dx <= 0.75f; dx += 0.25f)
                        if (dx * dx + dy * dy < 0.6f) B.At(px + dx, py + dy, R.At(0.15f + (dy + 0.75f) * 0.35f + (dx > 0f ? 0.1f : 0f)));
            }
            for (float dy = -0.5f; dy <= 0.5f; dy += 0.25f) for (float dx = -0.5f; dx <= 0.5f; dx += 0.25f)
                    if (dx * dx + dy * dy < 0.3f) B.At(x + dx, y + dy, Pollen.At(0.2f + (dx + dy) * 0.3f));
        }

        /// <summary>A four-point star (dazed).</summary>
        static void Star(Plane B, float x, float y, float r)
        {
            for (float dy = -r * 1.6f; dy <= r * 1.6f; dy += 0.25f)
                for (float dx = -r * 1.6f; dx <= r * 1.6f; dx += 0.25f)
                {
                    float k = Mathf.Abs(dx) * Mathf.Abs(dy), d = Mathf.Abs(dx) + Mathf.Abs(dy);
                    if (d < r * 1.6f && k < r * 0.22f) B.At(x + dx, y + dy, Pollen.At(d / (r * 1.6f) * 0.9f));
                    else if (d < r * 0.7f) B.At(x + dx, y + dy, Pollen.At(0.1f));
                }
        }

        /// <summary>A beetle of the ward: six legs stepping, a mint shell split down its back, a violet head; facing
        /// (cx, cu), u up.</summary>
        static void Bug(Plane B, float x, float u, float cx, float cu, int phase)
        {
            var D = _d; const float len = 1.5f, wid = 1.15f;
            for (int sd = -1; sd <= 1; sd += 2)
                for (int j = -1; j <= 1; j++)
                {
                    float step = ((phase + j + (sd > 0 ? 1 : 0)) & 1) * 0.3f, bx = x + cx * j * 0.7f, bu = u + cu * j * 0.7f;
                    Stroke(B, new[] { V(bx, Y(bu)), V(bx - cu * sd * 1.9f + cx * (j * 0.5f + step), Y(bu + cx * sd * 1.9f + cu * (j * 0.5f + step))) }, _ => 0.28f, _ => Out);
                }
            Mass(B, 10, x - 3, Y(u + 3), x + 3, Y(u - 3), Analytic((lx, ly) =>
            {
                float px = lx - x, pu = U(ly) - u, al = px * cx + pu * cu, ac = px * cu - pu * cx, d = (al / len) * (al / len) + (ac / wid) * (ac / wid);
                if (al > len * 0.75f && (al - len * 0.95f) * (al - len * 0.95f) / 0.3f + ac * ac / 0.35f < 1f) return 0.5f;   // its head
                return d < 1f ? 1.3f * Mathf.Sqrt(1f - d) + 0.02f : -(Mathf.Sqrt(d) - 1f);
            }), info =>
            {
                float px = info.Lx - x, pu = U(info.Ly) - u, al = px * cx + pu * cu, ac = px * cu - pu * cx;
                if (al > len * 0.8f && (al / len) * (al / len) + (ac / wid) * (ac / wid) >= 0.9f) return D.Horn.At(info.Val + 0.1f);
                var c = Mathf.Abs(ac) < 0.18f ? D.Plate.At(0.9f) : D.Plate.At(info.Val * 0.9f);
                float g = Spec(info.N, 20f); if (g > 0.1f) c = Mix(c, White, Mathf.Min(0.8f, g));
                return c;
            }, 1f, 0.5f);
        }

        // ------------------------------------------------------------------ the seed

        /// <summary>The seed: curled up, rolling. A chestnut half in its burr: the burr cap, a band of plate, the glossy
        /// husk below, the stem. Its death: the husk darkens and greys (<paramref name="husk"/>) and a sapling grows out
        /// of the top and opens a small lotus (<paramref name="sprout"/>).</summary>
        static void Seed(Plane B, float roll, float husk, float sprout)
        {
            var D = _d; const float cu = 18f, r = 18f; float ca = Mathf.Cos(roll), sa = Mathf.Sin(roll);
            float RotX(float x, float u) => x * ca + (u - cu) * sa;
            float RotY(float x, float u) => -x * sa + (u - cu) * ca;
            const float capY = r * 0.17f;
            byte id = 10;
            Mass(B, id++, -r - 1, Y(cu + r + 1), r + 1, Y(cu - r - 1), Analytic((lx, ly) =>
            {
                float dx = lx, du = U(ly) - cu, d = (dx * dx + du * du) / (r * r); if (d >= 1f) return -(Mathf.Sqrt(d) - 1f) * r;
                float ry = RotY(dx, U(ly)), h = 9f * Mathf.Sqrt(1f - d);
                if (Mathf.Abs(ry - capY) < 0.6f) h += 0.4f;   // the band's lip
                return h + 0.02f;
            }), info =>
            {
                float rx = RotX(info.Lx, U(info.Ly)), ry = RotY(info.Lx, U(info.Ly)); var n = info.N;
                Color c;
                if (ry > capY + 0.7f) c = BurrTone(info, rx, ry + Cu + 10f);
                else if (ry > capY - 1.3f) c = D.Plate.At(info.Val * 0.8f + (ry > capY ? -0.1f : 0.15f));
                else
                {
                    c = D.Husk.At(info.Val);
                    if (D.Grain) { float g = Hyp(rx / 1.3f, (ry + r * 0.6f) / 1.0f); if (g * 1.1f % 1f < 0.12f) c = D.Husk.At(info.Val + 0.12f); }
                    if (D.MossOn) c = MossOn(info, rx, ry + Cu, c);
                }
                float gl = Spec(n, D.GlossP) * D.Gloss * (ry > capY + 0.7f ? 0.15f : 1f) * (1f - husk * 0.85f);
                if (gl > 0.04f) c = Mix(c, White, Mathf.Min(0.9f, gl * 1.1f));
                if (husk > 0f) c = Mix(c, Mix(D.Husk[4], HuskGrey, 0.3f), husk * 0.62f);   // dead: the husk darkens and greys
                return c;
            }, 1f, 0.55f);
            BurrSpines(B, (x, u) => RotY((float)x, (float)u) > capY + 0.9f && x * x + (u - cu) * (u - cu) < (r - 0.6) * (r - 0.6), (x, u) => V(x, u - cu), -r, cu - r, r, cu + r, husk);
            // spines round the cap's edge
            for (float a = -1.25f; a <= 1.25f; a += 0.21f)
            {
                float ang = a - roll, ex = Mathf.Sin(ang), eu = Mathf.Cos(ang);
                if (RotY(ex * r, cu + eu * r) < capY + 1f) continue;
                float b0 = ex * (r - 0.4f), b1 = cu + eu * (r - 0.4f);
                if (D.MossOn && Hash(Rnd(a * 10f), 1, 1) > 0.5f)
                {
                    for (int j = -1; j <= 1; j++) Stroke(B, new[] { V(b0, Y(b1)), V(b0 + Mathf.Sin(ang + j * 0.4f) * 1.5f, Y(b1 + Mathf.Cos(ang + j * 0.4f) * 1.5f)) }, _ => 0.55f, _ => D.Moss.At(0.35f));
                    continue;
                }
                float len = 2.4f * (D.MossOn ? 0.8f : 1f);
                Stroke(B, new[] { V(b0, Y(b1)), V(b0 + ex * len, Y(b1 + eu * len)) }, w => 0.7f * (1f - w * 0.85f), w => w > 0.75f ? D.SpineTip : D.Burr.At(0.7f - w * 0.4f));
            }
            // the stem
            float sx = Mathf.Sin(-roll), su = Mathf.Cos(-roll), st0 = sx * (r - 0.5f), st1 = cu + su * (r - 0.5f);
            Stroke(B, new[] { V(st0, Y(st1)), V(st0 + sx * 2.6f + su * 0.6f, Y(st1 + su * 2.6f - sx * 0.6f)) }, w => 1.1f * (1f - w * 0.5f), w => D.Burr.At(0.55f + w * 0.2f));
            if (sprout > 0f)
            {
                float h = sprout * 24f, t0 = st0 + sx * 2f, t1 = st1 + su * 2f;
                var pts = new List<Vector2>();
                for (int i = 0; i <= 12; i++) { float v = i / 12f; pts.Add(V(t0 + Mathf.Sin(v * 3.3f) * 1.3f * v, t1 + v * h)); }
                Stroke(B, pts.Select(p => V(p.x, Y(p.y))).ToList(), w => 1.1f - w * 0.45f, w => Plant.At(0.45f + w * 0.15f));
                for (int i = 3; i < 11; i += 3) Leaf(B, id++, pts[i].x, Y(pts[i].y), i % 2 != 0 ? 1 : -1, 3.6f + (11 - i) * 0.15f, Plant);
                if (sprout > 0.8f) Lotus(B, 40, pts[12].x, pts[12].y - 0.5f, 0.3f * (sprout - 0.8f) / 0.2f);
            }
            if (D.Sprouts)
            {
                float tx = st0 + sx * 4.5f, tu = st1 + su * 4.5f;
                Stroke(B, new[] { V(st0 + sx * 2.4f, Y(st1 + su * 2.4f)), V(tx, Y(tu)) }, _ => 0.45f, _ => D.Moss.At(0.55f));
                for (int sd = -1; sd <= 1; sd += 2) Leaf(B, id++, tx, Y(tu), sd, 2f, D.Moss);
            }
        }

        static void ShadowAt(Plane B, float shw)
        {
            for (float y = -3f; y <= 3f; y += 0.25f)
                for (float x = -shw; x <= shw; x += 0.25f)
                    if (x * x / (shw * shw) + y * y / 7f <= 1f) B.At(x, G + y, Out, 0.42f);
        }

        // ------------------------------------------------------------------ pieces: cropped, rimmed, outlined

        const byte IdGold = 24, IdShellL = 30, IdShellR = 31, IdLeaves = 32, IdLotus = 40, IdHead = 70;
        const byte GGold = 10, GShellL = 11, GShellR = 12, GLotus = 13, GHead = 14, GAll = 20;

        /// <summary>Which pieces of its resting pose cover a frame pixel, one bit per group.</summary>
        [Flags] enum M : byte { None = 0, Legs = 1, Gold = 2, Shell = 4, Head = 8, All = 15, NoRim = 255 }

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

        static void Mark(Set set, Crop c, M m)
        {
            if (c == null) return;
            for (int y = 0; y < c.Ht; y++) for (int x = 0; x < c.Wd; x++)
                    if (c.Own[y * c.Wd + x]) { int fx = c.X0 + x, fy = c.Y0 + y; if (fx >= 0 && fy >= 0 && fx < W && fy < H) set.Rest[fy * W + fx] |= (byte)m; }
        }

        static readonly List<int> _ring = new();
        /// <summary>A piece made a sprite: a cool rim on its solid edges turned from the light (right and below) where the
        /// figure ends there (<paramref name="rimOf"/>: what else of the resting pose counts as figure; NoRim, none), and a
        /// dark outline round it - except where it lies over <paramref name="below"/>, pieces drawn beneath it in the
        /// resting pose. Painted moved (offX, up frame pixels), its pivot is moved back, so the rig moves it.</summary>
        static Sprite Finish(Set set, Crop c, M below, M rimOf, bool outline = true, int offX = 0, int up = 0)
        {
            if (c == null) return null;
            int w = c.Wd, h = c.Ht; var rest = set.Rest;
            bool Rest(int fx, int fy, M m) => m != M.None && fx >= 0 && fy >= 0 && fx < W && fy < H && (rest[fy * W + fx] & (byte)m) != 0;
            bool Own(int x, int y) => x >= 0 && y >= 0 && x < w && y < h && c.Own[y * w + x];
            if (rimOf != M.NoRim)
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
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave, name = "viriditas." + c.Name };
            tex.SetPixels32(px); tex.Apply(false);
            float bottomRow = H - (c.Y0 + h);
            var s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2((CX + offX - c.X0) / (float)w, (AnchorUp + up - bottomRow) / h), T.Ppu, 0, SpriteMeshType.FullRect);
            s.name = "viriditas." + c.Name;
            return s;
        }

        // ------------------------------------------------------------------ the cache

        public sealed class Set
        {
            public bool Grove;
            internal byte[] Rest;
            public Sprite Shadow, SeedShadow, Glow, Gold;
            public Sprite[,] Legs = new Sprite[ViriditasPainter.Legs, Poses];
            /// <summary>[closed, split open].</summary>
            public Sprite[] ShellL = new Sprite[2], ShellR = new Sprite[2];
            public Sprite[] Head = new Sprite[SplitHead + 1], Lotus = new Sprite[T.LotusSteps + 1], Flower = new Sprite[Seams];
            public Sprite[] Seed = new Sprite[T.RollFrames], Death = new Sprite[T.DeathFrames + 1], Star = new Sprite[2];
            /// <summary>[heading, step, behind it / in front].</summary>
            public Sprite[,,] Bug = new Sprite[T.BugHeadings, 2, 2];

            public Sprite LegAt(int li, int pose) { if (Legs[li, pose] == null) PaintPose(this, pose); return Legs[li, pose] ?? Legs[li, 0]; }
            public Sprite HeadAt(int k) { if (Head[k] == null) { if (k == SplitHead) PaintSplit(this); else PaintPose(this, k); } return Head[k] ?? Head[0]; }
            public Sprite ShellAt(int s, bool split) { int k = split ? 1 : 0; if (ShellL[k] == null) PaintSplit(this); return (s < 0 ? ShellL : ShellR)[k]; }
            public Sprite GoldBody => Gold;
            public Sprite LotusAt(int k) { if (Lotus[k] == null) PaintLotus(this, k); return Lotus[k]; }
            public Sprite SeedAt(int f) { if (Seed[f] == null) PaintSeed(this, f); return Seed[f]; }
            public Sprite DeathAt(int f) { if (Death[f] == null) PaintDeath(this, f); return Death[f]; }
            public Sprite FlowerAt(int i) { if (Flower[i] == null) PaintFlowers(this); return Flower[i]; }
            public Sprite StarAt(bool big) { if (Star[0] == null) PaintStars(this); return Star[big ? 0 : 1]; }
            public Sprite BugAt(int h, int step, bool front) { if (Bug[h, step, 0] == null) PaintBug(this, h, step); return Bug[h, step, front ? 1 : 0]; }
        }

        /// <summary>What lay on the plane at each stage of its resting pose (for the pieces painted after it).</summary>
        sealed class Stages { public State Legs, Gold, Shell, ShellOnly; }

        static Set[] _sets;          // non-readonly: re-made after a domain reload
        static Stages[] _stages;
        static Plane _p;
        static readonly List<Func<Set, bool>> _jobs = new();
        static Set _queued;
        static int _job, _paintedFrame = -1;
        /// <summary>How long the first paint took, step by step (ms).</summary>
        public static string Timings = "";

        static Plane Pl() => _p ??= new Plane();
        static int Di(Set set) => set.Grove ? 1 : 0;
        static void Use(Set set) { _d = set.Grove ? GroveOld : Conker; _lift = 0f; }

        /// <summary>What it needs the moment it appears, painted now; the rest is queued for <see cref="PaintAhead"/>.
        /// <paramref name="grove"/>: the Grove-Old (band 3 on), else the Conker.</summary>
        public static Set Pieces(bool grove)
        {
            _sets ??= new Set[2]; _stages ??= new Stages[2];
            int di = grove ? 1 : 0;
            if (_sets[di] != null && _sets[di].Head[0] != null && _stages[di] != null) return _sets[di];
            var set = new Set { Grove = grove, Rest = new byte[W * H] }; var st = new Stages();
            Use(set); var B = Pl();
            var sw = System.Diagnostics.Stopwatch.StartNew(); var log = new System.Text.StringBuilder();
            void Lap(string what) { log.Append(what).Append(' ').Append(sw.ElapsedMilliseconds).Append("; "); sw.Restart(); }

            // the back legs, level; the gold body over them (split open)
            B.Clear(); var legs = new Crop[Legs];
            for (int li = 0; li < 4; li++) { B.Cur = (byte)(li + 1); Leg(B, li, 0f, 0f, false); legs[li] = Take(B, (byte)(li + 1), "leg" + li + ".0"); }
            st.Legs = Save(B);
            B.Cur = GGold; GoldBody(B); var gold = Take(B, GGold, "gold"); st.Gold = Save(B);
            Restore(B, st.Legs); Lap("legs, gold");
            // the shell, closed: each half with its burr, its spines and sprouts
            byte leafId = IdLeaves;
            B.Cur = GShellL; Half(B, -1, false, ref leafId); var shellL = Take(B, GShellL, "shell.l");
            B.Cur = GShellR; Half(B, 1, false, ref leafId); var shellR = Take(B, GShellR, "shell.r");
            st.Shell = Save(B); st.ShellOnly = Save(B, i => B.Gp[i] == GShellL || B.Gp[i] == GShellR); Lap("shell");
            // the front legs over it, then the head
            for (int li = 4; li < Legs; li++) { B.Cur = (byte)(li + 1); Leg(B, li, 0f, 0f, false); legs[li] = Take(B, (byte)(li + 1), "leg" + li + ".0"); }
            B.Cur = GHead; Head(B, false, 0f); var head = Take(B, GHead, "head0"); Lap("front legs, head");

            foreach (var l in legs) Mark(set, l, M.Legs);
            Mark(set, gold, M.Gold); Mark(set, shellL, M.Shell); Mark(set, shellR, M.Shell); Mark(set, head, M.Head);
            for (int li = 0; li < Legs; li++) set.Legs[li, 0] = Finish(set, legs[li], li < 4 ? M.Legs : M.Legs | M.Gold | M.Shell, M.All);
            set.Gold = Finish(set, gold, M.Legs, M.All);
            set.ShellL[0] = Finish(set, shellL, M.Legs | M.Gold | M.Shell, M.All);
            set.ShellR[0] = Finish(set, shellR, M.Legs | M.Gold | M.Shell, M.All);
            set.Head[0] = Finish(set, head, M.Legs | M.Gold | M.Shell, M.All);
            B.Clear(); B.Cur = GAll; ShadowAt(B, 24f); set.Shadow = Finish(set, Take(B, _ => true, "shadow"), M.None, M.NoRim, false);
            B.Clear(); ShadowAt(B, 13f); set.SeedShadow = Finish(set, Take(B, _ => true, "shadow.seed"), M.None, M.NoRim, false);
            B.Clear(); GlowAt(B, 0f, Y(22f), 16f, _d.Gold[1], 0.55f); set.Glow = Finish(set, Take(B, _ => true, "glow"), M.None, M.NoRim, false);
            Lap("finish");

            _sets[di] = set; _stages[di] = st;
            Queue(set);
            Timings = log.ToString();
            return set;
        }

        /// <summary>The rest of it, in the order it is likely to need it: a walking step, the stomp's rear, the seed's
        /// turn, the grab, the dazed stars, the ward, the blossoms, split open, the lotus (enraged first), its death.</summary>
        static void Queue(Set set)
        {
            _jobs.Clear(); _job = 0; _queued = set;
            _jobs.Add(s => PaintPose(s, StepPose));
            for (int p = 1; p <= T.RearSteps; p++) { int pp = p; _jobs.Add(s => PaintPose(s, pp)); }
            for (int f = 0; f < T.RollFrames; f++) { int ff = f; _jobs.Add(s => PaintSeed(s, ff)); }
            _jobs.Add(s => PaintPose(s, GrabPose));
            _jobs.Add(PaintStars);
            for (int h = 0; h < T.BugHeadings; h++) for (int k = 0; k < 2; k++) { int hh = h, kk = k; _jobs.Add(s => PaintBug(s, hh, kk)); }
            _jobs.Add(PaintFlowers);
            _jobs.Add(PaintSplit);
            int enraged = LotusStep(T.Enraged);
            _jobs.Add(s => PaintLotus(s, enraged));
            for (int k = 1; k <= T.LotusSteps; k++) { int kk = k; _jobs.Add(s => PaintLotus(s, kk)); }
            for (int f = 0; f <= T.DeathFrames; f++) { int ff = f; _jobs.Add(s => PaintDeath(s, ff)); }
        }

        /// <summary>The cached lotus nearest a size (0 none).</summary>
        public static int LotusStep(float k) => k <= 0.02f ? 0 : Mathf.Clamp(Mathf.CeilToInt(k * T.LotusSteps - 0.001f), 1, T.LotusSteps);

        /// <summary>Paints the next queued piece - at most one a frame, whoever asks.</summary>
        public static void PaintAhead()
        {
            if (_queued == null || _sets == null || Time.frameCount == _paintedFrame) return;
            _paintedFrame = Time.frameCount;
            while (_job < _jobs.Count) if (Run(_job++)) return;   // already painted on demand: take the next one
        }

        /// <summary>The slowest queued piece so far (ms) and which it was: what one frame of PaintAhead can cost.</summary>
        public static float Slowest; public static int SlowestJob = -1;
        static bool Run(int j)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            bool did = _jobs[j](_queued);
            float ms = (float)sw.Elapsed.TotalMilliseconds;
            if (did && ms > Slowest) { Slowest = ms; SlowestJob = j; }
            return did;
        }

        /// <summary>DEV/tests: everything PaintAhead would paint over the coming frames, now.</summary>
        public static void PaintAllNow(bool grove) { Pieces(grove); while (_job < _jobs.Count) Run(_job++); }
        public static int Remaining => _jobs.Count - _job;

        static Stages StagesOf(Set set)
        {
            if (_stages == null || _stages[Di(set)] == null) Pieces(set.Grove);
            return _stages[Di(set)];
        }

        /// <summary>The legs in a pose (and the head, for a rear step): the back legs, the shell lifted over them, the
        /// front legs over that, the head raised with the shell.</summary>
        static bool PaintPose(Set set, int p)
        {
            if (set.Legs[0, p] != null) return false;
            var st = StagesOf(set); Use(set); var B = Pl();
            float rear = p <= T.RearSteps ? p / (float)T.RearSteps : p == GrabPose ? 0.6f : 0f, grab = p == GrabPose ? 1f : 0f; bool step = p == StepPose;
            B.Clear(); var legs = new Crop[Legs];
            for (int li = 0; li < 4; li++) { B.Cur = (byte)(li + 1); Leg(B, li, rear, grab, step); legs[li] = Take(B, (byte)(li + 1), $"leg{li}.{p}"); }
            int up = Rnd(rear * T.Lift * S);
            Blit(B, st.ShellOnly, 0, -up);
            for (int li = 4; li < Legs; li++) { B.Cur = (byte)(li + 1); Leg(B, li, rear, grab, step); legs[li] = Take(B, (byte)(li + 1), $"leg{li}.{p}"); }
            Crop head = null;
            if (p >= 1 && p <= T.RearSteps) { _lift = up / (float)S; B.Cur = GHead; Head(B, false, rear); head = Take(B, GHead, "head" + p); _lift = 0f; }
            for (int li = 0; li < Legs; li++) set.Legs[li, p] = Finish(set, legs[li], li < 4 ? M.Legs : M.Legs | M.Gold | M.Shell, M.All);
            if (head != null) set.Head[p] = Finish(set, head, M.Legs | M.Gold | M.Shell, M.All, true, 0, up);
            return true;
        }

        /// <summary>Split open: each half of the shell slid from the seam over the gold body, the gold light on its inner
        /// edge; the head bowed over the front legs.</summary>
        static bool PaintSplit(Set set)
        {
            if (set.ShellL[1] != null) return false;
            var st = StagesOf(set); Use(set); var B = Pl();
            int off = Rnd(T.SplitApart * S);
            Restore(B, st.Gold); byte leafId = IdLeaves;
            B.Cur = GShellL; Half(B, -1, true, ref leafId); var l = Take(B, GShellL, "shell.l.split");
            B.Cur = GShellR; Half(B, 1, true, ref leafId); var r = Take(B, GShellR, "shell.r.split");
            B.Cur = GAll; for (int li = 4; li < Legs; li++) Leg(B, li, 0f, 0f, false);
            B.Cur = GHead; Head(B, true, 0f); var head = Take(B, GHead, "head.split");
            set.ShellL[1] = Finish(set, l, M.Legs | M.Gold | M.Shell, M.All, true, -off);
            set.ShellR[1] = Finish(set, r, M.Legs | M.Gold | M.Shell, M.All, true, off);
            set.Head[SplitHead] = Finish(set, head, M.Legs | M.Gold | M.Shell, M.All);
            return true;
        }

        static bool PaintLotus(Set set, int k)
        {
            if (k < 1 || set.Lotus[k] != null) return false;
            var st = StagesOf(set); Use(set); var B = Pl();
            Restore(B, st.Shell); B.Cur = GLotus; Lotus(B, IdLotus, 0f, 33.5f, k / (float)T.LotusSteps);
            set.Lotus[k] = Finish(set, Take(B, GLotus, "lotus" + k), M.Legs | M.Gold | M.Shell, M.All);
            return true;
        }

        static bool PaintSeed(Set set, int f)
        {
            if (set.Seed[f] != null) return false;
            Use(set); var B = Pl(); B.Clear(); B.Cur = GAll;
            Seed(B, f * Mathf.PI * 2f / T.RollFrames, 0f, 0f);
            set.Seed[f] = Finish(set, Take(B, _ => true, "seed" + f), M.None, M.None);
            return true;
        }

        /// <summary>Its death, a frame: the husk darkening, then the sapling growing out of it.</summary>
        static bool PaintDeath(Set set, int f)
        {
            if (set.Death[f] != null) return false;
            Use(set); var B = Pl(); B.Clear(); B.Cur = GAll;
            float age = DeathAge(f), husk = Mathf.Clamp01((age - T.HuskAt) / T.HuskSeconds), sprout = Mathf.Clamp01((age - T.SproutAt) / T.SproutSeconds);
            Seed(B, T.DeathRoll, husk, sprout);
            set.Death[f] = Finish(set, Take(B, _ => true, "death" + f), M.None, M.None);
            return true;
        }
        /// <summary>Seconds since its death that a death frame shows.</summary>
        public static float DeathAge(int f) => T.HuskAt + f / (float)T.DeathFrames * (T.SproutAt + T.SproutSeconds - T.HuskAt);

        static bool PaintStars(Set set)
        {
            if (set.Star[0] != null) return false;
            Use(set); var B = Pl();
            for (int k = 0; k < 2; k++) { B.Clear(); B.Cur = GAll; Star(B, 0f, Y(T.StarsUp), k == 0 ? 1.4f : 1.05f); set.Star[k] = Finish(set, Take(B, _ => true, "star" + k), M.None, M.NoRim); }
            return true;
        }

        /// <summary>A beetle of the ward, facing heading <paramref name="h"/> (0 right, a turn in BugHeadings steps), its
        /// legs at <paramref name="step"/>: behind it (no outline, as the mock's back layer) and in front.</summary>
        static bool PaintBug(Set set, int h, int step)
        {
            if (set.Bug[h, step, 0] != null) return false;
            Use(set); var B = Pl(); B.Clear(); B.Cur = GAll;
            float a = h * Mathf.PI * 2f / T.BugHeadings;
            Bug(B, 0f, BugU, Mathf.Cos(a), Mathf.Sin(a), step);
            set.Bug[h, step, 0] = Finish(set, Take(B, _ => true, $"bug{h}.{step}.back"), M.None, M.NoRim, false);
            set.Bug[h, step, 1] = Finish(set, Take(B, _ => true, $"bug{h}.{step}"), M.None, M.None);
            return true;
        }

        static bool PaintFlowers(Set set)
        {
            if (set.Flower[0] != null) return false;
            Use(set); var B = Pl();
            for (int i = 0; i < Seams; i++)
            {
                B.Clear(); B.Cur = GAll; Blossom(B, SeamAt[i].x, Y(SeamAt[i].y), i % 2 == 0 ? Petal : _d.Plate, i);
                set.Flower[i] = Finish(set, Take(B, _ => true, "flower" + i), M.All, M.NoRim);
            }
            return true;
        }
    }
}
